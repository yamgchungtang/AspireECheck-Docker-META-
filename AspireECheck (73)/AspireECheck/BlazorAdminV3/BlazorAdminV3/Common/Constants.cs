namespace BlazorAdminV3.Common;

public class TxTypeOption
{
    public string Value { get; set; } = "";
    public string Text { get; set; } = "";
}

public static class Constants
{
    public static readonly List<TxTypeOption> CheckTypes_Options = new()
    {
        new TxTypeOption { Value = "00", Text = "00 - n/a" },
        new TxTypeOption { Value = "61", Text = "61 - 電子支票" },
        new TxTypeOption { Value = "62", Text = "62 - 電子本行支票" }
    };
    public static readonly List<TxTypeOption> checkStatus3_Options = new()
    {
        new TxTypeOption { Value = "00", Text = "00 - n/a" },
        new TxTypeOption { Value = "01", Text = "01 - 簽發待確認" },
        new TxTypeOption { Value = "02", Text = "02 - 背書待確認" },
        new TxTypeOption { Value = "03", Text = "03 - 正常確認" },
        new TxTypeOption { Value = "04", Text = "04 - 待支付" },
        new TxTypeOption { Value = "05", Text = "05 - 已支付" },
        new TxTypeOption { Value = "06", Text = "06 - 變更待確認" }
    };
    public static readonly List<TxTypeOption> CheckStatus_Options = new()
    {
        //new TxTypeOption { Value = "00", Text = "00 - n/a" },
        //new TxTypeOption { Value = "01", Text = "01 - 簽發待確認" },
        //new TxTypeOption { Value = "02", Text = "02 - 背書待確認" },
        //new TxTypeOption { Value = "03", Text = "03 - 正常確認" },
        //new TxTypeOption { Value = "04", Text = "04 - 待支付" },
        //new TxTypeOption { Value = "05", Text = "05 - 已支付" },
        //new TxTypeOption { Value = "06", Text = "06 - 變更待確認" }
        new TxTypeOption { Value = "N/A", Text = "N/A" },
        new TxTypeOption { Value = "退回", Text = "退回" },
        new TxTypeOption { Value = "作廢", Text = "作廢" },
        new TxTypeOption { Value = "撤銷付款委託", Text = "撤銷付款委託" },
        new TxTypeOption { Value = "取消撤銷付款委託", Text = "取消撤銷付款委託" },
        new TxTypeOption { Value = "重行提示", Text = "重行提示" },
        new TxTypeOption { Value = "簽發成功", Text = "簽發成功" },
        new TxTypeOption { Value = "背書轉讓成功", Text = "背書轉讓成功" },
        new TxTypeOption { Value = "簽發失敗", Text = "簽發失敗" },
        new TxTypeOption { Value = "背書轉讓失敗", Text = "背書轉讓失敗" },
    };
    public static readonly List<TxTypeOption> txType1_1Options = new()
    {
        new TxTypeOption { Value = "00", Text = "00 - n/a" },
        new TxTypeOption { Value = "01", Text = "01 - 簽發支票" },
        new TxTypeOption { Value = "02", Text = "02 - 背書轉讓" },
        new TxTypeOption { Value = "03", Text = "03 - 轉存" }
    };

    public static readonly List<TxTypeOption> TxType3_1_Options = new()
    {
        new TxTypeOption { Value = "00", Text = "00 - n/a" },
        new TxTypeOption { Value = "01", Text = "01 - 退回" },
        new TxTypeOption { Value = "02", Text = "02 - 作廢" },
        new TxTypeOption { Value = "03", Text = "03 - 融資註記" },
        new TxTypeOption { Value = "04", Text = "04 - 取消融資註記" },
        new TxTypeOption { Value = "05", Text = "05 - 撤銷付款委託" },
        new TxTypeOption { Value = "06", Text = "06 - 取消撤銷付款委託" },
        new TxTypeOption { Value = "07", Text = "07 - 當日提示(含重行提示)" },
        new TxTypeOption { Value = "08", Text = "08 - 退票假處份" },
        new TxTypeOption { Value = "a1", Text = "a1 - 退回-等待核可" },
        new TxTypeOption { Value = "a2", Text = "a2 - 作廢-等待核可" },
        new TxTypeOption { Value = "a3", Text = "a3 - 融資註記-等待核可" },
        new TxTypeOption { Value = "a4", Text = "a4 - 取消融資註記-等待核可" },
        new TxTypeOption { Value = "a5", Text = "a5 - 撤銷付款委託-等待核可" },
        new TxTypeOption { Value = "a6", Text = "a6 - 取消撤銷付款委託-等待核可" },
        new TxTypeOption { Value = "a7", Text = "a7 - 當日提示(含重行提示)-等待核可" },
        new TxTypeOption { Value = "a8", Text = "a8 - 退票假處份-等待核可" }
    };

    public static readonly List<TxTypeOption> txType4_1Options = new()
    {
        new TxTypeOption { Value = "00", Text = "00 - n/a" },
        new TxTypeOption { Value = "01", Text = "01 - 退回" },
        new TxTypeOption { Value = "02", Text = "02 - 作廢" },
        new TxTypeOption { Value = "03", Text = "03 - 撤銷付款委託通知" },
        new TxTypeOption { Value = "04", Text = "04 - 取消撤銷付款委託通知" },
        new TxTypeOption { Value = "05", Text = "05 - 退票假處份通知" },
        new TxTypeOption { Value = "06", Text = "06 - 交易結果通知" },
        new TxTypeOption { Value = "10", Text = "10 - 本所代為操作重行提示" },
        new TxTypeOption { Value = "11", Text = "11 - 本所代為操作重行提示" },
        new TxTypeOption { Value = "12", Text = "12 - 本所代為操作作廢" }
    };

    public static readonly List<TxTypeOption> paidStatus_Options = new()
    {
        new TxTypeOption { Value = "00", Text = "00 - n/a" },
        new TxTypeOption { Value = "01", Text = "01 - 待支付" },
        new TxTypeOption { Value = "02", Text = "02 - 已支付" }
    };

    public static string GetCheckText(string status)
    {
        return status.Substring(0, 2) switch
        {
            "01" => "執票人透過銀行企網銀/行網銀，依功能檢核安全機制規範之身份核驗安全設計向銀行申請退回.銀行檢核完申請資料後，得向平台發送 API 提出申請作業",
            "02" => "執票人透過銀行企網銀/行網銀，依功能檢核安全機制規範之身份核驗安全設計向銀行申請作廢.銀行檢核完申請資料後，得向平台發送 API 提出申請作業",
            "03" => "執票行申請作業如為融資註記，提示銀行需檢查與申請人約定之業務範圍，若經檢核通過後得向平台申請融資註記，平台將電子支票轉至融資備償專戶帳號。",
            "04" => "執票行申請作業如為取消融資註記，提示銀行需檢查申請人已清償放款，若經檢核通過得向平台申請取消融資註記，平台將電子支票轉至原存入帳號。",
            "05" => "發票行依功能檢核安全機制規範之身份核驗安全設計向銀行申請撤銷付款委託，發票銀行檢核其是否符合票據法 130 條規範之法定期限，若經檢核通過得向平台發送 API 提出申請作業。",
            "06" => "發票行依功能檢核安全機制規範之身份核驗安全設計向銀行申請取消撤銷付款委託等作業，發票銀行檢核其是否符合票據法 130 條規範之法定期限，若經檢核通過得向平台發送 API 提出申請作業。",
            "07" => "依功能檢核安全機制規範之身份核驗安全設計向銀行申請當日提示(含重行提示).銀行檢核完申請資料後，得向平台發送 API 提出申請作業",
            "08" => "發票行如辦理退票假處分，發票行須先確認下列條件才可辦理申請: 1.付款行確認提示人係經法院禁止提示之人. 2.付款行應以「法院依假處分裁定禁止提示付款」之理由辦理退票",
            "a1" => "執票人透過銀行企網銀/行網銀，依功能檢核安全機制規範之身份核驗安全設計向銀行申請退回.銀行檢核完申請資料後，得向平台發送 API 提出申請作業-等待核可",
            "a2" => "執票人透過銀行企網銀/行網銀，依功能檢核安全機制規範之身份核驗安全設計向銀行申請作廢.銀行檢核完申請資料後，得向平台發送 API 提出申請作業-等待核可",
            "a3" => "執票行申請作業如為融資註記，提示銀行需檢查與申請人約定之業務範圍，若經檢核通過後得向平台申請融資註記，平台將電子支票轉至融資備償專戶帳號-等待核可。",
            "a4" => "執票行申請作業如為取消融資註記，提示銀行需檢查申請人已清償放款，若經檢核通過得向平台申請取消融資註記，平台將電子支票轉至原存入帳號-等待核可。",
            "a5" => "發票行依功能檢核安全機制規範之身份核驗安全設計向銀行申請撤銷付款委託，發票銀行檢核其是否符合票據法 130 條規範之法定期限，若經檢核通過得向平台發送 API 提出申請作業-等待核可。",
            "a6" => "發票行依功能檢核安全機制規範之身份核驗安全設計向銀行申請取消撤銷付款委託等作業，發票銀行檢核其是否符合票據法 130 條規範之法定期限，若經檢核通過得向平台發送 API 提出申請作業-等待核可。",
            "a7" => "依功能檢核安全機制規範之身份核驗安全設計向銀行申請當日提示(含重行提示).銀行檢核完申請資料後，得向平台發送 API 提出申請作業-等待核可",
            "a8" => "發票行如辦理退票假處分，發票行須先確認下列條件才可辦理申請: 1.付款行確認提示人係經法院禁止提示之人. 2.付款行應以「法院依假處分裁定禁止提示付款」之理由辦理退票-等待核可",
            _ => status
        };
    }

    public static string GetStatusText(string status)
    {
        return status switch
        {
            "01" => "簽發待確認",
            "02" => "背書待確認",
            "03" => "正常確認",
            "04" => "待支付",
            "05" => "已支付",
            "06" => "變更待確認",
            _ => "N/A"
        };
    }
    public static string GetStatus3Text(string status)
    {
        return status switch
        {
            "00" => "N/A",
            "01" => "簽發待確認",
            "02" => "背書待確認",
            "03" => "正常確認",
            "04" => "待支付",
            "05" => "已支付",
            "06" => "變更待確認",
            _ => "N/A"
        };
    }

    public static string GetPayingPlaceName(string code)
    {
        return code switch
        {
            "63000" => "台北市",
            "64000" => "高雄市",
            "65000" => "新北市",
            "66000" => "台中市",
            "67000" => "台南市",
            "68000" => "桃園市",
            "10002" => "宜蘭縣",
            "10004" => "新竹縣",
            "10005" => "苗栗縣",
            "10007" => "彰化縣",
            "10008" => "南投縣",
            "10009" => "雲林縣",
            "10010" => "嘉義縣",
            "10013" => "屏東縣",
            "10014" => "台東縣",
            "10015" => "花蓮縣",
            "10016" => "澎湖縣",
            "10017" => "基隆市",
            "10018" => "新竹市",
            "10020" => "嘉義市",
            "09007" => "連江縣",
            "09020" => "金門縣",
            _ => "N/A"
        };
    }
    public static string GetStatusTextAPI1_0(string status)
    {
        return status switch
        {
            "01" => "簽發",
            "02" => "背書",
            "03" => "轉存",
            _ => "N/A"
        };
    }

    public static string GetStatusTextAPI3_0(string status)
    {
        return status switch
        {
            "00" => "N/A",
            "01" => "退回",
            "02" => "作廢",
            "03" => "融資註記",
            "04" => "取消融資註記",
            "05" => "撤銷付款委託",
            "06" => "取消撤銷付款委託",
            "07" => "當日提示(含重行提示)",
            "08" => "退票假處份",
            "10" => "本所代為操作重行提示",
            "11" => "本所代為操作退回",
            "12" => "本所代為操作作廢",
            "a1" => "退回-等待核可",
            "a2" => "作廢-等待核可",
            "a3" => "融資註記-等待核可",
            "a4" => "取消融資註記-等待核可",
            "a5" => "撤銷付款委託-等待核可",
            "a6" => "取消撤銷付款委託-等待核可",
            "a7" => "當日提示(含重行提示)-等待核可",
            "a8" => "退票假處份-等待核可-等待核可",
            "b0" => "本所代為操作重行提示-等待核可",
            "b1" => "本所代為操作退回-等待核可",
            "b2" => "本所代為操作作廢-等待核可",
            _ => "N/A"
        };
    }

    public static string GetStatusTextAPI4_0(string status)
    {
        return status switch
        {
            "00" => "N/A",
            "01" => "退回",
            "02" => "作廢",
            "03" => "撤銷付款委託通知",
            "04" => "取消撤銷付款委託通知",
            "05" => "退票假處份通知",
            "06" => "交易結果通知",
            "10" => "本所代為操作重行提示",
            "11" => "本所代為操作退回",
            "12" => "本所代為操作作廢",
            _ => "N/A"
        };
    }
}
