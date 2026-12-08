using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;

namespace NIECheckCommon.Common
{
    /// <summary>
    /// 銀行代碼轉換工具類別
    /// 提供台灣地區 5 碼縣市代碼與 2 碼交換區代碼之間的轉換功能，
    /// 以及銀行代碼 7 碼、8 碼、9 碼之間的雙向轉換。
    /// </summary>
    /// <remarks>
    /// <para><strong>代碼格式說明：</strong></para>
    /// <list type="bullet">
    ///   <item><term>5 碼地區代碼</term><description>縣市代碼，例如：63000 (台北市), 65000 (新北市)</description></item>
    ///   <item><term>2 碼交換區代碼</term><description>電信交換區代碼，例如：01, 03, 04</description></item>
    ///   <item><term>7 碼銀行代碼</term><description>格式：3 碼銀行 + 4 碼分行，用於收款銀行 (Payee)</description></item>
    ///   <item><term>8 碁銀行代碼</term><description>格式：2 碼交換區 + 3 碼銀行 + 3 碼分行</description></item>
    ///   <item><term>9 碁銀行代碼</term><description>格式：2 碁交換區 + 3 碁銀行 + 4 碁分行，用於付款銀行 (Paying)</description></item>
    /// </list>
    /// </remarks>
    public static class BankCodeConverter
    {
        /// <summary>
        /// 5 碼縣市代碼到 2 碼交換區代碼的映射表
        /// </summary>
        /// <remarks>
        /// 映射規則：
        /// <list type="table">
        ///   <listheader>
        ///     <term>交換區</term>
        ///     <description>涵蓋縣市</description>
        ///   </listheader>
        ///   <item><term>01</term><description>台北市、新北市、基隆市、宜蘭縣</description></item>
        ///   <item><term>03</term><description>台中市、彰化縣、南投縣、苗栗縣、雲林縣</description></item>
        ///   <item><term>04</term><description>台南市</description></item>
        ///   <item><term>05</term><description>高雄市、屏東縣</description></item>
        ///   <item><term>07</term><description>桃園市</description></item>
        ///   <item><term>08</term><description>新竹縣市</description></item>
        ///   <item><term>14</term><description>嘉義縣市</description></item>
        ///   <item><term>19</term><description>花蓮縣</description></item>
        ///   <item><term>20</term><description>台東縣</description></item>
        ///   <item><term>21</term><description>澎湖縣</description></item>
        /// </list>
        /// <para>金門縣 (09020) 和連江縣 (09007) 映射為 null（未定義交換區）</para>
        /// </remarks>
        private static readonly IReadOnlyDictionary<string, string?> Map5To2 = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            // 01: 台北市、新北市、基隆市、宜蘭縣
            ["63000"] = "01", // 臺北市
            ["65000"] = "01", // 新北市
            ["10017"] = "01", // 基隆市
            ["10002"] = "01", // 宜蘭縣

            // 07: 桃園市
            ["68000"] = "07", // 桃園市

            // 08: 新竹縣市
            ["10018"] = "08", // 新竹市
            ["10004"] = "08", // 新竹縣

            // 03: 台中市、彰化縣、南投縣、苗栗縣、雲林縣
            ["66000"] = "03", // 臺中市
            ["10007"] = "03", // 彰化縣
            ["10008"] = "03", // 南投縣
            ["10005"] = "03", // 苗栗縣
            ["10009"] = "03", // 雲林縣

            // 14: 嘉義縣市
            ["10010"] = "14", // 嘉義縣
            ["10020"] = "14", // 嘉義市

            // 04: 台南市
            ["67000"] = "04", // 臺南市

            // 05: 高雄市、屏東縣
            ["64000"] = "05", // 高雄市
            ["10013"] = "05", // 屏東縣

            // 19: 花蓮縣
            ["10015"] = "19", // 花蓮縣

            // 20: 台東縣
            ["10014"] = "20", // 臺東縣

            // 21: 澎湖縣
            ["10016"] = "21", // 澎湖縣

            // 金門 / 連江 (未在原 2-digit 列表) - 不指定，保留供查詢
            ["09020"] = null, // 金門縣
            ["09007"] = null  // 連江縣
        };

        /// <summary>
        /// 5 碼付款地代碼對應縣市名稱。
        /// </summary>
        private static readonly IReadOnlyDictionary<string, string> Map5ToPlaceName =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["10002"] = "宜蘭縣",
                ["10004"] = "新竹縣",
                ["10005"] = "苗栗縣",
                ["10007"] = "彰化縣",
                ["10008"] = "南投縣",
                ["10009"] = "雲林縣",
                ["10010"] = "嘉義縣",
                ["10013"] = "屏東縣",
                ["10014"] = "臺東縣",
                ["10015"] = "花蓮縣",
                ["10016"] = "澎湖縣",
                ["10017"] = "基隆市",
                ["10018"] = "新竹市",
                ["10020"] = "嘉義市",
                ["09007"] = "連江縣",
                ["09020"] = "金門縣",
                ["63000"] = "臺北市",
                ["64000"] = "高雄市",
                ["65000"] = "新北市",
                ["66000"] = "臺中市",
                ["67000"] = "臺南市",
                ["68000"] = "桃園市"
            };

        /// <summary>
        /// 縣市名稱對應 5 碼付款地代碼（含台/臺同義字）。
        /// </summary>
        private static readonly IReadOnlyDictionary<string, string> MapPlaceNameTo5 =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["宜蘭縣"] = "10002",
                ["新竹縣"] = "10004",
                ["苗栗縣"] = "10005",
                ["彰化縣"] = "10007",
                ["南投縣"] = "10008",
                ["雲林縣"] = "10009",
                ["嘉義縣"] = "10010",
                ["屏東縣"] = "10013",
                ["臺東縣"] = "10014",
                ["台東縣"] = "10014",
                ["花蓮縣"] = "10015",
                ["澎湖縣"] = "10016",
                ["基隆市"] = "10017",
                ["新竹市"] = "10018",
                ["嘉義市"] = "10020",
                ["連江縣"] = "09007",
                ["金門縣"] = "09020",
                ["臺北市"] = "63000",
                ["台北市"] = "63000",
                ["高雄市"] = "64000",
                ["新北市"] = "65000",
                ["臺中市"] = "66000",
                ["台中市"] = "66000",
                ["臺南市"] = "67000",
                ["台南市"] = "67000",
                ["桃園市"] = "68000"
            };

        /// <summary>
        /// AutoMapper 專用包裝方法：將 9 碼付款銀行代碼轉為 8 碼
        /// </summary>
        /// <param name="payingBKCod9">9 碼付款銀行代碼</param>
        /// <returns>8 碈銀行代碼</returns>
        /// <seealso cref="ConvertPayingBKCod9To8"/>
        public static string ConvertPayingBKCod9To8_ForMap(string payingBKCod9)
        {
            return ConvertPayingBKCod9To8(payingBKCod9, null);
        }

        /// <summary>
        /// AutoMapper 專用包裝方法：將 7 碼收款銀行代碼轉為 8 碇
        /// </summary>
        /// <param name="fiveDigitCode">5 碼地區代碼</param>
        /// <param name="payeeBKCod7">7 碼收款銀行代碼</param>
        /// <returns>8 碈銀行代碼</returns>
        /// <seealso cref="ConvertPayeeBKCod7To8"/>
        public static string ConvertPayeeBKCod7To8_ForMap(string fiveDigitCode, string payeeBKCod7)
        {
            return ConvertPayeeBKCod7To8(fiveDigitCode, payeeBKCod7, null);
        }

        /// <summary>
        /// AutoMapper 專用包裝方法：將 8 碁銀行代碼反向轉為 9 碁
        /// </summary>
        /// <param name="payingBKCod8">8 碁銀行代碼</param>
        /// <returns>9 碁付款銀行代碼</returns>
        /// <seealso cref="ConvertPayingBKCod8To9"/>
        public static string ConvertPayingBKCod8To9_ForMap(string payingBKCod8)
        {
            return ConvertPayingBKCod8To9(payingBKCod8, null);
        }

        /// <summary>
        /// AutoMapper 專用包裝方法：將 8 碁銀行代碼反向轉為 7 碁
        /// </summary>
        /// <param name="payeeBKCod8">8 碁銀行代碼</param>
        /// <returns>7 碁收款銀行代碼</returns>
        /// <seealso cref="ConvertPayeeBKCod8To7"/>
        public static string ConvertPayeeBKCod8To7_ForMap(string payeeBKCod8)
        {
            return ConvertPayeeBKCod8To7(payeeBKCod8, null);
        }

        /// <summary>
        /// AutoMapper 專用包裝方法：將 9 碼支票號碼（格式 [A-Z]{2}+7 碼數字）轉為 FTP 檔案格式
        /// 使用的 7 碼純數字支票號碼
        /// </summary>
        /// <param name="checkNo9">9 碼支票號碼</param>
        /// <returns>7 碁純數字支票號碼</returns>
        /// <seealso cref="ConvertCheckNo9To7"/>
        public static string ConvertCheckNo9To7_ForMap(string checkNo9)
        {
            return ConvertCheckNo9To7(checkNo9, null);
        }

        /// <summary>
        /// 嘗試將 5 碼地區代碼轉換為 2 碇交換區代碼
        /// </summary>
        /// <param name="fiveDigitCode">5 碼地區代碼（例如：63000, 65000）</param>
        /// <param name="twoDigit">輸出參數：轉換成功時為 2 碁交換區代碼，否則為 null</param>
        /// <returns>轉換成功回傳 true，失敗回傳 false</returns>
        /// <remarks>
        /// <para><strong>輸入處理：</strong></para>
        /// <list type="bullet">
        ///   <item>自動去除前後空白</item>
        ///   <item>如果長度超過 5 碗，取最後 5 碗</item>
        ///   <item>如果長度不足 5 碗，回傳 false</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// if (BankCodeConverter.TryConvert5To2("63000", out var exchange))
        /// {
        ///     Console.WriteLine($"交換區代碼: {exchange}"); // 輸出: 01
        /// }
        /// </code>
        /// </example>
        public static bool TryConvert5To2(string? fiveDigitCode, out string? twoDigit)
        {
            twoDigit = null;
            if (string.IsNullOrWhiteSpace(fiveDigitCode)) return false;

            var key = fiveDigitCode.Trim();
            if (key.Length != 5)
            {
                if (key.Length > 5) key = key.Substring(key.Length - 5);
                else return false;
            }

            if (Map5To2.TryGetValue(key, out var mapped))
            {
                if (string.IsNullOrEmpty(mapped))
                {
                    return false;
                }

                twoDigit = mapped;
                return true;
            }

            return false;
        }

        /// <summary>
        /// 將 5 碼地區代碼直接轉換為 2 碁交換區代碼
        /// </summary>
        /// <param name="fiveDigitCode">5 碼地區代碼</param>
        /// <param name="fallback">找不到映射時的回傳值（預設為 null，拋出例外）</param>
        /// <returns>2 碁交換區代碼</returns>
        /// <exception cref="ArgumentException">當找不到映射且未提供 fallback 時拋出</exception>
        /// <example>
        /// <code>
        /// // 正常轉換
        /// string exchange = BankCodeConverter.Convert5To2("65000");
        /// // exchange = "01"
        /// 
        /// // 使用 fallback
        /// string exchange2 = BankCodeConverter.Convert5To2("99999", "00");
        /// // exchange2 = "00" (fallback 值)
        /// </code>
        /// </example>
        public static string Convert5To2(string fiveDigitCode, string? fallback = null)
        {
            if (TryConvert5To2(fiveDigitCode, out var two))
                return two!;

            if (fallback != null) return fallback;

            throw new ArgumentException($"無法將 5 碗代碼 '{fiveDigitCode}' 轉為 2 碗代碼。", nameof(fiveDigitCode));
        }

        /// <summary>
        /// 將 7 碻的收款銀行代碼 (Payee Bank Code) 轉換為 8 碁格式
        /// </summary>
        /// <param name="fiveDigitCode">5 碼地區代碼，用於查詢 2 碁交換區</param>
        /// <param name="payeeBKCod7">7 碻收款銀行代碼（格式：3 碻銀行 + 4 碻分行）</param>
        /// <param name="fallback">轉換失敗時的回傳值（預設為 null，拋出例外）</param>
        /// <returns>8 碈銀行代碼（格式：2 碁交換區 + 3 碁銀行 + 3 碁分行）</returns>
        /// <exception cref="ArgumentException">當輸入格式錯誤且未提供 fallback 時拋出</exception>
        /// <remarks>
        /// <para><strong>轉換邏輯：</strong></para>
        /// <list type="number">
        ///   <item>如果輸入已經是 8 碁，直接回傳</item>
        ///   <item>驗證輸入必須是 7 碁</item>
        ///   <item>從 fiveDigitCode 查詢 2 碁交換區代碼</item>
        ///   <item>提取 3 碁銀行代碼</item>
        ///   <item>將 4 碁分行代碼轉為 3 碁（取最後 3 碁，不足補 0）</item>
        ///   <item>組合為：2 碁交換區 + 3 碁銀行 + 3 碁分行</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// // 輸入：地區代碼 "63000" (台北市)，銀行代碼 "0120001"
        /// string result = BankCodeConverter.ConvertPayeeBKCod7To8("63000", "0120001");
        /// // result = "01012001" (01=台北交換區, 012=銀行, 001=分行)
        /// </code>
        /// </example>
        public static string ConvertPayeeBKCod7To8(string fiveDigitCode, string payeeBKCod7, string? fallback = null)
        {
            if (string.IsNullOrWhiteSpace(payeeBKCod7))
                throw new ArgumentException("payeeBKCod7 is null or empty.", nameof(payeeBKCod7));

            var s = payeeBKCod7.Trim();
            if (s.Length == 8) return s; // already 8 碁，直接回傳

            if (s.Length != 7)
            {
                if (fallback != null) return fallback;
                throw new ArgumentException($"Unexpected length for payeeBKCod7: {s.Length}. Expected 7 or 8.", nameof(payeeBKCod7));
            }

            string twoDigit;
            try
            {
                twoDigit = Convert5To2(fiveDigitCode, fallback);
            }
            catch
            {
                if (fallback != null) twoDigit = fallback;
                else throw;
            }

            var bank3 = s.Substring(0, 3);
            var branch4 = s.Substring(3, 4);
            var branch3 = branch4.Length >= 3 ? branch4.Substring(branch4.Length - 3) : branch4.PadLeft(3, '0');

            return $"{twoDigit}{bank3}{branch3}";
        }


        /// <summary>
        /// 將 7 碼的收款銀行代碼轉換為 6 碇格式
        /// </summary>
        /// <param name="payeeBKCod7">7 碻收款銀行代碼。此參數不可為 null、空白或僅包含空白字元。
        /// 如果值已經是 6 碻，將原樣回傳。</param>
        /// <param name="fallback">可選的回傳值，當輸入長度不是 6 或 7 碻時使用。如果提供此值且輸入長度無效，
        /// 方法會回傳此值而不是拋出例外。</param>
        /// <returns>代表轉換後的 6 碻收款銀行代碼。如果輸入已經是 6 碻，回傳原始值。
        /// 如果輸入長度無效且提供了 fallback 值，則回傳 fallback 值。</returns>
        /// <exception cref="ArgumentException">當 <paramref name="payeeBKCod7"/> 為 null、空白或僅包含空白字元時拋出，
        /// 或當長度不是 6 或 7 且未提供 fallback 值時拋出。</exception>
        /// <remarks>
        /// <para><strong>轉換邏輯：</strong></para>
        /// <list type="number">
        ///   <item>如果輸入已經是 6 碻，直接回傳</item>
        ///   <item>驗證輸入必須是 7 碻</item>
        ///   <item>提取前 3 碁銀行代碼</item>
        ///   <item>將 4 碁分行代碼轉為 3 碁（取最後 3 碁，不足補 0）</item>
        ///   <item>組合為：3 碁銀行 + 3 碁分行</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// string code7 = "0120001";
        /// string code6 = BankCodeConverter.ConvertPayeeBKCod7To6(code7);
        /// // code6 = "012001" (012=銀行, 001=分行)
        /// </code>
        /// </example>
        public static string ConvertPayeeBKCod7To6(string payeeBKCod7, string? fallback = null)
        {
            if (string.IsNullOrWhiteSpace(payeeBKCod7))
                throw new ArgumentException("payeeBKCod7 不可為 null 或空白。", nameof(payeeBKCod7));

            var s = payeeBKCod7.Trim();
            if (s.Length == 6) return s; // 已經是 6 碼，直接回傳

            if (s.Length != 7)
            {
                if (fallback != null) return fallback;
                throw new ArgumentException($"payeeBKCod7 的長度錯誤: {s.Length}。預期為 6 或 7 碻。", nameof(payeeBKCod7));
            }
            
            var bank3 = s.Substring(0, 3);
            var branch4 = s.Substring(3, 4);
            var branch3 = branch4.Length >= 3 ? branch4.Substring(branch4.Length - 3) : branch4.PadLeft(3, '0');
            
            return $"{bank3}{branch3}";
        }


        /// <summary>
        /// 將 6 碻的收款銀行代碼轉換為 7 碁格式
        /// </summary>
        /// <param name="payeeBKCod6">6 碻收款銀行代碼。不可為 null、空白或僅包含空白字元。</param>
        /// <param name="fallback">可選的回傳值，當輸入長度不是 6 或 7 碻時使用。如果未提供且輸入長度無效，
        /// 將拋出例外。</param>
        /// <returns>代表 7 碻收款銀行代碼格式的字串。如果輸入已經是 7 碻，將原樣回傳。
        /// 如果輸入不是 6 或 7 碻且提供了 fallback，則回傳 fallback 值。</returns>
        /// <exception cref="ArgumentException">當 payeeBKCod6 為 null、空白或僅包含空白字元時拋出，
        /// 或當長度不是 6 或 7 且未提供 fallback 值時拋出。</exception>
        /// <remarks>
        /// <para><strong>轉換邏輯：</strong></para>
        /// <list type="number">
        ///   <item>如果輸入已經是 7 碻，直接回傳</item>
        ///   <item>驗證輸入必須是 6 碻</item>
        ///   <item>提取前 3 碁銀行代碼</item>
        ///   <item>將 3 碁分行代碼補成 4 碻（左側補 0）</item>
        ///   <item>組合為：3 碁銀行 + 4 碁分行</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// string code6 = "012001";
        /// string code7 = BankCodeConverter.ConvertPayeeBKCod6To7(code6);
        /// // code7 = "0120001" (012=銀行, 0001=分行)
        /// </code>
        /// </example>
        public static string ConvertPayeeBKCod6To7(string payeeBKCod6, string? fallback = null)
        {
            if (string.IsNullOrWhiteSpace(payeeBKCod6))
                throw new ArgumentException("payeeBKCod6 不可為 null 或空白。", nameof(payeeBKCod6));

            var s = payeeBKCod6.Trim();
            if (s.Length == 7) return s; // 已經是 7 碼，直接回傳

            if (s.Length != 6)
            {
                if (fallback != null) return fallback;
                throw new ArgumentException($"payeeBKCod6 的長度錯誤: {s.Length}。預期為 6 或 7 碻。", nameof(payeeBKCod6));
            }
            
            var bank3 = s.Substring(0, 3);
            var branch3 = s.Substring(3, 3);
            var branch4 = branch3.PadLeft(4, '0');
            
            return $"{bank3}{branch4}";
        }
        /// <summary>
        /// 將 9 碻的付款銀行代碼 (Paying Bank Code) 轉換為 8 碁格式
        /// </summary>
        /// <param name="payingBKCod9">9 碻付款銀行代碼（格式：2 碁交換區 + 3 碁銀行 + 4 碁分行）</param>
        /// <param name="fallback">轉換失敗時的回傳值（預設為 null，拋出例外）</param>
        /// <returns>8 碈銀行代碼（格式：2 碁交換區 + 3 碁銀行 + 3 碁分行）</returns>
        /// <exception cref="ArgumentException">當輸入格式錯誤且未提供 fallback 時拋出</exception>
        /// <remarks>
        /// <para><strong>轉換邏輯：</strong></para>
        /// <list type="number">
        ///   <item>如果輸入已經是 8 碁，直接回傳</item>
        ///   <item>驗證輸入必須是 9 碻</item>
        ///   <item>提取前 2 碁交換區代碼</item>
        ///   <item>提取 3 碁銀行代碼</item>
        ///   <item>將 4 碁分行代碼轉為 3 碁（取最後 3 碁，不足補 0）</item>
        ///   <item>組合為：2 碁交換區 + 3 碁銀行 + 3 碁分行</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// // 輸入：9 碁代碼 "010120001"
        /// string result = BankCodeConverter.ConvertPayingBKCod9To8("010120001");
        /// // result = "01012001" (01=交換區, 012=銀行, 001=分行)
        /// </code>
        /// </example>
        public static string ConvertPayingBKCod9To8(string payingBKCod9, string? fallback = null)
        {
            if (string.IsNullOrWhiteSpace(payingBKCod9))
                throw new ArgumentException("payingBKCod9 is null or empty.", nameof(payingBKCod9));

            var s = payingBKCod9.Trim();
            if (s.Length == 8) return s; // already 8 碁

            if (s.Length != 9)
            {
                if (fallback != null) return fallback;
                throw new ArgumentException($"Unexpected length for payingBKCod9: {s.Length}. Expected 9 or 8.", nameof(payingBKCod9));
            }

            var exchange2 = s.Substring(0, 2);
            var bank3 = s.Substring(2, 3);
            var branch4 = s.Substring(5, 4);
            var branch3 = branch4.Length >= 3 ? branch4.Substring(branch4.Length - 3) : branch4.PadLeft(3, '0');

            return $"{exchange2}{bank3}{branch3}";
        }

        /// <summary>
        /// 將 8 碁銀行代碼反向轉換為 9 碁付款銀行代碼
        /// </summary>
        /// <param name="payingBKCod8">8 碁銀行代碼（格式：2 碁交換區 + 3 碁銀行 + 3 碁分行）</param>
        /// <param name="fallback">轉換失敗時的回傳值（預設為 null，拋出例外）</param>
        /// <returns>9 碁付款銀行代碼（格式：2 碁交換區 + 3 碁銀行 + 4 碁分行）</returns>
        /// <exception cref="ArgumentException">當輸入格式錯誤且未提供 fallback 時拋出</exception>
        /// <remarks>
        /// <para><strong>⚠️ 資訊損失警告：</strong></para>
        /// <para>8 碁轉 9 碁時，原始 9 碁中丟失的 1 位分行代碼<strong>無法還原</strong>。</para>
        /// <para>此方法使用保守策略，在 3 碁分行代碼前補 '0' 成為 4 碁。</para>
        /// <para><strong>範例：</strong></para>
        /// <list type="bullet">
        ///   <item>原始 9 碁: "010121234"</item>
        ///   <item>轉為 8 碁: "01012234"</item>
        ///   <item>反向轉回: "010120234" (補 0)</item>
        ///   <item>⚠️ 與原始不同！</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// string code8 = "01012001";
        /// string code9 = BankCodeConverter.ConvertPayingBKCod8To9(code8);
        /// // code9 = "010120001" (01=交換區, 012=銀行, 0001=分行)
        /// </code>
        /// </example>
        public static string ConvertPayingBKCod8To9(string payingBKCod8, string? fallback = null)
        {
            if (string.IsNullOrWhiteSpace(payingBKCod8))
                throw new ArgumentException("payingBKCod8 is null or empty.", nameof(payingBKCod8));

            var s = payingBKCod8.Trim();
            if (s.Length == 9) return s; // already 9 碁

            if (s.Length != 8)
            {
                if (fallback != null) return fallback;
                throw new ArgumentException($"Unexpected length for payingBKCod8: {s.Length}. Expected 8.", nameof(payingBKCod8));
            }

            var exchange2 = s.Substring(0, 2);
            var bank3 = s.Substring(2, 3);
            var branch3 = s.Substring(5, 3);
            var branch4 = "0" + branch3; // 補回一位，保守策略為前置 '0'

            return $"{exchange2}{bank3}{branch4}";
        }

        /// <summary>
        /// 將 8 碁銀行代碼反向轉換為 7 碁收款銀行代碼
        /// </summary>
        /// <param name="payeeBKCod8">8 碁銀行代碼（格式：2 碁交換區 + 3 碁銀行 + 3 碁分行）</param>
        /// <param name="fallback">轉換失敗時的回傳值（預設為 null，拋出例外）</param>
        /// <returns>7 碁收款銀行代碼（格式：3 碁銀行 + 4 碁分行）</returns>
        /// <exception cref="ArgumentException">當輸入格式錯誤且未提供 fallback 時拋出</exception>
        /// <remarks>
        /// <para><strong>轉換邏輯：</strong></para>
        /// <list type="number">
        ///   <item>如果輸入已經是 7 碁，直接回傳</item>
        ///   <item>驗證輸入必須是 8 碁</item>
        ///   <item>移除前 2 碁交換區代碼</item>
        ///   <item>提取 3 碁銀行代碼</item>
        ///   <item>將 3 碁分行代碼補成 4 碻（前置 '0'）</item>
        ///   <item>組合為：3 碁銀行 + 4 碁分行</item>
        /// </list>
        /// <para><strong>⚠️ 資訊損失警告：</strong></para>
        /// <para>8 碁轉 7 碁時會丟失交換區資訊，且分行代碼以 '0' 補足。</para>
        /// </remarks>
        /// <example>
        /// <code>
        /// string code8 = "01012001";
        /// string code7 = BankCodeConverter.ConvertPayeeBKCod8To7(code8);
        /// // code7 = "0120001" (012=銀行, 0001=分行)
        /// </code>
        /// </example>
        public static string ConvertPayeeBKCod8To7(string payeeBKCod8, string? fallback = null)
        {
            if (string.IsNullOrWhiteSpace(payeeBKCod8))
                throw new ArgumentException("payeeBKCod8 is null or empty.", nameof(payeeBKCod8));

            var s = payeeBKCod8.Trim();
            if (s.Length == 7) return s; // already 7 碁

            if (s.Length != 8)
            {
                if (fallback != null) return fallback;
                throw new ArgumentException($"Unexpected length for payeeBKCod8: {s.Length}. Expected 8.", nameof(payeeBKCod8));
            }

            var bank3 = s.Substring(2, 3);   // 8 碁格式： [0..1]=exchange, [2..4]=bank3, [5..7]=branch3
            var branch3 = s.Substring(5, 3);
            var branch4 = "0" + branch3;     // 補回一位

            return $"{bank3}{branch4}";
        }
        public static string ConvertBKCod8To7(string BKCod8, string? fallback = null)
        {
            if (string.IsNullOrWhiteSpace(BKCod8))
                throw new ArgumentException("BKCod8 is null or empty.", nameof(BKCod8));

            var s = BKCod8.Trim();
            if (s.Length == 7) return s; // already 7 碁

            if (s.Length != 8)
            {
                if (fallback != null) return fallback;
                throw new ArgumentException($"Unexpected length for BKCod8: {s.Length}. Expected 8.", nameof(BKCod8 ));
            }

            var bank3 = s.Substring(2, 3);   // 8 碁格式： [0..1]=exchange, [2..4]=bank3, [5..7]=branch3
            var branch3 = s.Substring(5, 3);
            var branch4 = "0" + branch3;     // 補回一位

            return $"{bank3}{branch4}";
        }
        /// <summary>
        /// 將 9 碼支票號碼（前 2 碼英文字軌＋後 7 碼數字，例如 "AB0000301"，格式驗證見
        /// CheckDBEx.checkNo 自己的 [RegularExpression(@"^[A-Z]{2}\d{7}$")]）轉為 FTP 檔案格式
        /// 使用的 7 碼純數字支票號碼（例如 "0000301"）- V4 規格書（如 P.204）的 checkNo 欄位表
        /// 定義的寬度。
        /// </summary>
        /// <param name="checkNo9">9 碼支票號碼</param>
        /// <param name="fallback">轉換失敗時的回傳值（預設為 null，拋出例外）</param>
        /// <returns>7 碁純數字支票號碼</returns>
        /// <exception cref="ArgumentException">當輸入格式錯誤且未提供 fallback 時拋出</exception>
        /// <remarks>
        /// <para><strong>⚠️ 不是單純的 Substring(0, 7) 截斷：</strong></para>
        /// <para>在這個轉換方法存在之前，CreateMap&lt;CheckInfoDB, PresentFTPRecord&gt;() 等幾個
        /// AutoMapper 設定對 checkNo 完全沒有 ForMember，只是把 9 碼字串原封不動複製進宣告為 7 碁的
        /// PresentFTPRecord.checkNo／PaidFTPRecord.checkNo，序列化時 FixedWidthSerializerLeftPad.
        /// Serialize 的預設行為是從左邊保留前 7 個字元 - 也就是保留 2 碁英文字軌＋前 5 碁數字
        /// （"AB0000301" 被裁成 "AB00003"），這樣會丟掉後面 2 碁真正有意義的數字，而不是去掉
        /// 不需要的英文字軌。2026-10-22 從真實下載資料逐欄位解碼（checkType/checkD 解出來的值）才
        /// 發現這個問題：用「保留前 7 碁」解出來的 checkType/checkD 整個錯位變成亂碼，用「保留後 7
        /// 碁（數字部分）」才能讓同一批資料的其他欄位正確解碼。這個方法明確取「後 7 碁」，不是
        /// 「前 7 碁」。</para>
        /// </remarks>
        /// <example>
        /// <code>
        /// string checkNo7 = BankCodeConverter.ConvertCheckNo9To7("AB0000301");
        /// // checkNo7 = "0000301"
        /// </code>
        /// </example>
        public static string ConvertCheckNo9To7(string checkNo9, string? fallback = null)
        {
            if (string.IsNullOrWhiteSpace(checkNo9))
                throw new ArgumentException("checkNo9 is null or empty.", nameof(checkNo9));

            var s = checkNo9.Trim();
            if (s.Length == 7) return s; // already 7 碁

            if (s.Length != 9)
            {
                if (fallback != null) return fallback;
                throw new ArgumentException($"Unexpected length for checkNo9: {s.Length}. Expected 9 or 7.", nameof(checkNo9));
            }

            // 取後 7 碁（數字部分），不是前 7 碁 - 見上方 remarks 的真實資料解碼佐證
            return s.Substring(s.Length - 7);
        }

        /// <summary>
        /// 由 5 碼付款地代碼取得縣市名稱。
        /// </summary>
        public static bool TryMap5ToPlaceName(string? fiveDigitCode, out string? placeName)
        {
            placeName = null;
            if (string.IsNullOrWhiteSpace(fiveDigitCode)) return false;

            var key = fiveDigitCode.Trim();
            if (key.Length != 5) return false;

            return Map5ToPlaceName.TryGetValue(key, out placeName);
        }

        /// <summary>
        /// 由縣市名稱取得 5 碗付款地代碼。
        /// </summary>
        public static bool TryMapPlaceNameTo5(string? placeName, out string? fiveDigitCode)
        {
            fiveDigitCode = null;
            if (string.IsNullOrWhiteSpace(placeName)) return false;

            var key = placeName.Trim();
            return MapPlaceNameTo5.TryGetValue(key, out fiveDigitCode);
        }
    }
}