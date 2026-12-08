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
using static NIAdminV1.MegaController.PreJobSettingController;
using System.ComponentModel.DataAnnotations.Schema;
//using NIAdminV1.ModelsInbound;

namespace NIAdminV1.MegaController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class BillInfoEnquiryExController : NIController //中心主管_查詢交易_票據資料查詢
    {
        private readonly MegaContext _context;

        public BillInfoEnquiryExController(MegaContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<BillInfoEnquiryDTOin>> InitialBIE()
        {
            string bankids = "";
            List<string> outData = new();
            var data = new BillInfoEnquiryDTOin();
            try
            {
                outData = await _context.Brhstatuses.OrderBy(a => a.Brhbankid).Select(a => a.Brhbankid).ToListAsync();
                for (int i = 0; i < outData.Count; i++)
                {
                    if (i == outData.Count - 1)
                    {
                        bankids += outData[i];
                    }
                    else
                    {
                        bankids += (outData[i] + "_");
                    }
                }
                data.ErdA3 = bankids;
                return data;
            }
            catch
            {
                return data;
            }
        }

        [HttpPost]
        public async Task<ActionResult<List<BillInfoEnquiryExDTOout>>> SubmitBIE(BillInfoEnquiryDTOin inData)
        {
            try
            {
                Dictionary<string, string>? dictDispatch=null;
                if (dictDispatch == null) { 
                    dictDispatch = _context.Dispatches
                   .Select(e => new { e.Cn, e.Ou })
                   .ToDictionary(e => e.Cn, e => e.Ou);
                }


                List<BillInfoEnquiryExDTOout> outData = new List<BillInfoEnquiryExDTOout>();
                List<string> branchList = new List<string>();
                List<Erd> erdList = new List<Erd>();
                List<Bkerd> bkerdList = new List<Bkerd>();
                try
                {
                    if (!string.IsNullOrEmpty(inData.ErdA3) &&                        
                        inData.ErdA3.Contains("_"))
                    {
                        branchList = inData.ErdA3.Split('_').ToList();
                    }
                    else if (!string.IsNullOrEmpty(inData.ErdA3))
                    {
                        branchList.Add(inData.ErdA3);
                    }

                    switch (inData.TicketMode?? "今日票據")
                    {
                        case "今日票據":
                           
                            erdList = await GetErdList(inData) ?? new List<Erd>();

                            if (branchList.Any() && branchList.Count > 1)
                            {
                                erdList = erdList.Where(e => branchList.Any(a => e.ErdA3.Contains(a))).ToList();
                            }
                            else if (branchList.Count == 1)
                            {
                                erdList = erdList.Where(e => e.ErdA3 == branchList[0]).ToList();
                            }
                            //var erdListJoin = erdList.ToList();
                            //var q = from ldapItem in _context.Ldaps
                            //        join erd in erdListJoin on ldapItem.ErdDn equals erd.ErdDn into ErdGroup
                            //        from erd in ErdGroup.DefaultIfEmpty()
                            //        select new
                            //        {
                            //            ldapItem,
                            //            erd
                            //        };

                            //var erdDns = erdList
                            //    .Where(e => e != null && !string.IsNullOrEmpty(e.ErdDn))
                            //    .Select(e => e.ErdDn)
                            //    .ToList();

                            var erdDns = erdList
                            .Where(e => e != null && !string.IsNullOrEmpty(e.ErdDn))
                            .Select(e => e.ErdDn)
                            .ToList();

                            var ldapItems = await _context.Ldaps
                                //.Where(l => erdDns.Contains(l.ErdDn))
                                .ToListAsync();

                            //var joined = from ldap in ldapItems
                            //             join erd in erdList on ldap.ErdDn equals erd.ErdDn
                            //             select new
                            //             {
                            //                 ldap,
                            //                 erd
                            //             };
                            //var joined = from ldap in ldapItems
                            //             join erd in erdList on ldap.ErdDn equals erd.ErdDn into erdGroup
                            //             from erd in erdGroup.DefaultIfEmpty() // ← makes it a LEFT JOIN
                            //             select new
                            //             {
                            //                 ldap,
                            //                 erd // may be null if no match
                            //             };
                            //int aa = joined.Count();
                            var rightJoin = from erd in erdList
                                            join ldap in ldapItems on erd.ErdDn equals ldap.ErdDn into ldapGroup
                                            from ldap in ldapGroup.DefaultIfEmpty() // ← simulates RIGHT JOIN
                                            select new
                                            {
                                                erd,
                                                ldap
                                            };

                            ////outData = erdList.Select((e, idx) => new BillInfoEnquiryExDTOout()
                            //{
                            //    Id = idx + 1,
                            //    ErdA2 = e.erd.ErdA2,
                            //    ErdA1 = e.erd.ErdA1,
                            //    ErdA3 = e.erd.ErdA3,
                            //    ErdN1 = e.erd.ErdN1 != null ? e.erd.ErdN1.ToString() : "",
                            //    ErdA5Date = e.erd.ErdA5.Substring(0, 8),
                            //    Cn = e.ldap.VmSdn!=null? (e.ldap.VmSdn.Split(","))[0]:"",
                            //    Ou = dictDispatch[e.ldap.VmSdn != null ? (e.ldap.VmSdn.Split(","))[0] : ""],
                            //}).ToList();


                            //            outData = joined.Select((e, idx) => new BillInfoEnquiryExDTOout
                            //            {
                            //                Id = idx + 1,
                            //                ErdA2 = e.erd?.ErdA2 ?? "",
                            //                ErdA1 = e.erd?.ErdA1 ?? "",
                            //                ErdA3 = e.erd?.ErdA3 ?? "",
                            //                ErdN1 = e.erd?.ErdN1?.ToString() ?? "",
                            //                ErdA5Date = !string.IsNullOrEmpty(e.erd?.ErdA5) && e.erd.ErdA5.Length >= 8? e.erd.ErdA5.Substring(0, 8)
                            //: "",
                            //                Cn = e.ldap.VmSdn != null ? e.ldap.VmSdn.Split(',')[0] : "",
                            //                Ou = dictDispatch.TryGetValue(e.ldap.VmSdn?.Split(',')[0] ?? "", out var ouVal) ? ouVal : ""
                            //            }).ToList();


                            outData = rightJoin.Select((e, idx) => new BillInfoEnquiryExDTOout
                            {
                                Id = idx + 1,
                                ErdA1 = e.erd.ErdA1,
                                ErdA2 = e.erd.ErdA2,
                                ErdA3 = e.erd.ErdA3,
                                ErdN1 = e.erd.ErdN1?.ToString() ?? "",
                                ErdA5Date = !string.IsNullOrEmpty(e.erd.ErdA5) && e.erd.ErdA5.Length >= 8
                                          ? e.erd.ErdA5.Substring(0, 8)
                                          : "",
                                Cn = e.ldap?.VmSdn?.Split(',')[0] ?? "",

                                // safely lookup in dictDispatch only if VmSdn is not null
                                Ou = e.ldap?.VmSdn != null && dictDispatch.TryGetValue(e.ldap.VmSdn.Split(',')[0], out var ouVal)
                                 ? ouVal
                                 : ""
                            }).ToList();
                            break;

                        case "歷史票據":
                            bkerdList = await GetBKErdList(inData);

                            if (branchList.Any() && branchList.Count > 1)
                            {
                                bkerdList = bkerdList.Where(e => branchList.Any(a => e.ErdA3.Contains(a))).ToList();
                            }
                            else if (branchList.Count == 1)
                            {
                                bkerdList = bkerdList.Where(e => e.ErdA3 == branchList[0]).ToList();
                            }
                            outData = bkerdList.Select((e, idx) => new BillInfoEnquiryExDTOout()
                            {
                                Id = idx + 1,
                                ErdA2 = e.ErdA2,
                                ErdA1 = e.ErdA1,
                                ErdA3 = e.ErdA3,
                                ErdN1 = e.ErdN1 != null ? e.ErdN1.ToString() : "",
                                ErdA5Date = e.ErdA5.Substring(0, 8)
                            }).ToList();
                            break;
                    }
                }
                catch (Exception ex)
                {

                }

                return outData;
            }

            catch (DbUpdateConcurrencyException)
            {
                throw;
            }
           
            return NoContent();
        }


        [HttpPut]
        public async Task<ActionResult<string>> SubmitInvalidBIE(BillInfoEnquiryDTOin inData)
        {


            return NoContent();
        }

        private string Cache(string json)
        {

            return "";
        }


        private async Task<List<Erd>> GetErdList(BillInfoEnquiryDTOin inData)
        {
            List<Erd> erdlist = new List<Erd>();
            try
            {
                var query =
                         from erd in _context.Erds
                         join ldapItem in _context.Ldaps on erd.ErdDn equals ldapItem.ErdDn into ldapGroup
                         from ldap in ldapGroup.DefaultIfEmpty()
                         join mrdfItem in _context.Mrdfs
                             on new { BillNo = erd.ErdA1, AccIdNo = erd.ErdA2 }
                             equals new { BillNo = mrdfItem.MrdfBillNo, AccIdNo = mrdfItem.MrdfAccIdNo } into mrdfGroup
                         from mrdf in mrdfGroup.DefaultIfEmpty()
                         select new
                         {
                             erd,
                             ldap,
                             mrdf
                         };
                var a = query.Count();
                switch (inData.CheckMode)
                {
                    case "核印":
                        query = query.Where(a => a.erd.ErdA11.Contains(inData.UserID));
                        break;
                    case "要項審查":
                        query = query.Where(a => a.erd.ErdA12 == inData.UserID);
                        break;
                }

                switch (inData.TicketType)
                {
                    case "所有票據":
                        break;
                    case "已兌付票據":
                        query = query.Where(a => a.erd.ErdN5 == 0 && a.ldap.VmDn.Contains("dc=CheckOK"));
                        break;
                    case "分行待處理":
                        query = query.Where(a => a.erd.ErdN5 == 1 && a.ldap.VmDn.Contains("dc=CheckNO"));
                        break;
                    case "已退票票據":
                        query = query.Where(a => a.erd.ErdN5 == 2 && a.ldap.VmDn.Contains("dc=CheckNO"));
                        break;
                    case "場外退票票據":
                        query = query.Where(a => a.erd.ErdN5 == 3);
                        break;
                    case "強制退票":
                        query = query.Where(a => a.erd.ErdN5 == 4);
                        break;
                    case "補場外退票票據":
                        query = query.Where(a => a.erd.ErdN5 == 5);
                        break;
                    case "已撤票票據":
                        query = query.Where(a => a.erd.ErdN5 == 6);
                        break;
                    case "印鑑要項異常":
                        query = query.Where(a =>
                            ((a.erd.ErdA11 == null || a.erd.ErdA11 == "") && a.erd.ErdN10 != 11)
                            || (a.erd.ErdA12 == null || a.erd.ErdA12 == ""));
                        break;
                    case "重提付訖票據":
                        query = query.Where(a => (a.erd.ErdN7 / 10000 == 1) || (a.erd.ErdN7 == 1) && a.ldap.VmDn.Contains("dc=CheckOK"));
                        break;
                    case "整批票據喪失":
                        query = query.Where(a =>
                            (a.mrdf.MrdfItemCode == "0" || a.mrdf.MrdfItemCode == "1") &&
                            ((a.erd.ErdA1 + a.erd.ErdA2 + a.erd.ErdN1) == (a.mrdf.MrdfBillNo + a.mrdf.MrdfAccIdNo + a.mrdf.MrdfTxnAmt)));
                        break;
                    case "自動核印通過":
                        query = query.Where(a => a.erd.ErdN10 == 11);
                        break;
                }

                //科目處理
                if (!string.IsNullOrEmpty(inData.Subjects))
                {
                    query = query.Where(e => e.erd.ErdA2.Substring(3, 2) == inData.Subjects);
                }

                // 應用帳號條件
                if (!string.IsNullOrEmpty(inData.Account))
                {
                    if (inData.Account.Length < 6)
                    {
                        // 帳號補零處理
                        string zero = new string('0', 6 - inData.Account.Length);
                        string fullAccount = inData.Subjects + zero + inData.Account;

                        if (!string.IsNullOrEmpty(inData.ErdA3) && !inData.ErdA3.Contains("_"))
                        {
                            // 完整帳號匹配
                            query = query.Where(e => e.erd.ErdA2 == inData.ErdA3 + fullAccount);
                        }
                        else
                        {
                            // 部分帳號匹配
                            query = query.Where(e => e.erd.ErdA2.EndsWith(fullAccount));
                        }
                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(inData.Subjects))
                        {
                            // 科目+完整帳號匹配
                            string fullAccount = inData.Subjects + inData.Account;

                            if (!string.IsNullOrEmpty(inData.ErdA3) && !inData.ErdA3.Contains("_"))
                            {
                                query = query.Where(e => e.erd.ErdA2 == inData.ErdA3 + fullAccount);
                            }
                            else
                            {
                                query = query.Where(e => e.erd.ErdA2.EndsWith(fullAccount));
                            }
                        }
                        else
                        {
                            // 只匹配帳號部分
                            query = query.Where(e => e.erd.ErdA2.Substring(5, 6) == inData.Account);
                        }
                    }
                }
                var dtoIn = new ErdDTOin01a
                {
                   
                    ErdUser = inData.UserID,
                    ErdA1StartStr = inData.ErdA1StartNum,
                    ErdA1EndStr = inData.ErdA1EndNum,
                    ErdA5 = string.IsNullOrEmpty(inData.ErdA5) ? "" : inData.ErdA5.ToUpper(),
                    ErdA10 = inData.ErdA10,
                    ErdN1 = inData.ErdN1,
                    ErdA5StartStr = inData.ErdA5StartDate,
                    ErdA5EndStr = inData.ErdA5EndDate
                };

                // 把能在資料庫端做的過濾都做完
                var erdQuery = query.Select(a => a.erd);
                QueryFilter(dtoIn, ref erdQuery);

                erdlist = await erdQuery.ToListAsync();
            }
            catch(Exception ex)
            {

            }
            return erdlist;
        }

        private async Task<List<Bkerd>> GetBKErdList(BillInfoEnquiryDTOin inData)
        {
            List<Bkerd> bkErdList = new List<Bkerd>();
            try
            {
                var query = _context.Bkerds.Where(e => 1 == 1);

                switch (inData.CheckMode)
                {
                    case "核印":
                        query = query.Where(a => a.ErdA11.Contains(inData.UserID));
                        break;
                    case "要項審查":
                        query = query.Where(a => a.ErdA12 == inData.UserID);
                        break;
                }

                switch (inData.TicketType)
                {
                    case "所有票據":
                        break;
                    case "已兌付票據":
                        query = query.Where(a => a.ErdN5 == 0);
                        break;
                    case "分行待處理":
                        query = query.Where(a => a.ErdN5 == 1);
                        break;
                    case "已退票票據":
                        query = query.Where(a => a.ErdN5 == 2);
                        break;
                    case "場外退票票據":
                        query = query.Where(a => a.ErdN5 == 3);
                        break;
                    case "強制退票":
                        query = query.Where(a => a.ErdN5 == 4);
                        break;
                    case "補場外退票票據":
                        query = query.Where(a => a.ErdN5 == 5);
                        break;
                    case "已撤票票據":
                        query = query.Where(a => a.ErdN5 == 6);
                        break;
                    case "印鑑要項異常":
                        query = query.Where(a =>
                            ((a.ErdA11 == null || a.ErdA11 == "") && a.ErdN10 != 11)
                            || (a.ErdA12 == null || a.ErdA12 == ""));
                        break;
                    case "重提付訖票據":
                        query = query.Where(a => (a.ErdN7 / 10000 == 1) || (a.ErdN7 == 1));
                        break;
                    case "整批票據喪失":
                        break;
                    case "自動核印通過":
                        query = query.Where(a => a.ErdN10 == 11);
                        break;
                }

                //科目處理
                if (!string.IsNullOrEmpty(inData.Subjects))
                {
                    query = query.Where(e => e.ErdA2.Substring(3, 2) == inData.Subjects);
                }

                // 應用帳號條件
                if (!string.IsNullOrEmpty(inData.Account))
                {
                    if (inData.Account.Length < 6)
                    {
                        // 帳號補零處理
                        string zero = new string('0', 6 - inData.Account.Length);
                        string fullAccount = inData.Subjects + zero + inData.Account;

                        if (!string.IsNullOrEmpty(inData.ErdA3) && !inData.ErdA3.Contains("_"))
                        {
                            // 完整帳號匹配
                            query = query.Where(e => e.ErdA2 == inData.ErdA3 + fullAccount);
                        }
                        else
                        {
                            // 部分帳號匹配
                            query = query.Where(e => e.ErdA2.EndsWith(fullAccount));
                        }
                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(inData.Subjects))
                        {
                            // 科目+完整帳號匹配
                            string fullAccount = inData.Subjects + inData.Account;

                            if (!string.IsNullOrEmpty(inData.ErdA3) && !inData.ErdA3.Contains("_"))
                            {
                                query = query.Where(e => e.ErdA2 == inData.ErdA3 + fullAccount);
                            }
                            else
                            {
                                query = query.Where(e => e.ErdA2.EndsWith(fullAccount));
                            }
                        }
                        else
                        {
                            // 只匹配帳號部分
                            query = query.Where(e => e.ErdA2.Substring(5, 6) == inData.Account);
                        }
                    }
                }

                var dtoIn = new ErdDTOin01a
                {
                  
                    ErdUser = inData.UserID,
                    ErdA1StartStr = inData.ErdA1StartNum,
                    ErdA1EndStr = inData.ErdA1EndNum,
                    ErdA5 = string.IsNullOrEmpty(inData.ErdA5) ? "" : inData.ErdA5.ToUpper(),
                    ErdA10 = inData.ErdA10,
                    ErdN1 = inData.ErdN1,
                    ErdA5StartStr = inData.ErdA5StartDate,
                    ErdA5EndStr = inData.ErdA5EndDate
                };

                QueryFilter(dtoIn, ref query);

                bkErdList = await query.ToListAsync();
            }
            catch(Exception ex)
            {

            }
            return bkErdList;
        }
    }
    public class BillInfoEnquiryExDTOout : BillInfoEnquiryDTOout//中心主管_查詢交易_票據資料查詢
    {
        [Display(Name = "位置代碼"), MaxLength(50)]
        public string? Cn { get; set; }
        [Display(Name = "位置簡稱"), MaxLength(250)]
        public string? Ou { get; set; }
    }
    //public class BillInfoEnquiryDTOin 
    //{
    //    [Display(Name = "分行別")]//, MaxLength(3, ErrorMessage = "分行別長度不得超過 3 個字")]
    //    public string? ErdA3 { get; set; }

    //    [Display(Name = "科目"), MaxLength(2)]
    //    public string? Subjects { get; set; } //erd_a2: ErdA3+subjects+ErdA2

    //    [Display(Name = "帳號"), MaxLength(6)]
    //    public string? Account { get; set; }

    //    [Display(Name = "票號_起"), MaxLength(7)]
    //    public string? ErdA1StartNum { get; set; }

    //    [Display(Name = "票號_訖"), MaxLength(7)]
    //    public string? ErdA1EndNum { get; set; }

    //    [Display(Name = "金額")]
    //    public string? ErdN1 { get; set; }


    //    [Display(Name = "核印或要項人員找票")] // 選項:無 / 核印 / 要項審查
    //    public string? CheckMode { get; set; }

    //    public string? UserID { get; set; }

    //    [Display(Name = "退票理由單號")]
    //    public string? ErdA10 { get; set; }


    //    [Display(Name = "紮計序號")]
    //    public string? ErdA5 { get; set; }

    //    [Display(Name = "票據")] // 選項:今日票據 / 歷史票據
    //    public string? TicketMode { get; set; }


    //    [Display(Name = "種類")] // 選項:所有票據 / 已兌付票據 / 分行待處理 / 已退票票據 / 場外退票票據 / 補場外退票票據 / 印鑑要項異常 / 重提付訖票據/
    //    public string? TicketType { get; set; }

    //    [Display(Name = "提回日期_起")]
    //    public string? ErdA5StartDate { get; set; } //substring(ErdA5, 1, 8)

    //    [Display(Name = "提回日期_訖")]
    //    public string? ErdA5EndDate { get; set; }//substring(ErdA5, 1, 8)

    //}

    //public class ErdDTOin01a 
    //{
    //    //public string? ErdA1StartNum { get; set; } //票號
    //    public string? ErdA1StartStr { get; set; } //票號

    //    //public string? ErdA1EndNum { get; set; } //票號
    //    public string? ErdA1EndStr { get; set; } //票號

    //    public string? ErdA2 { get; set; }    //ErdA2: ErdA3+subjects+account

    //    public string? ErdA3 { get; set; } //分行別

    //    //[Display(Name = "科目"), MaxLength(2)]
    //    //public string subjects { get; set; }


    //    //public string Account { get; set; }

    //    //[Display(Name = "核印或要項人員找票")] // 選項:無 / 核印 / 要項審查
    //    //public string checkMode { get; set; }

    //    //public string userID { get; set; }

    //    public string? ErdUser { get; set; }

    //    public string? ErdA4 { get; set; }

    //    public string? ErdA5 { get; set; } //紮計序號

    //    public string? ErdA10 { get; set; } //退票理由單號

    //    public string? ErdA11 { get; set; } //退票理由單號

    //    public string? ErdA12 { get; set; } //退票理由單號

    //    public string? ErdN1 { get; set; } //金額

    //    public string? ErdN5 { get; set; }

    //    public string? ErdN7 { get; set; }

    //    //public string? ErdA5StartDate { get; set; } //提回日期: substring(ErdA5, 1, 8)
    //    //public string? ErdA5EndDate { get; set; } //提回日期: substring(ErdA5, 1, 8)

    //    public string? ErdA5StartStr { get; set; } //提回日期: substring(ErdA5, 1, 8)

    //    public string? ErdA5EndStr { get; set; } //提回日期: substring(ErdA5, 1, 8)
    //}

    //public class BillInfoEnquiryDTOout //中心主管_查詢交易_票據資料查詢
    //{
    //    [Display(Name = "序號")]
    //    public int Id { get; set; }

    //    [Display(Name = "帳號")]
    //    public string ErdA2 { get; set; }

    //    [Display(Name = "票號")]
    //    public string ErdA1 { get; set; }

    //    [Display(Name = "分行別")]
    //    public string ErdA3 { get; set; }

    //    [Display(Name = "金額")]
    //    public string ErdN1 { get; set; }

    //    [Display(Name = "提回日期")]
    //    public string ErdA5Date { get; set; }
    //}
}
