using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FCB_SignalR_WPF.Models
{
    public class BroadCast_Model
    {
        public int Id { get; set; }
        public string BranchId { get; set; } = "";
        public string MachineId { get; set; } = "";
        public string cSource { get; set; } = "";
        public string cSourceStr
        {
            get
            {
                switch (cSource)
                {
                    case "001":
                        return "001-外匯影像";
                    case "002":
                        return "002-第ｅ個網";
                    case "003":
                        return "003-第ｅ金網";
                    case "004":
                        return "004-第ｅ行動";
                    case "005":
                        return "005-eATM";
                    case "006":
                        return "006-信用狀";
                    default:
                        return "";
                }
            }
        }
        public string cTitle { get; set; } = "";
        public string cContent { get; set; } = "";
        public string cToBranch { get; set; } = "";
        public DateTime cTime { get; set; } = DateTime.Now;
        public string cTimeStr {
            get
            {
                return cTime.ToString("yyyy/MM/dd HH:mm:ss");
            }
        }
    }
}
