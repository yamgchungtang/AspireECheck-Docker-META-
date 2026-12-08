import io
path = "IssueController.cs"
with io.open(path, "r", encoding="utf-8-sig", newline="") as f:
    text = f.read()
before_open = text.count("{"); before_close = text.count("}")
edits = [
    ("        public async Task<ActionResult<Result_Model>> SetBankCredential(BankCredential bankCredential)\r\n",
     "        public async Task<ActionResult<Result_Model>> SetBankCredential(BankCredential bankCredential, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<ActionResult<BankCredential>> GetBankCredential()\r\n",
     "        public async Task<ActionResult<BankCredential>> GetBankCredential(CancellationToken ct = default)\r\n", 1),
    ("        public async Task<ActionResult<Result_Model>> SetBankProtectedHeader(NIECheckCommon.Models.ProtectedHeader protectedHeader)\r\n",
     "        public async Task<ActionResult<Result_Model>> SetBankProtectedHeader(NIECheckCommon.Models.ProtectedHeader protectedHeader, CancellationToken ct = default)\r\n", 1),
    ("        public async Task<ActionResult<NIECheckCommon.Models.ProtectedHeader>> GetBankProtectedHeader()\r\n",
     "        public async Task<ActionResult<NIECheckCommon.Models.ProtectedHeader>> GetBankProtectedHeader(CancellationToken ct = default)\r\n", 1),
]
for i,(old,new,expect) in enumerate(edits):
    actual = text.count(old)
    assert actual == expect, f"edit #{i}: expected {expect}, found {actual}: {old!r}"
    text = text.replace(old, new)
after_open = text.count("{"); after_close = text.count("}")
with io.open(path, "w", encoding="utf-8-sig", newline="") as f:
    f.write(text)
print(f"OK bankcredential braces before=({before_open},{before_close}) after=({after_open},{after_close})")
