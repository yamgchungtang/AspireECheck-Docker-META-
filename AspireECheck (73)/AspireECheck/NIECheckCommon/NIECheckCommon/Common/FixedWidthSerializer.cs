using NIECheckCommon.Models;
using NIECheckCommon.shared;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;

namespace NIECheckCommon.Common
{
    /// <summary>
    /// 固定寬度欄位序列化工具類別
    /// 使用 <see cref="StringLengthAttribute.MaximumLength"/> 作為欄位寬度，提供物件與固定寬度字串的雙向轉換。
    /// </summary>
    /// <remarks>
    /// <para><strong>主要功能：</strong></para>
    /// <list type="bullet">
    ///   <item><description>序列化物件為固定寬度字串（Serialize）</description></item>
    ///   <item><description>反序列化固定寬度字串為物件（Deserialize）</description></item>
    ///   <item><description>批次反序列化多筆記錄（DeserializeList）</description></item>
    ///   <item><description>支援數字右對齊（預設）和字串左對齊</description></item>
    ///   <item><description>支援自訂屬性順序和填充字元</description></item>
    /// </list>
    /// <para><strong>使用場景：</strong></para>
    /// <list type="bullet">
    ///   <item>金融交易檔案處理（FTP 傳輸格式）</item>
    ///   <item>銀行間對帳檔案</item>
    ///   <item>固定格式報表產生</item>
    ///   <item>舊系統整合（主機檔案格式）</item>
    /// </list>
    /// <para><strong>技術特點：</strong></para>
    /// <list type="bullet">
    ///   <item>使用 <see cref="StringLengthAttribute"/> 標註欄位寬度</item>
    ///   <item>數字型別自動右對齊並補零</item>
    ///   <item>字串型別自動左對齊並補空白</item>
    ///   <item>支援 nullable 型別</item>
    ///   <item>支援自訂文化設定（Culture）</item>
    /// </list>
    /// </remarks>
    /// <example>
    /// <code>
    /// // 定義資料模型
    /// public class Record
    /// {
    ///     [StringLength(8)] public string BankCode { get; set; }
    ///     [StringLength(7)] public string CheckNo { get; set; }
    ///     [StringLength(10)] public int Amount { get; set; }
    /// }
    /// 
    /// // 序列化
    /// var record = new Record { BankCode = "01234567", CheckNo = "AB00001", Amount = 1200 };
    /// string line = FixedWidthSerializer.Serialize(record);
    /// // "01234567AB00001 0000001200"
    /// 
    /// // 反序列化
    /// var parsed = FixedWidthSerializer.Deserialize&lt;Record&gt;(line);
    /// </code>
    /// </example>
    public static class FixedWidthSerializer
    {
        /// <summary>
        /// 序列化選項設定類別
        /// </summary>
        /// <remarks>
        /// 控制序列化和反序列化的行為，包括填充字元、對齊方式、錯誤處理等。
        /// </remarks>
        public class Options
        {
            /// <summary>
            /// 當值超過欄位寬度時是否拋出例外
            /// </summary>
            /// <remarks>
            /// <list type="bullet">
            ///   <item><strong>true:</strong> 拋出 <see cref="InvalidOperationException"/></item>
            ///   <item><strong>false (預設):</strong> 自動截斷字串</item>
            /// </list>
            /// </remarks>
            public bool ThrowOnTruncate { get; set; } = false;

            /// <summary>
            /// 字串欄位的填充字元（預設為空白）
            /// </summary>
            public char StringPadChar { get; set; } = ' ';

            /// <summary>
            /// 數字欄位的填充字元（預設為 '0'）
            /// </summary>
            public char NumberPadChar { get; set; } = '0';

            /// <summary>
            /// 數字是否右對齊（預設為 true）
            /// </summary>
            /// <remarks>
            /// <list type="bullet">
            ///   <item><strong>true (預設):</strong> 數字右對齊，左側補零（例如：0000001200）</item>
            ///   <item><strong>false:</strong> 數字左對齊，右側補空白</item>
            /// </list>
            /// </remarks>
            public bool RightAlignNumbers { get; set; } = true;

            /// <summary>
            /// 文化設定（預設為 InvariantCulture）
            /// </summary>
            /// <remarks>
            /// 用於數字和日期的格式化和解析。
            /// </remarks>
            public CultureInfo Culture { get; set; } = CultureInfo.InvariantCulture;
        }

        /// <summary>
        /// 將物件序列化為固定寬度字串
        /// </summary>
        /// <typeparam name="T">物件型別</typeparam>
        /// <param name="obj">要序列化的物件</param>
        /// <param name="options">序列化選項（可選）</param>
        /// <param name="propertyOrder">屬性順序（可選，若為 null 則使用反射順序）</param>
        /// <returns>固定寬度格式的字串</returns>
        /// <exception cref="ArgumentNullException">當 obj 為 null</exception>
        /// <exception cref="InvalidOperationException">當 ThrowOnTruncate=true 且值超過欄位寬度</exception>
        /// <remarks>
        /// <para><strong>序列化規則：</strong></para>
        /// <list type="number">
        ///   <item>只處理標註 <see cref="StringLengthAttribute"/> 的屬性</item>
        ///   <item>使用 <see cref="StringLengthAttribute.MaximumLength"/> 作為欄位寬度</item>
        ///   <item>數字型別右對齊，左側補零（可設定）</item>
        ///   <item>字串型別左對齊，右側補空白</item>
        ///   <item>null 值轉換為空字串</item>
        ///   <item>實作 <see cref="IFormattable"/> 的型別使用指定 Culture 格式化</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// var record = new PresentFTPRecord 
        /// { 
        ///     payingBkCod = "01123456",  // [StringLength(8)]
        ///     checkNo = "AB00001",       // [StringLength(7)]
        ///     amt = 1200                 // [StringLength(10)]
        /// };
        /// 
        /// var options = new FixedWidthSerializer.Options
        /// {
        ///     ThrowOnTruncate = false,
        ///     NumberPadChar = '0',
        ///     RightAlignNumbers = true
        /// };
        /// 
        /// string line = FixedWidthSerializer.Serialize(record, options);
        /// // "01123456AB00001 0000001200"
        /// </code>
        /// </example>
        public static string Serialize<T>(T obj, Options? options = null, IEnumerable<string>? propertyOrder = null)
        {
            if (obj == null) throw new ArgumentNullException(nameof(obj));
            options ??= new Options();

            var type = typeof(T);
            var props = GetOrderedProperties(type, propertyOrder);

            var sb = new StringBuilder();
            foreach (var p in props)
            {
                var sl = p.GetCustomAttribute<StringLengthAttribute>();
                if (sl == null) continue; // skip properties without StringLengthAttribute

                int width = sl.MaximumLength;
                var raw = p.GetValue(obj);
                string s = raw switch
                {
                    null => string.Empty,
                    IFormattable f => f.ToString(null, options.Culture),
                    _ => raw.ToString() ?? string.Empty
                };

                if (s.Length > width)
                {
                    if (options.ThrowOnTruncate) throw new InvalidOperationException($"{p.Name} value too long ({s.Length} > {width})");
                    s = s.Substring(0, width);
                }

                if (IsNumericType(GetNonNullableType(p.PropertyType)))
                {
                    // right-align numbers (pad left)
                    if (options.RightAlignNumbers)
                        sb.Append(s.PadLeft(width, options.NumberPadChar));
                    else
                        sb.Append(s.PadRight(width, options.StringPadChar));
                }
                else
                {
                    // strings etc. -> pad right
                    sb.Append(s.PadRight(width, options.StringPadChar));
                }
            }

            return sb.ToString();
        }

        /// <summary>
        /// 將固定寬度字串反序列化為物件
        /// </summary>
        /// <typeparam name="T">目標物件型別（必須有無參數建構子）</typeparam>
        /// <param name="line">固定寬度格式的字串</param>
        /// <param name="options">反序列化選項（可選）</param>
        /// <param name="propertyOrder">屬性順序（可選，必須與序列化時相同）</param>
        /// <returns>反序列化後的物件</returns>
        /// <exception cref="ArgumentNullException">當 line 為 null</exception>
        /// <exception cref="FormatException">當輸入字串長度不足或格式錯誤</exception>
        /// <remarks>
        /// <para><strong>反序列化規則：</strong></para>
        /// <list type="number">
        ///   <item>按照屬性順序依次擷取固定寬度的字串片段</item>
        ///   <item>數字型別：移除前導空白，空字串轉為 0 或 null（nullable）</item>
        ///   <item>字串型別：移除尾部空白</item>
        ///   <item>其他型別：嘗試使用 <see cref="Convert.ChangeType"/> 轉換</item>
        ///   <item>nullable 型別遇到空白字串時設為 null</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// string line = "01123456AB00001 0000001200";
        /// var options = new FixedWidthSerializer.Options();
        /// 
        /// var record = FixedWidthSerializer.Deserialize&lt;PresentFTPRecord&gt;(line, options);
        /// // record.payingBkCod = "01123456"
        /// // record.checkNo = "AB00001"
        /// // record.amt = 1200
        /// </code>
        /// </example>
        public static T Deserialize<T>(string line, Options? options = null, IEnumerable<string>? propertyOrder = null) where T : new()
        {
            if (line == null) throw new ArgumentNullException(nameof(line));
            options ??= new Options();

            var type = typeof(T);
            var props = GetOrderedProperties(type, propertyOrder);
            int pos = 0;
            var instance = new T();

            foreach (var p in props)
            {
                var sl = p.GetCustomAttribute<StringLengthAttribute>();
                if (sl == null) continue;

                int width = sl.MaximumLength;
                if (pos + width > line.Length)
                    throw new FormatException($"Input too short for property {p.Name} expected width {width} at pos {pos}.");

                var rawPart = line.Substring(pos, width);
                pos += width;

                // Trim depending on type
                var targetType = GetNonNullableType(p.PropertyType);

                if (IsNumericType(targetType))
                {
                    // remove spaces; if all spaces -> null/default
                    var trimmed = rawPart.Trim();
                    if (string.IsNullOrEmpty(trimmed))
                    {
                        // set null for nullable, else 0
                        if (IsNullable(p.PropertyType)) p.SetValue(instance, null);
                        else p.SetValue(instance, Convert.ChangeType(0, targetType, options.Culture));
                        continue;
                    }

                    object parsed = targetType == typeof(int) ? int.Parse(trimmed, options.Culture) :
                                    targetType == typeof(long) ? long.Parse(trimmed, options.Culture) :
                                    targetType == typeof(short) ? short.Parse(trimmed, options.Culture) :
                                    targetType == typeof(decimal) ? decimal.Parse(trimmed, options.Culture) :
                                    targetType == typeof(double) ? double.Parse(trimmed, options.Culture) :
                                    Convert.ChangeType(trimmed, targetType, options.Culture);

                    p.SetValue(instance, parsed);
                }
                else // string, Date string, etc.
                {
                    // keep trailing spaces trimmed for strings
                    var v = rawPart.TrimEnd();
                    if (p.PropertyType == typeof(string))
                        p.SetValue(instance, v);
                    else
                    {
                        // try to convert (e.g. DateTime, enums)
                        if (IsNullable(p.PropertyType) && string.IsNullOrWhiteSpace(v))
                        {
                            p.SetValue(instance, null);
                        }
                        else
                        {
                            try
                            {
                                var converted = Convert.ChangeType(v, targetType, options.Culture);
                                p.SetValue(instance, converted);
                            }
                            catch
                            {
                                // fallback: set raw string for non-convertible types if assignable
                                if (p.PropertyType.IsAssignableFrom(typeof(string))) p.SetValue(instance, v);
                                else throw;
                            }
                        }
                    }
                }
            }

            return instance;
        }

        /// <summary>
        /// 將包含多筆固定寬度記錄的字串批次反序列化為物件清單
        /// </summary>
        /// <typeparam name="T">目標物件型別</typeparam>
        /// <param name="input">包含多筆記錄的字串（可多行或單行連續）</param>
        /// <param name="allowIncompleteLast">是否允許最後一筆記錄不完整（預設 false）</param>
        /// <param name="options">反序列化選項（可選）</param>
        /// <param name="propertyOrder">屬性順序（可選）</param>
        /// <returns>反序列化後的物件清單</returns>
        /// <exception cref="ArgumentNullException">當 input 為 null</exception>
        /// <exception cref="InvalidOperationException">當型別沒有標註 StringLengthAttribute</exception>
        /// <exception cref="FormatException">當記錄長度不符且 allowIncompleteLast=false</exception>
        /// <remarks>
        /// <para><strong>支援格式：</strong></para>
        /// <list type="bullet">
        ///   <item>多行字串（以 CRLF 或 LF 分隔）</item>
        ///   <item>單行連續字串（多筆記錄連續排列）</item>
        ///   <item>每行可包含多筆記錄（長度為 recordWidth 的整數倍）</item>
        /// </list>
        /// <para><strong>allowIncompleteLast 參數說明：</strong></para>
        /// <list type="bullet">
        ///   <item><strong>true:</strong> 最後一筆不完整的記錄會用 StringPadChar 補齊後解析</item>
        ///   <item><strong>false (預設):</strong> 遇到不完整記錄會拋出 <see cref="FormatException"/></item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// // 範例 1: 多行檔案（每行一筆記錄）
        /// string input = @"01123456AB00001 0000001200
        /// 02234567BC00002 0000002400
        /// 03345678CD00003 0000003600";
        /// 
        /// var records = FixedWidthSerializer.DeserializeList&lt;PresentFTPRecord&gt;(input);
        /// // records.Count = 3
        /// 
        /// // 範例 2: 單行連續（多筆記錄）
        /// string input2 = "01123456AB00001 000000120002234567BC00002 0000002400";
        /// var records2 = FixedWidthSerializer.DeserializeList&lt;PresentFTPRecord&gt;(input2);
        /// // records2.Count = 2
        /// 
        /// // 範例 3: 允許不完整記錄
        /// string input3 = "01123456AB00001 000000120002234567BC";  // 最後一筆不完整
        /// var records3 = FixedWidthSerializer.DeserializeList&lt;PresentFTPRecord&gt;(input3, allowIncompleteLast: true);
        /// // 最後一筆會補空白後解析
        /// </code>
        /// </example>
        public static List<T> DeserializeList<T>(string input, bool allowIncompleteLast = false, Options? options = null, IEnumerable<string>? propertyOrder = null) where T : new()
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            options ??= new Options();

            var type = typeof(T);
            var props = GetOrderedProperties(type, propertyOrder).ToList();

            // 計算 record width（只計算有 StringLengthAttribute 的屬性）
            var widths = props
                .Select(p => p.GetCustomAttribute<StringLengthAttribute>())
                .Where(sl => sl != null)
                .Select(sl => sl!.MaximumLength)
                .ToList();

            if (widths.Count == 0)
                throw new InvalidOperationException($"Type {type.Name} 沒有任何屬性標註 {nameof(StringLengthAttribute)}，無法推算 record width.");

            int recordWidth = widths.Sum();
            var result = new List<T>();

            // 正規化換行，支援 CRLF / LF
            var lines = input.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);

            foreach (var rawLine in lines)
            {
                if (string.IsNullOrEmpty(rawLine)) continue;

                var line = rawLine;

                // 若行長度小於或不是 recordWidth 的整數倍，視情況處理
                if (line.Length % recordWidth != 0)
                {
                    if (!allowIncompleteLast)
                    {
                        throw new FormatException($"輸入長度 {line.Length} 不是單筆記錄寬度 {recordWidth} 的整數倍（line: '{line.Substring(0, Math.Min(40, line.Length))}...'）。");
                    }

                    // allowIncompleteLast = true -> 處理可包含完整多筆記錄與最後一筆不足長度的情形
                    int fullRecords = line.Length / recordWidth;
                    int pos = 0;
                    for (int i = 0; i < fullRecords; i++)
                    {
                        var seg = line.Substring(pos, recordWidth);
                        result.Add(Deserialize<T>(seg, options, propertyOrder));
                        pos += recordWidth;
                    }

                    int rem = line.Length - pos;
                    if (rem > 0)
                    {
                        var lastSeg = line.Substring(pos, rem).PadRight(recordWidth, options.StringPadChar);
                        result.Add(Deserialize<T>(lastSeg, options, propertyOrder));
                    }

                    continue;
                }

                // 行長為 recordWidth 的整數倍 -> 可能包含多筆記錄
                for (int pos = 0; pos < line.Length; pos += recordWidth)
                {
                    var seg = line.Substring(pos, recordWidth);
                    result.Add(Deserialize<T>(seg, options, propertyOrder));
                }
            }

            return result;
        }

        /// <summary>
        /// 取得已排序的屬性清單
        /// </summary>
        /// <param name="type">型別</param>
        /// <param name="propertyOrder">指定的屬性順序（可選）</param>
        /// <returns>屬性清單（迭代器）</returns>
        /// <exception cref="ArgumentException">當指定的屬性名稱不存在</exception>
        /// <remarks>
        /// 若未指定 propertyOrder，則依照 MetadataToken 排序（反射順序）。
        /// </remarks>
        private static IEnumerable<PropertyInfo> GetOrderedProperties(Type type, IEnumerable<string>? propertyOrder)
        {
            if (propertyOrder != null)
            {
                foreach (var name in propertyOrder)
                {
                    var p = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                    if (p == null) throw new ArgumentException($"Property '{name}' not found on {type.Name}");
                    yield return p;
                }

                yield break;
            }

            // Use yield return for iterator method to avoid mixing iterator and non-iterator returns
            var props = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                            .OrderBy(p => p.MetadataToken);
            foreach (var p in props)
            {
                yield return p;
            }
        }

        /// <summary>
        /// 判斷型別是否為 nullable
        /// </summary>
        private static bool IsNullable(Type t) => Nullable.GetUnderlyingType(t) != null;

        /// <summary>
        /// 取得非 nullable 的基礎型別
        /// </summary>
        private static Type GetNonNullableType(Type t) => Nullable.GetUnderlyingType(t) ?? t;

        /// <summary>
        /// 判斷型別是否為數字型別
        /// </summary>
        /// <param name="t">型別</param>
        /// <returns>是數字型別回傳 true</returns>
        /// <remarks>
        /// 支援的數字型別：byte, sbyte, short, ushort, int, uint, long, ulong, float, double, decimal
        /// </remarks>
        private static bool IsNumericType(Type t)
        {
            var tc = Type.GetTypeCode(t);
            return tc == TypeCode.Byte || tc == TypeCode.SByte ||
                   tc == TypeCode.Int16 || tc == TypeCode.UInt16 ||
                   tc == TypeCode.Int32 || tc == TypeCode.UInt32 ||
                   tc == TypeCode.Int64 || tc == TypeCode.UInt64 ||
                   tc == TypeCode.Single || tc == TypeCode.Double ||
                   tc == TypeCode.Decimal;
        }

        //public List<PresentFTPRecord> ParseBankFile(string fileContent)
        //{
        //    var options = new FixedWidthSerializer.Options
        //    {
        //        ThrowOnTruncate = false,
        //        NumberPadChar = '0',
        //        RightAlignNumbers = true
        //    };
        //    var records = FixedWidthSerializer.DeserializeList<PresentFTPRecord>(fileContent, options: options);
        //    return records;
        //}
    }

    namespace NIECheckCommon.Common
    {
        /// <summary>
        /// 固定寬度欄位序列化工具類別（左補空白版本）
        /// 與 <see cref="FixedWidthSerializer"/> 的差異：<strong>字串欄位使用左補空白（PadLeft）而非右補空白</strong>
        /// </summary>
        /// <remarks>
        /// <para><strong>主要差異：</strong></para>
        /// <list type="bullet">
        ///   <item>FixedWidthSerializer: 字串右補空白（<c>PadRight</c>）- 一般用途</item>
        ///   <item>FixedWidthSerializerLeftPad: 字串左補空白（<c>PadLeft</c>）- 特殊格式需求</item>
        /// </list>
        /// <para><strong>使用場景：</strong></para>
        /// <list type="bullet">
        ///   <item>特定銀行系統要求字串左對齊</item>
        ///   <item>主機系統相容性需求</item>
        ///   <item>特殊報表格式</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// // 比較差異
        /// // FixedWidthSerializer:        "ABC     " (右補空白)
        /// // FixedWidthSerializerLeftPad: "     ABC" (左補空白)
        /// </code>
        /// </example>
        public static class FixedWidthSerializerLeftPad
        {
            /// <summary>
            /// 序列化選項設定類別（與 FixedWidthSerializer.Options 相同）
            /// </summary>
            public class Options
            {
                /// <summary>
                /// 當值超過欄位寬度時是否拋出例外
                /// </summary>
                public bool ThrowOnTruncate { get; set; } = false;

                /// <summary>
                /// 字串欄位的填充字元（預設為空白）
                /// </summary>
                public char StringPadChar { get; set; } = ' ';

                /// <summary>
                /// 數字欄位的填充字元（預設為 '0'）
                /// </summary>
                public char NumberPadChar { get; set; } = '0';

                /// <summary>
                /// 數字是否右對齊（預設為 true）
                /// </summary>
                public bool RightAlignNumbers { get; set; } = true;

                /// <summary>
                /// 文化設定（預設為 InvariantCulture）
                /// </summary>
                public CultureInfo Culture { get; set; } = CultureInfo.InvariantCulture;
            }

            /// <summary>
            /// 將物件序列化為固定寬度字串（字串使用左補空白）
            /// </summary>
            /// <typeparam name="T">物件型別</typeparam>
            /// <param name="obj">要序列化的物件</param>
            /// <param name="options">序列化選項（可選）</param>
            /// <param name="propertyOrder">屬性順序（可選）</param>
            /// <returns>固定寬度格式的字串</returns>
            /// <remarks>
            /// <para><strong>⚠️ 與 FixedWidthSerializer 的差異：</strong></para>
            /// <para>字串欄位使用 <c>PadLeft</c>（左補空白）而非 <c>PadRight</c>（右補空白）</para>
            /// </remarks>
            public static string Serialize<T>(T obj, Options? options = null, IEnumerable<string>? propertyOrder = null)
            {
                if (obj == null) throw new ArgumentNullException(nameof(obj));
                options ??= new Options();

                var type = typeof(T);
                var props = GetOrderedProperties(type, propertyOrder);

                var sb = new StringBuilder();
                foreach (var p in props)
                {
                    var sl = p.GetCustomAttribute<StringLengthAttribute>();
                    if (sl == null) continue; // skip properties without StringLengthAttribute

                    int width = sl.MaximumLength;
                    var raw = p.GetValue(obj);
                    string s = raw switch
                    {
                        null => string.Empty,
                        IFormattable f => f.ToString(null, options.Culture),
                        _ => raw.ToString() ?? string.Empty
                    };

                    if (s.Length > width)
                    {
                        if (options.ThrowOnTruncate) throw new InvalidOperationException($"{p.Name} value too long ({s.Length} > {width})");
                        s = s.Substring(0, width);
                    }

                    if (IsNumericType(GetNonNullableType(p.PropertyType)))
                    {
                        // right-align numbers (pad left)
                        if (options.RightAlignNumbers)
                            sb.Append(s.PadLeft(width, options.NumberPadChar));
                        else
                            sb.Append(s.PadRight(width, options.StringPadChar));
                    }
                    else
                    {
                        // ⚠️ 差異：strings etc. -> pad left (使用左補，符合需求)
                        sb.Append(s.PadLeft(width, options.StringPadChar));
                    }
                }

                return sb.ToString();
            }

            /// <summary>
            /// 將固定寬度字串反序列化為物件（與 FixedWidthSerializer.Deserialize 相同）
            /// </summary>
            public static T Deserialize<T>(string line, Options? options = null, IEnumerable<string>? propertyOrder = null) where T : new()
            {
                if (line == null) throw new ArgumentNullException(nameof(line));
                options ??= new Options();

                var type = typeof(T);
                var props = GetOrderedProperties(type, propertyOrder);
                int pos = 0;
                var instance = new T();

                foreach (var p in props)
                {
                    var sl = p.GetCustomAttribute<StringLengthAttribute>();
                    if (sl == null) continue;

                    int width = sl.MaximumLength;
                    if (pos + width > line.Length)
                        throw new FormatException($"Input too short for property {p.Name} expected width {width} at pos {pos}.");

                    var rawPart = line.Substring(pos, width);
                    pos += width;

                    // Trim depending on type
                    var targetType = GetNonNullableType(p.PropertyType);

                    if (IsNumericType(targetType))
                    {
                        // remove spaces; if all spaces -> null/default
                        var trimmed = rawPart.Trim();
                        if (string.IsNullOrEmpty(trimmed))
                        {
                            // set null for nullable, else 0
                            if (IsNullable(p.PropertyType)) p.SetValue(instance, null);
                            else p.SetValue(instance, Convert.ChangeType(0, targetType, options.Culture));
                            continue;
                        }

                        object parsed = targetType == typeof(int) ? int.Parse(trimmed, options.Culture) :
                                        targetType == typeof(long) ? long.Parse(trimmed, options.Culture) :
                                        targetType == typeof(short) ? short.Parse(trimmed, options.Culture) :
                                        targetType == typeof(decimal) ? decimal.Parse(trimmed, options.Culture) :
                                        targetType == typeof(double) ? double.Parse(trimmed, options.Culture) :
                                        Convert.ChangeType(trimmed, targetType, options.Culture);

                        p.SetValue(instance, parsed);
                    }
                    else // string, Date string, etc.
                    {
                        // keep trailing spaces trimmed for strings
                        var v = rawPart.TrimEnd();
                        if (p.PropertyType == typeof(string))
                            p.SetValue(instance, v);
                        else
                        {
                            // try to convert (e.g. DateTime, enums)
                            if (IsNullable(p.PropertyType) && string.IsNullOrWhiteSpace(v))
                            {
                                p.SetValue(instance, null);
                            }
                            else
                            {
                                try
                                {
                                    var converted = Convert.ChangeType(v, targetType, options.Culture);
                                    p.SetValue(instance, converted);
                                }
                                catch
                                {
                                    // fallback: set raw string for non-convertible types if assignable
                                    if (p.PropertyType.IsAssignableFrom(typeof(string))) p.SetValue(instance, v);
                                    else throw;
                                }
                            }
                        }
                    }
                }

                return instance;
            }

            /// <summary>
            /// 取得已排序的屬性清單
            /// </summary>
            /// <param name="type">型別</param>
            /// <param name="propertyOrder">指定的屬性順序（可選）</param>
            /// <returns>屬性清單（迭代器）</returns>
            /// <exception cref="ArgumentException">當指定的屬性名稱不存在</exception>
            /// <remarks>
            /// 若未指定 propertyOrder，則依照 MetadataToken 排序（反射順序）。
            /// </remarks>
            private static IEnumerable<PropertyInfo> GetOrderedProperties(Type type, IEnumerable<string>? propertyOrder)
            {
                if (propertyOrder != null)
                {
                    foreach (var name in propertyOrder)
                    {
                        var p = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                        if (p == null) throw new ArgumentException($"Property '{name}' not found on {type.Name}");
                        yield return p;
                    }

                    yield break;
                }

                // Use yield return for iterator method to avoid mixing iterator and non-iterator returns
                var props = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                                .OrderBy(p => p.MetadataToken);
                foreach (var p in props)
                {
                    yield return p;
                }
            }

            /// <summary>
            /// 判斷型別是否為 nullable
            /// </summary>
            private static bool IsNullable(Type t) => Nullable.GetUnderlyingType(t) != null;

            /// <summary>
            /// 取得非 nullable 的基礎型別
            /// </summary>
            private static Type GetNonNullableType(Type t) => Nullable.GetUnderlyingType(t) ?? t;

            /// <summary>
            /// 判斷型別是否為數字型別
            /// </summary>
            private static bool IsNumericType(Type t)
            {
                var tc = Type.GetTypeCode(t);
                return tc == TypeCode.Byte || tc == TypeCode.SByte ||
                       tc == TypeCode.Int16 || tc == TypeCode.UInt16 ||
                       tc == TypeCode.Int32 || tc == TypeCode.UInt32 ||
                       tc == TypeCode.Int64 || tc == TypeCode.UInt64 ||
                       tc == TypeCode.Single || tc == TypeCode.Double ||
                       tc == TypeCode.Decimal;
            }
        }
    }

    namespace NIECheckCommon.Common
    {
        /// <summary>
        /// 固定寬度序列化工具的使用範例類別
        /// 示範如何使用 <see cref="FixedWidthSerializer"/> 進行序列化和反序列化操作
        /// </summary>
        /// <remarks>
        /// 此類別提供完整的使用範例，包含欄位定義、選項設定、序列化和反序列化流程。
        /// </remarks>
        public static class FixedWidthSample
        {
            /// <summary>
            /// 固定寬度序列化示範方法
            /// </summary>
            /// <remarks>
            /// <para><strong>示範內容：</strong></para>
            /// <list type="number">
            ///   <item>定義測試資料（PresentFTPRecord）</item>
            ///   <item>設定序列化選項</item>
            ///   <item>明確指定欄位順序</item>
            ///   <item>執行序列化並輸出結果</item>
            ///   <item>執行反序列化並驗證結果</item>
            /// </list>
            /// <para><strong>預期輸出：</strong></para>
            /// <code>
            /// Serialized line:
            /// '01123456AB00001P012345600012345661000000120020251205'
            /// Length = 52
            /// Deserialized object:
            /// payingBkCod='01123456', checkNo='AB00001', amt=1200, checkD='20251205'
            /// </code>
            /// </remarks>
            public static void Demo()
            {
                var rec = new PresentFTPRecord
                {
                    payingBkCod = "01123456",  // 寬度 8
                    checkNo = "AB00001",       // 寬度 7
                    payeeBkCod = "P0123456",   // 寬度 8
                    drwrAcctNo = "000123456",  // 寬度 9
                    checkType = "61",          // 寬度 2
                    amt = 1200,                // 寬度 10 (數字會左補零)
                    checkD = "20251205"        // 寬度 8
                };

                var options = new FixedWidthSerializer.Options
                {
                    ThrowOnTruncate = false,
                    StringPadChar = ' ',   // 字串使用空白右補
                    NumberPadChar = '0',   // 數字使用 0 左補
                    RightAlignNumbers = true
                };

                // 明確指定欄位順序以避免反射順序差異
                var order = new[]
                {
                "payingBkCod",
                "checkNo",
                "payeeBkCod",
                "drwrAcctNo",
                "checkType",
                "amt",
                "checkD"
            };

                // 序列化
                string line = FixedWidthSerializer.Serialize(rec, options, order);
                Console.WriteLine("Serialized line:");
                Console.WriteLine($"'{line}'");
                Console.WriteLine($"Length = {line.Length}");

                // 反序列化
                var parsed = FixedWidthSerializer.Deserialize<PresentFTPRecord>(line, options, order);
                Console.WriteLine("Deserialized object:");
                Console.WriteLine($"payingBkCod='{parsed.payingBkCod}', checkNo='{parsed.checkNo}', amt={parsed.amt}, checkD='{parsed.checkD}'");
            }



        }
    }
}

//Serialized line:
//'01123456AB00001P012345600012345661000000120020251205'
//Length = 52
//Deserialized object:
//payingBkCod = '01123456'
//checkNo = 'AB00001'
//payeeBkCod = 'P0123456'
//drwrAcctNo = '000123456'
//checkType = '61'
//amt = 1200
//checkD = '20251205'