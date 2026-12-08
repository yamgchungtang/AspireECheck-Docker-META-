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
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Identity.Client;
using Telerik.SvgIcons;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;
using System.Security.Cryptography;
using System.Runtime.Intrinsics.Arm;
using Spire.Additions.Xps.Schema;

namespace NIAdminV1.PageController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class BranchPreAuditorRecordController : NIController  //中心主管_作業管理_預審票據記錄_分行別預審人員登錄
    {
        private readonly MegaContext _context;

        public BranchPreAuditorRecordController(MegaContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<List<string>>> InitialUserInfoBPAR()
        {
            List<string> idNameList = new List<string>();
            try
            {
                var userList = await _context.UserBranches.OrderBy(a => a.Userid).ToListAsync();
                foreach (var item in userList)
                {
                    idNameList.Add($"{item.Userid}_{item.Username}");
                }
            }
            catch
            {
            }
            return idNameList;
        }

        [HttpGet]
        public async Task<ActionResult<List<BranchPreAuditorRecordDTOin>>> InitialBPAR()
        {
            List<BranchPreAuditorRecordDTOin> rtnList = new List<BranchPreAuditorRecordDTOin>();
            int i = 1;
            try
            {
                var query = from d in _context.Brhpresets
                            join c in _context.Erds
                                on d.Brhbankid equals c.ErdA3 into gj
                            from c in gj.DefaultIfEmpty()
                            where c == null || (c.ErdN7 > 0 && (string.IsNullOrEmpty(c.ErdA12)))
                            group c by new { d.Brhbankid, d.Brhbankname, d.Userx, d.Namex } into g
                            orderby g.Key.Brhbankid
                            select new
                            {
                                Brhbankid = g.Key.Brhbankid,
                                Brhbankname = g.Key.Brhbankname,
                                Userx = g.Key.Userx,
                                Namex = g.Key.Namex,
                                Count = g.Count(c => c != null)
                            };

                var dataList = await query.ToListAsync();

                foreach (var item in dataList)
                {
                    var rtn = new BranchPreAuditorRecordDTOin()
                    {
                        Id = i.ToString(),
                        BranchId = item.Brhbankid,
                        BranchName = item.Brhbankname,
                        UserId = item.Userx,
                        UserName = item.Namex,
                        A3amount = item.Count.ToString()
                    };
                    rtnList.Add(rtn);
                    i++;
                }
            }
            catch
            {
            }
            return rtnList;
        }


        [HttpPost]
        public async Task<ActionResult<BranchPreAuditorRecordDTOout>> UpdateBPAR(List<BranchPreAuditorRecordDTOin> inData) //預審登錄按鈕
        {
            BranchPreAuditorRecordDTOout rtn = new BranchPreAuditorRecordDTOout();
            int affectedRows = 0;
            int total1 = 0;
            int total2 = 0;
            try
            {
                foreach (var item in inData)
                {
                    if (string.IsNullOrEmpty(item.UserId)) item.UserId = "";
                    _context.Brhpresets.Where(a => a.Brhbankid == item.BranchId).ExecuteUpdate(setters => setters.SetProperty(a => a.Userx, item.UserId).SetProperty(a => a.Namex, item.UserId.Length != 6 ? "" : item.UserName));

                    if (item.A3amount != "0")
                    {
                        DateTime dta = DateTime.Now;
                        string formatted = dta.ToString("yyyy/MM/dd---HH:mm:ss");
                        DateTime utcNow = DateTime.UtcNow;
                        string formatted2 = utcNow.ToString("yyyyMMddHHmmss") + "Z";
                        long startTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
                        int sum1 = 0;
                        int sum2 = 0;
                        int sum3 = 0;
                        Random random = new Random();
                        int rndm = random.Next(10000);

                        string account1 = item.BranchId + "20000000";
                        string account2 = item.BranchId + "30999999";
                        var queryList = await _context.Erds
                            .Where(e => e.ErdA2.CompareTo(account1) >= 0 && e.ErdA2.CompareTo(account2) <= 0)
                            .Where(e => e.ErdN7 > 0)
                            .Where(e => e.ErdA5.Length >= 10 && e.ErdA5.Substring(9, 1) != "8")
                            .Where(e => string.IsNullOrEmpty(e.ErdA12))
                            .ToListAsync();
                        if (queryList.Count > 0)
                        {
                            var apply = new Apply
                            {
                                HisCheckno = "000",
                                HisBranch = item.BranchId,
                                HisCourse = "",
                                HisAccount = account1,
                                HisA1 = account2,
                                HisUsr1 = item.UserId,
                                HisDate = formatted,
                                HisA5 = $"erd_a2 between '{account1}' and '{account2}'",
                                HisA6 = rndm.ToString()
                            };
                            _context.Applies.Add(apply);
                            int result = _context.SaveChanges();

                            if (result > 0)
                            {
                                rtn.str1 += $"{item.BranchId} 明細表補登成功_";
                            }
                            else
                            {
                                rtn.str1 += $"{item.BranchId} 明細表補登失敗";
                                return rtn;
                            }

                            foreach (var erd in queryList)
                            {
                                affectedRows = _context.Erds.Where(a => a.ErdDn == erd.ErdDn).ExecuteUpdate(setters => setters.SetProperty(a => a.ErdA12, item.UserId).SetProperty(a => a.ErdN18, rndm));
                                if (affectedRows < 1)
                                {
                                    rtn.str2 = $"使用者{item.UserId}補登失敗, Dn = {erd.ErdDn}";
                                    return rtn;
                                }
                                else sum1 += 1;

                                var log1 = new Smslogtest
                                {
                                    Niserial = 0,
                                    Niprogramdn = "\"",
                                    Nidate = formatted2,
                                    Niusername = $"chk20-{account1}-{account2}",
                                    Niremarks1 = "Checkin Data OK!!",
                                    Niremarks2 = erd.ErdDn,
                                    Niremarks3 = item.UserId,
                                    Niremarks4 = "File",
                                    Niremarks5 = "1",
                                    Nicheck = "checkin_open"
                                };
                                _context.Smslogtests.Add(log1);
                                int result2 = _context.SaveChanges();
                                if (result2 > 0)
                                {
                                    sum2 += 1;
                                }
                                else
                                {
                                    rtn.str3 += $"{item.BranchId} Log1紀錄更新失敗";
                                    return rtn;
                                }

                                var log2 = new Smslogtest
                                {
                                    Niserial = 0,
                                    Niprogramdn = "Item1",
                                    Nidate = formatted2,
                                    Niusername = $"chk20-{account1}-{account2}",
                                    Niremarks1 = "Checkin OK!!",
                                    Niremarks2 = erd.ErdDn,
                                    Niremarks3 = item.UserId,
                                    Niremarks4 = "LDAP",
                                    Niremarks5 = "Basic",
                                    Nicheck = "checkin_open"
                                };
                                _context.Smslogtests.Add(log2);
                                int result3 = _context.SaveChanges();
                                if (result3 > 0)
                                {
                                    sum3 += 1;
                                }
                                else
                                {
                                    rtn.str3 += $"{item.BranchId} Log2紀錄更新失敗";
                                    return rtn;
                                }
                            }
                            var query = await _context.Smslogtests
                            .Where(x => x.Niusername == $"chk20-{account1}-{account2}" &&
                                        x.Niremarks3 == item.UserId &&
                                        x.Niprogramdn == "Item1" &&
                                        x.Nicheck.Substring(0, 7) == "checkin")
                            .ToListAsync();
                            total1 += queryList.Count();
                            total2 += query.Count();

                            var log3 = new Smslogtest
                            {
                                Niprogramdn = "Chk20",
                                Nidate = formatted2,
                                Niusername = $"chk20-{account1}-{account2}",
                                Niremarks1 = $"chk20 {queryList.Count}Data",
                                Niremarks2 = $"{sum1}#{sum2}#{sum3}#{query.Count}",
                                Niremarks3 = item.UserId,
                                Niremarks4 = "File",
                                Niremarks5 = "1",
                                Nicheck = "checkin_open"
                            };

                            _context.Smslogtests.Add(log3);
                            int result4 = _context.SaveChanges();
                            if (result4 != 1)
                            {
                                rtn.str6 = "chk20紀錄更新失敗";
                            }
                        }
                        else
                        {
                            rtn.str1 = "Erd資料查詢失敗";
                            return rtn;
                        }
                    }
                }
                rtn.str4 = $"總處理筆數 : {total1}";
                rtn.str5 = $"總成功筆數 : {total2}";

            }
            catch (Exception ex)
            {

            }
            return rtn;
        }

        [HttpPost]
        public async Task<ActionResult<BranchPreAuditorRecordDTOout>> SubmitBPAR(List<BranchPreAuditorRecordDTOin> inData) //人員更新按鈕
        {
            BranchPreAuditorRecordDTOout rtn = new BranchPreAuditorRecordDTOout();
            int affectedRows = 0;
            try
            {
                foreach (var item in inData)
                {
                    if (string.IsNullOrEmpty(item.UserId)) item.UserId = "";
                    affectedRows += _context.Brhpresets.Where(a => a.Brhbankid == item.BranchId).ExecuteUpdate(setters => setters.SetProperty(a => a.Userx, item.UserId).SetProperty(a => a.Namex, item.UserId.Length != 6 ? "" : item.UserName));
                }
            }
            catch (Exception e)
            {

            }
            return rtn;
        }

        [HttpPost]
        public async Task<ActionResult<string>> SubmitInvalidBPAM(BranchPreAuditorRecordDTOin inData)
        {
            return NoContent();
        }

        private string Cache(string json)
        {

            return "";
        }

    }

    public class BranchPreAuditorRecordDTOin
    {
        [Display(Name = "序號")]
        public string? Id { get; set; }
        [Display(Name = "分別行")]
        public string? BranchId { get; set; }
        [Display(Name = "分行名稱")]
        public string? BranchName { get; set; }

        [Display(Name = "預審人員")]
        public string? UserName { get; set; }
        [Display(Name = "行員代號")]
        public string? UserId { get; set; }
        [Display(Name = "數量")]
        public string? A3amount { get; set; }
    }
    public class BranchPreAuditorRecordDTOout
    {
        [Display(Name = "明細表補登")]
        public string str1 { get; set; }
        [Display(Name = "使用者補登")]
        public string str2 { get; set; }
        [Display(Name = "Log紀錄更新")]
        public string str3 { get; set; }
        [Display(Name = "總處理筆數")]
        public string str4 { get; set; }
        [Display(Name = "總成功筆數")]
        public string str5 { get; set; }

        [Display(Name = "chk20紀錄更新")]
        public string str6 { get; set; }
    }
}
