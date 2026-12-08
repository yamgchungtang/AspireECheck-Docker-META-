using System;
using System.Globalization;

namespace NIECheckCommon.Common
{
    /// <summary>
    /// DateTimeOffset 日期時間處理工具類別
    /// 提供 ISO 格式解析、yyyyMMdd 格式轉換、時區偏移處理和隔天判斷功能
    /// </summary>
    /// <remarks>
    /// <para><strong>主要功能：</strong></para>
    /// <list type="bullet">
    ///   <item><description>解析多種 ISO 日期時間格式（含時區偏移）</description></item>
    ///   <item><description>將 yyyyMMdd 字串轉換為指定時區的 DateTimeOffset</description></item>
    ///   <item><description>判斷日期是否為隔天</description></item>
    ///   <item><description>支援 Try 模式，避免拋出例外</description></item>
    /// </list>
    /// </remarks>
    public static class DateTimeOffsetHelpers
    {
        /// <summary>
        /// 嘗試解析 ISO 格式的日期時間字串（支援多種格式，包含時區偏移）
        /// </summary>
        /// <param name="input">要解析的日期時間字串</param>
        /// <param name="result">輸出參數：解析成功時為 DateTimeOffset 結果，失敗時為 default</param>
        /// <returns>解析成功回傳 true，失敗回傳 false</returns>
        /// <remarks>
        /// <para><strong>支援的格式：</strong></para>
        /// <list type="bullet">
        ///   <item><description>"yyyy-MM-ddTHH:mm:sszzz" - 例如：2024-07-02T10:20:30+08:00</description></item>
        ///   <item><description>"yyyy-MM-ddTHH:mm:ssZ" - 例如：2024-07-02T10:20:30Z（UTC）</description></item>
        ///   <item><description>"yyyyMMdd" - 例如：20240702</description></item>
        ///   <item><description>"o" - 往返格式（Round-trip）</description></item>
        /// </list>
        /// <para><strong>解析策略：</strong></para>
        /// <list type="number">
        ///   <item>先嘗試嚴格格式解析（TryParseExact）</item>
        ///   <item>若失敗，使用寬鬆解析（TryParse，假設為 UTC）</item>
        ///   <item>所有解析使用 InvariantCulture</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// // 範例 1: ISO 8601 格式含時區
        /// if (DateTimeOffsetHelpers.TryParseIsoWithOffset("2024-07-02T10:20:30+08:00", out var dto1))
        /// {
        ///     Console.WriteLine(dto1); // 7/2/2024 10:20:30 AM +08:00
        /// }
        /// 
        /// // 範例 2: UTC 格式
        /// if (DateTimeOffsetHelpers.TryParseIsoWithOffset("2024-07-02T10:20:30Z", out var dto2))
        /// {
        ///     Console.WriteLine(dto2); // UTC 時間
        /// }
        /// 
        /// // 範例 3: yyyyMMdd 格式
        /// if (DateTimeOffsetHelpers.TryParseIsoWithOffset("20240702", out var dto3))
        /// {
        ///     Console.WriteLine(dto3); // 7/2/2024 12:00:00 AM
        /// }
        /// 
        /// // 範例 4: 失敗處理
        /// if (!DateTimeOffsetHelpers.TryParseIsoWithOffset("invalid", out var dto4))
        /// {
        ///     Console.WriteLine("解析失敗");
        /// }
        /// </code>
        /// </example>
        public static bool TryParseIsoWithOffset(string input, out DateTimeOffset result)
        {
            result = default;
            if (string.IsNullOrWhiteSpace(input)) return false;

            var formats = new[] {
                "yyyy-MM-ddTHH:mm:sszzz",
                "yyyy-MM-ddTHH:mm:ssZ",
                "yyyyMMdd",
                "o"
            };

            if (DateTimeOffset.TryParseExact(input.Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out result))
                return true;

            if (DateTimeOffset.TryParse(input.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out result))
                return true;

            return false;
        }

        /// <summary>
        /// 將 yyyyMMdd 格式的日期字串轉換為指定時區的 DateTimeOffset（時間為 00:00:00）
        /// </summary>
        /// <param name="yyyyMMdd">8 位數字日期字串（格式：yyyyMMdd）</param>
        /// <param name="referenceOffset">參考的 DateTimeOffset，用於取得時區偏移量</param>
        /// <param name="result">輸出參數：轉換成功時為 DateTimeOffset 結果（時間為 00:00:00）</param>
        /// <returns>轉換成功回傳 true，失敗回傳 false</returns>
        /// <remarks>
        /// <para><strong>轉換邏輯：</strong></para>
        /// <list type="number">
        ///   <item>先將 yyyyMMdd 字串解析為 DateTime</item>
        ///   <item>提取 referenceOffset 的時區偏移量</item>
        ///   <item>建立新的 DateTimeOffset，使用解析的日期 + 00:00:00 時間 + 參考的時區偏移</item>
        /// </list>
        /// <para><strong>用途：</strong></para>
        /// 當您有一個日期字串（只有年月日），需要將它轉換為特定時區的 DateTimeOffset 時使用此方法。
        /// </remarks>
        /// <example>
        /// <code>
        /// // 範例 1: 使用台北時區 (+08:00)
        /// var taipeiTime = new DateTimeOffset(2024, 1, 1, 12, 0, 0, TimeSpan.FromHours(8));
        /// if (DateTimeOffsetHelpers.TryParseYyyyMMddAsOffset("20240702", taipeiTime, out var result))
        /// {
        ///     Console.WriteLine(result); 
        ///     // 輸出: 7/2/2024 12:00:00 AM +08:00
        /// }
        /// 
        /// // 範例 2: 使用 UTC 時區
        /// var utcTime = DateTimeOffset.UtcNow;
        /// if (DateTimeOffsetHelpers.TryParseYyyyMMddAsOffset("20240702", utcTime, out var result2))
        /// {
        ///     Console.WriteLine(result2); 
        ///     // 輸出: 7/2/2024 12:00:00 AM +00:00
        /// }
        /// </code>
        /// </example>
        public static bool TryParseYyyyMMddAsOffset(string yyyyMMdd, DateTimeOffset referenceOffset, out DateTimeOffset result)
        {
            result = default;
            if (string.IsNullOrWhiteSpace(yyyyMMdd)) return false;

            if (!DateTime.TryParseExact(yyyyMMdd.Trim(), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
                return false;

            result = new DateTimeOffset(d.Year, d.Month, d.Day, 0, 0, 0, referenceOffset.Offset);
            return true;
        }

        /// <summary>
        /// 檢查 yyyyMMdd 格式的日期是否為參考日期時間的隔天（相同時區下比較）
        /// </summary>
        /// <param name="reference">參考的 DateTimeOffset（基準日期時間）</param>
        /// <param name="yyyyMMdd">要檢查的日期字串（格式：yyyyMMdd）</param>
        /// <param name="prsnClrgDate">輸出參數：解析後的 DateTimeOffset（使用參考時區）</param>
        /// <returns>如果是隔天回傳 true，否則回傳 false</returns>
        /// <remarks>
        /// <para><strong>判斷邏輯：</strong></para>
        /// <list type="number">
        ///   <item>將 yyyyMMdd 轉換為與 reference 相同時區的 DateTimeOffset</item>
        ///   <item>比較兩個日期的 Date 部分</item>
        ///   <item>如果 prsnClrgDate.Date == reference.Date.AddDays(1)，則為隔天</item>
        /// </list>
        /// <para><strong>注意事項：</strong></para>
        /// <list type="bullet">
        ///   <item>只比較日期部分，不考慮時間</item>
        ///   <item>使用相同時區進行比較，避免跨時區問題</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// // 範例 1: 檢查是否為隔天
        /// var today = new DateTimeOffset(2024, 7, 2, 10, 30, 0, TimeSpan.FromHours(8));
        /// if (DateTimeOffsetHelpers.IsNextDay(today, "20240703", out var tomorrow))
        /// {
        ///     Console.WriteLine("是隔天！");
        ///     Console.WriteLine(tomorrow); // 7/3/2024 12:00:00 AM +08:00
        /// }
        /// 
        /// // 範例 2: 不是隔天
        /// if (!DateTimeOffsetHelpers.IsNextDay(today, "20240705", out var notTomorrow))
        /// {
        ///     Console.WriteLine("不是隔天");
        /// }
        /// 
        /// // 範例 3: 跨月份檢查
        /// var endOfMonth = new DateTimeOffset(2024, 7, 31, 23, 59, 59, TimeSpan.FromHours(8));
        /// if (DateTimeOffsetHelpers.IsNextDay(endOfMonth, "20240801", out var nextMonth))
        /// {
        ///     Console.WriteLine("跨月份的隔天"); // ✓ 正確判斷
        /// }
        /// </code>
        /// </example>
        public static bool IsNextDay(DateTimeOffset reference, string yyyyMMdd, out DateTimeOffset prsnClrgDate)
        {
            prsnClrgDate = default;
            if (!TryParseYyyyMMddAsOffset(yyyyMMdd, reference, out prsnClrgDate))
                return false;

            return prsnClrgDate.Date == reference.Date.AddDays(1);
        }

        /// <summary>
        /// 檢查兩個字串格式的日期時間是否為隔天關係（便利方法）
        /// </summary>
        /// <param name="msgTimeString">訊息時間字串（ISO 格式，含時區偏移）</param>
        /// <param name="yyyyMMdd">要檢查的日期字串（格式：yyyyMMdd）</param>
        /// <param name="msgTime">輸出參數：解析後的訊息時間 DateTimeOffset</param>
        /// <param name="prsnClrgDate">輸出參數：解析後的清算日期 DateTimeOffset</param>
        /// <returns>兩個日期都能正確解析且為隔天關係時回傳 true，否則回傳 false</returns>
        /// <remarks>
        /// <para><strong>便利性設計：</strong></para>
        /// 此方法結合了 <see cref="TryParseIsoWithOffset"/> 和 <see cref="IsNextDay(DateTimeOffset, string, out DateTimeOffset)"/>，
        /// 提供一步完成「解析訊息時間 + 判斷是否隔天」的功能。
        /// <para><strong>使用場景：</strong></para>
        /// 適用於金融交易系統中，需要驗證清算日期是否為交易日期的隔天。
        /// </remarks>
        /// <example>
        /// <code>
        /// // 範例 1: 完整流程驗證
        /// string msgTime = "2024-07-02T16:45:00+08:00";
        /// string clearingDate = "20240703";
        /// 
        /// if (DateTimeOffsetHelpers.IsNextDay(msgTime, clearingDate, out var parsedMsgTime, out var parsedClearingDate))
        /// {
        ///     Console.WriteLine($"訊息時間: {parsedMsgTime}");
        ///     Console.WriteLine($"清算日期: {parsedClearingDate}");
        ///     Console.WriteLine("清算日期正確（為隔天）✓");
        /// }
        /// else
        /// {
        ///     Console.WriteLine("清算日期錯誤或解析失敗 ✗");
        /// }
        /// 
        /// // 範例 2: 錯誤處理
        /// if (!DateTimeOffsetHelpers.IsNextDay("invalid", "20240703", out var mt, out var cd))
        /// {
        ///     Console.WriteLine("訊息時間解析失敗");
        /// }
        /// </code>
        /// </example>
        /// <seealso cref="TryParseIsoWithOffset"/>
        /// <seealso cref="IsNextDay(DateTimeOffset, string, out DateTimeOffset)"/>
        public static bool IsNextDay(string msgTimeString, string yyyyMMdd, out DateTimeOffset msgTime, out DateTimeOffset prsnClrgDate)
        {
            msgTime = default;
            prsnClrgDate = default;
            if (!TryParseIsoWithOffset(msgTimeString, out msgTime)) return false;
            return IsNextDay(msgTime, yyyyMMdd, out prsnClrgDate);
        }
    }

    /// <summary>
    /// 日期格式轉換輔助類別
    /// 提供西元年與民國年之間的格式轉換功能
    /// </summary>
    /// <remarks>
    /// <para><strong>主要功能：</strong></para>
    /// <list type="bullet">
    ///   <item><description>將 yyyyMMdd（西元年）轉換為民國年格式 yyy/MM/dd</description></item>
    ///   <item><description>民國年以 3 位數補零顯示</description></item>
    ///   <item><description>支援 Try 模式和直接拋例外模式</description></item>
    /// </list>
    /// <para><strong>民國年計算公式：</strong></para>
    /// <code>民國年 = 西元年 - 1911</code>
    /// </remarks>
    public static class DateHelpers
    {
        /// <summary>
        /// 嘗試將西元年 yyyyMMdd 格式字串轉換為民國年 yyy/MM/dd 格式
        /// </summary>
        /// <param name="yyyyMMdd">西元年日期字串（格式：yyyyMMdd）</param>
        /// <param name="formatted">輸出參數：轉換成功時為民國年格式字串（yyy/MM/dd）</param>
        /// <returns>轉換成功回傳 true，失敗回傳 false</returns>
        /// <remarks>
        /// <para><strong>格式說明：</strong></para>
        /// <list type="bullet">
        ///   <item><description>輸入格式：yyyyMMdd（8位數字）</description></item>
        ///   <item><description>輸出格式：yyy/MM/dd（民國年3位補零 + 斜線分隔）</description></item>
        ///   <item><description>民國元年為西元1912年（民國1年 = 1912年）</description></item>
        /// </list>
        /// <para><strong>特殊處理：</strong></para>
        /// <list type="bullet">
        ///   <item>若日期早於民國元年（西元1912年前），民國年顯示為 000</item>
        ///   <item>自動去除輸入字串前後空白</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// // 範例 1: 正常轉換
        /// if (DateHelpers.TryFormatToMinguo("19510621", out var minguo1))
        /// {
        ///     Console.WriteLine(minguo1); // 輸出: "040/06/21" (民國40年6月21日)
        /// }
        /// 
        /// // 範例 2: 近期日期
        /// if (DateHelpers.TryFormatToMinguo("20250109", out var minguo2))
        /// {
        ///     Console.WriteLine(minguo2); // 輸出: "114/01/09" (民國114年1月9日)
        /// }
        /// 
        /// // 範例 3: 民國元年
        /// if (DateHelpers.TryFormatToMinguo("19120101", out var minguo3))
        /// {
        ///     Console.WriteLine(minguo3); // 輸出: "001/01/01" (民國元年)
        /// }
        /// 
        /// // 範例 4: 無效格式
        /// if (!DateHelpers.TryFormatToMinguo("invalid", out var minguo4))
        /// {
        ///     Console.WriteLine("轉換失敗");
        /// }
        /// </code>
        /// </example>
        /// <seealso cref="ToMinguoOrThrow"/>
        public static bool TryFormatToMinguo(string yyyyMMdd, out string formatted)
        {
            formatted = string.Empty;
            if (string.IsNullOrWhiteSpace(yyyyMMdd)) return false;

            if (!DateTime.TryParseExact(yyyyMMdd.Trim(), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                return false;

            int minguoYear = dt.Year - 1911;
            // 若需處理小於民國元年，可決定回傳 false 或用負值/0 表示；此處以 0 表示
            if (minguoYear < 0) minguoYear = 0;

            formatted = $"{minguoYear:000}/{dt:MM/dd}";
            return true;
        }

        /// <summary>
        /// 將西元年 yyyyMMdd 格式直接轉換為民國年格式（失敗時拋出例外）
        /// </summary>
        /// <param name="yyyyMMdd">西元年日期字串（格式：yyyyMMdd）</param>
        /// <returns>民國年格式字串（yyy/MM/dd）</returns>
        /// <exception cref="FormatException">當輸入格式無效時拋出</exception>
        /// <remarks>
        /// <para><strong>與 TryFormatToMinguo 的差異：</strong></para>
        /// <list type="bullet">
        ///   <item>此方法在失敗時<strong>拋出例外</strong>，適合確信輸入有效的情境</item>
        ///   <item>TryFormatToMinguo 使用 Try 模式，失敗時回傳 false</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// // 範例 1: 正常使用
        /// try
        /// {
        ///     string minguo = DateHelpers.ToMinguoOrThrow("20250109");
        ///     Console.WriteLine(minguo); // "114/01/09"
        /// }
        /// catch (FormatException ex)
        /// {
        ///     Console.WriteLine($"轉換失敗: {ex.Message}");
        /// }
        /// 
        /// // 範例 2: 無效輸入會拋出例外
        /// try
        /// {
        ///     string result = DateHelpers.ToMinguoOrThrow("invalid");
        /// }
        /// catch (FormatException ex)
        /// {
        ///     Console.WriteLine(ex.Message); 
        ///     // 輸出: Invalid date format: 'invalid'. Expected yyyyMMdd.
        /// }
        /// </code>
        /// </example>
        /// <seealso cref="TryFormatToMinguo"/>
        public static string ToMinguoOrThrow(string yyyyMMdd)
        {
            if (TryFormatToMinguo(yyyyMMdd, out var result)) return result;
            throw new FormatException($"Invalid date format: '{yyyyMMdd}'. Expected yyyyMMdd.");
        }
    }

    /// <summary>
    /// DateTime 擴充方法類別
    /// 提供台灣民國年格式轉換和解析功能
    /// </summary>
    /// <remarks>
    /// <para><strong>主要功能：</strong></para>
    /// <list type="bullet">
    ///   <item><description>將 DateTime 轉換為民國年中文格式</description></item>
    ///   <item><description>解析民國年格式字串 (yyy/MM/dd) 為 DateTime</description></item>
    ///   <item><description>使用 TaiwanCalendar 確保正確的日期計算</description></item>
    /// </list>
    /// </remarks>
    public static class DateExtensions
    {
        /// <summary>
        /// 將 DateTime 轉換為台灣民國年中文格式字串
        /// </summary>
        /// <param name="date">要轉換的 DateTime 物件</param>
        /// <returns>民國年中文格式字串（例如：「民國114年1月9日」）</returns>
        /// <remarks>
        /// <para><strong>格式說明：</strong></para>
        /// <code>民國{年}年{月}月{日}日</code>
        /// <para><strong>實作細節：</strong></para>
        /// 使用 <see cref="TaiwanCalendar"/> 類別自動處理西元年到民國年的轉換，
        /// 確保日期計算符合台灣曆法規則。
        /// </remarks>
        /// <example>
        /// <code>
        /// // 範例 1: 當前日期
        /// DateTime today = DateTime.Now;
        /// string taiwanDate = today.ToTaiwanDateString();
        /// // 輸出: "民國114年1月9日" (假設今天是 2025/1/9)
        /// 
        /// // 範例 2: 指定日期
        /// DateTime birthDate = new DateTime(1990, 5, 15);
        /// string taiwan = birthDate.ToTaiwanDateString();
        /// // 輸出: "民國79年5月15日"
        /// 
        /// // 範例 3: 民國元年
        /// DateTime roc1 = new DateTime(1912, 1, 1);
        /// string first = roc1.ToTaiwanDateString();
        /// // 輸出: "民國1年1月1日"
        /// </code>
        /// </example>
        /// <seealso cref="ParseTaiwanDateString"/>
        public static string ToTaiwanDateString(this DateTime date)
        {
            TaiwanCalendar tc = new TaiwanCalendar();

            // tc.GetYear(date) 會自動將西元 2025 轉為 114
            return $"民國{tc.GetYear(date)}年{date.Month}月{date.Day}日";
        }
   

        //public class Program
        //{
        //    public static void Main()
        //    {
        //        // 情況 A：處理您提供的字串 "114/11/26"
        //        string inputStr = "114/11/26";

        //        // 1. 先將字串拆解並轉為 DateTime 物件 (以確保日期是合法的)
        //        DateTime dateObj = ParseTaiwanDateString(inputStr);

        //        // 2. 輸出結果
        //        Console.WriteLine($"輸入字串: {inputStr}");
        //        Console.WriteLine($"轉換結果: {dateObj.ToTaiwanDateString()}");


        //        // 情況 B：直接使用今天的日期 (DateTime.Now)
        //        Console.WriteLine($"\n今天是: {DateTime.Now.ToTaiwanDateString()}");
        //    }

            // 輔助函式：將 "114/11/26" 這種字串轉為 C# DateTime
        public static DateTime ParseTaiwanDateString(string rocDateStr)
        {
            try
            {
                string[] parts = rocDateStr.Split('/');
                if (parts.Length != 3) throw new FormatException("格式錯誤");

                int year = int.Parse(parts[0]);
                int month = int.Parse(parts[1]);
                int day = int.Parse(parts[2]);

                // 使用 TaiwanCalendar 來建立日期 (它知道 114 = 西元 2025)
                return new DateTime(year, month, day, new TaiwanCalendar());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"解析錯誤: {ex.Message}");
                return DateTime.MinValue;
            }
        }
    }
}

namespace NIECheckCommon.Common
{
    /// <summary>
    /// 日期時間進階處理工具類別
    /// 提供帶時區偏移的時間解析、UTC 時間處理和時間窗口判斷功能
    /// </summary>
    /// <remarks>
    /// <para><strong>主要功能：</strong></para>
    /// <list type="bullet">
    ///   <item><description>解析帶時區偏移的時間字串（支援 UTC 佔位符替換）</description></item>
    ///   <item><description>判斷時刻是否在指定時間窗口內</description></item>
    ///   <item><description>支援跨午夜時間窗口判斷</description></item>
    ///   <item><description>提供常用時間窗口的便利方法</description></item>
    /// </list>
    /// </remarks>
    public static class DateTimeHelpers
    {
        /// <summary>
        /// 解析帶時區偏移的時間字串為 DateTimeOffset（支援 UTC 佔位符自動替換）
        /// </summary>
        /// <param name="timeString">時間字串（例如：「2024-07-02T10:20:30+08:00」）</param>
        /// <param name="result">輸出參數：解析成功時為 DateTimeOffset 結果</param>
        /// <returns>解析成功回傳 true，失敗回傳 false</returns>
        /// <remarks>
        /// <para><strong>特殊功能：UTC 佔位符替換</strong></para>
        /// 如果輸入包含 "+UTChh:UTCmm" 佔位符，會自動替換為系統目前時區偏移。
        /// 例如：在台灣（+08:00）系統上，"+UTChh:UTCmm" 會被替換為 "+08:00"。
        /// <para><strong>支援的格式：</strong></para>
        /// <list type="bullet">
        ///   <item><description>"yyyy-MM-dd'T'HH:mm:ssK" - ISO 8601 格式（+08:00 或 Z）</description></item>
        ///   <item><description>"yyyy-MM-dd'T'HH:mm:sszzz" - 明確時區偏移（+08:00）</description></item>
        ///   <item><description>"yyyy-MM-dd'T'HH:mm:ss" - 無時區偏移（視為本機時間）</description></item>
        /// </list>
        /// <para><strong>解析策略：</strong></para>
        /// <list type="number">
        ///   <item>先進行 UTC 佔位符替換（如果有）</item>
        ///   <item>嚴格解析含時區偏移的格式</item>
        ///   <item>若失敗，嘗試解析無時區偏移格式（假設為本機時間）</item>
        ///   <item>最後使用寬鬆解析作為 fallback</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// // 範例 1: 標準 ISO 8601 格式
        /// if (DateTimeHelpers.TryParseSignedTime("2024-07-02T10:20:30+08:00", out var dto1))
        /// {
        ///     Console.WriteLine(dto1); // 7/2/2024 10:20:30 AM +08:00
        /// }
        /// 
        /// // 範例 2: UTC 時間
        /// if (DateTimeHelpers.TryParseSignedTime("2024-07-02T10:20:30Z", out var dto2))
        /// {
        ///     Console.WriteLine(dto2); // UTC 時間
        /// }
        /// 
        /// // 範例 3: UTC 佔位符自動替換
        /// string template = "2024-07-02T10:20:30+UTChh:UTCmm";
        /// if (DateTimeHelpers.TryParseSignedTime(template, out var dto3))
        /// {
        ///     // 在台灣系統上自動替換為 "2024-07-02T10:20:30+08:00"
        ///     Console.WriteLine(dto3);
        /// }
        /// 
        /// // 範例 4: 無時區偏移（假設為本機時間）
        /// if (DateTimeHelpers.TryParseSignedTime("2024-07-02T10:20:30", out var dto4))
        /// {
        ///     Console.WriteLine(dto4); // 使用系統本機時區
        /// }
        /// </code>
        /// </example>
        /// <seealso cref="ParseSignedTime"/>
        public static bool TryParseSignedTime(string? timeString, out DateTimeOffset result)
        {
            result = default;
            if (string.IsNullOrWhiteSpace(timeString)) return false;

            // 如果有人把 format 說明字串放入（如 "+UTChh:UTCmm"），改成系統時區偏移
            if (timeString.Contains("+UTChh:UTCmm", StringComparison.OrdinalIgnoreCase))
            {
                var offset = DateTimeOffset.Now.Offset;
                var sign = offset < TimeSpan.Zero ? "-" : "+";
                var formatted = $"{sign}{Math.Abs(offset.Hours):00}:{Math.Abs(offset.Minutes):00}";
                timeString = timeString.Replace("+UTChh:UTCmm", formatted, StringComparison.OrdinalIgnoreCase);
            }

            // 常見可接受格式（包含帶時區的形式）
            var formats = new[]
            {
                "yyyy-MM-dd'T'HH:mm:ssK",   // +08:00 or Z
                "yyyy-MM-dd'T'HH:mm:sszzz", // +08:00
                "yyyy-MM-dd'T'HH:mm:ss",    // no offset (treated below)
                "yyyyMMddHHmmss"
            };

            // 優先嚴格解析含 offset 的格式
            if (DateTimeOffset.TryParseExact(timeString, new[] { formats[0], formats[1],formats[2] },
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out result))
            {
                return true;
            }

            // 若沒有 offset，視為本機/UTC（視需求可改）
            if (DateTimeOffset.TryParseExact(timeString, formats[3], CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeLocal, out result))
            {
                return true;
            }

            // 最後 fallback 為一般解析（比較寬鬆）
            return DateTimeOffset.TryParse(timeString, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out result);
        }

        /// <summary>
        /// 解析帶時區偏移的時間字串（失敗時拋出例外）
        /// </summary>
        /// <param name="timeString">時間字串</param>
        /// <returns>解析後的 DateTimeOffset</returns>
        /// <exception cref="FormatException">當時間格式無效時拋出</exception>
        /// <remarks>
        /// 此方法是 <see cref="TryParseSignedTime"/> 的拋例外版本，
        /// 適合在確信輸入有效的情境使用。
        /// </remarks>
        /// <example>
        /// <code>
        /// try
        /// {
        ///     var dto = DateTimeHelpers.ParseSignedTime("2024-07-02T10:20:30+08:00");
        ///     Console.WriteLine(dto);
        /// }
        /// catch (FormatException ex)
        /// {
        ///     Console.WriteLine($"解析失敗: {ex.Message}");
        /// }
        /// </code>
        /// </example>
        /// <seealso cref="TryParseSignedTime"/>
        public static DateTimeOffset ParseSignedTime(string timeString)
        {
            if (TryParseSignedTime(timeString, out var dto)) return dto;
            throw new FormatException($"Invalid time format: '{timeString}'");
        }

        /// <summary>
        /// 判斷指定的 DateTimeOffset 是否在每日的時間窗口 [start, end] 內
        /// </summary>
        /// <param name="dateTime">要檢查的日期時間</param>
        /// <param name="start">時間窗口開始時間（一天中的時刻）</param>
        /// <param name="end">時間窗口結束時間（一天中的時刻）</param>
        /// <param name="toLocal">是否先轉換為本機時區（預設為 true）</param>
        /// <returns>在時間窗口內回傳 true，否則回傳 false</returns>
        /// <remarks>
        /// <para><strong>支援兩種時間窗口：</strong></para>
        /// <list type="bullet">
        ///   <item>
        ///     <term>常態區間</term>
        ///     <description>start ≤ end，例如：16:30 - 18:00（當天下午）</description>
        ///   </item>
        ///   <item>
        ///     <term>跨午夜區間</term>
        ///     <description>start > end，例如：23:00 - 02:00（當天晚上到隔天凌晨）</description>
        ///   </item>
        /// </list>
        /// <para><strong>時區處理：</strong></para>
        /// 當 toLocal=true 時，會先將 dateTime 轉換為本機時區再進行判斷，
        /// 確保時間比較使用一致的時區。
        /// </remarks>
        /// <example>
        /// <code>
        /// // 範例 1: 常態時間窗口（16:30 - 18:00）
        /// var dto1 = new DateTimeOffset(2024, 7, 2, 17, 0, 0, TimeSpan.FromHours(8));
        /// bool inWindow1 = DateTimeHelpers.IsBetweenTimeWindow(
        ///     dto1, 
        ///     new TimeSpan(16, 30, 0), 
        ///     new TimeSpan(18, 0, 0)
        /// );
        /// Console.WriteLine(inWindow1); // True（17:00 在 16:30-18:00 之間）
        /// 
        /// // 範例 2: 跨午夜時間窗口（23:00 - 02:00）
        /// var dto2 = new DateTimeOffset(2024, 7, 2, 1, 30, 0, TimeSpan.FromHours(8));
        /// bool inWindow2 = DateTimeHelpers.IsBetweenTimeWindow(
        ///     dto2, 
        ///     new TimeSpan(23, 0, 0), 
        ///     new TimeSpan(2, 0, 0)
        /// );
        /// Console.WriteLine(inWindow2); // True（01:30 在跨午夜窗口內）
        /// 
        /// // 範例 3: 不轉換時區（使用原始時區）
        /// var utcTime = DateTimeOffset.UtcNow;
        /// bool inWindow3 = DateTimeHelpers.IsBetweenTimeWindow(
        ///     utcTime, 
        ///     new TimeSpan(8, 0, 0), 
        ///     new TimeSpan(10, 0, 0),
        ///     toLocal: false  // 使用 UTC 時間直接判斷
        /// );
        /// </code>
        /// </example>
        /// <seealso cref="IsBetween16_30And18_00"/>
        public static bool IsBetweenTimeWindow(DateTimeOffset dateTime, TimeSpan start, TimeSpan end, bool toLocal = true)
        {
            var dt = toLocal ? dateTime.ToLocalTime() : dateTime;
            var tod = dt.TimeOfDay;

            if (start <= end)
            {
                // 常態區間，例如 16:30 - 18:00
                return tod >= start && tod <= end;
            }
            else
            {
                // 跨午夜區間，例如 23:00 - 02:00
                return tod >= start || tod <= end;
            }
        }

        /// <summary>
        /// 判斷指定時刻是否在每日 16:30 ~ 18:00 時間窗口內（便利方法）
        /// </summary>
        /// <param name="dateTime">要檢查的日期時間</param>
        /// <param name="toLocal">是否先轉換為本機時區（預設為 true）</param>
        /// <returns>在 16:30-18:00 窗口內回傳 true，否則回傳 false</returns>
        /// <remarks>
        /// <para><strong>用途說明：</strong></para>
        /// 這是一個便利方法，專門用於判斷交易或業務處理是否在每日 16:30 到 18:00 之間。
        /// 常用於金融系統的交易時段判斷。
        /// <para><strong>時間範圍：</strong></para>
        /// <list type="bullet">
        ///   <item>開始時間：16:30:00（含）</item>
        ///   <item>結束時間：18:00:00（含）</item>
        ///   <item>總時長：1 小時 30 分鐘</item>
        /// </list>
        /// </remarks>
        /// <example>
        /// <code>
        /// // 範例 1: 在時間窗口內
        /// var dto1 = new DateTimeOffset(2024, 7, 2, 17, 0, 0, TimeSpan.FromHours(8));
        /// if (DateTimeHelpers.IsBetween16_30And18_00(dto1))
        /// {
        ///     Console.WriteLine("在交易時段內"); // ✓
        /// }
        /// 
        /// // 範例 2: 不在時間窗口內
        /// var dto2 = new DateTimeOffset(2024, 7, 2, 15, 0, 0, TimeSpan.FromHours(8));
        /// if (!DateTimeHelpers.IsBetween16_30And18_00(dto2))
        /// {
        ///     Console.WriteLine("不在交易時段"); // ✓
        /// }
        /// 
        /// // 範例 3: 邊界測試
        /// var start = new DateTimeOffset(2024, 7, 2, 16, 30, 0, TimeSpan.FromHours(8));
        /// var end = new DateTimeOffset(2024, 7, 2, 18, 0, 0, TimeSpan.FromHours(8));
        /// Console.WriteLine(DateTimeHelpers.IsBetween16_30And18_00(start)); // True（含端點）
        /// Console.WriteLine(DateTimeHelpers.IsBetween16_30And18_00(end));   // True（含端點）
        /// 
        /// // 範例 4: UTC 時間判斷
        /// var utcTime = DateTimeOffset.UtcNow;
        /// if (DateTimeHelpers.IsBetween16_30And18_00(utcTime, toLocal: true))
        /// {
        ///     Console.WriteLine("根據本機時區判斷在時段內");
        /// }
        /// </code>
        /// </example>
        /// <seealso cref="IsBetweenTimeWindow"/>
        public static bool IsBetween16_30And18_00(DateTimeOffset dateTime, bool toLocal = true)
            => IsBetweenTimeWindow(dateTime, new TimeSpan(16, 30, 0), new TimeSpan(18, 0, 0), toLocal);


       public static bool IsSameLocalDay(DateTimeOffset dt1, DateTimeOffset dt2, TimeZoneInfo? timeZone = null) 
        { 
            var tz = timeZone ?? TimeZoneInfo.Local; 
            var local1 = TimeZoneInfo.ConvertTime(dt1, tz); 
            var local2 = TimeZoneInfo.ConvertTime(dt2, tz); 
            return local1.Date == local2.Date; }

    }
}


