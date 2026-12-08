import io

path = "AdministrationExController.cs"
with io.open(path, "r", encoding="utf-8-sig", newline="") as f:
    text = f.read()

edits = [
    ("        public async Task<RefreshResult_Model> LoginEx([FromBody] InputLoginDtEx model)\r\n",
     "        public async Task<RefreshResult_Model> LoginEx([FromBody] InputLoginDtEx model, CancellationToken ct = default)\r\n", 1),

    ("            var bankData = await _context.BankInfoDBs.FirstOrDefaultAsync(e => e.Code == model.Code);\r\n",
     "            var bankData = await _context.BankInfoDBs.FirstOrDefaultAsync(e => e.Code == model.Code, ct);\r\n", 1),

    ("                var result = await _signedDataService.PostToUrlAsync<InputLoginDt, RefreshResult_Model>(fullUrl, inputLoginDt);\r\n",
     "                var result = await _signedDataService.PostToUrlAsync<InputLoginDt, RefreshResult_Model>(fullUrl, inputLoginDt, ct: ct);\r\n", 1),

    ("        public async Task<RefreshResult_Model> RefreshToken(string code)\r\n",
     "        public async Task<RefreshResult_Model> RefreshToken(string code, CancellationToken ct = default)\r\n", 1),

    ("            var bankData = await _context.BankInfoDBs.FirstOrDefaultAsync(e => e.Code == code);\r\n",
     "            var bankData = await _context.BankInfoDBs.FirstOrDefaultAsync(e => e.Code == code, ct);\r\n", 1),

    ("                    var result = await _signedDataService.PostToUrlAsync<TokenModel, RefreshResult_Model>(fullUrl, tokenModel);\r\n",
     "                    var result = await _signedDataService.PostToUrlAsync<TokenModel, RefreshResult_Model>(fullUrl, tokenModel, ct: ct);\r\n", 1),

    ("        public async Task RefreshAllToken()\r\n",
     "        public async Task RefreshAllToken(CancellationToken ct = default)\r\n", 1),

    ("            var listBank =  await _context.BankInfoDBs.ToListAsync();\r\n",
     "            var listBank =  await _context.BankInfoDBs.ToListAsync(ct);\r\n", 1),

    ("                await RefreshToken(code);\r\n",
     "                await RefreshToken(code, ct);\r\n", 1),

    ("        public async Task<Result_Model> EditUserPass([FromBody] InputUserDtEx userData)\r\n",
     "        public async Task<Result_Model> EditUserPass([FromBody] InputUserDtEx userData, CancellationToken ct = default)\r\n", 1),

    ("            var bankData = await _context.BankInfoDBs.FirstOrDefaultAsync(e => e.Code == userData.Code);\r\n",
     "            var bankData = await _context.BankInfoDBs.FirstOrDefaultAsync(e => e.Code == userData.Code, ct);\r\n", 1),

    ("                    var result = await _signedDataService.PostToUrlAsync<InputUserDt, Result_Model>(fullUrl, inputLoginDt, tokenModel.AccessToken);\r\n",
     "                    var result = await _signedDataService.PostToUrlAsync<InputUserDt, Result_Model>(fullUrl, inputLoginDt, tokenModel.AccessToken, ct);\r\n", 1),
]

before_open = text.count("{")
before_close = text.count("}")

for old, new, expect in edits:
    actual = text.count(old)
    assert actual == expect, f"expected {expect} occurrences, found {actual}: {old!r}"
    text = text.replace(old, new)

after_open = text.count("{")
after_close = text.count("}")

with io.open(path, "w", encoding="utf-8-sig", newline="") as f:
    f.write(text)

print(f"OK AdministrationExController.cs braces before=({before_open},{before_close}) after=({after_open},{after_close})")
