import io

path = "BankInfoDBsController.cs"
with io.open(path, "r", encoding="utf-8-sig", newline="") as f:
    text = f.read()

line_edits = [
    ("        public async Task<ActionResult<IEnumerable<BankInfoDB>>> GetBankInfoDBs()\r\n",
     "        public async Task<ActionResult<IEnumerable<BankInfoDB>>> GetBankInfoDBs(CancellationToken ct = default)\r\n", 1),

    ("            return Ok(await _context.BankInfoDBs.ToListAsync());\r\n",
     "            return Ok(await _context.BankInfoDBs.ToListAsync(ct));\r\n", 1),

    ("        public async Task<ActionResult<BankInfoDB>> GetBankInfoDB(long id)\r\n",
     "        public async Task<ActionResult<BankInfoDB>> GetBankInfoDB(long id, CancellationToken ct = default)\r\n", 1),

    ("            var bankInfoDB = await _context.BankInfoDBs.Include(e=>e.listAliasDB).FirstOrDefaultAsync(x=>x.Id == id);\r\n",
     "            var bankInfoDB = await _context.BankInfoDBs.Include(e=>e.listAliasDB).FirstOrDefaultAsync(x=>x.Id == id, ct);\r\n", 1),

    ("        public async Task<ActionResult<IEnumerable<BankInfoDB>>> GetBankInfoByCode(string code)\r\n",
     "        public async Task<ActionResult<IEnumerable<BankInfoDB>>> GetBankInfoByCode(string code, CancellationToken ct = default)\r\n", 1),

    ("                var bankInfoDB = await _context.BankInfoDBs.Include(e => e.listAliasDB).Where(e => e.Code.StartsWith(code)).ToListAsync();\r\n",
     "                var bankInfoDB = await _context.BankInfoDBs.Include(e => e.listAliasDB).Where(e => e.Code.StartsWith(code)).ToListAsync(ct);\r\n", 1),

    ("        public async Task<ActionResult<IEnumerable<BankInfoDB>>> GetBankInfoByName(string name)\r\n",
     "        public async Task<ActionResult<IEnumerable<BankInfoDB>>> GetBankInfoByName(string name, CancellationToken ct = default)\r\n", 1),

    ("                        .ToListAsync(); // ✅ 加上這行來執行查詢\r\n",
     "                        .ToListAsync(ct); // ✅ 加上這行來執行查詢\r\n", 1),

    ("        public async Task<ActionResult<BankInfoDB>> SetBankInfoByCode(string code, DateTimeOffset? begin, DateTimeOffset? end)\r\n",
     "        public async Task<ActionResult<BankInfoDB>> SetBankInfoByCode(string code, DateTimeOffset? begin, DateTimeOffset? end, CancellationToken ct = default)\r\n", 1),

    ("            var bankInfoDB = await _context.BankInfoDBs.FirstOrDefaultAsync(e => e.Code == code);\r\n",
     "            var bankInfoDB = await _context.BankInfoDBs.FirstOrDefaultAsync(e => e.Code == code, ct);\r\n", 1),

    ("        public async Task<IActionResult> PutBankInfoDB(long id, BankInfoDB bankInfoDB)\r\n",
     "        public async Task<IActionResult> PutBankInfoDB(long id, BankInfoDB bankInfoDB, CancellationToken ct = default)\r\n", 1),

    ("                .FirstOrDefaultAsync(b => b.Id == id);\r\n",
     "                .FirstOrDefaultAsync(b => b.Id == id, ct);\r\n", 1),

    ("        public async Task<ActionResult<BankInfoDB>> PostBankInfoDB(BankInfoDB bankInfoDB)\r\n",
     "        public async Task<ActionResult<BankInfoDB>> PostBankInfoDB(BankInfoDB bankInfoDB, CancellationToken ct = default)\r\n", 1),

    ("        public async Task<IActionResult> DeleteBankInfoDB(long id)\r\n",
     "        public async Task<IActionResult> DeleteBankInfoDB(long id, CancellationToken ct = default)\r\n", 1),

    ("            var bankInfoDB = await _context.BankInfoDBs.FindAsync(id);\r\n",
     "            var bankInfoDB = await _context.BankInfoDBs.FindAsync(id, ct);\r\n", 1),

    ("        public async Task<ActionResult<List<BankInfoDB>>> QueryBankInfo(BankInfoQuery bankInfo)\r\n",
     "        public async Task<ActionResult<List<BankInfoDB>>> QueryBankInfo(BankInfoQuery bankInfo, CancellationToken ct = default)\r\n", 1),

    ("                listBankInfoDB = await query.ToListAsync();\r\n",
     "                listBankInfoDB = await query.ToListAsync(ct);\r\n", 1),

    ("        public async Task<ActionResult<BankInfoDB>> AddBranchInfo([FromBody] BranchInfo branchInfo)\r\n",
     "        public async Task<ActionResult<BankInfoDB>> AddBranchInfo([FromBody] BranchInfo branchInfo, CancellationToken ct = default)\r\n", 1),

    ("                    .FirstOrDefaultAsync(x => x.Code == mapped.Code);\r\n",
     "                    .FirstOrDefaultAsync(x => x.Code == mapped.Code, ct);\r\n", 1),

    ("        public async Task<IActionResult> AddBankBranchInfo(string code)\r\n",
     "        public async Task<IActionResult> AddBankBranchInfo(string code, CancellationToken ct = default)\r\n", 1),

    ("                var result = await AddBranchInfo(branch);\r\n",
     "                var result = await AddBranchInfo(branch, ct);\r\n", 1),

    ("        public async Task<IActionResult> AddAllBankBranchInfo()\r\n",
     "        public async Task<IActionResult> AddAllBankBranchInfo(CancellationToken ct = default)\r\n", 1),

    ("                    var result = await AddBankBranchInfo(code);\r\n",
     "                    var result = await AddBankBranchInfo(code, ct);\r\n", 1),
]

before_open = text.count("{")
before_close = text.count("}")

for old, new, expect in line_edits:
    actual = text.count(old)
    assert actual == expect, f"expected {expect} occurrences, found {actual}: {old!r}"
    text = text.replace(old, new)

save_old = "_context.SaveChangesAsync();"
save_new = "_context.SaveChangesAsync(ct);"
save_count = text.count(save_old)
assert save_count == 8, f"expected 8 SaveChangesAsync occurrences, found {save_count}"
text = text.replace(save_old, save_new)

# add using System.Threading; if missing (needed for CancellationToken)
if "using System.Threading;" not in text:
    text = text.replace("using System.Threading.Tasks;\r\n", "using System.Threading;\r\nusing System.Threading.Tasks;\r\n", 1)

after_open = text.count("{")
after_close = text.count("}")

with io.open(path, "w", encoding="utf-8-sig", newline="") as f:
    f.write(text)

print(f"OK BankInfoDBsController.cs braces before=({before_open},{before_close}) after=({after_open},{after_close})")
