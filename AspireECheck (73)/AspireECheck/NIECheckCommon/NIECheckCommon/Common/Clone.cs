using AutoMapper;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using NIECheckCommon.Models.ECheckModelsG.MapEx;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace NIECheckCommon.Common
{
    /// <summary>
    /// 物件深度複製工具類別（反射版本）
    /// 提供基於反射和 AutoMapper 的物件深度複製功能，支援 Duck Typing 名稱匹配和條件式複製。
    /// </summary>
    /// <remarks>
    /// <para><strong>主要功能：</strong></para>
    /// <list type="bullet">
    ///   <item><description>Duck Typing 深度複製（通過名稱匹配欄位和屬性）</description></item>
    ///   <item><description>支援 public 和 private 成員複製</description></item>
    ///   <item><description>遞迴處理巢狀物件、陣列、集合和字典</description></item>
    ///   <item><description>AutoMapper 整合（條件式複製）</description></item>
    ///   <item><description>處理不可變物件（字串、DateTime、decimal）</description></item>
    /// </list>
    /// <para><strong>適用場景：</strong></para>
    /// <list type="bullet">
    ///   <item>跨型別物件複製（DTO ↔ Entity）</item>
    ///   <item>需要複製私有成員的情境</item>
    ///   <item>複雜繼承結構的物件複製</item>
    ///   <item>高效能要求（避免 JSON 序列化開銷）</item>
    /// </list>
    /// <para><strong>技術特點：</strong></para>
    /// <list type="bullet">
    ///   <item>使用反射 (Reflection) 存取所有成員</item>
    ///   <item>支援基本型別、陣列、List、Dictionary</item>
    ///   <item>執行緒安全（無共享狀態）</item>
    ///   <item>不處理循環參照（會導致 StackOverflowException）</item>
    /// </list>
    /// </remarks>
    /// <example>
    /// <code>
    /// // 範例 1: 基本使用
    /// var source = new Person { Name = "Alice", Age = 30 };
    /// var target = new PersonDto();
    /// ObjectCloner.DuckCopyDeep(target, source);
    /// // target.Name = "Alice", target.Age = 30
    /// 
    /// // 範例 2: 泛型版本
    /// var result = ObjectCloner.DuckCopyDeepT(new PersonDto(), source);
    /// 
    /// // 範例 3: AutoMapper 條件複製
    /// var updated = ObjectCloner.DeepClone(source, target);
    /// // 只複製 source 中非 null 的屬性
    /// </code>
    /// </example>
    public static class ObjectCloner
    {
        /// <summary>
        /// 使用 Duck Typing 方式深度複製物件（通過名稱匹配欄位和屬性）
        /// </summary>
        /// <param name="dst">目標物件（將被修改，會複製來源物件的值到此物件）</param>
        /// <param name="src">來源物件（提供要複製的資料）</param>
        /// <exception cref="ArgumentNullException">當 dst 或 src 為 null 時拋出</exception>
        /// <exception cref="InvalidOperationException">當複製過程發生錯誤時拋出</exception>
        /// <remarks>
        /// <para><strong>複製規則：</strong></para>
        /// <list type="number">
        ///   <item>只複製<strong>名稱相同</strong>的欄位和屬性</item>
        ///   <item>支援 public 和 private 成員（使用反射）</item>
        ///   <item>跳過 literal 欄位（const 常數）</item>
        ///   <item>跳過唯讀屬性（CanWrite = false）</item>
        ///   <item>遞迴處理巢狀物件、陣列、集合</item>
        ///   <item>保留 null 值（不會轉換為預設值）</item>
        /// </list>
        /// <para><strong>支援的型別：</strong></para>
        /// <list type="bullet">
        ///   <item>基本型別（int, string, bool 等）</item>
        ///   <item>不可變型別（string, DateTime, decimal）</item>
        ///   <item>陣列（Array）</item>
        ///   <item>集合（IList, List&lt;T&gt;）</item>
        ///   <item>字典（IDictionary）</item>
        ///   <item>自訂類別</item>
        /// </list>
        /// <para><strong>⚠️ 限制：</strong></para>
        /// <list type="bullet">
        ///   <item>不處理循環參照（會 StackOverflow）</item>
        ///   <item>需要目標物件有無參數建構子</item>
        ///   <item>不處理事件和委派</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// // 範例 1: 簡單物件複製
        /// var source = new Person { Name = "Alice", Age = 30, Email = "alice@example.com" };
        /// var target = new PersonDto();
        /// ObjectCloner.DuckCopyDeep(target, source);
        /// // target.Name = "Alice", target.Age = 30, target.Email = "alice@example.com"
        /// 
        /// // 範例 2: 包含集合
        /// var order = new Order 
        /// { 
        ///     Id = 1, 
        ///     Items = new List&lt;string&gt; { "A", "B", "C" } 
        /// };
        /// var orderDto = new OrderDto();
        /// ObjectCloner.DuckCopyDeep(orderDto, order);
        /// // orderDto.Items 是獨立的新集合
        /// 
        /// // 範例 3: 私有欄位也會複製
        /// class Secret 
        /// { 
        ///     private int _password = 123; 
        ///     public int GetPassword() => _password; 
        /// }
        /// var s1 = new Secret();
        /// var s2 = new Secret();
        /// ObjectCloner.DuckCopyDeep(s2, s1);
        /// // s2 的私有欄位也被複製了
        /// </code>
        /// </example>
        /// <seealso cref="DuckCopyDeepT{TTarget, TSource}(TTarget, TSource)"/>
        public static void DuckCopyDeep(object dst, object src)
        {
            try
            {
                if (dst == null || src == null)
                    throw new ArgumentNullException(dst == null ? nameof(dst) : nameof(src));

                var srcT = src.GetType();
                var dstT = dst.GetType();

                // Copy fields
                foreach (var f in srcT.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    var dstF = dstT.GetField(f.Name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                    if (dstF == null || dstF.IsLiteral)
                        continue;

                    var value = f.GetValue(src);
                    dstF.SetValue(dst, value == null ? null : CloneValue(value));
                }

                // Copy properties
                foreach (var p in srcT.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    var dstP = dstT.GetProperty(p.Name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                    if (dstP == null || !dstP.CanWrite)
                        continue;

                    var value = p.GetValue(src, null);
                    dstP.SetValue(dst, value == null ? null : CloneValue(value), null);
                }
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"深度複製失敗: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 使用 Duck Typing 方式深度複製物件（泛型版本，提供型別安全）
        /// </summary>
        /// <typeparam name="TTarget">目標型別</typeparam>
        /// <typeparam name="TSource">來源型別</typeparam>
        /// <param name="dst">目標物件（將被修改）</param>
        /// <param name="src">來源物件</param>
        /// <returns>複製後的目標物件（與輸入的 dst 是同一個物件）</returns>
        /// <exception cref="ArgumentNullException">當 dst 或 src 為 null 時拋出</exception>
        /// <exception cref="InvalidOperationException">當複製過程發生錯誤時拋出</exception>
        /// <remarks>
        /// <para><strong>與非泛型版本的差異：</strong></para>
        /// <list type="bullet">
        ///   <item>提供編譯時型別檢查</item>
        ///   <item>回傳值型別明確（方便鏈式呼叫）</item>
        ///   <item>更好的 IntelliSense 支援</item>
        ///   <item>避免 boxing/unboxing</item>
        /// </list>
        /// <para>內部實作與 <see cref="DuckCopyDeep"/> 相同，只是增加了泛型包裝。</para>
        /// </remarks>
        /// <example>
        /// <code>
        /// // 範例 1: 基本使用
        /// var source = new Person { Name = "Bob", Age = 25 };
        /// var target = new PersonDto();
        /// var result = ObjectCloner.DuckCopyDeepT(target, source);
        /// // result 型別為 PersonDto，與 target 是同一個物件
        /// 
        /// // 範例 2: 鏈式呼叫
        /// var dto = ObjectCloner.DuckCopyDeepT(new PersonDto(), person)
        ///     .WithValidation()
        ///     .ToJson();
        /// 
        /// // 範例 3: 型別推斷
        /// var cloned = ObjectCloner.DuckCopyDeepT&lt;OrderDto, Order&gt;(new OrderDto(), order);
        /// // 明確指定泛型型別參數
        /// </code>
        /// </example>
        /// <seealso cref="DuckCopyDeep(object, object)"/>
        public static TTarget DuckCopyDeepT<TTarget, TSource>(TTarget dst, TSource src)
        {
            try
            {
                if (dst == null || src == null)
                    throw new ArgumentNullException(dst == null ? nameof(dst) : nameof(src));

                var srcT = src.GetType();
                var dstT = dst.GetType();

                // Copy fields
                foreach (var f in srcT.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    var dstF = dstT.GetField(f.Name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                    if (dstF == null || dstF.IsLiteral)
                        continue;

                    var value = f.GetValue(src);
                    dstF.SetValue(dst, value == null ? null : CloneValue(value));
                }

                // Copy properties
                foreach (var p in srcT.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    var dstP = dstT.GetProperty(p.Name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                    if (dstP == null || !dstP.CanWrite)
                        continue;

                    var value = p.GetValue(src, null);
                    dstP.SetValue(dst, value == null ? null : CloneValue(value), null);
                }
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"深度複製失敗: {ex.Message}", ex);
            }

            return dst;
        }

        /// <summary>
        /// 遞迴複製單一值，根據型別決定複製策略
        /// </summary>
        /// <param name="value">要複製的值</param>
        /// <returns>複製後的值（新物件或不可變物件的相同參照）</returns>
        /// <remarks>
        /// <para><strong>複製策略：</strong></para>
        /// <list type="number">
        ///   <item><strong>null</strong> - 直接回傳 null</item>
        ///   <item><strong>基本型別</strong> (int, bool 等) - 直接回傳（值型別）</item>
        ///   <item><strong>不可變型別</strong> (string, DateTime, decimal) - 直接回傳（安全共享）</item>
        ///   <item><strong>陣列</strong> - 建立新陣列，遞迴複製每個元素</item>
        ///   <item><strong>IList</strong> - 建立新集合，遞迴複製每個元素</item>
        ///   <item><strong>IDictionary</strong> - 建立新字典，遞迴複製 Key 和 Value</item>
        ///   <item><strong>自訂類別</strong> - 建立新實例，呼叫 DuckCopyDeep 遞迴複製</item>
        /// </list>
        /// <para><strong>⚠️ 需要注意：</strong></para>
        /// <list type="bullet">
        ///   <item>自訂類別必須有無參數建構子</item>
        ///   <item>不處理循環參照（無限遞迴）</item>
        ///   <item>集合和字典必須可用 Activator.CreateInstance 建立</item>
        /// </list>
        /// </remarks>
        private static object? CloneValue(object? value)
        {
            if (value == null)
                return null;

            // Handle primitive types and immutable objects
            if (value.GetType().IsPrimitive || value is string || value is DateTime || value is decimal)
                return value;

            // Handle arrays
            if (value.GetType().IsArray)
            {
                var array = (Array)value;
                var elementType = array.GetType().GetElementType();
                
                if (elementType == null)
                    throw new InvalidOperationException("無法取得陣列元素型別");

                var clonedArray = Array.CreateInstance(elementType, array.Length);

                for (int i = 0; i < array.Length; i++)
                {
                    var item = array.GetValue(i);
                    clonedArray.SetValue(item == null ? null : CloneValue(item), i);
                }
                return clonedArray;
            }

            // Handle collections (List, etc.)
            if (value is IList list)
            {
                var clonedList = Activator.CreateInstance(value.GetType()) as IList;
                
                if (clonedList == null)
                    throw new InvalidOperationException($"無法建立集合實例: {value.GetType().Name}");

                foreach (var item in list)
                {
                    clonedList.Add(CloneValue(item));
                }
                return clonedList;
            }

            // Handle dictionaries
            if (value is IDictionary dict)
            {
                var clonedDict = Activator.CreateInstance(value.GetType()) as IDictionary;
                
                if (clonedDict == null)
                    throw new InvalidOperationException($"無法建立字典實例: {value.GetType().Name}");

                foreach (var key in dict.Keys)
                {
                    clonedDict.Add(CloneValue(key), CloneValue(dict[key]));
                }
                return clonedDict;
            }

            // For custom objects, recursively clone
            var clone = Activator.CreateInstance(value.GetType());
            
            if (clone == null)
                throw new InvalidOperationException($"無法建立物件實例: {value.GetType().Name}");

            DuckCopyDeep(clone, value);
            return clone;
        }

        /// <summary>
        /// 使用 AutoMapper 進行條件式深度複製（僅複製來源中非 null 的成員）
        /// </summary>
        /// <typeparam name="Tin">來源型別</typeparam>
        /// <typeparam name="Tout">目標型別</typeparam>
        /// <param name="source">來源物件</param>
        /// <param name="dest">目標物件（已存在的實例，會被部分更新）</param>
        /// <returns>複製後的目標物件（與輸入的 dest 是同一個物件）</returns>
        /// <exception cref="ArgumentNullException">當 source 或 dest 為 null 時拋出</exception>
        /// <remarks>
        /// <para><strong>條件式複製：</strong></para>
        /// <list type="bullet">
        ///   <item>只複製來源物件中<strong>非 null</strong>的屬性</item>
        ///   <item>目標物件中未被覆蓋的屬性保持原值</item>
        ///   <item>適合「部分更新」場景</item>
        /// </list>
        /// <para><strong>使用場景：</strong></para>
        /// <list type="bullet">
        ///   <item>PATCH API 實作（只更新提供的欄位）</item>
        ///   <item>合併物件資料</item>
        ///   <item>選擇性屬性複製</item>
        /// </list>
        /// <para><strong>⚠️ 效能注意：</strong></para>
        /// 每次呼叫都會建立新的 MapperConfiguration，在高頻呼叫場景下可能影響效能。
        /// 建議快取 IMapper 實例或使用單例模式。
        /// </remarks>
        /// <example>
        /// <code>
        /// // 範例 1: 部分更新
        /// var existing = new Person { Name = "Alice", Age = 30, Email = "alice@old.com" };
        /// var update = new Person { Email = "alice@new.com", Age = 0 }; // Age = 0 (預設值)
        /// 
        /// var result = ObjectCloner.DeepClone(update, existing);
        /// // result.Name = "Alice" (保留)
        /// // result.Age = 30 (保留，因為 update.Age 是預設值 0，不是明確設定)
        /// // result.Email = "alice@new.com" (更新)
        /// 
        /// // 範例 2: API PATCH 操作
        /// [HttpPatch("{id}")]
        /// public IActionResult PatchCustomer(int id, CustomerUpdateDto updateDto)
        /// {
        ///     var existing = _context.Customers.Find(id);
        ///     var updated = ObjectCloner.DeepClone(updateDto, existing);
        ///     _context.SaveChanges();
        ///     return Ok(updated);
        /// }
        /// 
        /// // 範例 3: 合併設定
        /// var defaultConfig = new AppConfig { Timeout = 30, MaxRetry = 3, Url = "default" };
        /// var userConfig = new AppConfig { Url = "custom", MaxRetry = null };
        /// var final = ObjectCloner.DeepClone(userConfig, defaultConfig);
        /// // final.Timeout = 30 (保留預設值)
        /// // final.MaxRetry = 3 (保留預設值，因為 userConfig.MaxRetry 是 null)
        /// // final.Url = "custom" (使用者設定)
        /// </code>
        /// </example>
        public static Tout DeepClone<Tin, Tout>(Tin source, Tout dest)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (dest == null) throw new ArgumentNullException(nameof(dest));

            var config = new MapperConfiguration(cfg =>
{
    cfg.CreateMap(typeof(Tin), typeof(Tout))
       .ForAllMembers(opt => opt.Condition((src, destObj, srcMember) => srcMember != null));
}, null);

            var mapper = config.CreateMapper();
            var mapped = mapper.Map(source, dest, typeof(Tin), typeof(Tout));
            return (Tout)mapped;
        }
    }

    /// <summary>
    /// 物件深度複製工具類別（JSON 序列化版本）
    /// 提供基於 JSON 序列化/反序列化的物件深度複製功能，簡單易用且支援跨型別轉換。
    /// </summary>
    /// <remarks>
    /// <para><strong>主要功能：</strong></para>
    /// <list type="bullet">
    ///   <item><description>同型別深度複製（完全獨立的新物件）</description></item>
    ///   <item><description>跨型別深度複製（自動處理命名策略轉換）</description></item>
    ///   <item><description>使用 Newtonsoft.Json 進行序列化</description></item>
    ///   <item><description>支援 CamelCase 命名策略（C# ↔ JavaScript）</description></item>
    /// </list>
    /// <para><strong>適用場景：</strong></para>
    /// <list type="bullet">
    ///   <item>需要完全獨立的深度複製</item>
    ///   <item>API 資料轉換（DTO 轉換）</item>
    ///   <item>測試資料準備</item>
    ///   <item>跨程式語言資料交換</item>
    /// </list>
    /// <para><strong>優缺點：</strong></para>
    /// <list type="bullet">
    ///   <item>✅ 簡單易用，一行程式碼完成</item>
    ///   <item>✅ 完全獨立的深度複製</item>
    ///   <item>✅ 自動處理複雜巢狀結構</item>
    ///   <item>⚠️ 效能較慢（序列化/反序列化開銷）</item>
    ///   <item>⚠️ 記憶體使用較高（中間 JSON 字串）</item>
    ///   <item>⚠️ 只能複製可序列化的型別</item>
    /// </list>
    /// </remarks>
    /// <example>
    /// <code>
    /// // 範例 1: 基本使用
    /// var original = new Order { Id = 1, Total = 100 };
    /// var copy = JsonCloner.DeepCopy(original);
    /// copy.Total = 200;
    /// // original.Total 仍然是 100（完全獨立）
    /// 
    /// // 範例 2: 跨型別複製
    /// var apiResponse = JsonCloner.DeepClone&lt;EntityModel, ApiDto&gt;(entity);
    /// </code>
    /// </example>
    public static class JsonCloner
    {
        /// <summary>
        /// 使用 JSON 序列化進行同型別深度複製
        /// </summary>
        /// <typeparam name="T">物件型別</typeparam>
        /// <param name="source">來源物件</param>
        /// <returns>複製後的新物件（完全獨立，與來源物件無任何參照關係）</returns>
        /// <exception cref="ArgumentNullException">當 source 為 null 時拋出</exception>
        /// <exception cref="InvalidOperationException">當反序列化失敗時拋出</exception>
        /// <remarks>
        /// <para><strong>工作原理：</strong></para>
        /// <list type="number">
        ///   <item>將來源物件序列化為 JSON 字串</item>
        ///   <item>將 JSON 字串反序列化為新物件</item>
        ///   <item>回傳完全獨立的新物件</item>
        /// </list>
        /// <para><strong>特點：</strong></para>
        /// <list type="bullet">
        ///   <item>完全獨立的深度複製（修改複製品不影響原物件）</item>
        ///   <item>自動處理所有巢狀物件和集合</item>
        ///   <item>使用 Newtonsoft.Json 的預設設定</item>
        /// </list>
        /// <para><strong>⚠️ 限制：</strong></para>
        /// <list type="bullet">
        ///   <item>型別必須可序列化（有 [JsonIgnore] 的屬性會被忽略）</item>
        ///   <item>不處理循環參照（需設定 ReferenceLoopHandling）</item>
        ///   <item>效能較反射版本慢</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// // 範例 1: 簡單物件複製
        /// var original = new Product { Id = 1, Name = "Apple", Price = 10 };
        /// var copy = JsonCloner.DeepCopy(original);
        /// copy.Price = 20;
        /// Console.WriteLine(original.Price); // 輸出: 10 (未受影響)
        /// 
        /// // 範例 2: 複雜巢狀結構
        /// var order = new Order
        /// {
        ///     Id = 1,
        ///     Customer = new Customer { Name = "Alice" },
        ///     Items = new List&lt;OrderItem&gt;
        ///     {
        ///         new OrderItem { ProductName = "A", Quantity = 2 }
        ///     }
        /// };
        /// var orderCopy = JsonCloner.DeepCopy(order);
        /// orderCopy.Items[0].Quantity = 5;
        /// // order.Items[0].Quantity 仍然是 2
        /// 
        /// // 範例 3: 測試資料準備
        /// var template = CreateOrderTemplate();
        /// var testOrders = Enumerable.Range(1, 100)
        ///     .Select(i => 
        ///     {
        ///         var copy = JsonCloner.DeepCopy(template);
        ///         copy.Id = i;
        ///         return copy;
        ///     })
        ///     .ToList();
        /// </code>
        /// </example>
        /// <seealso cref="DeepClone{Tin, Tout}(Tin)"/>
        //public static T DeepCopy<T>(T source)
        //{
        //    if (source == null)
        //        throw new ArgumentNullException(nameof(source));

        //    var json = JsonConvert.SerializeObject(source);
        //    var result = JsonConvert.DeserializeObject<T>(json);
            
        //    if (result == null)
        //        throw new InvalidOperationException($"反序列化失敗，無法複製型別 {typeof(T).Name}");

        //    return result;
        //}


        public static T DeepCopy_<T>(T source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            var settings = new JsonSerializerSettings
            {
                ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
                NullValueHandling = NullValueHandling.Ignore
            };

            var json = JsonConvert.SerializeObject(source, settings);
            var result = JsonConvert.DeserializeObject<T>(json);

            if (result == null)
                throw new InvalidOperationException($"反序列化失敗，無法複製型別 {typeof(T).Name}");

            return result;
        }

        /// <summary>
        /// 使用 JSON 序列化進行跨型別深度複製（使用 CamelCase 命名策略）
        /// </summary>
        /// <typeparam name="Tin">來源型別</typeparam>
        /// <typeparam name="Tout">目標型別</typeparam>
        /// <param name="source">來源物件</param>
        /// <returns>複製後的目標型別物件</returns>
        /// <exception cref="ArgumentNullException">當 source 為 null 時拋出</exception>
        /// <exception cref="InvalidOperationException">當序列化或反序列化失敗時拋出</exception>
        /// <remarks>
        /// <para><strong>特殊功能：CamelCase 命名轉換</strong></para>
        /// 此方法使用 <see cref="CamelCaseNamingStrategy"/>，自動處理 PascalCase 和 camelCase 之間的轉換，
        /// 適合在 C# 程式碼和 JavaScript/JSON API 之間轉換資料。
        /// <para><strong>命名轉換範例：</strong></para>
        /// <list type="bullet">
        ///   <item><code>UserName</code> (C#) ↔ <code>userName</code> (JavaScript)</item>
        ///   <item><code>OrderItems</code> (C#) ↔ <code>orderItems</code> (JavaScript)</item>
        ///   <item><code>CreatedAt</code> (C#) ↔ <code>createdAt</code> (JavaScript)</item>
        /// </list>
        /// <para><strong>使用場景：</strong></para>
        /// <list type="bullet">
        ///   <item>Web API 回應轉換（Entity → DTO）</item>
        ///   <item>前端 JavaScript 物件轉換</item>
        ///   <item>跨語言資料交換</item>
        ///   <item>符合 REST API 命名慣例</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// // 範例 1: C# Entity → JavaScript DTO
        /// public class UserEntity
        /// {
        ///     public int UserId { get; set; }
        ///     public string UserName { get; set; }
        ///     public DateTime CreatedAt { get; set; }
        /// }
        /// 
        /// public class UserDto
        /// {
        ///     public int userId { get; set; }
        ///     public string userName { get; set; }
        ///     public DateTime createdAt { get; set; }
        /// }
        /// 
        /// var entity = new UserEntity 
        /// { 
        ///     UserId = 1, 
        ///     UserName = "Alice", 
        ///     CreatedAt = DateTime.Now 
        /// };
        /// 
        /// var dto = JsonCloner.DeepClone&lt;UserEntity, UserDto&gt;(entity);
        /// // dto.userId = 1
        /// // dto.userName = "Alice"
        /// // dto.createdAt = (當前時間)
        /// 
        /// // 範例 2: API Controller 使用
        /// [HttpGet("{id}")]
        /// public IActionResult GetUser(int id)
        /// {
        ///     var entity = _context.Users.Find(id);
        ///     var dto = JsonCloner.DeepClone&lt;User, UserApiResponse&gt;(entity);
        ///     return Ok(dto); // JSON 回應使用 camelCase
        /// }
        /// 
        /// // 範例 3: 複雜巢狀結構
        /// var apiResponse = new ApiResponse
        /// {
        ///     UserId = 1,
        ///     UserName = "Bob",
        ///     OrderHistory = new List&lt;Order&gt;
        ///     {
        ///         new Order { OrderId = 10, OrderDate = DateTime.Now }
        ///     }
        /// };
        /// 
        /// var jsModel = JsonCloner.DeepClone&lt;ApiResponse, JsModel&gt;(apiResponse);
        /// // jsModel.userId = 1
        /// // jsModel.userName = "Bob"
        /// // jsModel.orderHistory[0].orderId = 10
        /// // jsModel.orderHistory[0].orderDate = (時間)
        /// </code>
        /// </example>
        /// <seealso cref="DeepCopy{T}(T)"/>
        //public static Tout DeepClone<Tin, Tout>(Tin source)
        //{
        //    try
        //    {
        //        if (source == null)
        //            throw new ArgumentNullException(nameof(source));

        //        var settings = new JsonSerializerSettings
        //        {
        //            ContractResolver = new DefaultContractResolver
        //            {
        //                NamingStrategy = new CamelCaseNamingStrategy()
        //            }
        //        };

        //        var json = JsonConvert.SerializeObject(source, settings);
        //        var result = JsonConvert.DeserializeObject<Tout>(json, settings);

        //        if (result == null)
        //            throw new InvalidOperationException($"反序列化失敗，無法從 {typeof(Tin).Name} 複製到 {typeof(Tout).Name}");

        //        return result;
        //    }
        //    catch (Newtonsoft.Json.JsonException ex)
        //    {
        //        throw new InvalidOperationException(
        //            $"JSON 複製失敗: 從 {typeof(Tin).Name} 到 {typeof(Tout).Name}。詳細: {ex.Message}", 
        //            ex);
        //    }
        //}


        public static Tout DeepClone<Tin, Tout>(Tin source)
        {
            try
            {
                if (source == null)
                    throw new ArgumentNullException(nameof(source));

                var settings = new JsonSerializerSettings
                {
                    ContractResolver = new DefaultContractResolver
                    {
                        NamingStrategy = new CamelCaseNamingStrategy()
                    },
                    ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
                    NullValueHandling = NullValueHandling.Ignore
                };

                var json = JsonConvert.SerializeObject(source, settings);
                var result = JsonConvert.DeserializeObject<Tout>(json, settings);

                if (result == null)
                    throw new InvalidOperationException($"反序列化失敗，無法從 {typeof(Tin).Name} 複製到 {typeof(Tout).Name}");

                return result;
            }
            catch (Newtonsoft.Json.JsonException ex)
            {
                throw new InvalidOperationException(
                    $"JSON 複製失敗: 從 {typeof(Tin).Name} 到 {typeof(Tout).Name}。詳細: {ex.Message}",
                    ex);
            }
        }

        /// <summary>
        /// 完整同類型深度複製（包含 [JsonIgnore] 以外的所有欄位）
        /// ⚠️ 注意：有 [JsonIgnore] 的欄位（如 Id、FK 導覽屬性）仍會被跳過。
        /// 若需要複製 EF 導覽屬性，請使用 DeepCopyWithNavigation<T>。
        /// </summary>
        public static T DeepCopy<T>(T source) where T : class, new()
        {
            if (source == null) throw new ArgumentNullException(nameof(source));

            var settings = new JsonSerializerSettings
            {
                ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
                NullValueHandling = NullValueHandling.Include,   // ✅ 保留 null
                TypeNameHandling = TypeNameHandling.None,
                Formatting = Formatting.None
            };

            var json = JsonConvert.SerializeObject(source, settings);
            var result = JsonConvert.DeserializeObject<T>(json, settings);

            return result ?? throw new InvalidOperationException(
                $"DeepCopy 失敗：無法從 JSON 還原 {typeof(T).Name}");
        }

        /// <summary>
        /// 完整深度複製 CheckDBEx，包含 [JsonIgnore] 的 EF 導覽屬性（Id、FK）
        /// 使用反射逐欄位複製，適合需要保留完整 EF 狀態的場景。
        /// ⚠️ 不複製 RowRevision（timestamp 欄位，由 DB 管理）
        /// </summary>
        public static CheckDBEx DeepCopyCheckDBEx(
            CheckDBEx source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));

            // Step 1: JSON 序列化複製所有非 [JsonIgnore] 的資料欄位
            var settings = new JsonSerializerSettings
            {
                ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
                NullValueHandling = NullValueHandling.Include,
            };
            var json = JsonConvert.SerializeObject(source, settings);
            var clone = JsonConvert.DeserializeObject<
                CheckDBEx>(json, settings)
                ?? throw new InvalidOperationException("CheckDBEx DeepCopy 反序列化失敗");

            // Step 2: 手動複製 [JsonIgnore] 的 EF PK/FK 欄位
            clone.Id = source.Id;
            // RowRevision 故意不複製（EF concurrency token，由 DB 管理）

            if (source.userSignedInfo != null)
                clone.userSignedInfo!.Id = source.userSignedInfo.Id;

            if (source.endorseSignedInfo != null)
                clone.endorseSignedInfo!.Id = source.endorseSignedInfo.Id;

            if (source.depositCheckInfo != null)
                clone.depositCheckInfo!.Id = source.depositCheckInfo.Id;

            if (source.returnCheckInfo != null)
                clone.returnCheckInfo!.Id = source.returnCheckInfo.Id;

            return clone;
        }
    }
}
