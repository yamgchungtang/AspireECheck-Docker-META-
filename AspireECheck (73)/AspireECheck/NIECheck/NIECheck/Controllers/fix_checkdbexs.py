import io

path = "CheckDBExsController.cs"
with io.open(path, "r", encoding="utf-8-sig", newline="") as f:
    text = f.read()

single_edits = [
    ("        public async Task<ActionResult<IEnumerable<NIECheckCommon.Models.ECheckModelsG.MapEx.CheckDBEx>>> GetCheckDBEx()\r\n",
     "        public async Task<ActionResult<IEnumerable<NIECheckCommon.Models.ECheckModelsG.MapEx.CheckDBEx>>> GetCheckDBEx(CancellationToken ct = default)\r\n", 1),

    ("            return await _context.CheckDBExs.ToListAsync();\r\n",
     "            return await _context.CheckDBExs.ToListAsync(ct);\r\n", 1),

    ("        public async Task<ActionResult<Map.CheckDBEx>> GetCheckDBEx(long id)\r\n",
     "        public async Task<ActionResult<Map.CheckDBEx>> GetCheckDBEx(long id, CancellationToken ct = default)\r\n", 1),

    ("        public async Task<IActionResult> PutCheckDBEx(long id, Map.CheckDBEx incoming)\r\n",
     "        public async Task<IActionResult> PutCheckDBEx(long id, Map.CheckDBEx incoming, CancellationToken ct = default)\r\n", 1),

    ("        public async Task<ActionResult<NIECheckCommon.Models.ECheckModelsG.MapEx.CheckDBEx>> PostCheckDBEx(NIECheckCommon.Models.ECheckModelsG.MapEx.CheckDBEx CheckDBEx)\r\n",
     "        public async Task<ActionResult<NIECheckCommon.Models.ECheckModelsG.MapEx.CheckDBEx>> PostCheckDBEx(NIECheckCommon.Models.ECheckModelsG.MapEx.CheckDBEx CheckDBEx, CancellationToken ct = default)\r\n", 1),

    ("        public async Task<IActionResult> DeleteCheckDBEx(long id)\r\n",
     "        public async Task<IActionResult> DeleteCheckDBEx(long id, CancellationToken ct = default)\r\n", 1),

    ("            var CheckDBEx = await _context.CheckDBExs.FindAsync(id);\r\n",
     "            var CheckDBEx = await _context.CheckDBExs.FindAsync(id, ct);\r\n", 1),

    ("        public async Task<IActionResult> GetProperty(long id, [FromQuery] string propertyPath)\r\n",
     "        public async Task<IActionResult> GetProperty(long id, [FromQuery] string propertyPath, CancellationToken ct = default)\r\n", 1),

    ("            var entity = await LoadPartialCheckDBExAsync(id, propertyPath);\r\n",
     "            var entity = await LoadPartialCheckDBExAsync(id, propertyPath, ct);\r\n", 1),

    ("        public async Task<IActionResult> SetProperty(long id, [FromBody] SetPropertyRequest request)\r\n",
     "        public async Task<IActionResult> SetProperty(long id, [FromBody] SetPropertyRequest request, CancellationToken ct = default)\r\n", 1),

    ("            var entity = await LoadPartialCheckDBExAsync(id, request.PropertyPath);\r\n",
     "            var entity = await LoadPartialCheckDBExAsync(id, request.PropertyPath, ct);\r\n", 1),

    ("        private async Task<Map.CheckDBEx?> LoadFullCheckDBExAsync(long id)\r\n",
     "        private async Task<Map.CheckDBEx?> LoadFullCheckDBExAsync(long id, CancellationToken ct = default)\r\n", 1),

    ("        private async Task<Map.CheckDBEx?> LoadPartialCheckDBExAsync(long id, string propertyPath)\r\n",
     "        private async Task<Map.CheckDBEx?> LoadPartialCheckDBExAsync(long id, string propertyPath, CancellationToken ct = default)\r\n", 1),

    ("        public async Task<ActionResult<List<CheckInfoDB>>> QueryCheckLocal(CheckDBExQuery checkinfo)\r\n",
     "        public async Task<ActionResult<List<CheckInfoDB>>> QueryCheckLocal(CheckDBExQuery checkinfo, CancellationToken ct = default)\r\n", 1),

    ("                listCheckInfoDB = await query.ToListAsync();\r\n",
     "                listCheckInfoDB = await query.ToListAsync(ct);\r\n", 1),

    ("        public async Task<ActionResult<List<CheckDBEx>>> QueryCheckFeel(string strFeel)\r\n",
     "        public async Task<ActionResult<List<CheckDBEx>>> QueryCheckFeel(string strFeel, CancellationToken ct = default)\r\n", 1),

    ("        public async Task<IActionResult> QueryCheckLocalThenFeel([FromBody] CheckDBExQuery checkinfo, [FromQuery] string strFeel)\r\n",
     "        public async Task<IActionResult> QueryCheckLocalThenFeel([FromBody] CheckDBExQuery checkinfo, [FromQuery] string strFeel, CancellationToken ct = default)\r\n", 1),

    ("        public  async Task<ECheck.Models.API07.QryCheckListItem> ToQryCheckListItem(CheckDBEx checkDBEx)\r\n",
     "        public  async Task<ECheck.Models.API07.QryCheckListItem> ToQryCheckListItem(CheckDBEx checkDBEx, CancellationToken ct = default)\r\n", 1),
]

multi_edits = [
    # 4 identical FirstOrDefaultAsync(e => e.Id == id) calls: GetCheckDBEx(id), PutCheckDBEx,
    # LoadFullCheckDBExAsync, LoadPartialCheckDBExAsync - all get ct threaded identically.
    ("                .FirstOrDefaultAsync(e => e.Id == id);\r\n",
     "                .FirstOrDefaultAsync(e => e.Id == id, ct);\r\n", 4),

    # 4 live SaveChangesAsync() calls: PutCheckDBEx, PostCheckDBEx, DeleteCheckDBEx, SetProperty
    ("_context.SaveChangesAsync();",
     "_context.SaveChangesAsync(ct);", 4),

    # 2 identical "List<CheckDBEx> allRows = await query.ToListAsync();": QueryCheckFeel, QueryCheckLocalThenFeel
    ("            List<CheckDBEx> allRows = await query.ToListAsync();\r\n",
     "            List<CheckDBEx> allRows = await query.ToListAsync(ct);\r\n", 2),
]

before_open = text.count("{")
before_close = text.count("}")

for old, new, expect in single_edits:
    actual = text.count(old)
    assert actual == expect, f"[single] expected {expect} occurrences, found {actual}: {old!r}"
    text = text.replace(old, new)

for old, new, expect in multi_edits:
    actual = text.count(old)
    assert actual == expect, f"[multi] expected {expect} occurrences, found {actual}: {old!r}"
    text = text.replace(old, new)

if "using System.Threading;" not in text:
    text = text.replace("using System.Threading.Tasks;\r\n", "using System.Threading;\r\nusing System.Threading.Tasks;\r\n", 1)

after_open = text.count("{")
after_close = text.count("}")

with io.open(path, "w", encoding="utf-8-sig", newline="") as f:
    f.write(text)

print(f"OK CheckDBExsController.cs braces before=({before_open},{before_close}) after=({after_open},{after_close})")
