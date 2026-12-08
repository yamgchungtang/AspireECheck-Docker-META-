using FCB_BroadCast_Api.InputModels;
using FCB_BroadCast_Api.Models;
using FCB_BroadCast_Api.Repository;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.SignalR;
using System.Text.RegularExpressions;
using NLog;

namespace FCB_BroadCast_Api.Hubs
{
    public class BroadCastHub : Hub
    {
        private readonly Logger _logger = LogManager.GetCurrentClassLogger();
        private readonly DbConnection_Repository DbConn = new();
        public async Task Send(InputMessageDt input)
        {
            var DateNow = DateTime.Now;
            var msg = new Sendmessage()
            {
                CToBranch = input.CToBranch,
                CSource = input.CSource,
                CTitle = input.CTitle,
                CContent = input.CContent,
                CTime = DateNow
            };
            DbConn.SendMessage(msg);
            string cTime = DateNow.ToString("yyyy/MM/dd HH:mm:ss");
            await Clients.Group(input.CToBranch).SendAsync("send", input.CSource, input.CToBranch, input.CTitle, input.CContent, cTime);
        }
        public async Task<string> AddGroup(string BranchId, string MachineName)
        {
            //測試用Validation
            if (BranchId.Length > 10)
            {
                _logger.Error("BranchId大於10碼");
                return "BranchId大於10碼";
            }
            else if (MachineName.Length > 25)
            {
                _logger.Error("MachineName大於25碼");
                return "MachineName大於25碼";
            }
            else if (ValidIsHtml(BranchId))
            {
                _logger.Error("BranchId不能有標點符號");
                return "BranchId不能有標點符號";
            }
            else if (ValidIsHtml(MachineName)) 
            {
                _logger.Error("MachineName不能有標點符號");
                return "MachineName不能有標點符號"; 
            }
            /*/
            DateTime DateNow = DateTime.Now;
            var feature = Context.Features.Get<IHttpConnectionFeature>();
            string MachineIP = "";
            if (feature != null) MachineIP = $"{feature.RemoteIpAddress}";
            if (MachineIP == "::1") MachineIP = "localhost";
            UserDatum user = new()
            {
                MachineName = MachineName,
                MachineIp = MachineIP,
                Branch = BranchId,
                CreateTime = DateNow,
                UpdateTime = DateNow
            };
            DbConn.AddUser(user);
            //*/
            await Groups.AddToGroupAsync(Context.ConnectionId, BranchId);
            return "";
            //AddGroupList(Context.ConnectionId, MachineName, MachineIP, DateNow);
        }
        /*/
        private List<GroupData> GroupList = new();
        private void AddGroupList(string ConnectionId, string MachineName, string MachineIP, DateTime DateNow)
        {
            GroupData groupData = new GroupData
            {
                ConnectionId = ConnectionId,
                MachineName = MachineName,
                MachineIP = MachineIP,
                Time = DateNow
            };
            GroupList.Add(groupData);
        }
        //*/
        private bool ValidIsHtml(string testWord)
        {
            var result = false;
            string originalString = testWord + "";
            //string pattern = @"[~!@#$%^&*()_+=\-`\[\]{}';:"".,<>/?\|]";
            string pattern = @"[~!@#$%^&*()_+=\`\[\]{}';:"".,<>/?\|]";
            string test_result = Regex.Replace(originalString, pattern, "").Trim();
            if (originalString.Length != test_result.Length)
            {
                result = true;
            }
            return result;
        }
        //EndLine==================
    }
}
