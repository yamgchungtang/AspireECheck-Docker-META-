using FCB_BroadCast_Api.Hubs;
using FCB_BroadCast_Api.InputModels;
using FCB_BroadCast_Api.Models;
using FCB_BroadCast_Api.OutputModels;
using FCB_BroadCast_Api.Repository;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using NLog;

namespace FCB_Signal_API.Controllers
{
    [Route("/[controller]/[action]")]
    [Produces("application/json")]
    [ApiController]
    public class BroadCastController : ControllerBase
    {
        private readonly Logger _logger = LogManager.GetCurrentClassLogger();
        private IHubContext<BroadCastHub> _broadCastHub;
        public BroadCastController(IHubContext<BroadCastHub> broadCastHub)
        {
            _broadCastHub = broadCastHub;
        }
        [HttpPost]
        public async Task<MsgResult_Model> LoadMessage([FromBody] InputData msg)
        {
            MsgResult_Model result = new();
            try
            {
                var DbConn = new DbConnection_Repository();
                result = await DbConn.LoadMessage(msg.CSources, msg.Branch);
            }
            catch (Exception ex)
            {
                result.errorCode = "9";
                result.message = ex.Message;
                _logger.Error(ex.ToString());
            }
            return result;
        }
        [HttpPost]
        public async Task<string> Send(InputMessageDt input)
        {
            try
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
                var DbConn = new DbConnection_Repository();
                DbConn.SendMessage(msg);
                string cTime = DateNow.ToString("yyyy/MM/dd HH:mm:ss");
                await _broadCastHub.Clients.Group(msg.CToBranch + "").SendAsync("send", msg.CSource, msg.CToBranch, msg.CTitle, msg.CContent, cTime);
                return "OK";
            }
            catch (Exception ex)
            {
                _logger.Error(ex.ToString());
                return ex.Message;
            }
        }        
        //End
    }
}
