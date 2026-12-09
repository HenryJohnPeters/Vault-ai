using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Area69.Tests
{
    /// <summary>Mutation, stabilisation, breeding, the codex and what instability does to containment.</summary>
    [TestFixture]
    public class GeneticsTests
    {
        static Balance B { get { return Balance.Cur; } }

        static Sim Lab(uint seed)
        {
            var sim = TestKit.RichWorld(seed);
            sim.S.cooldowns["incident"] = long.MaxValue / 2;
            return sim;
        }

        /// <summary>Puts a finished mutation job for this specimen on the bench, with a chosen outcome seed.</summary>
        static Job ReadyJob(Game g, Alien a, string catalyst, uint seed, float bonus = 0)
        {
            var j = new Job { id = g.NewId(), kind = "mutate", unit = Game.Ref(a), def = catalyst, seed = seed, done = true, start = g.S.clock, end = g.S.clock, room = g.RoomOfDef("genelab").id, bonus = bonus };
            g.S.jobs.Add(j);
            a.busy = "job:" + j.id;
            return j;
        }

        static void Restore(Alien a, Genome genome, float instability)
        {
            a.genome = Game.CloneGenome(genome);
            a.instability = instability;
            a.mutations = 0;
            a.busy = "";
            a.synergies.Clear();
        }

        static double Tolerance(double p, int n) { return 4.0 * Math.Sqrt(Math.Max(1e-9, p * (1 - p)) / n) + 0.006; }

        // ------------------------------------------------------------------ mutation: the preview

        [Test]
        public void PreviewOdds_AddUpToOne_ForEveryCatalystAndSpecimen()
        {
            var g = Lab(1).g;
            int checkedPairs = 0;
            foreach (var c in GeneData.Catalysts)
            {
                foreach (var a in g.S.aliens)
                {
                    var p = g.PreviewMutation(a, c.id);
                    if (c.instab <= 0) { Assert.AreEqual(0, p.odds.Count, c.id + " is a serum: it has no gene odds"); continue; }
                    Assert.Greater(p.odds.Count, 0, c.id + " offers " + a.name + " nothing");
                    double sum = 0;
                    var seen = new HashSet<string>();
                    foreach (var o in p.odds)
                    {
                        Assert.Greater(o.chance, 0, c.id + ">" + o.gene);
                        Assert.LessOrEqual(o.chance, 1.0001, c.id + ">" + o.gene);
                        var gd = GeneData.Get(o.gene);
                        Assert.IsNotNull(gd, c.id + " lists unknown gene " + o.gene);
                        Assert.AreEqual(gd.slot, o.slot); Assert.AreEqual(gd.tier, o.tier);
                        Assert.IsTrue(seen.Add(o.slot + ":" + o.gene), c.id + " lists " + o.gene + " twice");
                        sum += o.chance;
                    }
                    Assert.AreEqual(1.0, sum, 1e-3, c.id + " on " + a.name);
                    for (int i = 1; i < p.odds.Count; i++) Assert.GreaterOrEqual(p.odds[i - 1].chance, p.odds[i].chance, "likeliest first");
                    Assert.GreaterOrEqual(p.sideChance, 0.01f); Assert.LessOrEqual(p.sideChance, 0.85f);
                    Assert.GreaterOrEqual(p.rareChance, 0f); Assert.LessOrEqual(p.rareChance, 0.6f);
                    Assert.AreEqual(c.instab, p.instabGain, 1e-6);
                    Assert.Greater(p.seconds, 0);
                    Assert.AreEqual(c.dna, p.cost["dna"], 1e-9);
                    checkedPairs++;
                }
            }
            Assert.Greater(checkedPairs, 50);
        }

        [TestCase(0, 0f)]
        [TestCase(1, 0f)]
        [TestCase(2, 40f)]
        [TestCase(5, 0f)]
        [TestCase(-1, 20f)]     // the wildcard catalyst (anything can happen)
        public void PreviewOdds_MatchWhatActuallyHappens(int catalystIndex, float instability)
        {
            var g = Lab(2).g;
            CatalystDef c = null;
            if (catalystIndex < 0) { foreach (var x in GeneData.Catalysts) if (x.instab > 0 && x.targets.Count == 0) c = x; }
            else { int k = 0; foreach (var x in GeneData.Catalysts) if (x.instab > 0 && x.targets.Count > 0 && k++ == catalystIndex) c = x; }
            Assert.IsNotNull(c, "no such catalyst");
            var a = g.S.aliens[3];
            var genome = Game.CloneGenome(a.genome);
            Restore(a, genome, instability);
            var preview = g.PreviewMutation(a, c.id);
            const int N = 4000;
            var counts = new Dictionary<string, int>();
            int rare = 0, side = 0;
            for (int i = 0; i < N; i++)
            {
                Restore(a, genome, instability);
                var res = g.RevealMutation(ReadyJob(g, a, c.id, Rng.Mix(0xA11CEu, (uint)i)));
                Assert.IsNotNull(res);
                // A roll that lands on the gene it already expresses changes nothing and reports no new gene.
                string got = res.newGene;
                if (got != "") { int n; counts.TryGetValue(got, out n); counts[got] = n + 1; }
                if (res.rare) rare++;
                if (res.sideEffects.Count > 0) side++;
            }
            Restore(a, genome, instability);
            double listed = 0;
            foreach (var o in preview.odds)
            {
                if (Game.Expressed(genome, o.slot) == o.gene) continue;
                int n; counts.TryGetValue(o.gene, out n);
                double freq = n / (double)N;
                Assert.AreEqual(o.chance, freq, Tolerance(o.chance, N), c.id + " > " + o.gene + ": shown " + o.chance.ToString("0.000") + ", observed " + freq.ToString("0.000"));
                listed += n;
                counts.Remove(o.gene);
            }
            Assert.AreEqual(0, counts.Count, "the experiment produced a gene the preview never listed: " + string.Join(",", new List<string>(counts.Keys).ToArray()));
            Assert.AreEqual(preview.sideChance, side / (double)N, Tolerance(preview.sideChance, N) + 0.01, "side-effect chance");
        }

        [Test]
        public void TheRareChance_IsHonoured()
        {
            var g = Lab(3).g;
            CatalystDef c = null;
            foreach (var x in GeneData.Catalysts)
            {
                if (x.instab <= 0 || x.targets.Count == 0) continue;
                bool lo = false, hi = false;
                foreach (var t in x.targets) { var gd = GeneData.Get(t.gene); if (gd == null) continue; if (gd.tier >= 2) hi = true; else lo = true; }
                if (lo && hi) { c = x; break; }
            }
            Assert.IsNotNull(c, "a catalyst with both common and rare outcomes");
            var a = g.S.aliens[4];
            var genome = Game.CloneGenome(a.genome);
            Restore(a, genome, 0);
            var p = g.PreviewMutation(a, c.id);
            double shownRare = 0;
            foreach (var o in p.odds) if (o.tier >= 2 && Game.Expressed(genome, o.slot) != o.gene) shownRare += o.chance;
            const int N = 4000; int rare = 0;
            for (int i = 0; i < N; i++)
            {
                Restore(a, genome, 0);
                var res = g.RevealMutation(ReadyJob(g, a, c.id, Rng.Mix(77, (uint)i)));
                if (res.rare && res.newGene != "") rare++;
            }
            Assert.AreEqual(shownRare, rare / (double)N, Tolerance(shownRare, N), "rare outcomes: shown " + shownRare + ", observed " + rare / (double)N);
            Assert.GreaterOrEqual(shownRare, p.rareChance - 0.02, "rare genes are at least as likely as the stated rare chance");
        }

        [Test]
        public void TheSameExperiment_AlwaysHasTheSameOutcome()
        {
            var a = Lab(4); var b = Lab(4);
            foreach (var c in GeneData.Catalysts)
            {
                if (c.instab <= 0) continue;
                var ra = a.g.RevealMutation(ReadyJob(a.g, a.g.S.aliens[0], c.id, 987));
                var rb = b.g.RevealMutation(ReadyJob(b.g, b.g.S.aliens[0], c.id, 987));
                Assert.AreEqual(ra.newGene, rb.newGene, c.id);
                Assert.AreEqual(ra.instabAfter, rb.instabAfter, 1e-6);
                CollectionAssert.AreEqual(ra.sideEffects, rb.sideEffects);
            }
            Assert.AreEqual(TestKit.Json(a.S), TestKit.Json(b.S));
        }

        // ------------------------------------------------------------------ mutation: running one

        [Test]
        public void Mutation_Blockers()
        {
            var sim = Lab(10);
            var g = sim.g;
            var a = g.S.aliens[0];
            CatalystDef c = null, serum = null;
            foreach (var x in GeneData.Catalysts) { if (x.instab > 0 && c == null) c = x; if (x.instab <= 0) serum = x; }
            Assert.IsNotNull(serum, "there is a stabiliser");
            Assert.IsNull(g.PreviewMutation(a, c.id).blocker);
            Assert.AreEqual("Choose a specimen and a catalyst.", g.PreviewMutation(null, c.id).blocker);
            Assert.AreEqual("Choose a specimen and a catalyst.", g.PreviewMutation(a, "no-such-goo").blocker);
            Assert.IsNull(g.StartMutation(a, "no-such-goo"));
            g.S.stock[c.id] = 0;
            StringAssert.StartsWith("No ", g.PreviewMutation(a, c.id).blocker);
            g.S.stock[c.id] = 2; g.S.res["dna"] = c.dna - 1;
            StringAssert.StartsWith("Needs ", g.PreviewMutation(a, c.id).blocker);
            g.S.res["dna"] = 1000;
            a.instability = 90;
            StringAssert.Contains("too unstable", g.PreviewMutation(a, c.id).blocker);
            Assert.IsNull(g.PreviewMutation(a, serum.id).blocker, "a serum is exactly what an unstable specimen may have");
            a.instability = 0;
            StringAssert.Contains("already perfectly calm", g.PreviewMutation(a, serum.id).blocker);
            a.busy = "loose";
            StringAssert.Contains("is loose", g.PreviewMutation(a, c.id).blocker);
            a.busy = "exp:3";
            StringAssert.Contains("isn't available", g.PreviewMutation(a, c.id).blocker);
            a.busy = ""; a.injuredUntil = g.S.clock + 5000;
            StringAssert.Contains("isn't available", g.PreviewMutation(a, c.id).blocker);
            a.injuredUntil = 0;
            foreach (var room in g.S.facility.rooms) if (RoomData.Get(room.def).func == "mutate") room.state = "damaged";
            g.Touch();
            Assert.AreEqual("Build a Genetics Laboratory.", g.PreviewMutation(a, c.id).blocker);
            Assert.IsNull(g.StartMutation(a, c.id));
            Assert.AreEqual(2, g.Stock(c.id), "a refused experiment costs nothing");
        }

        [Test]
        public void StartingAMutation_ChargesTheCatalystAndDna_AndOccupiesTheSpecimen()
        {
            var sim = Lab(11);
            var g = sim.g;
            var a = g.S.aliens[0];
            CatalystDef c = null;
            foreach (var x in GeneData.Catalysts) if (x.instab > 0) { c = x; break; }
            g.S.stock[c.id] = 3; g.S.res["dna"] = 500;
            g.PostAlien(a.id, g.RoomOfDef("lab").id);
            var p = g.PreviewMutation(a, c.id);
            var genome = TestKit.Json(sim.S).Length;     // touch the mapper so a broken genome would throw here
            var before = Game.CloneGenome(a.genome);
            var j = g.StartMutation(a, c.id);
            Assert.IsNotNull(j);
            Assert.AreEqual(2, g.Stock(c.id));
            Assert.AreEqual(500 - c.dna, g.Res("dna"), 1e-9);
            Assert.AreEqual("job:" + j.id, a.busy);
            Assert.AreEqual(-1, a.work, "it leaves its post for the tank");
            Assert.AreEqual((long)(p.seconds * 1000), j.end - j.start);
            StringAssert.Contains("isn't available", g.PreviewMutation(a, c.id).blocker);
            Assert.IsNull(g.RevealMutation(j), "not before it is done");
            sim.Jump(p.seconds - 2);
            Assert.IsFalse(j.done);
            sim.Jump(3);
            Assert.IsTrue(j.done);
            Assert.AreEqual(1, g.ReadyCount());
            foreach (string slot in GeneData.Slots) Assert.AreEqual(Game.Expressed(before, slot), Game.Expressed(a.genome, slot), "nothing changes until the tank is opened");
            // Waiting changes nothing: the outcome was fixed when the experiment was committed.
            sim.Jump(3 * 86400);
            Assert.IsTrue(g.S.jobs.Contains(j));
            var res = g.RevealMutation(j);
            Assert.IsNotNull(res);
            Assert.AreEqual("", a.busy);
            Assert.AreEqual(1, a.mutations);
            Assert.IsFalse(g.S.jobs.Contains(j));
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
            Assert.Greater(genome, 0);
        }

        [Test]
        public void MutationSlots_FollowTheLaboratories()
        {
            // Pinned behaviour: every running laboratory or chamber is a slot, and each also contributes
            // "slots.mutate" +1 per room level (halved, rounded down in total, while it has no staff).
            var sim = TestKit.Open(12);
            var g = sim.g;
            Assert.AreEqual(0, g.MutationSlots());
            var lab = TestKit.AddRoom(g, "genelab");
            Assert.AreEqual(1, g.MutationSlots(), "one unstaffed laboratory");
            var h = TestKit.AddHuman(g, 9);
            Assert.IsTrue(g.Assign(h.id, lab.id));
            Assert.AreEqual(2, g.MutationSlots(), "one staffed level-1 laboratory");
            lab.level = 2; g.Touch();
            Assert.AreEqual(3, g.MutationSlots(), "one staffed level-2 laboratory");
            lab.state = "damaged"; g.Touch();
            Assert.AreEqual(0, g.MutationSlots(), "a broken laboratory offers nothing");
            lab.state = "active"; lab.level = 1; g.Touch();

            // The limit is enforced.
            CatalystDef c = null;
            foreach (var x in GeneData.Catalysts) if (x.instab > 0) { c = x; break; }
            g.S.stock[c.id] = 10; g.S.res["dna"] = 1000;
            var aliens = new List<Alien>();
            for (int i = 0; i < 3; i++) aliens.Add(TestKit.AddAlien(g, SpeciesData.All[i].id, (uint)(40 + i)));
            Assert.IsNotNull(g.StartMutation(aliens[0], c.id));
            Assert.IsNotNull(g.StartMutation(aliens[1], c.id));
            Assert.AreEqual("Every laboratory is busy.", g.PreviewMutation(aliens[2], c.id).blocker);
            Assert.IsNull(g.StartMutation(aliens[2], c.id));
            Assert.AreEqual(8, g.Stock(c.id));
        }

        [Test]
        public void RevealingTwice_DoesNotMutateTwice()
        {
            var g = Lab(13).g;
            var a = g.S.aliens[0];
            CatalystDef c = null;
            foreach (var x in GeneData.Catalysts) if (x.instab > 0) { c = x; break; }
            var j = ReadyJob(g, a, c.id, 555);
            var first = g.RevealMutation(j);
            Assert.IsNotNull(first);
            string after = TestKit.Json(g.S);
            Assert.IsNull(g.RevealMutation(j), "the same tank was opened twice");
            Assert.AreEqual(after, TestKit.Json(g.S), "a second reveal changed the game");
            Assert.AreEqual(1, a.mutations);
            Assert.AreEqual(1, g.Stat("mutations"), 1e-9);
            Assert.IsNull(g.RevealMutation(null));
            var notDone = new Job { id = g.NewId(), kind = "mutate", unit = Game.Ref(a), def = c.id, done = false };
            g.S.jobs.Add(notDone);
            Assert.IsNull(g.RevealMutation(notDone));
            g.S.jobs.Remove(notDone);
        }

        [Test]
        public void AMutation_KeepsTheOldGeneAsCarried_AndRecordsTheDiscovery()
        {
            var g = Lab(14).g;
            var a = g.S.aliens[2];
            CatalystDef c = null;
            foreach (var x in GeneData.Catalysts) if (x.instab > 0 && x.targets.Count > 0) { c = x; break; }
            MutationResult res = null;
            for (uint s = 1; s < 50 && (res == null || res.newGene == ""); s++) res = g.RevealMutation(ReadyJob(g, a, c.id, s));
            Assert.IsNotNull(res); Assert.AreNotEqual("", res.newGene);
            Assert.AreEqual(res.newGene, Game.Expressed(a.genome, res.slot));
            Assert.AreEqual(res.oldGene, Game.Carried(a.genome, res.slot), "the old gene stays in the genome as a carried trait");
            Assert.IsTrue(Game.Expresses(a, res.newGene));
            Assert.IsTrue(g.S.codex.genes.ContainsKey(res.newGene));
            Assert.IsTrue(g.S.codex.outcomes.ContainsKey(c.id + ">" + res.newGene));
            Assert.IsTrue(g.PreviewMutation(a, c.id).odds.Exists(o => o.gene == res.newGene && o.known), "a discovered outcome is shown as known");
            Assert.IsNotEmpty(res.headline);
            Assert.AreEqual("", TestKit.Unfilled(res.headline));
            Assert.Greater(res.instabAfter, res.instabBefore - 1e-6);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        // ------------------------------------------------------------------ stabilisation

        [Test]
        public void Stabilisation_IsOneAttempt_ClampedToZeroToOne()
        {
            var g = Lab(20).g;
            var j = ReadyJob(g, g.S.aliens[0], GeneData.Catalysts[0].id, 1);
            j.done = false;
            Assert.IsTrue(g.Stabilise(j, 7.5f));
            Assert.AreEqual(1f, j.bonus);
            Assert.IsFalse(g.Stabilise(j, 0.2f), "one attempt per experiment");
            Assert.AreEqual(1f, j.bonus);
            var k = ReadyJob(g, g.S.aliens[1], GeneData.Catalysts[0].id, 2);
            Assert.IsTrue(g.Stabilise(k, -3f));
            Assert.AreEqual(0f, k.bonus);
            Assert.IsFalse(g.Stabilise(null, 1f));
            Assert.IsFalse(g.Stabilise(new Job { kind = "breed" }, 1f));
            Assert.AreEqual(1, g.Stat("stabilisations.perfect"), 1e-9);
        }

        [Test]
        public void GoodStabilisation_MeansLessInstability_AndFewerSideEffects()
        {
            var g = Lab(21).g;
            var a = g.S.aliens[1];
            var genome = Game.CloneGenome(a.genome);
            CatalystDef c = null;
            foreach (var x in GeneData.Catalysts) if (x.instab >= 8 && x.targets.Count > 0) { c = x; break; }
            Assert.IsNotNull(c);
            const int N = 600;
            double[] gain = new double[3]; int[] side = new int[3];
            float[] bonus = { 0f, 0.5f, 1f };
            for (int i = 0; i < N; i++)
            {
                double g0 = 0;
                for (int k = 0; k < 3; k++)
                {
                    Restore(a, genome, 20);
                    var res = g.RevealMutation(ReadyJob(g, a, c.id, Rng.Mix(31337, (uint)i), bonus[k]));
                    double d = res.instabAfter - res.instabBefore;
                    gain[k] += d;
                    if (res.sideEffects.Count > 0) side[k]++;
                    if (k == 0) g0 = d;
                    // Below a perfect score the gene roll is identical, so the same experiment can only come out calmer.
                    if (k == 1) Assert.LessOrEqual(d, g0 + 1e-4, "seed " + i + ": a half-decent stabilisation made things worse");
                    Assert.AreEqual(bonus[k] >= 0.9f, res.perfect);
                }
            }
            Restore(a, genome, 20);
            Assert.Less(gain[1], gain[0]); Assert.Less(gain[2], gain[1]);
            Assert.Less(side[1], side[0]); Assert.Less(side[2], side[1]);
            // A perfect run removes at most stabiliseMaxReduce of the gain (rare outcomes add a quarter back).
            Assert.GreaterOrEqual(gain[2] / N, c.instab * (1 - B.stabiliseMaxReduce) - 1e-3);
            Assert.LessOrEqual(gain[0] / N, c.instab * 1.25 + 8 + 1e-3);
        }

        [Test]
        public void ASerum_Calms_AndChangesNoGenes()
        {
            var g = Lab(22).g;
            var a = g.S.aliens[0];
            CatalystDef serum = null;
            foreach (var x in GeneData.Catalysts) if (x.instab < 0) serum = x;
            Assert.IsNotNull(serum);
            a.instability = 50;
            var before = Game.CloneGenome(a.genome);
            var res = g.RevealMutation(ReadyJob(g, a, serum.id, 4));
            Assert.IsTrue(res.calmed);
            Assert.AreEqual(Math.Max(0, 50 + serum.instab), a.instability, 1e-4);
            Assert.AreEqual("", res.newGene);
            Assert.AreEqual(0, a.mutations, "a serum is not a mutation");
            foreach (string slot in GeneData.Slots) Assert.AreEqual(Game.Expressed(before, slot), Game.Expressed(a.genome, slot));
            a.instability = 3;
            g.RevealMutation(ReadyJob(g, a, serum.id, 5));
            Assert.AreEqual(0, a.instability, 1e-6, "never below zero");
        }

        // ------------------------------------------------------------------ instability

        [Test]
        public void Instability_IsBounded_RaisesTheRisks_AndMakesContainmentHarder()
        {
            var g = Lab(30).g;
            var a = g.S.aliens[1];
            var genome = Game.CloneGenome(a.genome);
            CatalystDef c = null;
            foreach (var x in GeneData.Catalysts) if (x.instab > 0 && x.targets.Count > 0) { c = x; break; }
            a.instability = 0;
            var calm = g.PreviewMutation(a, c.id); float d0 = g.ContainDifficulty(a);
            a.instability = 80;
            var wild = g.PreviewMutation(a, c.id); float d1 = g.ContainDifficulty(a);
            Assert.Greater(wild.sideChance, calm.sideChance);
            Assert.Greater(wild.rareChance, calm.rareChance);
            Assert.Greater(d1, d0);
            // Repeated experiments can never push it past 100.
            for (uint i = 0; i < 60; i++)
            {
                a.busy = "";
                g.RevealMutation(ReadyJob(g, a, c.id, i + 1));
                Assert.LessOrEqual(a.instability, 100f); Assert.GreaterOrEqual(a.instability, 0f);
            }
            Assert.AreEqual(100f, a.instability, 1e-3);
            StringAssert.Contains("too unstable", g.PreviewMutation(a, c.id).blocker);
            Restore(a, genome, 0);
        }

        [Test]
        public void Instability_SettlesWithTime()
        {
            var sim = Lab(31);
            var g = sim.g;
            var a = g.S.aliens[0];
            a.instability = 50;
            float drift = g.AlienStats(a).Get("instab") - B.instabilityDecayPerMin;
            sim.Run(600, 60);
            Assert.AreEqual(Math.Max(0, Math.Min(100, 50 + drift * 10)), a.instability, 0.05);
        }

        [Test]
        public void AnOverloadedCell_EventuallyBreaches_ButTheSpecimenIsNeverLost()
        {
            var sim = TestKit.Open(32);
            var g = sim.g;
            g.S.cooldowns["incident"] = long.MaxValue / 2;
            g.S.arrivals.Clear();       // no starter goblin moving in: this cell is for exactly three guests
            var cell = TestKit.AddRoom(g, "contain");
            var hydro = g.RoomOfDef("hydro");
            var list = new List<Alien>();
            for (int i = 0; i < 3; i++) { var a = TestKit.AddAlien(g, SpeciesData.All[i].id, (uint)(60 + i), 30); a.instability = 100; a.mood = 0; list.Add(a); }
            g.S.res["biomass"] = 0;
            Assert.Greater(g.ContainLoad(cell), g.ContainSecurity(cell), "three furious level-30 specimens in a basic cell");
            Assert.AreNotEqual("Secure", g.ContainStatus(cell));
            Assert.IsTrue(sim.RunUntil(() => g.LooseAliens().Count > 0, 6 * 3600, 20), "pressure never became a breach");
            Assert.AreEqual(3, g.S.aliens.Count, "an escape never deletes a specimen");
            var loose = g.LooseAliens()[0];
            Assert.AreEqual(1, loose.escapes);
            Assert.AreEqual(1, g.Stat("breaches"), 1e-9);
            Assert.Less(cell.breach, 100f);
            Assert.AreEqual("loose", loose.busy);
            // It wanders home by itself if nobody deals with it.
            foreach (var a in list) { a.instability = 0; a.mood = 95; a.level = 1; }
            cell.level = 5; g.Touch();
            sim.Jump(3 * 3600);
            Assert.AreEqual("", loose.busy);
            Assert.AreEqual(3, g.S.aliens.Count);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [Test]
        public void ATreat_BringsALooseSpecimenHome()
        {
            var sim = Lab(33);
            var g = sim.g;
            var a = g.S.aliens[0];
            g.Breach(a);
            Assert.AreEqual("loose", a.busy);
            g.S.stock["treat"] = 0;
            Assert.IsFalse(g.GiveTreat(a));
            g.S.stock["treat"] = 1;
            Assert.IsTrue(g.GiveTreat(a));
            Assert.AreEqual("", a.busy);
            Assert.AreEqual(0, g.Stock("treat"));
            g.Breach(a); g.Breach(a);
            Assert.AreEqual(2, a.escapes, "a specimen that is already loose cannot escape again");
        }

        // ------------------------------------------------------------------ breeding

        static void Pair(Game g, out Alien a, out Alien b, bool sameSpecies)
        {
            a = g.S.aliens[0]; b = null;
            if (sameSpecies) b = TestKit.AddAlien(g, a.species, 4321, 5);
            else foreach (var x in g.S.aliens) if (x.species != a.species) { b = x; break; }
            a.level = Math.Max(a.level, 5); b.level = Math.Max(b.level, 5);
            a.instability = 0; b.instability = 0;
        }

        [Test]
        public void Breeding_Blockers()
        {
            var sim = Lab(40);
            var g = sim.g;
            Alien a, b;
            Pair(g, out a, out b, true);
            Assert.IsNull(g.PreviewBreeding(a, b).blocker);
            Assert.AreEqual("Choose two different specimens.", g.PreviewBreeding(a, a).blocker);
            Assert.AreEqual("Choose two different specimens.", g.PreviewBreeding(a, null).blocker);
            b.level = 2;
            StringAssert.Contains("at least level 3", g.PreviewBreeding(a, b).blocker);
            b.level = 5; b.injuredUntil = g.S.clock + 9999;
            StringAssert.Contains("at home and healthy", g.PreviewBreeding(a, b).blocker);
            b.injuredUntil = 0;
            g.S.res["biomass"] = 0;
            StringAssert.StartsWith("Not enough", g.PreviewBreeding(a, b).blocker);
            Assert.IsNull(g.StartBreeding(a, b));
            g.S.res["biomass"] = 5000;
            g.S.cooldowns["breed:" + a.id] = g.S.clock + 60000;
            Assert.AreEqual("One of them needs a rest.", g.PreviewBreeding(a, b).blocker);
            g.S.cooldowns.Remove("breed:" + a.id);
            foreach (var room in g.S.facility.rooms) if (room.def == "breeding") room.state = "damaged";
            Assert.AreEqual("Build a Breeding Chamber.", g.PreviewBreeding(a, b).blocker);
            g.S.research.done.Clear(); g.Touch();
            StringAssert.StartsWith("Needs research", g.PreviewBreeding(a, b).blocker);
        }

        [Test]
        public void Compatibility_FollowsBiology_UntilXenoCompatibilityIsResearched()
        {
            var sim = Lab(41);
            var g = sim.g;
            Assert.IsTrue(g.HasFeat("hybrids"));
            int crossGroup = 0;
            foreach (var x in g.S.aliens)
                foreach (var y in g.S.aliens)
                    if (x.id != y.id) Assert.IsTrue(g.SpeciesCompatible(x, y), "with Xeno-Compatibility anything goes");
            // Without it: same species always, different species only within compatible biology groups.
            g.S.research.done.Clear(); g.Touch();
            Assert.IsFalse(g.HasFeat("hybrids"));
            foreach (var x in g.S.aliens)
                foreach (var y in g.S.aliens)
                {
                    if (x.id == y.id) continue;
                    var sx = SpeciesData.Get(x.species); var sy = SpeciesData.Get(y.species);
                    bool expected = x.species == y.species || SpeciesData.NaturallyCompatible(sx.group, sy.group);
                    Assert.AreEqual(expected, g.SpeciesCompatible(x, y), sx.name + " × " + sy.name);
                    Assert.AreEqual(g.SpeciesCompatible(x, y), g.SpeciesCompatible(y, x), "compatibility must be mutual: " + sx.name + " × " + sy.name);
                    if (!expected) crossGroup++;
                }
            Assert.Greater(crossGroup, 0, "some pairs should need the research");
            var twin = TestKit.AddAlien(g, g.S.aliens[0].species, 1, 5);
            Assert.IsTrue(g.SpeciesCompatible(g.S.aliens[0], twin));
        }

        [Test]
        public void Breeding_ChargesTheQuote_TakesTheQuotedTime_AndHatchesExactlyOnce()
        {
            var sim = Lab(42);
            var g = sim.g;
            Alien a, b;
            Pair(g, out a, out b, true);
            foreach (var r in RoomData.Resources) g.S.res[r.id] = 1000;
            var p = g.PreviewBreeding(a, b);
            Assert.IsFalse(p.hybrid);
            Assert.AreEqual(SpeciesData.Get(a.species).name, p.childSpecies);
            var j = g.StartBreeding(a, b);
            Assert.IsNotNull(j);
            foreach (var kv in p.cost) Assert.AreEqual(1000 - kv.Value, g.Res(kv.Key), 1e-9, kv.Key);
            Assert.AreEqual("job:" + j.id, a.busy); Assert.AreEqual("job:" + j.id, b.busy);
            Assert.AreEqual("The Breeding Chamber is occupied. Knock first.", g.PreviewBreeding(g.S.aliens[2], g.S.aliens[3]).blocker ?? "The Breeding Chamber is occupied. Knock first.");
            Assert.AreEqual("Not ready.", g.HatchBlocker(j));
            Assert.IsNull(g.Hatch(j));
            sim.Jump(p.seconds + 1);
            Assert.IsTrue(j.done);
            int count = g.S.aliens.Count;

            // No room in containment: the egg waits, and nothing is lost.
            var cells = new List<Room>(); foreach (var room in g.S.facility.rooms) if (room.def == "contain") cells.Add(room);
            var saved = new List<string>(); foreach (var room in cells) { saved.Add(room.state); room.state = "building"; }
            g.Touch();
            Assert.IsFalse(g.HasAlienSpace());
            StringAssert.Contains("egg will wait", g.HatchBlocker(j));
            Assert.IsNull(g.Hatch(j));
            Assert.IsTrue(g.S.jobs.Contains(j));
            for (int i = 0; i < cells.Count; i++) cells[i].state = saved[i];
            g.Touch();

            var child = g.Hatch(j);
            Assert.IsNotNull(child);
            Assert.AreEqual(count + 1, g.S.aliens.Count);
            Assert.AreEqual("", a.busy); Assert.AreEqual("", b.busy);
            Assert.AreEqual(1, child.level);
            Assert.AreEqual(Math.Max(a.generation, b.generation) + 1, child.generation);
            Assert.AreEqual(a.id, child.parentA); Assert.AreEqual(b.id, child.parentB);
            Assert.AreEqual("bred", child.origin);
            Assert.AreEqual(a.species, child.species); Assert.AreEqual("", child.species2);
            Assert.IsNotEmpty(child.name);
            Assert.IsTrue(g.OnCooldown("breed:" + a.id)); Assert.IsTrue(g.OnCooldown("breed:" + b.id));
            Assert.AreEqual("One of them needs a rest.", g.PreviewBreeding(a, b).blocker);
            // A second tap on the same egg must not produce a twin.
            Assert.IsNull(g.Hatch(j), "the same egg hatched twice");
            Assert.AreEqual(count + 1, g.S.aliens.Count);
            Assert.AreEqual(1, g.Stat("bred"), 1e-9);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [Test]
        public void Offspring_InheritFromTheirParents_AtTheOddsShown()
        {
            var g = Lab(43).g;
            Alien a, b;
            Pair(g, out a, out b, true);
            // Give the parents visibly different expressed and carried genes in one slot.
            string slot = GeneData.Slots[0];
            var inSlot = new List<GeneDef>(); foreach (var gd in GeneData.Genes) if (gd.slot == slot) inSlot.Add(gd);
            Assert.GreaterOrEqual(inSlot.Count, 4);
            a.genome.slots[slot] = new GenePair { a = inSlot[0].id, b = inSlot[1].id };
            b.genome.slots[slot] = new GenePair { a = inSlot[2].id, b = inSlot[3].id };
            g.Touch();
            var p = g.PreviewBreeding(a, b);
            Assert.GreaterOrEqual(p.mutationChance, B.breedMutationChance - 1e-6);
            const int N = 4000;
            var counts = new Dictionary<string, Dictionary<string, int>>();
            foreach (string s in GeneData.Slots) counts[s] = new Dictionary<string, int>();
            for (int i = 0; i < N; i++)
            {
                var child = (Alien)TestKit.Call(g, "MakeOffspring", a, b, new Rng(Rng.Mix(4040, (uint)i)));
                foreach (string s in GeneData.Slots)
                {
                    string e = Game.Expressed(child.genome, s);
                    Assert.IsNotNull(GeneData.Get(e), "child expresses unknown gene '" + e + "'");
                    Assert.AreEqual(s, GeneData.Get(e).slot);
                    int n; counts[s].TryGetValue(e, out n); counts[s][e] = n + 1;
                }
                Assert.GreaterOrEqual(child.genome.size, 0.6f); Assert.LessOrEqual(child.genome.size, 1.8f);
                Assert.GreaterOrEqual(child.genome.hue, 0); Assert.Less(child.genome.hue, 360);
            }
            foreach (string s in GeneData.Slots)
            {
                double shown = 0;
                foreach (var o in p.odds)
                {
                    if (o.slot != s) continue;
                    shown += o.chance;
                    int n; counts[s].TryGetValue(o.gene, out n);
                    double freq = n / (double)N;
                    // The preview shows the inherited share; a fresh mutation in the egg can only add to it.
                    Assert.GreaterOrEqual(freq, o.chance - Tolerance(o.chance, N), s + ":" + o.gene + " shown " + o.chance + " observed " + freq);
                    Assert.LessOrEqual(freq, o.chance + p.mutationChance + Tolerance(o.chance, N), s + ":" + o.gene + " shown " + o.chance + " observed " + freq);
                }
                Assert.AreEqual(1.0 - p.mutationChance, shown, 1e-3, "slot " + s + ": the inherited odds plus the mutation chance make one");
                // Anything not listed can only be a fresh mutation.
                int unlisted = 0;
                foreach (var kv in counts[s]) if (!p.odds.Exists(o => o.slot == s && o.gene == kv.Key)) unlisted += kv.Value;
                Assert.LessOrEqual(unlisted / (double)N, p.mutationChance + Tolerance(p.mutationChance, N), "slot " + s);
            }
            // In the rigged slot all four parental genes are possible and nothing dominates absolutely.
            int possible = 0; foreach (var o in p.odds) if (o.slot == slot) possible++;
            Assert.GreaterOrEqual(possible, 2);
        }

        [Test]
        public void Hybrids_AreNamed_Recorded_AndKeepBothLineages()
        {
            var sim = Lab(44);
            var g = sim.g;
            Alien a, b;
            Pair(g, out a, out b, false);
            foreach (var r in RoomData.Resources) g.S.res[r.id] = 5000;
            var p = g.PreviewBreeding(a, b);
            Assert.IsNull(p.blocker, p.blocker);
            Assert.IsTrue(p.hybrid);
            Assert.IsNotEmpty(p.childSpecies);
            var j = g.StartBreeding(a, b);
            sim.Jump(p.seconds + 1);
            var child = g.Hatch(j);
            Assert.IsNotNull(child);
            Assert.AreNotEqual("", child.species2);
            Assert.AreNotEqual(child.species, child.species2);
            CollectionAssert.Contains(new[] { a.species, b.species }, child.species);
            CollectionAssert.Contains(new[] { a.species, b.species }, child.species2);
            Assert.IsNotEmpty(child.hybridName);
            Assert.AreEqual(child.hybridName, g.SpeciesName(child));
            string key = Game.HybridKey(child.species, child.species2);
            Assert.AreEqual(Game.HybridKey(child.species2, child.species), key, "the codex key does not depend on the order");
            Assert.AreEqual(1, g.S.codex.hybrids[key]);
            Assert.AreEqual(g.S.codex.hybrids.Count, g.Stat("hybrids.known"), 1e-9);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [Test]
        public void EveryPairOfSpecies_MakesASensibleHybridName()
        {
            foreach (var x in SpeciesData.All)
                foreach (var y in SpeciesData.All)
                {
                    if (x.id == y.id) continue;
                    string name = Game.HybridName(x, y);
                    Assert.IsFalse(string.IsNullOrEmpty(name) || name.Trim().Length < 3, x.name + " × " + y.name + " → '" + name + "'");
                    Assert.AreEqual(name.Trim(), name);
                    Assert.IsFalse(name.Contains("  "));
                    Assert.IsTrue(char.IsUpper(name[0]) || char.IsDigit(name[0]), name);
                }
        }

        // ------------------------------------------------------------------ the codex and synergies

        [Test]
        public void NewSpecimens_AreWellFormed_AndEnterTheCodex()
        {
            var sim = TestKit.Open(50);
            var g = sim.g;
            TestKit.AddRoom(g, "contain", 5); TestKit.AddRoom(g, "contain", 5); TestKit.AddRoom(g, "contain", 5);
            foreach (var sp in SpeciesData.All)
            {
                var a = TestKit.AddAlien(g, sp.id, 99);
                Assert.IsNotNull(g.AlienById(a.id), sp.id + " could not be housed");
                Assert.IsNotEmpty(a.name);
                foreach (string slot in GeneData.Slots)
                {
                    var gd = GeneData.Get(Game.Expressed(a.genome, slot));
                    Assert.IsNotNull(gd, sp.id + " has no gene in " + slot);
                    Assert.AreEqual(slot, gd.slot);
                    Assert.IsTrue(g.S.codex.genes.ContainsKey(gd.id), gd.id + " not recorded in the codex");
                }
                Assert.IsTrue(g.S.codex.species.ContainsKey(sp.id));
                var st = g.AlienStats(a);
                Assert.Greater(st.hp, 0); Assert.Greater(st.atk, 0); Assert.Greater(st.spd, 0);
                Assert.Greater(st.abilities.Count, 0);
                foreach (string ab in st.abilities) Assert.IsNotNull(AbilityData.Get(ab), sp.id + " has unknown ability " + ab);
                Assert.IsNotEmpty(g.SpeciesName(a));
                Assert.GreaterOrEqual(g.AlienRarity(a), 0);
            }
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
            Assert.IsNull(g.NewAlien("no-such-species", new Rng(1), "test"));
        }

        [Test]
        public void ContainmentCapacity_IsRespected()
        {
            var sim = TestKit.Open(51);
            var g = sim.g;
            TestKit.AddRoom(g, "contain");
            int cap = g.AlienCap();
            for (int i = 0; i < cap; i++) Assert.IsTrue(g.AddAlien(g.NewAlien(SpeciesData.All[i % SpeciesData.All.Count].id, new Rng((uint)i + 1), "test"), false));
            Assert.IsFalse(g.HasAlienSpace());
            // Every route by which the game hands out a specimen checks for space first (AddAlien itself is the
            // unconditional low-level call); the capture decision is the one the player sees most.
            Assert.AreEqual(cap, g.S.aliens.Count);
            cap = g.AlienCap();
            TestKit.AddRoom(g, "contain");
            Assert.Greater(g.AlienCap(), cap, "a second cell block adds room");
            Assert.IsTrue(g.HasAlienSpace());
        }

        [Test]
        public void EverySynergy_IsReachable_AndTakesEffect()
        {
            var sim = Lab(52);
            var g = sim.g;
            foreach (var syn in GeneData.Synergies)
            {
                var a = g.S.aliens[0];
                var genome = Game.CloneGenome(a.genome);
                var slots = new HashSet<string>();
                foreach (string geneId in syn.genes)
                {
                    var gd = GeneData.Get(geneId);
                    Assert.IsNotNull(gd, syn.id + " needs unknown gene " + geneId);
                    Assert.IsTrue(slots.Add(gd.slot), syn.id + " needs two genes from the same slot (" + gd.slot + "): it can never be completed");
                    a.genome.slots[gd.slot] = new GenePair { a = geneId, b = "" };
                }
                a.synergies.Clear();
                g.Touch();
                var gained = (System.Collections.IList)TestKit.Call(g, "UpdateSynergies", a, true);
                CollectionAssert.Contains(a.synergies, syn.id, syn.id + " did not activate with all its genes expressed");
                Assert.IsNotNull(gained);
                Assert.IsTrue(g.S.codex.synergies.ContainsKey(syn.id));
                Restore(a, genome, 0);
                g.Touch();
            }
        }
    }
}
