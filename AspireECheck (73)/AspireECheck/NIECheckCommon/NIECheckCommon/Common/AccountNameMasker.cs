using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace NIECheckCommon.Common
{
    /// <summary>
    /// 戶名類別。
    /// </summary>
    public enum AccountNameType
    {
        /// <summary>
        /// 個人戶。
        /// </summary>
        Individual,

        /// <summary>
        /// 原住民中文姓名，例如：莫那・魯道。
        /// </summary>
        IndigenousChinese,

        /// <summary>
        /// 外籍人士或原住民羅馬拼音姓名，例如：Celine Dion。
        /// </summary>
        ForeignOrRomanized,

        /// <summary>
        /// 企業戶，不進行遮罩。
        /// </summary>
        Corporate,

        /// <summary>
        /// 獨資企業，遮罩戶名的字首及字尾。
        /// </summary>
        SoleProprietorship,

        /// <summary>
        /// 虛擬帳號。
        /// 遮罩實體帳戶戶名的字首及字尾，並加上「虛擬帳號收款－」。
        /// </summary>
        VirtualAccount
    }

    /// <summary>
    /// 電子支票平台戶名遮罩處理器。
    /// </summary>
    public static class AccountNameMasker
    {
        private const string VirtualAccountPrefix = "虛擬帳號收款－";

        /// <summary>
        /// 依照戶名類別執行遮罩。
        /// </summary>
        /// <param name="accountName">原始戶名。</param>
        /// <param name="accountNameType">戶名類別。</param>
        /// <returns>遮罩後的戶名。</returns>
        public static string Mask(
            string? accountName,
            AccountNameType accountNameType)
        {
            if (string.IsNullOrWhiteSpace(accountName))
            {
                return string.Empty;
            }

            string normalizedName = accountName.Trim();

            return accountNameType switch
            {
                AccountNameType.Individual =>
                    MaskIndividual(normalizedName),

                AccountNameType.IndigenousChinese =>
                    MaskIndigenousChinese(normalizedName),

                AccountNameType.ForeignOrRomanized =>
                    MaskForeignOrRomanized(normalizedName),

                AccountNameType.Corporate =>
                    normalizedName,

                AccountNameType.SoleProprietorship =>
                    MaskFirstAndLastCharacter(normalizedName),

                AccountNameType.VirtualAccount =>
                    VirtualAccountPrefix +
                    MaskFirstAndLastCharacter(normalizedName),

                _ => throw new ArgumentOutOfRangeException(
                    nameof(accountNameType),
                    accountNameType,
                    "不支援的戶名類別。")
            };
        }

        /// <summary>
        /// 個人戶遮罩。
        ///
        /// 2 字：遮罩第 2 字。
        /// 3 字以上：保留字首及字尾，中間全部遮罩。
        /// </summary>
        private static string MaskIndividual(string name)
        {
            List<string> elements = GetTextElements(name);

            return elements.Count switch
            {
                0 => string.Empty,
                1 => elements[0],
                2 => elements[0] + "○",
                _ => elements[0] +
                     new string('○', elements.Count - 2) +
                     elements[^1]
            };
        }

        /// <summary>
        /// 原住民中文姓名遮罩。
        ///
        /// 每一段中文姓名皆保留字首及字尾，中間遮罩；
        /// 「・」、空白及連字號等分隔符號原樣保留。
        ///
        /// 例如：莫那・魯道 → 莫○・○道
        /// </summary>
        private static string MaskIndigenousChinese(string name)
        {
            return MaskSeparatedName(
                name,
                MaskChineseNamePart);
        }

        /// <summary>
        /// 外籍人士或原住民羅馬拼音遮罩。
        ///
        /// 每個英文姓名片段保留字首及字尾，中間以半形星號遮罩。
        ///
        /// 例如：
        /// Mona Rudo   → M**a R**o
        /// Celine Dion → C****e D**n
        /// </summary>
        private static string MaskForeignOrRomanized(string name)
        {
            return MaskSeparatedName(
                name,
                MaskRomanizedNamePart);
        }

        /// <summary>
        /// 中文姓名片段遮罩。
        /// </summary>
        private static string MaskChineseNamePart(string part)
        {
            List<string> elements = GetTextElements(part);

            return elements.Count switch
            {
                0 => string.Empty,

                // 單一字元沒有中間文字可遮罩，因此保留。
                1 => elements[0],

                // 兩字片段：依「保留字首及字尾，中間遮罩」的範例精神，
                // 第一段通常保留字首，第二段通常保留字尾。
                // 實際由 MaskIndigenousChineseSegments 處理。
                2 => elements[0] + elements[1],

                _ => elements[0] +
                     new string('○', elements.Count - 2) +
                     elements[^1]
            };
        }

        /// <summary>
        /// 羅馬拼音或外文姓名片段遮罩。
        /// </summary>
        private static string MaskRomanizedNamePart(string part)
        {
            List<string> elements = GetTextElements(part);

            return elements.Count switch
            {
                0 => string.Empty,
                1 => elements[0],
                2 => elements[0] + elements[1],
                _ => elements[0] +
                     new string('*', elements.Count - 2) +
                     elements[^1]
            };
        }

        /// <summary>
        /// 遮罩由空白、間隔號、連字號等符號分隔的姓名。
        /// </summary>
        private static string MaskSeparatedName(
            string name,
            Func<string, string> partMasker)
        {
            List<NameToken> tokens = TokenizeName(name);

            if (tokens.Count == 0)
            {
                return string.Empty;
            }

            // 原住民中文姓名的規格範例具有特殊行為：
            // 莫那・魯道 → 莫○・○道
            if (partMasker == MaskChineseNamePart)
            {
                return MaskIndigenousChineseTokens(tokens);
            }

            var result = new StringBuilder();

            foreach (NameToken token in tokens)
            {
                result.Append(
                    token.IsSeparator
                        ? token.Value
                        : partMasker(token.Value));
            }

            return result.ToString();
        }

        /// <summary>
        /// 處理原住民中文姓名各片段。
        ///
        /// 範例：莫那・魯道
        /// 第一段「莫那」保留字首，遮罩字尾：莫○
        /// 第二段「魯道」遮罩字首，保留字尾：○道
        /// </summary>
        private static string MaskIndigenousChineseTokens(
            IReadOnlyList<NameToken> tokens)
        {
            var result = new StringBuilder();

            List<int> nameTokenIndexes = tokens
                .Select((token, index) => new
                {
                    Token = token,
                    Index = index
                })
                .Where(x => !x.Token.IsSeparator)
                .Select(x => x.Index)
                .ToList();

            for (int tokenIndex = 0;
                 tokenIndex < tokens.Count;
                 tokenIndex++)
            {
                NameToken token = tokens[tokenIndex];

                if (token.IsSeparator)
                {
                    result.Append(token.Value);
                    continue;
                }

                int namePartPosition =
                    nameTokenIndexes.IndexOf(tokenIndex);

                result.Append(
                    MaskIndigenousChinesePart(
                        token.Value,
                        namePartPosition,
                        nameTokenIndexes.Count));
            }

            return result.ToString();
        }

        private static string MaskIndigenousChinesePart(
            string part,
            int partIndex,
            int totalParts)
        {
            List<string> elements = GetTextElements(part);

            if (elements.Count == 0)
            {
                return string.Empty;
            }

            if (elements.Count == 1)
            {
                return elements[0];
            }

            if (totalParts == 1)
            {
                return elements.Count == 2
                    ? elements[0] + "○"
                    : elements[0] +
                      new string('○', elements.Count - 2) +
                      elements[^1];
            }

            // 第一段：保留第一字，其餘遮罩。
            if (partIndex == 0)
            {
                return elements[0] +
                       new string('○', elements.Count - 1);
            }

            // 最後一段：保留最後一字，其餘遮罩。
            if (partIndex == totalParts - 1)
            {
                return new string('○', elements.Count - 1) +
                       elements[^1];
            }

            // 中間片段全部遮罩。
            return new string('○', elements.Count);
        }

        /// <summary>
        /// 遮罩整個戶名的第一個及最後一個有效文字字元，
        /// 中間內容全部保留。
        ///
        /// 例如：
        /// 元宏企業社 → ○宏企業○
        /// 某某企業社-司馬懿 → ○某企業社-司馬○
        /// </summary>
        private static string MaskFirstAndLastCharacter(string name)
        {
            List<string> elements = GetTextElements(name);

            if (elements.Count == 0)
            {
                return string.Empty;
            }

            List<int> maskableIndexes = elements
                .Select((value, index) => new
                {
                    Value = value,
                    Index = index
                })
                .Where(x => IsMaskableTextElement(x.Value))
                .Select(x => x.Index)
                .ToList();

            if (maskableIndexes.Count == 0)
            {
                return name;
            }

            if (maskableIndexes.Count == 1)
            {
                elements[maskableIndexes[0]] = "○";
                return string.Concat(elements);
            }

            elements[maskableIndexes[0]] = "○";
            elements[maskableIndexes[^1]] = "○";

            return string.Concat(elements);
        }

        /// <summary>
        /// 判斷文字元素是否為應遮罩的文字，
        /// 空白與標點符號不視為可遮罩字元。
        /// </summary>
        private static bool IsMaskableTextElement(string textElement)
        {
            if (string.IsNullOrWhiteSpace(textElement))
            {
                return false;
            }

            UnicodeCategory category =
                CharUnicodeInfo.GetUnicodeCategory(textElement, 0);

            return category is
                UnicodeCategory.UppercaseLetter or
                UnicodeCategory.LowercaseLetter or
                UnicodeCategory.TitlecaseLetter or
                UnicodeCategory.ModifierLetter or
                UnicodeCategory.OtherLetter or
                UnicodeCategory.DecimalDigitNumber or
                UnicodeCategory.LetterNumber or
                UnicodeCategory.OtherNumber;
        }

        /// <summary>
        /// 將姓名拆分為姓名片段及分隔符號。
        /// 分隔符號包含空白、間隔號、連字號、撇號等。
        /// </summary>
        private static List<NameToken> TokenizeName(string name)
        {
            List<string> elements = GetTextElements(name);
            var tokens = new List<NameToken>();
            var currentPart = new StringBuilder();

            foreach (string element in elements)
            {
                if (IsNameSeparator(element))
                {
                    if (currentPart.Length > 0)
                    {
                        tokens.Add(
                            new NameToken(
                                currentPart.ToString(),
                                false));

                        currentPart.Clear();
                    }

                    tokens.Add(new NameToken(element, true));
                }
                else
                {
                    currentPart.Append(element);
                }
            }

            if (currentPart.Length > 0)
            {
                tokens.Add(
                    new NameToken(
                        currentPart.ToString(),
                        false));
            }

            return tokens;
        }

        private static bool IsNameSeparator(string element)
        {
            if (string.IsNullOrEmpty(element))
            {
                return false;
            }

            return element.All(
                character =>
                    char.IsWhiteSpace(character) ||
                    character is
                        '・' or
                        '·' or
                        '．' or
                        '.' or
                        '-' or
                        '－' or
                        '—' or
                        '\'' or
                        '’');
        }

        /// <summary>
        /// 以 Unicode 文字元素切割字串，避免代理字元、
        /// 組合字元或罕見中文字被拆開。
        /// </summary>
        private static List<string> GetTextElements(string value)
        {
            var result = new List<string>();
            TextElementEnumerator enumerator =
                StringInfo.GetTextElementEnumerator(value);

            while (enumerator.MoveNext())
            {
                result.Add(enumerator.GetTextElement());
            }

            return result;
        }

        private sealed record NameToken(
            string Value,
            bool IsSeparator);
    }
}