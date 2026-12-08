import io

path = "DocumentationController.cs"
with io.open(path, "r", encoding="utf-8-sig", newline="") as f:
    text = f.read()

edits = [
    ("        public async Task<IActionResult> DownloadPdf()\r\n",
     "        public async Task<IActionResult> DownloadPdf(CancellationToken ct = default)\r\n", 1),

    ("        private async Task<IActionResult> DownloadCustomPdf([FromQuery] bool includeModels = true)\r\n",
     "        private async Task<IActionResult> DownloadCustomPdf([FromQuery] bool includeModels = true, CancellationToken ct = default)\r\n", 1),

    ("        public IActionResult GetStatus()\r\n",
     "        public IActionResult GetStatus(CancellationToken ct = default)\r\n", 1),

    ("        public IActionResult GetSbom()\r\n",
     "        public IActionResult GetSbom(CancellationToken ct = default)\r\n", 1),

    ("        public IActionResult DownloadSbom()\r\n",
     "        public IActionResult DownloadSbom(CancellationToken ct = default)\r\n", 1),

    ("        public async Task<IActionResult> GetSbomVulnerabilities()\r\n",
     "        public async Task<IActionResult> GetSbomVulnerabilities(CancellationToken ct = default)\r\n", 1),

    ("                var report = await _vulnerabilityScanner.ScanAsync(bom);\r\n",
     "                var report = await _vulnerabilityScanner.ScanAsync(bom, ct);\r\n", 1),

    ("        public IActionResult GetMethodFlowDiagram([FromQuery] string className, [FromQuery] string methodName)\r\n",
     "        public IActionResult GetMethodFlowDiagram([FromQuery] string className, [FromQuery] string methodName, CancellationToken ct = default)\r\n", 1),

    ("        public IActionResult GetProjectStructure()\r\n",
     "        public IActionResult GetProjectStructure(CancellationToken ct = default)\r\n", 1),

    ("        public IActionResult GetProjectStructureAsTree()\r\n",
     "        public IActionResult GetProjectStructureAsTree(CancellationToken ct = default)\r\n", 1),

    ("        public IActionResult GetProjectStructureAsMarkdown()\r\n",
     "        public IActionResult GetProjectStructureAsMarkdown(CancellationToken ct = default)\r\n", 1),

    ("        public IActionResult DownloadProjectStructure()\r\n",
     "        public IActionResult DownloadProjectStructure(CancellationToken ct = default)\r\n", 1),

    ("            [FromQuery] string filePattern = \"*.cs\")\r\n",
     "            [FromQuery] string filePattern = \"*.cs\", CancellationToken ct = default)\r\n", 1),

    ("        public IActionResult GetProjectStatistics()\r\n",
     "        public IActionResult GetProjectStatistics(CancellationToken ct = default)\r\n", 1),
]

before_open = text.count("{")
before_close = text.count("}")

for old, new, expect in edits:
    actual = text.count(old)
    assert actual == expect, f"expected {expect} occurrences, found {actual}: {old!r}"
    text = text.replace(old, new)

if "using System.Threading;" not in text:
    text = text.replace("using System.Text.Json;\r\n", "using System.Text.Json;\r\nusing System.Threading;\r\n", 1)

after_open = text.count("{")
after_close = text.count("}")

with io.open(path, "w", encoding="utf-8-sig", newline="") as f:
    f.write(text)

print(f"OK DocumentationController.cs braces before=({before_open},{before_close}) after=({after_open},{after_close})")
