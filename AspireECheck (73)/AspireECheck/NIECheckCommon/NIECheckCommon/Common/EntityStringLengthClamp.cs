using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace NIECheckCommon.Common
{
    /// <summary>
    /// 在呼叫 SaveChangesAsync 前的最後防線：用反射掃描一個 entity 上所有標記
    /// [StringLength(n)] 或 [MaxLength(n)] 的 string 屬性，若目前值超出該上限就直接截斷。
    ///
    /// 背景：SignedDataMsgDB／TxListItem 有大量固定寬度欄位（rCodeDesc 300 碼、checkNo/drwrAcctNo/
    /// payingBkCod 9 碼、comment 80 碼、memoList 235 碼...等），但寫入這些欄位的值常常是動態組合出來的
    /// （例如把描述文字、型別名稱、例外訊息串在一起），或是透過 AutoMapper 從別的來源物件映射過來，
    /// 沒有人在寫入當下逐一核對長度。一旦超長，SaveChangesAsync 只會丟出內容完全不指名是哪個欄位的
    /// SqlException '字串或二進位資料會被截斷' - 這個 clamp 從根本上避免這整類錯誤，而不用每次都
    /// 重新用除錯器一個一個欄位去猜。
    ///
    /// BUGFIX: this used to only scan the passed-in object's own properties, explicitly NOT recursing
    /// into nested objects (its own comment said so: "each one needs its own separate call") - which
    /// meant every call site had to remember to separately clamp every nested navigation property by
    /// hand (SignedDataMsgDB.txListItem got its own explicit call; checkInfoDB's userSignedInfo/
    /// userUnsignedData/endorseSignedInfo/depositCheckInfo/etc. never did). A caller only has to miss
    /// one nested entity for SaveChangesAsync to throw the exact same unhelpful, columnless SqlException
    /// '字串或二進位資料會被截斷' this class exists to prevent - which is exactly what kept happening.
    /// Now recurses through the whole object graph reachable from the entity passed in (single nested
    /// reference-type properties, and collection navigation properties like ICollection&lt;Proof&gt;),
    /// with a reference-identity visited-set so a circular EF navigation graph (e.g. a child pointing
    /// back to its parent) can't cause infinite recursion. Existing call sites are unaffected - they
    /// still clamp everything they did before, this just also reaches what they used to miss.
    /// </summary>
    public static class EntityStringLengthClamp
    {
        public static void ClampStringLengths(object? entity)
        {
            var visited = new HashSet<object>(ReferenceEqualityComparer.Instance);
            ClampRecursive(entity, visited);
        }

        private static void ClampRecursive(object? entity, HashSet<object> visited)
        {
            if (entity == null) return;
            if (!visited.Add(entity)) return; // already processed this exact instance - cycle guard

            foreach (var prop in entity.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (prop.GetIndexParameters().Length > 0)
                    continue;
                if (!prop.CanRead)
                    continue;

                var propType = prop.PropertyType;

                if (propType == typeof(string))
                {
                    if (!prop.CanWrite)
                        continue;

                    int? maxLength = prop.GetCustomAttribute<StringLengthAttribute>()?.MaximumLength;
                    if (maxLength is null or <= 0)
                    {
                        var mla = prop.GetCustomAttribute<MaxLengthAttribute>();
                        if (mla?.Length > 0) maxLength = mla.Length;
                    }
                    if (maxLength is null or <= 0)
                        continue;

                    object? value;
                    try { value = prop.GetValue(entity); }
                    catch { continue; } // an indexer/throwing getter slipped past the checks above - skip it

                    if (value is string s && s.Length > maxLength.Value)
                    {
                        prop.SetValue(entity, s.Substring(0, maxLength.Value));
                    }
                    continue;
                }

                // Only reference types can hold a nested entity or a collection navigation property worth
                // recursing into - value types (int, bool, enum, DateTime, DateTimeOffset, Guid, decimal,
                // KeyValuePair<,> inside a dictionary, ...) never need it, and byte[] (e.g. RowVersion) is
                // a reference type but never holds a nested entity either.
                if (propType.IsValueType || propType == typeof(byte[]))
                    continue;

                object? child;
                try { child = prop.GetValue(entity); }
                catch { continue; } // an EF proxy/lazy-load getter that can't run outside its context, etc.

                if (child == null)
                    continue;

                // Collection navigation property (ICollection<T>, List<T>, arrays of a complex type, ...) -
                // recurse into each non-null, non-value-type element (skips a string[]/collection of value
                // types like KeyValuePair<,> automatically via the same value-type check as above).
                if (child is IEnumerable enumerable && propType != typeof(string))
                {
                    foreach (var item in enumerable)
                    {
                        if (item == null) continue;
                        var itemType = item.GetType();
                        if (itemType.IsValueType || itemType == typeof(string))
                            continue;
                        ClampRecursive(item, visited);
                    }
                    continue;
                }

                // Single nested reference-type navigation property (userSignedInfo, userUnsignedData,
                // endorseSignedInfo, depositCheckInfo, txListItem, ...).
                ClampRecursive(child, visited);
            }
        }
    }
}
