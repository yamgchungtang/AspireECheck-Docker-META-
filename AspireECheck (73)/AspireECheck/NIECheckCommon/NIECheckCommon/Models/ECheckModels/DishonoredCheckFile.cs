using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NIECheckCommon.Models.ECheckModels
{ 
    /// <summary>
    /// 完整的退票資料檔案模型
    /// 包含檔頭、明細記錄和檔尾
    /// </summary>
    public class DishonoredCheckFile
    {
        /// <summary>
        /// 檔頭記錄 (Header Record)
        /// </summary>
        [Display(Name = "檔頭記錄")]
        [Required]
        public RecordHeader Header { get; set; } = new RecordHeader();

        /// <summary>
        /// 明細記錄列表 (Detail Records)
        /// </summary>
        [Display(Name = "明細記錄")]
        public List<DishonoredCheckRecord> Records { get; set; } = new List<DishonoredCheckRecord>();

        /// <summary>
        /// 檔尾記錄 (Trailer Record)
        /// </summary>
        [Display(Name = "檔尾記錄")]
        [Required]
        public RecordTrailer Trailer { get; set; } = new RecordTrailer();

        /// <summary>
        /// 驗證整個檔案的完整性
        /// </summary>
        /// <returns>驗證結果訊息列表</returns>
        public List<string> ValidateFile()
        {
            var errors = new List<string>();

            // 驗證檔頭
            var headerErrors = Header.Validate();
            if (headerErrors.Any())
            {
                errors.Add("檔頭驗證失敗:");
                errors.AddRange(headerErrors.Select(e => $"  - {e}"));
            }

            // 驗證明細記錄
            for (int i = 0; i < Records.Count; i++)
            {
                var recordErrors = Records[i].Validate();
                if (recordErrors.Any())
                {
                    errors.Add($"明細記錄 #{i + 1} 驗證失敗:");
                    errors.AddRange(recordErrors.Select(e => $"  - {e}"));
                }
            }

            // 驗證檔尾
            var trailerErrors = Trailer.Validate();
            if (trailerErrors.Any())
            {
                errors.Add("檔尾驗證失敗:");
                errors.AddRange(trailerErrors.Select(e => $"  - {e}"));
            }

            // 驗證檔尾總計與明細是否相符
            var totalErrors = Trailer.ValidateAgainstDetails(Records);
            if (totalErrors.Any())
            {
                errors.Add("總計驗證失敗:");
                errors.AddRange(totalErrors.Select(e => $"  - {e}"));
            }

            // 驗證檔頭與檔尾的日期是否一致
            if (Header.RH_TDATE != Trailer.RT_TDATE)
            {
                errors.Add($"檔頭與檔尾的處理日期不一致: 檔頭={Header.RH_TDATE}, 檔尾={Trailer.RT_TDATE}");
            }

            // 驗證檔頭與檔尾的接收單位是否一致
            if (Header.RH_RORG != Trailer.RT_RORG)
            {
                errors.Add($"檔頭與檔尾的接收單位代號不一致: 檔頭={Header.RH_RORG}, 檔尾={Trailer.RT_RORG}");
            }

            return errors;
        }

        /// <summary>
        /// 儲存為固定長度格式檔案
        /// </summary>
        /// <param name="filePath">檔案路徑</param>
        public void SaveToFile(string filePath)
        {
            using var writer = new StreamWriter(filePath, false, System.Text.Encoding.GetEncoding("Big5"));

            // 寫入檔頭
            writer.WriteLine(Header.ToFixedLengthString());

            // 寫入明細記錄
            foreach (var record in Records)
            {
                writer.WriteLine(record.ToFixedLengthString());
            }

            // 寫入檔尾
            writer.WriteLine(Trailer.ToFixedLengthString());
        }

        /// <summary>
        /// 從固定長度格式檔案讀取
        /// </summary>
        /// <param name="filePath">檔案路徑</param>
        /// <returns>DishonoredCheckFile 物件</returns>
        public static DishonoredCheckFile LoadFromFile(string filePath)
        {
            var file = new DishonoredCheckFile();
            var lines = File.ReadAllLines(filePath, System.Text.Encoding.GetEncoding("Big5"));

            if (lines.Length < 2)
            {
                throw new InvalidDataException("檔案格式錯誤: 至少需要檔頭和檔尾記錄");
            }

            // 解析檔頭
            file.Header = RecordHeader.ParseFromFixedLengthString(lines[0]);

            // 解析明細記錄
            for (int i = 1; i < lines.Length - 1; i++)
            {
                var record = DishonoredCheckRecord.ParseFromFixedLengthString(lines[i]);
                file.Records.Add(record);
            }

            // 解析檔尾
            file.Trailer = RecordTrailer.ParseFromFixedLengthString(lines[^1]);

            return file;
        }
    }
}
