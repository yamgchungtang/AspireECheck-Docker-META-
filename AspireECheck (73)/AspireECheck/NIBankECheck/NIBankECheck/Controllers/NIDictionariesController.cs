using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Microsoft.EntityFrameworkCore.Storage;
using Newtonsoft.Json.Linq;
using NIGateV3._1.Common;
using NIGateV3._1.Identity;
using NIGateV3._1.Identity.Models;
using NIGateV3._1.OutputModels;
using NuGet.Protocol.Plugins;
using StackExchange.Redis;
using IDatabase = StackExchange.Redis.IDatabase;

namespace NIGateV3._1.Controllers
{
    /// <summary>
    /// NIDictionary 字典管理 API Controller
    /// 提供資料庫與 Redis 快取的雙層儲存管理，包含 Hash、Set、Configuration 操作。
    /// </summary>
    /// <remarks>
    /// <para><strong>主要功能分類：</strong></para>
    /// <list type="number">
    ///   <item><description><strong>基本 CRUD：</strong>字典資料的增刪改查（私有方法，供內部使用）</description></item>
    ///   <item><description><strong>Hash 操作：</strong>HSET, HGET, HDEL, HGETKeys, HLoad（Redis Hash + DB）</description></item>
    ///   <item><description><strong>Set 操作：</strong>SADD, SMEMBERS, SCARD, SREM, SPOP, SCombine（Redis Set + DB）</description></item>
    ///   <item><description><strong>Configuration 管理：</strong>LoadAppSettings, GetAppSettings, WriteAppSettings（appsettings.json 同步）</description></item>
    /// </list>
    /// <para><strong>技術特點：</strong></para>
    /// <list type="bullet">
    ///   <item>✅ 雙層儲存架構（DB + Redis）</item>
    ///   <item>✅ 使用 INIDictionaryService 和 IRedisHelper 封裝</item>
    ///   <item>✅ 支援 Trace 審計記錄（大部分方法）</item>
    ///   <item>✅ 結構化錯誤回應（Result_Model）</item>
    ///   <item>✅ Configuration 檔案同步功能</item>
    /// </list>
    /// <para><strong>資料模型對應：</strong></para>
    /// <code>
    /// Redis Hash: (key, field, value) → NIDictionary: (Volumn, Key, Value)
    /// Redis Set:  (key, members)     → NIDictionary: (Volumn="NISet", Key=SetName, Value=Member)
    /// </code>
    /// </remarks>
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class NIDictionariesController : NIController
    {
        private readonly Identity_DbContext _context;
        private readonly IRedisHelper _Redis;
        private readonly INIDictionaryService _dic;
        private readonly IYTBConfig _config;

        /// <summary>
        /// 初始化 NIDictionariesController 的新實例
        /// </summary>
        /// <param name="context">Entity Framework 資料庫上下文</param>
        /// <param name="redis">Redis 輔助介面</param>
        /// <param name="dic">字典服務介面</param>
        /// <param name="config">設定檔介面</param>
        public NIDictionariesController(Identity_DbContext context, IRedisHelper redis, INIDictionaryService dic, IYTBConfig config)
        {
            _context = context;
            _Redis = redis;
            _dic = dic;
            _config = config;
        }

        #region 基本 CRUD（私有方法）

        /// <summary>
        /// 取得所有字典記錄（私有方法）
        /// </summary>
        /// <returns>字典記錄清單</returns>
        /// <remarks>
        /// GET: api/NIDictionaries/GetNIDictionaries
        /// 
        /// 此方法為私有，僅供內部使用。外部應使用 Hash 或 Set 相關的公開方法。
        /// </remarks>
        [HttpGet]
        private async Task<ActionResult<IEnumerable<NIDictionary>>> GetNIDictionaries(CancellationToken ct = default)
        {
            if (_context.NIDictionaries == null)
            {
                return NotFound(new { error = "NIDictionaries context is null" });
            }
            return await _context.NIDictionaries.ToListAsync(ct);
        }

        /// <summary>
        /// 依 ID 取得單筆字典記錄（私有方法）
        /// </summary>
        /// <param name="id">字典記錄 ID</param>
        /// <returns>字典記錄</returns>
        /// <remarks>GET: api/NIDictionaries/GetNIDictionary/5</remarks>
        [HttpGet("{id}")]
        private async Task<ActionResult<NIDictionary>> GetNIDictionary(long id, CancellationToken ct = default)
        {
            if (_context.NIDictionaries == null)
            {
                return NotFound(new { error = "NIDictionaries context is null" });
            }
            var nIDictionary = await _context.NIDictionaries.FindAsync(id, ct);

            if (nIDictionary == null)
            {
                return NotFound(new { error = "NIDictionary not found", id });
            }

            return nIDictionary;
        }

        /// <summary>
        /// 更新字典記錄（私有方法）
        /// </summary>
        /// <param name="id">字典記錄 ID</param>
        /// <param name="nIDictionary">更新的字典資料</param>
        /// <returns>NoContent 或錯誤回應</returns>
        /// <remarks>PUT: api/NIDictionaries/PutNIDictionary/5</remarks>
        [HttpPut("{id}")]
        private async Task<IActionResult> PutNIDictionary(long id, NIDictionary nIDictionary, CancellationToken ct = default)
        {
            if (id != nIDictionary.Id)
            {
                return BadRequest(new { error = "ID mismatch" });
            }

            _context.Entry(nIDictionary).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!NIDictionaryExists(id))
                {
                    return NotFound(new { error = "NIDictionary not found", id });
                }
                else
                {
                    throw;
                }
            }

            return NoContent();
        }

        /// <summary>
        /// 新增字典記錄（私有方法）
        /// </summary>
        /// <param name="nIDictionary">要新增的字典資料</param>
        /// <returns>建立的字典記錄</returns>
        /// <remarks>POST: api/NIDictionaries/PostNIDictionary</remarks>
        [HttpPost]
        private async Task<ActionResult<NIDictionary>> PostNIDictionary(NIDictionary nIDictionary, CancellationToken ct = default)
        {
            if (_context.NIDictionaries == null)
            {
                return Problem("Entity set 'Identity_DbContext.NIDictionaries' is null.");
            }
            _context.NIDictionaries.Add(nIDictionary);
            await _context.SaveChangesAsync(ct);

            return CreatedAtAction("GetNIDictionary", new { id = nIDictionary.Id }, nIDictionary);
        }

        /// <summary>
        /// 刪除字典記錄（私有方法）
        /// </summary>
        /// <param name="id">要刪除的字典記錄 ID</param>
        /// <returns>NoContent 或錯誤回應</returns>
        /// <remarks>DELETE: api/NIDictionaries/DeleteNIDictionary/5</remarks>
        [HttpDelete("{id}")]
        private async Task<IActionResult> DeleteNIDictionary(long id, CancellationToken ct = default)
        {
            if (_context.NIDictionaries == null)
            {
                return NotFound(new { error = "NIDictionaries context is null" });
            }
            var nIDictionary = await _context.NIDictionaries.FindAsync(id, ct);
            if (nIDictionary == null)
            {
                return NotFound(new { error = "NIDictionary not found", id });
            }

            _context.NIDictionaries.Remove(nIDictionary);
            await _context.SaveChangesAsync(ct);

            return NoContent();
        }

        #endregion

        #region Redis Hash 操作

        /// <summary>
        /// 刪除 Hash 中的指定欄位（HDEL）
        /// </summary>
        /// <param name="key">Hash 鍵（對應 NIDictionary.Volumn）</param>
        /// <param name="field">欄位名稱（對應 NIDictionary.Key）</param>
        /// <returns>操作結果</returns>
        /// <remarks>
        /// GET: api/NIDictionaries/HDEL?key=MyHash&amp;field=MyField
        /// 
        /// <para><strong>操作流程：</strong></para>
        /// <list type="number">
        ///   <item>從資料庫中刪除記錄</item>
        ///   <item>從 Redis 中刪除對應欄位</item>
        /// </list>
        /// <para><strong>錯誤碼：</strong></para>
        /// <list type="bullet">
        ///   <item>0: 成功</item>
        ///   <item>1: NIDictionary 不存在或 DB 更新失敗</item>
        ///   <item>2: 並行鎖定失敗</item>
        ///   <item>3: 操作取消</item>
        ///   <item>9: 系統錯誤</item>
        /// </list>
        /// </remarks>
        [HttpGet]
        [Trace]
        public async Task<Result_Model> HDEL(string key, string field, CancellationToken ct = default)
        {
            Result_Model result = new();

            var nIDictionary = await _context.NIDictionaries.FirstOrDefaultAsync(e => (e.Volumn == key && e.Key == field), ct);
            try
            {
                if (nIDictionary != null)
                {
                    _context.NIDictionaries.Remove(nIDictionary);
                    await _context.SaveChangesAsync(ct);
                    await _Redis.HashDeleteAsync(key, field);
                }
                else
                {
                    result.errorCode = "1";
                    result.message = "NIDictionary 不存在";
                    throw new Exception();
                }
            }
            catch (DbUpdateException)
            {
                result.errorCode = "1";
                result.message = "db update failed";
            }
            catch (DBConcurrencyException)
            {
                result.errorCode = "2";
                result.message = "db locking failed";
            }
            catch (OperationCanceledException)
            {
                result.errorCode = "3";
                result.message = "Operation Cancel";
            }
            catch (Exception)
            {
                if (result.errorCode == "0")
                {
                    result.errorCode = "9";
                    result.message = "系統出錯";
                }
            }
            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;
        }

        /// <summary>
        /// 刪除指定 Volumn 的所有字典項目（HDELKey）
        /// </summary>
        /// <param name="vol">Volumn 名稱</param>
        /// <returns>操作結果</returns>
        /// <remarks>
        /// GET: api/NIDictionaries/HDELKey?vol=MyVolumn
        /// 
        /// 刪除資料庫和 Redis 中所有 Volumn = vol 的記錄。
        /// </remarks>
        [HttpGet]
        [Trace]
        public async Task<Result_Model> HDELKey(string vol, CancellationToken ct = default)
        {
            return await _dic.HDELKey(vol);
        }

        /// <summary>
        /// 刪除所有以指定前綴開頭的 Volumn 字典項目（HDELKeyStartWith）
        /// </summary>
        /// <param name="vol">Volumn 前綴</param>
        /// <returns>操作結果</returns>
        /// <remarks>
        /// GET: api/NIDictionaries/HDELKeyStartWith?vol=MyPrefix
        /// 
        /// 刪除所有 Volumn 以 vol 開頭的記錄（模糊匹配）。
        /// </remarks>
        [HttpGet]
        [Trace]
        public async Task<Result_Model> HDELKeyStartWith(string vol, CancellationToken ct = default)
        {
            return await _dic.HDELKeyStartWith(vol);
        }

        /// <summary>
        /// 列出所有 Volumn 名稱（HGETAllVolumns）
        /// </summary>
        /// <returns>Volumn 名稱清單</returns>
        /// <remarks>
        /// GET: api/NIDictionaries/HGETAllVolumns
        /// 
        /// 回傳資料庫中所有不重複的 Volumn 名稱。
        /// </remarks>
        [HttpGet]
        public List<string> HGETAllVolumns(CancellationToken ct = default)
        {
            return _dic.HGETAllVolumns();
        }

        /// <summary>
        /// 設定 Hash 欄位值（HSET - 新增或更新）
        /// </summary>
        /// <param name="key">Hash 鍵（Volumn）</param>
        /// <param name="field">欄位名稱（Key）</param>
        /// <param name="value">欄位值（Value）</param>
        /// <returns>操作結果</returns>
        /// <remarks>
        /// GET: api/NIDictionaries/HSET?key=MyHash&amp;field=MyField&amp;value=MyValue
        /// 
        /// <para><strong>操作邏輯：</strong></para>
        /// <list type="bullet">
        ///   <item>如果 (key, field) 存在：更新 value</item>
        ///   <item>如果 (key, field) 不存在：新增記錄</item>
        /// </list>
        /// <para>同時更新資料庫和 Redis。</para>
        /// </remarks>
        [HttpGet]
        [Trace]
        public async Task<Result_Model> HSET(string key, string field, string value, CancellationToken ct = default)
        {
            Result_Model result = await _dic.HSET(key, field, value);
            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;
        }

        /// <summary>
        /// 設定 Hash 欄位值（HSETNX - 僅新增，不更新）
        /// </summary>
        /// <param name="key">Hash 鍵（Volumn）</param>
        /// <param name="field">欄位名稱（Key）</param>
        /// <param name="value">欄位值（Value）</param>
        /// <returns>操作結果</returns>
        /// <remarks>
        /// GET: api/NIDictionaries/HSETNX?key=MyHash&amp;field=MyField&amp;value=MyValue
        /// 
        /// <para><strong>與 HSET 的差異：</strong></para>
        /// <list type="bullet">
        ///   <item>如果 (key, field) 已存在：<strong>不做任何操作</strong></item>
        ///   <item>如果 (key, field) 不存在：新增記錄</item>
        /// </list>
        /// </remarks>
        [HttpGet]
        [Trace]
        public async Task<Result_Model> HSETNX(string key, string field, string value, CancellationToken ct = default)
        {
            Result_Model result = await _dic.HSETNX(key, field, value);
            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;
        }

        /// <summary>
        /// 取得 Hash 欄位值（HGET）
        /// </summary>
        /// <param name="key">Hash 鍵（Volumn）</param>
        /// <param name="field">欄位名稱（Key）</param>
        /// <returns>欄位值或 null</returns>
        /// <remarks>
        /// GET: api/NIDictionaries/HGET?key=MyHash&amp;field=MyField
        /// 
        /// <para>從 Redis 快取或資料庫中取得指定欄位的值。</para>
        /// <para>如果欄位不存在，回傳 null。</para>
        /// </remarks>
        [HttpGet]
        public async Task<string?> HGET(string key, string field, CancellationToken ct = default)
        {
            return await _dic.HGET(key, field);
        }

        /// <summary>
        /// 取得 Hash 的所有欄位名稱（HGETKeys）
        /// </summary>
        /// <param name="key">Hash 鍵（Volumn）</param>
        /// <returns>欄位名稱清單</returns>
        /// <remarks>
        /// GET: api/NIDictionaries/HGETKeys?key=MyHash
        /// 
        /// 回傳指定 Volumn 下所有的 Key（欄位名稱）。
        /// </remarks>
        [HttpGet]
        public async Task<List<string>> HGETKeys(string key, CancellationToken ct = default)
        {
            return await _dic.HGETKeys(key);
        }

        /// <summary>
        /// 將整個字典從資料庫載入到 Redis（HLoad）
        /// </summary>
        /// <returns>操作結果</returns>
        /// <remarks>
        /// GET: api/NIDictionaries/HLoad
        /// 
        /// <para><strong>載入邏輯：</strong></para>
        /// <list type="number">
        ///   <item>讀取資料庫中所有 NIDictionary 記錄</item>
        ///   <item>根據 Volumn 類型決定載入方式：</item>
        ///   <list type="bullet">
        ///     <item>Volumn = "NISet"：使用 SADD 載入到 Redis Set</item>
        ///     <item>其他 Volumn：使用 HashSet 載入到 Redis Hash</item>
        ///   </list>
        /// </list>
        /// <para>⚠️ 此操作會覆蓋 Redis 中現有的資料。</para>
        /// </remarks>
        [HttpGet]
        [Trace]
        public async Task<Result_Model> HLoad(CancellationToken ct = default)
        {
            Result_Model result = new();
            try
            {
                var query = _context.NIDictionaries.ToList();
                foreach (var item in query)
                {
                    if (item.Volumn == "NISet")
                    {
                        _Redis.SADD(item.Key, item.Value);
                    }
                    else
                    {
                        await _Redis.HashSetAsync(item.Volumn, item.Key, item.Value);
                    }
                }
            }
            catch (Exception)
            {
                result.errorCode = "9";
                result.message = "系統出錯";
            }
            return result;
        }

        #endregion

        #region Redis Set 操作

        /// <summary>
        /// 向集合添加成員（SADD）
        /// </summary>
        /// <param name="key">集合名稱</param>
        /// <param name="values">要添加的成員清單</param>
        /// <returns>操作結果（包含成功添加的數量）</returns>
        /// <remarks>
        /// GET: api/NIDictionaries/SADD?key=MySet&amp;values=member1&amp;values=member2
        /// 
        /// <para><strong>操作流程：</strong></para>
        /// <list type="number">
        ///   <item>檢查每個成員是否已存在（Volumn="NISet", Key=集合名稱, Value=成員）</item>
        ///   <item>將不存在的成員添加到資料庫</item>
        ///   <item>批次添加到 Redis Set</item>
        /// </list>
        /// <para>回傳訊息包含成功添加的成員數量。</para>
        /// </remarks>
        [HttpPost]
        public async Task<Result_Model> SADD(string key, [FromBody]List<string> values, CancellationToken ct = default)
        {
            Result_Model result = new();
            int nCount0 = values.Count;
            int nCount = 0;
            string strRedis = "";
            foreach (var item in values)
            {
                var nIDictionarys = await _context.NIDictionaries
                    .Where(e => (e.Volumn == "NISet" && e.Key == key && e.Value == item))
                    .ToListAsync(ct);
                
                if (nIDictionarys == null || nIDictionarys.Count == 0)
                {
                    NIDictionary nIDictionary = new NIDictionary()
                    {
                        Volumn = "NISet",
                        Key = key,
                        Value = item
                    };
                    try
                    {
                        _context.NIDictionaries.Add(nIDictionary);
                        strRedis += item + " ";
                        nCount++;
                    }
                    catch (Exception)
                    {
                        result.errorCode = "1";
                        result.message = $"adding new element to a set {key} failed.";
                        return result;
                    }
                }
            }
            await _context.SaveChangesAsync(ct);
            result.errorCode = "0";
            result.message = $"adding new element ({nCount}) out of {nCount0} to set {key}.";
            if (nCount > 0) _Redis.SADD(key, strRedis);
            return result;
        }

        /// <summary>
        /// 取得集合的成員數量（SCARD）
        /// </summary>
        /// <param name="key">集合名稱</param>
        /// <returns>成員數量</returns>
        /// <remarks>
        /// GET: api/NIDictionaries/SCARD?key=MySet
        /// 
        /// 從 Redis 中取得集合的元素總數。
        /// </remarks>
        [HttpGet]
        public long SCARD(string key, CancellationToken ct = default)
        {
            return _Redis.SCARD(key);
        }

        /// <summary>
        /// 取得集合的所有成員（SMEMBERS）
        /// </summary>
        /// <param name="key">集合名稱</param>
        /// <returns>成員清單</returns>
        /// <remarks>
        /// GET: api/NIDictionaries/SMEMBERS?key=MySet
        /// 
        /// 從 Redis 中取得集合的所有元素。
        /// </remarks>
        [HttpGet]
        public List<string> SMEMBERS(string key, CancellationToken ct = default)
        {
            return _Redis.SMEMBERS(key);
        }

        /// <summary>
        /// 判斷成員是否存在於集合中（SISMEMBER）
        /// </summary>
        /// <param name="key">集合名稱</param>
        /// <param name="value">成員值</param>
        /// <returns>true 表示存在，false 表示不存在</returns>
        /// <remarks>
        /// GET: api/NIDictionaries/SISMEMBER?key=MySet&amp;value=member1
        /// 
        /// 檢查指定成員是否在集合中。
        /// </remarks>
        /// 


        //eyJBY3Rpb24iOiJBZGRNb3JlQnlBY2NvdW50Q29kZVBlbmRpbmciLCJQZW5kaW5nSWQiOiIyMzAwMDEyYS03ODM5LTQwN2QtOThkMC05NTMyNjBiMmUyYzciLCJDcmVhdGVUaW1lIjoiMjAyNi0wNS0yMVQxNToxNjozOS42ODg5NTE0KzA4OjAwIiwianNvbiI6IntcImNvZGVcIjpcIjEwMTIyMjU1NVwiLFwibkNvdW50XCI6MTB9IiwiZXJyb3JDb2RlIjoiMCIsIm1lc3NhZ2UiOiLmiJDlip8ifQ==
        [HttpGet]
        public bool SISMEMBER(string key, string value, CancellationToken ct = default)
        {
            //key = "PendingAddMoreByAccountCodePending";
            //value = "eyJBY3Rpb24iOiJBZGRNb3JlQnlBY2NvdW50Q29kZVBlbmRpbmciLCJQZW5kaW5nSWQiOiJiNTIwZDQwMS1iMDdmLTQ2NDItOTdhOC0zYTFjNmJmMDg4YTIiLCJDcmVhdGVUaW1lIjoiMjAyNi0wNS0yMVQxNDo1NDowOC4xMTcyOTkyKzA4OjAwIiwianNvbiI6IntcImNvZGVcIjpcIjEwMTIyMjMzNFwiLFwibkNvdW50XCI6MjB9IiwiZXJyb3JDb2RlIjoiMCIsIm1lc3NhZ2UiOiLmiJDlip8ifQ==";

            var res = _context.NIDictionaries.FirstOrDefault(e => e.Volumn == "NISet" && e.Key == key && e.Value == value);

            var rr = _Redis.SCARD(key);

            var ress =    _Redis.SISMEMBER(key, value);

            return _Redis.SISMEMBER(key, value);
        }

        /// <summary>
        /// 移除集合中的指定成員（SREM）
        /// </summary>
        /// <param name="key">集合名稱</param>
        /// <param name="value">要移除的成員</param>
        /// <returns>操作結果</returns>
        /// <remarks>
        /// GET: api/NIDictionaries/SREM?key=MySet&amp;value=member1
        /// 
        /// <para>同時從資料庫和 Redis 中移除指定成員。</para>
        /// <para>如果成員不存在，回傳錯誤碼 1。</para>
        /// </remarks>
        [HttpGet]
        public Result_Model SREM(string key, string value, CancellationToken ct = default)
        {
            Result_Model result = new();
            try
            {
                var nIDictionary = _context.NIDictionaries
                    .Where(e => e.Volumn == "NISet" && e.Key == key && e.Value == value)
                    .FirstOrDefault();
                
                if (nIDictionary != null)
                {
                    try
                    {
                        _context.NIDictionaries.Remove(nIDictionary);
                        _context.SaveChanges();
                    }
                    catch (Exception)
                    {
                        result.errorCode = "2";
                        result.message = "error in Modify NIDictionary";
                        throw;
                    }

                    _Redis.SREM(key, value);
                }
                else
                {
                    result.errorCode = "1";
                    result.message = "不存在";
                    throw new Exception();
                }
            }
            catch (Exception)
            {
                if (result.errorCode == "0")
                {
                    result.errorCode = "3";
                    result.message = "系統錯誤";
                }
            }

            return result;
        }

        [HttpGet]
        public Result_Model SREMAll(string key, CancellationToken ct = default)
        {
            Result_Model result = new();
            try
            {
                var nIDictionary = _context.NIDictionaries
                    .Where(e => e.Volumn == "NISet" && e.Key == key).ToList();
                  

                if (nIDictionary != null)
                {
                    foreach (var item in nIDictionary)
                    try
                    {
                        _context.NIDictionaries.Remove(item);
                        _context.SaveChanges();
                    }
                    catch (Exception)
                    {
                        result.errorCode = "2";
                        result.message = "error in Modify NIDictionary";
                        throw;
                    }

                    _Redis.SDEL(key);
                }
                else
                {
                    result.errorCode = "1";
                    result.message = "不存在";
                    //throw new Exception();
                }
            }
            catch (Exception)
            {
                if (result.errorCode == "0")
                {
                    result.errorCode = "3";
                    result.message = "系統錯誤";
                }
            }

            return result;
        }



        /// <summary>
        /// 隨機移除並回傳集合中的成員（SPOP）
        /// </summary>
        /// <param name="key">集合名稱</param>
        /// <param name="nCount">要移除的成員數量</param>
        /// <returns>被移除的成員清單</returns>
        /// <remarks>
        /// GET: api/NIDictionaries/SPOP?key=MySet&amp;nCount=3
        /// 
        /// <para>從集合中隨機取出指定數量的成員並移除（類似抽獎功能）。</para>
        /// <para>同時從資料庫和 Redis 中移除。</para>
        /// </remarks>
        [HttpGet]
        public StringList_Result_Model SPOP(string key, int nCount, CancellationToken ct = default)
        {
            StringList_Result_Model result = new();
            try
            {
                var nIDictionary = _context.NIDictionaries
                    .Where(e => e.Volumn == "NISet" && e.Key == key)
                    .Take(nCount);
                
                if (nIDictionary != null && nIDictionary.Any())
                {
                    foreach (var item in nIDictionary)
                    {
                        string value = item.Value;
                        try
                        {
                            _context.NIDictionaries.Remove(item);
                        }
                        catch (Exception)
                        {
                            result.errorCode = "2";
                            result.message = "error in Modify NIDictionary";
                            throw;
                        }
                        _Redis.SREM(key, value);
                        result.strList.Add(value);
                    }
                    _context.SaveChanges();
                }
                else
                {
                    result.errorCode = "1";
                    result.message = "不存在";
                    throw new Exception();
                }
            }
            catch (Exception)
            {
                if (result.errorCode == "0")
                {
                    result.errorCode = "3";
                    result.message = "系統錯誤";
                }
            }
            return result;
        }

        /// <summary>
        /// 計算兩個集合的聯集、交集或差集（SCombine）
        /// </summary>
        /// <param name="nMode">操作模式：0=聯集, 1=交集, 2=差集</param>
        /// <param name="key1">第一個集合名稱</param>
        /// <param name="key2">第二個集合名稱</param>
        /// <returns>計算結果的成員清單</returns>
        /// <remarks>
        /// GET: api/NIDictionaries/SCombine?nMode=0&amp;key1=Set1&amp;key2=Set2
        /// 
        /// <para><strong>操作模式：</strong></para>
        /// <list type="bullet">
        ///   <item><strong>0 (Union):</strong> 回傳兩個集合的聯集</item>
        ///   <item><strong>1 (Intersect):</strong> 回傳兩個集合的交集</item>
        ///   <item><strong>2 (Difference):</strong> 回傳第一個集合減去第二個集合的差集</item>
        /// </list>
        /// </remarks>
        [HttpGet]
        public StringList_Result_Model SCombine(int nMode, string key1, string key2, CancellationToken ct = default)
        {
            StringList_Result_Model result = new();
            List<string> combinedList;
            
            switch (nMode)
            {
                case 0:
                    combinedList = _Redis.SetCombine(SetOperation.Union, key1, key2);
                    result.strList = combinedList;
                    break;
                case 1:
                    combinedList = _Redis.SetCombine(SetOperation.Intersect, key1, key2);
                    result.strList = combinedList;
                    break;
                case 2:
                    combinedList = _Redis.SetCombine(SetOperation.Difference, key1, key2);
                    result.strList = combinedList;
                    break;
                default:
                    result.errorCode = "1";
                    result.message = "Invalid mode. Use 0 (Union), 1 (Intersect), or 2 (Difference)";
                    break;
            }

            return result;
        }

        /// <summary>
        /// 移動成員從一個集合到另一個集合（SetMove）
        /// </summary>
        /// <param name="key1">來源集合名稱</param>
        /// <param name="key2">目標集合名稱</param>
        /// <param name="value">要移動的成員</param>
        /// <returns>true 表示成功，false 表示失敗</returns>
        /// <remarks>
        /// GET: api/NIDictionaries/SetMove?key1=SourceSet&amp;key2=TargetSet&amp;value=member1
        /// 
        /// <para><strong>操作流程：</strong></para>
        /// <list type="number">
        ///   <item>從來源集合移除成員（SREM）</item>
        ///   <item>將成員添加到目標集合（SADD）</item>
        /// </list>
        /// </remarks>
        [HttpGet]
        public bool SetMove(string key1, string key2, string value, CancellationToken ct = default)
        {
            var r1 = SREM(key1, value);
            if (r1.errorCode == "0")
            {
                var r2 = SADD(key2, new List<string>() { value }).Result;
                return r2.errorCode == "0";
            }
            return false;
        }

        #endregion

        #region Configuration 管理

        /// <summary>
        /// 將 appsettings.json 設定檔載入到 Redis（LoadAppSettings）
        /// </summary>
        /// <returns>操作結果</returns>
        /// <remarks>
        /// GET: api/NIDictionaries/LoadAppSettings
        /// 
        /// <para><strong>載入邏輯：</strong></para>
        /// <list type="number">
        ///   <item>讀取 appsettings.json 檔案</item>
        ///   <item>根節點的設定存入 Volumn = "$root$"</item>
        ///   <item>各區段的設定存入 Volumn = "$section$" + 區段名稱</item>
        ///   <item>使用 HSET 方法同時更新 DB 和 Redis</item>
        /// </list>
        /// <para><strong>⚠️ 注意：</strong>只載入有值的設定項目（value != null）。</para>
        /// </remarks>
        [HttpGet]
        [Trace]
        public async Task<Result_Model> LoadAppSettings(CancellationToken ct = default)
        {
            Result_Model result = new();

            var builder = new ConfigurationBuilder()
               .SetBasePath(Directory.GetCurrentDirectory())
               .AddJsonFile("appsettings.json");
            var config = builder.Build();
            var list = config.AsEnumerable();
            
            foreach (var item in list)
            {
                var key = item.Key;
                var value = item.Value;
                if (value != null)
                {
                    if (!key.Contains(':'))
                    {
                        result = await HSET("$root$", key, value);
                    }
                }
            }
            
            var sections = config.GetChildren();
            foreach (var section in sections)
            {
                var pairs = section.AsEnumerable(true);
                foreach (var pair in pairs)
                {
                    var key = pair.Key;
                    var value = pair.Value;
                    result = await HSET("$section$" + section.Key, key, value ?? "");
                    if (result.errorCode != "0")
                    {
                        SaveTrace(int.Parse(result.errorCode), result.message);
                        return result;
                    }
                }
            }
            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;
        }

        /// <summary>
        /// 取得資料庫中的設定（JSON 格式）（GetAppSettings）
        /// </summary>
        /// <returns>JSON 格式的設定字串</returns>
        /// <remarks>
        /// GET: api/NIDictionaries/GetAppSettings
        /// 
        /// 從資料庫中讀取所有設定並組合成 appsettings.json 格式的 JSON 字串。
        /// 可用於預覽或寫入 appsettings.json 檔案。
        /// </remarks>
        [HttpGet]
        [Trace]
        public async Task<string> GetAppSettings(CancellationToken ct = default)
        {
            return await _dic.GetAppSettings();
        }

        /// <summary>
        /// 取得資料庫設定與 appsettings.json 的差異（GetAppSettingsDif）
        /// </summary>
        /// <returns>JSON 格式的差異字串</returns>
        /// <remarks>
        /// GET: api/NIDictionaries/GetAppSettingsDif
        /// 
        /// <para>比較資料庫中的設定與實際 appsettings.json 檔案的內容，</para>
        /// <para>回傳差異部分（僅包含不同的設定項目）。</para>
        /// </remarks>
        [HttpGet]
        [Trace]
        public async Task<string> GetAppSettingsDif(CancellationToken ct = default)
        {
            return await _dic.GetAppSettingsDif();
        }

        /// <summary>
        /// 將資料庫中的設定寫入 appsettings.json（WriteAppSettings）
        /// </summary>
        /// <returns>寫入的 JSON 內容</returns>
        /// <remarks>
        /// GET: api/NIDictionaries/WriteAppSettings
        /// 
        /// <para><strong>操作流程：</strong></para>
        /// <list type="number">
        ///   <item>從資料庫讀取設定（GetAppSettings）</item>
        ///   <item>備份現有的 appsettings.json（檔名加上時間戳記）</item>
        ///   <item>將新設定寫入 appsettings.json</item>
        /// </list>
        /// <para><strong>⚠️ 警告：</strong>此操作會覆蓋現有的 appsettings.json 檔案！</para>
        /// </remarks>
        [HttpGet]
        [Trace]
        public async Task<string> WriteAppSettings(CancellationToken ct = default)
        {
            string strJson = GetAppSettings().Result;

            var strDir = Directory.GetCurrentDirectory();
            string strPath = strDir + @"\" + "appsettings.json";
            string strTime = DateTime.Now.ToString("yyyyMMddHHmmss");
            string strPathBK = strDir + @"\" + "appsettings" + strTime + ".json";
            
            CopyFile(strPath, strPathBK);

            using (FileStream fileStream = new FileStream(strPath, FileMode.Create))
            using (StreamWriter streamWriter = new StreamWriter(fileStream))
            {
                streamWriter.Write(strJson);
            }
            
            return strJson;
        }

        #endregion

        #region 私有輔助方法

        /// <summary>
        /// 檢查指定 ID 的字典記錄是否存在
        /// </summary>
        /// <param name="id">字典記錄 ID</param>
        /// <returns>存在回傳 true，否則回傳 false</returns>
        private bool NIDictionaryExists(long id)
        {
            return (_context.NIDictionaries?.Any(e => e.Id == id)).GetValueOrDefault();
        }

        /// <summary>
        /// 複製檔案
        /// </summary>
        /// <param name="sourceFilePath">來源檔案路徑</param>
        /// <param name="destinationFilePath">目標檔案路徑</param>
        private void CopyFile(string sourceFilePath, string destinationFilePath)
        {
            using (FileStream sourceStream = new FileStream(sourceFilePath, FileMode.Open))
            using (FileStream destinationStream = new FileStream(destinationFilePath, FileMode.Create))
            {
                sourceStream.CopyTo(destinationStream);
            }
        }

        #endregion
    }
}
