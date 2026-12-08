using FCB_BroadCast_Api.Models;

namespace FCB_BroadCast_Api.OutputModels
{
    public class MsgResult_Model : Result_Model
    {
        public List<Sendmessage> list { get; set; } = new();
    }
}
