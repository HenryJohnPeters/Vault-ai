using System;
using System.Collections.Generic;
using System.Diagnostics;
using Area69;
using Area69.Tests;

namespace Area69.Tools
{
    /// <summary>
    /// a69 play [days] [sessions] [minutes] [seed] [skill] [mode] [skip] – one bot play-through, a line per day ("skip": the tutorial is skipped first)
    /// a69 sweep [days] [runs]                                     – many seeds and play styles, summary table
    /// a69 content                                                 – content counts
    /// </summary>
    static class Program
    {
        static int Arg(string[] a, int i, int def) { int v; return a.Length > i && int.TryParse(a[i], out v) ? v : def; }

        static int Main(string[] args)
        {
            string cmd = args.Length > 0 ? args[0] : "play";
            switch (cmd)
            {
                case "play": return Play(args);
                case "sweep": return Sweep(args);
                case "content": return Content();
                case "fight": return Fight(args);
                default: Console.WriteLine("unknown command"); return 1;
            }
        }

        static int Play(string[] a)
        {
            int days = Arg(a, 1, 14), sessions = Arg(a, 2, 3), minutes = Arg(a, 3, 8);
            uint seed = (uint)Arg(a, 4, 12345);
            var bot = new SimBot(seed, a.Length > 6 ? a[6] : "standard") { skill = Arg(a, 5, 1) };
            if (a.Length > 7 && a[7] == "skip") bot.g.SkipTutorial();
            var sw = Stopwatch.StartNew();
            for (int d = 0; d < days; d++)
            {
                bot.PlayDay(sessions, minutes);
                Console.WriteLine(bot.Summary());
                if (bot.g.S.runOver) { Console.WriteLine("RUN OVER"); break; }
            }
            Console.WriteLine();
            Dump(bot.g);
            foreach (var j in bot.journal) Console.WriteLine(j);
            Console.WriteLine();
            var keys = new List<string>(bot.count.Keys); keys.Sort();
            foreach (var k in keys) Console.Write(k + "=" + bot.count[k] + "  ");
            Console.WriteLine();
            Console.WriteLine("tutorial done: " + bot.g.TutorialDone + "   wall time: " + sw.ElapsedMilliseconds + " ms");
            return 0;
        }

        static void Dump(Game g)
        {
            foreach (var room in g.S.facility.rooms)
            {
                var def = RoomData.Get(room.def);
                var e = g.Efficiency(room);
                Console.WriteLine("  " + def.id.PadRight(10) + " L" + room.level + " " + room.state.PadRight(9) + " @" + room.x + "," + room.y + " staff " + room.staff.Count + "/" + g.SlotsOf(room)
                    + (def.prod != "" ? "  " + def.prod + " " + g.RoomOutput(room).ToString("0.00") + "/m (staff " + e.staff.ToString("0.00") + " pow " + e.power.ToString("0.00") + " adj " + e.adjacency.ToString("0.00") + ")" : ""));
            }
            string[] rs = { "food", "water", "scrap", "materials", "data", "dna", "biomass", "vouchers", "circuits", "medicine", "ammo" };
            foreach (var r in rs) Console.Write(r + " " + Fmt.Num(g.Res(r)) + "/" + Fmt.Num(g.Cap(r)) + " (" + Fmt.Rate(g.NetRate(r)) + ")  ");
            Console.WriteLine();
            Console.WriteLine("power " + g.PowerSupply() + "/" + g.PowerDemand() + " crews " + g.BusyCrews + "/" + g.BuildCrews + " jobs " + g.S.jobs.Count);
            foreach (var h in g.S.humans) Console.WriteLine("  " + h.name.PadRight(22) + " L" + h.level + " " + h.cls.PadRight(10) + " room " + h.room + " busy '" + h.busy + "' morale " + Math.Round(h.morale) + " attrs " + string.Join(",", h.attrs));
            foreach (var a in g.S.aliens) Console.WriteLine("  " + a.name.PadRight(22) + " L" + a.level + " " + a.species + " instab " + Math.Round(a.instability) + " busy '" + a.busy + "'");
            var seen = new List<string>();
            for (int i = Math.Max(0, g.S.log.Count - 25); i < g.S.log.Count; i++) Console.WriteLine("  [" + g.S.log[i].kind + "] " + g.S.log[i].text);
        }

        static int Sweep(string[] a)
        {
            int days = Arg(a, 1, 21), runs = Arg(a, 2, 6);
            int[][] styles = { new[] { 1, 6, 0 }, new[] { 2, 8, 1 }, new[] { 3, 10, 1 }, new[] { 5, 12, 2 } };
            string[] names = { "minimal 1x6m", "casual 2x8m", "regular 3x10m", "keen 5x12m" };
            Console.WriteLine("style            | day | cmd | rooms | pop | hLvl | aliens | aLvl | research | genes | species | ext W/L | score");
            for (int s = 0; s < styles.Length; s++)
            {
                double cmd = 0, rooms = 0, pop = 0, aliens = 0, res = 0, genes = 0, w = 0, l = 0, score = 0, hl = 0, al = 0, species = 0;
                for (int r = 0; r < runs; r++)
                {
                    var bot = new SimBot((uint)(1000 + r * 77 + s)) { skill = styles[s][2] };
                    for (int d = 0; d < days; d++) bot.PlayDay(styles[s][0], styles[s][1]);
                    var S = bot.g.S;
                    cmd += bot.g.CommandLevel; rooms += S.facility.rooms.Count; pop += S.humans.Count; aliens += S.aliens.Count;
                    { double t = 0; foreach (var h in S.humans) t += h.level; hl += S.humans.Count > 0 ? t / S.humans.Count : 0; t = 0; foreach (var x in S.aliens) t += x.level; al += S.aliens.Count > 0 ? t / S.aliens.Count : 0; species += S.codex.species.Count; }
                    res += S.research.done.Count; genes += S.codex.genes.Count; w += S.day.extinctionsSurvived; l += S.day.extinctionsFailed; score += bot.g.Score();
                }
                Console.WriteLine(names[s].PadRight(16) + " | " + (days + 1).ToString().PadLeft(3) + " | " + (cmd / runs).ToString("0.0") + " | " + (rooms / runs).ToString("0.0").PadLeft(5) + " | " + (pop / runs).ToString("0.0").PadLeft(3)
                    + " | " + (hl / runs).ToString("0.0").PadLeft(4) + " | " + (aliens / runs).ToString("0.0").PadLeft(6) + " | " + (al / runs).ToString("0.0").PadLeft(4) + " | " + (res / runs).ToString("0.0").PadLeft(8) + " | " + (genes / runs).ToString("0.0").PadLeft(5) + " | " + (species / runs).ToString("0.0").PadLeft(7) + " | " + (w / runs).ToString("0.0") + "/" + (l / runs).ToString("0.0") + " | " + Math.Round(score / runs));
            }
            return 0;
        }

        static int Fight(string[] a)
        {
            int days = Arg(a, 1, 6);
            var bot = new SimBot((uint)Arg(a, 2, 1154)) { skill = 1, fightExtinctions = false };
            for (int d = 0; d < days; d++) bot.PlayDay(3, 10);
            var g = bot.g;
            bot.Play(1);
            var squad = g.BestSquad(g.SquadMax("extinction"));
            foreach (var r in squad) { var st = g.StatsOf(r); Console.WriteLine("  " + g.UnitName(r).PadRight(22) + " L" + g.UnitLevel(r) + " hp " + Math.Round(st.hp) + " atk " + Math.Round(st.atk) + " def " + Math.Round(st.def) + " spd " + Math.Round(st.spd) + " power " + Math.Round(st.Power) + " [" + string.Join(",", st.abilities) + "]"); }
            var ext = g.NextExtinction();
            Console.WriteLine(ext.name + " L" + ext.level + " due " + g.ExtinctionDue());
            foreach (var w in ext.waves) foreach (var id in w.enemies) { var f = g.EnemyFighter(id, ext.level); Console.WriteLine("    " + f.name.PadRight(22) + " hp " + Math.Round(f.maxHp) + " atk " + Math.Round(f.atk) + " def " + Math.Round(f.def) + " spd " + Math.Round(f.spd)); }
            var b = g.StartBattle("extinction", "", squad);
            if (b == null) { Console.WriteLine("no battle"); return 0; }
            b.Run(true);
            int n = 0;
            foreach (var e in b.events) { if (n++ > Arg(a, 3, 60)) break; Console.WriteLine("  " + e.type + " " + e.text); }
            Console.WriteLine("winner " + b.winner + " rounds " + b.round + " events " + b.events.Count);
            return 0;
        }

        static int Content()
        {
            Console.WriteLine("rooms " + RoomData.Rooms.Count + ", species " + SpeciesData.All.Count + ", genes " + GeneData.Genes.Count + ", catalysts " + GeneData.Catalysts.Count + ", synergies " + GeneData.Synergies.Count);
            Console.WriteLine("abilities " + AbilityData.All.Count + ", items " + ItemData.All.Count + ", robots " + ItemData.Robots.Count + ", research " + ResearchData.All.Count);
            Console.WriteLine("locations " + WorldData.Locations.Count + ", enemies " + WorldData.Enemies.Count + ", authored extinctions " + WorldData.Extinctions.Count);
            Console.WriteLine("events " + ContentRegistry.Events.Count + ", expedition stories " + ContentRegistry.Stories.Count + ", DAVE contexts " + DaveLines.Lines.Count);
            int lines = 0; foreach (var kv in DaveLines.Lines) lines += kv.Value.Length;
            Console.WriteLine("DAVE lines " + lines + ", traits " + HumanData.Traits.Count + ", classes " + HumanData.Classes.Count + ", achievements " + MetaData.Achievements.Count);
            return 0;
        }
    }
}
