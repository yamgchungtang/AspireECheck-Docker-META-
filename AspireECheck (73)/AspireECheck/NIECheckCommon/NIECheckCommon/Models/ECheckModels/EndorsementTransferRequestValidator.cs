using System;
using System.Text.RegularExpressions;

namespace NIECheckCommon.Models.ECheckModels
{
    /// <summary>
    /// 電子支票背書轉讓申請資料驗證輔助類別
    /// Endorsement Transfer Request Validation Helper Class
    /// </summary>
    public static class EndorsementTransferRequestValidator
    {
        /// <summary>
        /// 驗證支票號碼格式 (前 2 碼英文 + 後 7 碼數字)
        /// Validates check number format (2 letters + 7 digits)
        /// </summary>
        public static bool IsValidCheckNo(string checkNo)
        {
            if (string.IsNullOrEmpty(checkNo) || checkNo.Length != 9)
                return false;

            return Regex.IsMatch(checkNo, @"^[A-Z]{2}\d{7}$");
        }

        /// <summary>
        /// 驗證日期格式 (yyyyMMdd)
        /// Validates date format (yyyyMMdd)
        /// </summary>
        public static bool IsValidDate(string date)
        {
            if (string.IsNullOrEmpty(date) || date.Length != 8)
                return false;

            if (!Regex.IsMatch(date, @"^\d{8}$"))
                return false;

            if (DateTime.TryParseExact(date, "yyyyMMdd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out _))
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// 驗證銀行代號格式 (7 碼數字)
        /// Validates bank code format (7 digits)
        /// </summary>
        public static bool IsValidBankCode(string bankCode)
        {
            if (string.IsNullOrEmpty(bankCode) || bankCode.Length != 7)
                return false;

            return Regex.IsMatch(bankCode, @"^\d{7}$");
        }

        /// <summary>
        /// 驗證付款行代號格式 (2 碼交換區碼 + 7 碼銀行分行代碼)
        /// Validates paying bank code format
        /// </summary>
        public static bool IsValidPayingBkCod(string payingBkCod)
        {
            if (string.IsNullOrEmpty(payingBkCod) || payingBkCod.Length != 9)
                return false;

            string[] validZones = { "01", "03", "04", "05", "07", "08", "14", "19", "20", "21" };
            string zone = payingBkCod.Substring(0, 2);

            if (!Array.Exists(validZones, z => z == zone))
                return false;

            return Regex.IsMatch(payingBkCod.Substring(2), @"^\d{7}$");
        }

        /// <summary>
        /// 將被背書人帳號右靠左補 0 至 16 位
        /// Pads endorsee account number to 16 digits (left-padded with zeros, right-aligned)
        /// </summary>
        public static string PadEndorseeAccount(string accountNo)
        {
            if (string.IsNullOrEmpty(accountNo))
                return new string('0', 16);

            accountNo = accountNo.TrimStart('0');
            return accountNo.PadLeft(16, '0');
        }

        /// <summary>
        /// 驗證被背書人身份識別代碼
        /// Validates endorsee identification type code
        /// </summary>
        public static bool IsValidEndorseeNo(string endrseeNo)
        {
            if (string.IsNullOrEmpty(endrseeNo) || endrseeNo.Length != 2)
                return false;

            return endrseeNo is "01" or "02" or "03" or "04";
        }

        /// <summary>
        /// 根據被背書人身份識別代碼驗證身份資訊格式
        /// Validates endorsee identification info based on identification type
        /// </summary>
        public static bool IsValidEndorseeIdNo(string endrseeNo, string endrseIdNo)
        {
            if (string.IsNullOrEmpty(endrseIdNo))
                return false;

            return endrseeNo switch
            {
                "01" => Regex.IsMatch(endrseIdNo, @"^\d{8}$"), // 企業統編 8 碼數字
                "02" => Regex.IsMatch(endrseIdNo, @"^09\d{8}$"), // 手機號碼 10 碼
                "03" => endrseIdNo.Length > 0 && endrseIdNo.Length <= 534, // 戶名 (Base64 編碼後)
                "04" => Regex.IsMatch(endrseIdNo, @"^\d{4}$"), // 統編末 4 碼
                _ => false
            };
        }

        /// <summary>
        /// 驗證轉存交易的被背書人身份識別代碼（必須為 "01"）
        /// Validates endorsee identification type for transfer transaction (must be "01")
        /// </summary>
        public static bool IsValidForTransferTransaction(string txType, string endrseeNo)
        {
            if (txType == "03") // 轉存交易
            {
                return endrseeNo == "01"; // 限定為企業戶統編
            }
            return true; // 其他交易類型不限制
        }

        /// <summary>
        /// 取得交換區碼對應的地區名稱
        /// Gets the region name for a clearing zone code
        /// </summary>
        public static string GetClearingZoneName(string zoneCode)
        {
            return zoneCode switch
            {
                "01" => "台北市、新北市、基隆市、宜蘭縣",
                "03" => "台中市、彰化縣、南投縣、苗栗縣、雲林縣",
                "04" => "台南市",
                "05" => "高雄市、屏東縣",
                "07" => "桃園市",
                "08" => "新竹縣市",
                "14" => "嘉義縣市",
                "19" => "花蓮縣",
                "20" => "台東縣",
                "21" => "澎湖縣",
                _ => "未知區碼"
            };
        }
    }
}