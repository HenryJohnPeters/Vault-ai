using System;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// The boot card shown over the title screen on a cold start: the picture opens out of a hot line, the sign
    /// arrives, DAVE runs his checks. Tap anywhere to skip (Back stays the host's, as on the title). It is an overlay rather than a screen, so the
    /// navigation stack, deep links and everything that expects to start on the title screen are untouched. It
    /// matches the exported Unity splash (same art), so the hand-over from the engine's splash does not jump.
    /// </summary>
    public sealed partial class UiApp
    {
        /// <summary>How long the boot card stays up (seconds of app time); shorter and still with reduced motion.</summary>
        public const double BootLength = 2.9, BootLengthReduced = 1.2;
        const double BootFade = 0.35;

        bool bootDone;

        double BootEnds { get { return Theme.ReducedMotion ? BootLengthReduced : BootLength; } }

        /// <summary>True while the boot card covers the title screen.</summary>
        public bool BootShowing { get { return started && !bootDone && CurrentScreen == "title" && modals.Count == 0 && Time < BootEnds; } }

        /// <summary>Takes the boot card down now (a tap, or a host that wants to go straight to the title).</summary>
        public void SkipBoot()
        {
            if (bootDone) return;
            bootDone = true;
            Version++;
        }

        void TickBoot()
        {
            if (!bootDone && (Time >= BootEnds || CurrentScreen != "title" || modals.Count > 0)) { bootDone = true; Version++; }
        }

        static readonly string[] bootLines =
        {
            "POWER ............ ON",
            "CONTAINMENT ...... MOSTLY",
            "D.A.V.E. ......... AWAKE. SADLY.",
        };

        VNode BootCard()
        {
            Live();                                                   // the checklist advances twice a second
            bool still = Theme.ReducedMotion;
            float w = CanvasWidth, h = CanvasHeight, ends = (float)BootEnds, fade = (float)BootFade;
            var art = V.Art((p, ww, hh, t) =>
            {
                float tt = still ? BrandArt.SplashSettled : t;
                float k = still ? 1f : Math.Max(0f, Math.Min(1f, (ends - tt) / fade));   // fades to show the title underneath
                p.Save(); p.Alpha(k); BrandArt.DrawSplash(p, ww, hh, tt, true); p.Restore();
            }, "boot:" + (still ? "still:" : "") + w, w, h).Key("art");
            art.animated = !still;

            string line = null;
            if (still) line = bootLines[bootLines.Length - 1];
            else if (Time < BootEnds - BootFade)
            {
                int i = (int)Math.Floor((Time - 0.9) / 0.5);
                if (i >= 0) line = bootLines[Math.Min(i, bootLines.Length - 1)];
            }

            float meterY = h * 0.42f + Math.Min(w * 0.6f, h * 1.15f) * 300f / 640f * 0.5f + 40f;
            var card = V.Button(null, SkipBoot,
                art,
                line != null ? V.Text(line, "t-term-sm t-center").Key("line").St(new Style().Abs(0, meterY + 28, 0, null)) : null,
                Time < BootEnds - BootFade ? V.Text("TAP TO SKIP", "t-cap").Key("skip").St(new Style().Abs(null, 22 + SafeTop, 30 + SafeRight, null).Color(Theme.Dim)) : null)
                .Id("boot.skip").Key("boot");
            card.St(new Style().Abs(0, 0, null, null).Size(w, h));
            card.sfx = "";
            return card;
        }
    }
}
