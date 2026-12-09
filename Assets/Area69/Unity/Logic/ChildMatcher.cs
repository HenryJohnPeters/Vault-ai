using System;
using System.Collections.Generic;

namespace Area69.Unity
{
    /// <summary>
    /// The engine-free half of the UI diff: decides which previous child each new child re-uses.
    ///
    /// Rules (the contract hosts share):
    ///   * a child WITH a key matches the previous sibling with the same key and the same kind;
    ///   * a child WITHOUT a key matches the previous un-keyed sibling at the same index when the kind
    ///     is the same, otherwise the next unused un-keyed sibling of that kind (so inserting a
    ///     conditional element does not rebuild everything after it);
    ///   * anything unmatched is created, and every unused previous child is removed.
    /// No Unity types here so the algorithm can be exercised with plain dotnet.
    /// </summary>
    public sealed class ChildMatcher
    {
        readonly Dictionary<string, int> keyed = new Dictionary<string, int>();
        readonly Stack<int[]> intPool = new Stack<int[]>();
        readonly Stack<bool[]> boolPool = new Stack<bool[]>();

        /// <summary>Result buffers are rented: hand them back with <see cref="Return"/> when done.</summary>
        public struct Result
        {
            /// <summary>For each new child: index of the previous child it re-uses, or -1 to create.</summary>
            public int[] match;
            /// <summary>For each previous child: true when some new child re-uses it (false = remove).</summary>
            public bool[] used;
        }

        public Result Match<TOld, TNew>(IList<TOld> olds, IList<TNew> news,
            Func<TOld, int> oldKind, Func<TOld, string> oldKey,
            Func<TNew, int> newKind, Func<TNew, string> newKey)
        {
            int oc = olds == null ? 0 : olds.Count, nc = news == null ? 0 : news.Count;
            var res = new Result { match = RentInt(nc), used = RentBool(oc) };
            for (int i = 0; i < nc; i++) res.match[i] = -1;
            for (int j = 0; j < oc; j++) res.used[j] = false;
            if (oc == 0 || nc == 0) return res;

            keyed.Clear();
            for (int j = 0; j < oc; j++)
            {
                string k = oldKey(olds[j]);
                if (k != null && !keyed.ContainsKey(k)) keyed[k] = j;
            }

            // pass A: keys, and un-keyed children that kept their index
            for (int i = 0; i < nc; i++)
            {
                TNew n = news[i];
                string k = newKey(n);
                if (k != null)
                {
                    int j;
                    if (keyed.TryGetValue(k, out j) && !res.used[j] && oldKind(olds[j]) == newKind(n))
                    {
                        res.match[i] = j; res.used[j] = true;
                    }
                }
                else if (i < oc && !res.used[i] && oldKey(olds[i]) == null && oldKind(olds[i]) == newKind(n))
                {
                    res.match[i] = i; res.used[i] = true;
                }
            }

            // pass B: remaining un-keyed children take the next free un-keyed sibling of their kind
            int cursor = 0;
            for (int i = 0; i < nc; i++)
            {
                if (res.match[i] >= 0) continue;
                TNew n = news[i];
                if (newKey(n) != null) continue;
                int kind = newKind(n);
                while (cursor < oc && (res.used[cursor] || oldKey(olds[cursor]) != null)) cursor++;
                for (int j = cursor; j < oc; j++)
                {
                    if (res.used[j] || oldKey(olds[j]) != null || oldKind(olds[j]) != kind) continue;
                    res.match[i] = j; res.used[j] = true;
                    break;
                }
            }
            keyed.Clear();
            return res;
        }

        public void Return(Result r)
        {
            if (r.match != null && intPool.Count < 64) intPool.Push(r.match);
            if (r.used != null && boolPool.Count < 64) boolPool.Push(r.used);
        }

        int[] RentInt(int n)
        {
            if (intPool.Count > 0 && intPool.Peek().Length >= n) return intPool.Pop();
            return new int[Math.Max(8, n + (n >> 1))];
        }

        bool[] RentBool(int n)
        {
            if (boolPool.Count > 0 && boolPool.Peek().Length >= n) return boolPool.Pop();
            return new bool[Math.Max(8, n + (n >> 1))];
        }
    }
}
