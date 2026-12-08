using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIECheckCommon.Models;
using NIGateV3._1.Common;
using NIGateV3._1.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace NIECheck
{
    /// <summary>
    /// 提供用於管理資料庫中銀行資訊記錄的 API 端點。
    /// </summary>
    /// <remarks>This controller allows clients to perform CRUD operations on bank information records. It
    /// includes endpoints for retrieving all records, retrieving a specific record by ID or code, creating new records,
    /// updating existing records, and deleting records.</remarks>
    [Route("/api/[controller]/[action]")]
    //[Route("api/[controller]")]
    [ApiController]
    public class SignedDataMsgDBsController : NIController //: ControllerBase
    {
        private readonly Identity_DbContext _context;

        public SignedDataMsgDBsController(Identity_DbContext context)
        {
            _context = context;
        }

        // GET: api/BankInfoDBs
        [HttpGet]
        public async Task<ActionResult<IEnumerable<SignedDataMsgDB>>> GetSignedDataMsgDBs(CancellationToken ct = default)
        {
            return await _context.SignedDataMsgDBs.ToListAsync(ct);
        }

        // GET: api/BankInfoDBs/5
        [HttpGet("{id}")]
        public async Task<ActionResult<SignedDataMsgDB>> GetSignedDataMsgDB(long id, CancellationToken ct = default)
        {
            var SignedDataMsgDB = await _context.SignedDataMsgDBs.FindAsync(new object[] { id }, ct);

            if (SignedDataMsgDB == null)
            {
                return NotFound();
            }

            return SignedDataMsgDB;
        }

        // PUT: api/BankInfoDBs/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        public async Task<IActionResult> PutSignedDataMsgDB(long id, SignedDataMsgDB signedDataMsgDB, CancellationToken ct = default)
        {
            if (id != signedDataMsgDB.Id)
            {
                return BadRequest();
            }

            _context.Entry(signedDataMsgDB).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!SignedDataMsgDBExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return NoContent();
        }

        // POST: api/BankInfoDBs
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<BankInfoDB>> PostSignedDataMsgDB(SignedDataMsgDB signedDataMsgDB, CancellationToken ct = default)
        {
            _context.SignedDataMsgDBs.Add(signedDataMsgDB);
            await _context.SaveChangesAsync(ct);

            return CreatedAtAction("GetSignedDataMsgDB", new { id = signedDataMsgDB.Id }, signedDataMsgDB);
        }

        // DELETE: api/BankInfoDBs/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteBankInfoDB(long id, CancellationToken ct = default)
        {
            var signedDataMsgDB = await _context.SignedDataMsgDBs.FindAsync(new object[] { id }, ct);
            if (signedDataMsgDB == null)
            {
                return NotFound();
            }

            _context.SignedDataMsgDBs.Remove(signedDataMsgDB);
            await _context.SaveChangesAsync(ct);

            return NoContent();
        }


        /// <summary>
        /// 根據多項選擇性條件查詢簽署資料訊息。
        /// </summary>
        /// <param name="queryParams">包含查詢參數（如日期範圍、ID 等）的物件。</param>
        /// <returns>篩選後的 <see cref="SignedDataMsgDB"/> 記錄清單。</returns>
        [HttpPost]
        public async Task<ActionResult<List<SignedDataMsgDB>>> QuerySignedDataMsgDB(SignedDataMsgDBQuery queryParams, CancellationToken ct = default)
        {
            try
            {
                var query = _context.SignedDataMsgDBs.AsQueryable();

                // 請求時間範圍篩選
                if (queryParams.RequestDateTimeBegin != null)
                    query = query.Where(c => c.RequestDateTime >= queryParams.RequestDateTimeBegin);

                if (queryParams.RequestDateTimeEnd != null)
                    query = query.Where(c => c.RequestDateTime <= queryParams.RequestDateTimeEnd);

                // 回覆時間範圍篩選
                if (queryParams.ReplyDateTimeBegin != null)
                    query = query.Where(c => c.ReplyDateTime >= queryParams.ReplyDateTimeBegin);

                if (queryParams.ReplyDateTimeEnd != null)
                    query = query.Where(c => c.ReplyDateTime <= queryParams.ReplyDateTimeEnd);

                // 來源與目的端 ID 篩選
                if (!string.IsNullOrEmpty(queryParams.sourceID))
                    query = query.Where(c => c.sourceID.StartsWith(queryParams.sourceID));

                if (!string.IsNullOrEmpty(queryParams.destID))
                    query = query.Where(c => c.destID.StartsWith(queryParams.destID));

                // 訊息代碼與交易序號篩選
                if (!string.IsNullOrEmpty(queryParams.msgCode))
                    query = query.Where(c => c.msgCode.Contains(queryParams.msgCode));

                if (!string.IsNullOrEmpty(queryParams.txNo))
                    query = query.Where(c => c.txNo == queryParams.txNo);

                // 傳送的交易篩選
                if (!string.IsNullOrEmpty(queryParams.msgJsonRequest))
                    query = query.Where(c => c.msgJsonRequest.Contains(queryParams.msgJsonRequest));

                // 回覆的交易篩選
                if (!string.IsNullOrEmpty(queryParams.msgJsonReply))
                    query = query.Where(c => c.msgJsonReply.Contains(queryParams.msgJsonReply));

                var results = await query.ToListAsync(ct);
                return Ok(results);
            }
            catch (Exception)
            {
                return BadRequest("處理查詢時發生錯誤。");
            }
        }


        private bool SignedDataMsgDBExists(long id)
        {
            return _context.SignedDataMsgDBs.Any(e => e.Id == id);
        }
    }
}
