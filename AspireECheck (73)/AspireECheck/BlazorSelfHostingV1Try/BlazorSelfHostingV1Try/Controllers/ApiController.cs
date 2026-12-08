using BlazorSelfHostingV1Try.Models;
using Microsoft.AspNetCore.Mvc;
using NIECheckCommon.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Telerik.Windows.Documents.Fixed.Model.Editing.Lists;
using static QRCoder.PayloadGenerator;

namespace BlazorSelfHostingV1Try.Controllers
{
    [Route("/api/[controller]/[action]")]
    [Produces("application/json")]
    [ApiController]
    public class PlugInController : ControllerBase
    {
        private MessageItemService _messageItemService;

        public PlugInController(MessageItemService messageItemService)
        {
            _messageItemService = messageItemService;
        }

        [HttpGet]
        public IActionResult Get()
        {
            var data = new { Message = "Hello from Web API!", Timestamp = DateTime.UtcNow };
            return Ok(data);
        }

        [HttpGet("{id}")]
        public IActionResult GetById(int id)
        {
            return Ok(new { Id = id, Name = $"Item {id}" });
        }

        [HttpPost]
        public async Task<ActionResult<SignedDataResponseMsg7_3>> EnqueryPayee(UnsignedDataPayload7_3 payload)
        {
            SignedDataResponseMsg7_3 signedDataResponseMsg7_3 = new SignedDataResponseMsg7_3();

            var existingItems = MessageItemService.Data.Where(x => x.payeeBkCod == payload.payeeBkCod &&
                           x.payeeAcctInfo == payload.payeeAcctInfo &&
                           x.payeeNo == payload.payeeNo &&
                           x.payeeIdNo == payload.payeeIdNo).ToList();

            if (existingItems.Count > 0)
            {
                MessageItemService.Data.Add(new MessageItem
                {
                    payeeBkCod = payload!.payeeBkCod,
                    payeeAcctInfo = payload.payeeAcctInfo,
                    payeeNo = payload.payeeNo,
                    payeeIdNo = payload.payeeIdNo,
                    receivedAt = DateTimeOffset.Now,
                    rCode = existingItems[0].rCode,
                    rCodeDesc = existingItems[0].rCodeDesc,
                    holderName = existingItems[0].holderName
                });

                // ← 資料新增後，通知所有訂閱的 Blazor 元件
                MessageItemService.NotifyDataChanged();
            }

            return Ok(signedDataResponseMsg7_3);
        }
    }

    public class MessageItem : UnsignedDataPayload7_3
    {
        public DateTimeOffset receivedAt { get; set; }
        [Display(Name = "帳號戶名")]
        public string holderName { get; set; } = string.Empty;

        /// <summary>回應代碼</summary>
        [Display(Name = "回應代碼")]
        public string rCode { get; set; } = string.Empty;

        /// <summary>回應代碼說明</summary>
        [Display(Name = "回應代碼說明")]
        public string rCodeDesc { get; set; } = string.Empty;
    }

    public class MessageItemService
    {
        public static List<MessageItem> Data { get; set; } = new List<MessageItem>();

        // ← 靜態事件：API Controller 觸發，所有 Index.razor 實例都會收到
        public static event Action? OnDataChanged;

        // ← 觸發通知的靜態方法
        public static void NotifyDataChanged() => OnDataChanged?.Invoke();

        public void LoadSampleData()
        {
            if (Data.Any()) return; // ← 防止重複載入範例資料

            Data.Add(new MessageItem
            {
                payeeBkCod = "0040071", payeeAcctInfo = "0123456789",
                payeeNo = "04", payeeIdNo = "6788",
                receivedAt = DateTimeOffset.Now.AddHours(-2),
                holderName = "王小明", rCode = "0000", rCodeDesc = "成功"
            });
            Data.Add(new MessageItem
            {
                payeeBkCod = "0040072", payeeAcctInfo = "0987654321",
                payeeNo = "04", payeeIdNo = "7890",
                receivedAt = DateTimeOffset.Now.AddHours(-1).AddMinutes(-30),
                holderName = "李小花", rCode = "0000", rCodeDesc = "成功"
            });
            Data.Add(new MessageItem
            {
                payeeBkCod = "0040073", payeeAcctInfo = "0111111111",
                payeeNo = "03", payeeIdNo = "陳大文",
                receivedAt = DateTimeOffset.Now.AddHours(-1),
                holderName = "陳大衛", rCode = "0000", rCodeDesc = "成功"
            });
            Data.Add(new MessageItem
            {
                payeeBkCod = "0040074", payeeAcctInfo = "0222222222",
                payeeNo = "02", payeeIdNo = "0918623192",
                receivedAt = DateTimeOffset.Now.AddMinutes(-45),
                holderName = "黃美麗", rCode = "0131", rCodeDesc = "訊息格式無效"
            });
            Data.Add(new MessageItem
            {
                payeeBkCod = "0040075", payeeAcctInfo = "0333333333",
                payeeNo = "01", payeeIdNo = "22006160",
                receivedAt = DateTimeOffset.Now.AddMinutes(-30),
                holderName = "劉建文", rCode = "0000", rCodeDesc = "成功"
            });
            Data.Add(new MessageItem
            {
                payeeBkCod = "0040076", payeeAcctInfo = "0444444444",
                payeeNo = "03", payeeIdNo = "楊晴東",
                receivedAt = DateTimeOffset.Now.AddMinutes(-15),
                holderName = "楊晴東", rCode = "0000", rCodeDesc = "成功"
            });
        }
    }
}