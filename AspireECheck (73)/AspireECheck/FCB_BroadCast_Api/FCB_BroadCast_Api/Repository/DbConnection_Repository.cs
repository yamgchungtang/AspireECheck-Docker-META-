using FCB_BroadCast_Api.Models;
using FCB_BroadCast_Api.Common;
using System.Text;
using NLog;
using FCB_BroadCast_Api.OutputModels;
using System.Xml;
using Newtonsoft.Json;
using System.Web;

namespace FCB_BroadCast_Api.Repository
{
    public class DbConnection_Repository
    {
        //private readonly FCB_BroadCastContext DbContext = new();
        private readonly Logger _logger = LogManager.GetCurrentClassLogger();
        private readonly string ApiUrl = new MySetting().ApiUrl;
        public async Task<Result_Model> SendMessage(Sendmessage input)
        {
            Result_Model result = new();
            try
            {
                string sqlstr = 
                    @"insert into ""sendmessages"" " +
                    "(cToBranch,cSource,cTitle,cContent,cTime) " +
                    "values " +
                    $"('{input.CToBranch}','{input.CSource}','{input.CTitle}','{input.CContent}','{input.CTime.ToString("yyyy-MM-dd HH:mm:ss")}')";
                var base64 = EncodeBase64(sqlstr);
                //
                using HttpClient httpClient = new();
                //使用header
                //httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "");
                //httpClient.DefaultRequestHeaders.Add("cmd", "Content");
                //httpClient.DefaultRequestHeaders.Add("sqlQuery", base64);
                //httpClient.DefaultRequestHeaders.TryAddWithoutValidation("sqlQuery", HttpUtility.HtmlEncode(sqlstr));
                //httpClient.DefaultRequestHeaders.Add("json", "1");
                var Url = $"{ApiUrl}/EBagWeb/db2xml/Run.jsp?cmd=Content&sqlQuery={sqlstr}&json=1";
                StringContent content = new("", Encoding.UTF8, "application/json");
                using HttpResponseMessage response = 
                    await httpClient.PostAsync(Url, content);
                //Result
                if (response.IsSuccessStatusCode)
                {
                    string res = await response.Content.ReadAsStringAsync();
                    List<TestResult> testResult= new();
                    testResult = JsonConvert.DeserializeObject<List<TestResult>>(res) ?? new();
                    result.errorCode = "0";
                    foreach (var item in testResult)
                    {
                        result.message = item.result;
                    }
                }
                else
                {
                    _logger.Trace($"無法寫入{sqlstr}");
                    _logger.Error((int)response.StatusCode + "," + response.RequestMessage);
                }
            }
            catch (Exception ex)
            {
                result.errorCode = "9";
                result.message = ex.Message;
                _logger.Error(ex.ToString());
            }
            return result;            
        }
        /*/
        public string AddUser(UserDatum user)
        {
            try
            {
                UserDatum? SearchData = DbContext.UserData.Where(x => x.MachineName == user.MachineName).FirstOrDefault();
                if (SearchData == null)
                {
                    DbContext.UserData.Add(user);
                    DbContext.SaveChanges();
                }
                else
                {
                    SearchData.Branch = user.Branch;
                    SearchData.MachineIp = user.MachineIp;
                    SearchData.UpdateTime = user.UpdateTime;
                    DbContext.SaveChanges();
                }
                return "OK";
            }
            catch (Exception ex)
            {
                return ex.ToString();
            }
        }
        //*/
        public async Task<MsgResult_Model> LoadMessage(List<string> CSource, string Branch)
        {
            /*/
            var query = DbContext.SendMessages
                .Where(x => x.CToBranch == Branch
                    && CSource.Contains(x.CSource ?? "")
                    && x.CTime > Today_morning
                    && x.CTime < Today_night)
                .OrderByDescending(x => x.CTime);
            List<Sendmessage> list = query.ToList();
            //*/
            MsgResult_Model result = new();
            try
            {
                var lastMonth = DateTime.Today.AddMonths(-1);
                string Today_morning = lastMonth.ToString("yyyy-MM-dd 00:00:00");
                //string Today_morning = DateTime.Now.ToString("yyyy-MM-dd 00:00:00");
                string Today_night = DateTime.Now.ToString("yyyy-MM-dd 23:59:59.999");
                var cSourceStr = "";
                foreach(var item in CSource)
                {
                    cSourceStr += $"'{item}',";
                }
                if (CSource.Count > 0)
                    cSourceStr = cSourceStr.Substring(0, cSourceStr.Length - 1);
                var sqlstr = @"select * from ""sendmessages"" " +
                    $"where cToBranch = '{Branch}' " +
                    $"and cSource in ({cSourceStr}) " +
                    $"and cTime > '{Today_morning}' " +
                    $"and cTime < '{Today_night}' " +
                    $"order by cTime desc".Trim();
                var base64 = EncodeBase64(sqlstr);

                //抓資料
                using HttpClient httpClient = new();
                //使用header
                //httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "");
                httpClient.DefaultRequestHeaders.Add("cmd", "Content");
                httpClient.DefaultRequestHeaders.Add("sqlQuery", sqlstr);
                httpClient.DefaultRequestHeaders.Add("json", "1");
                //var Url = $"{ApiUrl}/EBagWeb/db2xml/Run.jsp?cmd=Content&sqlQuery={sqlstr}&json=1";
                //
                HttpContent content = new StringContent("", Encoding.UTF8, "application/json");
                using HttpResponseMessage response = 
                    await httpClient.PostAsync($"{ApiUrl}/EBagWeb/db2xml/Run.jsp", content);
                //結果
                if (response.IsSuccessStatusCode)
                {
                    string res = await response.Content.ReadAsStringAsync();
                    //string xml = JsonConvert.DeserializeObject<string>(res) + "";
                    //result.list = XmlToList(xml);
                    result.list = JsonConvert.DeserializeObject<List<Sendmessage>>(res) ?? new();
                }
                else
                {
                    result.errorCode = response.StatusCode + "";
                    result.message = response.RequestMessage + "";
                    _logger.Trace($"無法寫入{sqlstr}");
                    _logger.Error((int)response.StatusCode + "," + response.RequestMessage);
                }
            }
            catch (Exception ex)
            {
                result.errorCode = "9";
                result.message = ex.Message;
                _logger.Error(ex.ToString());
            }
            return result;
        }
        private List<Sendmessage> XmlToList(string xml)
        {
            var result = new List<Sendmessage>();
            try
            {
                XmlDocument xmlDoc = new();
                xmlDoc.LoadXml(xml);
                XmlNodeList xmlNodeList = xmlDoc.ChildNodes;
                foreach (XmlNode item in xmlNodeList)
                {
                    Sendmessage message = new()
                    {
                        CToBranch = item["cToBranch"] + "",
                        CSource = item["cSource"] + "",
                        CTitle = item["cTitle"] + "",
                        CContent = item["cContent"] + "",
                        CTime = DateTime.Parse(item["cTime"] + "")
                    };
                    result.Add(message);
                }
            }
            catch (Exception ex)
            {
                _logger.Trace(xml);
                _logger.Error(ex.ToString());
            }
            return result;
        }
        /// <summary>
        /// Base 64 轉碼
        /// </summary>
        /// <param name="plainText"></param>
        /// <returns></returns>
        public static string EncodeBase64(string plainText)
        {
            var plainTextBytes = Encoding.UTF8.GetBytes(plainText);
            return Convert.ToBase64String(plainTextBytes);
        }

        /// <summary>
        /// Base 64 解碼
        /// </summary>
        /// <param name="base64EncodedData"></param>
        /// <returns></returns>
        public static string DecodeBase64(string base64EncodedData)
        {
            var base64EncodedBytes = Convert.FromBase64String(base64EncodedData);
            return Encoding.UTF8.GetString(base64EncodedBytes);
        }
        public class TestResult
        {
            public string result { get; set; } = "0";
        }
        //End
    }
}
