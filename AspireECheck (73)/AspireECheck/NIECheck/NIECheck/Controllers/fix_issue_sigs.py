import io
path = "IssueController.cs"
with io.open(path, "r", encoding="utf-8-sig", newline="") as f:
    text = f.read()
before_open = text.count("{"); before_close = text.count("}")

edits = []

def add(old, new, expect=1):
    edits.append((old, new, expect))

# Multi-line: DepECheck1
add(
 "        private async Task<ActionResult<ECheckTransferResponse>> DepECheck1(\r\n"
 "         ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData> request)\r\n",
 "        private async Task<ActionResult<ECheckTransferResponse>> DepECheck1(\r\n"
 "         ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData> request, CancellationToken ct = default)\r\n"
)

# Multi-line: DepECheck (public action)
add(
 "        public async Task<ActionResult</*ECheckTransferResponse*/SignedDataMultiSignatureDto>> DepECheck(\r\n"
 "        NIECheckCommon.Models.ECheckModelsG.SignedDataMultiSignatureDto signedDataMultiSignatureDto)\r\n",
 "        public async Task<ActionResult</*ECheckTransferResponse*/SignedDataMultiSignatureDto>> DepECheck(\r\n"
 "        NIECheckCommon.Models.ECheckModelsG.SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)\r\n"
)

# Single-line signatures
add("        private async Task<ActionResult<ECheck.Models.API01.ECheckTransferResponse>> UsrSigndCheck(ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData> request)\r\n",
    "        private async Task<ActionResult<ECheck.Models.API01.ECheckTransferResponse>> UsrSigndCheck(ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData> request, CancellationToken ct = default)\r\n")

add("        private async Task<ActionResult<ECheck.Models.API01.ECheckTransferResponse>> EndorseSignedCheck(ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData> request)\r\n",
    "        private async Task<ActionResult<ECheck.Models.API01.ECheckTransferResponse>> EndorseSignedCheck(ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData> request, CancellationToken ct = default)\r\n")

add("        private async Task<ActionResult<ECheck.Models.API01.ECheckTransferResponse>> DepositSignedCheck(ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData> request)\r\n",
    "        private async Task<ActionResult<ECheck.Models.API01.ECheckTransferResponse>> DepositSignedCheck(ECheckTransferRequest<ECheck.Models.API01.UserUnsignedData> request, CancellationToken ct = default)\r\n")

add("        public async Task<ActionResult<DepAccountResponse>> DepAccount([FromBody] ECheck.Models.API02.TransData transData, string destId, string? txType = null)\r\n",
    "        public async Task<ActionResult<DepAccountResponse>> DepAccount([FromBody] ECheck.Models.API02.TransData transData, string destId, string? txType = null, CancellationToken ct = default)\r\n")

add("        private async Task<ActionResult<DepAccountResponse>> DepAccount1(DepAccountRequest<ECheck.Models.API02.UserUnsignedData> request)\r\n",
    "        private async Task<ActionResult<DepAccountResponse>> DepAccount1(DepAccountRequest<ECheck.Models.API02.UserUnsignedData> request, CancellationToken ct = default)\r\n")

add("        public async Task<ActionResult</*QryTxResultResponse*/SignedDataMultiSignatureDto>> ReceiveQryTxResult(SignedDataMultiSignatureDto signedDataMultiSignatureDto)\r\n",
    "        public async Task<ActionResult</*QryTxResultResponse*/SignedDataMultiSignatureDto>> ReceiveQryTxResult(SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)\r\n")

add("        private async Task<ActionResult<QryTxResultResponse>> ReceiveQryTxResult1(QryTxResultRequest<ECheck.Models.API03.UserUnsignedData> request)\r\n",
    "        private async Task<ActionResult<QryTxResultResponse>> ReceiveQryTxResult1(QryTxResultRequest<ECheck.Models.API03.UserUnsignedData> request, CancellationToken ct = default)\r\n")

add("        private async Task<ActionResult<QryTxResultResponse>> SendQryTxResult1(QryTxResultRequest<ECheck.Models.API03.UserUnsignedData> request)\r\n",
    "        private async Task<ActionResult<QryTxResultResponse>> SendQryTxResult1(QryTxResultRequest<ECheck.Models.API03.UserUnsignedData> request, CancellationToken ct = default)\r\n")

add("        public async Task<ActionResult</*OperECheckResponse*/SignedDataMultiSignatureDto>> AlterCheck(SignedDataMultiSignatureDto signedDataMultiSignatureDto)\r\n",
    "        public async Task<ActionResult</*OperECheckResponse*/SignedDataMultiSignatureDto>> AlterCheck(SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)\r\n")

add("        private async Task<ActionResult<OperECheckResponse>> AlterCheck01(OperECheckRequest<ECheck.Models.API04.UserUnsignedData> request) // 退回\r\n",
    "        private async Task<ActionResult<OperECheckResponse>> AlterCheck01(OperECheckRequest<ECheck.Models.API04.UserUnsignedData> request, CancellationToken ct = default) // 退回\r\n")

add("        public async Task<ActionResult<MsgECheckResponse>> MsgECheck([FromBody] ECheck.Models.API05.UserUnsignedData userUnsignedData, string destId, string txType)\r\n",
    "        public async Task<ActionResult<MsgECheckResponse>> MsgECheck([FromBody] ECheck.Models.API05.UserUnsignedData userUnsignedData, string destId, string txType, CancellationToken ct = default)\r\n")

add("        private async Task<ActionResult<MsgECheckResponse>> MsgECheck1(MsgECheckRequest<ECheck.Models.API05.UserUnsignedData> request)\r\n",
    "        private async Task<ActionResult<MsgECheckResponse>> MsgECheck1(MsgECheckRequest<ECheck.Models.API05.UserUnsignedData> request, CancellationToken ct = default)\r\n")

add("        public async Task<ActionResult</*ChgECheckClrDResponse*/SignedDataMultiSignatureDto>> PresentCheck(SignedDataMultiSignatureDto signedDataMultiSignatureDto)\r\n",
    "        public async Task<ActionResult</*ChgECheckClrDResponse*/SignedDataMultiSignatureDto>> PresentCheck(SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)\r\n")

add("        private async Task<ActionResult<ChgECheckClrDResponse>> PresentCheck01(ChgECheckClrDRequest<ECheck.Models.API06.UserUnsignedData> request) // 退回\r\n",
    "        private async Task<ActionResult<ChgECheckClrDResponse>> PresentCheck01(ChgECheckClrDRequest<ECheck.Models.API06.UserUnsignedData> request, CancellationToken ct = default) // 退回\r\n")

add("        public async Task<ActionResult</*TxnECheckResponse*/SignedDataMultiSignatureDto>> QueryCheck(SignedDataMultiSignatureDto signedDataMultiSignatureDto)\r\n",
    "        public async Task<ActionResult</*TxnECheckResponse*/SignedDataMultiSignatureDto>> QueryCheck(SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)\r\n")

add("        private async Task<ActionResult<TxnECheckResponse>> QueryCheck01(TxnECheckRequest<ECheck.Models.API07.ReqUserUnsignedData> request) // 退回\r\n",
    "        private async Task<ActionResult<TxnECheckResponse>> QueryCheck01(TxnECheckRequest<ECheck.Models.API07.ReqUserUnsignedData> request, CancellationToken ct = default) // 退回\r\n")

add("        private async Task<ActionResult<TxnECheckResponse>> QueryCheck01txType01(TxnECheckRequest<ECheck.Models.API07.ReqUserUnsignedData> request) // 退回\r\n",
    "        private async Task<ActionResult<TxnECheckResponse>> QueryCheck01txType01(TxnECheckRequest<ECheck.Models.API07.ReqUserUnsignedData> request, CancellationToken ct = default) // 退回\r\n")

add("        private async Task<CheckDBEx?> ToCheck(NIECheckCommon.Models.TxListItem txListItem)\r\n",
    "        private async Task<CheckDBEx?> ToCheck(NIECheckCommon.Models.TxListItem txListItem, CancellationToken ct = default)\r\n")

add("        private async Task<ActionResult<TxnECheckResponse>> QueryCheck01txType02(TxnECheckRequest<ECheck.Models.API07.ReqUserUnsignedData> request) // 退回\r\n",
    "        private async Task<ActionResult<TxnECheckResponse>> QueryCheck01txType02(TxnECheckRequest<ECheck.Models.API07.ReqUserUnsignedData> request, CancellationToken ct = default) // 退回\r\n")

add("        public async Task<ActionResult<HoldersCheckResponse>> SendEnquery([FromBody] ECheck.Models.API08.UserUnsignedData userUnsignedData, string destId)\r\n",
    "        public async Task<ActionResult<HoldersCheckResponse>> SendEnquery([FromBody] ECheck.Models.API08.UserUnsignedData userUnsignedData, string destId, CancellationToken ct = default)\r\n")

add("        private async Task<ActionResult<HoldersCheckResponse>> SendEnquery1(HoldersCheckRequest<ECheck.Models.API08.UserUnsignedData> request)\r\n",
    "        private async Task<ActionResult<HoldersCheckResponse>> SendEnquery1(HoldersCheckRequest<ECheck.Models.API08.UserUnsignedData> request, CancellationToken ct = default)\r\n")

add("        public async Task<ActionResult</*HoldersCheckResponse*/SignedDataMultiSignatureDto>> EnqueryPayee(SignedDataMultiSignatureDto signedDataMultiSignatureDto)\r\n",
    "        public async Task<ActionResult</*HoldersCheckResponse*/SignedDataMultiSignatureDto>> EnqueryPayee(SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)\r\n")

add("        private async Task<ActionResult<HoldersCheckResponse>> EnqueryPayee01(HoldersCheckRequest<ECheck.Models.API08.UserUnsignedData> request)\r\n",
    "        private async Task<ActionResult<HoldersCheckResponse>> EnqueryPayee01(HoldersCheckRequest<ECheck.Models.API08.UserUnsignedData> request, CancellationToken ct = default)\r\n")

add("        public async Task<ActionResult<ECheck.Models.API09.UserUnsignedData>> PresentOneBank(string payeeBkCod, string nextDay)\r\n",
    "        public async Task<ActionResult<ECheck.Models.API09.UserUnsignedData>> PresentOneBank(string payeeBkCod, string nextDay, CancellationToken ct = default)\r\n")

add("        private async Task<ActionResult<Dictionary<string, ECheck.Models.API09.UserUnsignedData>>> PresentAllGroupByBankcode(string nextDay)\r\n",
    "        private async Task<ActionResult<Dictionary<string, ECheck.Models.API09.UserUnsignedData>>> PresentAllGroupByBankcode(string nextDay, CancellationToken ct = default)\r\n")

add("        public async Task<ActionResult<ECheck.Models.API09.UserUnsignedData>> PresentOneBankList([FromBody] List<CheckInfoDB> checkInfoDBList, string payeeBkCod, string nextDay)\r\n",
    "        public async Task<ActionResult<ECheck.Models.API09.UserUnsignedData>> PresentOneBankList([FromBody] List<CheckInfoDB> checkInfoDBList, string payeeBkCod, string nextDay, CancellationToken ct = default)\r\n")

add("        public async Task<ActionResult<List<CheckDBEx>>> PresentOneBankPreview(string payeeBkCod, string nextDay)\r\n",
    "        public async Task<ActionResult<List<CheckDBEx>>> PresentOneBankPreview(string payeeBkCod, string nextDay, CancellationToken ct = default)\r\n")

add("        public async Task<ActionResult<PrsnClrgReqResponse>> SendPresentOneBank([FromBody] ECheck.Models.API09.UserUnsignedData userUnsignedData, string destId)\r\n",
    "        public async Task<ActionResult<PrsnClrgReqResponse>> SendPresentOneBank([FromBody] ECheck.Models.API09.UserUnsignedData userUnsignedData, string destId, CancellationToken ct = default)\r\n")

add("        private async Task<ActionResult<PrsnClrgReqResponse>> SendPresentOneBank1(PrsnClrgReqRequest<ECheck.Models.API09.UserUnsignedData> request)\r\n",
    "        private async Task<ActionResult<PrsnClrgReqResponse>> SendPresentOneBank1(PrsnClrgReqRequest<ECheck.Models.API09.UserUnsignedData> request, CancellationToken ct = default)\r\n")

add("        public async Task<ActionResult</*PrsnClrgConfResponse*/SignedDataMultiSignatureDto>> ConfirmPresent(SignedDataMultiSignatureDto signedDataMultiSignatureDto)\r\n",
    "        public async Task<ActionResult</*PrsnClrgConfResponse*/SignedDataMultiSignatureDto>> ConfirmPresent(SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)\r\n")

add("        private async Task<ActionResult<PrsnClrgConfResponse>> ConfirmPresent01(PrsnClrgConfRequest<ECheck.Models.API10.UserUnsignedData> request) // 退回\r\n",
    "        private async Task<ActionResult<PrsnClrgConfResponse>> ConfirmPresent01(PrsnClrgConfRequest<ECheck.Models.API10.UserUnsignedData> request, CancellationToken ct = default) // 退回\r\n")

add("        private async Task<ActionResult<bool>> ProcessOnePresentFTPRecord10_1(/*PresentFTPRecord*/ PresentFTPRecordToPay presentFTPRecord)\r\n",
    "        private async Task<ActionResult<bool>> ProcessOnePresentFTPRecord10_1(/*PresentFTPRecord*/ PresentFTPRecordToPay presentFTPRecord, CancellationToken ct = default)\r\n")

add("        public async Task<ActionResult<PaidInfoReqResponse>> PaidOneBank(string paidBkCod, string nextDay)\r\n",
    "        public async Task<ActionResult<PaidInfoReqResponse>> PaidOneBank(string paidBkCod, string nextDay, CancellationToken ct = default)\r\n")

add("        private async Task<ActionResult<Dictionary<string, PaidInfoReqResponse?>?>>  PaidAllGroupByBankcode(string nextDay)\r\n",
    "        private async Task<ActionResult<Dictionary<string, PaidInfoReqResponse?>?>>  PaidAllGroupByBankcode(string nextDay, CancellationToken ct = default)\r\n")

add("        private async Task<ActionResult<ECheck.Models.API11.UserUnsignedData>> PaidOneBank0(string paidBkCod, string nextDay)\r\n",
    "        private async Task<ActionResult<ECheck.Models.API11.UserUnsignedData>> PaidOneBank0(string paidBkCod, string nextDay, CancellationToken ct = default)\r\n")

add("        public async Task<ActionResult<PaidInfoReqResponse>> SendPaidOneBank([FromBody] ECheck.Models.API11.UserUnsignedData userUnsignedData, string destId)\r\n",
    "        public async Task<ActionResult<PaidInfoReqResponse>> SendPaidOneBank([FromBody] ECheck.Models.API11.UserUnsignedData userUnsignedData, string destId, CancellationToken ct = default)\r\n")

add("        private async Task<ActionResult<PaidInfoReqResponse>> SendPaidOneBank01(PaidInfoReqRequest<ECheck.Models.API11.UserUnsignedData> request)\r\n",
    "        private async Task<ActionResult<PaidInfoReqResponse>> SendPaidOneBank01(PaidInfoReqRequest<ECheck.Models.API11.UserUnsignedData> request, CancellationToken ct = default)\r\n")

add("        private async Task<ActionResult<NoticeResponse>> CenterClose1(NoticeRequest<ECheck.Models.API12.UserUnsignedData> request)\r\n",
    "        private async Task<ActionResult<NoticeResponse>> CenterClose1(NoticeRequest<ECheck.Models.API12.UserUnsignedData> request, CancellationToken ct = default)\r\n")

add("        public async Task<ActionResult</*NoticeResponse*/SignedDataMultiSignatureDto>> ReceiveBankClose(SignedDataMultiSignatureDto signedDataMultiSignatureDto)\r\n",
    "        public async Task<ActionResult</*NoticeResponse*/SignedDataMultiSignatureDto>> ReceiveBankClose(SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)\r\n")

add("        private async Task<ActionResult<NoticeResponse>> ReceiveQryTxResult01(NoticeRequest<ECheck.Models.API12.UserUnsignedData> request) // 退回\r\n",
    "        private async Task<ActionResult<NoticeResponse>> ReceiveQryTxResult01(NoticeRequest<ECheck.Models.API12.UserUnsignedData> request, CancellationToken ct = default) // 退回\r\n")

add("        public async Task<ActionResult<SignedDataMultiSignatureDto>> RetrieveReturned(SignedDataMultiSignatureDto signedDataMultiSignatureDto)\r\n",
    "        public async Task<ActionResult<SignedDataMultiSignatureDto>> RetrieveReturned(SignedDataMultiSignatureDto signedDataMultiSignatureDto, CancellationToken ct = default)\r\n")

add("        private async Task<ActionResult<RetrieveReturnedResponse>> RetrieveReturned01(RetrieveReturnedRequest<ECheck.Models.API14x.UserUnsignedData> request) // 退回\r\n",
    "        private async Task<ActionResult<RetrieveReturnedResponse>> RetrieveReturned01(RetrieveReturnedRequest<ECheck.Models.API14x.UserUnsignedData> request, CancellationToken ct = default) // 退回\r\n")

add("        private async Task<bool> ProcessOneRetrieveReturnedRecord14_1(RetrieveReturnedCheckDetailRecord RetrieveReturnedRecord)\r\n",
    "        private async Task<bool> ProcessOneRetrieveReturnedRecord14_1(RetrieveReturnedCheckDetailRecord RetrieveReturnedRecord, CancellationToken ct = default)\r\n")

# Multi-line: SendQryTxResult (public action)
add(
 "        public async Task<ActionResult<QryTxResultResponse>> SendQryTxResult(\r\n"
 "            ECheck.Models.API03.UserUnsignedData userUnsignedData,\r\n"
 "            string destId)\r\n",
 "        public async Task<ActionResult<QryTxResultResponse>> SendQryTxResult(\r\n"
 "            ECheck.Models.API03.UserUnsignedData userUnsignedData,\r\n"
 "            string destId, CancellationToken ct = default)\r\n"
)

# Multi-line: CenterClose (public action)
add(
 "        public async Task<ActionResult<NoticeResponse>> CenterClose(\r\n"
 "            ECheck.Models.API12.UserUnsignedData userUnsignedData,\r\n"
 "            string destId, string txType)\r\n",
 "        public async Task<ActionResult<NoticeResponse>> CenterClose(\r\n"
 "            ECheck.Models.API12.UserUnsignedData userUnsignedData,\r\n"
 "            string destId, string txType, CancellationToken ct = default)\r\n"
)

for i,(old,new,expect) in enumerate(edits):
    actual = text.count(old)
    assert actual == expect, f"edit #{i}: expected {expect}, found {actual}: {old!r}"
    text = text.replace(old, new)

after_open = text.count("{"); after_close = text.count("}")
with io.open(path, "w", encoding="utf-8-sig", newline="") as f:
    f.write(text)
print(f"OK sig batch ({len(edits)} edits) braces before=({before_open},{before_close}) after=({after_open},{after_close})")
