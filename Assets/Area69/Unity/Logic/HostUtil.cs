using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Area69.Synth;

namespace Area69.Unity
{
    /// <summary>Lets worker threads and Java callbacks hand work back to Unity's main thread (drained by AppDriver.Update).</summary>
    public static class MainThread
    {
        static readonly Queue<Action> queue = new Queue<Action>();
        static readonly List<Action> batch = new List<Action>();

        public static void Post(Action a)
        {
            if (a == null) return;
            lock (queue) queue.Enqueue(a);
        }

        /// <summary>Runs everything posted so far. Exceptions go to <paramref name="onError"/> and never stop the drain.</summary>
        public static int Drain(Action<Exception> onError = null)
        {
            lock (queue)
            {
                if (queue.Count == 0) return 0;
                batch.Clear();
                while (queue.Count > 0) batch.Add(queue.Dequeue());
            }
            int n = batch.Count;
            for (int i = 0; i < n; i++)
            {
                try { batch[i](); }
                catch (Exception e) { if (onError != null) onError(e); }
            }
            batch.Clear();
            return n;
        }

        public static void Clear() { lock (queue) queue.Clear(); }
    }

    /// <summary>
    /// Opt-in local analytics: a bounded, line-per-event text file on the device. Nothing is ever sent
    /// anywhere. The file is rewritten keeping only the newest <c>capacity</c> lines.
    /// </summary>
    public sealed class RingLog
    {
        readonly string path;
        readonly int capacity;
        readonly List<string> pending = new List<string>();

        public RingLog(string path, int capacity = 400)
        {
            this.path = path;
            this.capacity = capacity < 10 ? 10 : capacity;
        }

        public int Pending { get { return pending.Count; } }

        public void Add(long utcMs, string name, Dictionary<string, string> props)
        {
            var sb = new StringBuilder(96);
            sb.Append(utcMs).Append('\t').Append(Clean(name));
            if (props != null)
                foreach (var kv in props) sb.Append('\t').Append(Clean(kv.Key)).Append('=').Append(Clean(kv.Value));
            pending.Add(sb.ToString());
            if (pending.Count > capacity) pending.RemoveRange(0, pending.Count - capacity);
        }

        /// <summary>Appends pending lines and trims the file to capacity. Never throws; returns false on I/O failure.</summary>
        public bool Flush()
        {
            if (pending.Count == 0) return true;
            try
            {
                var lines = new List<string>();
                if (File.Exists(path)) lines.AddRange(File.ReadAllLines(path));
                lines.AddRange(pending);
                if (lines.Count > capacity) lines.RemoveRange(0, lines.Count - capacity);
                string d = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(d)) Directory.CreateDirectory(d);
                File.WriteAllLines(path, lines.ToArray());
                pending.Clear();
                return true;
            }
            catch (Exception) { return false; }
        }

        /// <summary>Forgets everything, on disk and in memory (used when the player opts out).</summary>
        public void Erase()
        {
            pending.Clear();
            try { if (File.Exists(path)) File.Delete(path); } catch (Exception) { }
        }

        static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            if (s.Length > 80) s = s.Substring(0, 80);
            return s.Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' ');
        }
    }

    /// <summary>
    /// 16-bit PCM cache files for rendered music, so a track is synthesised once per install rather
    /// than every time the context changes. Header: "A69PCM1\n", then rate, channels, sample count
    /// (int32 LE each), then little-endian int16 samples. Safe to call from a worker thread.
    /// </summary>
    public static class PcmCache
    {
        static readonly byte[] Magic = { (byte)'A', (byte)'6', (byte)'9', (byte)'P', (byte)'C', (byte)'M', (byte)'1', (byte)'\n' };

        public static bool Save(string path, PcmClip clip)
        {
            string tmp = path + ".tmp";
            try
            {
                if (clip == null || clip.Samples == null) return false;
                string d = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(d)) Directory.CreateDirectory(d);
                float[] s = clip.Samples;
                byte[] buf = new byte[Magic.Length + 12 + s.Length * 2];
                Buffer.BlockCopy(Magic, 0, buf, 0, Magic.Length);
                int p = Magic.Length;
                p = Le32(buf, p, clip.SampleRate); p = Le32(buf, p, clip.Channels); p = Le32(buf, p, s.Length);
                for (int i = 0; i < s.Length; i++)
                {
                    float x = s[i];
                    if (float.IsNaN(x)) x = 0f; else if (x > 1f) x = 1f; else if (x < -1f) x = -1f;
                    int v = (int)Math.Round(x * 32767f);
                    buf[p++] = (byte)(v & 0xFF); buf[p++] = (byte)((v >> 8) & 0xFF);
                }
                File.WriteAllBytes(tmp, buf);
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
                return true;
            }
            catch (Exception)
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch (Exception) { }
                return false;
            }
        }

        /// <summary>Null when the file is missing, truncated or not ours.</summary>
        public static PcmClip Load(string path, string id)
        {
            try
            {
                if (!File.Exists(path)) return null;
                byte[] buf = File.ReadAllBytes(path);
                if (buf.Length < Magic.Length + 12) return null;
                for (int i = 0; i < Magic.Length; i++) if (buf[i] != Magic[i]) return null;
                int p = Magic.Length;
                int rate = Rd32(buf, p), ch = Rd32(buf, p + 4), n = Rd32(buf, p + 8);
                p += 12;
                if (rate < 8000 || rate > 96000 || ch < 1 || ch > 2 || n <= 0 || buf.Length != p + n * 2 || n % ch != 0) return null;
                float[] s = new float[n];
                const float k = 1f / 32767f;
                for (int i = 0; i < n; i++, p += 2) s[i] = (short)(buf[p] | (buf[p + 1] << 8)) * k;
                return new PcmClip { Id = id, Samples = s, SampleRate = rate, Channels = ch, Loop = true };
            }
            catch (Exception) { return null; }
        }

        static int Le32(byte[] o, int at, int v)
        {
            o[at] = (byte)(v & 0xFF); o[at + 1] = (byte)((v >> 8) & 0xFF); o[at + 2] = (byte)((v >> 16) & 0xFF); o[at + 3] = (byte)((v >> 24) & 0xFF);
            return at + 4;
        }
        static int Rd32(byte[] b, int at) { return b[at] | (b[at + 1] << 8) | (b[at + 2] << 16) | (b[at + 3] << 24); }
    }
}
