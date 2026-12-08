using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIAdminV1.Identity;
using NIAdminV1.Identity.MegaModels;
using NIAdminV1.Common;
using System.ComponentModel.DataAnnotations;
using NIAdminV1.MegaController;
using System.Formats.Tar;
using System.Text;
using Telerik.SvgIcons;
using System.Net;

namespace NIAdminV1.PageController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class CostShareReviewController : NIController   //中心主管_覆核放行_成本分攤覆核
    {
        private readonly MegaContext _context;

        public CostShareReviewController(MegaContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<CostShareReviewDTOin>> InitialCSR()
        {
            try
            {

            }
            catch
            {
            }
            return NoContent();
        }

        [HttpPost]
        public async Task<ActionResult<CostShareReviewDTOout>> SubmitCSR(CostShareReviewDTOin inData)
        {
            var rtn = new CostShareReviewDTOout();
            rtn.DataList = new();
            try
            {
                string YMdate = $"{inData.YearStr}{int.Parse(inData.MonthStr):D2}";
                var data = await _context.Brhtallies.Where(a => a.Brhdate == YMdate && a.Brhbankid == "SYS").FirstOrDefaultAsync();
                if (data != null && !string.IsNullOrEmpty(data.Brhrechk))
                {
                    if (data.Brhrechk.Length > 0) 
                    { 
                        rtn.Str = $"{inData.YearStr}年{inData.MonthStr}月, 主管{data.Brhuser}已於{data.Brhrechk}核可, 上傳完成";
                        string dtime = DateTime.Now.ToString("yyyyMMdd");
                        if (data.Brhrechk.Equals(dtime))
                        {
                            rtn.Str += $"該月資料已於{data.Brhrechk}核可,上傳完成";
                            return rtn;
                        }
                    }
                }
                else
                {
                    rtn.Str = "無符合條件資料";
                    return rtn;
                }

                string zero = "000000000";
                string strAMT2 = zero.Substring(0, zero.Length - data.Brhsum.Length) + data.Brhsum + "00";

                if (string.IsNullOrEmpty(data.Brhsum2)) data.Brhsum2 = "";
                data.Brhsum2 = data.Brhsum2.Replace("_", "");
                string branchPad = new string(' ', 52);
                string strBranch2 = data.Brhsum2 + branchPad.Substring(0, branchPad.Length - data.Brhsum2.Length);


                var list1 = await _context.Brhtallies
                    .Where(a => a.Brhdate.StartsWith(YMdate))
                    .OrderBy(a => a.Brhbankid)
                    .ToListAsync();
                if (list1.Count == 0)
                {
                    rtn.Str = $"無符合條件資料[0],請確認.. YMdate: {YMdate}";
                    return rtn;
                }

                string filePath = @"C:\temp\ckfee.txt";
                Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
                int intType = int.Parse(inData.YearStr) - 1911;
                string strDate2 = "0000".Substring(0, 4 - intType.ToString().Length) + intType + inData.MonthStr;
                string strfout = "1" + strDate2 + "000000000000000000000000000000" + strAMT2 + strBranch2 + "\r\n";
                var sysItem = new Brhtally();

                using (FileStream fs = new FileStream(filePath, FileMode.Create, FileAccess.Write))
                {
                    await fs.WriteAsync(Encoding.GetEncoding("big5").GetBytes(strfout));
                    int i = 1;
                    foreach (var item in list1)
                    {
                        if (item.Brhbankid == "SYS")
                        {
                            sysItem = item;
                            break;
                        }

                        string strA1 = "0000000".Substring(0, 7 - item.Brhsum.Length) + item.Brhsum;
                        string strA2 = "0000000".Substring(0, 7 - item.Brhamte.Length) + item.Brhamte;
                        string strA3 = "0000000".Substring(0, 7 - item.Brhuser.Length) + item.Brhuser;

                        string detailLine = "2" + item.Brhbankid + strA1 + strA2 + strA3 + "00000000000000" + new string(' ', 61) + "\r\n";
                        await fs.WriteAsync(Encoding.GetEncoding("big5").GetBytes(detailLine));

                        var rtnData = new CostShareReviewEx()
                        {
                            Id = i.ToString(),
                            Brhbankid = item.Brhbankid,
                            Brhname = item.Brhname,
                            Brhsum = int.Parse(item.Brhsum),
                            Brhamte = int.Parse(item.Brhamte),
                            Brhuser = int.Parse(item.Brhuser),
                            Brhrechk = Decimal.Parse(item.Brhrechk),
                        };
                        rtn.DataList.Add(rtnData);
                        i++;
                    }
                }

                if(sysItem.Brhbankid == "SYS")
                {
                    rtn.FormDate = sysItem.Brhname;
                    rtn.FormMaker = sysItem.Brhuser;
                    rtn.TotalAmount = sysItem.Brhsum;
                }

                bool uploaded = await UploadFileToFtpAsync(
                                    filePath,
                                    "10.99.25.18",
                                    "ftpuser01",
                                    "megabank",
                                    "ckfee.txt"
                                );

                rtn.Str = "檔案已成功輸出: " + filePath;
                rtn.Str += uploaded
                    ? "，並已成功上傳至 FTP。"
                    : "，但上傳 FTP 失敗，請確認 FTP 設定與網路狀況。";


                return rtn;
            }
            catch (Exception ex)
            {
            }
            return rtn;
        }


        [HttpPost]
        public async Task<ActionResult<string>> SubmitInvalidCSR(CostShareReviewDTOin inData)
        {
            return NoContent();
        }

        private string Cache(string json)
        {

            return "";
        }

        private async Task<bool> UploadFileToFtpAsync(string localFilePath, string ftpServer, string ftpUser, string ftpPassword, string ftpFileName)
        {
            try
            {
                var request = (FtpWebRequest)WebRequest.Create($"ftp://{ftpServer}/{ftpFileName}");
                request.Method = WebRequestMethods.Ftp.UploadFile;
                request.Credentials = new NetworkCredential(ftpUser, ftpPassword);
                request.UseBinary = true;
                request.UsePassive = true;
                request.KeepAlive = false;

                byte[] fileContents = await System.IO.File.ReadAllBytesAsync(localFilePath);
                request.ContentLength = fileContents.Length;

                using (Stream requestStream = await request.GetRequestStreamAsync())
                {
                    await requestStream.WriteAsync(fileContents);
                }

                using (FtpWebResponse response = (FtpWebResponse)await request.GetResponseAsync())
                {
                    Console.WriteLine($"Upload complete: {response.StatusDescription}");
                }

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine("FTP Upload Error: " + ex.Message);
                return false;
            }
        }
    }

    public class CostShareReviewDTOin
    {
        [Display(Name = "年份")]
        public string? YearStr { get; set; }

        [Display(Name = "月份")]
        public string? MonthStr { get; set; }
    }
    public class CostShareReviewDTOout
    {
        [Display(Name = "訊息")]
        public string Str { get; set; }
        [Display(Name = "製表日期")]
        public string FormDate { get; set; }
        [Display(Name = "製表人員")]
        public string FormMaker { get; set; }
        [Display(Name = "總金額")]
        public string TotalAmount { get; set; }
        [Display(Name = "票據成本分攤覆核")]
        public List<CostShareReviewEx> DataList { get; set; }
    }
    public class CostShareReview00
    {
        [Display(Name = "項次")]
        public string? Id { get; set; }

        [Display(Name = "分行代號")]
        public string? Brhbankid { get; set; }

        [Display(Name = "分行名稱")]
        public string? Brhname { get; set; }

        [Display(Name = "總張數")]
        public string? Brhsum { get; set; }

        [Display(Name = "交換張數")]
        public string? Brhamte { get; set; }

        [Display(Name = "自行張數")]
        public string? Brhuser { get; set; }
        [Display(Name = "分攤金額")]
        public string? Brhrechk { get; set; }
    }

    public class CostShareReviewEx
    {
        [Display(Name = "項次")]
        public string? Id { get; set; }

        [Display(Name = "分行代號")]
        public string? Brhbankid { get; set; }

        [Display(Name = "分行名稱")]
        public string? Brhname { get; set; }

        [Display(Name = "總張數")]
        public int? Brhsum { get; set; }

        [Display(Name = "交換張數")]
        public int? Brhamte { get; set; }

        [Display(Name = "自行張數")]
        public int? Brhuser { get; set; }
        [Display(Name = "分攤金額")]
        public Decimal? Brhrechk { get; set; }
    }
}
