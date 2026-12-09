using System;
using System.Collections.Generic;

namespace Area69.Synth
{
    /// <summary>
    /// The AREA 69 soundtrack. Every piece is original and written as data (pattern strings, see MusicEngine) played by
    /// the synth instruments in Instruments.cs. Loops are rendered wrap-around so they are sample-seamless.
    ///
    /// Leitmotif ("the hook"): D F A G# A - D' C' | B - A G.  It opens the menu theme and is quoted in extinction
    /// (minor, brass), victory (major, fanfare), discovery (bells), and the "achievement"/"rare_reveal" SFX.
    /// </summary>
    public static class MusicBank
    {
        public static readonly string[] Ids =
        {
            "menu", "facility", "research", "wasteland", "combat", "genetics", "extinction", "victory", "defeat",
            "discovery"
        };

        /// <summary>Render a track to interleaved stereo PCM. Unknown ids fall back to "menu" (never throws).</summary>
        public static PcmClip Render(string id)
        {
            Song s = Build(id);
            return MusicEngine.Render(s);
        }

        public static int Bpm(string id)
        {
            return Build(id).Bpm;
        }

        internal static Song Build(string id)
        {
            switch (id)
            {
                case "facility": return Facility();
                case "research": return Research();
                case "wasteland": return Wasteland();
                case "combat": return Combat();
                case "genetics": return Genetics();
                case "extinction": return Extinction();
                case "victory": return Victory();
                case "defeat": return Defeat();
                case "discovery": return Discovery();
                default: return Menu();
            }
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>Join bars of a note pattern with bar lines.</summary>
        private static string J(params string[] bars)
        {
            return string.Join(" | ", bars) + " | ";
        }

        /// <summary>Join bars of a drum-grid pattern.</summary>
        private static string G(params string[] bars)
        {
            return string.Join("|", bars) + "|";
        }

        private static string XG(string bar, int n)
        {
            return MusicEngine.Rep(bar + "|", n);
        }

        private static readonly int[] DMinor = { 2, 4, 5, 7, 9, 10, 0 };
        private static readonly int[] DMajor = { 2, 4, 6, 7, 9, 11, 1 };
        private static readonly int[] EMinor = { 4, 6, 7, 9, 11, 0, 2 };

        // ================================================================== MENU
        // D minor, 100 BPM, swung. 16 bars: A (hook, sparse) - A' (hook + pad, cadence) - B (alien theremin over
        // Bb F Gm A7, walking bass) - A'' (hook doubled by glockenspiel, turnaround).
        private static Song Menu()
        {
            Song s = new Song
            {
                Id = "menu", Bpm = 100, Bars = 16, Swing = 0.10f, Key = "D minor (dorian B, leading-tone C#, G# neighbour)",
                Scale = DMinor, Alt = new[] { 11, 1, 8 }, Form = "A4 A'4 B4 A''4", DelaySteps = 3f, DelayFb = 0.34f,
                RevFb = 0.80f, Level = 0.155f
            };
            const string h1 = "d4' f4' a4' g#4' a4:4 d5 c5";
            const string h2 = "b4:6 a4:2 g4:4 .:4";
            const string h2b = "b4:6 a4:2 g4:4 f4 g4";
            const string h3 = "d4' f4' a4' g#4' a4:4 f5 e5";
            const string h4 = "c#5:4 e5 c#5 a4:6 .:2";
            const string h7 = "bb4:4 d5 bb4 a4:4 c#5 e5";
            s.Add("lead", I.LeadPulse, J(
                h1, h2, h3, h4,
                h1, h2b, h7, "d5:10 .:6",
                ".:16", ".:16", ".:16", ".:16",
                h1, h2b, h7, "d5:6 .:2 a4 c#5 e5 a5"), 0.80f, 0f, 0.16f, 0.14f, 0.82f);

            s.Add("alien", I.Wobble, J(
                ".:16", ".:12 d6:1 a5:1 d6:2~", ".:16", ".:14 e5:1 a5:1~",
                ".:16", ".:16", ".:16", ".:10 f5:2 e5:2~ d5:2~",
                "f5:6 d5:2~ bb4:4 d5:4", "c5:6 a4:2~ f4:8", "g4:4 bb4:4~ d5:4 g5:4~", "e5:4 c#5:4~ a4:4 c#5 e5",
                ".:16", ".:12 d6:1 a5:1 d6:2~", ".:16", ".:16"), 0.72f, 0.28f, 0.34f, 0.30f, 0.92f);

            s.Add("bass", I.Tuba, J(
                "d2:4 .:4 a2:4 .:2 a2:2", "g2:4 .:4 d3:4 .:2 b2:2", "d2:4 .:4 a2:4 .:2 f2:2", "a2:4 .:4 e3:4 c#3:2 a2:2",
                "d2:4 .:4 a2:4 .:2 a2:2", "g2:4 .:4 d3:4 .:2 b2:2", "bb2:4 f3:4 a2:4 e3:4", "d3:4 a2:4 d2:4 .:4",
                "bb2:4 d3:4 f3:4 d3:4", "f2:4 a2:4 c3:4 a2:4", "g2:4 bb2:4 d3:4 bb2:4", "a2:4 c#3:4 e3:4 g3:2 e3:2",
                "d2:4 .:4 a2:4 .:2 a2:2", "g2:4 .:4 d3:4 .:2 b2:2", "bb2:4 f3:4 a2:4 e3:4",
                "d3:4 a2:4 a2:2 c#3:2 e3:2 a2:2"), 0.82f, 0f, 0f, 0.04f, 0.58f);

            const string pDm = ".:4 [f4 a4 d5]:4 .:4 [f4 a4 d5]:4";
            const string pG = ".:4 [f4 g4 b4]:4 .:4 [f4 g4 b4]:4";
            const string pA = ".:4 [e4 g4 c#5]:4 .:4 [e4 g4 c#5]:4";
            const string pBbA = ".:4 [f4 bb4 d5]:4 .:4 [e4 g4 c#5]:4";
            s.Add("pah", I.Pizz, J(
                ".:16", ".:16", pDm, pA,
                pDm, pG, pBbA, pDm,
                ".:4 [f4 bb4 d5]:4 .:4 [f4 bb4 d5]:4", ".:4 [f4 a4 c5]:4 .:4 [f4 a4 c5]:4",
                ".:4 [g4 bb4 d5]:4 .:4 [g4 bb4 d5]:4", pA,
                pDm, pG, pBbA, ".:4 [f4 a4 d5]:4 .:8"), 0.65f, -0.25f, 0.05f, 0.16f, 0.6f);

            s.Add("pad", I.Pad, J(
                ".:16", ".:16", ".:16", ".:16",
                "[a3 d4 f4]:16", "[b3 d4 f4]:16", "[bb3 d4 f4]:8 [a3 c#4 g4]:8", "[a3 d4 f4]:16",
                "[bb3 d4 f4]:16", "[a3 c4 f4]:16", "[bb3 d4 g4]:16", "[a3 c#4 g4]:16",
                "[a3 d4 f4]:16", "[b3 d4 f4]:16", "[bb3 d4 f4]:8 [a3 c#4 g4]:8", "[a3 d4 f4]:8 [a3 c#4 e4]:8"),
                0.42f, -0.1f, 0f, 0.30f, 0.95f);

            s.Add("glock", I.Glock, J(
                ".:16", ".:16", ".:16", ".:16",
                ".:16", ".:16", ".:16", "[a5 d6]:4 .:12",
                ". f5 . bb5 . d6 . bb5", ". f5 . a5 . c6 . a5", ". g5 . bb5 . d6 . bb5", ". e5 . a5 . c#6 . e6",
                "d5' f5' a5' g#5' a5:4 d6 c6", "b5:6 a5:2 g5:4 f5 g5", "bb5:4 d6 bb5 a5:4 c#6 e6", "d6:6 .:10"),
                0.56f, 0.3f, 0.28f, 0.30f, 0.9f, 0, 0.2f);

            s.Add("tock", I.Wood, J(
                "L4 a5 e5 a5 e5", "a5 e5 a5 e5", "a5 e5 a5 e5", "a5 e5 a5 .",
                ".:16", ".:16", ".:16", ".:16",
                ".:16", ".:16", ".:16", ".:16",
                ".:16", ".:16", ".:16", ".:16"), 0.47f, -0.4f, 0.1f, 0.25f, 1f);

            s.Drum("kick", I.Kick, G(
                "x...............", "x...............", "x.......x.......", "x.......x.......",
                "x.......x.....x.", "x.......x.....x.", "x.......x.....x.", "x.......x.......",
                "x.....x.x.......", "x.....x.x.......", "x.....x.x.......", "x.....x.x.....x.",
                "x.......x.....x.", "x.......x.....x.", "x.......x.....x.", "x.......x...x.x."), 0.83f);
            s.Drum("rim", I.Rim, G(
                "....x.......x...", "....x.......x...", "....x.......x...", "....x.......x.x.",
                "....x..o....x...", "....x..o....x...", "....x..o....x...", "....x..o....x.xx",
                "................", "................", "................", "................",
                "....x..o....x...", "....x..o....x...", "....x..o....x...", "....x.......x..."), 0.70f, 0.2f, 0f, 0.2f);
            s.Drum("brush", I.Brush, G(
                "................", "................", "................", "................",
                "................", "................", "................", "................",
                "....x.......x..o", "....x.......x..o", "....x.......x..o", "....x.....o.x.xx",
                "....x.......x...", "....x.......x...", "....x.......x...", "....x.....x.xxxx"), 0.80f, 0.1f, 0f, 0.2f);
            s.Drum("hat", I.HatC, G(
                "................", "................", "..x...x...x...x.", "..x...x...x...x.",
                "o.x.o.x.o.x.o.x.", "o.x.o.x.o.x.o.x.", "o.x.o.x.o.x.o.x.", "o.x.o.x.o.x.o.x.",
                "................", "................", "................", "................",
                "o.x.o.x.o.x.o.x.", "o.x.o.x.o.x.o.x.", "o.x.o.x.o.x.o.x.", "o.x.o.x.o.x.o..."), 0.37f, -0.3f);
            s.Drum("shaker", I.Shaker, G(
                "................", "................", "................", "................",
                "................", "................", "................", "................",
                "x.oxx.oxx.oxx.ox", "x.oxx.oxx.oxx.ox", "x.oxx.oxx.oxx.ox", "x.oxx.oxx.oxx.ox",
                "................", "................", "................", "................"), 0.33f, 0.35f);
            return s;
        }

        // ================================================================== FACILITY
        // F major, 92 BPM, lightly swung "hold music" groove. 14 bars: A4 (e-piano tune) - A'4 (fuller) -
        // B4 (pad + soft lead over Bbmaj7 Am7 Gm7 C7) - 2-bar tag (bass + typewriter percussion + carriage bell).
        private static Song Facility()
        {
            Song s = new Song
            {
                Id = "facility", Bpm = 92, Bars = 14, Swing = 0.08f, Key = "F major", Scale = new[] { 5, 7, 9, 10, 0, 2, 4 },
                Alt = new int[0], Form = "A4 A'4 B4 tag2", DelaySteps = 3f, DelayFb = 0.30f, RevFb = 0.76f, Level = 0.145f
            };
            s.Add("keys", I.EPiano, J(
                ".:4 a4:2 c5:2 d5:4 c5:4", "a4:6 f4:2 .:8", ".:4 bb4:2 d5:2 f5:4 d5:4", "e5:6 c5:2 .:4 g4 a4",
                "c5:4 a4:2 c5:2 d5:4 f5:4", "e5:2 d5:2 a4:4 .:8", ".:2 g4:2 bb4:2 d5:2 c5:4 bb4:4", "g4:8 .:8",
                ".:16", ".:16", ".:16", ".:16",
                ".:16", ".:16"), 1.0f, -0.1f, 0.18f, 0.16f, 0.9f);

            s.Add("tune2", I.SoftSine, J(
                ".:16", ".:16", ".:16", ".:16",
                ".:16", ".:16", ".:16", ".:16",
                "d5:6 f5:2 d5:4 bb4:4", "c5:6 e5:2 c5:4 a4:4", "bb4:4 a4:2 g4:2 bb4:4 d5:4", "c5:8 .:4 e4:2 g4:2",
                ".:16", ".:16"), 0.82f, 0.15f, 0.30f, 0.22f, 0.9f);

            const string bF = "f2:3 f2:1 .:2 c3:2 f2:2 .:2 a2:2 c3:2";
            const string bG = "g2:3 g2:1 .:2 d3:2 g2:2 .:2 bb2:2 d3:2";
            s.Add("bass", I.Bass, J(
                bF, "d2:3 d2:1 .:2 a2:2 d2:2 .:2 f2:2 a2:2", bG, "c3:3 c3:1 .:2 g2:2 c3:2 .:2 e3:1 g3:1 bb2:2",
                bF, "d2:3 d2:1 .:2 a2:2 d3:2 c3:2 a2:2 f2:2", bG, "c3:3 c3:1 .:2 g2:2 c3:2 d3:2 e3:2 c3:2",
                "bb2:3 bb2:1 .:2 f3:2 bb2:2 .:2 d3:2 f3:2", "a2:3 a2:1 .:2 e3:2 a2:2 .:2 c3:2 e3:2", bG,
                "c3:3 c3:1 .:2 g2:2 c3:2 .:2 bb2:2 g2:2",
                "g2:2 g3:1 g2:1 .:2 bb2:2 d3:2 .:2 f3:2 d3:2", "c3:2 c4:1 c3:1 .:2 e3:2 g3:2 bb3:2 .:4"),
                0.64f, 0f, 0f, 0.03f, 0.62f);

            const string oF = ".:6 [a3 c4 e4]:2' .:6 [a3 c4 e4]:2'";
            const string oD = ".:6 [a3 c4 f4]:2' .:6 [a3 c4 f4]:2'";
            const string oG = ".:6 [bb3 d4 f4]:2' .:6 [bb3 d4 f4]:2'";
            const string oC = ".:6 [bb3 e4 g4]:2' .:6 [bb3 e4 g4]:2'";
            const string fF = ". [a3 c4 e4]' . [a3 c4 e4]' . [a3 c4 e4]' . [a3 c4 e4]'";
            const string fD = ". [a3 c4 f4]' . [a3 c4 f4]' . [a3 c4 f4]' . [a3 c4 f4]'";
            const string fG = ". [bb3 d4 f4]' . [bb3 d4 f4]' . [bb3 d4 f4]' . [bb3 d4 f4]'";
            const string fC = ". [bb3 e4 g4]' . [bb3 e4 g4]' . [bb3 e4 g4]' . [bb3 e4 g4]'";
            s.Add("organ", I.Organ, J(
                oF, oD, oG, oC,
                fF, fD, fG, fC,
                ".:6 [a3 d4 f4]:2' .:6 [a3 d4 f4]:2'", ".:6 [g3 c4 e4]:2' .:6 [g3 c4 e4]:2'", oG, fC,
                ".:16", ".:16"), 0.31f, -0.32f, 0.05f, 0.2f, 0.8f);

            s.Add("pad", I.Pad, J(
                ".:16", ".:16", ".:16", ".:16",
                ".:16", ".:16", ".:16", ".:16",
                "[d4 f4 a4]:16", "[c4 e4 g4]:16", "[bb3 d4 f4]:16", "[bb3 e4 g4]:16",
                ".:16", ".:16"), 0.40f, 0.1f, 0f, 0.3f, 0.95f);

            s.Add("bubbles", I.Bubble, J(
                ".:14 c6:2", ".:10 a5:1 c6:1 .:4", ".:16", ".:8 g5:1 .:1 d6:1 .:5",
                ".:16", ".:8 f5:1 a5:1 c6:1 .:5", ".:16", ".:10 c6:1 g5:1 .:2 e6:1 .:1",
                ".:16", ".:14 e6:1 c6:1", ".:16", ".:16",
                "c6:1 .:5 g5:1 .:3 d6:1 .:1 a5:1 .:3", ".:4 e5:1 g5:1 .:10"), 0.50f, 0f, 0.4f, 0.2f, 1f, 0, 0.5f);

            s.Add("ding", I.Ding, ".:220 e6:4 |", 0.72f, 0.3f, 0.15f, 0.3f, 1f);

            s.Drum("kick", I.Kick, G(
                "x.....x.x.......", "x.....x.x.......", "x.....x.x.......", "x.....x.x.....x.",
                "x.....x.x.......", "x.....x.x.......", "x.....x.x.......", "x.....x.x.....x.",
                "x.....x.x.....x.", "x.....x.x.....x.", "x.....x.x.....x.", "x.....x.x...x.x.",
                "x...............", "x.......x......."), 0.66f);
            s.Drum("rim", I.Rim, G(
                "....x.......x...", "....x.......x...", "....x.......x...", "....x.......x...",
                "....x..o....x...", "....x..o....x...", "....x..o....x...", "....x..o....x.o.",
                "....x.......x...", "....x.......x...", "....x.......x...", "....x.......x.xx",
                "................", "................"), 0.60f, 0.2f, 0f, 0.18f);
            s.Drum("hat", I.HatC, G(
                "................", "................", "o.x.o.x.o.x.o.x.", "o.x.o.x.o.x.o.x.",
                "o.x.o.x.o.x.o.x.", "o.x.o.x.o.x.o.x.", "o.x.o.x.o.x.o.x.", "o.x.o.x.o.x.o.x.",
                "................", "................", "................", "................",
                "................", "................"), 0.31f, -0.3f);
            s.Drum("shaker", I.Shaker, G(
                "................", "................", "................", "................",
                "................", "................", "................", "................",
                "x.oxx.oxx.oxx.ox", "x.oxx.oxx.oxx.ox", "x.oxx.oxx.oxx.ox", "x.oxx.oxx.oxx.ox",
                "................", "................"), 0.27f, 0.35f);
            s.Drum("typing", I.Click, G(
                "................", "................", "................", "................",
                "................", "................", "................", "................",
                "................", "................", "................", "................",
                "x.xx..x.x.xx.x..", "xx.x.xx.x.x....."), 0.80f, -0.2f, 0.1f, 0.12f);
            return s;
        }

        // ================================================================== RESEARCH
        // C lydian, 84 BPM, straight. 12 bars: A4 (glock arpeggios over C / D/C, lab bleeps) - B4 (theremin tune over
        // Am7 Bm7 Cmaj7 D) - C4 (Em D Cmaj7 Cmaj7#11, arps thin out to quarter notes and hang on the #11).
        private static Song Research()
        {
            Song s = new Song
            {
                Id = "research", Bpm = 84, Bars = 12, Key = "C lydian", Scale = new[] { 0, 2, 4, 6, 7, 9, 11 },
                Alt = new int[0], Form = "A4 B4 C4", DelaySteps = 3f, DelayFb = 0.38f, RevFb = 0.82f, Level = 0.14f
            };
            const string aC = "c4 g4 b4 e5 g4 b4 e5 f#5 c4 g4 b4 e5 g4 b4 e5 g5";
            const string aDC = "c4 f#4 a4 d5 f#4 a4 d5 e5 c4 f#4 a4 d5 f#4 a4 d5 f#5";
            s.Add("arp", I.Glock, J(
                "L1 " + aC, aDC, aC, aDC,
                "a3 e4 g4 c5 e4 g4 c5 e5 a3 e4 g4 c5 e4 g4 c5 g5", "b3 f#4 a4 d5 f#4 a4 d5 f#5 b3 f#4 a4 d5 f#4 a4 d5 a5",
                aC, "d4 a4 d5 f#5 a4 d5 f#5 a5 d4 a4 d5 f#5 a4 d5 f#5 d6",
                "L2 e4 b4 e5 g5 b5 g5 e5 b4", "d4 a4 d5 f#5 a5 f#5 d5 a4", "c4 g4 b4 e5 g5 e5 b4 g4", "L4 c4 g4 b4 f#5"),
                0.60f, 0f, 0.30f, 0.26f, 1f, 0, 0.45f);

            s.Add("tune", I.Whistle, J(
                ".:16", ".:16", ".:16", ".:12 b4 d5",
                "e5:4 g5:2 e5:2 d5:4 c5:4", "d5:4 f#5:2 d5:2 b4:8", "e5:4 g5:2 b5:2 a5:4 g5:4", "f#5:6 a5:2 f#5:4 d5:4",
                "g5:6 e5:2 b4:8", "f#5:6 d5:2 a4:8", "e5:6 c5:2 g4:4 b4:4", "f#5:10 .:6"),
                0.56f, 0.1f, 0.34f, 0.34f, 0.92f);

            s.Add("bass", I.SoftSine, J(
                "c3:8 g3:8", "c3:8 a3:8", "c3:8 g3:8", "c3:8 f#3:4 a3:4",
                "a2:8 e3:8", "b2:8 f#3:8", "c3:8 g3:8", "d3:8 a3:4 f#3:4",
                "e3:8 b2:8", "d3:8 a2:8", "c3:8 g2:8", "c3:16"), 0.50f, 0f, 0f, 0.08f, 0.92f);

            s.Add("pad", I.Pad, J(
                ".:16", ".:16", ".:16", ".:16",
                "[g3 c4 e4]:16", "[a3 d4 f#4]:16", "[g3 b3 e4]:16", "[a3 d4 f#4]:16",
                "[g3 b3 e4]:16", "[f#3 a3 d4]:16", "[g3 c4 e4]:16", "[g3 b3 f#4]:16"), 0.38f, -0.1f, 0f, 0.34f, 0.97f);

            const string bl = "e6 . . e6 . . b5 . . . e6 . . b5 . .";
            const string bl2 = "e6 . . e6 . . b5 . . . e6 . b5 . e6 b5";
            s.Add("bleeps", I.Blip, J(
                "L1 " + bl, bl, bl, bl2, bl, bl, bl, bl2, bl, bl, ". . . e6 . . . . . . b5 . . . . .",
                ". . . . . . e6 . . . . . . . . ."), 0.36f, 0.35f, 0.30f, 0.15f, 1f, 0, 0.25f);

            s.Add("bloops", I.Bubble, J(
                ".:16", ".:6 g5:1 .:9", ".:16", ".:13 d6:1 a5:1 .:1",
                ".:16", ".:16", ".:10 b5:1 .:5", ".:16",
                ".:4 e5:1 .:11", ".:16", ".:12 g5:1 b5:1 .:2", ".:8 c6:1 .:3 g5:1 .:3"), 0.43f, -0.35f, 0.35f, 0.2f);

            s.Drum("geiger", I.Geiger, G(
                "..x.....x..x....", ".x....x......x.x", "..x.....x..x....", ".x....x..x...x.x",
                "..x.....x..x....", ".x....x......x.x", "..x.....x..x....", ".x....x..x...x.x",
                "..x.....x..x....", ".x....x......x.x", "..x.....x.......", ".x.............."), 0.34f, -0.45f, 0.1f, 0.1f);
            s.Drum("kick", I.SoftKick, G(
                "x...............", "x...............", "x...............", "x.........x.....",
                "x.........x.....", "x.........x.....", "x.........x.....", "x.........x...x.",
                "x.........x.....", "x.........x.....", "x...............", "x..............."), 0.70f);
            s.Drum("tick", I.Rim, G(
                "................", "................", "................", "................",
                "....x.......x...", "....x.......x...", "....x.......x...", "....x.......x...",
                "....x.......x...", "....x.......x...", "....x...........", "................"), 0.36f, 0.2f, 0.1f, 0.2f);
            s.Drum("hat", I.HatC, G(
                "................", "................", "..o...o...o...o.", "..o...o...o...o.",
                "x.o.x.o.x.o.x.o.", "x.o.x.o.x.o.x.o.", "x.o.x.o.x.o.x.o.", "x.o.x.o.x.o.x.o.",
                "..o...o...o...o.", "..o...o...o...o.", "..o...o.........", "................"), 0.22f, -0.25f);
            return s;
        }

        // ================================================================== WASTELAND
        // E minor, 76 BPM. 12 bars, through-composed: drone + wind bed, a lonely whistle with long rests, twangy
        // plucks answering, distant clangs / thuds / rattles.
        private static Song Wasteland()
        {
            Song s = new Song
            {
                Id = "wasteland", Bpm = 76, Bars = 12, Key = "E minor (aeolian)", Scale = EMinor, Alt = new int[0],
                Form = "through-composed 12 (Em Em C D | Em Em G D | Am C Em Em)", DelaySteps = 6f, DelayFb = 0.42f,
                RevSize = 1.25f, RevFb = 0.86f, RevDamp = 0.4f, Level = 0.135f
            };
            s.Add("drone", I.Drone, "e2:32 | c3:16 | d3:16 | e2:32 | g2:16 | d3:16 | a2:16 | c3:16 | e2:32 |",
                0.70f, 0f, 0f, 0.2f, 1f);
            s.Add("wind", I.Wind, "b4:32 | e5:32 | a4:32 | d5:32 | b4:32 | e5:32 |", 0.58f, 0f, 0f, 0.25f, 1f, 0, 0.6f);

            s.Add("whistle", I.Whistle, J(
                "e5:8 b4:4 d5:4~", "e5:10~ .:6", ".:4 g5:4 e5:4~ c5:4~", "d5:6 a4:2~ f#4:8~",
                ".:16", ".:8 b4:2 e5:2~ g5:4~", "b5:8 a5:2~ g5:2~ d5:4~", "f#5:6 e5:2~ d5:8~",
                "e5:8 c5:4~ a4:4~", "g4:8 c5:4~ e5:4~", "b4:12 .:4", ".:16"), 0.66f, -0.1f, 0.42f, 0.46f, 0.96f);

            s.Add("twang", I.Twang, J(
                ".:16", ".:10 e3:2 b3:2 e4:2", "c3:4 g3:4 .:8", "d3:4 a3:4 .:8",
                "e3:2 b3:2 e4:2 g4:2 b3:4 .:4", "e3:4 .:12", "g3:4 d4:4 .:8", "d3:4 a3:4 .:8",
                "a3:2 e4:2 a4:4 .:8", "c3:4 g3:4 .:8", ".:12 e3:2 b3:2", "e4:2 b3:2 g3:2 e3:2 .:8"),
                0.74f, 0.3f, 0.3f, 0.34f, 1f);

            s.Add("clang", I.Metal, J(
                ".:16", ".:16", ".:10 b4:6", ".:16",
                ".:4 f#5:12", ".:16", ".:16", ".:14 e5:2",
                ".:16", ".:16", ".:6 b4:10", ".:8 g5:8"), 0.37f, 0.55f, 0.4f, 0.6f, 1f, 0, 0.3f);

            s.Drum("thud", I.Tom, XG("x.....o.........|..........x..o..", 6), 0.45f, -0.3f, 0.15f, 0.45f, 52);
            s.Drum("heart", I.SoftKick, XG("x..o............", 12), 0.42f, 0f, 0f, 0.1f);
            s.Drum("rattle", I.Shaker, G(
                "................", "............ooxx", "................", "................",
                "................", "..........ooxxxX", "................", "................",
                "................", "............ooxx", "................", "......ooxx......"), 0.29f, -0.5f, 0.3f, 0.4f);
            return s;
        }

        // ================================================================== COMBAT
        // E minor, 148 BPM. 24 bars: A8 (riff over a driving octave-bass ostinato) - B8 (soaring tune, chip arps,
        // 16th hats; C D Em Em C D B7 B7) - A'4 (riff + stabs) - break4 (drums/bass, build into the loop point).
        private static Song Combat()
        {
            Song s = new Song
            {
                Id = "combat", Bpm = 148, Bars = 24, Key = "E minor (D# leading tone over B7)", Scale = EMinor,
                Alt = new[] { 3 }, Form = "A8 B8 A'4 break4", DelaySteps = 3f, DelayFb = 0.28f, RevFb = 0.72f,
                Level = 0.165f
            };
            const string r1 = "e5:2 .:1 e5:1 g5:2 e5:2 b5:3 a5:3 g5:2";
            const string r2 = "e5:2 .:1 e5:1 g5:2 e5:2 d5:4 b4:4";
            const string r3 = "g5:2 .:1 g5:1 b5:2 g5:2 d6:3 b5:3 g5:2";
            const string r4 = "a5:3 g5:3 e5:2 c5:4 e5:2 g5:2";
            const string r8 = "b5:3 a5:3 f#5:2 d#5:4 f#5:2 b5:2";
            s.Add("lead", I.LeadSaw, J(
                r1, r2, r3, r4, r1, "e5:2 .:1 e5:1 g5:2 e5:2 d5:3 e5:3 g5:2", "e5:4 g5:4 c6:6 b5:2", r8,
                "e5:6 g5:2 c6:8", "d6:6 a5:2 f#5:8", "g5:4 b5:4 e6:6 d6:2", "b5:12 .:4",
                "e5:6 g5:2 c6:6 e6:2", "d6:6 a5:2 f#5:4 a5:4", "b5:4 d#5:4 f#5:4 b5:4", "a5 f#5 d#5 b4 d#5 f#5 a5 b5",
                r1, r3, r4, r8,
                ".:16", ".:16", ".:16", ".:8 b4 d#5 f#5 b5"), 0.84f, 0.05f, 0.22f, 0.14f, 0.82f);

            const string oE = "e2 e3 e2 e3 g2 e3 a2 b2";
            const string oG = "g2 g3 g2 g3 b2 g3 d3 g2";
            const string oA = "a2 a3 a2 a3 c3 a3 e3 a2";
            const string oC = "c3 c4 c3 c4 e3 c4 g3 c3";
            const string oB = "b2 b3 b2 b3 d#3 b3 f#3 b2";
            const string oD = "d3 d4 d3 d4 f#3 d4 a3 d3";
            const string brk = "L1 e2 e2 e3 e2 . e2 g2 e2 e3 e2 . e2 a2 b2 d3 e3 L2";
            s.Add("bass", I.Bass, J(
                oE, oE, oG, oA, oE, oE, oC, oB,
                oC, oD, oE, oE, oC, oD, oB, oB,
                oE, oG, oA, oB,
                brk, brk, brk, "b2 b3 b2 b3 b2 b3 d#3 f#3"), 0.58f, 0f, 0f, 0.02f, 0.72f);

            const string cC = "c5 e5 g5 e5 c5 e5 g5 e5 c5 e5 g5 e5 c5 e5 g5 e5";
            const string cD = "d5 f#5 a5 f#5 d5 f#5 a5 f#5 d5 f#5 a5 f#5 d5 f#5 a5 f#5";
            const string cE = "e5 g5 b5 g5 e5 g5 b5 g5 e5 g5 b5 g5 e5 g5 b5 g5";
            const string cB = "d#5 f#5 a5 f#5 d#5 f#5 a5 f#5 d#5 f#5 a5 f#5 d#5 f#5 a5 f#5";
            const string cG = "d5 g5 b5 g5 d5 g5 b5 g5 d5 g5 b5 g5 d5 g5 b5 g5";
            const string cA = "c5 e5 a5 e5 c5 e5 a5 e5 c5 e5 a5 e5 c5 e5 a5 e5";
            s.Add("chip", I.Chip, J(
                "L1 .:16", ".:16", ".:16", ".:16", ".:16", ".:16", ".:16", ".:16",
                cC, cD, cE, cE, cC, cD, cB, cB,
                cE, cG, cA, cB,
                ".:16", ".:16", cE, cB), 0.58f, 0f, 0.2f, 0.1f, 0.9f, 0, 0.55f);

            const string sE = "[e4 g4 b4]:3 .:3 [e4 g4 b4]:2 .:8";
            s.Add("stabs", I.Brass, J(
                "[e4 g4 b4]:2 .:14", ".:16", "[d4 g4 b4]:2 .:14", ".:16",
                "[e4 g4 b4]:2 .:14", ".:16", "[e4 g4 c5]:2 .:14", "[d#4 f#4 b4]:3 .:3 [d#4 f#4 b4]:2 .:8",
                ".:16", ".:16", ".:16", ".:16", ".:16", ".:16", ".:16", ".:16",
                sE, "[d4 g4 b4]:3 .:3 [d4 g4 b4]:2 .:8", "[e4 a4 c5]:3 .:3 [e4 a4 c5]:2 .:8",
                "[d#4 f#4 b4]:3 .:3 [d#4 f#4 b4]:2 .:2 [d#4 f#4 b4]:2 .:4",
                "[e4 g4 b4]:2! .:14", ".:16", ".:16", "[d#4 f#4 a4]:2 .:2 [d#4 f#4 a4]:2 .:2 [d#4 f#4 b4]:2 .:6"),
                0.46f, -0.2f, 0.1f, 0.2f, 0.75f);

            s.Add("pad", I.Pad, J(
                ".:16", ".:16", ".:16", ".:16", ".:16", ".:16", ".:16", ".:16",
                "[e4 g4 c5]:16", "[f#4 a4 d5]:16", "[e4 g4 b4]:16", "[e4 g4 b4]:16",
                "[e4 g4 c5]:16", "[f#4 a4 d5]:16", "[d#4 f#4 b4]:16", "[d#4 f#4 a4]:16",
                ".:16", ".:16", ".:16", ".:16", ".:16", ".:16", ".:16", ".:16"), 0.45f, 0.15f, 0f, 0.25f, 0.95f);

            s.Add("toms", I.Tom, J(
                ".:16", ".:16", ".:16", ".:16", ".:16", ".:16", ".:16", ".:12 L1 b2 b2 g2 e2 L2",
                ".:16", ".:16", ".:16", ".:16", ".:16", ".:16", ".:16", ".:8 L1 b2 b2 b2 g2 g2 g2 e2 e2 L2",
                ".:16", ".:16", ".:16", ".:12 L1 b2 g2 e2 e2 L2",
                ".:6 e2:3 e2:5 g2:2", ".:6 e2:3 e2:3 g2:2 b2:2", ".:6 e2:3 e2:5 g2:2", ".:16"),
                0.55f, 0.25f, 0f, 0.18f, 1f, 12, 0.3f);

            const string k4 = "x...x...x...x.x.";
            s.Drum("kick", I.Kick, G(
                k4, k4, k4, k4, k4, k4, k4, "x...x...x...x...",
                "x...x...x...x...", "x...x...x...x...", "x...x...x...x...", "x...x...x...x.x.",
                "x...x...x...x...", "x...x...x...x...", "x...x...x...x...", "x.x.x.x.x...x...",
                k4, k4, k4, "x...x...x...x...",
                "x...............", "x.......x.......", "x...x...x...x...", "x.x.x.x.x.x.x.x."), 0.90f);
            const string sn = "....x.......x...";
            s.Drum("snare", I.Snare, G(
                sn, sn, sn, "....x.......x..x", sn, sn, sn, "....x.......x...",
                "....x.......x..x", sn, "....x.......x..x", sn, "....x.......x..x", sn, "....x.......x..x", "....x...x.x.....",
                sn, sn, sn, "....x.....x.....",
                "................", "............x...", "....x.......x...", "....x...x.x.xxxx"), 0.69f, 0.05f, 0f, 0.14f);
            s.Drum("clap", I.Clap, G(
                "................", "................", "................", "................",
                "................", "................", "................", "................",
                sn, sn, sn, sn, sn, sn, sn, sn,
                "................", "................", "................", "................",
                "................", "................", "................", "................"), 0.72f, -0.1f, 0f, 0.2f);
            const string h8 = "x.x.x.x.x.x.x.x.";
            const string h16 = "xoxoxoxoxoxoxoxo";
            s.Drum("hat", I.HatC, G(
                h8, h8, h8, h8, h8, h8, h8, h8,
                h16, h16, h16, h16, h16, h16, h16, h16,
                h8, h8, h8, h8,
                "................", "................", h8, h16), 0.30f, -0.3f);
            const string oh = "..x...x...x...x.";
            s.Drum("ohat", I.HatO, G(
                "................", "................", "................", "..............x.",
                "................", "................", "................", "..............x.",
                oh, oh, oh, oh, oh, oh, oh, "..x...x.........",
                "................", "................", "................", "..............x.",
                "................", "................", "................", "................"), 0.26f, 0.3f);
            s.Drum("crash", I.Crash, G(
                "x...............", "................", "................", "................",
                "x...............", "................", "................", "................",
                "x...............", "................", "................", "................",
                "x...............", "................", "................", "................",
                "x...............", "................", "................", "................",
                "x...............", "................", "................", "................"), 0.50f, 0.1f, 0f, 0.25f);
            return s;
        }

        // ================================================================== GENETICS
        // C dorian, 104 BPM, swung. 16 bars: A8 (alien wobble tune over a pitch-bending bass; Cm7 F7 ... Eb G7) -
        // B4 (call-and-response over F7 F7 Cm7 Cm7) - A'4 (tune again, stop-time break in the last bar).
        private static Song Genetics()
        {
            Song s = new Song
            {
                Id = "genetics", Bpm = 104, Bars = 16, Swing = 0.13f, Key = "C dorian (blue note F#, B over G7)",
                Scale = new[] { 0, 2, 3, 5, 7, 9, 10 }, Alt = new[] { 6, 11 }, Form = "A8 B4 A'4", DelaySteps = 3f,
                DelayFb = 0.36f, RevFb = 0.76f, Level = 0.15f
            };
            const string m1 = "c5:2' eb5:2' .:2 g5:1 f#5:1 g5:4 eb5:2 c5:2";
            const string m2 = "a4:2' c5:2' .:2 eb5:2 d5:4~ c5:4";
            s.Add("lead", I.Wobble, J(
                m1, m2, "c5:2' eb5:2' .:2 g5:1 f#5:1 g5:4 bb5:2 g5:2", "a5:6~ f5:2 eb5:4 c5:4",
                m1, "a4:2' c5:2' .:2 eb5:2 f5:4~ a5:4", "g5:4 eb5:4 bb4:4 eb5:4", "d5:4 b4:4 g4:4 .:2 g4:1 b4:1",
                ".:4 a4:2 c5:2 eb5:4~ c5:4", ".:4 a4:2 c5:2 f5:4~ eb5:4", "g5:6~ eb5:2 c5:4 bb4:4", "c5:8 .:8",
                m1, m2, "g5:4 eb5:4 d5:4 b4:4", "c5:4 .:12"), 0.74f, 0.05f, 0.26f, 0.2f, 0.86f);

            const string bC = "c2:3 c2:1 .:2 c3:2~ bb2:2 g2:2~ .:2 f2:1 f#2:1~";
            const string bF = "f2:3 f2:1 .:2 f3:2~ eb3:2 c3:2~ .:2 a2:1 bb2:1~";
            s.Add("bass", I.SlideBass, J(
                bC, bF, bC, bF,
                bC, bF, "eb2:3 eb2:1 .:2 eb3:2~ bb2:2 g2:2~ .:2 bb2:2", "g2:3 g2:1 .:2 g3:2~ f3:2 d3:2~ .:2 b2:2~",
                bF, bF, bC, bC,
                bC, bF, "eb2:3 eb2:1 eb3:2~ bb2:2 g2:3 g2:1 g3:2~ b2:2~", "c2:4 .:4 c3:2~ g2:2~ eb2:2~ c2:2~"),
                0.60f, 0f, 0f, 0.03f, 0.8f);

            const string sC = ".:2 [bb3 eb4 g4]:2' .:6 [bb3 eb4 g4]:2' .:2 [bb3 eb4 g4]:2'";
            const string sF = ".:2 [a3 c4 eb4]:2' .:6 [a3 c4 eb4]:2' .:2 [a3 c4 eb4]:2'";
            s.Add("organ", I.Organ, J(
                sC, sF, sC, sF,
                sC, sF, sC, ".:2 [b3 d4 f4]:2' .:6 [b3 d4 f4]:2' .:2 [b3 d4 f4]:2'",
                ".:4 [a3 c4 eb4]:4 .:4 [a3 c4 eb4]:4", ".:4 [a3 c4 eb4]:4 .:4 [a3 c4 eb4]:4",
                ".:4 [bb3 eb4 g4]:4 .:4 [bb3 eb4 g4]:4", ".:4 [bb3 eb4 g4]:4 .:8",
                sC, sF, ".:2 [bb3 eb4 g4]:2' .:6 [b3 d4 f4]:2' .:2 [b3 d4 f4]:2'", "[bb3 eb4 g4]:2' .:14"),
                0.30f, -0.3f, 0.08f, 0.2f, 0.8f);

            const string u1 = "c6 . . . . g5 . . . . . eb6 . c6 . .";
            const string u2 = ". . g5 . . . . . c6 . . . bb5 . . g5";
            s.Add("bubbles", I.Bubble, J(
                "L1 " + u1, u2, u1, u2, u1, u2, u1, ". . g5 . . . c6 . . . eb6 . g6 . . .",
                ".:16", ".:16", ".:16", ". . . . . . . . g5 . bb5 . c6 . eb6 .",
                u1, u2, u1, ". . . . c5 eb5 g5 . c6 . eb6 . g6 . . ."), 0.44f, 0.1f, 0.34f, 0.2f, 1f, 0, 0.6f);

            s.Add("glock", I.Glock, J(
                ".:16", ".:16", ".:16", ".:16", ".:16", ".:16", ".:16", ".:16",
                "c6:2 a5:2 .:12", "c6:2 a5:2 .:12", ".:16", ".:8 g5:2 eb5:2 c5:2 g4:2",
                ".:16", ".:16", ".:16", ".:4 [g5 c6]:4 .:8"), 0.48f, 0.35f, 0.3f, 0.3f);

            const string k = "x.....x...x.....";
            s.Drum("kick", I.Kick, G(
                k, k, k, k, k, k, k, "x.....x...x...x.",
                "x.......x.......", "x.......x.......", "x.......x.......", "x.......x.....x.",
                k, k, k, "x..............."), 0.66f);
            const string q = "....x.......x...";
            s.Drum("squelch", I.Squelch, G(
                q, q, q, q, q, q, q, "....x.....x.x.xx",
                "................", "................", "................", "............x.xx",
                q, q, q, "....x..........."), 0.68f, 0.1f, 0.05f, 0.16f);
            s.Drum("rim", I.Rim, G(
                "................", "................", "................", "................",
                "................", "................", "................", "................",
                q, q, q, "....x...........",
                "................", "................", "................", "................"), 0.50f, 0.2f, 0f, 0.2f);
            const string h = "x.xox.x.x.xox.x.";
            s.Drum("hat", I.HatC, G(
                "................", "................", h, h, h, h, h, h,
                "..x...x...x...x.", "..x...x...x...x.", "..x...x...x...x.", "..x...x...x...x.",
                h, h, h, "x.x............."), 0.22f, -0.3f);
            s.Drum("shaker", I.Shaker, G(
                "................", "................", "................", "................",
                "................", "................", "................", "................",
                "x.oxx.oxx.oxx.ox", "x.oxx.oxx.oxx.ox", "x.oxx.oxx.oxx.ox", "x.oxx.oxx.oxx.ox",
                "................", "................", "................", "................"), 0.23f, 0.35f);
            return s;
        }

        // ================================================================== EXTINCTION
        // D minor, 132 BPM, straight. 20 bars: intro4 (timpani 3-3-2, sirens, tolling bell) - A8 (the menu hook, now
        // fully minor, in octave brass) - B4 (rising Bb C Dm A with sirens) - A'4 (hook climax with bells).
        private static Song Extinction()
        {
            Song s = new Song
            {
                Id = "extinction", Bpm = 132, Bars = 20, Key = "D minor (leading-tone C#, G# neighbour)", Scale = DMinor,
                Alt = new[] { 1, 8 }, Form = "intro4 A8 B4 A'4", DelaySteps = 3f, DelayFb = 0.30f, RevSize = 1.15f,
                RevFb = 0.82f, Level = 0.165f
            };
            const string h1 = "d4' f4' a4' g#4' a4:4 d5 c5";
            const string h2 = "bb4:6 a4:2 g4:4 .:4";
            const string h2b = "bb4:6 a4:2 g4:4 f4 g4";
            const string h3 = "d4' f4' a4' g#4' a4:4 f5 e5";
            const string h4 = "c#5:4 e5 c#5 a4:6 .:2";
            const string h7 = "bb4:4 d5 bb4 a4:4 c#5 e5";
            string tune = J(
                ".:16", ".:16", ".:16", ".:16",
                h1, h2, h3, h4, h1, h2b, h7, "d5:10 .:6",
                "d5:8 f5:8", "e5:8 g5:8", "f5:8 a5:8", "e5:6 c#5:2 a4:8",
                h1, h2b, h7, "d5:8 .:8");
            s.Add("brass", I.Brass, tune, 1.0f, 0.12f, 0.12f, 0.24f, 0.86f);
            s.Add("brassLo", I.Brass, tune, 0.60f, -0.15f, 0.05f, 0.2f, 0.86f, -12);

            const string pD = "d2 d2 d3 d2 d2 d3 d2 d3";
            const string pG = "g2 g2 g3 g2 g2 g3 g2 g3";
            const string pA = "a2 a2 a3 a2 a2 a3 a2 c#3";
            const string pBA = "bb2 bb2 bb3 bb2 a2 a2 a3 a2";
            s.Add("bass", I.Bass, J(
                "d2:2 .:6 d2:2 .:2 d2:2 .:2", "d2:2 .:6 d2:2 .:2 d2:2 .:2", pD, pD,
                pD, pG, pD, pA, pD, pG, pBA, pD,
                "bb2 bb2 bb3 bb2 bb2 bb3 bb2 bb3", "c3 c3 c4 c3 c3 c4 c3 c4", pD, pA,
                pD, pG, pBA, "d2 d2 d3 d2 d2 d3 a2 c#3"), 0.76f, 0f, 0f, 0.03f, 0.75f);

            s.Add("siren", I.Siren, J(
                "a4:8 d5:8~", "a4:8~ d5:8~", "a4:8~ e5:8~", "a4:8~ f5:8~",
                ".:16", ".:16", ".:16", "a4:8 e5:8~", ".:16", ".:16", ".:16", "a4:8 d5:8~",
                "d5:8 f5:8~", "e5:8~ g5:8~", "f5:8~ a5:8~", "e5:16~",
                ".:16", ".:16", ".:16", "a4:8 d5:8~"), 0.50f, -0.35f, 0.25f, 0.4f, 1f);

            s.Add("pad", I.DarkPad, J(
                "[d3 a3 d4]:16", "[d3 a3 d4]:16", "[d3 a3 d4]:16", "[d3 a3 e4]:16",
                "[d3 a3 f4]:16", "[g3 bb3 d4]:16", "[d3 a3 f4]:16", "[a3 c#4 e4]:16",
                "[d3 a3 f4]:16", "[g3 bb3 d4]:16", "[bb3 d4 f4]:8 [a3 c#4 e4]:8", "[d3 a3 f4]:16",
                "[bb3 d4 f4]:16", "[c4 e4 g4]:16", "[d4 f4 a4]:16", "[a3 c#4 e4]:16",
                "[d3 a3 f4]:16", "[g3 bb3 d4]:16", "[bb3 d4 f4]:8 [a3 c#4 e4]:8", "[d3 a3 f4]:16"),
                0.42f, 0.05f, 0f, 0.3f, 0.97f);

            s.Add("bell", I.Bell, J(
                "d5:16", ".:16", "d5:16", ".:16",
                ".:16", ".:16", ".:16", ".:16", ".:16", ".:16", ".:16", "d5:16",
                ".:16", ".:16", ".:16", ".:16",
                "d5' f5' a5' g#5' a5:4 d6 c6", "bb5:6 a5:2 g5:4 f5 g5", "bb5:4 d6 bb5 a5:4 c#6 e6", "d6:8 .:8"),
                0.70f, 0.3f, 0.22f, 0.4f, 1f);

            const string tD = "d3:3 d3:3 a2:2 d3:3 d3:3 a2:2";
            const string tG = "g2:3 g2:3 d3:2 g2:3 g2:3 d3:2";
            const string tA = "a2:3 a2:3 e3:2 a2:3 a2:3 e3:2";
            const string tBA = "bb2:3 bb2:3 f3:2 a2:3 a2:3 e3:2";
            s.Add("timp", I.Timp, J(
                tD, tD, tD, tD,
                tD, tG, tD, tA, tD, tG, tBA, tD,
                "bb2:3 bb2:3 f3:2 bb2:3 bb2:3 f3:2", "c3:3 c3:3 g2:2 c3:3 c3:3 g2:2", tD, tA,
                tD, tG, tBA, "d3:3 d3:3 a2:2 d3:2 a2:2 d3:1 d3:1 a2:1 a2:1"), 0.52f, -0.1f, 0f, 0.3f, 1f);

            const string k4 = "x...x...x...x...";
            const string kB = "x..x..x.x..x..x.";
            s.Drum("kick", I.Kick, G(
                "x.......x.......", "x.......x.......", "x.......x.......", "x.......x...x...",
                k4, k4, k4, k4, k4, k4, k4, k4,
                kB, kB, kB, kB,
                k4, k4, k4, "x...x...x.x.x.x."), 0.98f);
            const string sn = "....x.......x...";
            s.Drum("snare", I.Snare, G(
                "................", "................", "................", "........x.x.xxxx",
                sn, sn, sn, "....x.......x.xx", sn, sn, sn, "....x.....x.xxxx",
                "....x.......x.xx", "....x.......x.xx", "....x.......x.xx", "x.x.x.x.xxxxxxxx",
                sn, sn, sn, "....x...x.x.xxxx"), 0.70f, 0.05f, 0f, 0.3f);
            const string h8 = "x.x.x.x.x.x.x.x.";
            s.Drum("hat", I.HatC, G(
                "................", "................", "................", "................",
                h8, h8, h8, h8, h8, h8, h8, h8,
                "................", "................", "................", "................",
                h8, h8, h8, h8), 0.29f, -0.3f);
            s.Drum("crash", I.Crash, G(
                "x...............", "................", "................", "................",
                "x...............", "................", "................", "................",
                "x...............", "................", "................", "................",
                "x...............", "................", "x...............", "................",
                "x...............", "................", "................", "................"), 0.55f, 0.1f, 0f, 0.3f);
            return s;
        }

        // ================================================================== STINGERS

        // Victory: the hook turned to D major as a brass fanfare, glock on top, timpani roll into a big D chord.
        private static Song Victory()
        {
            Song s = new Song
            {
                Id = "victory", Bpm = 138, Bars = 3, Loop = false, Tail = 1.2f, Key = "D major (G# neighbour)",
                Scale = DMajor, Alt = new[] { 8 }, Form = "hook (2 bars) + final chord", DelaySteps = 3f, DelayFb = 0.25f,
                RevFb = 0.80f, Level = 0.175f
            };
            string tune = J("d4' f#4' a4' g#4' a4:4 d5 c#5", "b4:6 a4:2 d5:4 f#5:4", "[a4 d5 f#5 a5]:16!");
            s.Add("brass", I.Brass, tune, 0.80f, 0.1f, 0.1f, 0.25f, 0.86f);
            s.Add("brassLo", I.Brass, J("d3' f#3' a3' g#3' a3:4 d4 c#4", "b3:6 a3:2 d4:4 f#4:4", "[d3 a3]:16!"), 0.46f, -0.15f,
                0.05f, 0.2f, 0.86f);
            s.Add("glock", I.Glock, J("d5' f#5' a5' g#5' a5:4 d6 c#6", "b5:6 a5:2 d6:4 f#6:4",
                "d6:2 a5:2 f#5:2 a5:2 d6:2 f#6:2 a6:4"), 0.60f, 0.3f, 0.25f, 0.3f, 1f, 0, 0.2f);
            s.Add("bass", I.Tuba, J("d2:4 a2:4 d2:4 a2:4", "g2:4 d3:4 a2:4 a2:2 c#3:2", "d3:16"), 0.60f, 0f, 0f, 0.05f, 0.7f);
            s.Add("timp", I.Timp, J("d3:4 a2:4 d3:4 a2:2 a2:2", "d3:4 a2:4 L1 a2? a2? a2 a2 a2 a2 a2! a2!", "d3:16!"),
                0.45f, -0.1f, 0f, 0.3f, 1f);
            s.Drum("snare", I.Snare, G("....x.......x...", "....x...ooxxxxXX", "X..............."), 0.55f, 0.05f, 0f, 0.25f);
            s.Drum("kick", I.Kick, G("x.......x.......", "x.......x.......", "X..............."), 0.75f);
            s.Drum("crash", I.Crash, G("x...............", "................", "X..............."), 0.30f, 0.1f, 0f, 0.3f);
            return s;
        }

        // Defeat: three plucky hook notes, then a deflating chromatic trombone slide over parallel major chords,
        // sagging into a long wah-wah fall, a thud, and one apologetic "tock".
        private static Song Defeat()
        {
            Song s = new Song
            {
                Id = "defeat", Bpm = 126, Bars = 3, Loop = false, Tail = 0.3f, Key = "D minor (chromatic descent E-Eb-D-Bb)",
                Scale = DMinor, Alt = new[] { 8, 3, 6, 11 }, Form = "hook pickup + chromatic sag", DelaySteps = 4f,
                DelayFb = 0.2f, RevFb = 0.78f, Level = 0.16f
            };
            s.Add("trombone", I.Trombone, "d4:2' f4:2' a4:2' g#4:6~ g4:6~ f#4:6~ .:24 |", 0.85f, 0.05f, 0.08f, 0.22f, 0.92f);
            s.Add("fall", I.TromFall, ".:24 f4:13 .:11 |", 0.85f, 0.05f, 0.08f, 0.22f, 1f);
            s.Add("tuba", I.Tuba, ".:6 [e3 b3]:4 .:2 [eb3 bb3]:4 .:2 [d3 a3]:4 .:2 [bb2 f3]:10 .:14 |", 0.62f, -0.1f, 0f,
                0.12f, 0.8f);
            s.Add("pizz", I.Pizz, "[d5 a4]:2 .:2 [d5 a4]:2 .:42 |", 0.4f, -0.3f, 0f, 0.2f);
            s.Add("thud", I.Timp, ".:39 d3:9 |", 0.7f, 0f, 0f, 0.3f, 1f);
            s.Add("tock", I.Wood, ".:43 d6:5 |", 0.45f, 0.3f, 0f, 0.3f, 1f);
            s.Drum("brush", I.Brush, "......x.....x.....x.....x.......................|", 0.4f, 0.1f, 0f, 0.2f);
            return s;
        }

        // Discovery: rising glockenspiel shimmer over a swelling pad, the hook's first three notes (in D major) on
        // top, resolving to a bright Dadd9.
        private static Song Discovery()
        {
            Song s = new Song
            {
                Id = "discovery", Bpm = 112, Bars = 2, Loop = false, Tail = 1.6f, Key = "D major", Scale = DMajor,
                Alt = new int[0], Form = "rising shimmer (1 bar) + hook quote and chord", DelaySteps = 3f, DelayFb = 0.42f,
                RevSize = 1.2f, RevFb = 0.86f, Level = 0.16f
            };
            s.Add("shimmer", I.Glock, J("L1 d4 a4 d5 e5 f#5 a5 d5 e5 f#5 a5 d6 e6 a5 d6 e6 f#6",
                "d6:2! f#6:2! a6:4! [d6 f#6 a6]:8!"), 0.55f, 0f, 0.34f, 0.4f, 1f, 0, 0.45f);
            s.Add("chimes", I.Glock, ".:24 L1 a6? e6? f#6? a6? d6? f#6? e6? a6? |", 0.30f, 0.2f, 0.5f, 0.5f, 1f, 0, 0.7f);
            s.Add("bell", I.Bell, ".:24 [d5 a5]:8 |", 0.40f, -0.2f, 0.2f, 0.45f, 1f);
            s.Add("pad", I.Pad, J("[d4 f#4 a4]:16", "[d4 f#4 a4 e5]:16"), 0.50f, 0f, 0f, 0.4f, 1f);
            s.Add("gliss", I.Whistle, J("d5:8 a5:8~", "d6:8~ .:8"), 0.22f, -0.25f, 0.3f, 0.5f, 1f);
            s.Add("bass", I.SoftSine, J("d3:16", "d3:8 a3:8"), 0.70f, 0f, 0f, 0.1f, 1f);
            s.Add("air", I.Wind, "e5:20 .:12 |", 0.22f, 0f, 0f, 0.3f, 1f);
            s.Drum("crash", I.Crash, G("................", "........x......."), 0.16f, 0.1f, 0f, 0.4f);
            return s;
        }
    }
}
