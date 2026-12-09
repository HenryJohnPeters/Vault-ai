using System;
using System.Collections.Generic;
using Area69;
using Area69.UI;

namespace Area69.Preview
{
    /// <summary>
    /// Debug-only shortcuts for the specimen, genetics, breeding, codex and share-card play-tests: a facility that
    /// already has the laboratories, the research and a roster ("mid" = a handful, "late" = a full house with long
    /// names, hybrids and unstable genomes), and switches for the accessibility preferences.
    /// </summary>
    static class CheatsGenetics
    {
        static readonly string[] midSpecies = { "goblin", "goblin", "barry", "gary", "chicken" };
        static readonly string[] lateSpecies = { "accountant", "brainslug", "kevin", "goose", "grandma", "custard", "pigeon", "hamster", "warden", "mollusc", "moth", "prince", "barry" };
        static readonly string[] longNames = { "Sir Wobbleton III", "Bartholomew Squish", "Madam Tentaculara", "Professor Nibbles", "The Honourable Bob", "Wolfeschlegelstein", "Mx Phosphorescence", "Aunt Catastrophe" };

        public static void Kit(UiApp app, string kit, Action tick)
        {
            var g = app.G; var S = g.S;
            bool late = kit == "late";
            if (!g.TutorialDone) g.SkipTutorial();
            foreach (var r in RoomData.Resources) g.Gain(r.id, 50000, true);
            string[] research = late ? new[] { "gen_1", "gen_2", "gen_3", "gen_4", "gen_5", "gen_6", "con_1", "con_2" } : new[] { "gen_1", "gen_2", "gen_3" };
            for (int i = 0; i < research.Length; i++)
                if (ResearchData.Get(research[i]) != null && !S.research.done.Contains(research[i])) S.research.done.Add(research[i]);
            var cmd = g.RoomOfDef("command");
            if (cmd != null) cmd.level = Math.Max(cmd.level, late ? 3 : 2);
            g.Touch(); tick();

            Build(g, "contain", tick); Build(g, "genelab", tick); Build(g, "breeding", tick);
            if (late) { Build(g, "contain", tick); Build(g, "mutation", tick); Build(g, "breeding", tick); }
            for (int i = 0; i < S.facility.rooms.Count; i++)
                if (S.facility.rooms[i].def == "contain") S.facility.rooms[i].level = Math.Max(S.facility.rooms[i].level, late ? 3 : 2);
            for (int i = S.humans.Count; i < (late ? 14 : 8); i++) g.RecruitNow(g.R);
            g.AutoAssign();
            g.Touch(); tick();

            for (int i = 0; i < GeneData.Catalysts.Count; i++)
                if (g.CatalystUnlocked(GeneData.Catalysts[i]) && g.Stock(GeneData.Catalysts[i].id) < 3) g.AddStock(GeneData.Catalysts[i].id, late ? 5 : 3);
            g.AddItem("x_collar", 0, g.R); g.AddItem("x_helmet", 1, g.R);
            if (late) { g.AddItem("x_spikes", 2, g.R); g.AddItem("x_snack", 3, g.R); }

            var list = new List<string>(midSpecies);
            if (late) list.AddRange(lateSpecies);
            int n = 0;
            for (int i = 0; i < list.Count; i++)
            {
                if (!g.HasAlienSpace()) break;
                var a = g.NewAlien(list[i], g.R, "the preview", late ? 3 + (i * 5) % 13 : 3 + i % 3);
                if (a == null || !g.AddAlien(a, false)) continue;
                n++;
                if (late)
                {
                    if (i % 2 == 0) g.RenameAlien(a, longNames[(i / 2) % longNames.Length]);
                    a.instability = (i * 17) % 100;
                    a.mood = 15 + (i * 23) % 85;
                    a.favourite = i % 5 == 0;
                    a.mutations = i % 4;
                    a.skillPts = i % 3;
                    if (i % 6 == 3 && i + 1 < list.Count && list[i + 1] != list[i])
                    {
                        var sa = SpeciesData.Get(a.species); var sb = SpeciesData.Get(list[i + 1]);
                        if (sa != null && sb != null) { a.species2 = sb.id; a.hybridName = Game.HybridName(sa, sb); a.generation = 2; }
                    }
                }
            }
            for (int i = 0; i < WorldData.Enemies.Count && i < (late ? 20 : 5); i++)
                if (!S.codex.seenEnemies.Contains(WorldData.Enemies[i].id)) S.codex.seenEnemies.Add(WorldData.Enemies[i].id);
            g.Touch(); tick();
        }

        static Room Build(Game g, string defId, Action tick)
        {
            var def = RoomData.Get(defId); var f = g.S.facility;
            if (def == null) return null;
            for (int y = 0; y < g.MaxDepth; y++)
            {
                while (f.dug.Count <= y) f.dug.Add(0);
                for (int x = 0; x + def.w <= f.cols; x++)
                {
                    bool free = true;
                    for (int dx = 0; dx < def.w; dx++) if (x + dx == f.shaftX || g.RoomAt(x + dx, y) != null) free = false;
                    if (!free) continue;
                    int saved = f.dug[y];
                    f.dug[y] |= 1 << f.shaftX;
                    for (int dx = 0; dx < def.w; dx++) f.dug[y] |= 1 << (x + dx);
                    if (g.BuildBlocker(def, x, y) != null) { f.dug[y] = saved; continue; }
                    var room = g.StartBuild(defId, x, y);
                    if (room == null) { f.dug[y] = saved; continue; }
                    for (int i = 0; i < g.S.jobs.Count; i++) if (g.S.jobs[i].kind == "build" && g.S.jobs[i].room == room.id) g.S.jobs[i].end = g.S.clock;
                    tick(); tick();
                    return room;
                }
            }
            return null;
        }

        /// <summary>k: large | reduced | aids. v: "1" on, anything else off.</summary>
        public static void Pref(UiApp app, string k, string v)
        {
            bool on = v == "1";
            if (k == "large") app.Prefs.largeText = on;
            else if (k == "reduced") app.Prefs.reducedMotion = on;
            else if (k == "aids") app.Prefs.colourAids = on;
            app.P.ApplySettings(app.Prefs);
        }
    }
}
