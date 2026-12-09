using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Area69.Synth;
using NUnit.Framework;

namespace Area69.Tests
{
    /// <summary>
    /// Health checks for the procedural audio library (Area69.Synth). Everything the game can ask for is rendered
    /// and measured: format, length, level, DC, clicks at the ends, determinism, loop seams and render time.
    /// Uses the public API only, so it runs unchanged in Unity's Test Runner and in a plain 'dotnet test' project.
    /// </summary>
    [TestFixture]
    public class SynthTests
    {
        private const int SR = 32000;

        private static readonly string[] RequiredSfx =
        {
            // UI
            "ui_tap", "ui_back", "ui_open", "ui_close", "ui_tab", "ui_toggle", "ui_error", "ui_confirm", "ui_stamp",
            "typewriter", "paper", "notify",
            // economy
            "collect", "collect_big", "coin", "reward", "levelup", "daily", "purchase", "achievement",
            // facility
            "build_start", "build_done", "upgrade_done", "dig", "door", "machine", "footstep", "repair", "craft_done",
            "research_done", "alarm", "warning", "power_down", "power_up",
            // genetics
            "mutate_start", "bubble", "incubate", "mutate_reveal", "rare_reveal", "hatch", "stabilise_hit",
            "stabilise_miss", "capture_ok", "capture_fail", "breach",
            // expeditions
            "expedition_send", "expedition_return", "radio", "loot",
            // combat
            "hit", "crit", "miss", "shot", "laser", "zap", "boom", "scream", "honk", "sneeze", "squelch", "stamp",
            "clank", "beep", "whoosh", "pop", "gulp", "psi", "bass", "puff", "engine", "drone", "fanfare", "heal",
            "shield", "victory_hit", "defeat_thud", "turn",
            // DAVE
            "dave_on", "dave_off"
        };

        private static readonly string[] RequiredMusic =
        {
            "menu", "facility", "research", "wasteland", "combat", "genetics", "extinction", "victory", "defeat",
            "discovery"
        };

        private static readonly string[] Loops =
        {
            "menu", "facility", "research", "wasteland", "combat", "genetics", "extinction"
        };

        private static readonly string[] Stingers = { "victory", "defeat", "discovery" };

        private static readonly string[] Timbres =
        {
            "squeak", "growl", "gurgle", "honk", "chirp", "drone", "scream", "buzz"
        };

        // Sources for the parameterised tests. (Static data, so NUnit can enumerate them without rendering anything.)
        public static IEnumerable<string> SfxIds() { return RequiredSfx; }
        public static IEnumerable<string> MusicIds() { return RequiredMusic; }
        public static IEnumerable<string> LoopIds() { return Loops; }
        public static IEnumerable<string> StingerIds() { return Stingers; }
        public static IEnumerable<string> TimbreIds() { return Timbres; }

        // Music is the only expensive thing here (a few hundred ms per track), so each track is rendered once and
        // shared between tests. Tests never modify a cached clip.
        private static readonly Dictionary<string, PcmClip> MusicCache = new Dictionary<string, PcmClip>();
        private static readonly object CacheLock = new object();

        private static PcmClip Music(string id)
        {
            lock (CacheLock)
            {
                PcmClip c;
                if (!MusicCache.TryGetValue(id, out c))
                {
                    c = MusicBank.Render(id);
                    MusicCache[id] = c;
                }
                return c;
            }
        }

        // ------------------------------------------------------------------ measurements

        private struct Stats
        {
            public double Peak, Rms, Mean;
            public bool Finite;
        }

        private static Stats Measure(float[] s)
        {
            Stats st = new Stats { Finite = true };
            double sum = 0, sq = 0, peak = 0;
            for (int i = 0; i < s.Length; i++)
            {
                float x = s[i];
                if (float.IsNaN(x) || float.IsInfinity(x))
                {
                    st.Finite = false;
                    continue;
                }
                sum += x;
                sq += (double)x * x;
                double a = Math.Abs(x);
                if (a > peak) peak = a;
            }
            int n = Math.Max(1, s.Length);
            st.Peak = peak;
            st.Rms = Math.Sqrt(sq / n);
            st.Mean = sum / n;
            return st;
        }

        /// <summary>The checks every clip must pass, whatever it is.</summary>
        private static void CheckClip(PcmClip c, string what, int channels, double minSeconds, double maxSeconds,
            double rmsFloor)
        {
            Assert.IsNotNull(c, what + ": clip is null");
            Assert.IsNotNull(c.Samples, what + ": samples are null");
            Assert.AreEqual(SR, c.SampleRate, what + ": sample rate");
            Assert.AreEqual(channels, c.Channels, what + ": channel count");
            Assert.AreEqual(0, c.Samples.Length % channels, what + ": sample count is not a whole number of frames");
            Assert.IsFalse(string.IsNullOrEmpty(c.Id), what + ": clip has no id");
            double seconds = c.Samples.Length / (double)(channels * SR);
            Assert.AreEqual(seconds, c.Seconds, 1e-3, what + ": Seconds property");
            Assert.That(seconds, Is.GreaterThanOrEqualTo(minSeconds), what + ": too short");
            Assert.That(seconds, Is.LessThanOrEqualTo(maxSeconds), what + ": too long");
            Stats st = Measure(c.Samples);
            Assert.IsTrue(st.Finite, what + ": contains NaN or Infinity");
            Assert.That(st.Peak, Is.LessThanOrEqualTo(0.96), what + ": peak too hot");
            Assert.That(st.Rms, Is.GreaterThan(rmsFloor), what + ": too quiet / silent");
            Assert.That(Math.Abs(st.Mean), Is.LessThan(0.01), what + ": DC offset");
        }

        /// <summary>One-shots must start and end at (almost) zero so they never click.</summary>
        private static void CheckEnds(PcmClip c, string what)
        {
            int ch = c.Channels;
            int n = c.Samples.Length;
            for (int k = 0; k < ch; k++)
            {
                Assert.That(Math.Abs(c.Samples[k]), Is.LessThan(0.02), what + ": first sample is not near zero");
                Assert.That(Math.Abs(c.Samples[n - ch + k]), Is.LessThan(0.02), what + ": last sample is not near zero");
            }
        }

        private static void AssertSame(PcmClip a, PcmClip b, string what)
        {
            Assert.AreEqual(a.Samples.Length, b.Samples.Length, what + ": lengths differ between renders");
            Assert.AreEqual(a.Channels, b.Channels, what + ": channels differ between renders");
            for (int i = 0; i < a.Samples.Length; i++)
            {
                // exact comparison on purpose: renders must be bit-identical
                if (a.Samples[i] != b.Samples[i])
                    Assert.Fail(what + ": renders differ at sample " + i + " (" + a.Samples[i] + " vs " + b.Samples[i] + ")");
            }
        }

        private static bool Same(float[] a, float[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        // ------------------------------------------------------------------ SFX

        [Test]
        public void Sfx_BankListsEveryRequiredId()
        {
            HashSet<string> have = new HashSet<string>(SfxBank.Ids);
            Assert.AreEqual(SfxBank.Ids.Length, have.Count, "SfxBank.Ids contains duplicates");
            foreach (string id in RequiredSfx) Assert.IsTrue(have.Contains(id), "SfxBank is missing '" + id + "'");
            Assert.AreEqual(79, new HashSet<string>(RequiredSfx).Count, "the required list itself should have 79 ids");
        }

        [Test]
        public void Sfx_EveryIdInTheBankRenders()
        {
            // Catches ids that were added to the bank later but not to the list above.
            foreach (string id in SfxBank.Ids)
            {
                for (int v = 0; v < SfxBank.Variants(id); v++)
                {
                    PcmClip c = SfxBank.Render(id, v);
                    CheckClip(c, id + " v" + v, 1, 0.03, 3.0, 0.02);
                    CheckEnds(c, id + " v" + v);
                }
            }
        }

        [TestCaseSource(nameof(SfxIds))]
        public void Sfx_IsWellFormed(string id)
        {
            int variants = SfxBank.Variants(id);
            Assert.That(variants, Is.InRange(1, 4), id + ": variant count");
            float gain = SfxBank.Gain(id);
            Assert.That(gain, Is.GreaterThan(0.05f).And.LessThanOrEqualTo(1f), id + ": gain");
            for (int v = 0; v < variants; v++)
            {
                string what = id + " v" + v;
                PcmClip c = SfxBank.Render(id, v);
                CheckClip(c, what, 1, 0.03, 3.0, 0.02);
                Assert.AreEqual(id, c.Id, what + ": id");
                Assert.IsFalse(c.Loop, what + ": sound effects are one-shots");
                CheckEnds(c, what);
                AssertSame(c, SfxBank.Render(id, v), what);
            }
        }

        [TestCaseSource(nameof(SfxIds))]
        public void Sfx_VariantsAreDifferentAndWrap(string id)
        {
            int variants = SfxBank.Variants(id);
            PcmClip first = SfxBank.Render(id, 0);
            for (int v = 1; v < variants; v++)
                Assert.IsFalse(Same(first.Samples, SfxBank.Render(id, v).Samples), id + ": variant " + v + " equals variant 0");
            AssertSame(first, SfxBank.Render(id, variants), id + " (variant wraps upwards)");
            AssertSame(SfxBank.Render(id, variants - 1), SfxBank.Render(id, -1), id + " (variant wraps downwards)");
            AssertSame(first, SfxBank.Render(id), id + " (default variant)");
        }

        [Test]
        public void Sfx_SpecialCases()
        {
            Assert.AreEqual(4, SfxBank.Variants("bubble"), "bubble should have 4 variants");
            Assert.That(SfxBank.Render("rare_reveal").Seconds, Is.InRange(2.0f, 2.5f), "rare_reveal is the ~2.2 s jackpot");
            Assert.That(SfxBank.Render("ui_tap").Seconds, Is.LessThan(0.15f), "ui_tap must stay tiny");
            // the constant, heard-all-day sounds must sit below the big moments
            Assert.That(SfxBank.Gain("ui_tap"), Is.LessThan(SfxBank.Gain("rare_reveal")));
            Assert.That(SfxBank.Gain("footstep"), Is.LessThan(SfxBank.Gain("hit")));
            Assert.That(SfxBank.Gain("typewriter"), Is.LessThan(SfxBank.Gain("build_done")));
        }

        [Test]
        public void Sfx_UnknownIdsFallBackAndNeverThrow()
        {
            PcmClip tap = SfxBank.Render("ui_tap");
            string[] bad = { "definitely_not_a_sound", "", null, "UI_TAP", " hit " };
            foreach (string id in bad)
            {
                PcmClip c = null;
                Assert.DoesNotThrow(() => c = SfxBank.Render(id), "Render threw for '" + id + "'");
                Assert.DoesNotThrow(() => SfxBank.Render(id, 3), "Render threw for '" + id + "' variant 3");
                Assert.DoesNotThrow(() => SfxBank.Render(id, -7), "Render threw for '" + id + "' variant -7");
                AssertSame(tap, c, "unknown id '" + id + "' should render ui_tap");
                Assert.AreEqual(SfxBank.Variants("ui_tap"), SfxBank.Variants(id));
                Assert.AreEqual(SfxBank.Gain("ui_tap"), SfxBank.Gain(id));
            }
            Assert.DoesNotThrow(() => SfxBank.Render("hit", int.MaxValue));
            Assert.DoesNotThrow(() => SfxBank.Render("hit", int.MinValue));
        }

        // ------------------------------------------------------------------ music

        [Test]
        public void Music_BankListsEveryRequiredId()
        {
            HashSet<string> have = new HashSet<string>(MusicBank.Ids);
            Assert.AreEqual(MusicBank.Ids.Length, have.Count, "MusicBank.Ids contains duplicates");
            foreach (string id in RequiredMusic) Assert.IsTrue(have.Contains(id), "MusicBank is missing '" + id + "'");
        }

        [TestCaseSource(nameof(LoopIds))]
        public void Music_LoopIsWellFormed(string id)
        {
            PcmClip c = Music(id);
            CheckClip(c, id, 2, 24.0, 40.0, 0.08);
            Assert.AreEqual(id, c.Id);
            Assert.IsTrue(c.Loop, id + ": should be flagged as a loop");
        }

        [TestCaseSource(nameof(StingerIds))]
        public void Music_StingerIsWellFormed(string id)
        {
            PcmClip c = Music(id);
            CheckClip(c, id, 2, 3.0, 7.0, 0.08);
            Assert.AreEqual(id, c.Id);
            Assert.IsFalse(c.Loop, id + ": stingers are one-shots");
            CheckEnds(c, id);
        }

        [TestCaseSource(nameof(MusicIds))]
        public void Music_IsDeterministic(string id)
        {
            AssertSame(Music(id), MusicBank.Render(id), id);
        }

        [TestCaseSource(nameof(MusicIds))]
        public void Music_UsesBothChannels(string id)
        {
            // Real stereo (pans, ping-pong delay, reverb), but never one-sided.
            float[] s = Music(id).Samples;
            double l = 0, r = 0, diff = 0;
            for (int i = 0; i < s.Length; i += 2)
            {
                l += (double)s[i] * s[i];
                r += (double)s[i + 1] * s[i + 1];
                double d = s[i] - s[i + 1];
                diff += d * d;
            }
            Assert.That(diff, Is.GreaterThan(1e-4 * (l + r)), id + ": left and right are identical (mono)");
            double balanceDb = 10.0 * Math.Log10(l / r);
            Assert.That(Math.Abs(balanceDb), Is.LessThan(3.0), id + ": stereo balance is lopsided");
        }

        /// <summary>
        /// A loop is seamless when stepping from its last frame back to its first is an ordinary step for that piece of
        /// audio. The rule: the wrap-around jump must be no more than twice the median frame-to-frame jump of the 4096
        /// frames around the seam - or, where a busy passage (a plucked echo, a hi-hat) happens to straddle the seam and
        /// individual steps there legitimately vary a lot, at least no bigger than the 95th percentile of those steps.
        /// A loop whose tail was cut or faded instead of wrapped fails this by an order of magnitude.
        /// </summary>
        [TestCaseSource(nameof(LoopIds))]
        public void Music_LoopIsSeamless(string id)
        {
            PcmClip c = Music(id);
            float[] s = c.Samples;
            int frames = s.Length / 2;
            const int W = 2048;
            Assert.That(frames, Is.GreaterThan(4 * W));
            for (int ch = 0; ch < 2; ch++)
            {
                double seam = Math.Abs(s[ch] - s[(frames - 1) * 2 + ch]);
                List<double> jumps = new List<double>(2 * W);
                for (int i = frames - W; i < frames - 1; i++) jumps.Add(Math.Abs(s[(i + 1) * 2 + ch] - s[i * 2 + ch]));
                for (int i = 0; i < W - 1; i++) jumps.Add(Math.Abs(s[(i + 1) * 2 + ch] - s[i * 2 + ch]));
                jumps.Sort();
                double median = jumps[jumps.Count / 2];
                double p95 = jumps[(int)(jumps.Count * 0.95)];
                double limit = Math.Max(2.0 * median, p95);
                Assert.That(seam, Is.LessThanOrEqualTo(limit),
                    id + " ch" + ch + ": seam jump " + seam.ToString("F5") + " vs median " + median.ToString("F5") +
                    ", p95 " + p95.ToString("F5"));

                // and the music must actually be playing on both sides of the seam (not faded out to hide a cut)
                double head = 0, tail = 0;
                for (int i = 0; i < W; i++)
                {
                    head += (double)s[i * 2 + ch] * s[i * 2 + ch];
                    double t = s[(frames - 1 - i) * 2 + ch];
                    tail += t * t;
                }
                Assert.That(Math.Sqrt(tail / W), Is.GreaterThan(0.002), id + " ch" + ch + ": the loop ends in silence");
                Assert.That(Math.Sqrt(head / W), Is.GreaterThan(0.002), id + " ch" + ch + ": the loop starts in silence");
            }
        }

        [Test]
        public void Music_TracksAreLevelMatched()
        {
            double lo = double.MaxValue, hi = double.MinValue;
            foreach (string id in RequiredMusic)
            {
                double db = 20.0 * Math.Log10(Measure(Music(id).Samples).Rms);
                if (db < lo) lo = db;
                if (db > hi) hi = db;
            }
            Assert.That(hi - lo, Is.LessThan(3.5), "music RMS should be within ~3 dB across tracks");
        }

        [Test]
        public void Music_TemposMatchTheBrief()
        {
            Assert.That(MusicBank.Bpm("menu"), Is.InRange(94, 106));
            Assert.That(MusicBank.Bpm("facility"), Is.InRange(86, 98));
            Assert.That(MusicBank.Bpm("research"), Is.InRange(78, 90));
            Assert.That(MusicBank.Bpm("wasteland"), Is.InRange(70, 82));
            Assert.That(MusicBank.Bpm("combat"), Is.InRange(140, 156));
            Assert.That(MusicBank.Bpm("genetics"), Is.InRange(98, 110));
            Assert.That(MusicBank.Bpm("extinction"), Is.InRange(124, 140));
            foreach (string id in RequiredMusic) Assert.That(MusicBank.Bpm(id), Is.InRange(40, 240), id);
        }

        [Test]
        public void Music_LoopsAreAWholeNumberOfBars()
        {
            // 4/4 throughout: the loop length must be a whole number of bars at the reported tempo, so the game can
            // schedule stingers and crossfades on the beat.
            foreach (string id in Loops)
            {
                double bars = Music(id).Seconds * MusicBank.Bpm(id) / 240.0;
                Assert.AreEqual(Math.Round(bars), bars, 0.01, id + ": " + bars + " bars");
                Assert.That(Math.Round(bars), Is.GreaterThanOrEqualTo(8), id);
            }
        }

        [Test]
        public void Music_UnknownIdsFallBackAndNeverThrow()
        {
            PcmClip c = null;
            Assert.DoesNotThrow(() => c = MusicBank.Render("elevator_jazz"));
            AssertSame(Music("menu"), c, "unknown music id should render the menu theme");
            Assert.DoesNotThrow(() => MusicBank.Render(null));
            Assert.DoesNotThrow(() => MusicBank.Render(""));
            Assert.AreEqual(MusicBank.Bpm("menu"), MusicBank.Bpm("elevator_jazz"));
            Assert.DoesNotThrow(() => MusicBank.Bpm(null));
        }

        // ------------------------------------------------------------------ voices

        [Test]
        public void Dave_SpeaksLinesOfAllShapes()
        {
            string[] lines =
            {
                "Good morning, Overseer. Nothing is on fire. Yet.",
                "Have you tried not doing that?",
                "Containment breach in sector seven! Again!",
                "No.",
                "Specimen 42 has escaped. I would say I told you so, but I have told you 17 times."
            };
            foreach (string line in lines)
            {
                PcmClip c = VoiceSynth.Dave(line);
                CheckClip(c, "dave '" + line + "'", 1, 0.08, 4.05, 0.04);
                CheckEnds(c, "dave '" + line + "'");
                Assert.IsFalse(c.Loop);
                AssertSame(c, VoiceSynth.Dave(line), "dave '" + line + "'");
            }
            // longer text => longer line; different text => different audio
            Assert.That(VoiceSynth.Dave(lines[0]).Seconds, Is.GreaterThan(VoiceSynth.Dave("No.").Seconds));
            Assert.IsFalse(Same(VoiceSynth.Dave("Yes.").Samples, VoiceSynth.Dave("No.").Samples));
        }

        [Test]
        public void Dave_RespectsMaxSeconds()
        {
            const string essay =
                "I have reviewed the incident report, the follow-up report, and the report about the reports. " +
                "My conclusion is that everyone involved should be mildly ashamed, including the furniture. " +
                "Furthermore, the biscuits are missing, and I have my suspicions.";
            PcmClip shortClip = VoiceSynth.Dave(essay, 1.5f);
            CheckClip(shortClip, "dave capped", 1, 0.3, 1.55, 0.04);
            CheckEnds(shortClip, "dave capped");
            PcmClip longClip = VoiceSynth.Dave(essay, 8f);
            CheckClip(longClip, "dave long", 1, 1.5, 8.05, 0.04);
            Assert.That(longClip.Seconds, Is.GreaterThan(shortClip.Seconds));
            Assert.That(VoiceSynth.Dave(essay).Seconds, Is.LessThanOrEqualTo(4.05f), "default cap is 4 s");
        }

        [Test]
        public void Dave_SurvivesOddInput()
        {
            string[] odd = { null, "", "   ", "...", "?!", "12345", "zzzzzzzz", "éè 你好 \t\n", "A" };
            foreach (string text in odd)
            {
                PcmClip c = null;
                Assert.DoesNotThrow(() => c = VoiceSynth.Dave(text), "Dave threw for odd input");
                Assert.IsNotNull(c);
                Assert.IsNotNull(c.Samples);
                Assert.AreEqual(SR, c.SampleRate);
                Assert.AreEqual(1, c.Channels);
                Stats st = Measure(c.Samples);
                Assert.IsTrue(st.Finite);
                Assert.That(st.Peak, Is.LessThanOrEqualTo(0.96));
            }
            Assert.DoesNotThrow(() => VoiceSynth.Dave("Hello.", 0f));
            Assert.DoesNotThrow(() => VoiceSynth.Dave("Hello.", -3f));
            Assert.DoesNotThrow(() => VoiceSynth.Dave("Hello.", float.NaN));
            Assert.DoesNotThrow(() => VoiceSynth.Dave("Hello.", 1e9f));
        }

        [TestCaseSource(nameof(TimbreIds))]
        public void Alien_TimbreIsWellFormed(string timbre)
        {
            float[] pitches = { 0.6f, 1f, 1.8f };
            float[] moods = { -1f, 0f, 1f };
            for (int i = 0; i < pitches.Length; i++)
            {
                string what = "alien " + timbre + " pitch " + pitches[i] + " mood " + moods[i];
                PcmClip c = VoiceSynth.Alien(4242u + (uint)i, 5 + i, pitches[i], timbre, moods[i]);
                CheckClip(c, what, 1, 0.15, 10.0, 0.04);
                CheckEnds(c, what);
                Assert.IsFalse(c.Loop);
                AssertSame(c, VoiceSynth.Alien(4242u + (uint)i, 5 + i, pitches[i], timbre, moods[i]), what);
            }
            // a different creature (seed) says something different; so does a different mood
            float[] a = VoiceSynth.Alien(1u, 5, 1f, timbre).Samples;
            Assert.IsFalse(Same(a, VoiceSynth.Alien(2u, 5, 1f, timbre).Samples), timbre + ": seed has no effect");
            Assert.IsFalse(Same(a, VoiceSynth.Alien(1u, 5, 1f, timbre, -1f).Samples), timbre + ": mood has no effect");
            Assert.IsFalse(Same(a, VoiceSynth.Alien(1u, 5, 1.5f, timbre).Samples), timbre + ": pitch has no effect");
        }

        [Test]
        public void Alien_SurvivesOddInput()
        {
            Assert.DoesNotThrow(() => VoiceSynth.Alien(0u, 0, 1f, "squeak"));
            Assert.DoesNotThrow(() => VoiceSynth.Alien(0u, -5, 1f, "growl"));
            Assert.DoesNotThrow(() => VoiceSynth.Alien(uint.MaxValue, 1000, 1f, "drone"));
            Assert.DoesNotThrow(() => VoiceSynth.Alien(7u, 4, 0f, "honk"));
            Assert.DoesNotThrow(() => VoiceSynth.Alien(7u, 4, 99f, "chirp"));
            Assert.DoesNotThrow(() => VoiceSynth.Alien(7u, 4, float.NaN, "buzz", float.NaN));
            Assert.DoesNotThrow(() => VoiceSynth.Alien(7u, 4, 1f, null));
            Assert.DoesNotThrow(() => VoiceSynth.Alien(7u, 4, 1f, "kazoo", 5f));
            PcmClip longest = VoiceSynth.Alien(uint.MaxValue, 1000, 0.5f, "drone", -1f);
            CheckClip(longest, "alien longest", 1, 0.15, 10.05, 0.04);
            PcmClip unknown = VoiceSynth.Alien(7u, 4, 1f, "kazoo");
            CheckClip(unknown, "alien unknown timbre", 1, 0.1, 10.0, 0.04);
        }

        [Test]
        public void Robot_IsWellFormed()
        {
            uint[] seeds = { 7u, 99u, 1234u };
            int[] syllables = { 8, 12, 6 };
            float[] pitches = { 1f, 0.7f, 1.6f };
            for (int i = 0; i < seeds.Length; i++)
            {
                string what = "robot " + seeds[i];
                PcmClip c = VoiceSynth.Robot(seeds[i], syllables[i], pitches[i]);
                CheckClip(c, what, 1, 0.15, 6.0, 0.04);
                CheckEnds(c, what);
                Assert.IsFalse(c.Loop);
                AssertSame(c, VoiceSynth.Robot(seeds[i], syllables[i], pitches[i]), what);
            }
            Assert.IsFalse(Same(VoiceSynth.Robot(1u, 6).Samples, VoiceSynth.Robot(2u, 6).Samples));
            Assert.That(VoiceSynth.Robot(1u, 12).Seconds, Is.GreaterThan(VoiceSynth.Robot(1u, 3).Seconds));
            Assert.DoesNotThrow(() => VoiceSynth.Robot(0u, 0));
            Assert.DoesNotThrow(() => VoiceSynth.Robot(0u, -1, -1f));
            Assert.DoesNotThrow(() => VoiceSynth.Robot(5u, 100000, float.NaN));
        }

        // ------------------------------------------------------------------ WAV

        private static int Le32(byte[] b, int at)
        {
            return b[at] | (b[at + 1] << 8) | (b[at + 2] << 16) | (b[at + 3] << 24);
        }

        private static int Le16(byte[] b, int at)
        {
            return b[at] | (b[at + 1] << 8);
        }

        private static string Tag(byte[] b, int at)
        {
            return new string(new[] { (char)b[at], (char)b[at + 1], (char)b[at + 2], (char)b[at + 3] });
        }

        private static void CheckWav(PcmClip c, string what)
        {
            byte[] w = Wav.Encode(c);
            int n = c.Samples.Length;
            Assert.AreEqual(44 + n * 2, w.Length, what + ": file size");
            Assert.AreEqual("RIFF", Tag(w, 0), what);
            Assert.AreEqual(36 + n * 2, Le32(w, 4), what + ": RIFF chunk size");
            Assert.AreEqual("WAVE", Tag(w, 8), what);
            Assert.AreEqual("fmt ", Tag(w, 12), what);
            Assert.AreEqual(16, Le32(w, 16), what + ": fmt chunk size");
            Assert.AreEqual(1, Le16(w, 20), what + ": format tag (PCM)");
            Assert.AreEqual(c.Channels, Le16(w, 22), what + ": channels");
            Assert.AreEqual(c.SampleRate, Le32(w, 24), what + ": sample rate");
            Assert.AreEqual(c.SampleRate * c.Channels * 2, Le32(w, 28), what + ": byte rate");
            Assert.AreEqual(c.Channels * 2, Le16(w, 32), what + ": block align");
            Assert.AreEqual(16, Le16(w, 34), what + ": bits per sample");
            Assert.AreEqual("data", Tag(w, 36), what);
            Assert.AreEqual(n * 2, Le32(w, 40), what + ": data chunk size");
            int step = Math.Max(1, n / 997);
            for (int i = 0; i < n; i += step)
            {
                short v = (short)Le16(w, 44 + i * 2);
                Assert.AreEqual(c.Samples[i], v / 32767f, 1.01f / 32767f, what + ": sample " + i + " does not round-trip");
            }
        }

        [Test]
        public void Wav_EncodesValidRiff()
        {
            CheckWav(SfxBank.Render("ui_tap"), "ui_tap");
            CheckWav(SfxBank.Render("rare_reveal"), "rare_reveal");
            CheckWav(Music("victory"), "victory");
            CheckWav(VoiceSynth.Dave("Testing. One, two."), "dave");
        }

        [Test]
        public void Wav_ClampsAndSurvivesBadClips()
        {
            PcmClip c = new PcmClip
            {
                Id = "t", SampleRate = SR, Channels = 1,
                Samples = new[] { 0f, 1f, -1f, 2f, -2f, float.NaN, 0.5f, float.PositiveInfinity, float.NegativeInfinity }
            };
            byte[] w = Wav.Encode(c);
            Assert.AreEqual(44 + 9 * 2, w.Length);
            short[] expect = { 0, 32767, -32767, 32767, -32767, 0, 16384, 32767, -32767 };
            for (int i = 0; i < expect.Length; i++)
                Assert.AreEqual(expect[i], (short)Le16(w, 44 + i * 2), 1, "sample " + i);

            Assert.DoesNotThrow(() => Wav.Encode(null));
            Assert.AreEqual(44, Wav.Encode(null).Length);
            Assert.AreEqual(44, Wav.Encode(new PcmClip()).Length);
            Assert.AreEqual(44, Wav.Encode(new PcmClip { Samples = new float[0], SampleRate = SR, Channels = 2 }).Length);
        }

        [Test]
        public void PcmClip_ReportsSeconds()
        {
            Assert.AreEqual(1f, new PcmClip { Samples = new float[SR], SampleRate = SR, Channels = 1 }.Seconds, 1e-6f);
            Assert.AreEqual(0.5f, new PcmClip { Samples = new float[SR], SampleRate = SR, Channels = 2 }.Seconds, 1e-6f);
            Assert.AreEqual(0f, new PcmClip().Seconds, 1e-6f);
        }

        // ------------------------------------------------------------------ threads

        [Test]
        public void Rendering_IsThreadSafe()
        {
            // The game renders on a worker thread while the main thread may render a late SFX. Everything rendered in
            // parallel must be bit-identical to the same thing rendered alone.
            string[] ids = SfxBank.Ids;
            PcmClip[] alone = new PcmClip[ids.Length];
            for (int i = 0; i < ids.Length; i++) alone[i] = SfxBank.Render(ids[i]);
            PcmClip daveAlone = VoiceSynth.Dave("Parallel universes are not my department.");
            PcmClip alienAlone = VoiceSynth.Alien(11u, 6, 1f, "growl", -0.5f);
            PcmClip stingAlone = Music("discovery");

            PcmClip[] together = new PcmClip[ids.Length];
            PcmClip[] dave = new PcmClip[4], alien = new PcmClip[4], sting = new PcmClip[4];
            Parallel.For(0, 4, new ParallelOptions { MaxDegreeOfParallelism = 4 }, worker =>
            {
                for (int i = worker; i < ids.Length; i += 4) together[i] = SfxBank.Render(ids[i]);
                dave[worker] = VoiceSynth.Dave("Parallel universes are not my department.");
                alien[worker] = VoiceSynth.Alien(11u, 6, 1f, "growl", -0.5f);
                sting[worker] = MusicBank.Render("discovery");
            });

            for (int i = 0; i < ids.Length; i++) AssertSame(alone[i], together[i], ids[i] + " (parallel)");
            for (int k = 0; k < 4; k++)
            {
                AssertSame(daveAlone, dave[k], "dave (parallel)");
                AssertSame(alienAlone, alien[k], "alien (parallel)");
                AssertSame(stingAlone, sting[k], "discovery (parallel)");
            }
        }

        // ------------------------------------------------------------------ performance

        private static double BestMs(Func<PcmClip> render, int runs)
        {
            double best = double.MaxValue;
            for (int i = 0; i < runs; i++)
            {
                Stopwatch sw = Stopwatch.StartNew();
                render();
                sw.Stop();
                if (sw.Elapsed.TotalMilliseconds < best) best = sw.Elapsed.TotalMilliseconds;
            }
            return best;
        }

        /// <summary>
        /// Render-time budget. Generous on purpose (shared CI machines, the Unity editor's Mono JIT): on a desktop the
        /// real numbers are around 1 ms per effect, 10 ms for the biggest one and 150-400 ms per music loop.
        /// </summary>
        [Test]
        public void Performance_StaysWithinBudget()
        {
            SfxBank.Render("rare_reveal");   // warm the JIT
            foreach (string id in SfxBank.Ids)
            {
                string sfx = id;
                double ms = BestMs(() => SfxBank.Render(sfx), 3);
                Assert.That(ms, Is.LessThan(60.0), "sfx '" + id + "' took " + ms.ToString("F1") + " ms");
            }
            foreach (string id in RequiredMusic)
            {
                string track = id;
                double ms = BestMs(() => MusicBank.Render(track), 2);
                Assert.That(ms, Is.LessThan(4000.0), "music '" + id + "' took " + ms.ToString("F0") + " ms");
            }
            double dave = BestMs(() => VoiceSynth.Dave("Good morning, Overseer. Nothing is on fire. Yet."), 3);
            Assert.That(dave, Is.LessThan(250.0), "DAVE line took " + dave.ToString("F1") + " ms");
            double alien = BestMs(() => VoiceSynth.Alien(3u, 8, 1f, "growl", -1f), 3);
            Assert.That(alien, Is.LessThan(250.0), "alien line took " + alien.ToString("F1") + " ms");
            double robot = BestMs(() => VoiceSynth.Robot(3u, 12), 3);
            Assert.That(robot, Is.LessThan(250.0), "robot line took " + robot.ToString("F1") + " ms");
        }
    }
}
