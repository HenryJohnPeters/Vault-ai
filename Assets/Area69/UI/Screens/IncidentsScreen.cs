using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// The Director's in-tray. A list of incidents awaiting a decision (and notices awaiting a glance), the incident
    /// report form itself (story, those involved, each option with its cost, who would attempt it and the honest
    /// odds), the outcome page with its stamp and itemised consequences, and the filing cabinet of what was decided.
    /// Every label, blocker, checker and chance comes from Game.Events; nothing is rolled or priced here.
    /// </summary>
    public sealed partial class UiApp
    {
        string incTab = "tray";         // tray | cabinet
        int incOpen = -1;               // incident being read; -1 = the list

        bool IncidentsBack()
        {
            if (incOpen < 0) return false;
            incOpen = -1;
            return true;
        }

        /// <summary>Opens the in-tray at one incident (alerts and notifications use this).</summary>
        public void OpenIncident(int id)
        {
            if (G == null) return;
            if (G.IncidentById(id) != null) incOpen = id;
            Go("incidents");
        }

        /// <summary>
        /// A new incident has been filed by the simulation. Never interrupts: the HUD bell and the More menu already
        /// count it; this adds one toast so the player knows what the bell is about.
        /// </summary>
        void IncidentArrived(string idText, string tone)
        {
            if (G == null || CurrentScreen == "battle") return;
            int id;
            if (!int.TryParse(idText, out id)) return;
            var inc = G.IncidentById(id);
            var def = Game.DefOf(inc);
            if (inc == null || def == null) return;
            if (CurrentScreen == "incidents" && incOpen < 0) return;     // it has just landed in the list in front of them
            Toast(inc.resolved ? "Notice for the in-tray: " + def.title + "." : "Incident reported: " + def.title + ". It will keep until you are ready.",
                tone == "bad" ? "warn" : tone == "good" ? "good" : "info");
        }

        // ------------------------------------------------------------------ look-ups

        static void IncidentLook(string tone, out string icon, out Col colour, out string word)
        {
            switch (tone)
            {
                case "bad": icon = "warn"; colour = Theme.Bad; word = "Urgent"; break;
                case "good": icon = "star"; colour = Theme.Good; word = "Good news"; break;
                case "weird": icon = "VOID"; colour = Theme.Cyan; word = "Unexplained"; break;
                default: icon = "report"; colour = Theme.Hazard; word = "Routine"; break;
            }
        }

        static HashSet<string> incidentTitles;

        /// <summary>The paper trail: log lines the incident engine wrote when something was decided, newest first.</summary>
        List<LogEntry> FiledIncidents()
        {
            if (incidentTitles == null)
            {
                var set = new HashSet<string>();
                var all = ContentRegistry.Events;
                for (int i = 0; i < all.Count; i++) if (!string.IsNullOrEmpty(all[i].title)) set.Add(all[i].title);
                incidentTitles = set;
            }
            var list = new List<LogEntry>();
            var log = G.S.log;
            for (int i = log.Count - 1; i >= 0 && list.Count < 40; i--)
            {
                string t = log[i].text ?? "";
                int cut = t.IndexOf(": ", StringComparison.Ordinal);
                if (cut <= 0 || t.StartsWith("INCIDENT: ", StringComparison.Ordinal)) continue;
                if (incidentTitles.Contains(t.Substring(0, cut))) list.Add(log[i]);
            }
            return list;
        }

        static readonly string[] daveOnPass =
        {
            "A success. I have logged it under 'statistical anomalies'.",
            "It worked. I am as surprised as you are, and I have better sensors.",
            "Competence detected. Recalibrating expectations upward by one notch.",
            "Well handled. I shall not mention it again: praise makes the staff unbearable.",
            "Passed. The paperwork is almost pleasant to file.",
            "That went well. I have checked twice for the catch.",
        };
        static readonly string[] daveOnFail =
        {
            "That did not go to plan. In fairness, calling it a plan was generous.",
            "A setback. I have added it to the pile. The pile now has its own postcode.",
            "Failed, but with conviction. The Ministry always valued conviction.",
            "Unfortunate. I did show you the odds beforehand. You did look at the odds.",
            "It could have gone worse. I am told that helps to hear.",
            "I have filed this under 'learning experiences'. It is a large folder.",
        };
        static readonly string[] daveOnPlain =
        {
            "Decision recorded. Whether it was the right one is above my pay grade. I am not paid.",
            "Noted, stamped and filed. Bureaucracy endures.",
            "A firm decision. The firmness is the part I admire.",
            "Signed off. I have blamed nobody, in triplicate.",
            "So ordered. History will judge, but history is very behind on its reading.",
            "Actioned. The form is now somebody else's problem, and there is nobody else.",
        };
        static readonly string[] daveOnShrug =
        {
            "No action taken. A bold strategy, widely practised.",
            "It appears to have sorted itself out. Do not let the staff learn this is possible.",
            "Left unsigned. Technically, it never happened.",
            "The matter has lapsed. The matter is fine. Everyone is fine.",
        };
        static readonly string[] daveOnNotice =
        {
            "For your information only. No signature required, which is suspicious in itself.",
            "This one resolved itself. I had nothing to do with it and am taking the credit.",
            "Merely a notice. I have read it so that you need only pretend to.",
            "Filed for the record. The record is getting rather long.",
        };

        static string Pick(string[] lines, uint seed) { return lines[(int)(seed % (uint)lines.Length)]; }

        // ------------------------------------------------------------------ the screen

        VNode IncidentsScreen()
        {
            if (Arg != "")
            {
                if (G.IncidentById(ArgInt) != null) incOpen = ArgInt;
                stack[stack.Count - 1].arg = null;
            }
            var open = incOpen >= 0 ? G.IncidentById(incOpen) : null;
            if (open == null) incOpen = -1;
            int pending = G.PendingIncidentCount();
            if (open != null)
            {
                string no = "No. " + open.id.ToString("0000");
                return Kit.Screen("Incident Report", open.resolved ? no + "  ·  decided" : no + "  ·  awaiting your signature",
                    open.resolved ? IncidentOutcome(open) : IncidentForm(open));
            }

            var filed = FiledIncidents();
            var tabs = Kit.TabsBadged("tab.inc", new[] { "tray", "cabinet" }, new[] { "In-Tray", "Filing Cabinet" }, incTab, v => { incTab = v; },
                new[] { "incident", "report" }, new[] { pending, 0 });
            VNode page = incTab == "cabinet" ? IncidentCabinet(filed) : IncidentTray();
            var body = V.Box(null,
                V.Row("row", tabs.St(new Style().W(520)), V.Spacer(),
                    V.Text(pending == 0 ? "Nothing needs signing." : Fmt.Plural(pending, "decision") + " outstanding. They lapse without penalty if left.", "t-sm c-dim t-wrap t-right").St(new Style().Shrink(1).Margin(12, 0, 0, 0))),
                Kit.Gap(12),
                page).St(new Style().Grow(1).Shrink(1).Basis(0));
            return Kit.Screen("Incidents", pending == 0 ? "The in-tray is under control" : Fmt.Plural(pending, "report") + " awaiting your signature", body);
        }

        VNode IncidentTray()
        {
            var list = G.S.incidents;
            var rows = new List<VNode>();
            for (int i = list.Count - 1; i >= 0; i--) if (!list[i].resolved) rows.Add(IncidentRow(list[i]));
            int unsigned = rows.Count;
            for (int i = list.Count - 1; i >= 0; i--) if (list[i].resolved) rows.Add(IncidentRow(list[i]));
            if (rows.Count == 0)
                return V.Box("panel", V.Spacer(),
                    Kit.Empty("incident", "The In-Tray Is Empty", "Nothing has caught fire, escaped or unionised. DAVE finds this deeply suspicious and is checking the sensors."),
                    V.Spacer()).St(new Style().Grow(1).Shrink(1).Basis(0));
            var col = V.Box(null);
            if (unsigned > 0) col.Add(Kit.Section("Awaiting a decision"));
            for (int i = 0; i < rows.Count; i++)
            {
                if (i == unsigned) col.Add(Kit.Section(unsigned > 0 ? "Read and file" : "Notices and decided reports to file"));
                col.Add(rows[i]);
            }
            return V.Box("panel", Kit.ScrollY("inc.tray", col)).St(new Style().Grow(1).Shrink(1).Basis(0).Pad(16, 2, 16, 10));
        }

        VNode IncidentRow(Incident inc)
        {
            var def = Game.DefOf(inc);
            string icon, word; Col c;
            IncidentLook(def != null ? def.tone : "story", out icon, out c, out word);
            string title = def != null ? def.title : "Unfiled Occurrence";
            string story = def != null ? G.EventText(def.text, inc.cast) : inc.text;
            bool notice = def != null && def.choices.Count == 0;
            int id = inc.id;

            var lead = V.Box(null, Kit.Icon(icon, 30, c)).St(new Style().Size(54, 54).Radius(10).Center().Bg(Theme.Bg0).Border(2, c));
            var text = V.Box(null,
                V.Row("row",
                    V.Text(title, "t-bold t-cut").St(new Style().Shrink(1)),
                    Theme.ColourAids ? V.Text(word.ToUpperInvariant(), "t-cap").St(new Style().Color(c).Margin(10, 0, 0, 0)) : null),
                V.Text(story, "t-sm c-dim t-cut")).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(12, 0, 12, 0));
            var cast = V.Row("row");
            int shown = 0;
            foreach (var kv in inc.cast)
            {
                if (shown >= 3) break;
                bool room = kv.Value != null && kv.Value.StartsWith("room:");
                cast.Add(V.Box(null, Kit.CastPicture(G, kv.Value, room ? 64 : 44, 44)).Key(kv.Key).St(new Style().Size(room ? 64 : 46, 46).Radius(8).Clip().Bg(Theme.Bg0).Border(2, Theme.LineSoft).Margin(0, 0, 6, 0).J(Justify.End).Al(Align.Center)));
                shown++;
            }
            VNode status;
            if (!inc.resolved)
                status = V.Box(null,
                    Kit.Tag("Sign here", Theme.Hazard, "edit").St(new Style().Self(Align.End)),
                    V.Row("row", V.Text("lapses in", "t-sm c-dim").St(new Style().Margin(0, 0, 6, 0)), Kit.Timer(G.IncidentSecondsLeft(inc), "t-sm")).St(new Style().Margin(0, 4, 0, 0)));
            else
                status = Kit.Tag(notice ? "Notice" : inc.choice >= 0 ? "Decided" : "Lapsed", notice ? Theme.Cyan : inc.choice >= 0 ? Theme.Good : Theme.Dim, notice ? "info" : inc.choice >= 0 ? "check" : "clock").St(new Style().Self(Align.Center));
            var row = V.Button("btn-row", () => { incOpen = id; },
                lead, text, cast, status.St(new Style().Margin(8, 0, 0, 0)),
                Kit.Icon("right", 22, Theme.Dim).St(new Style().Margin(10, 0, 0, 0))).Id("inc.row." + id);
            row.St(new Style().Margin(0, 3).Min(null, 76));
            return row;
        }

        VNode IncidentCabinet(List<LogEntry> filed)
        {
            if (filed.Count == 0)
                return V.Box("panel", V.Spacer(),
                    Kit.Empty("report", "Nothing Filed Yet", "The cabinet contains one sandwich, origin unknown, and a note reading 'do not file the sandwich'."),
                    V.Spacer()).St(new Style().Grow(1).Shrink(1).Basis(0));
            var col = V.Box(null);
            for (int i = 0; i < filed.Count; i++)
            {
                var e = filed[i];
                int cut = e.text.IndexOf(": ", StringComparison.Ordinal);
                string title = e.text.Substring(0, cut), rest = e.text.Substring(cut + 2);
                Col c = e.kind == "good" ? Theme.GoodDark : e.kind == "bad" ? Theme.Bad : Theme.InkDim;
                string mark = e.kind == "good" ? "star" : e.kind == "bad" ? "warn" : "report";
                col.Add(V.Row(null,
                    V.Box(null,
                        V.Text("DAY " + e.day, "t-type-sm c-inkdim"),
                        Kit.Icon(mark, 22, c).St(new Style().Margin(0, 4, 0, 0))).St(new Style().W(74)),
                    V.Box(null,
                        V.Text(title, "t-type c-ink t-wrap").St(new Style().Font(FontId.Typewriter, Theme.Fs(19))),
                        V.Text(rest, "t-type-sm c-inkdim t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0))).Key("f" + i + "." + e.t).St(new Style().Al(Align.Start).Pad(0, 6)));
                if (i < filed.Count - 1) col.Add(Kit.PaperRule().Key("r" + i));
            }
            var paper = Kit.Paper("Filing cabinet · drawer C · most recent on top",
                V.Text("Decisions are kept here until the log runs out of room. Nothing in this drawer can be un-decided.", "t-type-sm c-inkdim t-wrap").St(new Style().Margin(0, 0, 0, 6)),
                Kit.PaperRule(),
                Kit.ScrollY("inc.cabinet", col));
            return paper.St(new Style().Grow(1).Shrink(1).Basis(0));
        }

        // ------------------------------------------------------------------ the form

        VNode IncidentPaperHead(Incident inc, EventDef def, VNode stamp)
        {
            string title = def != null ? def.title : "Unfiled Occurrence";
            string when = inc.offline ? "Occurred while the Director was out" : "Reported " + Fmt.Time(Math.Max(0, (G.Now - inc.t) / 1000.0)) + " ago";
            return V.Row(null,
                V.Box(null,
                    V.Text("FORM IR-7  ·  INCIDENT REPORT No. " + inc.id.ToString("0000") + "  ·  " + G.S.facilityName.ToUpperInvariant(), "t-type-sm c-inkdim t-wrap"),
                    V.Text(title, "t-h2 c-ink t-wrap"),
                    V.Text(when, "t-type-sm c-inkdim t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 12, 0)),
                stamp).St(new Style().Al(Align.Start));
        }

        VNode IncidentCast(Incident inc, EventDef def)
        {
            var row = V.Row(null).St(new Style().Wrap());
            var done = new HashSet<string>();
            if (def != null)
                for (int i = 0; i < def.cast.Count; i++)
                {
                    string v;
                    if (!inc.cast.TryGetValue(def.cast[i].role, out v) || !done.Add(def.cast[i].role)) continue;
                    row.Add(Kit.CastCard(G, v).Key(def.cast[i].role));
                }
            foreach (var kv in inc.cast) if (done.Add(kv.Key)) row.Add(Kit.CastCard(G, kv.Value).Key(kv.Key));
            return row.kids == null ? null : row;
        }

        VNode IncidentForm(Incident inc)
        {
            var def = Game.DefOf(inc);
            string icon, word; Col c;
            IncidentLook(def != null ? def.tone : "story", out icon, out c, out word);
            string tone = def != null ? def.tone : "story";

            // ---- left: the paper
            var sheet = V.Box(null);
            var cast = IncidentCast(inc, def);
            if (cast != null) { sheet.Add(Kit.PaperHead("1. Those involved")); sheet.Add(cast); }
            sheet.Add(Kit.PaperHead((cast != null ? "2" : "1") + ". What happened"));
            sheet.Add(V.Text(def != null ? G.EventText(def.text, inc.cast) : inc.text, "t-type c-ink t-wrap").St(new Style().Font(FontId.Typewriter, Theme.Fs(19))));
            if (inc.effects.Count > 0)
            {
                sheet.Add(Kit.PaperHead((cast != null ? "3" : "2") + ". Already happened (no signature was required)"));
                for (int i = 0; i < inc.effects.Count; i++) sheet.Add(Kit.EffectLine(inc.effects[i], true).Key("auto" + i));
            }
            var paper = Kit.Paper("Incident report",
                IncidentPaperHead(inc, def, Kit.Stamp(word, tone == "bad" ? "bad" : tone == "good" ? "good" : "ink", 5)),
                Kit.PaperRule(),
                Kit.ScrollY("inc.form." + inc.id, sheet),
                Kit.PaperSignature("", "Tick one option opposite. Leaving this form unsigned is permitted and, frankly, traditional.", false)).St(new Style().Grow(1.05f).Shrink(1).Basis(0).Margin(0, 0, 16, 0));

            // ---- right: the decision
            var options = V.Box(null);
            int n = def != null ? def.choices.Count : 0;
            for (int i = 0; i < n; i++) options.Add(IncidentChoice(inc, def, i));
            bool canIgnore = G.CanIgnore(inc);
            VNode foot;
            if (canIgnore)
                foot = Kit.Ghost("btn.inc.ignore", "Pretend Not To Have Seen It", () => { G.ResolveIncident(inc, -1); }, "close").Cls("btn-wide");
            else
                foot = V.Row("row",
                    Kit.Icon("clock", 20, Theme.Dim).St(new Style().Margin(0, 0, 8, 0)),
                    V.Text("Not ready to decide? Leave it. It lapses by itself in " + Fmt.Time(G.IncidentSecondsLeft(inc)) + ", with no penalty.", "t-sm c-dim t-wrap").St(new Style().Grow(1).Shrink(1).Basis(0)));
            Live();
            var right = V.Box("panel",
                V.Row("row",
                    Kit.Cut("DIRECTOR'S DECISION", "t-cap c-hazard"),
                    V.Text("Tick one. Odds shown are the real odds.", "t-sm c-dim")),
                V.Box(null).St(new Style().H(2).Bg(Theme.LineSoft).Margin(0, 6, 0, 6)),
                Kit.ScrollY("inc.choices." + inc.id, options),
                V.Box(null, foot).St(new Style().Margin(0, 8, 0, 0))).St(new Style().Grow(1).Shrink(1).Basis(0).Pad(16, 12, 16, 12));

            return V.Row(null, paper, right).St(new Style().Grow(1).Shrink(1).Basis(0));
        }

        VNode IncidentChoice(Incident inc, EventDef def, int idx)
        {
            var c = def.choices[idx];
            string why = G.ChoiceBlocker(inc, idx);
            var who = G.ChoiceChecker(inc, idx);
            float odds = G.ChoiceOdds(inc, idx);

            var text = V.Box(null, V.Text(G.ChoiceLabel(inc, idx), "t-bold t-wrap").St(new Style().Font(FontId.Bold, Theme.Fs(20))));
            if (c.cost.Count > 0)
                text.Add(V.Row("row", V.Text("COSTS", "t-cap").St(new Style().Margin(0, 0, 8, 0)), Kit.CostRow(G, c.cost)).St(new Style().Margin(0, 6, 0, 0).Wrap()));
            if (c.checkRole != "" && who != null)
            {
                int attr = (int)Math.Floor(G.EffectiveAttr(who, c.checkAttr));
                text.Add(V.Row("row",
                    V.Box(null, Kit.Portrait(G, Game.Ref(who), 38, 38)).St(new Style().Size(40, 40).Radius(20).Clip().Bg(Theme.Bg0).Border(2, Theme.Line).Margin(0, 0, 10, 0).J(Justify.End).Al(Align.Center)),
                    V.Box(null,
                        V.Text(Game.First(who.name) + " attempts it: " + HumanData.AttrNames[(int)c.checkAttr] + " " + attr + " + d10 against " + c.dc, "t-sm t-wrap"),
                        Kit.OddsMeter(odds).St(new Style().Margin(0, 3, 0, 0))).St(new Style().Grow(1).Shrink(1).Basis(0))).St(new Style().Margin(0, 8, 0, 0)));
            }
            else if (c.checkRole == "" && c.cost.Count == 0)
                text.Add(V.Text("No roll, no cost. What it says is what happens.", "t-sm c-dim t-wrap").St(new Style().Margin(0, 4, 0, 0)));
            else if (c.checkRole == "")
                text.Add(V.Text("No roll. Pay and it is done.", "t-sm c-dim t-wrap").St(new Style().Margin(0, 4, 0, 0)));
            if (why != null) text.Add(Kit.Blocker(why));
            text.St(new Style().Grow(1).Shrink(1).Basis(0));

            var letter = V.Box(null, V.Text(((char)('A' + idx)).ToString(), "t-h3")).St(new Style().Size(44, 44).Radius(8).Center().Border(3, Theme.Hazard).Color(Theme.Hazard).Margin(0, 0, 14, 0));
            var b = V.Button("btn-row", null, letter, text, Kit.Icon(why != null ? "lock" : "right", 22, why != null ? Theme.Hazard : Theme.Dim).St(new Style().Margin(10, 0, 0, 0))).Id("btn.inc.choice." + idx);
            b.St(new Style().Margin(0, 4).Pad(14, 12).Min(null, 84).Al(Align.Start));
            Kit.Wire(b, () => { G.ResolveIncident(inc, idx); }, why);
            return b;
        }

        // ------------------------------------------------------------------ the outcome

        VNode IncidentOutcome(Incident inc)
        {
            var def = Game.DefOf(inc);
            bool notice = def == null || def.choices.Count == 0;
            bool chose = !notice && inc.choice >= 0 && inc.choice < def.choices.Count;
            bool check = chose && def.choices[inc.choice].checkRole != "";
            string stampWord = notice ? "Noted" : !chose ? "No action" : check ? (inc.passed ? "Passed" : "Failed") : "Actioned";
            string stampTone = check ? (inc.passed ? "good" : "bad") : "ink";
            string remark = notice ? Pick(daveOnNotice, inc.seed) : !chose ? Pick(daveOnShrug, inc.seed) : check ? Pick(inc.passed ? daveOnPass : daveOnFail, inc.seed) : Pick(daveOnPlain, inc.seed);

            // the roll is the first effect line when there was a check
            int first = 0;
            string roll = null;
            if (check && inc.effects.Count > 0 && inc.effects[0].Contains(" vs ")) { roll = inc.effects[0]; first = 1; }

            var sheet = V.Box(null);
            if (chose) sheet.Add(Kit.PaperField("Decision taken", ((char)('A' + inc.choice)) + ".  " + G.ChoiceLabel(inc, inc.choice)));
            if (roll != null) sheet.Add(Kit.PaperField("The attempt", roll));
            sheet.Add(Kit.PaperHead(notice ? "For information" : "What came of it"));
            string body = string.IsNullOrEmpty(inc.outcome) ? (def != null ? G.EventText(def.text, inc.cast) : inc.text) : inc.outcome;
            sheet.Add(V.Text(body, "t-type c-ink t-wrap").St(new Style().Font(FontId.Typewriter, Theme.Fs(19))));
            var cast = IncidentCast(inc, def);
            if (cast != null) { sheet.Add(Kit.PaperHead("Those involved")); sheet.Add(cast); }

            var paper = Kit.Paper("Incident report · outcome",
                IncidentPaperHead(inc, def, Kit.BigStamp(stampWord, stampTone, -9, 40)),
                Kit.PaperRule(),
                Kit.ScrollY("inc.out." + inc.id, sheet),
                Kit.PaperSignature(notice ? "D.A.V.E. (p.p. nobody)" : chose ? "The Director" : "D.A.V.E. (in your absence)", "Decisions are final. Complaints may be addressed to the shredder.")).St(new Style().Grow(1.05f).Shrink(1).Basis(0).Margin(0, 0, 16, 0));

            var effects = V.Box(null);
            for (int i = first; i < inc.effects.Count; i++) effects.Add(Kit.EffectLine(inc.effects[i]).Key("fx" + i));
            if (effects.kids == null)
                effects.Add(V.Text("No measurable consequences. DAVE has logged this as a triumph of management.", "t-type c-dim t-wrap").St(new Style().Margin(0, 8)));

            Incident next = null;
            var list = G.S.incidents;
            for (int i = list.Count - 1; i >= 0; i--) if (!list[i].resolved && list[i] != inc) next = list[i];
            var buttons = V.Row(null).St(new Style().J(Justify.End).Wrap().Margin(0, 8, 0, 0));
            if (next != null)
            {
                int nid = next.id;
                buttons.Add(Kit.Secondary("btn.inc.next", "File & Open Next", () => { G.DismissIncident(inc); incOpen = nid; }, "right").St(new Style().Margin(0, 4, 10, 0)));
            }
            buttons.Add(Kit.Primary("btn.inc.file", "File It Away", () => { G.DismissIncident(inc); incOpen = -1; }, "check").St(new Style().Margin(0, 4, 0, 0)));

            var right = V.Box("panel",
                V.Row("row", Kit.Cut("CONSEQUENCES", "t-cap c-hazard"), V.Text("itemised, as required by nobody", "t-sm c-dim")),
                V.Box(null).St(new Style().H(2).Bg(Theme.LineSoft).Margin(0, 6, 0, 6)),
                Kit.ScrollY("inc.fx." + inc.id, effects),
                Kit.DaveQuip(remark, check ? (inc.passed ? "proud" : "sad") : "smug", 48).St(new Style().Margin(0, 8, 0, 0)),
                buttons).St(new Style().Grow(1).Shrink(1).Basis(0).Pad(16, 12, 16, 12));
            return V.Row(null, paper, right).St(new Style().Grow(1).Shrink(1).Basis(0));
        }
    }
}
