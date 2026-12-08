using NIAdminV1.Identity;
using NIAdminV1.Models;
using NIAdminV1.OutputModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Primitives;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using StackExchange.Redis;
using System.Collections.Generic;
using System.Collections.Specialized;
using static System.Net.Mime.MediaTypeNames;

namespace NIAdminV1.Common
{
	public interface IDecisionService
    {
		public Task<ActionResult<IEnumerable<GenericDecision>>> GetGenericDecisions();
		public Task<ActionResult<GenericDecision?>> FindByURL(string strUrl);
		public Task<ActionResult<GenericDecision?>> FindByID(long id);
		public Task<bool> PutGenericDecisions(long id, GenericDecision genericDecisionp);
		public Task<bool> PostGenericDecision(GenericDecision genericDecision);

		public Task<bool> DeleteGenericDecision(long id);

		public List<string> AllowRoles(string Req_Path, int nMode);
		public bool IsRoleAllowed(string Req_Path, string sRole);
		public bool IsRoleNotAllowed(string Req_Path, string sRole);

		public bool ActionPermissionByFEEL(string Username, string Req_Path);
		//public bool DocPermissionByFEEL(string Username, string Req_Path, Doc doc);
		public int PdfFillByFEEL(string Username, string Req_Path, byte[] pdf);

		public int PdfEntryByFEEL(string Username, string Req_Path, byte[] pdf);

		public int HtmlEntryByFEEL(string Username, string Req_Path);


        public bool evaluateUnaryTests(String expression, Dictionary<string, object> variables);

        public object evaluateSimpleExpressions(String expression, Dictionary<string, object> variables);

        public object evaluateExpression(String expression, Dictionary<string, object> variables);

		public object evaluateDecision(String decision, Dictionary<string, object> inputVariables, Dictionary<String, Object> decisionResultVariables);


    }

	public class DecisionService : IDecisionService
    {
		private readonly Identity_DbContext _context;
        //----------
        private readonly IRedisHelper _Redis;
        //----------
        private readonly IAccountService _accountService;
        //----------
        private readonly UserManager<Custom_IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly SignInManager<Custom_IdentityUser> _signInManager;


        public DecisionService(UserManager<Custom_IdentityUser> userManager, RoleManager<IdentityRole> roleManager, SignInManager<Custom_IdentityUser> signInManager, Identity_DbContext context, IRedisHelper redis, IAccountService accountService)
        {
            _context = context;
            //----------
            _Redis = redis;
            //----------
            _accountService = accountService;
            //----------
            _userManager = userManager;
			_roleManager = roleManager;
			_signInManager = signInManager;
        }
        //----------//----------//----------//----------//----------//
        public async Task<ActionResult<IEnumerable<GenericDecision>>> GetGenericDecisions()
		{
			var list = await _context.GenericDecisions.OrderBy(e => e.Id).ToListAsync();


			foreach (var one in list)
			{
				var strOne = JsonConvert.SerializeObject(one);


				_Redis.HashSet("GenericDecisions", one.ActionURL, strOne);
			}


			return list;
		}

		public async Task<ActionResult<GenericDecision?>> FindByURL(string strUrl)
		{
			var ret = _Redis.HashGet("GenericDecisions", strUrl);


            if ((ret != null) && (ret != ""))
            {
                GenericDecision pendModel = JsonConvert.DeserializeObject<GenericDecision>(ret);


				return pendModel;
			}
			else
			{
				var one = await _context.GenericDecisions.FirstAsync(e => e.ActionURL == strUrl);
                //----------
                var strOne = JsonConvert.SerializeObject(one);


				_Redis.HashSet("GenericDecisions", strUrl, strOne);


				return one;
			}
		}
		public async Task<ActionResult<GenericDecision?>> FindByID(long id)
		{
			if (_context.GenericDecisions == null)
				return null;
			else
            {
                var decision = await _context.GenericDecisions.FindAsync(id);


                if (decision == null)
                    return null;
                else
                {
                    var strOne = JsonConvert.SerializeObject(decision);


                    _Redis.HashSet("GenericDecisions", decision.ActionURL, strOne);
                }


                return decision;
            }
        }
        //----------//----------//----------//
        public async Task<bool> PutGenericDecisions(long id, GenericDecision genericDecision)
		{
			if (id != genericDecision.Id)
                return false;
			else
            {
                _context.Entry(genericDecision).State = EntityState.Modified;

                try
                {
                    await _context.SaveChangesAsync();
                    //----------//----------//----------//----------//----------//
                    var strOne = JsonConvert.SerializeObject(genericDecision);


                    _Redis.HashSet("GenericDecisions", genericDecision.ActionURL, strOne);
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!GenericDecisionExists(id))
                        return false;
                    else
                        throw;
                }


                return false;
            }
		}
		public async Task<bool> PostGenericDecision(GenericDecision genericDecision)
		{
			if (_context.GenericDecisions == null)
                return false;
			else
            {
				try
				{
					_context.GenericDecisions.Add(genericDecision);


					await _context.SaveChangesAsync();
                    //----------//----------//----------//----------//----------//
                    var strOne = JsonConvert.SerializeObject(genericDecision);


					_Redis.HashSet("GenericDecisions", genericDecision.ActionURL, strOne);
				}
				catch (DbUpdateConcurrencyException)
                {
                    return false;
                }


				return true;
            }
        }
		public async Task<bool> DeleteGenericDecision(long id)
		{
			if (_context.GenericDecisions == null)
                return false;
			else
            {
                var genericDecision = await _context.GenericDecisions.FindAsync(id);


                if (genericDecision == null)
                    return false;
				else
                {
                    try
                    {
                        _context.GenericDecisions.Remove(genericDecision);

                        await _context.SaveChangesAsync();
                    }
                    catch (Exception ex)
                    {
                        await _Redis.HashDeleteAsync("GenericDecisions", genericDecision.ActionURL);
                    }


                    return true;
                }
            }
        }
        //----------//----------//----------//----------//
        public List<string> AllowRoles(string Req_Path, int nMode)
        {
            List<string> listResult = new();
            //----------
            bool bResult = true;


            try
            {
                var keys = _Redis.HashKeys("GenericDecisions");


                //if ((keys == null) || (keys.Count <= 0))
                //{
                    var v = GetGenericDecisions().Result;
                    
                    
                    keys = _Redis.HashKeys("GenericDecisionss");
                //}

                foreach (var key in keys)
                {
                    var sKey = key.ToUpper();
                    //----------
                    var value = _Redis.HashGet("GenericDecisions", key);
                    //----------
                    string? ActionURL = null;
                    //----------
                    GenericDecision pdModel = JsonConvert.DeserializeObject<GenericDecision>(value);


                    ActionURL = pdModel.ActionURL;
                    ActionURL = ActionURL.ToUpper();

                    if (ActionURL != null)
                    {
                        var sReqPath = Req_Path.ToUpper();


                        if (ActionURL.EndsWith('*'))
                        {
                            string sValue = ActionURL.TrimEnd('*');


                            if (sReqPath.StartsWith(sValue))
                            {
                                string ActionAcceptRoles = "";


                                if ((value != null) && (value != ""))
                                {
                                    GenericDecision pendModel = JsonConvert.DeserializeObject<GenericDecision>(value);


                                    ActionURL = pendModel.ActionURL;
                                    //----------
                                    ActionAcceptRoles = pendModel.ActionAcceptRoles;
                                }
                                //----------//----------//----------//----------//----------//
                                var re = ActionAcceptRoles.Split(",");


                                listResult = re.ToList();
                            }

                            if (bResult)
                                break;
                        }
                        else
                        {
                            if (sReqPath == ActionURL)
                            {
                                string ActionAcceptRoles = "";


                                if ((value != null) && (value != ""))
                                {
                                    GenericDecision pendModel = JsonConvert.DeserializeObject<GenericDecision>(value);


                                    ActionURL = pendModel.ActionURL;
                                    //----------
                                    ActionAcceptRoles = pendModel.ActionAcceptRoles;
                                }

                                listResult = ActionAcceptRoles.Split(",").ToList();
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                //Code Enter Here
            }

            if (nMode == 1) // positive only
            {
                List<string> listResult1 = new();


                foreach (var item in listResult)
                {
                    if (item.StartsWith("-"))
                    {
                        //Code Enter Here
                    }
                    else
                        listResult1.Add(item);
                }

                listResult = listResult1;
            }
            else if (nMode == 2) // negative only
            {
                List<string> listResult1 = new();


                foreach (var item in listResult)
                {
                    if (item.StartsWith("-"))
                        listResult1.Add(item);
                    else
                    {
                        //Code Enter Here
                    }
                }

                listResult = listResult1;
            }


            return listResult;
        }


        public bool IsRoleAllowed(string Req_Path, string sRole)
		{
			List<string> roles = AllowRoles(Req_Path, 1);


			if (roles.Count <= 0)
                return true;
			else
                return roles.Contains(sRole);
		}
		public bool IsRoleNotAllowed(string Req_Path, string sRole)
		{
			List<string> roles = AllowRoles(Req_Path, 2);


			if (roles.Count <= 0)
                return false;
			else
                return roles.Contains(sRole);
        }
        //----------//----------//----------//----------//
        /// <summary>
        /// Each claim type has a single value or the first is taken.
        /// </summary>
        /// <param name="Req_Path"></param>
        /// <returns></returns>
        public bool ActionPermissionByFEEL(string Username,string Req_Path)
		{
            Req_Path = MatchedReqPath(Req_Path);


            if (Req_Path == "")
                return true;
            else
            {
                bool bRet = false;
                //----------
                var decision = _context.GenericDecisions.FirstAsync(e => e.ActionURL == (Req_Path)).Result;
                //----------
                Dictionary<string, string> dic = new();
                //----------
                var listParam = decision.Params.Split(";");
                //-----
                int index = 0;


                foreach (var item in listParam)
                {
                    index++;
                    //----------//----------//----------//----------//----------//
                    string dicTag = "X" + index;
                    //----------
                    string strClaimValues = "";


                    strClaimValues = _accountService.GetUserClaim(Username, item).Result;
                    //----------
                    string strClaim0 = strClaimValues.Split(",")[0];


                    if (strClaimValues != null)
                        dic.Add(dicTag, strClaim0);
                }
                //----------//----------//----------//----------//----------//
                Dictionary<string, object> objectDictionary = dic.ToDictionary(kvp => kvp.Key, kvp => (object)kvp.Value);
                //----------
                var resolve = evaluateExpression(decision.FEELExp, objectDictionary);


                if (resolve.ToString() == "true")
                    return true;
                else
                    return false;
            }
		}
        //----------//----------//----------//
		/// <summary>
		/// f.fieldid, u.claim
		/// </summary>
		/// <param name="Username"></param>
		/// <param name="Req_Path"></param>
		/// <param name="pdf"></param>
		/// <returns></returns>
        public int PdfFillByFEEL(string Username, string Req_Path, byte[] pdf)
		{
			int ret = 0;


            return ret;
		}

        /// <summary>
        /// field id, p.claim
        /// </summary>
        /// <param name="Username"></param>
        /// <param name="Req_Path"></param>
        /// <param name="pdf"></param>
        /// <returns></returns>
        public int PdfEntryByFEEL(string Username, string Req_Path, byte[] pdf)
        {
            int ret = 0;


            return ret;
        }
		/// <summary>
		/// u.claim,  url.item,id, 
		/// </summary>
		/// <param name="Username"></param>
		/// <param name="Req_Path"></param>
		/// <returns></returns>
        public int HtmlEntryByFEEL(string Username, string Req_Path)
        {
            int ret = 0;


            return ret;
        }
        //----------//----------//----------//----------//
        public bool evaluateUnaryTests(String expression, Dictionary<string, object> variables) //: Evaluates a FEEL unary test expression and returns a boolean value.
        {
			bool ret = true;


			return true;
		}

        public object evaluateSimpleExpressions(String expression, Dictionary<string, object> variables)  // : Evaluates a simple FEEL expression and returns a value.
        {
			return new object();
		}
        public object evaluateExpression(String expression, Dictionary<string, object> variables) //: Evaluates a FEEL expression and returns a value.
        {
            return new object();
        }

        public object evaluateDecision(String decision, Dictionary<string, object> inputVariables, Dictionary<String, Object> decisionResultVariables) //: Evaluates a DMN decision table and returns the result.
        {
            return new object();
        }
        //----------//----------//----------//----------//----------//
        private bool GenericDecisionExists(long id)
		{
			return (_context.GenericDecisions?.Any(e => e.Id == id)).GetValueOrDefault();
		}

        private string MatchedReqPath(string Req_Path)
		{
            bool bResult = true;


            try
            {
                var keys = _Redis.HashKeys("GenericDecisions");


                //if ((keys == null) || (keys.Count <= 0))
                //{
                    var v = GetGenericDecisions().Result;


                    keys = _Redis.HashKeys("GenericDecisionss");
                //}

                foreach (var key in keys)
                {
                    var sKey = key.ToUpper();
                    //----------
                    var value = _Redis.HashGet("GenericDecisions", key);
                    //----------
                    string? ActionURL = null;
                    //----------
                    GenericDecision pdModel = JsonConvert.DeserializeObject<GenericDecision>(value);


                    ActionURL = pdModel.ActionURL;
                    ActionURL = ActionURL.ToUpper();

                    if (ActionURL != null)
                    {
                        var sReqPath = Req_Path.ToUpper();


                        if (ActionURL.EndsWith('*'))
                        {
                            string sValue = ActionURL.TrimEnd('*');


                            if (sReqPath.StartsWith(sValue))
                            {
                                string ActionAcceptRoles = "";


                                if ((value != null) && (value != ""))
                                {
                                    GenericDecision pendModel = JsonConvert.DeserializeObject<GenericDecision>(value);


                                    ActionURL = pendModel.ActionURL;


									return ActionURL;
                                }
                            }
                        }
                        else
                        {
                            if (sReqPath == ActionURL)
                            {
                                string ActionAcceptRoles = "";


                                if ((value != null) && (value != ""))
                                {
                                    GenericDecision pendModel = JsonConvert.DeserializeObject<GenericDecision>(value);


                                    ActionURL = pendModel.ActionURL;


                                    return ActionURL;
                                }

                            }
                        }
                    }
                }


                return "";
            }
            catch (Exception ex)
            {
                //Code Enter Here
            }


            return "";
		}
    }
}
