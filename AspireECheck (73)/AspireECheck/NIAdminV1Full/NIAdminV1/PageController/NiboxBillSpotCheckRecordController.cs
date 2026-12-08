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
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace NIAdminV1.PageController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class NiboxBillSpotCheckRecordController : NIController //中心主管_作業管理_抽查票據功能_提回票據業務抽查紀錄表
    {
        private readonly MegaContext _context;

        public NiboxBillSpotCheckRecordController(MegaContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<NiboxBillSpotCheckRecordDTOin>> InitialNBSCR()
        {
            var now = DateTime.Now;
            var rtn = new NiboxBillSpotCheckRecordDTOin()
            {
                Year = now.Year,
                Month = now.Month,
                StartDate = now.Day,
                EndDate = now.Day
            };
            return rtn;
        }

        [HttpPost]
        public async Task<ActionResult<List<NiboxBillSpotCheckRecordDTOout>>> SubmitNBSCR(NiboxBillSpotCheckRecordDTOin inData)
        {
            try
            {
                List<NiboxBillSpotCheckRecordDTOout> rtnList = new List<NiboxBillSpotCheckRecordDTOout>();
                DateTime Stdate = new DateTime((int)inData.Year, (int)inData.Month, (int)inData.StartDate);
                DateTime Enddate = new DateTime((int)inData.Year, (int)inData.Month, (int)inData.EndDate);
                string StdateStr = Stdate.ToString("yyyy/MM/dd");
                string EnddateStr = Enddate.ToString("yyyy/MM/dd");

                var dataList = await _context.Applies
                    .Where(x => x.HisCheckno != "000")
                    .Where(x => x.HisCheckno != "123")
                    .Where(x => DateTime.ParseExact(x.HisDate, "yyyy/MM/dd", null) >= DateTime.ParseExact(StdateStr, "yyyy/MM/dd", null))
                    .Where(x => DateTime.ParseExact(x.HisDate, "yyyy/MM/dd", null) <= DateTime.ParseExact(EnddateStr, "yyyy/MM/dd", null))
                    .OrderBy(x => x.HisDate).ToListAsync();
                if (dataList.Count > 0)
                {
                    foreach (var data in dataList)
                    {
                        switch (data.HisSelect)
                        {
                            case "0":
                                data.HisSelect = "核印要項結果正確";
                                break;
                            case "1":
                                data.HisSelect = "核印結果不正確";
                                break;
                            case "2":
                                data.HisSelect = "核對要項不正確";
                                break;
                            case "3":
                                data.HisSelect = "核印要項結果不正確";
                                break;
                        }
                        if (string.IsNullOrEmpty(data.HisUsr2))
                        {
                            switch (data.HisUsr2)
                            {
                                case "0":
                                    data.HisUsr2 = "未核印";
                                    break;
                                case "11":
                                    data.HisUsr2 = "自動核印";
                                    break;
                                default:
                                    data.HisUsr2 = "其他";
                                    break;
                            }
                        }
                        NiboxBillSpotCheckRecordDTOout rtn = new NiboxBillSpotCheckRecordDTOout()
                        {
                            HisAccount = data.HisAccount,
                            HisCheckNo = data.HisCheckno,
                            HisBranch = data.HisBranch,
                            HisAmount = data.HisAmount,
                            HisSelect = data.HisSelect,
                            HisUser2 = data.HisUsr2,
                            HisA2 = data.HisA2,
                            HisUser1 = data.HisUsr1,
                            HisDate = data.HisDate
                        };
                        rtnList.Add(rtn);
                    }
                }
                else
                {

                }
                return rtnList;
            }

            catch (Exception ex)
            {
                return Ok(new List<NiboxBillSpotCheckRecordDTOout>());
            }
        }


        [HttpPost]
        public async Task<ActionResult<string>> SubmitInvalidNBSCR(NiboxBillSpotCheckRecordDTOin inData)
        {
            return NoContent();
        }

        private string Cache(string json)
        {
            return "";
        }
    }

    public class NiboxBillSpotCheckRecordDTOin
    {
        [Display(Name = "年")]
        public int? Year { get; set; }
        [Display(Name = "月")]
        public int? Month { get; set; }
        [Display(Name = "開始日")]
        public int? StartDate { get; set; }
        [Display(Name = "結束日")]
        public int? EndDate { get; set; }
    }

    public class NiboxBillSpotCheckRecordDTOout
    {
        [Display(Name = "帳號")]
        public string HisAccount { get; set; }

        [Display(Name = "票號")]
        public string HisCheckNo { get; set; }

        [Display(Name = "分行")]
        public string HisBranch { get; set; }

        [Display(Name = "金額")]
        public string HisAmount { get; set; }

        [Display(Name = "檢查結果")]
        public string HisSelect { get; set; }

        [Display(Name = "核印人員")]
        public string HisUser2 { get; set; }

        [Display(Name = "要項審核")]
        public string HisA2 { get; set; }

        [Display(Name = "抽查人員")]
        public string HisUser1 { get; set; }

        [Display(Name = "交易日")]
        public string HisDate { get; set; }

    }
}