using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using static Area69.Synth.Dsp;

namespace Area69.Synth
{
    /// <summary>One sequencer track: an instrument, a pattern string and its place in the mix.</summary>
    internal sealed class Track
    {
        public string Name;
        public I Inst;
        public string Pat;          // note pattern, or step pattern when Steps == true
        public bool Steps;          // "x..x" drum-grid notation, one char per 16th
        public int Note = 60;       // MIDI pitch used by step patterns
        public float Gain = 1f;
        public float Pan;           // -1 .. 1
        public float Spread;        // alternate successive notes +-Spread around Pan
        public float Delay;         // send levels
        public float Reverb;
        public float Gate = 0.9f;   // fraction of the written length that actually sounds
        public int Transpose;
    }

    /// <summary>A whole piece: tempo, length, FX settings and tracks. Pure data.</summary>
    internal sealed class Song
    {
        public string Id;
        public int Bpm = 100;
        public int Bars = 16;
        public float Swing;             // 0 .. 0.16: how late the off-beat 8th lands (fraction of a beat)
        public bool Loop = true;
        public float Tail;              // seconds of ring-out after the last bar (one-shots only)
        public float DelaySteps = 3f;   // ping-pong delay time in 16ths
        public float DelayFb = 0.36f;
        public float DelayWet = 1f;
        public float RevSize = 1f;
        public float RevFb = 0.80f;
        public float RevDamp = 0.35f;
        public float RevWet = 1f;
        public float Level = 0.16f;     // target RMS before the soft limiter
        public string Key;              // human-readable, for docs/diagnostics
        public int[] Scale;             // pitch classes considered "in key"
        public int[] Alt;               // deliberate chromatic alterations
        public string Form;             // human-readable structure
        public readonly List<Track> Tracks = new List<Track>();

        public Track Add(string name, I inst, string pat, float gain, float pan = 0f, float delay = 0f,
            float reverb = 0f, float gate = 0.9f, int transpose = 0, float spread = 0f)
        {
            Track t = new Track
            {
                Name = name, Inst = inst, Pat = pat, Gain = gain, Pan = pan, Delay = delay, Reverb = reverb,
                Gate = gate, Transpose = transpose, Spread = spread
            };
            Tracks.Add(t);
            return t;
        }

        public Track Drum(string name, I inst, string steps, float gain, float pan = 0f, float delay = 0f,
            float reverb = 0f, int note = 60)
        {
            Track t = new Track
            {
                Name = name, Inst = inst, Pat = steps, Steps = true, Gain = gain, Pan = pan, Delay = delay,
                Reverb = reverb, Note = note, Gate = 1f
            };
            Tracks.Add(t);
            return t;
        }
    }

    internal struct Ev
    {
        public float Step;      // start, in 16ths from the top
        public float Len;       // written length in 16ths
        public int Midi;
        public float Vel;
        public int From;        // MIDI pitch to slide from, or -1
        public bool Stacc;
    }

    /// <summary>
    /// Tiny pattern language + offline renderer.
    ///
    /// Note patterns: whitespace-separated tokens.
    ///   d4 f#4 bb3      note (default length = current L, initially 2 sixteenths)
    ///   d4:6            explicit length in 16ths (fractions allowed: c5:0.5)
    ///   . or .:4        rest
    ///   [d4 f4 a4]:16   chord
    ///   L4              set default length
    ///   |               bar line (ignored by the player, checked by diagnostics)
    ///   suffixes after the length:  ! accent   ? ghost   ' staccato   ~ slide from the previous note
    /// Step patterns (drums): one char per 16th: X accent, x hit, o ghost, . rest; '|' and spaces ignored.
    /// </summary>
    internal static class MusicEngine
    {
        // ------------------------------------------------------------------ parsing

        public static List<Ev> Parse(Track t, List<float> barMarks)
        {
            List<Ev> evs = new List<Ev>(256);
            string p = t.Pat ?? "";
            if (t.Steps)
            {
                int step = 0;
                for (int i = 0; i < p.Length; i++)
                {
                    char c = p[i];
                    if (c == ' ' || c == '\n' || c == '\r' || c == '\t') continue;
                    if (c == '|') { if (barMarks != null) barMarks.Add(step); continue; }
                    float vel = c == 'X' ? 1f : c == 'x' ? 0.78f : c == 'o' ? 0.42f : 0f;
                    if (vel > 0f) evs.Add(new Ev { Step = step, Len = 1f, Midi = t.Note, Vel = vel, From = -1 });
                    step++;
                }
                return evs;
            }

            float pos = 0f, defLen = 2f;
            int prevMidi = -1;
            int n = p.Length, k = 0;
            List<int> chord = new List<int>(6);
            while (k < n)
            {
                char c = p[k];
                if (c == ' ' || c == '\n' || c == '\r' || c == '\t') { k++; continue; }
                if (c == '|') { if (barMarks != null) barMarks.Add(pos); k++; continue; }
                if (c == 'L')
                {
                    k++;
                    defLen = ReadNumber(p, ref k, defLen);
                    continue;
                }
                chord.Clear();
                bool rest = false;
                if (c == '.')
                {
                    rest = true;
                    k++;
                }
                else if (c == '[')
                {
                    k++;
                    while (k < n && p[k] != ']')
                    {
                        if (p[k] == ' ') { k++; continue; }
                        int m = ReadNote(p, ref k);
                        if (m < 0) { k++; continue; }
                        chord.Add(m);
                    }
                    k++; // ]
                }
                else
                {
                    int m = ReadNote(p, ref k);
                    if (m < 0) { k++; continue; }   // unknown char: skip
                    chord.Add(m);
                }
                float len = defLen;
                if (k < n && p[k] == ':')
                {
                    k++;
                    len = ReadNumber(p, ref k, defLen);
                }
                float vel = 0.8f;
                bool slide = false, stacc = false;
                while (k < n)
                {
                    char f = p[k];
                    if (f == '!') vel = 1f;
                    else if (f == '?') vel = 0.5f;
                    else if (f == '~') slide = true;
                    else if (f == '\'') stacc = true;
                    else break;
                    k++;
                }
                if (!rest)
                {
                    for (int ci = 0; ci < chord.Count; ci++)
                    {
                        evs.Add(new Ev
                        {
                            Step = pos, Len = len, Midi = chord[ci], Vel = vel,
                            From = (slide && prevMidi >= 0 && chord.Count == 1) ? prevMidi : -1, Stacc = stacc
                        });
                    }
                    prevMidi = chord[chord.Count - 1];
                }
                pos += len;
            }
            if (barMarks != null) barMarks.Add(pos);   // final position = total length
            return evs;
        }

        private static int ReadNote(string p, ref int k)
        {
            int n = p.Length;
            if (k >= n) return -1;
            int pc;
            switch (p[k])
            {
                case 'c': pc = 0; break;
                case 'd': pc = 2; break;
                case 'e': pc = 4; break;
                case 'f': pc = 5; break;
                case 'g': pc = 7; break;
                case 'a': pc = 9; break;
                case 'b': pc = 11; break;
                default: return -1;
            }
            k++;
            if (k < n && p[k] == '#') { pc++; k++; }
            else if (k < n && p[k] == 'b' && k + 1 < n && p[k + 1] >= '0' && p[k + 1] <= '9') { pc--; k++; }
            int oct = 4;
            if (k < n && p[k] >= '0' && p[k] <= '9') { oct = p[k] - '0'; k++; }
            return 12 * (oct + 1) + pc;
        }

        private static float ReadNumber(string p, ref int k, float fallback)
        {
            int s = k;
            while (k < p.Length && ((p[k] >= '0' && p[k] <= '9') || p[k] == '.')) k++;
            if (k == s) return fallback;
            float v;
            if (float.TryParse(p.Substring(s, k - s), NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v > 0f)
                return v;
            return fallback;
        }

        public static string Rep(string s, int n)
        {
            StringBuilder sb = new StringBuilder(s.Length * n + n);
            for (int i = 0; i < n; i++) sb.Append(s).Append(' ');
            return sb.ToString();
        }

        // ------------------------------------------------------------------ rendering

        private static double StepToSample(float step, double samplesPerBeat, float swing)
        {
            double beat = step * 0.25;
            double ib = Math.Floor(beat);
            double u = beat - ib;
            if (swing > 0f)
            {
                double mid = 0.5 + swing;
                u = u < 0.5 ? u * (mid / 0.5) : mid + (u - 0.5) * ((1.0 - mid) / 0.5);
            }
            return (ib + u) * samplesPerBeat;
        }

        public static PcmClip Render(Song song)
        {
            return Render(song, true);
        }

        /// <summary>master == false returns the raw (un-normalised, un-limited) mix; used by the analysis tool.</summary>
        public static PcmClip Render(Song song, bool master)
        {
            double spb = SR * 60.0 / song.Bpm;
            int body = (int)Math.Round(song.Bars * 4 * spb);
            int total = song.Loop ? body : body + (int)(song.Tail * SR);
            float secPerStep = (float)(spb / 4.0 / SR);

            float[] outp = new float[total * 2];
            float[] dSend = new float[total];
            float[] rSend = new float[total];
            float[] scratch = new float[SR * 12];

            for (int ti = 0; ti < song.Tracks.Count; ti++)
            {
                Track tr = song.Tracks[ti];
                Rng rng = new Rng(Rng.Hash(song.Id) * 31u + Rng.Hash(tr.Name) + (uint)ti);
                List<Ev> evs = Parse(tr, null);
                bool alt = false;
                for (int ei = 0; ei < evs.Count; ei++)
                {
                    Ev ev = evs[ei];
                    if (ev.Step >= song.Bars * 16) continue;
                    int pos = (int)(StepToSample(ev.Step, spb, song.Swing) + 0.5);
                    float gate = ev.Stacc ? Math.Min(tr.Gate, 0.45f) : tr.Gate;
                    float dur = ev.Len * gate * secPerStep;
                    if (dur > 10f) dur = 10f;
                    float f = Hz(ev.Midi + tr.Transpose);
                    float fFrom = ev.From >= 0 ? Hz(ev.From + tr.Transpose) : f;
                    float vel = ev.Vel * (1f + 0.07f * rng.Bi());
                    float endSec = Ins.Play(tr.Inst, scratch, 0f, dur, f, fFrom, vel, ref rng);
                    int len = (int)(endSec * SR) + 2;
                    if (len > scratch.Length) len = scratch.Length;

                    float pan = tr.Pan;
                    if (tr.Spread != 0f) { pan += alt ? tr.Spread : -tr.Spread; alt = !alt; }
                    if (pan < -1f) pan = -1f; else if (pan > 1f) pan = 1f;
                    float ang = (pan + 1f) * (Pi / 4f);
                    float gl = tr.Gain * MathF.Cos(ang) * 1.41421f;
                    float gr = tr.Gain * MathF.Sin(ang) * 1.41421f;
                    float gd = tr.Gain * tr.Delay;
                    float gv = tr.Gain * tr.Reverb;

                    int idx = pos;
                    if (song.Loop) { idx %= total; }
                    else if (idx >= total) { Array.Clear(scratch, 0, len); continue; }
                    for (int i = 0; i < len; i++)
                    {
                        float x = scratch[i];
                        int o = idx << 1;
                        outp[o] += x * gl;
                        outp[o + 1] += x * gr;
                        dSend[idx] += x * gd;
                        rSend[idx] += x * gv;
                        idx++;
                        if (idx == total)
                        {
                            if (!song.Loop) break;
                            idx = 0;
                        }
                    }
                    Array.Clear(scratch, 0, len);
                }
            }

            // ---- send effects (pre-rolled over the end of the loop so tails wrap seamlessly)
            int warm = song.Loop ? total : 0;
            int dlen = (int)(song.DelaySteps * spb / 4.0);
            if (song.DelayWet > 0f)
            {
                PingPong pp = new PingPong(dlen, song.DelayFb, 0.5f);
                if (warm > 0) pp.Run(dSend, total - warm, warm, null, 0f);
                pp.Run(dSend, 0, total, outp, song.DelayWet);
            }
            if (song.RevWet > 0f)
            {
                Reverb rv = new Reverb(song.RevSize, song.RevFb, song.RevDamp);
                if (warm > 0) rv.Run(rSend, total - warm, warm, null, 0f);
                rv.Run(rSend, 0, total, outp, song.RevWet);
            }

            if (master) Master(outp, total, song);

            return new PcmClip { Id = song.Id, Samples = outp, SampleRate = SR, Channels = 2, Loop = song.Loop };
        }

        /// <summary>DC removal, sub-bass trim, loudness normalisation and a memoryless soft limiter (loop-safe).</summary>
        private static void Master(float[] o, int frames, Song song)
        {
            // 1. sub-bass trim: two cascaded one-pole high-passes at 60 Hz per channel (phone speakers cannot
            //    reproduce it and it only eats headroom). For loops the state is pre-rolled over the last 0.3 s so
            //    the filter is in its periodic steady state at sample 0.
            float a = 1f - MathF.Exp(-2f * Pi * 60f * Inv);
            for (int ch = 0; ch < 2; ch++)
            {
                float y1 = 0f, y2 = 0f;
                if (song.Loop)
                {
                    int pre = Math.Min(frames, SR * 3 / 10);
                    for (int i = frames - pre; i < frames; i++)
                    {
                        float x = o[i * 2 + ch];
                        y1 += (x - y1) * a;
                        x -= y1;
                        y2 += (x - y2) * a;
                    }
                }
                for (int i = 0; i < frames; i++)
                {
                    int k = i * 2 + ch;
                    float x = o[k];
                    y1 += (x - y1) * a;
                    x -= y1;
                    y2 += (x - y2) * a;
                    o[k] = x - y2;
                }
            }

            // 2. one-shots: fade the ends
            if (!song.Loop)
            {
                int fi = Math.Min(frames / 2, SR / 500);
                int fo = Math.Min(frames / 2, SR / 8);
                for (int i = 0; i < fi; i++)
                {
                    float g = (float)i / fi;
                    o[i * 2] *= g;
                    o[i * 2 + 1] *= g;
                }
                for (int i = 0; i < fo; i++)
                {
                    float g = (float)i / fo;
                    g *= g;
                    int k = (frames - 1 - i) * 2;
                    o[k] *= g;
                    o[k + 1] *= g;
                }
            }

            // 3. RMS normalise, then soft-limit (memoryless => seam-safe)
            double sq = 0.0;
            for (int i = 0; i < o.Length; i++)
            {
                float x = o[i];
                if (float.IsNaN(x) || x > 1e6f || x < -1e6f) { x = 0f; o[i] = 0f; }
                sq += (double)x * x;
            }
            float rms = (float)Math.Sqrt(sq / Math.Max(1, o.Length));
            if (rms < 1e-9f) return;
            float gain = song.Level / rms;
            const float knee = 0.55f, ceil = 0.94f;
            const float span = ceil - knee;
            for (int i = 0; i < o.Length; i++)
            {
                float x = o[i] * gain;
                float ax = x < 0f ? -x : x;
                if (ax > knee)
                {
                    float y = knee + span * Tanh((ax - knee) / span);
                    x = x < 0f ? -y : y;
                }
                o[i] = x;
            }

            // 4. remove any residual mean (tiny) without disturbing the seam
            for (int ch = 0; ch < 2; ch++)
            {
                double m = 0.0;
                for (int i = 0; i < frames; i++) m += o[i * 2 + ch];
                float mf = (float)(m / frames);
                if (song.Loop)
                {
                    for (int i = 0; i < frames; i++) o[i * 2 + ch] -= mf;
                }
            }
        }

        // ------------------------------------------------------------------ diagnostics (used by the audition tool)

        private static readonly string[] NoteNames = { "C", "C#", "D", "Eb", "E", "F", "F#", "G", "Ab", "A", "Bb", "B" };

        public static string NoteName(int midi)
        {
            return NoteNames[((midi % 12) + 12) % 12] + (midi / 12 - 1).ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>Human-readable dump of a song: per-track note list, bar-length check and key check.</summary>
        public static string Describe(Song song)
        {
            StringBuilder sb = new StringBuilder(4096);
            sb.Append("== ").Append(song.Id).Append("  ").Append(song.Bpm).Append(" BPM, ").Append(song.Bars)
                .Append(" bars, key ").Append(song.Key).Append(", form: ").Append(song.Form).Append('\n');
            bool[] inScale = new bool[12];
            bool[] inAlt = new bool[12];
            if (song.Scale != null) foreach (int pc in song.Scale) inScale[pc % 12] = true;
            if (song.Alt != null) foreach (int pc in song.Alt) inAlt[pc % 12] = true;
            foreach (Track tr in song.Tracks)
            {
                List<float> marks = new List<float>();
                List<Ev> evs = Parse(tr, marks);
                float totalSteps = marks.Count > 0 ? marks[marks.Count - 1] : 0f;
                int badBars = 0;
                foreach (float m in marks)
                    if (Math.Abs(m / 16f - (float)Math.Round(m / 16f)) > 1e-4f) badBars++;
                bool lenOk = Math.Abs(totalSteps - song.Bars * 16) < 1e-3f;
                sb.Append(string.Format(CultureInfo.InvariantCulture, "  {0,-10} {1,-9} notes={2,4} steps={3} {4}{5}",
                    tr.Name, tr.Inst, evs.Count, totalSteps, lenOk ? "len-ok" : "LEN-MISMATCH(expected " + song.Bars * 16 + ")",
                    badBars > 0 ? " MISALIGNED-BARLINES=" + badBars : ""));
                if (!tr.Steps)
                {
                    int outK = 0, alt = 0;
                    int lo = 999, hi = -1;
                    StringBuilder seq = new StringBuilder();
                    StringBuilder bad = new StringBuilder();
                    float lastStep = -1f;
                    foreach (Ev e in evs)
                    {
                        int m = e.Midi + tr.Transpose;
                        int pc = ((m % 12) + 12) % 12;
                        if (m < lo) lo = m;
                        if (m > hi) hi = m;
                        if (!inScale[pc])
                        {
                            if (inAlt[pc]) alt++;
                            else { outK++; bad.Append(NoteName(m)).Append("@").Append(e.Step).Append(' '); }
                        }
                        if (seq.Length < 600)
                        {
                            seq.Append(e.Step == lastStep ? "+" : " ").Append(NoteName(m));
                        }
                        lastStep = e.Step;
                    }
                    sb.Append(string.Format(CultureInfo.InvariantCulture, " range={0}..{1} alterations={2} OUT-OF-KEY={3} {4}",
                        lo <= hi ? NoteName(lo) : "-", lo <= hi ? NoteName(hi) : "-", alt, outK, bad));
                    sb.Append("\n      ").Append(seq);
                }
                sb.Append('\n');
            }
            return sb.ToString();
        }
    }
}
