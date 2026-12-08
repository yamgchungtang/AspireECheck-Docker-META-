//using System;
//using System.Collections.Generic;
//using System.Linq;
//using System.Text;
//using System.Threading.Tasks;

//namespace NIECheckCommon.Common
//{
//    internal class IntegerExtensions
//    {
//    }
//}


using System;
using System.Text;
using System.Text.RegularExpressions;

namespace NIECheckCommon.Common
{
    public static class IntegerExtensions
    {
        // 定義靜態陣列，避免每次呼叫都重新建立
        private static readonly string[] Numerals = { "零", "壹", "貳", "參", "肆", "伍", "陸", "柒", "捌", "玖" };
        private static readonly string[] Units = { "", "拾", "佰", "仟" };
        private static readonly string[] BigUnits = { "", "萬", "億", "兆", "京" };

        /// <summary>
        /// 將整數轉換為中文大寫數字 (例如：壹佰零壹)
        /// </summary>
        public static string ToChineseUpper(this int number)
        {
            return ((long)number).ToChineseUpper();
        }

        /// <summary>
        /// 將長整數轉換為中文大寫數字 (支援 long 型別)
        /// </summary>
        public static string ToChineseUpper(this long number)
        {
            if (number == 0) return "零";
            if (number < 0) return "負" + Math.Abs(number).ToChineseUpper();

            string numStr = number.ToString();
            StringBuilder sb = new StringBuilder();

            int len = numStr.Length;
            int groupCount = (int)Math.Ceiling(len / 4.0);

            // 每 4 位數一組處理 (萬、億...)
            for (int i = 0; i < groupCount; i++)
            {
                int groupIndex = groupCount - 1 - i;
                int start = Math.Max(0, len - (groupIndex + 1) * 4);
                int length = len - start - groupIndex * 4;
                string groupStr = numStr.Substring(start, length);

                string groupChinese = Convert4Digits(groupStr);

                if (groupChinese != "零")
                {
                    sb.Append(groupChinese);
                    sb.Append(BigUnits[groupIndex]);
                }
                else if (sb.Length > 0 && sb[sb.Length - 1] != '零')
                {
                    // 補零邏輯：若中間有空檔 (如 10000001)
                    sb.Append("零");
                }
            }

            // 最終清理：移除重複的零與結尾的零
            string result = sb.ToString();
            result = Regex.Replace(result, "零+", "零");
            return result.TrimEnd('零');
        }

        // 私有輔助方法：處理 4 位數轉換
        private static string Convert4Digits(string numStr)
        {
            StringBuilder sb = new StringBuilder();
            int len = numStr.Length;
            bool lastWasZero = false;

            for (int i = 0; i < len; i++)
            {
                int digit = numStr[i] - '0';
                int unitIndex = len - 1 - i;

                if (digit == 0)
                {
                    lastWasZero = true;
                }
                else
                {
                    if (lastWasZero)
                    {
                        sb.Append("零");
                        lastWasZero = false;
                    }
                    sb.Append(Numerals[digit]);
                    sb.Append(Units[unitIndex]);
                }
            }
            return sb.Length == 0 ? "零" : sb.ToString();
        }
    }
}
