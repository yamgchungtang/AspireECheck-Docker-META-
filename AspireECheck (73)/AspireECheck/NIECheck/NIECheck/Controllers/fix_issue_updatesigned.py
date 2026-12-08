import io
path = "IssueController.cs"
with io.open(path, "r", encoding="utf-8-sig", newline="") as f:
    text = f.read()
before_open = text.count("{"); before_close = text.count("}")

edits = []

edits.append((
    "        private async Task<bool> UpdateSignedDataResponseAsync<TResponse>(string seqNo, TResponse response)\r\n",
    "        private async Task<bool> UpdateSignedDataResponseAsync<TResponse>(string seqNo, TResponse response, CancellationToken ct = default)\r\n",
    1
))

edits.append((
    "        private async Task<bool> UpdateSignedDataResponse8Async<TResponse>(string seqNo, TResponse response)\r\n",
    "        private async Task<bool> UpdateSignedDataResponse8Async<TResponse>(string seqNo, TResponse response, CancellationToken ct = default)\r\n",
    1
))

# SaveChangesAsync inside UpdateSignedDataResponseAsync - disambiguated via the method-specific catch message
edits.append((
    "                   await _context.SaveChangesAsync();\r\n"
    "                }\r\n"
    "                return true;\r\n"
    "            }\r\n"
    "            catch (Exception ex)\r\n"
    "            {\r\n"
    "                LogManager.GetCurrentClassLogger().Error(ex, $\"UpdateSignedDataResponseAsync failed for seqNo={seqNo}\");\r\n",

    "                   await _context.SaveChangesAsync(ct);\r\n"
    "                }\r\n"
    "                return true;\r\n"
    "            }\r\n"
    "            catch (Exception ex)\r\n"
    "            {\r\n"
    "                LogManager.GetCurrentClassLogger().Error(ex, $\"UpdateSignedDataResponseAsync failed for seqNo={seqNo}\");\r\n",
    1
))

# SaveChangesAsync inside UpdateSignedDataResponse8Async - disambiguated via the method-specific catch message
edits.append((
    "                    await _context.SaveChangesAsync();\r\n"
    "                }\r\n"
    "                return true;\r\n"
    "            }\r\n"
    "            catch (Exception ex)\r\n"
    "            {\r\n"
    "                LogManager.GetCurrentClassLogger().Error(ex, $\"UpdateSignedDataResponse8Async failed for seqNo={seqNo}\");\r\n",

    "                    await _context.SaveChangesAsync(ct);\r\n"
    "                }\r\n"
    "                return true;\r\n"
    "            }\r\n"
    "            catch (Exception ex)\r\n"
    "            {\r\n"
    "                LogManager.GetCurrentClassLogger().Error(ex, $\"UpdateSignedDataResponse8Async failed for seqNo={seqNo}\");\r\n",
    1
))

# AnyAsync - identical in both methods, same transformation, blanket count=2
edits.append((
    "                            .AnyAsync(x => x.seqNo == seqNo && x.ReplyDateTime == replyDateTime.Value);\r\n",
    "                            .AnyAsync(x => x.seqNo == seqNo && x.ReplyDateTime == replyDateTime.Value, ct);\r\n",
    2
))

# call sites with request.seqNo (lines 719 & 949) - identical, blanket count=2
edits.append((
    "            var updateSuccess = await UpdateSignedDataResponseAsync<TResponse>(request.seqNo, response);\r\n",
    "            var updateSuccess = await UpdateSignedDataResponseAsync<TResponse>(request.seqNo, response, ct);\r\n",
    2
))

# call site with response.seqNo (line 784) - unique
edits.append((
    "            var updateSuccess = await UpdateSignedDataResponseAsync<TResponse>(response.seqNo, response);\r\n",
    "            var updateSuccess = await UpdateSignedDataResponseAsync<TResponse>(response.seqNo, response, ct);\r\n",
    1
))

for i,(old,new,expect) in enumerate(edits):
    actual = text.count(old)
    assert actual == expect, f"edit #{i}: expected {expect}, found {actual}: {old!r}"
    text = text.replace(old, new)

after_open = text.count("{"); after_close = text.count("}")
with io.open(path, "w", encoding="utf-8-sig", newline="") as f:
    f.write(text)
print(f"OK UpdateSignedDataResponseAsync/8Async braces before=({before_open},{before_close}) after=({after_open},{after_close})")
