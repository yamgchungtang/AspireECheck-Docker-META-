using System.Globalization;

namespace BlazorNICheck.Common
{
    public static class CurrencyUtils
    {
        private static readonly CultureInfo TwCulture = CultureInfo.GetCultureInfo("zh-TW");

        /// <summary>
        /// 將整數格式化為新台幣字串，例如 "NT$1,234,567" 或 "1,234,567 元" 或 "1,234,567"
        /// </summary>
        /// <param name="amount">整數金額</param>
        /// <param name="withCurrencySymbol">是否顯示貨幣符號</param>
        /// <param name="withChineseSuffix">是否顯示中文詞尾</param>
        /// <returns>格式化後的字串</returns>
        public static string ToTaiwanDollar(this int amount, bool withCurrencySymbol = true, bool withChineseSuffix = false)
        {
            var formatted = amount.ToString("N0", TwCulture); // 千分符、無小數
            if (withCurrencySymbol) return $"NT${formatted}";
            if (withChineseSuffix) return $"{formatted} 元";
            return formatted;
        }

        /// <summary>
        /// 格式化可空整數金額
        /// </summary>
        /// <param name="amount">可空整數金額</param>
        /// <param name="withCurrencySymbol">是否顯示貨幣符號</param>
        /// <param name="withChineseSuffix">是否顯示中文詞尾</param>
        /// <returns>格式化後的字串</returns>
        public static string ToTaiwanDollar(this int? amount, bool withCurrencySymbol = true, bool withChineseSuffix = false)
        {
            if (!amount.HasValue) return string.Empty;
            return amount.Value.ToTaiwanDollar(withCurrencySymbol, withChineseSuffix);
        }
    }
}