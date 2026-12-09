using System;

namespace Area69.Synth
{
    /// <summary>A rendered block of PCM audio. Samples are floats in [-1, 1]; stereo clips are interleaved L,R.</summary>
    public sealed class PcmClip
    {
        public string Id;
        public float[] Samples;
        public int SampleRate;
        public int Channels;
        public bool Loop;

        /// <summary>Duration in seconds (frames / sample rate).</summary>
        public float Seconds
        {
            get
            {
                if (Samples == null || SampleRate <= 0 || Channels <= 0) return 0f;
                return Samples.Length / (float)(SampleRate * Channels);
            }
        }
    }

    /// <summary>Minimal 16-bit PCM RIFF/WAVE encoder (44-byte header).</summary>
    public static class Wav
    {
        public static byte[] Encode(PcmClip clip)
        {
            float[] s = (clip != null && clip.Samples != null) ? clip.Samples : new float[0];
            int rate = (clip != null && clip.SampleRate > 0) ? clip.SampleRate : Dsp.SR;
            int ch = (clip != null && clip.Channels > 0) ? clip.Channels : 1;
            int dataBytes = s.Length * 2;
            byte[] o = new byte[44 + dataBytes];
            Ascii(o, 0, "RIFF");
            Le32(o, 4, 36 + dataBytes);
            Ascii(o, 8, "WAVE");
            Ascii(o, 12, "fmt ");
            Le32(o, 16, 16);
            Le16(o, 20, 1);                 // PCM
            Le16(o, 22, ch);
            Le32(o, 24, rate);
            Le32(o, 28, rate * ch * 2);     // byte rate
            Le16(o, 32, ch * 2);            // block align
            Le16(o, 34, 16);                // bits per sample
            Ascii(o, 36, "data");
            Le32(o, 40, dataBytes);
            int p = 44;
            for (int i = 0; i < s.Length; i++)
            {
                float x = s[i];
                if (float.IsNaN(x)) x = 0f;
                if (x > 1f) x = 1f; else if (x < -1f) x = -1f;
                int v = (int)Math.Round(x * 32767f);
                o[p++] = (byte)(v & 0xFF);
                o[p++] = (byte)((v >> 8) & 0xFF);
            }
            return o;
        }

        private static void Ascii(byte[] o, int at, string s)
        {
            for (int i = 0; i < s.Length; i++) o[at + i] = (byte)s[i];
        }

        private static void Le32(byte[] o, int at, int v)
        {
            o[at] = (byte)(v & 0xFF);
            o[at + 1] = (byte)((v >> 8) & 0xFF);
            o[at + 2] = (byte)((v >> 16) & 0xFF);
            o[at + 3] = (byte)((v >> 24) & 0xFF);
        }

        private static void Le16(byte[] o, int at, int v)
        {
            o[at] = (byte)(v & 0xFF);
            o[at + 1] = (byte)((v >> 8) & 0xFF);
        }
    }
}
