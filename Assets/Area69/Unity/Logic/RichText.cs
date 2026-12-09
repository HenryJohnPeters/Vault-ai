using System.Text;

namespace Area69.Unity
{
    /// <summary>
    /// Makes label text mean in UI Toolkit what it means in the VNode contract (and in the HTML
    /// preview host): ONLY &lt;b&gt;, &lt;i&gt; and &lt;color=#rrggbb&gt; (or #rrggbbaa) are rich-text tags; every
    /// other "&lt;" is a literal character. UI Toolkit's text engine understands dozens of other tags
    /// (size, sprite, link, alpha, mark, line-height...), so without this a player who names a
    /// specimen "&lt;size=900&gt;" would restyle the screen. Anything that is not one of the three
    /// contract tags is wrapped in &lt;noparse&gt; so the engine shows it verbatim.
    ///
    /// It also swaps the few characters the UI uses that none of the bundled fonts contain for one
    /// that the body font has, so they do not turn into "missing glyph" boxes on a device (the
    /// Editor hides the problem by falling back to operating-system fonts).
    /// Engine-free: exercised by the dotnet probe.
    /// </summary>
    public static class RichText
    {
        const string Open = "<noparse>", Close = "</noparse>";

        /// <summary>Returns the same string instance when nothing needs changing (the common case).</summary>
        public static string Sanitise(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            int first = -1;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if ((c == '<' && TagLength(s, i) == 0) || Substitute(c) != c) { first = i; break; }
            }
            if (first < 0) return s;

            var sb = new StringBuilder(s.Length + 32);
            sb.Append(s, 0, first);
            for (int i = first; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '<')
                {
                    int len = TagLength(s, i);
                    if (len > 0) { sb.Append(s, i, len); i += len - 1; }
                    else sb.Append(Open).Append('<').Append(Close);
                }
                else sb.Append(Substitute(c));
            }
            return sb.ToString();
        }

        /// <summary>Length of the contract tag starting at s[at] ('&lt;'), or 0 when it is not one.</summary>
        public static int TagLength(string s, int at)
        {
            if (Is(s, at, "<b>")) return 3;
            if (Is(s, at, "</b>")) return 4;
            if (Is(s, at, "<i>")) return 3;
            if (Is(s, at, "</i>")) return 4;
            if (Is(s, at, "</color>")) return 8;
            if (Is(s, at, "<color=#"))
            {
                int end = s.IndexOf('>', at + 8);
                int digits = end - (at + 8);
                if (end < 0 || (digits != 6 && digits != 8)) return 0;
                for (int i = at + 8; i < end; i++) if (!IsHex(s[i])) return 0;
                return end - at + 1;
            }
            return 0;
        }

        /// <summary>Characters used by the UI that no bundled font has -> the nearest one Chakra Petch does have.</summary>
        public static char Substitute(char c)
        {
            switch (c)
            {
                case '\u2588':              // FULL BLOCK (redaction bars, the terminal cursor)
                case '\u25AE':              // BLACK VERTICAL RECTANGLE
                case '\u25AC':              // BLACK RECTANGLE
                    return '\u25A0';        // BLACK SQUARE
                default: return c;
            }
        }

        static bool Is(string s, int at, string tag)
        {
            return at + tag.Length <= s.Length && string.CompareOrdinal(s, at, tag, 0, tag.Length) == 0;
        }

        static bool IsHex(char c)
        {
            return (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
        }
    }
}
