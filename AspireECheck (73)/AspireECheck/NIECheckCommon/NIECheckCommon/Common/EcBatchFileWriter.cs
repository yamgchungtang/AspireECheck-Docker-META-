using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace NIECheckCommon.Common
{
    /// <summary>
    /// V4 批次匯出檔（EC01-EC21，含 CTLREC）專用的固定寬度序列化工具。
    /// </summary>
    /// <remarks>
    /// <para><strong>與既有 <see cref="FixedWidthSerializer"/> 的差異：</strong></para>
    /// <list type="bullet">
    ///   <item><description>
    ///   <see cref="FixedWidthSerializer"/>／<see cref="FixedWidthSerializerLeftPad"/> 以 .NET 字串的
    ///   <c>Length</c>（UTF-16 字元數）計算欄寬 — 對既有的「提示交換明細檔」（銀行代號、票號、金額等純
    ///   ASCII 欄位）沒有問題，但 V4 規格明文規定 EC01-EC21 系列檔案「長度以 byte 計」。中文欄位（例如
    ///   銀行/分行名稱、交換區名稱等）在 UTF-8 下每個中文字為 3 bytes，若仍用字元數計算欄寬會算錯，導致
    ///   欄位寬度不符、後續欄位全部位移。
    ///   </description></item>
    ///   <item><description>
    ///   本類別改用指定 Encoding（EC 檔預設 UTF-8）的「位元組長度」做截斷與補齊，確保輸出檔案每筆記錄
    ///   的總 byte 數與規格相符。截斷一律在「字元邊界」上進行（不會切斷單一多位元組字元），若規格要求
    ///   在拿到實際欄位長度前，寧可拋例外也不要產生半個字（已毀損）的中文字元。
    ///   </description></item>
    ///   <item><description>
    ///   沿用與 <see cref="FixedWidthSerializer"/> 相同的 <c>[StringLength(N)]</c> 屬性慣例定義欄寬，
    ///   維持本專案一致的用法與既有 PresentFTPRecord 類的開發習慣。
    ///   </description></item>
    /// </list>
    /// <para><strong>刻意不處理的部分：</strong></para>
    /// <list type="bullet">
    ///   <item><description>
    ///   CNS11643 轉 Base64（規格要求「戶名」欄位之編碼方式）：見 <see cref="Cns11643NotImplemented"/>，
    ///   本次先不實作，原因詳見該類別的說明。
    ///   </description></item>
    /// </list>
    /// </remarks>
    public static class FixedWidthSerializerByteAware
    {
        public class Options
        {
            /// <summary> 計算/截斷/補齊欄位寬度所用的編碼。V4 EC 檔規格預設為 UTF-8（不含 BOM）。 </summary>
            public Encoding Encoding { get; set; } = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

            /// <summary> 當值超過欄位寬度（以 byte 計）時是否拋出例外；false（預設）則自動截斷。 </summary>
            public bool ThrowOnTruncate { get; set; } = false;

            /// <summary> 文數字欄位的補齊字元（規格：右靠左補空白 → 補在右側）。 </summary>
            public char StringPadChar { get; set; } = ' ';

            /// <summary> 數字欄位的補齊字元（規格：左靠右補 0 → 補在左側）。 </summary>
            public char NumberPadChar { get; set; } = '0';

            /// <summary> 數字是否右對齊、左側補零（預設 true，符合規格「數字欄右靠，左補0」）。 </summary>
            public bool RightAlignNumbers { get; set; } = true;

            public CultureInfo Culture { get; set; } = CultureInfo.InvariantCulture;
        }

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
                if (sl == null) continue; // 未標註 [StringLength] 的屬性略過，與 FixedWidthSerializer 行為一致

                int widthBytes = sl.MaximumLength;
                var raw = p.GetValue(obj);
                string s = raw switch
                {
                    null => string.Empty,
                    IFormattable f => f.ToString(null, options.Culture),
                    _ => raw.ToString() ?? string.Empty
                };

                bool isNumeric = IsNumericType(GetNonNullableType(p.PropertyType));

                if (isNumeric)
                {
                    // 數字欄位一律為 ASCII 數字（含符號），byte 數 == 字元數，沿用既有的字元層級處理即可。
                    if (s.Length > widthBytes)
                    {
                        if (options.ThrowOnTruncate)
                            throw new InvalidOperationException($"{p.Name} 數值過長（{s.Length} > {widthBytes}）。");
                        s = s.Substring(0, widthBytes);
                    }
                    sb.Append(options.RightAlignNumbers
                        ? s.PadLeft(widthBytes, options.NumberPadChar)
                        : s.PadRight(widthBytes, options.StringPadChar));
                }
                else
                {
                    sb.Append(PadOrTruncateByBytes(s, widthBytes, options.StringPadChar, options.Encoding, options.ThrowOnTruncate, p.Name));
                }
            }

            return sb.ToString();
        }

        /// <summary>
        /// Serialize&lt;T&gt; 的反向操作：把一行已依固定寬度排版好的記錄解析回物件。呼叫端必須明確
        /// 提供 propertyOrder（與序列化時的欄位順序一致），不依賴反射排序——Serialize 在未提供
        /// propertyOrder 時用 MetadataToken 排序，只在「單一型別自身宣告的屬性」之間可靠，跨型別
        /// （例如直接解析成 DB 衍生類別）比較 MetadataToken 沒有保證，這裡刻意不冒這個風險。
        /// </summary>
        public static T Deserialize<T>(string line, Options? options = null, IEnumerable<string>? propertyOrder = null) where T : new()
        {
            if (line == null) throw new ArgumentNullException(nameof(line));
            if (propertyOrder == null) throw new ArgumentNullException(nameof(propertyOrder), "Deserialize<T> 必須明確提供 propertyOrder，不依賴反射排序。");
            options ??= new Options();

            var type = typeof(T);
            var props = GetOrderedProperties(type, propertyOrder).ToList();

            byte[] lineBytes = options.Encoding.GetBytes(line);
            int offset = 0;
            var obj = new T();

            foreach (var p in props)
            {
                var sl = p.GetCustomAttribute<StringLengthAttribute>();
                if (sl == null) continue; // 未標註 [StringLength] 的屬性（例如 DB 衍生類別的 Id）略過，與 Serialize 行為一致

                int widthBytes = sl.MaximumLength;
                if (offset + widthBytes > lineBytes.Length)
                    throw new InvalidOperationException($"{p.Name} 欄位超出記錄實際長度（需要到 byte {offset + widthBytes}，記錄只有 {lineBytes.Length} bytes）。");

                string raw = options.Encoding.GetString(lineBytes, offset, widthBytes);
                offset += widthBytes;

                var nonNullableType = GetNonNullableType(p.PropertyType);
                bool isNumeric = IsNumericType(nonNullableType);

                if (isNumeric)
                {
                    string digits = raw.TrimStart(options.NumberPadChar);
                    if (digits.Length == 0) digits = "0";
                    long parsed;
                    try
                    {
                        parsed = long.Parse(digits, NumberStyles.Integer, options.Culture);
                    }
                    catch (Exception ex)
                    {
                        throw new InvalidOperationException($"{p.Name} 數值欄位解析失敗，原始內容「{raw}」。", ex);
                    }

                    if (IsNullable(p.PropertyType) && parsed == 0)
                    {
                        p.SetValue(obj, null);
                    }
                    else
                    {
                        object converted = Convert.ChangeType(parsed, nonNullableType, options.Culture);
                        p.SetValue(obj, converted);
                    }
                }
                else
                {
                    string val = raw.TrimEnd(options.StringPadChar);
                    p.SetValue(obj, val);
                }
            }

            return obj;
        }

        /// <summary>
        /// 將字串依指定 Encoding 的 byte 長度補齊／截斷至 widthBytes，並補在右側（文數字欄位慣例）。
        /// 截斷一律在字元邊界上進行，絕不切斷單一多位元組字元產生半個字。
        /// </summary>
        public static string PadOrTruncateByBytes(string? value, int widthBytes, char padChar, Encoding encoding, bool throwOnTruncate = false, string? fieldNameForError = null)
        {
            value ??= string.Empty;
            int actualBytes = encoding.GetByteCount(value);

            if (actualBytes > widthBytes)
            {
                if (throwOnTruncate)
                    throw new InvalidOperationException($"{fieldNameForError ?? "(field)"} 內容過長（{actualBytes} bytes > {widthBytes} bytes）。");

                // 逐字元（含代理對）往回縮短，直到 byte 數不超過上限，確保不切斷多位元組字元。
                var enumerator = StringInfo.GetTextElementEnumerator(value);
                var sb = new StringBuilder();
                int bytes = 0;
                while (enumerator.MoveNext())
                {
                    string element = (string)enumerator.Current;
                    int elementBytes = encoding.GetByteCount(element);
                    if (bytes + elementBytes > widthBytes) break;
                    sb.Append(element);
                    bytes += elementBytes;
                }
                value = sb.ToString();
                actualBytes = bytes;
            }

            int padBytes = widthBytes - actualBytes;
            if (padBytes <= 0) return value;

            // padChar 預期為 ASCII（空白），1 char = 1 byte，故補齊數量 == padBytes。
            int padCharBytes = encoding.GetByteCount(new[] { padChar });
            int padCount = padCharBytes > 0 ? padBytes / padCharBytes : padBytes;
            return value + new string(padChar, padCount);
        }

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

            var props = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                            .OrderBy(p => p.MetadataToken);
            foreach (var p in props) yield return p;
        }

        private static bool IsNullable(Type t) => Nullable.GetUnderlyingType(t) != null;
        private static Type GetNonNullableType(Type t) => Nullable.GetUnderlyingType(t) ?? t;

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

    /// <summary>
    /// EC 批次檔的整檔輸出工具：CRLF 換行、UTF-8 <strong>不含 BOM</strong>、二進位寫入。
    /// </summary>
    /// <remarks>
    /// 刻意不重用 <see cref="IssueControllerFtpHelpers.WriteToFileAsync"/> — 該方法使用
    /// <c>System.Text.Encoding.UTF8</c>（靜態實例，GetPreamble() 會輸出 3-byte BOM），
    /// 用於既有的「提示交換明細檔」流程；若直接套用在 EC 檔會產生 V4 規格明文禁止的 BOM
    /// （本 session 稍早才排查過一次「重複 BOM 導致 MSBuild 無法載入 .csproj」的事故，
    /// 這裡刻意用 <c>new UTF8Encoding(false)</c> 避免重蹈覆轍，兩者是不同問題但同一類風險）。
    /// </remarks>
    public static class EcBatchFileWriter
    {
        /// <summary> EC 檔案規格要求的編碼：UTF-8，不含 BOM。 </summary>
        public static readonly UTF8Encoding NoBomUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        /// <summary>
        /// 將多筆已序列化（定寬）的記錄以 CRLF 串接為檔案內容。
        /// 規格要求「無明細仍需首尾錄」，故呼叫端應自行確保 records 內已包含表頭/表尾（即使 0 筆明細）。
        /// </summary>
        public static string BuildContent(IEnumerable<string> records)
        {
            // 規格：CRLF 換行（讀取端需容忍 LF，但產出端一律用 CRLF）。結尾亦補一個 CRLF，
            // 與既有 PresentFTP 流程的 StringBuilder.Append 逐筆累加習慣一致。
            var sb = new StringBuilder();
            foreach (var r in records)
            {
                sb.Append(r);
                sb.Append("\r\n");
            }
            return sb.ToString();
        }

        /// <summary>
        /// 依 V4 共用/統計資料檔規格組出完整檔案內容：控制首錄（BOF + 資料代號 + 資料日期）
        /// + 明細錄（呼叫端已序列化好的定寬字串） + 控制尾錄（EOF + 資料代號 + 總筆數）。
        /// </summary>
        /// <param name="dataCode">資料代號，4 碼，例如 "EC01"。</param>
        /// <param name="dataDate">資料日期（用於控制首錄，不是檔名）。</param>
        /// <param name="detailRecords">已用 <see cref="FixedWidthSerializerByteAware"/> 序列化好的明細錄字串（不含換行）。</param>
        /// <remarks>
        /// 規格：「無明細資料時，檔案仍須包含控制首錄與控制尾錄，控制尾錄之總筆數填 000000」——
        /// <paramref name="detailRecords"/> 為空集合時仍會正確產出只有首尾錄、總筆數 000000 的檔案。
        /// </remarks>
        public static string BuildEcFile(string dataCode, DateOnly dataDate, IEnumerable<string> detailRecords)
        {
            if (string.IsNullOrEmpty(dataCode) || dataCode.Length != 4)
                throw new ArgumentException("dataCode 必須為 4 碼，例如 \"EC01\"。", nameof(dataCode));

            var details = detailRecords?.ToList() ?? new List<string>();

            var bof = "BOF" + dataCode + dataDate.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            var eof = "EOF" + dataCode + details.Count.ToString("D6", CultureInfo.InvariantCulture);

            var records = new List<string>(details.Count + 2) { bof };
            records.AddRange(details);
            records.Add(eof);

            return BuildContent(records);
        }

        /// <summary> 以 UTF-8（不含 BOM）、二進位模式寫入本地檔案（供上傳前暫存，或後台網站下載用）。 </summary>
        public static async Task WriteLocalFileAsync(string filePath, string content)
        {
            var directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                Directory.CreateDirectory(directory);

            // WriteAllBytesAsync 而非 WriteAllTextAsync(..., NoBomUtf8) ——
            // 即使傳入不含 BOM 的 UTF8Encoding，WriteAllTextAsync 仍可能受該 StreamWriter
            // 預設行為影響；明確地用 GetBytes 轉成位元組陣列直接寫入，徹底排除任何隱性 BOM 注入。
            byte[] bytes = NoBomUtf8.GetBytes(content);
            await File.WriteAllBytesAsync(filePath, bytes);
        }
    }

    /// <summary>
    /// EC 批次檔（EC01-EC21，含 CTLREC）的讀取/解析工具，與 <see cref="EcBatchFileWriter"/> 對應，
    /// 供「下載已產出的批次檔並寫回資料庫」這類匯入情境使用（例如 NIBankECheck 從 SFTP 讀回
    /// eCHECK_CommonData_UTF8.zip 內的 EC01-EC08，寫入自己的 Identity_DbContext）。
    /// </summary>
    public static class EcBatchFileReader
    {
        /// <summary>
        /// 解析一個 EC0x 檔案內容（UTF-8，控制首錄 BOF+資料代號、控制尾錄 EOF+資料代號+6位數總筆數，
        /// 明細錄以 CRLF 分隔——對應 <see cref="EcBatchFileWriter.BuildEcFile"/> 的輸出格式）。
        /// </summary>
        /// <typeparam name="T">
        /// 明細錄要解析成的型別；必須有 public 無參數建構子。可以直接傳入 DB 版本的衍生類別
        /// （例如 Ec01BankDetailDB）——該類別唯一新增的 Id 屬性沒有 [StringLength]，會被跳過，
        /// 不影響解析，解析完的物件可直接 AddRange 寫入 EF Core。
        /// </typeparam>
        /// <param name="fileBytes">檔案的原始 byte 內容（例如從 SFTP 下載／從 zip 解壓縮得到）。</param>
        /// <param name="expectedDataCode">預期的資料代號，4 碼，例如 "EC01"；用來驗證控制首/尾錄。</param>
        /// <param name="propertyOrder">
        /// 明細錄的欄位順序，必須與產檔時 Serialize 使用的順序一致（通常是對應 Ec0XDetail 基底類別
        /// 宣告順序的屬性名稱清單）。
        /// </param>
        /// <param name="options">
        /// 編碼等設定；null 時使用預設值（UTF-8 不含 BOM，與 EcBatchFileWriter 一致）。
        /// </param>
        /// <returns>
        /// Details：解析出的明細錄清單。DeclaredCount：控制尾錄宣告的總筆數（解析失敗則為 -1）。
        /// Warning：控制尾錄宣告筆數與實際明細錄筆數不一致時的警告訊息（null 表示一致，沒有警告）——
        /// 這只是檢查「檔案自身的首尾錄與明細錄數量是否吻合」，用來抓傳輸/解壓縮過程可能造成的截斷或
        /// 毀損，不代表對明細錄的「內容」做任何業務邏輯層級的驗證（例如 EC06 已知只會有 8 筆而不是
        /// 完整的交換區碼清單，這裡不會、也不應該對這類業務層級的缺口另外驗證或警告）。
        /// </returns>
        public static (List<T> Details, int DeclaredCount, string? Warning) ParseEcFile<T>(
            byte[] fileBytes,
            string expectedDataCode,
            IEnumerable<string> propertyOrder,
            FixedWidthSerializerByteAware.Options? options = null)
            where T : new()
        {
            if (fileBytes == null) throw new ArgumentNullException(nameof(fileBytes));
            if (string.IsNullOrEmpty(expectedDataCode) || expectedDataCode.Length != 4)
                throw new ArgumentException("expectedDataCode 必須為 4 碼，例如 \"EC01\"。", nameof(expectedDataCode));

            options ??= new FixedWidthSerializerByteAware.Options();

            string text = options.Encoding.GetString(fileBytes);
            // 規格要求產出端一律 CRLF，但讀取端依既有慣例容忍只有 LF 的情況（見 EcBatchFileWriter 的
            // BuildContent 說明）；統一轉成 LF 再切割，避免 CRLF/LF 混用造成明細錄多出一個空字串。
            var lines = text.Replace("\r\n", "\n").Split('\n')
                .Where(l => l.Length > 0)
                .ToList();

            if (lines.Count < 2)
                throw new InvalidOperationException($"{expectedDataCode}：檔案內容過短，缺少控制首錄/尾錄。");

            var bof = lines[0];
            var eof = lines[lines.Count - 1];
            var expectedBofPrefix = "BOF" + expectedDataCode;
            var expectedEofPrefix = "EOF" + expectedDataCode;

            if (!bof.StartsWith(expectedBofPrefix, StringComparison.Ordinal))
                throw new InvalidOperationException($"{expectedDataCode}：控制首錄不符，預期開頭「{expectedBofPrefix}」，實際「{bof}」。");
            if (!eof.StartsWith(expectedEofPrefix, StringComparison.Ordinal))
                throw new InvalidOperationException($"{expectedDataCode}：控制尾錄不符，預期開頭「{expectedEofPrefix}」，實際「{eof}」。");

            var countText = eof.Substring(expectedEofPrefix.Length).Trim();
            int declaredCount = int.TryParse(countText, NumberStyles.Integer, options.Culture, out var parsedCount) ? parsedCount : -1;

            var detailLines = lines.Skip(1).Take(lines.Count - 2).ToList();

            string? warning = null;
            if (declaredCount >= 0 && declaredCount != detailLines.Count)
            {
                warning = $"{expectedDataCode}：控制尾錄宣告筆數 {declaredCount} 與實際明細錄 {detailLines.Count} 筆不一致（可能是傳輸或解壓縮過程造成的截斷）。";
            }

            var orderList = propertyOrder.ToList();
            var details = new List<T>(detailLines.Count);
            foreach (var line in detailLines)
            {
                details.Add(FixedWidthSerializerByteAware.Deserialize<T>(line, options, orderList));
            }

            return (details, declaredCount, warning);
        }
    }

    /// <summary>
    /// CNS11643（中文標準交換碼）轉 Base64 編碼——V4 規格要求「戶名」欄位使用此編碼方式
    /// （共通規範：「戶名欄位以 CNS11643 編碼後 Base64」）。
    /// </summary>
    /// <remarks>
    /// <para><strong>本次刻意不實作，原因：</strong></para>
    /// <list type="bullet">
    ///   <item><description>
    ///   CNS11643 是台灣的國家標準中文交換碼，涵蓋範圍比 Big5（.NET 可透過
    ///   <c>CodePagesEncodingProvider</c> 以 code page 950 支援）更廣（特別是罕用姓氏/異體字），
    ///   但 .NET 並未內建 CNS11643 的 Encoding／code page 支援，需要完整的 CNS11643 ↔ Unicode
    ///   對照表（通常來自中華民國「全字庫」官方碼表）才能正確轉換。
    ///   </description></item>
    ///   <item><description>
    ///   這份對照表資料量大且我手上沒有可驗證其正確性的來源；若憑印象/推測硬寫一份對照表，
    ///   錯誤會直接反映在真實客戶戶名這類金融交換資料上，且很可能是「看起來能跑但編碼錯誤」
    ///   這種不會在編譯或一般測試中發現的問題——這類風險不應該用猜測解決。
    ///   </description></item>
    /// </list>
    /// <para><strong>需要使用者決定的替代方案（擇一）：</strong></para>
    /// <list type="number">
    ///   <item><description>提供官方 CNS11643 對照表檔案（全字庫可下載），由此實作真正的轉碼。</description></item>
    ///   <item><description>若貴行/票交所介接經驗中，常用字範圍以 Big5（code page 950）即可滿足，
    ///   僅極少數罕用姓氏字元才需要完整 CNS11643 —— 可先以 Big5 近似實作，但需要票交所或既有
    ///   介接文件明確認可這個簡化方案。</description></item>
    ///   <item><description>若專案另有 NuGet 套件或既有 C# CNS11643 實作（例如其他票交所相關專案常見的
    ///   共用元件），提供該套件/程式碼來源，直接整合。</description></item>
    /// </list>
    /// </remarks>
    public static class Cns11643NotImplemented
    {
        public static string EncodeNameBase64(string name)
        {
            throw new NotImplementedException(
                "CNS11643 編碼尚未實作 — 需要官方對照表或確認 Big5 近似方案是否可接受，詳見本類別的 XML 文件註解。");
        }
    }
}
