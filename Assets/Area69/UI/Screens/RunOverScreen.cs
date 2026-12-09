using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// The end of a run. When a Hardcore facility falls this page replaces everything: the final report, the score,
    /// DAVE's eulogy, and the only two ways out (a new run, or the title screen). Opened on a living facility (from
    /// Records) it is the retirement form instead: the same report, with the option to keep working.
    /// The summary is Game.RunSummary and the fresh start is Game.Restart, which carries settings, purchases and
    /// the hall of records over and nothing else.
    /// </summary>
    public sealed partial class UiApp
    {
        string runOverReason = "";
        string nextRunMode = "";            // "" = same as the run that ended
        bool nextRunSkipIntro = true;

        static readonly string[] retireLines =
        {
            "Voluntary decommissioning. I have checked the form twice for the word 'duress'.",
            "You are closing a working facility on purpose. I have filed this under 'bold'.",
            "The staff have been told it is a fire drill. A very long fire drill.",
            "Retirement. I shall keep the score somewhere safe and bring it up at parties.",
        };

        /// <summary>
        /// Called first thing by ShowRunOver. Takes the dead run to the full-screen report (never a dismissible
        /// dialog); while a battle is still on screen it waits for the battle to be left.
        /// </summary>
        bool RunOverFlow(string reason)
        {
            if (G == null) return true;
            if (!string.IsNullOrEmpty(reason)) runOverReason = reason;
            if (!G.S.runOver) return true;
            if (CurrentScreen == "runover") return true;
            if (CurrentScreen == "battle") return true;         // the battle's own result page comes first; Frame calls again from the facility
            P.Sfx("defeat");
            nextRunMode = "";
            Reset("runover");
            return true;
        }

        /// <summary>Back on the final report: a dead run has no "back"; a retirement form simply closes.</summary>
        bool RunOverBack()
        {
            if (G == null || !G.S.runOver) return false;
            Toast("This run is over. Start a new one, or go back to the title screen.", "info");
            return true;
        }

        void StartNextRun(string mode)
        {
            if (G == null) return;
            var old = G;
            string slot = Slot;
            string name = old.S.facilityName;
            long wall = Wall();
            uint seed = SeedOverride != 0 ? Rng.Mix(SeedOverride, (uint)old.S.records.runs.Count + 1u) : Rng.Mix((uint)(wall & 0xFFFFFFFF), (uint)(wall >> 32) ^ old.S.seed);
            var g = Game.Restart(old, seed, wall, Local(), mode);
            g.RenameFacility(name);
            if (nextRunSkipIntro) g.SkipTutorial();
            CloseAllModals();
            SaveSystem.DeleteSlot(P.Store, slot);
            runOverReason = ""; nextRunMode = "";
            incOpen = -1; dailyReport = null; daveTalk = null;
            EnterGame(g, slot, true);
            Track("new_run", "mode", g.S.mode);
            Toast("A new facility. Same sign on the door. The records came with you.", "good");
        }

        void AskNextRun()
        {
            if (G == null) return;
            if (nextRunMode == "") nextRunMode = G.S.mode;
            bool retiring = !G.S.runOver;
            OpenDialog("newrun", () =>
            {
                if (G == null) return null;
                bool hard = nextRunMode == "hardcore";
                var modes = Kit.Tabs("tab.newrun", new[] { "standard", "hardcore" }, new[] { "Standard", "Hardcore" }, nextRunMode, v => { nextRunMode = v; }, new[] { "shield", "skull" });
                var d = Kit.Dialog(retiring ? "Retire And Start Again" : "A New Run",
                    V.Box(null,
                        Kit.Para(retiring
                            ? (G.RetirementIsRecorded()
                                ? "This facility will be closed and filed in the hall of records exactly as it stands. That cannot be undone."
                                : "This facility will be closed. It has not finished its first day, so it is too young for the hall of records and will simply be shredded. That cannot be undone.")
                            : "A new facility in the same file. The fallen one stays in the hall of records.", "t-body"),
                        Kit.Gap(10),
                        Kit.IconLine("check", "Carried over: settings, everything bought in the shop, the hall of records.", Theme.Good, "t-sm"),
                        Kit.IconLine("cross", "Not carried over: staff, specimens, rooms, research, resources, DAVE's modules.", Theme.Dim, "t-sm"),
                        Kit.Gap(10),
                        modes,
                        Kit.Para(hard
                            ? "Hardcore: one facility, one chance. If an Extinction Event overruns it the run ends. No advert rewards are accepted, and Hardcore records are kept on their own shelf."
                            : "Standard: losing to an Extinction Event hurts but never ends the run.", "t-sm c-dim").St(new Style().Margin(0, 8, 0, 4).Min(null, Theme.Fs(64))),
                        Kit.Toggle("toggle.newrun.skip", "Skip orientation", "You have met DAVE. Its rewards are paid either way.", nextRunSkipIntro, v => { nextRunSkipIntro = v; })),
                    Kit.Ghost("btn.newrun.cancel", "Not Yet", () => CloseModal("newrun")),
                    Kit.Btn("btn.newrun.go", retiring ? "Retire & Start " + ModeName(nextRunMode) : "Start " + ModeName(nextRunMode) + " Run", () => StartNextRun(nextRunMode), retiring ? "danger" : "primary", hard ? "skull" : "play"));
                d.St(new Style().W(Math.Min(660, CanvasWidth - 80)));
                return d;
            });
        }

        string RunShareText(RunRecord rec, bool over)
        {
            return "AREA 69 — " + rec.facility + " (" + ModeName(rec.mode) + ")\n"
                + (over ? "Fell on survival day " : "Retired on survival day ") + rec.day + " after surviving " + Fmt.Plural(rec.extinctions, "Extinction Event") + ".\n"
                + "Final score: " + Points(rec.score) + (rec.assisted ? " (assisted)" : "") + ".\n"
                + "DAVE has filed the paperwork and blamed me in triplicate.";
        }

        /// <summary>Why the run ended (or is being ended), as the final report and its share card print it.</summary>
        string RunCause()
        {
            if (G == null) return "";
            if (!G.S.runOver) return "Closed at the Director's own request.";
            string cause = G.RunOverCause();
            if (!string.IsNullOrEmpty(cause)) return cause;
            return !string.IsNullOrEmpty(runOverReason) ? runOverReason : "The facility was overrun.";
        }

        /// <summary>
        /// The share card for this report: a living facility gets the facility card, a fallen one its own final-report
        /// card (cause, days, score, mode and whether adverts helped). Back from the card returns to this form.
        /// </summary>
        void ShareRun()
        {
            if (G == null) return;
            OpenShareCard(G.S.runOver ? "run" : "facility", -1);
        }

        VNode RunOverScreen()
        {
            var S = G.S;
            bool over = S.runOver;
            var rec = G.RunSummary();
            bool hard = rec.mode == "hardcore";
            string cause = RunCause();
            string eulogy = over
                ? G.DaveLinePeek("hardcore_end", new Dictionary<string, string> { { "day", rec.day.ToString() } }, rec.seed)
                : retireLines[(int)(rec.seed % (uint)retireLines.Length)];
            int best = hard ? S.records.hardcoreBestScore : S.records.bestScore;
            bool isBest = rec.score >= best && rec.score > 0;

            // ---- the form
            var facts = V.Row(null,
                V.Box(null,
                    Kit.PaperField("Facility", rec.facility),
                    Kit.PaperField("Days survived", rec.day.ToString()),
                    Kit.PaperField("Extinction Events survived", rec.extinctions + (S.day.extinctionsFailed > 0 ? "  (lost " + S.day.extinctionsFailed + ")" : "")),
                    Kit.PaperField(over ? "Cause of closure" : "Reason for closure", cause)).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 16, 0)),
                V.Box(null,
                    Kit.PaperField("Mode", ModeName(rec.mode) + (rec.assisted ? "  ·  assisted" : "")),
                    Kit.PaperField("Time on duty", Fmt.Time(S.playedMs / 1000.0)),
                    Kit.PaperField("Souls on the books", S.humans.Count + " staff, " + Fmt.Plural(S.aliens.Count, "specimen") + (S.robots.Count > 0 ? ", " + Fmt.Plural(S.robots.Count, "robot") : ""))).St(new Style().Grow(1).Shrink(1).Basis(0)));

            var highlights = V.Row(null).St(new Style().Wrap());
            AddHighlight(highlights, "mutations", "mutation", "conducted");
            AddHighlight(highlights, "exp.done", "expedition", "completed");
            AddHighlight(highlights, "battles.won", "battle", "won");
            AddHighlight(highlights, "captures", "specimen", "captured");
            AddHighlight(highlights, "research.done", "research project", "finished");
            AddHighlight(highlights, "incidents.resolved", "incident", "signed off");
            AddHighlight(highlights, "trades", "trade", "agreed");
            highlights.Add(V.Text("· " + Fmt.Plural(S.achievements.Count, "achievement") + " earned", "t-type c-ink").Key("ach").St(new Style().Margin(0, 2, 18, 2)));

            var sheet = V.Box(null,
                facts,
                Kit.PaperHead("For the record"),
                highlights,
                Kit.Gap(6),
                Kit.PaperQuote(eulogy));
            var paper = Kit.Paper(over ? "Form Z-99 · final report" : "Form Z-98 · application to retire",
                V.Row(null,
                    V.Box(null,
                        V.Text(over ? "FINAL REPORT  ·  NO FURTHER ENTRIES" : "APPLICATION TO DECOMMISSION  ·  AWAITING SIGNATURE", "t-type-sm c-inkdim t-wrap"),
                        V.Text(over ? "The Facility Has Fallen" : "Retire This Facility?", "t-h1 c-ink t-wrap").St(new Style().Font(FontId.Display, Theme.Fs(46)))).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 12, 0)),
                    Kit.BigStamp(over ? "Closed" : "Draft", over ? "bad" : "ink", -8, 40)).St(new Style().Al(Align.Start)),
                Kit.PaperRule(),
                Kit.ScrollY("runover.sheet", sheet),
                Kit.PaperSignature(over ? "D.A.V.E." : "", over ? "Signed by the sole remaining signatory and filed in the hall of records. This form cannot be amended, appealed or used to light the boiler." : "Unsigned. Nothing happens until you press Retire and confirm.", over)).St(new Style().Grow(1.35f).Shrink(1).Basis(0).Margin(0, 0, 16, 0));

            // ---- the score and the ways out
            var scoreBlock = V.Box("panel-inset",
                V.Text(over ? "FINAL SCORE" : "SCORE IF CLOSED NOW", "t-cap c-hazard"),
                V.Text(Points(rec.score), "t-h1 c-hazard").St(new Style().Font(FontId.Display, Theme.Fs(56))),
                V.Row("row",
                    Kit.Tag(ModeName(rec.mode), hard ? Theme.Bad : Theme.Dim, hard ? "skull" : null).St(new Style().Self(Align.Center).Margin(0, 0, 8, 0)),
                    isBest ? Kit.Tag("Personal best", Theme.Good, "trophy").St(new Style().Self(Align.Center).Margin(0, 0, 8, 0)) : null,
                    rec.assisted ? Kit.Tag("Assisted", Theme.Cyan, "ad").St(new Style().Self(Align.Center)) : null).St(new Style().Wrap()),
                V.Text((isBest ? "The best " + ModeName(rec.mode) + " score in this file." : "Best " + ModeName(rec.mode) + " score in this file: " + Points(best) + ".")
                    + " Scores are worked out and kept on this device only: nothing is uploaded, and there is no online leaderboard.", "t-sm c-dim t-wrap t-center").St(new Style().Margin(0, 6, 0, 0))).St(new Style().Al(Align.Center).Pad(14, 8));

            var buttons = V.Box(null);
            if (over)
            {
                buttons.Add(Kit.Primary("btn.runover.new", "Start A New Run", AskNextRun, "play").Cls("btn-wide"));
                buttons.Add(V.Row(null,
                    Kit.Secondary("btn.runover.share", "Share Card", ShareRun, "share").St(new Style().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 8, 0)),
                    Kit.Secondary("btn.runover.title", "Back To Title", () => { CloseAllModals(); LeaveGame(); }, "home").St(new Style().Grow(1).Shrink(1).Basis(0))).St(new Style().Margin(0, 8, 0, 0)));
            }
            else
            {
                buttons.Add(Kit.Primary("btn.runover.keep", "Keep Working", () => { if (stack.Count > 1) { stack.RemoveAt(stack.Count - 1); OnNavigated(); } else Reset("facility"); }, "back").Cls("btn-wide"));
                buttons.Add(V.Row(null,
                    Kit.Secondary("btn.runover.share", "Share Card", ShareRun, "share").St(new Style().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 8, 0)),
                    Kit.Danger("btn.runover.retire", "Retire…", AskNextRun, "skull", S.battle != null ? "Finish the battle first." : null).St(new Style().Grow(1).Shrink(1).Basis(0))).St(new Style().Margin(0, 8, 0, 0)));
            }

            var right = V.Box("panel",
                scoreBlock,
                Kit.Gap(10),
                Kit.ScrollY("runover.score", ScoreSheet(false, true)),
                V.Box(null, buttons).St(new Style().Margin(0, 10, 0, 0))).St(new Style().Grow(1).Shrink(1).Basis(0).Pad(16, 14, 16, 14));

            var page = V.Row(null, paper, right).St(new Style().Grow(1).Shrink(1).Basis(0));
            return V.Box("screen",
                V.Box(null, page).St(new Style().Grow(1).Shrink(1).Basis(0).Pad(20 + SafeLeft, 16 + SafeTop, 20 + SafeRight, 16 + SafeBottom)));
        }

        void AddHighlight(VNode row, string stat, string noun, string verb)
        {
            int n = (int)G.Stat(stat);
            if (n <= 0) return;
            row.Add(V.Text("· " + Fmt.Plural(n, noun) + " " + verb, "t-type c-ink").Key(stat).St(new Style().Margin(0, 2, 18, 2)));
        }
    }
}
