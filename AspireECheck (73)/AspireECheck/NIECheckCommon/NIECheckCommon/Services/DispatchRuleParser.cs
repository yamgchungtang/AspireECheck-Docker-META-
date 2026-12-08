using System;
using System.Linq;
using System.Xml.Linq;

namespace NIECheckCommon.Services
{
    /// <summary>
    /// Dispatch 規則解析服務，根據 ERD_a9 值查找對應的 Target。
    /// </summary>
    public class DispatchRuleParser
    {
        /// <summary>
        /// 從 Dispatch Description XML 中根據 a9 代碼取得對應的 Target。
        /// </summary>
        /// <param name="descriptionXml">Dispatch.Description XML 字串</param>
        /// <param name="a9Code">ERD_a9 代碼 (例如: "0A0A0001")</param>
        /// <returns>對應的 Target 字串，找不到則返回 null</returns>
        public static string? GetTargetByA9(string descriptionXml, string a9Code)
        {
            if (string.IsNullOrWhiteSpace(descriptionXml) || string.IsNullOrWhiteSpace(a9Code))
                return null;

            try
            {
                // 解析 XML
                var doc = XDocument.Parse(descriptionXml);

                // 查找 rule 節點下的所有 branch
                var branches = doc.Descendants("rule")
                                  .Elements()
                                  .Where(e => e.Name.LocalName.StartsWith("branch"));

                // 尋找 Qualifier 符合的 branch
                foreach (var branch in branches)
                {
                    var qualifier = branch.Element("Qualifier")?.Value?.Trim();

                    // 匹配格式: ERD_a9='0A0A0001' 或空值 (預設規則)
                    if (!string.IsNullOrEmpty(qualifier))
                    {
                        // 提取單引號內的值
                        var match = System.Text.RegularExpressions.Regex.Match(
                            qualifier,
                            @"ERD_a9='([^']+)'"
                        );

                        if (match.Success && match.Groups[1].Value == a9Code)
                        {
                            return branch.Element("Target")?.Value?.Trim();
                        }
                    }
                    else if (string.IsNullOrEmpty(qualifier))
                    {
                        // 空 Qualifier 為預設規則 (通常在最後)
                        // 若前面沒有符合的，最後會回傳這個
                        continue;
                    }
                }

                // 如果沒有找到對應的規則，找預設規則 (空 Qualifier)
                var defaultBranch = branches.FirstOrDefault(b =>
                    string.IsNullOrWhiteSpace(b.Element("Qualifier")?.Value)
                );

                return defaultBranch?.Element("Target")?.Value?.Trim();
            }
            catch (Exception ex)
            {
                // 記錄錯誤或拋出
                throw new InvalidOperationException($"解析 Dispatch XML 失敗: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 取得 Domain 資訊 (Suffix, RDN, FDN)。
        /// </summary>
        public static (string Suffix, string RDN, string FDN)? GetDomainInfo(string descriptionXml)
        {
            if (string.IsNullOrWhiteSpace(descriptionXml))
                return null;

            try
            {
                var doc = XDocument.Parse(descriptionXml);
                var domain = doc.Element("domain");

                if (domain == null)
                    return null;

                return (
                    Suffix: domain.Element("suffix")?.Value?.Trim() ?? string.Empty,
                    RDN: domain.Element("RDN")?.Value?.Trim() ?? string.Empty,
                    FDN: domain.Element("FDN")?.Value?.Trim() ?? string.Empty
                );
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 取得所有規則清單 (用於顯示或偵錯)。
        /// </summary>
        public static List<(string Branch, string Qualifier, string Verb, string Target)> GetAllRules(string descriptionXml)
        {
            var result = new List<(string, string, string, string)>();

            if (string.IsNullOrWhiteSpace(descriptionXml))
                return result;

            try
            {
                var doc = XDocument.Parse(descriptionXml);
                var branches = doc.Descendants("rule")
                                  .Elements()
                                  .Where(e => e.Name.LocalName.StartsWith("branch"));

                foreach (var branch in branches)
                {
                    result.Add((
                        Branch: branch.Name.LocalName,
                        Qualifier: branch.Element("Qualifier")?.Value?.Trim() ?? string.Empty,
                        Verb: branch.Element("Verb")?.Value?.Trim() ?? string.Empty,
                        Target: branch.Element("Target")?.Value?.Trim() ?? string.Empty
                    ));
                }
            }
            catch
            {
                // 忽略錯誤
            }

            return result;
        }


        public static string GetDcValueAt(string dn, int index = 0)
        {
            if (string.IsNullOrWhiteSpace(dn)) return string.Empty;

            var dcValues = dn.Split(',')
                             .Select(part => part.Trim())
                             .Where(part => part.StartsWith("dc=", StringComparison.OrdinalIgnoreCase))
                             .Select(part => part["dc=".Length..])
                             .ToList();

            return index < dcValues.Count ? dcValues[index] : string.Empty;
        }
    }
}


/*
   <domain>
    <suffix>dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</suffix>
    <RDN>dc=Open</RDN>
    <FDN>新票據</FDN>
   </domain>
   <rule>
    <branch01>
     <Qualifier>ERD_a9='0A0A0001'</Qualifier>
     <Verb>move</Verb>
     <Target>dc=ExreCheck,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</Target>
    </branch01>
    <branch02>
     <Qualifier>ERD_a9='0A0A0002'</Qualifier>
     <Verb>move</Verb>
     <Target>dc=Manual1,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</Target>
    </branch02>
    <branch03>
     <Qualifier>ERD_a9='0A0A0003'</Qualifier>
     <Verb>move</Verb>
     <Target>dc=Item1,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</Target>
    </branch03>
    <branch04>
     <Qualifier>ERD_a9='0A0A0004'</Qualifier>
     <Verb>move</Verb>
     <Target>dc=Item1,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</Target>
    </branch04>
    <branch05>
     <Qualifier>ERD_a9='0A0A0005'</Qualifier>
     <Verb>move</Verb>
     <Target>dc=Manual1V,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</Target>
    </branch05>
    <branch06>
     <Qualifier>ERD_a9='0A0A0006'</Qualifier>
     <Verb>move</Verb>
     <Target>dc=Manual1V,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</Target>
    </branch06>
    <branch07>
     <Qualifier>ERD_a9='0A0A0007'</Qualifier>
     <Verb>move</Verb>
     <Target>dc=Dealing,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</Target>
    </branch07>
    <branch08>
     <Qualifier>ERD_a9='0A0A0008'</Qualifier>
     <Verb>move</Verb>
     <Target>dc=ItemCheck,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</Target>
    </branch08>
    <branch09>
     <Qualifier>ERD_a9='0A0A0009'</Qualifier>
     <Verb>move</Verb>
     <Target>dc=Manual1V,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</Target>
    </branch09>
    <branch10>
     <Qualifier>ERD_a9='0A0A0010'</Qualifier>
     <Verb>move</Verb>
     <Target>dc=Manual1V,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</Target>
    </branch10>
    <branch11>
     <Qualifier>ERD_a9='0A0A0011'</Qualifier>
     <Verb>move</Verb>
     <Target>dc=Item1,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</Target>
    </branch11>
    <branch12>
     <Qualifier>ERD_a9='0A0A0012'</Qualifier>
     <Verb>move</Verb>
     <Target>dc=Item1,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</Target>
    </branch12>
    <branch13>
     <Qualifier>ERD_a9='0A0A0013'</Qualifier>
     <Verb>move</Verb>
     <Target>dc=Manual1V,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</Target>
    </branch13>
    <branch14>
     <Qualifier>ERD_a9='0A0A0014'</Qualifier>
     <Verb>move</Verb>
     <Target>dc=Manual1V,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</Target>
    </branch14>
    <branch15>
     <Qualifier>ERD_a9='0A0A0015'</Qualifier>
     <Verb>move</Verb>
     <Target>dc=Dealing,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</Target>
    </branch15>
    <branch100>
     <Qualifier>ERD_a9='0A0A0100'</Qualifier>
     <Verb>move</Verb>
     <Target>dc=Dealing,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</Target>
    </branch100>
    <branch89>
     <Qualifier>ERD_a9='0A0A0089'</Qualifier>
     <Verb>move</Verb>
     <Target>dc=Ck05V,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</Target>
    </branch89>
    <branch99>
     <Qualifier>ERD_a9='0A0A0099'</Qualifier>
     <Verb>move</Verb>
     <Target>dc=Ck05V,dc=Server,dc=VM BANK,dc=Check,dc=NIBOX</Target>
    </branch99>
   </rule>
 
  
 
 
 */
