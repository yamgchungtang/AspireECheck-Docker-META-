extern alias twPDF;
using Humanizer.Bytes;
using Newtonsoft.Json;
using NIBankECheck.Common;
using NIECheckCommon.Common;
using NIECheckCommon.Models;
using NIECheckCommon.Models;
//using Xunit;
using NIECheckCommon.Models;
using NIGateV3._1.Common;
using NuGet.ContentModel;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Reflection;
using twPDF::twSharp.text.pdf;
// twService: Linux-friendly (iText4-based) replacement for the deleted Common\Spire.pdf\DynamicStampService.cs.
// FieldAttribute/FieldAttributeContainer/TwPdfService all now live in this namespace (part of the shared twPDF
// library), structurally identical to the old NIGateV3._1.Common.Spire.pdf versions.
using twService;
//using System.Reflection;
//using System.ComponentModel.DataAnnotations;
//using Newtonsoft.Json;
//using NIECheckCommon.Models;
//using NIGateV3._1.Common;


namespace NIBankECheck.Common
{
    /// <summary>
    /// Represents the data required for filling a form, including form field values and the associated PDF document.
    /// </summary>
    
    public class FormFillingDTO
    {
        public CheckFillingDataDTO CheckFillingData { get; set; } = new();
        public byte[]? bytePDF { get; set; }
    }


    /// <summary>
    /// Provides functionality to fill PDF forms using data supplied in a form filling data transfer object (DTO).
    /// </summary>
    /// <remarks>The FormFill class acts as a high-level service for populating PDF forms with user-provided
    /// data. It relies on an underlying ISpireService implementation to perform the actual PDF manipulation. This class
    /// is typically used in scenarios where application logic needs to generate completed PDF forms based on structured
    /// input data.</remarks>
    //public class FormFill
    //{
    //    private readonly TwPdfService _spireService;
    //    private readonly twDocument _twDocument;
    //    public FormFill(/*TwPdfService spireService*/)
    //    {
    //        //_spireService = spireService;
    //        _twDocument = new();
    //    }

    //    public byte[] FormFilling(FormFillingDTO formFillingDTO)
    //    {
    //        FieldAttributeContainer fieldAttributeContainer = CheckFillingDataDTOConverter.ToFieldAttributeContainer(formFillingDTO.CheckFillingData);
    //        //byte[] pdfOut = _spireService.FillPDFForm(formFillingDTO.bytePDF, /*ownerPass*/"", v, /*bool forPartialFilled = */false);

    //        _twDocument.OpenEdit(formFillingDTO.bytePDF, "");
    //        _twDocument.FillPDFFormTextBox(/*BaseFont customFont*/null,/* FieldAttributeContainer */fieldAttributeContainer, /*bool forPartialFilled =*/ false, /*float minFontHeight =*/ 8.5f, /*string fontfaceForSizing =*/ "細明體");
    //        return _twDocument.GetFinalBytes();
    //    }
    //}

    //public class FormFillingDTO
    //{
    //    public CheckFillingDataDTO CheckFillingData { get; set; } = new();
    //    public byte[]? bytePDF { get; set; }
    //}

    public class FormFill
    {
        public byte[] FormFilling(FormFillingDTO formFillingDTO)
        {
            ArgumentNullException.ThrowIfNull(formFillingDTO);
            ArgumentNullException.ThrowIfNull(formFillingDTO.CheckFillingData);

            if (formFillingDTO.bytePDF is null || formFillingDTO.bytePDF.Length == 0)
                throw new ArgumentException("bytePDF is null or empty.", nameof(formFillingDTO.bytePDF));

            var fieldAttributeContainer =
                CheckFillingDataDTOConverter.ToFieldAttributeContainer(formFillingDTO.CheckFillingData);

            // 每次呼叫使用新的文件實例，避免狀態污染
            var doc = new twDocument();
            doc.OpenEdit(formFillingDTO.bytePDF, string.Empty);
            doc.FillPDFFormTextBox(
                null,
                fieldAttributeContainer,
                false,
                8.5f,
                "細明體");

            return doc.GetFinalBytes();
        }
    }


    /// <summary>
    /// 轉換器：將 CheckFillingDataDTO 轉換為 FieldAttributeContainer
    /// Converter: Converts CheckFillingDataDTO to FieldAttributeContainer for PDF form filling
    /// </summary>
    public static class CheckFillingDataDTOConverter
    {
        /// <summary>
        /// 將 CheckFillingDataDTO 轉換為 FieldAttributeContainer
        /// Converts CheckFillingDataDTO to FieldAttributeContainer
        /// </summary>
        /// <param name="source">來源 CheckFillingDataDTO 物件 / Source CheckFillingDataDTO object</param>
        /// <returns>轉換後的 FieldAttributeContainer / Converted FieldAttributeContainer</returns>
        /// <exception cref="ArgumentNullException">當 source 為 null 時拋出 / Thrown when source is null</exception>
        public static FieldAttributeContainer ToFieldAttributeContainer(this CheckFillingDataDTO source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source), "CheckFillingDataDTO cannot be null");
            }

            var container = new FieldAttributeContainer
            {
                dic = new Dictionary<string, FieldAttribute>()
            };

            // 支票號碼 (Check Number)
            AddFieldIfNotEmpty(container.dic, "checkNo", source.checkNo, "Text");

            // 發票日 (Issue Date)
            AddFieldIfNotEmpty(container.dic, "checkD", source.checkD, "Date");

            // 發票人帳號/支存帳號 (Drawer Account Number)
            AddFieldIfNotEmpty(container.dic, "drwrAcctNo", source.drwrAcctNo, "Text");

            // 受款人帳號 (Payee Account Info)
            AddFieldIfNotEmpty(container.dic, "payeeAcctInfo", source.payeeAcctInfo, "Text");

            // 金額字串 (Amount String - Chinese format)
            AddFieldIfNotEmpty(container.dic, "amtString", source.amtString, "Text");

            // 金額 (Amount - Numeric)
            AddFieldIfNotEmpty(container.dic, "amt", source.amt, "Number");

            // 付款行 (Drawer Bank)
            AddFieldIfNotEmpty(container.dic, "drwrBank", source.drwrBank, "Text");

            // 禁止背書轉讓 (Payee Only)
            AddField(container.dic, "payeeOnly", source.payeeOnly.ToString(), "Boolean");

            // MICR 字串 (MICR String)
            AddFieldIfNotEmpty(container.dic, "MICRString", source.MICRString, "Text");

            return container;
        }

        /// <summary>
        /// 批次轉換多個 CheckFillingDataDTO 為 FieldAttributeContainer 列表
        /// Batch converts multiple CheckFillingDataDTO to FieldAttributeContainer list
        /// </summary>
        /// <param name="sources">來源 CheckFillingDataDTO 集合 / Source CheckFillingDataDTO collection</param>
        /// <returns>轉換後的 FieldAttributeContainer 列表 / Converted FieldAttributeContainer list</returns>
        public static List<FieldAttributeContainer> ToFieldAttributeContainers(this IEnumerable<CheckFillingDataDTO> sources)
        {
            if (sources == null)
            {
                throw new ArgumentNullException(nameof(sources), "CheckFillingDataDTO collection cannot be null");
            }

            return sources.Select(s => s.ToFieldAttributeContainer()).ToList();
        }

        /// <summary>
        /// 加入欄位屬性（僅當值不為空時）
        /// Adds field attribute only when value is not empty
        /// </summary>
        private static void AddFieldIfNotEmpty(Dictionary<string, FieldAttribute> dictionary, string name, string value, string type = "Text")
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                AddField(dictionary, name, value, type);
            }
        }

        /// <summary>
        /// 加入欄位屬性
        /// Adds field attribute
        /// </summary>
        //private static void AddField(Dictionary<string, FieldAttribute> dictionary, string name, string value, string type = "Text")
        //{
        //    dictionary[name] = new FieldAttribute
        //    {
        //        Name = name,
        //        Value = value ?? string.Empty,
        //        Type = /*type*/null
        //    };
        //}
        private static void AddField(Dictionary<string, FieldAttribute> dictionary, string name, string value, string type = "Text")
        {
            dictionary[name] = new FieldAttribute
            {
                Name = name,
                Value = value ?? string.Empty,
                Type = type
            };
        }
        /// <summary>
        /// 自訂欄位對應轉換
        /// Custom field mapping conversion
        /// </summary>
        /// <param name="source">來源物件 / Source object</param>
        /// <param name="fieldMappings">欄位對應字典 (DTO屬性名 -> PDF欄位名) / Field mappings (DTO property -> PDF field name)</param>
        /// <returns>轉換後的 FieldAttributeContainer / Converted FieldAttributeContainer</returns>
        public static FieldAttributeContainer ToFieldAttributeContainerWithMapping(
            this CheckFillingDataDTO source,
            Dictionary<string, string> fieldMappings)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source), "CheckFillingDataDTO cannot be null");
            }

            if (fieldMappings == null || fieldMappings.Count == 0)
            {
                // 若無對應，使用預設轉換 / If no mapping, use default conversion
                return source.ToFieldAttributeContainer();
            }

            var container = new FieldAttributeContainer
            {
                dic = new Dictionary<string, FieldAttribute>()
            };

            var sourceType = typeof(CheckFillingDataDTO);

            foreach (var mapping in fieldMappings)
            {
                var propertyName = mapping.Key;
                var fieldName = mapping.Value;

                var property = sourceType.GetProperty(propertyName);
                if (property != null)
                {
                    var value = property.GetValue(source)?.ToString() ?? string.Empty;

                    // 根據屬性類型判斷欄位類型 / Determine field type based on property type
                    string fieldType = property.PropertyType.Name switch
                    {
                        nameof(Boolean) => "Boolean",
                        nameof(Int32) or nameof(Int64) or nameof(Decimal) or nameof(Double) => "Number",
                        nameof(DateTime) or nameof(DateTimeOffset) => "Date",
                        _ => "Text"
                    };

                    AddField(container.dic, fieldName, value, fieldType);
                }
            }

            return container;
        }

        /// <summary>
        /// 合併多個 FieldAttributeContainer
        /// Merges multiple FieldAttributeContainer objects
        /// </summary>
        /// <param name="containers">要合併的容器集合 / Containers to merge</param>
        /// <returns>合併後的 FieldAttributeContainer / Merged FieldAttributeContainer</returns>
        public static FieldAttributeContainer Merge(params FieldAttributeContainer[] containers)
        {
            var result = new FieldAttributeContainer
            {
                dic = new Dictionary<string, FieldAttribute>()
            };

            foreach (var container in containers)
            {
                if (container?.dic != null)
                {
                    foreach (var kvp in container.dic)
                    {
                        result.dic[kvp.Key] = kvp.Value;
                    }
                }
            }

            return result;
        }
    }
}

#region form filling template
namespace NIBankECheck.Common
{
    /// <summary>
    /// 表單填寫資料傳輸物件 (泛型版本)
    /// Form filling data transfer object (Generic version)
    /// </summary>
    /// <typeparam name="T">表單資料類型 / Form data type</typeparam>
    public class FormFillingDTO<T> where T : class
    {
        /// <summary>
        /// 表單填寫資料 / Form filling data
        /// </summary>
        public T FormData { get; set; } = default!;

        /// <summary>
        /// PDF 範本檔案位元組陣列 / PDF template file byte array
        /// </summary>
        public byte[] PdfTemplate { get; set; } = Array.Empty<byte>();
    }

    /// <summary>
    /// 原始 FormFillingDTO (保持向後相容)
    /// Original FormFillingDTO (for backward compatibility)
    /// </summary>
    //[Obsolete("Use FormFillingDTO<CheckFillingDataDTO> instead for type safety")]
    //public class FormFillingDTO
    //{
    //    /// <summary>
    //    /// 支票填寫資料 / Check filling data
    //    /// </summary>
    //    public CheckFillingDataDTO CheckFillingData { get; set; } = new();

    //    /// <summary>
    //    /// PDF 範本檔案位元組陣列 / PDF template file byte array
    //    /// </summary>
    //    public byte[] bytePDF { get; set; } = Array.Empty<byte>();
    //}

    /// <summary>
    /// 提供使用資料傳輸物件填寫 PDF 表單的功能 (泛型版本)
    /// Provides functionality to fill PDF forms using data supplied in a form filling data transfer object (Generic version)
    /// </summary>
    /// <typeparam name="T">表單資料類型 / Form data type</typeparam>
    /// <remarks>
    /// FormFill 類別作為填寫 PDF 表單的高階服務，使用使用者提供的資料。
    /// 它依賴底層的 ISpireService 實作來執行實際的 PDF 操作。
    /// 此類別通常用於應用程式邏輯需要根據結構化輸入資料產生完整的 PDF 表單的情境。
    /// 
    /// The FormFill class acts as a high-level service for populating PDF forms with user-provided data.
    /// It relies on an underlying ISpireService implementation to perform the actual PDF manipulation.
    /// This class is typically used in scenarios where application logic needs to generate completed PDF forms
    /// based on structured input data.
    /// </remarks>
    public class FormFill<T> where T : class
    {
        private readonly ITwPdfService _twPdfService;
        private readonly ConverterOptions? _defaultOptions;

        /// <summary>
        /// 初始化 FormFill 實例
        /// Initializes a FormFill instance
        /// </summary>
        /// <param name="twPdfService">twPDF 表單填寫服務 / twPDF form-filling service</param>
        /// <param name="defaultOptions">預設轉換選項 / Default converter options</param>
        public FormFill(ITwPdfService twPdfService, ConverterOptions? defaultOptions = null)
        {
            _twPdfService = twPdfService ?? throw new ArgumentNullException(nameof(twPdfService));
            _defaultOptions = defaultOptions;
        }

        /// <summary>
        /// 填寫 PDF 表單
        /// Fills the PDF form
        /// </summary>
        /// <param name="formFillingDTO">表單填寫資料 / Form filling data</param>
        /// <param name="forPartialFilled">是否為部分填寫 / Whether for partial filling</param>
        /// <param name="options">轉換選項 (可覆寫預設選項) / Converter options (overrides default options)</param>
        /// <returns>填寫完成的 PDF 位元組陣列 / Filled PDF byte array</returns>
        /// <exception cref="ArgumentNullException">當 formFillingDTO 為 null 時拋出 / Thrown when formFillingDTO is null</exception>
        public byte[] FillForm(FormFillingDTO<T> formFillingDTO, bool forPartialFilled = false, ConverterOptions? options = null)
        {
            if (formFillingDTO == null)
                throw new ArgumentNullException(nameof(formFillingDTO), "FormFillingDTO cannot be null");

            if (formFillingDTO.FormData == null)
                throw new ArgumentNullException(nameof(formFillingDTO.FormData), "Form data cannot be null");

            if (formFillingDTO.PdfTemplate == null || formFillingDTO.PdfTemplate.Length == 0)
                throw new ArgumentException("PDF template cannot be null or empty", nameof(formFillingDTO.PdfTemplate));

            // 使用提供的選項，若無則使用預設選項 / Use provided options, or default options if not provided
            var converterOptions = options ?? _defaultOptions;

            // 轉換表單資料為欄位屬性容器 / Convert form data to field attribute container
            FieldAttributeContainer fieldContainer = formFillingDTO.FormData.ToFieldAttributeContainer(converterOptions);

            // 填寫 PDF 表單 / Fill PDF form
            //byte[] pdfOut = _spireService.FillPDFForm(formFillingDTO.PdfTemplate, /*ownerPass*/"", fieldContainer, forPartialFilled);

            // 每次呼叫使用新的文件實例，避免狀態污染
            var doc = new twDocument();
            doc.OpenEdit(formFillingDTO.PdfTemplate, string.Empty);
            doc.FillPDFFormTextBox(
                null,
                fieldContainer,
                false,
                8.5f,
                "細明體");

            return doc.GetFinalBytes();

        }

        /// <summary>
        /// 填寫 PDF 表單 (使用自訂欄位對應)
        /// Fills the PDF form (with custom field mappings)
        /// </summary>
        /// <param name="formFillingDTO">表單填寫資料 / Form filling data</param>
        /// <param name="fieldMappings">欄位對應 (屬性名 -> PDF 欄位名) / Field mappings (Property name -> PDF field name)</param>
        /// <param name="forPartialFilled">是否為部分填寫 / Whether for partial filling</param>
        /// <returns>填寫完成的 PDF 位元組陣列 / Filled PDF byte array</returns>
        public byte[] FillFormWithMapping(
            FormFillingDTO<T> formFillingDTO,
            Dictionary<string, string> fieldMappings,
            bool forPartialFilled = false)
        {
            var options = _defaultOptions != null
                ? new ConverterOptions
                {
                    FieldMappings = fieldMappings,
                    IncludeEmptyValues = _defaultOptions.IncludeEmptyValues,
                    UseCamelCase = _defaultOptions.UseCamelCase,
                    UseDisplayName = _defaultOptions.UseDisplayName,
                    DateTimeFormat = _defaultOptions.DateTimeFormat,
                    BooleanFormat = _defaultOptions.BooleanFormat
                }
                : new ConverterOptions { FieldMappings = fieldMappings };

            return FillForm(formFillingDTO, forPartialFilled, options);
        }

        /// <summary>
        /// 批次填寫多個 PDF 表單
        /// Batch fills multiple PDF forms
        /// </summary>
        /// <param name="formFillingDTOs">表單填寫資料集合 / Form filling data collection</param>
        /// <param name="forPartialFilled">是否為部分填寫 / Whether for partial filling</param>
        /// <param name="options">轉換選項 / Converter options</param>
        /// <returns>填寫完成的 PDF 位元組陣列列表 / List of filled PDF byte arrays</returns>
        public List<byte[]> FillForms(
            IEnumerable<FormFillingDTO<T>> formFillingDTOs,
            bool forPartialFilled = false,
            ConverterOptions? options = null)
        {
            if (formFillingDTOs == null)
                throw new ArgumentNullException(nameof(formFillingDTOs));

            return formFillingDTOs
                .Select(dto => FillForm(dto, forPartialFilled, options))
                .ToList();
        }
    }

    /// <summary>
    /// 原始 FormFill 類別 (保持向後相容)
    /// Original FormFill class (for backward compatibility)
    /// </summary>
   // [Obsolete("Use FormFill<CheckFillingDataDTO> instead for better type safety and flexibility")]
    //public class FormFill
    //{
    //    private readonly ISpireService _spireService;

    //    public FormFill(ISpireService spireService)
    //    {
    //        _spireService = spireService;
    //    }

    //    public byte[] FormFilling(FormFillingDTO formFillingDTO)
    //    {
    //        FieldAttributeContainer v = CheckFillingDataDTOConverter.ToFieldAttributeContainer(formFillingDTO.CheckFillingData);
    //        byte[] pdfOut = _spireService.FillPDFForm(formFillingDTO.bytePDF, v, /*bool forPartialFilled = */false);
    //        return pdfOut;
    //    }
    //}

    /// <summary>
    /// FormFill 工廠類別，用於建立 FormFill 實例
    /// FormFill factory class for creating FormFill instances
    /// </summary>
   
}
#endregion form filling template

#region  FieldAttributeContainerConverter template
namespace NIBankECheck.Common
{
    /// <summary>
    /// 泛型轉換器：將任意物件轉換為 FieldAttributeContainer
    /// Generic Converter: Converts any object to FieldAttributeContainer for PDF form filling
    /// </summary>
    public static class FieldAttributeContainerConverter
    {
        /// <summary>
        /// 將任意物件轉換為 FieldAttributeContainer (泛型版本)
        /// Converts any object to FieldAttributeContainer (Generic version)
        /// </summary>
        /// <typeparam name="T">來源物件類型 / Source object type</typeparam>
        /// <param name="source">來源物件 / Source object</param>
        /// <param name="options">轉換選項 / Conversion options</param>
        /// <returns>轉換後的 FieldAttributeContainer / Converted FieldAttributeContainer</returns>
        /// <exception cref="ArgumentNullException">當 source 為 null 時拋出 / Thrown when source is null</exception>
        public static FieldAttributeContainer ToFieldAttributeContainer<T>(
            this T source,
            ConverterOptions? options = null) where T : class
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source), $"{typeof(T).Name} cannot be null");
            }

            options ??= new ConverterOptions();

            var container = new FieldAttributeContainer
            {
                dic = new Dictionary<string, FieldAttribute>()
            };

            var sourceType = typeof(T);
            var properties = sourceType.GetProperties(BindingFlags.Public | BindingFlags.Instance);

            foreach (var property in properties)
            {
                // 檢查是否要忽略此屬性 / Check if property should be ignored
                if (ShouldIgnoreProperty(property, options))
                    continue;

                // 取得屬性名稱 (可能使用自訂對應) / Get property name (may use custom mapping)
                string fieldName = GetFieldName(property, options);

                // 取得屬性值 / Get property value
                var value = property.GetValue(source);
                string valueString = ConvertValueToString(value, property, options);

                // 檢查是否要包含空值 / Check if empty values should be included
                if (!options.IncludeEmptyValues && string.IsNullOrWhiteSpace(valueString) && property.PropertyType != typeof(bool))
                    continue;

                // 決定欄位類型 / Determine field type
                string fieldType = GetFieldType(property, options);

                AddField(container.dic, fieldName, valueString, fieldType);
            }

            return container;
        }

        /// <summary>
        /// 批次轉換多個物件為 FieldAttributeContainer 列表 (泛型版本)
        /// Batch converts multiple objects to FieldAttributeContainer list (Generic version)
        /// </summary>
        public static List<FieldAttributeContainer> ToFieldAttributeContainers<T>(
            this IEnumerable<T> sources,
            ConverterOptions? options = null) where T : class
        {
            if (sources == null)
            {
                throw new ArgumentNullException(nameof(sources), $"{typeof(T).Name} collection cannot be null");
            }

            return sources.Select(s => s.ToFieldAttributeContainer(options)).ToList();
        }

        /// <summary>
        /// 判斷是否要忽略屬性
        /// Determines if property should be ignored
        /// </summary>
        private static bool ShouldIgnoreProperty(PropertyInfo property, ConverterOptions options)
        {
            // 檢查 JsonIgnore 屬性 / Check JsonIgnore attribute
            if (property.GetCustomAttribute<JsonIgnoreAttribute>() != null)
                return true;

            // 檢查是否在排除清單中 / Check if in exclusion list
            if (options.ExcludedProperties?.Contains(property.Name) == true)
                return true;

            // 檢查是否只包含特定屬性 / Check if only including specific properties
            if (options.IncludedProperties?.Any() == true && !options.IncludedProperties.Contains(property.Name))
                return true;

            return false;
        }

        /// <summary>
        /// 取得欄位名稱
        /// Gets the field name
        /// </summary>
        private static string GetFieldName(PropertyInfo property, ConverterOptions options)
        {
            // 優先使用自訂對應 / Prioritize custom mapping
            if (options.FieldMappings?.TryGetValue(property.Name, out var mappedName) == true)
                return mappedName;

            // 使用 Display 屬性名稱 / Use Display attribute name
            if (options.UseDisplayName)
            {
                var displayAttr = property.GetCustomAttribute<DisplayAttribute>();
                if (!string.IsNullOrEmpty(displayAttr?.Name))
                    return displayAttr.Name;
            }

            // 使用屬性名稱 / Use property name
            return options.UseCamelCase
                ? ToCamelCase(property.Name)
                : property.Name;
        }

        /// <summary>
        /// 將值轉換為字串
        /// Converts value to string
        /// </summary>
        private static string ConvertValueToString(object? value, PropertyInfo property, ConverterOptions options)
        {
            if (value == null)
                return string.Empty;

            // 自訂值轉換器 / Custom value converter
            if (options.ValueConverters?.TryGetValue(property.Name, out var converter) == true)
            {
                return converter(value);
            }

            // DateTime 特殊處理 / Special handling for DateTime
            if (value is DateTime dateTime)
            {
                return dateTime.ToString(options.DateTimeFormat ?? "yyyyMMdd");
            }

            if (value is DateTimeOffset dateTimeOffset)
            {
                return dateTimeOffset.ToString(options.DateTimeFormat ?? "yyyyMMdd");
            }

            // Boolean 特殊處理 / Special handling for Boolean
            if (value is bool boolValue)
            {
                return options.BooleanFormat switch
                {
                    BooleanFormat.TrueFalse => boolValue.ToString(),
                    BooleanFormat.YesNo => boolValue ? "Yes" : "No",
                    BooleanFormat.OneZero => boolValue ? "1" : "0",
                    BooleanFormat.Chinese => boolValue ? "是" : "否",
                    _ => boolValue.ToString()
                };
            }

            return value.ToString() ?? string.Empty;
        }

        /// <summary>
        /// 取得欄位類型
        /// Gets the field type
        /// </summary>
        private static string GetFieldType(PropertyInfo property, ConverterOptions options)
        {
            // 自訂類型對應 / Custom type mapping
            if (options.TypeMappings?.TryGetValue(property.Name, out var customType) == true)
                return customType;

            var propertyType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;

            return propertyType.Name switch
            {
                nameof(Boolean) => "Boolean",
                nameof(Int32) or nameof(Int64) or nameof(Decimal) or nameof(Double) or nameof(Single) => "Number",
                nameof(DateTime) or nameof(DateTimeOffset) => "Date",
                _ => "Text"
            };
        }

        /// <summary>
        /// 加入欄位屬性
        /// Adds field attribute
        /// </summary>
        private static void AddField(Dictionary<string, FieldAttribute> dictionary, string name, string value, string? type = "Text")
        {
            dictionary[name] = new FieldAttribute
            {
                Name = name,
                Value = value ?? string.Empty,
                Type = /*type*/null
            };
        }

        /// <summary>
        /// 轉換為 camelCase
        /// Converts to camelCase
        /// </summary>
        private static string ToCamelCase(string input)
        {
            if (string.IsNullOrEmpty(input) || char.IsLower(input[0]))
                return input;

            return char.ToLowerInvariant(input[0]) + input.Substring(1);
        }

        /// <summary>
        /// 合併多個 FieldAttributeContainer
        /// Merges multiple FieldAttributeContainer objects
        /// </summary>
        public static FieldAttributeContainer Merge(params FieldAttributeContainer[] containers)
        {
            var result = new FieldAttributeContainer
            {
                dic = new Dictionary<string, FieldAttribute>()
            };

            foreach (var container in containers)
            {
                if (container?.dic != null)
                {
                    foreach (var kvp in container.dic)
                    {
                        result.dic[kvp.Key] = kvp.Value;
                    }
                }
            }

            return result;
        }
    }

    /// <summary>
    /// 轉換選項
    /// Converter options
    /// </summary>
    public class ConverterOptions
    {
        /// <summary>
        /// 是否包含空值 (預設: false)
        /// Whether to include empty values (Default: false)
        /// </summary>
        public bool IncludeEmptyValues { get; set; } = false;

        /// <summary>
        /// 是否使用 camelCase 命名 (預設: false)
        /// Whether to use camelCase naming (Default: false)
        /// </summary>
        public bool UseCamelCase { get; set; } = false;

        /// <summary>
        /// 是否使用 Display 屬性名稱 (預設: false)
        /// Whether to use Display attribute name (Default: false)
        /// </summary>
        public bool UseDisplayName { get; set; } = false;

        /// <summary>
        /// 日期時間格式 (預設: "yyyyMMdd")
        /// DateTime format (Default: "yyyyMMdd")
        /// </summary>
        public string? DateTimeFormat { get; set; } = "yyyyMMdd";

        /// <summary>
        /// Boolean 格式
        /// Boolean format
        /// </summary>
        public BooleanFormat BooleanFormat { get; set; } = BooleanFormat.TrueFalse;

        /// <summary>
        /// 欄位名稱對應 (屬性名 -> PDF 欄位名)
        /// Field name mappings (Property name -> PDF field name)
        /// </summary>
        public Dictionary<string, string>? FieldMappings { get; set; }

        /// <summary>
        /// 類型對應 (屬性名 -> 欄位類型)
        /// Type mappings (Property name -> Field type)
        /// </summary>
        public Dictionary<string, string>? TypeMappings { get; set; }

        /// <summary>
        /// 自訂值轉換器 (屬性名 -> 轉換函數)
        /// Custom value converters (Property name -> Conversion function)
        /// </summary>
        public Dictionary<string, Func<object, string>>? ValueConverters { get; set; }

        /// <summary>
        /// 要排除的屬性清單
        /// Properties to exclude
        /// </summary>
        public HashSet<string>? ExcludedProperties { get; set; }

        /// <summary>
        /// 只包含的屬性清單 (若設定則只轉換這些屬性)
        /// Properties to include only (if set, only these properties will be converted)
        /// </summary>
        public HashSet<string>? IncludedProperties { get; set; }
    }

    /// <summary>
    /// Boolean 格式列舉
    /// Boolean format enumeration
    /// </summary>
    public enum BooleanFormat
    {
        /// <summary>True/False</summary>
        TrueFalse,
        /// <summary>Yes/No</summary>
        YesNo,
        /// <summary>1/0</summary>
        OneZero,
        /// <summary>是/否</summary>
        Chinese
    }
}
#endregion