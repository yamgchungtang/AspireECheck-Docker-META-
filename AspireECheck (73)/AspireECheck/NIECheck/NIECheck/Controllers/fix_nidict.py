import io

path = "NIDictionariesController.cs"
with io.open(path, "r", encoding="utf-8-sig", newline="") as f:
    text = f.read()

single_edits = [
    ("        public async Task<Result_Model> HDEL(string key, string field)\r\n",
     "        public async Task<Result_Model> HDEL(string key, string field, CancellationToken ct = default)\r\n", 1),

    ("            var nIDictionary = await _context.NIDictionaries.FirstAsync(e => (e.Volumn == key && e.Key == field));\r\n",
     "            var nIDictionary = await _context.NIDictionaries.FirstAsync(e => (e.Volumn == key && e.Key == field), ct);\r\n", 1),

    ("                    await _context.SaveChangesAsync();\r\n",
     "                    await _context.SaveChangesAsync(ct);\r\n", 1),

    ("        public async Task<Result_Model> HDELKey(string vol)\r\n",
     "        public async Task<Result_Model> HDELKey(string vol, CancellationToken ct = default)\r\n", 1),

    ("        public async Task<Result_Model> HDELKeyStartWith(string vol)\r\n",
     "        public async Task<Result_Model> HDELKeyStartWith(string vol, CancellationToken ct = default)\r\n", 1),

    ("        public List<string> HGETAllVolumns()\r\n",
     "        public List<string> HGETAllVolumns(CancellationToken ct = default)\r\n", 1),

    ("        public async Task<Result_Model> HSET(string key, string field, string value)\r\n",
     "        public async Task<Result_Model> HSET(string key, string field, string value, CancellationToken ct = default)\r\n", 1),

    ("        public async Task<Result_Model> HSETNX(string key, string field, string value)\r\n",
     "        public async Task<Result_Model> HSETNX(string key, string field, string value, CancellationToken ct = default)\r\n", 1),

    ("        public async Task<string?> HGET(string key, string field)\r\n",
     "        public async Task<string?> HGET(string key, string field, CancellationToken ct = default)\r\n", 1),

    ("        public async Task<List<string>> HGETKeys(string key)\r\n",
     "        public async Task<List<string>> HGETKeys(string key, CancellationToken ct = default)\r\n", 1),

    ("        public async Task<Result_Model> SADD(string key, List<string> values)\r\n",
     "        public async Task<Result_Model> SADD(string key, List<string> values, CancellationToken ct = default)\r\n", 1),

    ("                var nIDictionarys = await _context.NIDictionaries.Where(e => (e.Volumn == \"NISet\" && e.Key == key && e.Value == item)).ToListAsync();\r\n",
     "                var nIDictionarys = await _context.NIDictionaries.Where(e => (e.Volumn == \"NISet\" && e.Key == key && e.Value == item)).ToListAsync(ct);\r\n", 1),

    ("            }\r\n            await _context.SaveChangesAsync();\r\n            result.errorCode = \"0\";\r\n",
     "            }\r\n            await _context.SaveChangesAsync(ct);\r\n            result.errorCode = \"0\";\r\n", 1),

    ("        public long SCARD(string key)\r\n",
     "        public long SCARD(string key, CancellationToken ct = default)\r\n", 1),

    ("        public List<string> SMEMBERS(string key)\r\n",
     "        public List<string> SMEMBERS(string key, CancellationToken ct = default)\r\n", 1),

    ("        public bool SISMEMBER(string key, string value)\r\n",
     "        public bool SISMEMBER(string key, string value, CancellationToken ct = default)\r\n", 1),

    ("        public Result_Model SREM(string key, string value)\r\n",
     "        public Result_Model SREM(string key, string value, CancellationToken ct = default)\r\n", 1),

    ("        public StringList_Result_Model SPOP(string key, int nCount)\r\n",
     "        public StringList_Result_Model SPOP(string key, int nCount, CancellationToken ct = default)\r\n", 1),

    ("        public StringList_Result_Model SCombine(int nMode, string key1, string key2)\r\n",
     "        public StringList_Result_Model SCombine(int nMode, string key1, string key2, CancellationToken ct = default)\r\n", 1),

    ("        public bool SetMove(string key1, string key2, string value)\r\n",
     "        public bool SetMove(string key1, string key2, string value, CancellationToken ct = default)\r\n", 1),

    ("            var r1 = SREM(key1, value);\r\n",
     "            var r1 = SREM(key1, value, ct);\r\n", 1),

    ("                var r2 = SADD(key2, new List<string>() { value }).Result;\r\n",
     "                var r2 = SADD(key2, new List<string>() { value }, ct).Result;\r\n", 1),

    ("        public async Task<Result_Model> HLoad()\r\n",
     "        public async Task<Result_Model> HLoad(CancellationToken ct = default)\r\n", 1),

    ("        public async Task<Result_Model> LoadAppSettings()\r\n",
     "        public async Task<Result_Model> LoadAppSettings(CancellationToken ct = default)\r\n", 1),

    ("                        result = await HSET(\"$root$\", key, value);\r\n",
     "                        result = await HSET(\"$root$\", key, value, ct);\r\n", 1),

    ("                    result = await HSET(\"$section$\" + section.Key, key, value ?? \"\");\r\n",
     "                    result = await HSET(\"$section$\" + section.Key, key, value ?? \"\", ct);\r\n", 1),

    ("        public async Task<string> GetAppSettings()\r\n",
     "        public async Task<string> GetAppSettings(CancellationToken ct = default)\r\n", 1),

    ("        public async Task<string> GetAppSettingsDif()\r\n",
     "        public async Task<string> GetAppSettingsDif(CancellationToken ct = default)\r\n", 1),

    ("        public async Task<string> WriteAppSettings()\r\n",
     "        public async Task<string> WriteAppSettings(CancellationToken ct = default)\r\n", 1),

    ("            string strJson = GetAppSettings().Result;\r\n",
     "            string strJson = GetAppSettings(ct).Result;\r\n", 1),
]

before_open = text.count("{")
before_close = text.count("}")

for old, new, expect in single_edits:
    actual = text.count(old)
    assert actual == expect, f"expected {expect} occurrences, found {actual}: {old!r}"
    text = text.replace(old, new)

if "using System.Threading;" not in text:
    text = text.replace("using System.Threading.Tasks;\r\n", "using System.Threading;\r\nusing System.Threading.Tasks;\r\n", 1)

after_open = text.count("{")
after_close = text.count("}")

with io.open(path, "w", encoding="utf-8-sig", newline="") as f:
    f.write(text)

print(f"OK NIDictionariesController.cs braces before=({before_open},{before_close}) after=({after_open},{after_close})")
