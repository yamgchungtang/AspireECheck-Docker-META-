import io

path = "PaidFTPRecordDBsController.cs"
with io.open(path, "r", encoding="utf-8-sig", newline="") as f:
    text = f.read()

single_edits = [
    ("        public async Task<ActionResult<IEnumerable<PaidFTPRecord>>> GetPaidFTPRecordDBs()\r\n",
     "        public async Task<ActionResult<IEnumerable<PaidFTPRecord>>> GetPaidFTPRecordDBs(CancellationToken ct = default)\r\n", 1),

    ("                var records = await _context.PaidFTPRecordDBs.ToListAsync();\r\n",
     "                var records = await _context.PaidFTPRecordDBs.ToListAsync(ct);\r\n", 1),

    ("        public async Task<ActionResult<PaidFTPRecord>> GetPaidFTPRecordDB(int id)\r\n",
     "        public async Task<ActionResult<PaidFTPRecord>> GetPaidFTPRecordDB(int id, CancellationToken ct = default)\r\n", 1),

    ("        public async Task<ActionResult<IEnumerable<PaidFTPRecord>>> GetByCheckNo(string checkNo)\r\n",
     "        public async Task<ActionResult<IEnumerable<PaidFTPRecord>>> GetByCheckNo(string checkNo, CancellationToken ct = default)\r\n", 1),

    ("            [FromQuery] string endDate)\r\n",
     "            [FromQuery] string endDate, CancellationToken ct = default)\r\n", 1),

    ("        public async Task<IActionResult> PutPaidFTPRecordDB(int id, PaidFTPRecordDB paidRecord)\r\n",
     "        public async Task<IActionResult> PutPaidFTPRecordDB(int id, PaidFTPRecordDB paidRecord, CancellationToken ct = default)\r\n", 1),

    ("                if (!await PaidFTPRecordDBExists(id))\r\n",
     "                if (!await PaidFTPRecordDBExists(id, ct))\r\n", 1),

    ("        public async Task<ActionResult<PaidFTPRecord>> PostPaidFTPRecordDB(PaidFTPRecordDB paidRecord)\r\n",
     "        public async Task<ActionResult<PaidFTPRecord>> PostPaidFTPRecordDB(PaidFTPRecordDB paidRecord, CancellationToken ct = default)\r\n", 1),

    ("        public async Task<IActionResult> DeletePaidFTPRecordDB(int id)\r\n",
     "        public async Task<IActionResult> DeletePaidFTPRecordDB(int id, CancellationToken ct = default)\r\n", 1),

    ("        private async Task<bool> PaidFTPRecordDBExists(int id)\r\n",
     "        private async Task<bool> PaidFTPRecordDBExists(int id, CancellationToken ct = default)\r\n", 1),

    ("            return await _context.PaidFTPRecordDBs.AnyAsync(e => e.Id == id);\r\n",
     "            return await _context.PaidFTPRecordDBs.AnyAsync(e => e.Id == id, ct);\r\n", 1),
]

multi_edits = [
    ("                    .ToListAsync();\r\n",
     "                    .ToListAsync(ct);\r\n", 2),
    ("                var record = await _context.PaidFTPRecordDBs.FindAsync(id);\r\n",
     "                var record = await _context.PaidFTPRecordDBs.FindAsync(id, ct);\r\n", 1),
    ("                var paidRecord = await _context.PaidFTPRecordDBs.FindAsync(id);\r\n",
     "                var paidRecord = await _context.PaidFTPRecordDBs.FindAsync(id, ct);\r\n", 1),
    ("                await _context.SaveChangesAsync();\r\n",
     "                await _context.SaveChangesAsync(ct);\r\n", 3),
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
    text = text.replace("using Microsoft.EntityFrameworkCore;\r\n", "using Microsoft.EntityFrameworkCore;\r\nusing System.Threading;\r\n", 1)

after_open = text.count("{")
after_close = text.count("}")

with io.open(path, "w", encoding="utf-8-sig", newline="") as f:
    f.write(text)

print(f"OK PaidFTPRecordDBsController.cs braces before=({before_open},{before_close}) after=({after_open},{after_close})")
