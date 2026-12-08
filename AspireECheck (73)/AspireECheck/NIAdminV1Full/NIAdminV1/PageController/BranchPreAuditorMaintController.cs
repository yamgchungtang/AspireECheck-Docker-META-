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

namespace NIAdminV1.PageController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class BranchPreAuditorMaintController : NIController  //中心主管_作業管理_預審票據記錄_分行別預審人員維護
    {
        private readonly MegaContext _context;

        public BranchPreAuditorMaintController(MegaContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<List<string>>> InitialUserInfoBPAM()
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
        public async Task<ActionResult<List<BranchPreAuditorMaintDTOin>>> InitialBPAM()
        {
            List<BranchPreAuditorMaintDTOin> rtnList = new List<BranchPreAuditorMaintDTOin>(); 
            int i = 1;
            try
            {
                var dataList = await _context.Brhpresets.OrderBy(a => a.Brhbankid).ToListAsync();
                foreach (var item in dataList)
                {
                    var rtn = new BranchPreAuditorMaintDTOin()
                    {
                        Id = i.ToString(),
                        BranchId = item.Brhbankid,
                        BranchName = item.Brhbankname,
                        UserId = item.Userx,
                        UserName = item.Namex,
                        A3amount = item.Countx.ToString()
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
        public async Task<ActionResult<BranchPreAuditorMaintDTOout>> SubmitBPAM(List<BranchPreAuditorMaintDTOin> inData)//人員更新按鈕
        {
            // update
            BranchPreAuditorMaintDTOout rtn= new BranchPreAuditorMaintDTOout();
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
        public async Task<ActionResult<BranchPreAuditorMaintDTOout>> InsertBPAM(List<BranchPreAuditorMaintDTOin> inData)//人員更新按鈕
        {
            // update
            BranchPreAuditorMaintDTOout rtn = new BranchPreAuditorMaintDTOout();
            int affectedRows = 0;
            try
            {
                foreach (var item in inData)
                {
                    try
                    {
                        Brhpreset one = new();
                        _context.Brhpresets.Add(one);
                        one.Id = 0;
                        one.Userx = item.UserId;
                        one.Namex = item.UserName;
                        one.Countx = Decimal.Parse(item.A3amount);
                        one.Brhbankid = item.BranchId;
                        one.Brhbankname = item.BranchName;
                        one.Status = "0";
                        await _context.SaveChangesAsync();
                        affectedRows++;
                    }
                    catch (Exception e) {
                    }

                    //if (string.IsNullOrEmpty(item.UserId)) item.UserId = "";
                    //affectedRows += _context.Brhpresets.Where(a => a.Brhbankid == item.BranchId).ExecuteUpdate(setters => setters.SetProperty(a => a.Userx, item.UserId).SetProperty(a => a.Namex, item.UserId.Length != 6 ? "" : item.UserName));
                }
            }
            catch (Exception e)
            {

            }
            return rtn;
        }

        [HttpPost]
        public async Task<ActionResult<BranchPreAuditorMaintDTOout>> DeleteBPAM(List<BranchPreAuditorMaintDTOin> inData)//人員更新按鈕
        {
            // update
            BranchPreAuditorMaintDTOout rtn = new BranchPreAuditorMaintDTOout();
            int affectedRows = 0;
            try
            {
                foreach (var item in inData)
                {
                    if (string.IsNullOrEmpty(item.UserId)) item.UserId = "";
                    affectedRows += _context.Brhpresets.Where(a => a.Brhbankid == item.BranchId).ExecuteDelete();
                }
            }
            catch (Exception e)
            {

            }
            return rtn;
        }

        [HttpPost]
        public async Task<ActionResult<string>> SubmitInvalidBPAM(BranchPreAuditorMaintDTOin inData)
        {
            return NoContent();
        }

        private string Cache(string json)
        {

            return "";
        }

    }

    public class BranchPreAuditorMaintDTOin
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
    public class BranchPreAuditorMaintDTOout 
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
