using System;

namespace NIECheckCommon.Common
{
    /// <summary>
    /// V4 Phase 3「作業規則異動」R1／R2 共用的 15:30(+10分鐘彈性=15:40) 時限判斷，以及次一營業日計算。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 規格原文（P.103）：
    /// <list type="bullet">
    /// <item>R1「當日提示/重行提示」：銀行須於 15:30 前發送 API 或至共用網站申請，平台保留 10 分鐘
    /// 彈性作業時間，15:40 後申請，平台回覆「提示交換日」為次一營業日。</item>
    /// <item>R2「變更提示日」：已到票載發票日或提示日的支票，同樣以 15:40 為界，超過一律回覆失敗；
    /// 未到期的支票不受時間限制，一律回覆成功。</item>
    /// </list>
    /// 兩者共用同一個 15:40 截止時間判斷，差別只在「超過後的後果」（R1 是延後一個營業日、
    /// R2 是直接失敗），所以共用這裡的 <see cref="IsAfterCutoff"/>；「次一營業日」的計算只有
    /// R1 用到，見 <see cref="NextBusinessDay"/>。
    /// </para>
    /// <para>
    /// <strong>已知限制（尚未解決，需使用者/本所確認）</strong>：本程式庫目前沒有任何票交所/本所
    /// 國定假日曆表的資料來源（已搜尋 NIECheck/NIECheckCommon/NIBankECheck 三個專案，確認不存在），
    /// 所以 <see cref="NextBusinessDay"/> 目前只跳過週六、週日，<u>國定假日（例如農曆春節、228、
    /// 中秋等）仍會被誤判為營業日</u>。待取得正式的營業日曆（例如票交所公告的休息日表）後，應改為
    /// 注入假日清單並在這裡排除，而不是只看星期幾。
    /// </para>
    /// </remarks>
    public static class PresentmentTimeLimitHelper
    {
        /// <summary> 15:30 原定時限 + 10 分鐘平台彈性作業時間 = 15:40 的截止時間點。 </summary>
        public static readonly TimeSpan CutoffTimeOfDay = new TimeSpan(15, 40, 0);

        /// <summary> 判斷目前時間是否已經超過 15:40 的截止時間點（嚴格大於，15:40:00 本身仍視為未逾時）。 </summary>
        public static bool IsAfterCutoff(DateTimeOffset now) => now.TimeOfDay > CutoffTimeOfDay;

        /// <summary>
        /// 計算次一營業日（yyyyMMdd 字串）。只跳過週六／週日，<strong>未排除國定假日</strong>
        /// （見上方 remarks 的已知限制）。
        /// </summary>
        public static string NextBusinessDay(DateOnly from)
        {
            var next = from.AddDays(1);
            while (next.DayOfWeek == DayOfWeek.Saturday || next.DayOfWeek == DayOfWeek.Sunday)
            {
                next = next.AddDays(1);
            }
            return next.ToString("yyyyMMdd");
        }

        /// <summary>
        /// R1 用：依目前時間判斷「當日提示/重行提示」的提示交換日——15:40 前為當日，否則為次一營業日。
        /// </summary>
        public static string ResolvePresentmentClearingDate(DateTimeOffset now)
        {
            var today = DateOnly.FromDateTime(now.Date);
            return IsAfterCutoff(now) ? NextBusinessDay(today) : today.ToString("yyyyMMdd");
        }
    }
}
