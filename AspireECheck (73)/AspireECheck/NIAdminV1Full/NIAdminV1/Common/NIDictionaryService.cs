using Humanizer.Configuration;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json.Linq;
using NIAdminV1.Identity;
using NIAdminV1.Identity.Models;
using NIAdminV1.InputModels;
using NIAdminV1.OutputModels;
using StackExchange.Redis;
using System.Configuration;
using System.Data;
using System.IO;
using System.Xml.Linq;

namespace NIAdminV1.Common
{
    public interface INIDictionaryService
    {
        public Task<Result_Model> HDEL(string key, string field);
        public Task<Result_Model> HDELKey(string vol);
        public Task<Result_Model> HDELKeyStartWith(string vol);

        public Task<Result_Model> HSET(string key, string field, string value);

        public Task<Result_Model> HSETNX(string key, string field, string value);
        public Task<string?> HGET(string key, string field);
        public Task<List<string>> HGETKeys(string key);
        public List<string> HGETAllVolumns();
        public Task<Result_Model> SADD(string key, List<string> values);
        public List<string> SMEMBERS(string key);
        public bool SISMEMBER(string key, string value);
        public long SCARD(string key);
        public Result_Model SREM(string key, string value);
        public StringList_Result_Model SPOP(string key, int nCount);
        public StringList_Result_Model SCombine(int nMode, string key1, string key2);

        public bool SetMove(string key1, string key2, string value);

        public Task<Result_Model> HLoad();
        public Task<Result_Model> LoadAppSettings();
        public Task<string> GetAppSettings();
        public Task<string> GetAppSettingsDif();
        public Task<string> WriteAppSettingsDif();
    }

    public class NIDictionaryService : INIDictionaryService
    {
        private readonly Identity_DbContext _context;
        private readonly IRedisHelper _Redis /*= new RedisHelper()*/;
        private readonly ILogger<NIDictionaryService> _logger;
        public NIDictionaryService(Identity_DbContext context, IRedisHelper redis, ILogger<NIDictionaryService> logger)
        {
            _context = context;
            _Redis = redis;
            _logger = logger;
        }
        #region redis cache

        //public async Task<Result_Model> HDEL(string key, string field)
        //{
        //    Result_Model result = new();

        //    var nIDictionary = await _context.NIDictionaries.FirstAsync(e => (e.Volumn == key && e.Key == field));
        //    try
        //    {
        //        if (nIDictionary != null)
        //        {
        //            _context.NIDictionaries.Remove(nIDictionary);
        //            await _context.SaveChangesAsync();

        //            //await db.HashDeleteAsync(key, field);
        //            await _Redis.HashDeleteAsync(key, field);
        //        }
        //        else
        //        {
        //            result.errorCode = "1";
        //            result.message = "NIDictionary 不存在";
        //            throw (new Exception());
        //        }
        //    }
        //    catch (DbUpdateException ex)
        //    {

        //        result.errorCode = "1";
        //        result.message = "db update failed";
        //    }
        //    catch (DBConcurrencyException ex)
        //    {

        //        result.errorCode = "2";
        //        result.message = "db locking failed";
        //    }
        //    catch (OperationCanceledException ex)
        //    {

        //        result.errorCode = "3";
        //        result.message = "Operation Cancel";
        //    }
        //    catch (Exception ex)
        //    {
        //        result.errorCode = "9";
        //        result.message = "系統出錯";
        //    }

        //    return result;
        //}

        public async Task<Result_Model> HDEL(string key, string field)
        {
            Result_Model result = new();
            try
            {
                var nIDictionary = await _context.NIDictionaries.FirstOrDefaultAsync(e => (e.Volumn == key && e.Key == field));

                if (nIDictionary != null)
                {
                    _context.NIDictionaries.Remove(nIDictionary);
                    await _context.SaveChangesAsync();

                    await _Redis.HashDeleteAsync(key, field);
                }
                else
                {
                    // Nothing in the DB for this key/field - still clear any stray Redis entry,
                    // but report that there was nothing to delete rather than silently succeeding.
                    await _Redis.HashDeleteAsync(key, field);

                    result.errorCode = "1";
                    result.message = "NIDictionary 不存在";
                }
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "HDEL: db update failed for {Key}/{Field}.", key, field);
                result.errorCode = "1";
                result.message = "db update failed";
            }
            catch (DBConcurrencyException ex)
            {
                _logger.LogError(ex, "HDEL: db locking failed for {Key}/{Field}.", key, field);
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
                _logger.LogError(ex, "HDEL: unexpected error deleting {Key}/{Field}.", key, field);
                bool b = await _Redis.HashDeleteAsync(key, field);
                if (b == true)
                {
                    result.errorCode = "0";
                    result.message = "";
                }
                else
                {
                    result.errorCode = "9";
                    result.message = "系統出錯";
                }
            }

            return result;
        }

        public async Task<Result_Model> HDELKey(string vol)
        {
            Result_Model result = new();
            try
            {
                var nIDictionary = await _context.NIDictionaries.Where(e => (e.Volumn == vol)).ToListAsync();

                foreach (var item in nIDictionary)
                {
                    var gg = await HDEL(item.Volumn, item.Key);
                }

                var ret = _Redis.HashDeleteKeyAsync(vol).Result;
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
                bool b = await _Redis.HashDeleteKeyAsync(vol);
                if (b == true)
                {
                    result.errorCode = "0";
                    result.message = "";
                }
                else
                {
                    result.errorCode = "9";
                    result.message = "系統出錯";
                }

            }
            return result;
        }




        public async Task<Result_Model> HDELKeyStartWith(string vol)
        {
            Result_Model result = new();
            try
            {
                //var nIDictionary = await _context.NIDictionaries.Where(e => (e.Volumn.StartsWith(vol))).ToListAsync();
                var nIDList = await _context.NIDictionaries.Where(e => (e.Volumn.StartsWith(vol))).Select(e => e.Id).ToListAsync();
                //var c = _context.NIDictionaries.Count();
                //for (int i = 0; i < c; i++)
                foreach (var one in nIDList)
                {
                    try
                    {
                        var nIDictionary = await _context.NIDictionaries.Where(e => e.Id == one).ToListAsync();
                        if (nIDictionary.Count > 0)
                        {
                            _context.NIDictionaries.Remove(nIDictionary[0]);
                            await _context.SaveChangesAsync();
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "HDELKeyStartWith: failed removing NIDictionary row {Id}.", one);
                    }
                }

                //            foreach (var item in nIDictionary)
                //{
                //	var gg = await HDEL(item.Volumn, item.Key);
                //}
                List<string> listVol = HGETAllVolumns();
                foreach (var oneVol in listVol)
                {
                    if (oneVol.StartsWith(vol))
                    {
                        await _Redis.HashDeleteKeyAsync(oneVol);

                    }
                }

                //           var listKeys = await _Redis.HashKeysAsync(vol);
                //foreach (var one in listKeys)
                //{
                //                var s = one.ToString().Trim();
                //                if (s.StartsWith(vol))
                //	{
                //		await _Redis.HashDeleteAsync(s, vol);
                //	}
                //}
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
                var listKeys = await _Redis.HashKeysAsync(vol);
                foreach (var one in listKeys)
                {
                    if (one.StartsWith(vol))
                    {
                        await _Redis.HashDeleteAsync(one, vol);
                    }
                }


                //result.errorCode = "9";
                //result.message = "系統出錯";
            }

            return result;
        }
        /// <summary>
        /// 添加 更新 緩存在redis中
        /// </summary>
        /// <param name="key">鍵 (volumn)</param>
        /// <param name="field">欄位 (key)</param>
        /// <param name="value">值 (Value)</param>
        /// <returns></returns>
        /// <remarks>(鍵,欄位)存在,然後更新value, 否則添加(key, field,value)</remarks>
        public async Task<Result_Model> HSET(string key, string field, string value)
        {
            Result_Model result = new();

            string? redisValue = null;
            try
            {
                if (_context.NIDictionaries == null)
                {
                    result.errorCode = "1";
                    result.message = "NIDictionary 不存在";
                    throw (new Exception());
                }
                var re = await _Redis.HashSetAsync(key, field, value);

                redisValue = await _Redis.HashGetAsync(key, field);

                var nIDictionary = await _context.NIDictionaries.FirstOrDefaultAsync(e => (e.Volumn == key && e.Key == field));
                if (nIDictionary != null)
                {
                    nIDictionary.Value = value;
                    _context.Entry(nIDictionary).State = EntityState.Modified;
                }
                else
                {
                    nIDictionary = new NIDictionary()
                    {
                        Volumn = key,
                        Key = field,
                        Value = value
                    };
                    _context.NIDictionaries.Add(nIDictionary);
                }
                await _context.SaveChangesAsync();
                //if (re == false)  // redis has it already
                //{
                //    //redisValue = db.HashGet(key, field);

                //    redisValue = await _Redis.HashGetAsync(key, field);
                //    try
                //    {
                //        var nIDictionary = await _context.NIDictionaries.FirstAsync(e => (e.Volumn == key && e.Key == field));
                //        nIDictionary.Value = value;
                //        _context.Entry(nIDictionary).State = EntityState.Modified;
                //        await _context.SaveChangesAsync();
                //    }
                //    catch 
                //    {
                //        NIDictionary nIDictionary = new NIDictionary()
                //        {
                //            Volumn = key,
                //            Key = field,
                //            Value = value
                //        };
                //        _context.NIDictionaries.Add(nIDictionary);
                //        await _context.SaveChangesAsync();
                //    }
                //}
                //else  // redis did not have it and add a new one to redis
                //{
                //    NIDictionary nIDictionary = new NIDictionary()
                //    {
                //        Volumn = key,
                //        Key = field,
                //        Value = value
                //    };
                //    _context.NIDictionaries.Add(nIDictionary);
                //    await _context.SaveChangesAsync();
                //}
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "HSET: db update failed for {Key}/{Field}.", key, field);
                var re = await _Redis.HashSetAsync(key, field, redisValue);
                result.errorCode = "1";
                result.message = "db update failed";
            }
            catch (DBConcurrencyException ex)
            {
                _logger.LogError(ex, "HSET: db locking failed for {Key}/{Field}.", key, field);
                var re = await _Redis.HashSetAsync(key, field, redisValue);
                result.errorCode = "2";
                result.message = "db locking failed";
            }
            catch (OperationCanceledException ex)
            {
                var re = await _Redis.HashSetAsync(key, field, redisValue);
                result.errorCode = "3";
                result.message = "Operation Cancel";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "HSET: unexpected error setting {Key}/{Field}.", key, field);
                if (result.errorCode == "0")
                {
                    result.errorCode = "9";
                    result.message = "系統出錯";
                }
            }
            return result;
        }


        /// <summary>
        /// 添加 緩存在redis中
        /// </summary>
        /// <param name="key">鍵 (volumn)</param>
        /// <param name="field">欄位 (key)</param>
        /// <param name="value">值 (Value)</param>
        /// <returns>(鍵,欄位)存在,沒作用, 否則添加(key, field,value)</returns>

        public async Task<Result_Model> HSETNX(string key, string field, string value)
        {
            Result_Model result = new();

            string? redisValue = null;
            try
            {

                //var re = await  db.HashGetAsync(field, value);
                //var re =  await _Redis.HashGetAsync(field, value);

                var re = await _Redis.HashExistsAsync(field, value);

                if (re == false)
                {
                    result.errorCode = "0";
                    result.message = "(鍵,欄位)存在,沒作用";

                }
                else
                {
                    result = await HSET(key, field, value);
                }
            }
            catch (Exception ex)
            {
                if (result.errorCode == "0")
                {
                    result.errorCode = "9";
                    result.message = "系統出錯";
                }
            }
            return result;
        }

        /// <summary>
        /// 從鍵、欄位獲取值 緩存在redis中
        /// </summary>
        /// <param name="key">鍵 (volumn)</param>
        /// <param name="field">欄位 (key)</param>
        /// <returns></returns>
        /// <remarks>Redis (key field value) map to NIDictionary (volumn key value)</remarks>

        public async Task<string?> HGET(string key, string field)
        {
            var v = await _Redis.HashGetAsync(key, field);

            if (v != null)
            {
                return v.ToString().Trim();
            }

            try
            {
                var nIDictionary = await _context.NIDictionaries.FirstOrDefaultAsync(e => (e.Volumn == key && e.Key == field));
                if (nIDictionary?.Value == null)
                {
                    // No Redis entry and no DB fallback row either - this is a normal "not found",
                    // not an error, so return null rather than throwing.
                    return null;
                }

                await _Redis.HashSetAsync(key, field, nIDictionary.Value);
                return nIDictionary.Value.Trim();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "HGET: DB fallback lookup failed for key {Key}, field {Field}.", key, field);
                return null;
            }
        }
        /// <summary>
        /// 從Hashset鍵(Volumn)獲取所有欄位(key) 緩存在redis中
        /// </summary>
        /// <param name="key">Redis Hashset key鍵</param>
        /// <returns></returns>

        public async Task<List<string>> HGETKeys(string key)
        {
            List<string> re = new List<string>();
            //var v = await db.HashKeysAsync(key);
            var v = await _Redis.HashKeysAsync(key);
            if (v.Count() > 0)
            {
                foreach (var item in v)
                {
                    var s = item.ToString().Trim();
                    re.Add(s);
                }
                return re;
            }
            else return re;
        }

        public List<string> HGETAllVolumns()
        {
            List<string> re = new List<string>();
            //var v = await db.HashKeysAsync(key);
            try
            {
                var v = _Redis.HashGetAllKeys();
                if (v.Count() > 0)
                {
                    foreach (var item in v)
                    {
                        var s = item.ToString().Trim();
                        re.Add(s);
                    }
                    return re;
                }
                else return re;
            }
            catch (Exception ex)
            {
                return re;
            }
        }

        /// <summary>
        /// 向集合添加一個或多個成員
        /// </summary>
        /// <param name="key">集合的名稱</param>
        /// <param name="value">成員元素</param>
        /// <returns></returns>

        public async Task<Result_Model> SADD(string key, List<string> values)
        {
            Result_Model result = new();
            int nCount0 = values.Count;
            int nCount = 0;
            string strRedis = "";
            foreach (var item in values)
            {
                var nIDictionarys = await _context.NIDictionaries.Where(e => (e.Volumn == "NISet" && e.Key == key && e.Value == item)).ToListAsync();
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
            await _context.SaveChangesAsync();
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
        public long SCARD(string key)
        {
            return _Redis.SCARD(key);
        }

        /// <summary>
        /// 返回集合中的所有成員
        /// </summary>
        /// <param name="key">集合的名稱</param>
        /// <returns></returns>

        public List<string> SMEMBERS(string key)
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

        public bool SISMEMBER(string key, string value)
        {
            return _Redis.SISMEMBER(key, value);
        }
        /// <summary>
        /// 移除集合中的一個或多個成員元素，不存在的成員元素會被忽略
        /// </summary>
        /// <param name="key">集合的名稱</param>
        /// <param name="value">成员元素</param>
        /// <returns></returns>

        public Result_Model SREM(string key, string value)
        {
            Result_Model result = new();
            try
            {
                var nIDictionary = _context.NIDictionaries.Where(e => e.Volumn == "NISet" && e.Key == key && e.Value == value).FirstOrDefault();
                if (nIDictionary != null)
                {
                    try
                    {
                        _context.NIDictionaries.Remove(nIDictionary);
                        _context.SaveChanges();
                    }
                    catch (Exception e)
                    {
                        _logger.LogError(e, "SREM: failed removing NIDictionary row for {Key}/{Value}.", key, value);
                        result.errorCode = "2";
                        result.message = "error in Modify NIDictionary";
                        return result;
                    }

                    _Redis.SREM(key, value);
                }
                else
                {
                    result.errorCode = "1";
                    result.message = "不存在";
                }
            }
            catch (Exception e)
            {
                _logger.LogError(e, "SREM: unexpected error removing {Key}/{Value}.", key, value);
                result.errorCode = "3";
                result.message = "系統錯誤";
            }

            return result;
        }

        /// <summary>
        /// 移除集合中的指定 key 的一個或多個隨機元素，移除後會返回移除的元素
        /// </summary>
        /// <param name="key">集合的名稱</param>
        /// <param name="nCount">移除的集合元素的個數</param>
        /// <returns></returns>


        public StringList_Result_Model SPOP(string key, int nCount)
        {
            StringList_Result_Model result = new();
            try
            {
                var items = _context.NIDictionaries.Where(e => e.Volumn == "NISet" && e.Key == key).Take(nCount).ToList();
                if (items.Count > 0)
                {
                    foreach (var item in items)
                    {
                        string value = item.Value;
                        try
                        {
                            _context.NIDictionaries.Remove(item);
                        }
                        catch (Exception e)
                        {
                            _logger.LogError(e, "SPOP: failed removing NIDictionary row for {Key}, value {Value}.", key, value);
                            result.errorCode = "2";
                            result.message = "error in Modify NIDictionary";
                            return result;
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
                }
            }
            catch (Exception e)
            {
                _logger.LogError(e, "SPOP: unexpected error popping from {Key}.", key);
                result.errorCode = "3";
                result.message = "系統錯誤";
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

        public StringList_Result_Model SCombine(int nMode, string key1, string key2)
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
        public bool SetMove(string key1, string key2, string value)
        {
            var r1 = SREM(key1, value);
            if (r1.errorCode == "0")
            {
                var r2 = SADD(key2, new List<string>() { value }).Result;
                return r2.errorCode == "0";
            }
            else return false;

        }


        /// <summary>
        /// 將整個字典從 DB 加載到 Redis 緩存在redis中
        /// </summary>

        public async Task<Result_Model> HLoad()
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

        public async Task<Result_Model> LoadAppSettings()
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
                    result = await HSET("$Section$" + section.Key, key, value ?? "");
                    if (result.errorCode != "0")
                    {
                        return result;
                    }
                }
            }
            return result;
        }

        public async Task<string> GetAppSettings()
        {
            JObject obj = new JObject();
            var listRoot = await _context.NIDictionaries.Where(e => e.Volumn == "$root$").ToListAsync();
            foreach (var item in listRoot)
            {
                try
                {
                    if (item.Value != null) obj.Add(item.Key, item.Value);
                }
                catch (Exception e)
                {
                    continue;
                }
            }
            var listSectionDGroup = await _context.NIDictionaries.Where(e => e.Volumn.StartsWith("$section$")).GroupBy(e => e.Volumn).ToListAsync();
            foreach (var group in listSectionDGroup)
            {
                Console.WriteLine("Group: " + group.Key);
                JObject objGroup = new JObject();
                foreach (var element in group)
                {
                    //objGroup.Add(element.Key, element.Value);
                    try
                    {
                        objGroup.Add(element.Key, element.Value);
                    }
                    catch (Exception e)
                    {
                        continue;
                    }
                }
                obj.Add(group.Key.Substring(9), objGroup);
            }

            return obj.ToString();
        }

        public async Task<string> GetAppSettingsDif()
        {
            var builder = new ConfigurationBuilder()
               .SetBasePath(Directory.GetCurrentDirectory())
               .AddJsonFile("appsettings.json");
            var config = builder.Build();

            JObject obj = new JObject();
            var listRoot = await _context.NIDictionaries.Where(e => e.Volumn == "$root$").ToListAsync();
            var list = config.AsEnumerable();

            foreach (var item in listRoot)
            {
                var v1 = config[item.Key];
                //var v2 = config.GetValue[item.Key];
                if (v1 == item.Value) continue;
                try
                {
                    if (item.Value != null) obj.Add(item.Key, item.Value);
                }
                catch (Exception e)
                {
                    continue;
                }
            }

            var listSectionDGroup = await _context.NIDictionaries.Where(e => e.Volumn.StartsWith("$section$")).GroupBy(e => e.Volumn).ToListAsync();
            foreach (var group in listSectionDGroup)
            {
                var section = config.GetSection(group.Key.Substring(9));

                Console.WriteLine("Group: " + group.Key);
                JObject objGroup = new JObject();
                foreach (var element in group)
                {
                    var v1 = section[element.Key];
                    if (v1 == null) continue;
                    if (v1 == element.Value) continue;

                    try
                    {
                        objGroup.Add(element.Key, element.Value);
                    }
                    catch (Exception e)
                    {
                        continue;
                    }
                }
                if (objGroup.Count <= 0) continue;
                obj.Add(group.Key.Substring(9), objGroup);
            }

            return obj.ToString();
        }
        public async Task<string> WriteAppSettingsDif()
        {
            var builder = new ConfigurationBuilder()
               .SetBasePath(Directory.GetCurrentDirectory())
               //.AddJsonFile("appsettings.json");
               .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
            IConfigurationRoot config = builder.Build();

            //var section = config.GetSection("MySection");
            //var options = new MyOptions();
            //section.Bind(options);

            //options.MyProperty = "New Value";

            //section["MyProperty"] = options.MyProperty;



            JObject obj = new JObject();
            var listRoot = await _context.NIDictionaries.Where(e => e.Volumn == "$root$").ToListAsync();
            var list = config.AsEnumerable();

            foreach (var item in listRoot)
            {
                var v1 = config[item.Key];
                //var v2 = config.GetValue[item.Key];
                if (v1 == item.Value) continue;
                try
                {
                    if (item.Value != null) obj.Add(item.Key, item.Value);
                    if (item.Value != null)
                    {
                        config[item.Key] = item.Value;
                        //config.Save();
                    }


                }
                catch (Exception e)
                {
                    continue;
                }
            }

            var listSectionDGroup = await _context.NIDictionaries.Where(e => e.Volumn.StartsWith("$section$")).GroupBy(e => e.Volumn).ToListAsync();
            foreach (var group in listSectionDGroup)
            {
                var section = config.GetSection(group.Key.Substring(9));

                Console.WriteLine("Group: " + group.Key);
                JObject objGroup = new JObject();
                foreach (var element in group)
                {
                    var v1 = section[element.Key];
                    if (v1 == null) continue;
                    if (v1 == element.Value) continue;

                    try
                    {
                        objGroup.Add(element.Key, element.Value);
                        section[element.Key] = element.Value;

                        //                  var options = new MyOptions();
                        //                  section.Bind(options);
                        //                  options.MyProperty = element.Value;
                        //section[element.Key] = options.MyProperty;
                    }
                    catch (Exception e)
                    {
                        continue;
                    }
                }
                if (objGroup.Count <= 0) continue;
                obj.Add(group.Key.Substring(9), objGroup);
            }

            //using (var writer = new StreamWriter("appsettings.json"))
            //         {
            //	config.Save(writer);
            //}
            return obj.ToString();
        }

        #endregion redis cache

        private bool NIDictionaryExists(long id)
        {
            return (_context.NIDictionaries?.Any(e => e.Id == id)).GetValueOrDefault();
        }

    }
}
