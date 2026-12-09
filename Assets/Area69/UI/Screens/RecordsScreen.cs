using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// The trophy drawer: achievements, this run's statistics and score sheet, the hall of records and the facility
    /// log. Scores come from Game.Score / ScoreBreakdown and the records from the save; nothing here is uploaded.
    /// </summary>
    public sealed partial class UiApp
    {
        string recTab = "achievements";         // achievements | run | hall | log
        string logKind = "all";

        // AchievementDef carries no "secret" flag, so the two that are funnier as a surprise are kept quiet here.
        static readonly HashSet<string> secretAchievements = new HashSet<string> { "love", "keith" };

        VNode RecordsScreen()
        {
            if (Arg != "")
            {
                if (Arg == "achievements" || Arg == "run" || Arg == "hall" || Arg == "log") recTab = Arg;
                stack[stack.Count - 1].arg = null;
            }
            var tabs = Kit.Tabs("tab.rec", new[] { "achievements", "run", "hall", "log" }, new[] { "Achievements", "This Run", "Hall of Records", "Facility Log" }, recTab, v => { recTab = v; },
                new[] { "trophy", "star", "report", "codex" });
            VNode page;
            switch (recTab)
            {
                case "run": page = RecordsRun(); break;
                case "hall": page = RecordsHall(); break;
                case "log": page = RecordsLog(); break;
                default: page = RecordsAchievements(); break;
            }
            var body = V.Box(null, tabs, Kit.Gap(12), page).St(new Style().Grow(1).Shrink(1).Basis(0));
            return Kit.Screen("Records", G.S.facilityName + "  ·  day " + G.S.day.survivalDay + "  ·  " + ModeName(G.S.mode), body,
                V.Row("row", Kit.Icon("trophy", 24, Theme.Hazard).St(new Style().Margin(0, 0, 8, 0)), V.Text(Points(G.Score()), "t-h3 c-hazard"), V.Text("  pts", "t-sm c-dim")).St(new Style().Margin(0, 0, 10, 0)));
        }

        // ------------------------------------------------------------------ achievements

        VNode RecordsAchievements()
        {
            var all = MetaData.Achievements;
            int done = 0;
            for (int i = 0; i < all.Count; i++) if (G.S.achievements.Contains(all[i].id)) done++;

            // earned first, then nearest to completion
            var order = new List<AchievementDef>(all);
            order.Sort((a, b) =>
            {
                bool da = G.S.achievements.Contains(a.id), db = G.S.achievements.Contains(b.id);
                if (da != db) return da ? -1 : 1;
                double fa = a.target <= 0 ? 1 : Math.Min(1, G.Stat(a.stat) / a.target), fb = b.target <= 0 ? 1 : Math.Min(1, G.Stat(b.stat) / b.target);
                int c = fb.CompareTo(fa);
                return c != 0 ? c : all.IndexOf(a).CompareTo(all.IndexOf(b));
            });

            var grid = V.Row(null).St(new Style().Wrap());
            for (int i = 0; i < order.Count; i++)
            {
                var a = order[i];
                bool got = G.S.achievements.Contains(a.id);
                bool secret = !got && secretAchievements.Contains(a.id);
                Col c = got ? Theme.Good : secret ? Theme.Cyan : Theme.Dim;
                var card = V.Row("panel-inset",
                    V.Box(null, Kit.Icon(got ? "trophy" : secret ? "lock" : "trophy", 30, c)).St(new Style().Size(56, 56).Radius(28).Center().Border(3, c).Margin(0, 0, 12, 0).Bg(got ? Theme.GoodDark.A(0.35f) : Theme.Bg1)),
                    V.Box(null,
                        V.Row("row",
                            V.Text(secret ? "Classified" : a.name, "t-bold t-cut").St(new Style().Shrink(1).Color(got ? Theme.Text : secret ? Theme.Cyan : Theme.Text)),
                            got ? Kit.Icon("check", 20, Theme.Good).St(new Style().Margin(8, 0, 0, 0)) : null),
                        V.Text(secret ? "You will know it when it happens. So will HR." : a.desc, "t-sm c-dim t-wrap"),
                        got || secret ? null : Kit.ProgressBar(G.Stat(a.stat), a.target, null, 16).St(new Style().Margin(0, 5, 0, 0)),
                        V.Row("row",
                            Kit.ResIcon("vouchers", 20).St(new Style().Margin(0, 0, 6, 0)),
                            V.Text(got ? "+" + Fmt.Num(a.vouchers) + " Vouchers paid" : "+" + Fmt.Num(a.vouchers) + " Vouchers", "t-sm").St(new Style().Color(got ? Theme.Good : Theme.Dim))).St(new Style().Margin(0, 4, 0, 0))).St(new Style().Grow(1).Shrink(1).Basis(0))).Key("ach." + a.id);
                card.St(new Style().Grow(1).Shrink(1).Basis(380).Min(340, null).Margin(0, 0, 10, 10).Pad(12, 10).Al(Align.Center).Opacity(got ? 1f : 0.92f));
                grid.Add(card);
            }
            return V.Box("panel",
                V.Row("row",
                    Kit.Cut("COMMENDATIONS, CITATIONS AND THINGS KEITH DID", "t-cap c-hazard"),
                    V.Text(done + " of " + all.Count + " earned", "t-bold")).St(new Style().Margin(0, 0, 0, 6)),
                Kit.Bar(all.Count == 0 ? 0 : done / (float)all.Count, Theme.Good, null, 10).St(new Style().Margin(0, 0, 0, 10)),
                Kit.ScrollY("rec.ach", grid)).St(new Style().Grow(1).Shrink(1).Basis(0).Pad(16, 12, 6, 8));
        }

        // ------------------------------------------------------------------ this run

        /// <summary>A score in full: points are never abbreviated ("1,020", not "1K").</summary>
        static string Points(double v) { return Math.Round(v).ToString("#,0", System.Globalization.CultureInfo.InvariantCulture); }

        /// <summary>The score, line by line. compact leaves out the lines that scored nothing and says how many there were.</summary>
        VNode ScoreSheet(bool onPaper, bool compact = false)
        {
            var lines = G.ScoreBreakdown();
            double sum = 0;
            int blanks = 0;
            var col = V.Box(null);
            string cls = onPaper ? "t-type c-ink" : "t-body";
            string dim = onPaper ? "t-type-sm c-inkdim" : "t-sm c-dim";
            for (int i = 0; i < lines.Count; i++)
            {
                var l = lines[i];
                sum += l.points;
                if (compact && l.points <= 0) { blanks++; continue; }
                col.Add(V.Row("row",
                    V.Text(l.label, cls + " t-cut").St(new Style().Grow(1).Shrink(1).Basis(0)),
                    V.Text(Fmt.Num(l.count) + " × " + l.each, dim).St(new Style().Margin(8, 0, 12, 0)),
                    V.Text(Points(l.points), onPaper ? "t-type c-ink t-right" : "t-num t-right").St(new Style().W(86))).Key("s" + i).St(new Style().Margin(0, 2).Opacity(l.points > 0 ? 1f : 0.55f)));
            }
            double mult = G.ScoreMultiplier();
            if (blanks > 0) col.Add(V.Text(Fmt.Plural(blanks, "other heading") + " scored nothing. The full sheet is in Records.", dim + " t-wrap").St(new Style().Margin(0, 2, 0, 0)));
            col.Add(V.Box(null).St(new Style().H(2).Bg(onPaper ? Theme.PaperLine : Theme.LineSoft).Margin(0, 6, 0, 6)));
            if (mult != 1.0)
                col.Add(V.Row("row",
                    V.Text("Hardcore multiplier", cls).St(new Style().Grow(1).Shrink(1).Basis(0)),
                    V.Text(Points(sum) + " × " + mult.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), dim).St(new Style().Margin(8, 0, 12, 0)),
                    V.Text("+" + Points(G.Score() - sum), onPaper ? "t-type c-ink t-right" : "t-num t-right").St(new Style().W(86))).St(new Style().Margin(0, 0, 0, 4)));
            col.Add(V.Row("row",
                V.Text("TOTAL", onPaper ? "t-h3 c-ink" : "t-h3").St(new Style().Grow(1)),
                V.Text(Points(G.Score()), onPaper ? "t-h2 c-ink" : "t-h2 c-hazard")));
            return col;
        }

        VNode RecordsRun()
        {
            var S = G.S;
            var rec = G.RunSummary();
            var left = V.Box("panel",
                V.Row("row",
                    Kit.Cut("SCORE SHEET", "t-cap c-hazard"),
                    Kit.Tag(ModeName(S.mode), G.Hardcore ? Theme.Bad : Theme.Dim, G.Hardcore ? "skull" : null).St(new Style().Self(Align.Center))),
                V.Box(null).St(new Style().H(2).Bg(Theme.LineSoft).Margin(0, 6, 0, 6)),
                Kit.ScrollY("rec.score", ScoreSheet(false))).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 16, 0));

            var tiles = V.Row(null).St(new Style().Wrap());
            tiles.Add(Kit.StatTile("Survival day", S.day.survivalDay.ToString(), "calendar", Theme.Hazard));
            tiles.Add(Kit.StatTile("Extinction Events survived", S.day.extinctionsSurvived + (S.day.extinctionsFailed > 0 ? "  (" + S.day.extinctionsFailed + " lost)" : ""), "shield"));
            tiles.Add(Kit.StatTile("Staff on the books", S.humans.Count.ToString(), "people"));
            tiles.Add(Kit.StatTile("Specimens in containment", S.aliens.Count.ToString(), "aliens"));
            tiles.Add(Kit.StatTile("Mutations conducted", Fmt.Num(G.Stat("mutations")), "dna"));
            tiles.Add(Kit.StatTile("Expeditions completed", Fmt.Num(G.Stat("exp.done")), "map"));
            tiles.Add(Kit.StatTile("Battles won", Fmt.Num(G.Stat("battles.won")), "battle"));
            tiles.Add(Kit.StatTile("Incidents resolved", Fmt.Num(G.Stat("incidents.resolved")), "incident"));
            tiles.Add(Kit.StatTile("Trades completed", Fmt.Num(G.Stat("trades")), "trade"));
            tiles.Add(Kit.StatTile("Time on duty", Fmt.Time(S.playedMs / 1000.0), "clock"));

            VNode assisted = rec.assisted
                ? Kit.Note("This run is marked ASSISTED: an optional advert reward was used. It still counts; the hall of records simply says so.", "info", "ad")
                : Kit.Note(G.Hardcore ? "Hardcore runs accept no advert rewards, so this run can never be marked assisted." : "Not assisted so far: no advert rewards used this run.", "info", "check");

            var right = V.Box("panel",
                V.Row("row", Kit.Cut("THIS RUN SO FAR", "t-cap c-hazard")),
                V.Box(null).St(new Style().H(2).Bg(Theme.LineSoft).Margin(0, 6, 0, 8)),
                Kit.ScrollY("rec.run", tiles, assisted),
                V.Row(null,
                    Kit.Ghost("btn.rec.retire", "Retire This Facility…", () => { Go("runover"); }, "skull",
                        S.runOver ? "This run has already ended." : S.battle != null ? "Finish the battle first." : null)).St(new Style().J(Justify.End).Margin(0, 8, 0, 0))).St(new Style().Grow(1.25f).Shrink(1).Basis(0));
            return V.Row(null, left, right).St(new Style().Grow(1).Shrink(1).Basis(0));
        }

        // ------------------------------------------------------------------ hall of records

        static string RunDate(long utcMs)
        {
            if (utcMs <= 0) return "date unknown";
            var d = new DateTime(1970, 1, 1).AddMilliseconds(utcMs);
            return d.Day + " " + System.Globalization.CultureInfo.InvariantCulture.DateTimeFormat.GetAbbreviatedMonthName(d.Month) + " " + d.Year;
        }

        VNode RecordsHall()
        {
            var R = G.S.records;
            var best = V.Box(null,
                V.Row(null,
                    Kit.StatTile("Standard · furthest day", R.bestDay > 0 ? "Day " + R.bestDay : "none yet", "calendar", Theme.Hazard),
                    Kit.StatTile("Standard · best score", R.bestScore > 0 ? Points(R.bestScore) : "none yet", "trophy", Theme.Hazard)),
                V.Row(null,
                    Kit.StatTile("Hardcore · furthest day", R.hardcoreBestDay > 0 ? "Day " + R.hardcoreBestDay : "none yet", "skull", Theme.Bad),
                    Kit.StatTile("Hardcore · best score", R.hardcoreBestScore > 0 ? Points(R.hardcoreBestScore) : "none yet", "skull", Theme.Bad)));

            var col = V.Box(null);
            if (R.runs.Count == 0)
                col.Add(Kit.Empty("trophy", "No Finished Runs", "The hall of records is a corridor with one empty frame and a fire extinguisher. Runs are filed here when a Hardcore facility falls or a facility is retired."));
            for (int i = R.runs.Count - 1; i >= 0; i--)
            {
                var r = R.runs[i];
                bool hard = r.mode == "hardcore";
                col.Add(V.Row("panel-inset",
                    V.Box(null, V.Text("#" + (i + 1), "t-num c-dim")).St(new Style().W(52)),
                    V.Box(null,
                        V.Row("row",
                            V.Text(string.IsNullOrEmpty(r.facility) ? "Unnamed facility" : r.facility, "t-bold t-cut").St(new Style().Shrink(1)),
                            Kit.Tag(ModeName(r.mode), hard ? Theme.Bad : Theme.Dim, hard ? "skull" : null).St(new Style().Margin(10, 0, 0, 0).Self(Align.Center)),
                            r.assisted ? Kit.Tag("Assisted", Theme.Cyan, "ad").St(new Style().Margin(8, 0, 0, 0).Self(Align.Center)) : null),
                        V.Text("Day " + r.day + "  ·  " + Fmt.Plural(r.extinctions, "Extinction Event") + " survived  ·  closed " + RunDate(r.endedUtc), "t-sm c-dim t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0)),
                    V.Box(null,
                        V.Text(Points(r.score), "t-h3 c-hazard t-right"),
                        V.Text("points", "t-sm c-dim t-right")).St(new Style().Margin(12, 0, 0, 0))).Key("run" + i).St(new Style().Margin(0, 0, 0, 8).Al(Align.Center)));
            }

            return V.Row(null,
                V.Box("panel",
                    V.Row("row", Kit.Cut("FINISHED RUNS  ·  NEWEST FIRST", "t-cap c-hazard"), V.Text(R.runs.Count + " on file  ·  only the most recent are kept", "t-sm c-dim")),
                    V.Box(null).St(new Style().H(2).Bg(Theme.LineSoft).Margin(0, 6, 0, 8)),
                    Kit.ScrollY("rec.hall", col)).St(new Style().Grow(1.35f).Shrink(1).Basis(0).Margin(0, 0, 16, 0)),
                V.Box("panel",
                    V.Row("row", Kit.Cut("PERSONAL BESTS", "t-cap c-hazard")),
                    V.Box(null).St(new Style().H(2).Bg(Theme.LineSoft).Margin(0, 6, 0, 8)),
                    Kit.ScrollY("rec.best",
                        best,
                        Kit.Note("These records live in this save file, on this device. There is no online leaderboard and nothing is uploaded, so treat the numbers as bragging rights between friends rather than a certificate.", "info"),
                        Kit.Gap(8),
                        Kit.Note("ASSISTED means an optional advert reward was used during that run. Hardcore runs cannot be assisted.", "info", "ad"))).St(new Style().Grow(1).Shrink(1).Basis(0))).St(new Style().Grow(1).Shrink(1).Basis(0));
        }

        // ------------------------------------------------------------------ facility log

        static void LogLook(string kind, out string icon, out Col colour, out string word)
        {
            switch (kind)
            {
                case "good": icon = "up"; colour = Theme.Good; word = "Good news"; break;
                case "bad": icon = "warn"; colour = Theme.Bad; word = "Bad news"; break;
                case "dave": icon = "dave"; colour = Theme.Cyan; word = "DAVE"; break;
                case "story": icon = "codex"; colour = Theme.Hazard; word = "Story"; break;
                case "discovery": icon = "dna"; colour = Theme.Teal; word = "Discovery"; break;
                default: icon = "info"; colour = Theme.Dim; word = "Notice"; break;
            }
        }

        VNode RecordsLog()
        {
            var log = G.S.log;
            string[] kinds = { "all", "bad", "good", "dave", "story", "discovery", "info" };
            string[] labels = { "Everything", "Bad news", "Good news", "DAVE", "Story", "Discoveries", "Notices" };
            var filter = Kit.SideTabs("tab.log", kinds, labels, new[] { "report", "warn", "up", "dave", "codex", "dna", "info" }, logKind, v => { logKind = v; }, null, 218);

            var col = V.Box(null);
            int shown = 0, lastDay = -1;
            for (int i = log.Count - 1; i >= 0; i--)
            {
                var e = log[i];
                if (logKind != "all" && e.kind != logKind) continue;
                if (e.day != lastDay)
                {
                    lastDay = e.day;
                    col.Add(V.Row("row",
                        V.Text("SURVIVAL DAY " + e.day, "t-cap c-hazard"),
                        V.Box(null).St(new Style().H(2).Bg(Theme.LineSoft).Grow(1).Margin(10, 0, 0, 0))).Key("day" + e.day + "." + i).St(new Style().Margin(0, shown == 0 ? 0 : 10, 0, 4)));
                }
                string icon, word; Col c;
                LogLook(e.kind, out icon, out c, out word);
                col.Add(V.Row(null,
                    Kit.Icon(icon, 20, c).St(new Style().Margin(0, 3, 10, 0)),
                    V.Text(e.text, (e.kind == "dave" ? "t-term-sm" : "t-body") + " t-wrap").St(new Style().Grow(1).Shrink(1).Basis(0).Color(e.kind == "dave" ? Theme.Cyan : e.kind == "bad" ? Theme.Text : Theme.Text))).Key("log" + i + "." + e.t).St(new Style().Al(Align.Start).Margin(0, 3)));
                shown++;
            }
            VNode list = shown == 0
                ? (VNode)V.Box(null, V.Spacer(), Kit.Empty("codex", "Nothing Under This Heading",
                    logKind == "good" ? "No good news on file. DAVE says this is consistent with his forecasts." :
                    logKind == "bad" ? "No bad news on file. Somebody has clearly not been writing things down." :
                    logKind == "dave" ? "DAVE has not said anything worth minuting. He disputes this." :
                    "The page is blank except for a coffee ring. The coffee ring is being investigated."), V.Spacer()).St(new Style().Grow(1))
                : Kit.ScrollY("rec.log." + logKind, col);
            return V.Row(null,
                filter,
                V.Box("panel",
                    V.Row("row", Kit.Cut("FACILITY LOG  ·  NEWEST FIRST", "t-cap c-hazard"), V.Text(Fmt.Plural(shown, "entry", "entries") + "  ·  older pages are shredded automatically", "t-sm c-dim")),
                    V.Box(null).St(new Style().H(2).Bg(Theme.LineSoft).Margin(0, 6, 0, 8)),
                    list).St(new Style().Grow(1).Shrink(1).Basis(0))).St(new Style().Grow(1).Shrink(1).Basis(0));
        }
    }
}
