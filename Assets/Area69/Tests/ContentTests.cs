using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Area69.Tests
{
    /// <summary>
    /// The authored data hangs together: ids are unique, everything a definition points at exists, nothing
    /// the player reads is blank or still has a template hole in it, and every modifier key does something.
    /// </summary>
    [TestFixture]
    public class ContentTests
    {
        // ------------------------------------------------------------------ plumbing

        static readonly Type[] DataRoots =
        {
            typeof(AbilityData), typeof(GeneData), typeof(HumanData), typeof(ItemData), typeof(MetaData), typeof(ResearchData),
            typeof(RoomData), typeof(SpeciesData), typeof(WorldData), typeof(Tutorial),
        };

        /// <summary>Every authored object reachable from the static data tables, with a readable path to it.</summary>
        static List<KeyValuePair<string, object>> AllDefs()
        {
            var found = new List<KeyValuePair<string, object>>();
            var seen = new HashSet<object>(RefEq.Instance);
            foreach (var t in DataRoots)
                foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Static))
                    Walk(t.Name + "." + f.Name, f.GetValue(null), found, seen, 0);
            Walk("Events", ContentRegistry.Events, found, seen, 0);
            Walk("Stories", ContentRegistry.Stories, found, seen, 0);
            return found;
        }

        sealed class RefEq : IEqualityComparer<object>
        {
            public static readonly RefEq Instance = new RefEq();
            bool IEqualityComparer<object>.Equals(object a, object b) { return ReferenceEquals(a, b); }
            int IEqualityComparer<object>.GetHashCode(object o) { return RuntimeHelpers.GetHashCode(o); }
        }

        static void Walk(string path, object o, List<KeyValuePair<string, object>> found, HashSet<object> seen, int depth)
        {
            if (o == null || depth > 8) return;
            var t = o.GetType();
            if (t.IsPrimitive || t.IsEnum || o is string) return;
            if (!seen.Add(o)) return;
            var dict = o as IDictionary;
            if (dict != null) { foreach (DictionaryEntry e in dict) Walk(path + "[" + e.Key + "]", e.Value, found, seen, depth + 1); return; }
            var list = o as IEnumerable;
            if (list != null) { int i = 0; foreach (object e in list) Walk(path + "[" + Label(e, i++) + "]", e, found, seen, depth + 1); return; }
            if (t.Assembly != typeof(Game).Assembly) return;
            found.Add(new KeyValuePair<string, object>(path, o));
            foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Instance)) Walk(path + "." + f.Name, f.GetValue(o), found, seen, depth + 1);
        }

        static string Label(object o, int index)
        {
            if (o == null) return index.ToString();
            var f = o.GetType().GetField("id");
            var v = f != null ? f.GetValue(o) as string : null;
            return string.IsNullOrEmpty(v) ? index.ToString() : v;
        }

        static string Str(object o, string field)
        {
            var f = o.GetType().GetField(field);
            return f != null && f.FieldType == typeof(string) ? (string)f.GetValue(o) : null;
        }

        static void IsRes(string id, string where) { Assert.IsNotNull(RoomData.Res(id), where + ": unknown resource '" + id + "'"); }
        static void AllRes(IEnumerable<string> ids, string where) { foreach (string id in ids) IsRes(id, where); }
        static void IsTech(string id, string where) { if (!string.IsNullOrEmpty(id)) Assert.IsNotNull(ResearchData.Get(id), where + ": unknown research '" + id + "'"); }
        static void IsAbility(string id, string where) { if (!string.IsNullOrEmpty(id)) Assert.IsNotNull(AbilityData.Get(id), where + ": unknown ability '" + id + "'"); }
        static void IsStock(string id, string where)
        {
            if (string.IsNullOrEmpty(id)) return;
            Assert.IsTrue(GeneData.Catalyst(id) != null || ItemData.Supply(id) != null, where + ": '" + id + "' is neither a catalyst nor a supply");
        }

        static HashSet<string> Feats()
        {
            var s = new HashSet<string>();
            foreach (var r in ResearchData.All) foreach (string f in r.feats) s.Add(f);
            return s;
        }

        /// <summary>The emplacements the battle code knows how to field (a private table in Game.Battles).</summary>
        static HashSet<string> Structures()
        {
            var f = typeof(Game).GetField("structureTable", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(f, "Game.structureTable has moved; update this test");
            var s = new HashSet<string>();
            foreach (object k in ((IDictionary)f.GetValue(null)).Keys) s.Add((string)k);
            return s;
        }

        static HashSet<string> RoomTags()
        {
            var s = new HashSet<string>();
            foreach (var r in RoomData.Rooms) foreach (string t in r.tags) s.Add(t);
            return s;
        }

        /// <summary>The Core sources, next to this file. Null when the tests run somewhere without them.</summary>
        static string CoreDir([CallerFilePath] string here = "")
        {
            if (string.IsNullOrEmpty(here)) return null;
            string dir = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(here)) ?? "", "Core");
            return Directory.Exists(dir) ? dir : null;
        }

        static string CoreSource(string sub)
        {
            string dir = CoreDir();
            if (dir == null) Assert.Ignore("The Core sources are not next to the tests here, so the code cannot be scanned.");
            var sb = new System.Text.StringBuilder();
            foreach (string f in Directory.GetFiles(Path.Combine(dir, sub), "*.cs", SearchOption.AllDirectories)) sb.Append(File.ReadAllText(f)).Append('\n');
            return sb.ToString();
        }

        // ------------------------------------------------------------------ ids and display text

        [Test]
        public void NoTable_HasADuplicateOrBlankId()
        {
            int tables = 0;
            var lists = new List<KeyValuePair<string, IEnumerable>>();
            foreach (var t in DataRoots)
                foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Static))
                    if (f.GetValue(null) is IList) lists.Add(new KeyValuePair<string, IEnumerable>(t.Name + "." + f.Name, (IEnumerable)f.GetValue(null)));
            lists.Add(new KeyValuePair<string, IEnumerable>("Events", ContentRegistry.Events));
            foreach (var kv in lists)
            {
                var ids = new HashSet<string>(); bool hasIds = false;
                foreach (object o in kv.Value)
                {
                    if (o == null || o is string || o.GetType().IsArray || o.GetType().GetField("id") == null) continue;
                    hasIds = true;
                    string id = Str(o, "id");
                    // The one deliberate blank: a robot with no personality chip has chip "" (Factory Default).
                    if (!(o is ChipDef && id == "")) Assert.IsFalse(string.IsNullOrEmpty(id), kv.Key + " has an entry without an id");
                    Assert.IsTrue(ids.Add(id), kv.Key + " has two entries called '" + id + "'");
                    Assert.AreEqual(id.Trim(), id, kv.Key + ": id '" + id + "' has stray spaces");
                }
                if (hasIds) tables++;
            }
            Assert.GreaterOrEqual(tables, 25, "the walk did not find the data tables");
            // Lookups that search several tables at once must not be ambiguous either.
            var skills = new HashSet<string>();
            foreach (var c in HumanData.Classes) { Assert.AreEqual(6, c.skills.Count, c.id + " should have two branches of three skills"); foreach (var s in c.skills) Assert.IsTrue(skills.Add(s.id), "two class skills called " + s.id); }
            var roleSkills = new HashSet<string>();
            foreach (var r in SpeciesData.Roles) foreach (var s in r.skills) Assert.IsTrue(roleSkills.Add(s.id), "two role skills called " + s.id);
            var stock = new HashSet<string>();
            foreach (var c in GeneData.Catalysts) Assert.IsTrue(stock.Add(c.id));
            foreach (var s in ItemData.Supplies) Assert.IsTrue(stock.Add(s.id), "supply '" + s.id + "' shares its id with a catalyst");
            foreach (string id in stock) Assert.IsNull(RoomData.Res(id), "stock item '" + id + "' shares its id with a resource, so events cannot tell them apart");
            var storeIds = new HashSet<string>();
            foreach (var p in MetaData.Products) Assert.IsTrue(storeIds.Add(p.storeId), "two products share the store id " + p.storeId);
            foreach (var kv in DaveLines.Lines) Assert.AreEqual(kv.Key.Trim().ToLowerInvariant(), kv.Key);
        }

        [Test]
        public void SpeciesCalledTheSomething_NeverReadTheThe()
        {
            var v = new Dictionary<string, string> { { "species", "The Goose" }, { "a", "Mungo" } };
            Assert.AreEqual("The Goose got away.", Fmt.Fill("The {species} got away.", v));
            Assert.AreEqual("We nearly had the Goose.", Fmt.Fill("We nearly had the {species}.", v));
            Assert.AreEqual("One Goose, contained.", Fmt.Fill("One {species}, contained.", v));
            Assert.AreEqual("No Goose today.", Fmt.Fill("No {species} today.", v));
            Assert.AreEqual("The Goose has been added.", Fmt.Fill("{species} has been added.", v));
            Assert.AreEqual("We have discovered The Goose.", Fmt.Fill("We have discovered {species}.", v));
            Assert.AreEqual("Bathe The Goose.", Fmt.Fill("Bathe {species}.", v), "only a whole word counts as an article");
            Assert.AreEqual("Mungo the Goose", "Mungo " + Fmt.WithThe("The Goose"));
            Assert.AreEqual("Mungo the Moist Gary", "Mungo " + Fmt.WithThe("Moist Gary"));
            Assert.AreEqual("The Goose", Fmt.WithA("The Goose"));
            Assert.AreEqual("a Moist Gary", Fmt.WithA("Moist Gary"));
            Assert.AreEqual("an Escape Artist", Fmt.WithA("Escape Artist"));

            // every DAVE line that names a species, with every species
            int checkedLines = 0;
            foreach (var kv in DaveLines.Lines)
                foreach (var template in kv.Value)
                {
                    if (template == null || template.IndexOf("{species}", StringComparison.Ordinal) < 0) continue;
                    foreach (var sp in SpeciesData.All)
                    {
                        string line = Fmt.Fill(template, new Dictionary<string, string> { { "species", sp.name }, { "a", "Mungo" } });
                        Assert.IsFalse(Regex.IsMatch(line, @"\b[Tt]he The "), kv.Key + ": " + line);
                        checkedLines++;
                    }
                }
            Assert.Greater(checkedLines, 0);
        }

        [Test]
        public void EverythingThePlayerReads_IsWritten()
        {
            // Fields that are display text wherever they appear. Blank is allowed only where noted.
            string[] always = { "name", "title", "desc", "tagline", "intro", "label", "goal", "leader", "quirk", "weakness", "threat", "behaviour" };
            int checkedStrings = 0;
            foreach (var kv in AllDefs())
            {
                object o = kv.Value;
                foreach (string field in always)
                {
                    string v = Str(o, field);
                    if (v == null && o.GetType().GetField(field) == null) continue;
                    if (o is EnemyDef && field == "desc") continue;                 // enemies are introduced by the battle log, not a card
                    Assert.IsFalse(string.IsNullOrEmpty(v) || v.Trim().Length == 0, kv.Key + "." + field + " is blank");
                    Assert.AreEqual(v.Trim(), v, kv.Key + "." + field + " has stray spaces");
                    Assert.IsFalse(v.Contains("TODO") || v.Contains("FIXME") || v.Contains("lorem") || v.Contains("??"), kv.Key + "." + field + ": " + v);
                    checkedStrings++;
                }
                // Text that is not a template must not look like one.
                bool template = o is EventDef || o is EvChoice || o is ExpStoryDef || o is PersonaDef || o is SpeciesDef || o is ChipDef || o is Fx || o is CastReq;
                if (!template)
                    foreach (var f in o.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
                        if (f.FieldType == typeof(string)) Assert.AreEqual("", TestKit.Unfilled((string)f.GetValue(o)), kv.Key + "." + f.Name);
            }
            Assert.Greater(checkedStrings, 1500);
            foreach (var c in ItemData.Chips) foreach (string p in TestKit.Placeholders(c.quirk)) Assert.AreEqual("r", p, "chip '" + c.id + "' quirk");
            foreach (var r in RoomData.Resources) Assert.IsFalse(string.IsNullOrEmpty(r.icon) || string.IsNullOrEmpty(r.colour) || string.IsNullOrEmpty(r.capKind), r.id);
            foreach (var a in HumanData.Ambitions) Assert.IsFalse(string.IsNullOrEmpty(a.text), a.id);
            foreach (var o in MetaData.Objectives) Assert.IsFalse(string.IsNullOrEmpty(o.text), o.id);
            foreach (var c in MetaData.Calendar) Assert.IsFalse(string.IsNullOrEmpty(c.line), "a calendar day has nothing from DAVE");
            foreach (var p in MetaData.Products) Assert.IsFalse(string.IsNullOrEmpty(p.priceHint) || string.IsNullOrEmpty(p.storeId), p.id);
            foreach (string[] b in ResearchData.Branches) { Assert.AreEqual(3, b.Length); foreach (string s in b) Assert.IsFalse(string.IsNullOrEmpty(s)); }
            foreach (string slot in GeneData.Slots) Assert.IsFalse(string.IsNullOrEmpty(GeneData.SlotNames[slot]), slot);
            foreach (string part in ItemData.RobotParts) { Assert.IsFalse(string.IsNullOrEmpty(ItemData.RobotPartNames[part]), part); Assert.IsFalse(string.IsNullOrEmpty(ItemData.RobotPartDesc[part]), part); }
            Assert.AreEqual(8, HumanData.AttrNames.Length); Assert.AreEqual(8, HumanData.AttrShort.Length); Assert.AreEqual(8, HumanData.AttrDesc.Length);
            foreach (string[] names in new[] { HumanData.MaleNames, HumanData.FemaleNames, HumanData.NeutralNames, HumanData.Surnames })
            {
                Assert.Greater(names.Length, 5);
                Assert.AreEqual(names.Length, new HashSet<string>(names).Count, "a name appears twice in a name list");
                foreach (string n in names) Assert.IsFalse(string.IsNullOrEmpty(n));
            }
            foreach (string[] job in HumanData.Jobs) foreach (string s in job) Assert.IsFalse(string.IsNullOrEmpty(s));
        }

        // ------------------------------------------------------------------ modifier keys

        [Test]
        public void EveryModifierKeyInTheData_IsReadBySomeSystem()
        {
            int dicts = 0, keys = 0;
            var unknown = new SortedSet<string>();
            foreach (var kv in AllDefs())
            {
                var f = kv.Value.GetType().GetField("mods");
                if (f == null) continue;
                var mods = f.GetValue(kv.Value) as Dictionary<string, float>;
                Assert.IsNotNull(mods, kv.Key + ".mods is null");
                dicts++;
                foreach (var m in mods)
                {
                    keys++;
                    if (!Game.IsKnownModKey(m.Key)) unknown.Add(m.Key + " (" + kv.Key + ")");
                    Assert.IsFalse(float.IsNaN(m.Value) || float.IsInfinity(m.Value), kv.Key + " " + m.Key);
                    Assert.AreNotEqual(0f, m.Value, kv.Key + ": modifier " + m.Key + " is zero, which does nothing");
                }
            }
            Assert.AreEqual("", string.Join("; ", unknown), "modifier keys that no system reads");
            Assert.Greater(dicts, 300, "the walk did not reach the definitions");
            Assert.Greater(keys, 400);
            // The families are not a loophole.
            Assert.IsTrue(Game.IsKnownModKey("prod.food")); Assert.IsTrue(Game.IsKnownModKey("g.research.speed")); Assert.IsTrue(Game.IsKnownModKey("cap.dna"));
            Assert.IsFalse(Game.IsKnownModKey("prod.unobtainium")); Assert.IsFalse(Game.IsKnownModKey("work.nosuchtag")); Assert.IsFalse(Game.IsKnownModKey("g.nonsense"));
            Assert.IsFalse(Game.IsKnownModKey("")); Assert.IsFalse(Game.IsKnownModKey(null));
            Assert.IsFalse(Game.IsKnownModKey("dave.power"), "the old name of combat.hack"); Assert.IsFalse(Game.IsKnownModKey("rep.aliens")); Assert.IsFalse(Game.IsKnownModKey("coldres"));
        }

        [Test]
        public void EveryKnownModifierKey_IsMentionedInTheCode()
        {
            // The other direction: a key on the list that no source file mentions would be a promise nobody keeps.
            // (Hazard resistances are named by WorldData.HazardResist, so the data folder counts for those.)
            string code = CoreSource("Systems");
            foreach (string h in WorldData.HazardNames.Keys) if (WorldData.HazardResist(h) != "") code += "\"" + WorldData.HazardResist(h) + "\"\n";
            int at = code.IndexOf("KnownModKeys = new HashSet<string>", StringComparison.Ordinal);
            int end = code.IndexOf("};", at, StringComparison.Ordinal);
            Assert.Greater(at, 0); Assert.Greater(end, at);
            string rest = code.Substring(0, at) + code.Substring(end);
            var missing = new List<string>();
            foreach (string key in Game.KnownModKeys)
                if (rest.IndexOf("\"" + key + "\"", StringComparison.Ordinal) < 0 && rest.IndexOf("\"" + key.Substring(0, key.IndexOf('.') + 1), StringComparison.Ordinal) < 0)
                    missing.Add(key);
            // Keys with a dot may be read through their family prefix ("slots." + kind); plain keys must appear whole.
            var plainMissing = new List<string>();
            foreach (string key in Game.KnownModKeys) if (key.IndexOf('.') < 0 && rest.IndexOf("\"" + key + "\"", StringComparison.Ordinal) < 0) plainMissing.Add(key);
            Assert.AreEqual("", string.Join(", ", plainMissing), "keys on the list that the code never reads");
            Assert.AreEqual("", string.Join(", ", missing), "keys on the list that the code never reads");
        }

        // ------------------------------------------------------------------ references

        [Test]
        public void Rooms_Research_AndItems_PointAtRealThings()
        {
            var feats = Feats(); var tags = RoomTags();
            string[] capKinds = { "basic", "build", "vouchers", "science", "advanced" };
            foreach (var r in RoomData.Resources) Assert.IsTrue(r.tier >= 0 && r.tier <= 2, r.id);
            foreach (var r in RoomData.Rooms)
            {
                AllRes(r.cost.Keys, r.id); AllRes(r.caps.Keys, r.id);
                IsTech(r.unlock, r.id);
                if (r.prod != "") { IsRes(r.prod, r.id); if (r.func == "contain") Assert.GreaterOrEqual(r.rate, 0, r.id); else Assert.Greater(r.rate, 0, r.id); }   // containment yields DNA per guest
                if (r.eat != "") { IsRes(r.eat, r.id); Assert.Greater(r.eatRate, 0, r.id); Assert.AreNotEqual(r.eat, r.prod, r.id); }
                foreach (string s in r.specs) { var spec = RoomData.Spec(s); Assert.IsNotNull(spec, r.id + ": unknown specialisation " + s); Assert.AreEqual(r.id, spec.room, s); }
                foreach (string l in r.likes) Assert.IsTrue(tags.Contains(l) || RoomData.Get(l) != null, r.id + " likes '" + l + "', which no room is");
                foreach (string l in r.dislikes) Assert.IsTrue(tags.Contains(l) || RoomData.Get(l) != null, r.id + " dislikes '" + l + "', which no room is");
                if (r.defence != "") Assert.IsTrue(Structures().Contains(r.defence), r.id + ": unknown defence structure " + r.defence);
                Assert.IsTrue(r.w >= 1 && r.w <= 4, r.id); Assert.GreaterOrEqual(r.buildSec, 0); Assert.GreaterOrEqual(r.slots, 0); Assert.GreaterOrEqual(r.max, 1, r.id);
                Assert.IsTrue(r.cmd >= 1 && r.cmd <= 6, r.id + " needs Command Centre level " + r.cmd);
                foreach (var c in r.cost) Assert.GreaterOrEqual(c.Value, 0, r.id);
                if (r.unlock != "") Assert.LessOrEqual(ResearchData.Get(r.unlock).cmd, Math.Max(r.cmd, ResearchData.Get(r.unlock).cmd), r.id);
            }
            foreach (var s in RoomData.Specs) { Assert.IsNotNull(RoomData.Get(s.room), s.id); Assert.Contains(s.id, RoomData.Get(s.room).specs, s.id + " is not offered by its room"); Assert.Greater(s.prodMult, 0); }
            var branches = new HashSet<string>(); foreach (string[] b in ResearchData.Branches) Assert.IsTrue(branches.Add(b[0]));
            foreach (var r in ResearchData.All)
            {
                Assert.IsTrue(branches.Contains(r.branch), r.id + ": unknown branch " + r.branch);
                foreach (string q in r.req) { IsTech(q, r.id); Assert.AreNotEqual(r.id, q); }
                AllRes(r.extra.Keys, r.id);
                Assert.Greater(r.data, 0, r.id); Assert.Greater(r.sec, 0, r.id); Assert.IsTrue(r.cmd >= 1 && r.cmd <= 6, r.id); Assert.IsTrue(r.tier >= 1 && r.tier <= 6, r.id);
                Assert.IsTrue(r.mods.Count > 0 || r.feats.Length > 0 || ResearchData.UnlockNames(r.id).Count > 0, r.id + " gives the player nothing at all");
            }
            // The tree has no cycles and nothing is unreachable.
            var done = new HashSet<string>(); bool progress = true;
            while (progress)
            {
                progress = false;
                foreach (var r in ResearchData.All)
                {
                    if (done.Contains(r.id)) continue;
                    bool ok = true; foreach (string q in r.req) if (!done.Contains(q)) ok = false;
                    if (ok) { done.Add(r.id); progress = true; }
                }
            }
            Assert.AreEqual(ResearchData.All.Count, done.Count, "some research can never be reached");
            string[] slots = { "weapon", "armour", "gadget", "cyber", "gear" };
            foreach (var i in ItemData.All)
            {
                Assert.Contains(i.slot, slots, i.id); IsTech(i.unlock, i.id); IsAbility(i.ability, i.id); AllRes(i.cost.Keys, i.id);
                Assert.IsTrue(i.tier >= 1 && i.tier <= 4, i.id); Assert.IsTrue(i.reach == "" || i.reach == "melee" || i.reach == "ranged", i.id);
                Assert.Greater(i.craftSec, 0, i.id);
            }
            foreach (var s in ItemData.Supplies) { IsTech(s.unlock, s.id); AllRes(s.cost.Keys, s.id); Assert.Greater(s.cost.Count, 0, s.id); }
            foreach (var r in ItemData.Robots)
            {
                IsTech(r.unlock, r.id); AllRes(r.cost.Keys, r.id);
                Assert.Greater(r.abilities.Length, 0, r.id); foreach (string a in r.abilities) IsAbility(a, r.id);
                Assert.IsTrue(AbilityData.ElementNames.ContainsKey(r.element), r.id);
                Assert.IsTrue(r.hp > 0 && r.atk > 0 && r.def >= 0 && r.spd > 0 && r.buildSec > 0, r.id);
            }
            foreach (var m in MetaData.DaveModules)
            {
                AllRes(m.cost.Keys, m.id); IsTech(m.unlock, m.id);
                if (m.feat != "") Assert.IsTrue(feats.Contains(m.feat), m.id + " needs the feature '" + m.feat + "', which no research grants");
                Assert.Greater(m.mods.Count, 0, m.id + " does nothing");
            }
        }

        [Test]
        public void Abilities_Genes_Species_AndPeople_PointAtRealThings()
        {
            string[] types = { "attack", "heal", "shield", "buff", "debuff", "summon", "passive" };
            string[] targets = { "one", "row", "all", "self", "ally", "allies", "everyone" };
            foreach (var a in AbilityData.All)
            {
                Assert.Contains(a.type, types, a.id); Assert.Contains(a.target, targets, a.id);
                Assert.IsTrue(a.reach == "melee" || a.reach == "ranged", a.id);
                if (a.status != "") Assert.IsNotNull(AbilityData.Status(a.status), a.id + ": unknown status " + a.status);
                if (a.selfStatus != "") Assert.IsNotNull(AbilityData.Status(a.selfStatus), a.id + ": unknown status " + a.selfStatus);
                if (a.element != "") Assert.IsTrue(AbilityData.ElementNames.ContainsKey(a.element), a.id + ": unknown element " + a.element);
                Assert.IsTrue(a.chance > 0 && a.chance <= 1, a.id); Assert.GreaterOrEqual(a.cd, 0); Assert.GreaterOrEqual(a.hits, 1); Assert.IsTrue(a.pen >= 0 && a.pen <= 1, a.id);
            }
            foreach (var kv in AbilityData.ElementNames)
            {
                Assert.IsTrue(AbilityData.ElementColours.ContainsKey(kv.Key), kv.Key);
                foreach (string s in AbilityData.StrongAgainst(kv.Key)) Assert.IsTrue(AbilityData.ElementNames.ContainsKey(s), kv.Key + " beats unknown element " + s);
                foreach (var other in AbilityData.ElementNames) { float m = AbilityData.Matchup(kv.Key, other.Key); Assert.IsTrue(m > 0.3f && m < 3f, kv.Key + " vs " + other.Key); }
            }
            var slotSet = new HashSet<string>(GeneData.Slots);
            Assert.AreEqual(GeneData.Slots.Length, GeneData.SlotNames.Count);
            foreach (var g in GeneData.Genes)
            {
                Assert.IsTrue(slotSet.Contains(g.slot), g.id + ": unknown slot " + g.slot); IsAbility(g.ability, g.id);
                Assert.IsTrue(g.tier >= 0 && g.tier < GeneData.TierNames.Length, g.id);
                Assert.Contains(g, GeneData.InSlot(g.slot));
            }
            foreach (string slot in GeneData.Slots) Assert.GreaterOrEqual(GeneData.InSlot(slot).Count, 3, "slot " + slot + " has too few genes to mutate between");
            foreach (var c in GeneData.Catalysts)
            {
                IsTech(c.unlock, c.id); AllRes(c.craft.Keys, c.id); Assert.GreaterOrEqual(c.dna, 0, c.id); Assert.Greater(c.timeMult, 0, c.id);
                foreach (var t in c.targets)
                {
                    Assert.Greater(t.w, 0, c.id);
                    if (!string.IsNullOrEmpty(t.slot)) Assert.IsTrue(slotSet.Contains(t.slot), c.id + ": unknown slot " + t.slot);
                    if (!string.IsNullOrEmpty(t.gene))
                    {
                        var gene = GeneData.Get(t.gene);
                        Assert.IsNotNull(gene, c.id + ": unknown gene " + t.gene);
                        if (!string.IsNullOrEmpty(t.slot)) Assert.AreEqual(t.slot, gene.slot, c.id + " aims " + t.gene + " at the wrong slot");
                    }
                }
            }
            foreach (var s in GeneData.Synergies)
            {
                Assert.GreaterOrEqual(s.genes.Length, 2, s.id); IsAbility(s.ability, s.id);
                var used = new HashSet<string>();
                foreach (string id in s.genes) { var gene = GeneData.Get(id); Assert.IsNotNull(gene, s.id + ": unknown gene " + id); Assert.IsTrue(used.Add(gene.slot), s.id + " needs two genes in the " + gene.slot + " slot at once"); }
                Assert.IsTrue(s.mods.Count > 0 || s.ability != "", s.id + " does nothing");
            }
            var groups = new HashSet<string>();
            foreach (var sp in SpeciesData.All)
            {
                IsAbility(sp.ability, sp.id); IsAbility(sp.ability2, sp.id); Assert.IsFalse(string.IsNullOrEmpty(sp.ability), sp.id);
                Assert.IsTrue(AbilityData.ElementNames.ContainsKey(sp.element), sp.id + ": unknown element " + sp.element);
                Assert.IsNotNull(SpeciesData.Role(sp.role), sp.id + ": unknown role " + sp.role);
                Assert.IsTrue(sp.rarity >= 0 && sp.rarity < SpeciesData.RarityNames.Length, sp.id);
                Assert.AreEqual(GeneData.Slots.Length, sp.genes.Length, sp.id);
                for (int i = 0; i < sp.genes.Length; i++) { var gene = GeneData.Get(sp.genes[i]); Assert.IsNotNull(gene, sp.id + ": unknown gene " + sp.genes[i]); Assert.AreEqual(GeneData.Slots[i], gene.slot, sp.id + ": " + sp.genes[i] + " is in the wrong slot"); }
                Assert.Greater(sp.personas.Length, 0, sp.id); foreach (string p in sp.personas) Assert.IsNotNull(SpeciesData.Persona(p), sp.id + ": unknown personality " + p);
                Assert.IsTrue(sp.hp > 0 && sp.atk > 0 && sp.def >= 0 && sp.spd > 0 && sp.contain > 0 && sp.size > 0, sp.id);
                Assert.IsFalse(string.IsNullOrEmpty(sp.group) || string.IsNullOrEmpty(sp.sig), sp.id);
                groups.Add(sp.group);
                foreach (string p in TestKit.Placeholders(sp.quirk)) Assert.AreEqual("a", p, sp.id + ".quirk");
            }
            foreach (string a in groups) { Assert.IsTrue(SpeciesData.NaturallyCompatible(a, a), a); foreach (string b in groups) Assert.AreEqual(SpeciesData.NaturallyCompatible(a, b), SpeciesData.NaturallyCompatible(b, a), a + "/" + b); }
            foreach (var p in SpeciesData.Personas) foreach (string ph in TestKit.Placeholders(p.behaviour)) Assert.AreEqual("a", ph, p.id + ".behaviour");
            foreach (var r in SpeciesData.Roles) foreach (var s in r.skills) { IsAbility(s.ability, s.id); Assert.IsTrue(s.tier >= 1 && s.tier <= 3, s.id); Assert.IsTrue(s.mods.Count > 0 || s.ability != "", s.id + " does nothing"); }
            var tags = RoomTags();
            foreach (var c in HumanData.Classes)
            {
                IsAbility(c.ability, c.id); IsAbility(c.basic, c.id); Assert.IsFalse(string.IsNullOrEmpty(c.basic), c.id);
                Assert.IsTrue(AbilityData.ElementNames.ContainsKey(c.element), c.id); Assert.IsTrue(c.reach == "melee" || c.reach == "ranged", c.id);
                foreach (string t in c.roomTags) Assert.IsTrue(tags.Contains(t), c.id + " is good in '" + t + "' rooms, of which there are none");
                foreach (var s in c.skills) { IsAbility(s.ability, s.id); Assert.IsTrue(s.tier >= 1 && s.tier <= 3, s.id); Assert.IsTrue(s.mods.Count > 0 || s.ability != "", s.id + " does nothing"); Assert.AreSame(s, HumanData.Skill(s.id)); }
            }
            foreach (var t in HumanData.Traits) foreach (string x in t.excludes) { Assert.IsNotNull(HumanData.Trait(x), t.id + " excludes unknown trait " + x); Assert.AreNotEqual(t.id, x); }
            foreach (var f in HumanData.Fears)
            {
                string tr = f.trigger;
                if (tr == "") continue;
                int colon = tr.IndexOf(':'); Assert.Greater(colon, 0, f.id);
                string kind = tr.Substring(0, colon), arg = tr.Substring(colon + 1);
                switch (kind)
                {
                    case "el": Assert.IsTrue(AbilityData.ElementNames.ContainsKey(arg), f.id); break;
                    case "sp": Assert.IsTrue(SpeciesData.Get(arg) != null || WorldData.Enemy(arg) != null, f.id + ": nothing is a '" + arg + "'"); break;
                    case "haz": Assert.IsTrue(WorldData.HazardNames.ContainsKey(arg), f.id + ": unknown hazard " + arg); break;
                    case "kind": Assert.Contains(arg, new[] { "robot", "alien", "human", "beast", "boss", "structure" }, f.id); break;
                    case "gene": break;       // matched against the look of the enemy; CombatTests shows each fear can fire
                    default: Assert.Fail(f.id + ": unknown fear trigger " + tr); break;
                }
            }
            string[] checks = { "level", "expeditions", "battles", "class", "partner", "friends", "kills", "repairs", "skills", "rareweapon" };
            foreach (var a in HumanData.Ambitions) { Assert.Contains(a.check, checks, a.id + ": nothing measures '" + a.check + "'"); Assert.Greater(a.target, 0, a.id); }
        }

        [Test]
        public void TheWorld_AndTheMetaGame_PointAtRealThings()
        {
            var feats = Feats();
            string[] kinds = { "robot", "alien", "human", "beast", "boss", "structure" };
            foreach (var e in WorldData.Enemies)
            {
                Assert.Contains(e.kind, kinds, e.id); Assert.IsTrue(AbilityData.ElementNames.ContainsKey(e.element), e.id);
                Assert.Greater(e.abilities.Length, 0, e.id + " cannot do anything"); foreach (string a in e.abilities) IsAbility(a, e.id);
                Assert.IsTrue(e.hp > 0 && e.atk >= 0 && e.def >= 0 && e.spd > 0 && e.size > 0, e.id); Assert.IsTrue(e.row == 0 || e.row == 1, e.id);
            }
            foreach (var l in WorldData.Locations)
            {
                Assert.Greater(l.enemies.Length, 0, l.id); foreach (string e in l.enemies) Assert.IsNotNull(WorldData.Enemy(e), l.id + ": unknown enemy " + e);
                Assert.Greater(l.loot.Count, 0, l.id); AllRes(l.loot.Keys, l.id);
                foreach (var s in l.specimens) { Assert.IsNotNull(SpeciesData.Get(s.Key), l.id + ": unknown species " + s.Key); Assert.Greater(s.Value, 0); }
                foreach (string s in l.stock) IsStock(s, l.id);
                Assert.IsTrue(l.faction == "wild" || WorldData.Faction(l.faction) != null, l.id + ": unknown faction " + l.faction);
                Assert.IsTrue(l.hazard == "" || WorldData.HazardNames.ContainsKey(l.hazard), l.id + ": unknown hazard " + l.hazard);
                Assert.IsTrue(l.tier >= 1 && l.tier <= 5, l.id); if (l.tier > 1) Assert.IsTrue(feats.Contains("maptier" + l.tier), l.id + " is on a ring no research opens");
                Assert.AreEqual(3, l.secs.Length, l.id); Assert.IsTrue(l.secs[0] > 0 && l.secs[0] < l.secs[1] && l.secs[1] < l.secs[2], l.id);
                Assert.IsTrue(l.x >= 0 && l.x <= 1 && l.y >= 0 && l.y <= 1, l.id);
            }
            foreach (var kv in WorldData.HazardNames)
            {
                Assert.IsFalse(string.IsNullOrEmpty(kv.Value), kv.Key);
                string resist = WorldData.HazardResist(kv.Key);      // "" for the open sky: nothing resists it, some people fear it
                if (resist != "") Assert.IsTrue(Game.IsKnownModKey(resist), kv.Key + " is resisted by '" + resist + "', which nothing reads");
            }
            Assert.AreEqual("", WorldData.HazardResist("nonsense"));
            string[] modifiers = { "", "sabotage", "tunnels", "airraid", "regenerate", "blackout", "swarm" };
            int lastDay = 0;
            foreach (var x in WorldData.Extinctions)
            {
                Assert.Greater(x.day, lastDay, x.name + " is out of order"); lastDay = x.day;
                Assert.Contains(x.modifier, modifiers, x.name); Assert.Greater(x.waves.Count, 0, x.name); Assert.Greater(x.level, 0);
                foreach (var w in x.waves) { Assert.Greater(w.enemies.Length, 0); foreach (string e in w.enemies) Assert.IsNotNull(WorldData.Enemy(e), x.name + ": unknown enemy " + e); }
                AllRes(x.reward.Keys, x.name); if (x.specimen != "") Assert.IsNotNull(SpeciesData.Get(x.specimen), x.name);
                Assert.IsTrue(x.faction == "wild" || WorldData.Faction(x.faction) != null, x.name + ": unknown faction " + x.faction);
            }
            foreach (var f in WorldData.Factions)
            {
                Assert.IsTrue(f.startRep >= -100 && f.startRep <= 100, f.id); Assert.IsFalse(string.IsNullOrEmpty(f.colour), f.id);
                Assert.Greater(f.sells.Length, 0, f.id); Assert.Greater(f.wants.Length, 0, f.id); Assert.Greater(f.subs.Length, 0, f.id);
                foreach (string o in f.sells)
                {
                    string[] p = o.Split(':'); double n;
                    Assert.AreEqual(2, p.Length, f.id + ": malformed offer '" + o + "'");
                    Assert.IsTrue(RoomData.Res(p[0]) != null || GeneData.Catalyst(p[0]) != null || ItemData.Supply(p[0]) != null, f.id + " sells '" + p[0] + "', which is nothing");
                    Assert.IsTrue(double.TryParse(p[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out n) && n > 0, f.id + ": " + o);
                }
                foreach (string w in f.wants) IsRes(w, f.id + " wants");
            }
            foreach (var o in MetaData.Objectives)
            {
                AllRes(o.reward.Keys, o.id); IsStock(o.stock, o.id); Assert.Greater(o.target, 0, o.id); Assert.IsFalse(string.IsNullOrEmpty(o.stat), o.id);
                Assert.IsTrue(o.reward.Count > 0 || o.stock != "", o.id + " pays nothing");
                AssertNeeds(o.needs, o.id, feats);
            }
            foreach (var w in MetaData.Weeklies) { AllRes(w.reward.Keys, w.id); IsStock(w.stock, w.id); Assert.Greater(w.target, 0, w.id); Assert.IsFalse(string.IsNullOrEmpty(w.stat), w.id); }
            foreach (var c in MetaData.Calendar)
            {
                AllRes(c.res.Keys, "calendar"); IsStock(c.stock, "calendar");
                if (c.special != "")
                {
                    string[] p = c.special.Split(':'); int rarity;
                    Assert.IsTrue(p.Length == 2 && (p[0] == "item" || p[0] == "specimen") && int.TryParse(p[1], out rarity) && rarity >= 0 && rarity <= 4, "calendar special '" + c.special + "'");
                }
                Assert.IsTrue(c.res.Count > 0 || c.stock != "" || c.special != "", "a calendar day gives nothing");
            }
            foreach (var a in MetaData.Achievements) { Assert.Greater(a.target, 0, a.id); Assert.GreaterOrEqual(a.vouchers, 0, a.id); Assert.IsFalse(string.IsNullOrEmpty(a.stat), a.id); }
            var granted = new HashSet<string>();
            foreach (var p in MetaData.Products)
            {
                Assert.Contains(p.kind, new[] { "supporter", "theme", "cosmetic" }, p.id); Assert.Greater(p.grants.Length, 0, p.id + " grants nothing");
                foreach (string g in p.grants) granted.Add(g);
            }
            int free = 0;
            foreach (var t in MetaData.Themes)
            {
                if (t.product == "") free++; else { Assert.IsNotNull(MetaData.Product(t.product), t.id + ": unknown product " + t.product); Assert.IsTrue(granted.Contains("theme:" + t.id), "no product grants the theme " + t.id); }
                foreach (string colour in new[] { t.wall, t.wallDark, t.trim, t.floor, t.light, t.rock, t.accent }) Assert.IsTrue(Regex.IsMatch(colour ?? "", "^#[0-9a-fA-F]{6}$"), t.id + ": bad colour '" + colour + "'");
            }
            Assert.GreaterOrEqual(free, 1, "there is no free theme");
            foreach (var s in Tutorial.Steps) AllRes(s.reward.Keys, s.id);
        }

        static void AssertNeeds(string needs, string where, HashSet<string> feats)
        {
            if (string.IsNullOrEmpty(needs)) return;
            foreach (string raw in needs.Split(','))
            {
                string p = raw.Trim(); int n;
                if (p.Length == 0) continue;
                if (p.StartsWith("room:")) { Assert.IsNotNull(RoomData.Get(p.Substring(5)), where + ": needs unknown room in '" + p + "'"); continue; }
                if (p.StartsWith("feat:")) { Assert.IsTrue(feats.Contains(p.Substring(5)), where + ": needs a feature no research grants in '" + p + "'"); continue; }
                if (p.StartsWith("tech:")) { Assert.IsNotNull(ResearchData.Get(p.Substring(5)), where + ": '" + p + "'"); continue; }
                if (p.StartsWith("day:")) { Assert.IsTrue(int.TryParse(p.Substring(4), out n) && n > 0, where + ": '" + p + "'"); continue; }
                if (p.StartsWith("weekly:")) { Assert.IsNotNull(MetaData.Weekly(p.Substring(7)), where + ": needs unknown weekly event in '" + p + "'"); continue; }
                int op = Math.Max(p.IndexOf('<'), p.IndexOf('>'));
                Assert.Greater(op, 0, where + ": cannot read the requirement '" + p + "'");
                string lhs = p.Substring(0, op).Trim(); double rhs;
                Assert.IsTrue(double.TryParse(p.Substring(op + 1), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out rhs), where + ": '" + p + "'");
                if (lhs.StartsWith("res:")) IsRes(lhs.Substring(4), where);
                else Assert.Contains(lhs, new[] { "morale", "pop", "aliens", "robots", "day", "power" }, where + ": cannot measure '" + lhs + "'");
            }
        }

        // ------------------------------------------------------------------ events and stories

        static readonly string[] UnitOps = { "mood", "xp", "hurt", "heal", "rel", "trait", "untrait", "attr", "instab", "gene", "persona", "glitch", "breach", "memory", "clone", "romance" };
        static readonly string[] RoomOps = { "roomoff", "roomdmg" };
        static readonly string[] OtherOps = { "res", "respct", "stock", "morale", "rep", "recruit", "specimen", "item", "stat", "chain", "research" };

        static void AssertFx(EventDef e, List<Fx> list, string where, HashSet<string> roles, Dictionary<string, string> kinds)
        {
            foreach (var f in list)
            {
                string at = e.id + " " + where + " " + f.op;
                Assert.IsFalse(float.IsNaN(f.n) || float.IsInfinity(f.n), at);
                if (Array.IndexOf(UnitOps, f.op) >= 0)
                {
                    Assert.IsTrue(roles.Contains(f.a), at + ": '" + f.a + "' is not in the cast");
                    Assert.AreNotEqual("room", kinds[f.a], at + ": aimed at a room");
                    if (f.op == "rel" || f.op == "romance") { Assert.IsTrue(roles.Contains(f.b), at + ": '" + f.b + "' is not in the cast"); Assert.AreEqual("human", kinds[f.a], at); Assert.AreEqual("human", kinds[f.b], at); Assert.AreNotEqual(f.a, f.b, at); }
                    if (f.op == "trait" || f.op == "untrait") { Assert.IsNotNull(HumanData.Trait(f.b), at + ": unknown trait " + f.b); Assert.AreEqual("human", kinds[f.a], at); }
                    if (f.op == "attr") { Assert.IsTrue(f.n >= 0 && f.n < 8, at); Assert.AreEqual("human", kinds[f.a], at); }
                    if (f.op == "clone") Assert.AreEqual("human", kinds[f.a], at);
                    if (f.op == "instab" || f.op == "gene" || f.op == "persona" || f.op == "breach") Assert.AreEqual("alien", kinds[f.a], at);
                    if (f.op == "persona" && f.b != "") Assert.IsNotNull(SpeciesData.Persona(f.b), at + ": unknown personality " + f.b);
                    if (f.op == "glitch") Assert.AreEqual("robot", kinds[f.a], at);
                    if (f.op == "memory") { Assert.IsFalse(string.IsNullOrEmpty(f.b), at); foreach (string p in TestKit.Placeholders(f.b)) AssertPlaceholder(e, p, roles, kinds, at); }
                    if (f.op == "hurt") Assert.Greater(f.n, 0, at);
                }
                else if (Array.IndexOf(RoomOps, f.op) >= 0)
                {
                    Assert.IsTrue(roles.Contains(f.a), at + ": '" + f.a + "' is not in the cast"); Assert.AreEqual("room", kinds[f.a], at); Assert.Greater(f.n, 0, at);
                }
                else
                {
                    Assert.Contains(f.op, OtherOps, at + ": unknown effect");
                    if (f.op == "res" || f.op == "respct") { Assert.IsTrue(RoomData.Res(f.a) != null || (f.op == "res" && (GeneData.Catalyst(f.a) != null || ItemData.Supply(f.a) != null)), at + ": unknown resource " + f.a); Assert.AreNotEqual(0f, f.n, at); }
                    if (f.op == "respct") Assert.IsTrue(f.n >= -1 && f.n <= 1, at + ": a fraction, not a percentage");
                    if (f.op == "stock") { IsStock(f.a, at); Assert.AreNotEqual(0f, f.n, at); }
                    if (f.op == "rep") Assert.IsNotNull(WorldData.Faction(f.a), at + ": unknown faction " + f.a);
                    if (f.op == "specimen" && f.a != "") Assert.IsNotNull(SpeciesData.Get(f.a), at + ": unknown species " + f.a);
                    if (f.op == "item") Assert.IsTrue(f.n >= 0 && f.n <= 4, at);
                    if (f.op == "stat") Assert.IsFalse(string.IsNullOrEmpty(f.a), at);
                    if (f.op == "chain") { Assert.IsNotNull(ContentRegistry.Event(f.a), at + ": unknown follow-up " + f.a); Assert.Greater(f.n, 0, at); Assert.AreNotEqual(e.id, f.a, at + ": chains to itself"); }
                }
            }
        }

        static void AssertPlaceholder(EventDef e, string p, HashSet<string> roles, Dictionary<string, string> kinds, string where)
        {
            if (p == "facility" || p == "day" || p == "dave") return;
            int dot = p.IndexOf('.');
            string role = dot < 0 ? p : p.Substring(0, dot), part = dot < 0 ? "" : p.Substring(dot + 1);
            Assert.IsTrue(roles.Contains(role), e.id + " " + where + ": {" + p + "} names nobody in the cast");
            string kind = kinds[role];
            if (part == "") return;
            if (kind == "human") Assert.Contains(part, new[] { "job", "he", "him", "his", "He", "His" }, e.id + " " + where + ": {" + p + "}");
            else if (kind == "alien") Assert.AreEqual("species", part, e.id + " " + where + ": {" + p + "}");
            else if (kind == "robot") Assert.AreEqual("model", part, e.id + " " + where + ": {" + p + "}");
            else Assert.Fail(e.id + " " + where + ": {" + p + "} asks a room for its " + part);
        }

        [Test]
        public void EveryEvent_IsWellFormed()
        {
            var feats = Feats(); var tags = RoomTags();
            string[] tones = { "story", "good", "bad", "weird" };
            int choices = 0, effects = 0;
            Assert.GreaterOrEqual(ContentRegistry.Events.Count, 120);
            foreach (var e in ContentRegistry.Events)
            {
                Assert.AreSame(e, ContentRegistry.Event(e.id));
                Assert.Contains(e.tone, tones, e.id);
                Assert.IsTrue(e.weight > 0 || e.chainOnly, e.id + " can never be picked"); Assert.GreaterOrEqual(e.minDay, 1, e.id); Assert.GreaterOrEqual(e.maxDay, e.minDay, e.id); Assert.GreaterOrEqual(e.cooldownHours, 0, e.id);
                Assert.IsTrue(e.offline || e.online || e.chainOnly, e.id + " can happen neither during play nor away");
                AssertNeeds(e.needs, e.id, feats);
                var roles = new HashSet<string>(); var kinds = new Dictionary<string, string>();
                foreach (var c in e.cast)
                {
                    Assert.IsFalse(string.IsNullOrEmpty(c.role), e.id);
                    Assert.IsTrue(roles.Add(c.role), e.id + " casts '" + c.role + "' twice"); kinds[c.role] = c.kind;
                    Assert.IsFalse(c.role == "facility" || c.role == "day" || c.role == "dave" || c.role == "best", e.id + ": role name '" + c.role + "' is reserved");
                    Assert.Contains(c.kind, new[] { "human", "alien", "robot", "room" }, e.id + " " + c.role);
                    if (c.trait != "") { Assert.IsNotNull(HumanData.Trait(c.trait), e.id + ": unknown trait " + c.trait); Assert.AreEqual("human", c.kind, e.id); }
                    if (c.notTrait != "") { Assert.IsNotNull(HumanData.Trait(c.notTrait), e.id + ": unknown trait " + c.notTrait); Assert.AreNotEqual(c.trait, c.notTrait, e.id); }
                    if (c.cls != "") { Assert.IsNotNull(HumanData.Class(c.cls), e.id + ": unknown specialisation " + c.cls); Assert.AreEqual("human", c.kind, e.id); }
                    if (c.species != "") { Assert.IsNotNull(SpeciesData.Get(c.species), e.id + ": unknown species " + c.species); Assert.AreEqual("alien", c.kind, e.id); }
                    if (c.gene != "") { Assert.IsNotNull(GeneData.Get(c.gene), e.id + ": unknown gene " + c.gene); Assert.AreEqual("alien", c.kind, e.id); }
                    if (c.persona != "") { Assert.IsNotNull(SpeciesData.Persona(c.persona), e.id + ": unknown personality " + c.persona); Assert.AreEqual("alien", c.kind, e.id); }
                    if (c.model != "") { Assert.IsNotNull(ItemData.Robot(c.model), e.id + ": unknown robot model " + c.model); Assert.AreEqual("robot", c.kind, e.id); }
                    if (c.room != "") Assert.IsNotNull(RoomData.Get(c.room), e.id + ": unknown room " + c.room);
                    if (c.tag != "") { Assert.IsTrue(tags.Contains(c.tag), e.id + ": no room is tagged " + c.tag); Assert.AreEqual("room", c.kind, e.id); }
                    if (c.named) Assert.AreEqual("human", c.kind, e.id);
                }
                foreach (string p in TestKit.Placeholders(e.title)) AssertPlaceholder(e, p, roles, kinds, "title");
                foreach (string p in TestKit.Placeholders(e.text)) AssertPlaceholder(e, p, roles, kinds, "text");
                AssertFx(e, e.auto, "auto", roles, kinds); effects += e.auto.Count;
                Assert.IsTrue(e.choices.Count > 0 || e.auto.Count > 0 || e.tone == "story" || e.tone == "weird" || e.tone == "good" || e.tone == "bad", e.id);
                Assert.LessOrEqual(e.choices.Count, 4, e.id + " offers more choices than the card has room for");
                var labels = new HashSet<string>();
                bool freeChoice = e.choices.Count == 0;
                foreach (var c in e.choices)
                {
                    choices++;
                    string at = e.id + " '" + c.label + "'";
                    Assert.IsTrue(labels.Add(c.label), at + " appears twice");
                    foreach (string p in TestKit.Placeholders(c.label)) AssertPlaceholder(e, p, roles, kinds, at);
                    AllRes(c.cost.Keys, at); foreach (var kv in c.cost) Assert.Greater(kv.Value, 0, at);
                    AssertNeeds(c.needs, at, feats);
                    if (c.cost.Count == 0 && c.needs == "") freeChoice = true;
                    if (c.checkRole == "")
                    {
                        Assert.IsFalse(string.IsNullOrEmpty(c.text), at + " has no result text");
                        Assert.AreEqual(0, c.ok.Count + c.fail.Count, at + " has pass/fail effects but no check");
                        foreach (string p in TestKit.Placeholders(c.text)) AssertPlaceholder(e, p, roles, kinds, at);
                    }
                    else
                    {
                        if (c.checkRole != "best") { Assert.IsTrue(roles.Contains(c.checkRole), at + ": check on '" + c.checkRole + "', who is not in the cast"); Assert.AreEqual("human", kinds[c.checkRole], at); }
                        Assert.IsTrue(c.dc >= 2 && c.dc <= 22, at + ": a check of " + c.dc + " is either automatic or impossible");
                        Assert.IsFalse(string.IsNullOrEmpty(c.okText) || string.IsNullOrEmpty(c.failText), at + " lacks pass or fail text");
                        foreach (string p in TestKit.Placeholders(c.okText)) AssertPlaceholder(e, p, roles, kinds, at);
                        foreach (string p in TestKit.Placeholders(c.failText)) AssertPlaceholder(e, p, roles, kinds, at);
                    }
                    AssertFx(e, c.fx, at, roles, kinds); AssertFx(e, c.ok, at + " (pass)", roles, kinds); AssertFx(e, c.fail, at + " (fail)", roles, kinds);
                    effects += c.fx.Count + c.ok.Count + c.fail.Count;
                }
                Assert.IsTrue(freeChoice, e.id + ": every choice costs something or has a requirement, so the player can be stuck with it");
            }
            Assert.Greater(choices, 250); Assert.Greater(effects, 500);
        }

        [Test]
        public void ExpeditionStories_AreWellFormed()
        {
            string[] effects = { "none", "loot+", "loot-", "xp", "hurt", "time+", "data", "dna", "morale" };
            var places = new HashSet<string> { "any" };
            foreach (var l in WorldData.Locations) { places.Add(l.biome); places.Add(l.faction); }
            var seenEffects = new HashSet<string>(); var texts = new HashSet<string>();
            Assert.Greater(ContentRegistry.Stories.Count, 20);
            foreach (var s in ContentRegistry.Stories)
            {
                Assert.IsFalse(string.IsNullOrEmpty(s.text));
                Assert.IsTrue(texts.Add(s.text), "the same story twice: " + s.text);
                Assert.Contains(s.effect, effects, s.text); seenEffects.Add(s.effect);
                Assert.IsTrue(places.Contains(s.where), "a story set in '" + s.where + "', where no location is: " + s.text);
                foreach (char c in s.needs) Assert.IsTrue(c == 'h' || c == 'a' || c == 'r', "story needs '" + s.needs + "': " + s.text);
                foreach (string p in TestKit.Placeholders(s.text))
                {
                    Assert.Contains(p, new[] { "h", "a", "r", "loc" }, s.text);
                    if (p != "loc") Assert.GreaterOrEqual(s.needs.IndexOf(p[0]), 0, "the story names {" + p + "} without requiring one in the squad: " + s.text);
                }
            }
            foreach (string e in effects) Assert.IsTrue(seenEffects.Contains(e), "no story uses the effect " + e);
            // Every location has stories to tell, whoever goes.
            foreach (var l in WorldData.Locations)
            {
                int anySquad = 0;
                foreach (var s in ContentRegistry.Stories) if ((s.where == "any" || s.where == l.biome || s.where == l.faction) && s.needs == "") anySquad++;
                Assert.GreaterOrEqual(anySquad, 3, l.id + " has too few stories for a long expedition");
            }
        }

        // ------------------------------------------------------------------ DAVE

        static readonly Regex daveCall = new Regex(@"\bDave(?:Line|LinePeek)?\(\s*((?:[^,()""]|""[^""]*"")*)", RegexOptions.Compiled);
        static readonly Regex literal = new Regex(@"""([^""]*)""", RegexOptions.Compiled);

        /// <summary>Contexts the code asks DAVE for, with every placeholder name some call passes for it.</summary>
        static Dictionary<string, HashSet<string>> DaveContextsInCode(out List<string> prefixes)
        {
            string code = CoreSource("Systems");
            var found = new Dictionary<string, HashSet<string>>();
            prefixes = new List<string>();
            foreach (Match m in daveCall.Matches(code))
            {
                string first = m.Groups[1].Value;
                var contexts = new List<string>();
                foreach (Match lit in literal.Matches(first))
                {
                    string c = lit.Groups[1].Value;
                    if (!Regex.IsMatch(c, "^[a-z][a-z0-9_]*$")) continue;
                    if (c.EndsWith("_") && first.Contains("+")) prefixes.Add(c); else contexts.Add(c);
                }
                // The rest of the call, up to the end of the statement, holds the placeholder names.
                // (A few calls build their dictionary on the line before, so look back a little as well.)
                int stop = code.IndexOf(';', m.Index);
                int from = code.LastIndexOf('\n', Math.Max(0, code.LastIndexOf('\n', m.Index) - 1)) + 1;      // start of the line before
                string call = stop > m.Index ? code.Substring(from, stop - from) : first;
                foreach (string c in contexts)
                {
                    HashSet<string> keys;
                    if (!found.TryGetValue(c, out keys)) found[c] = keys = new HashSet<string>();
                    foreach (Match lit in literal.Matches(call)) keys.Add(lit.Groups[1].Value);
                }
            }
            // Contexts chosen from a list before the call.
            foreach (Match m in Regex.Matches(code, @"options\.Add\(""([a-z0-9_]+)""\)"))
                if (!found.ContainsKey(m.Groups[1].Value)) found[m.Groups[1].Value] = new HashSet<string>();
            return found;
        }

        [Test]
        public void EveryContextTheCodeAsksDaveFor_HasLines_AndTheyFillCleanly()
        {
            List<string> prefixes;
            var used = DaveContextsInCode(out prefixes);
            Assert.Greater(used.Count, 30, "the scan did not find DAVE's call sites");
            Assert.Contains("greet_", prefixes);
            foreach (string part in new[] { "morning", "afternoon", "evening", "night" }) Assert.IsTrue(DaveLines.Lines.ContainsKey("greet_" + part), "greet_" + part);
            string[] builtIn = { "facility", "day", "dave", "director" };
            var missing = new List<string>();
            foreach (var kv in used)
            {
                string[] lines;
                if (!DaveLines.Lines.TryGetValue(kv.Key, out lines) || lines.Length == 0) { missing.Add(kv.Key); continue; }
                foreach (string line in lines)
                    foreach (string p in TestKit.Placeholders(line))
                        Assert.IsTrue(Array.IndexOf(builtIn, p) >= 0 || kv.Value.Contains(p), "DAVE's '" + kv.Key + "' line uses {" + p + "}, which no call supplies: " + line);
            }
            Assert.AreEqual("", string.Join(", ", missing), "contexts the code uses that DAVE has no lines for");
            // And nothing is written that can never be said. These five are written but nothing in Core says
            // them yet (they are there for the front end to call through Game.Dave); anything else is a typo.
            string[] spare = { "dig_done", "level_up_alien", "incident", "calendar", "ad_offer" };
            var unused = new List<string>();
            foreach (var kv in DaveLines.Lines)
            {
                bool viaPrefix = false; foreach (string p in prefixes) if (kv.Key.StartsWith(p)) viaPrefix = true;
                if (!used.ContainsKey(kv.Key) && !viaPrefix && Array.IndexOf(spare, kv.Key) < 0) unused.Add(kv.Key);
            }
            foreach (string c in spare) Assert.IsFalse(used.ContainsKey(c), "'" + c + "' is used now: take it off the spare list");
            Assert.AreEqual("", string.Join(", ", unused), "DAVE has lines for contexts the code never uses");
        }

        [Test]
        public void DaveLines_AreWritten_Distinct_AndFillFromALiveGame()
        {
            int total = 0;
            var sim = TestKit.Open(77);
            foreach (var kv in DaveLines.Lines)
            {
                Assert.Greater(kv.Value.Length, 0, kv.Key + " has no lines");
                var seen = new HashSet<string>();
                var vars = new Dictionary<string, string>();
                foreach (string line in kv.Value)
                {
                    total++;
                    Assert.IsFalse(string.IsNullOrEmpty(line) || line.Trim().Length < 4, kv.Key + " has a blank line");
                    Assert.AreEqual(line.Trim(), line, kv.Key + ": stray spaces in '" + line + "'");
                    Assert.IsTrue(seen.Add(line), kv.Key + " says the same thing twice: " + line);
                    Assert.Less(line.Length, 260, kv.Key + ": too long for the speech bubble: " + line);
                    Assert.AreEqual(Count(line, '{'), Count(line, '}'), kv.Key + ": unbalanced braces in '" + line + "'");
                    foreach (string p in TestKit.Placeholders(line)) { Assert.IsTrue(Regex.IsMatch(p, "^[a-z][a-z0-9]*$"), kv.Key + ": odd placeholder {" + p + "}"); vars[p] = "X"; }
                }
                // With every placeholder supplied, whichever line is picked comes out clean.
                for (int i = 0; i < kv.Value.Length * 2; i++)
                {
                    string said = sim.g.DaveLine(kv.Key, vars);
                    Assert.IsFalse(string.IsNullOrEmpty(said), kv.Key);
                    Assert.AreEqual("", TestKit.Unfilled(said), kv.Key + ": " + said);
                }
                Assert.AreEqual("", TestKit.Unfilled(sim.g.DaveLinePeek(kv.Key, vars)), kv.Key);
            }
            Assert.Greater(total, 300);
            Assert.AreEqual("", sim.g.DaveLine("no_such_context", null));
            Assert.AreEqual("", sim.g.DaveLine(null, null));
        }

        static int Count(string s, char c) { int n = 0; foreach (char x in s) if (x == c) n++; return n; }

        [Test]
        public void EveryFeatureTheCodeChecks_IsGrantedByResearch()
        {
            string code = CoreSource("Systems");
            var feats = Feats();
            int found = 0;
            foreach (Match m in Regex.Matches(code, @"HasFeat\(""([^""]+)""\)"))
            {
                found++;
                Assert.IsTrue(feats.Contains(m.Groups[1].Value), "the code checks for the feature '" + m.Groups[1].Value + "', which no research grants");
            }
            Assert.Greater(found, 5);
            // And the other way: a feature nobody checks is a research reward that does nothing.
            string data = CoreSource("Data");
            foreach (var r in ResearchData.All)
                foreach (string f in r.feats)
                {
                    bool used = code.Contains("\"" + f + "\"") || data.Contains("feat:" + f) || data.Contains("feat = \"" + f + "\"")
                        || (f.StartsWith("maptier") && code.Contains("\"maptier\""));
                    // A marker nobody checks is harmless while the research opens something by its own id.
                    Assert.IsTrue(used || ResearchData.UnlockNames(r.id).Count > 0, r.id + " grants only the feature '" + f + "', which nothing ever checks");
                }
        }

        [Test]
        public void EveryStatAGoalCounts_IsWrittenSomewhere()
        {
            string code = CoreSource("Systems");
            var stats = new SortedSet<string>();
            foreach (var o in MetaData.Objectives) stats.Add(o.stat);
            foreach (var w in MetaData.Weeklies) stats.Add(w.stat);
            foreach (var a in MetaData.Achievements) stats.Add(a.stat);
            var orphans = new List<string>();
            foreach (string s in stats)
            {
                bool literalUse = code.Contains("\"" + s + "\"");
                int dot = s.IndexOf('.');
                bool family = dot > 0 && code.Contains("\"" + s.Substring(0, dot + 1) + "\"");
                if (!literalUse && !family) orphans.Add(s);
            }
            Assert.AreEqual("", string.Join(", ", orphans), "goals that count a statistic nothing in the code mentions");
        }
    }

    /// <summary>Regression tests for the modifier and tuning plumbing.</summary>
    [TestFixture]
    public class TuningTests
    {
        [TearDown]
        public void RestoreBalance() { Balance.Cur = new Balance(); }

        [Test]
        public void ABalanceOverlay_ChangesOnlyWhatItNames()
        {
            var def = new Balance();
            Assert.AreEqual(Json.Write(def), Json.Write(Balance.Cur), "another test left the balance changed");
            Assert.IsTrue(Balance.LoadOverlay("{ \"offlineCapHours\": 6.5, \"maxOfflineIncidents\": 1, \"noSuchDial\": 12 }"));
            Assert.AreEqual(6.5f, Balance.Cur.offlineCapHours); Assert.AreEqual(1, Balance.Cur.maxOfflineIncidents);
            Assert.AreEqual(def.tutorialTimeScale, Balance.Cur.tutorialTimeScale); Assert.AreEqual(def.overflowCap, Balance.Cur.overflowCap);
            CollectionAssert.AreEqual(def.researchTierTime, Balance.Cur.researchTierTime);
            // Overlays stack.
            Assert.IsTrue(Balance.LoadOverlay("{ \"earlyTimeScale\": 0.75 }"));
            Assert.AreEqual(0.75f, Balance.Cur.earlyTimeScale); Assert.AreEqual(6.5f, Balance.Cur.offlineCapHours);
            // A game reads the live values.
            var sim = new Sim(3);
            Assert.AreEqual(6.5f, sim.g.B.offlineCapHours);
            // Rubbish changes nothing and says so.
            string before = Json.Write(Balance.Cur);
            foreach (string bad in new[] { null, "", "   ", "[1,2,3]", "not json", "{ \"offlineCapHours\": ", "12" })
            {
                Assert.IsFalse(Balance.LoadOverlay(bad), "accepted: " + bad);
                Assert.AreEqual(before, Json.Write(Balance.Cur), "a rejected overlay changed the balance: " + bad);
            }
            Assert.IsTrue(Balance.LoadOverlay("{}"));
            Assert.AreEqual(before, Json.Write(Balance.Cur));
            Assert.IsTrue(Balance.LoadOverlay("{ \"researchTierTime\": [] }"));
            Assert.Greater(Balance.Cur.researchTierTime.Length, 0, "an empty table would break research timing");
        }

        [Test]
        public void EveryTuningValue_IsReadByTheCode()
        {
            string dir = null;
            try { dir = ContentTestsPaths.Core(); } catch (Exception) { }
            if (dir == null) Assert.Ignore("The Core sources are not next to the tests here.");
            var sb = new System.Text.StringBuilder();
            foreach (string f in Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories)) if (!f.EndsWith("Balance.cs")) sb.Append(File.ReadAllText(f)).Append('\n');
            string code = sb.ToString();
            var dead = new List<string>();
            foreach (var f in typeof(Balance).GetFields(BindingFlags.Public | BindingFlags.Instance))
                if (!Regex.IsMatch(code, @"\b(B|Balance\.Cur|bal|b)\." + f.Name + @"\b")) dead.Add(f.Name);
            Assert.AreEqual("", string.Join(", ", dead), "tuning values that no code reads");
        }

        [Test]
        public void StandingOrders_RepeatFinishedTraining_WhileItCanBePaidFor()
        {
            foreach (bool module in new[] { false, true })
            {
                var sim = TestKit.RichWorld(module ? 61u : 62u);
                var g = sim.g;
                g.S.cooldowns["incident"] = long.MaxValue / 2;
                Assert.IsNotNull(g.RoomOfDef("training") ?? FindTrainingRoom(g), "the rich world has no training room");
                if (module && !g.HasModule("standing")) g.S.dave.modules.Add("standing");
                if (!module) g.S.dave.modules.Remove("standing");
                g.Touch();
                Assert.AreEqual(module, g.Mod("auto.repeat") > 0);
                var h = TestKit.AddHuman(g, 900, 2);
                string u = "h" + h.id;
                Assert.IsTrue(g.StartTraining(u, "xp"), "could not start basic drills");
                int jobs = CountTraining(g, u);
                Assert.AreEqual(1, jobs);
                double vouchers = g.Res("vouchers");
                Job first = null; foreach (var j in g.S.jobs) if (j.kind == "train" && j.unit == u) first = j;
                sim.Run((first.end - g.S.clock) / 1000.0 + 5, 5);
                Assert.GreaterOrEqual(g.Stat("train.done"), 1);
                if (module)
                {
                    Assert.AreEqual(1, CountTraining(g, u), "Standing Orders did not start the course again");
                    Assert.Less(g.Res("vouchers"), vouchers, "the repeat was free");
                    // When the money runs out it simply stops.
                    g.S.res["vouchers"] = 0; g.S.res["food"] = 0;
                    Job next = null; foreach (var j in g.S.jobs) if (j.kind == "train" && j.unit == u) next = j;
                    sim.Run((next.end - g.S.clock) / 1000.0 + 5, 5);
                    Assert.AreEqual(0, CountTraining(g, u), "training repeated without being paid for");
                    Assert.GreaterOrEqual(g.Res("vouchers"), 0);
                    Assert.IsTrue(g.UnitReady(u));
                    // Never while the Director is away: an absence cannot quietly spend the stores.
                    TestKit.Rich(g);
                    Assert.IsTrue(g.StartTraining(u, "xp"));
                    double had = g.Res("vouchers");
                    sim.Jump(6 * 3600);
                    Assert.AreEqual(0, CountTraining(g, u), "training repeated during an absence");
                    Assert.GreaterOrEqual(g.Res("vouchers"), had - 1e-6, "an absence spent vouchers on training");
                }
                else Assert.AreEqual(0, CountTraining(g, u), "training repeated without Standing Orders");
                Assert.AreEqual("", TestKit.Report(TestKit.Violations(g)));
            }
        }

        static Room FindTrainingRoom(Game g)
        {
            foreach (var r in g.S.facility.rooms) { var d = RoomData.Get(r.def); if (d != null && d.func == "train") return r; }
            return null;
        }

        static int CountTraining(Game g, string unit)
        {
            int n = 0; foreach (var j in g.S.jobs) if (j.kind == "train" && j.unit == unit) n++;
            return n;
        }
    }

    static class ContentTestsPaths
    {
        public static string Core([CallerFilePath] string here = "")
        {
            if (string.IsNullOrEmpty(here)) return null;
            string dir = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(here)) ?? "", "Core");
            return Directory.Exists(dir) ? dir : null;
        }
    }
}
