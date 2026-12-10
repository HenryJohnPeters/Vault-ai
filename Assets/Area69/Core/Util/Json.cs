using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace Area69
{
    /// <summary>
    /// Dependency-free JSON reader/writer plus a tiny reflection mapper over PUBLIC FIELDS.
    /// Supported: bool, int, uint, long, float, double, string, enums (as names), List&lt;T&gt;, T[],
    /// Dictionary&lt;string,T&gt; and nested classes with a public parameterless constructor.
    /// Unknown JSON members are ignored and missing members keep their defaults, which is what
    /// makes save migration painless. Works under IL2CPP provided the Core assembly is preserved
    /// (see Assets/Area69/link.xml).
    /// </summary>
    public static class Json
    {
        // ------------------------------------------------------------------ writing

        public static string Write(object value, bool pretty = false)
        {
            var sb = new StringBuilder(4096);
            WriteValue(sb, value, pretty, 0);
            return sb.ToString();
        }

        static void Indent(StringBuilder sb, bool pretty, int depth)
        {
            if (!pretty) return;
            sb.Append('\n');
            for (int i = 0; i < depth; i++) sb.Append("  ");
        }

        static void WriteValue(StringBuilder sb, object v, bool pretty, int depth)
        {
            if (v == null) { sb.Append("null"); return; }
            if (depth > 64) throw new InvalidOperationException("JSON nesting too deep (cycle?)");
            Type t = v.GetType();
            if (v is string) { WriteString(sb, (string)v); return; }
            if (v is bool) { sb.Append((bool)v ? "true" : "false"); return; }
            if (v is int) { sb.Append(((int)v).ToString(CultureInfo.InvariantCulture)); return; }
            if (v is long) { sb.Append(((long)v).ToString(CultureInfo.InvariantCulture)); return; }
            if (v is uint) { sb.Append(((uint)v).ToString(CultureInfo.InvariantCulture)); return; }
            if (v is float)
            {
                float f = (float)v;
                if (float.IsNaN(f) || float.IsInfinity(f)) f = 0;
                sb.Append(f.ToString("R", CultureInfo.InvariantCulture)); return;
            }
            if (v is double)
            {
                double d = (double)v;
                if (double.IsNaN(d) || double.IsInfinity(d)) d = 0;
                sb.Append(d.ToString("R", CultureInfo.InvariantCulture)); return;
            }
            if (t.IsEnum) { WriteString(sb, v.ToString()); return; }
            if (v is IDictionary)
            {
                var dict = (IDictionary)v;
                sb.Append('{');
                bool first = true;
                foreach (DictionaryEntry e in dict)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    Indent(sb, pretty, depth + 1);
                    WriteString(sb, Convert.ToString(e.Key, CultureInfo.InvariantCulture));
                    sb.Append(pretty ? ": " : ":");
                    WriteValue(sb, e.Value, pretty, depth + 1);
                }
                if (!first) Indent(sb, pretty, depth);
                sb.Append('}');
                return;
            }
            if (v is IEnumerable)
            {
                sb.Append('[');
                bool first = true;
                foreach (object o in (IEnumerable)v)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    WriteValue(sb, o, pretty, depth + 1);
                }
                sb.Append(']');
                return;
            }
            // plain object: public instance fields
            sb.Append('{');
            bool firstField = true;
            FieldInfo[] fields = FieldsOf(t);
            for (int i = 0; i < fields.Length; i++)
            {
                object fv = fields[i].GetValue(v);
                if (fv == null) continue;
                if (!firstField) sb.Append(',');
                firstField = false;
                Indent(sb, pretty, depth + 1);
                WriteString(sb, fields[i].Name);
                sb.Append(pretty ? ": " : ":");
                WriteValue(sb, fv, pretty, depth + 1);
            }
            if (!firstField) Indent(sb, pretty, depth);
            sb.Append('}');
        }

        static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 32) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else if (char.IsHighSurrogate(c) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1])) { sb.Append(c).Append(s[i + 1]); i++; }
                        // An unpaired surrogate (a name cut in the middle of an emoji) has no UTF-8 form: written raw, the
                        // file store would turn it into U+FFFD and the save would fail its checksum. Escaped, it is plain ASCII.
                        else if (char.IsSurrogate(c)) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        static readonly Dictionary<Type, FieldInfo[]> fieldCache = new Dictionary<Type, FieldInfo[]>();

        static FieldInfo[] FieldsOf(Type t)
        {
            FieldInfo[] f;
            lock (fieldCache)
            {
                if (!fieldCache.TryGetValue(t, out f))
                {
                    var all = t.GetFields(BindingFlags.Public | BindingFlags.Instance);
                    var keep = new List<FieldInfo>();
                    for (int i = 0; i < all.Length; i++)
                        if (!all[i].IsNotSerialized && !all[i].IsInitOnly && !all[i].IsLiteral) keep.Add(all[i]);
                    f = keep.ToArray();
                    fieldCache[t] = f;
                }
            }
            return f;
        }

        // ------------------------------------------------------------------ parsing (to generic tree)

        /// <summary>Parses into Dictionary&lt;string,object&gt; / List&lt;object&gt; / string / double / bool / null.</summary>
        public static object Parse(string json)
        {
            if (json == null) throw new FormatException("null json");
            int i = 0;
            object v = ParseValue(json, ref i, 0);
            SkipWs(json, ref i);
            if (i != json.Length) throw new FormatException("Trailing characters in JSON at " + i);
            return v;
        }

        static void SkipWs(string s, ref int i)
        {
            while (i < s.Length) { char c = s[i]; if (c == ' ' || c == '\n' || c == '\r' || c == '\t') i++; else break; }
        }

        static object ParseValue(string s, ref int i, int depth)
        {
            if (depth > 96) throw new FormatException("JSON too deep");
            SkipWs(s, ref i);
            if (i >= s.Length) throw new FormatException("Unexpected end of JSON");
            char c = s[i];
            if (c == '{')
            {
                i++;
                var d = new Dictionary<string, object>();
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == '}') { i++; return d; }
                while (true)
                {
                    SkipWs(s, ref i);
                    string key = ParseString(s, ref i);
                    SkipWs(s, ref i);
                    if (i >= s.Length || s[i] != ':') throw new FormatException("Expected ':' at " + i);
                    i++;
                    d[key] = ParseValue(s, ref i, depth + 1);
                    SkipWs(s, ref i);
                    if (i >= s.Length) throw new FormatException("Unterminated object");
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == '}') { i++; return d; }
                    throw new FormatException("Expected ',' or '}' at " + i);
                }
            }
            if (c == '[')
            {
                i++;
                var l = new List<object>();
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ']') { i++; return l; }
                while (true)
                {
                    l.Add(ParseValue(s, ref i, depth + 1));
                    SkipWs(s, ref i);
                    if (i >= s.Length) throw new FormatException("Unterminated array");
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == ']') { i++; return l; }
                    throw new FormatException("Expected ',' or ']' at " + i);
                }
            }
            if (c == '"') return ParseString(s, ref i);
            if (c == 't' && string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (c == 'f' && string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (c == 'n' && string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            int start = i;
            while (i < s.Length)
            {
                char n = s[i];
                if ((n >= '0' && n <= '9') || n == '-' || n == '+' || n == '.' || n == 'e' || n == 'E') i++; else break;
            }
            if (i == start) throw new FormatException("Unexpected character '" + c + "' at " + i);
            double num;
            if (!double.TryParse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture, out num))
                throw new FormatException("Bad number at " + start);
            return num;
        }

        static string ParseString(string s, ref int i)
        {
            if (i >= s.Length || s[i] != '"') throw new FormatException("Expected string at " + i);
            i++;
            var sb = new StringBuilder();
            while (true)
            {
                if (i >= s.Length) throw new FormatException("Unterminated string");
                char c = s[i++];
                if (c == '"') break;
                if (c == '\\')
                {
                    if (i >= s.Length) throw new FormatException("Bad escape");
                    char e = s[i++];
                    switch (e)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'u':
                            if (i + 4 > s.Length) throw new FormatException("Bad unicode escape");
                            sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                            i += 4;
                            break;
                        default: sb.Append(e); break;
                    }
                }
                else sb.Append(c);
            }
            return sb.ToString();
        }

        // ------------------------------------------------------------------ mapping tree -> objects

        public static T Read<T>(string json) where T : class
        {
            return (T)Map(Parse(json), typeof(T));
        }

        /// <summary>Overlays JSON members onto an existing object (used for balance overrides).</summary>
        public static void Overlay(string json, object target)
        {
            var tree = Parse(json) as Dictionary<string, object>;
            if (tree == null || target == null) return;
            Fill(target, tree);
        }

        static void Fill(object target, Dictionary<string, object> tree)
        {
            FieldInfo[] fields = FieldsOf(target.GetType());
            for (int i = 0; i < fields.Length; i++)
            {
                object raw;
                if (!tree.TryGetValue(fields[i].Name, out raw)) continue;
                try
                {
                    object val = Map(raw, fields[i].FieldType);
                    if (val != null || !fields[i].FieldType.IsValueType) fields[i].SetValue(target, val);
                }
                catch (Exception)
                {
                    // A single malformed member must never make the whole save unreadable.
                }
            }
        }

        static object Map(object raw, Type t)
        {
            if (raw == null) return t.IsValueType ? Activator.CreateInstance(t) : null;
            if (t == typeof(string)) return raw as string ?? Convert.ToString(raw, CultureInfo.InvariantCulture);
            if (t == typeof(bool)) return raw is bool ? (bool)raw : false;
            if (t == typeof(int)) return (int)ClampD(ToD(raw), int.MinValue, int.MaxValue);
            if (t == typeof(long)) return (long)ClampD(ToD(raw), long.MinValue, long.MaxValue);
            if (t == typeof(uint)) return (uint)ClampD(ToD(raw), 0, uint.MaxValue);
            if (t == typeof(float)) return (float)ToD(raw);
            if (t == typeof(double)) return ToD(raw);
            if (t.IsEnum)
            {
                string name = raw as string;
                if (name != null && Enum.IsDefined(t, name)) return Enum.Parse(t, name);
                if (raw is double) return Enum.ToObject(t, (int)(double)raw);
                return Activator.CreateInstance(t);
            }
            if (t.IsArray)
            {
                var src = raw as List<object>;
                Type et = t.GetElementType();
                if (src == null) return Array.CreateInstance(et, 0);
                Array arr = Array.CreateInstance(et, src.Count);
                for (int i = 0; i < src.Count; i++) arr.SetValue(Map(src[i], et), i);
                return arr;
            }
            if (typeof(IList).IsAssignableFrom(t) && t.IsGenericType)
            {
                var list = (IList)Activator.CreateInstance(t);
                var src = raw as List<object>;
                Type et = t.GetGenericArguments()[0];
                if (src != null) for (int i = 0; i < src.Count; i++) list.Add(Map(src[i], et));
                return list;
            }
            if (typeof(IDictionary).IsAssignableFrom(t) && t.IsGenericType)
            {
                var dict = (IDictionary)Activator.CreateInstance(t);
                var src = raw as Dictionary<string, object>;
                Type[] ga = t.GetGenericArguments();
                if (src != null)
                    foreach (var kv in src)
                    {
                        object key = kv.Key;
                        if (ga[0] == typeof(int)) { int ik; if (!int.TryParse(kv.Key, NumberStyles.Integer, CultureInfo.InvariantCulture, out ik)) continue; key = ik; }
                        dict[key] = Map(kv.Value, ga[1]);
                    }
                return dict;
            }
            var tree = raw as Dictionary<string, object>;
            if (tree == null) return null;
            object obj = Activator.CreateInstance(t);
            Fill(obj, tree);
            return obj;
        }

        static double ToD(object raw)
        {
            if (raw is double) return (double)raw;
            if (raw is bool) return (bool)raw ? 1 : 0;
            var s = raw as string;
            double d;
            if (s != null && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out d)) return d;
            return 0;
        }

        static double ClampD(double v, double lo, double hi)
        {
            if (double.IsNaN(v)) return 0;
            return v < lo ? lo : (v > hi ? hi : v);
        }
    }
}
