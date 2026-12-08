import io

path = "ErdController.cs"
with io.open(path, "r", encoding="utf-8-sig", newline="") as f:
    text = f.read()

edits = [
    ("        public IActionResult DownloadErdPdfSimple()\r\n",
     "        public IActionResult DownloadErdPdfSimple(CancellationToken ct = default)\r\n", 1),
    ("        public IActionResult PreviewErdSimple()\r\n",
     "        public IActionResult PreviewErdSimple(CancellationToken ct = default)\r\n", 1),
    ("        public IActionResult DownloadErdPdfSimpleEnhanced()\r\n",
     "        public IActionResult DownloadErdPdfSimpleEnhanced(CancellationToken ct = default)\r\n", 1),
    ("        public IActionResult PreviewErdSimpleEnhanced()\r\n",
     "        public IActionResult PreviewErdSimpleEnhanced(CancellationToken ct = default)\r\n", 1),
    ("        public IActionResult GetTableViewSvg()\r\n",
     "        public IActionResult GetTableViewSvg(CancellationToken ct = default)\r\n", 1),
    ("        public IActionResult GetTableViewPdf()\r\n",
     "        public IActionResult GetTableViewPdf(CancellationToken ct = default)\r\n", 1),
    ("        public IActionResult PreviewTableViewHTML()\r\n",
     "        public IActionResult PreviewTableViewHTML(CancellationToken ct = default)\r\n", 1),
    ("        public IActionResult GetCombinedViewSvg()\r\n",
     "        public IActionResult GetCombinedViewSvg(CancellationToken ct = default)\r\n", 1),
    ("        public IActionResult GetCombinedPdf()\r\n",
     "        public IActionResult GetCombinedPdf(CancellationToken ct = default)\r\n", 1),
    ("        public IActionResult PreviewCombinedViewHTML()\r\n",
     "        public IActionResult PreviewCombinedViewHTML(CancellationToken ct = default)\r\n", 1),
]

before_open = text.count("{")
before_close = text.count("}")

for old, new, expect in edits:
    actual = text.count(old)
    assert actual == expect, f"expected {expect} occurrences, found {actual}: {old!r}"
    text = text.replace(old, new)

if "using System.Threading;" not in text:
    text = text.replace("using NIGateV3._1.Identity;\r\n", "using NIGateV3._1.Identity;\r\nusing System.Threading;\r\n", 1)

after_open = text.count("{")
after_close = text.count("}")

with io.open(path, "w", encoding="utf-8-sig", newline="") as f:
    f.write(text)

print(f"OK ErdController.cs braces before=({before_open},{before_close}) after=({after_open},{after_close})")
