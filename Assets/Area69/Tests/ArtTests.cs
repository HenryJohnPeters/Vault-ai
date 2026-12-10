using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using NUnit.Framework;
using Area69;
using Area69.Art;

namespace Area69.Tests
{
    /// <summary>
    /// The procedural art layer: nothing throws (including for ids that do not exist), drawing is a pure
    /// function of its arguments, different things look different, everything stays in (or very near) its
    /// box and within a path budget, and the software rasteriser and PNG encoder produce what they claim.
    /// </summary>
    [TestFixture]
    public class ArtTests
    {
        delegate void Draw(Painter p);

        /// <summary>Backend that records the bounding box of everything emitted, and how much was painted.</summary>
        sealed class Probe : IPainterBackend
        {
            public float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            public int paints, points;
            public bool bad;
            void P(float x, float y)
            {
                if (float.IsNaN(x) || float.IsInfinity(x) || float.IsNaN(y) || float.IsInfinity(y)) { bad = true; return; }
                points++;
                if (x < minX) minX = x; if (x > maxX) maxX = x; if (y < minY) minY = y; if (y > maxY) maxY = y;
            }
            public void BeginPath() { }
            public void MoveTo(float x, float y) { P(x, y); }
            public void LineTo(float x, float y) { P(x, y); }
            public void CubicTo(float c1x, float c1y, float c2x, float c2y, float x, float y) { P(c1x, c1y); P(c2x, c2y); P(x, y); }
            public void ClosePath() { }
            public void Fill(Col colour) { paints++; if (float.IsNaN(colour.r + colour.g + colour.b + colour.a)) bad = true; }
            public void Stroke(Col colour, float width, bool roundCaps) { paints++; if (float.IsNaN(width) || float.IsInfinity(width) || width < 0) bad = true; }
        }

        sealed class Piece
        {
            public string kind, name; public float w, h; public Draw draw; public int budget;
            public override string ToString() { return kind + ":" + name; }
        }

        static string Svg(Draw d, float w, float h)
        {
            var b = new SvgBackend();
            d(new Painter(b));
            return b.ToSvg(w, h);
        }

        static int Paths(Draw d)
        {
            var b = new SvgBackend();
            d(new Painter(b));
            return b.PathCount;
        }

        // ------------------------------------------------------------------ the catalogue

        static Genome Base(int hue, int hue2)
        {
            var g = new Genome { hue = hue, hue2 = hue2, size = 1f, lookSeed = 4242 };
            string[] d = { "blob", "smooth", "two", "grin", "stubby", "stubs", "bare", "bald", "simple", "plain" };
            for (int i = 0; i < d.Length && i < GeneData.Slots.Length; i++) g.slots[GeneData.Slots[i]] = new GenePair { a = d[i], b = d[i] };
            return g;
        }

        static Genome With(string slot, string gene)
        {
            var g = Base(20, 200);
            g.slots[slot] = new GenePair { a = gene, b = gene };
            return g;
        }

        static HumanLook Look(int i)
        {
            return new HumanLook { skin = i % 6, hair = i % 10, hairCol = i % 7, face = i % 5, eyes = i % 6, mouth = i % 6, extra = i % 9, outfit = i % 6, body = i % 4 };
        }

        static readonly string[] Moods = { "idle", "happy", "angry", "sleepy", "hurt", "loose" };
        static readonly string[] Features = { "", "ore", "spring", "fungus", "crystal", "ruin", "hotrock", "void", "fossil", "cache", "pipe" };
        static readonly string[] UiIcons = ("build dig people aliens robots lab research craft map battle shop settings codex calendar trophy dave lock check cross plus minus info warn clock heart star skull share " +
            "back close menu play pause speed gift ad sound music haptic save trash edit swap up down left right home incident report trade weekly daily shield sword boot brain dna egg").Split(' ');

        static List<string> IconIds()
        {
            var ids = new List<string>();
            foreach (var r in RoomData.Resources) ids.Add(r.id);
            ids.AddRange(new[] { "infra", "science", "military", "life" });
            foreach (var rd in RoomData.Rooms) if (!string.IsNullOrEmpty(rd.cat)) ids.Add(rd.cat);
            ids.AddRange(AbilityData.ElementNames.Keys);
            ids.AddRange(new[] { "weapon", "armour", "gadget", "cyber", "gear" });
            foreach (var it in ItemData.All) if (!string.IsNullOrEmpty(it.slot)) ids.Add(it.slot);
            foreach (var c in GeneData.Catalysts) ids.Add(c.kind);
            foreach (var f in WorldData.Factions) ids.Add(f.id);
            foreach (var s in AbilityData.Statuses) ids.Add(s.id);
            ids.AddRange(UiIcons);
            var seen = new HashSet<string>(); var o = new List<string>();
            foreach (string id in ids) if (seen.Add(id)) o.Add(id);
            return o;
        }

        static void Add(List<Piece> o, string kind, string name, float w, float h, int budget, Draw d)
        {
            o.Add(new Piece { kind = kind, name = name, w = w, h = h, draw = d, budget = budget });
        }

        /// <summary>Every drawable thing in the game at a typical size. t = animation time.</summary>
        static List<Piece> Everything(float t)
        {
            var o = new List<Piece>();
            var theme = MetaData.Theme("default");
            foreach (var sp in SpeciesData.All)
            {
                var g = CreatureArt.DefaultGenome(sp.id); string id = sp.id;
                Add(o, "creature", id, 120, 120, 70, p => CreatureArt.Draw(p, 120, 120, g, id, t));
                Add(o, "silhouette", id, 120, 120, 70, p => CreatureArt.DrawSilhouette(p, 120, 120, id));
            }
            foreach (string slot in GeneData.Slots)
                foreach (var gd in GeneData.InSlot(slot))
                {
                    var g = With(slot, gd.id); string m = Moods[o.Count % Moods.Length];
                    Add(o, "creature", slot + "=" + gd.id + " " + m, 120, 120, 70, p => CreatureArt.Draw(p, 120, 120, g, "", t, m));
                }
            for (int pat = 0; pat <= 4; pat++) { var g = Base(120, 300); g.pattern = pat; g.size = 0.6f + pat * 0.3f; Add(o, "creature", "pattern " + pat, 96, 96, 70, p => CreatureArt.Draw(p, 96, 96, g, "", t)); }
            Add(o, "egg", "egg", 100, 100, 30, p => CreatureArt.DrawEgg(p, 100, 100, 100, 280, t));
            foreach (var e in WorldData.Enemies) { var def = e; Add(o, "enemy", e.id, 120, 120, 60, p => EnemyArt.Draw(p, 120, 120, def, t)); }
            var classes = new List<string> { "" };
            foreach (var c in HumanData.Classes) classes.Add(c.id);
            for (int i = 0; i < classes.Count; i++)
            {
                var look = Look(i * 7 + 1); string cls = classes[i];
                Add(o, "human", "'" + cls + "'", 100, 140, 70, p => HumanArt.Draw(p, 100, 140, look, cls, t));
                Add(o, "human", "'" + cls + "' bust", 96, 96, 70, p => HumanArt.Draw(p, 96, 96, look, cls, t, true, "happy"));
            }
            foreach (string m in new[] { "idle", "happy", "angry", "scared", "hurt", "sleepy" }) { var look = Look(3); string mm = m; Add(o, "human", "mood " + m, 100, 140, 70, p => HumanArt.Draw(p, 100, 140, look, "", t, false, mm)); }
            foreach (var rb in ItemData.Robots)
            {
                string id = rb.id;
                Add(o, "robot", id, 120, 120, 80, p => RobotArt.Draw(p, 120, 120, id, 5, t));
                Add(o, "robot", id + " glitching", 120, 120, 90, p => RobotArt.Draw(p, 120, 120, id, 77, t, true));
            }
            foreach (string m in new[] { "calm", "smug", "alarm", "sad", "glitch", "proud" }) { string mm = m; Add(o, "dave", m, 130, 130, 60, p => RobotArt.DrawDave(p, 130, 130, mm, t)); }
            // rooms are redrawn only when their level, state or theme changes, not every frame: the diorama shell
            // (perspective walls, ceiling, floor, concrete frame) earns them the same budget as the state overlays
            foreach (var rd in RoomData.Rooms)
            {
                string id = rd.id; float w = 110 * Math.Max(1, rd.w);
                foreach (int lv in new[] { 1, 3, 5 }) { int l = lv; Add(o, "room", id + " L" + lv, w, 110, 130, p => RoomArt.DrawRoom(p, w, 110, id, l, theme, t)); }
                foreach (string st in new[] { "building", "upgrading", "damaged", "off" }) { string s = st; Add(o, "room", id + " " + st, w, 110, 130, p => RoomArt.DrawRoom(p, w, 110, id, 2, theme, t, s)); }
            }
            foreach (var th in MetaData.Themes) { var tt = th; Add(o, "room", "theme " + th.id, 220, 110, 130, p => RoomArt.DrawRoom(p, 220, 110, "lab", 3, tt, t)); }
            for (int i = 0; i < Features.Length; i++) { string f = Features[i]; uint seed = (uint)(i * 7919 + 3); Add(o, "cell", "rock " + f, 110, 110, 50, p => RoomArt.DrawRock(p, 110, 110, seed, f, theme)); }
            for (uint s = 1; s < 8; s++) { uint seed = s * 31; Add(o, "cell", "cavity " + s, 110, 110, 50, p => RoomArt.DrawCavity(p, 110, 110, seed, theme)); }
            Add(o, "cell", "lift", 110, 110, 50, p => RoomArt.DrawLift(p, 110, 110, theme));
            // every stratum, in the facility's own cell shape (wider than tall), and the joins between them
            for (int d = 0; d <= 16; d++)
            {
                int dd = d; uint seed = (uint)(d * 131 + 9);
                Add(o, "cell", "rock depth " + d, 140, 124, 50, p => RoomArt.DrawRock(p, 140, 124, seed, "", theme, dd));
                Add(o, "cell", "rock depth " + d + " crystal", 140, 124, 50, p => RoomArt.DrawRock(p, 140, 124, seed, "crystal", theme, dd));
                Add(o, "cell", "cavity depth " + d, 140, 124, 50, p => RoomArt.DrawCavity(p, 140, 124, seed, theme, dd));
                Add(o, "cell", "lift depth " + d, 140, 124, 50, p => RoomArt.DrawLift(p, 140, 124, theme, dd));
            }
            foreach (float d in new[] { 0f, 0.25f, 0.5f, 0.8f }) { float dd = d; Add(o, "surface", "day " + d, 990, 150, 120, p => RoomArt.DrawSurface(p, 990, 150, dd, t, false)); }
            Add(o, "surface", "siege", 990, 150, 140, p => RoomArt.DrawSurface(p, 990, 150, 0.4f, t, true));
            foreach (string id in IconIds()) { string i = id; Add(o, "icon", id, 24, 24, 8, p => IconArt.Draw(p, 24, 24, i, Col.Hex(0xe6edf3))); }
            int n = 0;
            foreach (var it in ItemData.All) { string id = it.id; int r = n++ % 5; Add(o, "item", id, 84, 84, 40, p => ItemArt.Draw(p, 84, 84, id, r)); }
            foreach (var su in ItemData.Supplies) { string id = su.id; Add(o, "item", id, 84, 84, 40, p => ItemArt.Draw(p, 84, 84, id, 0)); }
            foreach (var c in GeneData.Catalysts) { string id = c.id; Add(o, "item", id, 84, 84, 40, p => ItemArt.Draw(p, 84, 84, id, 0)); }
            Add(o, "map", "map", 720, 480, 80, p => MapArt.DrawMap(p, 720, 480, t));
            Add(o, "map", "map portrait", 400, 640, 80, p => MapArt.DrawMap(p, 400, 640, t));
            foreach (var l in WorldData.Locations) { string id = l.id; Add(o, "loc", id, 64, 64, 40, p => MapArt.DrawLocation(p, 64, 64, id, true)); }
            Add(o, "loc", "locked", 64, 64, 40, p => MapArt.DrawLocation(p, 64, 64, "market", false));
            foreach (string k in new[] { "facility", "wasteland", "lab", "boss", "tutorial", "breach", "patrol", "capture", "extinction" }) { string kk = k; Add(o, "backdrop", k, 400, 225, 80, p => MapArt.DrawBattleBackdrop(p, 400, 225, kk, t)); }
            Add(o, "brand", "logo", 640, 300, 110, p => BrandArt.DrawLogo(p, 640, 300, t));
            Add(o, "brand", "logo wide", 400, 160, 110, p => BrandArt.DrawLogo(p, 400, 160, t));
            Add(o, "brand", "app icon", 192, 192, 70, p => BrandArt.DrawAppIcon(p, 192, 192));
            Add(o, "brand", "app icon back", 216, 216, 70, p => BrandArt.DrawAppIconLayer(p, 216, 216, true));
            Add(o, "brand", "app icon fore", 216, 216, 70, p => BrandArt.DrawAppIconLayer(p, 216, 216, false));
            // the boot card is redrawn every frame for a couple of seconds, so it gets a budget like everything else
            foreach (float bt in new[] { 0.06f, 0.3f, 0.6f, 1.4f, BrandArt.SplashSettled })
            {
                float tt = bt;
                Add(o, "brand", "boot t=" + tt, 1280, 720, 140, p => BrandArt.DrawSplash(p, 1280, 720, tt, true));
            }
            Add(o, "brand", "boot backdrop", 1920, 1080, 40, p => BrandArt.DrawSplash(p, 1920, 1080, BrandArt.SplashSettled, false));
            foreach (var f in WorldData.Factions) { string id = f.id; Add(o, "brand", "faction " + id, 64, 64, 30, p => BrandArt.DrawFaction(p, 64, 64, id)); }
            Add(o, "brand", "faction wild", 64, 64, 30, p => BrandArt.DrawFaction(p, 64, 64, "wild"));
            Add(o, "brand", "stamp", 220, 110, 20, p => BrandArt.DrawStamp(p, 220, 110, Col.Hex(0xc8352b)));
            Add(o, "brand", "stamp small", 160, 70, 20, p => BrandArt.DrawStamp(p, 160, 70, Col.Hex(0x2f7d4f)));
            foreach (string s in new[] { "default", "gold" })
            {
                string ss = s;
                Add(o, "brand", "card " + s, 1200, 630, 40, p => BrandArt.DrawCardFrame(p, 1200, 630, ss));
                Add(o, "brand", "card " + s + " thumb", 72, 48, 40, p => BrandArt.DrawCardFrame(p, 72, 48, ss));
            }
            return o;
        }

        // ------------------------------------------------------------------ nothing throws

        [Test]
        public void EveryKnownThingDrawsSomething()
        {
            foreach (float t in new[] { 0f, 1.37f })
                foreach (var pc in Everything(t))
                {
                    var probe = new Probe();
                    Assert.DoesNotThrow(() => pc.draw(new Painter(probe)), pc.ToString());
                    Assert.Greater(probe.paints, 0, pc + " painted nothing");
                }
        }

        [Test]
        public void UnknownAndNullIdsFallBackInsteadOfThrowing()
        {
            var theme = MetaData.Theme("default");
            var g = Base(40, 180);
            var draws = new Dictionary<string, Draw>
            {
                { "creature null genome", p => CreatureArt.Draw(p, 100, 100, null, null, 0, null) },
                { "creature unknown species", p => CreatureArt.Draw(p, 100, 100, g, "not_a_species", 0, "not_a_mood") },
                { "creature empty genome", p => CreatureArt.Draw(p, 100, 100, new Genome(), "", 0) },
                { "creature unknown genes", p => CreatureArt.Draw(p, 100, 100, With("arms", "seventeen_elbows"), "", 0) },
                { "silhouette null", p => CreatureArt.DrawSilhouette(p, 100, 100, null) },
                { "silhouette unknown", p => CreatureArt.DrawSilhouette(p, 100, 100, "nope") },
                { "enemy null", p => EnemyArt.Draw(p, 100, 100, null, 0) },
                { "enemy blank", p => EnemyArt.Draw(p, 100, 100, new EnemyDef(), 0) },
                { "enemy odd", p => EnemyArt.Draw(p, 100, 100, new EnemyDef { id = "x", sig = "no_such_sig", kind = "no_such_kind", boss = true, flying = true }, 0) },
                { "enemy null fields", p => EnemyArt.Draw(p, 100, 100, new EnemyDef { id = null, sig = null, kind = null }, 0) },
                { "human null look", p => HumanArt.Draw(p, 100, 140, null, null, 0, false, null) },
                { "human unknown class", p => HumanArt.Draw(p, 100, 140, Look(2), "court_jester", 0, true, "ecstatic") },
                { "human wild look", p => HumanArt.Draw(p, 100, 140, new HumanLook { skin = -4, hair = 999, hairCol = -1, face = 77, eyes = -9, mouth = 31, extra = 400, outfit = -2, body = 12 }, "", 0) },
                { "robot null", p => RobotArt.Draw(p, 100, 100, null, 0, 0) },
                { "robot unknown", p => RobotArt.Draw(p, 100, 100, "toaster_9000", 3, 0, true) },
                { "dave null", p => RobotArt.DrawDave(p, 100, 100, null, 0) },
                { "dave unknown", p => RobotArt.DrawDave(p, 100, 100, "existential", 0) },
                { "room null", p => RoomArt.DrawRoom(p, 220, 110, null, 1, null, 0, null) },
                { "room unknown", p => RoomArt.DrawRoom(p, 220, 110, "ball_pit", 3, theme, 0, "on_fire") },
                { "room level 0", p => RoomArt.DrawRoom(p, 220, 110, "lab", 0, theme, 0) },
                { "room level 99", p => RoomArt.DrawRoom(p, 220, 110, "lab", 99, theme, 0) },
                { "room blank theme", p => RoomArt.DrawRoom(p, 220, 110, "lab", 2, new ThemeDef(), 0) },
                { "rock null", p => RoomArt.DrawRock(p, 110, 110, 1, null, null) },
                { "rock unknown", p => RoomArt.DrawRock(p, 110, 110, 1, "treasure_map", theme) },
                { "cavity null theme", p => RoomArt.DrawCavity(p, 110, 110, 0, null) },
                { "lift null theme", p => RoomArt.DrawLift(p, 110, 110, null) },
                { "rock deep null theme", p => RoomArt.DrawRock(p, 110, 110, 1, "pipe", null, 40) },
                { "rock depth max", p => RoomArt.DrawRock(p, 110, 110, 1, "ore", theme, int.MaxValue) },
                { "rock depth min", p => RoomArt.DrawRock(p, 110, 110, 1, "", theme, int.MinValue) },
                { "cavity depth max", p => RoomArt.DrawCavity(p, 110, 110, 1, null, int.MaxValue) },
                { "lift depth 120", p => RoomArt.DrawLift(p, 110, 110, theme, 120) },
                { "lift depth max", p => RoomArt.DrawLift(p, 110, 110, null, int.MaxValue) },
                { "surface odd phase", p => RoomArt.DrawSurface(p, 600, 120, -3.4f, 0, true) },
                { "icon null", p => IconArt.Draw(p, 24, 24, null, Col.White) },
                { "icon unknown", p => IconArt.Draw(p, 24, 24, "definitely_not_an_icon", Col.White) },
                { "item null", p => ItemArt.Draw(p, 80, 80, null, 0) },
                { "item unknown", p => ItemArt.Draw(p, 80, 80, "left_handed_spanner", 9) },
                { "item negative rarity", p => ItemArt.Draw(p, 80, 80, ItemData.All[0].id, -3) },
                { "location null", p => MapArt.DrawLocation(p, 64, 64, null, true) },
                { "location unknown", p => MapArt.DrawLocation(p, 64, 64, "atlantis", true) },
                { "backdrop null", p => MapArt.DrawBattleBackdrop(p, 400, 225, null, 0) },
                { "backdrop unknown", p => MapArt.DrawBattleBackdrop(p, 400, 225, "car_boot_sale", 0) },
                { "faction null", p => BrandArt.DrawFaction(p, 64, 64, null) },
                { "faction unknown", p => BrandArt.DrawFaction(p, 64, 64, "parish_council") },
                { "card null", p => BrandArt.DrawCardFrame(p, 300, 400, null) },
                { "card unknown", p => BrandArt.DrawCardFrame(p, 300, 400, "nonsense") },
            };
            foreach (var kv in draws)
            {
                var probe = new Probe();
                Assert.DoesNotThrow(() => kv.Value(new Painter(probe)), kv.Key);
                Assert.IsFalse(probe.bad, kv.Key + " emitted a non-finite number");
                Assert.Greater(probe.paints, 0, kv.Key + " should still draw a fallback");
            }
            Assert.IsFalse(IconArt.Has(null));
            Assert.IsFalse(IconArt.Has("definitely_not_an_icon"));
        }

        [Test]
        public void DegenerateSizesAndTimesDoNotThrow()
        {
            float[][] sizes = { new[] { 0f, 0f }, new[] { -10f, 20f }, new[] { 1f, 1f }, new[] { 3000f, 8f }, new[] { float.NaN, 100f } };
            float[] times = { 0f, -5f, 1e6f, float.NaN, float.PositiveInfinity };
            var theme = MetaData.Theme("default");
            var g = Base(40, 180);
            var e = WorldData.Enemies[0];
            foreach (var s in sizes)
                foreach (float t in times)
                {
                    float w = s[0], h = s[1];
                    string at = " at " + w + "x" + h + " t=" + t;
                    var probe = new Probe();
                    var p = new Painter(probe);
                    Assert.DoesNotThrow(() => CreatureArt.Draw(p, w, h, g, "goblin", t), "creature" + at);
                    Assert.DoesNotThrow(() => CreatureArt.DrawEgg(p, w, h, 10, 20, t), "egg" + at);
                    Assert.DoesNotThrow(() => EnemyArt.Draw(p, w, h, e, t), "enemy" + at);
                    Assert.DoesNotThrow(() => HumanArt.Draw(p, w, h, Look(1), "", t), "human" + at);
                    Assert.DoesNotThrow(() => RobotArt.Draw(p, w, h, ItemData.Robots[0].id, 1, t, true), "robot" + at);
                    Assert.DoesNotThrow(() => RobotArt.DrawDave(p, w, h, "calm", t), "dave" + at);
                    Assert.DoesNotThrow(() => RoomArt.DrawRoom(p, w, h, "reactor", 3, theme, t), "room" + at);
                    Assert.DoesNotThrow(() => RoomArt.DrawRock(p, w, h, 7, "ore", theme), "rock" + at);
                    Assert.DoesNotThrow(() => RoomArt.DrawCavity(p, w, h, 7, theme), "cavity" + at);
                    Assert.DoesNotThrow(() => RoomArt.DrawLift(p, w, h, theme), "lift" + at);
                    Assert.DoesNotThrow(() => RoomArt.DrawSurface(p, w, h, t, t, true), "surface" + at);
                    Assert.DoesNotThrow(() => IconArt.Draw(p, w, h, "dna", Col.White), "icon" + at);
                    Assert.DoesNotThrow(() => ItemArt.Draw(p, w, h, ItemData.All[0].id, 4), "item" + at);
                    Assert.DoesNotThrow(() => MapArt.DrawMap(p, w, h, t), "map" + at);
                    Assert.DoesNotThrow(() => MapArt.DrawLocation(p, w, h, "pond", true), "location" + at);
                    Assert.DoesNotThrow(() => MapArt.DrawBattleBackdrop(p, w, h, "boss", t), "backdrop" + at);
                    Assert.DoesNotThrow(() => BrandArt.DrawLogo(p, w, h, t), "logo" + at);
                    Assert.DoesNotThrow(() => BrandArt.DrawAppIcon(p, w, h), "app icon" + at);
                    Assert.DoesNotThrow(() => BrandArt.DrawAppIconLayer(p, w, h, true), "app icon back" + at);
                    Assert.DoesNotThrow(() => BrandArt.DrawAppIconLayer(p, w, h, false), "app icon fore" + at);
                    Assert.DoesNotThrow(() => BrandArt.DrawSplash(p, w, h, t, true), "boot card" + at);
                    Assert.DoesNotThrow(() => BrandArt.DrawFaction(p, w, h, "ai"), "faction" + at);
                    Assert.DoesNotThrow(() => BrandArt.DrawStamp(p, w, h, Col.Black), "stamp" + at);
                    Assert.DoesNotThrow(() => BrandArt.DrawCardFrame(p, w, h, "gold"), "card" + at);
                    Assert.IsFalse(probe.bad, "non-finite output" + at);
                }
        }

        // ------------------------------------------------------------------ determinism

        [Test]
        public void SameInputGivesIdenticalSvg()
        {
            foreach (float t in new[] { 0f, 2.6f })
            {
                var a = Everything(t); var b = Everything(t);
                Assert.AreEqual(a.Count, b.Count);
                for (int i = 0; i < a.Count; i++)
                {
                    string s1 = Svg(a[i].draw, a[i].w, a[i].h), s2 = Svg(b[i].draw, b[i].w, b[i].h), s3 = Svg(a[i].draw, a[i].w, a[i].h);
                    Assert.AreEqual(s1, s2, a[i] + " differs between two identical calls (t=" + t + ")");
                    Assert.AreEqual(s1, s3, a[i] + " differs when drawn again");
                }
            }
        }

        [Test]
        public void DrawingOneThingDoesNotChangeAnother()
        {
            // order independence: no hidden state carried from one drawing to the next
            var all = Everything(0f);
            var first = new List<string>();
            for (int i = 0; i < all.Count; i += 7) first.Add(Svg(all[i].draw, all[i].w, all[i].h));
            int k = first.Count - 1;
            for (int i = ((all.Count - 1) / 7) * 7; i >= 0; i -= 7) { Assert.AreEqual(first[k], Svg(all[i].draw, all[i].w, all[i].h), all[i].ToString()); k--; }
        }

        // ------------------------------------------------------------------ distinctness

        static void AssertAllDiffer(Dictionary<string, string> svgs, string what)
        {
            var seen = new Dictionary<string, string>();
            foreach (var kv in svgs)
            {
                string other;
                if (seen.TryGetValue(kv.Value, out other)) Assert.Fail(what + ": '" + kv.Key + "' draws exactly the same as '" + other + "'");
                seen[kv.Value] = kv.Key;
            }
        }

        [Test]
        public void ChangingAnySingleGeneChangesTheCreature()
        {
            foreach (string slot in GeneData.Slots)
            {
                var svgs = new Dictionary<string, string>();
                foreach (var gd in GeneData.InSlot(slot)) { var g = With(slot, gd.id); svgs[slot + "=" + gd.id] = Svg(p => CreatureArt.Draw(p, 120, 120, g, "", 0), 120, 120); }
                Assert.Greater(svgs.Count, 1, slot);
                AssertAllDiffer(svgs, "genes in slot " + slot);
            }
        }

        [Test]
        public void HuesSizePatternAndMoodChangeTheCreature()
        {
            var svgs = new Dictionary<string, string>();
            svgs["base"] = Svg(p => CreatureArt.Draw(p, 120, 120, Base(20, 200), "", 0), 120, 120);
            svgs["hue"] = Svg(p => CreatureArt.Draw(p, 120, 120, Base(140, 200), "", 0), 120, 120);
            { var g = Base(20, 200); g.size = 1.6f; svgs["size"] = Svg(p => CreatureArt.Draw(p, 120, 120, g, "", 0), 120, 120); }
            for (int pat = 1; pat <= 4; pat++) { var g = Base(20, 200); g.pattern = pat; svgs["pattern" + pat] = Svg(p => CreatureArt.Draw(p, 120, 120, g, "", 0), 120, 120); }
            foreach (string m in Moods) if (m != "idle") { string mm = m; svgs["mood " + m] = Svg(p => CreatureArt.Draw(p, 120, 120, Base(20, 200), "", 0, mm), 120, 120); }
            svgs["t"] = Svg(p => CreatureArt.Draw(p, 120, 120, Base(20, 200), "", 0.8f), 120, 120);
            AssertAllDiffer(svgs, "creature variations");
        }

        [Test]
        public void AllSpeciesDiffer()
        {
            var svgs = new Dictionary<string, string>(); var sil = new Dictionary<string, string>();
            foreach (var sp in SpeciesData.All) { var g = CreatureArt.DefaultGenome(sp.id); string id = sp.id; svgs[id] = Svg(p => CreatureArt.Draw(p, 120, 120, g, id, 0), 120, 120); }
            Assert.AreEqual(SpeciesData.All.Count, svgs.Count);
            AssertAllDiffer(svgs, "species");
        }

        [Test]
        public void AllEnemiesClassesAndRobotsDiffer()
        {
            var svgs = new Dictionary<string, string>();
            foreach (var e in WorldData.Enemies) { var def = e; svgs[e.id] = Svg(p => EnemyArt.Draw(p, 120, 120, def, 0), 120, 120); }
            AssertAllDiffer(svgs, "enemies");
            svgs.Clear();
            svgs["(recruit)"] = Svg(p => HumanArt.Draw(p, 100, 140, Look(3), "", 0), 100, 140);
            foreach (var c in HumanData.Classes) { string id = c.id; svgs[id] = Svg(p => HumanArt.Draw(p, 100, 140, Look(3), id, 0), 100, 140); }
            AssertAllDiffer(svgs, "staff classes");
            svgs.Clear();
            foreach (var rb in ItemData.Robots) { string id = rb.id; svgs[id] = Svg(p => RobotArt.Draw(p, 120, 120, id, 5, 0), 120, 120); }
            AssertAllDiffer(svgs, "robot models");
            svgs.Clear();
            foreach (string m in new[] { "calm", "smug", "alarm", "sad", "glitch", "proud" }) { string mm = m; svgs[m] = Svg(p => RobotArt.DrawDave(p, 130, 130, mm, 0), 130, 130); }
            AssertAllDiffer(svgs, "DAVE moods");
        }

        [Test]
        public void AllRoomsDiffer()
        {
            var theme = MetaData.Theme("default");
            foreach (int lv in new[] { 1, 5 })
            {
                var svgs = new Dictionary<string, string>();
                // same width for all so that only the contents can tell them apart
                foreach (var rd in RoomData.Rooms) { string id = rd.id; int l = lv; svgs[id] = Svg(p => RoomArt.DrawRoom(p, 220, 110, id, l, theme, 0), 220, 110); }
                Assert.AreEqual(RoomData.Rooms.Count, svgs.Count);
                AssertAllDiffer(svgs, "rooms at level " + lv);
            }
            var one = new Dictionary<string, string>();
            foreach (int lv in new[] { 1, 2, 3, 4, 5 }) { int l = lv; one["L" + lv] = Svg(p => RoomArt.DrawRoom(p, 220, 110, "lab", l, theme, 0), 220, 110); }
            foreach (string st in new[] { "building", "upgrading", "damaged", "off" }) { string s = st; one[st] = Svg(p => RoomArt.DrawRoom(p, 220, 110, "lab", 1, theme, 0, s), 220, 110); }
            foreach (var th in MetaData.Themes) if (th.id != "default") { var tt = th; one["theme " + th.id] = Svg(p => RoomArt.DrawRoom(p, 220, 110, "lab", 1, tt, 0), 220, 110); }
            AssertAllDiffer(one, "lab levels, states and themes");
            var rocks = new Dictionary<string, string>();
            foreach (string f in Features) { string ff = f; rocks["rock '" + f + "'"] = Svg(p => RoomArt.DrawRock(p, 110, 110, 11, ff, theme), 110, 110); }
            rocks["rock other seed"] = Svg(p => RoomArt.DrawRock(p, 110, 110, 12, "", theme), 110, 110);
            rocks["cavity"] = Svg(p => RoomArt.DrawCavity(p, 110, 110, 11, theme), 110, 110);
            rocks["lift"] = Svg(p => RoomArt.DrawLift(p, 110, 110, theme), 110, 110);
            AssertAllDiffer(rocks, "cells");
        }

        [Test]
        public void TheGroundChangesWithDepthAndJoinsBetweenRows()
        {
            var theme = MetaData.Theme("default");
            // one sample from each stratum (Game.StratumName): all different, for the rock and for a cavity dug in it
            var rocks = new Dictionary<string, string>();
            foreach (int d in new[] { 0, 3, 6, 10, 14 })
            {
                int dd = d;
                rocks["rock " + d] = Svg(p => RoomArt.DrawRock(p, 140, 124, 5, "", theme, dd), 140, 124);
                rocks["cavity " + d] = Svg(p => RoomArt.DrawCavity(p, 140, 124, 5, theme, dd), 140, 124);
            }
            AssertAllDiffer(rocks, "strata");
            // stacked rows meet without a visible seam: the colour just above the bottom of one row is close to the
            // colour just below the top of the next (averaged across the width, so a stone here or there does not count)
            var fails = new List<string>();
            for (int d = 0; d < 16; d++)
            {
                float[] lo = RowMean(RenderRock(d), 112, 120), hi = RowMean(RenderRock(d + 1), 5, 13);
                float diff = (Math.Abs(lo[0] - hi[0]) + Math.Abs(lo[1] - hi[1]) + Math.Abs(lo[2] - hi[2])) / 3f;
                if (diff > 0.06f) fails.Add("rows " + d + "/" + (d + 1) + " differ by " + diff.ToString("0.000"));
            }
            Assert.IsEmpty(fails);
            // and the lift counts the levels: every landing is drawn differently
            var lifts = new Dictionary<string, string>();
            for (int d = 0; d < 12; d++) { int dd = d; lifts["lift " + d] = Svg(p => RoomArt.DrawLift(p, 140, 124, theme, dd), 140, 124); }
            AssertAllDiffer(lifts, "lift landings");
        }

        static RasterBackend RenderRock(int depth)
        {
            var rb = new RasterBackend(140, 124);
            RoomArt.DrawRock(new Painter(rb), 140, 124, (uint)(depth * 977 + 3), "", MetaData.Theme("default"), depth);
            return rb;
        }

        /// <summary>Mean straight colour (r, g, b in 0..1) of pixel rows y0..y1-1.</summary>
        static float[] RowMean(RasterBackend rb, int y0, int y1)
        {
            var px = rb.ToRgba();
            double r = 0, g = 0, b = 0; int n = 0;
            for (int y = y0; y < y1; y++)
                for (int x = 0; x < rb.Width; x++) { int i = (y * rb.Width + x) * 4; r += px[i]; g += px[i + 1]; b += px[i + 2]; n++; }
            return new[] { (float)(r / n / 255), (float)(g / n / 255), (float)(b / n / 255) };
        }

        [Test]
        public void AllIconsExistAndDiffer()
        {
            var ids = IconIds();
            var svgs = new Dictionary<string, string>();
            string fallback = Svg(p => IconArt.Draw(p, 24, 24, "definitely_not_an_icon", Col.White), 24, 24);
            foreach (string id in ids)
            {
                Assert.IsTrue(IconArt.Has(id), "IconArt.Has(\"" + id + "\") should be true");
                string i = id;
                svgs[id] = Svg(p => IconArt.Draw(p, 24, 24, i, Col.White), 24, 24);
                Assert.AreNotEqual(fallback, svgs[id], "icon '" + id + "' is the unknown-id dot");
            }
            Assert.GreaterOrEqual(ids.Count, 100);
            AssertAllDiffer(svgs, "icons");
            Assert.AreNotEqual(Svg(p => IconArt.Draw(p, 24, 24, "dna", Col.White), 24, 24), Svg(p => IconArt.Draw(p, 24, 24, "dna", Col.Hex(0x224466)), 24, 24), "icons take the given colour");
        }

        [Test]
        public void ItemsLocationsFactionsAndBackdropsDiffer()
        {
            var svgs = new Dictionary<string, string>();
            foreach (var it in ItemData.All) { string id = it.id; svgs[id] = Svg(p => ItemArt.Draw(p, 84, 84, id, 1), 84, 84); }
            foreach (var su in ItemData.Supplies) { string id = su.id; svgs[id] = Svg(p => ItemArt.Draw(p, 84, 84, id, 1), 84, 84); }
            foreach (var c in GeneData.Catalysts) { string id = c.id; svgs[id] = Svg(p => ItemArt.Draw(p, 84, 84, id, 1), 84, 84); }
            AssertAllDiffer(svgs, "items");
            svgs.Clear();
            for (int r = 0; r < 5; r++) { int rr = r; svgs["rarity " + r] = Svg(p => ItemArt.Draw(p, 84, 84, ItemData.All[0].id, rr), 84, 84); }
            AssertAllDiffer(svgs, "item rarities");
            svgs.Clear();
            foreach (var l in WorldData.Locations) { string id = l.id; svgs[id] = Svg(p => MapArt.DrawLocation(p, 64, 64, id, true), 64, 64); }
            svgs["(locked)"] = Svg(p => MapArt.DrawLocation(p, 64, 64, WorldData.Locations[0].id, false), 64, 64);
            svgs["(unknown)"] = Svg(p => MapArt.DrawLocation(p, 64, 64, "atlantis", true), 64, 64);
            AssertAllDiffer(svgs, "locations");
            svgs.Clear();
            foreach (var f in WorldData.Factions) { string id = f.id; svgs[id] = Svg(p => BrandArt.DrawFaction(p, 64, 64, id), 64, 64); }
            svgs["wild"] = Svg(p => BrandArt.DrawFaction(p, 64, 64, "wild"), 64, 64);
            svgs["(unknown)"] = Svg(p => BrandArt.DrawFaction(p, 64, 64, "parish_council"), 64, 64);
            AssertAllDiffer(svgs, "factions");
            svgs.Clear();
            foreach (string k in new[] { "facility", "wasteland", "lab", "boss", "patrol" }) { string kk = k; svgs[k] = Svg(p => MapArt.DrawBattleBackdrop(p, 400, 225, kk, 0), 400, 225); }
            AssertAllDiffer(svgs, "backdrops");
            Assert.AreNotEqual(Svg(p => BrandArt.DrawCardFrame(p, 300, 400, "default"), 300, 400), Svg(p => BrandArt.DrawCardFrame(p, 300, 400, "gold"), 300, 400));
            Assert.AreNotEqual(Svg(p => BrandArt.DrawStamp(p, 220, 110, Col.Hex(0xc8352b)), 220, 110), Svg(p => BrandArt.DrawStamp(p, 220, 110, Col.Hex(0x2f7d4f)), 220, 110));
        }

        // ------------------------------------------------------------------ bounds and budgets

        [Test]
        public void EverythingIsFiniteAndStaysWithinItsBox()
        {
            const float slack = 0.15f;
            var fails = new List<string>();
            foreach (float t in new[] { 0f, 0.9f, 3.3f })
                foreach (var pc in Everything(t))
                {
                    var probe = new Probe();
                    pc.draw(new Painter(probe));
                    if (probe.bad) { fails.Add(pc + " emitted NaN/Infinity (t=" + t + ")"); continue; }
                    if (probe.points == 0) continue;
                    if (probe.minX < -pc.w * slack || probe.maxX > pc.w * (1 + slack) || probe.minY < -pc.h * slack || probe.maxY > pc.h * (1 + slack))
                        fails.Add(pc + " t=" + t + ": x " + probe.minX.ToString("0.#") + ".." + probe.maxX.ToString("0.#") + " of " + pc.w + ", y " + probe.minY.ToString("0.#") + ".." + probe.maxY.ToString("0.#") + " of " + pc.h);
                }
            Assert.IsEmpty(fails, string.Join("\n", fails));
        }

        [Test]
        public void FiguresFillAUsefulShareOfTheirBox()
        {
            // nothing is a speck in the corner: characters occupy at least a quarter of the box across and a third up
            foreach (var pc in Everything(0f))
            {
                if (pc.kind != "creature" && pc.kind != "enemy" && pc.kind != "human" && pc.kind != "robot" && pc.kind != "dave" && pc.kind != "item" && pc.kind != "loc") continue;
                var probe = new Probe();
                pc.draw(new Painter(probe));
                Assert.Greater(probe.maxX - probe.minX, pc.w * 0.25f, pc + " is too narrow");
                Assert.Greater(probe.maxY - probe.minY, pc.h * 0.33f, pc + " is too short");
            }
        }

        [Test]
        public void PathBudgets()
        {
            var fails = new List<string>();
            foreach (float t in new[] { 0f, 1.7f })
                foreach (var pc in Everything(t))
                {
                    int n = Paths(pc.draw);
                    if (n > pc.budget) fails.Add(pc + " uses " + n + " paths (budget " + pc.budget + ", t=" + t + ")");
                    if (n < 1) fails.Add(pc + " emitted no paths");
                }
            Assert.IsEmpty(fails, string.Join("\n", fails));
        }

        [Test]
        public void IconsAreCheap()
        {
            int total = 0, count = 0;
            foreach (string id in IconIds()) { string i = id; total += Paths(p => IconArt.Draw(p, 24, 24, i, Col.White)); count++; }
            Assert.LessOrEqual(total / (float)count, 4f, "icons should average four paths or fewer");
        }

        // ------------------------------------------------------------------ SVG backend

        [Test]
        public void SvgBackendMergesFillAndStrokeOfTheSamePath()
        {
            var b = new SvgBackend(); var p = new Painter(b);
            p.Rect(10, 10, 30, 20, Col.Hex(0xff0000), Col.Black, 2);
            Assert.AreEqual(1, b.PathCount);
            p.Rect(50, 10, 30, 20, Col.Hex(0x00ff00));
            p.Line(0, 0, 10, 10, Col.Black, 1);
            Assert.AreEqual(3, b.PathCount);
            string svg = b.ToSvg(100, 50);
            StringAssert.StartsWith("<svg", svg);
            StringAssert.Contains("viewBox=\"0 0 100 50\"", svg);
            StringAssert.Contains("<path", svg);
            StringAssert.EndsWith("</svg>", svg.TrimEnd());
            b.Clear();
            Assert.AreEqual(0, b.PathCount);
        }

        [Test]
        public void PainterTransformsAreAppliedAndRestored()
        {
            var probe = new Probe(); var p = new Painter(probe);
            p.Save(); p.Translate(100, 50); p.Scale(2); p.Rect(0, 0, 10, 10, Col.White); p.Restore();
            Assert.AreEqual(100, probe.minX, 1e-3); Assert.AreEqual(120, probe.maxX, 1e-3);
            Assert.AreEqual(50, probe.minY, 1e-3); Assert.AreEqual(70, probe.maxY, 1e-3);
            probe = new Probe(); p = new Painter(probe);
            p.Save(); p.Rotate(90); p.Rect(0, 0, 10, 4, Col.White); p.Restore();      // clockwise: +x turns to +y
            Assert.AreEqual(-4, probe.minX, 1e-3); Assert.AreEqual(0, probe.maxX, 1e-3);
            Assert.AreEqual(0, probe.minY, 1e-3); Assert.AreEqual(10, probe.maxY, 1e-3);
            p.Rect(200, 200, 1, 1, Col.White);
            Assert.AreEqual(201, probe.maxX, 1e-3, "Restore returns to the identity transform");
        }

        // ------------------------------------------------------------------ rasteriser

        static double Coverage(RasterBackend rb)
        {
            double sum = 0;
            for (int y = 0; y < rb.Height; y++) for (int x = 0; x < rb.Width; x++) sum += rb.AlphaAt(x, y);
            return sum;
        }

        [Test]
        public void RasterFillsARectangleExactly()
        {
            var rb = new RasterBackend(100, 80); var p = new Painter(rb);
            p.Rect(20, 30, 40, 20, Col.White);
            Assert.AreEqual(800, Coverage(rb), 800 * 0.005);
            Assert.AreEqual(1f, rb.AlphaAt(40, 40), 0.01f);
            Assert.AreEqual(1f, rb.AlphaAt(20, 30), 0.01f);
            Assert.AreEqual(1f, rb.AlphaAt(59, 49), 0.01f);
            Assert.AreEqual(0f, rb.AlphaAt(19, 40), 0.01f);
            Assert.AreEqual(0f, rb.AlphaAt(60, 40), 0.01f);
            Assert.AreEqual(0f, rb.AlphaAt(40, 29), 0.01f);
            Assert.AreEqual(0f, rb.AlphaAt(40, 50), 0.01f);
        }

        [Test]
        public void RasterAntiAliasesPartialPixels()
        {
            var rb = new RasterBackend(40, 40); var p = new Painter(rb);
            p.Rect(10.5f, 10.25f, 10, 10, Col.White);
            Assert.AreEqual(100, Coverage(rb), 1.0);
            Assert.AreEqual(0.5f, rb.AlphaAt(10, 15), 0.08f, "left edge covers half of the pixel column");
            Assert.AreEqual(0.5f, rb.AlphaAt(20, 15), 0.08f, "right edge covers the other half");
            Assert.AreEqual(0.75f, rb.AlphaAt(15, 10), 0.08f, "top edge covers three quarters of the pixel row");
            Assert.AreEqual(1f, rb.AlphaAt(15, 15), 0.01f);
        }

        [Test]
        public void RasterFillsACircleWithTheRightArea()
        {
            var rb = new RasterBackend(100, 100); var p = new Painter(rb);
            p.Circle(50, 50, 30, Col.White);
            double area = Math.PI * 30 * 30;
            Assert.AreEqual(area, Coverage(rb), area * 0.01);
            Assert.AreEqual(1f, rb.AlphaAt(50, 50), 0.01f);
            Assert.AreEqual(1f, rb.AlphaAt(50, 22), 0.01f);
            Assert.AreEqual(0f, rb.AlphaAt(50, 18), 0.01f);
            Assert.AreEqual(0f, rb.AlphaAt(27, 27), 0.01f, "outside the circle on the diagonal");
            Assert.AreEqual(1f, rb.AlphaAt(31, 31), 0.01f, "inside the circle on the diagonal");
            // symmetric
            for (int i = 0; i < 100; i += 7) Assert.AreEqual(rb.AlphaAt(i, 40), rb.AlphaAt(99 - i, 40), 0.03f);
        }

        [Test]
        public void RasterStrokesWithTheRightWidth()
        {
            var rb = new RasterBackend(100, 60); var p = new Painter(rb);
            p.Begin(); p.MoveTo(20, 30); p.LineTo(80, 30); p.Stroke(Col.White, 10, false);
            Assert.AreEqual(600, Coverage(rb), 600 * 0.03, "butt-capped line: length x width");
            Assert.AreEqual(1f, rb.AlphaAt(50, 30), 0.01f);
            Assert.AreEqual(1f, rb.AlphaAt(50, 26), 0.01f);
            Assert.AreEqual(0f, rb.AlphaAt(50, 22), 0.01f);
            Assert.AreEqual(0f, rb.AlphaAt(50, 37), 0.01f);
            rb = new RasterBackend(100, 60); p = new Painter(rb);
            p.Begin(); p.MoveTo(20, 30); p.LineTo(80, 30); p.Stroke(Col.White, 10, true);
            double round = 600 + Math.PI * 25;
            Assert.AreEqual(round, Coverage(rb), round * 0.03, "round caps add one circle");
            Assert.AreEqual(1f, rb.AlphaAt(17, 30), 0.01f);
        }

        [Test]
        public void RasterBlendsColourAndRespectsWinding()
        {
            var rb = new RasterBackend(20, 20); var p = new Painter(rb);
            rb.Clear(Col.White);
            p.Rect(0, 0, 10, 20, new Col(1, 0, 0, 1));
            p.Rect(10, 0, 10, 20, new Col(0, 0, 0, 0.5f));
            byte[] px = rb.ToRgba();
            Assert.AreEqual(20 * 20 * 4, px.Length);
            int a = (5 * 20 + 5) * 4, b = (5 * 20 + 15) * 4;
            Assert.AreEqual(255, px[a]); Assert.AreEqual(0, px[a + 1]); Assert.AreEqual(0, px[a + 2]); Assert.AreEqual(255, px[a + 3]);
            Assert.AreEqual(128, px[b], 2); Assert.AreEqual(128, px[b + 1], 2); Assert.AreEqual(128, px[b + 2], 2); Assert.AreEqual(255, px[b + 3]);
            // two overlapping sub-paths wound the same way are a union under the non-zero rule, not a hole
            rb = new RasterBackend(40, 40); p = new Painter(rb);
            p.Begin(); p.AddRect(5, 5, 20, 20); p.AddRect(15, 15, 20, 20); p.Fill(Col.White);
            Assert.AreEqual(1f, rb.AlphaAt(20, 20), 0.01f);
            Assert.AreEqual(700, Coverage(rb), 7);
        }

        [Test]
        public void RasterMatchesTheSvgBoundsOfRealArt()
        {
            // the rasteriser draws the same picture the SVG backend describes: compare bounding boxes
            var g = CreatureArt.DefaultGenome(SpeciesData.All[0].id); string id = SpeciesData.All[0].id;
            var probe = new Probe();
            CreatureArt.Draw(new Painter(probe), 96, 96, g, id, 0);
            var rb = new RasterBackend(96, 96);
            CreatureArt.Draw(new Painter(rb), 96, 96, g, id, 0);
            int minX = 999, maxX = -1, minY = 999, maxY = -1; double sum = 0;
            for (int y = 0; y < 96; y++) for (int x = 0; x < 96; x++)
                {
                    float al = rb.AlphaAt(x, y); sum += al;
                    if (al > 0.5f) { if (x < minX) minX = x; if (x > maxX) maxX = x; if (y < minY) minY = y; if (y > maxY) maxY = y; }
                }
            Assert.Greater(sum, 96 * 96 * 0.12, "a creature covers a fair part of its box");
            Assert.Less(sum, 96 * 96 * 0.95, "but not all of it");
            Assert.GreaterOrEqual(minX, Math.Floor(Math.Max(0, probe.minX)) - 6); Assert.LessOrEqual(maxX, Math.Ceiling(Math.Min(96, probe.maxX)) + 6);
            Assert.GreaterOrEqual(minY, Math.Floor(Math.Max(0, probe.minY)) - 6); Assert.LessOrEqual(maxY, Math.Ceiling(Math.Min(96, probe.maxY)) + 6);
            Assert.Greater(maxX - minX, 30); Assert.Greater(maxY - minY, 30);
        }

        // ------------------------------------------------------------------ PNG

        /// <summary>Bit-at-a-time CRC-32, deliberately not sharing code with the encoder.</summary>
        static uint SlowCrc(byte[] d, int off, int len)
        {
            uint c = 0xFFFFFFFFu;
            for (int i = 0; i < len; i++)
            {
                c ^= d[off + i];
                for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? (c >> 1) ^ 0xEDB88320u : c >> 1;
            }
            return c ^ 0xFFFFFFFFu;
        }

        static uint SlowAdler(byte[] d)
        {
            uint a = 1, b = 0;
            for (int i = 0; i < d.Length; i++) { a = (a + d[i]) % 65521; b = (b + a) % 65521; }
            return (b << 16) | a;
        }

        static uint Be(byte[] d, int o) { return ((uint)d[o] << 24) | ((uint)d[o + 1] << 16) | ((uint)d[o + 2] << 8) | d[o + 3]; }

        static int Paeth(int a, int b, int c)
        {
            int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
            return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
        }

        /// <summary>A small PNG reader for 8-bit RGBA, non-interlaced files: checks the signature, chunk layout and every CRC.</summary>
        static byte[] DecodePng(byte[] png, out int w, out int h)
        {
            byte[] sig = { 137, 80, 78, 71, 13, 10, 26, 10 };
            Assert.GreaterOrEqual(png.Length, 8 + 25 + 12 + 12, "too short to be a PNG");
            for (int i = 0; i < 8; i++) Assert.AreEqual(sig[i], png[i], "signature byte " + i);
            int pos = 8; w = h = 0;
            var idat = new MemoryStream();
            bool sawHeader = false, sawEnd = false; int chunks = 0;
            while (pos < png.Length)
            {
                Assert.LessOrEqual(pos + 12, png.Length, "truncated chunk");
                int len = (int)Be(png, pos);
                string type = "" + (char)png[pos + 4] + (char)png[pos + 5] + (char)png[pos + 6] + (char)png[pos + 7];
                Assert.LessOrEqual(pos + 12 + len, png.Length, "chunk " + type + " overruns the file");
                Assert.AreEqual(SlowCrc(png, pos + 4, len + 4), Be(png, pos + 8 + len), "CRC of " + type);
                if (chunks == 0) Assert.AreEqual("IHDR", type, "IHDR comes first");
                if (type == "IHDR")
                {
                    Assert.AreEqual(13, len);
                    w = (int)Be(png, pos + 8); h = (int)Be(png, pos + 12);
                    Assert.AreEqual(8, png[pos + 16], "bit depth"); Assert.AreEqual(6, png[pos + 17], "colour type RGBA");
                    Assert.AreEqual(0, png[pos + 18], "compression"); Assert.AreEqual(0, png[pos + 19], "filter method"); Assert.AreEqual(0, png[pos + 20], "not interlaced");
                    sawHeader = true;
                }
                else if (type == "IDAT") idat.Write(png, pos + 8, len);
                else if (type == "IEND") { Assert.AreEqual(0, len); sawEnd = true; pos += 12; chunks++; break; }
                pos += 12 + len; chunks++;
            }
            Assert.IsTrue(sawHeader, "IHDR"); Assert.IsTrue(sawEnd, "IEND"); Assert.AreEqual(png.Length, pos, "nothing after IEND");
            byte[] z = idat.ToArray();
            Assert.Greater(z.Length, 6);
            Assert.AreEqual(8, z[0] & 0x0F, "zlib: deflate"); Assert.AreEqual(0, ((z[0] << 8) | z[1]) % 31, "zlib header check"); Assert.AreEqual(0, z[1] & 0x20, "no preset dictionary");
            byte[] raw;
            using (var src = new MemoryStream(z, 2, z.Length - 6))
            using (var inf = new DeflateStream(src, CompressionMode.Decompress))
            using (var dst = new MemoryStream()) { inf.CopyTo(dst); raw = dst.ToArray(); }
            Assert.AreEqual(SlowAdler(raw), Be(z, z.Length - 4), "Adler-32 of the image data");
            int stride = w * 4;
            Assert.AreEqual((stride + 1) * h, raw.Length, "scanline data size");
            var px = new byte[stride * h];
            for (int y = 0; y < h; y++)
            {
                int f = raw[y * (stride + 1)];
                Assert.LessOrEqual(f, 4, "filter type");
                for (int x = 0; x < stride; x++)
                {
                    int v = raw[y * (stride + 1) + 1 + x];
                    int a = x >= 4 ? px[y * stride + x - 4] : 0, b = y > 0 ? px[(y - 1) * stride + x] : 0, c = x >= 4 && y > 0 ? px[(y - 1) * stride + x - 4] : 0;
                    switch (f) { case 1: v += a; break; case 2: v += b; break; case 3: v += (a + b) / 2; break; case 4: v += Paeth(a, b, c); break; }
                    px[y * stride + x] = (byte)v;
                }
            }
            return px;
        }

        [Test]
        public void PngRoundTripsThroughAnIndependentDecoder()
        {
            var r = new Rng(12345);
            foreach (int[] wh in new[] { new[] { 1, 1 }, new[] { 7, 5 }, new[] { 64, 33 }, new[] { 300, 2 } })
            {
                int w = wh[0], h = wh[1];
                var px = new byte[w * h * 4];
                for (int i = 0; i < px.Length; i++) px[i] = (byte)(i < px.Length / 2 ? r.Range(0, 256) : (i / 4 % 3 == 0 ? 255 : 0));
                byte[] png = Png.Encode(px, w, h);
                int dw, dh;
                byte[] back = DecodePng(png, out dw, out dh);
                Assert.AreEqual(w, dw); Assert.AreEqual(h, dh);
                CollectionAssert.AreEqual(px, back, w + "x" + h + " pixels survive the round trip");
            }
        }

        [Test]
        public void PngChecksumsMatchReferenceValues()
        {
            byte[] check = System.Text.Encoding.ASCII.GetBytes("123456789");
            Assert.AreEqual(0xCBF43926u, Png.Crc32(check), "CRC-32 check value");
            Assert.AreEqual(0x091E01DEu, Png.Adler32(check), "Adler-32 check value");
            Assert.AreEqual(SlowCrc(check, 0, check.Length), Png.Crc32(check));
            Assert.Throws<ArgumentNullException>(() => Png.Encode(null, 1, 1));
            Assert.Throws<ArgumentException>(() => Png.Encode(new byte[3], 1, 1));
            Assert.Throws<ArgumentException>(() => Png.Encode(new byte[16], 0, 4));
        }

        [Test]
        public void AppIconRendersToAValidOpaquePng()
        {
            var rb = new RasterBackend(96, 96);
            BrandArt.DrawAppIcon(new Painter(rb), 96, 96);
            int w, h;
            byte[] px = DecodePng(rb.ToPng(), out w, out h);
            Assert.AreEqual(96, w); Assert.AreEqual(96, h);
            CollectionAssert.AreEqual(rb.ToRgba(), px);
            var colours = new HashSet<int>();
            for (int i = 0; i < px.Length; i += 4)
            {
                Assert.AreEqual(255, px[i + 3], "the launcher icon is full-bleed: pixel " + (i / 4 % 96) + "," + (i / 4 / 96) + " is not opaque");
                colours.Add((px[i] >> 4 << 8) | (px[i + 1] >> 4 << 4) | (px[i + 2] >> 4));
            }
            Assert.Greater(colours.Count, 12, "the icon is not a flat fill");
            // the mark is the alien's green, ringed in hazard yellow: both should be plainly there
            int green = 0, yellow = 0;
            for (int i = 0; i < px.Length; i += 4)
            {
                if (px[i + 1] > 180 && px[i] < 190 && px[i + 2] < 130 && px[i + 1] > px[i] + 40) green++;
                else if (px[i] > 200 && px[i + 1] > 150 && px[i + 2] < 90) yellow++;
            }
            Assert.Greater(green, 96 * 96 / 12, "the alien is the focal point");
            Assert.Greater(yellow, 96 * 96 / 200, "the hazard ring and lamp still read at launcher size");
        }
    }
}
