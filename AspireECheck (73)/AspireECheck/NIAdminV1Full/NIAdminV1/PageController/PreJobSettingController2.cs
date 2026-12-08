using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIAdminV1.Common;
using NIAdminV1.Identity;
using NIAdminV1.Identity.MegaModels;
using Telerik.SvgIcons;

namespace NIAdminV1.MegaController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class PreJobSettingController2 : NIController //中心授權主管_系統設定
    {
        #region initial
        private readonly MegaContext _context;
		//----------
        public PreJobSettingController2(MegaContext context)
        {
            _context = context;
        }
        #endregion initial
        //----------//----------//----------//----------//----------//
        //ToDo:
        // N/A
        //----------//----------//----------//----------//
        /// <summary>
        /// 中心授權主管_系統設定
        /// </summary>
        /// <returns></returns>
        /// <remarks>
        /// </remarks>
        [HttpGet]
        public async Task<ActionResult<PreJobSetting2DTO>> Initial2()
        {
            /*
			String sql = "select verifyNum,largeAmtAudit,largeAmt,systemStop,branchdotime,systemLogon,ni349clock,brhrealdisplaytime,dayenddisplaytime,KeyInOrder,forcereject,forcereject1530,loginmode " +
			             "from config " +
			             "where dn='cn=checkpreprocess,dc=Config,dc=nibox'";
			String sql = "select nichkfirstlogin,ssopasswd " +
			             "from usercheckconfig";
			 */
            //----------//----------//----------//----------//----------//
            try
            {
                var preProcessConfig = await _context.Configs.FirstOrDefaultAsync(e => e.Dn == "cn=checkpreprocess,dc=Config,dc=nibox"); // 先取得 checkpreprocess 設定(From Configs)
                var userCheckConfig = await _context.Usercheckconfigs.ToListAsync(); // 再取得設定(From Usercheckconfigs)


                if (preProcessConfig == null)
                    return NotFound("找不到 checkpreprocess 設定(From Configs)");
				else
                {
					if (userCheckConfig == null)
						return NotFound("找不到設定(From Usercheckconfigs)");
					else
					{
                        // 將兩個設定整合到 DTO 中
                        var dto = new PreJobSetting2DTO
						{
							Largeamtaudit = preProcessConfig.Largeamtaudit,
                            Systemlogon = preProcessConfig.Systemlogon,
                            Ni349clock = preProcessConfig.Ni349clock,
                            Keyinorder = preProcessConfig.Keyinorder,
                            Forcereject = preProcessConfig.Forcereject,
							Forcereject1530 = preProcessConfig.Forcereject1530,
						};
                        //----------
                        string nichkfirstloginStr = "";
                        string ssopasswdStr = "";


                        foreach (var config in userCheckConfig)
                        {
                            nichkfirstloginStr = config.Nichkfirstlogin;
                            ssopasswdStr = config.Ssopasswd;
                        }

                        //-- 允許例外登入系統(1:不允許 0:允許) --
                        dto.Nichkfirstlogin = nichkfirstloginStr;
                        //-- SSO登入密碼設定 --
                        dto.Ssopasswd = ssopasswdStr;
                        dto.SsopasswdOLD = ssopasswdStr;


                        return Ok(dto);
					}
                }
            }
            catch (Exception ex)
            {
                // 記錄錯誤 (例如使用 logger.LogError(ex, "Initial 發生錯誤"))
                return StatusCode(500, "內部伺服器錯誤");
            }
        }
        //----------//----------//----------//----------//
        [HttpPut]
        public async Task<ActionResult<string>> Submit2(PreJobSetting2DTO inData)
        {
            /*
            String sql = "UPDATE config " +
                         "set largeAmtAudit ='" + strlargeAmtAudit + "',systemLogon ='" + strsystemLogon + "',nichkfirstlogin ='" + strnichkfirstlogin + "',ni349clock ='" + strni349clock + "',KeyInOrder ='" + strKeyInOrder + "',forcereject ='" + strforcereject + "',forcereject1530 ='" + strforcereject1530 + "' " +
                         "where dn='cn=checkpreprocess,dc=Config,dc=nibox'";
            String sql = "UPDATE usercheckconfig " +
                         "set nichkfirstlogin ='" + strnichkfirstlogin + "' , ssopasswd ='" + ssopasswd + "'";
            //----------//----------//----------//----------//----------//
		 	String sql = "UPDATE ldapvalue set attributevalue='" + strlargeAmtAudit + "' where attributename= 'largeamtaudit'";
            String sql = "UPDATE ldapvalue set attributevalue='" + strsystemLogon + "' where attributename= 'systemlogon'";
            String sql = "UPDATE ldapvalue set attributevalue='" + strnichkfirstlogin + "' where attributename= 'nichkfirstlogin'";
            String sql = "UPDATE ldapvalue set attributevalue='" + strni349clock + "' where attributename= 'ni349clock'";
            String sql = "UPDATE ldapvalue set attributevalue='" + strKeyInOrder + "' where attributename= 'KeyInOrder'";
            String sql = "UPDATE ldapvalue set attributevalue='" + strforcereject + "' where attributename= 'forcereject'";
            String sql = "UPDATE ldapvalue set attributevalue='" + strforcereject1530 + "' where attributename= 'forcereject1530'";	
            String sql = "UPDATE prop set nitypevalue='" + strsystemLogon + "' where nitypename='SSOF'";
            //----------//----------//----------//----------//----------//
            String sql = "UPDATE niusers " +
                         "set upass ='" + md5Password1 + "' " +
                         "where uid not in ('SUPER','super','user4','user5','user6','user7','000388')";
            if(strnichkfirstlogin.equals("1")) 
            {
                String sql = "UPDATE niusers " +
                             "set upass ='" + md5Password1 + "', nichgpassdate=null " +
                             "where uid not in ('SUPER','super','user4','user5','user6','user7','000388')";
            }
             */
            try
            {
                var config1_1 = _context.Configs.Where(e => e.Dn == "cn=checkpreprocess,dc=Config,dc=nibox").FirstOrDefault();
                var config1_2 = _context.Usercheckconfigs.FirstOrDefault();


                if (config1_1 != null)
                {
                    config1_1.Largeamtaudit = inData.Largeamtaudit;
                    config1_1.Systemlogon = inData.Systemlogon;
                    config1_1.Nichkfirstlogin = inData.Nichkfirstlogin;
                    config1_1.Ni349clock = inData.Ni349clock;
                    config1_1.Keyinorder = inData.Keyinorder;
                    config1_1.Forcereject = inData.Forcereject;
                    config1_1.Forcereject1530 = inData.Forcereject1530;

                    _context.Configs.Update(config1_1);
                }
                if (config1_2 != null)
                {
                    config1_2.Nichkfirstlogin = inData.Nichkfirstlogin;
                    config1_2.Ssopasswd = inData.Ssopasswd;

                    _context.Usercheckconfigs.Update(config1_2);
                }

                await _context.SaveChangesAsync();
                //----------//----------//----------//----------//----------//
                var config2_1 = _context.Ldapvalues.Where(e => e.Attributename == "largeamtaudit").FirstOrDefault();
                var config2_2 = _context.Ldapvalues.Where(e => e.Attributename == "systemlogon").FirstOrDefault();
                var config2_3 = _context.Ldapvalues.Where(e => e.Attributename == "nichkfirstlogin").FirstOrDefault();
                var config2_4 = _context.Ldapvalues.Where(e => e.Attributename == "ni349clock").FirstOrDefault();
                var config2_5 = _context.Ldapvalues.Where(e => e.Attributename == "KeyInOrder").FirstOrDefault();
                var config2_6 = _context.Ldapvalues.Where(e => e.Attributename == "forcereject").FirstOrDefault();
                var config2_7 = _context.Ldapvalues.Where(e => e.Attributename == "forcereject1530").FirstOrDefault();
                var config2_8 = _context.Props.Where(e => e.Nitypename == "SSOF").FirstOrDefault();


                if (config2_1 != null)
                {
                    config2_1.Attributevalue = inData.Largeamtaudit;

                    _context.Ldapvalues.Update(config2_1);
                }
                if (config2_2 != null)
                {
                    config2_2.Attributevalue = inData.Systemlogon;

                    _context.Ldapvalues.Update(config2_2);
                }
                if (config2_3 != null)
                {
                    config2_3.Attributevalue = inData.Nichkfirstlogin;

                    _context.Ldapvalues.Update(config2_3);
                }
                if (config2_4 != null)
                {
                    config2_4.Attributevalue = inData.Ni349clock;

                    _context.Ldapvalues.Update(config2_4);
                }
                if (config2_5 != null)
                {
                    config2_5.Attributevalue = inData.Keyinorder;

                    _context.Ldapvalues.Update(config2_5);
                }
                if (config2_6 != null)
                {
                    config2_6.Attributevalue = inData.Forcereject;

                    _context.Ldapvalues.Update(config2_6);
                }
                if (config2_7 != null)
                {
                    config2_7.Attributevalue = inData.Forcereject1530;

                    _context.Ldapvalues.Update(config2_7);
                }
                if (config2_8 != null)
                {
                    config2_8.Nitypevalue = inData.Ssopasswd;

                    _context.Props.Update(config2_8);
                }

                await _context.SaveChangesAsync();
                //----------//----------//----------//----------//----------//
                if (inData.Ssopasswd != inData.SsopasswdOLD)
                {
                    Hash2 ha = new Hash2();


                    ha.SetAlgorithm("SHA256");
                    //----------//----------//----------//
                    string ssopasswd = "" + inData.Ssopasswd;
                    //----------
                    string md5Password = ha.Run(ssopasswd);


                    if (md5Password == null)
                        md5Password = "";

                    if (md5Password != "")
                    {
                        var config3 = _context.Niusers.Where(e => (e.Uid != "SUPER") && (e.Uid != "super") && (e.Uid != "user4") && (e.Uid != "user5") && (e.Uid != "user6") && (e.Uid != "user7") && (e.Uid != "000388")).ToList();


                        foreach (var config in config3)
                        {
                            config.Upass = md5Password;
                            if (inData.Nichkfirstlogin == "1")
                                config.Nichgpassdate = null;

                            _context.Niusers.Update(config);
                        }

                        await _context.SaveChangesAsync();
                    }
                }
            }
            catch (DbUpdateConcurrencyException)
            {
                throw;
            }

            return NoContent();
        }
        [HttpPut]
        public async Task<ActionResult<string>> SubmitInvalid2(PreJobSetting2DTO inData)
        {
            return NoContent();
        }
        //----------//----------//----------//----------//
        private string Cache2(string json)
        {
            return "";
        }
    }
    //-----------//-----------//-----------//-----------//-----------//
    public class Hash2
    {
        private string algorithm = "SHA256";
        //----------//----------//----------//----------//----------//
        public void SetAlgorithm(string algo)
        {
            algorithm = algo;
        }

        public string Run(string input)
        {
            using (var hasher = HashAlgorithm.Create(algorithm))
            {
                if (hasher == null)
                    throw new InvalidOperationException("Invalid hashing algorithm.");
                //----------//----------//----------//----------//----------//
                byte[] hashBytes = hasher.ComputeHash(Encoding.UTF8.GetBytes(input));


                return Convert.ToBase64String(hashBytes);
            }
        }
    }
    //-----------//-----------//-----------//-----------//-----------//
    public class PreJobSetting2DTO
	{
        [StringLength(20)]
        [Required]
		[Display(Name = "大額金額(稽核抽查)")]
		public string Largeamtaudit { get; set; }

        [StringLength(20)]
        [Required]
		[Display(Name = "允許例外登入系統(1:不允許 0:允許)")]
		public string Systemlogon { get; set; }
		
        [StringLength(1)]
        [Required]
		[Display(Name = "第一次登入是否變更密碼(1:變更 0:不變)")]
		public string Nichkfirstlogin { get; set; }
		
        [StringLength(20)]
        [Required]
		[Display(Name = "解除扣帳交易鎖定(1:解除鎖定 0:鎖定)")]
		public string Ni349clock { get; set; }

        [StringLength(10)]
        [Required]
		[Display(Name = "票據補登打操作模式(1:全部登打 4:部分登打(預設值))")]
		public string Keyinorder { get; set; }

        [StringLength(20)]
        [Required]
		[Display(Name = "一類三點五十強制退票操作模式(1:強制退票(預設值) 0:不強制退票)")]
		public string Forcereject { get; set; }

        [StringLength(20)]
        [Required]
		[Display(Name = "二三類三點半強制退票操作模式(1:強制退票(預設值) 0:不強制退票)")]
		public string Forcereject1530 { get; set; }
		
        [StringLength(20)]
        [Required]
		[Display(Name = "SSO登入密碼設定")]
		public string Ssopasswd { get; set; }
        [StringLength(20)]
        [Required]
		[Display(Name = "SSO登入密碼設定(舊)")]
		public string SsopasswdOLD { get; set; }
	}
}
