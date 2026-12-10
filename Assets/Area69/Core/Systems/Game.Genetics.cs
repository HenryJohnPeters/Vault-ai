using System;
using System.Collections.Generic;

namespace Area69
{
    public sealed class GeneOdds
    {
        public string slot, gene;
        public float chance;        // 0..1
        public bool known;          // this catalyst→gene outcome has been seen before
        public int tier;
    }

    public sealed class MutationPreview
    {
        public string blocker;      // null when the experiment can go ahead
        public List<GeneOdds> odds = new List<GeneOdds>();
        public float sideChance, rareChance, instabGain;
        public double seconds;
        public Dictionary<string, double> cost = new Dictionary<string, double>();
    }

    public sealed class MutationResult
    {
        public int alienId;
        public string catalyst = "";
        public string slot = "", oldGene = "", newGene = "";
        public bool isNewGene, rare, perfect, calmed;
        public List<string> sideEffects = new List<string>();
        public List<string> newSynergies = new List<string>();
        public Genome before;
        public float instabBefore, instabAfter;
        public float hpBefore, atkBefore, defBefore, spdBefore, hpAfter, atkAfter, defAfter, spdAfter;
        public string gainedAbility = "", lostAbility = "";
        public string headline = "";
    }

    public sealed class BreedPreview
    {
        public string blocker;
        public bool hybrid;
        public string childSpecies = "";
        public double seconds;
        /// <summary>
        /// Chance, PER GENE SLOT and independently for each slot, that the egg throws up a fresh mutation there: a
        /// random gene for that slot replaces the inherited one as the expressed gene (the inherited gene becomes
        /// the carried one). It is not the chance that the child has "a mutation somewhere".
        /// </summary>
        public float mutationChance;
        public Dictionary<string, double> cost = new Dictionary<string, double>();
        /// <summary>
        /// For each gene slot, each gene the child can INHERIT as its expressed gene there, with the exact chance of
        /// that outcome: (chance the parents' draws and dominance settle on this gene) × (1 − mutationChance). Within
        /// one slot the chances therefore add up to 1 − mutationChance; the remainder is the fresh mutation, which
        /// is listed separately because its gene is not known in advance. (A fresh mutation never repeats the gene
        /// it replaces but can land on another listed gene, so the true frequency of a listed gene lies between its
        /// chance and chance + mutationChance.) Slots are independent of one another. A slot in which neither parent
        /// has any gene has no entries: the child gets a random common gene there.
        /// </summary>
        public List<GeneOdds> odds = new List<GeneOdds>();
    }

    public sealed partial class Game
    {
        // ------------------------------------------------------------------ catalysts

        public bool CatalystUnlocked(CatalystDef c) { return c != null && Researched(c.unlock); }

        public string SynthBlocker(CatalystDef c)
        {
            if (c == null) return "Unknown catalyst.";
            if (!HasRoom("genelab")) return "Build a Genetics Laboratory.";
            if (!CatalystUnlocked(c)) { var r = ResearchData.Get(c.unlock); return "Needs research: " + (r != null ? r.name : c.unlock) + "."; }
            if (c.craft.Count == 0) return "Can't be synthesised. Find it in the wasteland.";
            if (!CanAfford(c.craft)) return "Not enough " + CostText(c.craft) + ".";
            return null;
        }

        /// <summary>Mixes one dose of a catalyst in the Genetics Laboratory.</summary>
        public bool Synthesise(string catalystId)
        {
            var c = GeneData.Catalyst(catalystId);
            string why = SynthBlocker(c);
            if (why != null) { Toast(why, "bad"); return false; }
            Pay(c.craft);
            AddStock(c.id, 1);
            AddStat("catalysts.made");
            Sfx("bubble");
            return true;
        }

        // ------------------------------------------------------------------ mutation: odds

        /// <summary>
        /// How many mutations can run at once. Every running laboratory or mutation chamber is a tank, and each
        /// also adds its "slots.mutate" modifier (+1 per room level, halved while unstaffed, rounded down across
        /// the facility). So one staffed level-1 Genetics Laboratory runs two experiments and an unstaffed one
        /// runs one. No player-facing text states a slot count, so there is nothing to contradict; the UI should
        /// show this number rather than the number of rooms.
        /// </summary>
        public int MutationSlots()
        {
            int n = 0;
            for (int i = 0; i < S.facility.rooms.Count; i++)
            {
                var room = S.facility.rooms[i];
                var def = RoomData.Get(room.def);
                if (def != null && def.func == "mutate" && RoomRunning(room)) n++;
            }
            return n == 0 ? 0 : n + (int)Mod("slots.mutate");
        }

        struct GeneWeight { public string slot, gene; public float w; public int tier; }

        List<GeneWeight> MutationTable(Alien a, CatalystDef c)
        {
            var list = new List<GeneWeight>();
            if (c.targets.Count == 0)
            {
                // Wildcards (Mystery Goo): absolutely anything, weighted by how common the gene is.
                for (int i = 0; i < GeneData.Genes.Count; i++)
                {
                    var g = GeneData.Genes[i];
                    float w = g.tier == 0 ? 3f : (g.tier == 1 ? 3f : (g.tier == 2 ? 1.6f : 0.8f));
                    if (Expressed(a.genome, g.slot) == g.id) continue;
                    list.Add(new GeneWeight { slot = g.slot, gene = g.id, w = w, tier = g.tier });
                }
                return list;
            }
            for (int i = 0; i < c.targets.Count; i++)
            {
                var t = c.targets[i];
                var g = GeneData.Get(t.gene);
                if (g == null) continue;
                float w = t.w;
                if (Expressed(a.genome, t.slot) == t.gene) w *= 0.1f;      // it already has that one
                list.Add(new GeneWeight { slot = t.slot, gene = t.gene, w = w, tier = g.tier });
            }
            return list;
        }

        float RareChance(Alien a, float stabilise)
        {
            float p = B.rareGeneBase + Mod("mutate.rare") + a.instability / 400f;
            if (stabilise >= 0.9f) p += 0.04f;
            return Math.Max(0f, Math.Min(0.6f, p));
        }

        float SideChance(Alien a, CatalystDef c, float stabilise)
        {
            float p = B.sideEffectBase + a.instability / 200f + Mod("mutate.side") + (c.kind == "rare" ? 0.08f : 0f);
            p *= Math.Max(0.2f, 1f + AlienStats(a).Get("selfside"));
            p *= 1f - 0.6f * Math.Max(0f, Math.Min(1f, stabilise));
            return Math.Max(0.01f, Math.Min(0.85f, p));
        }

        public double MutationSeconds(Alien a, CatalystDef c)
        {
            if (!TutorialDone) return 20;       // the first one is quick: the reveal is the hook
            double sec = B.mutateBaseSec * c.timeMult * Math.Min(3.0, 1.0 + 0.12 * a.mutations);
            return Duration(sec, "mutate.speed") / 1000.0;
        }

        public MutationPreview PreviewMutation(Alien a, string catalystId)
        {
            var p = new MutationPreview();
            var c = GeneData.Catalyst(catalystId);
            if (a == null || c == null) { p.blocker = "Choose a specimen and a catalyst."; return p; }
            p.cost[c.id] = 1; p.cost["dna"] = c.dna;
            p.seconds = MutationSeconds(a, c);
            p.instabGain = c.instab;
            p.rareChance = c.instab > 0 ? RareChance(a, 0) : 0;
            p.sideChance = c.instab > 0 ? SideChance(a, c, 0) : 0;

            if (MutationSlots() == 0) p.blocker = "Build a Genetics Laboratory.";
            else if (a.busy == "loose") p.blocker = a.name + " is loose. Catch it first.";
            else if (a.busy != "" || a.injuredUntil > S.clock || InFight(Ref(a))) p.blocker = a.name + " isn't available.";
            else if (CountJobs("mutate") >= MutationSlots()) p.blocker = "Every laboratory is busy.";
            else if (Stock(c.id) <= 0) p.blocker = "No " + c.name + " in stock.";
            else if (Res("dna") < c.dna) p.blocker = "Needs " + c.dna + " Alien DNA.";
            else if (c.instab > 0 && a.instability >= 90) p.blocker = a.name + "'s genome is too unstable. Use Stabiliser Serum or let it settle.";
            else if (c.instab <= 0 && a.instability < 1) p.blocker = a.name + " is already perfectly calm.";

            if (c.instab <= 0) return p;
            var table = MutationTable(a, c);
            float total = 0, rareTotal = 0;
            for (int i = 0; i < table.Count; i++) { total += table[i].w; if (table[i].tier >= 2) rareTotal += table[i].w; }
            float pr = rareTotal > 0 ? p.rareChance : 0;
            for (int i = 0; i < table.Count; i++)
            {
                var t = table[i];
                if (t.w <= 0 || total <= 0) continue;
                float chance = (1f - pr) * t.w / total + (t.tier >= 2 && rareTotal > 0 ? pr * t.w / rareTotal : 0f);
                p.odds.Add(new GeneOdds { slot = t.slot, gene = t.gene, tier = t.tier, chance = chance, known = S.codex.outcomes.ContainsKey(c.id + ">" + t.gene) });
            }
            p.odds.Sort((x, y) => y.chance.CompareTo(x.chance));
            return p;
        }

        // ------------------------------------------------------------------ mutation: run

        public Job StartMutation(Alien a, string catalystId)
        {
            var c = GeneData.Catalyst(catalystId);
            var p = PreviewMutation(a, catalystId);
            if (p.blocker != null) { Toast(p.blocker, "bad"); return null; }
            AddStock(c.id, -1);
            Lose("dna", c.dna);
            Room lab = null;
            for (int i = 0; i < S.facility.rooms.Count; i++)
            {
                var room = S.facility.rooms[i];
                var def = RoomData.Get(room.def);
                if (def == null || def.func != "mutate" || !RoomRunning(room) || JobInRoom(room.id, "mutate")) continue;
                if (lab == null || room.level > lab.level) lab = room;
            }
            if (lab == null) lab = RoomWithFunc("mutate");
            var j = new Job { id = NewId(), kind = "mutate", room = lab != null ? lab.id : -1, unit = Ref(a), def = c.id, start = S.clock, end = S.clock + (long)(p.seconds * 1000), seed = R.NextU() };
            S.jobs.Add(j);
            if (a.work >= 0) PostAlien(a.id, -1);
            a.busy = "job:" + j.id;
            Touch();
            Dave("mutation_started", "a", a.name);
            Sfx("bubble");
            return j;
        }

        /// <summary>Records the stabilisation mini-game score (0..1) for a mutation in progress. One attempt per experiment.</summary>
        public bool Stabilise(Job j, float score)
        {
            if (j == null || j.kind != "mutate" || j.bonusUsed) return false;
            j.bonus = Math.Max(0f, Math.Min(1f, score));
            j.bonusUsed = true;
            AddStat("stabilisations");
            if (j.bonus >= 0.9f) AddStat("stabilisations.perfect");
            return true;
        }

        void OnLabJobReady(Job j)
        {
            string name = UnitName(j.unit);
            if (j.kind == "mutate") { AddLog("info", name + "'s mutation is complete and awaiting inspection."); Emit("notifydone", "mutation", j.unit); }
            else if (j.kind == "breed") { AddLog("info", "The Breeding Chamber reports a successful… event. Something is ready to hatch."); Emit("notifydone", "breed", j.unit); }
            else if (j.kind == "clone") { AddLog("info", "The cloning vat has finished gurgling."); Emit("notifydone", "clone", j.unit); }
            if (!quiet) { Toast(j.kind == "mutate" ? name + "'s mutation is ready to reveal!" : (j.kind == "breed" ? "An egg is ready to hatch!" : "The cloning vat is ready."), "good"); Sfx("ready"); }
        }

        static readonly string[] hueNames = { "red", "orange", "amber", "yellow", "lime", "green", "sea-green", "teal", "sky blue", "blue", "indigo", "purple", "magenta", "hot pink" };
        public static string HueName(int hue) { return hueNames[Math.Max(0, Math.Min(hueNames.Length - 1, (int)(((hue % 360 + 360) % 360) / 360f * hueNames.Length)))]; }
        static readonly string[] patternNames = { "plain", "spotted", "striped", "patchy", "freckled" };

        /// <summary>Opens the mutation tank: applies the outcome and returns everything the reveal screen needs.</summary>
        public MutationResult RevealMutation(Job j)
        {
            if (j == null || j.kind != "mutate" || !j.done) return null;
            if (!S.jobs.Contains(j)) return null;         // already revealed: the same job must not mutate the specimen twice
            var a = AlienRef(j.unit);
            var c = GeneData.Catalyst(j.def);
            S.jobs.Remove(j);
            if (a == null || c == null) return null;
            a.busy = "";
            var rng = new Rng(j.seed);
            var res = new MutationResult { alienId = a.id, catalyst = c.id, before = CloneGenome(a.genome), instabBefore = a.instability, perfect = j.bonus >= 0.9f };
            var before = AlienStats(a);
            res.hpBefore = before.hp; res.atkBefore = before.atk; res.defBefore = before.def; res.spdBefore = before.spd;
            var abilitiesBefore = new List<string>(before.abilities);

            if (c.instab <= 0)
            {
                // Serums: no new gene, just a calmer genome.
                a.instability = Math.Max(0, a.instability + c.instab);
                res.calmed = true;
                res.headline = a.name + " feels much calmer.";
            }
            else
            {
                var table = MutationTable(a, c);
                var weights = new List<float>();
                float rareTotal = 0;
                for (int i = 0; i < table.Count; i++) if (table[i].tier >= 2) rareTotal += table[i].w;
                bool rareRoll = rareTotal > 0 && rng.Chance(RareChance(a, j.bonus));
                for (int i = 0; i < table.Count; i++) weights.Add(rareRoll && table[i].tier < 2 ? 0f : table[i].w);
                int pick = table.Count > 0 ? rng.Weighted(weights) : -1;
                if (pick >= 0 && pick < table.Count)
                {
                    var t = table[pick];
                    ApplyGene(a, t.slot, t.gene, res);
                    res.rare = t.tier >= 2;
                    string okey = c.id + ">" + t.gene;
                    int seen; S.codex.outcomes.TryGetValue(okey, out seen);
                    S.codex.outcomes[okey] = seen + 1;
                }

                // Colour drifts with the kind of catalyst; every experiment leaves a mark.
                int target = c.kind == "radioactive" ? 100 : (c.kind == "cybernetic" ? 205 : (c.kind == "admin" ? 35 : (c.kind == "rare" ? 280 : a.genome.hue)));
                a.genome.hue = BlendHue(a.genome.hue, target, 0.25f) + rng.Range(-8, 9);
                a.genome.hue = (a.genome.hue % 360 + 360) % 360;

                if (rng.Chance(SideChance(a, c, j.bonus))) ApplySideEffect(a, rng, res);

                float gain = c.instab * (1f - B.stabiliseMaxReduce * j.bonus) * (res.rare ? 1.25f : 1f);
                a.instability = Math.Max(0, Math.Min(100, a.instability + gain));
                a.mutations++;
                AddStat("mutations");
            }

            var gainedSyn = UpdateSynergies(a, true);
            for (int i = 0; i < gainedSyn.Count; i++) res.newSynergies.Add(gainedSyn[i].id);
            Touch();
            var after = AlienStats(a);
            res.hpAfter = after.hp; res.atkAfter = after.atk; res.defAfter = after.def; res.spdAfter = after.spd;
            res.instabAfter = a.instability;
            for (int i = 0; i < after.abilities.Count; i++) if (!abilitiesBefore.Contains(after.abilities[i])) { res.gainedAbility = after.abilities[i]; break; }
            for (int i = 0; i < abilitiesBefore.Count; i++) if (!after.abilities.Contains(abilitiesBefore[i])) { res.lostAbility = abilitiesBefore[i]; break; }

            var gene = GeneData.Get(res.newGene);
            if (gene != null)
            {
                res.headline = a.name + " has grown: " + gene.name + "!";
                Remember(a, "Mutated: " + gene.name + ".");
                AddLog(res.isNewGene ? "discovery" : "info", a.name + " mutated (" + c.name + "): " + GeneData.SlotNames[gene.slot] + " is now " + gene.name + "." + (res.isNewGene ? " A new discovery for the codex." : ""));
                if (res.rare) Dave("mutation_rare", "a", a.name, "gene", gene.name);
                else if (res.sideEffects.Count > 0) Dave("mutation_side", "a", a.name);
                else Dave("mutation_done", "a", a.name, "gene", gene.name);
            }
            for (int i = 0; i < gainedSyn.Count; i++) Dave("new_synergy", "a", a.name, "synergy", gainedSyn[i].name);
            Sfx(res.rare ? "reveal_rare" : "reveal");
            Emit("haptic", res.rare ? "heavy" : "medium");
            return res;
        }

        void ApplyGene(Alien a, string slot, string geneId, MutationResult res)
        {
            GenePair pair;
            if (!a.genome.slots.TryGetValue(slot, out pair)) { pair = new GenePair(); a.genome.slots[slot] = pair; }
            string old = pair.a;
            if (old == geneId) return;
            pair.b = old;           // the old gene stays in the genome as a carried trait
            pair.a = geneId;
            bool isNew = NoteGene(geneId, true);
            if (res != null && res.newGene == "") { res.slot = slot; res.oldGene = old; res.newGene = geneId; res.isNewGene = isNew; }
        }

        static int BlendHue(int from, int to, float t)
        {
            int diff = ((to - from + 540) % 360) - 180;
            return from + (int)Math.Round(diff * t);
        }

        void ApplySideEffect(Alien a, Rng rng, MutationResult res)
        {
            int kind = rng.Weighted(new List<float> { 4f, 3f, 2.5f, 2f, 2f, 2f });
            switch (kind)
            {
                case 0:
                {
                    // A second, uninvited mutation somewhere else.
                    string slot = GeneData.Slots[rng.Range(0, GeneData.Slots.Length)];
                    if (slot == res.slot) slot = GeneData.Slots[(Array.IndexOf(GeneData.Slots, slot) + 1) % GeneData.Slots.Length];
                    var g = RandomGene(slot, rng, 1, Expressed(a.genome, slot));
                    if (g != null)
                    {
                        string was = Expressed(a.genome, slot);
                        GenePair pair = a.genome.slots[slot];
                        pair.b = was; pair.a = g.id;
                        if (NoteGene(g.id, true)) res.isNewGene = true;
                        res.sideEffects.Add("Unplanned extra: its " + GeneData.SlotNames[slot].ToLowerInvariant() + " is now " + g.name + ".");
                    }
                    break;
                }
                case 1:
                {
                    bool bigger = rng.Chance(0.6f);
                    a.genome.size = Math.Max(0.6f, Math.Min(1.8f, a.genome.size + (bigger ? 0.15f : -0.15f)));
                    res.sideEffects.Add(bigger ? "It is noticeably larger. The door frame has filed a complaint." : "It has shrunk. It seems cross about this.");
                    break;
                }
                case 2:
                {
                    a.genome.hue = rng.Range(0, 360);
                    a.genome.hue2 = (a.genome.hue + rng.Range(90, 240)) % 360;
                    res.sideEffects.Add("It has turned a striking shade of " + HueName(a.genome.hue) + ".");
                    break;
                }
                case 3:
                {
                    var p = SpeciesData.Personas[rng.Range(0, SpeciesData.Personas.Count)];
                    if (p.id != a.persona)
                    {
                        a.persona = p.id;
                        res.sideEffects.Add("Its personality has changed. Handlers now describe it as: " + p.name + ".");
                    }
                    else res.sideEffects.Add("It sneezed for eleven minutes. Otherwise fine.");
                    break;
                }
                case 4:
                {
                    a.instability = Math.Min(100, a.instability + 8);
                    res.sideEffects.Add("Its genome is twitching. Instability has risen further.");
                    break;
                }
                default:
                {
                    int was = a.genome.pattern;
                    a.genome.pattern = (was + rng.Range(1, 5)) % 5;
                    res.sideEffects.Add("Its skin is now " + patternNames[a.genome.pattern] + ". Nobody ordered that.");
                    break;
                }
            }
        }

        /// <summary>Spontaneous mutation (events, extreme instability): a random new gene, no cost, no choice.</summary>
        public string SpontaneousGene(Alien a, Rng rng)
        {
            if (a == null) return "";
            string slot = GeneData.Slots[rng.Range(0, GeneData.Slots.Length)];
            var g = RandomGene(slot, rng, 2, Expressed(a.genome, slot));
            if (g == null) return "";
            ApplyGene(a, slot, g.id, null);
            a.mutations++;
            UpdateSynergies(a, true);
            Remember(a, "Spontaneously developed " + g.name + ".");
            Touch();
            return g.name;
        }

        // ------------------------------------------------------------------ breeding

        public bool BreedingUnlocked() { return HasFeat("breeding"); }

        public Dictionary<string, double> BreedCost(Alien a, Alien b)
        {
            int rarity = Math.Max(AlienRarity(a), AlienRarity(b));
            return new Dictionary<string, double> { { "biomass", 60 + rarity * 40 }, { "dna", 30 + rarity * 25 } };
        }

        public bool SpeciesCompatible(Alien a, Alien b)
        {
            var sa = SpeciesData.Get(a.species); var sb = SpeciesData.Get(b.species);
            if (sa == null || sb == null) return false;
            if (a.species == b.species && a.species2 == b.species2) return true;
            if (HasFeat("hybrids")) return true;
            return a.species2 == "" && b.species2 == "" && SpeciesData.NaturallyCompatible(sa.group, sb.group);
        }

        static string LastWord(string name)
        {
            int sp = name.LastIndexOf(' ');
            return sp >= 0 ? name.Substring(sp + 1) : name;
        }

        static bool IsVowel(char ch) { return "aeiouAEIOU".IndexOf(ch) >= 0; }

        /// <summary>"Nuclear Barry" × "The Wi-Fi Goblin" → "Nuclear Barblin".</summary>
        public static string HybridName(SpeciesDef a, SpeciesDef b)
        {
            string wa = LastWord(a.name), wb = LastWord(b.name);
            int cut = Math.Max(2, (wa.Length + 1) / 2);
            while (cut < wa.Length - 1 && IsVowel(wa[cut - 1])) cut++;     // end the head on a consonant
            string head = wa.Substring(0, Math.Min(cut, wa.Length));
            int from = wb.Length / 2;
            while (from > 1 && !IsVowel(wb[from])) from--;                 // start the tail on a vowel
            string tail = wb.Substring(Math.Min(from, wb.Length - 1)).ToLowerInvariant();
            string core = head + tail;
            string prefix = "";
            int sp = a.name.LastIndexOf(' ');
            if (sp > 0) { prefix = a.name.Substring(0, sp); if (prefix == "The") prefix = ""; }
            if (prefix == "")
            {
                int sp2 = b.name.LastIndexOf(' ');
                if (sp2 > 0) { prefix = b.name.Substring(0, sp2); if (prefix == "The") prefix = ""; }
            }
            return (prefix != "" ? prefix + " " : "") + core;
        }

        public static string HybridKey(string a, string b) { return string.CompareOrdinal(a, b) <= 0 ? a + "+" + b : b + "+" + a; }

        public BreedPreview PreviewBreeding(Alien a, Alien b)
        {
            var p = new BreedPreview();
            if (a == null || b == null || a.id == b.id) { p.blocker = "Choose two different specimens."; return p; }
            p.cost = BreedCost(a, b);
            int rarity = Math.Max(AlienRarity(a), AlienRarity(b));
            p.seconds = Duration(B.breedBaseSec * (1.0 + rarity * 0.6), "breed.speed") / 1000.0;
            p.mutationChance = Math.Min(0.5f, B.breedMutationChance + Mod("breed.rare") + (a.instability + b.instability) / 800f);
            bool pure = a.species == b.species && a.species2 == "" && b.species2 == "";
            p.hybrid = !pure;
            var sa = SpeciesData.Get(a.species); var sb = SpeciesData.Get(b.species);
            p.childSpecies = pure ? (sa != null ? sa.name : "") : (a.species == b.species ? SpeciesName(a) : (sa != null && sb != null ? HybridName(sa, sb) : "Hybrid"));

            // One reason at a time, the most permanent first: what the facility lacks, then what is wrong with this
            // pair for good (compatibility, level), then what will pass by itself (away, resting, chamber in use),
            // and only then the price. Nobody is told to save up for a pairing that could never happen.
            if (!BreedingUnlocked()) p.blocker = "Needs research: Chaperoned Breeding.";
            else if (RoomWithFunc("breed") == null) p.blocker = "Build a Breeding Chamber.";
            else if (!SpeciesCompatible(a, b)) p.blocker = "These species are not compatible. Research Xeno-Compatibility to cross anything with anything.";
            else if (a.level < 3 || b.level < 3) p.blocker = "Both specimens must be at least level 3.";
            else if (!UnitReady(Ref(a)) || !UnitReady(Ref(b))) p.blocker = "Both specimens must be at home and healthy.";
            else if (OnCooldown("breed:" + a.id) || OnCooldown("breed:" + b.id)) p.blocker = "One of them needs a rest.";
            else if (FreeBreedingRoom() == null) p.blocker = "The Breeding Chamber is occupied. Knock first.";
            else if (!CanAfford(p.cost)) p.blocker = "Not enough " + CostText(p.cost) + ".";

            // Per-slot odds of the gene the child expresses BY INHERITANCE (see BreedPreview.odds for the exact meaning).
            for (int i = 0; i < GeneData.Slots.Length; i++)
            {
                string slot = GeneData.Slots[i];
                var dist = new Dictionary<string, float>();
                string[] fromA = { Expressed(a.genome, slot), Carried(a.genome, slot) };
                string[] fromB = { Expressed(b.genome, slot), Carried(b.genome, slot) };
                float[] w = { 0.6f, 0.4f };
                for (int x = 0; x < 2; x++)
                    for (int y = 0; y < 2; y++)
                    {
                        var ga = GeneData.Get(fromA[x]); var gb = GeneData.Get(fromB[y]);
                        float pr = w[x] * w[y];
                        if (ga == null && gb == null) continue;
                        if (ga == null || (gb != null && gb.dom > ga.dom)) AddDist(dist, gb.id, pr);
                        else if (gb == null || ga.dom > gb.dom) AddDist(dist, ga.id, pr);
                        else { AddDist(dist, ga.id, pr * 0.5f); AddDist(dist, gb.id, pr * 0.5f); }
                    }
                foreach (var kv in dist)
                {
                    var g = GeneData.Get(kv.Key);
                    p.odds.Add(new GeneOdds { slot = slot, gene = kv.Key, chance = kv.Value * (1f - p.mutationChance), tier = g != null ? g.tier : 0, known = S.codex.genes.ContainsKey(kv.Key) });
                }
            }
            return p;
        }

        static void AddDist(Dictionary<string, float> d, string k, float v)
        {
            float cur; d.TryGetValue(k, out cur); d[k] = cur + v;
        }

        Room FreeBreedingRoom()
        {
            for (int i = 0; i < S.facility.rooms.Count; i++)
            {
                var room = S.facility.rooms[i];
                var def = RoomData.Get(room.def);
                if (def != null && def.func == "breed" && RoomRunning(room) && !JobInRoom(room.id, "breed")) return room;
            }
            return null;
        }

        public bool OnCooldown(string key)
        {
            long until;
            return S.cooldowns.TryGetValue(key, out until) && until > S.clock;
        }

        public double CooldownLeft(string key)
        {
            long until;
            return S.cooldowns.TryGetValue(key, out until) ? Math.Max(0, (until - S.clock) / 1000.0) : 0;
        }

        public Job StartBreeding(Alien a, Alien b)
        {
            var p = PreviewBreeding(a, b);
            if (p.blocker != null) { Toast(p.blocker, "bad"); return null; }
            Pay(p.cost);
            var room = FreeBreedingRoom();
            var j = new Job { id = NewId(), kind = "breed", room = room.id, unit = Ref(a), unit2 = Ref(b), start = S.clock, end = S.clock + (long)(p.seconds * 1000), seed = R.NextU() };
            S.jobs.Add(j);
            if (a.work >= 0) PostAlien(a.id, -1);
            if (b.work >= 0) PostAlien(b.id, -1);
            a.busy = "job:" + j.id; b.busy = "job:" + j.id;
            Touch();
            Sfx("bubble");
            return j;
        }

        public string HatchBlocker(Job j)
        {
            if (j == null || j.kind != "breed" || !j.done || !S.jobs.Contains(j)) return "Not ready.";   // one egg, one hatchling
            if (!HasAlienSpace()) return "No space in containment. The egg will wait.";
            return null;
        }

        /// <summary>Hatches the egg. Returns the newborn, or null when blocked (no containment space).</summary>
        public Alien Hatch(Job j)
        {
            string why = HatchBlocker(j);
            if (why != null) { Toast(why, "bad"); return null; }
            var a = AlienRef(j.unit); var b = AlienRef(j.unit2);
            S.jobs.Remove(j);
            if (a != null) { a.busy = ""; a.mood = Math.Min(100, a.mood + 12); S.cooldowns["breed:" + a.id] = S.clock + Duration(5400); }
            if (b != null) { b.busy = ""; b.mood = Math.Min(100, b.mood + 12); S.cooldowns["breed:" + b.id] = S.clock + Duration(5400); }
            if (a == null || b == null) return null;
            var rng = new Rng(j.seed);
            var child = MakeOffspring(a, b, rng);
            AddAlien(child, false);
            AddStat("bred");
            string sn = SpeciesName(child);
            AddLog("discovery", a.name + " and " + b.name + " have produced offspring: " + child.name + ", a " + sn + ".");
            Remember(a, "Became a parent to " + child.name + "."); Remember(b, "Became a parent to " + child.name + ".");
            Remember(child, "Hatched. Parents: " + a.name + " and " + b.name + ".");
            if (child.species2 != "")
            {
                string key = HybridKey(child.species, child.species2);
                int n; S.codex.hybrids.TryGetValue(key, out n);
                S.codex.hybrids[key] = n + 1;
                S.stats["hybrids.known"] = S.codex.hybrids.Count;
            }
            UpdateSynergies(child, true);
            Dave("breed_done", "a", child.name);
            Sfx("reveal");
            Emit("haptic", "medium");
            return child;
        }

        Alien MakeOffspring(Alien a, Alien b, Rng rng)
        {
            var c = new Alien();
            // Lineage: the rarer (or luckier) parent's species leads.
            bool aLeads = AlienRarity(a) > AlienRarity(b) || (AlienRarity(a) == AlienRarity(b) && rng.Chance(0.5f));
            var lead = aLeads ? a : b; var other = aLeads ? b : a;
            c.species = lead.species;
            if (other.species != lead.species) c.species2 = other.species;
            else if (lead.species2 != "" || other.species2 != "") c.species2 = lead.species2 != "" ? lead.species2 : other.species2;
            if (c.species2 != "")
            {
                var s1 = SpeciesData.Get(c.species); var s2 = SpeciesData.Get(c.species2);
                c.hybridName = s1 != null && s2 != null ? HybridName(s1, s2) : "Hybrid";
            }

            float mut = Math.Min(0.5f, B.breedMutationChance + Mod("breed.rare") + (a.instability + b.instability) / 800f);
            for (int i = 0; i < GeneData.Slots.Length; i++)
            {
                string slot = GeneData.Slots[i];
                string ga = rng.Chance(0.6f) ? Expressed(a.genome, slot) : Carried(a.genome, slot);
                string gb = rng.Chance(0.6f) ? Expressed(b.genome, slot) : Carried(b.genome, slot);
                var da = GeneData.Get(ga); var db = GeneData.Get(gb);
                var pair = new GenePair();
                if (da == null && db == null) { var any = RandomGene(slot, rng, 0); pair.a = pair.b = any != null ? any.id : ""; }
                else if (da == null) { pair.a = pair.b = gb; }
                else if (db == null) { pair.a = pair.b = ga; }
                else
                {
                    bool aWins = da.dom > db.dom || (da.dom == db.dom && rng.Chance(0.5f));
                    pair.a = aWins ? ga : gb; pair.b = aWins ? gb : ga;
                }
                if (rng.Chance(mut))
                {
                    // A fresh mutation in the egg: skewed towards the interesting end.
                    var g = RandomGene(slot, rng, 3, pair.a);
                    if (g != null) { pair.b = pair.a; pair.a = g.id; }
                }
                c.genome.slots[slot] = pair;
            }
            c.genome.hue = (BlendHue(a.genome.hue, b.genome.hue, 0.5f) + rng.Range(-15, 16) + 360) % 360;
            c.genome.hue2 = (BlendHue(a.genome.hue2, b.genome.hue2, 0.5f) + rng.Range(-20, 21) + 360) % 360;
            c.genome.size = Math.Max(0.6f, Math.Min(1.8f, (a.genome.size + b.genome.size) * 0.5f + rng.Range(-0.1f, 0.1f)));
            c.genome.pattern = rng.Chance(0.5f) ? a.genome.pattern : b.genome.pattern;
            c.genome.lookSeed = rng.NextU();
            c.persona = rng.Chance(0.4f) ? a.persona : (rng.Chance(0.66f) ? b.persona : SpeciesData.Personas[rng.Range(0, SpeciesData.Personas.Count)].id);
            c.role = lead.role;
            c.level = 1;
            c.generation = Math.Max(a.generation, b.generation) + 1;
            c.parentA = a.id; c.parentB = b.id;
            c.origin = "bred";
            c.foundDay = S.day.survivalDay;
            c.name = PickAlienName(rng);
            c.mood = 70;
            c.instability = Math.Min(60, (a.instability + b.instability) * 0.25f);
            return c;
        }
    }
}
