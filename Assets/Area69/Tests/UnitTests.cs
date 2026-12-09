using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Area69.Tests
{
    /// <summary>People, specimens and robots as individuals: experience, classes, skills, injuries, equipment.</summary>
    [TestFixture]
    public class UnitTests
    {
        static Balance B { get { return Balance.Cur; } }

        static double Total(Game g) { double t = 0; foreach (var kv in g.S.res) t += kv.Value; return t; }

        // ------------------------------------------------------------------ experience

        [Test]
        public void TheXpCurve_IsStrictlyIncreasing_AndStartsAtTheBaseValue()
        {
            var g = TestKit.Open(1).g;
            Assert.AreEqual((int)Math.Round(B.xpBase), g.XpToNext(1));
            int max = Math.Max(B.humanMaxLevel, Math.Max(B.alienMaxLevel, B.robotMaxLevel));
            for (int lvl = 1; lvl < max; lvl++)
            {
                Assert.Greater(g.XpToNext(lvl), 0);
                Assert.Greater(g.XpToNext(lvl + 1), g.XpToNext(lvl), "level " + lvl);
            }
            Assert.AreEqual(g.XpToNext(1), g.XpToNext(0), "nonsense levels are treated as level one");
            Assert.AreEqual(g.XpToNext(1), g.XpToNext(-3));
        }

        [Test]
        public void Experience_LevelsAPersonUp_CarriesTheRemainder_AndGrantsSkillPoints()
        {
            var sim = TestKit.Open(2);
            var g = sim.g;
            var h = TestKit.AddHuman(g, 11);
            h.traits.Clear(); g.Touch();
            int need = g.XpToNext(1);
            Assert.AreEqual(0, g.GiveHumanXp(h, need - 1));
            Assert.AreEqual(1, h.level); Assert.AreEqual(need - 1, h.xp);
            Assert.AreEqual(1, g.GiveHumanXp(h, 6));
            Assert.AreEqual(2, h.level); Assert.AreEqual(5, h.xp);
            Assert.AreEqual(0, h.skillPts, "skill points start with the specialisation level");
            int big = g.XpToNext(2) + g.XpToNext(3) + g.XpToNext(4);
            Assert.AreEqual(3, g.GiveHumanXp(h, big));
            Assert.AreEqual(5, h.level);
            Assert.AreEqual(5 - B.classLevel + 1, h.skillPts);
            Assert.AreEqual(100, h.hp, "a level-up is a tonic");
            Assert.AreEqual(0, g.GiveHumanXp(h, 0));
            Assert.AreEqual(0, g.GiveHumanXp(h, -50));
            Assert.AreEqual(5, h.xp);
        }

        [Test]
        public void Levels_StopAtTheMaximum_ForEveryKindOfUnit()
        {
            var sim = TestKit.RichWorld(3);
            var g = sim.g;
            var h = g.S.humans[1]; var a = g.S.aliens[0]; var r = g.S.robots[0];
            g.GiveXp(Game.Ref(h), 50000000); g.GiveXp(Game.Ref(a), 50000000); g.GiveXp(Game.Ref(r), 50000000);
            Assert.AreEqual(B.humanMaxLevel, h.level);
            Assert.AreEqual(B.alienMaxLevel, a.level);
            Assert.AreEqual(B.robotMaxLevel, r.level);
            int xp = h.xp;
            Assert.AreEqual(0, g.GiveXp(Game.Ref(h), 1000));
            Assert.AreEqual(xp, h.xp);
            Assert.AreEqual(0, g.GiveXp("h999999", 100), "an unknown unit gains nothing and nothing breaks");
            Assert.AreEqual(0, g.GiveXp("nonsense", 100));
            for (int i = 0; i < 8; i++) { Assert.GreaterOrEqual(h.attrs[i], 1); Assert.LessOrEqual(h.attrs[i], 12); }
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [Test]
        public void KeithsIntelligence_IsAUniversalConstant()
        {
            var sim = TestKit.Open(4);
            var g = sim.g;
            Human keith = null;
            foreach (var h in g.S.humans) if (Game.IsKeith(h)) keith = h;
            Assert.IsNotNull(keith, "there is always a Keith");
            int iq = keith.attrs[(int)Attr.Int];
            g.GiveHumanXp(keith, 50000000);
            Assert.AreEqual(B.humanMaxLevel, keith.level);
            Assert.AreEqual(iq, keith.attrs[(int)Attr.Int]);
            Assert.AreEqual(B.humanMaxLevel, g.Stat("keith.level"), 1e-9);
        }

        [Test]
        public void WorkingAPost_EarnsExperience_AtTheStatedRate()
        {
            var sim = TestKit.Open(5);
            var g = sim.g;
            g.S.cooldowns["incident"] = long.MaxValue / 2;
            var worker = g.HumanById(g.RoomOfDef("hydro").staff[0]);
            worker.traits.Clear(); g.Touch();
            var idle = TestKit.AddHuman(g, 77);
            int before = worker.xp;
            sim.Run(40 * 60, 30);
            Assert.AreEqual(1, worker.level, "forty minutes of gardening is not a promotion");
            Assert.AreEqual(40 * B.workXpPerMin, worker.xp - before, 1.01);
            Assert.AreEqual(0, idle.xp, "nobody learns anything standing in a corridor");
        }

        [Test]
        public void SpecimenLevels_GrantSkillPoints_AtFourEightAndTwelve()
        {
            var sim = TestKit.Open(6);
            var g = sim.g;
            var a = TestKit.AddAlien(g, SpeciesData.All[0].id, 9);
            int pts = a.skillPts;
            g.GiveAlienXp(a, 50000000);
            Assert.AreEqual(B.alienMaxLevel, a.level);
            Assert.AreEqual(pts + 3, a.skillPts);
        }

        // ------------------------------------------------------------------ specialisations

        [Test]
        public void AClass_CanBeChosenOnce_FromLevelThree()
        {
            var sim = TestKit.Open(10);
            var g = sim.g;
            var h = TestKit.AddHuman(g, 21);
            Assert.IsFalse(g.CanChooseClass(h));
            Assert.IsFalse(g.ChooseClass(h, "soldier"));
            h.level = B.classLevel;
            Assert.IsTrue(g.CanChooseClass(h));
            Assert.IsFalse(g.ChooseClass(h, "wizard"));
            Assert.IsFalse(g.ChooseClass(h, "cyberop"), "Cyber Operative needs its research");
            var options = g.ClassOptions(h);
            Assert.IsFalse(options.Exists(c => c.id == "cyberop"));
            Assert.Greater(options.Count, 3);
            for (int i = 1; i < options.Count; i++) Assert.GreaterOrEqual(g.ClassFit(h, options[i - 1]), g.ClassFit(h, options[i]), "best fit first");
            Assert.IsTrue(g.ChooseClass(h, options[0].id));
            Assert.AreEqual(options[0].id, h.cls);
            Assert.IsFalse(g.CanChooseClass(h));
            Assert.IsFalse(g.ChooseClass(h, options[1].id), "one specialisation at a time");
        }

        [Test]
        public void EveryClass_CanBeChosen_AndItsSkillsLearntInOrder()
        {
            foreach (var cls in HumanData.Classes)
            {
                var sim = TestKit.Open(11);
                var g = sim.g;
                TestKit.ResearchAll(g);
                var h = TestKit.AddHuman(g, 31, B.classLevel);
                Assert.IsTrue(g.ChooseClass(h, cls.id), cls.id);
                Assert.AreEqual(0, cls.skills.Count % 3, cls.id + ": skills come in branches of three");
                h.skillPts = 0;
                Assert.AreEqual("No skill points.", g.SkillBlocker(h, cls.skills[0].id));
                h.skillPts = 50;
                Assert.AreEqual("Not part of this specialisation.", g.SkillBlocker(h, "no-such-skill"));
                for (int i = 0; i < cls.skills.Count; i++)
                {
                    var sk = cls.skills[i];
                    if (i % 3 > 0)
                    {
                        // The next step of a branch needs four more levels.
                        Assert.AreEqual("Needs level " + (B.classLevel + (i % 3) * 4) + ".", g.SkillBlocker(h, sk.id), cls.id + "/" + sk.id);
                        h.level = B.classLevel + (i % 3) * 4;
                    }
                    if (i % 3 == 0 && i + 1 < cls.skills.Count) StringAssert.StartsWith("Learn ", g.SkillBlocker(h, cls.skills[i + 1].id));
                    int pts = h.skillPts;
                    Assert.IsTrue(g.LearnSkill(h, sk.id), cls.id + "/" + sk.id + ": " + g.SkillBlocker(h, sk.id));
                    Assert.AreEqual(pts - 1, h.skillPts);
                    Assert.IsFalse(g.LearnSkill(h, sk.id), "a skill is learnt once");
                    if (i % 3 == 2) h.level = B.classLevel;
                }
                var stats = g.StatsOf(Game.Ref(h));
                Assert.Greater(stats.hp, 0); Assert.Greater(stats.atk, 0);
                Assert.IsFalse(float.IsNaN(stats.Power));
            }
        }

        [Test]
        public void Respec_RefundsEverySkillPoint_AndCostsVouchers()
        {
            var sim = TestKit.Open(12);
            var g = sim.g;
            var h = TestKit.AddHuman(g, 41, 12);
            Assert.IsFalse(g.Respec(h), "nothing to forget yet");
            var cls = HumanData.Classes[0];
            Assert.IsTrue(g.ChooseClass(h, cls.id));
            h.skillPts = 4;
            Assert.IsTrue(g.LearnSkill(h, cls.skills[0].id));
            Assert.IsTrue(g.LearnSkill(h, cls.skills[1].id));
            g.S.res["vouchers"] = 0;
            Assert.IsFalse(g.Respec(h));
            Assert.AreEqual(cls.id, h.cls);
            double price = g.RespecCost(h)["vouchers"];
            g.S.res["vouchers"] = price + 7;
            Assert.IsTrue(g.Respec(h));
            Assert.AreEqual(7, g.Res("vouchers"), 1e-9);
            Assert.AreEqual("", h.cls);
            Assert.AreEqual(0, h.skills.Count);
            Assert.AreEqual(4, h.skillPts);
            Assert.IsTrue(g.CanChooseClass(h));
        }

        // ------------------------------------------------------------------ injuries

        [Test]
        public void Injuries_SidelineAUnit_ForTheStatedTime_AndNeverRemoveIt()
        {
            var sim = TestKit.RichWorld(20);
            var g = sim.g;
            g.S.cooldowns["incident"] = long.MaxValue / 2;
            string[] refs = { Game.Ref(g.S.humans[0]), Game.Ref(g.S.aliens[0]), Game.Ref(g.S.robots[0]) };
            int h = g.S.humans.Count, a = g.S.aliens.Count, r = g.S.robots.Count;
            foreach (string u in refs)
            {
                Assert.IsTrue(g.UnitReady(u), u);
                g.Injure(u, 30);
                Assert.IsFalse(g.UnitReady(u), u);
                Assert.AreEqual(g.S.clock + (long)(30 * 60000 * B.injuryHealMult), g.UnitInjuredUntil(u));
                g.Injure(u, 5);
                Assert.AreEqual(g.S.clock + (long)(30 * 60000 * B.injuryHealMult), g.UnitInjuredUntil(u), "a lighter knock does not shorten a worse one");
                g.Injure(u, -10); g.Injure(u, 0);
            }
            g.Injure("h424242", 30);
            Assert.AreEqual(h, g.S.humans.Count); Assert.AreEqual(a, g.S.aliens.Count); Assert.AreEqual(r, g.S.robots.Count);
            sim.Jump(31 * 60);
            foreach (string u in refs) Assert.IsTrue(g.UnitReady(u), u + " should have recovered");
        }

        [Test]
        public void Treatment_HalvesTheRemainingTime_ForItsPrice()
        {
            var sim = TestKit.RichWorld(21);
            var g = sim.g;
            string u = Game.Ref(g.S.humans[0]);
            Assert.IsFalse(g.Treat(u), "nothing to treat");
            g.Injure(u, 60);
            long until = g.UnitInjuredUntil(u);
            g.S.res["medicine"] = 0;
            Assert.IsFalse(g.Treat(u));
            Assert.AreEqual(until, g.UnitInjuredUntil(u));
            double price = g.TreatCost(u)["medicine"];
            g.S.res["medicine"] = price + 1;
            Assert.IsTrue(g.Treat(u));
            Assert.AreEqual(1, g.Res("medicine"), 1e-9);
            Assert.AreEqual(g.S.clock + (until - g.S.clock) / 2, g.UnitInjuredUntil(u), 2);
            g.HealUnit(u);
            Assert.IsTrue(g.UnitReady(u));
            Assert.AreEqual(100, g.S.humans[0].hp);
            Assert.IsTrue(g.TreatCost(Game.Ref(g.S.robots[0])).ContainsKey("scrap"), "robots are mended, not medicated");
        }

        // ------------------------------------------------------------------ equipment

        static Item Give(Game g, string slot, int rarity = 0)
        {
            foreach (var d in ItemData.All) if (d.slot == slot) return g.AddItem(d.id, rarity, new Rng(5));
            throw new InvalidOperationException("no item for slot " + slot);
        }

        [Test]
        public void Equipping_PutsTheItemInItsSlot_AndSwapsCleanly()
        {
            var sim = TestKit.RichWorld(30);
            var g = sim.g;
            var h = g.S.humans[0]; var other = g.S.humans[1];
            string r = Game.Ref(h);
            var sword = Give(g, "weapon"); var sword2 = Give(g, "weapon", 2); var vest = Give(g, "armour"); var gadget = Give(g, "gadget");
            int items = g.S.items.Count;
            Assert.IsTrue(g.Equip(r, sword.id));
            Assert.AreEqual(sword.id, h.weapon); Assert.AreEqual(r, sword.owner);
            Assert.IsTrue(g.Equip(r, vest.id)); Assert.IsTrue(g.Equip(r, gadget.id));
            Assert.AreEqual(vest.id, h.armour); Assert.AreEqual(gadget.id, h.gadget);
            // A second weapon replaces the first, which goes back on the shelf.
            Assert.IsTrue(g.Equip(r, sword2.id));
            Assert.AreEqual(sword2.id, h.weapon); Assert.AreEqual("", sword.owner);
            // Handing an owned item to somebody else takes it from the first owner.
            Assert.IsTrue(g.Equip(Game.Ref(other), sword2.id));
            Assert.AreEqual(-1, h.weapon); Assert.AreEqual(sword2.id, other.weapon); Assert.AreEqual(Game.Ref(other), sword2.owner);
            g.Unequip(sword2.id);
            Assert.AreEqual(-1, other.weapon); Assert.AreEqual("", sword2.owner);
            g.Unequip(sword2.id); g.Unequip(987654);
            Assert.AreEqual(items, g.S.items.Count, "equipping never creates or destroys items");
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [Test]
        public void Equipment_ChangesTheWearersStats_AndComesOffAgain()
        {
            var sim = TestKit.RichWorld(31);
            var g = sim.g;
            var h = g.S.humans[0]; string r = Game.Ref(h);
            foreach (int id in new[] { h.weapon, h.armour, h.gadget, h.cyber }) if (id >= 0) g.Unequip(id);
            var bare = g.StatsOf(r);
            float atk = bare.atk, def = bare.def;
            var weapon = Give(g, "weapon", 3); var armour = Give(g, "armour", 3);
            g.Equip(r, weapon.id); g.Equip(r, armour.id);
            var armed = g.StatsOf(r);
            Assert.IsTrue(armed.atk > atk || armed.def > def || armed.abilities.Count > bare.abilities.Count, "kit should make a difference");
            g.Unequip(weapon.id); g.Unequip(armour.id);
            var again = g.StatsOf(r);
            Assert.AreEqual(atk, again.atk, 1e-4); Assert.AreEqual(def, again.def, 1e-4);
        }

        [Test]
        public void Equip_Blockers()
        {
            var sim = TestKit.RichWorld(32);
            var g = sim.g;
            var h = g.S.humans[0]; var a = g.S.aliens[0]; var bot = g.S.robots[0];
            var sword = Give(g, "weapon"); var collar = Give(g, "gear");
            Assert.AreEqual("That's specimen equipment.", g.EquipBlocker(Game.Ref(h), collar));
            Assert.AreEqual("Specimens can only wear specimen gear.", g.EquipBlocker(Game.Ref(a), sword));
            Assert.AreEqual("Robots use parts, not equipment.", g.EquipBlocker(Game.Ref(bot), sword));
            Assert.IsFalse(g.Equip(Game.Ref(bot), sword.id));
            Assert.IsFalse(g.Equip(Game.Ref(h), 987654));
            Assert.IsTrue(g.Equip(Game.Ref(a), collar.id));
            Assert.AreEqual(collar.id, a.gear);
            h.busy = "exp:1";
            Assert.AreEqual("They're out in the wasteland.", g.EquipBlocker(Game.Ref(h), sword));
            h.busy = "";
            // Nobody there: the item must stay on the shelf rather than be handed to a ghost.
            Assert.IsFalse(g.Equip("h987654", sword.id));
            Assert.AreEqual("", sword.owner);
            Assert.IsFalse(g.Equip("a987654", collar.id));
            Assert.AreEqual(Game.Ref(a), collar.owner);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [Test]
        public void ItemUpgrades_CostTheQuote_AndAreLimitedByTheArmoury()
        {
            var sim = TestKit.Open(33);
            var g = sim.g;
            var sword = Give(g, "weapon");
            Assert.AreEqual("Build an Armoury.", g.ItemUpgradeBlocker(sword));
            Assert.AreEqual("Unknown item.", g.ItemUpgradeBlocker(null));
            var arm = TestKit.AddRoom(g, "armoury");
            foreach (var r in RoomData.Resources) g.S.res[r.id] = 0;
            StringAssert.StartsWith("Not enough", g.ItemUpgradeBlocker(sword));
            Assert.IsFalse(g.UpgradeItem(sword));
            Assert.AreEqual(0, sword.level);
            double last = 0;
            for (int lvl = 0; lvl < Game.MaxItemLevel; lvl++)
            {
                // An item can be taken one level beyond the Armoury's own level.
                if (lvl >= 2) { arm.level = lvl - 1; g.Touch(); Assert.AreEqual("Upgrade the Armoury first.", g.ItemUpgradeBlocker(sword), "item level " + lvl); }
                arm.level = Math.Max(1, lvl); g.Touch();
                foreach (var r in RoomData.Resources) g.S.res[r.id] = 5000;
                var cost = g.ItemUpgradeCost(sword);
                double total = 0; foreach (var kv in cost) total += kv.Value;
                Assert.Greater(total, last, "each level is dearer");
                last = total;
                double before = Total(g);
                Assert.IsTrue(g.UpgradeItem(sword), g.ItemUpgradeBlocker(sword));
                Assert.AreEqual(before - total, Total(g), 1e-6);
                Assert.AreEqual(lvl + 1, sword.level);
            }
            arm.level = B.maxRoomLevel;
            Assert.AreEqual("Fully upgraded.", g.ItemUpgradeBlocker(sword));
            Assert.IsFalse(g.UpgradeItem(sword));
        }

        [Test]
        public void Salvage_PaysOnce_AndOnlyForItemsOnTheShelf()
        {
            var sim = TestKit.RichWorld(34);
            var g = sim.g;
            foreach (var r in RoomData.Resources) g.S.res[r.id] = 10;
            var worn = Give(g, "weapon", 1); var spare = Give(g, "armour", 3);
            g.Equip(Game.Ref(g.S.humans[0]), worn.id);
            int items = g.S.items.Count;
            Assert.IsFalse(g.SalvageItem(worn), "equipped items cannot be salvaged from under their owner");
            Assert.IsFalse(g.SalvageItem(null));
            Assert.AreEqual(items, g.S.items.Count);
            var def = ItemData.Get(spare.def);
            Assert.IsTrue(g.SalvageItem(spare));
            Assert.AreEqual(items - 1, g.S.items.Count);
            Assert.AreEqual(10 + 15 * def.tier * (1 + spare.rarity), g.Res("scrap"), 1e-6);
            Assert.AreEqual(10 + spare.rarity, g.Res("circuits"), 1e-6);
            double scrap = g.Res("scrap"), circuits = g.Res("circuits");
            Assert.IsFalse(g.SalvageItem(spare), "the same item was salvaged twice");
            Assert.AreEqual(scrap, g.Res("scrap"), 1e-9, "a second tap must not pay again");
            Assert.AreEqual(circuits, g.Res("circuits"), 1e-9);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [Test]
        public void EquipUnequipUpgradeSalvage_ConserveItems_UnderRandomUse()
        {
            var sim = TestKit.RichWorld(35);
            var g = sim.g;
            var rng = new Rng(4242);
            for (int i = 0; i < 30; i++) g.RandomItem(4, 0, rng);
            int live = g.S.items.Count, salvaged = 0;
            for (int step = 0; step < 1500; step++)
            {
                if (g.S.items.Count == 0) break;
                var it = g.S.items[rng.Range(0, g.S.items.Count)];
                switch (rng.Range(0, 5))
                {
                    case 0: g.Equip(Game.Ref(g.S.humans[rng.Range(0, g.S.humans.Count)]), it.id); break;
                    case 1: g.Equip(Game.Ref(g.S.aliens[rng.Range(0, g.S.aliens.Count)]), it.id); break;
                    case 2: g.Unequip(it.id); break;
                    case 3: g.UpgradeItem(it); break;
                    default: if (rng.Chance(0.05f) && g.SalvageItem(it)) salvaged++; break;
                }
                if (step % 100 == 0) Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)), "step " + step);
            }
            Assert.AreEqual(live - salvaged, g.S.items.Count);
            foreach (var it in g.S.items) { Assert.GreaterOrEqual(it.level, 0); Assert.LessOrEqual(it.level, Game.MaxItemLevel); }
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        // ------------------------------------------------------------------ training manuals (the "manual" supply)

        [Test]
        public void ATrainingManual_GivesExperience_ToAnyKindOfUnit_AndIsUsedUp()
        {
            var sim = TestKit.RichWorld(40);
            var g = sim.g;
            Assert.IsNotNull(ItemData.Supplies.Find(s => s.id == "manual"), "the Training Manual is a real supply");
            string[] refs = { Game.Ref(g.S.humans[2]), Game.Ref(g.S.aliens[0]), Game.Ref(g.S.robots[0]) };
            g.S.stock["manual"] = 0;
            Assert.AreEqual("No Training Manuals in stock.", g.ManualBlocker(refs[0]));
            Assert.IsFalse(g.UseManual(refs[0]));
            g.S.stock["manual"] = 3;
            foreach (string u in refs)
            {
                int level = g.UnitLevel(u);
                int stock = g.Stock("manual");
                Assert.GreaterOrEqual(g.ManualXp(level), 40);
                // Two fifths of a level each: three of them are always worth at least one level.
                Assert.IsNull(g.ManualBlocker(u));
                Assert.IsTrue(g.UseManual(u));
                Assert.AreEqual(stock - 1, g.Stock("manual"));
                g.S.stock["manual"] = stock;
            }
            Assert.AreEqual("Unknown unit.", g.ManualBlocker("h987654"));
            Assert.IsFalse(g.UseManual("h987654"));
            Assert.AreEqual(3, g.Stock("manual"));
            var h = g.S.humans[3];
            h.level = 5; h.xp = 0; h.traits.Clear(); g.Touch();
            g.UseManual(Game.Ref(h)); g.UseManual(Game.Ref(h)); g.UseManual(Game.Ref(h));
            Assert.AreEqual(0, g.Stock("manual"));
            Assert.GreaterOrEqual(h.level, 6, "three manuals are worth more than a level");
            h.level = B.humanMaxLevel; g.S.stock["manual"] = 1;
            Assert.IsNotNull(g.ManualBlocker(Game.Ref(h)));
            Assert.IsFalse(g.UseManual(Game.Ref(h)));
            Assert.AreEqual(1, g.Stock("manual"), "a manual must not be wasted on someone who cannot learn more");
        }

        // ------------------------------------------------------------------ leaving

        [Test]
        public void ReleasingASpecimen_PaysOnce_AndTidiesUp()
        {
            var sim = TestKit.RichWorld(50);
            var g = sim.g;
            var a = g.S.aliens[0];
            var collar = Give(g, "gear");
            g.Equip(Game.Ref(a), collar.id);
            g.PostAlien(a.id, g.RoomOfDef("lab").id);
            a.favourite = true;
            Assert.IsFalse(g.ReleaseAlien(a), "favourites are protected from slips of the thumb");
            a.favourite = false; a.busy = "job:1";
            Assert.IsFalse(g.ReleaseAlien(a));
            a.busy = "";
            g.S.res["dna"] = 0;
            int count = g.S.aliens.Count;
            Assert.IsTrue(g.ReleaseAlien(a));
            Assert.AreEqual(count - 1, g.S.aliens.Count);
            double dna = g.Res("dna");
            Assert.Greater(dna, 0);
            Assert.AreEqual("", collar.owner, "its collar goes back on the shelf");
            Assert.IsFalse(g.ReleaseAlien(a), "the same specimen was released twice");
            Assert.AreEqual(dna, g.Res("dna"), 1e-9);
            Assert.IsFalse(g.ReleaseAlien(null));
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        [Test]
        public void ScrappingARobot_PaysOnce_AndTidiesUp()
        {
            var sim = TestKit.RichWorld(51);
            var g = sim.g;
            var bot = g.S.robots[0];
            g.PostRobot(bot.id, g.RoomOfDef("lab").id);
            foreach (var r in RoomData.Resources) g.S.res[r.id] = 0;
            int count = g.S.robots.Count;
            Assert.IsTrue(g.ScrapRobot(bot));
            Assert.AreEqual(count - 1, g.S.robots.Count);
            var after = new Dictionary<string, double>(g.S.res);
            double total = Total(g);
            Assert.Greater(total, 0);
            var def = ItemData.Robot(bot.model);
            double cost = 0; foreach (var kv in def.cost) cost += kv.Value;
            Assert.Less(total, cost, "scrapping returns less than the build cost");
            Assert.IsFalse(g.ScrapRobot(bot), "the same robot was scrapped twice");
            Assert.AreEqual(total, Total(g), 1e-9);
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
        }

        // ------------------------------------------------------------------ generated people

        [Test]
        public void GeneratedSurvivors_AreAlwaysWellFormed()
        {
            var g = TestKit.Open(60).g;
            for (uint seed = 1; seed <= 400; seed++)
            {
                var h = g.GenerateHuman(new Rng(seed), null, null, (int)(seed % 3));
                Assert.IsNotEmpty(h.name);
                Assert.AreEqual(8, h.attrs.Length);
                for (int i = 0; i < 8; i++) { Assert.GreaterOrEqual(h.attrs[i], 1, h.name); Assert.LessOrEqual(h.attrs[i], 12, h.name); }
                Assert.Greater(h.traits.Count, 0);
                foreach (string t in h.traits) Assert.IsNotNull(HumanData.Trait(t), "unknown trait " + t);
                for (int i = 0; i < h.traits.Count; i++)
                    for (int k = 0; k < h.traits.Count; k++)
                        if (i != k) CollectionAssert.DoesNotContain(HumanData.Trait(h.traits[i]).excludes ?? new string[0], h.traits[k], h.name + " has contradictory traits");
                Assert.IsNotNull(HumanData.Fear(h.fear), "unknown fear " + h.fear);
                Assert.IsNotEmpty(h.job);
                Assert.AreEqual("", h.cls);
            }
        }
        [Test]
        public void Cloning_ChargesOnce_MakesOnePerson_AndWaitsForABed()
        {
            var sim = TestKit.RichWorld(71);
            var g = sim.g;
            g.S.cooldowns["incident"] = long.MaxValue / 2;
            Human src = null;
            foreach (var h in g.S.humans) if (g.CloneBlocker(h) == null && h.level >= 4) { src = h; break; }
            Assert.IsNotNull(src, "nobody in the rich world can be cloned");
            var cost = g.CloneCost(src);
            foreach (var kv in cost) Assert.Greater(kv.Value, 0, kv.Key);
            var before = new Dictionary<string, double>(g.S.res);
            Assert.IsTrue(g.StartClone(src));
            foreach (var kv in cost) Assert.AreEqual(before[kv.Key] - kv.Value, g.Res(kv.Key), 1e-6, "the vat charged the wrong amount of " + kv.Key);
            Assert.IsTrue(g.UnitReady(Game.Ref(src)), "being copied does not take the original off duty");
            Human other = null;
            foreach (var h in g.S.humans) if (h != src && h.cloneOf < 0) { other = h; break; }
            Assert.AreEqual("The vat is occupied.", g.CloneBlocker(other));
            Assert.IsFalse(g.StartClone(other));
            Job job = null; foreach (var j in g.S.jobs) if (j.kind == "clone") job = j;
            Assert.IsNotNull(job);
            Assert.AreEqual("Not ready.", g.RevealCloneBlocker(job)); Assert.IsNull(g.RevealClone(job));
            Assert.AreEqual("Not ready.", g.RevealCloneBlocker(null));
            sim.Jump((job.end - g.S.clock) / 1000.0 + 5);
            Assert.IsTrue(job.done, "the vat never finished");

            // No bed: the clone waits in the vat and nothing is lost.
            int pop = g.S.humans.Count;
            var spare = new List<Human>();
            while (g.S.humans.Count < g.PopCap()) spare.Add(TestKit.AddHuman(g, (uint)(500 + spare.Count)));
            StringAssert.StartsWith("No free bed", g.RevealCloneBlocker(job));
            Assert.IsNull(g.RevealClone(job));
            CollectionAssert.Contains(g.S.jobs, job, "a clone with no bed was thrown away");
            sim.Jump(3 * 86400);
            CollectionAssert.Contains(g.S.jobs, job, "a waiting clone expired");
            foreach (var h in spare) g.S.humans.Remove(h);
            g.Touch();
            Assert.AreEqual(pop, g.S.humans.Count);

            Assert.IsNull(g.RevealCloneBlocker(job));
            var clone = g.RevealClone(job);
            Assert.IsNotNull(clone);
            Assert.AreEqual(pop + 1, g.S.humans.Count);
            Assert.AreEqual(src.id, clone.cloneOf); Assert.AreNotEqual(src.id, clone.id);
            StringAssert.StartsWith(src.name.Split(' ')[0] + " ", clone.name); Assert.AreNotEqual(src.name, clone.name);
            Assert.AreEqual(Math.Max(1, src.level / 2), clone.level);
            for (int i = 0; i < 8; i++) { Assert.LessOrEqual(clone.attrs[i], src.attrs[i], "a clone is never better than the original"); Assert.GreaterOrEqual(clone.attrs[i], Math.Max(1, src.attrs[i] - 1)); }
            Assert.AreEqual(clone.rel[src.id], src.rel[clone.id]);
            Assert.AreEqual(1, g.Stat("clones"));
            // The same job cannot be opened twice (a screen holding a stale reference), and a clone cannot be cloned.
            Assert.AreEqual("Not ready.", g.RevealCloneBlocker(job));
            Assert.IsNull(g.RevealClone(job));
            Assert.AreEqual(pop + 1, g.S.humans.Count, "one vat produced two people");
            Assert.AreEqual(1, g.Stat("clones"));
            StringAssert.Contains("Clones of clones", g.CloneBlocker(clone));
            Assert.IsFalse(g.StartClone(clone));
            Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
            // It survives a save.
            var copy = TestKit.SaveAndReload(sim);
            Human again = null; foreach (var h in copy.S.humans) if (h.id == clone.id) again = h;
            Assert.IsNotNull(again); Assert.AreEqual(src.id, again.cloneOf); Assert.AreEqual(clone.name, again.name);
        }
    }
}
