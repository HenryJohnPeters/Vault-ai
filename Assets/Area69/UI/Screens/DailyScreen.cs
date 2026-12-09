using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// The Daily Briefing: DAVE's morning report, today's three objectives, the attendance calendar and this week's
    /// event. Every number, reward and "ready" flag is read from Game.Meta; claims go through the Game and are
    /// claim-once there, so a double tap can never pay twice.
    /// </summary>
    public sealed partial class UiApp
    {
        string dailyTab = "report";             // report | objectives | calendar | weekly
        int calPick = -1;                       // step of the current lap being inspected; -1 = the next one up

        DailyReport dailyReport;                // BuildDailyReport picks a fresh DAVE line every call, so build once a day
        Game dailyReportFor;

        DailyReport TodayReport()
        {
            if (dailyReport == null || dailyReportFor != G || dailyReport.day != G.S.day.survivalDay)
            {
                dailyReport = G.BuildDailyReport();
                dailyReportFor = G;
            }
            return dailyReport;
        }

        /// <summary>
        /// The morning briefing, offered once when the game is opened on a new survival day (after the away report).
        /// It is a single dismissible page; nothing is lost by closing it and it can be re-read from the Daily screen.
        /// </summary>
        public void OfferDailyReport()
        {
            if (G == null || G.S.runOver || !G.TutorialDone || G.S.daily.reportSeen) return;
            if (G.S.day.survivalDay <= 1) return;                       // day one has orientation instead
            if (G.S.battle != null || G.S.away != null || ModalCount > 0 || CurrentScreen != "facility") return;
            P.Sfx("paper");
            OpenDialog("dailyreport", () =>
            {
                if (G == null) return null;
                var d = V.Box(null,
                    DailyPaper(TodayReport(), false),
                    V.Row(null,
                        Kit.Ghost("btn.dailyreport.more", "Objectives & Calendar", () => { dailyOnward = true; CloseModal("dailyreport"); dailyOnward = false; dailyTab = G.CalendarAvailable() ? "calendar" : "objectives"; Go("daily"); }, "daily").St(new Style().Margin(0, 0, 10, 0)),
                        Kit.Primary("btn.dailyreport.ok", "Initial & Carry On", () => CloseModal("dailyreport"), "check")).St(new Style().J(Justify.End).Margin(0, 12, 0, 0).Wrap()));
                d.St(new Style().W(Math.Min(700, CanvasWidth - 80)));
                if (!Theme.ReducedMotion) d.enter = "pop";
                return d;
            }, false, () =>
            {
                if (G == null) return;
                G.DismissDailyReport();
                // the report initialled and put down is the other natural break (not when the player reads on into the objectives)
                if (!dailyOnward) MaybeInterstitial("daily");
            });
        }

        bool dailyOnward;

        int DailyBadge(string tab)
        {
            switch (tab)
            {
                case "report": return G.S.daily.reportSeen ? 0 : 1;
                case "objectives": return G.ObjectivesReady();
                case "calendar": return G.CalendarAvailable() ? 1 : 0;
                default: return G.WeeklyReady() ? 1 : 0;
            }
        }

        VNode DailyScreen()
        {
            if (Arg != "")
            {
                if (Arg == "report" || Arg == "objectives" || Arg == "calendar" || Arg == "weekly") dailyTab = Arg;
                stack[stack.Count - 1].arg = null;
            }
            string[] ids = { "report", "objectives", "calendar", "weekly" };
            var tabs = Kit.TabsBadged("tab.daily", ids, new[] { "Report", "Objectives", "Calendar", "This Week" }, dailyTab, v => { dailyTab = v; calPick = -1; },
                new[] { "report", "check", "daily", "star" },
                new[] { DailyBadge("report"), DailyBadge("objectives"), DailyBadge("calendar"), DailyBadge("weekly") });
            VNode page;
            switch (dailyTab)
            {
                case "objectives": page = DailyObjectives(); break;
                case "calendar": page = DailyCalendar(); break;
                case "weekly": page = DailyWeekly(); break;
                default: page = DailyReportPage(); break;
            }
            var body = V.Box(null, tabs, Kit.Gap(12), page).St(new Style().Grow(1).Shrink(1).Basis(0));
            return Kit.Screen("Daily Briefing", "Survival day " + G.S.day.survivalDay + "  ·  " + (G.Hardcore ? "Hardcore" : "Standard") + " run", body,
                V.Row("row", V.Text("New orders in", "t-sm c-dim").St(new Style().Margin(0, 0, 8, 0)), Kit.Timer(Game.SecondsToNextDay(Local()))).St(new Style().Margin(0, 0, 8, 0)));
        }

        // ------------------------------------------------------------------ report

        VNode DailyPaper(DailyReport r, bool fill)
        {
            var lines = V.Box(null);
            for (int i = 0; i < r.lines.Count; i++)
                lines.Add(V.Row(null,
                    V.Text((i + 1) + ".", "t-type c-inkdim").St(new Style().W(30)),
                    V.Text(r.lines[i].Trim(), "t-type c-ink t-wrap").St(new Style().Grow(1).Shrink(1).Basis(0))).Key("l" + i).St(new Style().Al(Align.Start).Margin(0, 3)));
            bool seen = G.S.daily.reportSeen;
            var head = V.Row(null,
                V.Box(null,
                    V.Text("FORM DB-1  ·  MORNING BRIEFING  ·  " + G.S.facilityName.ToUpperInvariant(), "t-type-sm c-inkdim t-wrap"),
                    V.Text("Survival Day " + r.day, "t-h2 c-ink"),
                    V.Text("Prepared overnight by D.A.V.E., who does not sleep and wishes this were noted.", "t-type-sm c-inkdim t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 12, 0)),
                Kit.Stamp(seen ? "Read" : "Unread", seen ? "ink" : "bad", 6)).St(new Style().Al(Align.Start));
            VNode content = V.Box(null, lines, Kit.Gap(6), string.IsNullOrEmpty(r.daveLine) ? null : Kit.PaperQuote(r.daveLine));
            var paper = Kit.Paper("Morning briefing", head, Kit.PaperRule(), fill ? Kit.ScrollY("daily.report", content) : content);
            return fill ? paper.St(new Style().Grow(1.2f).Shrink(1).Basis(0).Margin(0, 0, 16, 0)) : paper;
        }

        VNode DailyJump(string tab, string icon, string title, string status, bool attention)
        {
            var b = V.Button("btn-row", () => { dailyTab = tab; },
                Kit.Icon(icon, 28, attention ? Theme.Hazard : Theme.Dim).St(new Style().Margin(4, 0, 12, 0)),
                V.Box(null,
                    V.Text(title, "t-bold t-cut"),
                    V.Text(status, "t-sm c-dim t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0)),
                attention ? Kit.Badge("!", "hazard").St(new Style().Margin(8, 0, 0, 0)) : null,
                Kit.Icon("right", 22, Theme.Dim).St(new Style().Margin(8, 0, 0, 0))).Id("btn.daily.jump." + tab);
            b.St(new Style().Margin(0, 3));
            return b;
        }

        VNode DailyReportPage()
        {
            var r = TodayReport();
            var S = G.S;
            int left = G.DaysToExtinction();
            int objDone = 0;
            for (int i = 0; i < S.daily.objectives.Count; i++) if (S.daily.objectives[i].claimed) objDone++;
            var w = G.Weekly();

            Col ec = left <= 0 ? Theme.Bad : left <= 2 ? Theme.Hazard : Theme.Text;
            var extinction = V.Row("panel-inset",
                V.Box(null,
                    V.Text(left <= 0 ? "NOW" : left.ToString(), "t-h1").St(new Style().Color(ec)),
                    V.Text(left <= 0 ? "it is here" : left == 1 ? "day left" : "days left", "t-cap")).St(new Style().W(118).Al(Align.Center)),
                V.Box(null,
                    V.Text("NEXT EXTINCTION EVENT", "t-cap c-hazard"),
                    V.Text(r.extinctionName, "t-h3 t-wrap"),
                    V.Text(left <= 0 ? "Defend the facility from the Facility screen. DAVE recommends not putting it off." : "Use the days. Build defences, heal the injured, feed the specimens.", "t-sm c-dim t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(12, 0, 0, 0))).St(new Style().Border(2, left <= 2 ? ec : Theme.LineSoft).Margin(0, 0, 0, 10));

            var jumps = V.Box(null,
                DailyJump("objectives", "check", "Today's objectives",
                    S.daily.objectives.Count == 0 ? "None issued today." : objDone + " of " + S.daily.objectives.Count + " claimed" + (G.ObjectivesReady() > 0 ? "  ·  " + G.ObjectivesReady() + " ready to claim" : ""), G.ObjectivesReady() > 0),
                DailyJump("calendar", "daily", "Attendance calendar",
                    G.CalendarAvailable() ? "Today's envelope is waiting." : "Today's envelope is collected. Next one tomorrow.", G.CalendarAvailable()),
                DailyJump("weekly", "star", w != null ? w.name : "This week",
                    w == null ? "Nothing scheduled." : S.weekly.claimed ? "Reward collected." : Fmt.Num(G.WeeklyProgress()) + " / " + Fmt.Num(w.target) + (G.WeeklyReady() ? "  ·  ready to claim" : ""), G.WeeklyReady()));

            VNode sign = S.daily.reportSeen
                ? (VNode)V.Row("row", Kit.Icon("check", 22, Theme.Good).St(new Style().Margin(0, 0, 8, 0)), V.Text("Initialled. DAVE has stopped hovering.", "t-sm c-dim t-wrap").St(new Style().Grow(1).Shrink(1).Basis(0))).St(new Style().Min(null, Theme.Touch))
                : Kit.Primary("btn.daily.seen", "Initial The Report", () => { G.DismissDailyReport(); P.Sfx("ui_stamp"); MaybeInterstitial("daily"); }, "edit").Cls("btn-wide");

            var right = V.Box("panel",
                extinction,
                Kit.ScrollY("daily.jumps", jumps),
                V.Box(null, sign).St(new Style().Margin(0, 8, 0, 0))).St(new Style().Grow(1).Shrink(1).Basis(0).Pad(16, 14, 16, 14));
            return V.Row(null, DailyPaper(r, true), right).St(new Style().Grow(1).Shrink(1).Basis(0));
        }

        // ------------------------------------------------------------------ objectives

        static string StatIcon(string stat)
        {
            if (stat == null) return "report";
            if (stat.StartsWith("produced.")) return stat.Substring(9);
            switch (stat)
            {
                case "exp.done": return "map";
                case "mutations": case "newgenes": return "dna";
                case "train.done": case "levelups.human": return "people";
                case "levelups.alien": case "captures": return "aliens";
                case "repairs": case "crafted": return "craft";
                case "built": return "build";
                case "dug": return "dig";
                case "research.done": return "research";
                case "battles.won": case "patrols.won": return "battle";
                case "crates": return "gift";
                case "bred": return "egg";
                case "incidents.resolved": return "incident";
                case "trades": return "trade";
                default: return "report";
            }
        }

        static VNode StatArt(string stat, float size, Col colour)
        {
            string icon = StatIcon(stat);
            return RoomData.Res(icon) != null ? Kit.ResIcon(icon, size) : Kit.Icon(icon, size, colour);
        }

        /// <summary>The screen where progress on a statistic is made (for "take me there" buttons), or null.</summary>
        static string StatScreen(string stat)
        {
            switch (stat)
            {
                case "exp.done": case "captures": case "battles.won": case "patrols.won": return "expeditions";
                case "mutations": case "newgenes": return "genetics";
                case "research.done": case "produced.data": return "research";
                case "train.done": case "levelups.human": return "people";
                case "levelups.alien": return "specimens";
                case "crafted": return "workshop";
                case "bred": return "breeding";
                case "incidents.resolved": return "incidents";
                case "trades": return "trade";
                default: return null;
            }
        }

        VNode DailyObjectives()
        {
            var list = G.S.daily.objectives;
            if (list.Count == 0)
                return V.Box("panel", V.Spacer(),
                    Kit.Empty("check", "No Orders Today", "The Ministry has not issued objectives. The Ministry has not issued anything since the incident. Enjoy the quiet."),
                    V.Spacer()).St(new Style().Grow(1).Shrink(1).Basis(0));
            var col = V.Box(null);
            int claimed = 0;
            for (int i = 0; i < list.Count; i++)
            {
                var o = list[i];
                var def = MetaData.Objective(o.def);
                if (def == null) continue;
                if (o.claimed) claimed++;
                double prog = G.ObjectiveProgress(o);
                bool ready = G.ObjectiveReady(o);
                Col c = o.claimed ? Theme.Dim : ready ? Theme.Good : Theme.Hazard;
                string off = o.claimed ? "Already claimed. The rewards are in the stores." : ready ? null : "Not finished yet: " + Fmt.Num(prog) + " of " + Fmt.Num(o.target) + ".";
                var claim = Kit.Btn("btn.obj.claim." + i, o.claimed ? "Claimed" : "Claim", () => { G.ClaimObjective(o); }, ready ? "good" : "secondary", o.claimed ? "check" : "gift", off);
                claim.St(new Style().W(170).Margin(14, 0, 0, 0));
                if (ready && !Theme.ReducedMotion) claim.anim = "pulse";
                col.Add(V.Row("panel-inset",
                    V.Box(null, o.claimed ? Kit.Icon("check", 30, c) : StatArt(def.stat, 30, c)).St(new Style().Size(56, 56).Radius(10).Center().Border(2, c).Margin(0, 0, 14, 0)),
                    V.Box(null,
                        V.Text(def.text, "t-bold t-wrap").St(new Style().Font(FontId.Bold, Theme.Fs(21))),
                        Kit.ProgressBar(prog, o.target, o.claimed ? Theme.Dim : (Col?)null).St(new Style().Margin(0, 6, 0, 6)),
                        V.Row("row", V.Text("REWARD", "t-cap").St(new Style().Margin(0, 0, 8, 0)), Kit.Rewards(def.reward, def.stock, 1)).St(new Style().Wrap())).St(new Style().Grow(1).Shrink(1).Basis(0)),
                    claim).Key("obj" + i).St(new Style().Al(Align.Center).Margin(0, 0, 0, 10).Pad(14, 12).Opacity(o.claimed ? 0.7f : 1f)));
            }
            bool all = claimed == list.Count;
            var foot = V.Row("row",
                Kit.Icon(all ? "check" : "star", 26, all ? Theme.Good : Theme.Hazard).St(new Style().Margin(0, 0, 10, 0)),
                V.Text(all ? "All of today's objectives are claimed, bonus included. DAVE has run out of things to tick."
                           : "Claim all " + list.Count + " for a bonus of " + Fmt.Num(G.DailyBonusVouchers()) + " Vouchers. Objectives are replaced at local midnight; unclaimed ones are simply withdrawn.", "t-sm c-dim t-wrap").St(new Style().Grow(1).Shrink(1).Basis(0)),
                all ? null : Kit.ResChip("vouchers", G.DailyBonusVouchers(), null, "+").St(new Style().Margin(10, 0, 0, 0)));
            return V.Box("panel",
                Kit.ScrollY("daily.obj", col),
                V.Box(null).St(new Style().H(2).Bg(Theme.LineSoft).Margin(0, 4, 0, 10)),
                foot).St(new Style().Grow(1).Shrink(1).Basis(0));
        }

        // ------------------------------------------------------------------ calendar

        static string CalIcon(CalendarDef d)
        {
            if (d.special.StartsWith("specimen:")) return "aliens";
            if (d.special.StartsWith("item:")) return "gift";
            string best = null; double v = -1;
            foreach (var kv in d.res) if (kv.Value > v) { v = kv.Value; best = kv.Key; }
            return best;
        }

        static string CalSpecial(CalendarDef d)
        {
            string[] rarity = { "Common", "Uncommon", "Rare", "Epic", "Legendary" };
            if (d.special.StartsWith("item:"))
            {
                int r; int.TryParse(d.special.Substring(5), out r);
                return "One piece of equipment of " + rarity[Math.Max(0, Math.Min(4, r))] + " quality, drawn from the stores. Which piece is DAVE's choice, not a purchase.";
            }
            if (d.special.StartsWith("specimen:"))
            {
                int r; int.TryParse(d.special.Substring(9), out r);
                return "One live specimen of a" + (r == 1 ? "n Uncommon" : r >= 2 ? " Rare" : " Common") + " species, delivered to containment. If containment is full you receive Alien DNA instead.";
            }
            return null;
        }

        VNode DailyCalendar()
        {
            var S = G.S;
            int n = MetaData.Calendar.Count;
            int idx = S.daily.calendarIndex;
            bool available = G.CalendarAvailable();
            int lap = idx / n, pos = idx % n;
            int pick = calPick >= 0 && calPick < n ? calPick : pos;
            int cum = lap * n + pick;

            // ---- the track: four weeks of seven
            var grid = V.Box(null);
            for (int row = 0; row < (n + 6) / 7; row++)
            {
                var line = V.Row(null).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 0, 6));
                for (int k = 0; k < 7; k++)
                {
                    int i = row * 7 + k;
                    if (i >= n) { line.Add(V.Spacer().Key("pad" + i)); continue; }
                    var def = MetaData.Calendar[i];
                    bool done = i < pos;
                    bool next = i == pos;
                    bool sel = i == pick;
                    bool big = def.special != "";
                    Col edge = sel ? Theme.Hazard : next && available ? Theme.Good : big ? Theme.Cyan.A(0.7f) : Theme.LineSoft;
                    string icon = CalIcon(def);
                    VNode art = done ? Kit.Icon("check", 28, Theme.Good) : (icon != null && RoomData.Res(icon) != null ? Kit.ResIcon(icon, 28) : Kit.Icon(icon ?? "gift", 28, big ? Theme.Cyan : Theme.Text));
                    int ii = i;
                    var cell = V.Button(null, () => { calPick = ii; },
                        V.Text((i + 1).ToString(), "t-cap").St(new Style().Color(next ? Theme.Hazard : Theme.Dim)),
                        art.St(new Style().Margin(0, 2, 0, 2)),
                        V.Text(done ? "collected" : next ? (available ? "TODAY" : "next") : big ? "special" : "", "t-sm t-cut").St(new Style().Color(done ? Theme.Faint : next ? Theme.Hazard : Theme.Cyan).Font(FontId.Bold, Theme.Fs(13)))).Id("cal.step." + i);
                    cell.St(new Style().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 6, 0).Min(64, 64).Radius(10).Center().Bg(next ? Theme.Bg3 : Theme.Bg0).Border(sel || (next && available) ? 3 : 2, edge).Opacity(done ? 0.62f : 1f));
                    cell.sfx = "ui_tab";
                    line.Add(cell);
                }
                grid.Add(line);
            }
            grid.St(new Style().Grow(1).Shrink(1).Basis(0));
            var left = V.Box("panel",
                V.Row("row",
                    Kit.Cut("ATTENDANCE CALENDAR  ·  LAP " + (lap + 1), "t-cap c-hazard"),
                    V.Text(Fmt.Plural(idx, "envelope") + " collected so far", "t-sm c-dim")).St(new Style().Margin(0, 0, 0, 8)),
                grid).St(new Style().Grow(1.5f).Shrink(1).Basis(0).Margin(0, 0, 16, 0).Pad(16, 12, 10, 8));

            // ---- the envelope being looked at
            var step = Game.CalendarStepAt(cum);
            var res = Game.CalendarResAt(cum);
            bool isNext = pick == pos;
            var detail = V.Box(null);
            detail.Add(V.Text(step.line, "t-term-sm t-wrap"));
            detail.Add(Kit.Gap(10));
            detail.Add(V.Text("IN THE ENVELOPE", "t-cap"));
            detail.Add(Kit.Rewards(res, step.stock, step.stockN).St(new Style().Margin(0, 4, 0, 0)));
            string special = CalSpecial(step);
            if (special != null) detail.Add(Kit.IconLine(step.special.StartsWith("specimen:") ? "aliens" : "gift", special, Theme.Cyan, "t-sm").St(new Style().Margin(0, 6, 0, 0)));
            detail.Add(Kit.Gap(10));
            detail.Add(Kit.Note("One envelope per calendar day. Missing a day never resets the track or skips a step: you simply collect the next one whenever you are back. After step " + n + " it starts again with every amount half as big again. Nothing on this page can be bought.", "info"));

            VNode action;
            if (pick < pos)
                action = V.Row("row", Kit.Icon("check", 22, Theme.Good).St(new Style().Margin(0, 0, 8, 0)), V.Text("Collected. It is in the stores.", "t-sm c-dim")).St(new Style().Min(null, Theme.Touch));
            else if (isNext && available)
            {
                action = Kit.Btn("btn.cal.claim", "Open Today's Envelope", ClaimCalendarNow, "good", "gift").Cls("btn-wide");
                if (!Theme.ReducedMotion) action.anim = "pulse";
            }
            else if (isNext)
                action = V.Row("row",
                    V.Text("Next envelope in", "t-sm c-dim").St(new Style().Margin(0, 0, 8, 0)), Kit.Timer(Game.SecondsToNextDay(Local())),
                    V.Text(!G.TutorialDone ? "  (after orientation)" : "", "t-sm c-dim")).St(new Style().Min(null, Theme.Touch).Wrap());
            else
                action = V.Row("row", Kit.Icon("clock", 22, Theme.Dim).St(new Style().Margin(0, 0, 8, 0)),
                    V.Text(Fmt.Plural(pick - pos + (available ? 0 : 1), "more visit") + " away. Days do not have to be consecutive.", "t-sm c-dim t-wrap").St(new Style().Grow(1).Shrink(1).Basis(0))).St(new Style().Min(null, Theme.Touch));

            var right = V.Box("panel",
                V.Row("row",
                    Kit.Dave(52, isNext && available ? "proud" : "calm").St(new Style().Margin(0, 0, 12, 0)),
                    V.Box(null,
                        V.Text("STEP " + (pick + 1) + " OF " + n + (lap > 0 ? "  ·  LAP " + (lap + 1) : ""), "t-cap c-hazard"),
                        V.Text(pick < pos ? "Already collected" : isNext ? (available ? "Today's envelope" : "Tomorrow's envelope") : "A later envelope", "t-h3 t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0))),
                V.Box(null).St(new Style().H(2).Bg(Theme.LineSoft).Margin(0, 8, 0, 8)),
                Kit.ScrollY("daily.cal." + pick, detail),
                V.Box(null, action).St(new Style().Margin(0, 8, 0, 0))).St(new Style().Grow(1).Shrink(1).Basis(0).Pad(16, 12, 16, 12));
            return V.Row(null, left, right).St(new Style().Grow(1).Shrink(1).Basis(0));
        }

        void ClaimCalendarNow()
        {
            var step = G.CalendarToday();
            int number = G.S.daily.calendarIndex % MetaData.Calendar.Count + 1;
            var got = G.ClaimCalendar();
            if (got == null) { Toast("Today's envelope has already been opened.", "info"); return; }
            calPick = -1;
            string line = step.line;
            OpenDialog("calendar", () =>
            {
                var items = V.Box(null);
                for (int i = 0; i < got.Count; i++) items.Add(Kit.EffectLine(got[i]).Key("g" + i));
                if (got.Count == 0) items.Add(Kit.Dim("The envelope was empty. DAVE is investigating himself."));
                var d = Kit.Dialog("Envelope " + number + " Opened",
                    V.Box(null,
                        Kit.DaveQuip(line, "proud"),
                        Kit.Gap(12),
                        V.Text("ADDED TO THE STORES", "t-cap"),
                        V.Scroll(null, items).Key("cal.got").St(new Style().Max(null, 250)),
                        Kit.Para("Come back any later day for the next one. There is no streak to lose.", "t-sm c-dim").St(new Style().Margin(0, 8, 0, 0))),
                    Kit.Primary("btn.cal.ok", "Much Obliged", () => CloseModal("calendar"), "check"));
                d.St(new Style().W(Math.Min(600, CanvasWidth - 80)));
                return d;
            });
        }

        // ------------------------------------------------------------------ weekly

        VNode DailyWeekly()
        {
            var w = G.Weekly();
            if (w == null)
                return V.Box("panel", V.Spacer(),
                    Kit.Empty("star", "Nothing On This Week", "The events committee is one man and he is in the vents. Normal service resumes on Monday."),
                    V.Spacer()).St(new Style().Grow(1).Shrink(1).Basis(0));
            var S = G.S;
            double prog = G.WeeklyProgress();
            bool ready = G.WeeklyReady();
            string off = S.weekly.claimed ? "Already claimed this week." : ready ? null : "Not there yet: " + Fmt.Num(prog) + " of " + Fmt.Num(w.target) + ".";

            var claim = Kit.Btn("btn.weekly.claim", S.weekly.claimed ? "Reward Collected" : "Claim The Weekly Reward", () => { if (G.ClaimWeekly()) Toast("Weekly reward collected. " + w.name + " is now officially somebody else's problem.", "good"); },
                ready ? "good" : "secondary", S.weekly.claimed ? "check" : "gift", off).Cls("btn-wide");
            if (ready && !Theme.ReducedMotion) claim.anim = "pulse";

            string where = StatScreen(w.stat);
            var left = V.Box("panel",
                V.Row(null,
                    V.Box(null, StatArt(w.stat, 40, Theme.Hazard)).St(new Style().Size(72, 72).Radius(14).Center().Bg(Theme.Bg0).Border(3, Theme.Hazard).Margin(0, 0, 14, 0)),
                    V.Box(null,
                        V.Text("THIS WEEK'S EVENT", "t-cap c-hazard"),
                        V.Text(w.name, "t-h2 t-wrap"),
                        V.Row("row", V.Text("Ends in", "t-sm c-dim").St(new Style().Margin(0, 0, 8, 0)), Kit.Timer(Game.SecondsToNextWeek(Local())), V.Text("  (Monday, local time)", "t-sm c-dim"))).St(new Style().Grow(1).Shrink(1).Basis(0))).St(new Style().Al(Align.Center)),
                Kit.Gap(10),
                Kit.ScrollY("daily.weekly",
                    V.Text("IN EFFECT ALL WEEK", "t-cap"),
                    V.Text(w.desc, "t-body t-wrap").St(new Style().Margin(0, 2, 0, 10)),
                    Kit.Note("The effects apply all week whether or not you chase the challenge. An unfinished challenge is simply withdrawn on Monday: no penalty, no streak to lose.", "info")),
                Kit.Gap(10),
                Kit.DaveQuip(G.DaveLinePeek("weekly_start", new Dictionary<string, string> { { "name", w.name } }, (uint)S.weekly.weekKey), "smug", 48)).St(new Style().Grow(1.2f).Shrink(1).Basis(0).Margin(0, 0, 16, 0));

            var right = V.Box("panel",
                V.Text("THE CHALLENGE", "t-cap c-hazard"),
                V.Text(WeeklyAsk(w), "t-h3 t-wrap").St(new Style().Margin(0, 2, 0, 8)),
                Kit.ProgressBar(prog, w.target, S.weekly.claimed ? Theme.Dim : (Col?)null, 26),
                V.Text(S.weekly.claimed ? "Done and collected. The rest of the week is yours." : ready ? "Done. The reward is waiting below." : Fmt.Num(w.target - prog) + " to go before Monday.", "t-sm c-dim t-wrap").St(new Style().Margin(0, 6, 0, 0)),
                Kit.Gap(14),
                V.Text("REWARD FOR FINISHING", "t-cap"),
                Kit.Rewards(w.reward, w.stock, 2).St(new Style().Margin(0, 4, 0, 0)),
                V.Spacer(),
                where == null || where == CurrentScreen ? null : Kit.Secondary("btn.weekly.go", "Go To " + ScreenTitle(where), () => { Go(where); }, "right").Cls("btn-wide").St(new Style().Margin(0, 0, 0, 8)),
                claim).St(new Style().Grow(1).Shrink(1).Basis(0));
            return V.Row(null, left, right).St(new Style().Grow(1).Shrink(1).Basis(0));
        }

        static string WeeklyAsk(WeeklyDef w)
        {
            string n = Fmt.Num(w.target);
            switch (w.stat)
            {
                case "captures": return "Capture " + n + " specimens this week";
                case "battles.won": return "Win " + n + " battles this week";
                case "exp.done": return "Complete " + n + " expeditions this week";
                case "mutations": return "Conduct " + n + " mutations this week";
                case "newgenes": return "Discover " + n + " new gene variants this week";
                case "patrols.won": return "Defeat " + n + " hostile patrols this week";
                case "produced.data": return "Produce " + n + " Research Data this week";
                case "research.done": return "Complete " + n + " research projects this week";
                default: return "Reach " + n + " this week";
            }
        }
    }
}
