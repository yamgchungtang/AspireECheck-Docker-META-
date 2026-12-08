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
using NIAdminV1.PageController;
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
        public async Task<HashSet<Tuple<string,string>>> GetActionData(string caseID, string ActionName)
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
        public async Task<HashSet<Tuple<string, string>>> GetUserData(string caseID, string ActionName)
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
		public async Task<Result_Model> PostActionData([FromBody] HashSet<Tuple<string, string>> inData, string caseID, string ActionName)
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
		public async Task<Result_Model> ActionComplete(string caseID, string ActionName)
		{
			Result_Model result = new();
            HashSet<Tuple<string, string>> v = await GetActionData(caseID, ActionName);

            result =await PostActionData(v, caseID, ActionName);
            return result;
		}
		/// <summary>
		/// 
		/// </summary>
		/// <param name="UserID">通常是Web應用程序的id</param>
		/// <param name="ActionName">通常這是網頁的 id 或標籤</param>
		/// <returns></returns>
		[HttpGet]
		public async Task<Result_Model> ActionSuspend(string caseID, string ActionName)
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
		public async Task<Result_Model> ActionResume(string caseID, string ActionName)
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


		#region Using domain knowledge

		/// <summary>
		/// 將組合框項目的數據發送回客戶端
		/// </summary>
		/// <param name="ActionName">通常這是網頁的 id 或標籤</param>
		/// <param name="UserID">通常是Web應用程序的id</param>
		/// <param name="ComboID">id 代表一個 html 元素</param>
		/// <returns></returns>
		[HttpGet]
		public async Task<List<ComboboxData>> GetComboboxData(string caseID, string ActionName, string ComboID)
		{
			List<ComboboxData> result = new();

			return result;
		}
		/// <summary>
		/// 更新項目的緩存數據
		/// </summary>
		/// <param name="ActionName"></param>
		/// <param name="UserID">通常是Web應用程序的id</param>
		/// <param name="ComboID">id 代表一個 html 元素</param>
		/// <param name="Value">id 代表一個 html 元素</param>
		/// <returns></returns>
		[HttpGet]
		public async Task<Result_Model> UpdateCachePerItem(string caseID, string ActionName, string ComboID, string Value)
		{
			//  1.Read data from cache 
			//  2.key : "AccountOpenCheck" + "" + UserID
			//  3.decode Radix64 string if needed
			//  4.update json string with ComboID tag
			Result_Model result = new();
			var field = ActionName + "_" + caseID;

			var retJString = _Redis.HashGet("BCPocCacheAction", field);

			JObject jObject = Newtonsoft.Json.JsonConvert.DeserializeObject(retJString) as JObject;
			// Update a string value:
			var jToken = jObject.SelectToken(ComboID);
			if (jToken != null)
			{
				jToken.Replace(Value);


			}
			else
			{
				result.errorCode = "1";
				result.message = "BCPocCache SelectToken error";
			}

            bool re = _Redis.HashSet("BCPocCacheAction", field, jObject.ToString());
            return result;
		}

		/// <summary>
		/// 更新許多項目的緩存數據
		/// </summary>
		/// <param name="InData">輸入數據</param>
		/// <returns></returns>
		[HttpPost]
		public async Task<Result_Model> UpdateCacheForItems(string caseID, string ActionName, [FromBody] HashSet<Tuple<string, string>> InData)
		{
			Result_Model result = new();
            var field = ActionName + "_" + caseID;
            var retJString = _Redis.HashGet("BCPocCacheAction", field);

            JObject jObject = Newtonsoft.Json.JsonConvert.DeserializeObject(retJString) as JObject;
            foreach (var item in InData)
			{
				//var field = item.ActionName + "_" + item.UserID;
				//var retJString = _Redis.HashGet("BCPocCache", field);

							// Update a string value:
				var jToken = jObject.SelectToken(item.Item1);

				if (jToken != null)
				{
					jToken.Replace(item.Item2);
				}
				else
				{
					result.errorCode = "1";
					result.message = "BCPocCache SelectToken error_" + field + "_" + item.Item1;
                    return result;
                }
            }
            bool re = _Redis.HashSet("BCPocCacheAction", field, jObject.ToString());
            return result;
		}

		/// <summary>
		/// 某些項目發生更改時跳轉到其他操作
		/// </summary>
		/// <param name="ActionName">通常這是網頁的 id 或標籤</param>
		/// <param name="UserID">通常是Web應用程序的id</param>
		/// <param name="ComboID">id 代表一個 html 元素</param>
		/// <param name="Value">用於某種比較目的的值</param>
		/// <returns></returns>
		[HttpGet]
		public async Task<Result_Model> JumpToPerItem(string caseID, string ActionName, string? ComboID, string? Value)
		{
			Result_Model result = new();
			result.errorCode = "0";

            var field = ActionName + "_" + caseID;

            var query = await _context.GenericDecisions.Where(e => e.ActionURL == ActionName && e.Format == "JumpTo").ToListAsync();
            if(query.Count > 0)
			{
				var decision = query[0];
				var userData = await GetUserData(caseID, ActionName);

                ResolvedDecision rd = new ResolvedDecision();
                bool ret = rd.Get(decision, userData);
				if (ret)
				{
					result.message = rd.paramArray[0];

                }
				else
				{
                    result.errorCode = "1";
                    result.message = "Error";
                }
            }
			return result;
		}
		/// <summary>
		/// 修改某些項目後修改項目
		/// </summary>
		/// <param name="ActionName">通常這是網頁的 id 或標籤</param>
		/// <param name="UserID">通常是Web應用程序的id></param>
		/// <param name="ComboID">id 代表一個 html 元素</param>
		/// <param name="Value">用於某種比較目的的值</param>
		/// <returns></returns>
		[HttpGet]
		public async Task<List<ItemRefreashData>> ToDoPerItem(string caseID, string ActionName, string ComboID, string Value)
		{
			//  1.Read data from cache 
			//  2.key : "AccountOpenCheck" + "" + UserID
			//  3.decode Radix64 string if needed
			//  4.using Json and input data to determine the JumpTo actdion

			List<ItemRefreashData> result = new();

            var field = ActionName + "_" + caseID;

            var query = await _context.GenericDecisions.Where(e => e.ActionURL == ActionName && e.Format == "JumpTo").ToListAsync();
			if (query.Count > 0)
			{
				var decision = query[0];
				var userData = await GetUserData(caseID, ActionName);

				ResolvedDecision rd = new ResolvedDecision();
				bool ret = rd.Get(decision, userData);
				if (ret)
				{
					result = rd.ListRefreashData;
				}
			}
			return result;
		}
        /// <summary>string caseID, string ActionName,
        /// 驗證項目值
        /// </summary>
        /// <param name="ActionName">通常這是網頁的 id 或標籤</param>
        /// <param name="UserID">通常是Web應用程序的id</param>
        /// <param name="ComboID">id 代表一個 html 元素</param>
        /// <param name="Value">用於某種比較目的的值</param>
        /// <returns></returns>
        [HttpGet]
		public async Task<Result_Model> ValidatePerItem(string caseID, string ActionName, string ComboID, string Value)
		{
			Result_Model result = new();
			result.message = "Validating error message";
			return result;
		}

        //*********************************************************************
        #endregion Using domain knowledge

        #region model based
        /// <summary>
        /// 
        /// </summary>
        /// <param name="UserID"></param>
        /// <param name="ActionName"></param>
        /// <remarks>the first item is the id of an html element, the second is the poc action to call</remarks>
        /// <returns></returns>
        [HttpGet]
        public async Task<HashSet<Tuple<string, string>>> GetCallPOCHint(string caseID, string ActionName)
        {
            HashSet<Tuple<string, string>> result = new HashSet<Tuple<string, string>>();
            // 1.Read data from cache 
            // 2.key : ActionName + "_" + UserID  
            // 3.decode Radix64 string if needed
            // 4. send back the Json string
            var field = caseID + "_" + ActionName;

            var query = await _context.GenericDecisions.Where(e => e.ActionURL == ActionName && e.Format == "POCHint").ToListAsync();
            var list = query[0].Params.Split(",; ");
            foreach (var item in list)
            {
                var hint = item.Split(":");
                Tuple<string, string> one = new Tuple<string, string>(hint[0], hint[1]);
                result.Add(one);
            }
            return result;
        }


        [HttpPost]
        public async Task<Result_Model> ModelPostData2([FromBody] HashSet<Tuple<string, string>> inData)
        {
            bool re = true;
            foreach (var tuple in inData)
            {
                re = _Redis.HashSet("WebCache", tuple.Item1, tuple.Item2);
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
        [HttpPost]
        public async Task<Result_Model> ModelPostData3([FromBody] HashSet<Tuple<string, string, string>> inData)
        {
            bool re = true;

            foreach (var tuple in inData)
            {
                re = _Redis.HashSet(tuple.Item1, tuple.Item2, tuple.Item3);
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
        [HttpGet]
        public async Task<HashSet<Tuple<string, string, string>>> ModelGetDataPerCase3(string caseID)
        {
            bool re = true;
            HashSet<Tuple<string, string, string>> tuples = new();
            var keys = _Redis.HashKeys("$$" + caseID);
            foreach (var key in keys)
            {
                var value = _Redis.HashGet("$$" + caseID, key);
                Tuple<string, string, string> tuple = new Tuple<string, string, string>("$$" + caseID, key, value);
                tuples.Add(tuple);
            }
            return tuples;
        }
        [HttpGet]
        public async Task<HashSet<Tuple<string, string, string>>> ModelGetData3(string caseID, string modelName)
        {
            bool re = true;
            HashSet<Tuple<string, string, string>> tuples = new();
            var keys = _Redis.HashKeys("$$" + caseID);
            foreach (var key in keys)
            {
                if (key.StartsWith(modelName + "."))
                {
                    var value = _Redis.HashGet("$$" + caseID, key);
                    Tuple<string, string, string> tuple = new Tuple<string, string, string>("$$" + caseID, key, value);
                    tuples.Add(tuple);
                }
            }
            return tuples;
        }

        /// <summary>
        /// 某些項目發生更改時跳轉到其他操作
        /// </summary>
        /// <param name="dn">通常這是網頁的 id 或標籤</param>
        /// <param name="caseID">通常是Web應用程序的id</param>
        /// <returns></returns>
        [HttpGet]
        public async Task<Result_Model> ModelJumpToPerItem(string dn, string caseID)
        {
            Result_Model result = new();
            result.errorCode = "0";
            var query = await _context.GenericDecisions.Where(e => e.ActionURL == dn && e.Format == "JumpTo").ToListAsync();
            if (query.Count > 0)
            {
                var decision = query[0];
                //var userData = await GetUserData(UserID, ActionName);

                var caseData = ModelGetDataPerCase3(caseID).Result;

				HashSet<Tuple<string, string>> tuple2s = new();
				foreach (var tuple3 in caseData)
				{
					Tuple<string, string> tuple2 = new Tuple<string, string>(tuple3.Item1 + "." + tuple3.Item2, tuple3.Item3);
					tuple2s.Add(tuple2);
                }

                ResolvedDecision rd = new ResolvedDecision();
                bool ret = rd.Get(decision, tuple2s);
                if (ret)
                {
                    result.message = rd.paramArray[0];

                }
                else
                {
                    result.errorCode = "1";
                    result.message = "Error";
                }
            }
            return result;
        }

        /// <summary>
        /// 修改某些項目後修改項目
        /// </summary>
        /// <param name="ActionName">通常這是網頁的 id 或標籤</param>
        /// <param name="UserID">通常是Web應用程序的id></param>
        /// <param name="ComboID">id 代表一個 html 元素</param>
        /// <param name="Value">用於某種比較目的的值</param>
        /// <returns></returns>
        [HttpGet]
        public async Task<List<ItemRefreashData>> ToDoModelPerItem(string dn, string caseID)
        {
            List<ItemRefreashData> result = new();
            var query = await _context.GenericDecisions.Where(e => e.ActionURL == dn && e.Format == "JumpTo").ToListAsync();
            if (query.Count > 0)
            {
                var decision = query[0];
                var caseData = ModelGetDataPerCase3(caseID).Result;

                HashSet<Tuple<string, string>> tuple2s = new();
                foreach (var tuple3 in caseData)
                {
                    Tuple<string, string> tuple2 = new Tuple<string, string>(tuple3.Item1 + "." + tuple3.Item2, tuple3.Item3);
                    tuple2s.Add(tuple2);
                }

                ResolvedDecision rd = new ResolvedDecision();
                bool ret = rd.Get(decision, tuple2s);
                if (ret)
                {
                    result = rd.ListRefreashData;
                }
            }
            return result;
        }
        #endregion model based

        #region menu, n%avigation based

        private List<MenuItem> GetMenu00(string menuID)
        {
            List<MenuItem> MenuItems = new()
            {
                new MenuItem(default, "報表查詢", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                        new MenuItem(default, "使用者登 出/入 明細表", default, SvgIcon.Table.ToString(), default, false, default, default, default, "reportQueryLogin", default, default),
                        new MenuItem(default, "試算表檢視器", default, SvgIcon.Table.ToString(), "SpreadViewer", false, default, default, default, default, default, default),
                        new MenuItem(default, "可觀察列表檢視器", default, SvgIcon.Table.ToString(), default, false, default, default, default, "https://www.openstreetmap.org/export/embed.html", default, default),
                        new MenuItem(default, "可觀察列表檢視器url", default, SvgIcon.Table.ToString(), "https://www.openstreetmap.org/export/embed.html", false, default, default, default, default, default, default),
                         new MenuItem(default, "TIAA", default, SvgIcon.Table.ToString(), "https://www.tiaa.org/public", false, default, default, default, default, default, default),
                        new MenuItem(default, "QueryA", default, SvgIcon.Table.ToString(), "http://192.168.1.50:8080/nibox/default_check.htm", false, default, default, default, default, default, default),

                        new MenuItem(default, "QueryB", default, SvgIcon.Table.ToString(), "http://192.168.1.50:8080/nibox/OneBank/share-s.jsp", false, default, default, default, default, default, default),
                        
                        new MenuItem(default, "CRUD0inline", default, SvgIcon.Table.ToString(), "/Template/CRUD0inline", false, default, default, default, default, default, default)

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
                })
            };
            return MenuItems;
        }

        [HttpGet]
        public string GetMenuXML(string menuID)
        {
            List<MenuItem> menuList = GetMenu(menuID);
            // Step 1: Serialize to JSON
            string json = JsonConvert.SerializeObject(menuList, Newtonsoft.Json.Formatting.Indented);

            // Step 2: Wrap with a root and convert JSON to XML
            string wrappedJson = $"{{\"MenuItems\": {json} }}";
            XmlDocument xml = JsonConvert.DeserializeXmlNode(wrappedJson, "Root");

            // Optional: To string
            string xmlString = XDocument.Parse(xml.OuterXml).ToString();
            //Console.WriteLine(xmlString);
            return xmlString;
        }

        [HttpPost]
        public static List<MenuItem> XmlToMenuItems(string xmlString)
        {
            // 1. Load XML string into XmlDocument
            XmlDocument xmlDoc = new XmlDocument();
            xmlDoc.LoadXml(xmlString);

            // 2. Convert XML to JSON
            string json = JsonConvert.SerializeXmlNode(xmlDoc);

            // 3. Deserialize JSON into a wrapper object
            var rootObj = JsonConvert.DeserializeObject<RootWrapper>(json);

            // 4. Return the MenuItems list
            //return rootObj?.Root?.MenuItems ?? new List<MenuItem>();


            var items = rootObj?.Root?.MenuItems ?? new List<MenuItem>();

            EnsureChildrenNotNull(items); // 👈 fix null Children

            return items;
        }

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
        public List<MenuItem> GetMenu(string menuID)
        {
            //return GetMenu11(menuID);

            List<MenuItem> MenuItems = new()
            {
                new MenuItem(default, "電子支票中介管理平台", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                    {
                        new MenuItem(default, "作業資料設定", true, SvgIcon.Menu.ToString(), default, default, true, default, default, default, default, new List<MenuItem>() {
                                new MenuItem(default, "使用者資料維護", default, SvgIcon.Data.Name, "user", false, true, default, default, default, default, default),
                                new MenuItem(default, default, default, default, default, default, default, true, default, default, default, default),
                                new MenuItem(default, "角色資料維護", default, SvgIcon.Data.Name, "role", false, default, default, default, default, default, default),
                                new MenuItem(default, "決策資料維護", default, SvgIcon.Data.Name, "decision", false, default, default, default, default, default, default),
                                new MenuItem(default, "工作流程管理", default, SvgIcon.Data.Name, "InBound/WorkflowManagement", false, default, default, default, default, default, default),
					        }),
                        new MenuItem(default, "通用表單編號", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                new MenuItem(default, "1.通用表單編號", default, SvgIcon.FormElement.Name, "formCode", false, default, default, default, default, default, default),
                                new MenuItem(default, default, default, default, default, default, default, true, default, default, default, default),
                                new MenuItem(default, "2-1.通用表單編號 PM 審核", default, SvgIcon.FormElement.Name, "formCodePM", false, default, default, default, default, default, default),
                                new MenuItem(default, "2-2.通用表單編號 Manager 審核", default, SvgIcon.FormElement.Name, "formCodeManager", false, default, default, default, default, default, default),

                                 new MenuItem(default, "通用表單編NIBankECheck(CRUD)", default, SvgIcon.FormElement.Name, "/generic-forms", false, default, default, default, default, default, default) }),
                        new MenuItem(default, "銀行電子支票平台臨櫃作業", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                            {
                                new MenuItem(default, "模擬網路銀行作業", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                     {
                                        new MenuItem(default, "支 票 簽 發", default, SvgIcon.Hand.ToString(), "/Send", default, default, default, default, default, default, default),
                                        new MenuItem(default, "空白支票申請", default, SvgIcon.Hand.ToString(), "/Add", default, default, default, default, default, default, default),
                                        new MenuItem(default, "背 書 轉 讓", default, SvgIcon.Hand.ToString(), "/Endorse", default, default, default, default, default, default, default),
                                        new MenuItem(default, "自動提示設定維護", default, SvgIcon.Hand.ToString(), "NIBankECheck/AutoPresentMaint", default, default, default, default, default, default, default),
                                        new MenuItem(default, "變更提示日申請", default, SvgIcon.Hand.ToString(), "SendPresentCheck/ingoing", default, default, default, default, default, default, default),
                                        new MenuItem(default, "綑綁發票人帳號管理", default, SvgIcon.Hand.ToString(), "BankIssueAccountDNCrudPage", default, default, default, default, default, default, default),
                                        new MenuItem(default, "綑綁提示人帳號管理", default, SvgIcon.Hand.ToString(), "BankPresentAccountDNCrudPage", default, default, default, default, default, default, default),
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
                                        new MenuItem(default, "紀 錄 查 詢", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                            {
                                                new MenuItem(default, "簽發發票紀錄", default, SvgIcon.Hand.ToString(), "checkqueryUser/outgoing-ex", default, default, default, default, default, default, default),
                                                //new MenuItem()
                                                //{
                                                //    Text = "背書轉讓紀錄",
                                                //    Icon = SvgIcon.Hand.ToString(),
                                                //    Url="counter"
                                                //},
                                                new MenuItem(default, "提示票紀錄", default, SvgIcon.Hand.ToString(), "checkqueryUser/ingoing", default, default, default, default, default, default, default),
                                               
                                            }),
                                       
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
                                    }),
                                new MenuItem(default, "中心主管", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                      new MenuItem(default, "作業管理", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {

                                            new MenuItem(default, "票交所電子支票平台令牌管理", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                                      new MenuItem(default, "登入票交所電子支票平台", default, SvgIcon.Data.ToString(), "/NIBankECheck/LoginCenter", false, default, default, default, default, default, default),
                                                      new MenuItem(default, "刷新票交所電子支票平台令牌", default, SvgIcon.Data.ToString(), "/InBound/PreJobSetting", false, default, default, default, default, default, default),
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
                                                 }),
                                            new MenuItem(default, "銀行電子支票平台令牌管理", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                                      new MenuItem(default, "登入銀行電子支票平台", default, SvgIcon.Data.ToString(), "/loginex", false, default, default, default, default, default, default),
                                                      new MenuItem(default, "刷新票交所電子支票平台令牌", default, SvgIcon.Data.ToString(), "/refreshex", false, default, default, default, default, default, default),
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
                                                 }),
                                             new MenuItem(default, "設定銀行憑證", default, SvgIcon.Data.ToString(), "/bankcredential/set", false, default, default, default, default, default, default),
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
                                                new MenuItem(default, "銀行的基本資料CRUD", default, SvgIcon.Data.ToString(), "/bankinfo-management", false, default, default, default, default, default, default),
                                                new MenuItem(default, "直接的支票戶的基本資料CRUD", default, SvgIcon.Data.ToString(), "/checkaccount", false, default, default, default, default, default, default),
                                                new MenuItem(default, "支票戶的基本資料核可", default, SvgIcon.Data.ToString(), "/checkaccountApprove", false, default, default, default, default, default, default),
                                                new MenuItem(default, "查詢交易", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                                {
                                                   new MenuItem(default, "使用者登 出/入 明細表", default, SvgIcon.Table.ToString(), default, false, default, default, default, "reportQueryLogin", default, default),
                                                   new MenuItem(default, "銀行電子支票平台臨櫃服務控制器追蹤查詢", default, SvgIcon.Table.ToString(), default, false, default, default, default, "System/ControllerTraceEnquiry", default, default),
                                                   new MenuItem(default, "銀行電子支票平台控制器追蹤查詢", default, SvgIcon.Table.ToString(), default, false, default, default, default, "NIBankECheck/ControllerTraceEnquiry", default, default),
                                                    new MenuItem(default, "退票統計查詢", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>()
                                                        {
                                                            new MenuItem(default, "當日退票列表", default, SvgIcon.Data.ToString(), "/InBound/RefundStatisticEnquiry", false, default, default, default, default, default, default),
                                                            new MenuItem(default, "分行退票集計表", default, SvgIcon.Data.ToString(), "/InBound/BranchRefundStatistical", false, default, default, default, default, default, default),
                                                            new MenuItem(default, "退票理由集計表", default, SvgIcon.Data.ToString(), "/InBound/RefundReasonStatistical", false, default, default, default, default, default, default),
                                                            new MenuItem(default, "退票異常資料表", default, SvgIcon.Data.ToString(), "/InBound/RefundException", false, default, default, default, default, default, default),
                                                        }),
                                                    new MenuItem(default, "簽發銀行交易紀錄查詢", default, SvgIcon.Data.ToString(), "/out-signed-data-query", false, default, default, default, default, default, default),
                                                    new MenuItem(default, "提示銀行交易紀錄查詢", default, SvgIcon.Data.ToString(), "/in-signed-data-query", false, default, default, default, default, default, default),
                                                    new MenuItem(default, "提示銀行支票查詢", default, SvgIcon.Data.Name, "/checkquery/ingoing", false, default, default, default, default, default, default),
                                                    new MenuItem(default, "簽發銀行支票查詢", default, SvgIcon.Data.Name, "/checkquery/outgoing-ex", false, default, default, default, default, default, default),
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "票據資料查詢",
                                                    //    Icon = SvgIcon.Data.ToString(),
                                                    //    Url = "/InBound/BillInfoEnquiryEx", //"/Inbound/BillInfoEnquiry",//"OneBank/JRQfile3-s.jsp",
                                                    //    Disabled = false
                                                    //},

                                                    new MenuItem(default, "月報表", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>()
                                                        {
                                                            new MenuItem(default, "月報表", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryMonthSheet1", false, default, default, default, default, default, default),
                                                            new MenuItem(default, "日總量報表", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryMonthSheet2", false, default, default, default, default, default, default),
                                                            new MenuItem(default, "媒體扣帳檔變更紀錄", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryMonthSheet3", false, default, default, default, default, default, default),
                                                            //new MenuItem
                                                            //{
                                                            //    Text = "印鑑未完成比例",
                                                            //    Icon = SvgIcon.Data.ToString(),
                                                            //    Url = "/InBound/BCPQueryMonthSheet4",
                                                            //    Disabled = false
                                                            //},

                                                        }),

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
                                                }),
                                         }) }),
                                new MenuItem(default, "中心經辦", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                            new MenuItem(default, "作業管理", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                                    new MenuItem(default, "作業流程監控", default, SvgIcon.Data.ToString(), "/InBound/OperationProcessEnqueryAgent", false, default, default, default, default, default, default),
                                                    new MenuItem(default, "業務通訊登打", default, SvgIcon.Data.ToString(), "/InBound/DisplayMessage", false, default, default, default, default, default, default),
                                                    new MenuItem(default, "成本分攤維護", default, SvgIcon.Data.ToString(), "/InBound/BillCostApportionMaintain", false, default, default, default, default, default, default),
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "核印異常名單維護",
                                                    //    Icon = SvgIcon.Data.ToString(),
                                                    //    Url = "/InBound/AbnormalList", //"http://192.168.1.50:8080/nibox/check_blacks.jsp?title=核印異常名單維護",
                                                    //    Disabled = false
                                                    //},
                                                    new MenuItem(default, "歷史備份查詢", default, SvgIcon.Data.ToString(), "/InBound/HistoryBackupEnquiry", false, default, default, default, default, default, default),
                                                    new MenuItem(default, "前置處理監控", default, SvgIcon.Data.ToString(), "/InBound/PreTreatmentEnquiry", false, default, default, default, default, default, default),

                                                }),
                                             new MenuItem(default, "支票戶的基本資料CRUD", default, SvgIcon.Data.ToString(), "/checkaccountPending", false, default, default, default, default, default, default),
                                            new MenuItem(default, "提示銀行作業", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                                {
                                                    new MenuItem(default, "提示票確認", default, SvgIcon.Data.ToString(), "/PresentConfirmBank", false, default, default, default, default, default, default),
                                                }),
                                            new MenuItem(default, "查詢交易", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                                {
                                                    
                                                    new MenuItem(default, "當日提回查詢", default, SvgIcon.Data.ToString(), "/InBound/SameDayRetrieveEnquiry", false, default, default, default, default, default, default),
                                                   
                                                    new MenuItem(default, "退票資料查詢", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>(){
                                                            new MenuItem(default, "當日退票票據/外埠票據", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill1", false, default, default, default, default, default, default),
                                                            new MenuItem(default, "歷史退票票據", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBillInfoBK1", false, default, default, default, default, default, default),
                                                            new MenuItem(default, "當日退票提示行查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill2", false, default, default, default, default, default, default),
                                                            new MenuItem(default, "理由單使用狀況查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBillInfo3", false, default, default, default, default, default, default),
                                                        }),

                                                    //new MenuItem
                                                    //{
                                                    //    Text = "切結書查詢",
                                                    //    Icon = SvgIcon.Data.ToString(),
                                                    //    Url = "/InBound/BCPQueryPledgeSheet1", //"OneBank/c-check17.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    new MenuItem(default, "切結書影像建檔查詢1", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryPledgeSheet3", false, default, default, default, default, default, default),
                                                    new MenuItem(default, "切結書影像建檔查詢2", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryPledgeSheet4", false, default, default, default, default, default, default),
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
                                                    new MenuItem(default, "交易異常查詢", default, SvgIcon.Data.ToString(), "/InBound/AbnormalTransactionEnquiry", false, default, default, default, default, default, default),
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
                                                    new MenuItem(default, "臨櫃退票查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill1", false, default, default, default, default, default, default),

                                                }),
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
                                            new MenuItem(default, "退票作業", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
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
                                                    new MenuItem(default, "場外退票查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill2", false, default, default, default, default, default, default),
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
                                                    new MenuItem(default, "重印理由單", default, default, "/InBound/ReasonSheetReprint", false, default, default, default, default, default, default),
                                                }),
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
                                        }),


                                 new MenuItem(default, "分行主管", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                            new MenuItem(default, "日常作業", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>(){
                                                    new MenuItem(default, "(執票人)電子支票申請作業核可", default, default, "/ApproveAlter/ingoing", false, default, default, default, default, default, default),
                                                    new MenuItem(default, "(發票人)電子支票申請作業核可", default, default, "/ApproveAlter/outgoing", false, default, default, default, default, default, default),
                                                     new MenuItem(default, "(提示行)招標機關整批退回核可", default, default, "/approvealtertender/ingoing", false, default, default, default, default, default, default),
                                                     new MenuItem(default, "(執票人)直接的電子支票申請作業", default, default, "/directcheckalter/ingoing", false, default, default, default, default, default, default),
                                                    new MenuItem(default, "(發票人)直接的電子支票申請作業", default, default, "/directcheckalter/outgoing", false, default, default, default, default, default, default),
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
                                                    new MenuItem(default, "交易異常查詢", default, SvgIcon.Data.ToString(), "/InBound/AbnormalTransactionEnquiry", false, default, default, default, default, default, default),
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "日終結帳",
                                                    //    Url = "OneBank/d-check3.jsp",
                                                    //    Disabled = false
                                                    //},
                                                }),
                                            new MenuItem(default, "查詢交易", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>(){
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "票據資料查詢",
                                                    //    Url = "OneBank/JRQfile2-s.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    new MenuItem(default, "當日提回查詢", default, SvgIcon.Data.ToString(), "/InBound/SameDayRetrieveEnquiry", false, default, default, default, default, default, default),

                                                    new MenuItem(default, "退票資料查詢", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>(){
                                                            new MenuItem(default, "當日退票票據/外埠票據", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill1", false, default, default, default, default, default, default),
                                                            new MenuItem(default, "歷史退票票據", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBillInfoBK1", false, default, default, default, default, default, default),
                                                            new MenuItem(default, "當日退票提示行查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill2", false, default, default, default, default, default, default),
                                                            new MenuItem(default, "理由單使用狀況查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBillInfo3", false, default, default, default, default, default, default),
                                                        }),
                                                    new MenuItem(default, "切結書查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryPledgeSheet2", false, default, default, default, default, default, default),
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "重提票查詢",
                                                    //    Url = "OneBank/c-check26.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    new MenuItem(default, "剔退印鑑查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQuerySealReject2", false, default, default, default, default, default, default),
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "當日提回查詢",
                                                    //    Url = "OneBank/c-check11.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    new MenuItem(default, "臨櫃退票查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill1", false, default, default, default, default, default, default),
                                                    new MenuItem(default, "大額查詢", default, SvgIcon.Data.ToString(), "/InBound/LargeQREnquiry", false, default, default, default, default, default, default),
                                                    new MenuItem(default, "託收虛帳號查詢", default, SvgIcon.Data.ToString(), "/InBound/FakeBankAccountEnquiry", false, default, default, default, default, default, default),
                                                }),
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
                                        }),


                                 new MenuItem(default, "分行經辦", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                            new MenuItem(default, "日常作業", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>(){
                                                    new MenuItem(default, "(執票人)電子支票申請作業", default, default, "/checkalter/ingoing", false, default, default, default, default, default, default),
                                                    new MenuItem(default, "(發票人)電子支票申請作業", default, default, "/checkalter/outgoing", false, default, default, default, default, default, default),
                                                    new MenuItem(default, "(提示行)招標機關整批退回", default, default, "/altertender/ingoing", false, default, default, default, default, default, default),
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
                                                }),
                                            new MenuItem(default, "查詢交易", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>(){
                                                    //new MenuItem
                                                    //{
                                                    //    Text = "票據資料查詢",
                                                    //    Url = "OneBank/JRQfile2-s.jsp",
                                                    //    Disabled = false
                                                    //},
                                                    new MenuItem(default, "當日提回查詢", default, SvgIcon.Data.ToString(), "/InBound/SameDayRetrieveEnquiry", false, default, default, default, default, default, default),
                                                    new MenuItem(default, "退票資料查詢", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>(){
                                                            new MenuItem(default, "當日退票票據/外埠票據", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill1", false, default, default, default, default, default, default),
                                                            new MenuItem(default, "歷史退票票據", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBillInfoBK1", false, default, default, default, default, default, default),
                                                            new MenuItem(default, "當日退票提示行查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill2", false, default, default, default, default, default, default),
                                                            new MenuItem(default, "理由單使用狀況查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBillInfo3", false, default, default, default, default, default, default),
                                                        }),
                                                    new MenuItem(default, "切結書查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryPledgeSheet2", false, default, default, default, default, default, default),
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
                                                    new MenuItem(default, "大額查詢", default, SvgIcon.Data.ToString(), "/InBound/LargeQREnquiry", false, default, default, default, default, default, default),
                                                    new MenuItem(default, "託收虛帳號查詢", default, SvgIcon.Data.ToString(), "/InBound/FakeBankAccountEnquiry", false, default, default, default, default, default, default),
                                                }),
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
                                        }),
                            }),
                        new MenuItem(default, "模擬票交所電子支票平台臨櫃服務", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                            {
                                new MenuItem(default, "中心主管", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                      new MenuItem(default, "作業管理", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                               new MenuItem(default, "預覽提示支票核可", default, SvgIcon.Data.ToString(), "/PresentApproval", false, default, default, default, default, default, default),
                                               new MenuItem(default, "銀行的基本資料CRUD", default, SvgIcon.Data.ToString(), "/bankinfo-management-Center", false, default, default, default, default, default, default),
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
                                              new MenuItem(default, "查詢交易", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                                {
                                                    new MenuItem(default, "模擬票交所電子支票平台控制器追蹤查詢", default, SvgIcon.Table.ToString(), default, false, default, default, default, "NIECheck/ControllerTraceEnquiry", default, default),
                                                    new MenuItem(default, "票據紀錄查詢", default, SvgIcon.Data.ToString(), "/issue-signed-data-query", false, default, default, default, default, default, default),
                                                     new MenuItem(default, "票據查詢", default, SvgIcon.Data.Name, "/checkquery/issue", false, default, default, default, default, default, default),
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
                                                }),
                                         }) }),
                                new MenuItem(default, "中心經辦", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                             new MenuItem(default, "查詢交易", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                                {
                                                    new MenuItem(default, "票據紀錄查詢", default, SvgIcon.Data.ToString(), "/issue-signed-data-query", false, default, default, default, default, default, default),
                                                     new MenuItem(default, "票據查詢", default, SvgIcon.Data.Name, "/checkquery/issue", false, default, default, default, default, default, default),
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
                                                }),
                                             new MenuItem(default, "提示作業", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                                {
                                                    new MenuItem(default, "預覽提示支票", default, SvgIcon.Data.ToString(), "/PresentPreview", false, default, default, default, default, default, default),
                                                     new MenuItem(default, "自動提示支票", default, SvgIcon.Data.ToString(), "/AutoPresentPreview", false, default, default, default, default, default, default),
                                                }) }),
                            }),
                    }),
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
                new MenuItem(default, "報表查詢", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                    {
                        new MenuItem(default, "提示票查詢(分類)", default, SvgIcon.Data.Name, "/checkquery/ingoing", false, default, default, default, default, default, default),
                        //new MenuItem
                        //{
                        //    Text = "支票簽發查詢",
                        //    Icon = SvgIcon.Data.Name, //20250223_博士
                        //    Url = "/checkqueryout/local",
                        //    Disabled = false
                        //},
                         new MenuItem(default, "支票簽發查詢(分類)", default, SvgIcon.Data.Name, "/checkquery/outgoing-ex", false, default, default, default, default, default, default),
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
                    }),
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
        public List<MenuItem> GetMenu11(string menuID)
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
				new MenuItem(default, "作業資料設定", true, SvgIcon.Menu.ToString(), default, default, true, default, default, default, default, new List<MenuItem>() {
						new MenuItem(default, "使用者資料維護", default, SvgIcon.Data.Name, "user", false, true, default, default, default, default, default),
                        new MenuItem(default, default, default, default, default, default, default, true, default, default, default, default),
                        new MenuItem(default, "角色資料維護", default, SvgIcon.Data.Name, "role", false, default, default, default, default, default, default),
                        new MenuItem(default, "決策資料維護", default, SvgIcon.Data.Name, "decision", false, default, default, default, default, default, default),
                        new MenuItem(default, "工作流程管理", default, SvgIcon.Data.Name, "InBound/WorkflowManagement", false, default, default, default, default, default, default),
                        new MenuItem(default, "cultured_demo", default, SvgIcon.Data.Name, "cultured_demo", false, default, default, default, default, default, default)
                    //20240812_David
                    /*
                    new MenuItem
                    {
                         Text = "更改密碼", Url = "editpass", Disabled = false
                    }
                     */
                }),
                //new MenuItem() { //20240812_David
                //    Separator = true
                //},
                new MenuItem(default, default, default, default, default, default, default, true, default, default, default, default),
                new MenuItem(default, "通用表單編號", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                        new MenuItem(default, "1.通用表單編號", default, SvgIcon.FormElement.Name, "formCode", false, default, default, default, default, default, default),
                        new MenuItem(default, default, default, default, default, default, default, true, default, default, default, default),
                        new MenuItem(default, "2-1.通用表單編號 PM 審核", default, SvgIcon.FormElement.Name, "formCodePM", false, default, default, default, default, default, default),
                        new MenuItem(default, "2-2.通用表單編號 Manager 審核", default, SvgIcon.FormElement.Name, "formCodeManager", false, default, default, default, default, default, default)
                }),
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
                new MenuItem(default, default, default, default, default, default, default, true, default, default, default, default),
                //new MenuItem() { //20240812_David
                //    Separator = true
                //},
                new MenuItem(default, "報表查詢", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
						new MenuItem(default, "使用者登 出/入 明細表Href", default, SvgIcon.Table.ToString(), default, false, default, default, default, "reportQueryLogin", default, default),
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
					}),
                new MenuItem(default, default, default, default, default, default, default, true, default, default, default, default),
                //new MenuItem() { //20240812_David
                //    Separator = true
                //},

                new MenuItem(default, "票交所電子支票平台", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                    {
                        new MenuItem(default, "中心主管", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                              new MenuItem(default, "作業管理", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                      new MenuItem(default, "登入銀行電子支票平台", default, SvgIcon.Data.ToString(), "/NIBankECheck/LoginCenter", false, default, default, default, default, default, default),
                                      new MenuItem(default, "刷新銀行電子支票平台令牌", default, SvgIcon.Data.ToString(), "/InBound/PreJobSetting", false, default, default, default, default, default, default),
                                      new MenuItem(default, "撤銷票交所電子支票平台令牌", default, SvgIcon.Data.ToString(), "/InBound/PreJobSetting", false, default, default, default, default, default, default),
                                      new MenuItem(default, "撤銷票交所電子支票平台全部令牌", default, SvgIcon.Data.ToString(), "/InBound/PreJobSetting", false, default, default, default, default, default, default),
                                      new MenuItem(default, "設定從憑證儲存區簽署", default, SvgIcon.Data.ToString(), "/InBound/PreJobSetting", false, default, default, default, default, default, default),
                                       new MenuItem(default, "設定從pfx檔案簽署", default, SvgIcon.Data.ToString(), "/InBound/PreJobSetting", false, default, default, default, default, default, default),
                                       new MenuItem(default, "設定用於簽名的保護標頭", default, SvgIcon.Data.ToString(), "/InBound/PreJobSetting", false, default, default, default, default, default, default),
                                      new MenuItem(default, "前置作業設定", default, SvgIcon.Data.ToString(), "/InBound/PreJobSetting", false, default, default, default, default, default, default),
                                      new MenuItem(default, "作業流程監控", default, SvgIcon.Data.ToString(), "/InBound/OperationProcessEnquery", false, default, default, default, default, default, default),
                                       new MenuItem(default, "歷史備份查詢", default, SvgIcon.Data.ToString(), "/InBound/HistoryBackupEnquiry", false, default, default, default, default, default, default),
                                        new MenuItem(default, "前置處理監控", default, SvgIcon.Data.ToString(), "/InBound/PreTreatmentEnquiry", false, default, default, default, default, default, default),
                                        new MenuItem(default, "查詢交易", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                        {
                                            new MenuItem(default, "票據資料查詢", default, SvgIcon.Data.ToString(), "/InBound/BillInfoEnquiryEx", false, default, default, default, default, default, default),
                                        
                                            new MenuItem(default, "月報表", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>()
                                                {
                                                    new MenuItem(default, "月報表", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryMonthSheet1", false, default, default, default, default, default, default),
                                                    new MenuItem(default, "日總量報表", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryMonthSheet2", false, default, default, default, default, default, default),
                                                    new MenuItem(default, "媒體扣帳檔變更紀錄", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryMonthSheet3", false, default, default, default, default, default, default),
                                                    new MenuItem(default, "印鑑未完成比例", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryMonthSheet4", false, default, default, default, default, default, default),

                                                }),
                                        
                                            new MenuItem(default, "大額查詢", default, SvgIcon.Data.ToString(), "/InBound/LargeQREnquiry", false, default, default, default, default, default, default),
                                            new MenuItem(default, "當日印鑑剔退查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQuerySealReject", false, default, default, default, default, default, default),
                                        }),
                                 }) }),
                    }),

                new MenuItem(default, "銀行電子支票平台", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                    { 
                        new MenuItem(default, "支 票 簽 發", default, SvgIcon.Hand.ToString(), "/Send", default, default, default, default, default, default, default),
                        new MenuItem(default, "空白支票申請", default, SvgIcon.Hand.ToString(), "/Add", default, default, default, default, default, default, default),
                        new MenuItem(default, "背 書 轉 讓", default, SvgIcon.Gear.ToString(), "EndorseCheck", default, default, default, default, default, default, default),
                        
                        new MenuItem(default, "支 票 退 回", default, SvgIcon.Gear.ToString(), "counter", default, default, default, default, default, default, default),
                        new MenuItem(default, "支 票 作 廢", default, SvgIcon.Gear.ToString(), "contentDefault", default, default, default, default, default, default, default),
                        new MenuItem(default, "支 票 變 更", default, SvgIcon.Hand.ToString(), "contentDefault", default, default, default, default, default, default, default),
                        new MenuItem(default, "通 知 確 認", default, SvgIcon.Hand.ToString(), "contentDefault", default, default, default, default, default, default, default),
                        new MenuItem(default, "融 資 註 記", default, SvgIcon.Gear.ToString(), "/home", default, default, default, default, default, default, default),
                        new MenuItem(default, "撤銷付款委託", default, SvgIcon.Hand.ToString(), "counter", default, default, default, default, default, default, default),
                        new MenuItem(default, "紀 錄 查 詢", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                            {
                                new MenuItem(default, "簽發發票紀錄", default, SvgIcon.Hand.ToString(), "counter", default, default, default, default, default, default, default),
                                new MenuItem(default, "背書轉讓紀錄", default, SvgIcon.Hand.ToString(), "counter", default, default, default, default, default, default, default),
                                new MenuItem(default, "執票紀錄", default, SvgIcon.Hand.ToString(), "counter", default, default, default, default, default, default, default),
                            }),
                        new MenuItem(default, "提 示 設 定", default, SvgIcon.Hand.ToString(), "counter", default, default, default, default, default, default, default),
                        new MenuItem(default, "支票退票重新提示", default, SvgIcon.Hand.ToString(), "contentDefault", default, default, default, default, default, default, default),
                        new MenuItem(default, "批次開票作業", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                            { 
                                new MenuItem(default, "輸入Excel文件", default, SvgIcon.Hand.ToString(), "contentDefault", default, default, default, default, default, default, default),
                                new MenuItem(default, "輸入cvn文件", default, SvgIcon.Hand.ToString(), "contentDefault", default, default, default, default, default, default, default),
                            }),

                        new MenuItem(default, "中心主管", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                              new MenuItem(default, "作業管理", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                      new MenuItem(default, "登入票交所電子支票平台", default, SvgIcon.Data.ToString(), "/NIBankECheck/LoginCenter", false, default, default, default, default, default, default),
                                      new MenuItem(default, "刷新票交所電子支票平台令牌", default, SvgIcon.Data.ToString(), "/InBound/PreJobSetting", false, default, default, default, default, default, default),
                                      new MenuItem(default, "撤銷銀行電子支票平台令牌", default, SvgIcon.Data.ToString(), "/InBound/PreJobSetting", false, default, default, default, default, default, default),
                                       new MenuItem(default, "撤銷銀行電子支票平台全部令牌", default, SvgIcon.Data.ToString(), "/InBound/PreJobSetting", false, default, default, default, default, default, default),
                                       new MenuItem(default, "設定從憑證儲存區簽署", default, SvgIcon.Data.ToString(), "/InBound/PreJobSetting", false, default, default, default, default, default, default),
                                       new MenuItem(default, "設定從pfx檔案簽署", default, SvgIcon.Data.ToString(), "/InBound/PreJobSetting", false, default, default, default, default, default, default),
                                       new MenuItem(default, "設定用於簽名的保護標頭", default, SvgIcon.Data.ToString(), "/InBound/PreJobSetting", false, default, default, default, default, default, default),
                                      new MenuItem(default, "前置作業設定", default, SvgIcon.Data.ToString(), "/InBound/PreJobSetting", false, default, default, default, default, default, default),
                                      new MenuItem(default, "作業流程監控", default, SvgIcon.Data.ToString(), "/InBound/OperationProcessEnquery", false, default, default, default, default, default, default),
                                       new MenuItem(default, "歷史備份查詢", default, SvgIcon.Data.ToString(), "/InBound/HistoryBackupEnquiry", false, default, default, default, default, default, default),
                                        new MenuItem(default, "前置處理監控", default, SvgIcon.Data.ToString(), "/InBound/PreTreatmentEnquiry", false, default, default, default, default, default, default),
                                        new MenuItem(default, "查詢交易", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                        {
                                            new MenuItem(default, "票據資料查詢", default, SvgIcon.Data.ToString(), "/InBound/BillInfoEnquiryEx", false, default, default, default, default, default, default),

                                            new MenuItem(default, "月報表", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>()
                                                {
                                                    new MenuItem(default, "月報表", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryMonthSheet1", false, default, default, default, default, default, default),
                                                    new MenuItem(default, "日總量報表", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryMonthSheet2", false, default, default, default, default, default, default),
                                                    new MenuItem(default, "媒體扣帳檔變更紀錄", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryMonthSheet3", false, default, default, default, default, default, default),
                                                    new MenuItem(default, "印鑑未完成比例", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryMonthSheet4", false, default, default, default, default, default, default),

                                                }),

                                            new MenuItem(default, "大額查詢", default, SvgIcon.Data.ToString(), "/InBound/LargeQREnquiry", false, default, default, default, default, default, default),
                                            new MenuItem(default, "當日印鑑剔退查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQuerySealReject", false, default, default, default, default, default, default),
                                        }),
                                 }) }),
                    }),


                new MenuItem(default, "提回", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                        new MenuItem(default, "中心主管", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                new MenuItem(default, "作業管理", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                        new MenuItem(default, "前置作業設定", default, SvgIcon.Data.ToString(), "/InBound/PreJobSetting", false, default, default, default, default, default, default),
                                        new MenuItem(default, "作業流程監控", default, SvgIcon.Data.ToString(), "/InBound/OperationProcessEnquery", false, default, default, default, default, default, default),
                                        new MenuItem(default, "抽查票據功能", default, SvgIcon.Data.ToString(), "/InBound/SpotCheckBillFunction", false, default, default, default, default, default, default),  new MenuItem(default, "提回票據業務抽查紀錄表", default, SvgIcon.Data.ToString(), "/InBound/NiboxBillSpotCheckRecord", false, default, default, default, default, default, default),
                                        new MenuItem(default, "訊息文字維護", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>() {
                                                new MenuItem(default, "退票理由維護", default, SvgIcon.Data.ToString(), "/InBound/RefundBillReasonMaint", false, default, default, default, default, default, default),
                                                new MenuItem(default, "不退票理由維護", default, SvgIcon.Data.ToString(), "/InBound/UnRefundBillReasonMaint", false, default, default, default, default, default, default),
                                                new MenuItem(default, "未扣帳代號維護", default, SvgIcon.Data.ToString(), "/InBound/UndeductedCodeMainte", false, default, default, default, default, default, default),
                                                new MenuItem(default, "提示行代碼名稱維護", default, SvgIcon.Data.ToString(), "/InBound/BrunchNameMaint", false, default, default, default, default, default, default),
                                                new MenuItem(default, "管轄法院登錄維護", default, SvgIcon.Data.ToString(), "/InBound/CourtLoginMaint", false, default, default, default, default, default, default),
                                                new MenuItem(default, "票據喪失報表維護", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>() {
                                                        new MenuItem(default, "整批喪失票據表單資料維護", default, default, "", false, default, default, default, default, default, default),
                                                        new MenuItem(default, "掛失止付通知書", default, default, "", false, default, default, default, default, default, default),
                                                        new MenuItem(default, "遺失票據申報書", default, default, "", false, default, default, default, default, default, default),
                                                        new MenuItem(default, "民事聲請除權判決狀", default, default, "", false, default, default, default, default, default, default),
                                                    }),
                                            }),
                                        new MenuItem(default, "預審票據", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>() {
                                                new MenuItem(default, "預審票據紀錄", default, SvgIcon.Pencil.ToString(), "/InBound/PreApprovalBillRecord", false, default, default, default, default, default, default),
                                                new MenuItem(default, "預交票據審核明細表", default, SvgIcon.Data.ToString(), "/InBound/AdvanceBillAuditorSchedule", false, default, default, default, default, default, default),
                                                new MenuItem(default, "行員代號管理", default, SvgIcon.Data.ToString(), "/InBound/UserBranchInfoManage", false, default, default, default, default, default, default),
                                                new MenuItem(default, "分行別預審人員登錄", default, SvgIcon.Data.ToString(), "/InBound/BranchPreAuditorRecord", false, default, default, default, default, default, default),
                                                new MenuItem(default, "分行別預審人員維護(InLine)", default, SvgIcon.Data.ToString(), "/InBound/BranchPreAuditorMaint", false, default, default, default, default, default, default),
                                                new MenuItem(default, "分行別預審人員維護(InCell)", default, SvgIcon.Data.ToString(), "/InBound/BranchPreAuditorMaintInCell", false, default, default, default, default, default, default),
                                            }),
                                        new MenuItem(default, "主管上傳扣款", default, SvgIcon.Data.ToString(), "/InBound/SupervisorUploadDebit", false, default, default, default, default, default, default),
                                       
                                        new MenuItem(default, "扣帳資料比對", default, SvgIcon.Data.ToString(), "/InBound/CheckMrdfData", false, default, default, default, default, default, default),

                                        new MenuItem(default, "轉置保留資料", default, SvgIcon.Data.ToString(), "/InBound/MoveReserveData", false, default, default, default, default, default, default),
                                        new MenuItem(default, "回復保留資料", default, SvgIcon.Data.ToString(), "/InBound/RestoreReserveData", false, default, default, default, default, default, default),
                                        new MenuItem(default, "變更帳務日期", default, SvgIcon.Data.ToString(), "/InBound/EditAccountingDate", false, default, default, default, default, default, default),
                                        new MenuItem(default, "核印異常名單維護", default, SvgIcon.Data.ToString(), "/InBound/AbnormalList", false, default, default, default, default, default, default),
                                         new MenuItem(default, "核印異常名單查詢", default, SvgIcon.Data.ToString(), "/InBound/AbnormalListQuery", false, default, default, default, default, default, default),
                                        new MenuItem(default, "歷史備份查詢", default, SvgIcon.Data.ToString(), "/InBound/HistoryBackupEnquiry", false, default, default, default, default, default, default),
                                        new MenuItem(default, "前置處理監控", default, SvgIcon.Data.ToString(), "/InBound/PreTreatmentEnquiry", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "覆核放行", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "票據覆核放行", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>(){
                                                  new MenuItem(default, "不退票票據", default, default, "", false, default, default, default, default, default, default),
                                                  new MenuItem(default, "退票票據", default, default, "", false, default, default, default, default, default, default),
                                                  new MenuItem(default, "MICR金額更正票據", default, default, "", false, default, default, default, default, default, default),
                                                  new MenuItem(default, "二,三類強制退票票據", default, default, "", false, default, default, default, default, default, default),
                                                  new MenuItem(default, "七,八類強制退票票據(喪失票據)", default, default, "", false, default, default, default, default, default, default),
                                            }),
                                        new MenuItem(default, "業務通訊放行", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>(){
                                                new MenuItem(default, "跑馬燈維護", default, SvgIcon.Data.ToString(), "/InBound/RunningLightOperation", false, default, default, default, default, default, default),
                                                 new MenuItem(default, "中心通知分行維護", default, SvgIcon.Data.ToString(), "/InBound/CenterNotifiesBranchMaint", false, default, default, default, default, default, default),
                                            }),
                                        new MenuItem(default, "成本分攤覆核", default, SvgIcon.Data.ToString(), "/InBound/CostShareReview", false, default, default, default, default, default, default),
                                        new MenuItem(default, "印鑑整批核可", default, SvgIcon.Pencil.ToString(), "/InBound/EntireSealApprove", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "更正交易", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "例外登打更正", default, default, "ldap_dao/select.jsp?iMode=0&amp;iMode2=0", false, default, default, default, default, default, default),
                                        new MenuItem(default, "取消兌付", default, default, "OneBank/c-check2.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "取消退票", default, default, "OneBank/c-check3.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "預審核退", default, default, "ldap_dao/select.jsp?iMode=0&amp;iMode2=1", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "查詢交易", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        //new MenuItem  //當日退票列表 分行退票集計表 退票理由集計表 退票異常資料表
                                        //{
                                        //    Text = "退票統計查詢",
                                        //    Url = "OneBank/ListNo.jsp",
                                        //    Disabled = false
                                        //},
                                        new MenuItem(default, "退票統計查詢", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>()
                                            {
                                                new MenuItem(default, "當日退票列表", default, SvgIcon.Data.ToString(), "/InBound/RefundStatisticEnquiry", false, default, default, default, default, default, default),
                                                new MenuItem(default, "分行退票集計表", default, SvgIcon.Data.ToString(), "/InBound/BranchRefundStatistical", false, default, default, default, default, default, default),
                                                new MenuItem(default, "退票理由集計表", default, SvgIcon.Data.ToString(), "/InBound/RefundReasonStatistical", false, default, default, default, default, default, default),
                                                new MenuItem(default, "退票異常資料表", default, SvgIcon.Data.ToString(), "/InBound/RefundException", false, default, default, default, default, default, default),
                                            }),
                                        new MenuItem(default, "票據資料查詢", default, SvgIcon.Data.ToString(), "/InBound/BillInfoEnquiryEx", false, default, default, default, default, default, default),
                                        new MenuItem(default, "剔退印鑑統計", default, default, "OneBank/Month2-s.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "月報表", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>()
                                            {
                                                new MenuItem(default, "月報表", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryMonthSheet1", false, default, default, default, default, default, default),  
                                                new MenuItem(default, "日總量報表", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryMonthSheet2", false, default, default, default, default, default, default),
                                                new MenuItem(default, "媒體扣帳檔變更紀錄", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryMonthSheet3", false, default, default, default, default, default, default),
                                                new MenuItem(default, "印鑑未完成比例", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryMonthSheet4", false, default, default, default, default, default, default),
                                                
                                            }),
                                        new MenuItem(default, "2540未扣帳查詢", default, default, "Do2540.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "大額查詢", default, SvgIcon.Data.ToString(), "/InBound/LargeQREnquiry", false, default, default, default, default, default, default),
                                        new MenuItem(default, "當日印鑑剔退查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQuerySealReject", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "分行作業監控", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "分行票據確認", default, default, "check_local_status_branch1.jsp?viewType=2", false, default, default, default, default, default, default),
                                        new MenuItem(default, "分行覆核放行", default, default, "check_local_status_branch2.jsp?viewType=2", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "日終作業", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "日終作業確認", default, default, "OneBank/c-check8.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "日終報表更新", default, default, "check_dodayendreport.jsp", false, default, default, default, default, default, default),
                                    }),
                            }),
                        new MenuItem(default, "中心經辦", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                new MenuItem(default, "作業管理", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                        new MenuItem(default, "作業流程監控", default, SvgIcon.Data.ToString(), "/InBound/OperationProcessEnqueryAgent", false, default, default, default, default, default, default),
                                        new MenuItem(default, "業務通訊登打", default, SvgIcon.Data.ToString(), "/InBound/DisplayMessage", false, default, default, default, default, default, default),
                                         new MenuItem(default, "成本分攤維護", default, SvgIcon.Data.ToString(), "/InBound/BillCostApportionMaintain", false, default, default, default, default, default, default),
                                        new MenuItem(default, "核印異常名單維護", default, SvgIcon.Data.ToString(), "/InBound/AbnormalList", false, default, default, default, default, default, default),
                                        new MenuItem(default, "歷史備份查詢", default, SvgIcon.Data.ToString(), "/InBound/HistoryBackupEnquiry", false, default, default, default, default, default, default),
                                        new MenuItem(default, "前置處理監控", default, SvgIcon.Data.ToString(), "/InBound/PreTreatmentEnquiry", false, default, default, default, default, default, default),

                                    }),
                                new MenuItem(default, "票據審核", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "提回資料補登", default, default, "checkhorkeyin_h_db.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "多項要件審核", default, default, "checkcheckexam_h.htm", false, default, default, default, default, default, default),
                                        new MenuItem(default, "單項要件審核", default, default, "checkcheckexam_v.htm", false, default, default, default, default, default, default),
                                        new MenuItem(default, "審核暫存區", default, default, "checkcheckexam_tmp.htm", false, default, default, default, default, default, default),
                                        new MenuItem(default, "印鑑核對", default, default, "checksealverifymain.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "大額印鑑核對", default, default, "checksealverify_bigamountmain.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "印鑑整批核可", default, SvgIcon.Data.ToString(), "/InBound/SealBatchApprove2", false, default, default, default, default, default, default),
                                        new MenuItem(default, "預審核退", default, default, "ldap_dao/select.jsp?iMode=0&iMode2=1", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "更正交易", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "例外登打更正", default, default, "ldap_dao/select.jsp?iMode=0&iMode2=2", false, default, default, default, default, default, default),
                                        new MenuItem(default, "MICR金額更正", default, default, "checkhorkeyin_h_9192_db.jsp", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "查詢交易", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "票據資料查詢", default, default, "OneBank/JRQfile3-s.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "當日提回查詢", default, SvgIcon.Data.ToString(), "/InBound/SameDayRetrieveEnquiry", false, default, default, default, default, default, default),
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

                                        new MenuItem(default, "退票資料查詢", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>(){
                                                new MenuItem(default, "當日退票票據/外埠票據", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill1", false, default, default, default, default, default, default),
                                                new MenuItem(default, "歷史退票票據", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBillInfoBK1", false, default, default, default, default, default, default),
                                                new MenuItem(default, "當日退票提示行查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill2", false, default, default, default, default, default, default),
                                                new MenuItem(default, "理由單使用狀況查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBillInfo3", false, default, default, default, default, default, default),
                                            }),

                                        new MenuItem(default, "切結書查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryPledgeSheet1", false, default, default, default, default, default, default),
                                        new MenuItem(default, "切結書影像建檔查詢1", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryPledgeSheet3", false, default, default, default, default, default, default),
                                        new MenuItem(default, "切結書影像建檔查詢2", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryPledgeSheet4", false, default, default, default, default, default, default),
                                        new MenuItem(default, "未收回其他文件查詢", default, default, "OneBank/c-Tio2.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "重提票查詢", default, default, "OneBank/c-check26.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "剔退印鑑查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQuerySealReject3", false, default, default, default, default, default, default),
                                        new MenuItem(default, "交易異常查詢", default, SvgIcon.Data.ToString(), "/InBound/AbnormalTransactionEnquiry", false, default, default, default, default, default, default),
                                        new MenuItem(default, "2540未扣帳查詢", default, default, "Do2540.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "各類報表登打", default, default, "OneBank/ReportKeyin.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "各類報表列印", default, default, "OneBank/PrintReport.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "報表內容維護", default, default, "OneBank/ReportKeyin.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "票據喪失報表", default, default, "OneBank/ReportSearch.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "大額查詢", default, SvgIcon.Data.ToString(), "/InBound/LargeQREnquiry", false, default, default, default, default, default, default),
                                        new MenuItem(default, "臨櫃退票查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill1", false, default, default, default, default, default, default),

                                    }),
                                new MenuItem(default, "分行作業監控", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "分行票據確認", default, default, "check_local_status_branch1.jsp?viewType=2", false, default, default, default, default, default, default),
                                        new MenuItem(default, "分行覆核放行", default, default, "check_local_status_branch2.jsp?viewType=2", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "退票作業", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "退票資料補登", default, default, "checkhorkeyin_h_reject_db.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "理由單列印", default, default, "check_local_status_unlockreject.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "場外退票查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill2", false, default, default, default, default, default, default),
                                          new MenuItem(default, "退票檔上下傳", default, default, "rejectFileUpDownload.htm", false, default, default, default, default, default, default),
                                        new MenuItem(default, "臨櫃退票", default, default, "rejectontime.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "票據喪失臨櫃退票", default, default, "lostrejectontime.jsp", false, default, default, default, default, default, default),
                                         new MenuItem(default, "OneBank/DumpRegionReject.jsp", default, default, "check_local_status_unlockreject.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "退票信封列印", default, default, "OneBank/DumpRejectLetter.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "重印理由單", default, default, "/InBound/ReasonSheetReprint", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "影像建檔作業", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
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
                                new MenuItem(default, "其他交易", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "票據影像校正", default, default, "SET_XY.jsp", false, default, default, default, default, default, default),
                                    }),
                            }),
                        new MenuItem(default, "中心授權主管", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                            {
                                
                                new MenuItem(default, "工作量月報", default, default, "OneBank/Work-month-s.jsp", false, default, default, default, default, default, default),
                                new MenuItem(default, "工作量查詢", default, default, "OneBank/working.jsp", false, default, default, default, default, default, default),
                                new MenuItem(default, "歷史工作量查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryWorkLoading2", false, default, default, default, default, default, default),
                                new MenuItem(default, "當日工作量查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryWorkLoading1", false, default, default, default, default, default, default),
                                new MenuItem(default, "組別維護", default, SvgIcon.Data.ToString(), "/InBound/BankGroup", false, default, default, default, default, default, default),
                                //new MenuItem
                                //{
                                //    Text = "登打人員鍵檔",
                                //    Url = "check_usermanager_menu.jsp.jsp",
                                //    Disabled = false
                                //},
                                new MenuItem(default, "系統設定", default, SvgIcon.Data.ToString(), "/InBound/PreJobSetting2", false, default, default, default, default, default, default),
                                new MenuItem(default, "單位主管密碼變更", default, default, "changepass.jsp?userID_Check=<%=userID_Check%", false, default, default, default, default, default, default),
                                 new MenuItem(default, "登打作業", true, SvgIcon.Menu.ToString(), default, true, default, default, default, default, default, new List<MenuItem>()
                                    {
                                           new MenuItem(default, "資料登打", default, default, "checkhorkeyin_h_db.jsp", true, default, default, default, default, default, default),
                                           new MenuItem(default, "登打更正", default, default, "ldap_dao/select3.jsp", true, default, default, default, default, default, default),
                                    }),
                              
                            }),
                        new MenuItem(default, "分行主管", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                new MenuItem(default, "日常作業", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>(){
                                        //new MenuItem
                                        //{
                                        //    Text = "覆核放行",
                                        //    Url = "check_local_status_branch2.jsp",
                                        //    Disabled = false
                                        //},
                                        new MenuItem(default, "覆核放行", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                            {
                                                new MenuItem(default, "不退票票據", default, default, "", false, default, default, default, default, default, default),
                                                new MenuItem(default, "退票票據", default, default, "", false, default, default, default, default, default, default),
                                                new MenuItem(default, "取消退票票據", default, default, "", false, default, default, default, default, default, default),
                                                new MenuItem(default, "取消兌付票據", default, default, "", false, default, default, default, default, default, default),
                                                new MenuItem(default, "承兌匯票(不退票票據)", default, default, "", false, default, default, default, default, default, default),
                                                 new MenuItem(default, "承兌匯票(退票票據)", default, default, "", false, default, default, default, default, default, default),
                                            }),
                                        new MenuItem(default, "提回票據查詢", default, default, "check_local_status_ck05.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "交易異常查詢", default, SvgIcon.Data.ToString(), "/InBound/AbnormalTransactionEnquiry", false, default, default, default, default, default, default),
                                        new MenuItem(default, "日終結帳", default, default, "OneBank/d-check3.jsp", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "查詢交易", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>(){
                                        new MenuItem(default, "票據資料查詢", default, default, "OneBank/JRQfile2-s.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "當日提回查詢", default, SvgIcon.Data.ToString(), "/InBound/SameDayRetrieveEnquiry", false, default, default, default, default, default, default),

                                        new MenuItem(default, "退票資料查詢", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>(){
                                                new MenuItem(default, "當日退票票據/外埠票據", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill1", false, default, default, default, default, default, default),
                                                new MenuItem(default, "歷史退票票據", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBillInfoBK1", false, default, default, default, default, default, default),
                                                new MenuItem(default, "當日退票提示行查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill2", false, default, default, default, default, default, default),
                                                new MenuItem(default, "理由單使用狀況查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBillInfo3", false, default, default, default, default, default, default),
                                            }),
                                        new MenuItem(default, "切結書查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryPledgeSheet2", false, default, default, default, default, default, default),
                                        new MenuItem(default, "重提票查詢", default, default, "OneBank/c-check26.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "剔退印鑑查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQuerySealReject2", false, default, default, default, default, default, default),
                                        new MenuItem(default, "當日提回查詢", default, default, "OneBank/c-check11.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "臨櫃退票查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill1", false, default, default, default, default, default, default),
                                        new MenuItem(default, "大額查詢", default, SvgIcon.Data.ToString(), "/InBound/LargeQREnquiry", false, default, default, default, default, default, default),
                                        new MenuItem(default, "託收虛帳號查詢", default, SvgIcon.Data.ToString(), "/InBound/FakeBankAccountEnquiry", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "其他交易", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>(){
                                        new MenuItem(default, "票據影像校正", default, default, "SET_XY.jsp", false, default, default, default, default, default, default),
                                     
                                    })
                        }),
                        new MenuItem(default, "分行經辦", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                new MenuItem(default, "日常作業", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>(){
                                        new MenuItem(default, "核退票據確認", default, default, "check_local_status_branch1.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "提回票據查詢", default, default, "check_local_status_ck05.jsp", false, default, default, default, default, default, default),
                                         new MenuItem(default, "臨櫃退票", default, default, "rejectontime.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "票據喪失臨櫃退票", default, default, "lostrejectontime.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "日終結帳", default, default, "OneBank/d-check3.jsp", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "查詢交易", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>(){
                                        new MenuItem(default, "票據資料查詢", default, default, "OneBank/JRQfile2-s.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "當日提回查詢", default, SvgIcon.Data.ToString(), "/InBound/SameDayRetrieveEnquiry", false, default, default, default, default, default, default),
                                        new MenuItem(default, "退票資料查詢", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>(){
                                                new MenuItem(default, "當日退票票據/外埠票據", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill1", false, default, default, default, default, default, default),
                                                new MenuItem(default, "歷史退票票據", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBillInfoBK1", false, default, default, default, default, default, default),
                                                new MenuItem(default, "當日退票提示行查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill2", false, default, default, default, default, default, default),
                                                new MenuItem(default, "理由單使用狀況查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBillInfo3", false, default, default, default, default, default, default),
                                            }),
                                        new MenuItem(default, "切結書查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryPledgeSheet2", false, default, default, default, default, default, default),
                                        new MenuItem(default, "重提票查詢", default, default, "OneBank/c-check26.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "剔退印鑑查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQuerySealReject2", false, default, default, default, default, default, default),
                                        new MenuItem(default, "臨櫃退票查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill1", false, default, default, default, default, default, default),
                                        new MenuItem(default, "大額查詢", default, SvgIcon.Data.ToString(), "/InBound/LargeQREnquiry", false, default, default, default, default, default, default),
                                        new MenuItem(default, "託收虛帳號查詢", default, SvgIcon.Data.ToString(), "/InBound/FakeBankAccountEnquiry", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "其他交易", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>(){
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
                        new MenuItem(default, "代中心分行", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                        new MenuItem(default, "掃描監控", default, default, "OneBank/c-check6-all.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "理由單列印", default, default, "check_local_status_unlockreject.jsp", false, default, default, default, default, default, default),
                                         new MenuItem(default, "重印理由單", default, SvgIcon.Data.ToString(), "/InBound/ReasonSheetReprint", false, default, default, default, default, default, default),
                                        new MenuItem(default, "承兌匯票建檔", default, default, "SealUpdateExKey2.jsp?OperationType=0", false, default, default, default, default, default, default),
                                        new MenuItem(default, "切結書查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryPledgeSheet1", false, default, default, default, default, default, default),
                                        new MenuItem(default, "切結書補建檔", default, default, "OneBank/c-sealU.jsp", false, default, default, default, default, default, default),
                            }),
                        new MenuItem(default, "洗錢防制中心", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                               new MenuItem(default, "票據資料查詢", default, default, "OneBank/JRQfile3-s.jsp", false, default, default, default, default, default, default),
                            })
                })
            };


            return MenuItems;
		}


        [HttpGet]
        public List<MenuItem> GetMenu10(string menuID)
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
				new MenuItem(default, "作業資料設定", true, SvgIcon.Menu.ToString(), default, default, true, default, default, default, default, new List<MenuItem>() {
                        new MenuItem(default, "使用者資料維護", default, SvgIcon.Data.Name, "user", false, true, default, default, default, default, default),
                        new MenuItem(default, default, default, default, default, default, default, true, default, default, default, default),
                        new MenuItem(default, "角色資料維護", default, SvgIcon.Data.Name, "role", false, default, default, default, default, default, default),
                        new MenuItem(default, "決策資料維護", default, SvgIcon.Data.Name, "decision", false, default, default, default, default, default, default),
                        new MenuItem(default, "工作流程管理", default, SvgIcon.Data.Name, "InBound/WorkflowManagement", false, default, default, default, default, default, default),
                        new MenuItem(default, "cultured_demo", default, SvgIcon.Data.Name, "cultured_demo", false, default, default, default, default, default, default)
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
                        new MenuItem(default, "使用者登 出/入 明細表Href", default, SvgIcon.Table.ToString(), default, false, default, default, default, "reportQueryLogin", default, default),
                        new MenuItem(default, "試算表檢視器", default, SvgIcon.Table.ToString(), "SpreadViewer", false, default, default, default, default, default, default),
                        new MenuItem(default, "可觀察列表檢視器", default, SvgIcon.Table.ToString(), "http://www.newimage.com.tw", false, default, default, default, default, default, default),
                         new MenuItem(default, "可觀察maphref", default, SvgIcon.Table.ToString(), default, false, default, default, default, "https://www.openstreetmap.org/export/embed.html", default, default),
                          new MenuItem(default, "可觀察mapurl", default, SvgIcon.Table.ToString(), "https://www.openstreetmap.org/export/embed.html", false, default, default, default, default, default, default),
                        new MenuItem(default, "TIAA", default, SvgIcon.Table.ToString(), "https://www.tiaa.org/public", false, default, default, default, default, default, default),
                        new MenuItem(default, "QueryA", default, SvgIcon.Table.ToString(), "http://192.168.1.50:8080/nibox/default_check.htm", false, default, default, default, default, default, default),
                         new MenuItem(default, "QueryBHref", default, SvgIcon.Table.ToString(), default, false, default, default, default, "http://192.168.1.50:8080/nibox/OneBank/share-s.jsp", default, default),
                        new MenuItem(default, "CRUD0inline", default, SvgIcon.Table.ToString(), "/Template/CRUD0inline", false, default, default, default, default, default, default),
                         new MenuItem(default, "QueryB", default, SvgIcon.Table.ToString(), "http://192.168.1.50:8080/nibox/OneBank/share-s.jsp", false, default, default, default, default, default, default),

                        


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
                        new MenuItem(default, "中心主管", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                new MenuItem(default, "作業管理", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                        new MenuItem(default, "前置作業設定", default, SvgIcon.Data.ToString(), "/InBound/PreJobSetting", false, default, default, default, default, default, default),
                                        new MenuItem(default, "作業流程監控", default, SvgIcon.Data.ToString(), "/InBound/OperationProcessEnquery", false, default, default, default, default, default, default),
                                        new MenuItem(default, "抽查票據功能", default, SvgIcon.Data.ToString(), "/InBound/SpotCheckBillFunction", false, default, default, default, default, default, default),  new MenuItem(default, "提回票據業務抽查紀錄表", default, SvgIcon.Data.ToString(), "/InBound/NiboxBillSpotCheckRecord", false, default, default, default, default, default, default),
                                        new MenuItem(default, "訊息文字維護", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>() {
                                                new MenuItem(default, "退票理由維護", default, SvgIcon.Data.ToString(), "/InBound/RefundBillReasonMaint", false, default, default, default, default, default, default),
                                                new MenuItem(default, "不退票理由維護", default, SvgIcon.Data.ToString(), "/InBound/UnRefundBillReasonMaint", false, default, default, default, default, default, default),
                                                new MenuItem(default, "未扣帳代號維護", default, SvgIcon.Data.ToString(), "/InBound/UndeductedCodeMainte", false, default, default, default, default, default, default),
                                                new MenuItem(default, "提示行代碼名稱維護", default, SvgIcon.Data.ToString(), "/InBound/BrunchNameMaint", false, default, default, default, default, default, default),
                                                new MenuItem(default, "管轄法院登錄維護", default, SvgIcon.Data.ToString(), "/InBound/CourtLoginMaint", false, default, default, default, default, default, default),
                                                new MenuItem(default, "票據喪失報表維護", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>() {
                                                        new MenuItem(default, "整批喪失票據表單資料維護", default, default, "", false, default, default, default, default, default, default),
                                                        new MenuItem(default, "掛失止付通知書", default, default, "", false, default, default, default, default, default, default),
                                                        new MenuItem(default, "遺失票據申報書", default, default, "", false, default, default, default, default, default, default),
                                                        new MenuItem(default, "民事聲請除權判決狀", default, default, "", false, default, default, default, default, default, default),
                                                    }),
                                            }),
                                        new MenuItem(default, "預審票據", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>() {
                                                new MenuItem(default, "預審票據紀錄", default, SvgIcon.Data.ToString(), "/InBound/PreApprovalBillRecord", false, default, default, default, default, default, default),
                                                new MenuItem(default, "預交票據審核明細表", default, SvgIcon.Data.ToString(), "/InBound/AdvanceBillAuditorSchedule", false, default, default, default, default, default, default),
                                                new MenuItem(default, "行員代號管理", default, SvgIcon.Data.ToString(), "/InBound/UserBranchInfoManage", false, default, default, default, default, default, default),
                                                new MenuItem(default, "分行別預審人員登錄", default, SvgIcon.Data.ToString(), "/InBound/BranchPreAuditorRecord", false, default, default, default, default, default, default),
                                                new MenuItem(default, "分行別預審人員維護(InLine)", default, SvgIcon.Data.ToString(), "/InBound/BranchPreAuditorMaint", false, default, default, default, default, default, default),
                                                new MenuItem(default, "分行別預審人員維護(InCell)", default, SvgIcon.Data.ToString(), "/InBound/BranchPreAuditorMaintInCell", false, default, default, default, default, default, default),
                                            }),
                                        new MenuItem(default, "主管上傳扣款", default, SvgIcon.Data.ToString(), "/InBound/SupervisorUploadDebit", false, default, default, default, default, default, default),

                                        new MenuItem(default, "扣帳資料比對", default, SvgIcon.Data.ToString(), "/InBound/CheckMrdfData", false, default, default, default, default, default, default),

                                        new MenuItem(default, "轉置保留資料", default, SvgIcon.Data.ToString(), "/InBound/MoveReserveData", false, default, default, default, default, default, default),
                                        new MenuItem(default, "回復保留資料", default, SvgIcon.Data.ToString(), "/InBound/RestoreReserveData", false, default, default, default, default, default, default),
                                        new MenuItem(default, "變更帳務日期", default, SvgIcon.Data.ToString(), "/InBound/EditAccountingDate", false, default, default, default, default, default, default),
                                        new MenuItem(default, "核印異常名單維護", default, SvgIcon.Data.ToString(), "/InBound/AbnormalList", false, default, default, default, default, default, default),
                                         new MenuItem(default, "核印異常名單查詢", default, SvgIcon.Data.ToString(), "/InBound/AbnormalListQuery", false, default, default, default, default, default, default),
                                        new MenuItem(default, "歷史備份查詢", default, SvgIcon.Data.ToString(), "/InBound/HistoryBackupEnquiry", false, default, default, default, default, default, default),
                                        new MenuItem(default, "前置處理監控", default, SvgIcon.Data.ToString(), "/InBound/PreTreatmentEnquiry", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "覆核放行", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "票據覆核放行", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>(){
                                                  new MenuItem(default, "不退票票據", default, default, "", false, default, default, default, default, default, default),
                                                  new MenuItem(default, "退票票據", default, default, "", false, default, default, default, default, default, default),
                                                  new MenuItem(default, "MICR金額更正票據", default, default, "", false, default, default, default, default, default, default),
                                                  new MenuItem(default, "二,三類強制退票票據", default, default, "", false, default, default, default, default, default, default),
                                                  new MenuItem(default, "七,八類強制退票票據(喪失票據)", default, default, "", false, default, default, default, default, default, default),
                                            }),
                                        new MenuItem(default, "業務通訊放行", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>(){
                                                new MenuItem(default, "跑馬燈維護", default, SvgIcon.Data.ToString(), "/InBound/RunningLightOperation", false, default, default, default, default, default, default),
                                                 new MenuItem(default, "中心通知分行維護", default, SvgIcon.Data.ToString(), "/InBound/CenterNotifiesBranchMaint", false, default, default, default, default, default, default),
                                            }),
                                        new MenuItem(default, "成本分攤覆核", default, SvgIcon.Data.ToString(), "/InBound/CostShareReview", false, default, default, default, default, default, default),
                                        new MenuItem(default, "印鑑整批核可", default, SvgIcon.Data.ToString(), "/InBound/EntireSealApprove", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "更正交易", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "例外登打更正", default, default, "ldap_dao/select.jsp?iMode=0&amp;iMode2=0", false, default, default, default, default, default, default),
                                        new MenuItem(default, "取消兌付", default, default, "OneBank/c-check2.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "取消退票", default, default, "OneBank/c-check3.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "預審核退", default, default, "ldap_dao/select.jsp?iMode=0&amp;iMode2=1", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "查詢交易", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        //new MenuItem  //當日退票列表 分行退票集計表 退票理由集計表 退票異常資料表
                                        //{
                                        //    Text = "退票統計查詢",
                                        //    Url = "OneBank/ListNo.jsp",
                                        //    Disabled = false
                                        //},
                                        new MenuItem(default, "退票統計查詢", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>()
                                            {
                                                new MenuItem(default, "當日退票列表", default, SvgIcon.Data.ToString(), "/InBound/RefundStatisticEnquiry", false, default, default, default, default, default, default),
                                                new MenuItem(default, "分行退票集計表", default, SvgIcon.Data.ToString(), "/InBound/BranchRefundStatistical", false, default, default, default, default, default, default),
                                                new MenuItem(default, "退票理由集計表", default, SvgIcon.Data.ToString(), "/InBound/RefundReasonStatistical", false, default, default, default, default, default, default),
                                                new MenuItem(default, "退票異常資料表", default, SvgIcon.Data.ToString(), "/InBound/RefundException", false, default, default, default, default, default, default),
                                            }),
                                        new MenuItem(default, "票據資料查詢", default, SvgIcon.Data.ToString(), "/InBound/BillInfoEnquiryEx", false, default, default, default, default, default, default),
                                        new MenuItem(default, "剔退印鑑統計", default, default, "OneBank/Month2-s.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "月報表", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>()
                                            {
                                                new MenuItem(default, "月報表", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryMonthSheet1", false, default, default, default, default, default, default),
                                                new MenuItem(default, "日總量報表", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryMonthSheet2", false, default, default, default, default, default, default),
                                                new MenuItem(default, "媒體扣帳檔變更紀錄", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryMonthSheet3", false, default, default, default, default, default, default),
                                                new MenuItem(default, "印鑑未完成比例", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryMonthSheet4", false, default, default, default, default, default, default),

                                            }),
                                        new MenuItem(default, "2540未扣帳查詢", default, default, "Do2540.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "大額查詢", default, SvgIcon.Data.ToString(), "/InBound/LargeQREnquiry", false, default, default, default, default, default, default),
                                        new MenuItem(default, "當日印鑑剔退查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQuerySealReject", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "分行作業監控", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "分行票據確認", default, default, "check_local_status_branch1.jsp?viewType=2", false, default, default, default, default, default, default),
                                        new MenuItem(default, "分行覆核放行", default, default, "check_local_status_branch2.jsp?viewType=2", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "日終作業", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "日終作業確認", default, default, "OneBank/c-check8.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "日終報表更新", default, default, "check_dodayendreport.jsp", false, default, default, default, default, default, default),
                                    }),
                            }),
                        new MenuItem(default, "中心經辦", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                new MenuItem(default, "作業管理", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                        new MenuItem(default, "作業流程監控", default, SvgIcon.Data.ToString(), "/InBound/OperationProcessEnqueryAgent", false, default, default, default, default, default, default),
                                        new MenuItem(default, "業務通訊登打", default, SvgIcon.Data.ToString(), "/InBound/DisplayMessage", false, default, default, default, default, default, default),
                                         new MenuItem(default, "成本分攤維護", default, SvgIcon.Data.ToString(), "/InBound/BillCostApportionMaintain", false, default, default, default, default, default, default),
                                        new MenuItem(default, "核印異常名單維護", default, SvgIcon.Data.ToString(), "/InBound/AbnormalList", false, default, default, default, default, default, default),
                                        new MenuItem(default, "歷史備份查詢", default, SvgIcon.Data.ToString(), "/InBound/HistoryBackupEnquiry", false, default, default, default, default, default, default),
                                        new MenuItem(default, "前置處理監控", default, SvgIcon.Data.ToString(), "/InBound/PreTreatmentEnquiry", false, default, default, default, default, default, default),

                                    }),
                                new MenuItem(default, "票據審核", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "提回資料補登", default, default, "checkhorkeyin_h_db.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "多項要件審核", default, default, "checkcheckexam_h.htm", false, default, default, default, default, default, default),
                                        new MenuItem(default, "單項要件審核", default, default, "checkcheckexam_v.htm", false, default, default, default, default, default, default),
                                        new MenuItem(default, "審核暫存區", default, default, "checkcheckexam_tmp.htm", false, default, default, default, default, default, default),
                                        new MenuItem(default, "印鑑核對", default, default, "checksealverifymain.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "大額印鑑核對", default, default, "checksealverify_bigamountmain.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "印鑑整批核可", default, SvgIcon.Data.ToString(), "/InBound/SealBatchApprove2", false, default, default, default, default, default, default),
                                        new MenuItem(default, "預審核退", default, default, "ldap_dao/select.jsp?iMode=0&iMode2=1", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "更正交易", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "例外登打更正", default, default, "ldap_dao/select.jsp?iMode=0&iMode2=2", false, default, default, default, default, default, default),
                                        new MenuItem(default, "MICR金額更正", default, default, "checkhorkeyin_h_9192_db.jsp", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "查詢交易", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "票據資料查詢", default, default, "OneBank/JRQfile3-s.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "當日提回查詢", default, SvgIcon.Data.ToString(), "/InBound/SameDayRetrieveEnquiry", false, default, default, default, default, default, default),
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

                                        new MenuItem(default, "退票資料查詢", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>(){
                                                new MenuItem(default, "當日退票票據/外埠票據", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill1", false, default, default, default, default, default, default),
                                                new MenuItem(default, "歷史退票票據", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBillInfoBK1", false, default, default, default, default, default, default),
                                                new MenuItem(default, "當日退票提示行查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill2", false, default, default, default, default, default, default),
                                                new MenuItem(default, "理由單使用狀況查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBillInfo3", false, default, default, default, default, default, default),
                                            }),

                                        new MenuItem(default, "切結書查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryPledgeSheet1", false, default, default, default, default, default, default),
                                        new MenuItem(default, "切結書影像建檔查詢1", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryPledgeSheet3", false, default, default, default, default, default, default),
                                        new MenuItem(default, "切結書影像建檔查詢2", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryPledgeSheet4", false, default, default, default, default, default, default),
                                        new MenuItem(default, "未收回其他文件查詢", default, default, "OneBank/c-Tio2.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "重提票查詢", default, default, "OneBank/c-check26.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "剔退印鑑查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQuerySealReject3", false, default, default, default, default, default, default),
                                        new MenuItem(default, "交易異常查詢", default, SvgIcon.Data.ToString(), "/InBound/AbnormalTransactionEnquiry", false, default, default, default, default, default, default),
                                        new MenuItem(default, "2540未扣帳查詢", default, default, "Do2540.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "各類報表登打", default, default, "OneBank/ReportKeyin.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "各類報表列印", default, default, "OneBank/PrintReport.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "報表內容維護", default, default, "OneBank/ReportKeyin.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "票據喪失報表", default, default, "OneBank/ReportSearch.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "大額查詢", default, SvgIcon.Data.ToString(), "/InBound/LargeQREnquiry", false, default, default, default, default, default, default),
                                        new MenuItem(default, "臨櫃退票查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill1", false, default, default, default, default, default, default),

                                    }),
                                new MenuItem(default, "分行作業監控", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "分行票據確認", default, default, "check_local_status_branch1.jsp?viewType=2", false, default, default, default, default, default, default),
                                        new MenuItem(default, "分行覆核放行", default, default, "check_local_status_branch2.jsp?viewType=2", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "退票作業", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "退票資料補登", default, default, "checkhorkeyin_h_reject_db.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "理由單列印", default, default, "check_local_status_unlockreject.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "場外退票查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill2", false, default, default, default, default, default, default),
                                          new MenuItem(default, "退票檔上下傳", default, default, "rejectFileUpDownload.htm", false, default, default, default, default, default, default),
                                        new MenuItem(default, "臨櫃退票", default, default, "rejectontime.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "票據喪失臨櫃退票", default, default, "lostrejectontime.jsp", false, default, default, default, default, default, default),
                                         new MenuItem(default, "OneBank/DumpRegionReject.jsp", default, default, "check_local_status_unlockreject.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "退票信封列印", default, default, "OneBank/DumpRejectLetter.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "重印理由單", default, default, "/InBound/ReasonSheetReprint", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "影像建檔作業", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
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
                                new MenuItem(default, "其他交易", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                    {
                                        new MenuItem(default, "票據影像校正", default, default, "SET_XY.jsp", false, default, default, default, default, default, default),
                                    }),
                            }),
                        new MenuItem(default, "中心授權主管", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                            {

                                new MenuItem(default, "工作量月報", default, default, "OneBank/Work-month-s.jsp", false, default, default, default, default, default, default),
                                new MenuItem(default, "工作量查詢", default, default, "OneBank/working.jsp", false, default, default, default, default, default, default),
                                new MenuItem(default, "歷史工作量查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryWorkLoading2", false, default, default, default, default, default, default),
                                new MenuItem(default, "當日工作量查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryWorkLoading1", false, default, default, default, default, default, default),
                                new MenuItem(default, "組別維護", default, SvgIcon.Data.ToString(), "/InBound/BankGroup", false, default, default, default, default, default, default),
                                //new MenuItem
                                //{
                                //    Text = "登打人員鍵檔",
                                //    Url = "check_usermanager_menu.jsp.jsp",
                                //    Disabled = false
                                //},
                                new MenuItem(default, "系統設定", default, SvgIcon.Data.ToString(), "/InBound/PreJobSetting2", false, default, default, default, default, default, default),
                                new MenuItem(default, "單位主管密碼變更", default, default, "changepass.jsp?userID_Check=<%=userID_Check%", false, default, default, default, default, default, default),
                                 new MenuItem(default, "登打作業", true, SvgIcon.Menu.ToString(), default, true, default, default, default, default, default, new List<MenuItem>()
                                    {
                                           new MenuItem(default, "資料登打", default, default, "checkhorkeyin_h_db.jsp", true, default, default, default, default, default, default),
                                           new MenuItem(default, "登打更正", default, default, "ldap_dao/select3.jsp", true, default, default, default, default, default, default),
                                    }),

                            }),
                        new MenuItem(default, "分行主管", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                new MenuItem(default, "日常作業", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>(){
                                        //new MenuItem
                                        //{
                                        //    Text = "覆核放行",
                                        //    Url = "check_local_status_branch2.jsp",
                                        //    Disabled = false
                                        //},
                                        new MenuItem(default, "覆核放行", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>()
                                            {
                                                new MenuItem(default, "不退票票據", default, default, "", false, default, default, default, default, default, default),
                                                new MenuItem(default, "退票票據", default, default, "", false, default, default, default, default, default, default),
                                                new MenuItem(default, "取消退票票據", default, default, "", false, default, default, default, default, default, default),
                                                new MenuItem(default, "取消兌付票據", default, default, "", false, default, default, default, default, default, default),
                                                new MenuItem(default, "承兌匯票(不退票票據)", default, default, "", false, default, default, default, default, default, default),
                                                 new MenuItem(default, "承兌匯票(退票票據)", default, default, "", false, default, default, default, default, default, default),
                                            }),
                                        new MenuItem(default, "提回票據查詢", default, default, "check_local_status_ck05.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "交易異常查詢", default, SvgIcon.Data.ToString(), "/InBound/AbnormalTransactionEnquiry", false, default, default, default, default, default, default),
                                        new MenuItem(default, "日終結帳", default, default, "OneBank/d-check3.jsp", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "查詢交易", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>(){
                                        new MenuItem(default, "票據資料查詢", default, default, "OneBank/JRQfile2-s.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "當日提回查詢", default, SvgIcon.Data.ToString(), "/InBound/SameDayRetrieveEnquiry", false, default, default, default, default, default, default),

                                        new MenuItem(default, "退票資料查詢", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>(){
                                                new MenuItem(default, "當日退票票據/外埠票據", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill1", false, default, default, default, default, default, default),
                                                new MenuItem(default, "歷史退票票據", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBillInfoBK1", false, default, default, default, default, default, default),
                                                new MenuItem(default, "當日退票提示行查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill2", false, default, default, default, default, default, default),
                                                new MenuItem(default, "理由單使用狀況查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBillInfo3", false, default, default, default, default, default, default),
                                            }),
                                        new MenuItem(default, "切結書查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryPledgeSheet2", false, default, default, default, default, default, default),
                                        new MenuItem(default, "重提票查詢", default, default, "OneBank/c-check26.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "剔退印鑑查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQuerySealReject2", false, default, default, default, default, default, default),
                                        new MenuItem(default, "當日提回查詢", default, default, "OneBank/c-check11.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "臨櫃退票查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill1", false, default, default, default, default, default, default),
                                        new MenuItem(default, "大額查詢", default, SvgIcon.Data.ToString(), "/InBound/LargeQREnquiry", false, default, default, default, default, default, default),
                                        new MenuItem(default, "託收虛帳號查詢", default, SvgIcon.Data.ToString(), "/InBound/FakeBankAccountEnquiry", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "其他交易", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>(){
                                        new MenuItem(default, "票據影像校正", default, default, "SET_XY.jsp", false, default, default, default, default, default, default),

                                    })
                        }),
                        new MenuItem(default, "分行經辦", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                new MenuItem(default, "日常作業", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>(){
                                        new MenuItem(default, "核退票據確認", default, default, "check_local_status_branch1.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "提回票據查詢", default, default, "check_local_status_ck05.jsp", false, default, default, default, default, default, default),
                                         new MenuItem(default, "臨櫃退票", default, default, "rejectontime.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "票據喪失臨櫃退票", default, default, "lostrejectontime.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "日終結帳", default, default, "OneBank/d-check3.jsp", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "查詢交易", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>(){
                                        new MenuItem(default, "票據資料查詢", default, default, "OneBank/JRQfile2-s.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "當日提回查詢", default, SvgIcon.Data.ToString(), "/InBound/SameDayRetrieveEnquiry", false, default, default, default, default, default, default),
                                        new MenuItem(default, "退票資料查詢", true, SvgIcon.Menu.ToString(), default, false, default, default, default, default, default, new List<MenuItem>(){
                                                new MenuItem(default, "當日退票票據/外埠票據", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill1", false, default, default, default, default, default, default),
                                                new MenuItem(default, "歷史退票票據", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBillInfoBK1", false, default, default, default, default, default, default),
                                                new MenuItem(default, "當日退票提示行查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill2", false, default, default, default, default, default, default),
                                                new MenuItem(default, "理由單使用狀況查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBillInfo3", false, default, default, default, default, default, default),
                                            }),
                                        new MenuItem(default, "切結書查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryPledgeSheet2", false, default, default, default, default, default, default),
                                        new MenuItem(default, "重提票查詢", default, default, "OneBank/c-check26.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "剔退印鑑查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQuerySealReject2", false, default, default, default, default, default, default),
                                        new MenuItem(default, "臨櫃退票查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryRejectBill1", false, default, default, default, default, default, default),
                                        new MenuItem(default, "大額查詢", default, SvgIcon.Data.ToString(), "/InBound/LargeQREnquiry", false, default, default, default, default, default, default),
                                        new MenuItem(default, "託收虛帳號查詢", default, SvgIcon.Data.ToString(), "/InBound/FakeBankAccountEnquiry", false, default, default, default, default, default, default),
                                    }),
                                new MenuItem(default, "其他交易", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>(){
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
                        new MenuItem(default, "代中心分行", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                                        new MenuItem(default, "掃描監控", default, default, "OneBank/c-check6-all.jsp", false, default, default, default, default, default, default),
                                        new MenuItem(default, "理由單列印", default, default, "check_local_status_unlockreject.jsp", false, default, default, default, default, default, default),
                                         new MenuItem(default, "重印理由單", default, SvgIcon.Data.ToString(), "/InBound/ReasonSheetReprint", false, default, default, default, default, default, default),
                                        new MenuItem(default, "承兌匯票建檔", default, default, "SealUpdateExKey2.jsp?OperationType=0", false, default, default, default, default, default, default),
                                        new MenuItem(default, "切結書查詢", default, SvgIcon.Data.ToString(), "/InBound/BCPQueryPledgeSheet1", false, default, default, default, default, default, default),
                                        new MenuItem(default, "切結書補建檔", default, default, "OneBank/c-sealU.jsp", false, default, default, default, default, default, default),
                            }),
                        new MenuItem(default, "洗錢防制中心", true, SvgIcon.Menu.ToString(), default, default, default, default, default, default, default, new List<MenuItem>() {
                               new MenuItem(default, "票據資料查詢", default, default, "OneBank/JRQfile3-s.jsp", false, default, default, default, default, default, default),
                            })
                })
            };


            return MenuItems;
        }

        [HttpGet]
        public List<Tuple<string, string>> GetMenuItemDetail(string menuID) //20240812_David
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
}
