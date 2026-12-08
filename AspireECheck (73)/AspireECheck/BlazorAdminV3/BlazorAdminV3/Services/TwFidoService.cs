using System.Security.Cryptography;
using System.Security.Cryptography;
using System.Text;
namespace BlazorAdminV3.Services
{
    public class TwFidoService
    {
        // 假設這是您要簽署的 Base64 原始資料
        public string GenerateHashForSigning(string base64Content)
        {
            byte[] data = Convert.FromBase64String(base64Content);
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] hashBytes = sha256.ComputeHash(data);
                return BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
            }
        }

        // 呼叫內政部 API 取得 Transaction ID (簡化邏輯)
        public async Task<string> GetFidoTransactionIdAsync(string hash)
        {
            // 實務上需依照內政部規範的 API Endpoint 與 API Key 進行 Post 請求
            // 回傳的會是一個供手機 APP 跳轉用的 Token 或 ID
            return "TID_2026_EXAMPLE_12345";
        }
    }
}



