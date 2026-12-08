using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIECheckCommon.Common;
using NIECheckCommon.Models;
using NIECheckCommon.Models.ECheckModels;
using NIGateV3._1.Identity;
using System.Text;

namespace NIBankECheck.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class InProofsController : ControllerBase
    {
        private readonly Identity_DbContext _context;
        private readonly IMapper _mapper;

        public InProofsController(Identity_DbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        /// <summary>
        /// 建立單據憑證
        /// </summary>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(ProofResponseDTO))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<ProofResponseDTO>> CreateProof([FromBody] ProofDTO proofDTO, CancellationToken ct = default)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                // ✅ DTO → DB Model (透過 AutoMapper)
                var proofDB = proofDTO.toDB(); // _mapper.Map<ProofDB>(proofDTO);

                // ✅ 儲存到資料庫
                _context.ProofDBs.Add(proofDB);
                await _context.SaveChangesAsync(ct);

                // ✅ DB Model → DTO (回傳給前端)
                var resultDTO = _mapper.Map<ProofDTO>(proofDB);

                return CreatedAtAction(
                    nameof(GetProof),
                    new { id = proofDB.Id },
                    new ProofResponseDTO
                    {
                        Success = true,
                        Code = "0000",
                        Message = "單據建立成功",
                        Data = resultDTO
                    });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ProofResponseDTO
                {
                    Success = false,
                    Code = "0500",
                    Message = $"系統錯誤: {ex.Message}"
                });
            }
        }


        /// <summary>
        /// 查詢單據憑證
        /// </summary>
        [HttpGet("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ProofDTO))]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ProofDTO>> GetProof(long id, CancellationToken ct = default)
        {
            // ✅ 從資料庫查詢
            //var proofDB = await _context.ProofDBs.FindAsync(id, ct);
            var proofDB = await _context.ProofDBs.Include(x => x.listAttachFiles).FirstOrDefaultAsync(x => x.Id == id, ct);

            if (proofDB == null)
                return NotFound(new { error = $"找不到 Id={id} 的單據" });

            // ✅ DB Model → DTO (透過 AutoMapper)
            var proofDTO = proofDB.toDTO(); // _mapper.Map<ProofDTO>(proofDB);

            return Ok(proofDTO);
        }

        /// <summary>
        /// 查詢所有單據憑證
        /// </summary>
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<ProofDTO>))]
        public async Task<ActionResult<List<ProofDTO>>> GetProofs(CancellationToken ct = default)
        {
            // ✅ 從資料庫查詢
            var proofsDB = await _context.ProofDBs.Include(x => x.listAttachFiles)
               .ToListAsync(ct);

            // ✅ 批量轉換 DB Model → DTO
            var proofsDTO = _mapper.Map<List<ProofDTO>>(proofsDB);

            return Ok(proofsDTO);
        }

        /// <summary>
        /// 更新單據憑證
        /// </summary>
        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateProof(long id, [FromBody] ProofDTO proofDTO, CancellationToken ct = default)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);
            ProofDB incoming = proofDTO.toDB();
            return await UpdateProofDB(id, incoming);
        }

        [HttpPut]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateProofDB(long id, [FromBody] ProofDB incoming, CancellationToken ct = default)
        {
          
            if (id != incoming.Id) return BadRequest();
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var existing = await _context.ProofDBs
                .Include(x => x.listAttachFiles)
                .FirstOrDefaultAsync(x => x.Id == id, ct);

            if (existing == null) return NotFound();

            _context.Entry(existing).CurrentValues.SetValues(incoming);

          
            // 確保 incoming 的 list 屬性不是 null（視需求可改為清空 existing）
            incoming.listAttachFiles ??= new List<ProofAttachFileDB>();
            
            // 同步子集合（使用 extension helper）
            CollectionSyncHelper.SyncChildCollections(_context, existing, incoming, "list");
            try
            {
                await _context.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ProofDBExists(id)) return NotFound();
                throw;
            }

            return NoContent();
        }

        /// <summary>
        /// 檢查指定 ID 的銀行資訊記錄是否存在
        /// </summary>
        /// <param name="id">銀行資訊記錄 ID</param>
        /// <returns>存在回傳 true，否則回傳 false</returns>
        private bool ProofDBExists(long id)
        {
            return _context.ProofDBs.Any(e => e.Id == id);
        }
    }
}
