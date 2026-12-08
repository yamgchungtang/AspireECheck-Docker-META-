using System;
using System.Collections;
using System.Linq;
using System.Reflection;

namespace NIECheckCommon.Common
{
    /// <summary>
    /// 實體深度複製工具類別
    /// 提供 Entity Framework 實體的深度複製功能，並自動重置主鍵、RowVersion 和外鍵欄位，
    /// 使複製後的物件可直接用於 Insert 操作。
    /// </summary>
    /// <remarks>
    /// <para><strong>主要功能：</strong></para>
    /// <list type="bullet">
    ///   <item><description>深度複製實體物件（包含導覽屬性和集合）</description></item>
    ///   <item><description>自動重置 Id 屬性為預設值（0 或 null）</description></item>
    ///   <item><description>自動重置 RowRevision/RowVersion 為 null</description></item>
    ///   <item><description>自動重置常見外鍵欄位（如 CheckInfoDBId）</description></item>
    ///   <item><description>遞迴處理集合和導覽屬性</description></item>
    /// </list>
    /// <para><strong>使用場景：</strong></para>
    /// 當需要複製現有實體資料並作為新記錄插入資料庫時，使用此類別可避免：
    /// <list type="bullet">
    ///   <item>主鍵衝突（Id 已存在）</item>
    ///   <item>RowVersion 衝突（並行控制欄位）</item>
    ///   <item>外鍵參照錯誤（指向舊的父實體）</item>
    /// </list>
    /// <para><strong>內部實作：</strong></para>
    /// 使用 <see cref="JsonCloner.DeepCopy{T}"/> 進行深度複製，
    /// 然後透過反射遞迴重置所有 Id、RowRevision 和外鍵欄位。
    /// </remarks>
    /// <example>
    /// <code>
    /// // 假設有一個現有訂單
    /// var existingOrder = await _context.Orders
    ///     .Include(o => o.OrderItems)
    ///     .FirstAsync();
    /// 
    /// // 深度複製為新訂單（所有 Id 已重置）
    /// var newOrder = EntityCloneHelper.DeepCloneForInsert(existingOrder);
    /// 
    /// // 可以直接插入資料庫
    /// _context.Orders.Add(newOrder);
    /// await _context.SaveChangesAsync();
    /// </code>
    /// </example>
    public static class EntityCloneHelper
    {
        /// <summary>
        /// 深度複製實體並重置所有 Id、RowRevision 和外鍵欄位，使其可用於 Insert 操作
        /// </summary>
        /// <typeparam name="T">實體類型</typeparam>
        /// <param name="source">要複製的來源實體</param>
        /// <returns>複製後的新實體，所有識別欄位已重置為預設值</returns>
        /// <exception cref="ArgumentNullException">當 source 為 null 時拋出</exception>
        /// <remarks>
        /// <para><strong>複製流程：</strong></para>
        /// <list type="number">
        ///   <item><description>使用 <see cref="JsonCloner.DeepCopy{T}"/> 進行深度複製</description></item>
        ///   <item><description>遞迴掃描複製後的物件樹</description></item>
        ///   <item><description>重置每個物件的 Id 屬性（設為 0 或 null）</description></item>
        ///   <item><description>重置每個物件的 RowRevision 屬性（設為 null）</description></item>
        ///   <item><description>重置子物件的外鍵欄位（如 CheckInfoDBId）</description></item>
        ///   <item><description>處理集合屬性中的每個元素</description></item>
        /// </list>
        /// <para><strong>支援的 Id 型別：</strong></para>
        /// <list type="bullet">
        ///   <item><description><see cref="long"/> - 重置為 0</description></item>
        ///   <item><description><see cref="int"/> - 重置為 0</description></item>
        ///   <item><description><see cref="short"/> - 重置為 0</description></item>
        ///   <item><description><see cref="string"/> - 重置為 null</description></item>
        /// </list>
        /// <para><strong>自動重置的欄位：</strong></para>
        /// <list type="bullet">
        ///   <item><term>Id</term><description>主鍵欄位</description></item>
        ///   <item><term>RowRevision</term><description>並行控制欄位</description></item>
        ///   <item><term>{ParentType}Id</term><description>外鍵欄位（例如：CheckInfoDBId）</description></item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// // 範例 1: 複製簡單實體
        /// var original = new Product { Id = 1, Name = "Product A", Price = 100 };
        /// var clone = EntityCloneHelper.DeepCloneForInsert(original);
        /// // clone.Id = 0
        /// // clone.Name = "Product A"
        /// // clone.Price = 100
        /// 
        /// // 範例 2: 複製包含集合的實體
        /// var order = new Order
        /// {
        ///     Id = 1,
        ///     OrderDate = DateTime.Now,
        ///     OrderItems = new List&lt;OrderItem&gt;
        ///     {
        ///         new OrderItem { Id = 1, OrderId = 1, ProductName = "Item A" },
        ///         new OrderItem { Id = 2, OrderId = 1, ProductName = "Item B" }
        ///     }
        /// };
        /// 
        /// var clonedOrder = EntityCloneHelper.DeepCloneForInsert(order);
        /// // clonedOrder.Id = 0
        /// // clonedOrder.OrderItems[0].Id = 0
        /// // clonedOrder.OrderItems[0].OrderId = 0 (外鍵已重置)
        /// // clonedOrder.OrderItems[1].Id = 0
        /// // clonedOrder.OrderItems[1].OrderId = 0
        /// 
        /// // 範例 3: 使用 Entity Framework 插入
        /// var existingCustomer = await _context.Customers
        ///     .Include(c => c.Orders)
        ///     .ThenInclude(o => o.OrderItems)
        ///     .FirstAsync();
        /// 
        /// var newCustomer = EntityCloneHelper.DeepCloneForInsert(existingCustomer);
        /// newCustomer.Email = "newemail@example.com"; // 修改特定欄位
        /// 
        /// _context.Customers.Add(newCustomer);
        /// await _context.SaveChangesAsync(); // 所有關聯實體都會正確插入
        /// 
        /// // 範例 4: 錯誤處理
        /// try
        /// {
        ///     var clone = EntityCloneHelper.DeepCloneForInsert&lt;Product&gt;(null);
        /// }
        /// catch (ArgumentNullException ex)
        /// {
        ///     Console.WriteLine(ex.Message); // "Value cannot be null. (Parameter 'source')"
        /// }
        /// </code>
        /// </example>
        /// <seealso cref="JsonCloner.DeepCopy{T}"/>
        public static T DeepCloneForInsert<T>(T source) where T : class, new()
        {
            if (source == null) throw new ArgumentNullException(nameof(source));

            var clone = JsonCloner.DeepCopy<T>(source);
            ResetIdsAndRowRevision(clone);

            return clone;
        }

        /// <summary>
        /// 遞迴重置物件及其所有子物件的 Id、RowRevision 和外鍵欄位
        /// </summary>
        /// <param name="obj">要處理的物件</param>
        /// <remarks>
        /// <para><strong>處理邏輯：</strong></para>
        /// <list type="number">
        ///   <item>檢查並重置 Id 屬性</item>
        ///   <item>檢查並重置 RowRevision 屬性</item>
        ///   <item>遍歷所有公開屬性</item>
        ///   <item>對集合屬性中的每個元素遞迴呼叫自己</item>
        ///   <item>對導覽屬性（自訂類別）遞迴呼叫自己</item>
        ///   <item>對子物件呼叫 <see cref="TryResetParentFk"/> 重置外鍵</item>
        /// </list>
        /// <para><strong>跳過的屬性：</strong></para>
        /// <list type="bullet">
        ///   <item>索引屬性（有參數的屬性）</item>
        ///   <item>值為 null 的屬性</item>
        ///   <item>字串類型（視為純量型別）</item>
        ///   <item>基本型別（int, long, bool 等）</item>
        /// </list>
        /// </remarks>
        private static void ResetIdsAndRowRevision(object obj)
        {
            if (obj == null) return;

            var type = obj.GetType();

            // 重置單一 Id 屬性（若存在且為數值型別或 string 可處理）
            var idProp = type.GetProperty("Id", BindingFlags.Public | BindingFlags.Instance);
            if (idProp != null && idProp.CanWrite)
            {
                var idType = idProp.PropertyType;
                if (idType == typeof(long) || idType == typeof(int) || idType == typeof(short))
                {
                    idProp.SetValue(obj, Activator.CreateInstance(idType));
                }
                else if (idType == typeof(string))
                {
                    idProp.SetValue(obj, null);
                }
            }

            // 重置 RowRevision if exists
            var rowRev = type.GetProperty("RowRevision", BindingFlags.Public | BindingFlags.Instance);
            if (rowRev != null && rowRev.CanWrite)
            {
                rowRev.SetValue(obj, null);
            }

            // 處理屬性集合或導覽屬性
            foreach (var p in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (p.GetIndexParameters().Length > 0) continue;

                var val = p.GetValue(obj);
                if (val == null) continue;

                // 若為集合 List<T>，對每個元素遞迴處理
                if (val is IEnumerable enumerable && !(val is string))
                {
                    foreach (var item in enumerable)
                    {
                        ResetIdsAndRowRevision(item);

                        // 嘗試重置常見 FK（例如 CheckInfoDBId）
                        TryResetParentFk(item, obj);
                    }
                }
                else if (!p.PropertyType.IsPrimitive && p.PropertyType != typeof(string))
                {
                    // 如果是自訂類別，遞迴
                    ResetIdsAndRowRevision(val);
                    TryResetParentFk(val, obj);
                }
            }
        }

        /// <summary>
        /// 嘗試重置子物件中指向父物件的外鍵欄位
        /// </summary>
        /// <param name="child">子物件</param>
        /// <param name="parent">父物件</param>
        /// <remarks>
        /// <para><strong>重置邏輯：</strong></para>
        /// <list type="number">
        ///   <item>取得父物件的型別名稱</item>
        ///   <item>在子物件中尋找名為 {ParentTypeName}Id 的屬性</item>
        ///   <item>或尋找常見的外鍵名稱（如 CheckInfoDBId）</item>
        ///   <item>將找到的外鍵屬性設為預設值（0 或 null）</item>
        /// </list>
        /// <para><strong>候選外鍵名稱：</strong></para>
        /// <list type="bullet">
        ///   <item><description>{ParentTypeName}Id - 例如：OrderId, CustomerId</description></item>
        ///   <item><description>CheckInfoDBId - 專案特定的外鍵欄位</description></item>
        /// </list>
        /// <para><strong>用途：</strong></para>
        /// 當複製包含子集合的實體時（如 Order 包含 OrderItems），
        /// 此方法確保子物件的外鍵欄位不會指向原始父物件的 Id，
        /// 避免在插入時產生外鍵約束錯誤。
        /// </remarks>
        /// <example>
        /// <code>
        /// // 假設結構：
        /// public class Order
        /// {
        ///     public int Id { get; set; }
        ///     public List&lt;OrderItem&gt; OrderItems { get; set; }
        /// }
        /// 
        /// public class OrderItem
        /// {
        ///     public int Id { get; set; }
        ///     public int OrderId { get; set; } // 外鍵
        ///     public string ProductName { get; set; }
        /// }
        /// 
        /// // 當複製 Order 時：
        /// var original = new Order
        /// {
        ///     Id = 5,
        ///     OrderItems = new List&lt;OrderItem&gt;
        ///     {
        ///         new OrderItem { Id = 10, OrderId = 5, ProductName = "A" }
        ///     }
        /// };
        /// 
        /// var clone = EntityCloneHelper.DeepCloneForInsert(original);
        /// // clone.Id = 0
        /// // clone.OrderItems[0].Id = 0
        /// // clone.OrderItems[0].OrderId = 0 ← TryResetParentFk 處理的結果
        /// </code>
        /// </example>
        private static void TryResetParentFk(object child, object parent)
        {
            if (child == null || parent == null) return;

            var parentType = parent.GetType();
            var childType = child.GetType();

            var parentIdProp = parentType.GetProperty("Id", BindingFlags.Public | BindingFlags.Instance);
            var parentId = parentIdProp?.GetValue(parent);

            // 常見 FK 名稱
            var candidateNames = new[]
            {
                parentType.Name + "Id",
                "CheckInfoDBId"
            };

            foreach (var name in candidateNames)
            {
                var fk = childType.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
                if (fk != null && fk.CanWrite)
                {
                    // 設為預設值 (0 / null)
                    if (fk.PropertyType == typeof(long) || fk.PropertyType == typeof(int) || fk.PropertyType == typeof(short))
                    {
                        fk.SetValue(child, Activator.CreateInstance(fk.PropertyType));
                    }
                    else
                    {
                        fk.SetValue(child, null);
                    }
                }
            }
        }
    }
}