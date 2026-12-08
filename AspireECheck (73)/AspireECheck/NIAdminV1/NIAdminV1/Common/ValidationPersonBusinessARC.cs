using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace NIAdminV1.Common
{
   




    public class TaiwanUnifiedIdAttribute : ValidationAttribute
    {
        public string? DetectedType { get; private set; }  // 身分證 / 統一編號 / 居留證號

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            var input = value as string;
            if (string.IsNullOrWhiteSpace(input))
                return ValidationResult.Success; // Let [Required] handle this

            if (IsValidPersonalId(input))
            {
                DetectedType = "身分證";
                return ValidationResult.Success;
            }

            if (IsValidBusinessId(input))
            {
                DetectedType = "統一編號";
                return ValidationResult.Success;
            }

            //if (IsValidARCId(input))
            //{
            //    DetectedType = "居留證號";
            //    return ValidationResult.Success;
            //}

            if (IsValidARCIdNew(input, out string detectedType, out string detectedLocation))
            {
                DetectedType = $"{detectedType} - {detectedLocation}";
                return ValidationResult.Success;
            }


            return new ValidationResult("請輸入有效的身分證、統一編號或居留證號");
        }

        private bool IsValidPersonalId(string id)
        {
            if (!Regex.IsMatch(id, @"^[A-Z][12]\d{8}$"))
                return false;

            string letters = "ABCDEFGHJKLMNPQRSTUVXYWZIO";
            int index = letters.IndexOf(id[0]);
            if (index == -1) return false;

            int code = index + 10;
            int sum = (code / 10) + (code % 10) * 9;

            for (int i = 1; i < 9; i++)
                sum += (id[i] - '0') * (9 - i);

            sum += (id[9] - '0');
            return sum % 10 == 0;
        }

        private bool IsValidBusinessId(string id)
        {
            if (!Regex.IsMatch(id, @"^\d{8}$"))
                return false;

            int[] weights = { 1, 2, 1, 2, 1, 2, 4, 1 };
            int sum = 0;

            for (int i = 0; i < 8; i++)
            {
                int product = (id[i] - '0') * weights[i];
                sum += (product / 10) + (product % 10);
            }

            return sum % 10 == 0 || (id[6] == '7' && (sum + 1) % 10 == 0);
        }

        private bool IsValidARCId(string id)
        {
            // Format: 2 letters + 8 digits (example: AB12345678)
            if (!Regex.IsMatch(id, @"^[A-Z]{2}\d{8}$"))
                return false;

            // Optional: You can apply stricter rules here based on latest ARC ID policies
            return true;
        }


        private static readonly Dictionary<char, string> LocationMap = new()
        {
            { 'A', "台北市" }, { 'B', "台中市" }, { 'C', "基隆市" }, { 'D', "台南市" },
            { 'E', "高雄市" }, { 'F', "新北市" }, { 'G', "宜蘭縣" }, { 'H', "桃園市" },
            { 'I', "嘉義市" }, { 'J', "新竹縣" }, { 'K', "苗栗縣" }, { 'L', "台中縣" },
            { 'M', "南投縣" }, { 'N', "彰化縣" }, { 'O', "新竹市" }, { 'P', "雲林縣" },
            { 'Q', "嘉義縣" }, { 'R', "台南縣" }, { 'S', "高雄縣" }, { 'T', "屏東縣" },
            { 'U', "花蓮縣" }, { 'V', "台東縣" }, { 'W', "金門縣" }, { 'X', "澎湖縣" },
            { 'Y', "陽明山" }, { 'Z', "連江縣" }
        };

        private bool IsValidARCIdNew(string id, out string type, out string location)
        {
            location = "";
            type = "";

            if (Regex.IsMatch(id, @"^[A-Z][89]\d{8}$") && IsValidPersonalId(id))
            {
                location = LocationMap.TryGetValue(id[0], out var loc) ? loc : "未知地區";
                type = "居留證（新式）";
                return true;
            }

            if (Regex.IsMatch(id, @"^[A-Z]{2}\d{8}$"))
            {
                type = "居留證（舊式）";
                location = "(格式有效，但未驗證地區)";
                return true; // only format check
            }

            return false;
        }

    }

}
