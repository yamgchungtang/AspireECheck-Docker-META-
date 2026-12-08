using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIAdminV1.Identity;
using NIAdminV1.Identity.MegaModels;
using NIAdminV1.Common;
using System.ComponentModel.DataAnnotations;
using NIAdminV1.MegaController;
using Telerik.SvgIcons;

namespace NIAdminV1.PageController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class EntireSealApproveController : NIController   //中心主管_覆核放行_印鑑整批核可
    {
        private readonly MegaContext _context;

        public EntireSealApproveController(MegaContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<EntireSealApproveDTOin>> InitialESA()
        {
            try
            {

            }
            catch
            {
            }
            return NoContent();
        }
        /// <summary>
        /// 必須輸入帳號/票號/金額/紮計序號 其中至少一種的起訖值。 預審人員代號必填。
        /// </summary>
        /// <param name="inData"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<ActionResult<EntireSealApproveDTOout>> SubmitESA(EntireSealApproveDTOin inData)
        {
            EntireSealApproveDTOout rtn = new EntireSealApproveDTOout();
            var errorMsgs = new List<string>();
            int updatedCount = 0;

            try
            {
                var flag = IsValid(inData, out string errorMsg);
                if (!flag)
                {
                    rtn.Str = errorMsg;
                    return rtn;
                }

                var query =
                    from e in _context.Erds
                    join l in _context.Ldaps on e.ErdDn equals l.ErdDn
                    where l.VmDn.Contains("dc=Seal1,")
                    select new { e, l };

                // 金額比較
                if (long.TryParse(inData.ErdN1StartNum, out long amtStart) && long.TryParse(inData.ErdN1EndNum, out long amtEnd))
                {
                    query = query.Where(x => x.e.ErdN1 >= amtStart && x.e.ErdN1 <= amtEnd);
                }

                if (!string.IsNullOrEmpty(inData.ErdA1StartNum) && !string.IsNullOrEmpty(inData.ErdA1EndNum))
                    query = query.Where(x => string.Compare(x.e.ErdA1, inData.ErdA1StartNum) >= 0 &&
                                             string.Compare(x.e.ErdA1, inData.ErdA1EndNum) <= 0);

                if (!string.IsNullOrEmpty(inData.ErdA2StartNum) && !string.IsNullOrEmpty(inData.ErdA2EndNum))
                    query = query.Where(x => string.Compare(x.e.ErdA2, inData.ErdA2StartNum) >= 0 &&
                                             string.Compare(x.e.ErdA2, inData.ErdA2EndNum) <= 0);

                if (!string.IsNullOrEmpty(inData.ErdA5StartNum) && !string.IsNullOrEmpty(inData.ErdA5EndNum))
                    query = query.Where(x => string.Compare(x.e.ErdA5, inData.ErdA5StartNum) >= 0 &&
                                             string.Compare(x.e.ErdA5, inData.ErdA5EndNum) <= 0);

                var queryList = await query.ToListAsync();
                string cnusr = inData.ErdA11!;
                string dtc = DateTime.UtcNow.ToString("yyyyMMddHHmmss") + "T";

                foreach (var item in queryList)
                {
                    try
                    {
                        string ccn = item.e.ErdDn;

                        // Insert log
                        _context.Smslogtests.AddRange(
                            new Smslogtest
                            {
                                Niprogramdn = "\"",
                                Nidate = dtc,
                                Niusername = "chk1",
                                Niremarks1 = "Checkin Data OK!!",
                                Niremarks2 = ccn,
                                Niremarks3 = cnusr,
                                Niremarks4 = "File",
                                Niremarks5 = "1",
                                Nicheck = "checkin_open"
                            },
                            new Smslogtest
                            {
                                Niprogramdn = "Seal1",
                                Nidate = dtc,
                                Niusername = "chk1",
                                Niremarks1 = "Checkin OK!!",
                                Niremarks2 = ccn,
                                Niremarks3 = cnusr,
                                Niremarks4 = "LDAP",
                                Niremarks5 = "Basic",
                                Nicheck = "checkin_open"
                            }
                        );

                        // Update directly
                        item.l.Status = "01";
                        item.e.ErdA9 = "0A0G0001";
                        item.e.ErdN10 = 31;
                        item.e.ErdA11 = cnusr;

                        updatedCount++;
                    }
                    catch (Exception ex)
                    {
                        errorMsgs.Add($"[處理失敗] {item.e.ErdDn}：{ex.Message}");
                    }
                }

                await _context.SaveChangesAsync();
                rtn.Str = $"更新成功 {updatedCount} 筆。";
                if (errorMsgs.Count > 0)
                    rtn.Str += " 錯誤：" + string.Join("；", errorMsgs);
            }
            catch (Exception ex)
            {
                rtn.Str = $"重大例外：{ex.Message}";
            }

            return rtn;
        }


        [HttpPost]
        public async Task<ActionResult<string>> SubmitInvalidESA(BillInfoEnquiryDTOin inData)
        {
            return NoContent();
        }

        private string Cache(string json)
        {
            return "";
        }

        private bool IsValid(EntireSealApproveDTOin inData, out string errorMessage)
        {
            errorMessage = "";

            // 預審人員代號必填
            if (string.IsNullOrWhiteSpace(inData.ErdA11))
            {
                errorMessage = "預審人員代號不可為空";
                return false;
            }

            // 檢查每一組 Start/End 是否為配對出現
            var rangePairs = new List<(string label, string? start, string? end)>
            {
                ("帳號", inData.ErdA2StartNum, inData.ErdA2EndNum),
                ("票號", inData.ErdA1StartNum, inData.ErdA1EndNum),
                ("金額", inData.ErdN1StartNum, inData.ErdN1EndNum),
                ("紮計序號", inData.ErdA5StartNum, inData.ErdA5EndNum)
            };

            bool hasAtLeastOneValidRange = false;

            foreach (var (label, start, end) in rangePairs)
            {
                bool hasStart = !string.IsNullOrWhiteSpace(start);
                bool hasEnd = !string.IsNullOrWhiteSpace(end);

                if (hasStart && hasEnd)
                {
                    hasAtLeastOneValidRange = true;
                }
                else if (hasStart || hasEnd)
                {
                    errorMessage = $"{label} 起訖欄位必須同時填寫";
                    return false;
                }
            }

            // 必須至少有一組完整的區間
            if (!hasAtLeastOneValidRange)
            {
                errorMessage = "至少需輸入一組查詢區間（帳號、票號、金額或紮計序號）";
                return false;
            }
            return true;
        }
    }

    public class EntireSealApproveDTOin
    {
        [Display(Name = "帳號起"), MaxLength(11)]
        public string? ErdA2StartNum { get; set; }

        [Display(Name = "帳號訖"), MaxLength(11)]
        public string? ErdA2EndNum { get; set; }

        [Display(Name = "票號起"), MaxLength(7)]
        public string? ErdA1StartNum { get; set; }

        [Display(Name = "票號訖"), MaxLength(7)]
        public string? ErdA1EndNum { get; set; }

        [Display(Name = "金額起")]
        public string? ErdN1StartNum { get; set; }

        [Display(Name = "金額訖")]
        public string? ErdN1EndNum { get; set; }

        [Display(Name = "紮計序號起"), MaxLength(15)]
        public string? ErdA5StartNum { get; set; }

        [Display(Name = "紮計序號訖"), MaxLength(15)]
        public string? ErdA5EndNum { get; set; }

        [Display(Name = "預審人員代號")]
        public string? ErdA11 { get; set; }
    }

    public class EntireSealApproveDTOout
    {
        [Display(Name = "訊息")]
        public string Str { get; set; }

    }
}
