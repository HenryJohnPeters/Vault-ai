using System;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;

namespace Area69.Tests
{
    /// <summary>
    /// The save format: encoding, integrity checks, the A/B/backup fallback chain, repair of hostile
    /// states, and the promise that loading a save changes nothing about how the game then plays out.
    /// </summary>
    [TestFixture]
    public class SaveTests
    {
        static SimBot midGame;          // built once: a few days of real bot play
        static string midGameText;

        static SimBot MidGame()
        {
            if (midGame == null)
            {
                var bot = new SimBot(4242);
                for (int d = 0; d < 4; d++) bot.PlayDay(2, 6);
                midGame = bot;
                midGameText = SaveSystem.Encode(bot.g.S, 7, bot.wall);
            }
            return midGame;
        }

        static GameState Decode(string text, out string error)
        {
            long seq; bool newer;
            return SaveSystem.Decode(text, out error, out seq, out newer);
        }

        static string Reheader(string payload, int format, int version, long sequence)
        {
            return SaveSystem.Magic + " " + format + " " + version + " " + sequence + " 0 " + SaveSystem.Fnv64(payload).ToString("x16", CultureInfo.InvariantCulture) + " " + payload.Length + "\n" + payload;
        }

        static string Payload(string text) { return text.Substring(text.IndexOf('\n') + 1); }

        // ------------------------------------------------------------------ round trip

        [Test]
        public void NewGame_RoundTrips_Exactly()
        {
            var g = Game.New(11, Sim.StartWall, Sim.StartLocal);
            string a = SaveSystem.Encode(g.S, 1, 123);
            string err;
            var s2 = Decode(a, out err);
            Assert.IsNotNull(s2, err);
            Assert.AreEqual(a, SaveSystem.Encode(s2, 1, 123));
        }

        [Test]
        public void MidGame_RoundTrips_Exactly()
        {
            MidGame();
            string err;
            var s2 = Decode(midGameText, out err);
            Assert.IsNotNull(s2, err);
            string again = SaveSystem.Encode(s2, 7, midGame.wall);
            Assert.AreEqual(midGameText, again, TestKit.Diff(midGameText, again));
        }

        [Test]
        public void RichWorld_RoundTrips_Exactly()
        {
            var sim = TestKit.RichWorld(5);
            string a = SaveSystem.Encode(sim.S, 3, 0);
            string err;
            var s2 = Decode(a, out err);
            Assert.IsNotNull(s2, err);
            string b = SaveSystem.Encode(s2, 3, 0);
            Assert.AreEqual(a, b, TestKit.Diff(a, b));
        }

        [Test]
        public void Sanitise_IsANoOp_OnHealthyStates()
        {
            var bot = MidGame();
            string before = TestKit.Json(bot.g.S);
            SaveSystem.Sanitise(bot.g.S);
            SaveSystem.Sanitise(bot.g.S);
            string after = TestKit.Json(bot.g.S);
            Assert.AreEqual(before, after, TestKit.Diff(before, after));
        }

        [Test]
        public void Encode_IsDeterministic()
        {
            var bot = MidGame();
            Assert.AreEqual(SaveSystem.Encode(bot.g.S, 7, bot.wall), SaveSystem.Encode(bot.g.S, 7, bot.wall));
        }

        [Test]
        public void SpecialCharacters_SurviveTheRoundTrip()
        {
            var g = Game.New(3, Sim.StartWall, Sim.StartLocal);
            g.S.facilityName = "Bunker \"Ω\" \\ №7\n\ttab é 日本 {x}";
            g.S.humans[0].memories.Add("Said: \"it's fine\" \u0001\u001f & </json>");
            g.S.res["food"] = 123.456789012345;
            g.S.res["water"] = 1e-9;
            string a = SaveSystem.Encode(g.S, 1, 0);
            string err;
            var s2 = Decode(a, out err);
            Assert.IsNotNull(s2, err);
            Assert.AreEqual(g.S.facilityName, s2.facilityName);
            Assert.AreEqual(g.S.humans[0].memories[g.S.humans[0].memories.Count - 1], s2.humans[0].memories[s2.humans[0].memories.Count - 1]);
            Assert.AreEqual(123.456789012345, s2.res["food"], 1e-12);
            Assert.AreEqual(a, SaveSystem.Encode(s2, 1, 0));
        }

        [Test]
        public void ANameCutInHalfAnEmoji_StillLoads_FromAUtf8File()
        {
            // 23 letters and an alien emoji (two UTF-16 units): the 24-character limit keeps only the first half of
            // the pair. The device store writes UTF-8, which has no form for half a pair, so the text read back must
            // still be the text that was written, or every copy fails its checksum and the facility is lost.
            // Renames no longer cut a pair (Fmt.ClipName), but a name stored by an earlier build may still end in half of one.
            var g = Game.New(3, Sim.StartWall, Sim.StartLocal);
            g.S.facilityName = "Bunker of the Very Brav\U0001F47D".Substring(0, 24);
            Assert.IsTrue(char.IsHighSurrogate(g.S.facilityName[g.S.facilityName.Length - 1]), "the test needs a name ending in half a pair");
            g.S.humans[0].memories.Add("Saw \U0001F47D, then \uDC7D and \uD83D alone");
            var store = new MemorySaveStore();
            SaveSystem.Save(store, TestKit.Slot, g.S, Sim.StartWall);
            SaveSystem.Save(store, TestKit.Slot, g.S, Sim.StartWall + 1000);
            var utf8 = new System.Text.UTF8Encoding(false);                     // what FileSaveStore does on the device
            foreach (var key in new List<string>(store.Files.Keys)) store.Files[key] = utf8.GetString(utf8.GetBytes(store.Files[key]));
            var res = SaveSystem.Load(store, TestKit.Slot);
            Assert.IsNotNull(res.state, string.Join("; ", res.problems));
            Assert.AreEqual(0, res.problems.Count, string.Join("; ", res.problems));
            Assert.IsFalse(res.recovered);
            Assert.AreEqual(g.S.facilityName, res.state.facilityName);
            Assert.AreEqual(g.S.humans[0].memories[g.S.humans[0].memories.Count - 1], res.state.humans[0].memories[res.state.humans[0].memories.Count - 1]);
            Assert.AreEqual(SaveSystem.Encode(g.S, 1, 0), SaveSystem.Encode(res.state, 1, 0));
        }

        [Test]
        public void Renames_NeverCutAnEmojiInHalf()
        {
            var g = Game.New(3, Sim.StartWall, Sim.StartLocal);
            string alien = "\U0001F47D";
            g.RenameFacility("Bunker of the Very Brav" + alien);                       // 23 letters + a pair at the 24 limit
            Assert.AreEqual("Bunker of the Very Brav", g.S.facilityName);
            g.RenameFacility("Bunker of the Very Bra" + alien + "x");                  // the pair fits exactly
            Assert.AreEqual("Bunker of the Very Bra" + alien, g.S.facilityName);
            var person = g.S.humans.Find(x => g.RenameHumanBlocker(x, "Zed") == null);  // anyone but Keith
            Assert.IsTrue(g.RenameHuman(person, "Abcdefghijklmnopqrstuvw" + alien));
            Assert.AreEqual("Abcdefghijklmnopqrstuvw", person.name);
            var specimen = TestKit.AddAlien(g, SpeciesData.All[0].id, 5);
            g.RenameAlien(specimen, "Sir Honks The Unr" + alien);                     // 17 letters + a pair at the 18 limit
            Assert.AreEqual("Sir Honks The Unr", specimen.name);
            foreach (var name in new[] { g.S.facilityName, person.name, specimen.name })
                for (int i = 0; i < name.Length; i++)
                    Assert.IsFalse(char.IsHighSurrogate(name[i]) ? i + 1 >= name.Length || !char.IsLowSurrogate(name[i + 1]) : char.IsLowSurrogate(name[i]) && (i == 0 || !char.IsHighSurrogate(name[i - 1])), "half a pair in '" + name + "'");
        }

        // ------------------------------------------------------------------ header and integrity

        [Test]
        public void Header_HasTheDocumentedLayout()
        {
            var g = Game.New(11, Sim.StartWall, Sim.StartLocal);
            string text = SaveSystem.Encode(g.S, 42, 987654321L);
            int nl = text.IndexOf('\n');
            Assert.Greater(nl, 0);
            string[] p = text.Substring(0, nl).Split(' ');
            Assert.AreEqual(7, p.Length);
            Assert.AreEqual(SaveSystem.Magic, p[0]);
            Assert.AreEqual(SaveSystem.FormatVersion.ToString(), p[1]);
            Assert.AreEqual(GameState.CurrentVersion.ToString(), p[2]);
            Assert.AreEqual("42", p[3]);
            Assert.AreEqual("987654321", p[4]);
            string payload = Payload(text);
            Assert.AreEqual(SaveSystem.Fnv64(payload).ToString("x16", CultureInfo.InvariantCulture), p[5]);
            Assert.AreEqual(payload.Length.ToString(), p[6]);
            string err; long seq; bool newer;
            Assert.IsNotNull(SaveSystem.Decode(text, out err, out seq, out newer), err);
            Assert.AreEqual(42, seq);
            Assert.IsFalse(newer);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("\n")]
        [TestCase("hello")]
        [TestCase("NOTASAVE 1 1 1 0 0000000000000000 2\n{}")]
        [TestCase("A69SAVE 1 1\n{}")]
        [TestCase("A69SAVE x y z w 0000000000000000 q\n{}")]
        [TestCase("A69SAVE 1 1 1 0 0000000000000000 2\n{}")]
        public void Garbage_IsRejected_WithAReason(string text)
        {
            string err;
            Assert.IsNull(Decode(text, out err));
            Assert.IsFalse(string.IsNullOrEmpty(err));
        }

        [Test]
        public void Truncation_IsRejected_AtEveryLength()
        {
            MidGame();
            var rng = new Rng(99);
            var cuts = new List<int> { 0, 1, 5, midGameText.IndexOf('\n'), midGameText.IndexOf('\n') + 1, midGameText.Length - 1, midGameText.Length / 2 };
            for (int i = 0; i < 40; i++) cuts.Add(rng.Range(0, midGameText.Length));
            foreach (int cut in cuts)
            {
                string err;
                Assert.IsNull(Decode(midGameText.Substring(0, cut), out err), "truncated to " + cut + " characters was accepted");
                Assert.IsFalse(string.IsNullOrEmpty(err));
            }
            string e2;
            Assert.IsNull(Decode(midGameText + " ", out e2), "extra trailing data was accepted");
        }

        [Test]
        public void BitFlips_AreRejected_Everywhere()
        {
            MidGame();
            var rng = new Rng(7);
            int headerEnd = midGameText.IndexOf('\n');
            for (int i = 0; i < 300; i++)
            {
                int pos = i < 40 ? rng.Range(0, headerEnd) : rng.Range(headerEnd + 1, midGameText.Length);
                var chars = midGameText.ToCharArray();
                chars[pos] = (char)(chars[pos] ^ (1 << rng.Range(0, 7)));
                string flipped = new string(chars);
                if (flipped == midGameText) continue;
                string err; long seq; bool newer;
                GameState s = null;
                Assert.DoesNotThrow(() => s = SaveSystem.Decode(flipped, out err, out seq, out newer));
                if (pos > headerEnd) Assert.IsNull(s, "payload bit flip at " + pos + " was accepted");
                else if (s != null)
                {
                    // A flip in the sequence or timestamp digits leaves a valid file with different metadata: the payload is intact.
                    Assert.AreEqual(Payload(midGameText), Payload(SaveSystem.Encode(s, 0, 0)), "header flip at " + pos + " changed the state");
                }
            }
        }

        [Test]
        public void ValidChecksum_ButBrokenJson_IsRejected_NotThrown()
        {
            string[] payloads = { "{", "[1,2,3]", "null", "{\"humans\":5}", "{\"res\":{\"food\":\"lots\"}}", "{\"facility\":{\"rooms\":[{\"def\":7}]}}", "42", "\"text\"", "{\"version\":1,\"humans\":[null,null]}" };
            foreach (string p in payloads)
            {
                string text = Reheader(p, SaveSystem.FormatVersion, 1, 1);
                string err = null; long seq; bool newer;
                GameState s = null;
                Assert.DoesNotThrow(() => s = SaveSystem.Decode(text, out err, out seq, out newer), p);
                if (s == null) Assert.IsFalse(string.IsNullOrEmpty(err), p);
                else Assert.DoesNotThrow(() => new Game(s).Tick(Sim.StartWall, Sim.StartLocal), "accepted payload could not be simulated: " + p);
            }
        }

        // ------------------------------------------------------------------ A/B slots and the backup

        [Test]
        public void Save_Alternates_BetweenTheTwoSlots()
        {
            var store = new MemorySaveStore();
            var sim = TestKit.Open(1);
            SaveSystem.Save(store, TestKit.Slot, sim.S, sim.wall);
            Assert.IsTrue(store.Files.ContainsKey("test_a"));
            Assert.IsFalse(store.Files.ContainsKey("test_b"));
            Assert.IsTrue(store.Files.ContainsKey("test_backup"));
            string a1 = store.Files["test_a"];
            sim.Jump(60);
            SaveSystem.Save(store, TestKit.Slot, sim.S, sim.wall);
            Assert.IsTrue(store.Files.ContainsKey("test_b"));
            Assert.AreEqual(a1, store.Files["test_a"], "the second save must not touch the first slot");
            sim.Jump(60);
            SaveSystem.Save(store, TestKit.Slot, sim.S, sim.wall);
            Assert.AreNotEqual(a1, store.Files["test_a"], "the third save goes back to the older slot");
            var res = SaveSystem.Load(store, TestKit.Slot);
            Assert.AreEqual("a", res.source);
            Assert.IsFalse(res.recovered);
            Assert.AreEqual(0, res.problems.Count);
            Assert.AreEqual(sim.S.clock, res.state.clock);
        }

        [Test]
        public void Load_PicksTheNewestCopy()
        {
            var store = new MemorySaveStore();
            var sim = TestKit.Open(1);
            for (int i = 0; i < 5; i++) { sim.Jump(30); SaveSystem.Save(store, TestKit.Slot, sim.S, sim.wall); }
            var res = SaveSystem.Load(store, TestKit.Slot);
            Assert.AreEqual(sim.S.clock, res.state.clock);
            Assert.AreEqual(TestKit.Json(sim.S), TestKit.Json(res.state));
        }

        [Test]
        public void Load_FallsBack_ToTheOtherSlot_ThenTheBackup()
        {
            var store = new MemorySaveStore();
            var sim = TestKit.Open(2);
            SaveSystem.Save(store, TestKit.Slot, sim.S, sim.wall);                  // a (seq 0) + backup
            long clockBackup = sim.S.clock;
            sim.Jump(100);
            SaveSystem.Save(store, TestKit.Slot, sim.S, sim.wall);                  // b (seq 1)
            long clockB = sim.S.clock;
            sim.Jump(100);
            SaveSystem.Save(store, TestKit.Slot, sim.S, sim.wall);                  // a (seq 2)
            long clockA = sim.S.clock;

            var res = SaveSystem.Load(store, TestKit.Slot);
            Assert.AreEqual("a", res.source);
            Assert.AreEqual(clockA, res.state.clock);

            // The newest copy is torn in half by a dead battery.
            store.Files["test_a"] = store.Files["test_a"].Substring(0, store.Files["test_a"].Length / 2);
            res = SaveSystem.Load(store, TestKit.Slot);
            Assert.IsNotNull(res.state);
            Assert.AreEqual("b", res.source);
            Assert.AreEqual(clockB, res.state.clock);
            Assert.IsTrue(res.recovered);
            Assert.AreEqual(1, res.problems.Count);
            StringAssert.StartsWith("a:", res.problems[0]);

            // Now the other one is scribbled on as well.
            var chars = store.Files["test_b"].ToCharArray();
            chars[chars.Length - 20] = chars[chars.Length - 20] == 'x' ? 'y' : 'x';
            store.Files["test_b"] = new string(chars);
            res = SaveSystem.Load(store, TestKit.Slot);
            Assert.IsNotNull(res.state);
            Assert.AreEqual("backup", res.source);
            Assert.AreEqual(clockBackup, res.state.clock);
            Assert.IsTrue(res.recovered);
            Assert.AreEqual(2, res.problems.Count);

            // And finally everything is gone: reported, not thrown.
            store.Files["test_backup"] = "rubbish";
            res = SaveSystem.Load(store, TestKit.Slot);
            Assert.IsNull(res.state);
            Assert.AreEqual("", res.source);
            Assert.AreEqual(3, res.problems.Count);
        }

        [Test]
        public void Load_OfAnEmptySlot_IsQuiet()
        {
            var store = new MemorySaveStore();
            var res = SaveSystem.Load(store, TestKit.Slot);
            Assert.IsNull(res.state);
            Assert.IsFalse(res.recovered);
            Assert.AreEqual(0, res.problems.Count);
            Assert.IsFalse(SaveSystem.SlotExists(store, TestKit.Slot));
        }

        [Test]
        public void Save_OverACorruptSlot_ReplacesTheCorruptCopy_NotTheGoodOne()
        {
            var store = new MemorySaveStore();
            var sim = TestKit.Open(2);
            SaveSystem.Save(store, TestKit.Slot, sim.S, sim.wall);                  // a
            sim.Jump(50);
            SaveSystem.Save(store, TestKit.Slot, sim.S, sim.wall);                  // b
            string goodB = store.Files["test_b"];
            store.Files["test_a"] = "A69SAVE torn";
            sim.Jump(50);
            SaveSystem.Save(store, TestKit.Slot, sim.S, sim.wall);
            Assert.AreEqual(goodB, store.Files["test_b"], "the only good copy was overwritten");
            var res = SaveSystem.Load(store, TestKit.Slot);
            Assert.AreEqual("a", res.source);
            Assert.AreEqual(sim.S.clock, res.state.clock);
            Assert.AreEqual(0, res.problems.Count);
        }

        [Test]
        public void Backup_IsRefreshed_AtMostOnceADay()
        {
            var store = new MemorySaveStore();
            var sim = TestKit.Open(2);
            SaveSystem.Save(store, TestKit.Slot, sim.S, sim.wall);
            string first = store.Files["test_backup"];
            sim.Jump(3600);
            SaveSystem.Save(store, TestKit.Slot, sim.S, sim.wall);
            Assert.AreEqual(first, store.Files["test_backup"], "backup rewritten after only an hour");
            sim.Jump(21 * 3600);
            SaveSystem.Save(store, TestKit.Slot, sim.S, sim.wall);
            Assert.AreNotEqual(first, store.Files["test_backup"], "backup not refreshed after 22 hours");
        }

        [Test]
        public void Load_NeverThrows_WhenTheStoreItselfFails()
        {
            var res = SaveSystem.Load(new ThrowingStore(), TestKit.Slot);
            Assert.IsNull(res.state);
            Assert.AreEqual(3, res.problems.Count);
        }

        sealed class ThrowingStore : ISaveStore
        {
            public string Read(string key) { throw new InvalidOperationException("disk on fire"); }
            public void Write(string key, string text) { throw new InvalidOperationException("disk on fire"); }
            public void Delete(string key) { }
        }

        [Test]
        public void DeleteSlot_RemovesEveryCopy()
        {
            var store = new MemorySaveStore();
            var sim = TestKit.Open(2);
            SaveSystem.Save(store, TestKit.Slot, sim.S, sim.wall);
            sim.Jump(5);
            SaveSystem.Save(store, TestKit.Slot, sim.S, sim.wall);
            Assert.IsTrue(SaveSystem.SlotExists(store, TestKit.Slot));
            SaveSystem.DeleteSlot(store, TestKit.Slot);
            Assert.IsFalse(SaveSystem.SlotExists(store, TestKit.Slot));
            Assert.AreEqual(0, store.Files.Count);
        }

        // ------------------------------------------------------------------ versions

        [Test]
        public void NewerStateVersion_IsLoaded_Flagged_AndKeepsItsVersion()
        {
            var sim = TestKit.Open(8);
            sim.S.version = GameState.CurrentVersion + 3;
            string text = SaveSystem.Encode(sim.S, 5, sim.wall);
            string err; long seq; bool newer;
            var s = SaveSystem.Decode(text, out err, out seq, out newer);
            Assert.IsNotNull(s, err);
            Assert.IsTrue(newer);
            Assert.AreEqual(GameState.CurrentVersion + 3, s.version, "a newer save must not be stamped down to this build's version");

            var store = new MemorySaveStore();
            SaveSystem.Save(store, TestKit.Slot, sim.S, sim.wall);
            var res = SaveSystem.Load(store, TestKit.Slot);
            Assert.IsNotNull(res.state);
            Assert.IsTrue(res.fromNewerVersion);
            // Saving it again from this build still records the newer version in the header.
            SaveSystem.Save(store, TestKit.Slot, res.state, sim.wall + 1000);
            Assert.IsTrue(SaveSystem.Load(store, TestKit.Slot).fromNewerVersion);
        }

        [Test]
        public void NewerFileFormat_IsReported_AndLeftOnDisk()
        {
            var sim = TestKit.Open(8);
            string payload = TestKit.Json(sim.S);
            string future = Reheader(payload, SaveSystem.FormatVersion + 1, GameState.CurrentVersion + 1, 9);
            string err;
            Assert.IsNull(Decode(future, out err));
            StringAssert.Contains("newer version", err);

            var store = new MemorySaveStore();
            store.Files["test_a"] = future;
            store.Files["test_b"] = future;
            store.Files["test_backup"] = future;
            var res = SaveSystem.Load(store, TestKit.Slot);
            Assert.IsNull(res.state);
            Assert.AreEqual(3, res.problems.Count);
            foreach (string p in res.problems) StringAssert.Contains("newer version", p);
            Assert.AreEqual(future, store.Files["test_a"], "loading must never modify the files");
            Assert.AreEqual(future, store.Files["test_b"]);
            Assert.AreEqual(future, store.Files["test_backup"]);
        }

        [Test]
        public void OlderOrMissingVersion_IsMigrated_Up()
        {
            var sim = TestKit.Open(8);
            sim.S.version = 0;
            string err; long seq; bool newer;
            var s = SaveSystem.Decode(SaveSystem.Encode(sim.S, 1, 0), out err, out seq, out newer);
            Assert.IsNotNull(s, err);
            Assert.IsFalse(newer);
            Assert.AreEqual(GameState.CurrentVersion, s.version);
        }

        [Test]
        public void UnknownJsonMembers_AreIgnored_AndMissingOnesDefault()
        {
            var sim = TestKit.Open(8);
            string payload = TestKit.Json(sim.S);
            Assert.IsTrue(payload.StartsWith("{"));
            string extended = "{\"aFieldFromTheFuture\":{\"x\":[1,2,{\"y\":null}]}," + payload.Substring(1);
            string err;
            var s = Decode(Reheader(extended, SaveSystem.FormatVersion, GameState.CurrentVersion, 1), out err);
            Assert.IsNotNull(s, err);
            Assert.AreEqual(payload, TestKit.Json(s));

            var bare = Decode(Reheader("{\"seed\":5}", SaveSystem.FormatVersion, GameState.CurrentVersion, 1), out err);
            Assert.IsNotNull(bare, err);
            Assert.AreEqual(5u, bare.seed);
            Assert.IsNotNull(bare.humans);
            Assert.AreEqual("AREA 69", bare.facilityName);
            Assert.DoesNotThrow(() => new Sim(new Game(bare), Sim.StartWall, Sim.StartLocal).Run(120));
        }

        // ------------------------------------------------------------------ repair

        [Test]
        public void Sanitise_Survives_NullEverything()
        {
            var s = new GameState();
            s.res = null; s.stock = null; s.facility = null; s.humans = null; s.aliens = null; s.robots = null; s.applicants = null; s.items = null;
            s.jobs = null; s.expeditions = null; s.research = null; s.factionRep = null; s.locVisits = null; s.trades = null; s.day = null; s.daily = null;
            s.weekly = null; s.log = null; s.incidents = null; s.eventSeen = null; s.cooldowns = null; s.chains = null; s.codex = null; s.records = null;
            s.achievements = null; s.stats = null; s.dave = null; s.settings = null; s.monet = null; s.facilityName = null; s.mode = null;
            Assert.DoesNotThrow(() => SaveSystem.Sanitise(s));
            Assert.AreEqual("standard", s.mode);
            Assert.AreEqual("AREA 69", s.facilityName);
            var sim = new Sim(new Game(s), Sim.StartWall, Sim.StartLocal);
            Assert.DoesNotThrow(() => { sim.Run(300); sim.Jump(7200); });
        }

        [Test]
        public void Sanitise_Repairs_NullMembersInsideObjects()
        {
            var sim = TestKit.RichWorld(3);
            var S = sim.S;
            S.humans[0].attrs = null; S.humans[0].traits = null; S.humans[0].skills = null; S.humans[0].rel = null; S.humans[0].look = null; S.humans[0].memories = null;
            S.humans[0].name = null; S.humans[0].busy = null; S.humans[0].cls = null; S.humans[1].attrs = new int[3];
            S.aliens[0].genome = null; S.aliens[1].genome.slots = null; S.aliens[2].skills = null; S.aliens[2].synergies = null; S.aliens[2].busy = null; S.aliens[2].name = null;
            S.aliens[3].genome.slots["body"] = null; S.aliens[3].genome.slots.Remove("core"); S.aliens[4].genome.slots["eyes"].a = "no_such_gene";
            S.robots[0].parts = null; S.robots[0].name = null; S.robots[0].busy = null; S.robots[0].chip = null;
            S.facility.rooms[0].staff = null; S.facility.rooms[1].guests = null; S.facility.rooms[2].bots = null; S.facility.rooms[2].spec = null; S.facility.rooms[3].state = null;
            S.humans.Add(null); S.aliens.Add(null); S.robots.Add(null); S.items.Add(null); S.jobs.Add(null); S.expeditions.Add(null); S.incidents.Add(null);
            S.facility.rooms.Add(null); S.log.Add(null); S.trades.Add(null); S.chains.Add(null); S.daily.objectives.Add(null); S.applicants.Add(null);
            S.dave.lastLine = null; S.dave.modules = null; S.monet.owned = null; S.monet.grantedTokens = null; S.codex.genes = null; S.records.runs = null;
            S.daily.hotLocs = null; S.research.done = null;
            Assert.DoesNotThrow(() => SaveSystem.Sanitise(S));
            var v = TestKit.Violations(new Game(S));
            Assert.AreEqual(0, v.Count, TestKit.Report(v));
            Assert.AreEqual(8, S.humans[1].attrs.Length);
            var sim2 = new Sim(new Game(S), sim.wall, sim.local);
            Assert.DoesNotThrow(() => { sim2.Run(600); sim2.Jump(3 * 3600); });
        }

        [Test]
        public void Sanitise_Repairs_DanglingReferences()
        {
            var sim = TestKit.RichWorld(3);
            var g = sim.g; var S = sim.S;
            var item = g.AddItem(ItemData.All[0].id, 1);
            S.humans[0].room = 99999; S.humans[1].partner = 88888; S.humans[2].mentor = 77777; S.humans[3].weapon = 66666; S.humans[4].busy = "job:55555"; S.humans[5].busy = "exp:44444";
            S.humans[6].rel[123456] = 50; S.humans[6].rel[S.humans[6].id] = 10; S.humans[7].busy = "nonsense"; S.humans[8].cls = "no_such_class"; S.humans[8].traits.Add("no_such_trait");
            S.aliens[0].room = 99999; S.aliens[1].work = 99999; S.aliens[2].gear = 99999; S.aliens[3].busy = "job:1";
            S.robots[0].room = 99999; S.robots[1].busy = "exp:1";
            item.owner = "h424242";
            S.facility.rooms[0].staff.Add(31337); S.facility.rooms[1].guests.Add(31337); S.facility.rooms[2].bots.Add(31337);
            S.jobs.Add(new Job { id = g.NewId(), kind = "train", room = 99999, unit = Game.Ref(S.humans[0]) });
            S.jobs.Add(new Job { id = g.NewId(), kind = "mutate", room = S.facility.rooms[0].id, unit = "a99999", def = "sludge" });
            S.jobs.Add(new Job { id = g.NewId(), kind = "breed", room = S.facility.rooms[0].id, unit = Game.Ref(S.aliens[0]), unit2 = "a99999" });
            S.jobs.Add(new Job { id = g.NewId(), kind = "", room = S.facility.rooms[0].id });
            S.expeditions.Add(new Expedition { id = g.NewId(), loc = "no_such_place", squad = new List<string> { Game.Ref(S.humans[0]) } });
            S.expeditions.Add(new Expedition { id = g.NewId(), loc = WorldData.Locations[0].id, squad = new List<string> { "h99999", "zz" }, state = "out" });
            S.expeditions.Add(new Expedition { id = g.NewId(), loc = WorldData.Locations[0].id, squad = new List<string> { Game.Ref(S.humans[1]) }, state = "back", report = null });
            S.incidents.Add(new Incident { id = g.NewId(), ev = "no_such_event" });
            S.chains.Add(new ChainedEvent { ev = "no_such_event" });
            S.research.done.Add("no_such_research");
            S.dave.modules.Add("no_such_module");
            S.weekly.ev = "no_such_weekly";
            S.daily.objectives.Add(new Objective { def = "no_such_objective" });
            S.trades.Add(new TradeOffer { faction = "no_such_faction" });
            S.facility.rooms.Add(new Room { id = g.NewId(), def = "no_such_room" });
            S.aliens.Add(new Alien { id = g.NewId(), species = "no_such_species" });
            S.robots.Add(new Robot { id = g.NewId(), model = "no_such_model" });
            S.items.Add(new Item { id = g.NewId(), def = "no_such_item" });
            S.battle = new PendingBattle { kind = "patrol", squad = new List<string> { "h99999" } };
            S.tutorial = 9999;

            Assert.DoesNotThrow(() => SaveSystem.Sanitise(S));
            var g2 = new Game(S);
            var v = TestKit.Violations(g2);
            Assert.AreEqual(0, v.Count, TestKit.Report(v));
            Assert.IsNull(S.battle);
            Assert.AreEqual("", item.owner);
            Assert.AreEqual(Tutorial.Steps.Count, S.tutorial);
            Assert.IsFalse(S.research.done.Contains("no_such_research"));
            foreach (var inc in S.incidents) Assert.IsTrue(inc.resolved || ContentRegistry.Event(inc.ev) != null);
            var sim2 = new Sim(g2, sim.wall, sim.local);
            Assert.DoesNotThrow(() => { sim2.Run(600); sim2.Jump(5 * 3600); });
            v = TestKit.Violations(g2);
            Assert.AreEqual(0, v.Count, TestKit.Report(v));
        }

        [Test]
        public void Sanitise_Repairs_ImpossibleNumbers()
        {
            var sim = TestKit.RichWorld(3);
            var S = sim.S;
            S.res["food"] = double.NaN; S.res["water"] = double.NegativeInfinity; S.res["scrap"] = -500; S.res["data"] = double.PositiveInfinity;
            S.stock["net"] = -4;
            S.clock = -99; S.playedMs = -1; S.day.survivalDay = -3; S.day.lastExtinctionDay = -7; S.tutorial = -2; S.facility.cols = 9999;
            S.humans[0].hp = float.NaN; S.humans[0].morale = float.PositiveInfinity; S.humans[0].level = 9999; S.humans[0].xp = -5; S.humans[0].skillPts = -1;
            S.humans[1].hp = -50; S.humans[1].level = -2; S.humans[1].attrs[0] = 500; S.humans[1].attrs[1] = -3; S.humans[2].rel[S.humans[3].id] = 100000;
            S.aliens[0].hp = float.NaN; S.aliens[0].instability = 1e9f; S.aliens[0].mood = -1; S.aliens[0].level = 0; S.aliens[0].genome.size = float.NaN; S.aliens[0].genome.hue = -725;
            S.aliens[1].genome.size = 400; S.aliens[1].xp = -9;
            S.robots[0].hp = float.NegativeInfinity; S.robots[0].glitch = float.NaN; S.robots[0].level = 4000;
            S.facility.rooms[1].level = 77; S.facility.rooms[2].level = -1; S.facility.rooms[3].damage = 5000; S.facility.rooms[4].buffer = double.NaN; S.facility.rooms[5].breach = float.NaN;
            S.facility.rooms[6].state = "exploded"; S.facility.rooms[7].state = "damaged"; S.facility.rooms[7].damage = 0;
            var it = sim.g.AddItem(ItemData.All[0].id, 0); it.rarity = 99; it.level = -4;
            S.jobs.Add(new Job { id = sim.g.NewId(), kind = "research", room = S.facility.rooms[0].id, def = ResearchData.All[0].id, start = 1000, end = 5 });

            Assert.DoesNotThrow(() => SaveSystem.Sanitise(S));
            var g2 = new Game(S);
            var v = TestKit.Violations(g2);
            Assert.AreEqual(0, v.Count, TestKit.Report(v));
            Assert.AreEqual(0, S.res["food"]); Assert.AreEqual(0, S.res["water"]); Assert.AreEqual(0, S.res["scrap"]); Assert.AreEqual(0, S.res["data"]);
            Assert.AreEqual(0, S.stock["net"]);
            Assert.AreEqual(9, S.facility.cols);
            Assert.AreEqual(4, it.rarity); Assert.AreEqual(0, it.level);
            Assert.AreEqual("active", S.facility.rooms[7].state);
            var sim2 = new Sim(g2, sim.wall, sim.local);
            Assert.DoesNotThrow(() => { sim2.Run(600); sim2.Jump(5 * 3600); });
            v = TestKit.Violations(g2);
            Assert.AreEqual(0, v.Count, TestKit.Report(v));
        }

        [Test]
        public void Sanitise_Repairs_DuplicateIds()
        {
            var sim = TestKit.RichWorld(3);
            var S = sim.S;
            int n = S.humans.Count, na = S.aliens.Count, nr = S.facility.rooms.Count;
            S.humans[1].id = S.humans[0].id;                         // two people, one id
            S.aliens[1].id = S.aliens[0].id;
            S.robots[1].id = S.robots[0].id;
            S.facility.rooms[5].id = S.facility.rooms[4].id;
            S.facility.rooms[6].id = 0;
            S.aliens[2].id = S.humans[2].id;                         // different kinds sharing an id is confusing but must not break refs
            var a = sim.g.AddItem(ItemData.All[0].id, 0); var b = sim.g.AddItem(ItemData.All[1].id, 0); b.id = a.id;
            S.nextId = 1;                                            // and the counter has been reset
            Assert.DoesNotThrow(() => SaveSystem.Sanitise(S));
            var g2 = new Game(S);
            Assert.AreEqual(n, S.humans.Count, "nobody may be deleted to fix an id clash");
            Assert.AreEqual(na, S.aliens.Count);
            Assert.AreEqual(nr, S.facility.rooms.Count);
            var seen = new HashSet<string>();
            foreach (var h in S.humans) Assert.IsTrue(seen.Add("h" + h.id), "duplicate human id " + h.id);
            foreach (var x in S.aliens) Assert.IsTrue(seen.Add("a" + x.id), "duplicate alien id " + x.id);
            foreach (var x in S.robots) Assert.IsTrue(seen.Add("r" + x.id), "duplicate robot id " + x.id);
            foreach (var x in S.facility.rooms) Assert.IsTrue(seen.Add("room" + x.id), "duplicate room id " + x.id);
            foreach (var x in S.items) Assert.IsTrue(seen.Add("item" + x.id), "duplicate item id " + x.id);
            int max = 0;
            foreach (var h in S.humans) max = Math.Max(max, h.id);
            foreach (var x in S.aliens) max = Math.Max(max, x.id);
            foreach (var x in S.facility.rooms) max = Math.Max(max, x.id);
            Assert.Greater(S.nextId, max);
            var sim2 = new Sim(g2, sim.wall, sim.local);
            Assert.DoesNotThrow(() => { sim2.Run(600); sim2.Jump(5 * 3600); });
        }

        [Test]
        public void Sanitise_IsIdempotent_OnHostileStates()
        {
            var sim = TestKit.RichWorld(3);
            var S = sim.S;
            S.humans[0].room = 99999; S.aliens[0].genome = null; S.res["food"] = double.NaN; S.humans[1].id = S.humans[0].id; S.facility.rooms[3].id = 0;
            SaveSystem.Sanitise(S);
            string once = TestKit.Json(S);
            SaveSystem.Sanitise(S);
            Assert.AreEqual(once, TestKit.Json(S));
        }

        [Test]
        public void Fuzzed_States_NeverThrow()
        {
            // Random vandalism of a real save's JSON values: whatever decodes must simulate.
            MidGame();
            string payload = Payload(midGameText);
            var rng = new Rng(2024);
            string[] junk = { "null", "-1", "99999999", "\"\"", "\"zzz\"", "[]", "{}", "true", "1e308", "-0.5" };
            int decoded = 0;
            for (int i = 0; i < 150; i++)
            {
                // Replace one JSON number/string value with junk.
                int pos = rng.Range(1, payload.Length - 1);
                int colon = payload.IndexOf(':', pos);
                if (colon < 0) continue;
                int end = colon + 1;
                int depth = 0; bool inStr = false;
                while (end < payload.Length)
                {
                    char c = payload[end];
                    if (inStr) { if (c == '\\') end++; else if (c == '"') inStr = false; }
                    else if (c == '"') inStr = true;
                    else if (c == '{' || c == '[') depth++;
                    else if (c == '}' || c == ']') { if (depth == 0) break; depth--; }
                    else if (c == ',' && depth == 0) break;
                    end++;
                }
                string mutated = payload.Substring(0, colon + 1) + junk[rng.Range(0, junk.Length)] + payload.Substring(end);
                string text = Reheader(mutated, SaveSystem.FormatVersion, GameState.CurrentVersion, 1);
                GameState s = null; string err = null; long seq; bool newer;
                Assert.DoesNotThrow(() => s = SaveSystem.Decode(text, out err, out seq, out newer), "decode threw on mutation " + i);
                if (s == null) continue;
                decoded++;
                var sim = new Sim(new Game(s), midGame.wall, midGame.local);
                Assert.DoesNotThrow(() => { sim.Run(60); sim.Jump(4 * 3600); sim.g.CollectAll(true); sim.g.AutoAssign(); }, "simulation threw on mutation " + i + " (" + mutated.Substring(Math.Max(0, colon - 40), Math.Min(80, mutated.Length - Math.Max(0, colon - 40))) + ")");
            }
            Assert.Greater(decoded, 50, "the fuzzer should mostly produce decodable states");
        }

        // ------------------------------------------------------------------ determinism across save/load

        static void AssertTwins(SimBot a, SimBot b, string when)
        {
            string ja = TestKit.Json(a.g.S), jb = TestKit.Json(b.g.S);
            Assert.AreEqual(ja, jb, when + ": " + TestKit.Diff(ja, jb));
        }

        static SimBot Reload(SimBot bot)
        {
            var store = new MemorySaveStore();
            SaveSystem.Save(store, TestKit.Slot, bot.g.S, bot.wall);
            var res = SaveSystem.Load(store, TestKit.Slot);
            Assert.IsNotNull(res.state);
            return new SimBot(new Game(res.state), bot.wall, bot.local) { skill = bot.skill };
        }

        [Test]
        public void TwoBots_SameSeed_PlayIdentically()
        {
            var a = new SimBot(777); var b = new SimBot(777);
            for (int d = 0; d < 3; d++) { a.PlayDay(2, 5); b.PlayDay(2, 5); }
            AssertTwins(a, b, "after 3 days");
        }

        [Test]
        public void DifferentSeeds_PlayDifferently()
        {
            var a = new SimBot(777); var b = new SimBot(778);
            a.PlayDay(1, 5); b.PlayDay(1, 5);
            Assert.AreNotEqual(TestKit.Json(a.g.S), TestKit.Json(b.g.S));
        }

        /// <summary>
        /// The twin test: two identical bots; one is saved, thrown away and reloaded at awkward
        /// moments (straight after creation, mid-session right after acting, after an absence).
        /// The two must stay byte-identical. Anything the simulation keeps outside the saved state shows up here.
        /// </summary>
        [Test]
        public void SaveAndLoad_AtAnyMoment_DoesNotChangeTheFuture()
        {
            var a = new SimBot(31337); var b = new SimBot(31337);
            // The dual-constructor SimBot derives its decision stream from the seed, so the reloaded
            // bot must not be re-seeded mid-run: keep bot b's driver and swap only its Game.
            b = Swap(b);                                // reload before the very first tick
            for (int d = 0; d < 5; d++)
            {
                for (int session = 0; session < 2; session++)
                {
                    a.g.BeginSession(); b.g.BeginSession();
                    a.Advance(1); b.Advance(1);
                    for (int i = 0; i < 70; i++)
                    {
                        a.Act(); b.Act();
                        if (i % 23 == 7) b = Swap(b);   // save immediately after a burst of player actions, before the next tick
                        a.Advance(5); b.Advance(5);
                        if (i % 31 == 11)
                        {
                            b = Swap(b);                // and immediately after a tick
                            // The host ticks every frame, so the first thing a loaded game sees is a tick.
                            a.g.Tick(a.wall, a.local); b.g.Tick(b.wall, b.local);
                        }
                    }
                    a.Act(); b.Act();
                    a.Away(session == 0 ? 3.5 : 17); b.Away(session == 0 ? 3.5 : 17);
                    b = Swap(b);
                    AssertTwins(a, b, "day " + d + " session " + session);
                }
            }
            Assert.Greater(a.g.S.day.survivalDay, 4);
            Assert.IsTrue(a.g.TutorialDone);
        }

        /// <summary>Replaces the bot's Game with a save/load copy while keeping the bot's own decision stream.</summary>
        static SimBot Swap(SimBot bot)
        {
            var store = new MemorySaveStore();
            SaveSystem.Save(store, TestKit.Slot, bot.g.S, bot.wall);
            var res = SaveSystem.Load(store, TestKit.Slot);
            Assert.IsNotNull(res.state, string.Join("; ", res.problems.ToArray()));
            bot.g = new Game(res.state);
            return bot;
        }

        [Test]
        public void ReloadedBot_ContinuesWithoutErrors_AndStaysHealthy()
        {
            var bot = MidGame();
            var copy = Reload(bot);
            for (int d = 0; d < 2; d++) copy.PlayDay(2, 5);
            var v = TestKit.Violations(copy.g);
            Assert.AreEqual(0, v.Count, TestKit.Report(v));
            Assert.Greater(copy.g.S.day.survivalDay, bot.g.S.day.survivalDay);
        }

        [Test]
        public void Loading_DoesNotAdvanceTheGame()
        {
            var bot = MidGame();
            string before = TestKit.Json(bot.g.S);
            var copy = Reload(bot);
            Assert.AreEqual(before, TestKit.Json(copy.g.S), "constructing a Game from a save changed the save");
        }
    }
}
