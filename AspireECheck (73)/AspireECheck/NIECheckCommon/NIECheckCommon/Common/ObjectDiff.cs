using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace NIECheckCommon.Common
{
    public record PropertyDifference(string PropertyName, object? ValueA, object? ValueB);

    public static class ObjectDiff
    {
        public static List<PropertyDifference> GetDifferences<TA, TB>(TA a, TB b, BindingFlags flags = BindingFlags.Public | BindingFlags.Instance)
        {
            var diffs = new List<PropertyDifference>();

            if (a == null || b == null)
            {
                // 如果其中一個為 null，列出對方所有屬性（視需求可改）
                if (a == null && b == null) return diffs;
                var nonNull = a ?? (object?)b;
                var props = nonNull!.GetType().GetProperties(flags).Where(p => p.GetIndexParameters().Length == 0);
                foreach (var p in props)
                {
                    var val = p.GetValue(nonNull);
                    if (a == null)
                        diffs.Add(new PropertyDifference(p.Name, null, val));
                    else
                        diffs.Add(new PropertyDifference(p.Name, val, null));
                }
                return diffs;
            }

            var propsA = typeof(TA).GetProperties(flags).Where(p => p.GetIndexParameters().Length == 0).ToDictionary(p => p.Name, p => p);
            var propsB = typeof(TB).GetProperties(flags).Where(p => p.GetIndexParameters().Length == 0).ToDictionary(p => p.Name, p => p);

            var commonNames = propsA.Keys.Intersect(propsB.Keys, StringComparer.Ordinal);

            foreach (var name in commonNames)
            {
                if (name == "Id") continue;
                if (name == "RowRevision") continue;
                var pa = propsA[name];
                var pb = propsB[name];

                object? va = pa.GetValue(a);
                object? vb = pb.GetValue(b);

                if (!ValuesEqual(va, vb))
                {
                    diffs.Add(new PropertyDifference(name, va, vb));
                }
            }

            return diffs;
        }

        private static bool ValuesEqual(object? a, object? b)
        {
            if (ReferenceEquals(a, b)) return true;
            if (a == null || b == null) return false;

            // 如果型別不同但都為 IConvertible，嘗試轉換再比較（保守）
            if (a.GetType() != b.GetType() && a is IConvertible && b is IConvertible)
            {
                try
                {
                    var bAsA = Convert.ChangeType(b, a.GetType());
                    return Equals(a, bAsA);
                }
                catch
                {
                    // ignore convert errors -> treat as not equal
                }
            }

            // 字串用 Equals
            if (a is string || b is string)
                return string.Equals(a?.ToString(), b?.ToString(), StringComparison.Ordinal);

            // 集合（非 string 的 IEnumerable），逐一比較元素
            if (a is IEnumerable ea && b is IEnumerable eb && !(a is string) && !(b is string))
            {
                return EnumerablesEqual(ea, eb);
            }

            // 預設物件相等比較
            return Equals(a, b);
        }

        private static bool EnumerablesEqual(IEnumerable a, IEnumerable b)
        {
            var enumA = a.GetEnumerator();
            var enumB = b.GetEnumerator();

            while (true)
            {
                var hasA = enumA.MoveNext();
                var hasB = enumB.MoveNext();
                if (!hasA && !hasB) return true;
                if (hasA != hasB) return false;
                var curA = enumA.Current;
                var curB = enumB.Current;
                if (!ValuesEqual(curA, curB)) return false;
            }
        }
    }
}