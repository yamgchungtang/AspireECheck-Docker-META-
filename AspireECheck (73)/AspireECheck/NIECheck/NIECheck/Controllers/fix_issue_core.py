import io

path = "IssueController.cs"
with io.open(path, "r", encoding="utf-8-sig", newline="") as f:
    text = f.read()

before_open = text.count("{")
before_close = text.count("}")

edits = []

edits.append((
    "using System.Reflection;\r\n",
    "using System.Reflection;\r\nusing System.Threading;\r\n",
    1
))

edits.append((
    "        Func<TMsg, Task<ActionResult<TResponse>>> processFunc,\r\n"
    "        Func<TMsg, TResponse> responseFactory,\r\n"
    "        Func<TMsg, TDb> dbFactory,\r\n"
    "        DbSet<TDb> dbSet)\r\n"
    "        where TResponse : NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase, new()\r\n",

    "        Func<TMsg, CancellationToken, Task<ActionResult<TResponse>>> processFunc,\r\n"
    "        Func<TMsg, TResponse> responseFactory,\r\n"
    "        Func<TMsg, TDb> dbFactory,\r\n"
    "        DbSet<TDb> dbSet,\r\n"
    "        CancellationToken ct = default)\r\n"
    "        where TResponse : NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase, new()\r\n",
    1
))

edits.append((
    "                await using var logDb = await _dbContextFactory.CreateDbContextAsync();\r\n",
    "                await using var logDb = await _dbContextFactory.CreateDbContextAsync(ct);\r\n",
    1
))

edits.append((
    "                await logDb.SaveChangesAsync();\r\n",
    "                await logDb.SaveChangesAsync(ct);\r\n",
    1
))

edits.append((
    "                var ret = await processFunc(message);\r\n",
    "                var ret = await processFunc(message, ct);\r\n",
    1
))

edits.append((
    "            Func<TRequest, Task<ActionResult<TResponse>>> processFunc,\r\n",
    "            Func<TRequest, CancellationToken, Task<ActionResult<TResponse>>> processFunc,\r\n",
    1
))

edits.append((
    "        Func<TRequest, Task<ActionResult<TResponse>>> processFunc,\r\n",
    "        Func<TRequest, CancellationToken, Task<ActionResult<TResponse>>> processFunc,\r\n",
    1
))

edits.append((
    "        Func<TRequest, Task<ActionResult<TResponse>>> processFunc)\r\n"
    "        where TResponse : NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase, new()\r\n"
    "        where TRequest : NIECheckCommon.Models.ECheckModelsG.Request<TUserUnsignedData>, new()\r\n"
    "        where TUserUnsignedData : class\r\n",

    "        Func<TRequest, CancellationToken, Task<ActionResult<TResponse>>> processFunc,\r\n"
    "        CancellationToken ct = default)\r\n"
    "        where TResponse : NIECheckCommon.Models.ECheckModelsG.ECheckTransferResponseBase, new()\r\n"
    "        where TRequest : NIECheckCommon.Models.ECheckModelsG.Request<TUserUnsignedData>, new()\r\n"
    "        where TUserUnsignedData : class\r\n",
    1
))

edits.append((
    "                sourceID = \"9990000\",\r\n"
    "                seqNo = await _seqNoGenerator.GenerateAsync(),\r\n"
    "                TransData = new NIECheckCommon.Models.ECheckModelsG.TransData<TUserUnsignedData>\r\n",

    "                sourceID = \"9990000\",\r\n"
    "                seqNo = await _seqNoGenerator.GenerateAsync(ct),\r\n"
    "                TransData = new NIECheckCommon.Models.ECheckModelsG.TransData<TUserUnsignedData>\r\n",
    1
))

edits.append((
    "            var (success, response) = await HandleMessageAsync<TRequest, TResponse, SignedDataMsgDB>(\r\n"
    "            request,\r\n"
    "            req => processFunc(req),\r\n"
    "            msg => JsonCloner.DeepClone<TRequest, TResponse>(msg),\r\n"
    "            msg => JsonCloner.DeepClone<TRequest, SignedDataMsgDB>(msg),\r\n"
    "            _context.SignedDataMsgDBs);\r\n",

    "            var (success, response) = await HandleMessageAsync<TRequest, TResponse, SignedDataMsgDB>(\r\n"
    "            request,\r\n"
    "            (req, innerCt) => processFunc(req, innerCt),\r\n"
    "            msg => JsonCloner.DeepClone<TRequest, TResponse>(msg),\r\n"
    "            msg => JsonCloner.DeepClone<TRequest, SignedDataMsgDB>(msg),\r\n"
    "            _context.SignedDataMsgDBs,\r\n"
    "            ct);\r\n",
    1
))

edits.append((
    "            var (success, response) = await HandleMessageAsync<TRequest, TResponse, SignedDataMsgDB>(\r\n"
    "                        request,\r\n"
    "                        processFunc,\r\n"
    "                        msg => JsonCloner.DeepClone<TRequest, TResponse>(msg),\r\n"
    "                        msg => JsonCloner.DeepClone<TRequest, SignedDataMsgDB>(msg),\r\n"
    "                        _context.SignedDataMsgDBs);\r\n",

    "            var (success, response) = await HandleMessageAsync<TRequest, TResponse, SignedDataMsgDB>(\r\n"
    "                        request,\r\n"
    "                        processFunc,\r\n"
    "                        msg => JsonCloner.DeepClone<TRequest, TResponse>(msg),\r\n"
    "                        msg => JsonCloner.DeepClone<TRequest, SignedDataMsgDB>(msg),\r\n"
    "                        _context.SignedDataMsgDBs,\r\n"
    "                        ct);\r\n",
    1
))

edits.append((
    "            var (success, response) = await HandleMessageAsync<TRequest, TResponse, SignedDataMsgDB>(\r\n"
    "                request,\r\n"
    "                processFunc,\r\n"
    "                msg => JsonCloner.DeepClone<TRequest, TResponse>(msg),\r\n"
    "                msg => JsonCloner.DeepClone<TRequest, SignedDataMsgDB>(msg),\r\n"
    "                _context.SignedDataMsgDBs);\r\n",

    "            var (success, response) = await HandleMessageAsync<TRequest, TResponse, SignedDataMsgDB>(\r\n"
    "                request,\r\n"
    "                processFunc,\r\n"
    "                msg => JsonCloner.DeepClone<TRequest, TResponse>(msg),\r\n"
    "                msg => JsonCloner.DeepClone<TRequest, SignedDataMsgDB>(msg),\r\n"
    "                _context.SignedDataMsgDBs,\r\n"
    "                ct);\r\n",
    1
))

for i, (old, new, expect) in enumerate(edits):
    actual = text.count(old)
    assert actual == expect, f"edit #{i}: expected {expect} occurrences, found {actual}: {old!r}"
    text = text.replace(old, new)

after_open = text.count("{")
after_close = text.count("}")

with io.open(path, "w", encoding="utf-8-sig", newline="") as f:
    f.write(text)

print(f"OK IssueController.cs CORE WRAPPERS braces before=({before_open},{before_close}) after=({after_open},{after_close})")
