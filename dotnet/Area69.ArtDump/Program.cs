using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Area69.Art;

namespace Area69.ArtDump
{
    /// <summary>
    /// Art audition tool. Renders every procedural drawing to contact sheets so the art can be looked at
    /// without a Unity Editor.
    ///
    ///   dotnet run --project dotnet/Area69.ArtDump             writes dotnet/out/art/gallery.html
    ///   ... -- --icons     also rasterises the launcher icon and store graphics into Assets/Area69/Branding/
    ///   ... -- --out dir   output folder for the gallery (default dotnet/out/art)
    /// </summary>
    internal static class Program
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static readonly StringBuilder html = new StringBuilder(1 << 20);
        static readonly Dictionary<string, List<int>> stats = new Dictionary<string, List<int>>();

        static int Main(string[] args)
        {
            string root = FindRoot();
            string outDir = Path.Combine(root, "dotnet", "out", "art");
            for (int i = 0; i + 1 < args.Length; i++) if (args[i] == "--out") outDir = args[i + 1];
            Directory.CreateDirectory(outDir);
            var sw = Stopwatch.StartNew();

            html.Append("<!doctype html><html><head><meta charset=\"utf-8\"><title>AREA 69 art gallery</title><style>")
                .Append("body{background:#12171c;color:#c9d4dc;font:12px/1.3 system-ui,sans-serif;margin:16px}")
                .Append("h1{font-size:20px;color:#f2c11d}h2{font-size:15px;color:#9be564;margin:6px 0 8px}h3{font-size:12px;margin:10px 0 4px;color:#8fa3b5}")
                .Append("section{padding:10px 12px;margin:0 0 18px;background:#1a2128;border:1px solid #2a343d;display:inline-block;min-width:600px;max-width:1500px}")
                .Append(".row{display:flex;flex-wrap:wrap;gap:8px;align-items:flex-end;margin-bottom:8px}")
                .Append("figure{margin:0;text-align:center}figcaption{font-size:10px;color:#8fa3b5;max-width:160px;margin:2px auto 0}")
                .Append(".t{background:#26323a;border-radius:8px;display:block}.l{background:#d9d3c2}.n{background:none}")
                .Append("</style></head><body><h1>AREA 69 art gallery</h1>\n");

            Species(); Genes(); Moods(); Small(); Enemies(); Humans(); Robots(); Rooms(); Cells(); Icons(); Items(); Map(); Brand();

            html.Append("<section id=\"stats\"><h2>Path counts</h2><pre>");
            var line = new StringBuilder();
            foreach (var kv in stats)
            {
                string s = string.Format(Inv, "{0,-12} n={1,4}  min={2,3}  avg={3,5:0.0}  max={4,3}", kv.Key, kv.Value.Count, kv.Value.Min(), kv.Value.Average(), kv.Value.Max());
                line.AppendLine(s);
            }
            html.Append(line).Append("</pre></section></body></html>");
            string file = Path.Combine(outDir, "gallery.html");
            File.WriteAllText(file, html.ToString());
            Console.Write(line.ToString());
            Console.WriteLine("wrote " + file + " (" + (html.Length / 1024) + " KiB) in " + sw.ElapsedMilliseconds + " ms");

            if (args.Contains("--icons")) Branding(Path.Combine(root, "Assets", "Area69", "Branding"));
            return 0;
        }

        static string FindRoot()
        {
            string d = AppContext.BaseDirectory;
            for (int i = 0; i < 10 && d != null; i++)
            {
                if (Directory.Exists(Path.Combine(d, "Assets", "Area69"))) return d;
                d = Path.GetDirectoryName(d);
            }
            return Directory.GetCurrentDirectory();
        }

        // ---------------------------------------------------------------- html helpers

        static void Open(string id, string title) { html.Append("<section id=\"").Append(id).Append("\"><h2>").Append(title).Append("</h2>\n"); }
        static void Close() { html.Append("</section>\n"); }
        static void Row() { html.Append("<div class=\"row\">"); }
        static void EndRow() { html.Append("</div>\n"); }
        static void H3(string s) { html.Append("<h3>").Append(s).Append("</h3>"); }

        static void Fig(string stat, string caption, float w, float h, Action<Painter> draw, string cls = "t")
        {
            var svg = new SvgBackend();
            var p = new Painter(svg);
            draw(p);
            int n = svg.PathCount;
            if (stat != null)
            {
                List<int> l;
                if (!stats.TryGetValue(stat, out l)) stats[stat] = l = new List<int>();
                l.Add(n);
            }
            html.Append("<figure><svg class=\"").Append(cls).Append("\" width=\"").Append(w.ToString("0.#", Inv)).Append("\" height=\"").Append(h.ToString("0.#", Inv))
                .Append("\" viewBox=\"0 0 ").Append(w.ToString("0.#", Inv)).Append(' ').Append(h.ToString("0.#", Inv)).Append("\">").Append(svg.Inner()).Append("</svg>");
            if (caption != null) html.Append("<figcaption>").Append(caption).Append(stat != null ? " <i>" + n + "</i>" : "").Append("</figcaption>");
            html.Append("</figure>");
        }

        // ---------------------------------------------------------------- creatures

        static Genome Mutant(SpeciesDef sp, Rng r, int k)
        {
            var g = CreatureArt.DefaultGenome(sp.id);
            g.lookSeed = r.NextU();
            if (k == 0) return g;
            if (k >= 4)
            {
                // hybrid: half the slots come from another species
                var other = SpeciesData.All[r.Range(0, SpeciesData.All.Count)];
                for (int i = 0; i < GeneData.Slots.Length; i++)
                    if (r.Chance(0.5f)) g.slots[GeneData.Slots[i]] = new GenePair { a = other.genes[i], b = other.genes[i] };
                g.hue = (sp.hue + (r.Chance(0.5f) ? other.hue : sp.hue)) / 2;
                g.hue2 = other.hue2;
                g.size = (sp.size + other.size) / 2;
            }
            int muts = k >= 4 ? 1 : 1 + k;
            for (int m = 0; m < muts; m++)
            {
                string slot = GeneData.Slots[r.Range(0, GeneData.Slots.Length)];
                var list = GeneData.InSlot(slot);
                string id = list[r.Range(0, list.Count)].id;
                g.slots[slot] = new GenePair { a = id, b = id };
            }
            g.hue = ((g.hue + r.Range(-25, 26)) % 360 + 360) % 360;
            g.hue2 = ((g.hue2 + r.Range(-40, 41)) % 360 + 360) % 360;
            g.pattern = r.Chance(0.6f) ? r.Range(1, 5) : 0;
            g.size = Math.Max(0.6f, Math.Min(1.8f, g.size + r.Range(-0.15f, 0.2f)));
            return g;
        }

        static void Species()
        {
            Open("species", "Species: default genome, then three mutants and two hybrids each");
            var r = new Rng(6969);
            int n = 0;
            foreach (var sp in SpeciesData.All)
            {
                if (n % 9 == 0) { if (n > 0) Close(); if (n > 0) Open("species" + (n / 9), "Species (continued)"); }
                n++;
                Row();
                for (int k = 0; k < 6; k++)
                {
                    var g = Mutant(sp, r, k);
                    float size = k == 0 ? 150 : 110;
                    Fig("creature", k == 0 ? sp.name : (k >= 4 ? "hybrid" : "mutant"), size, size, p => CreatureArt.Draw(p, size, size, g, sp.id, 0f));
                }
                Fig(null, "unknown", 80, 80, p => CreatureArt.DrawSilhouette(p, 80, 80, sp.id));
                Fig(null, "egg", 80, 80, p => CreatureArt.DrawEgg(p, 80, 80, sp.hue, sp.hue2, 0f));
                EndRow();
            }
            Close();
        }

        static Genome Base(int hue, int hue2)
        {
            var g = new Genome { hue = hue, hue2 = hue2, size = 1f, lookSeed = 4242 };
            string[] d = { "blob", "smooth", "two", "grin", "stubby", "stubs", "bare", "bald", "simple", "plain" };
            for (int i = 0; i < d.Length; i++) g.slots[GeneData.Slots[i]] = new GenePair { a = d[i], b = d[i] };
            return g;
        }

        static void Genes()
        {
            Open("genes", "Every gene of every slot on a plain base creature");
            int si = 0;
            foreach (string slot in GeneData.Slots)
            {
                if (si == 5) { Close(); Open("genes2", "Genes (continued)"); }
                H3(GeneData.SlotNames[slot]);
                Row();
                foreach (var gd in GeneData.InSlot(slot))
                {
                    var g = Base(100 + si * 31, 320 + si * 47);
                    g.slots[slot] = new GenePair { a = gd.id, b = gd.id };
                    Fig("gene", gd.id, 118, 118, p => CreatureArt.Draw(p, 118, 118, g, "", 0f));
                }
                EndRow();
                si++;
            }
            H3("Pattern 0..4 and size 0.6 / 1.0 / 1.4 / 1.8");
            Row();
            for (int pat = 0; pat < 5; pat++) { var g = Base(200, 30); g.pattern = pat; Fig("gene", "pattern " + pat, 118, 118, p => CreatureArt.Draw(p, 118, 118, g, "", 0f)); }
            foreach (float s in new[] { 0.6f, 1f, 1.4f, 1.8f }) { var g = Base(20, 200); g.size = s; Fig("gene", "size " + s.ToString(Inv), 118, 118, p => CreatureArt.Draw(p, 118, 118, g, "", 0f)); }
            EndRow();
            H3("Body x legs (do the silhouettes survive each other?)");
            foreach (string body in new[] { "slug", "twin", "chonk", "lanky" })
            {
                Row();
                foreach (var gd in GeneData.InSlot("legs"))
                {
                    var g = Base(160, 20); g.pattern = 2;
                    g.slots["body"] = new GenePair { a = body, b = body };
                    g.slots["legs"] = new GenePair { a = gd.id, b = gd.id };
                    g.slots["arms"] = new GenePair { a = "tentacles", b = "tentacles" };
                    g.slots["back"] = new GenePair { a = "wings", b = "wings" };
                    Fig("gene", body + "+" + gd.id, 100, 100, p => CreatureArt.Draw(p, 100, 100, g, "", 0f));
                }
                EndRow();
            }
            Close();
        }

        static void Moods()
        {
            Open("moods", "Moods and animation frames");
            string[] moods = { "idle", "happy", "angry", "sleepy", "hurt", "loose" };
            foreach (string id in new[] { "goblin", "goose", "kevin", "mollusc", "vending" })
            {
                Row();
                var g = CreatureArt.DefaultGenome(id);
                foreach (string m in moods) Fig("creature", id + " " + m, 110, 110, p => CreatureArt.Draw(p, 110, 110, g, id, 0f, m));
                foreach (float t in new[] { 0.7f, 1.9f, 4.05f }) Fig("creature", "t=" + t.ToString(Inv), 110, 110, p => CreatureArt.Draw(p, 110, 110, g, id, t));
                EndRow();
            }
            Close();
        }

        static void Small()
        {
            Open("small", "Everything at 48 px");
            Row();
            foreach (var sp in SpeciesData.All) { var g = CreatureArt.DefaultGenome(sp.id); Fig(null, null, 48, 48, p => CreatureArt.Draw(p, 48, 48, g, sp.id, 0f)); }
            EndRow();
            Row();
            foreach (var e in WorldData.Enemies) Fig(null, null, 48, 48, p => EnemyArt.Draw(p, 48, 48, e, 0f));
            EndRow();
            Row();
            var r = new Rng(77);
            for (int i = 0; i < 14; i++) { var look = Look(r); string cls = i < HumanData.Classes.Count ? HumanData.Classes[i].id : ""; Fig(null, null, 48, 48, p => HumanArt.Draw(p, 48, 48, look, cls, 0f)); }
            foreach (var rb in ItemData.Robots) Fig(null, null, 48, 48, p => RobotArt.Draw(p, 48, 48, rb.id, 5, 0f));
            EndRow();
            Close();
        }

        // ---------------------------------------------------------------- enemies, humans, robots

        static void Enemies()
        {
            Open("enemies", "Enemies");
            Row();
            int n = 0;
            foreach (var e in WorldData.Enemies)
            {
                if (n > 0 && n % 12 == 0) { EndRow(); Row(); }
                n++;
                float s = e.boss ? 170 : 120;
                Fig("enemy", e.id + " / " + e.sig, s, s, p => EnemyArt.Draw(p, s, s, e, 0f));
            }
            foreach (string kind in new[] { "robot", "alien", "human", "beast", "boss", "structure" })
            {
                var e = new EnemyDef { id = "x", kind = kind, sig = "nonsense", hue = 200, boss = kind == "boss" };
                Fig("enemy", "fallback " + kind, 100, 100, p => EnemyArt.Draw(p, 100, 100, e, 0f));
            }
            EndRow();
            Close();
        }

        static HumanLook Look(Rng r)
        {
            return new HumanLook { skin = r.Range(0, 6), hair = r.Range(0, 10), hairCol = r.Range(0, 7), face = r.Range(0, 5), eyes = r.Range(0, 6), mouth = r.Range(0, 6), extra = r.Range(0, 9), outfit = r.Range(0, 6), body = r.Range(0, 4) };
        }

        static void Humans()
        {
            Open("humans", "Humans: one per class (and unassigned), then varied recruits, busts and moods");
            var r = new Rng(1234);
            Row();
            var classes = new List<string> { "" };
            foreach (var c in HumanData.Classes) classes.Add(c.id);
            foreach (string c in classes) { var look = Look(r); Fig("human", c.Length == 0 ? "(recruit)" : c, 100, 140, p => HumanArt.Draw(p, 100, 140, look, c, 0f)); }
            EndRow();
            Row();
            for (int i = 0; i < 10; i++)
            {
                var look = new HumanLook { skin = i % 6, hair = i, hairCol = i % 7, face = i % 5, eyes = i % 6, mouth = i % 6, extra = i % 9, outfit = i % 6, body = i % 4 };
                Fig("human", "look " + i, 100, 140, p => HumanArt.Draw(p, 100, 140, look, "", 0f));
            }
            EndRow();
            Row();
            for (int i = 0; i < 12; i++) { var look = Look(r); string c = classes[(i * 4 + 1) % classes.Count]; Fig("human", "bust " + c, 96, 96, p => HumanArt.Draw(p, 96, 96, look, c, 0f, true)); }
            EndRow();
            Row();
            var one = Look(r);
            foreach (string m in new[] { "idle", "happy", "angry", "scared", "hurt", "sleepy" })
            {
                Fig("human", m, 90, 126, p => HumanArt.Draw(p, 90, 126, one, "engineer", 0f, false, m));
                Fig("human", m, 80, 80, p => HumanArt.Draw(p, 80, 80, one, "engineer", 0f, true, m));
            }
            EndRow();
            Close();
        }

        static void Robots()
        {
            Open("robots", "Robots (two seeds and a glitch each) and DAVE");
            Row();
            foreach (var rb in ItemData.Robots)
            {
                Fig("robot", rb.id, 120, 120, p => RobotArt.Draw(p, 120, 120, rb.id, 1, 0f));
                Fig("robot", "seed 2", 90, 90, p => RobotArt.Draw(p, 90, 90, rb.id, 987654, 0f));
                Fig("robot", "glitch", 90, 90, p => RobotArt.Draw(p, 90, 90, rb.id, 1, 0.4f, true));
            }
            Fig("robot", "unknown", 90, 90, p => RobotArt.Draw(p, 90, 90, "wat", 1, 0f));
            EndRow();
            Row();
            foreach (string m in new[] { "calm", "smug", "alarm", "sad", "glitch", "proud", "??" }) Fig("dave", "DAVE " + m, 130, 130, p => RobotArt.DrawDave(p, 130, 130, m, 0f));
            Fig("dave", "48", 48, 48, p => RobotArt.DrawDave(p, 48, 48, "calm", 0f));
            EndRow();
            Close();
        }

        // ---------------------------------------------------------------- rooms

        static void Rooms()
        {
            var theme = MetaData.Theme("default");
            int n = 0, sec = 0;
            Open("rooms", "Rooms at level 1 / 3 / 5");
            foreach (var rd in RoomData.Rooms)
            {
                if (n > 0 && n % 9 == 0) { Close(); sec++; Open("rooms" + sec, "Rooms (continued)"); }
                n++;
                float w = 110 * rd.w, h = 110;
                Row();
                foreach (int lv in new[] { 1, 3, 5 }) Fig("room", rd.id + " L" + lv, w, h, p => RoomArt.DrawRoom(p, w, h, rd.id, lv, theme, 0f), "n");
                EndRow();
            }
            Close();
            Open("roomstates", "Room states and themes");
            foreach (string id in new[] { "reactor", "hydro", "contain", "command" })
            {
                var rd = RoomData.Get(id);
                float w = 110 * rd.w, h = 110;
                Row();
                foreach (string st in new[] { "ok", "building", "upgrading", "damaged", "off" }) Fig("room", id + " " + st, w, h, p => RoomArt.DrawRoom(p, w, h, id, 2, theme, 0f, st), "n");
                EndRow();
            }
            Row();
            foreach (var th in MetaData.Themes) Fig("room", th.id, 220, 110, p => RoomArt.DrawRoom(p, 220, 110, "lab", 3, th, 0f), "n");
            EndRow();
            Row();
            Fig("room", "unknown id", 220, 110, p => RoomArt.DrawRoom(p, 220, 110, "nonsense", 1, theme, 0f), "n");
            Fig("room", "null theme", 220, 110, p => RoomArt.DrawRoom(p, 220, 110, "pub", 1, null, 0f), "n");
            EndRow();
            Close();
        }

        static void Cells()
        {
            var theme = MetaData.Theme("default");
            Open("cells", "Rock, cavity, lift, surface");
            Row();
            string[] feats = { "", "", "ore", "spring", "fungus", "crystal", "ruin", "hotrock", "void", "pipe" };
            for (int i = 0; i < feats.Length; i++) { string f = feats[i]; uint seed = (uint)(i * 7919 + 3); Fig("cell", "rock " + f, 110, 110, p => RoomArt.DrawRock(p, 110, 110, seed, f, theme), "n"); }
            EndRow();
            Row();
            for (int i = 0; i < 3; i++) { uint seed = (uint)(i * 31 + 5); Fig("cell", "cavity", 110, 110, p => RoomArt.DrawCavity(p, 110, 110, seed, theme), "n"); }
            Fig("cell", "lift", 110, 110, p => RoomArt.DrawLift(p, 110, 110, theme), "n");
            EndRow();
            Row();
            foreach (int d in new[] { 0, 1, 3, 6, 10, 14 }) { int dd = d; Fig("cell", "rock depth " + d, 138, 124, p => RoomArt.DrawRock(p, 138, 124, (uint)(d * 17 + 2), "", theme, dd), "n"); }
            EndRow();
            Row();
            foreach (int d in new[] { 0, 3, 6, 10, 14 }) { int dd = d; Fig("cell", "cavity depth " + d, 138, 124, p => RoomArt.DrawCavity(p, 138, 124, (uint)(d * 17 + 3), theme, dd), "n"); }
            foreach (int d in new[] { 0, 1, 11 }) { int dd = d; Fig("cell", "lift depth " + d, 138, 124, p => RoomArt.DrawLift(p, 138, 124, theme, dd), "n"); }
            EndRow();
            foreach (float d in new[] { 0f, 0.3f, 0.5f, 0.78f })
            {
                Row();
                Fig("surface", "surface dayPhase " + d.ToString(Inv), 720, 150, p => RoomArt.DrawSurface(p, 720, 150, d, 0f, false), "n");
                if (d == 0.5f || d == 0f) Fig("surface", "siege", 720, 150, p => RoomArt.DrawSurface(p, 720, 150, d, 0f, true), "n");
                EndRow();
            }
            // a little mock cross-section, to judge the pieces together
            H3("Mock cross-section");
            html.Append("<div style=\"display:grid;grid-template-columns:repeat(7,110px);width:770px;line-height:0\">");
            html.Append("<div style=\"grid-column:span 7\">"); Fig(null, null, 770, 150, p => RoomArt.DrawSurface(p, 770, 150, 0.45f, 0f, false), "n"); html.Append("</div>");
            string[][] rows =
            {
                new[] { "#", "command", null, null, "|", "reactor", null },
                new[] { "quarters", null, "hydro", null, "|", "lab", null },
                new[] { "#", "contain", null, ".", "|", "canteen", null },
                new[] { "#ore", "#", ".", "#crystal", "|", "#", "#" },
            };
            int ry = 0;
            foreach (var cells in rows)
            {
                for (int x = 0; x < cells.Length; x++)
                {
                    string c = cells[x];
                    if (c == null) continue;
                    uint seed = (uint)(ry * 97 + x * 13 + 1);
                    int depth = ry;
                    if (c == "|") html.Append("<div>").Append(Cell(110, p => RoomArt.DrawLift(p, 110, 110, theme, depth))).Append("</div>");
                    else if (c == ".") html.Append("<div>").Append(Cell(110, p => RoomArt.DrawCavity(p, 110, 110, seed, theme, depth))).Append("</div>");
                    else if (c[0] == '#') { string f = c.Substring(1); html.Append("<div>").Append(Cell(110, p => RoomArt.DrawRock(p, 110, 110, seed, f, theme, depth))).Append("</div>"); }
                    else
                    {
                        var rd = RoomData.Get(c);
                        float w = 110 * rd.w;
                        html.Append("<div style=\"grid-column:span ").Append(rd.w).Append("\">").Append(Cell(w, p => RoomArt.DrawRoom(p, w, 110, c, 2 + (x % 3), theme, 0f))).Append("</div>");
                    }
                }
                ry++;
            }
            html.Append("</div>");
            // the whole column, top to bottom, to judge the strata and the joins between rows
            H3("Strata column");
            html.Append("<div style=\"display:grid;grid-template-columns:repeat(5,110px);width:550px;line-height:0\">");
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 5; x++)
                {
                    uint seed = (uint)(y * 97 + x * 13 + 7); int depth = y;
                    if (x == 2) html.Append("<div>").Append(Cell(110, p => RoomArt.DrawLift(p, 110, 110, theme, depth))).Append("</div>");
                    else if (x == 3 && y % 4 == 1) html.Append("<div>").Append(Cell(110, p => RoomArt.DrawCavity(p, 110, 110, seed, theme, depth))).Append("</div>");
                    else html.Append("<div>").Append(Cell(110, p => RoomArt.DrawRock(p, 110, 110, seed, "", theme, depth))).Append("</div>");
                }
            html.Append("</div>");
            Close();
        }

        static string Cell(float w, Action<Painter> draw)
        {
            var svg = new SvgBackend();
            draw(new Painter(svg));
            return "<svg width=\"" + w.ToString("0.#", Inv) + "\" height=\"110\" viewBox=\"0 0 " + w.ToString("0.#", Inv) + " 110\">" + svg.Inner() + "</svg>";
        }

        // ---------------------------------------------------------------- icons, items, map, brand

        public static List<string> IconIds()
        {
            var ids = new List<string>();
            foreach (var r in RoomData.Resources) ids.Add(r.id);
            ids.AddRange(new[] { "infra", "science", "military", "life" });
            ids.AddRange(AbilityData.ElementNames.Keys);
            ids.AddRange(new[] { "weapon", "armour", "gadget", "cyber", "gear" });
            foreach (var c in GeneData.Catalysts) if (!ids.Contains(c.kind)) ids.Add(c.kind);
            foreach (var f in WorldData.Factions) ids.Add(f.id);
            foreach (var s in AbilityData.Statuses) ids.Add(s.id);
            ids.AddRange(("build dig people aliens robots lab research craft map battle shop settings codex calendar trophy dave lock check cross plus minus info warn clock heart star skull share " +
                          "back close menu play pause speed gift ad sound music haptic save trash edit swap up down left right home incident report trade weekly daily shield sword boot brain dna egg").Split(' '));
            var seen = new HashSet<string>();
            var o = new List<string>();
            foreach (string id in ids) if (seen.Add(id)) o.Add(id);
            return o;
        }

        static void Icons()
        {
            Open("icons", "Icons at 48 and 24 px");
            var ids = IconIds();
            var cols = new[] { Col.Hex(0xe8eef2), Col.Hex(0x9be564), Col.Hex(0xf2c11d), Col.Hex(0x4fc3f7), Col.Hex(0xff8a80) };
            for (int pass = 0; pass < 2; pass++)
            {
                float s = pass == 0 ? 48 : 24;
                Row();
                int i = 0, missing = 0;
                foreach (string id in ids)
                {
                    var c = cols[i++ % cols.Length];
                    if (!IconArt.Has(id)) missing++;
                    Fig(pass == 0 ? "icon" : null, pass == 0 ? id + (IconArt.Has(id) ? "" : " ✗") : null, s, s, p => IconArt.Draw(p, s, s, id, c));
                }
                Fig(null, pass == 0 ? "(unknown)" : null, s, s, p => IconArt.Draw(p, s, s, "no-such-icon", cols[0]));
                EndRow();
                if (pass == 0) H3(missing + " of " + ids.Count + " ids report Has() == false");
            }
            Row();
            foreach (string id in ids.Take(40)) Fig(null, null, 24, 24, p => IconArt.Draw(p, 24, 24, id, Col.Hex(0x1b2229)), "t l");
            EndRow();
            Close();
        }

        static void Items()
        {
            Open("items", "Items, supplies and catalysts (rarity 0..4 cycles)");
            Row();
            int i = 0;
            foreach (var it in ItemData.All) { int rar = i++ % 5; Fig("item", it.id, 84, 84, p => ItemArt.Draw(p, 84, 84, it.id, rar)); }
            EndRow();
            Row();
            foreach (var su in ItemData.Supplies) Fig("item", su.id, 84, 84, p => ItemArt.Draw(p, 84, 84, su.id, 0));
            foreach (var c in GeneData.Catalysts) Fig("item", c.id, 84, 84, p => ItemArt.Draw(p, 84, 84, c.id, 0));
            foreach (string s in new[] { "weapon", "armour", "gadget", "cyber", "gear", "wat" }) Fig("item", "fallback " + s, 84, 84, p => ItemArt.Draw(p, 84, 84, s, 2));
            EndRow();
            Row();
            foreach (var it in ItemData.All.Take(20)) Fig(null, null, 40, 40, p => ItemArt.Draw(p, 40, 40, it.id, 1));
            EndRow();
            Close();
        }

        static void Map()
        {
            Open("map", "Map, locations and battle backdrops");
            Row();
            Fig("map", "map", 720, 480, p =>
            {
                MapArt.DrawMap(p, 720, 480, 0f);
                foreach (var l in WorldData.Locations)
                {
                    p.Save(); p.Translate(l.x * 720 - 22, l.y * 480 - 22);
                    MapArt.DrawLocation(p, 44, 44, l.id, l.tier <= 3);
                    p.Restore();
                }
            }, "n");
            EndRow();
            Row();
            foreach (var l in WorldData.Locations) Fig("loc", l.id, 84, 84, p => MapArt.DrawLocation(p, 84, 84, l.id, true));
            Fig("loc", "locked", 84, 84, p => MapArt.DrawLocation(p, 84, 84, "market", false));
            Fig("loc", "unknown", 84, 84, p => MapArt.DrawLocation(p, 84, 84, "atlantis", true));
            EndRow();
            Row();
            foreach (string k in new[] { "facility", "wasteland", "patrol", "lab", "boss" }) Fig("backdrop", k, 360, 200, p => MapArt.DrawBattleBackdrop(p, 360, 200, k, 0f), "n");
            EndRow();
            Close();
        }

        static void Brand()
        {
            Open("brand", "Brand");
            Row();
            Fig("brand", "logo", 640, 300, p => BrandArt.DrawLogo(p, 640, 300, 0f), "n");
            Fig("brand", "logo small", 240, 112, p => BrandArt.DrawLogo(p, 240, 112, 0f), "n");
            Fig("brand", "app icon", 256, 256, p => BrandArt.DrawAppIcon(p, 256, 256), "n");
            Fig("brand", "96", 96, 96, p => BrandArt.DrawAppIcon(p, 96, 96), "n");
            Fig("brand", "48", 48, 48, p => BrandArt.DrawAppIcon(p, 48, 48), "n");
            EndRow();
            Row();
            Fig("brand", "adaptive back", 216, 216, p => BrandArt.DrawAppIconLayer(p, 216, 216, true), "n");
            Fig("brand", "adaptive fore", 216, 216, p => BrandArt.DrawAppIconLayer(p, 216, 216, false), "n");
            Fig("brand", "adaptive both", 216, 216, p => { BrandArt.DrawAppIconLayer(p, 216, 216, true); BrandArt.DrawAppIconLayer(p, 216, 216, false); }, "n");
            EndRow();
            Row();
            foreach (float t in new[] { 0.06f, 0.25f, 0.45f, 1.1f, BrandArt.SplashSettled })
                Fig("brand", "boot t=" + t.ToString("0.00", CultureInfo.InvariantCulture), 320, 180, p => BrandArt.DrawSplash(p, 320, 180, t, true), "n");
            EndRow();
            Row();
            foreach (var f in WorldData.Factions) Fig("brand", "faction " + f.id, 110, 110, p => BrandArt.DrawFaction(p, 110, 110, f.id));
            Fig("brand", "faction wild", 110, 110, p => BrandArt.DrawFaction(p, 110, 110, "wild"));
            Fig("brand", "stamp", 220, 110, p => BrandArt.DrawStamp(p, 220, 110, Col.Hex(0xc8352b)), "t l");
            Fig("brand", "stamp", 160, 70, p => BrandArt.DrawStamp(p, 160, 70, Col.Hex(0x2f7d4f)), "t l");
            EndRow();
            Row();
            foreach (string s in new[] { "default", "gold", "nonsense" }) Fig("brand", "card " + s, 300, 400, p => BrandArt.DrawCardFrame(p, 300, 400, s), "n");
            Fig("brand", "feature graphic", 512, 250, p => Feature(p, 512, 250), "n");
            EndRow();
            Close();
        }

        /// <summary>Store feature graphic (1024 x 500 on Google Play): backdrop, logo and a line-up of the residents.</summary>
        static void Feature(Painter p, float w, float h)
        {
            MapArt.DrawBattleBackdrop(p, w, h, "facility", 0f);
            p.Rect(0, 0, w, h, Col.Hex(0x0a1016, 0.42f));                       // push the wall back
            // a work lamp up to the right, pooling where the residents stand; the sign lit green by its own saucer
            p.Beams(new[] { w * 0.75f }, 0, h, w * 0.04f, w * 0.25f, Col.Hex(0xfff0c8, 0.13f), 6, 1.2f);
            p.Glow(w * 0.74f, h * 0.94f, w * 0.34f, h * 0.11f, Col.Hex(0xfff0c8, 0.24f), 6, 1.3f);
            p.Glow(w * 0.31f, h * 0.4f, w * 0.38f, h * 0.44f, Col.Hex(0x9be564, 0.15f), 7, 1.5f);
            p.Save(); p.Translate(w * 0.03f, h * 0.08f); BrandArt.DrawLogo(p, w * 0.56f, h * 0.62f, 0f); p.Restore();
            string[] ids = { "goblin", "goose", "kevin", "custard", "hamster", "accountant", "vending" };
            float s = h * 0.44f, x = w * 0.02f;
            for (int i = 0; i < ids.Length; i++)
            {
                var g = CreatureArt.DefaultGenome(ids[i]);
                float k = i >= 4 ? 1.02f : 0.8f;
                float cx = i >= 4 ? w * (0.565f + (i - 4) * 0.118f) : x + i * s * 0.78f;
                float cy = i >= 4 ? h * 0.96f - s * k : h * 0.99f - s * k;
                p.Save(); p.Translate(cx, cy); CreatureArt.Draw(p, s * k, s * k, g, ids[i], 0f, i % 2 == 0 ? "happy" : "idle"); p.Restore();
            }
            // a soft vignette (export-only art, so a real gradient)
            p.Begin(); p.AddRect(0, 0, w, h);
            p.FillRadial(w * 0.5f, h * 0.46f, w * 0.62f, new[] { Col.Black.A(0f), Col.Black.A(0f), Col.Black.A(0.5f) }, new[] { 0f, 0.55f, 1f });
        }

        static void Branding(string dir)
        {
            Directory.CreateDirectory(dir);
            var all = Stopwatch.StartNew();
            // Google Play hi-res icon: full bleed, Play applies its own mask and shadow
            Save(dir, "icon-512.png", 512, 512, p => BrandArt.DrawAppIcon(p, 512, 512));
            Save(dir, "icon-192.png", 192, 192, p => BrandArt.DrawAppIcon(p, 192, 192));
            // Android 8+ adaptive icon layers (108 dp at xxxhdpi = 432 px); the launcher masks and parallaxes them
            Save(dir, "icon-adaptive-background.png", 432, 432, p => BrandArt.DrawIconLayer(p, 432, 432, "background"));
            Save(dir, "icon-adaptive-foreground.png", 432, 432, p => BrandArt.DrawIconLayer(p, 432, 432, "foreground"));
            Save(dir, "icon-adaptive-monochrome.png", 432, 432, p => BrandArt.DrawIconLayer(p, 432, 432, "monochrome"));
            // pre-Android-8 launchers: a shaped icon with its own margin and drop shadow
            SaveShaped(dir, "icon-legacy.png", 192, false);
            SaveShaped(dir, "icon-round.png", 192, true);
            // Unity splash: the boot card's backdrop behind, the sign as the logo (the game's own boot card follows it)
            Save(dir, "splash-back-1920x1080.png", 1920, 1080, p => BrandArt.DrawSplash(p, 1920, 1080, BrandArt.SplashSettled, false));
            Save(dir, "splash-logo-1280x600.png", 1280, 600, p => BrandArt.DrawLogo(p, 1280, 600, 0f));
            // key art (the title screen's cut-away with the sign): store promo and press
            Save(dir, "keyart-1920x1080.png", 1920, 1080, p => BrandArt.DrawKeyArt(p, 1920, 1080, 0f));
            Save(dir, "feature-1024x500.png", 1024, 500, p => Feature(p, 1024, 500));
            Console.WriteLine("branding done in " + all.ElapsedMilliseconds + " ms");
        }

        static void Save(string dir, string name, int w, int h, Action<Painter> draw)
        {
            var rb = new RasterBackend(w, h);
            draw(new Painter(rb));
            Write(Path.Combine(dir, name), Png.Encode(rb.ToRgba(), w, h));
        }

        static void Write(string file, byte[] png)
        {
            File.WriteAllBytes(file, png);
            Console.WriteLine("wrote " + file + " (" + (png.Length / 1024) + " KiB)");
        }

        /// <summary>
        /// A legacy launcher icon: the full-bleed icon masked to a rounded square (or a circle) inset by 1/12 of the
        /// canvas, over a soft drop shadow, the way pre-adaptive Android launcher icons were drawn.
        /// </summary>
        static void SaveShaped(string dir, string name, int size, bool round)
        {
            float inset = size / 12f, inner = size - inset * 2, radius = round ? inner * 0.5f : inner * 0.19f;
            var art = new RasterBackend(size, size);
            var ap = new Painter(art);
            ap.Save(); ap.Translate(inset, inset); BrandArt.DrawAppIcon(ap, inner, inner); ap.Restore();
            byte[] icon = art.ToRgba();
            Mask(icon, size, (x, y) => InShape(x - inset, y - inset, inner, radius));

            var shadow = new RasterBackend(size, size);
            var sp = new Painter(shadow);
            for (int i = 3; i >= 1; i--) sp.Rect(inset - i * 0.5f, inset + size * 0.012f * i, inner + i, inner + i * 0.4f, Col.Hex(0x000000, 0.13f), radius + i);
            byte[] o = shadow.ToRgba();
            Over(o, icon);
            Write(Path.Combine(dir, name), Png.Encode(o, size, size));
        }

        static bool InShape(float x, float y, float s, float r)
        {
            if (x < 0 || y < 0 || x > s || y > s) return false;
            float cx = Math.Max(r - x, Math.Max(0, x - (s - r))), cy = Math.Max(r - y, Math.Max(0, y - (s - r)));
            return cx * cx + cy * cy <= r * r;
        }

        /// <summary>Multiplies the alpha of an RGBA buffer by a shape's coverage, 4 x 4 samples per pixel.</summary>
        static void Mask(byte[] rgba, int size, Func<float, float, bool> inside)
        {
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int n = 0;
                    for (int sy = 0; sy < 4; sy++) for (int sx = 0; sx < 4; sx++) if (inside(x + (sx + 0.5f) / 4f, y + (sy + 0.5f) / 4f)) n++;
                    int i = (y * size + x) * 4 + 3;
                    rgba[i] = (byte)Math.Round(rgba[i] * n / 16f);
                }
        }

        /// <summary>Straight-alpha "source over" of src onto dst, in place.</summary>
        static void Over(byte[] dst, byte[] src)
        {
            for (int i = 0; i < dst.Length; i += 4)
            {
                float sa = src[i + 3] / 255f, da = dst[i + 3] / 255f, oa = sa + da * (1 - sa);
                if (oa <= 0) { dst[i] = dst[i + 1] = dst[i + 2] = dst[i + 3] = 0; continue; }
                for (int c = 0; c < 3; c++) dst[i + c] = (byte)Math.Round((src[i + c] * sa + dst[i + c] * da * (1 - sa)) / oa);
                dst[i + 3] = (byte)Math.Round(oa * 255);
            }
        }
    }
}
