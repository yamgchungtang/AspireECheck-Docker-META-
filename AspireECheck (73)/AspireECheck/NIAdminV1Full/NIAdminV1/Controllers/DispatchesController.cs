using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIAdminV1.Common;
using NIAdminV1.Identity;
using NIAdminV1.Identity.MegaModels;
using Telerik.SvgIcons;

namespace NIAdminV1.Controllers
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class DispatchesController : NIController
    {
        private readonly MegaContext _context;

        public DispatchesController(MegaContext context)
        {
            _context = context;
        }

        /// <summary>
        /// 取得所有 Dispatch 記錄。
        /// </summary>
        /// <returns>返回 Dispatch 列表。</returns>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<DispatchDto>>> GetDispatches()
        {
            try
            {
                List<DispatchDto> outList = new();
                var all = await _context.Dispatches.AsNoTracking().ToListAsync();
                foreach (var item in all)
                {
                    DispatchDto newOne = new();
                    ObjectCloner.DuckCopyDeep(newOne, item);
                    outList.Add(newOne);
                }
                return Ok(outList);
            }
            catch
            {
                return NotFound();
            }
        }

        /// <summary>
        /// 依 ID 取得特定的 Dispatch 記錄。
        /// </summary>
        /// <param name="id">Dispatch ID</param>
        /// <returns>返回 Dispatch 物件，若不存在則回傳 404。</returns>
        [HttpGet("{id}")]
        public async Task<ActionResult<DispatchDto>> GetDispatch(int id)
        {
            var dispatch = await _context.Dispatches.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);

            if (dispatch == null)
                return NotFound();
            DispatchDto newOne = new();
            ObjectCloner.DuckCopyDeep(newOne, dispatch);

            return Ok(newOne);


        }
        [HttpGet]
        public async Task<ActionResult<DispatchDtoQuery>> InitialQuery()
        {
            return new DispatchDtoQuery();
        }

        [HttpPost]
        public async Task<ActionResult<List<DispatchDto>>> QueryDispatch(DispatchDtoQuery inData)
        {
            try
            {
                var dispatch = new List<Dispatch>();

                var query = _context.Dispatches.Where(e => 1 == 1);

                //inData.Id = int.MinValue;

                QueryFilter<DispatchDtoQuery, Dispatch>(inData, ref query);
                dispatch = await query.ToListAsync();

                List<DispatchDto> outList = new();

                foreach (var item in dispatch)
                {
                    DispatchDto newOne = new();
                    ObjectCloner.DuckCopyDeep(newOne, item);
                    outList.Add(newOne);
                }
                return Ok(outList);
            }
            catch (Exception e)
            {
                return NotFound();
            }
        }

        /// <summary>
        /// 更新現有的 Dispatch 記錄。
        /// </summary>
        /// <param name="id">Dispatch ID</param>
        /// <param name="dispatchDto">包含更新資料的 DTO</param>
        /// <returns>成功則回傳 NoContent，否則回傳錯誤訊息。</returns>
        [HttpPut("{id}")]
        public async Task<IActionResult> PutDispatch(int id, DispatchDto dispatchDto)
        {
            if (id != dispatchDto.Id)
                return BadRequest("URL 中的 ID 與傳入的 ID 不符。");

            var dispatch = await _context.Dispatches.FindAsync(id);
            if (dispatch == null)
                return NotFound();

            // 只更新允許的屬性
            dispatch.Object = dispatchDto.Object;
            dispatch.Node = dispatchDto.Node;
            dispatch.Cn = dispatchDto.Cn;
            dispatch.Ou = dispatchDto.Ou;
            dispatch.Description = dispatchDto.Description;

            try
            {
                await _context.SaveChangesAsync();
                return Ok();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!DispatchExists(id))
                    return NotFound();
                throw;
            }

            return Ok();
        }

        /// <summary>
        /// 建立新的 Dispatch 記錄。
        /// </summary>
        /// <param name="dispatchDto">包含新 Dispatch 資料的 DTO</param>
        /// <returns>返回已建立的 Dispatch 記錄。</returns>
        [HttpPost]
        public async Task<ActionResult<DispatchDto>> PostDispatch(DispatchDto dispatchDto)
        {
            try
            {
                var dispatch = new Dispatch
                {
                    Object = dispatchDto.Object,
                    Node = dispatchDto.Node,
                    Cn = dispatchDto.Cn,
                    Ou = dispatchDto.Ou,
                    Description = dispatchDto.Description
                };

                _context.Dispatches.Add(dispatch);
                await _context.SaveChangesAsync();

                return Ok(CreatedAtAction(nameof(GetDispatch), new { id = dispatch.Id }, dispatch).Value);
            }
            catch (Exception e)
            {
                return BadRequest();
            }
        }

        /// <summary>
        /// 刪除指定 ID 的 Dispatch 記錄。
        /// </summary>
        /// <param name="id">Dispatch ID</param>
        /// <returns>成功則回傳 NoContent，若不存在則回傳 404。</returns>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteDispatch(int id)
        {
            try
            {
                var dispatch = await _context.Dispatches.FindAsync(id);
                if (dispatch == null)
                    return NotFound();

                _context.Dispatches.Remove(dispatch);
                await _context.SaveChangesAsync();

                return Ok();
            }
            catch (Exception e)
            {
                return BadRequest();
            }
        }

        /// <summary>
        /// 檢查 Dispatch 是否存在。
        /// </summary>
        private bool DispatchExists(int id)
        {
            return _context.Dispatches.Any(e => e.Id == id);
        }


        private Dictionary<string, string> ExtractBranchesFromDictionary(string xml)
        {
            var doc = XDocument.Parse(xml);
            var dictionary = new Dictionary<string, string>();

            var rule = doc.Root.Element("rule");
            foreach (var branch in rule.Elements())
            {
                string qualifier = branch.Element("Qualifier")?.Value.Trim() ?? "";
                string target = branch.Element("Target")?.Value.Trim() ?? "";
                dictionary[qualifier] = target;
            }

            // Output the dictionary
            foreach (var pair in dictionary)
            {
                Console.WriteLine($"Qualifier: '{pair.Key}', Target: '{pair.Value}'");
            }
            return dictionary;
        }
    }

    

    ///// <summary>
    ///// Dispatch 的 Data Transfer Object (DTO)，防止過度提交。
    ///// </summary>
    //public class DispatchDto
    //{
    //    public int Id { get; set; }
    //    public string Object { get; set; }
    //    public string Node { get; set; }
    //    public string Cn { get; set; }
    //    public string Ou { get; set; }
    //    public string Description { get; set; }
    //}
}
