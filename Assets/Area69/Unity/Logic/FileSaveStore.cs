using System;
using System.IO;
using System.Text;

namespace Area69.Unity
{
    /// <summary>
    /// ISaveStore over plain files. One file per key inside <c>directory</c>.
    ///
    /// Writes are atomic as far as the file system allows: the text goes to "name.tmp", is flushed
    /// to disk, and only then replaces "name" (rename-over on POSIX/Android). If the platform refuses
    /// File.Replace the old file is parked as "name.bak" before the new one is moved in, and Read
    /// falls back to that .bak, so there is never a moment with no readable copy.
    /// Nothing here throws to the caller: failures are reported through <c>log</c> and Read returns null.
    /// </summary>
    public sealed class FileSaveStore : ISaveStore
    {
        readonly string dir;
        readonly Action<string> log;
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        public FileSaveStore(string directory, Action<string> log = null)
        {
            dir = directory;
            this.log = log;
        }

        public string Directory { get { return dir; } }
        /// <summary>Number of writes that failed since start (shown by diagnostics; a healthy device stays at 0).</summary>
        public int FailedWrites { get; private set; }

        /// <summary>Keys become file names: anything outside [A-Za-z0-9._-] is replaced, so a key can never escape the folder.</summary>
        public static string FileNameFor(string key)
        {
            if (string.IsNullOrEmpty(key)) return "_.sav";
            var sb = new StringBuilder(key.Length + 4);
            for (int i = 0; i < key.Length && sb.Length < 96; i++)
            {
                char c = key[i];
                bool ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.';
                sb.Append(ok ? c : '_');
            }
            string name = sb.ToString();
            if (name == "." || name == "..") name = "_" + name;
            if (name.StartsWith(".", StringComparison.Ordinal)) name = "_" + name;
            return name + ".sav";
        }

        string PathFor(string key) { return Path.Combine(dir, FileNameFor(key)); }

        public string Read(string key)
        {
            try
            {
                string path = PathFor(key);
                if (File.Exists(path)) return File.ReadAllText(path, Utf8);
                string bak = path + ".bak";
                if (File.Exists(bak)) return File.ReadAllText(bak, Utf8);
            }
            catch (Exception e) { Report("read", key, e); }
            return null;
        }

        public void Write(string key, string text)
        {
            string path = null, tmp = null;
            try
            {
                System.IO.Directory.CreateDirectory(dir);
                path = PathFor(key);
                tmp = path + ".tmp";
                byte[] bytes = Utf8.GetBytes(text ?? "");
                using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    fs.Write(bytes, 0, bytes.Length);
                    fs.Flush(true);                 // through the OS cache to the device
                }
                if (!File.Exists(path)) { File.Move(tmp, path); return; }
                try
                {
                    File.Replace(tmp, path, null);  // atomic rename-over where supported
                }
                catch (Exception)
                {
                    string bak = path + ".bak";
                    if (File.Exists(bak)) File.Delete(bak);
                    File.Move(path, bak);
                    File.Move(tmp, path);
                }
            }
            catch (Exception e)
            {
                FailedWrites++;
                Report("write", key, e);
                try { if (tmp != null && File.Exists(tmp)) File.Delete(tmp); } catch (Exception) { }
            }
        }

        public void Delete(string key)
        {
            try
            {
                string path = PathFor(key);
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(path + ".bak")) File.Delete(path + ".bak");
                if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
            }
            catch (Exception e) { Report("delete", key, e); }
        }

        void Report(string op, string key, Exception e)
        {
            try { if (log != null) log("[save] " + op + " '" + key + "' failed: " + e.GetType().Name + ": " + e.Message); }
            catch (Exception) { }
        }
    }
}
