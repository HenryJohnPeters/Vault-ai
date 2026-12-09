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

        public static string Signed(double v)
        {
            return (v >= 0 ? "+" : "-") + Num(Math.Abs(v));
        }

        public static string Pct(double f) { return Math.Round(f * 100).ToString(CultureInfo.InvariantCulture) + "%"; }

        public static string Rate(double perMin)
        {
            double a = Math.Abs(perMin);
            string body = a >= 10 ? Math.Round(a).ToString(CultureInfo.InvariantCulture) : a.ToString("0.#", CultureInfo.InvariantCulture);
            return (perMin >= 0 ? "+" : "-") + body + "/m";
        }

        /// <summary>Replaces {key} placeholders. Unknown keys are left visible so content bugs are obvious.</summary>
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
                        if (vars.TryGetValue(key, out val)) { sb.Append(val); i = end + 1; continue; }
                    }
                }
                sb.Append(c);
                i++;
            }
            return sb.ToString();
        }

        public static string Cap(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return char.ToUpperInvariant(s[0]) + s.Substring(1);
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
