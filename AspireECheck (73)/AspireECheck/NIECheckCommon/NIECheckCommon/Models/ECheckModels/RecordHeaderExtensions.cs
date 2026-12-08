using System;

namespace NIECheckCommon.Models.ECheckModels
{
    /// <summary>
    /// RecordHeader 擴充方法
    /// </summary>
    public static class RecordHeaderExtensions
    {
        /// <summary>
        /// 將民國年日期轉換為西元年 DateTime
        /// </summary>
        /// <param name="header">RecordHeader 物件</param>
        /// <returns>西元年 DateTime</returns>
        public static DateTime GetProcessingDateAsDateTime(this RecordHeader header)
        {
            if (string.IsNullOrEmpty(header.RH_TDATE) || header.RH_TDATE.Length != 8)
            {
                throw new ArgumentException("處理日期格式錯誤");
            }

            int rocYear = int.Parse(header.RH_TDATE.Substring(0, 4));
            int month = int.Parse(header.RH_TDATE.Substring(4, 2));
            int day = int.Parse(header.RH_TDATE.Substring(6, 2));

            // 民國年轉西元年 (+1911)
            int adYear = rocYear + 1911;

            return new DateTime(adYear, month, day);
        }

        /// <summary>
        /// 取得處理時間為 TimeSpan
        /// </summary>
        /// <param name="header">RecordHeader 物件</param>
        /// <returns>TimeSpan</returns>
        public static TimeSpan GetProcessingTimeAsTimeSpan(this RecordHeader header)
        {
            if (string.IsNullOrEmpty(header.RH_TTIME) || header.RH_TTIME.Length != 6)
            {
                throw new ArgumentException("處理時間格式錯誤");
            }

            int hours = int.Parse(header.RH_TTIME.Substring(0, 2));
            int minutes = int.Parse(header.RH_TTIME.Substring(2, 2));
            int seconds = int.Parse(header.RH_TTIME.Substring(4, 2));

            return new TimeSpan(hours, minutes, seconds);
        }

        /// <summary>
        /// 取得完整的處理日期時間 (西元年)
        /// </summary>
        /// <param name="header">RecordHeader 物件</param>
        /// <returns>完整 DateTime</returns>
        public static DateTime GetFullProcessingDateTime(this RecordHeader header)
        {
            var date = header.GetProcessingDateAsDateTime();
            var time = header.GetProcessingTimeAsTimeSpan();

            return date.Add(time);
        }

        /// <summary>
        /// 設定處理日期 (自動轉換為民國年格式)
        /// </summary>
        /// <param name="header">RecordHeader 物件</param>
        /// <param name="dateTime">西元年 DateTime</param>
        public static void SetProcessingDate(this RecordHeader header, DateTime dateTime)
        {
            // 西元年轉民國年 (-1911)
            int rocYear = dateTime.Year - 1911;
            header.RH_TDATE = $"{rocYear:0000}{dateTime.Month:00}{dateTime.Day:00}";
        }

        /// <summary>
        /// 設定處理時間
        /// </summary>
        /// <param name="header">RecordHeader 物件</param>
        /// <param name="dateTime">DateTime</param>
        public static void SetProcessingTime(this RecordHeader header, DateTime dateTime)
        {
            header.RH_TTIME = $"{dateTime.Hour:00}{dateTime.Minute:00}{dateTime.Second:00}";
        }

        /// <summary>
        /// 設定完整處理日期時間
        /// </summary>
        /// <param name="header">RecordHeader 物件</param>
        /// <param name="dateTime">西元年 DateTime</param>
        public static void SetProcessingDateTime(this RecordHeader header, DateTime dateTime)
        {
            header.SetProcessingDate(dateTime);
            header.SetProcessingTime(dateTime);
        }
    }

 


        /// <summary>
        /// DishonoredCheckRecord 擴充方法
        /// </summary>
        public static class DishonoredCheckRecordExtensions
        {
            /// <summary>
            /// 取得票面金額 (轉換為 decimal)
            /// </summary>
            /// <param name="record">DishonoredCheckRecord 物件</param>
            /// <returns>票面金額 (decimal)</returns>
            public static decimal GetAmount(this DishonoredCheckRecord record)
            {
                if (string.IsNullOrEmpty(record.RR_AMT) || !long.TryParse(record.RR_AMT, out long amount))
                {
                    return 0;
                }

                return amount;
            }

            /// <summary>
            /// 設定票面金額 (從 decimal 轉換)
            /// </summary>
            /// <param name="record">DishonoredCheckRecord 物件</param>
            /// <param name="amount">票面金額</param>
            public static void SetAmount(this DishonoredCheckRecord record, decimal amount)
            {
                record.RR_AMT = ((long)amount).ToString("000000000000000");
            }

            /// <summary>
            /// 取得退票日期 (轉換為西元年 DateTime)
            /// </summary>
            /// <param name="record">DishonoredCheckRecord 物件</param>
            /// <returns>西元年 DateTime</returns>
            public static DateTime GetDishonorDate(this DishonoredCheckRecord record)
            {
                if (string.IsNullOrEmpty(record.RR_RRDT) || record.RR_RRDT.Length != 8)
                {
                    throw new ArgumentException("退票日格式錯誤");
                }

                int rocYear = int.Parse(record.RR_RRDT.Substring(0, 4));
                int month = int.Parse(record.RR_RRDT.Substring(4, 2));
                int day = int.Parse(record.RR_RRDT.Substring(6, 2));

                // 民國年轉西元年 (+1911)
                int adYear = rocYear + 1911;

                return new DateTime(adYear, month, day);
            }

            /// <summary>
            /// 設定退票日期 (自動轉換為民國年格式)
            /// </summary>
            /// <param name="record">DishonoredCheckRecord 物件</param>
            /// <param name="dateTime">西元年 DateTime</param>
            public static void SetDishonorDate(this DishonoredCheckRecord record, DateTime dateTime)
            {
                // 西元年轉民國年 (-1911)
                int rocYear = dateTime.Year - 1911;
                record.RR_RRDT = $"{rocYear:0000}{dateTime.Month:00}{dateTime.Day:00}";
            }

            /// <summary>
            /// 是否為非當日退票
            /// </summary>
            /// <param name="record">DishonoredCheckRecord 物件</param>
            /// <returns>true 表示非當日退票</returns>
            public static bool IsNonSameDayDishonor(this DishonoredCheckRecord record)
            {
                return record.RR_NMARK == "N";
            }

            /// <summary>
            /// 取得票據種類名稱
            /// </summary>
            /// <param name="record">DishonoredCheckRecord 物件</param>
            /// <returns>票據種類名稱</returns>
            public static string GetCheckTypeName(this DishonoredCheckRecord record)
            {
                return record.RR_CHTYPE switch
                {
                    "11" => "支票",
                    "12" => "本票",
                    "13" => "匯票",
                    _ => $"未知類型({record.RR_CHTYPE})"
                };
            }

            /// <summary>
            /// 取得退票理由說明
            /// </summary>
            /// <param name="record">DishonoredCheckRecord 物件</param>
            /// <returns>退票理由說明</returns>
            public static string GetDishonorReasonDescription(this DishonoredCheckRecord record)
            {
                return record.RR_RRES switch
                {
                    "01" => "存款不足",
                    "02" => "發票人簽章不符",
                    "03" => "帳戶結清",
                    "04" => "停止付款",
                    "05" => "票據遺失",
                    "06" => "發票日期錯誤",
                    "07" => "金額塗改",
                    "08" => "票據不符",
                    "09" => "其他",
                    _ => $"未知理由({record.RR_RRES})"
                };
            }

            /// <summary>
            /// 取得完整票號 (銀行代號-票據號碼)
            /// </summary>
            /// <param name="record">DishonoredCheckRecord 物件</param>
            /// <returns>完整票號</returns>
            public static string GetFullCheckNumber(this DishonoredCheckRecord record)
            {
                return $"{record.RR_RBANK}-{record.RR_CKNO}";
            }

            /// <summary>
            /// 是否為外埠票
            /// </summary>
            /// <param name="record">DishonoredCheckRecord 物件</param>
            /// <returns>true 表示外埠票</returns>
            public static bool IsOutOfTownCheck(this DishonoredCheckRecord record)
            {
                return !string.IsNullOrWhiteSpace(record.RR_OUCO) && record.RR_OUCO.Trim() != "00";
            }
    }

 
    /// <summary>
    /// RecordTrailer 擴充方法
    /// </summary>
    public static class RecordTrailerExtensions
    {
        /// <summary>
        /// 取得總張數 (轉換為 int)
        /// </summary>
        /// <param name="trailer">RecordTrailer 物件</param>
        /// <returns>總張數</returns>
        public static int GetTotalCount(this RecordTrailer trailer)
        {
            if (string.IsNullOrEmpty(trailer.RT_TAMOUNT) || !int.TryParse(trailer.RT_TAMOUNT, out int count))
            {
                return 0;
            }

            return count;
        }

        /// <summary>
        /// 設定總張數 (從 int 轉換)
        /// </summary>
        /// <param name="trailer">RecordTrailer 物件</param>
        /// <param name="count">總張數</param>
        public static void SetTotalCount(this RecordTrailer trailer, int count)
        {
            trailer.RT_TAMOUNT = count.ToString("REDACTED_CONFIGURE_LOCALLY");
        }

        /// <summary>
        /// 取得總金額 (轉換為 decimal)
        /// </summary>
        /// <param name="trailer">RecordTrailer 物件</param>
        /// <returns>總金額 (decimal)</returns>
        public static decimal GetTotalAmount(this RecordTrailer trailer)
        {
            if (string.IsNullOrEmpty(trailer.RT_TAMT) || !long.TryParse(trailer.RT_TAMT, out long amount))
            {
                return 0;
            }

            return amount;
        }

        /// <summary>
        /// 設定總金額 (從 decimal 轉換)
        /// </summary>
        /// <param name="trailer">RecordTrailer 物件</param>
        /// <param name="amount">總金額</param>
        public static void SetTotalAmount(this RecordTrailer trailer, decimal amount)
        {
            trailer.RT_TAMT = ((long)amount).ToString("000000000000000");
        }

        /// <summary>
        /// 取得處理日期 (轉換為西元年 DateTime)
        /// </summary>
        /// <param name="trailer">RecordTrailer 物件</param>
        /// <returns>西元年 DateTime</returns>
        public static DateTime GetProcessingDate(this RecordTrailer trailer)
        {
            if (string.IsNullOrEmpty(trailer.RT_TDATE) || trailer.RT_TDATE.Length != 8)
            {
                throw new ArgumentException("處理日期格式錯誤");
            }

            int rocYear = int.Parse(trailer.RT_TDATE.Substring(0, 4));
            int month = int.Parse(trailer.RT_TDATE.Substring(4, 2));
            int day = int.Parse(trailer.RT_TDATE.Substring(6, 2));

            // 民國年轉西元年 (+1911)
            int adYear = rocYear + 1911;

            return new DateTime(adYear, month, day);
        }

        /// <summary>
        /// 設定處理日期 (自動轉換為民國年格式)
        /// </summary>
        /// <param name="trailer">RecordTrailer 物件</param>
        /// <param name="dateTime">西元年 DateTime</param>
        public static void SetProcessingDate(this RecordTrailer trailer, DateTime dateTime)
        {
            // 西元年轉民國年 (-1911)
            int rocYear = dateTime.Year - 1911;
            trailer.RT_TDATE = $"{rocYear:0000}{dateTime.Month:00}{dateTime.Day:00}";
        }

        /// <summary>
        /// 從明細記錄計算並設定總張數和總金額
        /// </summary>
        /// <param name="trailer">RecordTrailer 物件</param>
        /// <param name="records">明細記錄列表</param>
        public static void CalculateTotalsFromRecords(this RecordTrailer trailer, List<DishonoredCheckRecord> records)
        {
            if (records == null || records.Count == 0)
            {
                trailer.SetTotalCount(0);
                trailer.SetTotalAmount(0);
                return;
            }

            // 計算總張數
            trailer.SetTotalCount(records.Count);

            // 計算總金額
            decimal totalAmount = records.Sum(r => r.GetAmount());
            trailer.SetTotalAmount(totalAmount);
        }

        /// <summary>
        /// 建立完整的檔案尾錄 (從檔頭和明細記錄)
        /// </summary>
        /// <param name="header">檔頭記錄</param>
        /// <param name="records">明細記錄列表</param>
        /// <returns>RecordTrailer 物件</returns>
        public static RecordTrailer CreateFromHeaderAndRecords(RecordHeader header, List<DishonoredCheckRecord> records)
        {
            var trailer = new RecordTrailer
            {
                RT_TDATE = header.RH_TDATE,
                RT_RORG = header.RH_RORG
            };

            trailer.CalculateTotalsFromRecords(records);

            return trailer;
        }
    }
 

}
