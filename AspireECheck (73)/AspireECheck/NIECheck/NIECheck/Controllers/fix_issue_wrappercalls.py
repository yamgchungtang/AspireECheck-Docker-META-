import io
path = "IssueController.cs"
with io.open(path, "r", encoding="utf-8-sig", newline="") as f:
    text = f.read()
before_open = text.count("{"); before_close = text.count("}")

edits = []
def add(old, new, expect=1):
    edits.append((old, new, expect))

# simple unique single-occurrence call-closing lines
for m in ["DepECheck1","ReceiveQryTxResult1","AlterCheck01","MsgECheck1","PresentCheck01",
          "QueryCheck01","SendEnquery1","SendPresentOneBank1","ConfirmPresent01",
          "SendPaidOneBank01","CenterClose1","ReceiveQryTxResult01","RetrieveReturned01"]:
    add(f"{m});\r\n", f"{m}, ct);\r\n", 1)

# SendQryTxResult1 - disambiguate live call (preceded by "01",) from dead one (preceded by null,)
add(
    "                \"01\",\r\n                SendQryTxResult1);\r\n",
    "                \"01\",\r\n                SendQryTxResult1, ct);\r\n",
    1
)

# EnqueryPayee01 - disambiguate live call via preceding line, excluding the commented-out one
add(
    "                    signedDataMultiSignatureDto,\r\n                   EnqueryPayee01);\r\n",
    "                    signedDataMultiSignatureDto,\r\n                   EnqueryPayee01, ct);\r\n",
    1
)

for i,(old,new,expect) in enumerate(edits):
    actual = text.count(old)
    assert actual == expect, f"edit #{i}: expected {expect}, found {actual}: {old!r}"
    text = text.replace(old, new)

after_open = text.count("{"); after_close = text.count("}")
with io.open(path, "w", encoding="utf-8-sig", newline="") as f:
    f.write(text)
print(f"OK wrapper-call batch ({len(edits)} edits) braces before=({before_open},{before_close}) after=({after_open},{after_close})")
