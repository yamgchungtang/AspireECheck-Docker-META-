
namespace NIECheckCommon.Models
{
    /// <summary>
    /// 提供用於處理實作 <see cref="IEnumerable{T}"/> 的物件的擴充方法。
    /// </summary>
    /// <remarks>This class contains utility methods that extend the functionality of enumerable collections.
    /// These methods are intended to simplify common operations when working with sequences in LINQ or other
    /// collection-processing scenarios.</remarks>
    public static class EnumerableExtensions
    {
        public static bool IsNullOrEmpty<T>(this IEnumerable<T>? source)
            => source == null || !source.Any();
    }

    /// <summary>
    /// 提供用於處理唯讀字典的擴充方法。
    /// </summary>
    /// <remarks>This class contains static methods that extend the functionality of types implementing <see
    /// cref="IReadOnlyDictionary{TKey, TValue}"/>. These methods are intended to simplify common dictionary operations
    /// and improve code readability.</remarks>
    public static class DictionaryExtensions
    {
        public static bool IsNullOrEmpty<TKey, TValue>(this IReadOnlyDictionary<TKey, TValue>? dict)
            => dict == null || dict.Count == 0;
    }


    /// <summary>
    /// 提供對字串執行常見空值或空字串檢查的擴充方法。
    /// </summary>
    /// <remarks>These methods extend the <see cref="string"/> type to simplify checking for null, empty, or
    /// whitespace-only strings in a concise and readable manner.</remarks>
    public static class StringExtensions
    {
        public static bool IsNullOrEmpty(this string? s) => string.IsNullOrEmpty(s);
        public static bool IsNullOrWhiteSpace(this string? s) => string.IsNullOrWhiteSpace(s);

        /// <summary>
        /// 將字串裁剪到最多 <paramref name="maxLength"/> 字元 - 用於寫入資料庫前的最後防線，
        /// 避免像 rCodeDesc（組合了描述文字、型別名稱、例外訊息等不定長度內容）這類欄位
        /// 超出其資料行的 [StringLength] 上限，導致 SqlException '字串或二進位資料會被截斷'。
        /// null 或已在長度內的字串原樣傳回。
        /// </summary>
        public static string? Truncate(this string? s, int maxLength)
            => (s == null || s.Length <= maxLength) ? s : s.Substring(0, maxLength);
    }
}

