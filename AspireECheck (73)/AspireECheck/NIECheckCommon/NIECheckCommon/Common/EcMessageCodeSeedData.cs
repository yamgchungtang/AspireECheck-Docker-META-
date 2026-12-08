using System.Collections.Generic;

namespace NIECheckCommon.Common
{
    /// <summary>
    /// V4 規格附錄三「訊息代碼表」的完整靜態清單（通訊類 A 碼 + 交易一般／申請類／交易類／查詢類／
    /// 押標金類／通知類／提示類／ALL 共 9 組，309 筆），逐字抄錄自 V4 規格書 P.187-P.201，用於產生
    /// EC04（交易回應代碼檔 txnerrorcode.txt）。
    /// </summary>
    /// <remarks>
    /// <para><strong>交易類別代碼（<see cref="EcMessageCodeEntry.TxCategoryCode"/>）的對應判斷：</strong></para>
    /// <para>
    /// EC04 規格的「交易類別代碼」欄位僅列舉 8 個值：0000=ALL、1000=通訊類、2000=交易類、3000=查詢類、
    /// 4000=押標金類、5000=通知類、6000=提示類、7000=其他類。但附錄三原始表格的「類別名稱」欄實際出現
    /// 9 種標籤：通訊類、交易一般、申請類、交易類、ALL、查詢類、押標金類、通知類、提示類 —— 其中
    /// 「交易一般」（0130-0372，一般欄位格式驗證錯誤）與「申請類」（0081-0093，利益償還/融資等申請類
    /// 交易錯誤）並非 EC04 列舉值的字面對應。這兩組與附錄三本身已標示為「交易類」的 1071-1165 一樣，
    /// 性質上都是交易驗證錯誤而非通訊/查詢/押標金/通知/提示類，因此這裡統一併入 2000（交易類）這個
    /// 既有列舉值，而非自行發明新的分類代碼。這是本次整理時做的判斷，不是規格書字面寫出的對照表，
    /// 需要時可與票交所/本所再確認是否要另外切分。
    /// </para>
    /// <para>目前附錄三沒有任何項目落在 7000（其他類），所以該列舉值暫無資料。</para>
    /// </remarks>
    public static class EcMessageCodeSeedData
    {
        public static IReadOnlyList<EcMessageCodeEntry> All { get; } = new List<EcMessageCodeEntry>
        {
            new EcMessageCodeEntry("1000", "E", "A001", "HTTP Header Content-Type 錯誤"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A002", "HTTP Header X-sourceID 缺失或格式錯誤"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A003", "HTTP Header X-seqNo 缺失或格式錯誤"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A004", "HTTPS mTLS 憑證未提供或憑證格式錯誤"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A005", "HTTPS mTLS 憑證驗證失敗"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A006", "HTTP 訊息內容非 JSON 格式"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A007", "HTTP 訊息內容不符合 JWS 格式"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A008", "HTTP 訊息內容不符合押碼訊息格式"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A011", "HTTP 回應 Header Content-Type 錯誤"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A012", "HTTP 回應訊息內容非 JSON 格式"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A013", "HTTP 回應訊息內容不符合 JWS 格式"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A014", "HTTP 回應訊息控制項與請求訊息不一致"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A015", "API 不存在"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A030", "訊息發送單位代號(sourceID)缺失或格式不符"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A031", "訊息接收單位代號(destID)缺失或格式不符"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A032", "系統交易編號(seqNo)缺失或格式不符"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A033", "發送訊息時間(txDateTime)缺失或格式不符"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A034", "發送訊息時間(txDateTime)範圍不符，須為當日交易"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A035", "交易重送(flagType)缺失或格式不符"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A036", "交易類別(txType)缺失或格式不符"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A037", "交易資料內容(TransData)缺失或格式不符"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A101", "訊息簽章驗證時，發生例外狀況，交易失敗"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A102", "訊息簽章驗證失敗"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A103", "訊息簽章演算法與規範不符"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A104", "訊息內容 JWS 的 payload 解碼失敗"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A105", "簽章金鑰與訊息發送單位不符"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A106", "平台無有效簽章憑證"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A107", "平台訊息簽章失敗"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A111", "訊息押碼驗證時，發生例外狀況，交易失敗"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A112", "訊息押碼驗證失敗"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A113", "訊息押碼演算法與規範不符"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A114", "訊息內容押碼的 payload 解碼失敗"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A115", "押碼金鑰與訊息發送單位不符"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A116", "業者無有效押碼金鑰"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A117", "平台訊息押碼失敗"), // 通訊類
            new EcMessageCodeEntry("1000", "I", "A201", "交易正在處理中，請稍後以同訊息序號 seqNo 取回結果"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A202", "重送交易內容與原交易內容不符"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A203", "交易控制項欄位 txType 內容不正確"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A204", "訊息發送單位代號不存在或未啟用"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A205", "訊息發送單位非操作金融機構"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A206", "訊息接收單位代號不存在或未啟用"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A207", "交易系統編號重複錯誤"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A208", "重送交易非交易類或申請類 API"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A209", "訊息發送單位非交易發動單位的操作行"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A211", "參加單位代號不存在，開關機失敗"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A212", "應用系統代碼錯誤，開關機失敗"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A213", "應用系統代碼所屬交易暫停服務"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A214", "時間戳格式錯誤或不可為空白，開關機失敗"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A215", "時間戳非當日時間，開關機失敗"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A216", "開關機類型(type)格式錯誤或不可為空白，開關機失敗"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A217", "原交易不存在"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A218", "原交易非交易類與申請類交易"), // 通訊類
            new EcMessageCodeEntry("1000", "I", "A219", "原交易正在處理中，請稍後請求"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A301", "存取訊息時，發生例外狀況"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A302", "交易主機服務時，發生例外狀況"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A303", "交易發送收受單位失敗或回應逾時"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A304", "交易收受單位回應逾時"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A305", "交易收受單位回應失敗"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A306", "交易收受單位回應訊息錯誤"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A307", "訊息接收單位非操作金融機構"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A308", "交易收受單位回應訊息驗章失敗"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A991", "訊息發送單位暫停服務"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A992", "採購網系統暫停服務"), // 通訊類
            new EcMessageCodeEntry("1000", "E", "A993", "電子支票平台系統暫停服務"), // 通訊類
            new EcMessageCodeEntry("2000", "E", "0130", "發票人簽章(userSignedSignature)格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0131", "背書人簽章(endorserSignedSignature)格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0132", "改存電子支票資訊(depositCheckInfo)格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0133", "退回電子支票資訊(returnCheckInfo)格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0134", "交易無需簽章資訊(userUnsignedData)格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0135", "發票人簽章不符合 PKCS#7 簽章格式"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0136", "背書人簽章不符合 PKCS#7 簽章格式"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0137", "發票人/背書人簽章內容(signedPayload)格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0138", "電子支票基本資訊格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0139", "發票日格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0140", "幣別代號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0141", "金額格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0142", "付款行代號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0143", "付款行代號不存在或與訊息發送單位不符"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0144", "付款帳號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0145", "支票號碼格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0146", "支票號碼後 7 碼不可為[0000000]"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0147", "支票種類格式不符或不可為空白或內容不正確"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0148", "執票人資訊格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0149", "提示行代號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0151", "執票人帳號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0152", "執票人身分識別碼格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0153", "執票人身分資訊格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0154", "發票人簽章值格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0155", "背書人資訊格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0156", "背書銀行代號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0157", "背書銀行代號不存在或與訊息發送單位不符"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0158", "背書人銀行帳號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0159", "背書人戶名格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0160", "被背書人資訊格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0161", "被背書銀行代號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0163", "被背書人帳號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0164", "被背書人身分識別碼格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0165", "被背書人身分資訊格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0166", "前手簽章值格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0167", "改存後執票人資訊格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0168", "改存銀行代號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0169", "改存執票人帳號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0170", "改存執票人戶名格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0171", "改存執票人統編格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0172", "退回前手資訊格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0173", "退回前手戶名格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0174", "退回前手銀行代號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0175", "退回前手銀行帳號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0176", "支票資訊格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0177", "是否禁止背書轉讓格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0178", "付款地格式不符或不可為空白或內容不正確"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0179", "付款行名稱格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0180", "付款行電話格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0181", "發票人戶名格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0182", "發票地格式不符或不可為空白或內容不正確"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0183", "標案金資料格式不符"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0184", "標案案號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0185", "招標機關代碼格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0186", "招標機關統一編號格式不符"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0187", "招標機關名稱格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0188", "招標傳輸次數格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0189", "標案名稱格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0190", "投標廠商統一編號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0191", "投標廠商入帳帳號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0192", "投標廠商名稱格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0193", "招標機關銀行代號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0194", "招標機關銀行帳號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0195", "單據資料格式不符"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0196", "單據名稱格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0197", "單據號碼格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0198", "單據日期格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0199", "本行支票跨機構資訊格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0200", "申購者姓名格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0201", "申購者統編格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0202", "申購目的及用途代碼格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0203", "申購目的及用途說明格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0204", "附言欄/補充記載資訊格式不符"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0205", "發票人/背書人簽章 IP 位址格式不符"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0206", "背書歷程格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0207", "背書歷程的背書人資訊格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0208", "背書歷程的背書人戶名格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0209", "背書歷程的背書人銀行代號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0210", "背書歷程的背書人銀行帳號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0211", "背書歷程的被背書人資訊格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0212", "背書歷程的被背書人銀行代號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0213", "背書歷程的被背書人銀行帳號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0214", "背書歷程的被背書人身分識別代碼格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0215", "背書歷程的被背書人身分資訊格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0216", "背書歷程的退回備註格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0218", "原交易的發動銀行代號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0219", "原交易的系統交易編號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0220", "原交易的交易日期時間格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0221", "融資註記資訊格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0222", "融資銀行代號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0223", "融資備償專戶帳號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0224", "融資申請人 ID 格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0225", "補充記載資訊格式不符"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0226", "提示日期格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0227", "押標金返還資料格式不符"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0228", "押標金返還票面金額格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0229", "返還押標金投標廠商統一編號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0230", "返還押標金投標廠商入帳帳號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0231", "交易結果格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0232", "查詢人角色格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0233", "查詢人銀行代號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0234", "查詢人銀行帳號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0235", "查詢人銀行戶名格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0236", "查詢日期類別格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0237", "查詢日期起日格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0238", "查詢日期迄日格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0239", "查詢指定支票資訊格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0240", "查詢提示行代號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0241", "查詢執票人帳號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0242", "查詢執票人身分識別代碼格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0243", "查詢執票人身分資訊格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0244", "查詢回覆執票人戶名格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0245", "查詢回覆提示行代號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0250", "FTP 應提示明細資料內容有誤"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0251", "FTP 應提示明細檔名格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0252", "FTP 應提示明細檔時間戳記格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0253", "提示回覆筆數格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0254", "提示回覆總金額格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0255", "提示回覆交換日格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0256", "提示回覆提示行代號格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0257", "FTP 提示回覆檔名格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0258", "FTP 提示回覆檔時間戳記格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0260", "FTP 提回付款明細資料內容有誤"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0261", "FTP 提回付款明細檔名格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0262", "應提回付款明細檔時間戳記格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0263", "押標金資訊不可使用在非本行支票"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0264", "轉讓日期日格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0265", "提示銀行代號不存在或與訊息發送單位不符"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0266", "查詢銀行代號不存在或與訊息發送單位不符"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0267", "押標金有效截止日期格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0268", "遮罩戶名格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0361", "交易支票不在資料庫中，請您確認輸入資料無誤"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0362", "提示行代號不存在"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0363", "被背書銀行代號不存在"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0364", "交易接收銀行暫停服務，交易失敗"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0365", "交易接收銀行逾時未回應，系統判定交易失敗"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0366", "資料無法正確判讀"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0367", "發生資料存取錯誤，請洽詢相關單位"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0368", "不明錯誤發生，請洽詢相關單位"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0369", "作廢與交易結果通知之原交易識別資訊格式不符或不可為空白"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0370", "改存交易銀行代號不存在"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0371", "退回銀行代號不存在"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0372", "提回銀行代號不存在"), // 交易一般
            new EcMessageCodeEntry("2000", "E", "0081", "無此張支票，無法執行申請"), // 申請類
            new EcMessageCodeEntry("2000", "E", "0082", "支票基本票況不允許執行此申請交易"), // 申請類
            new EcMessageCodeEntry("2000", "E", "0083", "非電子支票權利銀行，不允許執行此申請交易"), // 申請類
            new EcMessageCodeEntry("2000", "E", "0084", "融資銀行代號非執票人銀行代號"), // 申請類
            new EcMessageCodeEntry("2000", "E", "0085", "提示日期不可小於當日或發票日"), // 申請類
            new EcMessageCodeEntry("2000", "E", "0086", "支票基本資訊不符，無法執行申請"), // 申請類
            new EcMessageCodeEntry("2000", "E", "0087", "融資銀行代號不存在"), // 申請類
            new EcMessageCodeEntry("2000", "E", "0088", "發票日未到期，無法申請當日提示"), // 申請類
            new EcMessageCodeEntry("2000", "E", "0089", "本行支票不提供融資服務"), // 申請類
            new EcMessageCodeEntry("2000", "E", "0090", "本行支票不提供撤銷付款委託"), // 申請類
            new EcMessageCodeEntry("2000", "E", "0091", "非本行支票不提供利益償行"), // 申請類
            new EcMessageCodeEntry("2000", "E", "0092", "利益償行執票行與支票執票行不符"), // 申請類
            new EcMessageCodeEntry("2000", "E", "0093", "利益償行執票人帳號與支票執票人帳號不符"), // 申請類
            new EcMessageCodeEntry("0000", "I", "0000", "交易成功"), // ALL
            new EcMessageCodeEntry("3000", "E", "0010", "戶名暫無法顯示"), // 查詢類
            new EcMessageCodeEntry("3000", "E", "0011", "非支票相關人無法查詢"), // 查詢類
            new EcMessageCodeEntry("3000", "E", "0012", "查無此支票資訊"), // 查詢類
            new EcMessageCodeEntry("3000", "E", "0013", "身份識別資訊比對失敗或處理異常"), // 查詢類
            new EcMessageCodeEntry("3000", "E", "0015", "日期範圍不符，自查詢日起回溯三年內"), // 查詢類
            new EcMessageCodeEntry("3000", "E", "0016", "查詢日期區間超過三個月"), // 查詢類
            new EcMessageCodeEntry("3000", "E", "0017", "交易結果查詢查無原交易"), // 查詢類
            new EcMessageCodeEntry("3000", "E", "0018", "查無符合的電子支票資訊"), // 查詢類
            new EcMessageCodeEntry("3000", "E", "0019", "帳號與身分識別資訊不相符"), // 查詢類
            new EcMessageCodeEntry("3000", "I", "0020", "查詢結果僅提供前 500 筆支票資訊"), // 查詢類
            new EcMessageCodeEntry("3000", "E", "0021", "查詢日期區間起迄不合理"), // 查詢類
            new EcMessageCodeEntry("3000", "E", "0022", "第三方查詢回應訊息錯誤"), // 查詢類
            new EcMessageCodeEntry("2000", "E", "1071", "支票幣別代碼不符"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1072", "支票金額不得小於 1 或超過一百億"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1073", "發票日期不得小於票交所系統日"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1074", "該支票已存在，無法重複開票"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1075", "轉讓日期不可大於當日"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1076", ""), // 交易類
            new EcMessageCodeEntry("2000", "E", "1077", "執票人/被背書人/改存身分識別碼填入與身分識別資訊不符"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1078", "支票禁止背書轉讓"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1079", "改存交易執票人統編與原執票人不符"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1080", "支票票況不允許執行背書轉讓"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1081", "支票票況不允許執行改存"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1082", "前手簽章值與平台紀錄不符"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1083", "非電子支票權利人，不得背書轉讓"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1084", "非電子支票權利人，不得改存"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1085", "轉讓已超過 10 次，不得背書轉讓"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1086", "非電子支票發票人，不得撤銷付款委託"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1087", "經退票之電子支票，不得退回"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1088", "支票基本資訊與平台紀錄不符"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1090", "無此帳戶"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1091", "此帳戶為結清戶"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1092", "此帳戶為拒往戶"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1093", "此帳戶為靜止戶/凍結戶"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1094", "此帳戶為死亡戶"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1095", "此帳戶為警示戶/衍生管制帳戶"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1096", "此帳戶為特定帳戶，不得收受電子支票"), // 交易類
            new EcMessageCodeEntry("2000", "I", "1097", "該支票處理中，無法重複登錄"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1098", "支票號碼不存在或錯誤"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1111", "執票人/被背書人/改存身分識別碼，未填"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1112", "執票人/被背書人/改存身分識別資訊，未填"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1113", "執票人/被背書人/改存身分識別資訊內容有誤"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1114", "執票人/被背書人/改存身分識別核對不正確"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1161", "單據資料內容有誤"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1162", "單據夾帶檔有誤"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1163", "發票日不得小於當日"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1164", "背書歷程資訊錯誤"), // 交易類
            new EcMessageCodeEntry("2000", "E", "1165", "被背書人不得為前一手背書人"), // 交易類
            new EcMessageCodeEntry("4000", "E", "1201", "無此標案資訊"), // 押標金類
            new EcMessageCodeEntry("4000", "E", "1202", "標案無須繳納押標金"), // 押標金類
            new EcMessageCodeEntry("4000", "E", "1203", "標案未提供電子支票繳納押標金"), // 押標金類
            new EcMessageCodeEntry("4000", "E", "1204", "本案已截止投標"), // 押標金類
            new EcMessageCodeEntry("4000", "E", "1205", "標案已更正待重新公告"), // 押標金類
            new EcMessageCodeEntry("4000", "E", "1206", "標案已取消採購"), // 押標金類
            new EcMessageCodeEntry("5000", "I", "4001", "開機成功"), // 通知類
            new EcMessageCodeEntry("5000", "I", "4002", "關機成功"), // 通知類
            new EcMessageCodeEntry("5000", "E", "4003", "開機失敗"), // 通知類
            new EcMessageCodeEntry("5000", "E", "4004", "關機失敗"), // 通知類
            new EcMessageCodeEntry("6000", "E", "7001", "提示交換明細檔資料尾錄筆數不符"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7002", "提示交換明細檔資料尾錄金額不符"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7003", "提出檔無法讀取"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7004", "解壓縮提出檔錯誤"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7005", "提出檔解密錯誤"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7006", "找不到對應資料檔案"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7007", "對應提示交換資料檔格式錯誤"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7008", "提示交換日期錯誤"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7009", "提示筆數與檔案不一致"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7010", "提示總金額與檔案不一致"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7011", "資料首錄交換日格式錯誤"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7012", "資料首錄提示行代碼不符"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7013", "資料首錄交換日不符"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7021", "資料尾錄筆數格式錯誤"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7022", "資料尾錄金額格式錯誤"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7031", "找不到指定電子支票"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7032", "支票票況不允許執行作業"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7033", "電子支票金額不符"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7034", "單筆資料長度錯誤"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7035", "單筆資料格式錯誤"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7040", "提出行與平台託收存入行資料不符"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7045", "付款行與平台資料不符"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7046", "發票人帳號與平台資料不符"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7047", "支票種類與平台資料不符"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7048", "發票日與平台資料不符"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7049", "發票日與電子支票資料不符"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7050", "支票未到期不允許提示"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7051", "支票到期日已超過提示期限"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7052", "付款地區不允許提示"), // 提示類
            new EcMessageCodeEntry("6000", "E", "7999", "未知型態錯誤"), // 提示類
        };
    }

    /// <summary>
    /// 附錄三「訊息代碼表」單筆項目：交易類別代碼（EC04 列舉值）、狀態碼（E/I）、交易回應代碼、交易狀況說明。
    /// </summary>
    public class EcMessageCodeEntry
    {
        public EcMessageCodeEntry(string txCategoryCode, string statusCode, string txErrorCode, string description)
        {
            TxCategoryCode = txCategoryCode;
            StatusCode = statusCode;
            TxErrorCode = txErrorCode;
            Description = description;
        }

        /// <summary> 交易類別代碼（4 碼）：0000=ALL、1000=通訊類、2000=交易類、3000=查詢類、4000=押標金類、5000=通知類、6000=提示類、7000=其他類。 </summary>
        public string TxCategoryCode { get; }

        /// <summary> 狀態碼：E=error、I=info。 </summary>
        public string StatusCode { get; }

        /// <summary> 交易回應代碼（4 碼，可能為純數字或字母+數字，如 "A001"）。 </summary>
        public string TxErrorCode { get; }

        /// <summary> 交易狀況說明。 </summary>
        public string Description { get; }
    }
}
