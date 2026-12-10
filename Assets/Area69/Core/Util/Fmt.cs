using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Area69
{
    /// <summary>Formatting helpers shared by the simulation, the UI and the tests.</summary>
    public static class Fmt
    {
        /// <summary>Compact duration: "45s", "12m 05s", "3h 20m", "2d 4h".</summary>
        public static string Time(double seconds)
        {
            if (seconds < 0) seconds = 0;
            long s = (long)Math.Ceiling(seconds);
            if (s < 60) return s + "s";
            if (s < 3600) return (s / 60) + "m " + (s % 60).ToString("00") + "s";
            if (s < 86400) return (s / 3600) + "h " + ((s % 3600) / 60).ToString("00") + "m";
            return (s / 86400) + "d " + ((s % 86400) / 3600) + "h";
        }

        /// <summary>Compact number: 950, 1.2K, 34K, 1.5M.</summary>
        public static string Num(double v)
        {
            double a = Math.Abs(v);
            if (a < 1000) return Math.Floor(v + 1e-6).ToString(CultureInfo.InvariantCulture);
            if (a < 10000) return (Math.Floor(v / 100) / 10).ToString("0.#", CultureInfo.InvariantCulture) + "K";
            if (a < 1000000) return Math.Floor(v / 1000).ToString(CultureInfo.InvariantCulture) + "K";
            return (Math.Floor(v / 100000) / 10).ToString("0.#", CultureInfo.InvariantCulture) + "M";
        }

        /// <summary>
        /// A signed amount: "+12", "-3", "+1.2K". An amount that prints as nothing (anything that rounds to 0, a
        /// tiny loss included) is a plain "0" with no sign: there is no such thing as "-0".
        /// </summary>
        public static string Signed(double v)
        {
            string body = Num(Math.Abs(v));
            if (body == "0") return "0";
            return (v >= 0 ? "+" : "-") + body;
        }

        public static string Pct(double f) { return Math.Round(f * 100).ToString(CultureInfo.InvariantCulture) + "%"; }

        /// <summary>
        /// A rate per minute: "+12/m", "-0.4/m". A rate too small to show at this precision, in either direction,
        /// is "0/m" with no sign, never "-0/m" or "+0/m".
        /// </summary>
        public static string Rate(double perMin)
        {
            double a = Math.Abs(perMin);
            string body = a >= 10 ? Math.Round(a).ToString(CultureInfo.InvariantCulture) : a.ToString("0.#", CultureInfo.InvariantCulture);
            if (body == "0" || double.IsNaN(perMin)) return "0/m";
            return (perMin >= 0 ? "+" : "-") + body + "/m";
        }

        /// <summary>
        /// Replaces {key} placeholders. Unknown keys are left visible so content bugs are obvious. A value that starts
        /// with "The " (several species are called "The Something") loses it when the template already put "the",
        /// "One" or "No" in front, so "the {species}" reads "the Goose", not "the The Goose".
        /// </summary>
        public static string Fill(string template, IDictionary<string, string> vars)
        {
            if (string.IsNullOrEmpty(template) || vars == null || template.IndexOf('{') < 0) return template;
            var sb = new StringBuilder(template.Length + 32);
            int i = 0;
            while (i < template.Length)
            {
                char c = template[i];
                if (c == '{')
                {
                    int end = template.IndexOf('}', i + 1);
                    if (end > i)
                    {
                        string key = template.Substring(i + 1, end - i - 1);
                        string val;
                        if (vars.TryGetValue(key, out val))
                        {
                            if (val != null && val.StartsWith("The ", StringComparison.Ordinal) && val.Length > 4 && EndsWithArticle(sb)) val = val.Substring(4);
                            sb.Append(val); i = end + 1; continue;
                        }
                    }
                }
                sb.Append(c);
                i++;
            }
            return sb.ToString();
        }

        static readonly string[] Articles = { "the ", "The ", "One ", "one ", "No ", "no " };

        static bool EndsWithArticle(StringBuilder sb)
        {
            foreach (var w in Articles)
            {
                int start = sb.Length - w.Length;
                if (start < 0) continue;
                bool match = true;
                for (int k = 0; k < w.Length && match; k++) match = sb[start + k] == w[k];
                if (match && (start == 0 || !char.IsLetter(sb[start - 1]))) return true;
            }
            return false;
        }

        /// <summary>"the Goose" for "The Goose", "the Moist Gary" for "Moist Gary": a name after "Mungo the ...".</summary>
        public static string WithThe(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            return "the " + (name.StartsWith("The ", StringComparison.Ordinal) && name.Length > 4 ? name.Substring(4) : name);
        }

        /// <summary>"a Moist Gary", "an Escape Artist", and "The Goose" as it is: a species name after "it is ...".</summary>
        public static string WithA(string name)
        {
            if (string.IsNullOrEmpty(name) || name.StartsWith("The ", StringComparison.Ordinal)) return name;
            return ("AEIOUaeiou".IndexOf(name[0]) >= 0 ? "an " : "a ") + name;
        }

        public static string Cap(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return char.ToUpperInvariant(s[0]) + s.Substring(1);
        }

        /// <summary>
        /// Cuts a player-typed name to at most <paramref name="max"/> UTF-16 units without splitting an emoji or
        /// other surrogate pair (half a pair shows as a broken glyph and has no UTF-8 form). Trailing spaces left by
        /// the cut are trimmed.
        /// </summary>
        public static string ClipName(string name, int max)
        {
            if (name == null || name.Length <= max) return name;
            int n = max;
            if (n > 0 && char.IsHighSurrogate(name[n - 1])) n--;
            return name.Substring(0, n).TrimEnd();
        }

        public static string Plural(int n, string singular, string plural = null)
        {
            return n + " " + (n == 1 ? singular : (plural ?? singular + "s"));
        }

        /// <summary>Local calendar day key, e.g. 20261209. Used for daily cycles.</summary>
        public static int DateKey(DateTime local) { return local.Year * 10000 + local.Month * 100 + local.Day; }

        /// <summary>Week key that changes every Monday (days since a fixed Monday / 7).</summary>
        public static int WeekKey(DateTime local)
        {
            var epoch = new DateTime(2024, 1, 1); // a Monday
            return (int)Math.Floor((local.Date - epoch).TotalDays / 7.0);
        }
    }
}
