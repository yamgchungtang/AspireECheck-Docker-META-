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
    public class UserBranchInfoManageController : NIController  //中心主管_作業管理_預審票據記錄_行員代號管理
    {
        private readonly MegaContext _context;

        public UserBranchInfoManageController(MegaContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<List<UserBranchInfoManageDTOin>>> InitialUBIM()
        {
            List<UserBranchInfoManageDTOin> rtnList = new List<UserBranchInfoManageDTOin>();
            try
            {
                var query = await _context.UserBranches
                        .OrderBy(x => x.Tempwork)
                        .ThenBy(x => x.Branchid)
                        .ThenBy(x => x.Userid)
                        .ToListAsync();
                foreach (var item in query)
                {
                    var rtn = new UserBranchInfoManageDTOin()
                    {
                        UserId = item.Userid,
                        UserName = item.Username,
                        BranchId = item.Branchid,
                        BranchName = item.Branchname
                    };
                    rtnList.Add(rtn);
                }
            }
            catch
            {
            }
            return rtnList;
        }

        [HttpPost]
        public async Task<ActionResult<UserBranchInfoManageDTOout>> SubmitDeleteUBIM(UserBranchInfoManageDTOin inData) //刪除
        {
            UserBranchInfoManageDTOout rtn = new UserBranchInfoManageDTOout();
            int affectedRows = 0;
            try
            {
                affectedRows = await _context.UserBranches.Where(x => x.Userid == inData.UserId).ExecuteDeleteAsync();
                if (affectedRows > 0) rtn.str1 = $"刪除{inData.UserId}成功";
                else rtn.str1 = $"刪除{inData.UserId}失敗";
            }
            catch (Exception e)
            {

            }
            return rtn;
        }

        [HttpPost]
        public async Task<ActionResult<UserBranchInfoManageDTOout>> SubmitAddUBIM(UserBranchInfoAddDTOin inData) //行員代號新增
        {
            UserBranchInfoManageDTOout rtn = new UserBranchInfoManageDTOout();
            int affectedRows = 0;
            try
            {
                var query = await _context.Brhstatuses.Where(a => a.Brhbankid == inData.BranchId).FirstOrDefaultAsync();
                if (inData.BranchWhere == "0") //CheckBox勾選中心
                {
                    var userBranch = new UserBranch
                    {
                        Userid = inData.UserId,
                        Username = inData.UserName,
                        Branchid = "中心",
                        Branchname = "作業中心",
                        Tempwork = "0"
                    };
                    _context.UserBranches.Add(userBranch);
                    affectedRows = _context.SaveChanges();
                    if (affectedRows > 0) rtn.str1 = $"新增{inData.UserId}成功";
                }
                else if (query != null)
                {
                    var userBranch = new UserBranch
                    {
                        Userid = inData.UserId,
                        Username = inData.UserName,
                        Branchid = inData.BranchId,
                        Branchname = query.Brhbankname,
                        Tempwork = "1"
                    };
                    _context.UserBranches.Add(userBranch);
                    affectedRows = _context.SaveChanges();
                    if (affectedRows > 0) rtn.str1 = $"新增{inData.UserId}成功";
                }
                else rtn.str1 = $"無此分行代號 : {inData.BranchId}";
                if (affectedRows == 0) rtn.str1 = $"新增{inData.UserId}失敗";
            }
            catch (Exception e)
            {

            }
            return rtn;
        }

        [HttpPost]
        public async Task<ActionResult<string>> SubmitInvalidUBIM(UserBranchInfoManageDTOin inData)
        {
            return NoContent();
        }

        private string Cache(string json)
        {

            return "";
        }

    }

    public class UserBranchInfoManageDTOin
    {
        [Display(Name = "行員代號")]
        public string? UserId { get; set; }
        [Display(Name = "行員姓名")]
        public string? UserName { get; set; }
        [Display(Name = "分行代號")]
        public string? BranchId { get; set; }
        [Display(Name = "分行名稱")]
        public string? BranchName { get; set; }
    }
    public class UserBranchInfoAddDTOin
    {
        [Display(Name = "行員代號")]
        public string? UserId { get; set; }
        [Display(Name = "行員姓名")]
        public string? UserName { get; set; }
        [Display(Name = "歸屬分行代號")]
        public string? BranchId { get; set; }
        [Display(Name = "中心")]
        public string? BranchWhere { get; set; }
    }

    public class UserBranchInfoManageDTOout
    {
        [Display(Name = "結果")]
        public string str1 { get; set; }
    }
}
