using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Build.Execution;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Newtonsoft.Json.Linq;
using NIAdminV1.Identity;
using StackExchange.Redis;
using System.Linq.Expressions;
using System.Security.Policy;

namespace NIAdminV1.Common
{
    public interface IRedisHelper
    {
        public Task<bool> HashDeleteAsync(string key, string field);

        public Task<bool> HashDeleteKeyAsync(string key);

        public bool HashDeleteAllKeys();

        public string[] HashGetAllKeys();

        public Task<bool> HashSetAsync(string key, string field, string value);

        public bool HashSet(string key, string field, string value);
        public Task<string?> HashGetAsync(string key, string field);
        public Task<List<string>> HashKeysAsync(string key);

        public Task<bool> HashExistsAsync(string key, string field);
        public List<string> HashKeys(string key);

        public string? HashGet(string key, string field);
        public bool HashExists(string key, string field);

        public bool SADD(string key, string field);
        public long SCARD(string key);
        public List<string> SMEMBERS(string key);

        public bool SISMEMBER(string key, string value);

        public bool SREM(string key, string value);

        public List<string> SPOP(string key, long count);

        public List<string> SetCombine(SetOperation so, string key1, string key2);
        public bool SetMove(string key1, string key2, string value);

        public void FlushDatabase();
        public int NumberOfDatabases();
    }

    public class RedisHelper : IRedisHelper
    {
        private /*static */readonly IConnectionMultiplexer redis; //= ConnectionMultiplexer.Connect("localhost:6379");
        private readonly IDatabase db; //= redis.GetDatabase(); //“redis.GetDatabase();” will get the database with id=0
        private readonly /*IConfiguration*/IYTBConfig _config;
        private readonly IConnectionMultiplexer _redis;
        public RedisHelper(/*IConfiguration*/IYTBConfig config, IConnectionMultiplexer redis0)
        {
            _config = config;
            redis = redis0; 
            db = redis.GetDatabase(); //“redis.GetDatabase();” will get the database with id=0
        }

        public bool Subscribe(string OneChannel)
        {
            try
            {
                var subscribe = redis.GetSubscriber();
                //var ms = subscribe.Subscribe(channel);
                subscribe.Subscribe(OneChannel, (channel, message) =>
                {
                    Console.WriteLine($"{DateTime.Now.ToString("yyyy-MM-dd hh:mm:ss.fff")} - Received message {message}");
                });

                return true;
            }
            catch { return false; }
        }
        // delete a field in the key
        public async Task<bool> HashDeleteAsync(string key, string field)
        {
            try
            {
                bool b = await db.HashDeleteAsync(key, field);
                return b;
            }catch { return false; }
        }

        // delete the emtire key
        public async Task<bool> HashDeleteKeyAsync(string key)
        {
            try
            {
                bool b = await db.KeyDeleteAsync(key);
                return b;
            }
            catch { return false; }
        }


        public async Task<bool> HashSetAsync(string key, string field, string value)
        {
            try
            {
                var re = await db.HashSetAsync(key, field, value);
                return re;
            }
            catch { return false; }
        }


        public bool HashDeleteAllKeys()
        {
            try
            {
                var keys = db.Execute("KEYS", "*");
                var enumerableKeys = keys.ToString().Split(',');
                foreach (var key in enumerableKeys)
                {
                    if (db.KeyType(key) == RedisType.Hash)
                    {
                        db.KeyDelete(key);
                    }
                }
                return true;
            }
            catch { return false; }
        }

        public string[] HashGetAllKeys()
        {
            try
            {
                var keys = db.Execute("KEYS", "*");
                var dic = keys.ToDictionary();
                string[] result = new string[dic.Count];
                int i = 0;
                foreach (var key in dic)
                {
                    result[i] = key.Key; i++;

                }
                //var strkeys = keys.ToString();
                //var enumerableKeys = keys.ToString().Split(',');
                return result;
            }
            catch (Exception ex)
            {
                return null;
            }
        }

        public bool HashSet(string key, string field, string value)
        {
            try
            {
                var re = db.HashSet(key, field, value);
                return re;
            }
            catch { return false; }
        }

        public async Task<string?> HashGetAsync(string key, string field)
        {
            try
            {
                var v = await db.HashGetAsync(key, field);
                string? sr;
                sr = v.IsNull ? null : v.ToString().Trim();
                return sr;
            }
            catch { return null; }
        }



        public async Task<List<string>> HashKeysAsync(string key)
        {
            try
            {
                List<string> re = new List<string>();
                var v = await db.HashKeysAsync(key);
                if (v.Count() > 0)
                {
                    foreach (var item in v)
                    {
                        var s = item.ToString().Trim();
                        re.Add(s);
                    }
                    return re;
                }
                return re;
            }
            catch { return new List<string>(); }
        }

        public List<string> HashKeys(string key)
        {
            try
            {
                List<string> re = new List<string>();
                var v = db.HashKeys(key);
                if (v.Count() > 0)
                {
                    foreach (var item in v)
                    {
                        var s = item.ToString().Trim();
                        re.Add(s);
                    }
                    return re;
                }
                return re;
            }
            catch { return null; }
        }

        public string? HashGet(string key, string field)
        {
            try
            {
                var v = db.HashGet(key, field);
                string? sr;
                sr = v.IsNull ? null : v.ToString().Trim();
                return sr;
            }
            catch { return null; }
        }

        public async Task<bool> HashExistsAsync(string key, string field)
        {
            try
            {
                var r = await db.HashExistsAsync(key, field);
                return r;
            }
            catch { return false; }
        }

        public bool HashExists(string key, string field)
        {
            try
            {
                var r = db.HashExists(key, field);
                return r;
            }
            catch { return false; }
        }

        public bool SADD(string key, string field)
        {
            return db.SetAdd(key, field);
        }

        public long SCARD(string key)
        {
            return db.SetLength(key);
        }

        public List<string> SMEMBERS(string key)
        {
            List<string> result = new();
            var v = db.SetMembers(key);
            var res = v.ToList();
            foreach (var item in res)
            {
                var s = item.ToString().Trim();
                result.Add(s);
            }
            return result;
        }

        public bool SISMEMBER(string key, string value)
        {
            return db.SetContains(key, value);
        }

        public bool SREM(string key, string value)
        {
            return db.SetRemove(key, value);
        }


        public List<string> SPOP(string key, long count)
        {
            List<string> result = new();
            var res = db.SetPop(key, count).ToList();
            foreach (var item in res)
            {
                var s = item.ToString().Trim();
                result.Add(s);
            }
            return result;
        }

        public List<string> SetCombine(SetOperation so, string key1, string key2)
        {
            List<string> result = new();

            var res = db.SetCombine(SetOperation.Intersect, key1, key2);

            foreach (var item in res)
            {
                var s = item.ToString().Trim();
                result.Add(s);
            }
            return result;
        }

        public bool SetMove(string key1, string key2, string value)
        {
            List<string> result = new();

            var res = db.SetMove(key1, key2, value);

            return res;
        }

        public void FlushDatabase()
        {
            var server = redis.GetServer(redis.GetEndPoints()[0]);
            server.FlushDatabase(0);
        }
        public int NumberOfDatabases()
        {
            var server = redis.GetServer(redis.GetEndPoints().First());
            var config = server.ConfigGet("databases");
            if (config != null)
            {
                int numberOfDatabases = int.Parse(config.FirstOrDefault().Value);
                return numberOfDatabases;
            }
            return 0;
        }
    }
}


