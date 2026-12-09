using System;
using System.IO;
using System.IO.Compression;

namespace Area69.Art
{
    /// <summary>Minimal PNG writer (8-bit RGBA, no interlace, filter 0) with no dependencies beyond DeflateStream.</summary>
    public static class Png
    {
        static readonly byte[] Signature = { 137, 80, 78, 71, 13, 10, 26, 10 };
        static uint[] crcTable;

        /// <summary>Encodes straight-alpha RGBA32 pixels (row 0 at the top) as a PNG file.</summary>
        public static byte[] Encode(byte[] rgba, int w, int h)
        {
            if (rgba == null) throw new ArgumentNullException("rgba");
            if (w <= 0 || h <= 0 || rgba.Length < w * h * 4) throw new ArgumentException("Pixel buffer does not match the image size.");

            // Scanlines, each prefixed with filter type 0 (none).
            int stride = w * 4;
            var raw = new byte[(stride + 1) * h];
            for (int y = 0; y < h; y++)
            {
                raw[y * (stride + 1)] = 0;
                Buffer.BlockCopy(rgba, y * stride, raw, y * (stride + 1) + 1, stride);
            }

            byte[] z;
            using (var ms = new MemoryStream())
            {
                ms.WriteByte(0x78); ms.WriteByte(0x9C);                 // zlib header: deflate, 32K window, default level
                using (var ds = new DeflateStream(ms, CompressionLevel.Optimal, true)) ds.Write(raw, 0, raw.Length);
                uint ad = Adler32(raw);
                ms.WriteByte((byte)(ad >> 24)); ms.WriteByte((byte)(ad >> 16)); ms.WriteByte((byte)(ad >> 8)); ms.WriteByte((byte)ad);
                z = ms.ToArray();
            }

            using (var o = new MemoryStream())
            {
                o.Write(Signature, 0, Signature.Length);
                var ihdr = new byte[13];
                Be(ihdr, 0, (uint)w); Be(ihdr, 4, (uint)h);
                ihdr[8] = 8;        // bit depth
                ihdr[9] = 6;        // colour type: RGBA
                ihdr[10] = 0; ihdr[11] = 0; ihdr[12] = 0;
                Chunk(o, "IHDR", ihdr);
                Chunk(o, "IDAT", z);
                Chunk(o, "IEND", new byte[0]);
                return o.ToArray();
            }
        }

        static void Chunk(Stream o, string type, byte[] data)
        {
            var len = new byte[4]; Be(len, 0, (uint)data.Length);
            o.Write(len, 0, 4);
            var t = new byte[] { (byte)type[0], (byte)type[1], (byte)type[2], (byte)type[3] };
            o.Write(t, 0, 4);
            o.Write(data, 0, data.Length);
            uint c = Crc32(t, 0, 4, 0xFFFFFFFFu);
            c = Crc32(data, 0, data.Length, c) ^ 0xFFFFFFFFu;
            var cb = new byte[4]; Be(cb, 0, c);
            o.Write(cb, 0, 4);
        }

        static void Be(byte[] b, int o, uint v) { b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v; }

        /// <summary>CRC-32 (IEEE) of a whole buffer.</summary>
        public static uint Crc32(byte[] data) { return Crc32(data, 0, data.Length, 0xFFFFFFFFu) ^ 0xFFFFFFFFu; }

        static uint Crc32(byte[] data, int offset, int count, uint crc)
        {
            if (crcTable == null)
            {
                var t = new uint[256];
                for (uint n = 0; n < 256; n++)
                {
                    uint c = n;
                    for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
                    t[n] = c;
                }
                crcTable = t;
            }
            for (int i = 0; i < count; i++) crc = crcTable[(crc ^ data[offset + i]) & 0xFF] ^ (crc >> 8);
            return crc;
        }

        public static uint Adler32(byte[] data)
        {
            uint a = 1, b = 0;
            for (int i = 0; i < data.Length; i++)
            {
                a = (a + data[i]) % 65521u;
                b = (b + a) % 65521u;
            }
            return (b << 16) | a;
        }
    }
}
