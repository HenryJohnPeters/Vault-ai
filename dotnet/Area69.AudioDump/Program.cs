using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using Area69.Synth;

namespace Area69.AudioDump
{
    /// <summary>
    /// Audition + analysis tool. Renders every SFX, music track and a set of voice lines to WAV and prints a table.
    ///
    ///   dotnet run -c Release --project dotnet/Area69.AudioDump                 render everything, print table
    ///   ... -- --analyze        add spectral balance (4 bands), crest factor, DC, loudness-with-gain, loop-seam stats
    ///   ... -- --notes          print every song's note list with bar-length and in-key checks
    ///   ... -- --only menu      restrict to ids containing the given text
    ///   ... -- --variants       also write every SFX variant
    ///   ... -- --out some/dir   output folder (default dotnet/out/audio)
    /// </summary>
    internal static class Program
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private static int Main(string[] args)
        {
            bool analyze = args.Contains("--analyze");
            bool notes = args.Contains("--notes");
            bool variants = args.Contains("--variants");
            bool noWrite = args.Contains("--nowrite");
            string only = Arg(args, "--only");
            string outDir = Arg(args, "--out") ?? FindOutDir();
            if (!noWrite) Directory.CreateDirectory(outDir);

            string stems = Arg(args, "--stems");
            if (stems != null)
            {
                Stems(stems);
                return 0;
            }

            if (notes)
            {
                foreach (string id in MusicBank.Ids)
                {
                    if (only != null && !id.Contains(only)) continue;
                    Console.WriteLine(MusicEngine.Describe(MusicBank.Build(id)));
                }
                return 0;
            }

            // JIT warm-up so the timing column reflects steady-state speed.
            SfxBank.Render("rare_reveal");
            SfxBank.Render("achievement");
            MusicBank.Render("discovery");
            VoiceSynth.Dave("Warm up.");
            VoiceSynth.Alien(1, 3, 1f, "growl");
            VoiceSynth.Robot(1, 4);

            List<Row> rows = new List<Row>();

            foreach (string id in SfxBank.Ids)
            {
                if (only != null && !id.Contains(only)) continue;
                SfxBank.Render(id);
                int nv = variants ? SfxBank.Variants(id) : 1;
                for (int v = 0; v < nv; v++)
                {
                    // best of three: one-off JIT and GC pauses are not the cost of the synthesis itself
                    PcmClip c = null;
                    double best = double.MaxValue;
                    for (int k = 0; k < 3; k++)
                    {
                        Stopwatch sw = Stopwatch.StartNew();
                        c = SfxBank.Render(id, v);
                        sw.Stop();
                        best = Math.Min(best, sw.Elapsed.TotalMilliseconds);
                    }
                    string name = nv > 1 ? id + "_v" + v : id;
                    rows.Add(Measure("sfx", name, c, best, SfxBank.Gain(id), SfxBank.Variants(id)));
                    if (!noWrite) File.WriteAllBytes(Path.Combine(outDir, "sfx_" + name + ".wav"), Wav.Encode(c));
                }
            }

            foreach (string id in MusicBank.Ids)
            {
                if (only != null && !id.Contains(only)) continue;
                Stopwatch sw = Stopwatch.StartNew();
                PcmClip c = MusicBank.Render(id);
                sw.Stop();
                rows.Add(Measure("music", id, c, sw.Elapsed.TotalMilliseconds, 1f, 1));
                if (!noWrite) File.WriteAllBytes(Path.Combine(outDir, "music_" + id + ".wav"), Wav.Encode(c));
            }

            foreach (KeyValuePair<string, Func<PcmClip>> kv in Voices())
            {
                if (only != null && !kv.Key.Contains(only)) continue;
                kv.Value();
                Stopwatch sw = Stopwatch.StartNew();
                PcmClip c = kv.Value();
                sw.Stop();
                rows.Add(Measure("voice", kv.Key, c, sw.Elapsed.TotalMilliseconds, 1f, 1));
                if (!noWrite) File.WriteAllBytes(Path.Combine(outDir, "voice_" + kv.Key + ".wav"), Wav.Encode(c));
            }

            Print(rows, analyze);
            if (!noWrite) Console.WriteLine("\nWAV files written to " + outDir);
            return 0;
        }

        /// <summary>Per-track contribution to a song's raw mix: level relative to the full mix and band shares.</summary>
        private static void Stems(string id)
        {
            Song full = MusicBank.Build(id);
            PcmClip mix = MusicEngine.Render(full, false);
            Row rm = Measure("music", "(raw mix)", mix, 0, 1f, 1);
            Console.WriteLine(string.Format(Inv, "{0,-12} {1,7} {2,7} {3,7} {4,5} | {5,5} {6,5} {7,5} {8,5}", id, "rms dB", "win dB", "peak dB", "gain", "<200", "-1k", "-4k", ">4k"));
            Console.WriteLine(string.Format(Inv, "{0,-12} {1,7:0.0} {2,7:0.0} {3,7:0.0} {4,5} | {5,5:0.00} {6,5:0.00} {7,5:0.00} {8,5:0.00}", "(raw mix)", 0f,
                Db(rm.MaxWinRms) - Db(rm.Rms), Db(rm.Peak) - Db(rm.Rms), "", rm.Bands[0], rm.Bands[1], rm.Bands[2], rm.Bands[3]));
            int n = full.Tracks.Count;
            for (int i = 0; i < n; i++)
            {
                Song one = MusicBank.Build(id);
                Track keep = one.Tracks[i];
                one.Tracks.Clear();
                one.Tracks.Add(keep);
                PcmClip c = MusicEngine.Render(one, false);
                Row r = Measure("music", keep.Name, c, 0, 1f, 1);
                Console.WriteLine(string.Format(Inv, "{0,-12} {1,7:0.0} {2,7:0.0} {3,7:0.0} {4,5:0.00} | {5,5:0.00} {6,5:0.00} {7,5:0.00} {8,5:0.00}", keep.Name,
                    Db(r.Rms) - Db(rm.Rms), Db(r.MaxWinRms) - Db(rm.Rms), Db(r.Peak) - Db(rm.Rms), keep.Gain, r.Bands[0], r.Bands[1], r.Bands[2], r.Bands[3]));
            }
        }

        private static IEnumerable<KeyValuePair<string, Func<PcmClip>>> Voices()
        {
            yield return V("dave_greeting", () => VoiceSynth.Dave("Good morning, Overseer. Nothing is on fire. Yet."));
            yield return V("dave_question", () => VoiceSynth.Dave("Have you tried not doing that?"));
            yield return V("dave_alarm", () => VoiceSynth.Dave("Containment breach in sector seven! Again!"));
            yield return V("dave_long", () => VoiceSynth.Dave(
                "I have reviewed the incident report, the follow-up report, and the report about the reports. " +
                "My conclusion is that everyone involved should be mildly ashamed, including the furniture.", 6f));
            yield return V("dave_short", () => VoiceSynth.Dave("No."));
            string[] timbres = { "squeak", "growl", "gurgle", "honk", "chirp", "drone", "scream", "buzz" };
            for (int i = 0; i < timbres.Length; i++)
            {
                string t = timbres[i];
                uint seed = (uint)(100 + i * 17);
                yield return V("alien_" + t, () => VoiceSynth.Alien(seed, 6, 1f, t, 0f));
                yield return V("alien_" + t + "_angry_big", () => VoiceSynth.Alien(seed, 5, 0.6f, t, -1f));
                yield return V("alien_" + t + "_happy_tiny", () => VoiceSynth.Alien(seed, 7, 1.8f, t, 1f));
            }
            yield return V("robot_a", () => VoiceSynth.Robot(7, 8));
            yield return V("robot_b_low", () => VoiceSynth.Robot(99, 12, 0.7f));
            yield return V("robot_c_high", () => VoiceSynth.Robot(1234, 6, 1.6f));
        }

        private static KeyValuePair<string, Func<PcmClip>> V(string k, Func<PcmClip> f)
        {
            return new KeyValuePair<string, Func<PcmClip>>(k, f);
        }

        // ------------------------------------------------------------------ measurement

        private sealed class Row
        {
            public string Kind, Id;
            public float Seconds, Peak, Rms, Mean, Gain, Crest, MaxWinRms;
            public double Ms;
            public int Channels, Variants;
            public bool Loop;
            public float[] Bands = new float[4];
            public float SeamRatio;     // seam jump / median neighbouring jump (worst channel)
            public float SeamVsP95;     // seam jump / 95th percentile neighbouring jump
            public float First, Last;
        }

        private static Row Measure(string kind, string id, PcmClip c, double ms, float gain, int variants)
        {
            float[] s = c.Samples;
            Row r = new Row
            {
                Kind = kind, Id = id, Seconds = c.Seconds, Ms = ms, Gain = gain, Channels = c.Channels, Loop = c.Loop,
                Variants = variants
            };
            double sq = 0, sum = 0;
            float pk = 0;
            for (int i = 0; i < s.Length; i++)
            {
                float a = Math.Abs(s[i]);
                if (a > pk) pk = a;
                sq += (double)s[i] * s[i];
                sum += s[i];
            }
            r.Peak = pk;
            r.Rms = (float)Math.Sqrt(sq / Math.Max(1, s.Length));
            r.Mean = (float)(sum / Math.Max(1, s.Length));
            r.Crest = r.Rms > 0 ? pk / r.Rms : 0;
            r.First = Math.Abs(s[0]);
            r.Last = Math.Abs(s[s.Length - 1]);

            // mono mix for spectrum / windowed loudness
            int frames = s.Length / c.Channels;
            float[] m = new float[frames];
            for (int i = 0; i < frames; i++)
            {
                float x = 0;
                for (int ch = 0; ch < c.Channels; ch++) x += s[i * c.Channels + ch];
                m[i] = x / c.Channels;
            }
            int win = Math.Min(frames, c.SampleRate / 10);
            double best = 0;
            for (int s0 = 0; s0 + win <= frames; s0 += Math.Max(1, win / 2))
            {
                double q = 0;
                for (int i = s0; i < s0 + win; i++) q += m[i] * m[i];
                if (q > best) best = q;
            }
            r.MaxWinRms = (float)Math.Sqrt(best / Math.Max(1, win));
            Bands(m, c.SampleRate, r.Bands);

            if (c.Loop)
            {
                float worstMed = 0, worstP95 = 0;
                for (int ch = 0; ch < c.Channels; ch++)
                {
                    List<float> jumps = new List<float>();
                    int n = 2000;
                    for (int i = 1; i < n; i++)
                    {
                        jumps.Add(Math.Abs(s[i * c.Channels + ch] - s[(i - 1) * c.Channels + ch]));
                        int a = frames - 1 - i;
                        jumps.Add(Math.Abs(s[(a + 1) * c.Channels + ch] - s[a * c.Channels + ch]));
                    }
                    jumps.Sort();
                    float med = jumps[jumps.Count / 2];
                    float p95 = jumps[(int)(jumps.Count * 0.99f)];   // column is labelled p99
                    float seam = Math.Abs(s[ch] - s[(frames - 1) * c.Channels + ch]);
                    worstMed = Math.Max(worstMed, seam / Math.Max(1e-9f, med));
                    worstP95 = Math.Max(worstP95, seam / Math.Max(1e-9f, p95));
                }
                r.SeamRatio = worstMed;
                r.SeamVsP95 = worstP95;
            }
            return r;
        }

        /// <summary>Energy share in &lt;200 Hz, 200-1k, 1k-4k, &gt;4k (Hann-windowed 4096-point FFTs, 50% overlap).</summary>
        private static void Bands(float[] m, int rate, float[] bands)
        {
            const int n = 4096;
            double[] re = new double[n], im = new double[n];
            double[] acc = new double[4];
            int count = 0;
            for (int s0 = 0; s0 == 0 || s0 + n <= m.Length; s0 += n / 2)
            {
                for (int i = 0; i < n; i++)
                {
                    double w = 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / (n - 1));
                    re[i] = (s0 + i < m.Length ? m[s0 + i] : 0.0) * w;
                    im[i] = 0;
                }
                Fft(re, im);
                for (int k = 1; k < n / 2; k++)
                {
                    double f = (double)k * rate / n;
                    double p = re[k] * re[k] + im[k] * im[k];
                    int b = f < 200 ? 0 : f < 1000 ? 1 : f < 4000 ? 2 : 3;
                    acc[b] += p;
                }
                count++;
                if (s0 + n > m.Length) break;
            }
            double tot = acc[0] + acc[1] + acc[2] + acc[3];
            for (int b = 0; b < 4; b++) bands[b] = tot > 0 ? (float)(acc[b] / tot) : 0f;
        }

        private static void Fft(double[] re, double[] im)
        {
            int n = re.Length;
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i < j)
                {
                    double t = re[i]; re[i] = re[j]; re[j] = t;
                    t = im[i]; im[i] = im[j]; im[j] = t;
                }
            }
            for (int len = 2; len <= n; len <<= 1)
            {
                double ang = -2 * Math.PI / len;
                double wr = Math.Cos(ang), wi = Math.Sin(ang);
                for (int i = 0; i < n; i += len)
                {
                    double cr = 1, ci = 0;
                    for (int k = 0; k < len / 2; k++)
                    {
                        int a = i + k, b = i + k + len / 2;
                        double xr = re[b] * cr - im[b] * ci, xi = re[b] * ci + im[b] * cr;
                        re[b] = re[a] - xr; im[b] = im[a] - xi;
                        re[a] += xr; im[a] += xi;
                        double nr = cr * wr - ci * wi;
                        ci = cr * wi + ci * wr;
                        cr = nr;
                    }
                }
            }
        }

        private static float Db(float x) { return x > 1e-9f ? 20f * (float)Math.Log10(x) : -180f; }

        private static void Print(List<Row> rows, bool analyze)
        {
            string kind = null;
            foreach (Row r in rows)
            {
                if (r.Kind != kind)
                {
                    kind = r.Kind;
                    Console.WriteLine();
                    if (!analyze)
                        Console.WriteLine(string.Format(Inv, "{0,-28} {1,7} {2,6} {3,6} {4,8}", kind.ToUpperInvariant() + " id", "sec",
                            "peak", "rms", "ms"));
                    else
                        Console.WriteLine(string.Format(Inv,
                            "{0,-28} {1,6} {2,5} {3,5} {4,7} | {5,5} {6,5} {7,5} {8,5} | {9,5} {10,7} {11,5} {12,6} {13,6} | {14}",
                            kind.ToUpperInvariant() + " id", "sec", "peak", "rms", "ms", "<200", "-1k", "-4k", ">4k", "crest", "mean",
                            "gain", "rmsdB", "loudG", kind == "music" ? "seam/med seam/p99" : "first last var"));
                }
                if (!analyze)
                {
                    Console.WriteLine(string.Format(Inv, "{0,-28} {1,7:0.000} {2,6:0.000} {3,6:0.000} {4,8:0.00}", r.Id, r.Seconds,
                        r.Peak, r.Rms, r.Ms));
                }
                else
                {
                    string tail = r.Loop
                        ? string.Format(Inv, "{0,8:0.00} {1,8:0.00}", r.SeamRatio, r.SeamVsP95)
                        : string.Format(Inv, "{0:0.0000} {1:0.0000} {2}", r.First, r.Last, r.Variants);
                    Console.WriteLine(string.Format(Inv,
                        "{0,-28} {1,6:0.00} {2,5:0.00} {3,5:0.000} {4,7:0.00} | {5,5:0.00} {6,5:0.00} {7,5:0.00} {8,5:0.00} | {9,5:0.0} {10,7:0.0000} {11,5:0.00} {12,6:0.0} {13,6:0.0} | {14}",
                        r.Id, r.Seconds, r.Peak, r.Rms, r.Ms, r.Bands[0], r.Bands[1], r.Bands[2], r.Bands[3], r.Crest, r.Mean, r.Gain,
                        Db(r.Rms), Db(r.MaxWinRms * r.Gain), tail));
                }
            }
            Console.WriteLine();
            foreach (IGrouping<string, Row> g in rows.GroupBy(x => x.Kind))
            {
                Console.WriteLine(string.Format(Inv, "{0,-6} n={1,3}  total {2,7:0.0} s  render max {3,7:0.00} ms  avg {4,7:0.00} ms  rms dB min {5:0.0} max {6:0.0}",
                    g.Key, g.Count(), g.Sum(x => x.Seconds), g.Max(x => x.Ms), g.Average(x => x.Ms), g.Min(x => Db(x.Rms)),
                    g.Max(x => Db(x.Rms))));
            }
        }

        private static string Arg(string[] args, string name)
        {
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        private static string FindOutDir()
        {
            // walk up from the binary until we find the "dotnet" folder that holds this project
            DirectoryInfo d = new DirectoryInfo(AppContext.BaseDirectory);
            while (d != null)
            {
                if (d.Name == "dotnet" && Directory.Exists(Path.Combine(d.FullName, "Area69.AudioDump")))
                    return Path.Combine(d.FullName, "out", "audio");
                d = d.Parent;
            }
            return Path.Combine(Directory.GetCurrentDirectory(), "out", "audio");
        }
    }
}
