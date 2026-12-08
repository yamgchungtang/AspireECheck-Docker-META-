
//using Swashbuckle.AspNetCore.Filters;

namespace NIBankAttendance.InputModels
{
    public class AuditData /*: IExamplesProvider<AuditData>*/
    {
        /// <summary>
        /// Tag value
        /// </summary>
        public string tag { get; set; } = "";
        /// <summary>
        /// value
        /// </summary>
        public string value { get; set; } = "";

        public AuditData GetExamples()
        {
            return new AuditData()
            {
                tag = "Greeting",
                value = "Hello DotNetNakama",
            };
        }
    }
}
