using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Microsoft.EntityFrameworkCore.Storage;
using Newtonsoft.Json.Linq;
using NIAdminV1.Common;
using NIAdminV1.Identity;
using NIAdminV1.Identity.Models;
using NIAdminV1.OutputModels;
using NuGet.Protocol.Plugins;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Threading.Tasks;
using IDatabase = StackExchange.Redis.IDatabase;

namespace NIAdminV1.Controllers
{
    //[Route("api/[controller]")]
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class NIDictionariesController : NIController
    {
        private readonly Identity_DbContext _context;
        private readonly IRedisHelper _Redis;
        private readonly INIDictionaryService _dic;
        private readonly /*IConfiguration*/IYTBConfig _config;
        public NIDictionariesController(Identity_DbContext context, IRedisHelper redis, INIDictionaryService dic, /*IConfiguration*/ IYTBConfig config)
        {
            _context = context;
            _Redis = redis;
            _dic = dic;
            _config = config;
        }

        // GET: api/NIDictionaries
        [HttpGet]
        private async Task<ActionResult<IEnumerable<NIDictionary>>> GetNIDictionaries()
        {
            if (_context.NIDictionaries == null)
            {
                return NotFound();
            }
            return await _context.NIDictionaries.ToListAsync();
        }

        // GET: api/NIDictionaries/5
        [HttpGet("{id}")]
        private async Task<ActionResult<NIDictionary>> GetNIDictionary(long id)
        {
            if (_context.NIDictionaries == null)
            {
                return NotFound();
            }
            var nIDictionary = await _context.NIDictionaries.FindAsync(id);

            if (nIDictionary == null)
            {
                return NotFound();
            }

            return nIDictionary;
        }

        // PUT: api/NIDictionaries/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        private async Task<IActionResult> PutNIDictionary(long id, NIDictionary nIDictionary)
        {
            if (id != nIDictionary.Id)
            {
                return BadRequest();
            }

            _context.Entry(nIDictionary).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!NIDictionaryExists(id))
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

        // POST: api/NIDictionaries
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        private async Task<ActionResult<NIDictionary>> PostNIDictionary(NIDictionary nIDictionary)
        {
            if (_context.NIDictionaries == null)
            {
                return Problem("Entity set 'Identity_DbContext.NIDictionaries'  is null.");
            }
            _context.NIDictionaries.Add(nIDictionary);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetNIDictionary", new { id = nIDictionary.Id }, nIDictionary);
        }

        // DELETE: api/NIDictionaries/5
        [HttpDelete("{id}")]
        private async Task<IActionResult> DeleteNIDictionary(long id)
        {
            if (_context.NIDictionaries == null)
            {
                return NotFound();
            }
            var nIDictionary = await _context.NIDictionaries.FindAsync(id);
            if (nIDictionary == null)
            {
                return NotFound();
            }

            _context.NIDictionaries.Remove(nIDictionary);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        #region redis cache
        //private static readonly ConnectionMultiplexer redis = ConnectionMultiplexer.Connect("localhost:6379");
        //private   readonly IDatabase db = redis.GetDatabase();

        /// <summary>
        /// 刪除給volumn中的field項目 
        /// </summary>
        /// <param name="key">鍵 (volumn)</param>
        /// <param name="field"></param>
        /// <returns></returns>
        /// <remarks>If the key-field exists, then delete DB first, then Redis</remarks>
        [HttpGet]
        [Trace]
        public async Task<Result_Model> HDEL(string key, string field, CancellationToken ct = default)
        {
            Result_Model result = new();

            var nIDictionary = await _context.NIDictionaries.FirstAsync(e => (e.Volumn == key && e.Key == field), ct);
            try
            {
                if (nIDictionary != null)
                {
                    _context.NIDictionaries.Remove(nIDictionary);
                    await _context.SaveChangesAsync(ct);

                    //await db.HashDeleteAsync(key, field);
                    await _Redis.HashDeleteAsync(key, field);
                }
                else
                {
                    result.errorCode = "1";
                    result.message = "NIDictionary 不存在";
                    throw (new Exception());
                }
            }
            catch (DbUpdateException ex)
            {

                result.errorCode = "1";
                result.message = "db update failed";
            }
            catch (DBConcurrencyException ex)
            {

                result.errorCode = "2";
                result.message = "db locking failed";
            }
            catch (OperationCanceledException ex)
            {

                result.errorCode = "3";
                result.message = "Operation Cancel";
            }
            catch (Exception ex)
            {
                result.errorCode = "9";
                result.message = "系統出錯";
            }
            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;
        }
        /// <summary>
        /// 刪除給volumn中的所有字典項目
        /// </summary>
        /// <param name="vol">volumn name</param>
        /// <returns></returns>
        [HttpGet]
        [Trace]
        public async Task<Result_Model> HDELKey(string vol, CancellationToken ct = default)
        {
            Result_Model result = new();
            return await _dic.HDELKey(vol);
        }
        /// <summary>
        /// 刪除所有volumn with  prefix vol中的所有字典項目
        /// </summary>
        /// <param name="vol"></param>
        /// <returns></returns>
        [HttpGet]
        [Trace]
        public async Task<Result_Model> HDELKeyStartWith(string vol, CancellationToken ct = default)
        {
            Result_Model result = new();
            return await _dic.HDELKeyStartWith(vol);
        }
        /// <summary>
        /// 列出所有volumns
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public List<string> HGETAllVolumns(CancellationToken ct = default)
        {
            return _dic.HGETAllVolumns();
        }
        /// <summary>
        /// 添加 更新 存在db和緩存在redis中
        /// </summary>
        /// <param name="key">鍵 (volumn)</param>
        /// <param name="field">欄位 (key)</param>
        /// <param name="value">值 (Value)</param>
        /// <returns></returns>
        /// <remarks>(鍵,欄位)存在,然後更新value, 否則添加(key, field,value)</remarks>
        [HttpGet]
        [Trace]
        public async Task<Result_Model> HSET(string key, string field, string value, CancellationToken ct = default)
        {
            Result_Model result = new();
            result = await _dic.HSET(key, field, value);
            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;
        }
        /// <summary>
        /// 添加 存在db和緩存在redis中
        /// </summary>
        /// <param name="key">鍵 (volumn)</param>
        /// <param name="field">欄位 (key)</param>
        /// <param name="value">值 (Value)</param>
        /// <returns>(鍵,欄位)存在,沒作用, 否則添加(key, field,value)</returns>
        [HttpGet]
        [Trace]
        public async Task<Result_Model> HSETNX(string key, string field, string value, CancellationToken ct = default)
        {
            Result_Model result = new();
            result = await _dic.HSETNX(key, field, value);
            SaveTrace(int.Parse(result.errorCode), result.message);
            return result;
        }
        /// <summary>
        /// 從鍵、欄位獲取值 
        /// </summary>
        /// <param name="key">鍵 (volumn)</param>
        /// <param name="field">欄位 (key)</param>
        /// <returns></returns>
        /// <remarks>Redis (key field value) map to NIDictionary (volumn key value)</remarks>
        [HttpGet]
        public async Task<string?> HGET(string key, string field, CancellationToken ct = default)
        {
            string? sr = null;
            sr = await _dic.HGET(key, field);
            return sr;
        }
        /// <summary>
        /// 從Hashset鍵(Volumn)獲取所有欄位(key) 存在db和緩存在redis中
        /// </summary>
        /// <param name="key">Redis Hashset key鍵</param>
        /// <returns></returns>
        [HttpGet]
        public async Task<List<string>> HGETKeys(string key, CancellationToken ct = default)
        {
            var sr = await _dic.HGETKeys(key);
            return sr;
            //List<string> re = new List<string>();
            ////var v = await db.HashKeysAsync(key);
            //var v = await _Redis.HashKeysAsync(key);
            //if (v.Count() > 0)
            //{
            //	foreach (var item in v)
            //	{
            //		var s = item.ToString().Trim();
            //		re.Add(s);
            //	}
            //	return re;
            //}
            //else return re;
        }

        /// <summary>
        /// 向集合添加一個或多個成員
        /// </summary>
        /// <param name="key">集合的名稱</param>
        /// <param name="value">成員元素</param>
        /// <returns></returns>
        [HttpGet]
        public async Task<Result_Model> SADD(string key, List<string> values, CancellationToken ct = default)
        {
            Result_Model result = new();
            int nCount0 = values.Count;
            int nCount = 0;
            string strRedis = "";
            foreach (var item in values)
            {
                var nIDictionarys = await _context.NIDictionaries.Where(e => (e.Volumn == "NISet" && e.Key == key && e.Value == item)).ToListAsync(ct);
                if (nIDictionarys == null || nIDictionarys.Count() <= 0)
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
                    catch (Exception ex)
                    {
                        result.errorCode = "1";
                        result.message = "adding new element to a set {key} failed.";
                        return result;
                    }
                }
            }
            await _context.SaveChangesAsync(ct);
            result.errorCode = "0";
            result.message = $"adding new element ({nCount}) out pf {nCount0} to set {key}.";
            if (nCount > 0) _Redis.SADD(key, strRedis);
            return result;
        }
        /// <summary>
        /// 獲取集合的成員數
        /// </summary>
        /// <param name="key">集合的名稱</param>
        /// <returns></returns>
        [HttpGet]
        public long SCARD(string key, CancellationToken ct = default)
        {
            return _Redis.SCARD(key);
        }

        /// <summary>
        /// 返回集合中的所有成員
        /// </summary>
        /// <param name="key">集合的名稱</param>
        /// <returns></returns>
        [HttpGet]
        public List<string> SMEMBERS(string key, CancellationToken ct = default)
        {
            return _Redis.SMEMBERS(key);
        }

        /// <summary>
        /// 判斷成員元素是否是集合的成員
        /// </summary>
        /// <param name="key">集合的名稱</param>
        /// <param name="value">成員元素</param>
        /// <returns></returns>
        /// <remarks>如果成員元素是集合的成員，返回 true 。如果成員元素不是集合的成員，或 key 不存在，返回 false。</remarks>
        [HttpGet]
        public bool SISMEMBER(string key, string value, CancellationToken ct = default)
        {
            return _Redis.SISMEMBER(key, value);
        }
        /// <summary>
        /// 移除集合中的一個或多個成員元素，不存在的成員元素會被忽略
        /// </summary>
        /// <param name="key">集合的名稱</param>
        /// <param name="value">成员元素</param>
        /// <returns></returns>
        [HttpGet]
        public Result_Model SREM(string key, string value, CancellationToken ct = default)
        {
            Result_Model result = new();
            try
            {
                var nIDictionary = _context.NIDictionaries.Where(e => e.Volumn == "NISet" && e.Key == key && e.Value == value).First();
                if (nIDictionary != null)
                {
                    try
                    {
                        _context.NIDictionaries.Remove(nIDictionary);
                        _context.SaveChanges();
                    }
                    catch (Exception e)
                    {
                        result.errorCode = "2";
                        result.message = "error in Modify NIDictionary";
                        throw (e);
                    }

                    _Redis.SREM(key, value);
                    //await db.HashDeleteAsync(key, field);

                }
                else
                {
                    result.errorCode = "1";
                    result.message = "不存在";
                    throw (new Exception());
                }
            }
            catch (Exception e)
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
        /// 移除集合中的指定 key 的一個或多個隨機元素，移除後會返回移除的元素
        /// </summary>
        /// <param name="key">集合的名稱</param>
        /// <param name="nCount">移除的集合元素的個數</param>
        /// <returns></returns>

        [HttpGet]
        public StringList_Result_Model SPOP(string key, int nCount, CancellationToken ct = default)
        {
            StringList_Result_Model result = new();
            try
            {
                var nIDictionary = _context.NIDictionaries.Where(e => e.Volumn == "NISet" && e.Key == key).Take(nCount);
                if (nIDictionary != null)
                {
                    foreach (var item in nIDictionary)
                    {
                        string value = item.Value;
                        try
                        {
                            _context.NIDictionaries.Remove(item);

                        }
                        catch (Exception e)
                        {
                            result.errorCode = "2";
                            result.message = "error in Modify NIDictionary";
                            throw (new Exception());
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
                    throw (new Exception());
                }
            }
            catch (Exception e)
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
        /// 定集合之间的 0：並集，1：交集，2：差集
        /// </summary>
        /// <param name="nMode">0：並集，1：交集，2：差集ˉ</param>
        /// <param name="key1">集合的名稱 1</param>
        /// <param name="key2">集合的名稱 2</param>
        /// <returns></returns>
        [HttpGet]
        public StringList_Result_Model SCombine(int nMode, string key1, string key2, CancellationToken ct = default)
        {
            StringList_Result_Model result = new();
            switch (nMode)
            {
                case 0:
                    {
                        List<string> a = _Redis.SetCombine(SetOperation.Union, key1, key2);
                    }
                    break;
                case 1:
                    {
                        List<string> a = _Redis.SetCombine(SetOperation.Intersect, key1, key2);
                    }
                    break;
                case 2:
                    {
                        List<string> a = _Redis.SetCombine(SetOperation.Difference, key1, key2);
                    }
                    break;
                default://以上都不符合走這個

                    break;

            }

            return result;
        }
        /// <summary>
        /// 將指定成員元素從 來源集合移動到 目的集合
        /// </summary>
        /// <param name="key1">來源集合</param>
        /// <param name="key2">目的集合</param>
        /// <param name="value">指定成员元素</param>
        /// <returns></returns>
        [HttpGet]
        public bool SetMove(string key1, string key2, string value, CancellationToken ct = default)
        {
            var r1 = SREM(key1, value, ct);
            if (r1.errorCode == "0")
            {
                var r2 = SADD(key2, new List<string>() { value }, ct).Result;
                return r2.errorCode == "0";
            }
            else return false;

        }




        /// <summary>
        /// 將整個字典從 DB 加載到 Redis 緩存在redis中
        /// </summary>
        /// <returns></returns>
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
                    //await db.HashSetAsync(item.Volumn, item.Key, item.Value);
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
            catch (Exception ex)
            {
                result.errorCode = "9";
                result.message = "系統出錯";
            }
            return result;
        }

        /// <summary>
        /// 將整個Congiguration file (appsettings.json)加載到 Redis 緩存在redis中
        /// </summary>
        /// <returns></returns>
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
                        result = await HSET("$root$", key, value, ct);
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
                    result = await HSET("$section$" + section.Key, key, value ?? "", ct);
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
        /// 取得 db 中設定的 json 字串。 可以寫入appsettings.json。
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        [Trace]
        public async Task<string> GetAppSettings(CancellationToken ct = default)
        {
            return await _dic.GetAppSettings();
        }
        /// <summary>
        /// 取得 db 和 appsettings 中設定之間差異的 json 字串
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        [Trace]
        public async Task<string> GetAppSettingsDif(CancellationToken ct = default)
        {
            return await _dic.GetAppSettingsDif();
        }
        /// <summary>
        /// 將db中的設定寫入appsettings.json並備份舊的
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        [Trace]
        public async Task<string> WriteAppSettings(CancellationToken ct = default)
        {
            string strJson = GetAppSettings(ct).Result;

            var strDir = Directory.GetCurrentDirectory();
            string strPath = strDir + @"\" + "appsettings.json";
            //string strTime = DateTime.Now.ToShortDateString() + DateTime.Now.ToShortTimeString;
            string strTime = DateTime.Now.ToString("yyyyMMddHHmmss");
            string strPathBK = strDir + @"\" + "appsettings" + strTime + ".json";
            CopyFile(strPath, strPathBK);
            //string filePath = "path/to/file.txt";
            //string content = "Hello, world!";

            using (FileStream fileStream = new FileStream(strPath, FileMode.Create))
            using (StreamWriter streamWriter = new StreamWriter(fileStream))
            {
                streamWriter.Write(strJson);

                streamWriter.Close();
                fileStream.Close();
            }
            return strJson; // obj.ToString();
        }
        #endregion redis cache

        private bool NIDictionaryExists(long id)
        {
            return (_context.NIDictionaries?.Any(e => e.Id == id)).GetValueOrDefault();
        }

        private void CopyFile(string sourceFilePath, string destinationFilePath)
        {
            //string sourceFilePath = "path/to/source/file.txt";
            //string destinationFilePath = "path/to/destination/file.txt";

            using (FileStream sourceStream = new FileStream(sourceFilePath, FileMode.Open))
            using (FileStream destinationStream = new FileStream(destinationFilePath, FileMode.Create))
            {
                sourceStream.CopyTo(destinationStream);
            }
        }
    }
}
