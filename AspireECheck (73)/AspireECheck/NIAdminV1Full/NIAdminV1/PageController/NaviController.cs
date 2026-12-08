using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NIAdminV1.Identity;
using NIAdminV1.Identity.MegaModels;
using NIAdminV1.Common;
using NIAdminV1.Models;
using Telerik.SvgIcons;

namespace NIAdminV1.PageController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class NaviController : NIController
    {
        private readonly IDecisionService _decision;
        private readonly IAccountService _account;

        /// <summary>
        /// 建構函式，初始化依賴注入 (DI) 服務
        /// </summary>
        /// <param name="decision">決策服務</param>
        /// <param name="account">帳號服務</param>
        public NaviController(IDecisionService decision, IAccountService account)
        {
            _decision = decision;
            _account = account;
        }

        /// <summary>
        /// 判斷某個 Action URL 是否應該被禁用
        /// </summary>
        /// <param name="ActionURL">要檢查的 Action URL</param>
        /// <returns>如果應該禁用則回傳 true，否則回傳 false</returns>
        private async Task<bool> forDisable(string ActionURL)
        {
            try
            {
                // 從 `_decision` 服務取得對應 URL 的權限設定
                var decisionResult = await _decision.FindByURL(ActionURL);
                var decisionOne = decisionResult.Value;
                var strategy = decisionOne.Format;

                // 根據不同的授權策略進行判斷
                switch (strategy)
                {
                    case "ByBothRole":
                        // 先檢查是否在負面角色內 (不應該有權限)
                        var negativeRoles = decisionOne.Params.Split(",");
                        var negativeCheck = await _account.IsInAnyRole(null, negativeRoles.ToList());
                        if (negativeCheck.errorCode == "0") return true;

                        // 再檢查是否有權限
                        var allowedRoles = decisionOne.ActionAcceptRoles.Split(",");
                        var roleCheck = await _account.IsInAnyRole(null, allowedRoles.ToList());
                        return roleCheck.errorCode != "0";

                    case "ByNegativeRole":
                        var negativeRoleList = decisionOne.ActionAcceptRoles.Split(",");
                        var negativeRoleCheck = await _account.IsInAnyRole(null, negativeRoleList.ToList());
                        return negativeRoleCheck.errorCode == "0";

                    case "ByRole":
                        var roleList = decisionOne.ActionAcceptRoles.Split(",");
                        var roleAuthCheck = await _account.IsInAnyRole(null, roleList.ToList());
                        return roleAuthCheck.errorCode != "0";

                    default:
                        return false;
                }
            }
            catch (Exception)
            {
                return false; // 發生例外時，預設為不禁用
            }
        }

        /// <summary>
        /// 初始化選單項目，回傳包含使用者權限的完整選單
        /// </summary>
        /// <returns>包含選單結構的 `List<MenuItem>`</returns>
        [HttpGet]
        public async Task<List<MenuItem>> Initial()
        {
            try
            {
                return await GetNavMenu("123");
            }
            catch(Exception e)
            {
                return new List<MenuItem>();
            }
            //try
            //{
            //    List<MenuItem> MenuItems = new()
            //    {
            //        new MenuItem
            //        {
            //            Text = "作業資料設定",
            //            Icon = SvgIcon.Menu.ToString(),
            //            Disabled = await forDisable("JobDataSettings"),
            //            Items = new List<MenuItem>()
            //            {
            //                new MenuItem
            //                {
            //                    Text = "使用者資料維護",
            //                    Icon = SvgIcon.Data.Name,
            //                    Url = "user",
            //                    Disabled = false
            //                },
            //                new MenuItem
            //                {
            //                    Text = "角色資料維護",
            //                    Icon = SvgIcon.Data.Name,
            //                    Url = "role",
            //                    Disabled = false
            //                },
            //                new MenuItem
            //                {
            //                    Text = "決策資料維護",
            //                    Icon = SvgIcon.Data.Name,
            //                    Url = "decision",
            //                    Disabled = false
            //                },
            //                new MenuItem
            //                {
            //                    Text = "派遣資料維護",
            //                    Icon = SvgIcon.Data.Name,
            //                    Url = "dispatch",
            //                    Disabled = false
            //                },
            //            },
            //            HasChildren = true
            //        },

            //        new MenuItem
            //        {
            //            Text = "報表查詢",
            //            Icon = SvgIcon.Menu.ToString(),
            //            Items = new List<MenuItem>()
            //            {
            //                new MenuItem
            //                {
            //                    Text = "使用者登 出/入 明細表",
            //                    Icon = SvgIcon.Table.ToString(),
            //                    Url = "reportQueryLogin",
            //                    Disabled = false
            //                }
            //            },
            //            HasChildren = true
            //        }
            //    };

            //    return MenuItems;
            //}
            //catch (Exception)
            //{
            //    return new List<MenuItem>(); // 發生錯誤時，回傳空選單
            //}
        }
        [HttpGet]
        public async Task<List<MenuItem>> GetNavMenu(string menuID)
        {
            List<MenuItem> MenuItems = new() {
				//20240812_David
				/*
				new MenuItem
				{
					Text = "Login",
					Url = "login",
					Disabled = false
				},
				 */
				new MenuItem(default, "作業資料設定", true, SvgIcon.Menu.ToString(), default, await forDisable("JobDataSettings"), default, default, default, default, default, new List<MenuItem>() {
                        new MenuItem(default, "使用者資料維護", default, SvgIcon.Data.Name, "user", false, default, default, default, default, default, default),
                        new MenuItem(default, default, default, default, default, default, default, true, default, default, default, default),
                        new MenuItem(default, "角色資料維護", default, SvgIcon.Data.Name, "role", false, default, default, default, default, default, default),
                        new MenuItem(default, "決策資料維護", default, SvgIcon.Data.Name, "decision", false, default, default, default, default, default, default)
                    //20240812_David
                    /*
                    new MenuItem
                    {
                         Text = "更改密碼", Url = "editpass", Disabled = false
                    }
                     */
                }),
                new MenuItem(default, default, default, default, default, default, default, true, default, default, default, default),
                new MenuItem(default, default, default, default, default, default, default, true, default, default, default, default),
                new MenuItem(default, "通用表單編號", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                        new MenuItem(default, "1.通用表單編號", default, SvgIcon.FormElement.Name, "formCode", false, default, default, default, default, default, default),
                        new MenuItem(default, default, default, default, default, default, default, true, default, default, default, default),
                        new MenuItem(default, "2-1.通用表單編號 PM 審核", default, SvgIcon.FormElement.Name, "formCodePM", false, default, default, default, default, default, default),
                        new MenuItem(default, "2-2.通用表單編號 Manager 審核", default, SvgIcon.FormElement.Name, "formCodeManager", false, default, default, default, default, default, default)
                }),
                new MenuItem(default, "軟體請求", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                        new MenuItem(default, "1.軟體請求", default, SvgIcon.FormElement.Name, "softRequest", false, default, default, default, default, default, default),
                        new MenuItem(default, default, default, default, default, default, default, true, default, default, default, default),
                        new MenuItem(default, "2.軟體請求 Manager 審核", default, SvgIcon.FormElement.Name, "softrequestManager", false, default, default, default, default, default, default),
                        new MenuItem(default, "3.軟體請求分配人驗收", default, SvgIcon.FormElement.Name, "softrequestEx", false, default, default, default, default, default, default),
                        new MenuItem(default, "4.軟體請求 Manager 結案", default, SvgIcon.FormElement.Name, "softRequestManager2", false, default, default, default, default, default, default)
                }),
                new MenuItem(default, default, default, default, default, default, default, true, default, default, default, default),
                new MenuItem(default, default, default, default, default, default, default, true, default, default, default, default),
                new MenuItem(default, "客戶資料設定", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                        new MenuItem(default, "客戶維護", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                new MenuItem(default, "銀行資料維護", default, SvgIcon.Data.Name, "customerBank", false, default, default, default, default, default, default),
                                new MenuItem(default, "銀行 分行/單位 資料維護", default, SvgIcon.Data.Name, "customer", false, default, default, default, default, default, default)
                        })
                }),
                new MenuItem(default, default, default, default, default, default, default, true, default, default, default, default),
                new MenuItem(default, "軟/硬 體資料設定", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                        new MenuItem(default, "軟體程式資料維護", default, SvgIcon.Data.Name, default, default, default, default, default, default, default, default),
                        new MenuItem(default, "硬體設備資料維護", default, SvgIcon.Data.Name, "device", false, default, default, default, default, default, default)
                }),
                new MenuItem(default, default, default, default, default, default, default, true, default, default, default, default),
                new MenuItem(default, "軟/硬 體維護資料設定", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                        new MenuItem(default, "軟體維護資料維護", default, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, default),
                        new MenuItem(default, "硬體維護資料維護", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                new MenuItem(default, "合約類型維護", default, SvgIcon.Data.Name, "contractType", false, default, default, default, default, default, default),
                                new MenuItem(default, default, default, default, default, default, default, true, default, default, default, default),
                                new MenuItem(default, "合約維護", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                        new MenuItem(default, "維護合約", default, SvgIcon.Data.Name, "regMaintContract", false, default, default, default, default, default, default),
                                        new MenuItem(default, "維護合約付款", default, SvgIcon.Data.Name, "regMaintPayment", false, default, default, default, default, default, default),
                                        new MenuItem(default, "維護合約報告", default, SvgIcon.Data.Name, "regMaintRpt", false, default, default, default, default, default, default)
                                })
                        })
                }),
                new MenuItem(default, default, default, default, default, default, default, true, default, default, default, default),
                new MenuItem(default, default, default, default, default, default, default, true, default, default, default, default),
                new MenuItem(default, "報表查詢", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                        new MenuItem(default, "使用者登 出/入 明細表", default, SvgIcon.Table.ToString(), "reportQueryLogin", false, default, default, default, default, default, default)
                    /*
new MenuItem() { //20240812_David
Separator = true
},
new MenuItem
{
//Text = "軟體請求明細表"
Text = "匯入身分證影像紀錄報表",
Icon = SvgIcon.Table.ToString(), //20250223_博士
Url = "Report2",
Disabled = false
}
*/
                }),
                new MenuItem(default, default, default, default, default, default, default, true, default, default, default, default),
                new MenuItem(default, default, default, default, default, default, default, true, default, default, default, default),
                new MenuItem(default, "提回", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                        new MenuItem(default, "中心主管", true, default, default, default, default, default, default, default, default, new List<MenuItem>() {
                                new MenuItem(default, "作業管理", true, default, default, default, default, default, default, default, default, new List<MenuItem>() {
                                        new MenuItem(default, "前置作業設定", default, default, "OneBank/c-checks4.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "作業流程監控", default, default, "OneBank/c-check6.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "訊息文字維護", default, default, "check_errorcode_menu.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "訊息文字維護", default, default, "check_errorcode_menu.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "預審票據紀錄", default, default, "OneBank/c-check20.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "主管上傳扣款", default, default, "check_do349c.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "扣帳資料比對", default, default, "check_DoChkErdMrdf.jsp?title=%A6%A9%B1b%B8%EA%AE%C6%A4%F1%B9%EF", false, default, default, default, default, default, default),

                                        new MenuItem(default, "轉置保留資料", default, default, "check_DoMoveReserve.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "回復保留資料", default, default, "check_DoRestoreReserve.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "變更帳務日期", default, default, "DoTranDate.jsp", false, default, default, default, default, default, default),
                                         new MenuItem(default, "核印異常名單維護", default, default, "check_blacks.jsp?title=%AE%D6%A6L%B2%A7%B1`%A6W%B3%E6%BA%FB%C5@", false, default, default, default, default, default, default),
                                        new MenuItem(default, "歷史備份查詢", default, default, "SReport.jsp?title=%B3%C6%A5%F7%ACd%B8%DF", false, default, default, default, default, default, default),
                                        new MenuItem(default, "前置處理監控", default, default, "check_copy_monitor.jsp", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "覆核放行", true, default, default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "票據覆核放行", default, default, "check_local_status_chno2.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "業務通訊放行", default, default, "check_display_menu.htm", false, default, default, default, default, default, default),
                                         new MenuItem(default, "成本分攤覆核", default, default, "OneBank/shareA-s.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "印鑑整批核可", default, default, "OneBank/c-check1.jsp", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "更正交易", true, default, default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "例外登打更正", default, default, "ldap_dao/select.jsp?iMode=0&amp;iMode2=0", false, default, default, default, default, default, default),
                                        new MenuItem(default, "取消兌付", default, default, "OneBank/c-check2.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "取消退票", default, default, "OneBank/c-check3.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "預審核退", default, default, "ldap_dao/select.jsp?iMode=0&amp;iMode2=1", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "查詢交易", true, default, default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "退票統計查詢", default, default, "OneBank/ListNo.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "票據資料查詢", default, default, "OneBank/JRQfile3-s.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "剔退印鑑統計", default, default, "OneBank/Month2-s.jsp", false, default, default, default, default, default, default),
                                        // new MenuItem
                                        //{
                                        //    Text = "月報表",
                                        //    Url = "OneBank/Month2-s.jsp",
                                        //    Disabled = false
                                        //},
                                        new MenuItem(default, "2540未扣帳查詢", default, default, "Do2540.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "大額查詢", default, default, "LargeQR.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "當日印鑑剔退查詢", default, default, "OneBank/ListSealReject.jsp", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "分行作業監控", true, default, default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "分行票據確認", default, default, "check_local_status_branch1.jsp?viewType=2", false, default, default, default, default, default, default),
                                        new MenuItem(default, "分行覆核放行", default, default, "check_local_status_branch2.jsp?viewType=2", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "日終作業", true, default, default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "日終作業確認", default, default, "OneBank/c-check8.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "日終報表更新", default, default, "check_dodayendreport.jsp", false, default, default, default, default, default, default),
                                    }),
                            }),
                        new MenuItem(default, "中心經辦", true, default, default, default, default, default, default, default, default, new List<MenuItem>() {
                                new MenuItem(default, "作業管理", true, default, default, default, default, default, default, default, default, new List<MenuItem>() {
                                        new MenuItem(default, "作業流程監控", default, default, "OneBank/c-check6.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "業務通訊登打", default, default, "check_displaymessagek.jsp", false, default, default, default, default, default, default),
                                         new MenuItem(default, "成本分攤維護", default, default, "OneBank/share-s.jsp", false, default, default, default, default, default, default),
  new MenuItem(default, "核印異常名單維護", default, default, "check_blacks.jsp?title=核印異常名單維護", false, default, default, default, default, default, default),
    new MenuItem(default, "歷史備份查詢", default, default, "SReport.jsp?title=備份查詢", false, default, default, default, default, default, default),
      new MenuItem(default, "前置處理監控", default, default, "check_copy_monitor.jsp", false, default, default, default, default, default, default),

                                    }),
                                new MenuItem(default, "票據審核", true, default, default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "提回資料補登", default, default, "checkhorkeyin_h_db.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "多項要件審核", default, default, "checkcheckexam_h.htm", false, default, default, default, default, default, default),
                                        new MenuItem(default, "單項要件審核", default, default, "checkcheckexam_v.htm", false, default, default, default, default, default, default),
                                        new MenuItem(default, "審核暫存區", default, default, "checkcheckexam_tmp.htm", false, default, default, default, default, default, default),
                                        new MenuItem(default, "印鑑核對", default, default, "checksealverifymain.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "大額印鑑核對", default, default, "checksealverify_bigamountmain.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "印鑑整批核可", default, default, "OneBank/c-check16.jsp", true, default, default, default, default, default, default),
                                        new MenuItem(default, "預審核退", default, default, "ldap_dao/select.jsp?iMode=0&iMode2=1", true, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "更正交易", true, default, default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "例外登打更正", default, default, "ldap_dao/select.jsp?iMode=0&iMode2=2", false, default, default, default, default, default, default),
                                        new MenuItem(default, "MICR金額更正", default, default, "checkhorkeyin_h_9192_db.jsp", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "查詢交易", true, default, default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "票據資料查詢", default, default, "OneBank/JRQfile3-s.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "當日退票查詢", default, default, "OneBank/c-check11.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "退票資料查詢", default, default, "OneBank/c-check11.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "切結書查詢", default, default, "OneBank/c-check17.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "未收回其他文件查詢", default, default, "OneBank/c-Tio2.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "重提票查詢", default, default, "OneBank/c-check26.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "剔退印鑑查詢", default, default, "OneBank/SerrorA-s.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "交易異常查詢", default, default, "OneBank/Xerror-s.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "2540未扣帳查詢", default, default, "Do2540.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "各類報表登打", default, default, "OneBank/ReportKeyin.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "各類報表列印", default, default, "OneBank/PrintReport.jsp", false, default, default, default, default, default, default),
                                         new MenuItem(default, "報表內容維護", default, default, "OneBank/ReportKeyin.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "票據喪失報表", default, default, "OneBank/ReportSearch.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "大額查詢", default, default, "LargeQR.jsp", false, default, default, default, default, default, default),

                                    }),
                                new MenuItem(default, "分行作業監控", true, default, default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "分行票據確認", default, default, "check_local_status_branch1.jsp?viewType=2", false, default, default, default, default, default, default),
                                        new MenuItem(default, "分行覆核放行", default, default, "check_local_status_branch2.jsp?viewType=2", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "退票作業", true, default, default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "退票資料補登", default, default, "checkhorkeyin_h_reject_db.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "理由單列印", default, default, "check_local_status_unlockreject.jsp", false, default, default, default, default, default, default),
                                         new MenuItem(default, "場外退票查詢", default, default, "OneBank/c-check10-1.jsp", false, default, default, default, default, default, default),
                                          new MenuItem(default, "退票檔上下傳", default, default, "rejectFileUpDownload.htm", false, default, default, default, default, default, default),
                                        new MenuItem(default, "臨櫃退票", default, default, "rejectontime.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "票據喪失臨櫃退票", default, default, "lostrejectontime.jsp", false, default, default, default, default, default, default),
                                          new MenuItem(default, "OneBank/DumpRegionReject.jsp", default, default, "check_local_status_unlockreject.jsp", false, default, default, default, default, default, default),
 new MenuItem(default, "退票信封列印", default, default, "OneBank/DumpRejectLetter.jsp", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "影像建檔作業", true, default, default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "切結書補建檔", default, default, "OneBank/c-sealU.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "其他文件建檔", default, default, "OneBank/c-sealU-Doc.jsp", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "打包作業", true, default, default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "傳票封面列印", default, default, "OneBank/c-check23.jsp", false, default, default, default, default, default, default),
                                    }),
                                //new MenuItem
                                //{
                                //    Text = "檔案管理",
                                //    Items = new List<MenuItem>()
                                //    {
                                //        new MenuItem
                                //        {
                                //            Text = "歷史資料移存",
                                //            Url = "http://10.12.24.1:8080/nibox/dvdcopy/dvd-1.jsp",
                                //            Disabled = false
                                //        },
                                //        new MenuItem
                                //        {
                                //            Text = "DVD資料轉入",
                                //            Url = "http://10.12.24.1:8080/nibox/dvdcopy/dvd-4.jsp",
                                //            Disabled = false
                                //        },
                                //    },
                                //    HasChildren=true
                                //},
                                new MenuItem(default, "其他交易", true, default, default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "票據影像校正", default, default, "SET_XY.jsp", false, default, default, default, default, default, default),
                                    }),
                            }),
                        new MenuItem(default, "中心授權主管", true, default, default, default, default, default, default, default, default, new List<MenuItem>()
                            {

                                new MenuItem(default, "工作量月報", default, default, "OneBank/Work-month-s.jsp", false, default, default, default, default, default, default),
                                new MenuItem(default, "工作量查詢", default, default, "OneBank/working.jsp", false, default, default, default, default, default, default),
                                new MenuItem(default, "歷史工作量查詢", default, default, "OneBank/Work-month-s.jsp", false, default, default, default, default, default, default),
                                new MenuItem(default, "當日工作量查詢", default, default, "OneBank/working.jsp", false, default, default, default, default, default, default),
                                new MenuItem(default, "組別維護", default, default, "check_bankgroup.jsp", false, default, default, default, default, default, default),
                                //new MenuItem
                                //{
                                //    Text = "登打人員鍵檔",
                                //    Url = "check_usermanager_menu.jsp.jsp",
                                //    Disabled = false
                                //},
                                new MenuItem(default, "系統設定", default, default, "OneBank/c-checks4-2.jsp", false, default, default, default, default, default, default),
                                new MenuItem(default, "單位主管密碼變更", default, default, "changepass.jsp?userID_Check=<%=userID_Check%", false, default, default, default, default, default, default),
                                 new MenuItem(default, "登打作業", true, default, default, true, default, default, default, default, default, new List<MenuItem>()
                                    {
                                           new MenuItem(default, "資料登打", default, default, "checkhorkeyin_h_db.jsp", true, default, default, default, default, default, default),
                                           new MenuItem(default, "登打更正", default, default, "ldap_dao/select3.jsp", true, default, default, default, default, default, default),
                                    }),

                            }),
                        new MenuItem(default, "分行主管", true, default, default, default, default, default, default, default, default, new List<MenuItem>() {
                                new MenuItem(default, "日常作業", true, default, default, default, default, default, default, default, default, new List<MenuItem>(){
                                        new MenuItem(default, "覆核放行", default, default, "check_local_status_branch2.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "提回票據查詢", default, default, "check_local_status_ck05.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "交易異常查詢", default, default, "OneBank/Xerror-s.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "日終結帳", default, default, "OneBank/d-check3.jsp", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "查詢交易", true, default, default, default, default, default, default, default, default, new List<MenuItem>(){
                                        new MenuItem(default, "票據資料查詢", default, default, "OneBank/JRQfile2-s.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "當日提回查詢", default, default, "OneBank/c-check12.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "退票資料查詢", default, default, "OneBank/c-check11.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "切結書查詢", default, default, "OneBank/c-check17B.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "重提票查詢", default, default, "OneBank/c-check26.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "剔退印鑑查詢", default, default, "OneBank/Serror-s.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "當日提回查詢", default, default, "OneBank/c-check11.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "臨櫃退票查詢", default, default, "OneBank/ztlog4-s.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "大額查詢", default, default, "LargeQR.jsp", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "其他交易", true, default, default, default, default, default, default, default, default, new List<MenuItem>(){
                                        new MenuItem(default, "票據影像校正", default, default, "SET_XY.jsp", false, default, default, default, default, default, default),

                                    })
                        }),
                        new MenuItem(default, "分行經辦", true, default, default, default, default, default, default, default, default, new List<MenuItem>() {
                                new MenuItem(default, "日常作業", true, default, default, default, default, default, default, default, default, new List<MenuItem>(){
                                        new MenuItem(default, "核退票據確認", default, default, "check_local_status_branch1.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "提回票據查詢", default, default, "check_local_status_ck05.jsp", false, default, default, default, default, default, default),
                                         new MenuItem(default, "臨櫃退票", default, default, "rejectontime.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "票據喪失臨櫃退票", default, default, "lostrejectontime.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "日終結帳", default, default, "OneBank/d-check3.jsp", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "查詢交易", true, default, default, default, default, default, default, default, default, new List<MenuItem>(){
                                        new MenuItem(default, "票據資料查詢", default, default, "OneBank/JRQfile2-s.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "當日提回查詢", default, default, "OneBank/c-check12.jsp", false, default, default, default, default, default, default),
                                         new MenuItem(default, "退票資料查詢", default, default, "OneBank/c-check11.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "切結書查詢", default, default, "OneBank/c-check17B.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "重提票查詢", default, default, "OneBank/c-check26.jsp", false, default, default, default, default, default, default),
                                         new MenuItem(default, "剔退印鑑查詢", default, default, "OneBank/Serror-s.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "臨櫃退票查詢", default, default, "OneBank/ztlog4-s.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "大額查詢", default, default, "LargeQR.jsp", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "其他交易", true, default, default, default, default, default, default, default, default, new List<MenuItem>(){
                                        new MenuItem(default, "票據影像校正", default, default, "SET_XY.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "臨櫃退票掃描程式安裝", default, default, "ScanImg.zip", false, default, default, default, default, default, default),
                                        new MenuItem(default, "臨櫃退票掃描程式安裝(Panini)", default, default, "Panini.zip", false, default, default, default, default, default, default),
                                        new MenuItem(default, "臨櫃退票掃描程式安裝(SmartSource)", default, default, "SmartSource.zip", false, default, default, default, default, default, default),
                                        new MenuItem(default, "更正提回票據扣帳資料申請書", default, default, "doc/doc1.doc", false, default, default, default, default, default, default),
                                        new MenuItem(default, "交換單位補辦退票書面通知單", default, default, "doc/doc2.doc", false, default, default, default, default, default, default),
                                        new MenuItem(default, "分行取消切結書申請書", default, default, "doc/doc3.doc", false, default, default, default, default, default, default),
                                        new MenuItem(default, "分行新增切結書申請書", default, default, "doc/doc4.doc", false, default, default, default, default, default, default),
                                      })
                        }),
                        new MenuItem(default, "代中心分行", true, default, default, default, default, default, default, default, default, new List<MenuItem>() {
                                        new MenuItem(default, "掃描監控", default, default, "OneBank/c-check6-all.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "理由單列印", default, default, "check_local_status_unlockreject.jsp", false, default, default, default, default, default, default),
                                         new MenuItem(default, "重印理由單", default, default, "OneBank/c-check22.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "承兌匯票建檔", default, default, "SealUpdateExKey2.jsp?OperationType=0", false, default, default, default, default, default, default),
                                        new MenuItem(default, "切結書查詢", default, default, "OneBank/c-check17.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "切結書補建檔", default, default, "OneBank/c-sealU.jsp", false, default, default, default, default, default, default),
                            }),
                        new MenuItem(default, "洗錢防制中心", true, default, default, default, default, default, default, default, default, new List<MenuItem>() {
                               new MenuItem(default, "票據資料查詢", default, default, "OneBank/JRQfile3-s.jsp", false, default, default, default, default, default, default),
                            })
                })
            };


            return MenuItems;
        }
    }














    /// <summary>
    /// 定義選單項目的結構
    /// </summary>
    /// <param name="Id"> 選單項目的 ID </param>
    /// <param name="Text"> 選單顯示的文字 </param>
    /// <param name="HasChildren"> 是否有子選單 </param>
    /// <param name="Icon"> 選單圖示 </param>
    /// <param name="Url"> 導向的 URL </param>
    /// <param name="Disabled"> 是否禁用此選單項目 </param>
    /// <param name="Expanded"> 是否展開此選單 </param>
    /// <param name="Separator"> 是否顯示分隔線 </param>
    /// <param name="CssClass"> 自訂 CSS 樣式 </param>
    /// <param name="Href"></param>
    /// <param name="HtmlAttributes"> 其他 HTML 屬性 </param>
    /// <param name="Items"> 子選單項目 </param>
    public record MenuItem(int Id, string Text, bool HasChildren, string Icon, string Url, bool Disabled, bool Expanded, bool Separator, string CssClass, string Href, Dictionary<string, object> HtmlAttributes, List<MenuItem> Items);
}
