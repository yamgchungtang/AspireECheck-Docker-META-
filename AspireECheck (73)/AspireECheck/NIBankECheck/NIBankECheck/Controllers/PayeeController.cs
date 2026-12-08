using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NIBankECheck.Common;
using NIECheckCommon.Models.ECheckModels;
using NIGateV3._1.Common;

namespace NIBankECheck.Controllers
{
    /// <summary>
    /// 收款人參考資訊控制器：負責處理收款人資料的自動補全、頻率統計與快速查詢。
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class PayeeController : NIController
    {
        private readonly IPayeeService _payeeService;

        // 透過建構子注入業務邏輯服務 (Dependency Injection)
        public PayeeController(IPayeeService payeeService) => _payeeService = payeeService;

        /// <summary>
        /// 新增或更新收款人參考資料。
        /// 若資料已存在，則自動增加引用計數 (refCount) 並更新最後使用時間。
        /// </summary>
        /// <param name="payee">收款人實體資料</param>
        /// <returns>回傳 201 Created 並在 Header 指向該資源的 URL</returns>
        [HttpPost("add")]
        public async Task<ActionResult<PayeeReference>> Add([FromBody] PayeeReference payee, CancellationToken ct = default)
        {
            // 呼叫服務層進行 Upsert (Update or Insert) 邏輯，確保資料不重複
            var result = await _payeeService.UpsertPayeeAsync(payee);

            // 遵循 REST 規範：回傳 Created 狀態，並動態生成查詢該筆資料的 Location 路徑
            var re = CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
            return re;//Ok(re);/*CreatedAtAction(nameof(GetById), new { id = result.Id }, result);*/
        }

        /// <summary>
        /// 獲取「最可能」的收款人候選清單（推薦系統）。
        /// 根據付款帳號與銀行代碼，篩選出使用頻率最高且最近使用的前 10 筆資料。
        /// </summary>
        /// <param name="acct">付款人帳號 (drwrAcctNo)</param>
        /// <param name="bank">付款銀行代號 (payingBkCod)</param>
        /// <param name="name">選擇性參數：收款人名稱前綴（用於前端 Autocomplete 聯想查詢）</param>
        /// <returns>符合條件的收款人清單</returns>
        [HttpGet("candidates")]
        public async Task<ActionResult<IEnumerable<PayeeReference>>> GetSuggestions(
            [FromQuery] string acct, [FromQuery] string? bank=null, [FromQuery] string? name = null, CancellationToken ct = default)
        {
            // 內部邏輯應包含 AsNoTracking() 以提升查詢效能
            var results = await _payeeService.GetCandidatesAsync(acct, bank, name);
            return Ok(results);
        }

        /// <summary>
        /// 根據 ID 查詢特定收款人詳細資訊。
        /// 此方法為 CreatedAtAction 的目標路由。
        /// </summary>
        /// <param name="id">資料庫主鍵 ID</param>
        /// <returns>收款人詳細實體</returns>
        [HttpGet("{id:int}", Name = nameof(GetById))] // 使用 :int 強型別約束，並定義路由名稱
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<PayeeReference>> GetById(int id, CancellationToken ct = default)
        {
            var payee = await _payeeService.GetByIdAsync(id);

            if (payee == null)
            {
                // 若找不到資料，回傳 404 訊息，符合 Web API 除錯慣例
                return NotFound($"找不到識別碼為 {id} 的收款人。");
            }

            return Ok(payee);
        }
    }
}