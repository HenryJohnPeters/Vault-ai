using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// The orientation overlay. Driven entirely by Game.TutorialStep: a DAVE coach panel names the goal, and the
    /// node whose id matches the step's target gets a pulsing ring and a bouncing arrow. Nothing is blocked - the
    /// player can ignore DAVE, which is in character for both of them.
    ///
    /// Mapping a step to a node id:
    ///   * steps that happen on the facility screen are resolved in FacilityTutorialTarget (Screens/FacilityScreen.cs);
    ///   * steps that happen elsewhere are declared by that screen with TutorialTarget("mutate", "genetics", () => "btn.mutate.start").
    ///     While the player is somewhere else the highlighter points at the way there (nav rail, More menu or Back).
    /// </summary>
    public sealed partial class UiApp
    {
        sealed class TutTarget { public string step, screen; public Func<string> node; }
        readonly List<TutTarget> tutTargets = new List<TutTarget>();
        bool tutCollapsed;
        string tutorialTargetOnScreen;

        /// <summary>The node id currently highlighted for the tutorial, or null (tests and the play-test read this).</summary>
        public string TutorialHighlight { get { return tutorialTargetOnScreen; } }

        /// <summary>Declares where a tutorial step is completed: stepTarget is TutorialStep.target (or its prefix before ':').</summary>
        void TutorialTarget(string stepTarget, string screenId, Func<string> nodeId)
        {
            tutTargets.Add(new TutTarget { step = stepTarget, screen = screenId, node = nodeId });
        }

        static readonly string[] railScreens = { "facility", "people", "specimens", "genetics", "expeditions", "research", "workshop" };

        string TutorialTargetId()
        {
            var step = G != null ? G.TutorialStep : null;
            if (step == null) return null;
            if (step.target == "ack") return "tut.ok";
            string screen = "facility";
            Func<string> node = null;
            for (int i = 0; i < tutTargets.Count; i++)
            {
                var t = tutTargets[i];
                if (step.target == t.step || step.target.StartsWith(t.step + ":")) { screen = t.screen; node = t.node; break; }
            }
            // a battle in progress always wins: finish it first
            if (G.S.battle != null && CurrentScreen != "battle") screen = "battle";
            if (CurrentScreen == screen)
            {
                if (screen == "facility" && node == null) return FacilityTutorialTarget(step);
                return node != null ? node() : null;
            }
            if (CurrentScreen == "facility")
            {
                if (screen == "battle") return "alert.battle";
                if (ModalOpen("more")) return "more." + screen;
                return Array.IndexOf(railScreens, screen) >= 0 ? "nav." + screen : "nav.more";
            }
            return "btn.back";
        }

        /// <summary>Decorates the target node: ring + arrow. Called from the final tree walk.</summary>
        void Highlight(VNode n)
        {
            if (n.id == "tut.ok") return;   // the coach's own button needs no pointing at
            var ring = V.Box("tut-ring").Key("tut.ring");
            if (!Theme.ReducedMotion) ring.anim = "pulse";
            n.Add(ring);
            bool below = n.id.StartsWith("hud.") || n.id.StartsWith("res.") || n.id == "btn.back" || n.id == "btn.close" || n.id == "nav.facility" || n.id.StartsWith("alert.");
            bool inside = n.id.StartsWith("card.") || n.id.StartsWith("cell.") || n.id.StartsWith("room.");
            if (inside) ring.St(new Style().Fill());     // scrolled content clips: keep the ring within the node
            Col fill = Theme.Hazard, line = Theme.HazardInk;
            bool down = !below;
            var arrow = V.Art((p, w, h, t) => UiDraw.Arrow(p, w, h, down, fill, line), "tut.arrow:" + down, 44, 48);
            if (!Theme.ReducedMotion) arrow.anim = "bob";
            var holder = V.Box(null, arrow).Key("tut.arrow");
            if (inside) holder.St(new Style().Abs(0, 6, 0, null).Al(Align.Center));
            else if (below) holder.St(new Style().Abs(0, null, 0, -52).Al(Align.Center));
            else holder.St(new Style().Abs(0, -52, 14, null).Al(Align.End));   // above the right-hand end, clear of whatever is centred above the button
            n.Add(holder);
        }

        /// <summary>Clicking anything outside the coach tucks it away so it never sits on top of the thing it describes.</summary>
        void TutorialNoteClick(string id)
        {
            if (G == null || G.TutorialDone || tutCollapsed) return;
            var step = G.TutorialStep;
            if (step == null || step.target == "ack") return;
            if (id != null && (id.StartsWith("tut.") || id.StartsWith("dave.") || id.StartsWith("toast."))) return;
            tutCollapsed = true;
        }

        /// <summary>Bottom-left dock: DAVE's speech bubble stacked on the tutorial coach.</summary>
        VNode Dock()
        {
            var def = ScreenDefOf(CurrentScreen);
            bool inGame = G != null && def != null && def.inGame;
            VNode bubble = DaveBubble();
            // one DAVE at a time: while he is talking, the coach waits as its one-line strip
            VNode coach = inGame && !G.TutorialDone && !G.S.runOver ? TutorialCoach(bubble != null) : null;
            if (coach == null && bubble == null) return null;
            float left = SafeLeft + (inGame && CurrentScreen == "facility" ? Theme.RailW + 12 : 12);
            float width = Math.Min(540, CanvasWidth - left - 24);
            return V.Box(null, bubble, coach).Key("dock").St(new Style().Abs(left, null, null, SafeBottom + 12 + DockLift()).W(width));
        }

        VNode TutorialCoach(bool daveTalking)
        {
            var step = G.TutorialStep;
            if (step == null) return null;
            int idx = G.S.tutorial + 1, total = Tutorial.Steps.Count;
            bool ack = step.target == "ack";
            if ((tutCollapsed || daveTalking) && !ack)
            {
                var strip = V.Button("coach", () => { tutCollapsed = false; },
                    Kit.Dave(40, "smug").St(new Style().Margin(0, 0, 10, 0)),
                    V.Box(null,
                        V.Text("ORIENTATION " + idx + "/" + total + "  ·  GOAL", "t-cap c-cyan"),
                        V.Text(step.goal, "t-bold t-cut")).St(new Style().Grow(1).Shrink(1).Basis(0)),
                    Kit.Icon("up", 22, Theme.Cyan)).Id("tut.show");
                strip.St(new Style().Row().Al(Align.Center).Pad(10, 6).Min(null, Theme.Touch));
                strip.sfx = "ui_tab";
                return strip;
            }
            var head = V.Row(null,
                Kit.Dave(56, ack ? "smug" : "calm", true).St(new Style().Margin(0, 0, 12, 0)),
                V.Box(null,
                    V.Text("ORIENTATION " + idx + "/" + total, "t-cap c-cyan"),
                    V.Text(step.title, "t-h3 t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0)),
                ack ? null : Kit.IconBtn("tut.hide", "down", () => { tutCollapsed = true; }, 0, null, null, true, Theme.Cyan)).St(new Style().Al(Align.Center));
            var goal = V.Row(null,
                Kit.Icon(ack ? "dave" : "star", 22, Theme.Hazard).St(new Style().Margin(0, 1, 8, 0)),
                V.Text(step.goal, "t-bold c-hazard t-wrap").St(new Style().Grow(1).Shrink(1).Basis(0))).St(new Style().Margin(0, 8, 0, 0));
            var buttons = V.Row(null).St(new Style().Margin(0, 10, 0, 0).Al(Align.Center));
            buttons.Add(Kit.Ghost("tut.skip", "Skip Orientation", ConfirmSkipTutorial).St(new Style().Min(null, 52).Pad(14, 4).Font(FontId.Bold, Theme.Fs(16))));
            buttons.Add(V.Spacer());
            if (step.reward != null && step.reward.Count > 0) buttons.Add(V.Row("row", V.Text("REWARD", "t-cap").St(new Style().Margin(0, 0, 8, 0)), Kit.ResRow(step.reward)).St(new Style().Shrink(1)));
            if (ack) buttons.Add(Kit.Primary("tut.ok", "Understood", () => { G.AckTutorial(); }, "check").St(new Style().Min(null, 56)));
            var panel = V.Box("coach",
                head,
                V.Text(step.text, "t-term-sm t-wrap").St(new Style().Margin(0, 8, 0, 0)),
                goal,
                buttons).Key("tut.panel").Id("tut.panel");
            panel.St(new Style().Pad(14));
            Kit.Swallow(panel);
            if (!Theme.ReducedMotion) panel.enter = "slideup";
            return panel;
        }

        void ConfirmSkipTutorial()
        {
            Confirm("Skip Orientation?",
                "DAVE will stop explaining things and you will be handed the whole facility at once. Outstanding step rewards are still paid. He will take it personally.",
                "Skip It", () => { if (G != null) { G.SkipTutorial(); tutCollapsed = false; Toast("Orientation skipped. You are now fully qualified to be blamed.", "info"); } }, false, "Keep Going");
        }
    }
}
