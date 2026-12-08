using NIAdminV1.Common;
using NIAdminV1.Identity;
using NIAdminV1.Models;
using NIAdminV1.OutputModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

//using ModelApp.Models;
using Newtonsoft.Json.Linq;
using NLog;
using StackExchange.Redis;
using System.Collections.Generic;
using System.Xml.Linq;
using System.Numerics;
using static NIAdminV1.Controllers.POCController;
using Telerik.SvgIcons;
using System.Drawing;
using Newtonsoft.Json;
using System.Xml;


namespace NIAdminV1.Controllers
{
	[Route("/api/[controller]/[action]")]
	[Produces("application/json")]
	[ApiController]
	public class POCController : ControllerBase
	{
		#region initialize
		private readonly Logger _logger = LogManager.GetCurrentClassLogger();
		private readonly UserManager<Custom_IdentityUser> _userManager;
		private readonly RoleManager<IdentityRole> _roleManager;
		private readonly SignInManager<Custom_IdentityUser> _signInManager;
		private readonly /*IConfiguration*/IYTBConfig _config;
		private readonly Identity_DbContext _context;
		private readonly IRedisHelper _Redis;
		private readonly INIDictionaryService _dictionary;

		public POCController(UserManager<Custom_IdentityUser> userManager,
			RoleManager<IdentityRole> roleManager,
			SignInManager<Custom_IdentityUser> signInManager,
			/*IConfiguration*/IYTBConfig config,
			Identity_DbContext context,
			IRedisHelper redis,
			INIDictionaryService niDic)
		{
			_userManager = userManager;
			_roleManager = roleManager;
			_signInManager = signInManager;
			_config = config;
			_context = context;
			_Redis = redis;
			_dictionary = niDic;
		}
		#endregion initialize
		#region shortcut by using Jsn%
		/*********************Short Cut*****************************************/
		/// <summary>
		/// 獲取動作初始數據
		/// </summary>
		/// <param name="UserID">通常是Web應用程序的id</param>
		/// <param name="ActionName">通常這是網頁的 id 或標籤</param>
		/// <returns></returns>
		[HttpGet]
        //public async Task<string> GetActionData(string UserID, string ActionName)
        public async Task<HashSet<Tuple<string,string>>> GetActionData(string caseID, string ActionName, CancellationToken ct = default)
        {
			// 1.Read data from cache 
			// 2.key : ActionName + "_" + UserID  
			// 3.decode Radix64 string if needed
			// 4. send back the Json string
			var dn = caseID + "_" + ActionName;
			var retString = _Redis.HashGet("BCPocCacheAction", dn);
			var outData = Newtonsoft.Json.JsonConvert.DeserializeObject(retString) as HashSet<Tuple<string, string>>;

            return outData;
		}
        [HttpGet]
        //public async Task<string> GetActionData(string UserID, string ActionName)
        public async Task<HashSet<Tuple<string, string>>> GetUserData(string caseID, string ActionName, CancellationToken ct = default)
        {
            // 1.Read data from cache 
            // 2.key : ActionName + "_" + UserID  
            // 3.decode Radix64 string if needed
            // 4. send back the Json string
            var field = caseID + "_" + ActionName;
            var retString = _Redis.HashGet("BCPocCacheUser", field);
            var outData = Newtonsoft.Json.JsonConvert.DeserializeObject(retString) as HashSet<Tuple<string, string>>;

            return outData;
        }
        /// <summary>
        /// 接收動作數據並保存在緩存中
        /// </summary>
        /// <param name="In">接收動作數據</param>
        /// <param name="UserID">通常是Web應用程序的id</param>
        /// <param name="ActionName">通常這是網頁的 id 或標籤</param>
        /// <returns></returns>
        /// <remarks>緩存="BCPocCache", key=ActionName + "_" + UserID</remarks>
        [HttpPost]
		public async Task<Result_Model> PostActionData([FromBody] HashSet<Tuple<string, string>> inData, string caseID, string ActionName, CancellationToken ct = default)
		{
            // 1. In  is a Json string
            // 2  key : ActionName + "_" + UserID
            // 3. save to cache

            var field = caseID + "_" + ActionName;
            var inString = Newtonsoft.Json.JsonConvert.SerializeObject(inData);
            bool re = _Redis.HashSet("BCPocCacheAction", field, inString);

            /////update BCPocCacheUser////
			{
                var retString = _Redis.HashGet("BCPocCacheUser", caseID);
                var userData = Newtonsoft.Json.JsonConvert.DeserializeObject(retString) as HashSet<Tuple<string, string>>;
				if(userData == null) {

                    foreach (var tuple in inData)
					{
						userData.Add(tuple);
                    }
                }
				else { 

					foreach (var tuple in inData)
					{
						var v = userData.Where(e => e.Item1 == tuple.Item1).Count();
						if(v > 0)
						{
							userData.RemoveWhere(e => e.Item1 == tuple.Item1);
                            userData.Add(tuple);
                        }else userData.Add(tuple);

                    }
                }
            }
            Result_Model result = new Result_Model();
			if (re) result.errorCode = "0";
			else
			{
				result.errorCode = "1";
				result.message = "BCPocCacheUser HashSet error";
			}
			return result;
		}

        
        
		

        /// <summary>
        /// transfer from BCPocCacheAction to BCPocCacheUser
        /// </summary>
        /// <param name="UserID">通常是Web應用程序的id</param>
        /// <param name="ActionName">通常這是網頁的 id 或標籤</param>
        /// <returns></returns>
        [HttpGet]
		public async Task<Result_Model> ActionComplete(string caseID, string ActionName, CancellationToken ct = default)
		{
			Result_Model result = new();
            HashSet<Tuple<string, string>> v = await GetActionData(caseID, ActionName, ct);

            result =await PostActionData(v, caseID, ActionName, ct);
            return result;
		}
		/// <summary>
		/// 
		/// </summary>
		/// <param name="UserID">通常是Web應用程序的id</param>
		/// <param name="ActionName">通常這是網頁的 id 或標籤</param>
		/// <returns></returns>
		[HttpGet]
		public async Task<Result_Model> ActionSuspend(string caseID, string ActionName, CancellationToken ct = default)
		{
			Result_Model result = new();
			return result;
		}
		/// <summary>
		/// 
		/// </summary>
		/// <param name="UserID">通常是Web應用程序的id</param>
		/// <param name="ActionName">通常這是網頁的 id 或標籤</param>
		/// <returns></returns>
		[HttpGet]
		public async Task<Result_Model> ActionResume(string caseID, string ActionName, CancellationToken ct = default)
		{
			Result_Model result = new();
			return result;
		}
		#endregion shortcut
		/*********************Short Cut End*****************************************/
		//#region with models begin
		//[HttpGet]
		//public async Task<AccountOpenCheck> GetAccountOpenCheck(string UserID) 
		//{
		//    //  1.Read data from cache 
		//    //  2.key : "AccountOpenCheck" + "" + UserID
		//    //  3.decode Radix64 string if needed
		//    //  4.deserialize into AccountOpenCheck instance
		//    AccountOpenCheck result = new AccountOpenCheck();
		//    return result;
		//    // *** the model should include the status informaiton of the itrms(fields).
		//    // more th%an just te textbox
		//}
		//[HttpPost]
		//public async Task<Result_Model> PostAccountOpenCheck([FromBody] AccountOpenCheck In, string UserID)
		//{
		//    // 1. Json serialize  In 
		//    // 2.key : "AccountOpenCheck" + "" + UserID
		//    // 3.save to cache
		//    Result_Model result = new Result_Model();
		//    return result;
		//}

		//[HttpGet]
		//public async Task<BasicInformation> GetBasicInformation(string UserID)
		//{
		//    BasicInformation result = new BasicInformation();
		//    return result;
		//}

		//[HttpPost]
		//public async Task<Result_Model> PostBasicInformation([FromBody] BasicInformation In, string UserID)
		//{
		//    Result_Model result = new Result_Model();
		//    return result;
		//}

		//[HttpGet]
		//public async Task<BasicInformation2> GetBasicInformation2(string UserID)
		//{
		//    BasicInformation2 result = new BasicInformation2();
		//    return result;
		//}
		//[HttpPost]
		//public async Task<Result_Model> PostBasicInformation2([FromBody] BasicInformation2 In, string UserID)
		//{
		//    Result_Model result = new Result_Model();
		//    return result;
		//}

		//[HttpGet]
		//public async Task<Consent> GetConsent(string UserID)
		//{
		//    Consent result = new Consent();
		//    return result;
		//}
		//[HttpPost]
		//public async Task<Result_Model> PostConsent([FromBody] Consent In, string UserID)
		//{
		//    Result_Model result = new Result_Model();
		//    return result;
		//}

		//[HttpGet]
		//public async Task<CRS> GetCRS(string UserID)
		//{
		//    CRS result = new CRS();
		//    return result;
		//}
		//[HttpPost]
		//public async Task<Result_Model> PostCRS([FromBody] CRS In, string UserID)
		//{
		//    Result_Model result = new Result_Model();
		//    return result;
		//}
		//[HttpGet]
		//public async Task<DocumentCheck> GetDocumentCheck(string UserID)
		//{
		//    DocumentCheck result = new DocumentCheck();
		//    return result;
		//}
		//[HttpPost]
		//public async Task<Result_Model> PostDocumentCheck([FromBody] DocumentCheck In, string UserID)
		//{
		//    Result_Model result = new Result_Model();
		//    return result;
		//}
		//[HttpGet]
		//public async Task<FATCA> GetFATCA(string UserID)
		//{
		//    FATCA result = new FATCA();
		//    return result;
		//}
		//[HttpPost]
		//public async Task<Result_Model> PostFATCA([FromBody] FATCA In, string UserID)
		//{
		//    Result_Model result = new Result_Model();
		//    return result;
		//}

		//[HttpGet]
		//public async Task<IdentityCheck> GetIdentityCheck(string UserID)
		//{
		//    IdentityCheck result = new IdentityCheck();
		//    return result;
		//}
		//[HttpPost]
		//public async Task<Result_Model> PostIdentityCheck([FromBody] FATCA In, string UserID)
		//{
		//    Result_Model result = new Result_Model();
		//    return result;
		//}

		//[HttpGet]
		//public async Task<ShootIDCard> GetShootIDCard(string UserID)
		//{
		//    ShootIDCard result = new ShootIDCard();
		//    return result;
		//}
		//[HttpPost]
		//public async Task<Result_Model> PostShootIDCard([FromBody] ShootIDCard In, string UserID)
		//{
		//    Result_Model result = new Result_Model();
		//    return result;
		//}

		////*********************************************************************
		//#endregion with models end


		//#region Using domain knowledge
		//****************Domain knowledge related actions*******************




      
        #region menu, navigation based

     
        // Model wrapper to match XML root structure
        public class RootWrapper
        {
            public RootNode Root { get; set; }
        }

        public class RootNode
        {
            public List<MenuItem> MenuItems { get; set; }
        }

        private static void EnsureChildrenNotNull(List<MenuItem> items)
        {
            if (items == null) return;

            foreach (var item in items)
            {
                item.Items ??= new List<MenuItem>();
                EnsureChildrenNotNull(item.Items);
            }
        }


        [HttpGet]
        public List<MenuItem> GetMenu(string menuID, CancellationToken ct = default)
        {
            //return GetMenu11(menuID);

            List<MenuItem> MenuItems = new()
            {
                new MenuItem
                {
                    Text = "電子支票中介管理平台",
                    Icon = SvgIcon.Menu.ToString(), //20250223_博士,
                    Items = new List<MenuItem>()
                    {
                        new MenuItem
                        {
                            Text = "作業資料設定",
                            Icon = SvgIcon.Menu.ToString(), //20250223_博士
                            Expanded = true,
                            Items = new List<MenuItem>() {
                                new MenuItem
                                {
                                    Text = "使用者資料維護",
                                    Icon = SvgIcon.Data.Name, //20250223_博士
                                    Url = "user",
                                    Expanded = true,
                                    Disabled = false
                                },
                                new MenuItem() { //20240812_David
							        Separator = true
                                },
                                new MenuItem
                                {
                                    Text = "角色資料維護",
                                    Icon = SvgIcon.Data.Name, //20250223_博士
							        Url = "role",
                                    Disabled = false
                                },
                                new MenuItem
                                {
                                    Text = "決策資料維護",
                                    Icon = SvgIcon.Data.Name, //20250223_博士
							        Url = "decision",
                                    Disabled = false
                                },
                                new MenuItem
                                {
                                    Text = "工作流程管理",
                                    Icon = SvgIcon.Data.Name, //20250223_博士
							        Url = "InBound/WorkflowManagement",
                                    Disabled = false
                                },
					        },
                            HasChildren = true
                        },
                        new MenuItem
                        {
                            Text = "通用表單編號",
                            Icon = SvgIcon.Menu.ToString(), //20250223_博士
                            Items = new List<MenuItem>() {
                                new MenuItem
                                {
                                    Text = "1.通用表單編號",
                                    Icon = SvgIcon.FormElement.Name, //20250223_博士
                                    Url = "formCode",
                                    Disabled = false
                                },
                                new MenuItem() { //20240925_David
                                    Separator = true
                                },
                                new MenuItem
                                {
                                    Text = "2-1.通用表單編號 PM 審核",
                                    Icon = SvgIcon.FormElement.Name, //20250223_博士
                                    Url = "formCodePM",
                                    Disabled = false
                                },
                                new MenuItem
                                {
                                    Text = "2-2.通用表單編號 Manager 審核",
                                    Icon = SvgIcon.FormElement.Name, //20250223_博士
                                    Url = "formCodeManager",
                                    Disabled = false
                                },

                                 new MenuItem
                                {
                                    Text = "通用表單編NIBankECheck(CRUD)",
                                    Icon = SvgIcon.FormElement.Name, //20250223_博士
                                    Url = "/generic-forms",
                                    Disabled = false
                                }
                            },
                            HasChildren = true
                        },
                        new MenuItem
                        {
                            Text = "銀行電子支票平台臨櫃作業",   //checkMenuDown.jsp
                            Icon = SvgIcon.Menu.ToString(),
                            Items = new List<MenuItem>()
                            {
                                new MenuItem()
                                {
                                    Text = "模擬網路銀行作業",
                                    Icon = SvgIcon.Menu.ToString(),

                                     Items = new List<MenuItem>()
                                     {
                                        new MenuItem()
                                        {
                                            Text = "支 票 簽 發",
                                            Icon = SvgIcon.Hand.ToString(),
                                            Url="/Send"
                                        },
                                        new MenuItem()
                                        {
                                            Text = "空白支票申請",
                                            Icon = SvgIcon.Hand.ToString(),
                                            Url="/Add"
                                        },
                                        new MenuItem()
                                        {
                                            Text = "背 書 轉 讓",
                                            Icon = SvgIcon.Hand.ToString(),
                                            Url="/Endorse"
                                        },
                                        new MenuItem()
                                        {
                                            Text = "自動提示設定維護",
                                            Icon = SvgIcon.Hand.ToString(),
                                            Url="NIBankECheck/AutoPresentMaint"
                                        },
                                        new MenuItem()
                                        {
                                            Text = "變更提示日申請",
                                            Icon = SvgIcon.Hand.ToString(),
                                            Url="SendPresentCheck/ingoing"
                                        },
                                        new MenuItem()
                                        {
                                            Text = "綑綁發票人帳號管理",
                                            Icon = SvgIcon.Hand.ToString(),
                                            Url="BankIssueAccountDNCrudPage"
                                        },
                                        new MenuItem()
                                        {
                                            Text = "綑綁提示人帳號管理",
                                            Icon = SvgIcon.Hand.ToString(),
                                            Url="BankPresentAccountDNCrudPage"
                                        },
                                        //new MenuItem()
                                        //{
                                        //    Text = "支 票 退 回",
                                        //     Icon = SvgIcon.Gear.ToString(),
                                        //    Url="counter"
                                        //},
                                        //new MenuItem()
                                        //{
                                        //    Text = "支 票 作 廢",
                                        //    Icon = SvgIcon.Gear.ToString(),
                                        //    Url="counter"
                                        //},
                                        //new MenuItem()
                                        //{
                                        //    Text = "支 票 變 更",
                                        //    Icon = SvgIcon.Hand.ToString(),
                                        //    Url="counter"
                                        //},
                                        //new MenuItem()
                                        //{
                                        //    Text = "通 知 確 認",
                                        //    Icon = SvgIcon.Hand.ToString(),
                                        //    Url="counter"
                                        //},
                                        //new MenuItem()
                                        //{
                                        //    Text = "融 資 註 記",
                                        //    Icon = SvgIcon.Gear.ToString(),
                                        //    Url="counter"
                                        //},
                                        //new MenuItem()
                                        //{
                                        //    Text = "撤銷付款委託",
                                        //    Icon = SvgIcon.Hand.ToString(),
                                        //        Url="counter"
                                        //},
                                        new MenuItem()
                                        {
                                            Text = "紀 錄 查 詢",
                                            Icon = SvgIcon.Menu.ToString(),
                                            Items = new List<MenuItem>()
                                            {
                                                new MenuItem()
                                                {
                                                    Text = "簽發發票紀錄",
                                                    Icon = SvgIcon.Hand.ToString(),
                                                    Url="checkqueryUser/outgoing-ex"
                                                },
                                                //new MenuItem()
                                                //{
                                                //    Text = "背書轉讓紀錄",
                                                //    Icon = SvgIcon.Hand.ToString(),
                                                //    Url="counter"
                                                //},
                                                new MenuItem()
                                                {
                                                    Text = "提示票紀錄",
                                                    Icon = SvgIcon.Hand.ToString(),
                                                    Url="checkqueryUser/ingoing"
                                                },
                                               
                                            },
                                            HasChildren=true
                                        },
                                       
                                        //new MenuItem()
                                        //{
                                        //    Text = "支票退票重新提示",
                                        //    Icon = SvgIcon.Hand.ToString(),
                                        //    Url="counter"
                                        //},
                                        //new MenuItem()
                                        //{
                                        //    Text = "批次開票作業",
                                        //    Icon = SvgIcon.Menu.ToString(),
                                        //    Items = new List<MenuItem>()
                                        //    {
                                        //        new MenuItem()
                                        //        {
                                        //            Text = "輸入Excel文件",
                                        //            Icon = SvgIcon.Hand.ToString(),
                                        //            Url="counter"
                                        //        },
                                        //        new MenuItem()
                                        //        {
                                        //            Text = "輸入cvn文件",
                                        //            Icon = SvgIcon.Hand.ToString(),
                                        //            Url="counter"
                                        //        },
                                        //    },
                                        //    HasChildren=true
                                        //},
                                    },
                                     HasChildren=true
                                },
                                new MenuItem()
                                {
                                    Text = "中心主管",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>() {
                                      new MenuItem(){
                                         Text = "作業管理",
                                         Icon = SvgIcon.Menu.ToString(),
                                         Items = new List<MenuItem>() {

                                            new MenuItem()
                                              {
                                                 Text = "票交所電子支票平台令牌管理",
                                                 Icon = SvgIcon.Menu.ToString(),
                                                 Items = new List<MenuItem>() {
                                                      new MenuItem
                                                        {
                                                            Text = "登入票交所電子支票平台",
                                                            Icon = SvgIcon.Data.ToString(),
                                                            Url = "/NIBankECheck/LoginCenter",//"OneBank/c-checks4.jsp",
                                                            Disabled = false
                                                        },
                                                      new MenuItem
                                                        {
                                                            Text = "刷新票交所電子支票平台令牌",
                                                            Icon = SvgIcon.Data.ToString(),
                                                            Url = "/refreshcenter",//"OneBank/c-checks4.jsp",
                                                            Disabled = false
                                                        },
                                                      //new MenuItem
                                                      //  {
                                                      //      Text = "撤銷銀行電子支票平台令牌",
                                                      //      Icon = SvgIcon.Data.ToString(),
                                                      //      Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                                      //      Disabled = false
                                                      //  },
                                                      //new MenuItem
                                                      //  {
                                                      //      Text = "撤銷銀行電子支票平台全部令牌",
                                                      //      Icon = SvgIcon.Data.ToString(),
                                                      //      Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                                      //      Disabled = false
                                                      //  },
                                                 },
                                                 HasChildren=true
                                              },
                                            new MenuItem()
                                              {
                                                 Text = "銀行電子支票平台令牌管理",
                                                 Icon = SvgIcon.Menu.ToString(),
                                                 Items = new List<MenuItem>() {
                                                      new MenuItem
                                                        {
                                                            Text = "登入銀行電子支票平台",
                                                            Icon = SvgIcon.Data.ToString(),
                                                            Url = "/loginex",
                                                            Disabled = false
                                                        },
                                                      new MenuItem
                                                        {
                                                            Text = "刷新票交所電子支票平台令牌",
                                                            Icon = SvgIcon.Data.ToString(),
                                                            Url = "/refreshex",//"OneBank/c-checks4.jsp",
                                                            Disabled = false
                                                        },
                                                      //new MenuItem
                                                      //  {
                                                      //      Text = "撤銷銀行電子支票平台令牌",
                                                      //      Icon = SvgIcon.Data.ToString(),
                                                      //      Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                                      //      Disabled = false
                                                      //  },
                                                      //new MenuItem
                                                      //  {
                                                      //      Text = "撤銷銀行電子支票平台全部令牌",
                                                      //      Icon = SvgIcon.Data.ToString(),
                                                      //      Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                                      //      Disabled = false
                                                      //  },
                                                 },
                                                 HasChildren=true
                                              },
                                             new MenuItem
                                                {
                                                    Text = "設定銀行憑證",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/bankcredential/set",//"OneBank/c-checks4.jsp",
                                                    Disabled = false
                                                },
                                             //new MenuItem
                                             //   {
                                             //       Text = "設定用於簽名的保護標頭",
                                             //       Icon = SvgIcon.Data.ToString(),
                                             //       Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                             //       Disabled = false
                                             //   },
                                             // new MenuItem
                                             //   {
                                             //       Text = "前置作業設定",
                                             //       Icon = SvgIcon.Data.ToString(),
                                             //       Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                             //       Disabled = false
                                             //   },
                                             // new MenuItem
                                             //   {
                                             //       Text = "作業流程監控", //"WorkProcessMonitoring"
                                             //       Icon = SvgIcon.Data.ToString(),
                                             //       Url = "/InBound/OperationProcessEnquery",//"OneBank/c-check6.jsp",
                                             //       Disabled = false
                                             //   },
                                             //  new MenuItem
                                             //   {
                                             //       Text = "歷史備份查詢",
                                             //       Icon = SvgIcon.Data.ToString(),
                                             //       Url = "/InBound/HistoryBackupEnquiry", //"SReport.jsp?title=%B3%C6%A5%F7%ACd%B8%DF",
                                             //       Disabled = false
                                             //   },
                                             //   new MenuItem
                                             //   {
                                             //       Text = "前置處理監控",
                                             //       Icon = SvgIcon.Data.ToString(),
                                             //       Url = "/InBound/PreTreatmentEnquiry",//"check_copy_monitor.jsp",
                                             //       Disabled = false
                                             //   },
                                                new MenuItem
                                                {
                                                    Text = "銀行的基本資料CRUD",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/bankinfo-management",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "直接的支票戶的基本資料CRUD",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/checkaccount",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "支票戶的基本資料核可",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/checkaccountApprove",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                Text = "查詢交易",
                                                Icon = SvgIcon.Menu.ToString(),
                                                Items = new List<MenuItem>()
                                                {
                                                   new MenuItem {
                                                        Text = "使用者登 出/入 明細表",
                                                        Icon = SvgIcon.Table.ToString(), //20250223_博士
                                                        Href = "reportQueryLogin",
                                                        Disabled = false
                                                   },
                                                   new MenuItem {
                                                        Text = "銀行電子支票平台臨櫃服務控制器追蹤查詢",
                                                        Icon = SvgIcon.Table.ToString(), //20250223_博士
                                                        Href = "System/ControllerTraceEnquiry",
                                                        Disabled = false
                                                   },
                                                   new MenuItem {
                                                        Text = "銀行電子支票平台控制器追蹤查詢",
                                                        Icon = SvgIcon.Table.ToString(), //20250223_博士
                                                        Href = "NIBankECheck/ControllerTraceEnquiry",
                                                        Disabled = false
                                                   },
                                                    new MenuItem  //當日退票列表 分行退票集計表 退票理由集計表 退票異常資料表
                                                    {
                                                        Text = "退票統計查詢",
                                                        Icon = SvgIcon.Menu.ToString(),
                                                        Disabled = false,
                                                        Items = new List<MenuItem>()
                                                        {
                                                            new MenuItem
                                                            {
                                                                Text = "當日退票列表",
                                                                Icon = SvgIcon.Data.ToString(),
                                                                Url = "/InBound/RefundStatisticEnquiry",//"OneBank/JRQfile3-s.jsp",
                                                                Disabled = false
                                                            },
                                                            new MenuItem
                                                            {
                                                                Text = "分行退票集計表",
                                                                Icon = SvgIcon.Data.ToString(),
                                                                Url = "/InBound/BranchRefundStatistical",//"OneBank/JRQfile3-s.jsp",
                                                                Disabled = false
                                                            },
                                                            new MenuItem
                                                            {
                                                                Text = "退票理由集計表",
                                                                Icon = SvgIcon.Data.ToString(),
                                                                Url = "/InBound/RefundReasonStatistical",//"OneBank/JRQfile3-s.jsp",
                                                                Disabled = false
                                                            },
                                                            new MenuItem
                                                            {
                                                                Text = "退票異常資料表",
                                                                Icon = SvgIcon.Data.ToString(),
                                                                Url = "/InBound/RefundException",//"OneBank/JRQfile3-s.jsp",
                                                                Disabled = false
                                                            },
                                                        },
                                                        HasChildren=true
                                                    },
                                                    new MenuItem
                                                    {
                                                        Text = "簽發銀行交易紀錄查詢",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/out-signed-data-query", //"/Inbound/BillInfoEnquiry",//"OneBank/JRQfile3-s.jsp",
                                                        Disabled = false
                                                    },
                                                    new MenuItem
                                                    {
                                                        Text = "提示銀行交易紀錄查詢",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/in-signed-data-query", //"/Inbound/BillInfoEnquiry",//"OneBank/JRQfile3-s.jsp",
                                                        Disabled = false
                                                    },
                                                    new MenuItem
                                                    {
                                                        Text = "提示銀行支票查詢",
                                                        Icon = SvgIcon.Data.Name, //20250223_博士
                                                        Url = "/checkquery/ingoing",
                                                        Disabled = false
                                                    },
                                                    new MenuItem
                                                    {
                                                        Text = "簽發銀行支票查詢",
                                                        Icon = SvgIcon.Data.Name, //20250223_博士
                                                        Url = "/checkquery/outgoing-ex",
                                                        Disabled = false
                                                    },
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "票據資料查詢",
                                                    //    Icon = SvgIcon.Data.ToString(),
                                                    //    Url = "/InBound/BillInfoEnquiryEx", //"/Inbound/BillInfoEnquiry",//"OneBank/JRQfile3-s.jsp",
                                                    //    Disabled = false
                                                    //},

                                                    new MenuItem  // 月報表  日總量報表 媒體扣帳檔變更紀錄 印鑑未完成比例
                                                    {
                                                        Text = "月報表",
                                                        Icon = SvgIcon.Menu.ToString(),
                                                        //Url = "OneBank/Month2-s.jsp",
                                                        Disabled = false,
                                                        Items = new List<MenuItem>()
                                                        {
                                                            new MenuItem
                                                            {
                                                                Text = "月報表",
                                                                Icon = SvgIcon.Data.ToString(),
                                                                Url = "/InBound/BCPQueryMonthSheet1",
                                                                Disabled = false
                                                            },
                                                            new MenuItem
                                                            {
                                                                Text = "日總量報表",
                                                                Icon = SvgIcon.Data.ToString(),
                                                                Url = "/InBound/BCPQueryMonthSheet2",
                                                                Disabled = false
                                                            },
                                                            new MenuItem
                                                            {
                                                                Text = "媒體扣帳檔變更紀錄",
                                                                Icon = SvgIcon.Data.ToString(),
                                                                Url = "/InBound/BCPQueryMonthSheet3",
                                                                Disabled = false
                                                            },
                                                            //new MenuItem
                                                            //{
                                                            //    Text = "印鑑未完成比例",
                                                            //    Icon = SvgIcon.Data.ToString(),
                                                            //    Url = "/InBound/BCPQueryMonthSheet4",
                                                            //    Disabled = false
                                                            //},

                                                        },
                                                        HasChildren=true
                                                    },

                                                    //new MenuItem
                                                    //{
                                                    //    Text = "大額查詢",
                                                    //    Icon = SvgIcon.Data.ToString(),
                                                    //    Url = "/InBound/LargeQREnquiry", //"LargeQR.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "當日印鑑剔退查詢",
                                                    //    Icon = SvgIcon.Data.ToString(),
                                                    //    Url = "/InBound/BCPQuerySealReject",//"OneBank/ListSealReject.jsp",
                                                    //    Disabled = false
                                                    //},
                                                },
                                                HasChildren=true
                                            },
                                         },
                                         HasChildren=true
                                      }

                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                    {
                                        Text = "中心經辦",
                                        Icon = SvgIcon.Menu.ToString(),
                                        //Url = "reportQueryLogin",
                                        //Disabled = false
                                        Items = new List<MenuItem>() {
                                            new MenuItem
                                            {
                                                Text = "作業管理",
                                                Icon = SvgIcon.Menu.ToString(),
                                                Items = new List<MenuItem>() {
                                                    new MenuItem
                                                    {
                                                        Text = "作業流程監控",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/OperationProcessEnqueryAgent",
                                                        Disabled = false
                                                    },
                                                    new MenuItem
                                                    {
                                                        Text = "業務通訊登打",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/DisplayMessage",//"check_displaymessagek.jsp",
                                                        Disabled = false
                                                    },
                                                    new MenuItem
                                                    {
                                                        Text = "成本分攤維護",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/BillCostApportionMaintain",//"http://192.168.1.50:8080/nibox/OneBank/share-s.jsp",//"OneBank/share-s.jsp",
                                                        Disabled = false
                                                    },
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "核印異常名單維護",
                                                    //    Icon = SvgIcon.Data.ToString(),
                                                    //    Url = "/InBound/AbnormalList", //"http://192.168.1.50:8080/nibox/check_blacks.jsp?title=核印異常名單維護",
                                                    //    Disabled = false
                                                    //},
                                                    new MenuItem
                                                    {
                                                        Text = "歷史備份查詢",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/HistoryBackupEnquiry",//"SReport.jsp?title=備份查詢",
                                                        Disabled = false
                                                    },
                                                    new MenuItem
                                                    {
                                                        Text = "前置處理監控",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/PreTreatmentEnquiry",//"check_copy_monitor.jsp",
                                                        Disabled = false
                                                    },

                                                },
                                                HasChildren=true
                                            },
                                             new MenuItem
                                                {
                                                    Text = "支票戶的基本資料CRUD",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/checkaccountPending",
                                                    Disabled = false
                                                },
                                            new MenuItem
                                            {
                                                Text = "提示銀行作業",
                                                Icon = SvgIcon.Menu.ToString(),
                                                Items = new List<MenuItem>()
                                                {
                                                    new MenuItem
                                                    {
                                                        Text = "提示票確認",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/PresentConfirmBank",
                                                        Disabled = false
                                                    },
                                                },
                                                HasChildren=true
                                            },
                                            new MenuItem
                                            {
                                                Text = "查詢交易",
                                                Icon = SvgIcon.Menu.ToString(),
                                                Items = new List<MenuItem>()
                                                {
                                                    
                                                    new MenuItem
                                                    {
                                                        Text = "當日提回查詢",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/SameDayRetrieveEnquiry", //"OneBank/c-check12.jsp",
                                                        Disabled = false
                                                    },
                                                   
                                                    new MenuItem
                                                    {
                                                        Text = "退票資料查詢",
                                                        Icon = SvgIcon.Menu.ToString(),
                                                        //Url = "OneBank/c-check11.jsp",
                                                        Disabled = false,
                                                        Items = new List<MenuItem>(){
                                                            new MenuItem
                                                            {
                                                                Text = "當日退票票據/外埠票據",
                                                                Icon = SvgIcon.Data.ToString(),
                                                                ///InBound/BCPQueryRejectBill1
                                                                //Url = "/InBound/BCPQueryRejectBillInfo11", //"OneBank/c-check11.jsp",
                                                                Url = "/InBound/BCPQueryRejectBill1",
                                                                Disabled = false
                                                            },
                                                            new MenuItem
                                                            {
                                                                Text = "歷史退票票據",
                                                                Icon = SvgIcon.Data.ToString(),
                                                                Url = "/InBound/BCPQueryRejectBillInfoBK1",
                                                                Disabled = false
                                                            },
                                                            new MenuItem
                                                            {
                                                                Text = "當日退票提示行查詢",
                                                                Icon = SvgIcon.Data.ToString(),
                                                                ///InBound/BCPQueryRejectBill2
                                                                //Url = "/InBound/BCPQueryRejectBillInfo2",
                                                                Url = "/InBound/BCPQueryRejectBill2",
                                                                Disabled = false
                                                            },
                                                            new MenuItem
                                                            {
                                                                Text = "理由單使用狀況查詢",
                                                                Icon = SvgIcon.Data.ToString(),
                                                                Url = "/InBound/BCPQueryRejectBillInfo3",
                                                                Disabled = false
                                                            },
                                                        },
                                                        HasChildren=true
                                                    },

                                                    //new MenuItem
                                                    //{
                                                    //    Text = "切結書查詢",
                                                    //    Icon = SvgIcon.Data.ToString(),
                                                    //    Url = "/InBound/BCPQueryPledgeSheet1", //"OneBank/c-check17.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    new MenuItem
                                                    {
                                                        Text = "切結書影像建檔查詢1",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/BCPQueryPledgeSheet3", //"OneBank/c-check17.jsp",
                                                        Disabled = false
                                                    },
                                                    new MenuItem
                                                    {
                                                        Text = "切結書影像建檔查詢2",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/BCPQueryPledgeSheet4", //"OneBank/c-check17.jsp",
                                                        Disabled = false
                                                    },
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "未收回其他文件查詢",
                                                    //    Url = "OneBank/c-Tio2.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "重提票查詢",
                                                    //    Url = "OneBank/c-check26.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "剔退印鑑查詢",
                                                    //    Icon = SvgIcon.Data.ToString(),
                                                    //    Url = "/InBound/BCPQuerySealReject3",//"OneBank/SerrorA-s.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    new MenuItem
                                                    {
                                                        Text = "交易異常查詢",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/AbnormalTransactionEnquiry",
                                                        Disabled = false
                                                    },
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "2540未扣帳查詢",
                                                    //    Url = "Do2540.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "各類報表登打",
                                                    //    Url = "OneBank/ReportKeyin.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "各類報表列印",
                                                    //    Url = "OneBank/PrintReport.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "報表內容維護",
                                                    //    Url = "OneBank/ReportKeyin.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "票據喪失報表",
                                                    //    Url = "OneBank/ReportSearch.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "大額查詢",
                                                    //    Icon = SvgIcon.Data.ToString(),
                                                    //    Url = "/InBound/LargeQREnquiry", //"LargeQR.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    new MenuItem
                                                    {
                                                        Text = "臨櫃退票查詢",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/BCPQueryRejectBill1",//"OneBank/ztlog4-s.jsp",
                                                        Disabled = false
                                                    },

                                                },
                                                HasChildren=true
                                            },
                                            //new MenuItem
                                            //{
                                            //    Text = "分行作業監控",
                                            //    Icon = SvgIcon.Menu.ToString(),
                                            //    Items = new List<MenuItem>()
                                            //    {
                                            //        new MenuItem
                                            //        {
                                            //            Text = "分行票據確認",
                                            //            Url = "check_local_status_branch1.jsp?viewType=2",
                                            //            Disabled = false
                                            //        },
                                            //        new MenuItem
                                            //        {
                                            //            Text = "分行覆核放行",
                                            //            Url = "check_local_status_branch2.jsp?viewType=2",
                                            //            Disabled = false
                                            //        },
                                            //    },
                                            //    HasChildren=true
                                            //},
                                            new MenuItem
                                            {
                                                Text = "退票作業",
                                                Icon = SvgIcon.Menu.ToString(),
                                                Items = new List<MenuItem>()
                                                {
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "退票資料補登",
                                                    //    Url = "checkhorkeyin_h_reject_db.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "理由單列印",
                                                    //    Url = "check_local_status_unlockreject.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    new MenuItem
                                                    {
                                                        Text = "場外退票查詢",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/BCPQueryRejectBill2",//"OneBank/c-check10-1.jsp",
                                                        Disabled = false
                                                    },
                                                    //  new MenuItem
                                                    //{
                                                    //    Text = "退票檔上下傳",
                                                    //    Url = "rejectFileUpDownload.htm",
                                                    //    Disabled = false
                                                    //},
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "臨櫃退票",
                                                    //    Url = "rejectontime.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "票據喪失臨櫃退票",
                                                    //    Url = "lostrejectontime.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    // new MenuItem
                                                    //{
                                                    //    Text = "OneBank/DumpRegionReject.jsp",
                                                    //    Url = "check_local_status_unlockreject.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "退票信封列印",
                                                    //    Url = "OneBank/DumpRejectLetter.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    new MenuItem
                                                    {
                                                        Text = "重印理由單",
                                                        Url = "/InBound/ReasonSheetReprint",// "OneBank/c-check22-1.jsp",
                                                        Disabled = false
                                                    },
                                                },
                                                HasChildren=true
                                            },
                                            //new MenuItem
                                            //{
                                            //    Text = "影像建檔作業",
                                            //    Icon = SvgIcon.Menu.ToString(),
                                            //    Items = new List<MenuItem>()
                                            //    {
                                            //        new MenuItem
                                            //        {
                                            //            Text = "切結書補建檔",
                                            //            Url = "OneBank/c-sealU.jsp",
                                            //            Disabled = false
                                            //        },
                                            //        new MenuItem
                                            //        {
                                            //            Text = "其他文件建檔",
                                            //            Url = "OneBank/c-sealU-Doc.jsp",
                                            //            Disabled = false
                                            //        },
                                            //    },
                                            //    HasChildren=true
                                            //},
                                            //new MenuItem
                                            //{
                                            //    Text = "打包作業",
                                            //    Items = new List<MenuItem>()
                                            //    {
                                            //        new MenuItem
                                            //        {
                                            //            Text = "傳票封面列印",
                                            //            Url = "OneBank/c-check23.jsp",
                                            //            Disabled = false
                                            //        },
                                            //    },
                                            //    HasChildren=true
                                            //},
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
                                            //new MenuItem
                                            //{
                                            //    Text = "其他交易",
                                            //    Icon = SvgIcon.Menu.ToString(),
                                            //    Items = new List<MenuItem>()
                                            //    {
                                            //        new MenuItem
                                            //        {
                                            //            Text = "票據影像校正",
                                            //            Url = "SET_XY.jsp",
                                            //            Disabled = false
                                            //        },
                                            //    },
                                            //    HasChildren=true
                                            //},
                                        },
                                        HasChildren=true
                                    },


                                 new MenuItem
                                    {
                                        Text = "分行主管",
                                        Icon = SvgIcon.Menu.ToString(),
                                        Items = new List<MenuItem>() {
                                            new MenuItem
                                            {
                                                Text = "日常作業",
                                                Icon = SvgIcon.Menu.ToString(),
                                                Items = new List<MenuItem>(){
                                                    new MenuItem
                                                    {
                                                        Text = "(執票人)電子支票申請作業核可",
                                                        Url = "/ApproveAlter/ingoing",
                                                        Disabled = false
                                                    },
                                                    new MenuItem
                                                    {
                                                        Text = "(發票人)電子支票申請作業核可",
                                                        Url = "/ApproveAlter/outgoing",
                                                        Disabled = false
                                                    },
                                                     new MenuItem
                                                    {
                                                        Text = "(提示行)招標機關整批退回核可",
                                                        Url = "/approvealtertender/ingoing",
                                                        Disabled = false
                                                    },
                                                     new MenuItem
                                                    {
                                                        Text = "(執票人)直接的電子支票申請作業",
                                                        Url = "/directcheckalter/ingoing",
                                                        Disabled = false
                                                    },
                                                    new MenuItem
                                                    {
                                                        Text = "(發票人)直接的電子支票申請作業",
                                                        Url = "/directcheckalter/outgoing",
                                                        Disabled = false
                                                    },
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "覆核放行",
                                                    //    Url = "check_local_status_branch2.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "覆核放行",
                                                    //    Icon = SvgIcon.Menu.ToString(),
                                                    //    Items = new List<MenuItem>()
                                                    //    {
                                                    //        new MenuItem
                                                    //        {
                                                    //            Text = "不退票票據",
                                                    //            Url = "",
                                                    //            Disabled = false
                                                    //        },
                                                    //        new MenuItem
                                                    //        {
                                                    //            Text = "退票票據",
                                                    //            Url = "",
                                                    //            Disabled = false
                                                    //        },
                                                    //        new MenuItem
                                                    //        {
                                                    //            Text = "取消退票票據",
                                                    //            Url = "",
                                                    //            Disabled = false
                                                    //        },
                                                    //        new MenuItem
                                                    //        {
                                                    //            Text = "取消兌付票據",
                                                    //            Url = "",
                                                    //            Disabled = false
                                                    //        },
                                                    //        new MenuItem
                                                    //        {
                                                    //            Text = "承兌匯票(不退票票據)",
                                                    //            Url = "",
                                                    //            Disabled = false
                                                    //        },
                                                    //         new MenuItem
                                                    //        {
                                                    //            Text = "承兌匯票(退票票據)",
                                                    //            Url = "",
                                                    //            Disabled = false
                                                    //        },
                                                    //    },
                                                    //    HasChildren=true
                                                    //},
                                                    //new MenuItem  //當日退票票據/外埠票據 歷史退票票據 當日退票提示行查詢 理由單使用狀況查詢
                                                    //{
                                                    //    Text = "提回票據查詢",
                                                    //    Url = "check_local_status_ck05.jsp",
                                                    //    Disabled = false,

                                                    //},
                                                    new MenuItem
                                                    {
                                                        Text = "交易異常查詢",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/AbnormalTransactionEnquiry",
                                                        Disabled = false
                                                    },
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "日終結帳",
                                                    //    Url = "OneBank/d-check3.jsp",
                                                    //    Disabled = false
                                                    //},
                                                },
                                                HasChildren=true
                                            },
                                            new MenuItem
                                            {
                                                Text = "查詢交易",
                                                Icon = SvgIcon.Menu.ToString(),
                                                Items = new List<MenuItem>(){
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "票據資料查詢",
                                                    //    Url = "OneBank/JRQfile2-s.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    new MenuItem
                                                    {
                                                        Text = "當日提回查詢",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/SameDayRetrieveEnquiry", //"OneBank/c-check12.jsp",
                                                        Disabled = false
                                                    },

                                                    new MenuItem
                                                    {
                                                        Text = "退票資料查詢",
                                                        Icon = SvgIcon.Menu.ToString(),
                                                        //Url = "OneBank/c-check11.jsp",
                                                        Disabled = false,
                                                        Items = new List<MenuItem>(){
                                                            new MenuItem
                                                            {
                                                                Text = "當日退票票據/外埠票據",
                                                                Icon = SvgIcon.Data.ToString(),
                                                                ///InBound/BCPQueryRejectBill1
                                                                //Url = "/InBound/BCPQueryRejectBillInfo11", //"OneBank/c-check11.jsp",
                                                                Url = "/InBound/BCPQueryRejectBill1",
                                                                Disabled = false
                                                            },
                                                            new MenuItem
                                                            {
                                                                Text = "歷史退票票據",
                                                                Icon = SvgIcon.Data.ToString(),
                                                                Url = "/InBound/BCPQueryRejectBillInfoBK1",
                                                                Disabled = false
                                                            },
                                                            new MenuItem
                                                            {
                                                                Text = "當日退票提示行查詢",
                                                                Icon = SvgIcon.Data.ToString(),
                                                                ///InBound/BCPQueryRejectBill2
                                                                //Url = "/InBound/BCPQueryRejectBillInfo2",
                                                                Url = "/InBound/BCPQueryRejectBill2",
                                                                Disabled = false
                                                            },
                                                            new MenuItem
                                                            {
                                                                Text = "理由單使用狀況查詢",
                                                                Icon = SvgIcon.Data.ToString(),
                                                                Url = "/InBound/BCPQueryRejectBillInfo3",
                                                                Disabled = false
                                                            },
                                                        },
                                                        HasChildren=true
                                                    },
                                                    new MenuItem
                                                    {
                                                        Text = "切結書查詢",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/BCPQueryPledgeSheet2", //"OneBank/c-check17B.jsp",
                                                        Disabled = false
                                                    },
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "重提票查詢",
                                                    //    Url = "OneBank/c-check26.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    new MenuItem
                                                    {
                                                        Text = "剔退印鑑查詢",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/BCPQuerySealReject2",//"OneBank/Serror-s.jsp",
                                                        Disabled = false
                                                    },
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "當日提回查詢",
                                                    //    Url = "OneBank/c-check11.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    new MenuItem
                                                    {
                                                        Text = "臨櫃退票查詢",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/BCPQueryRejectBill1",//"OneBank/ztlog4-s.jsp",
                                                        Disabled = false
                                                    },
                                                    new MenuItem
                                                    {
                                                        Text = "大額查詢",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/LargeQREnquiry", //"LargeQR.jsp",
                                                        Disabled = false
                                                    },
                                                    new MenuItem
                                                    {
                                                        Text = "託收虛帳號查詢",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/FakeBankAccountEnquiry", //"LargeQR.jsp",
                                                        Disabled = false
                                                    },
                                                },
                                                HasChildren=true
                                            },
                                            //new MenuItem
                                            //{
                                            //    Text = "其他交易",
                                            //    Icon = SvgIcon.Menu.ToString(),
                                            //    Items = new List<MenuItem>(){
                                            //        new MenuItem
                                            //        {
                                            //            Text = "票據影像校正",
                                            //            Url = "SET_XY.jsp",
                                            //            Disabled = false
                                            //        },

                                            //    },
                                            //    HasChildren=true
                                            //}
                                        },
                                        HasChildren=true
                                    },


                                 new MenuItem
                                    {
                                        Text = "分行經辦",
                                        Icon = SvgIcon.Menu.ToString(),
                                        Items = new List<MenuItem>() {
                                            new MenuItem
                                            {
                                                Text = "日常作業",
                                                Icon = SvgIcon.Menu.ToString(),
                                                Items = new List<MenuItem>(){
                                                    new MenuItem
                                                    {
                                                        Text = "(執票人)電子支票申請作業",
                                                        Url = "/checkalter/ingoing",
                                                        Disabled = false
                                                    },
                                                    new MenuItem
                                                    {
                                                        Text = "(發票人)電子支票申請作業",
                                                        Url = "/checkalter/outgoing",
                                                        Disabled = false
                                                    },
                                                    new MenuItem
                                                    {
                                                        Text = "(提示行)招標機關整批退回",
                                                        Url = "/altertender/ingoing",
                                                        Disabled = false
                                                    },
                                                    // new MenuItem
                                                    //{
                                                    //    Text = "臨櫃退票",
                                                    //    Url = "rejectontime.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "票據喪失臨櫃退票",
                                                    //    Url = "lostrejectontime.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "日終結帳",
                                                    //    Url = "OneBank/d-check3.jsp",
                                                    //    Disabled = false
                                                    //},
                                                },
                                                HasChildren=true
                                            },
                                            new MenuItem
                                            {
                                                Text = "查詢交易",
                                                Icon = SvgIcon.Menu.ToString(),
                                                Items = new List<MenuItem>(){
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "票據資料查詢",
                                                    //    Url = "OneBank/JRQfile2-s.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    new MenuItem
                                                    {
                                                        Text = "當日提回查詢",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/SameDayRetrieveEnquiry", //"OneBank/c-check12.jsp",
                                                        Disabled = false
                                                    },
                                                    new MenuItem
                                                    {
                                                        Text = "退票資料查詢",
                                                        Icon = SvgIcon.Menu.ToString(),
                                                        //Url = "OneBank/c-check11.jsp",
                                                        Disabled = false,
                                                        Items = new List<MenuItem>(){
                                                            new MenuItem
                                                            {
                                                                Text = "當日退票票據/外埠票據",
                                                                Icon = SvgIcon.Data.ToString(),
                                                                ///InBound/BCPQueryRejectBill1
                                                                //Url = "/InBound/BCPQueryRejectBillInfo11", //"OneBank/c-check11.jsp",
                                                                Url = "/InBound/BCPQueryRejectBill1",
                                                                Disabled = false
                                                            },
                                                            new MenuItem
                                                            {
                                                                Text = "歷史退票票據",
                                                                Icon = SvgIcon.Data.ToString(),
                                                                Url = "/InBound/BCPQueryRejectBillInfoBK1",
                                                                Disabled = false
                                                            },
                                                            new MenuItem
                                                            {
                                                                Text = "當日退票提示行查詢",
                                                                Icon = SvgIcon.Data.ToString(),
                                                                ///InBound/BCPQueryRejectBill2
                                                                //Url = "/InBound/BCPQueryRejectBillInfo2",
                                                                Url = "/InBound/BCPQueryRejectBill2",
                                                                Disabled = false
                                                            },
                                                            new MenuItem
                                                            {
                                                                Text = "理由單使用狀況查詢",
                                                                Icon = SvgIcon.Data.ToString(),
                                                                Url = "/InBound/BCPQueryRejectBillInfo3",
                                                                Disabled = false
                                                            },
                                                        },
                                                        HasChildren=true
                                                    },
                                                    new MenuItem
                                                    {
                                                        Text = "切結書查詢",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/BCPQueryPledgeSheet2", //"OneBank/c-check17B.jsp",
                                                        Disabled = false
                                                    },
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "重提票查詢",
                                                    //    Url = "OneBank/c-check26.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "剔退印鑑查詢",
                                                    //    Icon = SvgIcon.Data.ToString(),
                                                    //    Url = "/InBound/BCPQuerySealReject2",//"OneBank/Serror-s.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "臨櫃退票查詢",
                                                    //    Icon = SvgIcon.Data.ToString(),
                                                    //    Url = "/InBound/BCPQueryRejectBill1",//"OneBank/ztlog4-s.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    new MenuItem
                                                    {
                                                        Text = "大額查詢",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/LargeQREnquiry",//"LargeQR.jsp",
                                                        Disabled = false
                                                    },
                                                    new MenuItem
                                                    {
                                                        Text = "託收虛帳號查詢",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/FakeBankAccountEnquiry", //"LargeQR.jsp",
                                                        Disabled = false
                                                    },
                                                },
                                                HasChildren=true
                                            },
                                            //new MenuItem
                                            //{
                                            //    Text = "其他交易",
                                            //    Icon = SvgIcon.Menu.ToString(),
                                            //    Items = new List<MenuItem>(){
                                            //        new MenuItem
                                            //        {
                                            //            Text = "票據影像校正",
                                            //            Url = "SET_XY.jsp",
                                            //            Disabled = false
                                            //        },
                                            //        new MenuItem
                                            //        {
                                            //            Text = "臨櫃退票掃描程式安裝",
                                            //            Url = "ScanImg.zip",
                                            //            Disabled = false
                                            //        },
                                            //        new MenuItem
                                            //        {
                                            //            Text = "臨櫃退票掃描程式安裝(Panini)",
                                            //            Url = "Panini.zip",
                                            //            Disabled = false
                                            //        },
                                            //        new MenuItem
                                            //        {
                                            //            Text = "臨櫃退票掃描程式安裝(SmartSource)",
                                            //            Url = "SmartSource.zip",
                                            //            Disabled = false
                                            //        },
                                            //        new MenuItem
                                            //        {
                                            //            Text = "更正提回票據扣帳資料申請書",
                                            //            Url = "doc/doc1.doc",
                                            //            Disabled = false
                                            //        },
                                            //        new MenuItem
                                            //        {
                                            //            Text = "交換單位補辦退票書面通知單",
                                            //            Url = "doc/doc2.doc",
                                            //            Disabled = false
                                            //        },
                                            //        new MenuItem
                                            //        {
                                            //            Text = "分行取消切結書申請書",
                                            //            Url = "doc/doc3.doc",
                                            //            Disabled = false
                                            //        },
                                            //        new MenuItem
                                            //        {
                                            //            Text = "分行新增切結書申請書",
                                            //            Url = "doc/doc4.doc",
                                            //            Disabled = false
                                            //        },
                                            //      },
                                            //    HasChildren=true
                                            //}
                                        },
                                        HasChildren=true
                                    },
                            },
                            HasChildren=true
                        },
                        new MenuItem
                         {
                            Text = "模擬票交所電子支票平台臨櫃服務",   //checkMenuDown.jsp
                            Icon = SvgIcon.Menu.ToString(),
                            Items = new List<MenuItem>()
                            {
                                new MenuItem()
                                {
                                    Text = "中心主管",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>() {
                                      new MenuItem(){
                                         Text = "作業管理",
                                         Icon = SvgIcon.Menu.ToString(),
                                         Items = new List<MenuItem>() {
                                               new MenuItem
                                                    {
                                                        Text = "預覽提示支票核可",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/PresentApproval",//"check_copy_monitor.jsp",
                                                        Disabled = false
                                                    },
                                               new MenuItem
                                                {
                                                    Text = "銀行的基本資料CRUD",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/bankinfo-management-Center",
                                                    Disabled = false
                                                },
                                              //new MenuItem 票交所預覽提示支票核可
                                              //  {
                                              //      Text = "登入銀行電子支票平台",
                                              //      Icon = SvgIcon.Data.ToString(),
                                              //      Url = "/NIBankECheck/LoginCenter",//"OneBank/c-checks4.jsp",
                                              //      Disabled = false
                                              //  },
                                              //new MenuItem
                                              //  {
                                              //      Text = "刷新銀行電子支票平台令牌",
                                              //      Icon = SvgIcon.Data.ToString(),
                                              //      Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                              //      Disabled = false
                                              //  },
                                              //new MenuItem
                                              //  {
                                              //      Text = "撤銷票交所電子支票平台令牌",
                                              //      Icon = SvgIcon.Data.ToString(),
                                              //      Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                              //      Disabled = false
                                              //  },
                                              //new MenuItem
                                              //  {
                                              //      Text = "撤銷票交所電子支票平台全部令牌",
                                              //      Icon = SvgIcon.Data.ToString(),
                                              //      Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                              //      Disabled = false
                                              //  },
                                              //new MenuItem
                                              //  {
                                              //      Text = "設定從憑證儲存區簽署",
                                              //      Icon = SvgIcon.Data.ToString(),
                                              //      Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                              //      Disabled = false
                                              //  },
                                              // new MenuItem
                                              //  {
                                              //      Text = "設定從pfx檔案簽署",
                                              //      Icon = SvgIcon.Data.ToString(),
                                              //      Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                              //      Disabled = false
                                              //  },
                                              // new MenuItem
                                              //  {
                                              //      Text = "設定用於簽名的保護標頭",
                                              //      Icon = SvgIcon.Data.ToString(),
                                              //      Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                              //      Disabled = false
                                              //  },
                                              //new MenuItem
                                              //  {
                                              //      Text = "前置作業設定",
                                              //      Icon = SvgIcon.Data.ToString(),
                                              //      Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                              //      Disabled = false
                                              //  },
                                              //new MenuItem
                                              //  {
                                              //      Text = "作業流程監控", //"WorkProcessMonitoring"
                                              //      Icon = SvgIcon.Data.ToString(),
                                              //      Url = "/InBound/OperationProcessEnquery",//"OneBank/c-check6.jsp",
                                              //      Disabled = false
                                              //  },
                                              // new MenuItem
                                              //  {
                                              //      Text = "歷史備份查詢",
                                              //      Icon = SvgIcon.Data.ToString(),
                                              //      Url = "/InBound/HistoryBackupEnquiry", //"SReport.jsp?title=%B3%C6%A5%F7%ACd%B8%DF",
                                              //      Disabled = false
                                              //  },
                                              //  new MenuItem
                                              //  {
                                              //      Text = "前置處理監控",
                                              //      Icon = SvgIcon.Data.ToString(),
                                              //      Url = "/InBound/PreTreatmentEnquiry",//"check_copy_monitor.jsp",
                                              //      Disabled = false
                                              //  },
                                              new MenuItem
                                                {
                                                Text = "查詢交易",
                                                Icon = SvgIcon.Menu.ToString(),
                                                Items = new List<MenuItem>()
                                                {
                                                    new MenuItem {
                                                        Text = "模擬票交所電子支票平台控制器追蹤查詢",
                                                        Icon = SvgIcon.Table.ToString(), //20250223_博士
                                                        Href = "NIECheck/ControllerTraceEnquiry",
                                                        Disabled = false
                                                   },
                                                    new MenuItem
                                                    {
                                                        Text = "票據紀錄查詢",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/issue-signed-data-query", //"/Inbound/BillInfoEnquiry",//"OneBank/JRQfile3-s.jsp",
                                                        Disabled = false
                                                    },
                                                     new MenuItem
                                                    {
                                                        Text = "票據查詢",
                                                        Icon = SvgIcon.Data.Name, //20250223_博士
                                                        Url = "/checkquery/issue",
                                                        Disabled = false
                                                    },
                                                    //new MenuItem  // 月報表  日總量報表 媒體扣帳檔變更紀錄 印鑑未完成比例
                                                    //{
                                                    //    Text = "月報表",
                                                    //    Icon = SvgIcon.Menu.ToString(),
                                                    //    //Url = "OneBank/Month2-s.jsp",
                                                    //    Disabled = false,
                                                    //    Items = new List<MenuItem>()
                                                    //    {
                                                    //        new MenuItem
                                                    //        {
                                                    //            Text = "月報表",
                                                    //            Icon = SvgIcon.Data.ToString(),
                                                    //            Url = "/InBound/BCPQueryMonthSheet1",
                                                    //            Disabled = false
                                                    //        },
                                                    //        new MenuItem
                                                    //        {
                                                    //            Text = "日總量報表",
                                                    //            Icon = SvgIcon.Data.ToString(),
                                                    //            Url = "/InBound/BCPQueryMonthSheet2",
                                                    //            Disabled = false
                                                    //        },
                                                    //        new MenuItem
                                                    //        {
                                                    //            Text = "媒體扣帳檔變更紀錄",
                                                    //            Icon = SvgIcon.Data.ToString(),
                                                    //            Url = "/InBound/BCPQueryMonthSheet3",
                                                    //            Disabled = false
                                                    //        },
                                                    //        new MenuItem
                                                    //        {
                                                    //            Text = "印鑑未完成比例",
                                                    //            Icon = SvgIcon.Data.ToString(),
                                                    //            Url = "/InBound/BCPQueryMonthSheet4",
                                                    //            Disabled = false
                                                    //        },

                                                    //    },
                                                    //    HasChildren=true
                                                    //},

                                                    //new MenuItem
                                                    //{
                                                    //    Text = "大額查詢",
                                                    //    Icon = SvgIcon.Data.ToString(),
                                                    //    Url = "/InBound/LargeQREnquiry", //"LargeQR.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "當日印鑑剔退查詢",
                                                    //    Icon = SvgIcon.Data.ToString(),
                                                    //    Url = "/InBound/BCPQuerySealReject",//"OneBank/ListSealReject.jsp",
                                                    //    Disabled = false
                                                    //},
                                                },
                                                HasChildren=true
                                            },
                                         },
                                         HasChildren=true
                                      }

                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                        Text = "中心經辦",
                                        Icon = SvgIcon.Menu.ToString(),
                                        //Url = "reportQueryLogin",
                                        //Disabled = false
                                        Items = new List<MenuItem>() {
                                             new MenuItem
                                                {
                                                Text = "查詢交易",
                                                Icon = SvgIcon.Menu.ToString(),
                                                Items = new List<MenuItem>()
                                                {
                                                    new MenuItem
                                                    {
                                                        Text = "票據紀錄查詢",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/issue-signed-data-query", //"/Inbound/BillInfoEnquiry",//"OneBank/JRQfile3-s.jsp",
                                                        Disabled = false
                                                    },
                                                     new MenuItem
                                                    {
                                                        Text = "票據查詢",
                                                        Icon = SvgIcon.Data.Name, //20250223_博士
                                                        Url = "/checkquery/issue",
                                                        Disabled = false
                                                    },
                                                    //new MenuItem  // 月報表  日總量報表 媒體扣帳檔變更紀錄 印鑑未完成比例
                                                    //{
                                                    //    Text = "月報表",
                                                    //    Icon = SvgIcon.Menu.ToString(),
                                                    //    //Url = "OneBank/Month2-s.jsp",
                                                    //    Disabled = false,
                                                    //    Items = new List<MenuItem>()
                                                    //    {
                                                    //        new MenuItem
                                                    //        {
                                                    //            Text = "月報表",
                                                    //            Icon = SvgIcon.Data.ToString(),
                                                    //            Url = "/InBound/BCPQueryMonthSheet1",
                                                    //            Disabled = false
                                                    //        },
                                                    //        new MenuItem
                                                    //        {
                                                    //            Text = "日總量報表",
                                                    //            Icon = SvgIcon.Data.ToString(),
                                                    //            Url = "/InBound/BCPQueryMonthSheet2",
                                                    //            Disabled = false
                                                    //        },
                                                    //        new MenuItem
                                                    //        {
                                                    //            Text = "媒體扣帳檔變更紀錄",
                                                    //            Icon = SvgIcon.Data.ToString(),
                                                    //            Url = "/InBound/BCPQueryMonthSheet3",
                                                    //            Disabled = false
                                                    //        },
                                                    //        new MenuItem
                                                    //        {
                                                    //            Text = "印鑑未完成比例",
                                                    //            Icon = SvgIcon.Data.ToString(),
                                                    //            Url = "/InBound/BCPQueryMonthSheet4",
                                                    //            Disabled = false
                                                    //        },

                                                    //    },
                                                    //    HasChildren=true
                                                    //},

                                                    //new MenuItem
                                                    //{
                                                    //    Text = "大額查詢",
                                                    //    Icon = SvgIcon.Data.ToString(),
                                                    //    Url = "/InBound/LargeQREnquiry", //"LargeQR.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "當日印鑑剔退查詢",
                                                    //    Icon = SvgIcon.Data.ToString(),
                                                    //    Url = "/InBound/BCPQuerySealReject",//"OneBank/ListSealReject.jsp",
                                                    //    Disabled = false
                                                    //},
                                                },
                                                HasChildren=true
                                            },
                                             new MenuItem
                                                {
                                                Text = "提示作業",
                                                Icon = SvgIcon.Menu.ToString(),
                                                Items = new List<MenuItem>()
                                                {
                                                    new MenuItem
                                                    {
                                                        Text = "預覽提示支票",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/PresentPreview",//"check_copy_monitor.jsp",
                                                        Disabled = false
                                                    },
                                                     new MenuItem
                                                    {
                                                        Text = "自動提示支票",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/AutoPresentPreview",//"check_copy_monitor.jsp",
                                                        Disabled = false
                                                    },
                                                },
                                                HasChildren=true
                                              }
                                       
                                           
                                        },
                                        HasChildren=true
                                    },
                            },
                            HasChildren=true
                         },
                    },
                    HasChildren = true
                },
                //new MenuItem
                //{
                //    Text = "提示作業",
                //    Icon = SvgIcon.Menu.ToString(), //20250223_博士
                //    Items = new List<MenuItem>()
                //    {
                //        new MenuItem
                //        {
                //            Text = "今日提示票查詢",
                //            Icon = SvgIcon.Data.Name, //20250223_博士
                //            Disabled = false
                //        },
                //        new MenuItem
                //        {
                //            Text = "歷史提示票查詢",
                //            Icon = SvgIcon.Data.Name, //20250223_博士
                //            Url = "PromptQuery",
                //            Disabled = false
                //        },
                //        new MenuItem
                //        {
                //            Text = "未提示票查詢",
                //            Icon = SvgIcon.Data.Name, //20250223_博士
                //            Disabled = false
                //        }, new MenuItem
                //        {
                //            Text = "提示比對 (與票交所資料比對)",
                //            Icon = SvgIcon.Data.Name, //20250223_博士
                //            Disabled = false
                //        },
                //         new MenuItem
                //        {
                //            Text = "提示比對 (與票交所資料比對)",
                //            Icon = SvgIcon.Data.Name, //20250223_博士
                //            Disabled = false
                //        }
                //    },
                //    HasChildren = true
                //},
                new MenuItem
                {
                    Text = "報表查詢",
                    Icon = SvgIcon.Menu.ToString(), //20250223_博士,
                    Items = new List<MenuItem>()
                    {
                        new MenuItem
                        {
                            Text = "提示票查詢(分類)",
                            Icon = SvgIcon.Data.Name, //20250223_博士
                            Url = "/checkquery/ingoing",
                            Disabled = false
                        },
                        //new MenuItem
                        //{
                        //    Text = "支票簽發查詢",
                        //    Icon = SvgIcon.Data.Name, //20250223_博士
                        //    Url = "/checkqueryout/local",
                        //    Disabled = false
                        //},
                         new MenuItem
                        {
                            Text = "支票簽發查詢(分類)",
                            Icon = SvgIcon.Data.Name, //20250223_博士
                            Url = "/checkquery/outgoing-ex",
                            Disabled = false
                        },
                        //new MenuItem
                        //{
                        //    Text = "撤銷查詢",
                        //    Icon = SvgIcon.Data.Name, //20250223_博士
                        //    Disabled = false
                        //},
                        //new MenuItem
                        //{
                        //    Text = "退票查詢",
                        //    Icon = SvgIcon.Data.Name, //20250223_博士
                        //    Disabled = false
                        //},
                        //new MenuItem
                        //{
                        //    Text = "退回查詢",
                        //    Icon = SvgIcon.Data.Name, //20250223_博士
                        //    Disabled = false
                        //},
                        //new MenuItem
                        //{
                        //    Text = "背書轉讓支票查詢",
                        //    Icon = SvgIcon.Data.Name, //20250223_博士
                        //    Disabled = false
                        //}
                    },
                    HasChildren = true
                },
                //new MenuItem
                //{
                //    Text = "分行客戶帳戶存款不足通知",
                //    Icon = SvgIcon.Menu.ToString(), //20250223_博士,
                //},
                //new MenuItem
                //{
                //    Text = "日終作業",
                //    Icon = SvgIcon.Menu.ToString(), //20250223_博士,
                //},
                //new MenuItem
                //{
                //    Text = "彙計表",
                //    Icon = SvgIcon.Menu.ToString(), //20250223_博士,
                //},
                //new MenuItem
                //{
                //    Text = "作業監控",
                //    Icon = SvgIcon.Menu.ToString(), //20250223_博士,
                //},
            };
            return MenuItems;
        }

        [HttpGet]
        public List<MenuItem> GetMenu11(string menuID, CancellationToken ct = default)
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
				new MenuItem
				{
					Text = "作業資料設定",
                    Icon = SvgIcon.Menu.ToString(), //20250223_博士
                    Expanded = true,
                    Items = new List<MenuItem>() {
						new MenuItem
						{
							Text = "使用者資料維護",
                            Icon = SvgIcon.Data.Name, //20250223_博士
                            Url = "user",
                            Expanded = true,
                            Disabled = false
                        },
                        new MenuItem() { //20240812_David
							Separator = true
                        },
                        new MenuItem
						{
							Text = "角色資料維護",
                            Icon = SvgIcon.Data.Name, //20250223_博士
							Url = "role",
							Disabled = false
                        },
                        new MenuItem
						{
							Text = "決策資料維護",
                            Icon = SvgIcon.Data.Name, //20250223_博士
							Url = "decision",
							Disabled = false
                        },
                        new MenuItem
                        {
                            Text = "工作流程管理",
                            Icon = SvgIcon.Data.Name, //20250223_博士
							Url = "InBound/WorkflowManagement",
                            Disabled = false
                        },
                        new MenuItem
                        {
                            Text = "cultured_demo",
                            Icon = SvgIcon.Data.Name, //20250223_博士
							Url = "cultured_demo",
                            Disabled = false
                        }
						//20240812_David
						/*
						new MenuItem
						{
							 Text = "更改密碼", Url = "editpass", Disabled = false
						}
						 */
					},
                    HasChildren = true
                },
                //new MenuItem() { //20240812_David
                //    Separator = true
                //},
                new MenuItem() { //20240925_David
                    Separator = true
                },
                new MenuItem
                {
                    Text = "通用表單編號",
                    Icon = SvgIcon.Menu.ToString(), //20250223_博士
                    Items = new List<MenuItem>() {
                        new MenuItem
                        {
                            Text = "1.通用表單編號",
                            Icon = SvgIcon.FormElement.Name, //20250223_博士
                            Url = "formCode",
                            Disabled = false
                        },
                        new MenuItem() { //20240925_David
                            Separator = true
                        },
                        new MenuItem
                        {
                            Text = "2-1.通用表單編號 PM 審核",
                            Icon = SvgIcon.FormElement.Name, //20250223_博士
                            Url = "formCodePM",
                            Disabled = false
                        },
                        new MenuItem
                        {
                            Text = "2-2.通用表單編號 Manager 審核",
                            Icon = SvgIcon.FormElement.Name, //20250223_博士
                            Url = "formCodeManager",
                            Disabled = false
                        }
                    },
                    HasChildren = true
                },
                //new MenuItem
                //{
                //    Text = "軟體請求",
                //    Icon = SvgIcon.Menu.ToString(), //20250223_博士
                //    Items = new List<MenuItem>() {
                //        new MenuItem
                //        {
                //            Text = "1.軟體請求",
                //            Icon = SvgIcon.FormElement.Name, //20250223_博士
                //            Url = "softRequest",
                //            Disabled = false
                //        },
                //        new MenuItem() { //20240925_David
                //            Separator = true
                //        },
                //        new MenuItem
                //        {
                //            Text = "2.軟體請求 Manager 審核",
                //            Icon = SvgIcon.FormElement.Name, //20250223_博士
                //            Url = "softrequestManager",
                //            Disabled = false
                //        },
                //        new MenuItem
                //        {
                //            Text = "3.軟體請求分配人驗收",
                //            Icon = SvgIcon.FormElement.Name, //20250223_博士
                //            Url = "softrequestEx",
                //            Disabled = false
                //        },
                //        new MenuItem
                //        {
                //            Text = "4.軟體請求 Manager 結案",
                //            Icon = SvgIcon.FormElement.Name, //20250223_博士
                //            Url = "softRequestManager2",
                //            Disabled = false
                //        }
                //    },
                //    HasChildren = true
                //},
                //new MenuItem() { //20240812_David
                //    Separator = true
                //},
                //new MenuItem() { //20240812_David
                //    Separator = true
                //},
               // new MenuItem //20240812_David
               // {
               //     Text = "客戶資料設定",
               //     Icon = SvgIcon.Menu.ToString(), //20250223_博士
               //     Items = new List<MenuItem>() {
               //         new MenuItem //20240925_David
               //         {
               //             Text = "客戶維護",
               //             Icon = SvgIcon.Menu.ToString(), //20250223_博士
               //             Items = new List<MenuItem>() {
               //                 new MenuItem
               //                 {
               //                     Text = "銀行資料維護",
               //                     Icon = SvgIcon.Data.Name, //20250223_博士
               //                     Url = "customerBank",
               //                     Disabled = false
               //                 },
               //                 new MenuItem
               //                 {
               //                     Text = "銀行 分行/單位 資料維護",
               //                     Icon = SvgIcon.Data.Name, //20250223_博士
               //                     Url = "customer",
               //                     Disabled = false
               //                 }
               //             },
               //             HasChildren = true
               //         }
               //     },
               //     HasChildren = true
               // },
               // new MenuItem() { //20240812_David
               //     Separator = true
               // },
               // new MenuItem //20240812_David
               // {
               //     Text = "軟/硬 體資料設定",
               //     Icon = SvgIcon.Menu.ToString(), //20250223_博士
               //     Items = new List<MenuItem>() {
               //         new MenuItem
               //         {
               //             Text = "軟體程式資料維護",
               //             Icon = SvgIcon.Data.Name //20250223_博士
               //         },
               //         new MenuItem
               //         {
               //             Text = "硬體設備資料維護",
               //             Icon = SvgIcon.Data.Name, //20250223_博士
               //             Url = "device",
               //             Disabled = false
               //         }
               //     },
               //     HasChildren = true
               // },
               // new MenuItem() { //20240812_David
               //     Separator = true
               // },
               // new MenuItem //20240812_David
               // {
               //     Text = "軟/硬 體維護資料設定",
               //     Icon = SvgIcon.Menu.ToString(), //20250223_博士
               //     Items = new List<MenuItem>() {
               //         new MenuItem
               //         {
               //             Text = "軟體維護資料維護",
               //             Icon = SvgIcon.Menu.ToString() //20250223_博士
               //         },
               //         new MenuItem
               //         {
               //             Text = "硬體維護資料維護",
               //             Icon = SvgIcon.Menu.ToString(), //20250223_博士
               //             Items = new List<MenuItem>() {
               //                 new MenuItem //20240925_David
               //                 {
               //                     Text = "合約類型維護",
               //             		Icon = SvgIcon.Data.Name, //20250223_博士
               //                     Url = "contractType",
               //                     Disabled = false
               //                 },
               //                 new MenuItem() { //20240812_David
							        //Separator = true
               //                 },
               //                 new MenuItem //20240925_David
               //                 {
               //                     Text = "合約維護",
               //     				Icon = SvgIcon.Menu.ToString(), //20250223_博士
               //                     Items = new List<MenuItem>() {
               //                         new MenuItem
               //                         {
               //                             Text = "維護合約",
               //             				Icon = SvgIcon.Data.Name, //20250223_博士
               //                             Url = "regMaintContract",
               //                             Disabled = false
               //                         },
               //                         new MenuItem
               //                         {
               //                             Text = "維護合約付款",
               //             				Icon = SvgIcon.Data.Name, //20250223_博士
               //                             Url = "regMaintPayment",
               //                             Disabled = false
               //                         },
               //                         new MenuItem
               //                         {
               //                             Text = "維護合約報告",
               //             				Icon = SvgIcon.Data.Name, //20250223_博士
               //                             Url = "regMaintRpt",
               //                             Disabled = false
               //                         }
               //                     },
               //                     HasChildren = true
               //                 }
               //             },
               //             HasChildren = true
               //         }
               //     },
               //     HasChildren = true
               // },
                new MenuItem() { //20240812_David
                    Separator = true
                },
                //new MenuItem() { //20240812_David
                //    Separator = true
                //},
                new MenuItem
				{
					Text = "報表查詢",
                    Icon = SvgIcon.Menu.ToString(), //20250223_博士
					Items = new List<MenuItem>() {
						new MenuItem
						{
                            Text = "使用者登 出/入 明細表Href",
                    		Icon = SvgIcon.Table.ToString(), //20250223_博士
                            Href = "reportQueryLogin",
                            Disabled = false
                        },
                        //new MenuItem
                        //{
                        //    Text = "試算表檢視器",
                        //    Icon = SvgIcon.Table.ToString(), //20250223_博士
                        //    Url = "SpreadViewer",
                        //    Disabled = false
                        //},
                        //new MenuItem
                        //{
                        //    Text = "可觀察列表檢視器",
                        //    Icon = SvgIcon.Table.ToString(), //20250223_博士
                        //    Url = "http://www.newimage.com.tw",//"observablelist-extended",
                        //    Disabled = false
                        //},
                        //new MenuItem
                        //{
                        //    Text = "可觀察maphref",
                        //    Icon = SvgIcon.Table.ToString(), //20250223_博士
                        //    Href /*Url*/= "https://www.openstreetmap.org/export/embed.html", //https://www.w3schools.com",
                        //    Disabled = false
                        //},
                        //new MenuItem
                        //{
                        //    Text = "可觀察mapurl",
                        //    Icon = SvgIcon.Table.ToString(), //20250223_博士
                        //    Url= "https://www.openstreetmap.org/export/embed.html", //https://www.w3schools.com",
                        //    Disabled = false
                        //},
                        //new MenuItem
                        //{
                        //    Text = "TIAA",
                        //    Icon = SvgIcon.Table.ToString(), //20250223_博士
                        //    Url = "https://www.tiaa.org/public",/*"Template/QueryA"*/
                        //    Disabled = false
                        //},
                        //new MenuItem
                        //{
                        //    Text = "QueryA",
                        //    Icon = SvgIcon.Table.ToString(), //20250223_博士
                        //    Url = "http://192.168.1.50:8080/nibox/default_check.htm",/*"Template/QueryA"*/
                        //    Disabled = false
                        //},
                        //new MenuItem
                        //{
                        //    Text = "QueryBHref",
                        //    Icon = SvgIcon.Table.ToString(), //20250223_博士
                        //    Href = "http://192.168.1.50:8080/nibox/OneBank/share-s.jsp",/*"Template/QueryA"*/
                        //    Disabled = false
                        //},
                        //new MenuItem
                        //{
                        //    Text = "CRUD0inline",
                        //    Icon = SvgIcon.Table.ToString(), //20250223_博士
                        //    Url = "/Template/CRUD0inline",/*"Template/QueryA"*/
                        //    Disabled = false
                        //},
                        //new MenuItem
                        //{
                        //    Text = "QueryB",
                        //    Icon = SvgIcon.Table.ToString(), //20250223_博士
                        //    Url = "http://192.168.1.50:8080/nibox/OneBank/share-s.jsp",/*"Template/QueryA"*/
                        //    Disabled = false
                        //},

                        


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
					},
					HasChildren=true
                },
                new MenuItem() { //20240812_David
                    Separator = true
                },
                //new MenuItem() { //20240812_David
                //    Separator = true
                //},

                new MenuItem
                 {
                    Text = "票交所電子支票平台",   //checkMenuDown.jsp
                    Icon = SvgIcon.Menu.ToString(),
                    Items = new List<MenuItem>()
                    {
                        new MenuItem()
                        {
                            Text = "中心主管",
                            Icon = SvgIcon.Menu.ToString(),
                            Items = new List<MenuItem>() {
                              new MenuItem(){
                                 Text = "作業管理",
                                 Icon = SvgIcon.Menu.ToString(),
                                 Items = new List<MenuItem>() {
                                      new MenuItem
                                        {
                                            Text = "登入銀行電子支票平台",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/NIBankECheck/LoginCenter",//"OneBank/c-checks4.jsp",
                                            Disabled = false
                                        },
                                      new MenuItem
                                        {
                                            Text = "刷新銀行電子支票平台令牌",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                            Disabled = false
                                        },
                                      new MenuItem
                                        {
                                            Text = "撤銷票交所電子支票平台令牌",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                            Disabled = false
                                        },
                                      new MenuItem
                                        {
                                            Text = "撤銷票交所電子支票平台全部令牌",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                            Disabled = false
                                        },
                                      new MenuItem
                                        {
                                            Text = "設定從憑證儲存區簽署",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                            Disabled = false
                                        },
                                       new MenuItem
                                        {
                                            Text = "設定從pfx檔案簽署",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                            Disabled = false
                                        },
                                       new MenuItem
                                        {
                                            Text = "設定用於簽名的保護標頭",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                            Disabled = false
                                        },
                                      new MenuItem
                                        {
                                            Text = "前置作業設定",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                            Disabled = false
                                        },
                                      new MenuItem
                                        {
                                            Text = "作業流程監控", //"WorkProcessMonitoring"
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/OperationProcessEnquery",//"OneBank/c-check6.jsp",
                                            Disabled = false
                                        },
                                       new MenuItem
                                        {
                                            Text = "歷史備份查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/HistoryBackupEnquiry", //"SReport.jsp?title=%B3%C6%A5%F7%ACd%B8%DF",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "前置處理監控",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/PreTreatmentEnquiry",//"check_copy_monitor.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                        Text = "查詢交易",
                                        Icon = SvgIcon.Menu.ToString(),
                                        Items = new List<MenuItem>()
                                        {
                                            new MenuItem
                                            {
                                                Text = "票據資料查詢",
                                                Icon = SvgIcon.Data.ToString(),
                                                Url = "/InBound/BillInfoEnquiryEx", //"/Inbound/BillInfoEnquiry",//"OneBank/JRQfile3-s.jsp",
                                                Disabled = false
                                            },
                                        
                                            new MenuItem  // 月報表  日總量報表 媒體扣帳檔變更紀錄 印鑑未完成比例
                                            {
                                                Text = "月報表",
                                                Icon = SvgIcon.Menu.ToString(),
                                                //Url = "OneBank/Month2-s.jsp",
                                                Disabled = false,
                                                Items = new List<MenuItem>()
                                                {
                                                    new MenuItem
                                                    {
                                                        Text = "月報表",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/BCPQueryMonthSheet1",
                                                        Disabled = false
                                                    },
                                                    new MenuItem
                                                    {
                                                        Text = "日總量報表",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/BCPQueryMonthSheet2",
                                                        Disabled = false
                                                    },
                                                    new MenuItem
                                                    {
                                                        Text = "媒體扣帳檔變更紀錄",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/BCPQueryMonthSheet3",
                                                        Disabled = false
                                                    },
                                                    new MenuItem
                                                    {
                                                        Text = "印鑑未完成比例",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/BCPQueryMonthSheet4",
                                                        Disabled = false
                                                    },

                                                },
                                                HasChildren=true
                                            },
                                        
                                            new MenuItem
                                            {
                                                Text = "大額查詢",
                                                Icon = SvgIcon.Data.ToString(),
                                                Url = "/InBound/LargeQREnquiry", //"LargeQR.jsp",
                                                Disabled = false
                                            },
                                            new MenuItem
                                            {
                                                Text = "當日印鑑剔退查詢",
                                                Icon = SvgIcon.Data.ToString(),
                                                Url = "/InBound/BCPQuerySealReject",//"OneBank/ListSealReject.jsp",
                                                Disabled = false
                                            },
                                        },
                                        HasChildren=true
                                    },
                                 },
                                 HasChildren=true
                              }
                            
                            },
                            HasChildren=true
                        },
                    },
                    HasChildren=true
                 },

                new MenuItem
                {
                    Text = "銀行電子支票平台",   //checkMenuDown.jsp
                    Icon = SvgIcon.Menu.ToString(),
                   
                    Items = new List<MenuItem>()
                    { 
                        new MenuItem()
                        {
                            Text = "支 票 簽 發",
                            Icon = SvgIcon.Hand.ToString(),
                            Url="/Send"
                        },
                        new MenuItem()
                        {
                            Text = "空白支票申請",
                            Icon = SvgIcon.Hand.ToString(),
                            Url="/Add"
                        },
                        new MenuItem()
                        {
                            Text = "背 書 轉 讓",
                            Icon = SvgIcon.Gear.ToString(),
                            Url="EndorseCheck"
                        },
                        
                        new MenuItem()
                        {
                            Text = "支 票 退 回",
                             Icon = SvgIcon.Gear.ToString(),
                            Url="counter"
                        },
                        new MenuItem()
                        {
                            Text = "支 票 作 廢",
                            Icon = SvgIcon.Gear.ToString(),
                            Url="contentDefault"
                        },
                        new MenuItem()
                        {
                            Text = "支 票 變 更",
                            Icon = SvgIcon.Hand.ToString(),
                            Url="contentDefault"
                        },
                        new MenuItem()
                        {
                            Text = "通 知 確 認",
                            Icon = SvgIcon.Hand.ToString(),
                            Url="contentDefault"
                        },
                        new MenuItem()
                        {
                            Text = "融 資 註 記",
                            Icon = SvgIcon.Gear.ToString(),
                            Url="/home"
                        },
                        new MenuItem()
                        {
                            Text = "撤銷付款委託",
                            Icon = SvgIcon.Hand.ToString(),
                                Url="counter"
                        },
                        new MenuItem()
                        {
                            Text = "紀 錄 查 詢",
                            Icon = SvgIcon.Menu.ToString(),
                            Items = new List<MenuItem>()
                            {
                                new MenuItem()
                                {
                                    Text = "簽發發票紀錄",
                                    Icon = SvgIcon.Hand.ToString(),
                                    Url="counter"
                                },
                                new MenuItem()
                                {
                                    Text = "背書轉讓紀錄",
                                    Icon = SvgIcon.Hand.ToString(),
                                    Url="counter"
                                },
                                new MenuItem()
                                {
                                    Text = "執票紀錄",
                                    Icon = SvgIcon.Hand.ToString(),
                                    Url="counter"
                                },
                            },
                            HasChildren=true
                        },
                        new MenuItem()
                        {
                            Text = "提 示 設 定",
                            Icon = SvgIcon.Hand.ToString(),
                            Url="counter"
                        },
                        new MenuItem()
                        {
                            Text = "支票退票重新提示",
                            Icon = SvgIcon.Hand.ToString(),
                            Url="contentDefault"
                        },
                        new MenuItem()
                        {
                            Text = "批次開票作業",
                            Icon = SvgIcon.Menu.ToString(),
                            Items = new List<MenuItem>()
                            { 
                                new MenuItem()
                                {
                                    Text = "輸入Excel文件",
                                    Icon = SvgIcon.Hand.ToString(),
                                    Url="contentDefault"
                                },
                                new MenuItem()
                                {
                                    Text = "輸入cvn文件",
                                    Icon = SvgIcon.Hand.ToString(),
                                    Url="contentDefault"
                                },
                            },
                            HasChildren=true
                        },

                        new MenuItem()
                        {
                            Text = "中心主管",
                            Icon = SvgIcon.Menu.ToString(),
                            Items = new List<MenuItem>() {
                              new MenuItem(){
                                 Text = "作業管理",
                                 Icon = SvgIcon.Menu.ToString(),
                                 Items = new List<MenuItem>() {
                                      new MenuItem
                                        {
                                            Text = "登入票交所電子支票平台",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/NIBankECheck/LoginCenter",//"OneBank/c-checks4.jsp",
                                            Disabled = false
                                        },
                                      new MenuItem
                                        {
                                            Text = "刷新票交所電子支票平台令牌",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                            Disabled = false
                                        },
                                      new MenuItem
                                        {
                                            Text = "撤銷銀行電子支票平台令牌",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                            Disabled = false
                                        },
                                       new MenuItem
                                        {
                                            Text = "撤銷銀行電子支票平台全部令牌",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                            Disabled = false
                                        },
                                       new MenuItem
                                        {
                                            Text = "設定從憑證儲存區簽署",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                            Disabled = false
                                        },
                                       new MenuItem
                                        {
                                            Text = "設定從pfx檔案簽署",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                            Disabled = false
                                        },
                                       new MenuItem
                                        {
                                            Text = "設定用於簽名的保護標頭",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                            Disabled = false
                                        },
                                      new MenuItem
                                        {
                                            Text = "前置作業設定",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                            Disabled = false
                                        },
                                      new MenuItem
                                        {
                                            Text = "作業流程監控", //"WorkProcessMonitoring"
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/OperationProcessEnquery",//"OneBank/c-check6.jsp",
                                            Disabled = false
                                        },
                                       new MenuItem
                                        {
                                            Text = "歷史備份查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/HistoryBackupEnquiry", //"SReport.jsp?title=%B3%C6%A5%F7%ACd%B8%DF",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "前置處理監控",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/PreTreatmentEnquiry",//"check_copy_monitor.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                        Text = "查詢交易",
                                        Icon = SvgIcon.Menu.ToString(),
                                        Items = new List<MenuItem>()
                                        {
                                            new MenuItem
                                            {
                                                Text = "票據資料查詢",
                                                Icon = SvgIcon.Data.ToString(),
                                                Url = "/InBound/BillInfoEnquiryEx", //"/Inbound/BillInfoEnquiry",//"OneBank/JRQfile3-s.jsp",
                                                Disabled = false
                                            },

                                            new MenuItem  // 月報表  日總量報表 媒體扣帳檔變更紀錄 印鑑未完成比例
                                            {
                                                Text = "月報表",
                                                Icon = SvgIcon.Menu.ToString(),
                                                //Url = "OneBank/Month2-s.jsp",
                                                Disabled = false,
                                                Items = new List<MenuItem>()
                                                {
                                                    new MenuItem
                                                    {
                                                        Text = "月報表",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/BCPQueryMonthSheet1",
                                                        Disabled = false
                                                    },
                                                    new MenuItem
                                                    {
                                                        Text = "日總量報表",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/BCPQueryMonthSheet2",
                                                        Disabled = false
                                                    },
                                                    new MenuItem
                                                    {
                                                        Text = "媒體扣帳檔變更紀錄",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/BCPQueryMonthSheet3",
                                                        Disabled = false
                                                    },
                                                    new MenuItem
                                                    {
                                                        Text = "印鑑未完成比例",
                                                        Icon = SvgIcon.Data.ToString(),
                                                        Url = "/InBound/BCPQueryMonthSheet4",
                                                        Disabled = false
                                                    },

                                                },
                                                HasChildren=true
                                            },

                                            new MenuItem
                                            {
                                                Text = "大額查詢",
                                                Icon = SvgIcon.Data.ToString(),
                                                Url = "/InBound/LargeQREnquiry", //"LargeQR.jsp",
                                                Disabled = false
                                            },
                                            new MenuItem
                                            {
                                                Text = "當日印鑑剔退查詢",
                                                Icon = SvgIcon.Data.ToString(),
                                                Url = "/InBound/BCPQuerySealReject",//"OneBank/ListSealReject.jsp",
                                                Disabled = false
                                            },
                                        },
                                        HasChildren=true
                                    },
                                 },
                                 HasChildren=true
                              }

                            },
                            HasChildren=true
                        },
                    },
                    HasChildren=true
                },


                new MenuItem
                {
                    Text = "提回",   //checkMenuDown.jsp
                    Icon = SvgIcon.Menu.ToString(),
                    Items = new List<MenuItem>() {
                        new MenuItem
                        {
                            Text = "中心主管",
                            Icon = SvgIcon.Menu.ToString(),
                            //Url = "reportQueryLogin",
                            //Disabled = false
                            Items = new List<MenuItem>() {
                                new MenuItem
                                {
                                    Text = "作業管理",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>() {
                                        new MenuItem
                                        {
                                            Text = "前置作業設定",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "作業流程監控", //"WorkProcessMonitoring"
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/OperationProcessEnquery",//"OneBank/c-check6.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "抽查票據功能",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/SpotCheckBillFunction", //"??check_errorcode_menu.jsp",
                                            Disabled = false
                                        },  new MenuItem
                                        {
                                            Text = "提回票據業務抽查紀錄表",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/NiboxBillSpotCheckRecord", //"??check_errorcode_menu.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "訊息文字維護",
                                            Disabled = false,
                                            Icon = SvgIcon.Menu.ToString(),
                                            Items = new List<MenuItem>() {
                                                new MenuItem
                                                {
                                                    Text = "退票理由維護",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/RefundBillReasonMaint",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "不退票理由維護",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/UnRefundBillReasonMaint",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "未扣帳代號維護",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/UndeductedCodeMainte",//"???",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "提示行代碼名稱維護",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BrunchNameMaint",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "管轄法院登錄維護",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/CourtLoginMaint",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "票據喪失報表維護",
                                                    Icon = SvgIcon.Menu.ToString(),
                                                    Disabled = false,
                                                    Items = new List<MenuItem>() {
                                                        new MenuItem
                                                        {
                                                            Text = "整批喪失票據表單資料維護",
                                                            Url = "",//"check_do349c.jsp",
                                                            Disabled = false
                                                        },
                                                        new MenuItem
                                                        {
                                                            Text = "掛失止付通知書",
                                                            Url = "",//"check_do349c.jsp",
                                                            Disabled = false
                                                        },
                                                        new MenuItem
                                                        {
                                                            Text = "遺失票據申報書",
                                                            Url = "",//"check_do349c.jsp",
                                                            Disabled = false
                                                        },
                                                        new MenuItem
                                                        {
                                                            Text = "民事聲請除權判決狀",
                                                            Url = "",//"check_do349c.jsp",
                                                            Disabled = false
                                                        },
                                                    },
                                                    HasChildren=true
                                                },
                                            },
                                            HasChildren=true
                                        },
                                        new MenuItem
                                        {
                                            Text = "預審票據",
                                            Icon = SvgIcon.Menu.ToString(),
                                            //Url = "OneBank/c-check20.jsp",
                                            Disabled = false,  //預交票據審核明細表
                                            Items = new List<MenuItem>() {
                                                new MenuItem
                                                {
                                                    Text = "預審票據紀錄",
                                                    Icon = SvgIcon.Pencil.ToString(),
                                                    Url = "/InBound/PreApprovalBillRecord",//"check_do349c.jsp",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    // allow delete
                                                    Text = "預交票據審核明細表",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/AdvanceBillAuditorSchedule",//"check_do349c.jsp",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "行員代號管理",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/UserBranchInfoManage",//"check_do349c.jsp",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "分行別預審人員登錄",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BranchPreAuditorRecord",//"check_do349c.jsp",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "分行別預審人員維護(InLine)",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BranchPreAuditorMaint",//"check_do349c.jsp",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "分行別預審人員維護(InCell)",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BranchPreAuditorMaintInCell",//"check_do349c.jsp",
                                                    Disabled = false
                                                },
                                            },
                                            HasChildren=true
                                        },
                                        new MenuItem
                                        {
                                            Text = "主管上傳扣款",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/SupervisorUploadDebit",//"check_do349c.jsp",
                                            Disabled = false
                                        },
                                       
                                        new MenuItem
                                        {
                                            Text = "扣帳資料比對", //(V) => By David(20250516)
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/CheckMrdfData", //"check_DoChkErdMrdf.jsp?title=%A6%A9%B1b%B8%EA%AE%C6%A4%F1%B9%EF", //=> CheckMrdfDataController.cs
                                            Disabled = false
                                        },

                                        new MenuItem
                                        {
                                            Text = "轉置保留資料",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/MoveReserveData", //"check_DoMoveReserve.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "回復保留資料",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/RestoreReserveData",//"check_DoRestoreReserve.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "變更帳務日期",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/EditAccountingDate", //"DoTranDate.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "核印異常名單維護",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/AbnormalList", //"check_blacks.jsp?title=%AE%D6%A6L%B2%A7%B1`%A6W%B3%E6%BA%FB%C5@",
                                            Disabled = false
                                        },
                                         new MenuItem
                                        {
                                            Text = "核印異常名單查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/AbnormalListQuery", //"check_blacks.jsp?title=%AE%D6%A6L%B2%A7%B1`%A6W%B3%E6%BA%FB%C5@",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "歷史備份查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/HistoryBackupEnquiry", //"SReport.jsp?title=%B3%C6%A5%F7%ACd%B8%DF",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "前置處理監控",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/PreTreatmentEnquiry",//"check_copy_monitor.jsp",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "覆核放行",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>()
                                    {
                                        new MenuItem
                                        {
                                            Text = "票據覆核放行",
                                            Icon = SvgIcon.Menu.ToString(),
                                            //Url = "check_local_status_chno2.jsp",
                                            Disabled = false,
                                            Items = new List<MenuItem>(){
                                                  new MenuItem
                                                  {
                                                        Text = "不退票票據",
                                                        Url = "",
                                                        Disabled = false
                                                  },
                                                  new MenuItem
                                                  {
                                                        Text = "退票票據",
                                                        Url = "",
                                                        Disabled = false
                                                  },
                                                  new MenuItem
                                                  {
                                                        Text = "MICR金額更正票據",
                                                        Url = "",
                                                        Disabled = false
                                                  },
                                                  new MenuItem
                                                  {
                                                        Text = "二,三類強制退票票據",
                                                        Url = "",
                                                        Disabled = false
                                                  },
                                                  new MenuItem
                                                  {
                                                        Text = "七,八類強制退票票據(喪失票據)",
                                                        Url = "",
                                                        Disabled = false
                                                  },
                                            },
                                            HasChildren=true
                                        },
                                        new MenuItem
                                        {
                                            Text = "業務通訊放行",
                                            Icon = SvgIcon.Menu.ToString(),
                                            //Url = "check_display_menu.htm",
                                            Items = new List<MenuItem>(){
                                                new MenuItem
                                                {
                                                    Text = "跑馬燈維護",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/RunningLightOperation",//"OneBank/shareA-s.jsp",
                                                    Disabled = false
                                                },
                                                 new MenuItem
                                                {
                                                    Text = "中心通知分行維護",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/CenterNotifiesBranchMaint",//"OneBank/shareA-s.jsp",
                                                    Disabled = false
                                                },
                                            },
                                            HasChildren=true,
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "成本分攤覆核",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/CostShareReview",//"OneBank/shareA-s.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "印鑑整批核可",
                                            Icon = SvgIcon.Pencil.ToString(),
                                            Url = "/InBound/EntireSealApprove",//"OneBank/c-check1.jsp",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "更正交易",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>()
                                    {
                                        new MenuItem
                                        {
                                            Text = "例外登打更正",
                                            Url = "ldap_dao/select.jsp?iMode=0&amp;iMode2=0",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "取消兌付",
                                            Url = "OneBank/c-check2.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "取消退票",
                                            Url = "OneBank/c-check3.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "預審核退",
                                            Url = "ldap_dao/select.jsp?iMode=0&amp;iMode2=1",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "查詢交易",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>()
                                    {
                                        //new MenuItem  //當日退票列表 分行退票集計表 退票理由集計表 退票異常資料表
                                        //{
                                        //    Text = "退票統計查詢",
                                        //    Url = "OneBank/ListNo.jsp",
                                        //    Disabled = false
                                        //},
                                        new MenuItem  //當日退票列表 分行退票集計表 退票理由集計表 退票異常資料表
                                        {
                                            Text = "退票統計查詢",
                                            Icon = SvgIcon.Menu.ToString(),
                                            Disabled = false,
                                            Items = new List<MenuItem>()
                                            {
                                                new MenuItem
                                                {
                                                    Text = "當日退票列表",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/RefundStatisticEnquiry",//"OneBank/JRQfile3-s.jsp",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "分行退票集計表",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BranchRefundStatistical",//"OneBank/JRQfile3-s.jsp",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "退票理由集計表",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/RefundReasonStatistical",//"OneBank/JRQfile3-s.jsp",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "退票異常資料表",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/RefundException",//"OneBank/JRQfile3-s.jsp",
                                                    Disabled = false
                                                },
                                            },
                                            HasChildren=true
                                        },
                                        new MenuItem
                                        {
                                            Text = "票據資料查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BillInfoEnquiryEx", //"/Inbound/BillInfoEnquiry",//"OneBank/JRQfile3-s.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "剔退印鑑統計",
                                            Url = "OneBank/Month2-s.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem  // 月報表  日總量報表 媒體扣帳檔變更紀錄 印鑑未完成比例
                                        {
                                            Text = "月報表",
                                            Icon = SvgIcon.Menu.ToString(),
                                            //Url = "OneBank/Month2-s.jsp",
                                            Disabled = false,
                                            Items = new List<MenuItem>()
                                            {
                                                new MenuItem
                                                {
                                                    Text = "月報表",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BCPQueryMonthSheet1",
                                                    Disabled = false
                                                },  
                                                new MenuItem
                                                {
                                                    Text = "日總量報表",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BCPQueryMonthSheet2",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "媒體扣帳檔變更紀錄",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BCPQueryMonthSheet3",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "印鑑未完成比例",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BCPQueryMonthSheet4",
                                                    Disabled = false
                                                },
                                                
                                            },
                                            HasChildren=true
                                        },
                                        new MenuItem
                                        {
                                            Text = "2540未扣帳查詢",
                                            Url = "Do2540.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "大額查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/LargeQREnquiry", //"LargeQR.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "當日印鑑剔退查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQuerySealReject",//"OneBank/ListSealReject.jsp",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "分行作業監控",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>()
                                    {
                                        new MenuItem
                                        {
                                            Text = "分行票據確認",
                                            Url = "check_local_status_branch1.jsp?viewType=2",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "分行覆核放行",
                                            Url = "check_local_status_branch2.jsp?viewType=2",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "日終作業",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>()
                                    {
                                        new MenuItem
                                        {
                                            Text = "日終作業確認",
                                            Url = "OneBank/c-check8.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "日終報表更新",
                                            Url = "check_dodayendreport.jsp",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                            },
                            HasChildren=true
                        },
                        new MenuItem
                        {
                            Text = "中心經辦",
                            Icon = SvgIcon.Menu.ToString(),
                            //Url = "reportQueryLogin",
                            //Disabled = false
                            Items = new List<MenuItem>() {
                                new MenuItem
                                {
                                    Text = "作業管理",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>() {
                                        new MenuItem
                                        {
                                            Text = "作業流程監控",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/OperationProcessEnqueryAgent",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "業務通訊登打",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/DisplayMessage",//"check_displaymessagek.jsp",
                                            Disabled = false
                                        },
                                         new MenuItem
                                        {
                                            Text = "成本分攤維護",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BillCostApportionMaintain",//"http://192.168.1.50:8080/nibox/OneBank/share-s.jsp",//"OneBank/share-s.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "核印異常名單維護",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/AbnormalList", //"http://192.168.1.50:8080/nibox/check_blacks.jsp?title=核印異常名單維護",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "歷史備份查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/HistoryBackupEnquiry",//"SReport.jsp?title=備份查詢",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "前置處理監控",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/PreTreatmentEnquiry",//"check_copy_monitor.jsp",
                                            Disabled = false
                                        },

                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "票據審核",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>()
                                    {
                                        new MenuItem
                                        {
                                            Text = "提回資料補登",
                                            Url = "checkhorkeyin_h_db.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "多項要件審核",
                                            Url = "checkcheckexam_h.htm",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "單項要件審核",
                                            Url = "checkcheckexam_v.htm",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "審核暫存區",
                                            Url = "checkcheckexam_tmp.htm",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "印鑑核對",
                                            Url = "checksealverifymain.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "大額印鑑核對",
                                            Url = "checksealverify_bigamountmain.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "印鑑整批核可",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/SealBatchApprove2",//"OneBank/c-check16.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "預審核退",
                                            Url = "ldap_dao/select.jsp?iMode=0&iMode2=1",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "更正交易",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>()
                                    {
                                        new MenuItem
                                        {
                                            Text = "例外登打更正",
                                            Url = "ldap_dao/select.jsp?iMode=0&iMode2=2",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "MICR金額更正",
                                            Url = "checkhorkeyin_h_9192_db.jsp",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "查詢交易",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>()
                                    {
                                        new MenuItem
                                        {
                                            Text = "票據資料查詢",
                                            Url = "OneBank/JRQfile3-s.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "當日提回查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/SameDayRetrieveEnquiry", //"OneBank/c-check12.jsp",
                                            Disabled = false
                                        },
                                        //new MenuItem
                                        //{
                                        //    Text = "當日退票查詢",
                                        //    Url = "OneBank/c-check11.jsp",
                                        //    Disabled = false
                                        //},
                                        //new MenuItem
                                        //{
                                        //    Text = "退票資料查詢",
                                        //    Url = "/InBound/BCPQueryRejectBillInfo11", //"OneBank/c-check11.jsp",
                                        //    Disabled = false
                                        //},

                                        new MenuItem
                                        {
                                            Text = "退票資料查詢",
                                            Icon = SvgIcon.Menu.ToString(),
                                            //Url = "OneBank/c-check11.jsp",
                                            Disabled = false,
                                            Items = new List<MenuItem>(){
                                                new MenuItem
                                                {
                                                    Text = "當日退票票據/外埠票據",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    ///InBound/BCPQueryRejectBill1
                                                    //Url = "/InBound/BCPQueryRejectBillInfo11", //"OneBank/c-check11.jsp",
                                                    Url = "/InBound/BCPQueryRejectBill1",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "歷史退票票據",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BCPQueryRejectBillInfoBK1",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "當日退票提示行查詢",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    ///InBound/BCPQueryRejectBill2
                                                    //Url = "/InBound/BCPQueryRejectBillInfo2",
                                                    Url = "/InBound/BCPQueryRejectBill2",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "理由單使用狀況查詢",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BCPQueryRejectBillInfo3",
                                                    Disabled = false
                                                },
                                            },
                                            HasChildren=true
                                        },

                                        new MenuItem
                                        {
                                            Text = "切結書查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQueryPledgeSheet1", //"OneBank/c-check17.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "切結書影像建檔查詢1",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQueryPledgeSheet3", //"OneBank/c-check17.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "切結書影像建檔查詢2",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQueryPledgeSheet4", //"OneBank/c-check17.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "未收回其他文件查詢",
                                            Url = "OneBank/c-Tio2.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "重提票查詢",
                                            Url = "OneBank/c-check26.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "剔退印鑑查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQuerySealReject3",//"OneBank/SerrorA-s.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "交易異常查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/AbnormalTransactionEnquiry",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "2540未扣帳查詢",
                                            Url = "Do2540.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "各類報表登打",
                                            Url = "OneBank/ReportKeyin.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "各類報表列印",
                                            Url = "OneBank/PrintReport.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "報表內容維護",
                                            Url = "OneBank/ReportKeyin.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "票據喪失報表",
                                            Url = "OneBank/ReportSearch.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "大額查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/LargeQREnquiry", //"LargeQR.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "臨櫃退票查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQueryRejectBill1",//"OneBank/ztlog4-s.jsp",
                                            Disabled = false
                                        },

                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "分行作業監控",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>()
                                    {
                                        new MenuItem
                                        {
                                            Text = "分行票據確認",
                                            Url = "check_local_status_branch1.jsp?viewType=2",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "分行覆核放行",
                                            Url = "check_local_status_branch2.jsp?viewType=2",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "退票作業",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>()
                                    {
                                        new MenuItem
                                        {
                                            Text = "退票資料補登",
                                            Url = "checkhorkeyin_h_reject_db.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "理由單列印",
                                            Url = "check_local_status_unlockreject.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "場外退票查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQueryRejectBill2",//"OneBank/c-check10-1.jsp",
                                            Disabled = false
                                        },
                                          new MenuItem
                                        {
                                            Text = "退票檔上下傳",
                                            Url = "rejectFileUpDownload.htm",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "臨櫃退票",
                                            Url = "rejectontime.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "票據喪失臨櫃退票",
                                            Url = "lostrejectontime.jsp",
                                            Disabled = false
                                        },
                                         new MenuItem
                                        {
                                            Text = "OneBank/DumpRegionReject.jsp",
                                            Url = "check_local_status_unlockreject.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "退票信封列印",
                                            Url = "OneBank/DumpRejectLetter.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "重印理由單",
                                            Url = "/InBound/ReasonSheetReprint",// "OneBank/c-check22-1.jsp",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "影像建檔作業",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>()
                                    {
                                        new MenuItem
                                        {
                                            Text = "切結書補建檔",
                                            Url = "OneBank/c-sealU.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "其他文件建檔",
                                            Url = "OneBank/c-sealU-Doc.jsp",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "打包作業",
                                    Items = new List<MenuItem>()
                                    {
                                        new MenuItem
                                        {
                                            Text = "傳票封面列印",
                                            Url = "OneBank/c-check23.jsp",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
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
                                new MenuItem
                                {
                                    Text = "其他交易",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>()
                                    {
                                        new MenuItem
                                        {
                                            Text = "票據影像校正",
                                            Url = "SET_XY.jsp",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                            },
                            HasChildren=true
                        },
                        new MenuItem
                        {
                            Text = "中心授權主管",
                            Icon = SvgIcon.Menu.ToString(),
                            Items = new List<MenuItem>()
                            {
                                
                                new MenuItem
                                {
                                    Text = "工作量月報",
                                    Url = "OneBank/Work-month-s.jsp",
                                    Disabled = false
                                },
                                new MenuItem
                                {
                                    Text = "工作量查詢",
                                    Url = "OneBank/working.jsp",
                                    Disabled = false
                                },
                                new MenuItem
                                {
                                    Text = "歷史工作量查詢",
                                    Icon = SvgIcon.Data.ToString(),
                                    Url = "/InBound/BCPQueryWorkLoading2",//"OneBank/Work-month-s.jsp",
                                    Disabled = false
                                },
                                new MenuItem
                                {
                                    Text = "當日工作量查詢",
                                    Icon = SvgIcon.Data.ToString(),
                                    Url = "/InBound/BCPQueryWorkLoading1",//"OneBank/working.jsp",
                                    Disabled = false
                                },
                                new MenuItem
                                {
                                    Text = "組別維護",
                                    Icon = SvgIcon.Data.ToString(),
                                    Url = "/InBound/BankGroup",//"check_bankgroup.jsp",
                                    Disabled = false
                                },
                                //new MenuItem
                                //{
                                //    Text = "登打人員鍵檔",
                                //    Url = "check_usermanager_menu.jsp.jsp",
                                //    Disabled = false
                                //},
                                new MenuItem
                                {
                                    Text = "系統設定",
                                    Icon = SvgIcon.Data.ToString(),
                                    Url = "/InBound/PreJobSetting2",//"OneBank/c-checks4-2.jsp",
                                    Disabled = false
                                },
                                new MenuItem
                                {
                                    Text = "單位主管密碼變更",
                                    Url = "changepass.jsp?userID_Check=<%=userID_Check%",
                                    Disabled = false
                                },
                                 new MenuItem
                                {
                                    Text = "登打作業",
                                    Icon = SvgIcon.Menu.ToString(),
                                    //Url = "JavaScript:ShowMainMenu(6)",
                                    Items = new List<MenuItem>()
                                    {
                                           new MenuItem
                                            {
                                                Text = "資料登打",
                                                Url = "checkhorkeyin_h_db.jsp",
                                                Disabled = true
                                            },
                                           new MenuItem
                                            {
                                                Text = "登打更正",
                                                Url = "ldap_dao/select3.jsp",
                                                Disabled = true
                                            },
                                    },
                                    Disabled = true,
                                    HasChildren=true
                                },
                              
                            },
                            HasChildren=true
                        },
                        new MenuItem
                        {
                            Text = "分行主管",
                            Icon = SvgIcon.Menu.ToString(),
                            Items = new List<MenuItem>() {
                                new MenuItem
                                {
                                    Text = "日常作業",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>(){
                                        //new MenuItem
                                        //{
                                        //    Text = "覆核放行",
                                        //    Url = "check_local_status_branch2.jsp",
                                        //    Disabled = false
                                        //},
                                        new MenuItem
                                        {
                                            Text = "覆核放行",
                                            Icon = SvgIcon.Menu.ToString(),
                                            Items = new List<MenuItem>()
                                            {
                                                new MenuItem
                                                {
                                                    Text = "不退票票據",
                                                    Url = "",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "退票票據",
                                                    Url = "",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "取消退票票據",
                                                    Url = "",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "取消兌付票據",
                                                    Url = "",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "承兌匯票(不退票票據)",
                                                    Url = "",
                                                    Disabled = false
                                                },
                                                 new MenuItem
                                                {
                                                    Text = "承兌匯票(退票票據)",
                                                    Url = "",
                                                    Disabled = false
                                                },
                                            },
                                            HasChildren=true
                                        },
                                        new MenuItem  //當日退票票據/外埠票據 歷史退票票據 當日退票提示行查詢 理由單使用狀況查詢
                                        {
                                            Text = "提回票據查詢",
                                            Url = "check_local_status_ck05.jsp",
                                            Disabled = false,
                                           
                                        },
                                        new MenuItem
                                        {
                                            Text = "交易異常查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/AbnormalTransactionEnquiry",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "日終結帳",
                                            Url = "OneBank/d-check3.jsp",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "查詢交易",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>(){
                                        new MenuItem
                                        {
                                            Text = "票據資料查詢",
                                            Url = "OneBank/JRQfile2-s.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "當日提回查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/SameDayRetrieveEnquiry", //"OneBank/c-check12.jsp",
                                            Disabled = false
                                        },

                                        new MenuItem
                                        {
                                            Text = "退票資料查詢",
                                            Icon = SvgIcon.Menu.ToString(),
                                            //Url = "OneBank/c-check11.jsp",
                                            Disabled = false,
                                            Items = new List<MenuItem>(){
                                                new MenuItem
                                                {
                                                    Text = "當日退票票據/外埠票據",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    ///InBound/BCPQueryRejectBill1
                                                    //Url = "/InBound/BCPQueryRejectBillInfo11", //"OneBank/c-check11.jsp",
                                                    Url = "/InBound/BCPQueryRejectBill1",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "歷史退票票據",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BCPQueryRejectBillInfoBK1",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "當日退票提示行查詢",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    ///InBound/BCPQueryRejectBill2
                                                    //Url = "/InBound/BCPQueryRejectBillInfo2",
                                                    Url = "/InBound/BCPQueryRejectBill2",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "理由單使用狀況查詢",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BCPQueryRejectBillInfo3",
                                                    Disabled = false
                                                },
                                            },
                                            HasChildren=true
                                        },
                                        new MenuItem
                                        {
                                            Text = "切結書查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQueryPledgeSheet2", //"OneBank/c-check17B.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "重提票查詢",
                                            Url = "OneBank/c-check26.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "剔退印鑑查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQuerySealReject2",//"OneBank/Serror-s.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "當日提回查詢",
                                            Url = "OneBank/c-check11.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "臨櫃退票查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQueryRejectBill1",//"OneBank/ztlog4-s.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "大額查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/LargeQREnquiry", //"LargeQR.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "託收虛帳號查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/FakeBankAccountEnquiry", //"LargeQR.jsp",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "其他交易",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>(){
                                        new MenuItem
                                        {
                                            Text = "票據影像校正",
                                            Url = "SET_XY.jsp",
                                            Disabled = false
                                        },
                                     
                                    },
                                    HasChildren=true
                                }
                            },
                            HasChildren=true
                        },
                        new MenuItem
                        {
                            Text = "分行經辦",
                            Icon = SvgIcon.Menu.ToString(),
                            Items = new List<MenuItem>() {
                                new MenuItem
                                {
                                    Text = "日常作業",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>(){
                                        new MenuItem
                                        {
                                            Text = "核退票據確認",
                                            Url = "check_local_status_branch1.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "提回票據查詢",
                                            Url = "check_local_status_ck05.jsp",
                                            Disabled = false
                                        },
                                         new MenuItem
                                        {
                                            Text = "臨櫃退票",
                                            Url = "rejectontime.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "票據喪失臨櫃退票",
                                            Url = "lostrejectontime.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "日終結帳",
                                            Url = "OneBank/d-check3.jsp",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "查詢交易",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>(){
                                        new MenuItem
                                        {
                                            Text = "票據資料查詢",
                                            Url = "OneBank/JRQfile2-s.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "當日提回查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/SameDayRetrieveEnquiry", //"OneBank/c-check12.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "退票資料查詢",
                                            Icon = SvgIcon.Menu.ToString(),
                                            //Url = "OneBank/c-check11.jsp",
                                            Disabled = false,
                                            Items = new List<MenuItem>(){
                                                new MenuItem
                                                {
                                                    Text = "當日退票票據/外埠票據",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    ///InBound/BCPQueryRejectBill1
                                                    //Url = "/InBound/BCPQueryRejectBillInfo11", //"OneBank/c-check11.jsp",
                                                    Url = "/InBound/BCPQueryRejectBill1",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "歷史退票票據",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BCPQueryRejectBillInfoBK1",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "當日退票提示行查詢",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    ///InBound/BCPQueryRejectBill2
                                                    //Url = "/InBound/BCPQueryRejectBillInfo2",
                                                    Url = "/InBound/BCPQueryRejectBill2",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "理由單使用狀況查詢",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BCPQueryRejectBillInfo3",
                                                    Disabled = false
                                                },
                                            },
                                            HasChildren=true
                                        },
                                        new MenuItem
                                        {
                                            Text = "切結書查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQueryPledgeSheet2", //"OneBank/c-check17B.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "重提票查詢",
                                            Url = "OneBank/c-check26.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "剔退印鑑查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQuerySealReject2",//"OneBank/Serror-s.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "臨櫃退票查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQueryRejectBill1",//"OneBank/ztlog4-s.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "大額查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/LargeQREnquiry",//"LargeQR.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "託收虛帳號查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/FakeBankAccountEnquiry", //"LargeQR.jsp",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "其他交易",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>(){
                                        new MenuItem
                                        {
                                            Text = "票據影像校正",
                                            Url = "SET_XY.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "臨櫃退票掃描程式安裝",
                                            Url = "ScanImg.zip",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "臨櫃退票掃描程式安裝(Panini)",
                                            Url = "Panini.zip",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "臨櫃退票掃描程式安裝(SmartSource)",
                                            Url = "SmartSource.zip",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "更正提回票據扣帳資料申請書",
                                            Url = "doc/doc1.doc",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "交換單位補辦退票書面通知單",
                                            Url = "doc/doc2.doc",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "分行取消切結書申請書",
                                            Url = "doc/doc3.doc",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "分行新增切結書申請書",
                                            Url = "doc/doc4.doc",
                                            Disabled = false
                                        },
                                      },
                                    HasChildren=true
                                }
                            },
                            HasChildren=true
                        },
                        new MenuItem
                        {
                            Text = "代中心分行",
                            Icon = SvgIcon.Menu.ToString(),
                            Items = new List<MenuItem>() {
                                        new MenuItem
                                        {
                                            Text = "掃描監控",
                                            Url = "OneBank/c-check6-all.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "理由單列印",
                                            Url = "check_local_status_unlockreject.jsp",
                                            Disabled = false
                                        },
                                         new MenuItem
                                        {
                                            Text = "重印理由單",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/ReasonSheetReprint",//"OneBank/c-check22.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "承兌匯票建檔",
                                            Url = "SealUpdateExKey2.jsp?OperationType=0",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "切結書查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQueryPledgeSheet1",//"OneBank/c-check17.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "切結書補建檔",
                                            Url = "OneBank/c-sealU.jsp",
                                            Disabled = false
                                        },
                            },
                            HasChildren=true
                        },
                        new MenuItem
                        {
                            Text = "洗錢防制中心",
                            Icon = SvgIcon.Menu.ToString(),
                            Items = new List<MenuItem>() {
                               new MenuItem
                                        {
                                            Text = "票據資料查詢",
                                            Url = "OneBank/JRQfile3-s.jsp",
                                            Disabled = false
                                        },
                            },
                            HasChildren=true
                        }
                    },
                    HasChildren=true
                }
            };


            return MenuItems;
		}


        [HttpGet]
        public List<MenuItem> GetMenu10(string menuID, CancellationToken ct = default)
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
				new MenuItem
                {
                    Text = "作業資料設定",
                    Icon = SvgIcon.Menu.ToString(), //20250223_博士
                    Expanded = true,
                    Items = new List<MenuItem>() {
                        new MenuItem
                        {
                            Text = "使用者資料維護",
                            Icon = SvgIcon.Data.Name, //20250223_博士
                            Url = "user",
                            Expanded = true,
                            Disabled = false
                        },
                        new MenuItem() { //20240812_David
							Separator = true
                        },
                        new MenuItem
                        {
                            Text = "角色資料維護",
                            Icon = SvgIcon.Data.Name, //20250223_博士
							Url = "role",
                            Disabled = false
                        },
                        new MenuItem
                        {
                            Text = "決策資料維護",
                            Icon = SvgIcon.Data.Name, //20250223_博士
							Url = "decision",
                            Disabled = false
                        },
                        new MenuItem
                        {
                            Text = "工作流程管理",
                            Icon = SvgIcon.Data.Name, //20250223_博士
							Url = "InBound/WorkflowManagement",
                            Disabled = false
                        },
                        new MenuItem
                        {
                            Text = "cultured_demo",
                            Icon = SvgIcon.Data.Name, //20250223_博士
							Url = "cultured_demo",
                            Disabled = false
                        }
						//20240812_David
						/*
						new MenuItem
						{
							 Text = "更改密碼", Url = "editpass", Disabled = false
						}
						 */
					},
                    HasChildren = true
                },
                new MenuItem() { //20240812_David
                    Separator = true
                },
                new MenuItem() { //20240925_David
                    Separator = true
                },
                new MenuItem
                {
                    Text = "通用表單編號",
                    Icon = SvgIcon.Menu.ToString(), //20250223_博士
                    Items = new List<MenuItem>() {
                        new MenuItem
                        {
                            Text = "1.通用表單編號",
                            Icon = SvgIcon.FormElement.Name, //20250223_博士
                            Url = "formCode",
                            Disabled = false
                        },
                        new MenuItem() { //20240925_David
                            Separator = true
                        },
                        new MenuItem
                        {
                            Text = "2-1.通用表單編號 PM 審核",
                            Icon = SvgIcon.FormElement.Name, //20250223_博士
                            Url = "formCodePM",
                            Disabled = false
                        },
                        new MenuItem
                        {
                            Text = "2-2.通用表單編號 Manager 審核",
                            Icon = SvgIcon.FormElement.Name, //20250223_博士
                            Url = "formCodeManager",
                            Disabled = false
                        }
                    },
                    HasChildren = true
                },
                new MenuItem
                {
                    Text = "軟體請求",
                    Icon = SvgIcon.Menu.ToString(), //20250223_博士
                    Items = new List<MenuItem>() {
                        new MenuItem
                        {
                            Text = "1.軟體請求",
                            Icon = SvgIcon.FormElement.Name, //20250223_博士
                            Url = "softRequest",
                            Disabled = false
                        },
                        new MenuItem() { //20240925_David
                            Separator = true
                        },
                        new MenuItem
                        {
                            Text = "2.軟體請求 Manager 審核",
                            Icon = SvgIcon.FormElement.Name, //20250223_博士
                            Url = "softrequestManager",
                            Disabled = false
                        },
                        new MenuItem
                        {
                            Text = "3.軟體請求分配人驗收",
                            Icon = SvgIcon.FormElement.Name, //20250223_博士
                            Url = "softrequestEx",
                            Disabled = false
                        },
                        new MenuItem
                        {
                            Text = "4.軟體請求 Manager 結案",
                            Icon = SvgIcon.FormElement.Name, //20250223_博士
                            Url = "softRequestManager2",
                            Disabled = false
                        }
                    },
                    HasChildren = true
                },
                new MenuItem() { //20240812_David
                    Separator = true
                },
                new MenuItem() { //20240812_David
                    Separator = true
                },
                new MenuItem //20240812_David
                {
                    Text = "客戶資料設定",
                    Icon = SvgIcon.Menu.ToString(), //20250223_博士
                    Items = new List<MenuItem>() {
                        new MenuItem //20240925_David
                        {
                            Text = "客戶維護",
                            Icon = SvgIcon.Menu.ToString(), //20250223_博士
                            Items = new List<MenuItem>() {
                                new MenuItem
                                {
                                    Text = "銀行資料維護",
                                    Icon = SvgIcon.Data.Name, //20250223_博士
                                    Url = "customerBank",
                                    Disabled = false
                                },
                                new MenuItem
                                {
                                    Text = "銀行 分行/單位 資料維護",
                                    Icon = SvgIcon.Data.Name, //20250223_博士
                                    Url = "customer",
                                    Disabled = false
                                }
                            },
                            HasChildren = true
                        }
                    },
                    HasChildren = true
                },
                new MenuItem() { //20240812_David
                    Separator = true
                },
                new MenuItem //20240812_David
                {
                    Text = "軟/硬 體資料設定",
                    Icon = SvgIcon.Menu.ToString(), //20250223_博士
                    Items = new List<MenuItem>() {
                        new MenuItem
                        {
                            Text = "軟體程式資料維護",
                            Icon = SvgIcon.Data.Name //20250223_博士
                        },
                        new MenuItem
                        {
                            Text = "硬體設備資料維護",
                            Icon = SvgIcon.Data.Name, //20250223_博士
                            Url = "device",
                            Disabled = false
                        }
                    },
                    HasChildren = true
                },
                new MenuItem() { //20240812_David
                    Separator = true
                },
                new MenuItem //20240812_David
                {
                    Text = "軟/硬 體維護資料設定",
                    Icon = SvgIcon.Menu.ToString(), //20250223_博士
                    Items = new List<MenuItem>() {
                        new MenuItem
                        {
                            Text = "軟體維護資料維護",
                            Icon = SvgIcon.Menu.ToString() //20250223_博士
                        },
                        new MenuItem
                        {
                            Text = "硬體維護資料維護",
                            Icon = SvgIcon.Menu.ToString(), //20250223_博士
                            Items = new List<MenuItem>() {
                                new MenuItem //20240925_David
                                {
                                    Text = "合約類型維護",
                                    Icon = SvgIcon.Data.Name, //20250223_博士
                                    Url = "contractType",
                                    Disabled = false
                                },
                                new MenuItem() { //20240812_David
							        Separator = true
                                },
                                new MenuItem //20240925_David
                                {
                                    Text = "合約維護",
                                    Icon = SvgIcon.Menu.ToString(), //20250223_博士
                                    Items = new List<MenuItem>() {
                                        new MenuItem
                                        {
                                            Text = "維護合約",
                                            Icon = SvgIcon.Data.Name, //20250223_博士
                                            Url = "regMaintContract",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "維護合約付款",
                                            Icon = SvgIcon.Data.Name, //20250223_博士
                                            Url = "regMaintPayment",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "維護合約報告",
                                            Icon = SvgIcon.Data.Name, //20250223_博士
                                            Url = "regMaintRpt",
                                            Disabled = false
                                        }
                                    },
                                    HasChildren = true
                                }
                            },
                            HasChildren = true
                        }
                    },
                    HasChildren = true
                },
                new MenuItem() { //20240812_David
                    Separator = true
                },
                new MenuItem() { //20240812_David
                    Separator = true
                },
                new MenuItem
                {
                    Text = "報表查詢",
                    Icon = SvgIcon.Menu.ToString(), //20250223_博士
					Items = new List<MenuItem>() {
                        new MenuItem
                        {
                            Text = "使用者登 出/入 明細表Href",
                            Icon = SvgIcon.Table.ToString(), //20250223_博士
                            Href = "reportQueryLogin",
                            Disabled = false
                        },
                        new MenuItem
                        {
                            Text = "試算表檢視器",
                            Icon = SvgIcon.Table.ToString(), //20250223_博士
                            Url = "SpreadViewer",
                            Disabled = false
                        },
                        new MenuItem
                        {
                            Text = "可觀察列表檢視器",
                            Icon = SvgIcon.Table.ToString(), //20250223_博士
                            Url = "http://www.newimage.com.tw",//"observablelist-extended",
                            Disabled = false
                        },
                         new MenuItem
                        {
                            Text = "可觀察maphref",
                            Icon = SvgIcon.Table.ToString(), //20250223_博士
                            Href /*Url*/= "https://www.openstreetmap.org/export/embed.html", //https://www.w3schools.com",
                            Disabled = false
                        },
                          new MenuItem
                        {
                            Text = "可觀察mapurl",
                            Icon = SvgIcon.Table.ToString(), //20250223_博士
                            Url= "https://www.openstreetmap.org/export/embed.html", //https://www.w3schools.com",
                            Disabled = false
                        },
                        new MenuItem
                        {
                            Text = "TIAA",
                            Icon = SvgIcon.Table.ToString(), //20250223_博士
                            Url = "https://www.tiaa.org/public",/*"Template/QueryA"*/
                            Disabled = false
                        },
                        new MenuItem
                        {
                            Text = "QueryA",
                            Icon = SvgIcon.Table.ToString(), //20250223_博士
                            Url = "http://192.168.1.50:8080/nibox/default_check.htm",/*"Template/QueryA"*/
                            Disabled = false
                        },
                         new MenuItem
                        {
                            Text = "QueryBHref",
                            Icon = SvgIcon.Table.ToString(), //20250223_博士
                            Href = "http://192.168.1.50:8080/nibox/OneBank/share-s.jsp",/*"Template/QueryA"*/
                            Disabled = false
                        },
                        new MenuItem
                        {
                            Text = "CRUD0inline",
                            Icon = SvgIcon.Table.ToString(), //20250223_博士
                            Url = "/Template/CRUD0inline",/*"Template/QueryA"*/
                            Disabled = false
                        },
                         new MenuItem
                        {
                            Text = "QueryB",
                            Icon = SvgIcon.Table.ToString(), //20250223_博士
                            Url = "http://192.168.1.50:8080/nibox/OneBank/share-s.jsp",/*"Template/QueryA"*/
                            Disabled = false
                        },

                        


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
					},
                    HasChildren=true
                },
                new MenuItem() { //20240812_David
                    Separator = true
                },
                new MenuItem() { //20240812_David
                    Separator = true
                },
                new MenuItem
                {
                    Text = "提回",   //checkMenuDown.jsp
                    Icon = SvgIcon.Menu.ToString(),
                    Items = new List<MenuItem>() {
                        new MenuItem
                        {
                            Text = "中心主管",
                            Icon = SvgIcon.Menu.ToString(),
                            //Url = "reportQueryLogin",
                            //Disabled = false
                            Items = new List<MenuItem>() {
                                new MenuItem
                                {
                                    Text = "作業管理",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>() {
                                        new MenuItem
                                        {
                                            Text = "前置作業設定",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/PreJobSetting",//"OneBank/c-checks4.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "作業流程監控", //"WorkProcessMonitoring"
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/OperationProcessEnquery",//"OneBank/c-check6.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "抽查票據功能",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/SpotCheckBillFunction", //"??check_errorcode_menu.jsp",
                                            Disabled = false
                                        },  new MenuItem
                                        {
                                            Text = "提回票據業務抽查紀錄表",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/NiboxBillSpotCheckRecord", //"??check_errorcode_menu.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "訊息文字維護",
                                            Disabled = false,
                                            Icon = SvgIcon.Menu.ToString(),
                                            Items = new List<MenuItem>() {
                                                new MenuItem
                                                {
                                                    Text = "退票理由維護",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/RefundBillReasonMaint",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "不退票理由維護",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/UnRefundBillReasonMaint",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "未扣帳代號維護",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/UndeductedCodeMainte",//"???",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "提示行代碼名稱維護",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BrunchNameMaint",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "管轄法院登錄維護",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/CourtLoginMaint",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "票據喪失報表維護",
                                                    Icon = SvgIcon.Menu.ToString(),
                                                    Disabled = false,
                                                    Items = new List<MenuItem>() {
                                                        new MenuItem
                                                        {
                                                            Text = "整批喪失票據表單資料維護",
                                                            Url = "",//"check_do349c.jsp",
                                                            Disabled = false
                                                        },
                                                        new MenuItem
                                                        {
                                                            Text = "掛失止付通知書",
                                                            Url = "",//"check_do349c.jsp",
                                                            Disabled = false
                                                        },
                                                        new MenuItem
                                                        {
                                                            Text = "遺失票據申報書",
                                                            Url = "",//"check_do349c.jsp",
                                                            Disabled = false
                                                        },
                                                        new MenuItem
                                                        {
                                                            Text = "民事聲請除權判決狀",
                                                            Url = "",//"check_do349c.jsp",
                                                            Disabled = false
                                                        },
                                                    },
                                                    HasChildren=true
                                                },
                                            },
                                            HasChildren=true
                                        },
                                        new MenuItem
                                        {
                                            Text = "預審票據",
                                            Icon = SvgIcon.Menu.ToString(),
                                            //Url = "OneBank/c-check20.jsp",
                                            Disabled = false,  //預交票據審核明細表
                                            Items = new List<MenuItem>() {
                                                new MenuItem
                                                {
                                                    Text = "預審票據紀錄",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/PreApprovalBillRecord",//"check_do349c.jsp",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    // allow delete
                                                    Text = "預交票據審核明細表",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/AdvanceBillAuditorSchedule",//"check_do349c.jsp",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "行員代號管理",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/UserBranchInfoManage",//"check_do349c.jsp",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "分行別預審人員登錄",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BranchPreAuditorRecord",//"check_do349c.jsp",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "分行別預審人員維護(InLine)",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BranchPreAuditorMaint",//"check_do349c.jsp",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "分行別預審人員維護(InCell)",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BranchPreAuditorMaintInCell",//"check_do349c.jsp",
                                                    Disabled = false
                                                },
                                            },
                                            HasChildren=true
                                        },
                                        new MenuItem
                                        {
                                            Text = "主管上傳扣款",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/SupervisorUploadDebit",//"check_do349c.jsp",
                                            Disabled = false
                                        },

                                        new MenuItem
                                        {
                                            Text = "扣帳資料比對", //(V) => By David(20250516)
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/CheckMrdfData", //"check_DoChkErdMrdf.jsp?title=%A6%A9%B1b%B8%EA%AE%C6%A4%F1%B9%EF", //=> CheckMrdfDataController.cs
                                            Disabled = false
                                        },

                                        new MenuItem
                                        {
                                            Text = "轉置保留資料",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/MoveReserveData", //"check_DoMoveReserve.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "回復保留資料",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/RestoreReserveData",//"check_DoRestoreReserve.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "變更帳務日期",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/EditAccountingDate", //"DoTranDate.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "核印異常名單維護",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/AbnormalList", //"check_blacks.jsp?title=%AE%D6%A6L%B2%A7%B1`%A6W%B3%E6%BA%FB%C5@",
                                            Disabled = false
                                        },
                                         new MenuItem
                                        {
                                            Text = "核印異常名單查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/AbnormalListQuery", //"check_blacks.jsp?title=%AE%D6%A6L%B2%A7%B1`%A6W%B3%E6%BA%FB%C5@",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "歷史備份查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/HistoryBackupEnquiry", //"SReport.jsp?title=%B3%C6%A5%F7%ACd%B8%DF",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "前置處理監控",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/PreTreatmentEnquiry",//"check_copy_monitor.jsp",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "覆核放行",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>()
                                    {
                                        new MenuItem
                                        {
                                            Text = "票據覆核放行",
                                            Icon = SvgIcon.Menu.ToString(),
                                            //Url = "check_local_status_chno2.jsp",
                                            Disabled = false,
                                            Items = new List<MenuItem>(){
                                                  new MenuItem
                                                  {
                                                        Text = "不退票票據",
                                                        Url = "",
                                                        Disabled = false
                                                  },
                                                  new MenuItem
                                                  {
                                                        Text = "退票票據",
                                                        Url = "",
                                                        Disabled = false
                                                  },
                                                  new MenuItem
                                                  {
                                                        Text = "MICR金額更正票據",
                                                        Url = "",
                                                        Disabled = false
                                                  },
                                                  new MenuItem
                                                  {
                                                        Text = "二,三類強制退票票據",
                                                        Url = "",
                                                        Disabled = false
                                                  },
                                                  new MenuItem
                                                  {
                                                        Text = "七,八類強制退票票據(喪失票據)",
                                                        Url = "",
                                                        Disabled = false
                                                  },
                                            },
                                            HasChildren=true
                                        },
                                        new MenuItem
                                        {
                                            Text = "業務通訊放行",
                                            Icon = SvgIcon.Menu.ToString(),
                                            //Url = "check_display_menu.htm",
                                            Items = new List<MenuItem>(){
                                                new MenuItem
                                                {
                                                    Text = "跑馬燈維護",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/RunningLightOperation",//"OneBank/shareA-s.jsp",
                                                    Disabled = false
                                                },
                                                 new MenuItem
                                                {
                                                    Text = "中心通知分行維護",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/CenterNotifiesBranchMaint",//"OneBank/shareA-s.jsp",
                                                    Disabled = false
                                                },
                                            },
                                            HasChildren=true,
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "成本分攤覆核",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/CostShareReview",//"OneBank/shareA-s.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "印鑑整批核可",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/EntireSealApprove",//"OneBank/c-check1.jsp",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "更正交易",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>()
                                    {
                                        new MenuItem
                                        {
                                            Text = "例外登打更正",
                                            Url = "ldap_dao/select.jsp?iMode=0&amp;iMode2=0",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "取消兌付",
                                            Url = "OneBank/c-check2.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "取消退票",
                                            Url = "OneBank/c-check3.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "預審核退",
                                            Url = "ldap_dao/select.jsp?iMode=0&amp;iMode2=1",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "查詢交易",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>()
                                    {
                                        //new MenuItem  //當日退票列表 分行退票集計表 退票理由集計表 退票異常資料表
                                        //{
                                        //    Text = "退票統計查詢",
                                        //    Url = "OneBank/ListNo.jsp",
                                        //    Disabled = false
                                        //},
                                        new MenuItem  //當日退票列表 分行退票集計表 退票理由集計表 退票異常資料表
                                        {
                                            Text = "退票統計查詢",
                                            Icon = SvgIcon.Menu.ToString(),
                                            Disabled = false,
                                            Items = new List<MenuItem>()
                                            {
                                                new MenuItem
                                                {
                                                    Text = "當日退票列表",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/RefundStatisticEnquiry",//"OneBank/JRQfile3-s.jsp",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "分行退票集計表",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BranchRefundStatistical",//"OneBank/JRQfile3-s.jsp",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "退票理由集計表",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/RefundReasonStatistical",//"OneBank/JRQfile3-s.jsp",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "退票異常資料表",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/RefundException",//"OneBank/JRQfile3-s.jsp",
                                                    Disabled = false
                                                },
                                            },
                                            HasChildren=true
                                        },
                                        new MenuItem
                                        {
                                            Text = "票據資料查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BillInfoEnquiryEx", //"/Inbound/BillInfoEnquiry",//"OneBank/JRQfile3-s.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "剔退印鑑統計",
                                            Url = "OneBank/Month2-s.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem  // 月報表  日總量報表 媒體扣帳檔變更紀錄 印鑑未完成比例
                                        {
                                            Text = "月報表",
                                            Icon = SvgIcon.Menu.ToString(),
                                            //Url = "OneBank/Month2-s.jsp",
                                            Disabled = false,
                                            Items = new List<MenuItem>()
                                            {
                                                new MenuItem
                                                {
                                                    Text = "月報表",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BCPQueryMonthSheet1",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "日總量報表",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BCPQueryMonthSheet2",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "媒體扣帳檔變更紀錄",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BCPQueryMonthSheet3",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "印鑑未完成比例",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BCPQueryMonthSheet4",
                                                    Disabled = false
                                                },

                                            },
                                            HasChildren=true
                                        },
                                        new MenuItem
                                        {
                                            Text = "2540未扣帳查詢",
                                            Url = "Do2540.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "大額查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/LargeQREnquiry", //"LargeQR.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "當日印鑑剔退查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQuerySealReject",//"OneBank/ListSealReject.jsp",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "分行作業監控",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>()
                                    {
                                        new MenuItem
                                        {
                                            Text = "分行票據確認",
                                            Url = "check_local_status_branch1.jsp?viewType=2",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "分行覆核放行",
                                            Url = "check_local_status_branch2.jsp?viewType=2",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "日終作業",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>()
                                    {
                                        new MenuItem
                                        {
                                            Text = "日終作業確認",
                                            Url = "OneBank/c-check8.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "日終報表更新",
                                            Url = "check_dodayendreport.jsp",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                            },
                            HasChildren=true
                        },
                        new MenuItem
                        {
                            Text = "中心經辦",
                            Icon = SvgIcon.Menu.ToString(),
                            //Url = "reportQueryLogin",
                            //Disabled = false
                            Items = new List<MenuItem>() {
                                new MenuItem
                                {
                                    Text = "作業管理",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>() {
                                        new MenuItem
                                        {
                                            Text = "作業流程監控",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/OperationProcessEnqueryAgent",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "業務通訊登打",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/DisplayMessage",//"check_displaymessagek.jsp",
                                            Disabled = false
                                        },
                                         new MenuItem
                                        {
                                            Text = "成本分攤維護",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BillCostApportionMaintain",//"http://192.168.1.50:8080/nibox/OneBank/share-s.jsp",//"OneBank/share-s.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "核印異常名單維護",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/AbnormalList", //"http://192.168.1.50:8080/nibox/check_blacks.jsp?title=核印異常名單維護",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "歷史備份查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/HistoryBackupEnquiry",//"SReport.jsp?title=備份查詢",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "前置處理監控",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/PreTreatmentEnquiry",//"check_copy_monitor.jsp",
                                            Disabled = false
                                        },

                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "票據審核",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>()
                                    {
                                        new MenuItem
                                        {
                                            Text = "提回資料補登",
                                            Url = "checkhorkeyin_h_db.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "多項要件審核",
                                            Url = "checkcheckexam_h.htm",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "單項要件審核",
                                            Url = "checkcheckexam_v.htm",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "審核暫存區",
                                            Url = "checkcheckexam_tmp.htm",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "印鑑核對",
                                            Url = "checksealverifymain.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "大額印鑑核對",
                                            Url = "checksealverify_bigamountmain.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "印鑑整批核可",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/SealBatchApprove2",//"OneBank/c-check16.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "預審核退",
                                            Url = "ldap_dao/select.jsp?iMode=0&iMode2=1",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "更正交易",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>()
                                    {
                                        new MenuItem
                                        {
                                            Text = "例外登打更正",
                                            Url = "ldap_dao/select.jsp?iMode=0&iMode2=2",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "MICR金額更正",
                                            Url = "checkhorkeyin_h_9192_db.jsp",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "查詢交易",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>()
                                    {
                                        new MenuItem
                                        {
                                            Text = "票據資料查詢",
                                            Url = "OneBank/JRQfile3-s.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "當日提回查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/SameDayRetrieveEnquiry", //"OneBank/c-check12.jsp",
                                            Disabled = false
                                        },
                                        //new MenuItem
                                        //{
                                        //    Text = "當日退票查詢",
                                        //    Url = "OneBank/c-check11.jsp",
                                        //    Disabled = false
                                        //},
                                        //new MenuItem
                                        //{
                                        //    Text = "退票資料查詢",
                                        //    Url = "/InBound/BCPQueryRejectBillInfo11", //"OneBank/c-check11.jsp",
                                        //    Disabled = false
                                        //},

                                        new MenuItem
                                        {
                                            Text = "退票資料查詢",
                                            Icon = SvgIcon.Menu.ToString(),
                                            //Url = "OneBank/c-check11.jsp",
                                            Disabled = false,
                                            Items = new List<MenuItem>(){
                                                new MenuItem
                                                {
                                                    Text = "當日退票票據/外埠票據",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    ///InBound/BCPQueryRejectBill1
                                                    //Url = "/InBound/BCPQueryRejectBillInfo11", //"OneBank/c-check11.jsp",
                                                    Url = "/InBound/BCPQueryRejectBill1",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "歷史退票票據",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BCPQueryRejectBillInfoBK1",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "當日退票提示行查詢",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    ///InBound/BCPQueryRejectBill2
                                                    //Url = "/InBound/BCPQueryRejectBillInfo2",
                                                    Url = "/InBound/BCPQueryRejectBill2",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "理由單使用狀況查詢",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BCPQueryRejectBillInfo3",
                                                    Disabled = false
                                                },
                                            },
                                            HasChildren=true
                                        },

                                        new MenuItem
                                        {
                                            Text = "切結書查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQueryPledgeSheet1", //"OneBank/c-check17.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "切結書影像建檔查詢1",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQueryPledgeSheet3", //"OneBank/c-check17.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "切結書影像建檔查詢2",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQueryPledgeSheet4", //"OneBank/c-check17.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "未收回其他文件查詢",
                                            Url = "OneBank/c-Tio2.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "重提票查詢",
                                            Url = "OneBank/c-check26.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "剔退印鑑查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQuerySealReject3",//"OneBank/SerrorA-s.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "交易異常查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/AbnormalTransactionEnquiry",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "2540未扣帳查詢",
                                            Url = "Do2540.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "各類報表登打",
                                            Url = "OneBank/ReportKeyin.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "各類報表列印",
                                            Url = "OneBank/PrintReport.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "報表內容維護",
                                            Url = "OneBank/ReportKeyin.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "票據喪失報表",
                                            Url = "OneBank/ReportSearch.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "大額查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/LargeQREnquiry", //"LargeQR.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "臨櫃退票查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQueryRejectBill1",//"OneBank/ztlog4-s.jsp",
                                            Disabled = false
                                        },

                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "分行作業監控",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>()
                                    {
                                        new MenuItem
                                        {
                                            Text = "分行票據確認",
                                            Url = "check_local_status_branch1.jsp?viewType=2",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "分行覆核放行",
                                            Url = "check_local_status_branch2.jsp?viewType=2",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "退票作業",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>()
                                    {
                                        new MenuItem
                                        {
                                            Text = "退票資料補登",
                                            Url = "checkhorkeyin_h_reject_db.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "理由單列印",
                                            Url = "check_local_status_unlockreject.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "場外退票查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQueryRejectBill2",//"OneBank/c-check10-1.jsp",
                                            Disabled = false
                                        },
                                          new MenuItem
                                        {
                                            Text = "退票檔上下傳",
                                            Url = "rejectFileUpDownload.htm",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "臨櫃退票",
                                            Url = "rejectontime.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "票據喪失臨櫃退票",
                                            Url = "lostrejectontime.jsp",
                                            Disabled = false
                                        },
                                         new MenuItem
                                        {
                                            Text = "OneBank/DumpRegionReject.jsp",
                                            Url = "check_local_status_unlockreject.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "退票信封列印",
                                            Url = "OneBank/DumpRejectLetter.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "重印理由單",
                                            Url = "/InBound/ReasonSheetReprint",// "OneBank/c-check22-1.jsp",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "影像建檔作業",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>()
                                    {
                                        new MenuItem
                                        {
                                            Text = "切結書補建檔",
                                            Url = "OneBank/c-sealU.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "其他文件建檔",
                                            Url = "OneBank/c-sealU-Doc.jsp",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "打包作業",
                                    Items = new List<MenuItem>()
                                    {
                                        new MenuItem
                                        {
                                            Text = "傳票封面列印",
                                            Url = "OneBank/c-check23.jsp",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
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
                                new MenuItem
                                {
                                    Text = "其他交易",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>()
                                    {
                                        new MenuItem
                                        {
                                            Text = "票據影像校正",
                                            Url = "SET_XY.jsp",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                            },
                            HasChildren=true
                        },
                        new MenuItem
                        {
                            Text = "中心授權主管",
                            Icon = SvgIcon.Menu.ToString(),
                            Items = new List<MenuItem>()
                            {

                                new MenuItem
                                {
                                    Text = "工作量月報",
                                    Url = "OneBank/Work-month-s.jsp",
                                    Disabled = false
                                },
                                new MenuItem
                                {
                                    Text = "工作量查詢",
                                    Url = "OneBank/working.jsp",
                                    Disabled = false
                                },
                                new MenuItem
                                {
                                    Text = "歷史工作量查詢",
                                    Icon = SvgIcon.Data.ToString(),
                                    Url = "/InBound/BCPQueryWorkLoading2",//"OneBank/Work-month-s.jsp",
                                    Disabled = false
                                },
                                new MenuItem
                                {
                                    Text = "當日工作量查詢",
                                    Icon = SvgIcon.Data.ToString(),
                                    Url = "/InBound/BCPQueryWorkLoading1",//"OneBank/working.jsp",
                                    Disabled = false
                                },
                                new MenuItem
                                {
                                    Text = "組別維護",
                                    Icon = SvgIcon.Data.ToString(),
                                    Url = "/InBound/BankGroup",//"check_bankgroup.jsp",
                                    Disabled = false
                                },
                                //new MenuItem
                                //{
                                //    Text = "登打人員鍵檔",
                                //    Url = "check_usermanager_menu.jsp.jsp",
                                //    Disabled = false
                                //},
                                new MenuItem
                                {
                                    Text = "系統設定",
                                    Icon = SvgIcon.Data.ToString(),
                                    Url = "/InBound/PreJobSetting2",//"OneBank/c-checks4-2.jsp",
                                    Disabled = false
                                },
                                new MenuItem
                                {
                                    Text = "單位主管密碼變更",
                                    Url = "changepass.jsp?userID_Check=<%=userID_Check%",
                                    Disabled = false
                                },
                                 new MenuItem
                                {
                                    Text = "登打作業",
                                    Icon = SvgIcon.Menu.ToString(),
                                    //Url = "JavaScript:ShowMainMenu(6)",
                                    Items = new List<MenuItem>()
                                    {
                                           new MenuItem
                                            {
                                                Text = "資料登打",
                                                Url = "checkhorkeyin_h_db.jsp",
                                                Disabled = true
                                            },
                                           new MenuItem
                                            {
                                                Text = "登打更正",
                                                Url = "ldap_dao/select3.jsp",
                                                Disabled = true
                                            },
                                    },
                                    Disabled = true,
                                    HasChildren=true
                                },

                            },
                            HasChildren=true
                        },
                        new MenuItem
                        {
                            Text = "分行主管",
                            Icon = SvgIcon.Menu.ToString(),
                            Items = new List<MenuItem>() {
                                new MenuItem
                                {
                                    Text = "日常作業",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>(){
                                        //new MenuItem
                                        //{
                                        //    Text = "覆核放行",
                                        //    Url = "check_local_status_branch2.jsp",
                                        //    Disabled = false
                                        //},
                                        new MenuItem
                                        {
                                            Text = "覆核放行",
                                            Icon = SvgIcon.Menu.ToString(),
                                            Items = new List<MenuItem>()
                                            {
                                                new MenuItem
                                                {
                                                    Text = "不退票票據",
                                                    Url = "",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "退票票據",
                                                    Url = "",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "取消退票票據",
                                                    Url = "",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "取消兌付票據",
                                                    Url = "",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "承兌匯票(不退票票據)",
                                                    Url = "",
                                                    Disabled = false
                                                },
                                                 new MenuItem
                                                {
                                                    Text = "承兌匯票(退票票據)",
                                                    Url = "",
                                                    Disabled = false
                                                },
                                            },
                                            HasChildren=true
                                        },
                                        new MenuItem  //當日退票票據/外埠票據 歷史退票票據 當日退票提示行查詢 理由單使用狀況查詢
                                        {
                                            Text = "提回票據查詢",
                                            Url = "check_local_status_ck05.jsp",
                                            Disabled = false,

                                        },
                                        new MenuItem
                                        {
                                            Text = "交易異常查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/AbnormalTransactionEnquiry",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "日終結帳",
                                            Url = "OneBank/d-check3.jsp",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "查詢交易",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>(){
                                        new MenuItem
                                        {
                                            Text = "票據資料查詢",
                                            Url = "OneBank/JRQfile2-s.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "當日提回查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/SameDayRetrieveEnquiry", //"OneBank/c-check12.jsp",
                                            Disabled = false
                                        },

                                        new MenuItem
                                        {
                                            Text = "退票資料查詢",
                                            Icon = SvgIcon.Menu.ToString(),
                                            //Url = "OneBank/c-check11.jsp",
                                            Disabled = false,
                                            Items = new List<MenuItem>(){
                                                new MenuItem
                                                {
                                                    Text = "當日退票票據/外埠票據",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    ///InBound/BCPQueryRejectBill1
                                                    //Url = "/InBound/BCPQueryRejectBillInfo11", //"OneBank/c-check11.jsp",
                                                    Url = "/InBound/BCPQueryRejectBill1",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "歷史退票票據",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BCPQueryRejectBillInfoBK1",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "當日退票提示行查詢",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    ///InBound/BCPQueryRejectBill2
                                                    //Url = "/InBound/BCPQueryRejectBillInfo2",
                                                    Url = "/InBound/BCPQueryRejectBill2",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "理由單使用狀況查詢",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BCPQueryRejectBillInfo3",
                                                    Disabled = false
                                                },
                                            },
                                            HasChildren=true
                                        },
                                        new MenuItem
                                        {
                                            Text = "切結書查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQueryPledgeSheet2", //"OneBank/c-check17B.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "重提票查詢",
                                            Url = "OneBank/c-check26.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "剔退印鑑查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQuerySealReject2",//"OneBank/Serror-s.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "當日提回查詢",
                                            Url = "OneBank/c-check11.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "臨櫃退票查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQueryRejectBill1",//"OneBank/ztlog4-s.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "大額查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/LargeQREnquiry", //"LargeQR.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "託收虛帳號查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/FakeBankAccountEnquiry", //"LargeQR.jsp",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "其他交易",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>(){
                                        new MenuItem
                                        {
                                            Text = "票據影像校正",
                                            Url = "SET_XY.jsp",
                                            Disabled = false
                                        },

                                    },
                                    HasChildren=true
                                }
                            },
                            HasChildren=true
                        },
                        new MenuItem
                        {
                            Text = "分行經辦",
                            Icon = SvgIcon.Menu.ToString(),
                            Items = new List<MenuItem>() {
                                new MenuItem
                                {
                                    Text = "日常作業",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>(){
                                        new MenuItem
                                        {
                                            Text = "核退票據確認",
                                            Url = "check_local_status_branch1.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "提回票據查詢",
                                            Url = "check_local_status_ck05.jsp",
                                            Disabled = false
                                        },
                                         new MenuItem
                                        {
                                            Text = "臨櫃退票",
                                            Url = "rejectontime.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "票據喪失臨櫃退票",
                                            Url = "lostrejectontime.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "日終結帳",
                                            Url = "OneBank/d-check3.jsp",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "查詢交易",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>(){
                                        new MenuItem
                                        {
                                            Text = "票據資料查詢",
                                            Url = "OneBank/JRQfile2-s.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "當日提回查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/SameDayRetrieveEnquiry", //"OneBank/c-check12.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "退票資料查詢",
                                            Icon = SvgIcon.Menu.ToString(),
                                            //Url = "OneBank/c-check11.jsp",
                                            Disabled = false,
                                            Items = new List<MenuItem>(){
                                                new MenuItem
                                                {
                                                    Text = "當日退票票據/外埠票據",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    ///InBound/BCPQueryRejectBill1
                                                    //Url = "/InBound/BCPQueryRejectBillInfo11", //"OneBank/c-check11.jsp",
                                                    Url = "/InBound/BCPQueryRejectBill1",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "歷史退票票據",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BCPQueryRejectBillInfoBK1",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "當日退票提示行查詢",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    ///InBound/BCPQueryRejectBill2
                                                    //Url = "/InBound/BCPQueryRejectBillInfo2",
                                                    Url = "/InBound/BCPQueryRejectBill2",
                                                    Disabled = false
                                                },
                                                new MenuItem
                                                {
                                                    Text = "理由單使用狀況查詢",
                                                    Icon = SvgIcon.Data.ToString(),
                                                    Url = "/InBound/BCPQueryRejectBillInfo3",
                                                    Disabled = false
                                                },
                                            },
                                            HasChildren=true
                                        },
                                        new MenuItem
                                        {
                                            Text = "切結書查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQueryPledgeSheet2", //"OneBank/c-check17B.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "重提票查詢",
                                            Url = "OneBank/c-check26.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "剔退印鑑查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQuerySealReject2",//"OneBank/Serror-s.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "臨櫃退票查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQueryRejectBill1",//"OneBank/ztlog4-s.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "大額查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/LargeQREnquiry",//"LargeQR.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "託收虛帳號查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/FakeBankAccountEnquiry", //"LargeQR.jsp",
                                            Disabled = false
                                        },
                                    },
                                    HasChildren=true
                                },
                                new MenuItem
                                {
                                    Text = "其他交易",
                                    Icon = SvgIcon.Menu.ToString(),
                                    Items = new List<MenuItem>(){
                                        new MenuItem
                                        {
                                            Text = "票據影像校正",
                                            Url = "SET_XY.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "臨櫃退票掃描程式安裝",
                                            Url = "ScanImg.zip",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "臨櫃退票掃描程式安裝(Panini)",
                                            Url = "Panini.zip",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "臨櫃退票掃描程式安裝(SmartSource)",
                                            Url = "SmartSource.zip",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "更正提回票據扣帳資料申請書",
                                            Url = "doc/doc1.doc",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "交換單位補辦退票書面通知單",
                                            Url = "doc/doc2.doc",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "分行取消切結書申請書",
                                            Url = "doc/doc3.doc",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "分行新增切結書申請書",
                                            Url = "doc/doc4.doc",
                                            Disabled = false
                                        },
                                      },
                                    HasChildren=true
                                }
                            },
                            HasChildren=true
                        },
                        new MenuItem
                        {
                            Text = "代中心分行",
                            Icon = SvgIcon.Menu.ToString(),
                            Items = new List<MenuItem>() {
                                        new MenuItem
                                        {
                                            Text = "掃描監控",
                                            Url = "OneBank/c-check6-all.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "理由單列印",
                                            Url = "check_local_status_unlockreject.jsp",
                                            Disabled = false
                                        },
                                         new MenuItem
                                        {
                                            Text = "重印理由單",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/ReasonSheetReprint",//"OneBank/c-check22.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "承兌匯票建檔",
                                            Url = "SealUpdateExKey2.jsp?OperationType=0",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "切結書查詢",
                                            Icon = SvgIcon.Data.ToString(),
                                            Url = "/InBound/BCPQueryPledgeSheet1",//"OneBank/c-check17.jsp",
                                            Disabled = false
                                        },
                                        new MenuItem
                                        {
                                            Text = "切結書補建檔",
                                            Url = "OneBank/c-sealU.jsp",
                                            Disabled = false
                                        },
                            },
                            HasChildren=true
                        },
                        new MenuItem
                        {
                            Text = "洗錢防制中心",
                            Icon = SvgIcon.Menu.ToString(),
                            Items = new List<MenuItem>() {
                               new MenuItem
                                        {
                                            Text = "票據資料查詢",
                                            Url = "OneBank/JRQfile3-s.jsp",
                                            Disabled = false
                                        },
                            },
                            HasChildren=true
                        }
                    },
                    HasChildren=true
                }
            };


            return MenuItems;
        }

        [HttpGet]
        public List<Tuple<string, string>> GetMenuItemDetail(string menuID, CancellationToken ct = default) //20240812_David
        {
            List<MenuItem> items = GetMenu(menuID);
            List<Tuple<string, string>> tuples = GetMenuItemDetail(items, "");


            return tuples;
        }
        private List<Tuple<string, string>> GetMenuItemDetail(List<MenuItem> items, string strParent = "")
        {
            List<Tuple<string, string>> tuples = new();


			if (items != null)
            {
                foreach (MenuItem item in items)
                {
                    string strP = strParent == "" ? item.Text : strParent + "." + item.Text;
					//----------
                    Tuple<string, string> detail = new Tuple<string, string>(strP, item.Url);


                    tuples.Add(detail);

					if (item.Items != null)
					{
						foreach (MenuItem one in item.Items)
						{
							string strP1 = strP == "" ? one.Text : strP + "." + one.Text;
							//----------
							Tuple<string, string> detail1 = new Tuple<string, string>(strP1, one.Url);


							tuples.Add(detail1);
							//----------//----------//----------//----------//----------//
							var list = GetMenuItemDetail(one.Items, strP1);


							tuples.AddRange(list);
						}
					}
                }
            }


            return tuples;
        }
        #endregion menu, n%avigation based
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
    //public class MenuItem(int Id, string Text, bool HasChildren, string Icon, string Url, bool Disabled, bool Expanded, bool Separator, string CssClass, string Href, Dictionary<string, object> HtmlAttributes, List<MenuItem> Items);
    /// <summary>
    /// 定義選單項目的結構
    /// </summary>
    public class MenuItem
    {
        /// <summary>
        /// 選單項目的 ID
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 選單顯示的文字
        /// </summary>
        public string Text { get; set; }

        /// <summary>
        /// 是否有子選單
        /// </summary>
        public bool HasChildren { get; set; }

        /// <summary>
        /// 選單圖示
        /// </summary>
        public string Icon { get; set; }

        /// <summary>
        /// 導向的 URL
        /// </summary>
        public string Url { get; set; }

        /// <summary>
        /// 是否禁用此選單項目
        /// </summary>
        public bool Disabled { get; set; }

        /// <summary>
        /// 是否展開此選單
        /// </summary>
        public bool Expanded { get; set; }

        /// <summary>
        /// 是否顯示分隔線
        /// </summary>
        public bool Separator { get; set; }

        /// <summary>
        /// 自訂 CSS 樣式
        /// </summary>
        public string CssClass { get; set; }


        public string Href { get; set; }

        /// <summary>
        /// 其他 HTML 屬性
        /// </summary>
        public Dictionary<string, object> HtmlAttributes { get; set; }

        /// <summary>
        /// 子選單項目
        /// </summary>
        public List<MenuItem> Items { get; set; }
    }

}
