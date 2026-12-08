using NIGateV3._1.Common;

namespace NIBankECheck.Common
{
    public class LoadDBString
    {
        public static string LoadDBConection(string name = "YTDB_Connection")
        {
            
                string arg1 = "";
                string arg2 = "";

                IConfiguration configuration0 = new ConfigurationBuilder().AddJsonFile("appsettings.json", true, true).Build();
                YTBConfig ytb4Config = new YTBConfig(configuration0);
                string connectionString0 = /*configuration0*/ytb4Config.GetConnectionString(name/*"YTDB_Connection"*/);

                var list = connectionString0.Split(";");
                foreach (var item in list)
                {
                    if (item.StartsWith("Data Source="))
                    {
                        int len = "Data Source=".Length;
                        arg1 = item.Substring(len);
                    }
                    else if (item.StartsWith("Server="))
                    {
                        int len = "Server=".Length;
                        arg1 = item.Substring(len);
                    }
                    else if (item.StartsWith("User Id="))
                    {
                        int len = "User Id=".Length;
                        arg2 = item.Substring(len);
                    }
                }

                string ps = YTBUserInfo.UserInfo.GetUserValue(arg1, arg2);

                string outSt = "";
                foreach (var item in list)
                {
                    if (item.StartsWith("Abc="))
                    {
                        string newone = "Password=" + ps;
                        outSt += newone + ";";
                    }
                    else
                    {
                        outSt += item + ";";
                    }
                }
            return outSt;
        }

    }
}
