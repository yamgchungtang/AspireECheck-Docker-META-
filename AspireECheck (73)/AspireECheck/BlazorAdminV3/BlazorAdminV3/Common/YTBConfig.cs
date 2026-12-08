using BlazorAdminV3.Common;
//using Humanizer;
using System.Xml.Linq;

namespace BlazorAdminV3.Common
{
    public interface IYTBConfig
    {
        public string Get(string str);

        public IConfigurationSection GetSection(string strSection);

        public string GetConnectionString(string strConnection/* "YTDB_Connection"*/);

        string this[string key] { get; }

    }
    public class YTBConfig : IYTBConfig
    {

        private readonly IConfiguration _config;

        private string machineName = "";  // returns the computer's NetBIOS name

        private string FQDN = "";  // By adding a domain suffix to the hostname you can resolve your computer's IP address across LANs / on the internet.

        public YTBConfig(IConfiguration config)
        {
            _config = config;

            machineName = System.Environment.MachineName;  // returns the computer's NetBIOS name

            FQDN = System.Net.Dns.GetHostName();  // By adding a domain suffix to the hostname you can resolve your computer's IP address across LANs / on the internet.


        }

        public string Get(string str)
        {
            if (_config["UsingYTBConfig"] == "1")
            {
                return YTBGet(str);
            }
            else
            {
                string sret = _config[str];
                return sret;
            }
        }

        public IConfigurationSection GetSection(string strSection)
        {
            if (_config["UsingYTBConfig"] == "1")
            {
                var section = _config.GetSection(machineName);
                if (section != null)
                {
                    var v1 = section.GetSection(strSection);
                    return v1;

                }
                else
                {
                    var sec = _config.GetSection(strSection);
                    return sec;
                }
            }
            {
                var sec = _config.GetSection(strSection);
                return sec;
            }
        }

        public string GetConnectionString(string strConnection/* "YTDB_Connection"*/)
        {
            if (_config["UsingYTBConfig"] == "1")
            {
                var section = _config.GetSection(machineName);
                if (section != null)
                {
                    var v1 = section.GetSection("ConnectionStrings");
                    return v1[strConnection];

                }
                else
                {
                    var sec = _config.GetSection("ConnectionStrings");

                    return sec[strConnection];
                }
            }
            else
            {
                var sec = _config.GetSection("ConnectionStrings");

                return sec[strConnection];
            }
        }

        public string this[string key]
        {
            get => Get(key);
        }

        //public int this[string key]
        //{
        //	get => dict[key];
        //	set => dict[key] = value;
        //}

        private string YTBGet(string str)
        {
            var section = _config.GetSection(machineName);
            if (section != null)
            {
                var v1 = section[str];
                if (v1 != null) return v1;
                else return _config[str];
            }
            else
            {
                string sret = _config[str];
                return sret;
            }

            return "";
        }
    }
}
