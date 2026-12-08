using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NIECheckCommon.Models
{
    /// <summary>
    /// 交易狀態代碼字典
    /// Transaction Status Codes Dictionary
    /// </summary>
    public static class TransactionStatusCodes
    {
        /// <summary>
        /// 狀態代碼類型
        /// </summary>
        public enum StatusType
        {
            /// <summary>
            /// 錯誤
            /// </summary>
            Error,

            /// <summary>
            /// 資訊
            /// </summary>
            Info
        }

        /// <summary>
        /// 狀態代碼資訊
        /// </summary>
        public class StatusInfo
        {
            /// <summary>
            /// 狀態代碼 (Serial NO)
            /// </summary>
            public string Code { get; set; } = string.Empty;

            /// <summary>
            /// 狀態類型 (E:錯誤, I:資訊)
            /// </summary>
            public StatusType Type { get; set; }

            /// <summary>
            /// 類別名稱
            /// </summary>
            public string Category { get; set; } = string.Empty;

            /// <summary>
            /// 交易狀況說明
            /// </summary>
            public string Description { get; set; } = string.Empty;

            /// <summary>
            /// 是否為錯誤
            /// </summary>
            public bool IsError => Type == StatusType.Error;

            /// <summary>
            /// 是否為資訊
            /// </summary>
            public bool IsInfo => Type == StatusType.Info;
        }

        /// <summary>
        /// 所有狀態代碼字典
        /// Key: 狀態代碼, Value: 狀態資訊
        /// </summary>
        public static readonly Dictionary<string, StatusInfo> Codes = new()
        {
            // 通訊類
            ["A030"] = new() { Code = "A030", Type = StatusType.Error, Category = "通訊類", Description = "參加單位代號格式不符或參加單位不存在" },
            ["A031"] = new() { Code = "A031", Type = StatusType.Error, Category = "通訊類", Description = "交易發送時間(RqTimeStamp)格式錯誤" },
            ["A032"] = new() { Code = "A032", Type = StatusType.Error, Category = "通訊類", Description = "交易發送時間(RqTimeStamp)範圍不符，須為當日交易" },
            ["A101"] = new() { Code = "A101", Type = StatusType.Error, Category = "通訊類", Description = "訊息簽章驗證時，發生例外狀況，交易失敗" },
            ["A102"] = new() { Code = "A102", Type = StatusType.Error, Category = "通訊類", Description = "訊息簽章驗證失敗" },
            ["A103"] = new() { Code = "A103", Type = StatusType.Error, Category = "通訊類", Description = "訊息簽章演算法與規範不符" },
            ["A109"] = new() { Code = "A109", Type = StatusType.Error, Category = "通訊類", Description = "MAC 檢核有誤" },
            ["A201"] = new() { Code = "A201", Type = StatusType.Error, Category = "通訊類", Description = "交易正在處理中，請稍後以同訊息序號 txNO 或 SeqNo 取回結果" },
            ["A202"] = new() { Code = "A202", Type = StatusType.Error, Category = "通訊類", Description = "發送交易不存在" },
            ["A211"] = new() { Code = "A211", Type = StatusType.Error, Category = "通訊類", Description = "參加單位代號不存在，開關機失敗" },
            ["A212"] = new() { Code = "A212", Type = StatusType.Error, Category = "通訊類", Description = "應用系統代碼錯誤，開關機失敗" },
            ["A213"] = new() { Code = "A213", Type = StatusType.Error, Category = "通訊類", Description = "應用系統代碼所屬交易暫停服務" },
            ["A301"] = new() { Code = "A301", Type = StatusType.Error, Category = "通訊類", Description = "存取訊息時，發生例外狀況" },
            ["A302"] = new() { Code = "A302", Type = StatusType.Error, Category = "通訊類", Description = "交易主機服務時，發生例外狀況" },
            ["A303"] = new() { Code = "A303", Type = StatusType.Error, Category = "通訊類", Description = "交易主機無法正確連結，交易處理中" },
            ["A991"] = new() { Code = "A991", Type = StatusType.Error, Category = "通訊類", Description = "銀行暫停服務" },
            ["A992"] = new() { Code = "A992", Type = StatusType.Error, Category = "通訊類", Description = "採購網系統暫停服務" },
            ["A993"] = new() { Code = "A993", Type = StatusType.Error, Category = "通訊類", Description = "電子支票平台系統暫停服務" },

            // 交易一般
            ["0131"] = new() { Code = "0131", Type = StatusType.Error, Category = "交易一般", Description = "指定欄位為必要欄位[{0}]，不可為空值" },
            ["0132"] = new() { Code = "0132", Type = StatusType.Error, Category = "交易一般", Description = "傳送資料格式不符" },
            ["0133"] = new() { Code = "0133", Type = StatusType.Error, Category = "交易一般", Description = "發票日格式不符或不可為空白" },
            ["0134"] = new() { Code = "0134", Type = StatusType.Error, Category = "交易一般", Description = "轉讓日格式不符或不可為空白" },
            ["0135"] = new() { Code = "0135", Type = StatusType.Error, Category = "交易一般", Description = "幣別代號格式不符或不可為空白" },
            ["0136"] = new() { Code = "0136", Type = StatusType.Error, Category = "交易一般", Description = "銀行代號格式不符或不可為空白" },
            ["0137"] = new() { Code = "0137", Type = StatusType.Error, Category = "交易一般", Description = "銀行帳號格式不符或不可為空白" },
            ["0138"] = new() { Code = "0138", Type = StatusType.Error, Category = "交易一般", Description = "票據號碼格式不符或不可為空白" },
            ["0139"] = new() { Code = "0139", Type = StatusType.Error, Category = "交易一般", Description = "票據種類格式不符或不可為空白" },
            ["0140"] = new() { Code = "0140", Type = StatusType.Error, Category = "交易一般", Description = "票據樣式格式不符或不可為空白" },
            ["0141"] = new() { Code = "0141", Type = StatusType.Error, Category = "交易一般", Description = "提示日期格式不符或不可為空白" },
            ["0142"] = new() { Code = "0142", Type = StatusType.Error, Category = "交易一般", Description = "提示/回覆筆數格式不符或不可為空白" },
            ["0143"] = new() { Code = "0143", Type = StatusType.Error, Category = "交易一般", Description = "提示/確認回覆檔名格式不符或不可為空白" },
            ["0160"] = new() { Code = "0160", Type = StatusType.Error, Category = "交易一般", Description = "押標金資料欄位格式不符或不可為空白" },
            ["0161"] = new() { Code = "0161", Type = StatusType.Error, Category = "交易一般", Description = "押標金欄位標案案號格式不符或不可為空白" },
            ["0162"] = new() { Code = "0162", Type = StatusType.Error, Category = "交易一般", Description = "押標金欄位招標機關代碼格式不符或不可為空白" },
            ["0163"] = new() { Code = "0163", Type = StatusType.Error, Category = "交易一般", Description = "押標金欄位招標機關統一編號格式不符或不可為空白" },
            ["0164"] = new() { Code = "0164", Type = StatusType.Error, Category = "交易一般", Description = "押標金欄位招標傳輸次數格式不符或不可為空白" },
            ["0165"] = new() { Code = "0165", Type = StatusType.Error, Category = "交易一般", Description = "押標金欄位投標廠商統一編號格式不符或不可為空白" },
            ["0166"] = new() { Code = "0166", Type = StatusType.Error, Category = "交易一般", Description = "押標金欄位投標廠入帳帳號格式不符或不可為空白" },
            ["0171"] = new() { Code = "0171", Type = StatusType.Error, Category = "交易一般", Description = "開立票據需具備付款銀行名稱，開票失敗" },
            ["0172"] = new() { Code = "0172", Type = StatusType.Error, Category = "交易一般", Description = "開立票據需具備付款地資料代碼，開票失敗" },
            ["0173"] = new() { Code = "0173", Type = StatusType.Error, Category = "交易一般", Description = "開立票據需具備付款銀行電話，開票失敗" },
            ["0174"] = new() { Code = "0174", Type = StatusType.Error, Category = "交易一般", Description = "是否禁止背書轉讓形式不符" },
            ["0175"] = new() { Code = "0175", Type = StatusType.Error, Category = "交易一般", Description = "電子支票簽章驗證錯誤" },
            ["0176"] = new() { Code = "0176", Type = StatusType.Error, Category = "交易一般", Description = "交易傳送資料有誤" },
            ["0180"] = new() { Code = "0180", Type = StatusType.Error, Category = "交易一般", Description = "本所並無發送此交易[{0}]" },
            ["0181"] = new() { Code = "0181", Type = StatusType.Error, Category = "交易一般", Description = "已超過五十秒未回應。系統判斷時間為[{0}]" },
            ["0182"] = new() { Code = "0182", Type = StatusType.Error, Category = "交易一般", Description = "交易訊息不明" },
            ["0191"] = new() { Code = "0191", Type = StatusType.Error, Category = "交易一般", Description = "參加單位格式不符" },
            ["0192"] = new() { Code = "0192", Type = StatusType.Error, Category = "交易一般", Description = "票據號碼後 7 碼不可為[0000000]" },
            ["0193"] = new() { Code = "0193", Type = StatusType.Error, Category = "交易一般", Description = "背書人資料格不符" },
            ["0194"] = new() { Code = "0194", Type = StatusType.Error, Category = "交易一般", Description = "押標金資料格不符" },
            ["0361"] = new() { Code = "0361", Type = StatusType.Error, Category = "交易一般", Description = "所查票據不在資料庫中，請您確認輸入資料無誤。" },
            ["0362"] = new() { Code = "0362", Type = StatusType.Error, Category = "交易一般", Description = "資料無法正確判讀。" },
            ["0363"] = new() { Code = "0363", Type = StatusType.Error, Category = "交易一般", Description = "不明錯誤發生，請洽詢相關單位。" },

            // 成功代碼
            ["0000"] = new() { Code = "0000", Type = StatusType.Info, Category = "ALL", Description = "交易成功！" },

            // 查詢類
            ["0010"] = new() { Code = "0010", Type = StatusType.Error, Category = "查詢類", Description = "查無戶名" },
            ["0011"] = new() { Code = "0011", Type = StatusType.Error, Category = "查詢類", Description = "非票據相關人無法查詢" },
            ["0012"] = new() { Code = "0012", Type = StatusType.Error, Category = "查詢類", Description = "查無此票據資訊" },
            ["0013"] = new() { Code = "0013", Type = StatusType.Error, Category = "查詢類", Description = "日期範圍不符，自查詢日起回溯一年內" },
            ["0014"] = new() { Code = "0014", Type = StatusType.Error, Category = "查詢類", Description = "日期範圍不符，自查詢日起回溯一年內及自查詢日起未來一至七日內" },
            ["0015"] = new() { Code = "0015", Type = StatusType.Error, Category = "查詢類", Description = "日期範圍不符，自查詢日起指定未來一至七日內" },
            ["0016"] = new() { Code = "0016", Type = StatusType.Error, Category = "查詢類", Description = "日期範圍不符，自查詢最近一年內" },
            ["0017"] = new() { Code = "0017", Type = StatusType.Error, Category = "查詢類", Description = "日期範圍不符，非台灣票據交換所系統當日時間" },
            ["0051"] = new() { Code = "0051", Type = StatusType.Error, Category = "查詢類", Description = "帳號與身份識別資訊相符!" },
            ["0052"] = new() { Code = "0052", Type = StatusType.Error, Category = "查詢類", Description = "帳號與身份識別資訊不相符!" },

            // 服務類
            ["0081"] = new() { Code = "0081", Type = StatusType.Error, Category = "服務類", Description = "付款銀行代號不可為空白值或格式不符" },
            ["0082"] = new() { Code = "0082", Type = StatusType.Error, Category = "服務類", Description = "付款帳號不可為空白值或格式不符" },
            ["0083"] = new() { Code = "0083", Type = StatusType.Error, Category = "服務類", Description = "扣款銀行代號不可為空白值或格式不符" },
            ["0084"] = new() { Code = "0084", Type = StatusType.Error, Category = "服務類", Description = "扣款帳號不可為空白值或格式不符" },
            ["0085"] = new() { Code = "0085", Type = StatusType.Error, Category = "服務類", Description = "背書人銀行代號不可為空白或格式不符" },
            ["0086"] = new() { Code = "0086", Type = StatusType.Error, Category = "服務類", Description = "被背書人銀行代號不可為空白值或格式不符" },
            ["0087"] = new() { Code = "0087", Type = StatusType.Error, Category = "服務類", Description = "被背書人帳號不可為空白值或格式不符" },
            ["0088"] = new() { Code = "0088", Type = StatusType.Error, Category = "服務類", Description = "票據號碼後 7 碼需為阿拉伯數字" },
            ["0091"] = new() { Code = "0091", Type = StatusType.Error, Category = "服務類", Description = "票據發票日有誤" },
            ["0092"] = new() { Code = "0092", Type = StatusType.Error, Category = "服務類", Description = "提示日期不可為空白" },
            ["0093"] = new() { Code = "0093", Type = StatusType.Error, Category = "服務類", Description = "提示金額不可為空白" },
            ["0094"] = new() { Code = "0094", Type = StatusType.Error, Category = "服務類", Description = "提示交換日期不可為空白" },
            ["0095"] = new() { Code = "0095", Type = StatusType.Error, Category = "服務類", Description = "確認回覆檔時間戳記不可為空白" },
            ["0096"] = new() { Code = "0096", Type = StatusType.Error, Category = "服務類", Description = "不允許申請此類交易" },

            // 交易類
            ["1071"] = new() { Code = "1071", Type = StatusType.Error, Category = "交易類", Description = "非電子支票權利人[{0}]，不得存入託收登錄。" },
            ["1072"] = new() { Code = "1072", Type = StatusType.Error, Category = "交易類", Description = "非電子支票權利人[{0}]，不得背書轉讓登錄。" },
            ["1080"] = new() { Code = "1080", Type = StatusType.Error, Category = "交易類", Description = "票據種類有誤" },
            ["1081"] = new() { Code = "1081", Type = StatusType.Error, Category = "交易類", Description = "票據號碼長度不符" },
            ["1082"] = new() { Code = "1082", Type = StatusType.Error, Category = "交易類", Description = "票據號碼 7 碼需為阿拉伯數字" },
            ["1083"] = new() { Code = "1083", Type = StatusType.Error, Category = "交易類", Description = "票據發票日期不得小於票交所系統日一年" },
            ["1084"] = new() { Code = "1084", Type = StatusType.Error, Category = "交易類", Description = "票據發票日期不得超過票交所系統日七年" },
            ["1085"] = new() { Code = "1085", Type = StatusType.Error, Category = "交易類", Description = "銀行單位代碼尚未於本所系統中登記" },
            ["1086"] = new() { Code = "1086", Type = StatusType.Error, Category = "交易類", Description = "銀行單位代碼錯誤" },
            ["1090"] = new() { Code = "1090", Type = StatusType.Error, Category = "交易類", Description = "銀行託收存入帳號不存在" },
            ["1091"] = new() { Code = "1091", Type = StatusType.Error, Category = "交易類", Description = "此帳戶為結清戶" },
            ["1092"] = new() { Code = "1092", Type = StatusType.Error, Category = "交易類", Description = "此帳戶為拒往戶" },
            ["1093"] = new() { Code = "1093", Type = StatusType.Error, Category = "交易類", Description = "此帳戶為靜止戶/凍結戶" },
            ["1094"] = new() { Code = "1094", Type = StatusType.Error, Category = "交易類", Description = "此帳戶為死亡戶" },
            ["1095"] = new() { Code = "1095", Type = StatusType.Error, Category = "交易類", Description = "此帳戶為警示戶/警衍戶" },
            ["1096"] = new() { Code = "1096", Type = StatusType.Error, Category = "交易類", Description = "此帳戶為特定帳戶，不得收受電子支票" },
            ["1097"] = new() { Code = "1097", Type = StatusType.Error, Category = "交易類", Description = "該票據已存在，無法重複開票" },
            ["1098"] = new() { Code = "1098", Type = StatusType.Error, Category = "交易類", Description = "該票據處理中，無法重複登錄。" },
            ["1099"] = new() { Code = "1099", Type = StatusType.Error, Category = "交易類", Description = "票據號碼不存在或錯誤" },
            ["1100"] = new() { Code = "1100", Type = StatusType.Error, Category = "交易類", Description = "票據種類不符" },
            ["1101"] = new() { Code = "1101", Type = StatusType.Error, Category = "交易類", Description = "票據幣別代碼不符" },
            ["1111"] = new() { Code = "1111", Type = StatusType.Error, Category = "交易類", Description = "票據金額不得超過一百億" },
            ["1112"] = new() { Code = "1112", Type = StatusType.Error, Category = "交易類", Description = "執票人/被背書人身份識別碼，未填" },
            ["1113"] = new() { Code = "1113", Type = StatusType.Error, Category = "交易類", Description = "執票人/被背書人身份資訊，未填" },
            ["1114"] = new() { Code = "1114", Type = StatusType.Error, Category = "交易類", Description = "執票人/被背書人身份資訊內容有誤" },
            ["1116"] = new() { Code = "1116", Type = StatusType.Error, Category = "交易類", Description = "執票人/被背書人身份識別碼填入身份識別資訊形式不符" },
            ["1117"] = new() { Code = "1117", Type = StatusType.Error, Category = "交易類", Description = "轉讓超過 10 次，不得背書轉讓" },
            ["1118"] = new() { Code = "1118", Type = StatusType.Error, Category = "交易類", Description = "基本票況不符，不得背書轉讓" },
            ["1119"] = new() { Code = "1119", Type = StatusType.Error, Category = "交易類", Description = "禁止背書，不得背書轉讓" },
            ["1120"] = new() { Code = "1120", Type = StatusType.Error, Category = "交易類", Description = "融資票況，不得背書轉讓" },
            ["1121"] = new() { Code = "1121", Type = StatusType.Error, Category = "交易類", Description = "該票據已兌付，不得背書轉讓" },
            ["1122"] = new() { Code = "1122", Type = StatusType.Error, Category = "交易類", Description = "" },
            ["1123"] = new() { Code = "1123", Type = StatusType.Error, Category = "交易類", Description = "電子支票簽章驗證錯誤" },
            ["1131"] = new() { Code = "1131", Type = StatusType.Error, Category = "交易類", Description = "該票據已經失敗" },
            ["1132"] = new() { Code = "1132", Type = StatusType.Error, Category = "交易類", Description = "背書歷程資訊錯誤" },
            ["1151"] = new() { Code = "1151", Type = StatusType.Error, Category = "交易類", Description = "押標金-標案案號格式或資料有誤" },
            ["1152"] = new() { Code = "1152", Type = StatusType.Error, Category = "交易類", Description = "押標金-招標機關代碼格式或資料有誤" },
            ["1153"] = new() { Code = "1153", Type = StatusType.Error, Category = "交易類", Description = "押標金-招標機關統一編號格式或資料有誤" },
            ["1154"] = new() { Code = "1154", Type = StatusType.Error, Category = "交易類", Description = "押標金-招標傳輸次數格式或資料有誤" },
            ["1155"] = new() { Code = "1155", Type = StatusType.Error, Category = "交易類", Description = "押標金-投標廠商統一編號格式或資料有誤" },
            ["1156"] = new() { Code = "1156", Type = StatusType.Error, Category = "交易類", Description = "押標金-投標廠商入帳帳號格式或資料有誤" },
            ["1161"] = new() { Code = "1161", Type = StatusType.Error, Category = "交易類", Description = "單據資料內容有誤" },
            ["1162"] = new() { Code = "1162", Type = StatusType.Error, Category = "交易類", Description = "單據夾帶檔有誤" },

            // 押標金類
            ["1201"] = new() { Code = "1201", Type = StatusType.Error, Category = "押標金類", Description = "招標機關代碼不可為空白" },
            ["1202"] = new() { Code = "1202", Type = StatusType.Error, Category = "押標金類", Description = "標案案號不可為空白" },
            ["1203"] = new() { Code = "1203", Type = StatusType.Error, Category = "押標金類", Description = "招標傳輸次數不可為空白" },
            ["1204"] = new() { Code = "1204", Type = StatusType.Error, Category = "押標金類", Description = "無此標案資訊" },
            ["1205"] = new() { Code = "1205", Type = StatusType.Error, Category = "押標金類", Description = "標案無須繳納押標金" },
            ["1206"] = new() { Code = "1206", Type = StatusType.Error, Category = "押標金類", Description = "標案未提供電子支票繳納押標金" },
            ["1207"] = new() { Code = "1207", Type = StatusType.Error, Category = "押標金類", Description = "標案已過截止投標時間" },
            ["1208"] = new() { Code = "1208", Type = StatusType.Error, Category = "押標金類", Description = "標案已更正待重新公告" },
            ["1209"] = new() { Code = "1209", Type = StatusType.Error, Category = "押標金類", Description = "標案已取消採購" },

            // 通知類
            ["4001"] = new() { Code = "4001", Type = StatusType.Error, Category = "通知類", Description = "開機成功" },
            ["4002"] = new() { Code = "4002", Type = StatusType.Error, Category = "通知類", Description = "關機成功" },
            ["4003"] = new() { Code = "4003", Type = StatusType.Error, Category = "通知類", Description = "開機失敗" },
            ["4004"] = new() { Code = "4004", Type = StatusType.Error, Category = "通知類", Description = "關機失敗" },
        };

        /// <summary>
        /// 取得狀態代碼說明
        /// </summary>
        /// <param name="code">狀態代碼</param>
        /// <returns>狀態說明，如果代碼不存在則返回 "未知狀態代碼"</returns>
        public static string GetDescription(string code)
        {
            return Codes.TryGetValue(code, out var info) ? info.Description : $"未知狀態代碼: {code}";
        }

        /// <summary>
        /// 取得狀態資訊
        /// </summary>
        /// <param name="code">狀態代碼</param>
        /// <returns>狀態資訊，如果代碼不存在則返回 null</returns>
        public static StatusInfo? GetStatusInfo(string code)
        {
            return Codes.TryGetValue(code, out var info) ? info : null;
        }

        /// <summary>
        /// 檢查是否為成功代碼
        /// </summary>
        /// <param name="code">狀態代碼</param>
        /// <returns>true 表示成功</returns>
        public static bool IsSuccess(string code)
        {
            return code == "0000";
        }

        /// <summary>
        /// 檢查是否為錯誤代碼
        /// </summary>
        /// <param name="code">狀態代碼</param>
        /// <returns>true 表示錯誤</returns>
        public static bool IsError(string code)
        {
            return Codes.TryGetValue(code, out var info) && info.IsError;
        }

        /// <summary>
        /// 取得指定類別的所有狀態代碼
        /// </summary>
        /// <param name="category">類別名稱 (如: "通訊類", "查詢類")</param>
        /// <returns>該類別的所有狀態代碼列表</returns>
        public static List<StatusInfo> GetByCategory(string category)
        {
            return Codes.Values.Where(info => info.Category == category).ToList();
        }

        /// <summary>
        /// 格式化錯誤訊息 (支援參數替換)
        /// </summary>
        /// <param name="code">狀態代碼</param>
        /// <param name="args">訊息參數</param>
        /// <returns>格式化後的訊息</returns>
        public static string FormatMessage(string code, params object[] args)
        {
            var description = GetDescription(code);

            if (args != null && args.Length > 0)
            {
                try
                {
                    return string.Format(description, args);
                }
                catch
                {
                    return description;
                }
            }

            return description;
        }
    }
}


/*
// 取得狀態說明
string description = TransactionStatusCodes.GetDescription("0000");
// 結果: "交易成功！"

// 取得完整狀態資訊
var statusInfo = TransactionStatusCodes.GetStatusInfo("A030");
if (statusInfo != null)
{
    Console.WriteLine($"代碼: {statusInfo.Code}");
    Console.WriteLine($"類別: {statusInfo.Category}");
    Console.WriteLine($"說明: {statusInfo.Description}");
    Console.WriteLine($"是否錯誤: {statusInfo.IsError}");
}

// 檢查是否成功
bool success = TransactionStatusCodes.IsSuccess("0000");  // true

// 檢查是否錯誤
bool error = TransactionStatusCodes.IsError("A030");  // true

// 格式化包含參數的訊息
string message = TransactionStatusCodes.FormatMessage("0131", "票據號碼");
// 結果: "指定欄位為必要欄位[票據號碼]，不可為空值"

// 取得特定類別的所有代碼
var communicationErrors = TransactionStatusCodes.GetByCategory("通訊類");
foreach (var error in communicationErrors)
{
    Console.WriteLine($"{error.Code}: {error.Description}");
}

// 在 API Response 中使用
public class ApiResponse
{
    public string StatusCode { get; set; }
    public string Message => TransactionStatusCodes.GetDescription(StatusCode);
    public bool IsSuccess => TransactionStatusCodes.IsSuccess(StatusCode);
    public object? Data { get; set; }
}

// 使用範例
var response = new ApiResponse
{
    StatusCode = "0000",
    Data = new { CheckNumber = "1234567" }
};
// response.Message 自動為 "交易成功！"
// response.IsSuccess 自動為 true
  */

