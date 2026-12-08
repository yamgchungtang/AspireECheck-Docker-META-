using FCB_SignalR_WPF.Models;
using System.Collections.Generic;

namespace FCB_SignalR_WPF.OutputModels
{
    public class MsgResult_Model : Result_Model
    {
        public List<BroadCast_Model> list { get; set; } = new();
    }
}
