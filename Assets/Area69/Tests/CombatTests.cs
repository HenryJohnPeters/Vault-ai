using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using NUnit.Framework;

namespace Area69.Tests
{
    /// <summary>The battle engine and the way its results are applied to the facility.</summary>
    [TestFixture]
    public class CombatTests
    {
        static Balance B { get { return Balance.Cur; } }

        // ------------------------------------------------------------------ helpers

        static Sim World(uint seed, string mode = "standard")
        {
            var sim = TestKit.RichWorld(seed, mode);
            sim.S.cooldowns["incident"] = long.MaxValue / 2;
            return sim;
        }

        static string Log(Battle b)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < b.events.Count; i++)
            {
                var e = b.events[i];
                sb.Append(e.type).Append('|').Append(e.src).Append('|').Append(e.dst).Append('|')
                  .Append(e.amount.ToString("R", CultureInfo.InvariantCulture)).Append('|').Append(e.crit ? 1 : 0).Append('|')
                  .Append(e.matchup.ToString("R", CultureInfo.InvariantCulture)).Append('|').Append(e.ability).Append('|').Append(e.status).Append('|').Append(e.text).Append('\n');
            }
            return sb.ToString();
        }

        /// <summary>What must hold after every single action of every battle.</summary>
        static void CheckUnits(Battle b, string where)
        {
            for (int i = 0; i < b.units.Count; i++)
            {
                var u = b.units[i];
                Assert.AreEqual(i, u.idx, where + ": unit index");
                Assert.IsFalse(float.IsNaN(u.hp) || float.IsInfinity(u.hp), where + ": " + u.name + " has hp " + u.hp);
                Assert.GreaterOrEqual(u.hp, 0f, where + ": " + u.name + " has negative hp");
                Assert.LessOrEqual(u.hp, u.maxHp * 1.0001f + 0.01f, where + ": " + u.name + " has more hp than its maximum");
                Assert.Greater(u.maxHp, 0f, where + ": " + u.name + " has no maximum hp");
                for (int k = 0; k < u.st.Count; k++) Assert.IsNotNull(AbilityData.Status(u.st[k].id), where + ": unknown status " + u.st[k].id);
            }
            Assert.LessOrEqual(b.round, b.maxRounds + 1, where + ": past the round limit");
        }

        /// <summary>Plays a battle to the end with the AI on both sides, checking the rules at every step.</summary>
        static void Drive(Battle b, string label)
        {
            int steps = 0;
            CheckUnits(b, label + " at the start");
            while (!b.over)
            {
                var f = b.Next();
                if (f == null) break;
                Assert.IsTrue(f.Alive, label + ": " + f.name + " was given a turn while dead or gone");
                Assert.AreSame(f, b.Current);
                int from = b.events.Count;
                b.AutoAct(f);
                for (int i = from; i < b.events.Count; i++)
                    if (b.events[i].type == "use") Assert.AreEqual(f.idx, b.events[i].src, label + ": somebody else acted during " + f.name + "'s turn");
                CheckUnits(b, label + " step " + steps);
                Assert.Less(++steps, 20000, label + ": the battle never ended");
            }
            Assert.IsTrue(b.over, label + ": not over");
            Assert.IsNull(b.Next(), "a finished battle hands out no more turns");
            Assert.That(b.winner == 0 || b.winner == 1, label + ": no winner recorded");
            Assert.AreEqual("end", b.events[b.events.Count - 1].type, label + ": the log must finish with the result");
            if (b.winner == 0) Assert.AreEqual(0, b.AliveCount(1), label + ": won with enemies standing");
            else if (!b.timedOut) Assert.AreEqual(0, b.Side(0).FindAll(u => !u.structure || true).Count, label + ": lost with defenders standing");
            if (b.timedOut) Assert.AreEqual(b.maxRounds + 1, b.round, label + ": a time-out happens exactly at the round limit");
        }

        static List<string> Squad(Game g, int n = 4) { return g.BestSquad(n); }

        static void MakeEnemiesFeeble(Battle b)
        {
            foreach (var u in b.units) if (u.side == 1) { u.maxHp = 1; u.hp = 1; u.atk = 0.01f; u.evade = 0; }
            foreach (var w in b.waves) foreach (var u in w) { u.maxHp = 1; u.hp = 1; u.atk = 0.01f; u.evade = 0; }
        }

        static void MakeSquadFeeble(Battle b)
        {
            foreach (var u in b.units) if (u.side == 0) { u.maxHp = 1; u.hp = 1; u.atk = 0.01f; u.evade = 0; u.abilities.Clear(); u.abilities.Add("strike"); u.mods = new ModBag(); }
            foreach (var u in b.units) if (u.side == 1) { u.atk = Math.Max(u.atk, 500f); u.crit = 0; }
        }

        static void MakeEveryoneImmortal(Battle b)
        {
            foreach (var u in b.units) { u.maxHp = 1e7f; u.hp = 1e7f; }
            foreach (var w in b.waves) foreach (var u in w) { u.maxHp = 1e7f; u.hp = 1e7f; }
        }

        static ExtinctionDef ForceExtinction(Game g, string modifier)
        {
            g.S.day.survivalDay = g.NextExtinctionDay();
            var src = g.NextExtinction();
            var def = new ExtinctionDef { day = src.day, name = src.name, intro = src.intro, modifier = modifier, level = src.level, faction = src.faction, specimen = src.specimen };
            def.waves.AddRange(src.waves);
            foreach (var kv in src.reward) def.reward[kv.Key] = kv.Value;
            TestKit.SetField(g, "cachedExt", def);
            TestKit.SetField(g, "cachedExtDay", g.NextExtinctionDay());
            Assert.IsTrue(g.ExtinctionDue());
            return def;
        }

        static Fighter Dummy(string name, int side, int row = 0, float hp = 400, float atk = 30)
        {
            var f = new Fighter { name = name, side = side, row = row, maxHp = hp, hp = hp, atk = atk, def = 5, spd = 10, wits = 5, healPow = 20, kind = side == 0 ? "human" : "beast" };
            f.abilities.Add("strike");
            return f;
        }

        // ------------------------------------------------------------------ determinism

        [TestCase(1u)]
        [TestCase(77u)]
        [TestCase(4242u)]
        public void SameSeedAndInputs_GiveTheSameEventLog(uint seed)
        {
            var a = World(seed); var b = World(seed);
            Assert.AreEqual(TestKit.Json(a.S), TestKit.Json(b.S), "the two worlds must start identical");
            var ba = a.g.StartBattle("patrol", "", Squad(a.g));
            var bb = b.g.StartBattle("patrol", "", Squad(b.g));
            Assert.IsNotNull(ba, "patrol could not start: " + a.g.PatrolBlocker());
            ba.Run(true); bb.Run(true);
            Assert.IsTrue(ba.over);
            Assert.Greater(ba.events.Count, 10);
            Assert.AreEqual(Log(ba), Log(bb));
            Assert.AreEqual(ba.winner, bb.winner);
            a.g.FinishBattle(); b.g.FinishBattle();
            Assert.AreEqual("", TestKit.Diff(TestKit.Json(a.S), TestKit.Json(b.S)));
        }

        [Test]
        public void DifferentSeeds_GiveDifferentFights()
        {
            var logs = new HashSet<string>();
            for (uint s = 1; s <= 6; s++)
            {
                var g = World(9).g;
                var b = g.StartBattle("patrol", "", Squad(g));
                // Same world, same squad, same enemies: only the battle seed differs.
                var again = new Battle(s) { kind = "patrol" };
                foreach (var u in b.units) again.Add(u.side == 0 ? g.ToFighter(u.refId) : g.EnemyFighter(u.defId, u.level));
                again.Begin(); again.Run(true);
                logs.Add(Log(again));
            }
            Assert.Greater(logs.Count, 3, "the seed barely matters");
        }

        [TestCase(5u, "patrol", "balanced")]
        [TestCase(6u, "patrol", "aggressive")]
        [TestCase(7u, "patrol", "defensive")]
        [TestCase(8u, "extinction", "balanced")]
        [TestCase(9u, "extinction", "aggressive")]
        public void AutoResolve_IsExactlyAnInteractiveFightPlayedByTheSameAi(uint seed, string kind, string doctrine)
        {
            var a = World(seed); var b = World(seed);
            if (kind == "extinction") { ForceExtinction(a.g, ""); ForceExtinction(b.g, ""); }
            int max = a.g.SquadMax(kind);
            var ba = a.g.StartBattle(kind, "", Squad(a.g, max));
            var bb = b.g.StartBattle(kind, "", Squad(b.g, max));
            Assert.IsNotNull(ba); Assert.IsNotNull(bb);

            var oa = a.g.AutoResolve(doctrine);

            bb.doctrine = doctrine;
            int orders = 0;
            for (int guard = 0; guard < 5000 && !bb.over; guard++)
            {
                var f = bb.Run(false);                  // stops whenever one of ours needs orders
                if (f == null) break;
                Assert.AreEqual(0, f.side); Assert.IsFalse(f.structure);
                Assert.Greater(bb.Options(f).Count, 0, f.name + " has nothing to do");
                bb.AutoAct(f); orders++;
            }
            Assert.IsTrue(bb.over);
            Assert.Greater(orders, 0);
            string logB = Log(bb);
            var ob = b.g.FinishBattle();

            Assert.AreEqual(Log(ba), logB, "the instant result and the played-out fight diverged");
            Assert.AreEqual(oa.won, ob.won); Assert.AreEqual(oa.headline, ob.headline); Assert.AreEqual(oa.rounds, ob.rounds);
            CollectionAssert.AreEqual(oa.lines, ob.lines);
            CollectionAssert.AreEquivalent(oa.loot, ob.loot);
            CollectionAssert.AreEquivalent(oa.xp, ob.xp);
            CollectionAssert.AreEqual(oa.injured, ob.injured);
            Assert.AreEqual("", TestKit.Diff(TestKit.Json(a.S), TestKit.Json(b.S)));
        }

        // ------------------------------------------------------------------ the rules, at every step of many fights

        [Test]
        public void ManyRandomFights_ObeyTheRules()
        {
            var g = World(21).g;
            var refs = new List<string>();
            foreach (var h in g.S.humans) refs.Add(Game.Ref(h));
            foreach (var a in g.S.aliens) refs.Add(Game.Ref(a));
            foreach (var r in g.S.robots) refs.Add(Game.Ref(r));
            string[] modifiers = { "", "sabotage", "tunnels", "airraid", "regenerate", "blackout", "swarm" };
            string[] hazards = { "", "dark", "open", "rad", "tox", "void", "ai" };
            string[] doctrines = { "balanced", "aggressive", "defensive" };
            var rng = new Rng(2024);
            int wins = 0, losses = 0, timeouts = 0;
            for (int n = 0; n < 220; n++)
            {
                var b = new Battle(rng.NextU()) { kind = "patrol", modifier = modifiers[rng.Range(0, modifiers.Length)], hazard = hazards[rng.Range(0, hazards.Length)], doctrine = doctrines[rng.Range(0, 3)] };
                int mine = rng.Range(1, 7), theirs = rng.Range(1, 6), level = rng.Range(1, 25);
                var used = new HashSet<string>();
                for (int i = 0; i < mine; i++) { string u = refs[rng.Range(0, refs.Count)]; if (used.Add(u)) b.Add(g.ToFighter(u)); }
                if (rng.Chance(0.3f)) foreach (var room in g.DefenceRooms()) { var sf = g.StructureFighter(room); if (sf != null) b.Add(sf); }
                for (int i = 0; i < theirs; i++) b.Add(g.EnemyFighter(WorldData.Enemies[rng.Range(0, WorldData.Enemies.Count)].id, level));
                int waves = rng.Range(0, 3);
                for (int w = 0; w < waves; w++)
                {
                    var wave = new List<Fighter>();
                    for (int i = rng.Range(1, 4); i > 0; i--) wave.Add(g.EnemyFighter(WorldData.Enemies[rng.Range(0, WorldData.Enemies.Count)].id, level));
                    b.AddWave(wave);
                }
                if (rng.Chance(0.2f)) b.maxRounds = rng.Range(1, 6);
                b.Begin();
                Drive(b, "fight " + n);
                if (b.winner == 0) wins++; else if (b.timedOut) timeouts++; else losses++;
                Assert.AreEqual(1 + waves, b.totalWaves);
                if (b.winner == 0) Assert.AreEqual(b.totalWaves, b.wave, "fight " + n + ": won before the last wave arrived");
            }
            Assert.Greater(wins, 20); Assert.Greater(losses, 20); Assert.Greater(timeouts, 0);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void APoisonTickThatKills_ThenIsRevived_DoesNotTickTheClearedStatuses(bool byMedic)
        {
            // Regression: a damage-over-time tick that dropped a unit to 0 called OnDeath, whose revive (the unit's
            // own "Back In A Minute", or a medic's) clears every status; the tick loop then went on indexing the
            // emptied list and threw, on every Tick of the game when it happened inside an expedition encounter.
            var b = new Battle(5) { kind = "patrol" };
            var hero = Dummy("Hero", 0, 0, 100);
            hero.spd = 60; hero.hp = 1;
            if (!byMedic) hero.abilities.Add("illbeback");
            hero.st.Add(new StatusInst { id = "poison", turns = 3, val = 0.05f });
            hero.st.Add(new StatusInst { id = "burn", turns = 3, val = 0.05f });       // ticks first (the list is walked from the end) and kills
            b.Add(hero);
            if (byMedic) { var medic = Dummy("Medic", 0, 1); medic.spd = 1; medic.mods.Add("reviveally", 1f); b.Add(medic); }
            b.Add(Dummy("Foe", 1, 0, 400, 1));
            b.Begin();
            Fighter f = null;
            Assert.DoesNotThrow(() => f = b.Next());
            Assert.AreSame(hero, f, "the revived unit still takes its turn");
            Assert.IsTrue(hero.Alive);
            Assert.AreEqual(0, hero.st.Count, "the revive cleared the statuses");
            Assert.IsTrue(b.events.Exists(e => e.type == "revive" && e.dst == hero.idx));
            b.AutoAct(f);
            Drive(b, "after the revive");
        }

        [Test]
        public void EveryAbility_CanBeUsed_WithoutBreakingTheRules()
        {
            var seenSpecials = new HashSet<string>();
            foreach (var a in AbilityData.All)
            {
                Assert.IsFalse(string.IsNullOrEmpty(a.id));
                if (a.type == "passive") continue;
                for (uint seed = 1; seed <= 3; seed++)
                {
                    var b = new Battle(seed);
                    var user = Dummy("User", 0); user.abilities.Insert(0, a.id); user.hp = 200;
                    var friend = Dummy("Friend", 0, 1); friend.hp = 100; friend.kind = "robot";
                    b.Add(user); b.Add(friend);
                    b.Add(Dummy("Foe", 1)); b.Add(Dummy("Backfoe", 1, 1)); var bot = Dummy("Botfoe", 1); bot.kind = "robot"; b.Add(bot);
                    b.Begin();
                    Assert.IsTrue(b.CanUse(user, a), a.id + " should be ready on turn one");
                    var targets = b.Targets(user, a);
                    foreach (var t in targets) Assert.IsTrue(t.Alive);
                    int from = b.events.Count;
                    b.Act(user, a, targets.Count > 0 ? targets[0] : null);
                    bool used = false;
                    for (int i = from; i < b.events.Count; i++) if (b.events[i].type == "use" && b.events[i].ability == a.id && b.events[i].src == user.idx) used = true;
                    Assert.IsTrue(used, a.id + " was not used (the log has no 'use' entry for it)");
                    CheckUnits(b, a.id);
                    if (a.cd > 0) Assert.IsFalse(b.CanUse(user, a), a.id + " has a cooldown of " + a.cd + " but is ready again at once");
                    if (!b.over) Drive(b, a.id);
                    seenSpecials.Add(a.special ?? "");
                }
            }
            Assert.Greater(seenSpecials.Count, 5);
        }

        [Test]
        public void EveryEnemy_Species_Robot_AndClass_MakesAWorkingFighter()
        {
            var g = World(22).g;
            foreach (var e in WorldData.Enemies)
            {
                foreach (int lvl in new[] { 1, 10, 40 })
                {
                    var f = g.EnemyFighter(e.id, lvl);
                    Assert.IsNotNull(f, e.id);
                    Assert.AreEqual(1, f.side); Assert.Greater(f.maxHp, 0); Assert.Greater(f.atk, 0); Assert.Greater(f.spd, 0);
                    Assert.Greater(f.abilities.Count, 0, e.id + " has no abilities");
                    foreach (string ab in f.abilities) Assert.IsNotNull(AbilityData.Get(ab), e.id + " uses unknown ability " + ab);
                    Assert.IsNotEmpty(f.name);
                }
            }
            Assert.IsNull(g.EnemyFighter("no-such-thing", 3));
            foreach (var sp in SpeciesData.All)
            {
                var f = g.SpeciesFighter(sp.id, 5);
                Assert.IsNotNull(f, sp.id);
                Assert.Greater(f.abilities.Count, 0);
                foreach (string ab in f.abilities) Assert.IsNotNull(AbilityData.Get(ab), sp.id + " uses unknown ability " + ab);
            }
            var refs = new List<string>();
            foreach (var h in g.S.humans) refs.Add(Game.Ref(h));
            foreach (var a in g.S.aliens) refs.Add(Game.Ref(a));
            foreach (var r in g.S.robots) refs.Add(Game.Ref(r));
            foreach (string u in refs)
            {
                var f = g.ToFighter(u);
                Assert.IsNotNull(f, u);
                Assert.AreEqual(u, f.refId); Assert.AreEqual(0, f.side);
                Assert.Greater(f.maxHp, 0); Assert.Greater(f.hp, 0); Assert.LessOrEqual(f.hp, f.maxHp + 0.01f);
                Assert.Greater(f.abilities.Count, 0, u + " has no abilities");
                foreach (string ab in f.abilities) Assert.IsNotNull(AbilityData.Get(ab), u + " uses unknown ability " + ab);
                Assert.That(f.row == 0 || f.row == 1);
            }
            foreach (var room in g.DefenceRooms(99))
            {
                var f = g.StructureFighter(room);
                if (f == null) continue;
                Assert.IsTrue(f.structure); Assert.AreEqual(0, f.side);
                foreach (string ab in f.abilities) Assert.IsNotNull(AbilityData.Get(ab), room.def + " uses unknown ability " + ab);
            }
        }

        [Test]
        public void MeleeMustGoThroughTheFrontRow_UnlessItCanReach()
        {
            var b = new Battle(3);
            var me = Dummy("Me", 0);
            b.Add(me);
            var front = b.Add(Dummy("Front", 1, 0)); var back = b.Add(Dummy("Back", 1, 1));
            b.Begin();
            var strike = AbilityData.Get("strike");
            Assert.AreEqual("melee", strike.reach);
            CollectionAssert.AreEqual(new[] { front }, b.Targets(me, strike));
            AbilityDef ranged = null;
            foreach (var a in AbilityData.All) if (a.type == "attack" && a.reach == "ranged" && a.target == "one") { ranged = a; break; }
            Assert.IsNotNull(ranged);
            CollectionAssert.AreEquivalent(new[] { front, back }, b.Targets(me, ranged));
            me.flying = true;
            CollectionAssert.AreEquivalent(new[] { front, back }, b.Targets(me, strike), "flyers reach the back row");
            me.flying = false;
            front.hp = 0;
            CollectionAssert.AreEqual(new[] { back }, b.Targets(me, strike), "with the front row gone the back row is exposed");
        }

        // ------------------------------------------------------------------ extinction modifiers do what their text says

        [Test]
        public void ModifierText_MatchesTheMechanics()
        {
            foreach (string m in new[] { "sabotage", "tunnels", "airraid", "regenerate", "blackout", "swarm" })
            {
                Assert.IsNotEmpty(Game.ModifierName(m), m);
                Assert.IsNotEmpty(Game.ModifierDesc(m), m);
                Assert.AreNotEqual(Game.ModifierDesc(""), Game.ModifierDesc(m), m + " has no description of its own");
            }
            StringAssert.Contains("back row", Game.ModifierDesc("airraid"));
            StringAssert.Contains("third round", Game.ModifierDesc("airraid"));
            StringAssert.Contains("6%", Game.ModifierDesc("airraid"));
            StringAssert.Contains("slowed", Game.ModifierDesc("blackout"));
            StringAssert.DoesNotContain("accuracy", Game.ModifierDesc("blackout").ToLowerInvariant());
            StringAssert.DoesNotContain("miss", Game.ModifierDesc("blackout").ToLowerInvariant());

            // Air raid: exactly every third round, the defenders' back row only, 6% of maximum health each.
            var b = new Battle(5) { modifier = "airraid", maxRounds = 7 };
            var front = b.Add(Dummy("Front", 0, 0)); var back = b.Add(Dummy("Back", 0, 1)); var foe = b.Add(Dummy("Foe", 1, 0)); var foeBack = b.Add(Dummy("FoeBack", 1, 1));
            foreach (var u in b.units) { u.atk = 0.0001f; u.maxHp = 1000; u.hp = 1000; u.crit = 0; }
            b.Begin(); b.Run(true);
            Assert.IsTrue(b.timedOut);
            Assert.AreEqual(1000 - 2 * 60, back.hp, 3f, "two raids in seven rounds (rounds 3 and 6), 6% each");
            Assert.Greater(front.hp, 960f, "the front row is not bombed (it only takes the scratches of the melee)");
            Assert.Greater(foeBack.hp, 990f, "the attackers are not bombed");
            int raids = 0; foreach (var e in b.events) if (e.type == "text" && e.text.StartsWith("Air raid")) raids++;
            Assert.AreEqual(2, raids);

            // Regenerate: attackers only, 4% a round.
            b = new Battle(6) { modifier = "regenerate", maxRounds = 3 };
            var mine = b.Add(Dummy("Mine", 0)); var theirs = b.Add(Dummy("Theirs", 1));
            foreach (var u in b.units) { u.atk = 0.0001f; u.maxHp = 1000; u.hp = 500; u.crit = 0; }
            b.Begin(); b.Run(true);
            Assert.AreEqual(500 + 3 * 40, theirs.hp, 3f);
            Assert.LessOrEqual(mine.hp, 500f);

            // Blackout: the squad (not its structures, not the enemy) starts slowed for three turns.
            b = new Battle(7) { modifier = "blackout" };
            var h = b.Add(Dummy("Human", 0)); var turret = Dummy("Turret", 0, 1); turret.structure = true; turret.kind = "structure"; b.Add(turret); var en = b.Add(Dummy("Enemy", 1));
            b.Begin();
            Assert.IsTrue(h.Has("slow")); Assert.AreEqual(0.15f, h.Status("slow").val, 1e-6); Assert.AreEqual(3, h.Status("slow").turns);
            Assert.IsFalse(turret.Has("slow")); Assert.IsFalse(en.Has("slow"));

            // Tunnels: enemy melee reaches the back row; ours still does not.
            b = new Battle(8) { modifier = "tunnels" };
            var f0 = b.Add(Dummy("F0", 0, 0)); var f1 = b.Add(Dummy("F1", 0, 1)); var e0 = b.Add(Dummy("E0", 1, 0)); var e1 = b.Add(Dummy("E1", 1, 1));
            b.Begin();
            CollectionAssert.AreEquivalent(new[] { f0, f1 }, b.Targets(e0, AbilityData.Get("strike")));
            CollectionAssert.AreEqual(new[] { e0 }, b.Targets(f0, AbilityData.Get("strike")));
        }

        [Test]
        public void SabotageAndSwarm_ChangeTheBattlefieldAsDescribed()
        {
            var plain = World(30).g; ForceExtinction(plain, "");
            var sab = World(30).g; ForceExtinction(sab, "sabotage");
            var swarm = World(30).g; var ext = ForceExtinction(swarm, "swarm");
            var bp = plain.StartBattle("extinction", "", Squad(plain, plain.SquadMax("extinction")));
            var bs = sab.StartBattle("extinction", "", Squad(sab, sab.SquadMax("extinction")));
            var bw = swarm.StartBattle("extinction", "", Squad(swarm, swarm.SquadMax("extinction")));
            int structures = 0;
            foreach (var u in bp.units) if (u.structure) { structures++; Assert.AreEqual(u.maxHp, u.hp, 0.01f); }
            Assert.Greater(structures, 0, "the rich world has defences");
            float frac = Math.Max(0.4f, Math.Min(1f, 0.6f - sab.Mod("ai.sabotage")));
            foreach (var u in bs.units) if (u.structure) Assert.AreEqual(u.maxHp * frac, u.hp, 0.01f, "sabotaged structures start damaged");
            foreach (var u in bs.units) if (!u.structure && u.side == 0) Assert.Greater(u.hp, 0);
            int plainEnemies = bp.Side(1).Count, swarmEnemies = bw.Side(1).Count;
            Assert.AreEqual(plainEnemies + 1, swarmEnemies, "one extra attacker in the first wave");
            Assert.AreEqual(bp.waves.Count, bw.waves.Count);
            for (int i = 0; i < bp.waves.Count; i++) Assert.AreEqual(bp.waves[i].Count + 1, bw.waves[i].Count, "one extra attacker in wave " + (i + 2));
            Assert.AreEqual(ext.waves.Count, bw.totalWaves);
            Assert.AreEqual(B.maxRounds + 10 * ext.waves.Count, bw.maxRounds, "sieges get longer with every wave");
        }

        [TestCase("")]
        [TestCase("sabotage")]
        [TestCase("tunnels")]
        [TestCase("airraid")]
        [TestCase("regenerate")]
        [TestCase("blackout")]
        [TestCase("swarm")]
        public void AnExtinctionFight_WithEachModifier_RunsCleanly(string modifier)
        {
            var sim = World(31);
            var g = sim.g;
            ForceExtinction(g, modifier);
            var b = g.StartBattle("extinction", "", Squad(g, g.SquadMax("extinction")));
            Assert.IsNotNull(b);
            Assert.AreEqual(modifier, b.modifier);
            Drive(b, "extinction/" + modifier);
            var o = g.FinishBattle();
            Assert.IsNotNull(o);
            Assert.IsNotEmpty(o.headline);
            foreach (string line in o.lines) Assert.AreEqual("", TestKit.Unfilled(line), line);
            Assert.IsFalse(g.ExtinctionDue(), "the event has been dealt with either way");
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        // ------------------------------------------------------------------ fears (regression: "haz:" fears never fired)

        [Test]
        public void EveryFear_CanActuallyHappen()
        {
            foreach (var fear in HumanData.Fears)
            {
                if (fear.id == "none") { Assert.AreEqual("", fear.trigger); continue; }
                Assert.IsNotEmpty(fear.trigger, fear.id);
                string t = fear.trigger; string kind = t.Substring(0, t.IndexOf(':')), arg = t.Substring(t.IndexOf(':') + 1);
                bool possible = false;
                switch (kind)
                {
                    case "haz": foreach (var loc in WorldData.Locations) if (loc.hazard == arg) possible = true; break;
                    case "el": foreach (var e in WorldData.Enemies) if (e.element == arg) possible = true; foreach (var sp in SpeciesData.All) if (sp.element == arg) possible = true; break;
                    case "sp": foreach (var sp in SpeciesData.All) if (sp.id == arg) possible = true; foreach (var e in WorldData.Enemies) if (e.id == arg) possible = true; break;
                    case "kind": foreach (var e in WorldData.Enemies) if (e.kind == arg) possible = true; break;
                    case "gene": possible = GeneData.Get(arg) != null; break;
                    default: Assert.Fail("fear " + fear.id + " has a trigger nothing understands: " + t); break;
                }
                Assert.IsTrue(possible, "nothing in the game can trigger the fear '" + fear.name + "' (" + t + ")");
            }
        }

        static bool Afraid(string fearId, string hazard, string modifier, bool fearless = false)
        {
            var b = new Battle(1) { hazard = hazard, modifier = modifier };
            var h = Dummy("Nervous", 0); h.fear = fearId;
            if (fearless) h.mods.Add("fearless", 1);
            b.Add(h); b.Add(Dummy("Rat", 1));
            b.Begin();
            return h.Has("fear");
        }

        [Test]
        public void HazardFears_FireWhereTheHazardIs()
        {
            Assert.IsTrue(Afraid("dark", "dark", ""), "afraid of the dark, in the dark");
            Assert.IsFalse(Afraid("dark", "", ""));
            Assert.IsFalse(Afraid("dark", "open", ""));
            Assert.IsTrue(Afraid("dark", "", "blackout"), "a blackout is dark");
            Assert.IsTrue(Afraid("sky", "open", ""), "afraid of the open sky, under it");
            Assert.IsTrue(Afraid("sky", "", "airraid"), "an air raid comes from the sky");
            Assert.IsFalse(Afraid("sky", "dark", "blackout"));
            Assert.IsFalse(Afraid("dark", "dark", "", true), "the fearless are not afraid");
            Assert.IsFalse(Afraid("none", "dark", "blackout"));
            // The frightened fight worse.
            var b = new Battle(2) { hazard = "dark" };
            var brave = Dummy("Brave", 0); var scared = Dummy("Scared", 0); scared.fear = "dark";
            b.Add(brave); b.Add(scared); var foe = b.Add(Dummy("Foe", 1, 0, 100000));
            b.Begin();
            Assert.AreEqual(0.2f, scared.Status("fear").val, 1e-6);
            bool told = false; foreach (var e in b.events) if (e.type == "text" && e.text.Contains("afraid of the dark")) told = true;
            Assert.IsTrue(told, "the log should say why");
        }

        [Test]
        public void ExpeditionAndCaptureFights_HappenInTheLocationsHazard()
        {
            var sim = World(33);
            var g = sim.g;
            LocDef dark = null; foreach (var loc in WorldData.Locations) if (loc.hazard == "dark") dark = loc;
            Assert.IsNotNull(dark);
            var e = FakeReturn(g, dark.id, "capture", SpeciesData.All[0].id, 5);
            Assert.AreEqual("battle", g.ResolveDecision(e, 0, 1));
            Assert.AreEqual("dark", g.ActiveBattle.hazard);
            Assert.AreEqual("capture", g.ActiveBattle.kind);
            g.FinishBattle();

            // And a human with that phobia starts an encounter there rattled.
            var h = g.S.humans[0]; h.fear = "dark";
            foreach (var t in new List<string>(h.traits)) { var td = HumanData.Trait(t); if (td != null && td.mods.ContainsKey("fearless")) h.traits.Remove(t); }
            g.Touch();
            var b = new Battle(4) { hazard = dark.hazard };
            var f = b.Add(g.ToFighter(Game.Ref(h)));
            b.Add(g.EnemyFighter(dark.enemies[0], 1));
            b.Begin();
            if (f.mods.Get("fearless") <= 0) Assert.IsTrue(f.Has("fear"));
        }

        // ------------------------------------------------------------------ starting and finishing

        [Test]
        public void StartBattle_Blockers()
        {
            var sim = World(40);
            var g = sim.g;
            var squad = Squad(g);
            Assert.IsNull(g.SquadBlocker(squad, "patrol"));
            Assert.AreEqual("Choose at least one unit.", g.SquadBlocker(new List<string>(), "patrol"));
            Assert.AreEqual("Choose at least one unit.", g.SquadBlocker(null, "patrol"));
            var tooMany = g.BestSquad(g.SquadMax("patrol") + 1);
            Assert.AreEqual(g.SquadMax("patrol") + 1, tooMany.Count);
            Assert.AreEqual("Too many units.", g.SquadBlocker(tooMany, "patrol"));
            Assert.IsNull(g.StartBattle("patrol", "", tooMany));
            g.Injure(squad[0], 10);
            StringAssert.Contains("isn't available", g.SquadBlocker(squad, "patrol"));
            Assert.IsNull(g.StartBattle("patrol", "", squad));
            Assert.IsNull(g.S.battle);
            squad = Squad(g);
            Assert.IsNull(g.StartBattle("extinction", "", squad), "nothing to defend against yet");
            Assert.IsNull(g.StartBattle("nonsense", "", squad));
            Assert.IsNull(g.S.battle, "a battle that could not be built leaves nothing pending");
            Assert.IsNull(g.StartBattle("breach", "99999", squad));
            Assert.IsNull(g.S.battle);

            Assert.IsNotNull(g.StartBattle("patrol", "", squad));
            // One at a time: a second battle cannot replace (and so dodge) the first.
            var pending = g.S.battle;
            Assert.IsNull(g.StartBattle("tutorial", "", squad));
            Assert.AreSame(pending, g.S.battle);
            var o = g.AutoResolve();
            Assert.IsNotNull(o);
            Assert.IsNull(g.S.battle); Assert.IsNull(g.ActiveBattle);
            Assert.AreSame(o, g.LastOutcome);
            Assert.IsNotNull(g.PatrolBlocker(), "the patrol has a cooldown");
            Assert.IsNull(g.StartBattle("patrol", "", Squad(g)));
            Assert.IsNull(g.FinishBattle(), "nothing to finish");
            Assert.IsNull(g.AutoResolve());

            var bare = TestKit.Open(41).g;
            Assert.AreEqual("Build a Security Office.", bare.PatrolBlocker());
        }

        [Test]
        public void WinningAPatrol_PaysTheReward_AndStartsTheCooldown()
        {
            var sim = World(42);
            var g = sim.g;
            var p = g.CurrentPatrol();
            Assert.IsNotEmpty(p.title); Assert.IsNotEmpty(p.desc); Assert.Greater(p.enemies.Count, 1);
            foreach (string id in p.enemies) Assert.IsNotNull(WorldData.Enemy(id), id);
            var squad = Squad(g);
            foreach (var kv in p.reward) g.S.res[kv.Key] = 100;
            var levels = new Dictionary<string, int>(); foreach (string u in squad) levels[u] = g.UnitLevel(u);
            var b = g.StartBattle("patrol", "", squad);
            Assert.AreEqual(p.enemies.Count, b.Side(1).Count);
            Assert.AreEqual(p.title, b.title);
            MakeEnemiesFeeble(b);
            b.Run(true);
            var o = g.FinishBattle();
            Assert.IsTrue(o.won); Assert.IsFalse(o.retreated); Assert.IsFalse(o.timedOut);
            Assert.AreEqual("Patrol Defeated", o.headline);
            foreach (var kv in p.reward)
            {
                Assert.AreEqual(Math.Round(kv.Value * (1 + 0.15 * b.lootBonus)), o.loot[kv.Key], 1e-9);
                Assert.AreEqual(100 + o.loot[kv.Key], g.Res(kv.Key), 1e-6, kv.Key);
            }
            Assert.AreEqual(squad.Count, o.xp.Count);
            foreach (string u in squad) { Assert.Greater(o.xp[u], 0); Assert.IsTrue(g.UnitReady(u), g.UnitName(u) + " should be free again"); }
            Assert.AreEqual(0, o.injured.Count);
            Assert.AreEqual(1, g.Stat("patrols.won"), 1e-9); Assert.AreEqual(1, g.Stat("battles.won"), 1e-9);
            Assert.IsTrue(g.OnCooldown("patrol"));
            Assert.IsNotEmpty(o.mvp);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [Test]
        public void LosingAFight_InjuresTheFallen_ButNobodyIsDeleted()
        {
            foreach (string mode in new[] { "standard", "hardcore" })
            {
                var sim = World(43, mode);
                var g = sim.g;
                var squad = Squad(g);
                int humans = g.S.humans.Count, aliens = g.S.aliens.Count, robots = g.S.robots.Count;
                g.S.res["scrap"] = 1000;
                var b = g.StartBattle("patrol", "", squad);
                MakeSquadFeeble(b);
                b.Run(true);
                Assert.AreEqual(1, b.winner); Assert.IsFalse(b.timedOut);
                var o = g.FinishBattle();
                Assert.IsFalse(o.won); Assert.IsFalse(o.retreated); Assert.IsFalse(o.timedOut);
                Assert.AreEqual("Driven Back", o.headline);
                CollectionAssert.AreEquivalent(squad, o.injured, "everyone who went down is injured");
                foreach (string u in squad)
                {
                    Assert.IsTrue(g.UnitExists(u), mode + ": " + u + " was deleted by a lost fight");
                    Assert.IsFalse(g.UnitReady(u));
                    Assert.Greater(o.xp[u], 0, "even a defeat teaches something");
                }
                Assert.AreEqual(humans, g.S.humans.Count); Assert.AreEqual(aliens, g.S.aliens.Count); Assert.AreEqual(robots, g.S.robots.Count);
                Assert.Less(g.Res("scrap"), 1000, "the patrol takes some scrap");
                Assert.GreaterOrEqual(g.Res("scrap"), 0);
                Assert.IsFalse(g.S.runOver, "a lost patrol never ends a run");
                // Injuries heal with time.
                sim.Jump(6 * 3600);
                foreach (string u in squad) Assert.IsTrue(g.UnitReady(u), mode + ": " + g.UnitName(u) + " never recovered");
                Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
            }
        }

        [Test]
        public void Retreating_IsADefeatWithoutInjuries()
        {
            var sim = World(44);
            var g = sim.g;
            var squad = Squad(g);
            g.S.res["scrap"] = 1000;
            var b = g.StartBattle("patrol", "", squad);
            var f = b.Run(false);
            Assert.IsNotNull(f);
            b.Retreat();
            Assert.IsTrue(b.over); Assert.IsTrue(b.withdrew); Assert.AreEqual(1, b.winner);
            b.Retreat();    // harmless when already over
            var o = g.FinishBattle();
            Assert.IsTrue(o.retreated); Assert.IsFalse(o.won); Assert.IsFalse(o.timedOut);
            Assert.AreEqual("Tactical Withdrawal", o.headline);
            Assert.AreEqual(0, o.injured.Count);
            foreach (string u in squad) Assert.IsTrue(g.UnitReady(u));
            Assert.Less(g.Res("scrap"), 1000);
        }

        // ------------------------------------------------------------------ running out of rounds (regression: reported as a retreat)

        [Test]
        public void APatrolThatRunsOutOfRounds_IsAStandOff_NotARetreat()
        {
            var sim = World(45);
            var g = sim.g;
            g.S.res["scrap"] = 1000;
            var b = g.StartBattle("patrol", "", Squad(g));
            MakeEveryoneImmortal(b);
            b.Run(true);
            Assert.IsTrue(b.over); Assert.IsTrue(b.timedOut); Assert.IsFalse(b.withdrew);
            Assert.AreEqual(b.maxRounds + 1, b.round);
            bool said = false; foreach (var e in b.events) if (e.type == "text" && e.text.Contains("Neither side")) said = true;
            Assert.IsTrue(said);
            foreach (var e in b.events) Assert.IsFalse(e.text.Contains("withdrawal"), "nobody withdrew");
            var o = g.FinishBattle();
            Assert.IsFalse(o.won); Assert.IsFalse(o.retreated); Assert.IsTrue(o.timedOut);
            Assert.AreEqual("Stand-Off", o.headline);
            Assert.AreEqual(1000, g.Res("scrap"), 1e-9, "a stand-off costs nothing");
            Assert.AreEqual(0, o.loot.Count);
            Assert.AreEqual(0, o.injured.Count);
            foreach (string line in o.lines) { StringAssert.DoesNotContain("withdr", line.ToLowerInvariant()); StringAssert.DoesNotContain("retreat", line.ToLowerInvariant()); }
            Assert.AreEqual(1, g.Stat("patrols.fought"), 1e-9); Assert.AreEqual(0, g.Stat("patrols.won"), 1e-9);
        }

        [TestCase("standard")]
        [TestCase("hardcore")]
        public void AnExtinctionThatRunsOutOfRounds_IsHeld_NotLost(string mode)
        {
            var sim = World(46, mode);
            var g = sim.g;
            ForceExtinction(g, "");
            var before = new Dictionary<string, double>(g.S.res);
            int day = g.NextExtinctionDay();
            var b = g.StartBattle("extinction", "", Squad(g, g.SquadMax("extinction")));
            MakeEveryoneImmortal(b);
            b.Run(true);
            Assert.IsTrue(b.timedOut);
            var o = g.FinishBattle();
            Assert.IsFalse(o.won); Assert.IsTrue(o.timedOut); Assert.IsFalse(o.retreated);
            Assert.AreEqual("THE LINE HELD", o.headline);
            Assert.IsFalse(g.S.runOver, "holding the line never ends a Hardcore run");
            foreach (var kv in before) Assert.GreaterOrEqual(g.Res(kv.Key), kv.Value - 1e-6, kv.Key + " was looted after a draw");
            foreach (var room in g.S.facility.rooms) Assert.AreNotEqual("damaged", room.state, "no wreckage after a draw");
            Assert.AreEqual(day, g.S.day.lastExtinctionDay);
            Assert.AreEqual(0, g.S.day.extinctionsSurvived); Assert.AreEqual(0, g.S.day.extinctionsFailed);
            Assert.AreEqual(1, g.Stat("extinctions.held"), 1e-9);
            Assert.IsFalse(g.ExtinctionDue());
            Assert.AreEqual(0, o.loot.Count, "and nothing is won either");
        }

        [Test]
        public void Extinction_Won_Lost_AndLostInHardcore()
        {
            // Won.
            var sim = World(47);
            var g = sim.g;
            var ext = ForceExtinction(g, "");
            foreach (var kv in ext.reward) g.S.res[kv.Key] = 10;
            var b = g.StartBattle("extinction", "", Squad(g, g.SquadMax("extinction")));
            MakeEnemiesFeeble(b);
            b.Run(true);
            var o = g.FinishBattle();
            Assert.IsTrue(o.won); Assert.AreEqual("EXTINCTION AVERTED", o.headline);
            foreach (var kv in ext.reward) Assert.GreaterOrEqual(g.Res(kv.Key), 10 + kv.Value - 1e-6, kv.Key);
            Assert.AreEqual(1, g.S.day.extinctionsSurvived);
            Assert.IsTrue(g.S.day.extinctionWon);
            Assert.AreEqual(B.extinctionEvery, g.DaysToExtinction());

            // Lost in standard: looted and damaged, never deleted.
            sim = World(48); g = sim.g;
            ForceExtinction(g, "");
            int people = g.S.humans.Count, aliens = g.S.aliens.Count, rooms = g.S.facility.rooms.Count;
            g.S.res["food"] = 1000;
            b = g.StartBattle("extinction", "", Squad(g, g.SquadMax("extinction")));
            MakeSquadFeeble(b);
            b.Run(true);
            Assert.IsFalse(b.timedOut);
            o = g.FinishBattle();
            Assert.IsFalse(o.won); Assert.AreEqual("OVERRUN (BUT STILL HERE)", o.headline);
            Assert.IsFalse(g.S.runOver);
            Assert.AreEqual(people, g.S.humans.Count); Assert.AreEqual(aliens, g.S.aliens.Count); Assert.AreEqual(rooms, g.S.facility.rooms.Count);
            Assert.Less(g.Res("food"), 1000); Assert.GreaterOrEqual(g.Res("food"), 1000 * (1 - 0.6) - 1);
            int damaged = 0; foreach (var room in g.S.facility.rooms) { if (room.state == "damaged") damaged++; if (room.def == "command" || room.def == "quarters") Assert.AreNotEqual("damaged", room.state); }
            Assert.Greater(damaged, 0);
            Assert.AreEqual(1, g.S.day.extinctionsFailed);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));

            // Lost in hardcore: the run ends.
            sim = World(49, "hardcore"); g = sim.g;
            ForceExtinction(g, "");
            b = g.StartBattle("extinction", "", Squad(g, g.SquadMax("extinction")));
            MakeSquadFeeble(b);
            b.Run(true);
            o = g.FinishBattle();
            Assert.AreEqual("THE FACILITY HAS FALLEN", o.headline);
            Assert.IsTrue(g.S.runOver);
            Assert.IsFalse(g.ExtinctionDue());
        }

        // ------------------------------------------------------------------ interrupted battles

        [Test]
        public void AnInterruptedBattle_SurvivesAReload_AndRestartsFromTheSameSeed()
        {
            var sim = World(50);
            var g = sim.g;
            var b = g.StartBattle("patrol", "", Squad(g));
            var first = b.Run(false);
            Assert.IsNotNull(first);
            var copy = TestKit.SaveAndReload(sim);
            Assert.IsNotNull(copy.S.battle, "the pending battle must be saved");
            Assert.IsNull(copy.g.ActiveBattle);
            var resumed = copy.g.ResumeBattle();
            Assert.IsNotNull(resumed);
            Assert.AreSame(resumed, copy.g.ResumeBattle(), "resuming twice gives the same fight");
            // Same seed, same line-up: played by the same AI it goes the same way as the original would have.
            var fresh = new Battle(g.S.battle.seed);    // sanity: the seed is what was saved
            Assert.AreEqual(g.S.battle.seed, copy.S.battle.seed);
            resumed.Run(true);
            var twin = World(50);
            var tb = twin.g.StartBattle("patrol", "", Squad(twin.g));
            tb.Run(true);
            Assert.AreEqual(Log(tb), Log(resumed));
            Assert.IsNotNull(fresh);
        }

        [Test]
        public void QuittingMidBattle_IsNotAWayOut()
        {
            // Regression: FinishBattle on a reloaded game used to forget the pending battle (dodging an Extinction Event).
            var sim = World(51);
            var g = sim.g;
            ForceExtinction(g, "");
            int day = g.NextExtinctionDay();
            g.StartBattle("extinction", "", Squad(g, g.SquadMax("extinction")));
            var copy = TestKit.SaveAndReload(sim);
            ForceExtinction(copy.g, "");
            Assert.IsNotNull(copy.S.battle);
            var o = copy.g.FinishBattle();
            Assert.IsNotNull(o, "the pending battle was silently dropped");
            Assert.IsFalse(o.won); Assert.IsTrue(o.retreated);
            Assert.AreEqual(day, copy.S.day.lastExtinctionDay, "abandoning the defence counts as losing it");
            Assert.AreEqual(1, copy.S.day.extinctionsFailed);
            Assert.IsNull(copy.S.battle);
        }

        [Test]
        public void APendingBattle_WhoseSquadHasGone_IsDropped()
        {
            var sim = World(52);
            var g = sim.g;
            var robots = new List<string>(); foreach (var r in g.S.robots) robots.Add(Game.Ref(r));
            var squad = robots.GetRange(0, Math.Min(2, robots.Count));
            Assert.IsNotNull(g.StartBattle("patrol", "", squad));
            var copy = TestKit.SaveAndReload(sim);
            copy.S.robots.Clear();
            Assert.IsNull(copy.g.ResumeBattle());
            Assert.IsNull(copy.S.battle);
        }

        // ------------------------------------------------------------------ recapture and the tutorial fight

        [Test]
        public void RecapturingALooseSpecimen()
        {
            var sim = World(53);
            var g = sim.g;
            var a = g.S.aliens[g.S.aliens.Count - 1];
            var squad = Squad(g);
            squad.Remove(Game.Ref(a));
            Assert.IsFalse(g.RecaptureBattle(a, squad), "it is not loose");
            g.Breach(a);
            Assert.IsFalse(g.RecaptureBattle(null, squad));
            Assert.IsTrue(g.RecaptureBattle(a, squad));
            var b = g.ActiveBattle;
            Assert.AreEqual("breach", b.kind);
            Assert.AreEqual(1, b.Side(1).Count);
            Assert.AreEqual(a.name, b.Side(1)[0].name);
            MakeEnemiesFeeble(b);
            b.Run(true);
            var o = g.FinishBattle();
            Assert.IsTrue(o.won); Assert.AreEqual("Specimen Recaptured", o.headline);
            Assert.AreEqual("", a.busy);
            Assert.IsNotNull(g.AlienById(a.id));

            g.Breach(a);
            Assert.IsTrue(g.RecaptureBattle(a, Squad(g)));
            MakeSquadFeeble(g.ActiveBattle);
            g.ActiveBattle.Run(true);
            o = g.FinishBattle();
            Assert.IsFalse(o.won);
            Assert.AreEqual("loose", a.busy, "it stays loose, and stays in the game");
            Assert.IsNotNull(g.AlienById(a.id));
        }

        [Test]
        public void ARecaptureWonAfterTheSpecimenWanderedHome_LeavesItsNewJobAlone()
        {
            // The player starts a recapture, leaves the fight pending, the specimen wanders home on its own and goes
            // into the genetics lab; winning the old fight afterwards must not free it from the tank.
            var sim = World(54);
            var g = sim.g;
            var a = g.S.aliens[g.S.aliens.Count - 1];
            var squad = Squad(g);
            squad.Remove(Game.Ref(a));
            g.Breach(a);
            Assert.IsTrue(g.RecaptureBattle(a, squad));
            a.looseUntil = g.S.clock;
            sim.Jump(60);
            Assert.AreEqual("", a.busy, "it wandered home by itself");
            CatalystDef c = null;
            foreach (var x in GeneData.Catalysts) if (x.instab > 0) { c = x; break; }
            g.S.stock[c.id] = 3; g.S.res["dna"] = 1000; a.instability = 0; a.injuredUntil = 0;
            var j = g.StartMutation(a, c.id);
            Assert.IsNotNull(j);
            MakeEnemiesFeeble(g.ActiveBattle);
            g.ActiveBattle.Run(true);
            Assert.IsNotNull(g.FinishBattle());
            Assert.AreEqual("job:" + j.id, a.busy, "still in the tank");
            Assert.IsFalse(g.ReleaseAlien(a));
            Assert.IsNull(g.StartMutation(a, c.id), "no second experiment on the same specimen");
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [Test]
        public void UnitsInAPendingFight_CannotBeReleasedScrappedOrMutated()
        {
            var sim = World(55);
            var g = sim.g;
            var a = g.S.aliens[0];
            var r = g.S.robots[0];
            a.busy = ""; a.injuredUntil = 0; a.favourite = false; a.instability = 0;
            r.busy = ""; r.favourite = false;
            var squad = new List<string> { Game.Ref(a), Game.Ref(r) };
            Assert.IsNotNull(g.StartBattle("patrol", "", squad));
            Assert.IsNotNull(g.ReleaseBlocker(a));
            Assert.IsFalse(g.ReleaseAlien(a), "ReleaseBlocker says no, so ReleaseAlien must too");
            Assert.IsNotNull(g.AlienById(a.id));
            Assert.IsNotNull(g.ScrapBlocker(r));
            Assert.IsFalse(g.ScrapRobot(r), "ScrapBlocker says no, so ScrapRobot must too");
            Assert.IsTrue(g.S.robots.Contains(r));
            CatalystDef c = null;
            foreach (var x in GeneData.Catalysts) if (x.instab > 0) { c = x; break; }
            g.S.stock[c.id] = 3; g.S.res["dna"] = 1000;
            StringAssert.Contains("isn't available", g.PreviewMutation(a, c.id).blocker);
            Assert.IsNull(g.StartMutation(a, c.id));
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
            g.AutoResolve();
            Assert.IsNull(g.S.battle);
            a.injuredUntil = 0;
            Assert.IsNull(g.ReleaseBlocker(a));
            Assert.IsTrue(g.ReleaseAlien(a), "free to go once the fight is over");
            Assert.IsNull(g.ScrapBlocker(r));
            Assert.IsTrue(g.ScrapRobot(r));
        }

        [Test]
        public void UnitsInAPendingFight_AreNeverCastInIncidents_OrSetLoose()
        {
            // Away-time incidents, chained events and instability breaches can all happen while a fight is paused.
            // None of them may pick a fighter: an incident could injure or kill one mid-battle, and a breach would
            // leave a specimen loose while it is still in the squad.
            var sim = World(56);
            var g = sim.g;
            var squad = Squad(g);
            Assert.IsNotNull(g.StartBattle("patrol", "", squad));
            Alien fighter = null;
            foreach (var r in squad) { var x = g.AlienRef(r); if (x != null) { fighter = x; break; } }
            Assert.IsNotNull(fighter, "the squad should include a specimen");
            fighter.instability = 100;
            g.Breach(fighter);
            Assert.AreEqual("", fighter.busy, "a specimen in a paused fight stays in its cell");

            int fired = 0;
            foreach (var e in ContentRegistry.Events)
            {
                var inc = g.FireEvent(e.id);
                if (inc == null) continue;
                fired++;
                foreach (var kv in inc.cast)
                    CollectionAssert.DoesNotContain(squad, kv.Value, e.id + " cast a unit that is in a paused fight as " + kv.Key);
            }
            Assert.Greater(fired, 20, "most incidents should still find someone else to happen to");
        }

        [Test]
        public void ARecaptureFightLeftPaused_DoesNotPullTheSpecimenOffAnExpedition()
        {
            // Regression: the Director steps away from a recapture fight, the specimen wanders home on its own and is
            // sent on an expedition; winning the paused fight then "returned it home" and wiped its expedition marker,
            // so it looked free (could be sent out twice, released or posted) while still in the expedition's squad.
            var sim = World(54);
            var g = sim.g;
            var a = g.S.aliens[g.S.aliens.Count - 1];
            var squad = Squad(g);
            squad.Remove(Game.Ref(a));
            g.Breach(a);
            Assert.AreEqual("loose", a.busy);
            Assert.IsTrue(g.RecaptureBattle(a, squad));
            var b = g.ActiveBattle;                                  // ...and the Director steps away from it
            a.looseUntil = g.S.clock;
            sim.Run(60, 10);
            Assert.AreEqual("", a.busy, "it came home by itself");
            Assert.IsNotNull(g.S.battle, "the fight is still waiting");
            LocDef easy = null; foreach (var l in WorldData.Locations) if (easy == null || l.danger < easy.danger) easy = l;
            g.HealUnit(Game.Ref(a));
            var e = g.SendExpedition(easy.id, new List<string> { Game.Ref(a) }, 0, "scavenge", "balanced");
            Assert.IsNotNull(e, "the specimen is home and free to go out");
            Assert.AreEqual("exp:" + e.id, a.busy);

            MakeEnemiesFeeble(b);
            b.Run(true);
            var o = g.FinishBattle();
            Assert.IsTrue(o.won);
            Assert.AreEqual("exp:" + e.id, a.busy, "still out on the expedition");
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        // ------------------------------------------------------------------ capture rules

        /// <summary>A returned expedition with a single decision waiting, as the expedition system would leave it.</summary>
        internal static Expedition FakeReturn(Game g, string locId, string kind, string arg, uint seed, List<string> squad = null)
        {
            var e = new Expedition { id = g.NewId(), loc = locId, squad = squad ?? g.BestSquad(3), state = "back", seed = seed, start = g.S.clock - 60000, end = g.S.clock, report = new ExpReport { headline = "Test", claimed = true } };
            var d = new ExpDecision { kind = kind, arg = arg, seed = seed, text = "A decision." };
            d.options.Add("A"); d.options.Add("B"); d.options.Add("C");
            e.report.decisions.Add(d);
            g.S.expeditions.Add(e);
            return e;
        }

        [Test]
        public void CaptureChances_AreBounded_AndGrowWithNets()
        {
            Assert.AreEqual(0f, Game.CaptureAfterLossChance(0));
            Assert.AreEqual(0f, Game.CaptureAfterLossChance(-3));
            float last = 0;
            for (int n = 1; n < 10; n++)
            {
                float c = Game.CaptureAfterLossChance(n);
                Assert.GreaterOrEqual(c, last); Assert.LessOrEqual(c, 0.75f); Assert.Greater(c, 0f);
                last = c;
            }
            Assert.AreEqual(0.75f, last, 1e-6);
            var g = World(60).g;
            foreach (var sp in SpeciesData.All)
            {
                float c = g.NetChance(sp.id, null);
                Assert.GreaterOrEqual(c, 0.2f); Assert.LessOrEqual(c, 0.98f);
                Assert.GreaterOrEqual(g.NetChance(sp.id, g.BestSquad(4)), c - 1e-6, "a squad never makes the net worse");
            }
        }

        [Test]
        public void ThrowingANet_CostsANet_AndCatchesAtTheStatedRate()
        {
            var sim = World(61);
            var g = sim.g;
            string loc = WorldData.Locations[0].id;
            SpeciesDef rare = SpeciesData.All[0];
            foreach (var sp in SpeciesData.All) if (sp.rarity > rare.rarity) rare = sp;
            var squad = new List<string> { Game.Ref(g.S.robots[0]) };
            float chance = g.NetChance(rare.id, squad);
            double capturesBefore = g.Stat("captures"), failedBefore = g.Stat("captures.failed");   // e.g. the starter goblin
            Assert.Less(chance, 0.98f);
            const int N = 1500; int caught = 0;
            for (int i = 0; i < N; i++)
            {
                g.S.aliens.RemoveAll(x => x.origin != "test" && x.species == rare.id && x.level != -1 && g.S.aliens.Count > 20);
                var e = FakeReturn(g, loc, "capture", rare.id, Rng.Mix(6161, (uint)i), squad);
                g.S.stock["net"] = 1;
                int before = g.S.aliens.Count;
                string text = g.ResolveDecision(e, 0, 0);
                Assert.IsNotNull(text);
                Assert.AreEqual(0, g.Stock("net"), "one net per throw");
                Assert.IsTrue(e.report.decisions[0].resolved);
                Assert.AreEqual("done", e.state);
                if (g.S.aliens.Count > before)
                {
                    caught++;
                    var a = g.S.aliens[g.S.aliens.Count - 1];
                    Assert.AreEqual(rare.id, a.species);
                    StringAssert.StartsWith("Captured!", text);
                    g.S.aliens.Remove(a);
                }
                else Assert.AreEqual(before, g.S.aliens.Count);
                g.DismissExpedition(e);
            }
            Assert.AreEqual(chance, caught / (double)N, 4 * Math.Sqrt(chance * (1 - chance) / N) + 0.005);
            Assert.AreEqual(caught, g.Stat("captures") - capturesBefore, 1e-9);
            Assert.AreEqual(N - caught, g.Stat("captures.failed") - failedBefore, 1e-9);
        }

        [Test]
        public void CaptureDecision_Blockers_AndTheSafeOption()
        {
            var sim = World(62);
            var g = sim.g;
            string loc = WorldData.Locations[0].id;
            var e = FakeReturn(g, loc, "capture", SpeciesData.All[1].id, 9);
            g.S.stock["net"] = 0;
            Assert.AreEqual("No Containment Nets in stock.", g.DecisionBlocker(e, 0, 0));
            Assert.IsNull(g.ResolveDecision(e, 0, 0));
            Assert.AreEqual("Unknown decision.", g.DecisionBlocker(e, 4, 0));
            Assert.AreEqual("Unknown decision.", g.DecisionBlocker(null, 0, 0));
            foreach (string u in e.squad) g.Injure(u, 30);
            Assert.AreEqual("Nobody from the squad is fit to wrestle anything.", g.DecisionBlocker(e, 0, 1));
            // Containment full: neither the net nor the wrestling is offered, the sample always is.
            g.S.stock["net"] = 3;
            var cells = new List<Room>(); foreach (var room in g.S.facility.rooms) if (room.def == "contain") cells.Add(room);
            foreach (var room in cells) room.state = "building";
            g.Touch();
            Assert.AreEqual("No space in containment.", g.DecisionBlocker(e, 0, 0));
            Assert.AreEqual("No space in containment.", g.DecisionBlocker(e, 0, 1));
            Assert.IsNull(g.DecisionBlocker(e, 0, 2));
            g.S.res["dna"] = 0;
            int aliens = g.S.aliens.Count; double dna = g.Res("dna");
            string text = g.ResolveDecision(e, 0, 2);
            StringAssert.Contains("swab", text);
            Assert.AreEqual(aliens, g.S.aliens.Count);
            Assert.Greater(g.Res("dna"), dna);
            Assert.AreEqual(3, g.Stock("net"));
            Assert.AreEqual("Already decided.", g.DecisionBlocker(e, 0, 2));
            Assert.IsNull(g.ResolveDecision(e, 0, 2), "a decision is taken once");
            Assert.AreEqual(1, g.Stat("decisions"), 1e-9);
        }

        [Test]
        public void WrestlingASpecimen_WinMeansCapture_LossMeansItEscapes()
        {
            var sim = World(63);
            var g = sim.g;
            string loc = WorldData.Locations[0].id;
            var sp = SpeciesData.All[2];

            var e = FakeReturn(g, loc, "capture", sp.id, 11);
            int aliens = g.S.aliens.Count;
            Assert.AreEqual("battle", g.ResolveDecision(e, 0, 1));
            Assert.IsFalse(e.report.decisions[0].resolved, "it resolves when the fight ends");
            var b = g.ActiveBattle;
            Assert.AreEqual(1, b.Side(1).Count); Assert.AreEqual(sp.id, b.Side(1)[0].defId);
            MakeEnemiesFeeble(b);
            b.Run(true);
            var o = g.FinishBattle();
            Assert.IsTrue(o.won); Assert.AreEqual("Specimen Captured", o.headline);
            Assert.AreEqual(aliens + 1, g.S.aliens.Count);
            var caught = g.AlienById(o.capturedAlienId);
            Assert.IsNotNull(caught); Assert.AreEqual(sp.id, caught.species);
            Assert.IsTrue(e.report.decisions[0].resolved);
            Assert.AreEqual("done", e.state);
            StringAssert.StartsWith("Captured!", e.report.decisions[0].outcome);

            // Lost without ever landing a net: it always gets away.
            for (uint s = 1; s <= 25; s++)
            {
                e = FakeReturn(g, loc, "capture", sp.id, s * 101);
                aliens = g.S.aliens.Count;
                Assert.AreEqual("battle", g.ResolveDecision(e, 0, 1));
                MakeSquadFeeble(g.ActiveBattle);
                g.ActiveBattle.Run(true);
                Assert.AreEqual(0, g.ActiveBattle.captureBonus);
                o = g.FinishBattle();
                Assert.IsFalse(o.won); Assert.AreEqual("It Got Away", o.headline); Assert.AreEqual(-1, o.capturedAlienId);
                Assert.AreEqual(aliens, g.S.aliens.Count);
                Assert.IsTrue(e.report.decisions[0].resolved);
                foreach (string u in e.squad) { var h = g.HumanRef(u); if (h != null) h.injuredUntil = 0; var al = g.AlienRef(u); if (al != null) al.injuredUntil = 0; var r = g.RobotRef(u); if (r != null) r.injuredUntil = 0; }
            }
        }

        [Test]
        public void AWrestlingMatchInProgress_LocksTheOtherOptions_SoTheSpecimenIsNotPaidTwice()
        {
            // Regression: "Step Away" from the capture fight, take the sample (or throw a net) from the report, then go
            // back and win the fight: the decision paid DNA (or a specimen) and then a second specimen.
            var g = World(64).g;
            string loc = WorldData.Locations[0].id;
            var sp = SpeciesData.All[2];
            var e = FakeReturn(g, loc, "capture", sp.id, 12);
            g.S.stock["net"] = 3;
            Assert.AreEqual("battle", g.ResolveDecision(e, 0, 1));
            for (int opt = 0; opt < 3; opt++) Assert.IsNotNull(g.DecisionBlocker(e, 0, opt), "option " + opt + " while the fight is on");
            double dna = g.Res("dna"); int aliens = g.S.aliens.Count;
            Assert.IsNull(g.ResolveDecision(e, 0, 2)); Assert.IsNull(g.ResolveDecision(e, 0, 0));
            Assert.AreEqual(dna, g.Res("dna"), 1e-9); Assert.AreEqual(3, g.Stock("net"));
            Assert.IsFalse(e.report.decisions[0].resolved);
            MakeEnemiesFeeble(g.ActiveBattle); g.ActiveBattle.Run(true);
            var o = g.FinishBattle();
            Assert.IsTrue(o.won); Assert.AreEqual(aliens + 1, g.S.aliens.Count);
            Assert.IsTrue(e.report.decisions[0].resolved);

            // A decision already settled behind the fight's back (as an older build allowed) is not paid again by it.
            var e2 = FakeReturn(g, loc, "capture", sp.id, 13);
            Assert.AreEqual("battle", g.ResolveDecision(e2, 0, 1));
            e2.report.decisions[0].resolved = true; e2.report.decisions[0].outcome = "Sampled.";
            MakeEnemiesFeeble(g.ActiveBattle); g.ActiveBattle.Run(true);
            aliens = g.S.aliens.Count;
            g.FinishBattle();
            Assert.AreEqual(aliens, g.S.aliens.Count);
            Assert.AreEqual("Sampled.", e2.report.decisions[0].outcome);
        }

        [Test]
        public void NetsLandedDuringALostFight_CanStillBringItHome()
        {
            // Regression: Battle.captureBonus was counted and never used.
            AbilityDef net = null;
            foreach (var a in AbilityData.All) if (a.special == "capturebonus") net = a;
            Assert.IsNotNull(net, "some ability nets the target");
            var pure = new Battle(1);
            var thrower = Dummy("Thrower", 0); thrower.abilities.Insert(0, net.id);
            pure.Add(thrower); var beast = pure.Add(Dummy("Beast", 1, 0, 100000));
            pure.Begin();
            pure.Act(thrower, net, beast);
            Assert.GreaterOrEqual(pure.captureBonus, 1, net.id + " did not count towards the capture");

            var sim = World(64);
            var g = sim.g;
            string loc = WorldData.Locations[0].id;
            var sp = SpeciesData.All[2];
            int got = 0; const int N = 120;
            for (uint s = 1; s <= N; s++)
            {
                var e = FakeReturn(g, loc, "capture", sp.id, Rng.Mix(64, s));
                int aliens = g.S.aliens.Count;
                Assert.AreEqual("battle", g.ResolveDecision(e, 0, 1));
                MakeSquadFeeble(g.ActiveBattle);
                g.ActiveBattle.Run(true);
                g.ActiveBattle.captureBonus = 2;            // two nets landed before the squad went down
                var o = g.FinishBattle();
                Assert.IsFalse(o.won);
                if (g.S.aliens.Count > aliens)
                {
                    got++;
                    Assert.AreEqual("Specimen Captured", o.headline);
                    Assert.AreEqual(g.S.aliens[g.S.aliens.Count - 1].id, o.capturedAlienId);
                    g.S.aliens.RemoveAt(g.S.aliens.Count - 1);
                }
                else Assert.AreEqual("It Got Away", o.headline);
                Assert.IsTrue(e.report.decisions[0].resolved);
                foreach (string u in e.squad) { var h = g.HumanRef(u); if (h != null) h.injuredUntil = 0; var al = g.AlienRef(u); if (al != null) al.injuredUntil = 0; var r = g.RobotRef(u); if (r != null) r.injuredUntil = 0; }
            }
            double p = Game.CaptureAfterLossChance(2);
            Assert.AreEqual(p, got / (double)N, 4 * Math.Sqrt(p * (1 - p) / N) + 0.01, "two nets should save the capture about " + p.ToString("P0") + " of the time");
        }

        [Test]
        public void SquadPower_GrowsWithTheSquad_AndBestSquadIsSensible()
        {
            var g = World(65).g;
            var all = g.BestSquad(6);
            Assert.AreEqual(6, all.Count);
            Assert.AreEqual(6, new HashSet<string>(all).Count, "nobody is picked twice");
            foreach (string u in all) Assert.IsTrue(g.UnitReady(u));
            float last = 0;
            for (int n = 1; n <= all.Count; n++)
            {
                float p = g.SquadPower(all.GetRange(0, n));
                Assert.Greater(p, last);
                last = p;
            }
            Assert.AreEqual(0f, g.SquadPower(new List<string>()));
            foreach (string u in g.BestSquad(6, false)) Assert.IsFalse(u.StartsWith("r"), "robots were excluded");
            g.Injure(all[0], 30);
            CollectionAssert.DoesNotContain(g.BestSquad(6), all[0]);
        }
    }
}
