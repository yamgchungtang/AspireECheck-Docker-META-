using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using NIBankECheck.MyHub;
using Telerik.Windows.Documents.Spreadsheet.Model;

namespace NIBankECheck.Controllers
{
    [ApiController]
    [Route("api/fido")]
    public class FidoWebhookController : ControllerBase
    {
        private readonly IHubContext<FidoHub> _hubContext;

        public FidoWebhookController(IHubContext<FidoHub> hubContext)
        {
            _hubContext = hubContext;
        }

        [HttpPost("callback")]
        public async Task<IActionResult> OnReceiveCallback([FromBody] FidoResult result, CancellationToken ct = default)
        {
            // 1. 驗證內政部傳來的結果 (result.Signature 等)
            // 2. 根據 TransactionId 找到對應的網頁客戶端並發送通知
            await _hubContext.Clients.Group(result.TransactionId)
                             .SendAsync("ReceiveSignStatus", "Success", ct);

            return Ok();
        }
    }


    public class FidoResult
    {
        // 這是對應你當初產生的 TransactionId (或是內政部回傳的序列號)
        public string TransactionId { get; set; } = string.Empty;

        // 簽署的結果狀態碼 (例如 "0" 代表成功)
        public string ReturnCode { get; set; } = string.Empty;

        // 簽署後的 Base64 簽章字串 (JWS 格式或是 PKCS#7)
        public string? Signature { get; set; }

        // 用戶的身分識別碼 (雜湊後的值，非身分證字號明文)
        public string? HashedId { get; set; }

        // 錯誤訊息 (如果簽署失敗)
        public string? Message { get; set; }
    }
}
