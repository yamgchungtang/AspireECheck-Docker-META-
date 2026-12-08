using NIBankAttendance.InputModels;
using NIGateV3._1.InputModels;

#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解

namespace NIGateV3._1.OutputModels
{
    public class UserGridData : EasyUi_Model
    {
        public List<InputUserDt> rows { get; set; } = new List<InputUserDt>();

    }
}
