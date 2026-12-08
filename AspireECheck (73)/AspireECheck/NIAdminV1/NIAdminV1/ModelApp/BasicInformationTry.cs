using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;
using NIAdminV1.ModelApp.Common;
using Newtonsoft.Json;
using System.Reflection;
using System.Security.Claims;
using NIAdminV1.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NIAdminV1.Identity;
using StackExchange.Redis;
using System.Transactions;

namespace NIAdminV1.ModelApp
{
    public class BasicInformationTry
    {
        private readonly IRedisHelper _Redis;
        public BasicInformationTry(
           IRedisHelper redis)
        {
            _Redis = redis;
           
        }

        [Required]
        [StringLength(11)]
        [Display(Name = "客戶身分證字號/統一編號")]
        public string IDNumber { get; set; } = "";

        [Required]
        [StringLength(50)]
        [Display(Name = "客戶中文姓名")]
        public string Name { get; set; } = "";

        [Required]
        [StringLength(10)]
        [Display(Name = "客戶英文姓")]
        public string LastName { get; set; } = "";

        [Required]
        [StringLength(50)]
        [Display(Name = "客戶英文名")]
        public string FirstName { get; set; } = "";

        [Required(ErrorMessage = "日期不能為空值")]
        [StringLength(7, MinimumLength = 6, ErrorMessage = "日期格式必須為：0980131")]
        [Display(Name = "出生日期")]
        public string Birthday { get; set; } = "";

        [Required(ErrorMessage = "日期不能為空值")]
        [StringLength(7, MinimumLength = 6, ErrorMessage = "日期格式必須為：0980131")]
        [Display(Name = "發證日期")]
        public string CertificationDay { get; set; } = "";

        [Required]
        [EnumDataType(typeof(CertificationStatus))]
        [Display(Name = "發證狀態")]
        public CertificationStatus CertificationStatus { get; set; }

        [Required]
        [EnumDataType(typeof(CertificationPlace))]
        [Display(Name = "發證地點")]
        public CertificationPlace CertificationPlace { get; set; }

        [Required]
        [EnumDataType(typeof(CertificationPhoto))]
        [Display(Name = "有無照片")]
        public CertificationPhoto CertificationPhoto { get; set; }

        [Required]
        [EnumDataType(typeof(CustomerCountry))]
        [Display(Name = "出生地")]
        public CustomerCountry Birthplace { get; set; }

        [Required]
        [StringLength(6)]
        [Display(Name = "郵遞區號")]
        public string PostalCode { get; set; } = "";

        [Required]
        [StringLength(3)]
        [Display(Name = "縣市")]
        public string City { get; set; } = "";

        [Required]
        [StringLength(3)]
        [Display(Name = "區")]
        public string District { get; set; } = "";

        [Required]
        [StringLength(3)]
        [Display(Name = "里")]
        public string Li { get; set; } = "";

        [Required]
        [StringLength(3)]
        [Display(Name = "鄰")]
        public string Lin { get; set; } = "";

        [Required]
        [Display(Name = "地址")]
        public string Address { get; set; } = "";

        [Required]
        [Display(Name = "通訊地址同戶籍地址")]
        public bool IsAddressIdentical { get; set; }

        [Required]
        [StringLength(6)]
        [Display(Name = "郵遞區號")]
        public string PostalCode2 { get; set; } = "";

        [Required]
        [StringLength(3)]
        [Display(Name = "縣市")]
        public string City2 { get; set; } = "";

        [Required]
        [StringLength(3)]
        [Display(Name = "區")]
        public string District2 { get; set; } = "";

        [Required]
        [Display(Name = "地址")]
        public string Address2 { get; set; } = "";


        //public void SaveToDic(string caseID, Dictionary<string, string> dic)
        //{
        //    Type thisType = GetType();
        //    var pInfos = thisType.GetProperties();
        //    foreach (var propInfo in pInfos)
        //    {
        //        string dn = caseID + "." + thisType.Name;
        //        var propInfoType = propInfo.GetType();
        //        string varName = propInfoType.Name;
        //        dn += "." + varName;
        //        var val = propInfo.GetValue(this);

        //        var strResult = JsonConvert.SerializeObject(val);

        //        dic[dn] = strResult;

        //        //dynamic deserializedObject = JsonConvert.DeserializeObject<dynamic>(strResult);

        //        //propInfo.SetValue(this, deserializedObject);

        //    }
        //}

        //public void ReadFromDic(string caseID, Dictionary<string, string> dic)
        //{
        //    Type thisType = GetType();
        //    var pInfos = thisType.GetProperties();
        //    foreach (var propInfo in pInfos)
        //    {
        //        string dn = caseID + "." + thisType.Name;
        //        var propInfoType = propInfo.GetType();
        //        string varName = propInfoType.Name;
        //        dn += "." + varName;
        //        var val = propInfo.GetValue(this);

        //        var strResult = (string)dic[dn];

        //        //dynamic deserializedObject = JsonConvert.DeserializeObject<dynamic>(strResult);
        //        object deserializedObject = JsonConvert.DeserializeObject(strResult);
        //        propInfo.SetValue(this, deserializedObject);
        //    }
        //}

        //public void SaveToCache(string caseID)
        //{
        //    Type thisType = GetType();
        //    var pInfos = thisType.GetProperties();
        //    foreach (var propInfo in pInfos)
        //    {
        //        string dn = caseID + "." + thisType.Name;
        //        var propInfoType = propInfo.GetType();
        //        string varName = propInfoType.Name;
        //        dn += "." + varName;
        //        var val = propInfo.GetValue(this);

        //        var strResult = JsonConvert.SerializeObject(val);

        //        _Redis.HashSet("WebCache", dn, strResult);
        //    }
        //}

        //public void ReadFromCache(string caseID)
        //{
        //    Type thisType = GetType();
        //    var pInfos = thisType.GetProperties();
        //    foreach (var propInfo in pInfos)
        //    {
        //        string dn = caseID + "." + thisType.Name;
        //        var propInfoType = propInfo.GetType();
        //        string varName = propInfoType.Name;
        //        dn += "." + varName;
        //        var val = propInfo.GetValue(this);

        //        var strResult = _Redis.HashGet("WebCache", dn);
        //        //dynamic deserializedObject = JsonConvert.DeserializeObject<dynamic>(strResult);
        //        object deserializedObject = JsonConvert.DeserializeObject(strResult);
        //        propInfo.SetValue(this, deserializedObject);
        //    }
        //}

        //public void SaveToCacheEx(string caseID)
        //{
        //    Type thisType = GetType();
        //    var pInfos = thisType.GetProperties();
        //    foreach (var propInfo in pInfos)
        //    {
        //        string dn = /*caseID + "." + */thisType.Name;
        //        var propInfoType = propInfo.GetType();
        //        string varName = propInfoType.Name;
        //        dn += "." + varName;
        //        var val = propInfo.GetValue(this);

        //        var strResult = JsonConvert.SerializeObject(val);

        //        _Redis.HashSet("$$" + caseID, dn, strResult);
        //    }
        //}

        //public void ReadFromCacheEx(string caseID)
        //{
        //    Type thisType = GetType();
        //    var pInfos = thisType.GetProperties();
        //    foreach (var propInfo in pInfos)
        //    {
        //        string dn = /*caseID + "." +*/ thisType.Name;
        //        var propInfoType = propInfo.GetType();
        //        string varName = propInfoType.Name;
        //        dn += "." + varName;
        //        var val = propInfo.GetValue(this);

        //        var strResult = _Redis.HashGet("$$" + caseID, dn);
        //        //dynamic deserializedObject = JsonConvert.DeserializeObject<dynamic>(strResult);
        //        object deserializedObject = JsonConvert.DeserializeObject(strResult);
        //        propInfo.SetValue(this, deserializedObject);
        //    }
        //}

    }

    public class ModelCacheBase
    {
        //protected /*readonly*/ IRedisHelper _Redis;
        //public ModelCacheBase(
        //   IRedisHelper redis)
        //{
        //    _Redis = redis;

        //}

        public void SaveToTuple(string caseID, HashSet<Tuple<string, string>> tuples)
        {
            Type thisType = GetType();
            var pInfos = thisType.GetProperties();
            foreach (var propInfo in pInfos)
            {
                string dn = caseID + "." + thisType.Name;
                var propInfoType = propInfo.GetType();
                string varName = propInfoType.Name;
                dn += "." + varName;
                var val = propInfo.GetValue(this);

                var strResult = JsonConvert.SerializeObject(val);


                Tuple<string, string> one = new Tuple<string, string>(dn, strResult);
                tuples.Add(one);
            }
        }
        public void ReadFromTuple(string caseID, HashSet<Tuple<string, string>> tuples)
        {
            Type thisType = GetType();
            var pInfos = thisType.GetProperties();
            foreach (var propInfo in pInfos)
            {
                string dn = caseID + "." + thisType.Name;
                var propInfoType = propInfo.GetType();
                string varName = propInfoType.Name;
                dn += "." + varName;

                try
                {
                    var tuple = tuples.First(e => e.Item1 == dn);
                    var strResult = (string)tuple.Item2;
                    object deserializedObject = JsonConvert.DeserializeObject(strResult);
                    propInfo.SetValue(this, deserializedObject);
                } catch (Exception ex)
                {

                }
            }
        }

        public void SaveToTuple(string caseID, HashSet<Tuple<string, string, string>> tuples)
        {
            Type thisType = GetType();
            var pInfos = thisType.GetProperties();
            foreach (var propInfo in pInfos)
            {
                string dn = /*caseID + "." +*/ thisType.Name;
                var propInfoType = propInfo.GetType();
                string varName = propInfoType.Name;
                dn += "." + varName;
                var val = propInfo.GetValue(this);

                var strResult = JsonConvert.SerializeObject(val);


                Tuple<string, string, string> one = new Tuple<string, string, string>("$$" + caseID, dn, strResult);
                tuples.Add(one);
            }
        }

        public void ReadFromTuple(string caseID, HashSet<Tuple<string, string, string>> tuples)
        {
            Type thisType = GetType();
            var pInfos = thisType.GetProperties();
            foreach (var propInfo in pInfos)
            {
                string dn = /*caseID + "." + */thisType.Name;
                var propInfoType = propInfo.GetType();
                string varName = propInfoType.Name;
                dn += "." + varName;

                try {
                var tuple = tuples.First(e => e.Item1 == caseID && e.Item2 == dn);
                var strResult = (string)tuple.Item3;

                object deserializedObject = JsonConvert.DeserializeObject(strResult);
                propInfo.SetValue(this, deserializedObject);
                }
                catch (Exception ex)
                {

                }
            }
        }
        public void SaveToDic(string caseID, Dictionary<string, string> dic)
        {
            Type thisType = GetType();
            var pInfos = thisType.GetProperties();
            foreach (var propInfo in pInfos)
            {
                string dn = caseID + "." + thisType.Name;
                var propInfoType = propInfo.GetType();
                string varName = propInfoType.Name;
                dn += "." + varName;
                var val = propInfo.GetValue(this);

                var strResult = JsonConvert.SerializeObject(val);

                dic[dn] = strResult;
            }
        }

       

        public void ReadFromDic(string caseID, Dictionary<string, string> dic)
        {
            Type thisType = GetType();
            var pInfos = thisType.GetProperties();
            foreach (var propInfo in pInfos)
            {
                string dn = caseID + "." + thisType.Name;
                var propInfoType = propInfo.GetType();
                string varName = propInfoType.Name;
                dn += "." + varName;
                var val = propInfo.GetValue(this);

                var strResult = (string)dic[dn];

                //dynamic deserializedObject = JsonConvert.DeserializeObject<dynamic>(strResult);
                object deserializedObject = JsonConvert.DeserializeObject(strResult);
                propInfo.SetValue(this, deserializedObject);
            }
        }
      

        //public void SaveToCache(string caseID)
        //{
        //    Type thisType = GetType();
        //    var pInfos = thisType.GetProperties();
        //    foreach (var propInfo in pInfos)
        //    {
        //        string dn = caseID + "." + thisType.Name;
        //        var propInfoType = propInfo.GetType();
        //        string varName = propInfoType.Name;
        //        dn += "." + varName;
        //        var val = propInfo.GetValue(this);

        //        var strResult = JsonConvert.SerializeObject(val);

        //        _Redis.HashSet("WebCache", dn, strResult);
        //    }
        //}

        //public void ReadFromCache(string caseID)
        //{
        //    Type thisType = GetType();
        //    var pInfos = thisType.GetProperties();
        //    foreach (var propInfo in pInfos)
        //    {
        //        string dn = caseID + "." + thisType.Name;
        //        var propInfoType = propInfo.GetType();
        //        string varName = propInfoType.Name;
        //        dn += "." + varName;
        //        var val = propInfo.GetValue(this);

        //        var strResult = _Redis.HashGet("WebCache", dn);
        //        //dynamic deserializedObject = JsonConvert.DeserializeObject<dynamic>(strResult);
        //        object deserializedObject = JsonConvert.DeserializeObject(strResult);
        //        propInfo.SetValue(this, deserializedObject);
        //    }
        //}

        //public void SaveToCacheEx(string caseID)
        //{
        //    Type thisType = GetType();
        //    var pInfos = thisType.GetProperties();
        //    foreach (var propInfo in pInfos)
        //    {
        //        string dn = /*caseID + "." + */thisType.Name;
        //        var propInfoType = propInfo.GetType();
        //        string varName = propInfoType.Name;
        //        dn += "." + varName;
        //        var val = propInfo.GetValue(this);

        //        var strResult = JsonConvert.SerializeObject(val);

        //        _Redis.HashSet("$$" + caseID, dn, strResult);
        //    }
        //}

        //public void ReadFromCacheEx(string caseID)
        //{
        //    Type thisType = GetType();
        //    var pInfos = thisType.GetProperties();
        //    foreach (var propInfo in pInfos)
        //    {
        //        string dn = /*caseID + "." +*/ thisType.Name;
        //        var propInfoType = propInfo.GetType();
        //        string varName = propInfoType.Name;
        //        dn += "." + varName;
        //        var val = propInfo.GetValue(this);

        //        var strResult = _Redis.HashGet("$$" + caseID, dn);
        //        //dynamic deserializedObject = JsonConvert.DeserializeObject<dynamic>(strResult);
        //        object deserializedObject = JsonConvert.DeserializeObject(strResult);
        //        propInfo.SetValue(this, deserializedObject);
        //    }
        //}
    }

    public class BasicInformationTry1 : ModelCacheBase
    {
        //protected readonly IRedisHelper _Redis;
        //public BasicInformationTry1(
        //   IRedisHelper redis)
        //{
        //    _Redis = redis;

        //    //base._Redis = redis;

        //}

        [Required]
        [StringLength(11)]
        [Display(Name = "客戶身分證字號/統一編號")]
        public string IDNumber { get; set; } = "";

        [Required]
        [StringLength(50)]
        [Display(Name = "客戶中文姓名")]
        public string Name { get; set; } = "";

        [Required]
        [StringLength(10)]
        [Display(Name = "客戶英文姓")]
        public string LastName { get; set; } = "";

        [Required]
        [StringLength(50)]
        [Display(Name = "客戶英文名")]
        public string FirstName { get; set; } = "";

        [Required(ErrorMessage = "日期不能為空值")]
        [StringLength(7, MinimumLength = 6, ErrorMessage = "日期格式必須為：0980131")]
        [Display(Name = "出生日期")]
        public string Birthday { get; set; } = "";

        [Required(ErrorMessage = "日期不能為空值")]
        [StringLength(7, MinimumLength = 6, ErrorMessage = "日期格式必須為：0980131")]
        [Display(Name = "發證日期")]
        public string CertificationDay { get; set; } = "";

        [Required]
        [EnumDataType(typeof(CertificationStatus))]
        [Display(Name = "發證狀態")]
        public CertificationStatus CertificationStatus { get; set; }

        [Required]
        [EnumDataType(typeof(CertificationPlace))]
        [Display(Name = "發證地點")]
        public CertificationPlace CertificationPlace { get; set; }

        [Required]
        [EnumDataType(typeof(CertificationPhoto))]
        [Display(Name = "有無照片")]
        public CertificationPhoto CertificationPhoto { get; set; }

        [Required]
        [EnumDataType(typeof(CustomerCountry))]
        [Display(Name = "出生地")]
        public CustomerCountry Birthplace { get; set; }

        [Required]
        [StringLength(6)]
        [Display(Name = "郵遞區號")]
        public string PostalCode { get; set; } = "";

        [Required]
        [StringLength(3)]
        [Display(Name = "縣市")]
        public string City { get; set; } = "";

        [Required]
        [StringLength(3)]
        [Display(Name = "區")]
        public string District { get; set; } = "";

        [Required]
        [StringLength(3)]
        [Display(Name = "里")]
        public string Li { get; set; } = "";

        [Required]
        [StringLength(3)]
        [Display(Name = "鄰")]
        public string Lin { get; set; } = "";

        [Required]
        [Display(Name = "地址")]
        public string Address { get; set; } = "";

        [Required]
        [Display(Name = "通訊地址同戶籍地址")]
        public bool IsAddressIdentical { get; set; }

        [Required]
        [StringLength(6)]
        [Display(Name = "郵遞區號")]
        public string PostalCode2 { get; set; } = "";

        [Required]
        [StringLength(3)]
        [Display(Name = "縣市")]
        public string City2 { get; set; } = "";

        [Required]
        [StringLength(3)]
        [Display(Name = "區")]
        public string District2 { get; set; } = "";

        [Required]
        [Display(Name = "地址")]
        public string Address2 { get; set; } = "";
    }
}
