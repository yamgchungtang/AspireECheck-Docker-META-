//using Humanizer;
using BlazorAdminV3.Models;
//using NIAdminV1.SignModels;
using NLog;
using RoyT.TrueType;
//using DocumentFormat.OpenXml.Drawing;
using RoyT.TrueType.Helpers;
using System;
using System.Collections;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Security.Cryptography;
using System.Text;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

using System.Text.Json; // Alternatively, use Newtonsoft.Json

using System;
using System.Reflection;
using static System.Runtime.InteropServices.JavaScript.JSType;
using Microsoft.Extensions.Localization;
using static BlazorAdminV3.Components.Shared.DispatchTree;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System.ComponentModel.DataAnnotations;


//using BorderColliePaperlessV1.Models;

#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
#pragma warning disable CA1416 // 驗證平台相容性 只能使用Windows

namespace BlazorAdminV3.Common
{
    //public static class Statistics
    //{
    //    public class BranchOuSummary
    //    {
    //        [Display(Name = "分行別")]
    //        public string ErdA3 { get; set; }   // Branch
    //        [Display(Name = "位置簡稱"), MaxLength(250)]
    //        public string Ou { get; set; }
    //        [Display(Name = "總張數")]
    //        public int Count { get; set; }
    //        [Display(Name = "總金額")]
    //        [DataType(DataType.Currency)]
    //        [DisplayFormat(DataFormatString = "{0:C}", ApplyFormatInEditMode = false)]
    //        public decimal Sum { get; set; }
    //    }

    //    public class OuSummary
    //    {
    //        [Display(Name = "位置簡稱"), MaxLength(250)]
    //        public string Ou { get; set; }

    //        [Display(Name = "總張數")]
    //        public int Count { get; set; }
    //        [Display(Name = "總金額")]
    //        [DataType(DataType.Currency)]
    //        [DisplayFormat(DataFormatString = "{0:C}", ApplyFormatInEditMode = false)]
    //        public decimal Sum { get; set; }
    //    }

    //    public class BranchGroup
    //    {
    //        [Display(Name = "分行別")]
    //        public string ErdA3 { get; set; }
    //        [Display(Name = "位置簡稱"), MaxLength(250)]
    //        public List<OuSummary> Ous { get; set; }
    //    }
    //}

    //public static class ObjectCloner
    //{
    //    //public static void DuckCopyDeep(object dst, object src)
    //    //{
    //    //    try
    //    //    {
    //    //        if ((dst == null) || (src == null))
    //    //            throw new ArgumentNullException();
    //    //        //----------//----------//----------//----------//----------//
    //    //        var srcT = src.GetType();
    //    //        var dstT = dst.GetType();


    //    //        // Copy fields
    //    //        foreach (var f in srcT.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
    //    //        {
    //    //            var dstF = dstT.GetField(f.Name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);


    //    //            if ((dstF == null) || (dstF.IsLiteral))
    //    //                continue;
    //    //            else
    //    //            {
    //    //                var value = f.GetValue(src);


    //    //                dstF.SetValue(dst, CloneValue(value));
    //    //            }
    //    //        }
    //    //        // Copy properties
    //    //        foreach (var p in srcT.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
    //    //        {
    //    //            var dstP = dstT.GetProperty(p.Name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);


    //    //            if ((dstP == null) || (!dstP.CanWrite))
    //    //                continue;
    //    //            else
    //    //            {
    //    //                var value = p.GetValue(src, null);


    //    //                dstP.SetValue(dst, CloneValue(value), null);
    //    //            }
    //    //        }
    //    //    }
    //    //    catch (Exception ex)
    //    //    {
    //    //        //Code Enter Here
    //    //    }
    //    //}

    //    //public static object CloneValue(object value)
    //    //{
    //    //    if (value == null)
    //    //        return null;

    //    //    // Handle primitive types and immutable objects
    //    //    if (value.GetType().IsPrimitive || value is string || value is DateTime || value is decimal)
    //    //        return value;

    //    //    // Handle arrays
    //    //    if (value.GetType().IsArray)
    //    //    {
    //    //        var array = (Array)value;
    //    //        var elementType = array.GetType().GetElementType();
    //    //        var clonedArray = Array.CreateInstance(elementType, array.Length);

    //    //        for (int i = 0; i < array.Length; i++)
    //    //        {
    //    //            clonedArray.SetValue(CloneValue(array.GetValue(i)), i);
    //    //        }
    //    //        return clonedArray;
    //    //    }

    //    //    // Handle collections
    //    //    if (value is IList list)
    //    //    {
    //    //        var clonedList = (IList)Activator.CreateInstance(value.GetType());
    //    //        foreach (var item in list)
    //    //        {
    //    //            clonedList.Add(CloneValue(item));
    //    //        }
    //    //        return clonedList;
    //    //    }

    //    //    if (value is IDictionary dict)
    //    //    {
    //    //        var clonedDict = (IDictionary)Activator.CreateInstance(value.GetType());
    //    //        foreach (var key in dict.Keys)
    //    //        {
    //    //            clonedDict.Add(CloneValue(key), CloneValue(dict[key]));
    //    //        }
    //    //        return clonedDict;
    //    //    }

    //    //    // For custom objects, recursively clone
    //    //    var clone = Activator.CreateInstance(value.GetType());
    //    //    DuckCopyDeep(clone, value);
    //    //    //clone = CloneValue(value);
    //    //    return clone;
    //    //}

    //    static int idIndex = 0;
    //    /// <summary>
    //    /// var result = ConvertToFlatPanelBarItems<List<FlowItem>, List<TreeItem>>(
    //    //   flowItems, () => new List<TreeItem>());
    //    /// </summary>
    //    /// <typeparam name="TMenuList"></typeparam>
    //    /// <typeparam name="TPanelList"></typeparam>
    //    /// <param name="menuItems"></param>
    //    /// <param name="listFactory"></param>
    //    /// <returns></returns>
    //    public static TPanelList ConvertToFlatPanelBarItems<TMenuList, TPanelList>(
    //          TMenuList menuItems,
    //          Func<TPanelList> listFactory)
    //          where TMenuList : IEnumerable<FlowItem>
    //          where TPanelList : ICollection<TreeItem>
    //    {
    //        idIndex = 0;
    //        TPanelList flatList = listFactory();

    //        ConvertToFlatPanelBarItemsRecursive(menuItems, null, flatList);

    //        return flatList;
    //    }


    //    /// <summary>
    //    /// //////////////
    //    /// </summary>
    //    /// <typeparam name="TMenuList"></typeparam>
    //    /// <typeparam name="TPanelList"></typeparam>
    //    /// <param name="flowItems"></param>
    //    /// <param name="parentId"></param>
    //    /// <param name="flatList"></param>

    //    private static void ConvertToFlatPanelBarItemsRecursive<TMenuList, TPanelList>(
    //      TMenuList flowItems, int? parentId, TPanelList flatList)
    //        where TMenuList : IEnumerable<FlowItem>
    //        where TPanelList : ICollection<TreeItem>
    //    {
    //        if (flowItems == null)
    //            return;

    //        foreach (var flowItem in flowItems)
    //        {
    //            //if (!menuItem.Separator)
    //            {
    //                var treeItem = new TreeItem
    //                {
    //                    Id = idIndex++,
    //                    Icon = flowItem.Icon,
    //                    Text = flowItem.Text,
    //                    Url = flowItem.Url,
    //                    Disabled = flowItem.Disabled,
    //                    Expanded = flowItem.Expanded,
    //                    HasChildren = flowItem.HasChildren,
    //                    //SpriteCssClass = menuItem.CssClass
    //                };

    //                if (parentId != null)
    //                    treeItem.ParentId = parentId;

    //                flatList.Add(treeItem);

    //                if (flowItem.HasChildren && flowItem.Items is IEnumerable<FlowItem> children)
    //                {
    //                    ConvertToFlatPanelBarItemsRecursive(children, treeItem.Id, flatList);
    //                }
    //            }
    //        }
    //    }


    //}

     //for the same type
    //public static class JsonCloner
    //{
    //    public static T DeepCopy<T>(T source)
    //    {
    //        if (source == null)
    //            throw new ArgumentNullException(nameof(source));

    //        // Serialize and deserialize using System.Text.Json
    //        var json = JsonConvert.SerializeObject(source);
    //        return JsonConvert.DeserializeObject<T>(json);
    //    }

    //    public static Tout DeepClone<Tin, Tout>(Tin source)
    //    {
    //        if (source == null)
    //            throw new ArgumentNullException(nameof(source));
    //        var options = new JsonSerializerOptions
    //        {
    //            IncludeFields = true,
    //            PropertyNameCaseInsensitive = true
    //        };
    //        // Serialize and deserialize using System.Text.Json
    //        //var json = JsonConvert.SerializeObject(source);
    //        var json = JsonConvert.SerializeObject(source, new JsonSerializerSettings
    //        {
    //            ContractResolver = new DefaultContractResolver
    //            {
    //                NamingStrategy = new CamelCaseNamingStrategy()
    //            }
    //        });
    //        var ret = JsonConvert.DeserializeObject<Tout>(json, new JsonSerializerSettings
    //        {
    //            ContractResolver = new DefaultContractResolver
    //            {
    //                NamingStrategy = new CamelCaseNamingStrategy()
    //            }
    //        });

    //        return ret;
    //    }
    //}

    public class LocalizationMessages
    {
        private readonly IStringLocalizer<LocalizationMessages> _localizer;

        public LocalizationMessages(IStringLocalizer<LocalizationMessages> localizer)
        {
            _localizer = localizer;
        }

        public string this[string key] => _localizer[key];
    }



    public class UseEBag
    {
        private readonly Logger _logger = LogManager.GetCurrentClassLogger();

        #region eBag

        public static void DuckCopyShallow(System.Object dst, object src)
        {
            try
            {
                var srcT = src.GetType();
                var dstT = dst.GetType();


                // Copy fields
                foreach (var f in srcT.GetFields())
                {
                    var dstF = dstT.GetField(f.Name);


                    if ((dstF == null) || (dstF.IsLiteral))
                        continue;

                    dstF.SetValue(dst, f.GetValue(src));
                }
                // Copy properties
                foreach (var f in srcT.GetProperties())
                {
                    var dstF = dstT.GetProperty(f.Name);


                    if (dstF == null)
                        continue;

                    dstF.SetValue(dst, f.GetValue(src, null), null);
                }
            }
            catch (Exception ex)
            {
                //Code Enter Here
            }
        }
        public static bool SaveBytesToFile(byte[] bytes, string savePath)
        {
            var result = true;
            try
            {
                File.WriteAllBytes(savePath, bytes);
            }
            catch (Exception ex)
            {
                result = false;

            }
            return result;
        }

        public static byte[]? LoadFileToBytes(string Path)
        {
            byte[] ret;
            ret = File.ReadAllBytes(Path);
            return ret;
        }


        public static string ComputeSha256Hash(string rawData)
        {
            // Create a SHA256   
            using (SHA256 sha256Hash = SHA256.Create())
            {
                // ComputeHash - returns byte array  
                byte[] bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(rawData));

                // Convert byte array to a string   
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }

        public static string ComputeSha256Hash(byte[] rawData)
        {
            // Create a SHA256   
            using (SHA256 sha256Hash = SHA256.Create())
            {
                // ComputeHash - returns byte array  
                byte[] bytes = sha256Hash.ComputeHash(rawData);

                // Convert byte array to a string   
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }

        public static string ComputeMD5Hash(byte[] rawData)
        {
            // Create a SHA256   
            using (MD5 md5Hash = MD5.Create())
            {
                // ComputeHash - returns byte array  
                byte[] bytes = md5Hash.ComputeHash(rawData);

                // Convert byte array to a string   
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }

        public static bool CompCompareMD5Hash(byte[] rawData, string hash)
        {
            // Create a SHA256   
            using (MD5 md5Hash = MD5.Create())
            {
                // ComputeHash - returns byte array  
                byte[] bytes = md5Hash.ComputeHash(rawData);

                // Convert byte array to a string   
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                var shash = builder.ToString();

                if (shash == hash) return true; else return false;
            }
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="content"></param>
        /// <param name="ssp"></param>
        /// <returns>A base 64 string</returns>
        public static string Encrypt(string content, string ssp)
        {
            //return content;
            byte[] bytes = Encoding.UTF8.GetBytes(content);
            using (/*SymmetricAlgorithm*/ Aes crypt = Aes.Create())
            {
                using (SHA256 hash = SHA256.Create())
                {
                    using (MemoryStream memoryStream = new MemoryStream())
                    {
                        crypt.KeySize = 256;
                        crypt.BlockSize = 128;
                        crypt.Key = hash.ComputeHash(Encoding.UTF8.GetBytes(ssp));
                        crypt.IV = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 };
                        using (CryptoStream cryptoStream = new CryptoStream(memoryStream, crypt.CreateEncryptor(), CryptoStreamMode.Write))
                        {
                            cryptoStream.Write(bytes, 0, bytes.Length);
                        }
                        var v1 = Convert.ToBase64String(memoryStream.ToArray());
                        var v2 = Uri.EscapeDataString(v1);
                        //return Uri.EscapeUriString(Convert.ToBase64String(memoryStream.ToArray()));
                        return Uri.EscapeDataString(Convert.ToBase64String(memoryStream.ToArray()));
                    }
                }
                crypt.Clear();
                crypt.Dispose();

            }
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="content">A base 64 string</param>
        /// <param name="ssp"></param>
        /// <returns></returns>
        public static string Decrypt(string content, string ssp)
        {
            //return content;

            content = Uri.UnescapeDataString(content);

            byte[] bytes = Convert.FromBase64String(content);
            using (/*SymmetricAlgorithm*/Aes crypt = Aes.Create())
            {
                using (/*HashAlgorithm*/ SHA256 hash = /*MD5*/SHA256.Create())
                {
                    crypt.KeySize = 256;
                    crypt.BlockSize = 128;
                    crypt.Key = hash.ComputeHash(Encoding.UTF8.GetBytes(ssp));
                    crypt.IV = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 };
                    using (MemoryStream memoryStream = new MemoryStream(bytes))
                    using (CryptoStream cryptoStream = new CryptoStream(memoryStream, crypt.CreateDecryptor(), CryptoStreamMode.Read))
                    {
                        byte[] decryptedBytes = new byte[bytes.Length];
                        int decryptedByteCount = cryptoStream.Read(decryptedBytes, 0, decryptedBytes.Length);
                        return Encoding.UTF8.GetString(decryptedBytes.Take(decryptedByteCount).ToArray());
                    }
                }
                crypt.Clear();
                crypt.Dispose();
            }
        }
        public static string EncryptD(string content, string ssp)
        {
            //return content;

            byte[] bytes = Encoding.UTF8.GetBytes(content);
            using (/*SymmetricAlgorithm*/ Aes crypt = Aes.Create())
            {
                using (/*HashAlgorithm*/SHA256 hash = SHA256.Create())
                {

                    using (MemoryStream memoryStream = new MemoryStream())
                    {
                        string strTime = DateTimeOffset.Now.ToString("yyyyMMdd");
                        ssp = ssp + strTime;
                        crypt.KeySize = 256;
                        crypt.BlockSize = 128;
                        crypt.Key = hash.ComputeHash(Encoding.UTF8.GetBytes(ssp));
                        crypt.IV = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 };
                        using (CryptoStream cryptoStream = new CryptoStream(memoryStream, crypt.CreateEncryptor(), CryptoStreamMode.Write))
                        {
                            cryptoStream.Write(bytes, 0, bytes.Length);
                        }
                        var v1 = Convert.ToBase64String(memoryStream.ToArray());
                        var v2 = Uri.EscapeDataString(v1);
                        //return Uri.EscapeUriString(Convert.ToBase64String(memoryStream.ToArray()));
                        return Uri.EscapeDataString(Convert.ToBase64String(memoryStream.ToArray()));
                    }
                }
                crypt.Clear();
                crypt.Dispose();
            }
        }
        public static string DecryptD(string content, string ssp)
        {
            //return content;

            content = Uri.UnescapeDataString(content);

            byte[] bytes = Convert.FromBase64String(content);
            using (/*SymmetricAlgorithm*/ Aes crypt = Aes.Create())
            {
                using (/*HashAlgorithm*/ SHA256 hash = /*MD5*/SHA256.Create())
                {
                    string strTime = DateTimeOffset.Now.ToString("yyyyMMdd");
                    ssp = ssp + strTime;
                    crypt.KeySize = 256;
                    crypt.BlockSize = 128;
                    crypt.Key = hash.ComputeHash(Encoding.UTF8.GetBytes(ssp));
                    crypt.IV = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 };
                    using (MemoryStream memoryStream = new MemoryStream(bytes))
                    {
                        using (CryptoStream cryptoStream = new CryptoStream(memoryStream, crypt.CreateDecryptor(), CryptoStreamMode.Read))
                        {
                            byte[] decryptedBytes = new byte[bytes.Length];
                            int decryptedByteCount = cryptoStream.Read(decryptedBytes, 0, decryptedBytes.Length);
                            return Encoding.UTF8.GetString(decryptedBytes.Take(decryptedByteCount).ToArray());
                        }
                    }
                }
                crypt.Clear();
                crypt.Dispose();
            }
        }
        public static byte[] ConvertDataURLToBinary(byte[] dataurl)
        {
            var strPDFdataurl = System.Text.Encoding.Default.GetString(dataurl);// byte[] to string
            var matchGroupsPDF = Regex.Match(strPDFdataurl, @"^data:((?<type>[\w\/]+))?;base64,(?<data>.+)$").Groups;
            var base64DataPDF = matchGroupsPDF["data"].Value;
            var binDataPDF = Convert.FromBase64String(base64DataPDF);
            return binDataPDF;
        }
        public static byte[] ConvertDataURLStringToBinary(string dataurl)
        {
            var sarray = dataurl.Split(",");

            //var matchGroupsSVG = Regex.Match(dataurl, @"^data:((?<type>[\w\/]+))?;base64,(?<data>.+)$").Groups;
            //var base64DataSVG = matchGroupsSVG["data"].Value;
            var binDataSVG = Convert.FromBase64String(sarray[1]);
            return binDataSVG;
        }

        public static byte[] ConvertPDFBinaryToDataURL(byte[] PDFBinary)
        {
            var encoded = Convert.ToBase64String(PDFBinary); // convert to radix 64
            var encodedDataURL = "data:application/pdf;base64," + encoded;
            return Encoding.UTF8.GetBytes(encodedDataURL);
        }

        public static string ConvertUnicodeToBig5(string unicodeString)
        {
            byte[] unicodeBytes = Encoding.Unicode.GetBytes(unicodeString);
            byte[] big5Bytes = Encoding.Convert(Encoding.Unicode, Encoding.GetEncoding("Big5"), unicodeBytes);
            return Encoding.GetEncoding("Big5").GetString(big5Bytes);
        }
        public static string ConvertBig5ToUnicode(string big5String)
        {
            byte[] big5Bytes = Encoding.Default.GetBytes(big5String);
            byte[] unicodeBytes = Encoding.Convert(Encoding.Default, Encoding.Unicode, big5Bytes);
            return Encoding.Unicode.GetString(unicodeBytes);
        }
        //static void Main(string[] args)
        //{
        //    string content = "Hello World!";
        //    string password = "password";
        //    Console.WriteLine("Original content: " + content);
        //    string encryptedContent = Encrypt(content, password);
        //    Console.WriteLine("Encrypted content: " + encryptedContent);
        //    string decryptedContent = Decrypt(encryptedContent, password);
        //    Console.WriteLine("Decrypted content: " + decryptedContent);
        //}

        //public static bool FontCheck(string fontPath = @"C:\WINDOWS\Fonts\Arial.TTF", char toCheck='0')
        //{
        //    //var fontPath = @"C:\WINDOWS\Fonts\Arial.TTF"; // Replace with your font path
        //    var cmapTable = ReadCmapTable(fontPath);

        //    // Now you can check if a specific Unicode character is supported
        //    int codePointToCheck = toCheck;// 0x0041; // Example: 'A'
        //    bool isSupported = cmapTable.ContainsKey(codePointToCheck);
        //    return isSupported;

        //    //Console.WriteLine($"Character U+{codePointToCheck:X4} is supported: {isSupported}");
        //}

        //static IDictionary<int, ushort> ReadCmapTable(string fontPath)
        //{
        //    using (var fontStream = new FileStream(fontPath, FileMode.Open, FileAccess.Read))
        //    {
        //        // Read the cmap table (offsets may vary depending on TTF version)
        //        // Extract the relevant data and build a dictionary
        //        // ...

        //        // For brevity, this example does not include the full implementation
        //        // You'll need to parse the TTF format according to the cmap table specs
        //        // Refer to TTF specifications for details on cmap table structure
        //        // (https://docs.microsoft.com/en-us/typography/opentype/spec/cmap)
        //    }

        //    return null; // Placeholder
        //}

        public static bool FontCheckEx(string fontPath = @"C:\WINDOWS\Fonts\Arial.TTF", char toCheck = '0')
        {
            //var fontPath = @"C:\Windows\Fonts\arial.ttf"; // Replace with your font path
            var font = TrueTypeFont.FromFile(fontPath);

            // Using the helper functions
            var glyphIndexA = GlyphHelper.GetGlyphIndex(/*'A'*/toCheck, font); // 36

            if (uint.MaxValue == glyphIndexA) return false;
            else return true;

            // var horizontalKerningAW = KerningHelper.GetHorizontalKerning('A', 'W', font); // -76

            //Console.WriteLine($"Glyph index for 'A': {glyphIndexA}");
            //Console.WriteLine($"Horizontal kerning between 'A' and 'W': {horizontalKerningAW}");
            //return true;
        }
    }
}
//public class UseJPEG
//{
//    private readonly Logger _logger = LogManager.GetCurrentClassLogger();


//    #region Tools
//    public Image resizeImage(Image imgToResize, Size size) => new Bitmap(imgToResize, size);
//    public Image resizeImage(Image image, int width, int height)
//    {
//        var destinationRect = new Rectangle(0, 0, width, height);
//        var destinationImage = new Bitmap(width, height);

//        destinationImage.SetResolution(image.HorizontalResolution, image.VerticalResolution);

//        using (var graphics = Graphics.FromImage(destinationImage))
//        {
//            graphics.CompositingMode = CompositingMode.SourceCopy;
//            graphics.CompositingQuality = CompositingQuality.HighQuality;

//            using (var wrapMode = new ImageAttributes())
//            {
//                wrapMode.SetWrapMode(WrapMode.TileFlipXY);
//                graphics.DrawImage(image, destinationRect, 0, 0, image.Width, image.Height, GraphicsUnit.Pixel, wrapMode);
//            }
//        }
//        return (Image)destinationImage;
//    }
//    public Image resizeImage(Image image, int width)
//    {
//        int height = 0;

//        float scale = (float)width / image.Width;
//        height = (int)(image.Height * scale);

//        var destinationRect = new Rectangle(0, 0, width, height);
//        Bitmap bitmap = new(width, height);
//        Bitmap? destinationImage = bitmap;

//        destinationImage.SetResolution(image.HorizontalResolution, image.VerticalResolution);

//        using (Graphics? graphics = Graphics.FromImage(destinationImage))
//        {
//            graphics.CompositingMode = CompositingMode.SourceCopy;
//            graphics.CompositingQuality = CompositingQuality.HighQuality;

//            using (var wrapMode = new ImageAttributes())
//            {
//                wrapMode.SetWrapMode(WrapMode.TileFlipXY);
//                graphics.DrawImage(image, destinationRect, 0, 0, image.Width, image.Height, GraphicsUnit.Pixel, wrapMode);
//            }
//        }
//        return (Image)destinationImage;
//    }

//    public byte[] SaveDataUrlToBytes(byte[] dataUrl)
//    {
//        var strDataUrl = Encoding.UTF8.GetString(dataUrl);

//        byte[] result = { };
//        try
//        {
//            var matchGroups = Regex.Match(strDataUrl, @"^data:((?<type>[\w\/]+))?;base64,(?<data>.+)$").Groups;
//            var base64Data = matchGroups["data"].Value;
//            var binData = Convert.FromBase64String(base64Data);
//            result = binData;
//            //File.WriteAllBytes(savePath, binData);
//        }
//        catch (Exception ex)
//        {
//            //result = new();
//            _logger.Error(ex.ToString());
//        }
//        return result;
//    }
//    public bool SaveDataUrlToFile(string dataUrl, string savePath)
//    {
//        var result = true;
//        try
//        {
//            var matchGroups = Regex.Match(dataUrl, @"^data:((?<type>[\w\/]+))?;base64,(?<data>.+)$").Groups;
//            var base64Data = matchGroups["data"].Value;
//            var binData = Convert.FromBase64String(base64Data);
//            File.WriteAllBytes(savePath, binData);
//        }
//        catch (Exception ex)
//        {
//            result = false;
//            _logger.Error(ex.ToString());
//        }
//        return result;
//    }
//    public Image DataUrlToImage(string dataUrl)
//    {
//        Image outImage;
//        //if (dataUrl.Split(',').Count() == 2) dataUrl = dataUrl.Split(",")[1];
//        var matchGroups = Regex.Match(dataUrl, @"^data:((?<type>[\w\/]+))?;base64,(?<data>.+)$").Groups;
//        var base64Data = matchGroups["data"].Value;
//        var binData = Convert.FromBase64String(base64Data);

//        using (var stream = new MemoryStream(binData))
//        {
//            outImage = new Bitmap(stream);
//            return outImage;
//        }
//    }
//    public byte[] StreamToBytes(Stream stream)
//    {
//        byte[] bytes = new byte[stream.Length];
//        stream.Read(bytes, 0, bytes.Length);
//        // 设置当前流的位置为流的开始 
//        stream.Seek(0, SeekOrigin.Begin);
//        return bytes;
//    }
//    //将 byte[] 转成 Stream
//    public Stream BytesToStream(byte[] bytes)
//    {
//        Stream stream = new MemoryStream(bytes);
//        return stream;
//    }
//    //image To Base64
//    public string ImageToBase64(Image image, ImageFormat format)
//    {
//        using (MemoryStream ms = new MemoryStream())
//        {
//            // Convert Image to byte[]
//            image.Save(ms, format);
//            byte[] imageBytes = ms.ToArray();

//            // Convert byte[] to base 64 string
//            string base64String = Convert.ToBase64String(imageBytes);
//            return base64String;
//        }
//    }

//    public byte[] ImageToDataURL(Image image, ImageFormat format)
//    {
//        using (MemoryStream ms = new MemoryStream())
//        {
//            // Convert Image to byte[]
//            image.Save(ms, format);
//            byte[] imageBytes = ms.ToArray();

//            // Convert byte[] to base 64 string
//            string base64String = Convert.ToBase64String(imageBytes);

//            string str = "";
//            if (format.Equals(ImageFormat.Png))
//            {
//                str = "data:image/png;base64," + base64String;
//            }
//            else if (format.Equals(ImageFormat.Jpeg))
//            {
//                str = "data:image/jpg;base64," + base64String;
//            }
//            else if (format.Equals(ImageFormat.Bmp))
//            {
//                str = "data:image/bmp;base64," + base64String;
//            }
//            byte[] bytes = Encoding.UTF8.GetBytes(str);
//            return bytes;
//        }
//        return null;
//    }
//    #endregion
//    //End

//}
#endregion
#region EBag zip related

public class EbagZip
{
    ZipArchive zipArchive;
    //MemoryStream memoryStream /*= new MemoryStream()*/;
    MemoryStream memoryStream { set; get; } = new MemoryStream();

    public EbagZip()
    {
        memoryStream = new MemoryStream();
        zipArchive = new ZipArchive(memoryStream);
    }
    public EbagZip(byte[] zipData, ZipArchiveMode mode = ZipArchiveMode.Update)
    {
        //memoryStream = new MemoryStream();

        memoryStream.Write(zipData, 0, zipData.Length);
        zipArchive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true);
        //zipArchive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true);
        //zipArchive = new ZipArchive(memoryStream, ZipArchiveMode.Update, true);
        //zipArchive = new ZipArchive(memoryStream, ZipArchiveMode.Read, true);
    }

    public byte[] ToBytes()
    {
        return memoryStream.ToArray();
    }

    /// <summary>
    /// Extract the meta file as a string from an eBag
    /// </summary>
    /// <param name="zipData">An array of bytes to represent a zip file of an eBag</param>
    /// <returns>an instance of ReportXML, dom of the meta file in the eBag</returns>
    //public static OneCase GetOneCaseFromZip(byte[] zipData)
    //{
    //    byte[] outBytes;
    //    using (var inStream = new MemoryStream())
    //    {
    //        inStream.Write(zipData, 0, zipData.Length);

    //        using (var inArchive = new ZipArchive(inStream, ZipArchiveMode.Read, false))
    //        {
    //            var entry = inArchive.GetEntry("META-INF/folder_property.xml");
    //            var stream = entry.Open();
    //            MemoryStream outStream = new MemoryStream();
    //            stream.CopyTo(outStream);
    //            outBytes = outStream.ToArray();
    //        }
    //    }
    //    //// Convert Stream To Array
    //    //byte[] byteArray = memoryStream.ToArray();

    //    string szXML = System.Text.Encoding.UTF8.GetString(outBytes, 0, outBytes.Length);

    //    OneCase r = new();
    //    r.LoadFromString(szXML);
    //    return r;
    //}

    /// <summary>
    /// Replace  the meta file of an eBag
    /// </summary>
    /// <param name="zipData">An array of bytes to represent a zip file of an eBag</param>
    /// <param name="r"></param>
    /// <returns>An array of bytes to represent a zip file of the result  eBag</returns>
    //public static byte[] SetOneCaseToZip(OneCase oneCase)
    //{
    //    using (var inStream = new MemoryStream())
    //    {
    //        inStream.Write(zipData, 0, zipData.Length);

    //        using (var inArchive = new ZipArchive(inStream, ZipArchiveMode.Read, false))
    //        {
    //            inStream.Write(zipData, 0, zipData.Length);

    //            string? szMeta = r.SaveToString();

    //            var oldEntry = inArchive.GetEntry("META-INF/folder_property.xml");
    //            if (oldEntry != null) oldEntry.Delete();
    //            var entry = inArchive.CreateEntry("META-INF/folder_property.xml");

    //            using (var entryStream = entry.Open())
    //            using (var streamWriter = new StreamWriter(entryStream))
    //            {
    //                streamWriter.Write(szMeta);
    //            }
    //        }
    //        return inStream.ToArray();
    //    }
    //}

    //public ReportXML GetMeta()
    //{
    //    var entry = zipArchive.GetEntry("META-INF/folder_property.xml");
    //    var stream = entry.Open();
    //    MemoryStream memoryStream = new MemoryStream();
    //    stream.CopyTo(memoryStream);

    //    // Convert Stream To Array
    //    byte[] byteArray = memoryStream.ToArray();

    //    string szXML = System.Text.Encoding.UTF8.GetString(byteArray, 0, byteArray.Length);

    //    ReportXML r = new();
    //    r.LoadFromString(szXML);

    //    COneAccount account = new();

    //    return r;
    //}

    //public void SetMeta(ReportXML r)
    //{
    //    string? szMeta = r.SaveToString();

    //    var oldEntry = zipArchive.GetEntry("META-INF/folder_property.xml");
    //    if (oldEntry != null) oldEntry.Delete();
    //    var entry = zipArchive.CreateEntry("META-INF/folder_property.xml");

    //    using (var entryStream = entry.Open())
    //    using (var streamWriter = new StreamWriter(entryStream))
    //    {
    //        streamWriter.Write(szMeta);
    //    }
    //}


    void func()
    {
        using (var memoryStream = new MemoryStream())
        {
            using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true))
            {
                var demoFile = archive.CreateEntry("foo.txt");

                using (var entryStream = demoFile.Open())
                using (var streamWriter = new StreamWriter(entryStream))
                {
                    streamWriter.Write("Bar!");
                }
            }

            using (var fileStream = new FileStream(@"C:\Temp\test.ZIP", FileMode.Create))
            {
                memoryStream.Seek(0, SeekOrigin.Begin);
                memoryStream.CopyTo(fileStream);
            }
        }
    }

    void func1()
    {
        string fileName = "export_" + DateTime.Now.ToString("yyyyMMddhhmmss") + ".xlsx";
        byte[] fileBytes = { 0, 0 };
        byte[] compressedBytes;
        string fileNameZip = "Export_" + DateTime.Now.ToString("yyyyMMddhhmmss") + ".ZIP";

        using (var outStream = new MemoryStream())
        {
            using (var archive = new ZipArchive(outStream, ZipArchiveMode.Create, true))
            {
                var fileInArchive = archive.CreateEntry(fileName, CompressionLevel.Optimal);
                using (var entryStream = fileInArchive.Open())
                using (var fileToCompressStream = new MemoryStream(fileBytes))
                {
                    fileToCompressStream.CopyTo(entryStream);
                }
            }
            compressedBytes = outStream.ToArray();
        }
    }

    //public static Stream ZipGenerator(List<string> files)
    //{
    //    ZipArchiveEntry fileInArchive;
    //    Stream entryStream;
    //    int i = 0;
    //    List<byte[]> byteArray = new List<byte[]>();

    //    foreach (var file in files)
    //    {
    //        File.
    //        byteArray.Add(File.ReadAllBytes(file));
    //    }

    //    var outStream = new MemoryStream();

    //    using (var archive = new ZipArchive(outStream, ZipArchiveMode.Create, true))
    //    {
    //        foreach (var file in files)
    //        {
    //            fileInArchive = (archive.CreateEntry(Path.GetFileName(file), CompressionLevel.Optimal));

    //            using (entryStream = fileInArchive.Open())
    //            {
    //                using (var fileToCompressStream = new MemoryStream(byteArray[i]))
    //                {
    //                    fileToCompressStream.CopyTo(entryStream);
    //                }
    //                i++;
    //            }
    //        }
    //    }
    //    outStream.Position = 0;
    //    return outStream;
    //}

    public static byte[] ZipFiles(Dictionary<string, byte[]> files)
    {
        using (MemoryStream ms = new MemoryStream())
        {
            using (ZipArchive archive = new ZipArchive(ms, ZipArchiveMode.Update))
            {

                foreach (var file in files)
                {
                    ZipArchiveEntry orderEntry = archive.CreateEntry(file.Key); //create a file with this name
                    using (BinaryWriter writer = new BinaryWriter(orderEntry.Open()))
                    {
                        writer.Write(file.Value); //write the binary data
                    }
                }
            }
            //ZipArchive must be disposed before the MemoryStream has data
            return ms.ToArray();
        }
    }

    //private static MemoryStream UnZipCatalog()
    //{
    //    MemoryStream data = new MemoryStream();
    //    using (ZipFile zip = ZipFile.Read(LocalCatalogZip))
    //    {
    //        zip["ListingExport.txt"].Extract(data);
    //    }
    //    data.Seek(0, SeekOrigin.Begin);
    //    return data;
    //}

    // shoud be in a mvc controller
    //        public ActionResult Index()
    //        {
    //            string fileName = "test.pdf";
    //            string fileName1 = "test.vsix";
    //            string fileNameZip = "Export_" + DateTime.Now.ToString("yyyyMMddhhmmss") + ".zip";

    //            byte[] fileBytes = System.IO.File.ReadAllBytes(@"C:\test\test.pdf");
    //            byte[] fileBytes1 = System.IO.File.ReadAllBytes(@"C:\test\test.vsix");
    //            byte[] compressedBytes;
    //            using (var outStream = new MemoryStream())
    //            {
    //                using (var archive = new ZipArchive(outStream, ZipArchiveMode.Create, true))
    //                {
    //                    var fileInArchive = archive.CreateEntry(fileName, CompressionLevel.Optimal);
    //                    using (var entryStream = fileInArchive.Open())
    //                    using (var fileToCompressStream = new MemoryStream(fileBytes))
    //                    {
    //                        fileToCompressStream.CopyTo(entryStream);
    //                    }

    //                    var fileInArchive1 = archive.CreateEntry(fileName1, CompressionLevel.Optimal);
    //                    using (var entryStream = fileInArchive1.Open())
    //                    using (var fileToCompressStream = new MemoryStream(fileBytes1))
    //                    {
    //                        fileToCompressStream.CopyTo(entryStream);
    //                    }


    //                }
    //                compressedBytes = outStream.ToArray();
    //            }
    //            return File(compressedBytes, "application/zip", fileNameZip);
    //        }
}

#endregion EBag

/*
// This code example demonstrates how to crop JPG image using crop by shift approach.
// Load an existing image into an instance of RasterImage class
RasterImage rasterImage = (RasterImage)Image.Load(@"C:\Files\images\aspose_logo.jpg");

// Before cropping, the image should be cached for better performance
if (!rasterImage.IsCached)
{
    rasterImage.CacheData();
}

// Define shift values for all four sides
int leftShift = 30;
int rightShift = 30;
int topShift = 30;
int bottomShift = 30;

// Based on the shift values, apply the cropping on image 
// Crop method will shift the image bounds toward the center of image
rasterImage.Crop(leftShift, rightShift, topShift, bottomShift);

// Save the cropped image
rasterImage.Save(@"C:\Files\images\cropped_out.jpg");


// This code example demonstrates how to crop JPG image using crop by Rectangle approach.
// Load an existing image into an instance of RasterImage class
RasterImage rasterImage = (RasterImage)Image.Load(@"C:\Files\images\aspose_logo.jpg");

// Before cropping, the image should be cached for better performance
if (!rasterImage.IsCached)
{
    rasterImage.CacheData();
}

// Create an instance of Rectangle class with desired size
Rectangle rectangle = new Rectangle(35, 35, 580, 240);

// Perform the crop operation on object of Rectangle class
rasterImage.Crop(rectangle);

// Save the cropped image
rasterImage.Save(@"C:\Files\images\CroppingByRectangle_out.jpg");


// This code example demonstrates how to crop JPG image using crop by Rectangle approach.
// Load an existing image
Image image = Image.Load(@"C:\Files\images\aspose_logo.jpg");

// New width and height
image.Resize(300, 100);

// Save the resized image
image.Save(@"C:\Files\images\SimpleResizing_out.jpg");

// This code example demonstrates how to crop JPG image using crop by Rectangle approach.
// Load an existing image
Image image = Image.Load(@"C:\Files\images\sample.jpg");

// Width
int newWidth = image.Width / 2;
image.ResizeWidthProportionally(newWidth);

// Height
int newHeight = image.Height / 2;
image.ResizeHeightProportionally(newHeight);

// Define save options
JpegOptions saveOptions = new JpegOptions();
saveOptions.Quality = 100;

// Save the image
image.Save(@"C:\Files\images\sample_out.jpg", saveOptions);
*/