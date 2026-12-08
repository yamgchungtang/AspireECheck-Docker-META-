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
using Telerik.SvgIcons;
using System.Xml.Linq;
using Humanizer;
using Spire.Additions.Xps.Schema;
//using Microsoft.AspNetCore.JsonPatch.Internal;
using Microsoft.AspNetCore.Http.HttpResults;

namespace NIAdminV1.PageController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class BillPositionController : NIController  //中心主管_查詢交易_票據資料查詢_找票
    {
        private readonly MegaContext _context;

        public BillPositionController(MegaContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<BillPositionDTOin>> InitialBP()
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
        public async Task<ActionResult<BillPositionDTOout>> SubmitBP(BillPositionDTOin inData)
        {
            BillPositionDTOout outData = new BillPositionDTOout();
            List<string> billPos = new List<string>();
            try
            {
                if (!string.IsNullOrEmpty(inData.ErdA1) && !string.IsNullOrEmpty(inData.ErdA2))
                {
                    var query = _context.Ldaps
                                .Where(ldap => _context.Erds.Where(a => a.ErdA1 == inData.ErdA1 && a.ErdA2 == inData.ErdA2).Select(erd => erd.ErdDn).Contains(ldap.ErdDn))
                                .Select(ldap => ldap.VmSdn);
                    billPos = GetDataList(query.ToList());
                }
                else if (!string.IsNullOrEmpty(inData.ErdA1))
                {
                    var query = _context.Ldaps
                                .Where(ldap => _context.Erds.Where(a => a.ErdA1 == inData.ErdA1).Select(erd => erd.ErdDn).Contains(ldap.ErdDn))
                                .Select(ldap => ldap.VmSdn);
                    billPos = GetDataList(query.ToList());
                }
                else if (!string.IsNullOrEmpty(inData.ErdA2))
                {
                    var query = _context.Ldaps
                                .Where(ldap => _context.Erds.Where(a => a.ErdA2 == inData.ErdA2).Select(erd => erd.ErdDn).Contains(ldap.ErdDn))
                                .Select(ldap => ldap.VmSdn);
                    billPos = GetDataList(query.ToList());
                }

                outData.BillPos = billPos;
            }
            catch (Exception ex)
            {
                return NoContent();
            }

            return outData;
        }


        [HttpPost]
        public async Task<ActionResult<string>> SubmitInvalidBP(BillPositionDTOin inData)
        {
            return NoContent();
        }

        [HttpGet]
        public async Task<ActionResult<List<FlowItem>>> GetFlow()
        {
            var dispatches = await _context.Dispatches.ToListAsync();
            return DispatchToTree(dispatches);
        }

        private string Cache(string json)
        {

            return "";
        }

        private string GetDataList0(string inStr)
        {
            List<string> inList = new List<string>() { inStr };
            return GetDataList(inList)[0];
        }


        private List<string> GetDataList(List<string> list)
        {
            List<string> rtnList = new List<string>();
            foreach (var item in list)
            {
                //if (item.IndexOf(",dc=") != -1)
                if(true)
                {
                    //var vmsdn = item.Substring(0, item.IndexOf(",dc="));
                    var vmsdn = "";
                    switch (item)
                    {
                        case "dc=Open":
                            vmsdn = vmsdn + "(新票據)";
                            break;
                        case "dc=Manual1":
                            vmsdn = vmsdn + "(補登打)";
                            break;
                        case "dc=Manual1V":
                            vmsdn = vmsdn + "(補登打內容比對)";
                            break;
                        case "dc=Ck05V":
                            vmsdn = vmsdn + "(扣帳比對更正)";
                            break;
                        case "dc=ExManual1":
                            vmsdn = vmsdn + "(例外補登打)";
                            break;
                        case "dc=Item1":
                            vmsdn = vmsdn + "(要項審核)";
                            break;
                        case "dc=Item2":
                            vmsdn = vmsdn + "(要項審核暫存)";
                            break;
                        case "dc=Seal1":
                            vmsdn = vmsdn + "(印鑑核對)";
                            break;
                        case "dc=Dealing":
                            vmsdn = vmsdn + "(票據分類)";
                            break;
                        case "dc=CheckNO2":
                            vmsdn = vmsdn + "(中心主管覆核放行)";
                            break;
                        case "dc=CheckNO1":
                            vmsdn = vmsdn + "(退票補登打)";
                            break;
                        case "dc=CheckNO3":
                            vmsdn = vmsdn + "(退票沖正列印)";
                            break;
                        case "dc=CheckNO":
                            vmsdn = vmsdn + "(退票)";
                            break;
                        case "dc=Key9192":
                            vmsdn = vmsdn + "(MICR金額更正)";
                            break;
                        case "dc=Deal9192":
                            vmsdn = vmsdn + "(MICR差額交易處理)";
                            break;
                        case "dc=Taking":
                            vmsdn = vmsdn + "(通知主機扣款)";
                            break;
                        case "dc=CheckOK":
                            vmsdn = vmsdn + "(成功)";
                            break;
                        case "dc=Branch1":
                            vmsdn = vmsdn + "(分行經辦核退確認)";
                            break;
                        case "dc=Branch2":
                            vmsdn = vmsdn + "(分行主管覆核放行)";
                            break;
                        case "dc=ExreCheck":
                            vmsdn = vmsdn + "(退票例外檢查)";
                            break;
                        case "dc=Reserve":
                            vmsdn = vmsdn + "(票據保留)";
                            break;
                        case "dc=ItemCheck":
                            vmsdn = vmsdn + "(要項檢查)";
                            break;
                    }
                    rtnList.Add(vmsdn);
                }
            }
            return rtnList;
        }

        private Dictionary<string, string>  DescriptionToDictionary(string xml)
        {
            var doc = XDocument.Parse(xml);
            var dictionary = new Dictionary<string, string>();

            var rule = doc.Root.Element("rule");
            foreach (var branch in rule.Elements())
            {
                string qualifier = branch.Element("Qualifier")?.Value.Trim() ?? "";
                string target = branch.Element("Target")?.Value.Trim() ?? "";
                dictionary[qualifier] = target;
            }
            return dictionary;
        }
        private List<FlowItem> DispatchToTree(List<Dispatch> inData)
        {
            List<FlowItem> listOut = new();
            FlowItem result = new();
            if (inData == null) return listOut;
            result.Text = "Dispatch Tree";

            result.Items = new();
            foreach (var item in inData)
            {
                if (String.IsNullOrEmpty(item.Description)) continue;
                try
                {
                    var dic = DescriptionToDictionary(item.Description);
                    FlowItem node = new();
                    List<string> listIn = new() { item.Cn };
                    node.Text = item.Cn + GetDataList(listIn)[0];
                    node.Items = new();
                    if (dic.Count > 0) node.HasChildren = true;
                    foreach (var child in dic)
                    {
                        // Output the dictionary
                        List<string> inList = new List<string>();
                        inList.Add(child.Value.Split(",")[0]);
                        List<string> outList = GetDataList(inList);
                        if (outList.Count == 1)
                        {
                            FlowItem nodeChild = new();
                            nodeChild.Text = $"Qualifier: '{child.Key}'==> Target: {outList[0]}->'{child.Value}'";
                            node.Items.Add(nodeChild);
                        }
                        else
                        {
                            FlowItem nodeChild = new();
                            nodeChild.Text = $"Qualifier: '{child.Key}'==> Target: '{child.Value}'";
                            node.Items.Add(nodeChild);
                        }
                    }
                    result.Items.Add(node);
                    result.HasChildren = true;
                }
                catch (Exception ex) {
                    int i = 3;
                }
            }
            listOut.Add(result);
            return listOut;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<object>>> GetLdapStatistics()
        {
            var ldaps = await _context.Ldaps.ToListAsync();
            var groupedResult = ldaps
           .GroupBy(p => p.VmSdn)
           .Select(g => new { VmSdn = GetDataList0(g.Key.Split(",")[0]), Count = g.Count() })
           .ToList();
            return Ok(groupedResult);
        }

        [HttpPost]
        public async Task<ActionResult<IEnumerable<object>>> GetLdapStatisticsByAccount(BillPositionDTOin inData)
        {
            BillPositionDTOout outData = new BillPositionDTOout();
            List<string> billPos = new List<string>();
            try
            {
                if (!string.IsNullOrEmpty(inData.ErdA1) && !string.IsNullOrEmpty(inData.ErdA2))
                {
                    var rawQuery = _context.Ldaps
                    .Where(ldap => _context.Erds
                        .Where(erd => erd.ErdA1 == inData.ErdA1 && erd.ErdA2 == inData.ErdA2)
                        .Select(erd => erd.ErdDn)
                        .Contains(ldap.ErdDn))
                    .GroupBy(ldap => ldap.VmSdn)
                    .Select(g => new
                    {
                        VmSdnRaw = g.Key,
                        Count = g.Count(),
                    })
                    .ToList(); // Execute in DB first

                    var finalResult = rawQuery
                        .Select(item => new
                        {
                            VmSdn = GetDataList0(item.VmSdnRaw.Split(',')[0]),
                            item.Count
                        })
                        .ToList();

                    return Ok(finalResult);
                }
                else if (!string.IsNullOrEmpty(inData.ErdA1))
                {
                    var rawQuery = _context.Ldaps
                        .Where(ldap => _context.Erds.Where(a => a.ErdA1 == inData.ErdA1).Select(erd => erd.ErdDn).Contains(ldap.ErdDn))
                        .GroupBy(ldap => ldap.VmSdn)
                        .Select(g => new
                        {
                            VmSdnRaw = g.Key,
                            Count = g.Count()
                        })
                        .ToList(); // Execute in DB first
                    var finalResult = rawQuery
                       .Select(item => new
                       {
                           VmSdn = GetDataList0(item.VmSdnRaw.Split(',')[0]),
                           item.Count
                       })
                       .ToList();
                    return Ok(finalResult);
                }
                else if (!string.IsNullOrEmpty(inData.ErdA2))
                {
                    var rawQuery = _context.Ldaps
                                .Where(ldap => _context.Erds.Where(a => a.ErdA2 == inData.ErdA2).Select(erd => erd.ErdDn).Contains(ldap.ErdDn))
                                .GroupBy(ldap => ldap.VmSdn)
                                .Select(g => new
                                {
                                    VmSdnRaw = g.Key,
                                    Count = g.Count(),
                                })
                                .ToList(); // Execute in DB first
                        var finalResult = rawQuery
                           .Select(item => new
                           {
                               VmSdn = GetDataList0(item.VmSdnRaw.Split(',')[0]),
                               item.Count
                           })
                           .ToList();
                        return Ok(finalResult);
                }
                else {
                    var rawQuery = _context.Ldaps
                                .GroupBy(ldap => ldap.VmSdn)
                                .Select(g => new
                                {
                                    VmSdnRaw = g.Key,
                                    Count = g.Count(),
                                })
                                .ToList(); // Execute in DB first
                    var finalResult = rawQuery
                       .Select(item => new
                       {
                           VmSdn = GetDataList0(item.VmSdnRaw.Split(',')[0]),
                           item.Count
                       })
                       .ToList();
                    return Ok(finalResult);
                };
            }
            catch (Exception ex)
            {
                return NoContent();
            }
        }

        [HttpPost]
        public async Task<ActionResult<IEnumerable<object>>> GetLdapStatisticsByAccount2(BillPositionDTOin inData)
        {
            BillPositionDTOout outData = new BillPositionDTOout();
            List<string> billPos = new List<string>();
            try
            {
                if (!string.IsNullOrEmpty(inData.ErdA1) && !string.IsNullOrEmpty(inData.ErdA2))
                {
                    var rawQuery = (from ldap in _context.Ldaps
                                    join erd in _context.Erds
                                        on ldap.ErdDn equals erd.ErdDn
                                    where erd.ErdA1 == inData.ErdA1 && erd.ErdA2 == inData.ErdA2
                                    group new { ldap, erd } by ldap.VmSdn into g
                                    select new
                                    {
                                        VmSdnRaw = g.Key,
                                        Count = g.Count(),
                                        SumErdN1 = g.Sum(x => x.erd.ErdN1)
                                    }).ToList();// Execute in DB first

                    var finalResult = rawQuery
                        .Select(item => new
                        {
                            VmSdn = GetDataList0(item.VmSdnRaw.Split(',')[0]),
                            item.Count,
                            item.SumErdN1
                        })
                        .ToList();

                    return Ok(finalResult);
                }
                else if (!string.IsNullOrEmpty(inData.ErdA1))
                {
                    var rawQuery = (from ldap in _context.Ldaps
                                    join erd in _context.Erds on ldap.ErdDn equals erd.ErdDn
                                    where erd.ErdA1 == inData.ErdA1
                                    group new { ldap, erd } by ldap.VmSdn into g
                                    select new
                                    {
                                        VmSdnRaw = g.Key,
                                        Count = g.Count(),
                                        SumErdN1 = g.Sum(x => x.erd.ErdN1)
                                    })
                .ToList();
                    var finalResult = rawQuery
                       .Select(item => new
                       {
                           VmSdn = GetDataList0(item.VmSdnRaw.Split(',')[0]),
                           item.Count,
                           item.SumErdN1
                       })
                       .ToList();
                    return Ok(finalResult);
                }
                else if (!string.IsNullOrEmpty(inData.ErdA2))
                {
                    var rawQuery = (from ldap in _context.Ldaps
                                    join erd in _context.Erds on ldap.ErdDn equals erd.ErdDn
                                    where erd.ErdA2 == inData.ErdA2
                                    group new { ldap, erd } by ldap.VmSdn into g
                                    select new
                                    {
                                        VmSdnRaw = g.Key,
                                        Count = g.Count(),
                                        SumErdN1 = g.Sum(x => x.erd.ErdN1)
                                    })
                               .ToList(); // Execute in DB first
                    var finalResult = rawQuery
                       .Select(item => new
                       {
                           VmSdn = GetDataList0(item.VmSdnRaw.Split(',')[0]),
                           item.Count,
                           item.SumErdN1
                       })
                       .ToList();
                    return Ok(finalResult);
                }
                else {
                    var rawQuery = (from ldap in _context.Ldaps
                                    join erd in _context.Erds on ldap.ErdDn equals erd.ErdDn
                                    group new { ldap, erd } by ldap.VmSdn into g
                                    select new
                                    {
                                        VmSdnRaw = g.Key,
                                        Count = g.Count(),
                                        SumErdN1 = g.Sum(x => x.erd.ErdN1)
                                    })
                               .ToList(); // Execute in DB first
                    var finalResult = rawQuery
                       .Select(item => new
                       {
                           VmSdn = GetDataList0(item.VmSdnRaw.Split(',')[0]),
                           item.Count,
                           item.SumErdN1
                       })
                       .ToList();
                    return Ok(finalResult);
                };
            }
            catch (Exception ex)
            {
                return NoContent();
            }
        }

    }

    public class BillPositionDTOin
    {
        [Display(Name = "帳號")]
        public string? ErdA2 { get; set; }

        [Display(Name = "票號")]
        public string? ErdA1 { get; set; }
    }
    public class BillPositionDTOout
    {
        [Display(Name = "票據位置")]
        public List<string> BillPos { get; set; }
    }


    /// <summary>
    /// 定義選單項目的結構
    /// </summary>
    public class FlowItem
    {
        /// <summary>
        /// 選單顯示的文字
        /// </summary>
        public string Text { get; set; }

        /// <summary>
        /// 是否有子選單
        /// </summary>
        public bool HasChildren { get; set; }

        /// <summary>
        /// 選單圖示
        /// </summary>
        public string Icon { get; set; }

        /// <summary>
        /// 導向的 URL
        /// </summary>
        public string Url { get; set; }

        /// <summary>
        /// 是否禁用此選單項目
        /// </summary>
        public bool Disabled { get; set; }

        /// <summary>
        /// 是否展開此選單
        /// </summary>
        public bool Expanded { get; set; }

        /// <summary>
        /// 子選單項目
        /// </summary>
        public List<FlowItem> Items { get; set; }
    }


   
}
