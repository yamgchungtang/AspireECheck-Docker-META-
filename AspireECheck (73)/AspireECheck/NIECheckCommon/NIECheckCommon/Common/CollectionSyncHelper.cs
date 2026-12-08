//\Common\CollectionSyncHelper.cs
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.EntityFrameworkCore;

namespace NIECheckCommon.Common
{
    /// <summary>
    /// Entity Framework 集合同步工具類別
    /// 提供自動同步父實體集合屬性的功能，處理新增、更新、刪除子實體，
    /// 適用於 Web API PATCH/PUT 操作中的複雜實體更新場景。
    /// </summary>
    /// <remarks>
    /// <para><strong>主要功能：</strong></para>
    /// <list type="bullet">
    ///   <item><description>自動比對子集合的 Id 欄位</description></item>
    ///   <item><description>更新現有子實體的純量屬性</description></item>
    ///   <item><description>新增沒有 Id 或 Id 為預設值的子實體</description></item>
    ///   <item><description>刪除不在新集合中的子實體</description></item>
    ///   <item><description>自動設定外鍵欄位</description></item>
    ///   <item><description>使用反射掃描所有 List&lt;T&gt; 屬性</description></item>
    /// </list>
    /// <para><strong>使用場景：</strong></para>
    /// <list type="bullet">
    ///   <item>Web API 更新操作（PATCH/PUT）</item>
    ///   <item>複雜實體圖的批次更新</item>
    ///   <item>一對多關聯的完整同步</item>
    ///   <item>避免手動處理集合的 Add/Update/Remove</item>
    /// </list>
    /// <para><strong>⚠️ 重要假設：</strong></para>
    /// <list type="bullet">
    ///   <item>子實體必須有 <strong>Id</strong> 屬性</item>
    ///   <item>外鍵命名遵循慣例：<c>{ParentTypeName}Id</c> 或 <c>CheckInfoDBId</c></item>
    ///   <item>集合屬性名稱以指定前綴開頭（預設為 "list"）</item>
    ///   <item>Id 為預設值（0, null）視為新增</item>
    /// </list>
    /// </remarks>
    /// <example>
    /// <code>
    /// // 典型的 API PATCH 操作
    /// [HttpPatch("{id}")]
    /// public async Task&lt;IActionResult&gt; PatchOrder(int id, OrderDto dto)
    /// {
    ///     var existing = await _context.Orders
    ///         .Include(o => o.OrderItems)
    ///         .FirstAsync(o => o.Id == id);
    ///     
    ///     // 更新基本屬性
    ///     _context.Entry(existing).CurrentValues.SetValues(dto);
    ///     
    ///     // 自動同步所有子集合（新增、更新、刪除）
    ///     _context.SyncChildCollections(existing, dto);
    ///     
    ///     await _context.SaveChangesAsync();
    ///     return Ok(existing);
    /// }
    /// </code>
    /// </example>
    public static class CollectionSyncHelper
    {
        /// <summary>
        /// 自動同步父實體的所有子集合屬性（擴充方法）
        /// </summary>
        /// <typeparam name="TParent">父實體型別</typeparam>
        /// <param name="context">Entity Framework DbContext 實例</param>
        /// <param name="existing">現有的父實體（從資料庫載入，包含子集合）</param>
        /// <param name="incoming">新的父實體（通常來自 API 請求）</param>
        /// <param name="listPrefix">集合屬性名稱前綴（預設為 "list"，不區分大小寫）</param>
        /// <remarks>
        /// <para><strong>同步邏輯：</strong></para>
        /// <list type="number">
        ///   <item><description>掃描父實體的所有 <c>List&lt;T&gt;</c> 屬性（名稱以 listPrefix 開頭）</description></item>
        ///   <item><description>對每個集合，建立 existing 的 Id → 實體的映射表</description></item>
        ///   <item><description>遍歷 incoming 集合：</description>
        ///     <list type="bullet">
        ///       <item>若 Id 為預設值（0, null）→ 視為<strong>新增</strong>，加入 existing 集合</item>
        ///       <item>若 Id 存在於 existing 映射表 → <strong>更新</strong>純量屬性</item>
        ///       <item>若 Id 不存在於 existing 但有值 → <strong>附加</strong>到集合（EF 會追蹤）</item>
        ///     </list>
        ///   </item>
        ///   <item><description>刪除 existing 中不在 incoming 集合的實體（呼叫 <c>DbContext.Remove</c>）</description></item>
        ///   <item><description>對新增和附加的實體，自動設定外鍵欄位</description></item>
        /// </list>
        /// <para><strong>Id 判斷規則：</strong></para>
        /// <list type="bullet">
        ///   <item><strong>預設值（新增）:</strong> 0（數值型別）、null（參考型別）</item>
        ///   <item><strong>更新:</strong> Id 存在於 existing 集合中</item>
        ///   <item><strong>附加:</strong> Id 有值但不在 existing 集合中（可能是延遲載入的實體）</item>
        ///   <item><strong>刪除:</strong> existing 中有值的 Id，但不在 incoming 集合中</item>
        /// </list>
        /// <para><strong>外鍵設定：</strong></para>
        /// 對於新增和附加的子實體，嘗試設定以下外鍵欄位（按順序）：
        /// <list type="number">
        ///   <item><c>{ParentTypeName}Id</c> - 例如：OrderId, CustomerId, ProductId</item>
        ///   <item><c>CheckInfoDBId</c> - 專案特定的外鍵欄位</item>
        /// </list>
        /// <para><strong>⚠️ 注意事項：</strong></para>
        /// <list type="bullet">
        ///   <item>必須先用 <c>Include()</c> 載入 existing 的子集合</item>
        ///   <item>不處理多對多關聯（只處理一對多）</item>
        ///   <item>不處理循環參照</item>
        ///   <item>更新時使用 <c>SetValues</c>，不會更新導覽屬性</item>
        ///   <item>需要在同步後呼叫 <c>SaveChangesAsync()</c></item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// // 範例 1: 基本使用
        /// var existing = await _context.Orders
        ///     .Include(o => o.listOrderItems)  // 必須 Include
        ///     .FirstAsync(o => o.Id == 1);
        /// 
        /// var incoming = new Order
        /// {
        ///     Id = 1,
        ///     listOrderItems = new List&lt;OrderItem&gt;
        ///     {
        ///         new OrderItem { Id = 0, ProductName = "New" },      // 新增（Id=0）
        ///         new OrderItem { Id = 10, ProductName = "Updated" }, // 更新（Id存在）
        ///         // Id=11 的項目不在此 → 會被刪除
        ///     }
        /// };
        /// 
        /// _context.SyncChildCollections(existing, incoming);
        /// await _context.SaveChangesAsync();
        /// 
        /// // 範例 2: 完整的 API Controller
        /// [HttpPatch("{id}")]
        /// public async Task&lt;IActionResult&gt; PatchCustomer(int id, CustomerDto dto)
        /// {
        ///     var existing = await _context.Customers
        ///         .Include(c => c.listOrders)
        ///             .ThenInclude(o => o.listOrderItems)
        ///         .Include(c => c.listAddresses)
        ///         .FirstOrDefaultAsync(c => c.Id == id);
        ///     
        ///     if (existing == null) return NotFound();
        ///     
        ///     // 更新父實體基本屬性
        ///     _context.Entry(existing).CurrentValues.SetValues(dto);
        ///     
        ///     // 自動同步所有 "list" 開頭的集合
        ///     // listOrders, listAddresses, listOrderItems 都會被處理
        ///     _context.SyncChildCollections(existing, dto);
        ///     
        ///     await _context.SaveChangesAsync();
        ///     return Ok(existing);
        /// }
        /// 
        /// // 範例 3: 自訂前綴
        /// // 假設集合命名為：itemsProducts, itemsCategories
        /// _context.SyncChildCollections(existing, incoming, "items");
        /// 
        /// // 範例 4: 處理空集合
        /// var dto = new Order { Id = 1, listOrderItems = new List&lt;OrderItem&gt;() };
        /// _context.SyncChildCollections(existing, dto);
        /// // 會刪除 existing 所有的 OrderItems
        /// 
        /// // 範例 5: 處理 null 集合
        /// var dto2 = new Order { Id = 1, listOrderItems = null };
        /// _context.SyncChildCollections(existing, dto2);
        /// // 會保留 existing 的 OrderItems（不處理 null）
        /// </code>
        /// </example>
        /// <exception cref="InvalidOperationException">當子實體沒有 Id 屬性時（內部跳過，不拋出）</exception>
        /// <seealso cref="TrySetParentFk{TParent}(TParent, object)"/>
        public static void SyncChildCollections<TParent>(this DbContext context, TParent existing, TParent incoming, string listPrefix = "list")
            where TParent : class
        {
            if (existing == null || incoming == null) return;

            var parentType = typeof(TParent);
            var props = parentType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.PropertyType.IsGenericType
                         && p.PropertyType.GetGenericTypeDefinition() == typeof(List<>)
                         && p.Name.StartsWith(listPrefix, StringComparison.OrdinalIgnoreCase));

            foreach (var prop in props)
            {
                var childType = prop.PropertyType.GetGenericArguments()[0];
                var idProp = childType.GetProperty("Id", BindingFlags.Public | BindingFlags.Instance);
                if (idProp == null) continue; // 需要 Id 屬性才能比較

                var existingList = prop.GetValue(existing) as IList;
                var incomingList = prop.GetValue(incoming) as IEnumerable;

                if (incomingList == null)
                {
                    // 如果 incoming 為 null，跳過（或選擇清空）
                    continue;
                }

                // existing and incoming can be the EXACT SAME tracked object graph when both
                // were resolved from the same scoped DbContext for the same key (EF's identity
                // map) - e.g. IssueController builds up checkDBExExisted, Add()s a new child row
                // onto one of its own collections, then calls
                // PutCheckDBEx(checkDBExExisted.Id, checkDBExExisted); the "existing" this method
                // loads via (First|Single)OrDefaultAsync resolves to that SAME tracked instance
                // instead of a fresh one, so existingList and incomingList end up being literally
                // the same List<T>. Continuing below would enumerate incomingList while also
                // Add()-ing to that SAME list (existingList), which throws "Collection was
                // modified; enumeration operation may not execute." There's also nothing to sync
                // in that case: incoming's collection already IS existing's collection, so
                // whatever the caller added/removed on it is already reflected.
                if (ReferenceEquals(existingList, incomingList))
                {
                    continue;
                }

                // 確保 existingList 非 null
                if (existingList == null)
                {
                    existingList = (IList)Activator.CreateInstance(prop.PropertyType)!;
                    prop.SetValue(existing, existingList);
                }

                // 建立 existing map by id
                var existingById = new Dictionary<object, object>();
                foreach (var e in existingList)
                {
                    var key = idProp.GetValue(e) ?? GetDefault(idProp.PropertyType);
                    existingById[key] = e;
                }

                var incomingIds = new HashSet<object>();

                foreach (var incObj in incomingList)
                {
                    var incIdObj = idProp.GetValue(incObj);
                    var incId = incIdObj ?? GetDefault(idProp.PropertyType);

                    // 判斷是否為新增（id == default 或 null）
                    var isNew = IsDefaultValue(incId, idProp.PropertyType);

                    if (isNew)
                    {
                        // 嘗試設定 FK（若 child 有 {ParentTypeName}Id 或 CheckInfoDBId）
                        TrySetParentFk(existing, incObj);
                        existingList.Add(incObj);
                    }
                    else
                    {
                        incomingIds.Add(incId);

                        if (existingById.TryGetValue(incId, out var existChild))
                        {
                            // 更新純量欄位
                            context.Entry(existChild).CurrentValues.SetValues(incObj);

                            // 2026-10-23 修正：CurrentValues.SetValues(incObj) 是依「屬性名稱」用反射逐一
                            // 複製，[JsonIgnore]（System.Text.Json／Newtonsoft 皆同）只影響 JSON 序列化，
                            // 完全不影響這裡的反射比對——如果 child 的外鍵欄位本身是 [JsonIgnore]（這個
                            // repo 裡每一個子集合型別的 FK 欄位都是這樣宣告的，例如
                            // UnsignedData8DBProcessed.UnsignedData8DBId），incoming（從 PUT 請求 body
                            // 反序列化出來、原始資料是 GET／Query 回應 JSON，一樣不含這個欄位）裡這個欄位
                            // 一定是型別預設值（數值型別是 0），SetValues 會把這個 0 原樣覆蓋到已經追蹤、
                            // 原本指著正確 parent Id 的 existChild 上，SaveChangesAsync 存檔時外鍵就被
                            // 錯誤清空成 0——這正是「新增處理記錄按鈕，history 原本是空的不會出錯，
                            // history 裡已經有舊記錄時才會在存檔時出錯」的根源：沒有既有子項目時完全不會
                            // 走到這個「更新」分支，只有已經有至少一筆既有子項目、同時被原樣送回時才會被
                            // 這個 bug 影響。在這裡重新呼叫一次 TrySetParentFk（對象換成已追蹤的
                            // existChild，不是剛剛被拿來覆蓋它的 incObj），把外鍵重新設回 existing 自己的
                            // Id，蓋掉上一行 SetValues 可能清空的錯誤值——這個方法本來就是給「新增」分支用
                            // 的，這裡是同一個方法在「更新」分支的自我修正用法，不是新增一個方法。
                            TrySetParentFk(existing, existChild);
                        }
                        else
                        {
                            // incoming 指向一個未被載入的 child（直接加入，EF 會追蹤）
                            TrySetParentFk(existing, incObj);
                            existingList.Add(incObj);
                        }
                    }
                }

                // 刪除 existing 裡不在 incoming 的項目
                var toRemove = new List<object>();
                foreach (var e in existingList)
                {
                    var key = idProp.GetValue(e) ?? GetDefault(idProp.PropertyType);
                    if (IsDefaultValue(key, idProp.PropertyType)) continue; // 新增暫無 id，不移除
                    if (!incomingIds.Contains(key))
                        toRemove.Add(e);
                }

                foreach (var r in toRemove)
                {
                    existingList.Remove(r);
                    context.Remove(r);
                }
            }
        }

        /// <summary>
        /// 自動同步父實體的指定子集合屬性（以完整屬性名稱比對）
        /// </summary>
        /// <typeparam name="TParent">父實體型別</typeparam>
        /// <param name="context">Entity Framework DbContext 實例</param>
        /// <param name="existing">現有的父實體（從資料庫載入，包含子集合）</param>
        /// <param name="incoming">新的父實體（通常來自 API 請求）</param>
        /// <param name="collectionNames">
        /// 要同步的集合屬性完整名稱陣列。
        /// 空陣列或 null 時同步所有 List&lt;T&gt; 屬性。
        /// 例如：new[] { "endorsement", "proofs", "bonds" }
        /// </param>
        public static void SyncChildCollectionsMap<TParent>(
            this DbContext context,
            TParent existing,
            TParent incoming,
            params string[] collectionNames)   // ← 改為 params string[]
            where TParent : class
        {
            if (existing == null || incoming == null) return;

            var parentType = typeof(TParent);

            // 取得所有 List<T> 屬性
            var allListProps = parentType
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.PropertyType.IsGenericType
                         && p.PropertyType.GetGenericTypeDefinition() == typeof(List<>));

            // ✅ 改為完整名稱比對（exact match）
            // 若未傳入名稱，則同步所有 List<T> 屬性
            var props = (collectionNames == null || collectionNames.Length == 0)
                ? allListProps
                : allListProps.Where(p => collectionNames.Contains(
                      p.Name,
                      StringComparer.OrdinalIgnoreCase));  // ← 不區分大小寫的 exact match

            foreach (var prop in props)
            {
                var childType = prop.PropertyType.GetGenericArguments()[0];
                var idProp = childType.GetProperty("Id", BindingFlags.Public | BindingFlags.Instance);
                if (idProp == null) continue; // 需要 Id 屬性才能比較

                var existingList = prop.GetValue(existing) as IList;
                var incomingList = prop.GetValue(incoming) as IEnumerable;

                if (incomingList == null)
                {
                    continue;
                }

                // existing and incoming can be the EXACT SAME tracked object graph when both
                // were resolved from the same scoped DbContext for the same key (EF's identity
                // map) - e.g. IssueController builds up checkDBExExisted, Add()s a new child row
                // onto one of its own collections, then calls
                // PutCheckDBEx(checkDBExExisted.Id, checkDBExExisted); the "existing" this method
                // loads via (First|Single)OrDefaultAsync resolves to that SAME tracked instance
                // instead of a fresh one, so existingList and incomingList end up being literally
                // the same List<T>. Continuing below would enumerate incomingList while also
                // Add()-ing to that SAME list (existingList), which throws "Collection was
                // modified; enumeration operation may not execute." There's also nothing to sync
                // in that case: incoming's collection already IS existing's collection, so
                // whatever the caller added/removed on it is already reflected.
                if (ReferenceEquals(existingList, incomingList))
                {
                    continue;
                }

                if (existingList == null)
                {
                    existingList = (IList)Activator.CreateInstance(prop.PropertyType)!;
                    prop.SetValue(existing, existingList);
                }

                var existingById = new Dictionary<object, object>();
                foreach (var e in existingList)
                {
                    var key = idProp.GetValue(e) ?? GetDefault(idProp.PropertyType);
                    existingById[key] = e;
                }

                var incomingIds = new HashSet<object>();

                foreach (var incObj in incomingList)
                {
                    var incIdObj = idProp.GetValue(incObj);
                    var incId = incIdObj ?? GetDefault(idProp.PropertyType);

                    var isNew = IsDefaultValue(incId, idProp.PropertyType);

                    if (isNew)
                    {
                        TrySetParentFk(existing, incObj);
                        existingList.Add(incObj);
                    }
                    else
                    {
                        incomingIds.Add(incId);

                        if (existingById.TryGetValue(incId, out var existChild))
                        {
                            context.Entry(existChild).CurrentValues.SetValues(incObj);
                        }
                        else
                        {
                            TrySetParentFk(existing, incObj);
                            existingList.Add(incObj);
                        }
                    }
                }

                var toRemove = new List<object>();
                foreach (var e in existingList)
                {
                    var key = idProp.GetValue(e) ?? GetDefault(idProp.PropertyType);
                    if (IsDefaultValue(key, idProp.PropertyType)) continue;
                    if (!incomingIds.Contains(key))
                        toRemove.Add(e);
                }

                foreach (var r in toRemove)
                {
                    existingList.Remove(r);
                    context.Remove(r);
                }
            }
        }

        /// <summary>
        /// 判斷值是否為型別的預設值
        /// </summary>
        /// <param name="value">要檢查的值</param>
        /// <param name="t">值的型別</param>
        /// <returns>是預設值回傳 true，否則回傳 false</returns>
        /// <remarks>
        /// <para><strong>預設值定義：</strong></para>
        /// <list type="bullet">
        ///   <item><strong>null</strong> - 視為預設值</item>
        ///   <item><strong>0</strong> - 對於數值型別（int, long, short）</item>
        ///   <item><strong>false</strong> - 對於 bool</item>
        ///   <item><strong>default(T)</strong> - 對於任何值型別</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// IsDefaultValue(0, typeof(int));      // true
        /// IsDefaultValue(5, typeof(int));      // false
        /// IsDefaultValue(null, typeof(string)); // true
        /// IsDefaultValue("", typeof(string));   // false（空字串不是預設值）
        /// </code>
        /// </example>
        private static bool IsDefaultValue(object value, Type t)
        {
            if (value == null) return true;
            var defaultValue = GetDefault(t);
            return value.Equals(defaultValue);
        }

        /// <summary>
        /// 取得型別的預設值
        /// </summary>
        /// <param name="t">型別</param>
        /// <returns>型別的預設值（值型別為 default(T)，參考型別為 null）</returns>
        /// <remarks>
        /// 使用 <see cref="Activator.CreateInstance(Type)"/> 為值型別建立預設實例。
        /// </remarks>
        private static object GetDefault(Type t)
        {
            if (t.IsValueType) return Activator.CreateInstance(t)!;
            return null!;
        }

        /// <summary>
        /// 嘗試為子實體設定指向父實體的外鍵欄位
        /// </summary>
        /// <typeparam name="TParent">父實體型別</typeparam>
        /// <param name="existingParent">父實體實例</param>
        /// <param name="child">子實體實例</param>
        /// <remarks>
        /// <para><strong>外鍵命名慣例（按優先順序）：</strong></para>
        /// <list type="number">
        ///   <item><c>{ParentTypeName}Id</c> - 例如：OrderId, CustomerId, ProductId</item>
        ///   <item><c>CheckInfoDBId</c> - 專案特定的外鍵欄位</item>
        /// </list>
        /// <para><strong>設定流程：</strong></para>
        /// <list type="number">
        ///   <item>取得父實體的 Id 值</item>
        ///   <item>在子實體中尋找候選外鍵屬性</item>
        ///   <item>嘗試型別轉換並設定外鍵值</item>
        ///   <item>若轉換失敗，靜默忽略（不拋出例外）</item>
        /// </list>
        /// <para><strong>⚠️ 限制：</strong></para>
        /// <list type="bullet">
        ///   <item>只處理公開屬性</item>
        ///   <item>外鍵屬性必須可寫入（有 setter）</item>
        ///   <item>型別轉換失敗時靜默忽略</item>
        ///   <item>找到第一個匹配的外鍵後立即返回</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// // 假設結構：
        /// public class Order
        /// {
        ///     public int Id { get; set; }
        ///     public List&lt;OrderItem&gt; listOrderItems { get; set; }
        /// }
        /// 
        /// public class OrderItem
        /// {
        ///     public int Id { get; set; }
        ///     public int OrderId { get; set; } // 外鍵
        ///     public string ProductName { get; set; }
        /// }
        /// 
        /// var order = new Order { Id = 5 };
        /// var newItem = new OrderItem { Id = 0, ProductName = "New Product" };
        /// 
        /// // 內部呼叫
        /// TrySetParentFk(order, newItem);
        /// // newItem.OrderId 會被設定為 5
        /// </code>
        /// </example>
        private static void TrySetParentFk<TParent>(TParent existingParent, object child)
        {
            if (existingParent == null || child == null) return;
            var parentType = existingParent.GetType();
            var childType = child.GetType();

            // 常見 FK 名稱： {ParentTypeName}Id 或 CheckInfoDBId
            var candidateNames = new[]
            {
                parentType.Name + "Id",
                "CheckInfoDBId",
                parentType.Name.Substring(0, Math.Min(1, parentType.Name.Length)) + parentType.Name + "Id"
            };

            var parentIdProp = parentType.GetProperty("Id");
            object? parentId = parentIdProp?.GetValue(existingParent);

            foreach (var name in candidateNames)
            {
                var fk = childType.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
                if (fk != null && fk.CanWrite && parentId != null)
                {
                    // 嘗試轉換型別
                    try
                    {
                        var targetVal = Convert.ChangeType(parentId, fk.PropertyType);
                        fk.SetValue(child, targetVal);
                        return;
                    }
                    catch
                    {
                        // 忽略轉換失敗
                    }
                }
            }
        }
    }
}