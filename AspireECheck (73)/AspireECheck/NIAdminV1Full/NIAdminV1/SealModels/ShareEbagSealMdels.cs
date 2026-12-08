using Elfie.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Razor.Language.CodeGeneration;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.EntityFrameworkCore.Storage;
using Newtonsoft.Json.Linq;
using NIAdminV1.Models;
//using WebAppSealCommon.Migrations;
using System;
using System.Collections.Generic;
using System.Data.SqlTypes;
using System.IO;
using System.IO.Compression;
using System.IO.Pipes;
using System.Linq;
using System.Linq.Expressions;
using System.Runtime.Intrinsics.X86;
using System.Xml;
using static System.Net.Mime.MediaTypeNames;
using static System.Net.WebRequestMethods;
using File = System.Net.WebRequestMethods.File;

namespace NIAdminV1.SealModels
{
    #region Account classes SealCommon 
    public class COneImage
    {
        public Int64 Id { get; set; }

        public string ImageRDN { get; set; }

        public string strDomXML { get; set; }
        public List<OneProperty> listProperties { get; set; }

        public void loadxml()
        {
            XmlDocument doc = new XmlDocument();
            doc.LoadXml(strDomXML);

            foreach (XmlAttribute att in doc.Attributes)
            {
                OneProperty oneProp = new();
                oneProp.Value = att.InnerXml;
                oneProp.Key = att.Name;
                oneProp.CreateDate = DateTime.Now;
                oneProp.ModifyDate = DateTime.Now;
                oneProp.nType = 0;
                listProperties.Add(oneProp);
            }
        }
    }

    public class CImageSet
    {
        public Int64 Id { get; set; }

        public string ImageSetRDN { get; set; }

        public string strDomXML { get; set; }

        public List<COneImage> listImages { get; set; }

        public List<OneProperty> listProperties { get; set; }

        public void loadxml()
        {
            XmlDocument doc = new XmlDocument();
            doc.LoadXml(strDomXML);

            foreach (XmlAttribute att in doc.Attributes)
            {
                OneProperty oneProp = new();
                oneProp.Value = att.Value;
                oneProp.Key = att.Name;
                oneProp.CreateDate = DateTime.Now;
                oneProp.ModifyDate = DateTime.Now;
                oneProp.nType = 0;
                listProperties.Add(oneProp);
            }

            foreach (XmlElement v in doc.DocumentElement.ChildNodes)
            {
                if (v.Name == "ImageProperties")
                {
                    COneImage oneImage = new();
                    oneImage.strDomXML = v.ToString();
                    oneImage.loadxml();
                    listImages.Add(oneImage);
                }
                if (v.Name == "reportBasic")
                {

                }
                else if (v.Name == "TimeStamp")
                {
                    foreach (XmlElement rv in v.ChildNodes)
                    {
                        OneProperty oneProp = new();
                        oneProp.Value = rv.InnerXml;
                        oneProp.Key = rv.Name;
                        oneProp.CreateDate = DateTime.Now;
                        oneProp.ModifyDate = DateTime.Now;
                        oneProp.nType = 3;
                        listProperties.Add(oneProp);
                    }

                }
                else if (v.Name == "ModifyHistory")
                {

                }
                else if (v.Name == "Remark")
                {
                    foreach (XmlElement rv in v.ChildNodes)
                    {
                        OneProperty oneProp = new();
                        oneProp.Value = rv.InnerXml;
                        oneProp.Key = rv.Name;
                        oneProp.CreateDate = DateTime.Now;
                        oneProp.ModifyDate = DateTime.Now;
                        oneProp.nType = 2;
                        listProperties.Add(oneProp);

                    }

                }
                else
                {
                    OneProperty oneProp = new();
                    oneProp.Value = v.InnerXml;
                    oneProp.Key = v.Name;
                    oneProp.CreateDate = DateTime.Now;
                    oneProp.ModifyDate = DateTime.Now;
                    oneProp.nType = 1;
                    listProperties.Add(oneProp);
                }
            }
        }
    }


    public class COneAccount
    {
        public Int64 Id { get; set; }

        public string TempDir { get; set; }
        public string OperatorRDN { get; set; }
        public string AccountRDN { get; set; }
        public string AccountID { get; set; }

        public string ReportXML { get; set; }

        public List<CImageSet> listImageSets { get; set; }
        public List<OneProperty> listProperties { get; set; }


        public void loadxml()
        {
            XmlDocument doc = new XmlDocument();
            doc.LoadXml(ReportXML);


            foreach (XmlAttribute att in doc.Attributes)
            {
                OneProperty oneProp = new();
                oneProp.Value = att.InnerXml;
                oneProp.Key = att.Name;
                oneProp.CreateDate = DateTime.Now;
                oneProp.ModifyDate = DateTime.Now;
                oneProp.nType = 0;
                listProperties.Add(oneProp);
            }


            foreach (XmlElement v in doc.DocumentElement.ChildNodes)
            {
                if (v.Name == "ImageSetProperties")
                {
                    CImageSet imageSet = new CImageSet();
                    imageSet.strDomXML = v.ToString();
                    imageSet.loadxml();
                    listImageSets.Add(imageSet);
                }
                if (v.Name == "reportBasic")
                {

                }
                else if (v.Name == "TimeStamp")
                {

                }
                else if (v.Name == "ModifyHistory")
                {

                }
                else if (v.Name == "Transactions")
                {

                }
                else
                {
                    OneProperty oneProp = new();
                    oneProp.Value = v.InnerXml;
                    oneProp.Key = v.Name;
                    oneProp.CreateDate = DateTime.Now;
                    oneProp.ModifyDate = DateTime.Now;
                    oneProp.nType = 1;
                    listProperties.Add(oneProp);
                }
            }
        }
    }

    public class AccountList
    {
        public Int64 Id { get; set; }
        public List<COneAccount> listAccounts { get; set; }

        public List<OneProperty> listProperties { get; set; }
    }


    public class OneProperty
    {
        public Int64 Id { get; set; }
        public string Key { get; set; }
        public string Value { get; set; }

        public DateTime CreateDate { get; set; }

        public DateTime ModifyDate { get; set; }

        public int nType { get; set; } = 0;  // 0 attribe 1 child content
    }
    #endregion SealCommon

    #region EBag zip related

    public class EbagZip
    {
        ZipArchive zipArchive;
        //MemoryStream memoryStream /*= new MemoryStream()*/;
        MemoryStream memoryStream { set; get; } = new MemoryStream();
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
        public static ReportXML GetMeta1(byte[] zipData)
        {
            byte[] outBytes;
            using (var inStream = new MemoryStream())
            {
                inStream.Write(zipData, 0, zipData.Length);

                using (var inArchive = new ZipArchive(inStream, ZipArchiveMode.Read, false))
                {
                    var entry = inArchive.GetEntry("META-INF/folder_property.xml");
                    var stream = entry.Open();
                    MemoryStream outStream = new MemoryStream();
                    stream.CopyTo(outStream);
                    outBytes = outStream.ToArray();
                }
            }
            //// Convert Stream To Array
            //byte[] byteArray = memoryStream.ToArray();

            string szXML = System.Text.Encoding.UTF8.GetString(outBytes, 0, outBytes.Length);

            ReportXML r = new();
            r.LoadFromString(szXML);
            return r;
        }

        /// <summary>
        /// Replace  the meta file of an eBag
        /// </summary>
        /// <param name="zipData">An array of bytes to represent a zip file of an eBag</param>
        /// <param name="r"></param>
        /// <returns>An array of bytes to represent a zip file of the result  eBag</returns>
        public static byte[] SetMeta1(byte[] zipData, ReportXML r)
        {
            using (var inStream = new MemoryStream())
            {
                inStream.Write(zipData, 0, zipData.Length);

                using (var inArchive = new ZipArchive(inStream, ZipArchiveMode.Read, false))
                {
                    inStream.Write(zipData, 0, zipData.Length);

                    string? szMeta = r.SaveToString();

                    var oldEntry = inArchive.GetEntry("META-INF/folder_property.xml");
                    if (oldEntry != null) oldEntry.Delete();
                    var entry = inArchive.CreateEntry("META-INF/folder_property.xml");

                    using (var entryStream = entry.Open())
                    using (var streamWriter = new StreamWriter(entryStream))
                    {
                        streamWriter.Write(szMeta);
                    }
                }
                return inStream.ToArray();
            }
        }

        public ReportXML GetMeta()
        {
            var entry = zipArchive.GetEntry("META-INF/folder_property.xml");
            var stream = entry.Open();
            MemoryStream memoryStream = new MemoryStream();
            stream.CopyTo(memoryStream);

            // Convert Stream To Array
            byte[] byteArray = memoryStream.ToArray();

            string szXML = System.Text.Encoding.UTF8.GetString(byteArray, 0, byteArray.Length);

            ReportXML r = new();
            r.LoadFromString(szXML);

            COneAccount account = new();

            return r;
        }

        public void SetMeta(ReportXML r)
        {
            string? szMeta = r.SaveToString();

            var oldEntry = zipArchive.GetEntry("META-INF/folder_property.xml");
            if (oldEntry != null) oldEntry.Delete();
            var entry = zipArchive.CreateEntry("META-INF/folder_property.xml");

            using (var entryStream = entry.Open())
            using (var streamWriter = new StreamWriter(entryStream))
            {
                streamWriter.Write(szMeta);
            }
        }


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

                using (var fileStream = new FileStream(@"C:\Temp\test.zip", FileMode.Create))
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
            string fileNameZip = "Export_" + DateTime.Now.ToString("yyyyMMddhhmmss") + ".zip";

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

    #region ReportXML  dom of the meta file in eBag

    /// <summary>
    /// Convert the xml file or xml string to an XML document or vice versa. 
    /// Including some elementary operation of the XML document.
    /// </summary>
    public class BasicXML
    {
        public XmlDocument doc;

        public bool m_bEnableTransactions = false;

        public BasicXML()
        {
            doc = new XmlDocument();
        }

        /// <summary>
        /// Load an xml file, including the meta file of the eBag, to an XML document
        /// </summary>
        /// <param name="strURL">the xml file path</param>
        /// <returns>true or false for failure</returns>
        public bool LoadFromURL(string strURL)
        {
            bool bRet = true;
            try
            {
                doc.Load(strURL);
            }
            catch (Exception e)
            {
                bRet = false;
            }
            finally
            {
            }
            return bRet;
        }

        /// <summary>
        /// Save an XML document to an xml file
        /// </summary>
        /// <param name="strURL">he xml file path</param>
        /// <returns>true or false for failure</returns>
        public bool SaveToURL(string strURL)
        {
            bool bRet = true;
            try
            {
                doc.Save(strURL);
            }
            catch
            {
                bRet = false;
            }
            finally
            {

            }
            return bRet;
        }
        /// <summary>
        /// Add a child node to a parent node in the XML document.
        /// </summary>
        /// <param name="strXPathParent">XPath of the parent node</param>
        /// <param name="strTag">Tag of the child node to be added to the parent node</param>
        /// <param name="strValue">Body of the child node</param>
        /// <returns>true or false for failure</returns>
        public bool AddChildNode(string strXPathParent, string strTag, string strValue)
        {
            bool bRet = true;
            try
            {
                var node = doc.SelectSingleNode(strXPathParent);
                var ele = doc.CreateElement(strTag);
                ele.InnerXml = strValue;
                node.AppendChild(ele);
            }
            catch (Exception e)
            {
                bRet = false;
            }
            return bRet;
        }
        /// <summary>
        ///   Insert a child node to a parent node in the XML document, and place it before a rf child.
        /// </summary>
        /// <param name="strXPathParent">XPath of the parent node</param>
        /// <param name="strXPathRefChild">XPath of the ref child node</param>
        /// <param name="strTag">Tag of the child node to be added to the parent node</param>
        /// <param name="strValue">Body of the child node</param>
        /// <returns>true or false for failure</returns>
        public bool InsertNodeBefore(string strXPathParent, string strXPathRefChild, string strTag, string strValue)
        {
            bool bRet = true;
            try
            {
                var node = doc.SelectSingleNode(strXPathParent);
                var refNode = doc.SelectSingleNode(strXPathRefChild);
                var ele = doc.CreateElement(strTag);
                ele.InnerXml = strValue;
                var insertedNode = node.InsertBefore(node, refNode);
            }
            catch
            {
                bRet = false;
            }
            return bRet;
        }
        /// <summary>
        /// Remove a child node from a parent node in the XML document
        /// </summary>
        /// <param name="strXPathParent">XPath of the parent node</param>
        /// <param name="strXPathRefChild">XPath of the child node to be removed</param>
        /// <returns>true or false for failure</returns>
        public bool RemoveChildNode(string strXPathParent, string strXPathRefChild)
        {
            bool bRet = true;
            try
            {
                var node = doc.SelectSingleNode(strXPathParent);
                var refNode = doc.SelectSingleNode(strXPathRefChild);
                node.RemoveChild(node);
            }
            catch { bRet = false; }
            return bRet;
        }
        /// <summary>
        /// Get the body of a node
        /// </summary>
        /// <param name="strXPathNode">XPath of the  node</param>
        /// <returns>true or false for failure</returns>

        public string GetTagValue(string strXPathNode)
        {
            string s = "";
            try
            {
                XmlElement root = doc.DocumentElement;
                var node = root.SelectSingleNode(strXPathNode);
                s = node.InnerXml;

            }
            catch { }
            return s;
        }
        /// <summary>
        /// Set the body of a node
        /// </summary>
        /// <param name="strXPathNode">XPath of the  node</param>
        /// <param name="strValue">the body of the node</param>
        /// <returns>true or false for failure</returns>
        public bool SetTagValue(string strXPathNode, string strValue)
        {
            bool bRet = true;
            try
            {
                XmlElement root = doc.DocumentElement;
                var node = doc.SelectSingleNode(strXPathNode);
                node.InnerXml = strValue;
            }
            catch { bRet = false; }
            return bRet;
        }
        /// <summary>
        /// Load an xml string, including the meta file string of the eBag
        /// </summary>
        /// <param name="szXML">A string representaion of an xml file</param>
        /// <returns>true or false for failure</returns>
        public bool LoadFromString(string szXML)
        {
            bool bRet = true;
            try
            {
                doc.LoadXml(szXML);
            }
            catch { bRet = false; }
            return bRet;
        }

        /// <summary>
        /// convert XMl document  to a string
        /// </summary>
        /// <returns>the string representation of the XML document</returns>
        public string? SaveToString()
        {
            //return doc.ToString();

            return doc.OuterXml;
        }
        /// <summary>
        /// Get the RDN of the eBag.
        /// </summary>
        /// <returns>a string of the RDN</returns>

    };

    #region RportXML
    /// <summary>
    /// The representation of the metat file in a eBag
    /// </summary>
    public class ReportXML : BasicXML
    {
        public ReportXML() { }
        /// <summary>
        /// To create a new and nearly empty meta file, A constructor
        /// </summary>
        /// <param name="szRDN">The eBag RDN</param>
        /// <param name="szCreatorDN">The creator RDN</param>
        public ReportXML(string szRDN, string? szCreatorDN)
        {
            doc.LoadXml("<?xml version=\"1.0\" encoding=\"UTF-8\" ?> <Properties/>");
            XmlElement? root = doc.DocumentElement;
            root.SetAttribute("RDN", szRDN);

            var docFrag = doc.CreateDocumentFragment();

            // adding account basic
            var m_pNodeaccountBasic = doc.CreateElement("reportBasic");
            var m_pNodetotalSealSets = doc.CreateElement("totalImageSets");
            m_pNodetotalSealSets.InnerXml = "0";
            m_pNodeaccountBasic.AppendChild(m_pNodetotalSealSets);
            docFrag.AppendChild(m_pNodeaccountBasic);
            // adding time stamp
            var m_pNodeTimeStamp = doc.CreateElement("TimeStamp");
            var m_pNodeCreateDate = doc.CreateElement("CreateDate");
            DateTime dateTime = DateTime.Now;
            string szDateTime = dateTime.ToString("yyyyMMddHHmmss");
            m_pNodeCreateDate.InnerXml = szDateTime;
            m_pNodeTimeStamp.AppendChild(m_pNodeCreateDate);
            docFrag.AppendChild(m_pNodeTimeStamp);
            // adding modify history
            var m_pNodeModifyHistory = doc.CreateElement("ModifyHistory");
            if (szCreatorDN != null)
            {
                var m_pNodeCreate = doc.CreateElement("Create");
                var m_pNodeBy = doc.CreateElement("By");
                m_pNodeBy.InnerXml = szCreatorDN;
                m_pNodeCreate.AppendChild(m_pNodeBy);
                m_pNodeModifyHistory.AppendChild(m_pNodeCreate);
            }
            docFrag.AppendChild(m_pNodeModifyHistory);
            // adding Confirmer
            var m_pNodeConfirmer = doc.CreateElement("Confirmer");
            docFrag.AppendChild(m_pNodeConfirmer);
            // adding AccessRules
            var m_pAccessRules = doc.CreateElement("AccessRules");
            docFrag.AppendChild(m_pAccessRules);

            root.AppendChild(docFrag);

        }

        /// <summary>
        /// Create a new seal set
        /// </summary>
        /// <param name="szCreatorDN">The creator RDN</param>
        /// <param name="nSet">0:append a new set, other: the index of the created set</param>
        /// <param name="szRefNodeRDN">the node to be inserted before. 0 means append</param>
        /// <returns></returns>
        public string CreateNewImageSet(string szCreatorDN, long nSet, string szRefNodeRDN)
        {
            var pNodeList = doc.GetElementsByTagName("totalImageSets");
            var pNode = pNodeList[0];
            string strValue = pNode.InnerXml;
            int n = int.Parse(strValue);
            if (nSet == 0) nSet = n + 1;

            pNode.InnerXml = nSet.ToString();

            XmlElement? root = doc.DocumentElement;
            var childs = root.GetElementsByTagName("ImageSetProperties");
            long nMax = 0;
            foreach (XmlElement child in childs)
            {
                string Value = (string)child.GetAttribute("RDN");
                int nIndex = Value.LastIndexOf("_");
                string Value1 = Value.Substring(nIndex + 1);
                long nValue = int.Parse(Value1);
                if (nValue > nMax) nMax = nValue;
            }
            string s = $"cn=ImageSet_{(nMax + 1)}";

            var docFrag = doc.CreateDocumentFragment();

            var m_pSealSetProperties = doc.CreateElement("ImageSetProperties");

            m_pSealSetProperties.SetAttribute("RDN", s);

            string strLink = $"..\\ImageSet_{(nSet)}";
            m_pSealSetProperties.SetAttribute("href", strLink);

            // adding total images
            var m_pNodetotalSeals = doc.CreateComment("totalImages");
            m_pNodetotalSeals.InnerXml = "0";
            m_pSealSetProperties.AppendChild(m_pNodetotalSeals);

            // adding time stamp
            var m_pNodeTimeStamp = doc.CreateElement("TimeStamp");
            var m_pNodeCreateDate = doc.CreateElement("CreateDate");
            DateTime dateTime = CovertDateTimeToDateTimeGmt(DateTime.Now);
            string szDateTime = dateTime.ToString("yyyyMMddHHmmss") + "Z";
            m_pNodeCreateDate.InnerXml = szDateTime;
            m_pNodeTimeStamp.AppendChild(m_pNodeCreateDate);
            m_pSealSetProperties.AppendChild(m_pNodeTimeStamp);

            // adding modify history
            var m_pNodeModifyHistory = doc.CreateElement("ModifyHistory");
            if (szCreatorDN != null)
            {
                var m_pNodeCreate = doc.CreateElement("Create");
                m_pNodeModifyHistory.AppendChild(m_pNodeCreate);
                var m_pNodeBy = doc.CreateElement("By");
                m_pNodeBy.InnerXml = szCreatorDN;
                m_pNodeCreate.AppendChild(m_pNodeBy);
            }
            m_pSealSetProperties.AppendChild(m_pNodeModifyHistory);

            // adding Confirmer
            var m_pNodeConfirmer = doc.CreateElement("Confirmer");
            m_pSealSetProperties.AppendChild(m_pNodeConfirmer);

            // adding AccessRules
            var m_pAccessRules = doc.CreateElement("AccessRules");
            m_pSealSetProperties.AppendChild(m_pAccessRules);

            // adding UniqueID
            var m_pUniqueID = doc.CreateElement("UniqueID");
            Guid g = Guid.NewGuid();
            var gByte = g.ToByteArray();
            var s64 = Convert.ToBase64String(gByte);
            m_pUniqueID.InnerXml = s64;
            m_pSealSetProperties.AppendChild(m_pUniqueID);

            docFrag.AppendChild(m_pSealSetProperties);

            if (szRefNodeRDN == null)
            {
                doc.AppendChild(docFrag);
            }
            else
            {
                //var pRef = GetImageSet(szRefNodeRDN);
                //variant_t ref ((IUnknown*) pRef.GetInterfacePtr() );
                //m_pDocRoot->insertBefore(docFrag, ref);

                var pRef = GetImageSet(szRefNodeRDN);
                root.InsertBefore(docFrag, pRef);
            }

            // adding to ActiveSet in accountBasic
            {
                var nodeList = doc.GetElementsByTagName("reportBasic");

                var node = nodeList[0];
                var m_pNodeActiveSet = doc.CreateElement("PendingSet");
                m_pNodeActiveSet.InnerXml = s;
                node.AppendChild(m_pNodeActiveSet);


                var v = root.GetElementsByTagName("ModifyHistory");
                var ele = v[0];

                var pNodeTarget = doc.CreateElement("DoPending");
                pNodeTarget.SetAttribute("Target", s);
                pNodeTarget.SetAttribute("OldState", "New");
                ele.AppendChild(pNodeTarget);

                var pDate = doc.CreateElement("Date");
                pDate.InnerXml = szDateTime;
                pNodeTarget.AppendChild(pDate);

                if (szCreatorDN != null && szCreatorDN != "")
                {
                    var m_pNodeBy = doc.CreateElement("By");
                    m_pNodeBy.InnerXml = szCreatorDN;
                    pNodeTarget.AppendChild(m_pNodeBy);
                }
            }

            if (m_bEnableTransactions) // tang 20100224
            {
                var pTarget = root;
                var pTransactions = pTarget.SelectSingleNode("Transactions");
                if (pTransactions == null)  // 20100119
                {
                    pTransactions = doc.CreateElement("Transactions");
                    docFrag.AppendChild(pTransactions);

                }
                var pUpdateProp = doc.CreateElement("CreateNewImageSet");
                {
                    pUpdateProp.SetAttribute("SealSet", s);
                }

                {
                    pUpdateProp.SetAttribute("Seal", "NONE");
                }

                pUpdateProp.SetAttribute("Tag", "TYPE");

                if (szRefNodeRDN == null)
                    pUpdateProp.SetAttribute("NewValue", "Append");
                else
                {
                    pUpdateProp.SetAttribute("NewValue", "Insert");
                    pUpdateProp.SetAttribute("OldValue", szRefNodeRDN);
                }

                pUpdateProp.SetAttribute("DateTime", szDateTime);
                pUpdateProp.SetAttribute("Operator", szCreatorDN);

                {
                    pUpdateProp.SetAttribute("SealSetU", s64);
                }

                pTransactions.AppendChild(pUpdateProp);
            }

            return s;
        }

        /// <summary>
        /// Get the seal image set XML element
        /// </summary>
        /// <param name="szSealSetRDN">The seal set RDN</param>
        /// <returns>XmlElement</returns>
        public XmlElement? GetImageSet(string szSealSetRDN)
        {
            XmlElement ele;
            XmlElement? root = doc.DocumentElement;
            var eleList = root.GetElementsByTagName("ImageSetProperties");
            foreach (XmlElement item in eleList)
            {
                if (item.GetAttribute("RDN") == szSealSetRDN)
                    return item;
            }
            return null;
        }

        /// <summary>
        /// Get the seal image  XML element
        /// </summary>
        /// <param name="szSealSetRDN">The seal set RDN</param>
        /// <param name="szSealRDN">The seal iimage RDN</param>
        /// <returns>XmlElement</returns>
        public XmlElement? GetImage(string szSealSetRDN, string szSealRDN)
        {

            var pSealSet = GetImageSet(szSealSetRDN);
            foreach (XmlElement image in pSealSet.ChildNodes)
            {
                if (image.GetAttribute("RDN") == szSealRDN)
                {
                    return image;
                }
            }
            return null;
        }

        /// <summary>
        /// Get the seal image RDN if one wants to add a new image to an image set.
        /// </summary>
        /// <param name="szSealSetRDN">The seal set RDN</param>
        /// <param name="nTh">-1: auto gnerate the seal index,  others:the given index</param>
        /// <returns>RDN string</returns>
        public string GetNewImageRDN(string szSealSetRDN, long nTh)
        {
            var sealSet = GetImageSet(szSealSetRDN);
            if (sealSet == null) return "";

            var totalImages = sealSet.GetElementsByTagName("totalImages");
            if (totalImages == null) return "";
            int n = int.Parse(totalImages[0].InnerXml);

            string strOut = "";
            if (nTh == -1)
            {
                long nMax = 0;
                foreach (XmlElement child in totalImages)
                {
                    string Value = (string)child.GetAttribute("RDN");
                    int nIndex = Value.LastIndexOf("_");
                    string Value1 = Value.Substring(nIndex + 1);
                    long nValue = int.Parse(Value1);
                    if (nValue > nMax) nMax = nValue;
                }
                strOut = $"cn=A1_{nMax + 1}";
            }
            else strOut = $"cn=A1_{nTh}";

            return strOut;
        }

        public int GetTotalImages(string szSealSetRDN)
        {
            var imageSet = GetImageSet(szSealSetRDN);
            var totalImages = imageSet.GetElementsByTagName("totalImages");
            int nTotal = int.Parse(totalImages[0].InnerXml);
            return nTotal;
        }

        public void SetTotalImages(string szSealSetRDN, int nTotal)
        {
            var imageSet = GetImageSet(szSealSetRDN);
            var totalImages = imageSet.GetElementsByTagName("totalImages");
            totalImages[0].InnerXml = $"{nTotal}";

            return;
        }

        public string AddNewImage(string szSealSetRDN, string szActorDN, int nType, string szRefNodeRDN, int nTh)
        {
            int nType0 = nType;
            if (nType < 5 && nType > 0) nType = 0;

            string strSealRDN = GetNewImageRDN(szSealSetRDN, nTh);
            int nSeals = GetTotalImages(szSealSetRDN);
            SetTotalImages(szSealSetRDN, nSeals + 1);

            XmlElement sealSet = GetImageSet(szSealSetRDN);
            switch (nType0)
            {
                case 0:
                    {
                        var m_pNodeImage = doc.CreateElement("PendingImage");
                        m_pNodeImage.InnerXml = strSealRDN;
                        sealSet.AppendChild(m_pNodeImage);
                    }
                    break;
                case 1:
                    {
                        var m_pNodeImage = doc.CreateElement("ActiveImage");
                        m_pNodeImage.InnerXml = strSealRDN;
                        sealSet.AppendChild(m_pNodeImage);
                    }
                    break;
                case 2:
                    {
                        var m_pNodeImage = doc.CreateElement("RevokedImage");
                        m_pNodeImage.InnerXml = strSealRDN;
                        sealSet.AppendChild(m_pNodeImage);
                    }
                    break;
                case 3:
                    {
                        var m_pNodeImage = doc.CreateElement("DormantImage");
                        m_pNodeImage.InnerXml = strSealRDN;
                        sealSet.AppendChild(m_pNodeImage);
                    }
                    break;
                case 4:
                    {
                        var m_pNodeImage = doc.CreateElement("PurgedImage");
                        m_pNodeImage.InnerXml = strSealRDN;
                        sealSet.AppendChild(m_pNodeImage);
                    }
                    break;
            }

            var m_pImageProp = doc.CreateElement("ImageProperties");
            m_pImageProp.SetAttribute("RDN", strSealRDN);

            string strSealSetRDN = szSealSetRDN;
            int nIndex = strSealSetRDN.LastIndexOf("=");
            strSealSetRDN = strSealSetRDN.Substring(nIndex + 1);

            string strLink;
            //strLink.Format("..\\%s\\A1_%d",strSealSetRDN, nSeals+1);
            //if(nTh == -1) strLink.Format("..\\%s\\A1_%d",strSealSetRDN, nSeals+1);
            if (nTh == -1)
            {
                int n = strSealRDN.LastIndexOf("=");
                strLink = $"..\\{strSealSetRDN}\\{strSealRDN.Substring(n + 1)}";
            }
            else strLink = $"..\\{strSealSetRDN}\\A1_{nTh}";

            if (nType != 0) strLink = strLink + "." + $"{nType0}";
            else strLink = strLink + ".img";
            m_pImageProp.SetAttribute("href", strLink);

            if (szRefNodeRDN == null)
            {
                sealSet.AppendChild(m_pImageProp);
            }
            else
            {
                var pRef = GetImage(szSealSetRDN, szRefNodeRDN);
                if (pRef != null)  // tang 20070701
                {
                    sealSet.InsertBefore(m_pImageProp, pRef);
                }
                else
                {
                    sealSet.AppendChild(m_pImageProp);
                }
            }
            AddTrace(m_pImageProp, szActorDN, szRefNodeRDN);
            return strSealRDN;
        }


        public void AddTrace(XmlElement m_pSealSetProperties, string? szCreatorDN, string? szRefNodeRDN = null)
        {
            // adding time stamp
            var m_pNodeTimeStamp = doc.CreateElement("TimeStamp");
            var m_pNodeCreateDate = doc.CreateElement("CreateDate");
            DateTime dateTime = CovertDateTimeToDateTimeGmt(DateTime.Now);
            string szDateTime = dateTime.ToString("yyyyMMddHHmmss") + "Z";
            m_pNodeCreateDate.InnerXml = szDateTime;
            m_pNodeTimeStamp.AppendChild(m_pNodeCreateDate);
            m_pSealSetProperties.AppendChild(m_pNodeTimeStamp);

            // adding modify history
            var m_pNodeModifyHistory = doc.CreateElement("ModifyHistory");
            if (szCreatorDN != null)
            {
                var m_pNodeCreate = doc.CreateElement("Create");
                m_pNodeModifyHistory.AppendChild(m_pNodeCreate);
                var m_pNodeBy = doc.CreateElement("By");
                m_pNodeBy.InnerXml = szCreatorDN;
                m_pNodeCreate.AppendChild(m_pNodeBy);
            }
            m_pSealSetProperties.AppendChild(m_pNodeModifyHistory);

            // adding Confirmer
            var m_pNodeConfirmer = doc.CreateElement("Confirmer");
            m_pSealSetProperties.AppendChild(m_pNodeConfirmer);

            // adding AccessRules
            var m_pAccessRules = doc.CreateElement("AccessRules");
            m_pSealSetProperties.AppendChild(m_pAccessRules);

            // adding UniqueID
            var m_pUniqueID = doc.CreateElement("UniqueID");
            Guid g = Guid.NewGuid();
            var gByte = g.ToByteArray();
            var s64 = Convert.ToBase64String(gByte);
            m_pUniqueID.InnerXml = s64;
            m_pSealSetProperties.AppendChild(m_pUniqueID);

            return;
        }


        public List<string>? ListAllIndexTables(string? szSealSetRDN,
                               string? szSealRDN)
        {
            XmlElement pTarget;
            if (szSealSetRDN != null && szSealRDN != null)
            {
                pTarget = GetImage(szSealSetRDN, szSealRDN);
            }
            else if (szSealSetRDN != null)
            {
                pTarget = GetImageSet(szSealSetRDN);
            }
            else
            {
                pTarget = doc.DocumentElement;
            }

            if (pTarget == null) return null;
            List<string> tables = new();
            XmlElement pIndexAttributes;
            pIndexAttributes = (XmlElement)pTarget.SelectSingleNode("IndexAttributes");
            for (var child = pIndexAttributes.FirstChild; child != null; child = child.NextSibling)
            {
                tables.Add(child.Name);
            }

            return tables;
        }


        public void ModifyDBProcess(string? szSealSetRDN,
                              string? szSealRDN, string? verifyBy)
        {
            XmlElement pTarget;
            if (szSealSetRDN != null && szSealRDN != null)
            {
                pTarget = GetImage(szSealSetRDN, szSealRDN);
            }
            else if (szSealSetRDN != null)
            {
                pTarget = GetImageSet(szSealSetRDN);
            }
            else
            {
                pTarget = doc.DocumentElement;
            }

            if (pTarget == null) return;

            XmlElement pModifyDB = (XmlElement)pTarget.SelectSingleNode("ModifyDB");
            string niname = "";
            string niid = "";
            for (var child = pModifyDB.FirstChild; ; child = child.NextSibling)
            {
                XmlElement ele = (XmlElement)child;
                if (ele.Name == "nipdata")
                {
                    niname = ele.GetAttribute("niname");
                    niid = ele.GetAttribute("niid");


                    if (niname != "")
                    {
                        XmlElement pIndexAttributes;
                        pIndexAttributes = (XmlElement)pTarget.SelectSingleNode("IndexAttributes");

                        XmlElement elseal = (XmlElement)pTarget.SelectSingleNode("seal");

                        elseal.SetAttribute("niname", niname);

                    }
                    if (niid != "")
                    {
                        XmlElement pIndexAttributes;
                        pIndexAttributes = (XmlElement)pTarget.SelectSingleNode("IndexAttributes");

                        XmlElement elseal = (XmlElement)pTarget.SelectSingleNode("niid");

                        elseal.SetAttribute("niid", niid);
                    }
                }
            }

            XmlElement pModifyDBClone = (XmlElement)pModifyDB.Clone();

            XmlElement pModifyDB_WriteToDB = doc.CreateElement("ModifyDB_WriteToDB");
            pTarget.AppendChild(pModifyDB_WriteToDB);
            pModifyDB_WriteToDB.AppendChild(pModifyDBClone);

            DateTime dateTime = DateTime.Now;
            string szDateTime = dateTime.ToString("yyyyMMddHHmmss");

            pModifyDB_WriteToDB.SetAttribute("WriteToDB", szDateTime);
            pModifyDB_WriteToDB.SetAttribute("VerifyBy", verifyBy);

            pTarget.RemoveChild(pModifyDB);
        }

        public Dictionary<string, string>? ListAllAttributesOfIndex(string szSealSetRDN,
                               string szSealRDN,
                               string szTable = "idc")
        {

            XmlElement pTarget;
            if (szSealSetRDN != null && szSealRDN != null)
            {
                pTarget = GetImage(szSealSetRDN, szSealRDN);
            }
            else if (szSealSetRDN != null)
            {
                pTarget = GetImageSet(szSealSetRDN);
            }
            else
            {
                pTarget = doc.DocumentElement;
            }
            if (pTarget == null) return null;

            XmlElement pIndexAttributes;
            if (szTable == "eBagLDAP")
            {
                pIndexAttributes = pTarget;
            }
            else
            {
                pIndexAttributes = (XmlElement)pTarget.SelectSingleNode("IndexAttributes");
                if (pIndexAttributes == null)
                {
                    return null;
                }
            }

            Dictionary<string, string> dictionary = new();
            for (var pChild = pIndexAttributes.FirstChild; pChild != null; pChild = pChild.NextSibling)
            {
                if (pChild.Name == szTable)
                {
                    var pMap = pChild.Attributes;
                    foreach (XmlAttribute item in pMap)
                    {
                        string strTag = item.Name;
                        string value = item.InnerXml;
                        dictionary.Add(strTag, value);
                    }

                }
            }
            return dictionary;
        }

        public string? ExtractReportRDN()
        {
            XmlElement root = doc.DocumentElement;
            return root.GetAttribute("RDN");

        }
        /// <summary>
        /// Set the RDN of the eBag
        /// </summary>
        /// <param name="szRDN"></param>
        /// <returns>true or false for failure</returns>
        public bool SetReportRDN(string szRDN)
        {
            bool bRet = true;
            try
            {
                XmlElement root = doc.DocumentElement;
                root.SetAttribute("RDN", szRDN);
            }
            catch
            {
                bRet = false;
            }
            return bRet;
        }


        public string? GetImageProp(string? szSealSetRDN, string? szSealRDN, string szPropTag)
        {
            XmlElement? pTarget;
            if (szSealSetRDN != null && szSealRDN != null)
            {
                pTarget = GetImage(szSealSetRDN, szSealRDN);
            }
            else if (szSealSetRDN != null)
            {
                pTarget = GetImageSet(szSealSetRDN);
            }
            else
            {
                pTarget = doc.DocumentElement;
            }
            if (pTarget == null) return null;
            var p = pTarget.GetElementsByTagName(szPropTag);
            return p[0]?.InnerXml;
        }

        public bool? SetImageProp(string? szSealSetRDN, string? szSealRDN, string szPropTag, string szPropValue, string? szActorDN = null)
        {
            XmlElement? pTarget;
            if (szSealSetRDN != null && szSealRDN != null)
            {
                pTarget = GetImage(szSealSetRDN, szSealRDN);
            }
            else if (szSealSetRDN != null)
            {
                pTarget = GetImageSet(szSealSetRDN);
            }
            else
            {
                pTarget = doc.DocumentElement;
            }
            if (pTarget == null) return null;
            var pProp = pTarget.GetElementsByTagName(szPropTag);
            if (pProp == null)
            {
                var child = doc.CreateElement(szPropTag);
                child.InnerXml = szPropValue;
                pTarget.AppendChild(child);
            }
            else if (pProp.Count > 0)
            {
                pProp[0].InnerXml = szPropValue;
            }

            AddTrace(pTarget, szActorDN);

            return true;
        }
        public static DateTime CovertDateTimeToDateTimeGmt(DateTime source)
        {
            var sourceUtc = DateTime.SpecifyKind(source, DateTimeKind.Utc);
            var destinationTimezoneId = TimeZoneInfo.FindSystemTimeZoneById("GMT Standard Time");
            var sourceLocalTime = TimeZoneInfo.ConvertTimeFromUtc(sourceUtc, destinationTimezoneId);
            return sourceLocalTime;
        }


        //#define NI_ACCOUNT_PENDING 0x80000000
        //#define NI_ACCOUNT_ACTIVE 0x10000000
        //#define NI_ACCOUNT_DORMANT 0x20000000
        //#define NI_ACCOUNT_REVOKED 0x40000000
        //#define NI_ACCOUNT_PURGED 0x08000000


        public bool SetState(string? szSealSetRDN, string? szSealRDN, UInt32 dwState, string? szActorDN)
        {
            string specifier = "X8";
            string hex = dwState.ToString(specifier);

            string hex1 = String.Format("{0:X8}", dwState);

            return SetImageProp(szSealSetRDN, szSealRDN, "State", hex, szActorDN) ?? false;
        }

        public UInt32 GetState(string? szSealSetRDN, string? szSealRDN)
        {
            string strState = GetImageProp(szSealSetRDN, szSealRDN, "State") ?? "";
            if (strState == "") return 0;
            Convert.ToUInt32(strState, 8);
            return Convert.ToUInt32(strState, 8);

        }
        /// <summary>
        /// 暫停使用, 掛失
        /// </summary>
        /// <param name="szSealSetRDN"></param>
        /// <param name="szSealRDN"></param>
        /// <param name="bLoss">true:掛失,暫停使用; false:取消掛失,暫停使用</param>
        /// <param name="OperatorRDN"></param>
        /// <param name="bAntai"></param>
        /// <returns></returns>
        public bool Loss(string? szSealSetRDN, string? szSealRDN, bool bLoss, string? OperatorRDN, bool bAntai = false)
        {
            string strEBagCategory = GetImageProp(null, null, "eBagCategory") ?? "";
            int nSeal = strEBagCategory.IndexOf("seal");
            XmlElement? pTarget;
            if (szSealSetRDN != null && szSealRDN != null)
            {
                pTarget = GetImage(szSealSetRDN, szSealRDN);
            }
            else if (szSealSetRDN != null)
            {
                pTarget = GetImageSet(szSealSetRDN);
            }
            else
            {
                pTarget = doc.DocumentElement;
            }
            if (pTarget == null) return false;

            string strConfirmer = GetImageProp(null, null, "ConfirmersNeeded") ?? "";
            string strLossConfirmer = GetImageProp(null, null, "LossConfirmersNeeded") ?? "";

            if (bLoss)
            {

                SetImageProp(szSealSetRDN, szSealRDN, "Loss", "00000001", OperatorRDN);
                DateTime dateTime = DateTime.Now;
                string szDateTime = dateTime.ToString("yyyyMMddHHmmss");
                SetImageProp(szSealSetRDN, szSealRDN, "LossDate", szDateTime, OperatorRDN);

                if (strLossConfirmer == "" || strLossConfirmer == "0" || strLossConfirmer == "REDACTED_CONFIGURE_LOCALLY")
                {
                }
                else
                {
                    SetImageProp(szSealSetRDN, szSealRDN, "LossConfirmer", strLossConfirmer, OperatorRDN);
                }
            }
            else
            {
                SetImageProp(szSealSetRDN, szSealRDN, "LossConfirmer", strConfirmer, OperatorRDN);
                SetImageProp(szSealSetRDN, szSealRDN, "Loss", "REDACTED_CONFIGURE_LOCALLY", OperatorRDN);
                SetImageProp(szSealSetRDN, szSealRDN, "LossDate", "", OperatorRDN);
            }


            if (nSeal == 0 || bAntai)  // loss restore
            {
                if (strConfirmer == "" || strConfirmer == "0")
                {
                    string? strpasstype = GetImageProp(szSealSetRDN, szSealRDN, "passtype");
                    var npassType = Convert.ToInt64(strpasstype, 8);
                    npassType &= ~0x01;
                    npassType &= ~0x10;
                    strpasstype = Convert.ToString(npassType, 8);

                    //long npassType = 0;
                    //sscanf(strpasstype, "%o", &npassType);
                    //npassType &= ~0x01;
                    //npassType &= ~0x10;
                    //strpasstype.Format("%o", npassType);

                    SetImageProp(szSealSetRDN, szSealRDN, "passtype", strpasstype, OperatorRDN);
                }
                else
                {
                    string strpasstype = GetImageProp(szSealSetRDN, szSealRDN, "passtype") ?? "";
                    var npassType = Convert.ToInt64(strpasstype, 8);
                    npassType |= 0x01;
                    npassType |= 0x10;
                    strpasstype = Convert.ToString(npassType, 8);
                    SetImageProp(szSealSetRDN, szSealRDN, "passtype", strpasstype, OperatorRDN);



                    //CString strpasstype = m_pParentSet->m_pParentAccount->m_pReportXML->
                    //    GetImageProp(m_pParentSet->m_strImageSetRDN, m_strImageRDN, "passtype");
                    //long npassType = 0;
                    //sscanf(strpasstype, "%o", &npassType);
                    //npassType |= 0x01;
                    //npassType |= 0x10;
                    //strpasstype.Format("%o", npassType);
                    //m_pParentSet->m_pParentAccount->m_pReportXML->
                    //    SetImageProp(m_pParentSet->m_strImageSetRDN, m_strImageRDN, "passtype",
                    //    strpasstype, m_pParentSet->m_pParentAccount->m_strOperatorRDN);
                }
            }

            return true;
        }
    }


    #endregion RportXML

    #endregion ReportXML  dom of the meta file in eBag
}




