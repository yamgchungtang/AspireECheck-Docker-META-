using System;
using System.Collections.Generic;
using System.Linq;
using NIECheckCommon.Data;
using NIECheckCommon.Models;

namespace NIECheckCommon.Common
{
    /// <summary>
    /// EC01-EC08（共用資料檔）的純邏輯產檔函式：只負責「資料 → 符合 V4 規格的檔案內容字串」，
    /// 不碰 DB / 檔案系統 / SFTP，方便驗證與之後接上 <see cref="EcBatchFileExportService"/> 的
    /// <c>_generators</c> 清單或單元測試。呼叫端（NIECheck 側）負責查 DB 把資料撈出來，這裡只做
    /// 「已撈出的資料 → 定寬檔案內容」的轉換。
    /// </summary>
    public static class EcCommonDataGenerators
    {
        /// <summary> 產生 EC04（交易回應代碼檔 txnerrorcode.txt）完整檔案內容。 </summary>
        public static string BuildEc04(DateOnly dataDate)
        {
            var details = EcMessageCodeSeedData.All
                .Select(e => FixedWidthSerializerByteAware.Serialize(new Ec04ErrorCodeDetail
                {
                    TxCategoryCode = e.TxCategoryCode,
                    StatusCode = e.StatusCode,
                    TxErrorCode = e.TxErrorCode,
                    Description = e.Description,
                }));

            return EcBatchFileWriter.BuildEcFile("EC04", dataDate, details);
        }

        /// <summary>
        /// 產生 EC06（交換區碼檔 exchcode.txt）完整檔案內容。
        /// </summary>
        /// <param name="dataDate">控制首錄的資料日期。</param>
        /// <param name="skippedZoneCodes">
        /// 輸出：因說明文字超過 40 bytes 欄寬而被跳過、未寫入檔案的交換區碼（目前已知是 01、03，
        /// 見 <see cref="EcZoneAndCitySeedData.ExchangeZones"/> 的 remarks）。呼叫端應該把這個清單
        /// 記錄到 log，提醒之後補上票交所/本所確認的正式（較短）名稱。
        /// </param>
        /// <remarks>
        /// 採「跳過整筆」而非「截斷」處理：截斷會把縣市名稱從中間切斷（例如「台北市、新北市、
        /// 基隆市、宜」），產生看起來正常但實際上殘缺的交換區說明送給每一家參加銀行；跳過則是
        /// 讓檔案先在其餘 8 筆正常的情況下產出，缺的 2 筆等有正式名稱後再補，不製造錯誤資料。
        /// </remarks>
        public static string BuildEc06(DateOnly dataDate, out List<string> skippedZoneCodes)
        {
            skippedZoneCodes = new List<string>();
            var encoding = new FixedWidthSerializerByteAware.Options().Encoding;

            var details = new List<string>();
            foreach (var zone in EcZoneAndCitySeedData.ExchangeZones)
            {
                if (encoding.GetByteCount(zone.Name) > 40)
                {
                    skippedZoneCodes.Add(zone.Code);
                    continue;
                }

                details.Add(FixedWidthSerializerByteAware.Serialize(new Ec06ExchangeZoneDetail
                {
                    // CHANGE (2026-10-29, updated): EcZoneAndCitySeedData.ExchangeZones was restructured
                    // by hand - Code is now already a zero-padded 2-digit string (e.g. "01") and the
                    // list is now one row PER CITY (20 rows across 10 distinct codes) instead of one
                    // row per zone with every city's name crammed into a single Name field - that
                    // restructuring is what actually resolves the old 45/57-byte overflow for zones
                    // 01/03 (see this method's own skippedZoneCodes - every row here is now a single
                    // city name, well under 40 bytes, so the skip branch above should no longer trigger
                    // for the current seed data; left in place as a defensive guard for any future
                    // over-length entry). zone.Code no longer needs ToString("D2") - it's already the
                    // right shape - and skippedZoneCodes above is now List<string> to match.
                    ExchangeZoneCode = zone.Code,
                    ExchangeZoneName = zone.Name,
                }));
            }

            return EcBatchFileWriter.BuildEcFile("EC06", dataDate, details);
        }

        /// <summary> 產生 EC07（縣市代碼檔 citycode.txt）完整檔案內容。全數 22 筆都在 40 bytes 欄寬內，不會截斷。 </summary>
        public static string BuildEc07(DateOnly dataDate)
        {
            var details = EcZoneAndCitySeedData.Cities
                .Select(c => FixedWidthSerializerByteAware.Serialize(new Ec07CityCodeDetail
                {
                    CityCode = c.Code,
                    CityName = c.Name,
                }));

            return EcBatchFileWriter.BuildEcFile("EC07", dataDate, details);
        }

        /// <summary>
        /// 產生 EC01（參加銀行總行代碼檔 bgbk.txt）完整檔案內容。
        /// </summary>
        /// <param name="dataDate">控制首錄的資料日期。</param>
        /// <param name="participatingBanks">
        /// 本平台實際參加銀行清冊（<see cref="BankInfoDB"/>，使用者已確認採用這份資料，而非
        /// 全台灣銀行的通用參考資料）。
        /// </param>
        /// <remarks>
        /// <para>
        /// <see cref="BankInfoDB"/> 目前是扁平清單，Code 已是 7 碼銀行+分行合併碼（依使用者確認：
        /// 前 3 碼即為銀行代碼），沒有獨立的「總行」記錄、也沒有啟用/停用日期欄位。這裡的作法：
        /// 依 Code 前 3 碼取出所有不重複的銀行代碼（代表有分行參加的銀行），每個銀行代碼合成一筆
        /// 7 碼「參加銀行代號」＝ 3 碼銀行代碼 + "0000"（分行碼補 0000 代表總行層級，與
        /// <see cref="NIECheckCommon.Data.BranchInfo"/> 等既有程式碼「3 碼銀行+4 碼分行」的組碼慣例
        /// 一致），銀行名稱則查 <see cref="TaiwanBankData.GetFullBankList"/>（全台銀行代碼對照表）
        /// 取得正式的總行名稱（不含分行字樣），而不是從 BankInfoDB 任選一筆分行名稱硬用。
        /// </para>
        /// <para>
        /// 啟用/停用日期目前一律填 null（序列化為全 0）—— 使用者已表示會自行在 BankInfoDB 補上
        /// 這兩個欄位，等欄位補上後，這裡要改成讀取真正的值。
        /// </para>
        /// <para>
        /// <see cref="EcBatchFileExportService"/> 的 GenerateEc01Async 現在改為直接讀
        /// Identity_DbContext.Ec01BankDetails（見下面的
        /// <see cref="BuildEc01(DateOnly, IEnumerable{Ec01BankDetail})"/> 多載），不再呼叫這個多載，
        /// 這裡的「從 BankInfoDB 即時推導」邏輯保留給 Program.cs 的 SeedEc01Async（啟動時補種子列）
        /// 與未來可能需要的「重新推導/比對」工具使用。
        /// </para>
        /// </remarks>
        public static string BuildEc01(DateOnly dataDate, IEnumerable<BankInfoDB> participatingBanks)
        {
            var fullBankList = TaiwanBankData.GetFullBankList();

            var headBankCodes = participatingBanks
                .Where(b => !string.IsNullOrWhiteSpace(b.Code) && b.Code.Length == 7 && b.Code.All(char.IsDigit))
                .Select(b => b.Code.Substring(0, 3))
                .Distinct()
                .OrderBy(code3 => code3, StringComparer.Ordinal);

            var details = headBankCodes.Select(code3 =>
            {
                fullBankList.TryGetValue(code3, out var name);

                return FixedWidthSerializerByteAware.Serialize(new Ec01BankDetail
                {
                    BankCode = long.Parse(code3 + "0000"),
                    // 對照表查不到時，先用 3 碼代碼頂著，避免整批失敗；查不到通常代表
                    // TaiwanBankData 清單需要補這家銀行。
                    BankName = name ?? code3,
                    ActivateDate = null,
                    DeactivateDate = null,
                });
            });

            return EcBatchFileWriter.BuildEcFile("EC01", dataDate, details);
        }

        /// <summary>
        /// 產生 EC01（參加銀行總行代碼檔 bgbk.txt）完整檔案內容，直接從 EC01 的 DB 表組檔（不重新從
        /// BankInfoDB 推導）。
        /// </summary>
        /// <param name="dataDate">控制首錄的資料日期。</param>
        /// <param name="banks">
        /// EC01 明細，現在接到 <see cref="NIECheckCommon.Models.Ec01BankDetailDB"/>（EF 查詢結果可
        /// 直接傳入，不需要另外轉型，原理同 <see cref="BuildEc03"/> 的說明：
        /// IEnumerable&lt;Ec01BankDetailDB&gt; 的共變性讓它可以直接當 IEnumerable&lt;Ec01BankDetail&gt;
        /// 用，Id 不會被序列化進正式批次檔）。資料來源：Program.cs 的 SeedEc01Async 於啟動時從
        /// BankInfoDB 衍生並補齊缺漏列，之後可透過 ApiTestClient 的 EC01 CRUD 畫面手動調整（例如
        /// 補上真正的啟用/停用日期）——這個多載直接序列化呼叫端查詢到的目前內容，不會蓋掉手動
        /// 調整過的值。呼叫端：<see cref="EcBatchFileExportService"/> 的 GenerateEc01Async。
        /// </param>
        public static string BuildEc01(DateOnly dataDate, IEnumerable<Ec01BankDetail> banks)
        {
            var details = banks.Select(b => FixedWidthSerializerByteAware.Serialize(b));
            return EcBatchFileWriter.BuildEcFile("EC01", dataDate, details);
        }

        /// <summary>
        /// 產生 EC02（參加銀行分行代碼檔 bkbr.txt）完整檔案內容。
        /// </summary>
        /// <param name="dataDate">控制首錄的資料日期。</param>
        /// <param name="participatingBanks">本平台實際參加銀行清冊（同 <see cref="BuildEc01(DateOnly, IEnumerable{BankInfoDB})"/>）。</param>
        /// <remarks>
        /// <para>
        /// 交換所代號（交換區碼）由 <see cref="BankInfoDB.bankPlace"/>（5 碼縣市代碼）透過既有的
        /// <see cref="BankCodeConverter.TryConvert5To2"/> 轉換取得；轉換失敗（bankPlace 空白、或屬於
        /// 金門/連江等未定義交換區的縣市）時，交換所代號與縣市代碼都留 0。啟用/停用日期同
        /// <see cref="BuildEc01(DateOnly, IEnumerable{BankInfoDB})"/> 的說明，目前一律填 null，待
        /// 使用者補上 BankInfoDB 欄位後再接上。
        /// </para>
        /// <para>
        /// <see cref="EcBatchFileExportService"/> 的 GenerateEc02Async 現在改為直接讀
        /// Identity_DbContext.Ec02BranchDetails（見下面的
        /// <see cref="BuildEc02(DateOnly, IEnumerable{Ec02BranchDetail})"/> 多載），不再呼叫這個
        /// 多載，這裡的「從 BankInfoDB 即時推導」邏輯保留給 Program.cs 的 SeedEc02Async（啟動時補
        /// 種子列）與未來可能需要的「重新推導/比對」工具使用。
        /// </para>
        /// </remarks>
        public static string BuildEc02(DateOnly dataDate, IEnumerable<BankInfoDB> participatingBanks)
        {
            var details = participatingBanks
                .Where(b => !string.IsNullOrWhiteSpace(b.Code) && b.Code.Length == 7 && b.Code.All(char.IsDigit))
                .OrderBy(b => b.Code, StringComparer.Ordinal)
                .Select(b =>
                {
                    var headCode3 = b.Code.Substring(0, 3);

                    long cityCode = 0;
                    long exchangeZoneCode = 0;
                    if (!string.IsNullOrWhiteSpace(b.bankPlace) && long.TryParse(b.bankPlace, out var parsedCity))
                    {
                        cityCode = parsedCity;
                        if (BankCodeConverter.TryConvert5To2(b.bankPlace, out var twoDigit) && !string.IsNullOrEmpty(twoDigit) && long.TryParse(twoDigit, out var parsedZone))
                            exchangeZoneCode = parsedZone;
                    }

                    return FixedWidthSerializerByteAware.Serialize(new Ec02BranchDetail
                    {
                        BranchCode = long.Parse(b.Code),
                        HeadBankCode = long.Parse(headCode3 + "0000"),
                        BranchShortName = b.Name ?? "",
                        ActivateDate = null,
                        DeactivateDate = null,
                        ExchangeZoneCode = exchangeZoneCode,
                        CityCode = cityCode,
                        SyncWithHeadBank = "Y",
                    });
                });

            return EcBatchFileWriter.BuildEcFile("EC02", dataDate, details);
        }

        /// <summary>
        /// 產生 EC02（參加銀行分行代碼檔 bkbr.txt）完整檔案內容，直接從 EC02 的 DB 表組檔（不重新從
        /// BankInfoDB 推導）。
        /// </summary>
        /// <param name="dataDate">控制首錄的資料日期。</param>
        /// <param name="branches">
        /// EC02 明細，現在接到 <see cref="NIECheckCommon.Models.Ec02BranchDetailDB"/>（EF 查詢結果可
        /// 直接傳入，原理同 <see cref="BuildEc01(DateOnly, IEnumerable{Ec01BankDetail})"/> 的說明）。
        /// 資料來源：Program.cs 的 SeedEc02Async 於啟動時從 BankInfoDB 衍生並補齊缺漏列，之後可
        /// 透過 ApiTestClient 的 EC02 CRUD 畫面手動調整——這個多載直接序列化呼叫端查詢到的目前
        /// 內容，不會蓋掉手動調整過的值。呼叫端：<see cref="EcBatchFileExportService"/> 的
        /// GenerateEc02Async。
        /// </param>
        public static string BuildEc02(DateOnly dataDate, IEnumerable<Ec02BranchDetail> branches)
        {
            var details = branches.Select(b => FixedWidthSerializerByteAware.Serialize(b));
            return EcBatchFileWriter.BuildEcFile("EC02", dataDate, details);
        }

        /// <summary>
        /// 產生 EC03（手續費代碼檔 feecode.txt）完整檔案內容。
        /// </summary>
        /// <param name="dataDate">控制首錄的資料日期。</param>
        /// <param name="fees">
        /// 手續費代碼明細，現在接到 <see cref="NIECheckCommon.Models.Ec03FeeCodeDetailDB"/>
        /// （EF 查詢結果可直接傳入，不需要另外轉型——<see cref="FixedWidthSerializerByteAware.Serialize{T}"/>
        /// 用呼叫端的靜態型別 T=Ec03FeeCodeDetail 反射，IEnumerable&lt;T&gt; 的共變性讓
        /// IEnumerable&lt;Ec03FeeCodeDetailDB&gt; 可以直接當 IEnumerable&lt;Ec03FeeCodeDetail&gt; 用，
        /// Id 等 DB 專用欄位不會被序列化進正式批次檔，詳見 EcCommonDataDBModels.cs 的說明）。
        /// 呼叫端：<see cref="EcBatchFileExportService"/> 的 GenerateEc03Async。
        /// </param>
        public static string BuildEc03(DateOnly dataDate, IEnumerable<Ec03FeeCodeDetail> fees)
        {
            var details = fees.Select(f => FixedWidthSerializerByteAware.Serialize(f));
            return EcBatchFileWriter.BuildEcFile("EC03", dataDate, details);
        }

        /// <summary>
        /// 產生 EC05（一般本行支票申購用途代碼檔 purposecode.txt）完整檔案內容。
        /// </summary>
        /// <param name="dataDate">控制首錄的資料日期。</param>
        /// <param name="purposes">
        /// 申購用途代碼明細，現在接到 <see cref="NIECheckCommon.Models.Ec05PurposeCodeDetailDB"/>
        /// （同 <see cref="BuildEc03"/> 的說明）。呼叫端：<see cref="EcBatchFileExportService"/> 的
        /// GenerateEc05Async。
        /// </param>
        public static string BuildEc05(DateOnly dataDate, IEnumerable<Ec05PurposeCodeDetail> purposes)
        {
            var details = purposes.Select(p => FixedWidthSerializerByteAware.Serialize(p));
            return EcBatchFileWriter.BuildEcFile("EC05", dataDate, details);
        }

        /// <summary>
        /// 產生 EC08（次平台業者代碼檔 member.txt）完整檔案內容。
        /// </summary>
        /// <param name="dataDate">控制首錄的資料日期。</param>
        /// <param name="members">
        /// 次平台業者代碼明細，現在接到 <see cref="NIECheckCommon.Models.Ec08MemberDetailDB"/>
        /// （同 <see cref="BuildEc03"/> 的說明）。呼叫端：<see cref="EcBatchFileExportService"/> 的
        /// GenerateEc08Async。
        /// </param>
        public static string BuildEc08(DateOnly dataDate, IEnumerable<Ec08MemberDetail> members)
        {
            var details = members.Select(m => FixedWidthSerializerByteAware.Serialize(m));
            return EcBatchFileWriter.BuildEcFile("EC08", dataDate, details);
        }
    }
}
