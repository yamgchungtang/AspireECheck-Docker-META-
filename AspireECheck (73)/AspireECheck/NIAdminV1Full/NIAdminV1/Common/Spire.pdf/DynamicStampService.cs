//using EvoPdf;
//using NIAdminV1.Migrations;
//using global::Spire.Pdf;
using global::Spire.Pdf.Annotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.VisualBasic.FileIO;
using Newtonsoft.Json.Linq;
using NIAdminV1.Common;
using NIAdminV1.Models;
using NIAdminV1.OutputModels;
using NIAdminV1.SignModels;
using NLog.Targets;
using Spire.Additions.Xps.Schema;
//using global::Spire.Pdf.Annotations.Appearance;
//using global::Spire.Pdf.Graphics;


//using Spire.Pdf;
//using Spire.Pdf.Graphics;
//using Spire.Pdf.Security;
//using Spire.Pdf.Fields;
//using Spire.Pdf.Widget;

//using System.Reflection;
//public class DynamicStamp
//{
//}

using Spire.Pdf;
using Spire.Pdf.Actions;
using Spire.Pdf.Annotations.Appearance;
using Spire.Pdf.Attachments;
//using Spire.Pdf.Exporting.XPS.Schema;
using Spire.Pdf.Fields;
using Spire.Pdf.Graphics;
using Spire.Pdf.Graphics.Layer;
using Spire.Pdf.License;
using Spire.Pdf.Security;
using Spire.Pdf.Tables;
using Spire.Pdf.Widget;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.Security.Policy;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using static System.Net.Mime.MediaTypeNames;
using PdfBorderStyle = Spire.Pdf.Fields.PdfBorderStyle;
using String = System.String;

//using NIAdminV1.Common;
#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
#pragma warning disable API1000 // Action returns undeclared status code

namespace NIAdminV1.Common.Spire.pdf
{
    public interface ISpireService
    {
        public byte[]? ReadFromRoot(string fileName);

        public int WritrToRoot(byte[] bytes, string fileName);
        public int WritrToPath(byte[] bytes, string pathName);

        public byte[] AddRubberStamp(byte[] pdfFile, string text, int nPage, RectangleF rectangle);
        public byte[] AddRubberStampField(byte[] pdfFile, string text, string FieldName);

        public byte[] AddRubberStampFieldEx(byte[] pdfFile, byte[] pdfForm, string text, string FieldName);
        public byte[] UseStreamReader(MemoryStream stream);
        public byte[] FlattenAField(byte[] pdfFile, string FieldName);

        public byte[] FillPDFForm(byte[] pdfFile, List<FieldAttribute> listFields, bool forPartialFilled = false);

        public byte[] FillPDFForm(byte[] pdfFile, FieldAttributeContainer fieldAttributeContainer, bool forPartialFilled = false);


        public byte[] DrawSVGOnPDF(byte[] pdfFile, int nPage, byte[] svgFile, RectangleF rectangle);

        public byte[] DrawSVGOnPDFField(byte[] pdfFile, byte[] svgFile, string FieldName, bool bRemoveField = true);

        public byte[] DrawSVGOnPDFFieldEx(byte[] pdfFile, byte[] pdfForm, byte[] svgFile, string FieldName, bool bRemoveField = true);
        public void DrawSVGOnPDF1(string pdfFile, int nPage, string svgFile, string outFile, RectangleF rectangle);

        public void ConvertPDFToJpeg(string pdfFile, string outFile);

        public byte[] ConvertPDFToJpeg(byte[] pdfFile, int nPage);

        public List<byte[]> ConvertPDFToJpegs(byte[] pdfFile);

        public byte[] AddSignatureField(byte[] pdfFile, int nPage, string fieldName, RectangleF bound);

        public byte[] DeletePDFFormField(byte[] pdfFile, string fieldName, string fieldType = "");

        public byte[] DigitalSign(byte[] pdfFile, int nPage/*, byte[] image*/, string CertificatePath, string pass, RectangleF rectangleF);

        public byte[] DigitalSignBytes(byte[] pdfFile, int nPage/*, byte[] image*/, byte[] byteCertificate, string pass, RectangleF rectangleF);

        public string GetFieldData(PdfField field);

        public List<string> GetPDFFormFields(byte[] pdfFile, string fieldType = "");

        public int GetPDFFormFieldCounts(byte[] pdfFile, string fieldType = "");

        public List<RectPlacement> GetPDFFormFieldInfoEx(byte[] pdfFile, string fieldNameStartWith, string fieldType = "", string vName = "One", int nChapter = 0, bool bInclusive = true);

        public List<RectPlacement> GetPDFFormFieldInfo(byte[] pdfFile, string fieldNameStartWith, string fieldType = "", string vName = "One", int nChapter = 0, bool bInclusive = true, bool bExact = false);

        public DataForSign GetPDFFormToSign(List<byte[]> pdfFiles, string fieldNameStartWith, string fieldType = "", string vName = "One", int nChapter = 0, string ShareID = "", int dpix = 200, int dpiy = 200, int thumbX = 64, int thumbY = 48, bool bInclusive = true, string signZoneType = "sign");

        public DataForSign GetPDFFormToSignEx(List<byte[]> pdfEmptyFiles, List<byte[]> pdfFilledFiles, string fieldNameStartWith, string fieldType = "", string vName = "One", int nChapter = 0, string ShareID = "", int dpix = 200, int dpiy = 200, int thumbX = 64, int thumbY = 48, bool bInclusive = true, string signZoneType = "sign");

        public RectangleF GetPDFFormFieldPosition(byte[] pdfFile, string fieldName, string fieldType = "");

        public byte[] AddAttachmentByField(byte[] pdfFile, byte[] data, string fieldName,
        string attachmentFileName = "", string attachmentLabel = "回放:", string attacmentTip = "雙擊此處回放",
        bool bRemoveField = true, float scale = 1.0f, float shiftx = 0.0f, float shifty = 0.0f, long widge = 0);

        public byte[] AddAttachmentByFieldEx(byte[] pdfFile, byte[] pdfForm, byte[] data, string fieldName,
        string attachmentFileName = "", string attachmentLabel = "回放:", string attacmentTip = "雙擊此處回放",
        bool bRemoveField = true, float scale = 1.0f, float shiftx = 0.0f, float shifty = 0.0f, long widge = 0);

        public List<string> GetAttachmentNames(byte[] pdfFile);

        public byte[]? ExtractAttachment(byte[] pdfFile, string fileName);
        public AttachmentAnnotation? ExtractAttachmentFull(byte[] pdfFile, string fileName);

        public byte[]? MerggePDF(List<byte[]> pdfFiles);

        public byte[]? MakeReadonly(byte[] pdfFile, string strPermissionPassword = "REDACTED_CONFIGURE_LOCALLY");

        public byte[]? MakeEncrypted(byte[] pdfFile, string strPassword = "REDACTED_CONFIGURE_LOCALLY", string strPermissionPassword = "REDACTED_CONFIGURE_LOCALLY");

        public byte[]? BlankRect(byte[] pdfFile, int nPage, RectangleF rectangle);

        public byte[]? CollapseRect(byte[] pdfFile, int nPage, RectangleF rectangle);

        public byte[]? RemoveRectExOneField(byte[] pdfFile, int nPage, PdfField field, RectangleF rectangle);

        public byte[]? RemoveRectExOneFieldName(byte[] pdfFile, int nPage, string? fieldName, RectangleF rectangle);

        public byte[]? RemoveRectEx(byte[] pdfFile, int nPage, RectangleF rectangle);

        public byte[]? CollapseRectExOneFieldName(byte[] pdfFile, int nPage, string? fieldName, RectangleF rectangle);

        public byte[]? CollapseRectExOneField(byte[] pdfFile, int nPage, PdfField field, RectangleF rectangle);

        public byte[]? CollapseRectEx(byte[] pdfFile, int nPage, RectangleF rectangle);

        public byte[]? DynamicProc(byte[] pdfFile);

        public bool IsField(byte[] pdfFile, string fieldName);

        public string GetFieldValue(byte[] pdfFile, string fieldName);

        public string GetFieldValue(PdfFormWidget formWidget, string fieldName);

        public byte[]? CopyFieldsFromPDF(byte[] pdfFile, byte[] pdfFileFields);

        public RectangleF? GetFieldBound(byte[] pdfFile, string fieldName);
        public int GetFieldPageIndex(PdfDocument? doc, PdfField? field);

        public bool IsFieldInPageIndex(PdfDocument? doc, int? PageIndex, PdfField? field);

        public byte[] AddSubmitButton(byte[] pdfFile, int PageIndex, RectangleF rectangle, string strURL);
        //public void ProcessJSOfField(PdfDocument doc, PdfField field, ref byte[] pdfFileWork, ref byte[] pdfFileWorkFields);


        public byte[] AddLayerWatermark(byte[] pdfFile, float fontHeightH = 48, string watermarkText = "CONFIDENTIAL");
    }
    public class SpireService : ISpireService
    {
        //private PdfDocument? __doc = null;
        //private PdfField? __field = null;
        //private RectangleF? __boundFileWork = null;
        //      private int? __pageIndex = null;
        private JSDataModel? __jsDataModel = null;

        public SpireService() { }
        public byte[]? ReadFromRoot(string fileName)
        {
            try
            {
                // C:\Users\88691\source\repos\FCB_API_WorkDiary\FCB_API_WorkDiary
                string str = Directory.GetCurrentDirectory();

                FileStream stream = File.OpenRead(str + @"\" + fileName);
                byte[] fileBytes = new byte[stream.Length];

                stream.Read(fileBytes, 0, fileBytes.Length);
                stream.Close();

                var strOut = System.Text.Encoding.Default.GetString(fileBytes);

                //Begins the process of writing the byte array back to a file

                //using (Stream file = File.OpenWrite(@"c:\path\to\your\file\here.txt"))
                //{
                //    file.Write(fileBytes, 0, fileBytes.Length);
                //}
                return fileBytes;
            }
            catch
            {
                return null;
            }
        }
        public int WritrToRoot(byte[] bytes, string fileName)
        {
            try
            {
                int ret = 0;
                string str = Directory.GetCurrentDirectory();
                File.WriteAllBytes(str + @"\" + fileName, bytes);
                return ret;
            }
            catch (Exception ex)
            {
                return 1;
            }
        }

        public int WritrToPath(byte[] bytes, string pathName)
        {
            try
            {
                int ret = 0;

                File.WriteAllBytes(pathName, bytes);
                return ret;
            }
            catch (Exception ex)
            {
                return 1;
            }
        }
        public byte[] AddRubberStamp(byte[] pdfFile, string text, int nPage, RectangleF rectangle)
        {
            //LicenseProvider.SetLicenseKey("123");
            //Spire.License.LicenseProvider.SetLicenseKey(String key);
            //Spire.License.LicenseProvider.SetLicenseKey("REDACTED_CONFIGURE_LOCALLY");

            LicenseProvider.SetLicenseKey("REDACTED_CONFIGURE_LOCALLY");

            PdfDocument document = new PdfDocument();
            document.LoadFromBytes(pdfFile);

            var NPage = document.Pages[nPage];

            //PdfPageBase page = document.Pages.Add();

            PdfTemplate template = new PdfTemplate(rectangle.Size); /*new PdfTemplate(140, 50);*/
            PdfTrueTypeFont font1 = new PdfTrueTypeFont(new System.Drawing.Font("Elephant", 16f, FontStyle.Italic), true);
            PdfSolidBrush brush = new PdfSolidBrush(Color.DarkRed);
            PdfPen pen = new PdfPen(brush);
            //RectangleF rectangle = new RectangleF(new PointF(0, 0), template.Size);
            int CornerRadius = 20;
            PdfPath path = new PdfPath();
            path.AddArc(template.GetBounds().X, template.GetBounds().Y, CornerRadius, CornerRadius, 180, 90);
            path.AddArc(template.GetBounds().X + template.Width - CornerRadius, template.GetBounds().Y, CornerRadius, CornerRadius, 270, 90);
            path.AddArc(template.GetBounds().X + template.Width - CornerRadius, template.GetBounds().Y + template.Height - CornerRadius, CornerRadius, CornerRadius, 0, 90);
            path.AddArc(template.GetBounds().X, template.GetBounds().Y + template.Height - CornerRadius, CornerRadius, CornerRadius, 90, 90);
            path.AddLine(template.GetBounds().X, template.GetBounds().Y + template.Height - CornerRadius, template.GetBounds().X, template.GetBounds().Y + CornerRadius / 2);
            template.Graphics.DrawPath(pen, path);
            string s1 = text + "\n";
            //REVISED\n";
            string s2 = DateTime.Now.ToString("HH:mm, MMM dd, yyyy");
            template.Graphics.DrawString(s1, font1, brush, new PointF(5, 5));
            PdfTrueTypeFont font2 = new PdfTrueTypeFont(new System.Drawing.Font("Gadugi", 12f, FontStyle.Bold), true);
            template.Graphics.DrawString(s2, font2, brush, new PointF(2, 28));

            PdfRubberStampAnnotation stamp = new PdfRubberStampAnnotation(rectangle);
            PdfAppearance apprearance = new PdfAppearance(stamp);
            apprearance.Normal = template;
            stamp.Appearance = apprearance;
            // Set the annotation flags to prevent the stamp from being moved by the mouse
            stamp.Flags = PdfAnnotationFlags.NoRotate | PdfAnnotationFlags.Locked | PdfAnnotationFlags.Print;
            NPage.AnnotationsWidget.Add(stamp);


            //NPage.Annotations.Add(stamp);

            //document.SaveToFile("DynamicStamp.pdf", FileFormat.PDF);
            //System.Diagnostics.Process.Start("DynamicStamp.pdf");

            //MemoryStream ms = new();
            //document.SaveToStream(ms, FileFormat.PDF);
            //var len = ms.Length;
            ////var array = ms.ToArray();
            ////return array;
            //return UseStreamReader(ms);

            using (MemoryStream ms = new())
            {
                document.SaveToStream(ms);  /*.SaveToFile("DynamicStamp.pdf", FileFormat.PDF);*/
                document.Close();  // tang 20240113
                                   //System.Diagnostics.Process.Start("DynamicStamp.pdf");
                return UseStreamReader(ms);
            }
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="pdfFile"></param>
        /// <param name="text"></param>
        /// <param name="FieldName"></param>
        /// <returns></returns>
        public byte[] AddRubberStampField(byte[] pdfFile, string text, string FieldName)
        {
            PdfDocument document = new PdfDocument();
            document.LoadFromBytes(pdfFile);

            //var NPage0 = document.Pages[nPage];

            PdfFormWidget formWidget = (PdfFormWidget)document.Form;
            if (formWidget == null) return pdfFile;
            PdfField field = formWidget.FieldsWidget[FieldName/*"Address"*/];
            var NPage = field.Page;

            RectangleF rectangle = GetPDFFormFieldPosition(pdfFile, FieldName, "");

            // 86 33

            formWidget.FieldsWidget.Remove(field);

            //PdfPageBase page = document.Pages.Add();

            /* PdfTemplate template = new PdfTemplate(rectangle.Size);*/ /*new PdfTemplate(140, 50);*/
            // PdfTrueTypeFont font1 = new PdfTrueTypeFont(new Font("Elephant", 12f / 33f * rectangle.Height, FontStyle.Italic), true);
            // PdfSolidBrush brush = new PdfSolidBrush(Color.DarkRed);

            var customColor = Color.FromArgb(255, 47, 47);
            PdfSolidBrush brush = new PdfSolidBrush(customColor);

            PdfPen pen = new PdfPen(brush);
            //RectangleF rectangle = new RectangleF(new PointF(0, 0), template.Size);

            string sText = text + "\n";

            DateTime dt = DateTime.Now;
            int nYear = dt.Year - 1911;
            //string s2 = dt.ToString("MM-dd HH:mm");
            //s2 = nYear.ToString() + "-" + s2;
            string s2 = dt.ToString("MM/dd HH:mm");
            s2 = nYear.ToString() + "/" + s2;
            string sDate = s2;

            PdfStringFormat sf = new();
            sf.Alignment = PdfTextAlignment.Justify;//.Right;//.Justify;
                                                    //sf.LineAlignment = Pdf
                                                    //PdfTrueTypeFont font2 = new PdfTrueTypeFont(new Font("Gadugi", 9f / 33f * rectangle.Height, FontStyle.Bold), true);
                                                    // PdfTrueTypeFont font10 = new PdfTrueTypeFont(new Font("Arial Unicode MS", 12f / 33f * rectangle.Height/*11f*/), true);
                                                    //PdfCjkStandardFont font20 = new PdfCjkStandardFont(PdfCjkFontFamily.MonotypeSungLight, /*11f*/ 12f / 33f * rectangle.Height);
                                                    //var sizeText = font20.MeasureString(s1);
            bool bLoop1 = true;
            float fBegin1 = 1;
            float offsetx1 = 0;
            float fBegin2 = 0.666f;
            float refHeight = 200f;

            PdfTrueTypeFont font21_0 = new PdfTrueTypeFont(new System.Drawing.Font("標楷體", (fBegin1 / 33f) * refHeight/*11f*/), true);
            var sizeText0 = font21_0.MeasureString(sText);

            PdfTrueTypeFont font22_0 = new PdfTrueTypeFont(new System.Drawing.Font(/*"Gadugi"*/"標楷體", (fBegin2 / 33f) * refHeight/*, FontStyle.Bold*/), true);
            var sizeDate0 = font22_0.MeasureString(sDate);

            float width0 = sizeDate0.Width > sizeText0.Width ? sizeDate0.Width : sizeText0.Width;
            float height0 = sizeDate0.Height + sizeText0.Height;

            float textOffsetX = (sizeDate0.Width - sizeText0.Width) / 2;
            float dateOffsetX = (sizeText0.Width - sizeDate0.Width) / 2;
            if (textOffsetX < 0) textOffsetX = 0;
            if (dateOffsetX < 0) dateOffsetX = 0;

            RectangleF rectStampstd = new();
            rectStampstd.X = 0;
            rectStampstd.Y = 0;
            rectStampstd.Width = 150;
            rectStampstd.Height = 13;

            float scaleX = rectStampstd.Width / width0;
            float scaleY = rectStampstd.Height / height0;
            float offsetX = 0;
            float offsetY = 0;
            float scale = scaleX < scaleY ? scaleX : scaleY;
            if (scaleX < scaleY)
            {
                scale = scaleX;

            }
            else
            {
                scale = scaleY;

            }

            RectangleF rectStamp = new();
            rectStamp.X = rectangle.Left;
            rectStamp.Y = rectangle.Top;
            rectStamp.Width = width0 * scale;
            rectStamp.Height = height0 * scale;

            int CornerRadius = 5/*20*/;
            PdfTemplate template = new PdfTemplate(rectStamp.Size);
            //PdfTemplate template = new PdfTemplate(rectangle.Size);
            PdfPath path = new PdfPath();
            path.AddArc(template.GetBounds().X, template.GetBounds().Y, CornerRadius, CornerRadius, 180, 90);
            path.AddArc(template.GetBounds().X + template.Width - CornerRadius, template.GetBounds().Y, CornerRadius, CornerRadius, 270, 90);
            path.AddArc(template.GetBounds().X + template.Width - CornerRadius, template.GetBounds().Y + template.Height - CornerRadius, CornerRadius, CornerRadius, 0, 90);
            path.AddArc(template.GetBounds().X, template.GetBounds().Y + template.Height - CornerRadius, CornerRadius, CornerRadius, 90, 90);
            path.AddLine(template.GetBounds().X, template.GetBounds().Y + template.Height - CornerRadius, template.GetBounds().X, template.GetBounds().Y + CornerRadius / 2);
            template.Graphics.DrawPath(pen, path);

            PdfTrueTypeFont font20 = new PdfTrueTypeFont(new System.Drawing.Font("標楷體", scale * 0.9f * (refHeight / 33f)), true);
            var sizeText1 = font20.MeasureString(sText);
            PdfTrueTypeFont font2 = new PdfTrueTypeFont(new System.Drawing.Font("標楷體", scale * 0.6f * (refHeight / 33f)), true);
            var sizeDate1 = font2.MeasureString(sDate);

            var offsetText = (rectStamp.Width - sizeText1.Width) / 2;
            var offsetDate = (rectStamp.Width - sizeDate1.Width) / 2;
            if (offsetText <= 0) offsetText = 0;
            if (offsetDate <= 0) offsetDate = 0;

            template.Graphics.DrawString(sText, /*font1*/font20, brush, new PointF(offsetText, rectStamp.Height - rectStamp.Height * 0.95f), sf);
            template.Graphics.DrawString(sDate, font2, brush, new PointF(offsetDate, rectStamp.Height - rectStamp.Height * 0.4f), sf);
            PdfRubberStampAnnotation stamp = new PdfRubberStampAnnotation(/*rectangle*/rectStamp);
            PdfAppearance apprearance = new PdfAppearance(stamp);
            apprearance.Normal = template;
            stamp.Appearance = apprearance;
            // Set the annotation flags to prevent the stamp from being moved by the mouse
            //stamp.Flags = PdfAnnotationFlags.NoRotate | PdfAnnotationFlags.Locked;
            stamp.Flags = PdfAnnotationFlags.NoRotate | PdfAnnotationFlags.Locked | PdfAnnotationFlags.Print;

            NPage.AnnotationsWidget.Add(stamp);

            //document.SaveToFile("DynamicStamp.pdf", FileFormat.PDF);
            //System.Diagnostics.Process.Start("DynamicStamp.pdf");

            //MemoryStream ms = new();
            //document.SaveToStream(ms, FileFormat.PDF);
            //var len = ms.Length;

            //document.Close();
            ////var array = ms.ToArray();
            ////return array;
            //return UseStreamReader(ms);

            using (MemoryStream ms = new())
            {
                document.SaveToStream(ms);  /*.SaveToFile("DynamicStamp.pdf", FileFormat.PDF);*/
                document.Close();  // tang 20240113
                                   //System.Diagnostics.Process.Start("DynamicStamp.pdf");
                return UseStreamReader(ms);
            }

        }

        public byte[] AddRubberStampFieldEx(byte[] pdfFile, byte[] pdfForm, string text, string FieldName)
        {
            PdfDocument document = new PdfDocument();
            document.LoadFromBytes(pdfFile);

            PdfDocument docForm = new PdfDocument();
            docForm.LoadFromBytes(pdfForm);


            PdfFormWidget formWidget = (PdfFormWidget)docForm.Form;
            if (formWidget == null) return pdfFile;


            PdfField field = formWidget.FieldsWidget[FieldName];
            var pageForm = field.Page;

            int pageIndex = -1;
            int nPages = docForm.Pages.Count;
            for (int iPage0 = 0; iPage0 < nPages; iPage0++)
            {
                var aPage = docForm.Pages[iPage0];
                if (aPage == pageForm)
                {
                    pageIndex = iPage0;
                    break;
                }
            }

            if (pageIndex < 0) return pdfFile;

            var NPage = document.Pages[pageIndex];


            //var NPage0 = document.Pages[nPage];

            //PdfFormWidget formWidget = (PdfFormWidget)document.Form;
            //PdfField field = formWidget.FieldsWidget[FieldName/*"Address"*/];
            //var NPage = field.Page;

            RectangleF rectangle = GetPDFFormFieldPosition(pdfForm, FieldName, "");

            // 86 33

            //formWidget.FieldsWidget.Remove(field);

            if (true)
            {
                PdfFormWidget formWidget1 = (PdfFormWidget)document.Form;
                if (formWidget1 != null)
                {
                    //PdfField field1 = formWidget.FieldsWidget[FieldName];
                    //formWidget1.FieldsWidget.Remove(field1);

                    try
                    {
                        PdfField field1 = formWidget1.FieldsWidget[FieldName];
                        formWidget1.FieldsWidget.Remove(field1);
                    }
                    catch (Exception e)
                    {

                    }

                }

                formWidget.FieldsWidget.Remove(field);

            }

            //PdfPageBase page = document.Pages.Add();

            /* PdfTemplate template = new PdfTemplate(rectangle.Size);*/ /*new PdfTemplate(140, 50);*/
            // PdfTrueTypeFont font1 = new PdfTrueTypeFont(new Font("Elephant", 12f / 33f * rectangle.Height, FontStyle.Italic), true);
            var customColor = Color.FromArgb(255, 47, 47);
            PdfSolidBrush brush = new PdfSolidBrush(/*Color.DarkRed*/customColor);
            PdfPen pen = new PdfPen(brush);
            //RectangleF rectangle = new RectangleF(new PointF(0, 0), template.Size);



            string sText = text + "\n";

            DateTime dt = DateTime.Now;
            int nYear = dt.Year - 1911;
            //string s2 = dt.ToString("MM-dd HH:mm");
            //s2 = nYear.ToString() + "-" + s2;
            string s2 = dt.ToString("MM/dd HH:mm");
            s2 = nYear.ToString() + "/" + s2;
            string sDate = s2;

            PdfStringFormat sf = new();
            sf.Alignment = PdfTextAlignment.Justify;//.Right;//.Justify;
                                                    //sf.LineAlignment = Pdf
                                                    //PdfTrueTypeFont font2 = new PdfTrueTypeFont(new Font("Gadugi", 9f / 33f * rectangle.Height, FontStyle.Bold), true);
                                                    // PdfTrueTypeFont font10 = new PdfTrueTypeFont(new Font("Arial Unicode MS", 12f / 33f * rectangle.Height/*11f*/), true);
                                                    //PdfCjkStandardFont font20 = new PdfCjkStandardFont(PdfCjkFontFamily.MonotypeSungLight, /*11f*/ 12f / 33f * rectangle.Height);
                                                    //var sizeText = font20.MeasureString(s1);
            bool bLoop1 = true;
            float fBegin1 = 1;
            float offsetx1 = 0;
            float fBegin2 = 0.666f;
            float refHeight = 200f;

            PdfTrueTypeFont font21_0 = new PdfTrueTypeFont(new System.Drawing.Font("標楷體", (fBegin1 / 33f) * refHeight/*11f*/), true);
            var sizeText0 = font21_0.MeasureString(sText);

            PdfTrueTypeFont font22_0 = new PdfTrueTypeFont(new System.Drawing.Font(/*"Gadugi"*/"標楷體", (fBegin2 / 33f) * refHeight/*, FontStyle.Bold*/), true);
            var sizeDate0 = font22_0.MeasureString(sDate);

            float width0 = sizeDate0.Width > sizeText0.Width ? sizeDate0.Width : sizeText0.Width;
            //float height0 = sizeDate0.Height + sizeText0.Height;
            float height0 = width0 / 3;

            float textOffsetX = (sizeDate0.Width - sizeText0.Width) / 2;
            float dateOffsetX = (sizeText0.Width - sizeDate0.Width) / 2;
            if (textOffsetX < 0) textOffsetX = 0;
            if (dateOffsetX < 0) dateOffsetX = 0;

            RectangleF rectStampstd = new();
            rectStampstd.X = 0;
            rectStampstd.Y = 0;
            rectStampstd.Width = 48;//119;// 225;/*150*//*;*/
            rectStampstd.Height = 16; // 40;// 75;//13;

            float scaleX = rectStampstd.Width / width0;
            float scaleY = rectStampstd.Height / height0;
            float offsetX = 0;
            float offsetY = 0;
            float scale = scaleX < scaleY ? scaleX : scaleY;
            if (scaleX < scaleY)
            {
                scale = scaleX;

            }
            else
            {
                scale = scaleY;

            }

            RectangleF rectStamp = new();
            rectStamp.X = rectangle.Left;
            rectStamp.Y = rectangle.Top;
            rectStamp.Width = width0 * scale;
            rectStamp.Height = height0 * scale;

            int CornerRadius = 5/*20*/;
            PdfTemplate template = new PdfTemplate(rectStamp.Size);
            //PdfTemplate template = new PdfTemplate(rectangle.Size);
            PdfPath path = new PdfPath();
            path.AddArc(template.GetBounds().X, template.GetBounds().Y, CornerRadius, CornerRadius, 180, 90);
            path.AddArc(template.GetBounds().X + template.Width - CornerRadius, template.GetBounds().Y, CornerRadius, CornerRadius, 270, 90);
            path.AddArc(template.GetBounds().X + template.Width - CornerRadius, template.GetBounds().Y + template.Height - CornerRadius, CornerRadius, CornerRadius, 0, 90);
            path.AddArc(template.GetBounds().X, template.GetBounds().Y + template.Height - CornerRadius, CornerRadius, CornerRadius, 90, 90);
            path.AddLine(template.GetBounds().X, template.GetBounds().Y + template.Height - CornerRadius, template.GetBounds().X, template.GetBounds().Y + CornerRadius / 2);
            template.Graphics.DrawPath(pen, path);

            PdfTrueTypeFont font20 = new PdfTrueTypeFont(new System.Drawing.Font("標楷體", scale * 0.9f * (refHeight / 33f)), true);
            var sizeText1 = font20.MeasureString(sText);
            PdfTrueTypeFont font2 = new PdfTrueTypeFont(new System.Drawing.Font("標楷體", scale * 0.6f * (refHeight / 33f)), true);
            var sizeDate1 = font2.MeasureString(sDate);

            var offsetText = (rectStamp.Width - sizeText1.Width) / 2;
            var offsetDate = (rectStamp.Width - sizeDate1.Width) / 2;
            if (offsetText <= 0) offsetText = 0;
            if (offsetDate <= 0) offsetDate = 0;

            template.Graphics.DrawString(sText, /*font1*/font20, brush, new PointF(offsetText, rectStamp.Height - rectStamp.Height * 0.97f), sf);
            template.Graphics.DrawString(sDate, font2, brush, new PointF(offsetDate, rectStamp.Height - rectStamp.Height * 0.4f), sf);
            PdfRubberStampAnnotation stamp = new PdfRubberStampAnnotation(/*rectangle*/rectStamp);
            //PdfRubberStampAnnotationWidget stamp = new PdfRubberStampAnnotationWidget(/*rectangle*/rectStamp);
            PdfAppearance apprearance = new PdfAppearance(stamp);
            apprearance.Normal = template;

            // Set the annotation flags to prevent the stamp from being moved by the mouse
            //stamp.Flags = PdfAnnotationFlags.NoRotate | PdfAnnotationFlags.Locked;
            stamp.Flags = PdfAnnotationFlags.NoRotate | PdfAnnotationFlags.Locked | PdfAnnotationFlags.Print;

            stamp.Appearance = apprearance;


            NPage.AnnotationsWidget.Add(stamp);

            //document.SaveToFile("DynamicStamp.pdf", FileFormat.PDF);
            //System.Diagnostics.Process.Start("DynamicStamp.pdf");

            //MemoryStream ms = new();
            //document.SaveToStream(ms, FileFormat.PDF);
            //var len = ms.Length;

            //document.Close();
            ////var array = ms.ToArray();
            ////return array;
            //return UseStreamReader(ms);

            using (MemoryStream ms = new())
            {
                document.SaveToStream(ms);  /*.SaveToFile("DynamicStamp.pdf", FileFormat.PDF);*/
                document.Close();  // tang 20240113
                                   //System.Diagnostics.Process.Start("DynamicStamp.pdf");
                return UseStreamReader(ms);
            }
        }

        public byte[] UseStreamReader(MemoryStream stream)
        {
            return stream.ToArray();
            //byte[] bytes;
            //using (var reader = new StreamReader(stream))
            //{
            //    bytes = System.Text.Encoding.UTF8.GetBytes(reader.ReadToEnd());
            //}
            //return bytes;
        }

        public byte[] FlattenAField(byte[] pdfFile, string FieldName)
        {
            //Create a PdfDocument instance

            PdfDocument pdf = new PdfDocument();

            //Load a PDF document

            //pdf.LoadFromFile("Form.pdf");
            pdf.LoadFromBytes(pdfFile);
            //Get the form widget collection

            PdfFormWidget formWidget = (PdfFormWidget)pdf.Form;

            //Get a specific form field by its name
            PdfField form = formWidget.FieldsWidget[FieldName/*"Address"*/];

            //Get a specific form field by its index
            //PdfField form = formWidget.FieldsWidget.List[2] as PdfField;
            //Flatten the form
            form.Flatten = true;
            //Save the result document
            //pdf.SaveToFile("FlattenSpecific.pdf");
            //MemoryStream ms = new();
            //pdf.SaveToStream(ms);  /*.SaveToFile("DynamicStamp.pdf", FileFormat.PDF);*/
            ////System.Diagnostics.Process.Start("DynamicStamp.pdf");
            //return UseStreamReader(ms);

            using (MemoryStream ms = new())
            {
                pdf.SaveToStream(ms);  /*.SaveToFile("DynamicStamp.pdf", FileFormat.PDF);*/
                pdf.Close();  // tang 20240113
                              //System.Diagnostics.Process.Start("DynamicStamp.pdf");
                return UseStreamReader(ms);
            }

        }

        private readonly string fontface = "新細明體"; //"標楷體";
        private readonly string Encoding = "Unicode"; //"Unicode";Big5
        public byte[] FillPDFForm(byte[] pdfFile, List<FieldAttribute> listFields, bool forPartialFilled = false)
        {
            PdfDocument doc = new PdfDocument();
            //doc.LoadFromFile(@"..\..\FormField.pdf");
            doc.LoadFromBytes(pdfFile);
            PdfFormWidget formWidget = doc.Form as PdfFormWidget;

            PdfTrueTypeFont font = null;


            // Get the form fields
            //PdfFormWidget form = pdf.Form as PdfFormWidget;
            //PdfFormFieldCollection fields = formWidget.Fields;


            for (int i = 0; i < formWidget.FieldsWidget.List.Count; i++)
            {
                PdfField field = formWidget.FieldsWidget.List[i] as PdfField;

                if (field is PdfTextBoxFieldWidget)
                {
                    PdfTextBoxFieldWidget textBoxField = field as PdfTextBoxFieldWidget;

                    string js;
                    //Get the action
                    PdfJavaScriptAction jsa = textBoxField.Actions.Calculate;
                    if (jsa != null)
                    {
                        //Get JavaScript
                        js = jsa.Script;
                    }

                    //var sss = textBoxField.MouseEnter;
                    //var vv1 = textBoxField.Location;


                    var textBoxFieldSize = textBoxField.Size;
                    double ratio = (textBoxFieldSize.Height / 22.0f);
                    if (ratio <= 1) ratio = Math.Sqrt(ratio); else ratio = Math.Log10(ratio * 10.0f);
                    float fontHeightH = (float)(11.0f * ratio);  // initial guess of font height

                    //fontHeightH = fontHeightH * 1.5F;
                    //var sysFont =textBoxField.Font;
                    //fontHeightH = sysFont.Height * 1.5F;
                    //fontHeightH = sysFont.Size;
                    //var heightFont = sysFont.Height;
                    //var fontHeightH = (11.0f * vv2.Height) / 22.0f;
                    //PdfTrueTypeFont font = new PdfTrueTypeFont(new Font("標楷體", 11f), true);
                    //PdfTrueTypeFont font = new PdfTrueTypeFont(new Font("新細明體", 11f), true);

                    //PdfTrueTypeFont font = new PdfTrueTypeFont(new System.Drawing.Font("新細明體", fontHeightH), true);
                    // not good for chinese PdfTrueTypeFont font = new PdfTrueTypeFont(new Font(" 微軟正黑體", 11f), true);

                    //textBoxField.Font = font;
                    //(formWidget.FieldsWidget["Address"] as PdfTextBoxFieldWidget).Font = font;
                    try
                    {
                        if (forPartialFilled == true)
                        {
                            if (textBoxField.Flatten == true) continue;
                            if (textBoxField.Text != "") continue;
                        }
                        var v = listFields.First(e => e.Name == textBoxField.Name && (e.Type == null || e.Type == "TextBox"));

                        var stringIn = v.Value;

                        //stringIn = UseEBag.ConvertUnicodeToBig5(stringIn);
                        //var sizeText = font.MeasureString(stringIn);

                        textBoxField.Multiline = true;
                        textBoxField.Flatten = true;
                        int linesNeeded = 0;
                        font = new PdfTrueTypeFont(new System.Drawing.Font(fontface, fontHeightH), true);

                        for (int numLines = 1; ; numLines++)
                        {
                            var sizeText = font.MeasureString(stringIn, textBoxFieldSize.Width);
                            if (sizeText.Height < textBoxFieldSize.Height /**10*/)
                            {
                                linesNeeded = i;
                                textBoxField.Font = font;
                                break;
                            }
                            else
                            {
                                if (fontHeightH < 8.5)
                                {
                                    textBoxField.Bounds = new RectangleF(textBoxField.Bounds.X, textBoxField.Bounds.Y, sizeText.Width, sizeText.Height * 2.0F);

                                    textBoxField.Font = font;
                                    break;
                                }
                                fontHeightH = fontHeightH * 0.85F;
                                font = new PdfTrueTypeFont(new System.Drawing.Font(fontface, fontHeightH), true);

                                //font.Dispose();
                                //textBoxField.Font = font;
                            }
                        }
                        //if (v != null) textBoxField.Text = v.Value;
                        if (v != null) textBoxField.Text = (Encoding == "Big5") ? UseEBag.ConvertUnicodeToBig5(v.Value) : v.Value;
                    }
                    catch (Exception e)
                    {
                        continue;
                    }

                    //switch (textBoxField.Name)
                    //{
                    //    case "email":
                    //        textBoxField.Text = "support@e-iceblue.com";
                    //        break;
                    //    case "username":
                    //        textBoxField.Text = "E-iceblue";
                    //        break;
                    //    case "password":
                    //        textBoxField.Password = true;
                    //        textBoxField.Text = "e-iceblue";
                    //        break;
                    //    case "password2":
                    //        textBoxField.Password = true;
                    //        textBoxField.Text = "e-iceblue";
                    //        break;
                    //    case "company_name ":
                    //        textBoxField.Text = "E-iceblue";
                    //        break;
                    //    case "first_name":
                    //        textBoxField.Text = "James";
                    //        break;
                    //    case "last_name":
                    //        textBoxField.Text = "Chen";
                    //        break;
                    //    case "middle_name":
                    //        textBoxField.Text = "J";
                    //        break;
                    //    case "address1":
                    //        textBoxField.Text = "Chengdu";
                    //        break;
                    //    case "address2":
                    //        textBoxField.Text = "Beijing";
                    //        break;
                    //    case "city":
                    //        textBoxField.Text = "Shanghai";
                    //        break;
                    //    case "postal_code":
                    //        textBoxField.Text = "11111";
                    //        break;
                    //    case "state":
                    //        textBoxField.Text = "Shanghai";
                    //        break;
                    //    case "phone":
                    //        textBoxField.Text = "1234567901";
                    //        break;
                    //    case "mobile_phone":
                    //        textBoxField.Text = "123456789";
                    //        break;
                    //    case "fax":
                    //        textBoxField.Text = "12121212";
                    //        break;
                    //}
                }
                if (field is PdfListBoxWidgetFieldWidget)
                {
                    PdfListBoxWidgetFieldWidget listBoxField = field as PdfListBoxWidgetFieldWidget;

                    try
                    {
                        var v = listFields.First(e => e.Name == listBoxField.Name && (e.Type == null || e.Type == "ListBox"));

                        if (v != null)
                        {
                            int[] index = { };
                            var v1 = v.Value.Split(",");
                            foreach (var item in v1)
                            {
                                var int0 = int.Parse(item);
                                index.Append(int0);
                            }
                            listBoxField.SelectedIndex = index;
                        }
                        listBoxField.Flatten = true;
                    }
                    catch (Exception e)
                    {
                        continue;
                    }
                    //switch (listBoxField.Name)
                    //{
                    //    case "email_format":
                    //        int[] index = { 1 };
                    //        listBoxField.SelectedIndex = index;
                    //        break;
                    //}
                }

                if (field is PdfComboBoxWidgetFieldWidget)
                {
                    PdfComboBoxWidgetFieldWidget comBoxField = field as PdfComboBoxWidgetFieldWidget;

                    try
                    {
                        var v = listFields.First(e => e.Name == comBoxField.Name && (e.Type == null || e.Type == "ComboBox"));
                        if (v != null)
                        {
                            int[] index = { };
                            var v1 = v.Value.Split(",");
                            foreach (var item in v1)
                            {
                                var int0 = int.Parse(item);
                                index.Append(int0);
                            }
                            comBoxField.SelectedIndex = index;
                        }
                        comBoxField.Flatten = true;
                    }
                    catch (Exception e)
                    {
                        continue;
                    }
                    //switch (comBoxField.Name)
                    //{
                    //    case "title":
                    //        int[] items = { 0 };
                    //        comBoxField.SelectedIndex = items;
                    //        break;
                    //}
                }

                if (field is PdfRadioButtonListFieldWidget)
                {
                    PdfRadioButtonListFieldWidget radioBtnField = field as PdfRadioButtonListFieldWidget;
                    try
                    {
                        var v = listFields.First(e => e.Name == radioBtnField.Name && (e.Type == null || e.Type == "RadioButton"));
                        if (v != null)
                        {
                            int index = int.Parse(v.Value);
                            radioBtnField.SelectedIndex = index;
                        }
                        radioBtnField.Flatten = true;
                    }
                    catch (Exception e)
                    {
                        continue;
                    }
                    //switch (radioBtnField.Name)
                    //{
                    //    case "country":
                    //        radioBtnField.SelectedIndex = 1;
                    //        break;
                    //}
                }
                if (field is PdfCheckBoxWidgetFieldWidget)
                {
                    PdfCheckBoxWidgetFieldWidget checkBoxField = field as PdfCheckBoxWidgetFieldWidget;
                    try
                    {
                        //int indexPage = GetFieldPageIndex(doc, field);
                        //PdfCheckBoxField checkboxField = new PdfCheckBoxField(doc.Pages[indexPage], /*"fieldID"*/checkBoxField.Name);
                        //float checkboxWidth = 40;
                        //float checkboxHeight = 40;
                        //checkboxField.Bounds = checkBoxField.Bounds; // new RectangleF(60, 300, checkboxWidth, checkboxHeight);
                        //checkboxField.BorderWidth = checkBoxField.BorderWidth;//  .0.75f;
                        //checkboxField.Checked = false;
                        //checkboxField.Style = PdfCheckBoxStyle.Star;
                        //checkboxField.Required = true;

                        ////Add in form
                        //doc.Form.Fields.Add(checkboxField);
                        //doc.Form.Fields.Remove(checkBoxField);

                        //                  PdfCheckBoxWidgetFieldWidget checkboxField0 = checkboxField as PdfCheckBoxWidgetFieldWidget;
                        //                  var v = listFields.First(e => e.Name == checkBoxField.Name && (e.Type == null || e.Type == "CheckBox"));
                        //                  if (v != null)
                        //                  {
                        //                      if (v.Value.ToLower() == "true" || v.Value == "1")
                        //                          checkboxField.Checked = true;
                        //                      else checkboxField.Checked = false;
                        //                  }
                        //                  checkboxField.Flatten = true;
                        //PdfCheckBoxWidgetFieldWidget checkboxField0 = field as PdfCheckBoxWidgetFieldWidget;

                        //  PdfAction act = actions.MouseDown;
                        var v = listFields.First(e => e.Name == checkBoxField.Name && (e.Type == null || e.Type == "CheckBox"));
                        if (v != null)
                        {
                            if (v.Value.ToLower() == "true" || v.Value == "1")
                                checkBoxField.Checked = true;
                            else checkBoxField.Checked = false;
                        }
                        checkBoxField.Flatten = true;
                    }
                    catch (Exception e)
                    {
                        continue;
                    }
                }
                if (field is PdfButtonWidgetFieldWidget)
                {
                    PdfButtonWidgetFieldWidget btnField = field as PdfButtonWidgetFieldWidget;
                    try
                    {
                        var v = listFields.First(e => e.Name == btnField.Name && (e.Type == null || e.Type == "Button"));
                        if (v != null) btnField.Text = v.Value;
                    }
                    catch (Exception e)
                    {
                        continue;
                    }
                    //switch (btnField.Name)
                    //{
                    //    case "submit":
                    //        btnField.Text = "Submit";
                    //        break;
                    //}
                }

                if (field is PdfSignatureFieldWidget)
                {
                    PdfSignatureFieldWidget signatureField = field as PdfSignatureFieldWidget;
                    try
                    {
                        var v = listFields.First(e => e.Name == signatureField.Name && (e.Type == null || e.Type == "Signature"));
                        if (v != null)
                        {
                            var vs = v.Value.Split(",");
                            PdfCertificate cert = new PdfCertificate(/*"gary.pfx"*/vs[0], vs[1]/*"e-iceblue"*/);
                            var docBase = field.Page.Document;
                            //PdfSignature signature0 = new PdfSignature(docBase, field.Page/*doc.Pages[0]*/, cert, field.Name, field);
                            PdfSignature signature = new PdfSignature(docBase, field.Page, cert, field.Name, signatureField);
                            if (vs.Count() == 3)
                            {
                                var image = Convert.FromBase64String(vs[2]);
                                MemoryStream stream = new MemoryStream(image);
                                signature.SignImageSource = PdfImage.FromStream(stream);
                            }
                        }
                        signatureField.Flatten = true;
                    }
                    catch (Exception e)
                    {
                        continue;
                    }
                }

            }
            //doc.SaveToFile(@"../../FormFieldData.pdf.pdf");
            //System.Diagnostics.Process.Start(@"../../FormFieldData.pdf.pdf");
            using (MemoryStream ms = new())
            {
                doc.SaveToStream(ms);  /*.SaveToFile("DynamicStamp.pdf", FileFormat.PDF);*/
                doc.Close();  // tang 20240113
                              //System.Diagnostics.Process.Start("DynamicStamp.pdf");
                return UseStreamReader(ms);
            }
        }

        //////////////////////////////////////////////////////////////////
        public byte[] FillPDFForm(byte[] pdfFile, FieldAttributeContainer fieldAttributeContainer, bool forPartialFilled = false)
        {
            PdfDocument doc = new PdfDocument();
            //doc.LoadFromFile(@"..\..\FormField.pdf");
            doc.LoadFromBytes(pdfFile);
            PdfFormWidget formWidget = doc.Form as PdfFormWidget;

            PdfTrueTypeFont font = null;


            // Get the form fields
            //PdfFormWidget form = pdf.Form as PdfFormWidget;
            //PdfFormFieldCollection fields = formWidget.Fields;


            for (int i = 0; i < formWidget.FieldsWidget.List.Count; i++)
            {
                PdfField field = formWidget.FieldsWidget.List[i] as PdfField;

                if (field is PdfTextBoxFieldWidget)
                {
                    PdfTextBoxFieldWidget textBoxField = field as PdfTextBoxFieldWidget;

                    string js;
                    //Get the action
                    PdfJavaScriptAction jsa = textBoxField.Actions.Calculate;
                    if (jsa != null)
                    {
                        //Get JavaScript
                        js = jsa.Script;
                    }

                    //var sss = textBoxField.MouseEnter;
                    //var vv1 = textBoxField.Location;


                    var textBoxFieldSize = textBoxField.Size;
                    double ratio = (textBoxFieldSize.Height / 22.0f);
                    if (ratio <= 1) ratio = Math.Sqrt(ratio); else ratio = Math.Log10(ratio * 10.0f);
                    float fontHeightH = (float)(11.0f * ratio);  // initial guess of font height

                    try
                    {
                        if (forPartialFilled == true)
                        {
                            if (textBoxField.Flatten == true) continue;
                            if (textBoxField.Text != "") continue;
                        }
                        //var v = listFields.First(e => e.Name == textBoxField.Name && (e.Type == null || e.Type == "TextBox"));
                        var v = fieldAttributeContainer.dic[textBoxField.Name];
                        if (!(v.Type == "TextBox" || v.Type == null)) continue;


                        var stringIn = v.Value;
                        //stringIn = UseEBag.ConvertUnicodeToBig5(stringIn);
                        //var sizeText = font.MeasureString(stringIn);

                        textBoxField.Multiline = true;
                        textBoxField.Flatten = true;
                        int linesNeeded = 0;
                        font = new PdfTrueTypeFont(new System.Drawing.Font(fontface, fontHeightH), true);

                        for (int numLines = 1; ; numLines++)
                        {
                            var sizeText = font.MeasureString(stringIn, textBoxFieldSize.Width);
                            if (sizeText.Height < textBoxFieldSize.Height/* * 10*/)
                            {
                                linesNeeded = i;
                                textBoxField.Font = font;
                                break;
                            }
                            else
                            {
                                if (fontHeightH < 8.5)
                                {
                                    textBoxField.Bounds = new RectangleF(textBoxField.Bounds.X, textBoxField.Bounds.Y, sizeText.Width, sizeText.Height * 2.0F);

                                    textBoxField.Font = font;
                                    break;
                                }
                                fontHeightH = fontHeightH * 0.85F;
                                font = new PdfTrueTypeFont(new System.Drawing.Font(fontface, fontHeightH), true);

                                //font.Dispose();
                                //textBoxField.Font = font;
                            }
                        }
                        //if (v != null) textBoxField.Text = v.Value;
                        //if (v != null) textBoxField.Text = UseEBag.ConvertUnicodeToBig5(v.Value);//v.Value;
                        if (v != null) textBoxField.Text = (Encoding == "Big5") ? UseEBag.ConvertUnicodeToBig5(v.Value) : v.Value;
                    }
                    catch (Exception e)
                    {
                        continue;
                    }

                }
                if (field is PdfListBoxWidgetFieldWidget)
                {
                    PdfListBoxWidgetFieldWidget listBoxField = field as PdfListBoxWidgetFieldWidget;

                    try
                    {
                        //var v = listFields.First(e => e.Name == listBoxField.Name && (e.Type == null || e.Type == "ListBox"));

                        var v = fieldAttributeContainer.dic[listBoxField.Name];
                        if (!(v.Type == "ListBox" || v.Type == null)) continue;
                        if (v != null)
                        {
                            int[] index = { };
                            var v1 = v.Value.Split(",");
                            foreach (var item in v1)
                            {
                                var int0 = int.Parse(item);
                                index.Append(int0);
                            }
                            listBoxField.SelectedIndex = index;
                        }
                        listBoxField.Flatten = true;
                    }
                    catch (Exception e)
                    {
                        continue;
                    }
                    //switch (listBoxField.Name)
                    //{
                    //    case "email_format":
                    //        int[] index = { 1 };
                    //        listBoxField.SelectedIndex = index;
                    //        break;
                    //}
                }

                if (field is PdfComboBoxWidgetFieldWidget)
                {
                    PdfComboBoxWidgetFieldWidget comBoxField = field as PdfComboBoxWidgetFieldWidget;

                    try
                    {
                        // var v = listFields.First(e => e.Name == comBoxField.Name && (e.Type == null || e.Type == "ComboBox"));
                        var v = fieldAttributeContainer.dic[comBoxField.Name];
                        if (!(v.Type == "ComboBox" || v.Type == null)) continue;
                        if (v != null)
                        {
                            int[] index = { };
                            var v1 = v.Value.Split(",");
                            foreach (var item in v1)
                            {
                                var int0 = int.Parse(item);
                                index.Append(int0);
                            }
                            comBoxField.SelectedIndex = index;
                        }
                        comBoxField.Flatten = true;
                    }
                    catch (Exception e)
                    {
                        continue;
                    }
                    //switch (comBoxField.Name)
                    //{
                    //    case "title":
                    //        int[] items = { 0 };
                    //        comBoxField.SelectedIndex = items;
                    //        break;
                    //}
                }

                if (field is PdfRadioButtonListFieldWidget)
                {
                    PdfRadioButtonListFieldWidget radioBtnField = field as PdfRadioButtonListFieldWidget;
                    try
                    {
                        //var v = listFields.First(e => e.Name == radioBtnField.Name && (e.Type == null || e.Type == "RadioButton"));
                        var v = fieldAttributeContainer.dic[radioBtnField.Name];
                        if (!(v.Type == "RadioButtonList" || v.Type == null)) continue;
                        if (v != null)
                        {
                            int index = int.Parse(v.Value);
                            radioBtnField.SelectedIndex = index;
                        }
                        radioBtnField.Flatten = true;
                    }
                    catch (Exception e)
                    {
                        continue;
                    }
                    //switch (radioBtnField.Name)
                    //{
                    //    case "country":
                    //        radioBtnField.SelectedIndex = 1;
                    //        break;
                    //}
                }
                if (field is PdfCheckBoxWidgetFieldWidget)
                {
                    PdfCheckBoxWidgetFieldWidget checkBoxField = field as PdfCheckBoxWidgetFieldWidget;
                    try
                    {
                        //int indexPage = GetFieldPageIndex(doc, field);
                        //PdfCheckBoxField checkboxField = new PdfCheckBoxField(doc.Pages[indexPage], /*"fieldID"*/checkBoxField.Name);
                        //float checkboxWidth = 40;
                        //float checkboxHeight = 40;
                        //checkboxField.Bounds = checkBoxField.Bounds; // new RectangleF(60, 300, checkboxWidth, checkboxHeight);
                        //checkboxField.BorderWidth = checkBoxField.BorderWidth;//  .0.75f;
                        //checkboxField.Checked = false;
                        //checkboxField.Style = PdfCheckBoxStyle.Star;
                        //checkboxField.Required = true;

                        ////Add in form
                        //doc.Form.Fields.Add(checkboxField);
                        //doc.Form.Fields.Remove(checkBoxField);

                        //                  PdfCheckBoxWidgetFieldWidget checkboxField0 = checkboxField as PdfCheckBoxWidgetFieldWidget;
                        //                  var v = listFields.First(e => e.Name == checkBoxField.Name && (e.Type == null || e.Type == "CheckBox"));
                        //                  if (v != null)
                        //                  {
                        //                      if (v.Value.ToLower() == "true" || v.Value == "1")
                        //                          checkboxField.Checked = true;
                        //                      else checkboxField.Checked = false;
                        //                  }
                        //                  checkboxField.Flatten = true;
                        //PdfCheckBoxWidgetFieldWidget checkboxField0 = field as PdfCheckBoxWidgetFieldWidget;

                        //  PdfAction act = actions.MouseDown;
                        //var v = listFields.First(e => e.Name == checkBoxField.Name && (e.Type == null || e.Type == "CheckBox"));
                        var v = fieldAttributeContainer.dic[checkBoxField.Name];
                        if (!(v.Type == "CheckBox" || v.Type == null)) continue;

                        if (v != null)
                        {
                            if (v.Value.ToLower() == "true" || v.Value == "1")
                                checkBoxField.Checked = true;
                            else checkBoxField.Checked = false;
                        }
                        checkBoxField.Flatten = true;
                    }
                    catch (Exception e)
                    {
                        continue;
                    }
                }
                if (field is PdfButtonWidgetFieldWidget)
                {
                    PdfButtonWidgetFieldWidget btnField = field as PdfButtonWidgetFieldWidget;
                    try
                    {
                        //var v = listFields.First(e => e.Name == btnField.Name && (e.Type == null || e.Type == "Button"));

                        var v = fieldAttributeContainer.dic[btnField.Name];
                        if (!(v.Type == "Button" || v.Type == null)) continue;

                        if (v != null) btnField.Text = v.Value;
                    }
                    catch (Exception e)
                    {
                        continue;
                    }
                    //switch (btnField.Name)
                    //{
                    //    case "submit":
                    //        btnField.Text = "Submit";
                    //        break;
                    //}
                }

                if (field is PdfSignatureFieldWidget)
                {
                    PdfSignatureFieldWidget signatureField = field as PdfSignatureFieldWidget;
                    try
                    {
                        //var v = listFields.First(e => e.Name == signatureField.Name && (e.Type == null || e.Type == "Signature"));

                        var v = fieldAttributeContainer.dic[signatureField.Name];
                        if (!(v.Type == "PdfSignature" || v.Type == null)) continue;

                        if (v != null)
                        {
                            var vs = v.Value.Split(",");
                            PdfCertificate cert = new PdfCertificate(/*"gary.pfx"*/vs[0], vs[1]/*"e-iceblue"*/);
                            var docBase = field.Page.Document;
                            //PdfSignature signature0 = new PdfSignature(docBase, field.Page/*doc.Pages[0]*/, cert, field.Name, field);
                            PdfSignature signature = new PdfSignature(docBase, field.Page, cert, field.Name, signatureField);
                            if (vs.Count() == 3)
                            {
                                var image = Convert.FromBase64String(vs[2]);
                                MemoryStream stream = new MemoryStream(image);
                                signature.SignImageSource = PdfImage.FromStream(stream);
                            }
                        }
                        signatureField.Flatten = true;
                    }
                    catch (Exception e)
                    {
                        continue;
                    }
                }

            }
            //doc.SaveToFile(@"../../FormFieldData.pdf.pdf");
            //System.Diagnostics.Process.Start(@"../../FormFieldData.pdf.pdf");
            using (MemoryStream ms = new())
            {
                doc.SaveToStream(ms);  /*.SaveToFile("DynamicStamp.pdf", FileFormat.PDF);*/
                doc.Close();  // tang 20240113
                              //System.Diagnostics.Process.Start("DynamicStamp.pdf");
                return UseStreamReader(ms);
            }
        }

        //////////////////////////////////////////////////////////////////////
        /// <summary>
        /// 
        /// </summary>
        /// <param name="pdfFile"></param>
        /// <param name="fieldAttributeContainer"></param>
        /// <param name="forPartialFilled"></param>
        /// <returns></returns>


        // this is not working/////
        public byte[] FillPDFFormX(byte[] pdfFile, FieldAttributeContainer fieldAttributeContainer, bool forPartialFilled = false)
        {
            PdfDocument doc = new PdfDocument();
            //doc.LoadFromFile(@"..\..\FormField.pdf");
            doc.LoadFromBytes(pdfFile);
            PdfFormWidget formWidget = doc.Form as PdfFormWidget;



            // Get the form fields
            //PdfFormWidget form = pdf.Form as PdfFormWidget;
            //PdfFormFieldCollection fields = formWidget.Fields;

            //PdfField[] pdfFieldArray = Array.Empty<PdfField>(); 
            //Array.Resize(ref pdfFieldArray, formWidget.FieldsWidget.List.Count);

            //ConcurrentBag<PdfField> pdfFieldBag = new ConcurrentBag<PdfField>();
            //         for (int j = 0; j < formWidget.FieldsWidget.List.Count; j++)
            //{
            //             PdfField field = formWidget.FieldsWidget.List[j] as PdfField;
            //             //pdfFieldArray[j] = field;
            //	pdfFieldBag.Add(field);
            //         }

            ////////////////////////////////////////////
            /// // Add to ConcurrentBag concurrently
            //ConcurrentBag<int> cb = new ConcurrentBag<int>();
            ConcurrentBag<PdfField> pdfFieldBag = new ConcurrentBag<PdfField>();
            List<Task> bagAddTasks = new List<Task>();
            for (int j = 0; j < formWidget.FieldsWidget.List.Count; j++)
            {
                PdfField field = formWidget.FieldsWidget.List[j] as PdfField;

                bagAddTasks.Add(Task.Run(() => pdfFieldBag.Add(field)));
            }
            // Wait for all tasks to complete
            Task.WaitAll(bagAddTasks.ToArray());
            ////////////////////////////////////////////
            var cancellationToken = new CancellationTokenSource().Token;

            int i = 0;
            //Parallel.For(0, formWidget.FieldsWidget.List.Count, new ParallelOptions { CancellationToken = cancellationToken, MaxDegreeOfParallelism = Environment.ProcessorCount }, i =>
            Parallel.ForEach(pdfFieldBag, f =>
            {
                //PdfField field = formWidget.FieldsWidget.List[i] as PdfField;
                PdfTrueTypeFont font = null;
                //if (cancellationToken.IsCancellationRequested)
                //{
                //    // Stop processing if the operation has been canceled.
                //    return;
                //}//PdfField field = pdfFieldArray[i];
                PdfField field = f; // pdfFieldBag[i];
                if (field is PdfTextBoxFieldWidget)
                {
                    PdfTextBoxFieldWidget textBoxField = field as PdfTextBoxFieldWidget;

                    string js;
                    //Get the action
                    PdfJavaScriptAction jsa = textBoxField.Actions.Calculate;
                    if (jsa != null)
                    {
                        //Get JavaScript
                        js = jsa.Script;
                    }

                    //var sss = textBoxField.MouseEnter;
                    //var vv1 = textBoxField.Location;
                    var a = textBoxField.Size;
                    SizeF textBoxFieldSize = new();// textBoxField.Size;  // new(textBoxField.Size);
                    textBoxFieldSize.Width = textBoxField.Size.Width;
                    textBoxFieldSize.Height = textBoxField.Size.Height;
                    //var a = Interlocked.Exchange(ref textBoxFieldSize, newSize);

                    double ratio = (textBoxFieldSize.Height / 22.0f);
                    if (ratio <= 1) ratio = Math.Sqrt(ratio); else ratio = Math.Log10(ratio * 10.0f);
                    float fontHeightH = (float)(11.0f * ratio);  // initial guess of font height

                    try
                    {
                        if (forPartialFilled == true)
                        {
                            if (textBoxField.Flatten == true) return;  //continue;
                            if (textBoxField.Text != "") return;  //continue;
                        }
                        //var v = listFields.First(e => e.Name == textBoxField.Name && (e.Type == null || e.Type == "TextBox"));
                        var v = fieldAttributeContainer.dic[textBoxField.Name];
                        if (!(v.Type == "TextBox" || v.Type == null)) return;  //continue;

                        var stringIn = v.Value;
                        //var sizeText = font.MeasureString(stringIn);

                        textBoxField.Multiline = true;
                        textBoxField.Flatten = true;
                        int linesNeeded = 0;
                        font = new PdfTrueTypeFont(new System.Drawing.Font("新細明體", fontHeightH), true);

                        for (int numLines = 1; ; numLines++)
                        {
                            var sizeText = font.MeasureString(stringIn, textBoxFieldSize.Width);
                            if (sizeText.Height < textBoxFieldSize.Height/* * 10*/)
                            {
                                linesNeeded = i;
                                textBoxField.Font = font;
                                break;
                            }
                            else
                            {
                                if (fontHeightH < 8.5)
                                {
                                    textBoxField.Bounds = new RectangleF(textBoxField.Bounds.X, textBoxField.Bounds.Y, sizeText.Width, sizeText.Height * 2.0F);

                                    textBoxField.Font = font;
                                    break;
                                }
                                fontHeightH = fontHeightH * 0.85F;
                                font = new PdfTrueTypeFont(new System.Drawing.Font("新細明體", fontHeightH), true);

                                //font.Dispose();
                                //textBoxField.Font = font;
                            }
                        }
                        if (v != null) textBoxField.Text = v.Value;
                    }
                    catch (Exception e)
                    {
                        return;  //continue;
                    }

                }

                if (field is PdfListBoxWidgetFieldWidget)
                {
                    PdfListBoxWidgetFieldWidget listBoxField = field as PdfListBoxWidgetFieldWidget;

                    try
                    {
                        //var v = listFields.First(e => e.Name == listBoxField.Name && (e.Type == null || e.Type == "ListBox"));

                        var v = fieldAttributeContainer.dic[listBoxField.Name];
                        if (!(v.Type == "ListBox" || v.Type == null)) return;  //continue;
                        if (v != null)
                        {
                            int[] index = { };
                            var v1 = v.Value.Split(",");
                            foreach (var item in v1)
                            {
                                var int0 = int.Parse(item);
                                index.Append(int0);
                            }
                            listBoxField.SelectedIndex = index;
                        }
                        listBoxField.Flatten = true;
                    }
                    catch (Exception e)
                    {
                        return;  //continue;
                    }
                    //switch (listBoxField.Name)
                    //{
                    //    case "email_format":
                    //        int[] index = { 1 };
                    //        listBoxField.SelectedIndex = index;
                    //        break;
                    //}
                }

                if (field is PdfComboBoxWidgetFieldWidget)
                {
                    PdfComboBoxWidgetFieldWidget comBoxField = field as PdfComboBoxWidgetFieldWidget;

                    try
                    {
                        // var v = listFields.First(e => e.Name == comBoxField.Name && (e.Type == null || e.Type == "ComboBox"));
                        var v = fieldAttributeContainer.dic[comBoxField.Name];
                        if (!(v.Type == "ComboBox" || v.Type == null)) return;  //continue;
                        if (v != null)
                        {
                            int[] index = { };
                            var v1 = v.Value.Split(",");
                            foreach (var item in v1)
                            {
                                var int0 = int.Parse(item);
                                index.Append(int0);
                            }
                            comBoxField.SelectedIndex = index;
                        }
                        comBoxField.Flatten = true;
                    }
                    catch (Exception e)
                    {
                        return;  //continue;
                    }
                    //switch (comBoxField.Name)
                    //{
                    //    case "title":
                    //        int[] items = { 0 };
                    //        comBoxField.SelectedIndex = items;
                    //        break;
                    //}
                }

                if (field is PdfRadioButtonListFieldWidget)
                {
                    PdfRadioButtonListFieldWidget radioBtnField = field as PdfRadioButtonListFieldWidget;
                    try
                    {
                        //var v = listFields.First(e => e.Name == radioBtnField.Name && (e.Type == null || e.Type == "RadioButton"));
                        var v = fieldAttributeContainer.dic[radioBtnField.Name];
                        if (!(v.Type == "RadioButtonList" || v.Type == null)) return;  //continue;
                        if (v != null)
                        {
                            int index = int.Parse(v.Value);
                            radioBtnField.SelectedIndex = index;
                        }
                        radioBtnField.Flatten = true;
                    }
                    catch (Exception e)
                    {
                        return;  //continue;
                    }
                    //switch (radioBtnField.Name)
                    //{
                    //    case "country":
                    //        radioBtnField.SelectedIndex = 1;
                    //        break;
                    //}
                }
                if (field is PdfCheckBoxWidgetFieldWidget)
                {
                    PdfCheckBoxWidgetFieldWidget checkBoxField = field as PdfCheckBoxWidgetFieldWidget;
                    try
                    {
                        //int indexPage = GetFieldPageIndex(doc, field);
                        //PdfCheckBoxField checkboxField = new PdfCheckBoxField(doc.Pages[indexPage], /*"fieldID"*/checkBoxField.Name);
                        //float checkboxWidth = 40;
                        //float checkboxHeight = 40;
                        //checkboxField.Bounds = checkBoxField.Bounds; // new RectangleF(60, 300, checkboxWidth, checkboxHeight);
                        //checkboxField.BorderWidth = checkBoxField.BorderWidth;//  .0.75f;
                        //checkboxField.Checked = false;
                        //checkboxField.Style = PdfCheckBoxStyle.Star;
                        //checkboxField.Required = true;

                        ////Add in form
                        //doc.Form.Fields.Add(checkboxField);
                        //doc.Form.Fields.Remove(checkBoxField);

                        //                  PdfCheckBoxWidgetFieldWidget checkboxField0 = checkboxField as PdfCheckBoxWidgetFieldWidget;
                        //                  var v = listFields.First(e => e.Name == checkBoxField.Name && (e.Type == null || e.Type == "CheckBox"));
                        //                  if (v != null)
                        //                  {
                        //                      if (v.Value.ToLower() == "true" || v.Value == "1")
                        //                          checkboxField.Checked = true;
                        //                      else checkboxField.Checked = false;
                        //                  }
                        //                  checkboxField.Flatten = true;
                        //PdfCheckBoxWidgetFieldWidget checkboxField0 = field as PdfCheckBoxWidgetFieldWidget;

                        //  PdfAction act = actions.MouseDown;
                        //var v = listFields.First(e => e.Name == checkBoxField.Name && (e.Type == null || e.Type == "CheckBox"));
                        var v = fieldAttributeContainer.dic[checkBoxField.Name];
                        if (!(v.Type == "CheckBox" || v.Type == null)) return;  //continue;

                        if (v != null)
                        {
                            if (v.Value.ToLower() == "true" || v.Value == "1")
                                checkBoxField.Checked = true;
                            else checkBoxField.Checked = false;
                        }
                        checkBoxField.Flatten = true;
                    }
                    catch (Exception e)
                    {
                        return;  //continue;
                    }
                }
                if (field is PdfButtonWidgetFieldWidget)
                {
                    PdfButtonWidgetFieldWidget btnField = field as PdfButtonWidgetFieldWidget;
                    try
                    {
                        //var v = listFields.First(e => e.Name == btnField.Name && (e.Type == null || e.Type == "Button"));

                        var v = fieldAttributeContainer.dic[btnField.Name];
                        if (!(v.Type == "Button" || v.Type == null)) return;  //continue;

                        if (v != null) btnField.Text = v.Value;
                    }
                    catch (Exception e)
                    {
                        return;  //continue;
                    }
                    //switch (btnField.Name)
                    //{
                    //    case "submit":
                    //        btnField.Text = "Submit";
                    //        break;
                    //}
                }

                if (field is PdfSignatureFieldWidget)
                {
                    PdfSignatureFieldWidget signatureField = field as PdfSignatureFieldWidget;
                    try
                    {
                        //var v = listFields.First(e => e.Name == signatureField.Name && (e.Type == null || e.Type == "Signature"));

                        var v = fieldAttributeContainer.dic[signatureField.Name];
                        if (!(v.Type == "PdfSignature" || v.Type == null)) return;  //continue;

                        if (v != null)
                        {
                            var vs = v.Value.Split(",");
                            PdfCertificate cert = new PdfCertificate(/*"gary.pfx"*/vs[0], vs[1]/*"e-iceblue"*/);
                            var docBase = field.Page.Document;
                            //PdfSignature signature0 = new PdfSignature(docBase, field.Page/*doc.Pages[0]*/, cert, field.Name, field);
                            PdfSignature signature = new PdfSignature(docBase, field.Page, cert, field.Name, signatureField);
                            if (vs.Count() == 3)
                            {
                                var image = Convert.FromBase64String(vs[2]);
                                MemoryStream stream = new MemoryStream(image);
                                signature.SignImageSource = PdfImage.FromStream(stream);
                            }
                        }
                        signatureField.Flatten = true;
                    }
                    catch (Exception e)
                    {
                        return;  //continue;
                    }
                }

            });

            //for (int j = 0; j < formWidget.FieldsWidget.List.Count; j++)
            //{
            //  formWidget.FieldsWidget.List[j] = pdfFieldArray[j];
            //}
            //doc.SaveToFile(@"../../FormFieldData.pdf.pdf");
            //System.Diagnostics.Process.Start(@"../../FormFieldData.pdf.pdf");
            using (MemoryStream ms = new())
            {
                doc.SaveToStream(ms);  /*.SaveToFile("DynamicStamp.pdf", FileFormat.PDF);*/
                doc.Close();  // tang 20240113
                              //System.Diagnostics.Process.Start("DynamicStamp.pdf");
                return UseStreamReader(ms);
            }
        }

        public byte[] DrawSVGOnPDF(byte[] pdfFile, int nPage, byte[] svgFile, RectangleF rectangle)
        {
            PdfDocument doc1 = new PdfDocument();

            MemoryStream stream = new MemoryStream(svgFile);
            doc1.LoadFromSvg(stream);
            PdfDocument doc2 = new PdfDocument();

            doc2.LoadFromBytes(pdfFile);
            PdfTemplate template = doc1.Pages[0].CreateTemplate(/*rectangle.Size*/);

            doc2.Pages[nPage].Canvas.DrawTemplate(template, rectangle.Location, rectangle.Size);

            //MemoryStream ms = new();
            //doc2.SaveToStream(ms);  /*.SaveToFile("DynamicStamp.pdf", FileFormat.PDF);*/
            ////System.Diagnostics.Process.Start("DynamicStamp.pdf");
            //doc1.Close();
            //doc2.Close();
            //return UseStreamReader(ms);

            using (MemoryStream ms = new())
            {
                doc2.SaveToStream(ms);
                doc1.Close();
                doc2.Close();
                return UseStreamReader(ms);
            }
        }

        public byte[] DrawSVGOnPDFField(byte[] pdfFile, byte[] svgFile, string FieldName, bool bRemoveField = true)
        {
            PdfDocument doc1 = new PdfDocument();

            MemoryStream stream = new MemoryStream(svgFile);
            doc1.LoadFromSvg(stream);
            PdfDocument doc2 = new PdfDocument();

            doc2.LoadFromBytes(pdfFile);
            PdfTemplate template = doc1.Pages[0].CreateTemplate(/*rectangle.Size*/);

            var tSize = template.Size;

            PdfFormWidget formWidget = (PdfFormWidget)doc2.Form;
            if (formWidget == null) return pdfFile;
            PdfField form = formWidget.FieldsWidget[FieldName/*"Address"*/];
            var page = form.Page;

            RectangleF rectf = GetPDFFormFieldPosition(pdfFile, FieldName, "");

            var ScaleX = rectf.Width / tSize.Width;
            var ScaleY = rectf.Height / tSize.Height;
            var Ratio = ScaleX > ScaleY ? ScaleY : ScaleX;

            var tSizeOut = tSize * Ratio;

            var centerOut = new PointF(rectf.Left + rectf.Width * 0.5f, rectf.Top + rectf.Height * 0.5f);

            var locationOut = new PointF(centerOut.X - tSizeOut.Width / 2, centerOut.Y - tSizeOut.Height / 2);

            RectangleF rectfOut = new RectangleF(locationOut, tSizeOut);

            if (bRemoveField) formWidget.FieldsWidget.Remove(form);
            //doc2.Pages[nPage].Canvas.DrawTemplate(template, rectf.Location, rectf.Size);
            page.Canvas.DrawTemplate(template, rectfOut.Location, rectfOut.Size);

            //MemoryStream ms = new();
            //doc2.SaveToStream(ms);  /*.SaveToFile("DynamicStamp.pdf", FileFormat.PDF);*/
            ////System.Diagnostics.Process.Start("DynamicStamp.pdf");
            //doc1.Close();
            //doc2.Close();
            //return UseStreamReader(ms);

            using (MemoryStream ms = new())
            {
                doc2.SaveToStream(ms);
                doc1.Close();
                doc2.Close();
                return UseStreamReader(ms);
            }
        }
        public byte[] DrawSVGOnPDFFieldEx(byte[] pdfFile, byte[] pdfForm, byte[] svgFile, string FieldName, bool bRemoveField = true)
        {
            PdfDocument doc1 = new PdfDocument();

            MemoryStream stream = new MemoryStream(svgFile);
            doc1.LoadFromSvg(stream);

            PdfDocument doc2 = new PdfDocument();
            doc2.LoadFromBytes(pdfFile);

            PdfDocument docForm = new PdfDocument();
            docForm.LoadFromBytes(pdfForm);


            PdfTemplate template = doc1.Pages[0].CreateTemplate(/*rectangle.Size*/);
            var tSize = template.Size;

            //PdfFormWidget formWidget = (PdfFormWidget)doc2.Form;
            //PdfField form = formWidget.FieldsWidget[FieldName/*"Address"*/];
            //var page = form.Page;


            PdfFormWidget formWidget = (PdfFormWidget)docForm.Form;

            if (formWidget == null) return pdfFile;
            PdfField field = formWidget.FieldsWidget[FieldName];
            var pageForm = field.Page;
            int pageIndex = -1;
            int nPages = docForm.Pages.Count;
            for (int iPage0 = 0; iPage0 < nPages; iPage0++)
            {
                var aPage = docForm.Pages[iPage0];
                if (aPage == pageForm)
                {
                    pageIndex = iPage0;
                    break;
                }
            }
            if (pageIndex < 0) return pdfFile;

            var page = doc2.Pages[pageIndex];
            //RectangleF rectf = GetPDFFormFieldPosition(pdfFile, FieldName, "");

            RectangleF rectf = GetPDFFormFieldPosition(pdfForm, FieldName, "");

            var ScaleX = rectf.Width / tSize.Width;
            var ScaleY = rectf.Height / tSize.Height;
            var Ratio = ScaleX > ScaleY ? ScaleY : ScaleX;

            var tSizeOut = tSize * Ratio;

            var centerOut = new PointF(rectf.Left + rectf.Width * 0.5f, rectf.Top + rectf.Height * 0.5f);

            var locationOut = new PointF(centerOut.X - tSizeOut.Width / 2, centerOut.Y - tSizeOut.Height / 2);

            RectangleF rectfOut = new RectangleF(locationOut, tSizeOut);

            if (bRemoveField)
            {
                PdfFormWidget formWidget1 = (PdfFormWidget)doc2.Form;

                if (formWidget1 != null)
                {
                    try
                    {
                        PdfField field1 = formWidget1.FieldsWidget[FieldName];
                        formWidget1.FieldsWidget.Remove(field1);
                    }
                    catch (Exception e)
                    {

                    }
                }

                formWidget.FieldsWidget.Remove(field);
            }

            //doc2.Pages[nPage].Canvas.DrawTemplate(template, rectf.Location, rectf.Size);
            page.Canvas.DrawTemplate(template, rectfOut.Location, rectfOut.Size);

            //MemoryStream ms = new();
            //doc2.SaveToStream(ms);  /*.SaveToFile("DynamicStamp.pdf", FileFormat.PDF);*/
            ////System.Diagnostics.Process.Start("DynamicStamp.pdf");
            //doc1.Close();
            //doc2.Close();
            //return UseStreamReader(ms);

            using (MemoryStream ms = new())
            {
                doc2.SaveToStream(ms);
                doc1.Close();
                doc2.Close();
                return UseStreamReader(ms);
            }
        }

        public void DrawSVGOnPDF1(string pdfFile, int nPage, string svgFile, string outFile, RectangleF rectangle)
        {
            string str = Directory.GetCurrentDirectory();
            pdfFile = str + @"\" + pdfFile;
            svgFile = str + @"\" + svgFile;
            outFile = str + @"\" + outFile;
            //Load a SVG sample
            PdfDocument doc1 = new PdfDocument();

            doc1.LoadFromSvg(/*"C:\\Users\\Test1\\Desktop\\logo.svg"*/svgFile);
            //Load a PDF sample
            PdfDocument doc2 = new PdfDocument();
            doc2.LoadFromFile(/*"C:\\Users\\Test1\\Desktop\\Sample.pdf"*/pdfFile);
            //Set the position and size of the image

            PdfTemplate template = doc1.Pages[0].CreateTemplate();
            doc2.Pages[nPage].Canvas.DrawTemplate(template, rectangle.Location, rectangle.Size);
            doc2.SaveToFile(/*"output/AddSVGImagetoPDF.pdf"*/outFile, FileFormat.PDF);
            doc1.Close();
            doc2.Close();
        }

        public void ConvertPDFToJpeg(string pdfFile, string outFile)
        {
            //Load a PDF document
            PdfDocument doc = new PdfDocument();
            doc.LoadFromFile(pdfFile);

            //Convert the first page of the PDF document to a JPEG image
            var image = doc.SaveAsImage(0, PdfImageType.Bitmap);

            //Save the image as a JPEG file
            //File file = new File(/*"output.jpg"*/outFile);
            //ImageIO.write(image, "jpg", file);

            image.Save("output.jpg", ImageFormat.Jpeg);

            //Close the PDF document
            doc.Close();
        }

        public byte[] ConvertPDFToJpeg(byte[] pdfFile, int nPage)
        {
            //Load a PDF document
            PdfDocument doc = new PdfDocument();
            doc.LoadFromBytes(pdfFile);

            //Convert the first page of the PDF document to a JPEG image
            /*BufferedImage*/
            var image = doc.SaveAsImage(nPage, PdfImageType.Bitmap);

            // Save the image as a JPEG file
            //image.Save("output.jpg", ImageFormat.Jpeg);

            //MemoryStream ms = new();
            //image.Save(ms, ImageFormat.Jpeg);
            ////Save the image as a JPEG file
            ////File file = new File(/*"output.jpg"*/outFile);
            ////ImageIO.write(image, "jpg", file);

            ////Close the PDF document
            //doc.Close();
            //return UseStreamReader(ms);


            using (MemoryStream ms = new())
            {
                image.Save(ms, ImageFormat.Jpeg);
                doc.Close();
                return UseStreamReader(ms);
            }
        }
        public List<byte[]> ConvertPDFToJpegs(byte[] pdfFile)
        {
            List<byte[]> result = new();
            //Load a PDF document
            PdfDocument doc = new PdfDocument();
            doc.LoadFromBytes(pdfFile);

            int nPage = 0;

            foreach (var page in doc.Pages)
            {
                var image = doc.SaveAsImage(nPage++, PdfImageType.Bitmap);
                //MemoryStream ms = new();
                //image.Save(ms, ImageFormat.Jpeg);
                //var outR = UseStreamReader(ms);

                using (MemoryStream ms = new())
                {
                    image.Save(ms, ImageFormat.Jpeg);
                    //doc.Close();
                    var outR = UseStreamReader(ms);
                    result.Add(outR);
                }
                //result.Add(outR);
            }
            doc.Close();
            return result;
        }

        public byte[] AddSignatureField(byte[] pdfFile, int nPage, string fieldName, RectangleF bound)
        {
            PdfDocument pdfdoc = new PdfDocument();
            pdfdoc.LoadFromBytes(pdfFile);

            var NPage = pdfdoc.Pages[nPage];

            //PdfPageBase page = pdfdoc.Pages.Add();

            PdfSignatureField signaturefield = new PdfSignatureField(/*page*/NPage, fieldName/*"Signature"*/);
            signaturefield.BorderWidth = 1.0f;
            signaturefield.BorderStyle = PdfBorderStyle.Solid;
            signaturefield.BorderColor = new PdfRGBColor(System.Drawing.Color.Black);
            signaturefield.HighlightMode = PdfHighlightMode.Outline;
            signaturefield.Bounds = bound;/*new RectangleF(100, 100, 100, 100)*/;
            pdfdoc.Form.Fields.Add(signaturefield);
            //pdfdoc.SaveToFile("AddSignField.pdf", FileFormat.PDF);

            //MemoryStream ms = new();
            //pdfdoc.SaveToStream(ms);  /*.SaveToFile("DynamicStamp.pdf", FileFormat.PDF);*/
            ////System.Diagnostics.Process.Start("DynamicStamp.pdf");
            //return UseStreamReader(ms);

            using (MemoryStream ms = new())
            {
                pdfdoc.SaveToStream(ms);
                pdfdoc.Close();
                return UseStreamReader(ms);
            }
        }

        public byte[] DeletePDFFormField(byte[] pdfFile, string fieldName, string fieldType = "")
        {
            List<string> outList = new();
            int count = 0;
            PdfDocument doc = new PdfDocument();
            //doc.LoadFromFile(@"..\..\FormField.pdf");
            doc.LoadFromBytes(pdfFile);
            PdfFormWidget formWidget = doc.Form as PdfFormWidget;
            for (int i = 0; i < formWidget.FieldsWidget.List.Count; i++)
            {
                PdfField field = formWidget.FieldsWidget.List[i] as PdfField;
                var type = field.GetType();

                //var property = type.GetProperty("BorderStyle");
                //var BorderStyle = /*(PdfBorderStyle)*/property.GetValue(field);

                //var property1 = type.GetProperty("BorderWidth");
                //var pType = property1.PropertyType;
                //var rType = property1.ReflectedType;
                //var BorderWidth = property1.GetValue(field);


                var name = type.Name;
                if (name.Contains(fieldType) || fieldType == "")
                {
                    if (field.Name == fieldName)
                    {

                        formWidget.FieldsWidget.Remove(field);
                    }
                }
            }

            //MemoryStream ms = new();
            //doc.SaveToStream(ms);  /*.SaveToFile("DynamicStamp.pdf", FileFormat.PDF);*/
            ////System.Diagnostics.Process.Start("DynamicStamp.pdf");
            //doc.Close();

            //return UseStreamReader(ms);

            using (MemoryStream ms = new())
            {
                doc.SaveToStream(ms);
                doc.Close();
                return UseStreamReader(ms);
            }
        }

        public byte[] DigitalSign(byte[] pdfFile, int nPage/*, byte[] image*/, string CertificatePath, string pass, RectangleF rectangleF)
        {
            //Create a PdfDocument object
            PdfDocument doc = new PdfDocument();
            doc.LoadFromBytes(pdfFile);

            //Load a sample PDF file
            //doc.LoadFromFile("C:\\Users\\Administrator\\Desktop\\sample.pdf");

            //string strDir = Directory.GetCurrentDirectory();
            //string strCertificate = strDir + @"\" + Certificate;

            string strCertificate = CertificatePath;

            //Load the certificate 
            //PdfCertificate cert = new PdfCertificate("C:\\Users\\Administrator\\Desktop\\MyCertificate.pfx", "e-iceblue");
            PdfCertificate cert = new PdfCertificate(strCertificate, pass);

            //Create a PdfSignature object and specify its position and size 
            //PdfSignature signature = new PdfSignature(doc, doc.Pages[doc.Pages.Count - 1], cert, "MySignature");
            PdfSignature signature = new PdfSignature(doc, doc.Pages[nPage], cert, "不可否認");
            //RectangleF rectangleF = new RectangleF(doc.Pages[0].ActualSize.Width - 200, 150, 130, 130);
            signature.Bounds = rectangleF;
            signature.Certificated = true;

            //Set the graphics mode to image only
            signature.GraphicsMode = GraphicMode.SignImageOnly;

            //Set the sign image source
            //signature.SignImageSource = PdfImage.FromFile("C:\\Users\\Administrator\\Desktop\\verified.png");

            //MemoryStream stream = new MemoryStream(image);
            //signature.SignImageSource = PdfImage.FromStream(stream);

            //Set the signature font 
            signature.SignDetailsFont = new PdfTrueTypeFont(new System.Drawing.Font("Arial Unicode MS", 12f, FontStyle.Regular));

            //Set the document permission to forbid changes but allow form fill
            signature.DocumentPermissions = PdfCertificationFlags.ForbidChanges | PdfCertificationFlags.AllowFormFill;

            //Save to file 
            //doc.SaveToFile("ImageSignature.pdf");

            //MemoryStream ms = new();
            //doc.SaveToStream(ms);  /*.SaveToFile("DynamicStamp.pdf", FileFormat.PDF);*/
            ////System.Diagnostics.Process.Start("DynamicStamp.pdf");
            //doc.Close();

            //return UseStreamReader(ms);

            using (MemoryStream ms = new())
            {
                doc.SaveToStream(ms);
                doc.Close();
                return UseStreamReader(ms);
            }
        }

        public byte[] DigitalSignBytes(byte[] pdfFile, int nPage/*, byte[] image*/, byte[] byteCertificate, string pass, RectangleF rectangleF)
        {
            //Create a PdfDocument object
            PdfDocument doc = new PdfDocument();
            doc.LoadFromBytes(pdfFile);

            //Load a sample PDF file
            //doc.LoadFromFile("C:\\Users\\Administrator\\Desktop\\sample.pdf");

            //string strDir = Directory.GetCurrentDirectory();
            //string strCertificate = strDir + @"\" + Certificate;

            //string strCertificate = CertificatePath;

            //Load the certificate 
            //PdfCertificate cert = new PdfCertificate("C:\\Users\\Administrator\\Desktop\\MyCertificate.pfx", "e-iceblue");
            PdfCertificate cert = new PdfCertificate(byteCertificate, pass);
            //cert.Subject;

            //Create a PdfSignature object and specify its position and size 
            //PdfSignature signature = new PdfSignature(doc, doc.Pages[doc.Pages.Count - 1], cert, "MySignature");
            PdfSignature signature = new PdfSignature(doc, doc.Pages[nPage], cert, "不可否認");
            //RectangleF rectangleF = new RectangleF(doc.Pages[0].ActualSize.Width - 200, 150, 130, 130);
            signature.Bounds = rectangleF;
            signature.Certificated = true;

            //Set the graphics mode to image only
            signature.GraphicsMode = GraphicMode.SignImageOnly;

            //Set the sign image source
            //signature.SignImageSource = PdfImage.FromFile("C:\\Users\\Administrator\\Desktop\\verified.png");

            //MemoryStream stream = new MemoryStream(image);
            //signature.SignImageSource = PdfImage.FromStream(stream);

            //Set the signature font 
            signature.SignDetailsFont = new PdfTrueTypeFont(new System.Drawing.Font("Arial Unicode MS", 12f, FontStyle.Regular));

            //Set the document permission to forbid changes but allow form fill
            signature.DocumentPermissions = PdfCertificationFlags.ForbidChanges | PdfCertificationFlags.AllowFormFill;

            //Save to file 
            //doc.SaveToFile("ImageSignature.pdf");

            //MemoryStream ms = new();
            //doc.SaveToStream(ms);  /*.SaveToFile("DynamicStamp.pdf", FileFormat.PDF);*/
            ////System.Diagnostics.Process.Start("DynamicStamp.pdf");
            //doc.Close();

            //return UseStreamReader(ms);

            using (MemoryStream ms = new())
            {
                doc.SaveToStream(ms);
                doc.Close();
                return UseStreamReader(ms);
            }
        }


        public string GetFieldData(PdfField field)
        {
            var type = field.GetType();
            var name = type.Name;
            string v = "";
            if (name.Contains("TextBox"))
            {
                //PdfTextBoxFieldWidget textBoxField = field as PdfTextBoxFieldWidget;
                //v = textBoxField.Text;

                var property = type.GetProperty("Text");
                v = property != null ? (string)property.GetValue(field) : "";
            }
            else if (name.Contains("CheckBox"))
            {
                PdfCheckBoxWidgetFieldWidget checkBoxField = field as PdfCheckBoxWidgetFieldWidget;
                var check = checkBoxField.Checked;

                var property = type.GetProperty("Checked");
                check = property != null ? (bool)property.GetValue(field) : false;
                v = check ? "true" : "false";
            }
            else if (name.Contains("RadioButton"))
            {
                PdfRadioButtonListFieldWidget radioBtnField = field as PdfRadioButtonListFieldWidget;
                v = radioBtnField.SelectedIndex.ToString();
            }
            else if (name.Contains("ComboBox"))
            {
                PdfComboBoxWidgetFieldWidget comBoxField = field as PdfComboBoxWidgetFieldWidget;
                var vList = comBoxField.SelectedIndex;
                v = "";
                for (int ii = 0; ii < vList.Count(); ii++)
                {
                    v += vList[ii].ToString();
                    if (ii < vList.Count() - 1) v += ",";
                }
            }
            else if (name.Contains("ListBox"))
            {
                PdfListBoxWidgetFieldWidget listBoxField = field as PdfListBoxWidgetFieldWidget;

                var vList = listBoxField.SelectedIndex;
                v = "";
                for (int ii = 0; ii < vList.Count(); ii++)
                {
                    v += vList[ii].ToString();
                    if (ii < vList.Count() - 1) v += ",";
                }
            }
            return v;
        }
        public List<string> GetPDFFormFields(byte[] pdfFile, string fieldType = "")
        {
            List<string> outList = new();
            int count = 0;
            PdfDocument doc = new PdfDocument();
            //doc.LoadFromFile(@"..\..\FormField.pdf");
            doc.LoadFromBytes(pdfFile);
            PdfFormWidget formWidget = doc.Form as PdfFormWidget;

            for (int i = 0; i < formWidget.FieldsWidget.List.Count; i++)
            {
                PdfField field = formWidget.FieldsWidget.List[i] as PdfField;
                var type = field.GetType();
                var name = type.Name;
                if (name.Contains(fieldType) || fieldType == "")
                {
                    string v = GetFieldData(field);

                    //string v = "";
                    //if (name.Contains("TextBox"))
                    //{
                    //    //PdfTextBoxFieldWidget textBoxField = field as PdfTextBoxFieldWidget;
                    //    //v = textBoxField.Text;

                    //    var property = type.GetProperty("Text");
                    //    v = property != null ? (string)property.GetValue(field) : "";
                    //}
                    //else if (name.Contains("CheckBox"))
                    //{
                    //    PdfCheckBoxWidgetFieldWidget checkBoxField = field as PdfCheckBoxWidgetFieldWidget;
                    //    var check = checkBoxField.Checked;

                    //    var property = type.GetProperty("Checked");
                    //    check = property != null ? (bool)property.GetValue(field) : false;
                    //    v = check ? "true" : "false";
                    //}
                    //else if (name.Contains("RadioButton"))
                    //{
                    //    PdfRadioButtonListFieldWidget radioBtnField = field as PdfRadioButtonListFieldWidget;
                    //    v = radioBtnField.SelectedIndex.ToString();    
                    //}
                    //else if (name.Contains("ComboBox"))
                    //{
                    //    PdfComboBoxWidgetFieldWidget comBoxField = field as PdfComboBoxWidgetFieldWidget;
                    //    var vList = comBoxField.SelectedIndex;
                    //    v = "";
                    //    for(int ii=0; ii< vList.Count(); ii++)
                    //    {
                    //        v += vList[ii].ToString();
                    //        if(ii < vList.Count()-1) v += ",";
                    //    }
                    //}
                    //else if (name.Contains("ListBox"))
                    //{
                    //    PdfListBoxWidgetFieldWidget listBoxField = field as PdfListBoxWidgetFieldWidget;

                    //    var vList = listBoxField.SelectedIndex;
                    //    v = "";
                    //    for (int ii = 0; ii < vList.Count(); ii++)
                    //    {
                    //        v += vList[ii].ToString();
                    //        if (ii < vList.Count() - 1) v += ",";
                    //    }
                    //}
                    string str = "(" + name + "_" + field.Name + "): " + v;

                    outList.Add(str);
                }
            }
            doc.Close();
            return outList;
        }
        public int GetPDFFormFieldCounts(byte[] pdfFile, string fieldType = "")
        {
            int count = 0;
            PdfDocument doc = new PdfDocument();
            //doc.LoadFromFile(@"..\..\FormField.pdf");
            doc.LoadFromBytes(pdfFile);
            PdfFormWidget formWidget = doc.Form as PdfFormWidget;
            if (fieldType == "")
            {
                var r = formWidget.FieldsWidget.List.Count;
                doc.Close();
                return r;
            }
            else
            {
                for (int i = 0; i < formWidget.FieldsWidget.List.Count; i++)
                {
                    PdfField field = formWidget.FieldsWidget.List[i] as PdfField;
                    var type = field.GetType();
                    var name = type.Name;
                    if (name.Contains(fieldType)) count++;
                }
                doc.Close();
                return count;
            }
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="pdfFile"></param>
        /// <param name="fieldNameStartWith">string separated by ;</param>
        /// <param name="fieldType"></param>
        /// <param name="vName"></param>
        /// <param name="nChapter"></param>
        /// <param name="bInclusive"></param>
        /// <returns></returns>
        public List<RectPlacement> GetPDFFormFieldInfoEx(byte[] pdfFile, string fieldNameStartWith, string fieldType = "", string vName = "One", int nChapter = 0, bool bInclusive = true)
        {
            List<RectPlacement> result = new();

            var listStart = fieldNameStartWith.Split(";");
            foreach (var prefix in listStart)
            {
                var rectReplacement = GetPDFFormFieldInfo(pdfFile, prefix, fieldType, vName, nChapter, bInclusive);
                foreach (var item in rectReplacement)
                {
                    result.Add(item);
                }

            }

            return result;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="pdfFile"></param>
        /// <param name="fieldNameStartWith"></param>
        /// <param name="fieldType">the type of fields to be selected.</param>
        /// <param name="vName"></param>
        /// <param name="nChapter"></param>
        /// <param name="bInclusive">true: fieldNameStartWith are selected. false: not selected</param>
        /// <returns></returns>
        public List<RectPlacement> GetPDFFormFieldInfo(byte[] pdfFile, string fieldNameStartWith, string fieldType = "", string vName = "One", int nChapter = 0, bool bInclusive = true, bool bExact = false)
        {
            List<RectPlacement> result = new();
            PdfDocument doc = new PdfDocument();
            //doc.LoadFromFile(@"..\..\FormField.pdf");
            doc.LoadFromBytes(pdfFile);
            PdfFormWidget formWidget = doc.Form as PdfFormWidget;

            int nPages = doc.Pages.Count;
            for (int iPage = 0; iPage < nPages; iPage++)
            {
                var aPage = doc.Pages[iPage];

                for (int i = 0; i < formWidget.FieldsWidget.List.Count; i++)
                {
                    PdfField field = formWidget.FieldsWidget.List[i] as PdfField;
                    var thisPage = field.Page;
                    if (thisPage.Equals(aPage))
                    {
                        var type = field.GetType();
                        var name = type.Name;
                        bool bSelect = true;
                        if (bExact == true)
                        {
                            if (bInclusive == true)
                            {
                                bSelect = (field.Name == fieldNameStartWith) && (fieldType == "" || name.Contains(fieldType));
                            }
                            else
                            {
                                bSelect = (!(field.Name == fieldNameStartWith)) && (fieldType == "" || name.Contains(fieldType));
                                if (field.Flatten == true) bSelect = false;
                            }
                        }
                        else
                        {
                            if (bInclusive == true)
                            {
                                bSelect = field.Name.StartsWith(fieldNameStartWith) && (fieldType == "" || name.Contains(fieldType));
                            }
                            else
                            {
                                bSelect = (!field.Name.StartsWith(fieldNameStartWith)) && (fieldType == "" || name.Contains(fieldType));
                                if (field.Flatten == true) bSelect = false;
                            }
                        }

                        //if (field.Name.StartsWith(fieldNameStartWith) && (fieldType == "" || name.Contains(fieldType)))
                        if (bSelect)
                        {

                            ////////////////////add 20240109//////////////////////////////////
                            string js = "";
                            PdfStyledFieldWidget annotate = field as PdfStyledFieldWidget;
                            PdfJavaScriptAction jsa = annotate.Actions.Calculate;
                            if (jsa != null) js = jsa.Script;
                            //////////////////////////////////////////////////////////////////
                            var property = type.GetProperty("Bounds");
                            var v = (RectangleF)property.GetValue(field);    //.GetValue();
                            RectPlacement rp = new();

                            rp.Left = v.Left;
                            rp.Top = v.Top;
                            rp.Width = v.Width;
                            rp.Height = v.Height;
                            rp.Page = iPage;
                            rp.Chapter = nChapter;
                            rp.Label = field.Name;
                            rp.VolumnName = vName; // doc.DocumentInformation.Title;
                            rp.Description = name;  // field type
                            rp.Value = GetFieldData(field); result.Add(rp);
                            rp.JSScript = js;
                        }
                        //else continue;
                    }
                }
            }
            return result;
        }

        static object lockGetPDFFormToSign = new object();
        /// <summary>
        /// 
        /// </summary>
        /// <param name="pdfFiles"></param>
        /// <param name="fieldName"></param>
        /// <param name="fieldType"></param>
        /// <param name="vName"></param>
        /// <param name="nChapter"></param>
        /// <param name="ManagerID"></param>
        /// <param name="dpix"></param>
        /// <param name="dpiy"></param>
        /// <returns></returns>
        public DataForSign GetPDFFormToSign(List<byte[]> pdfFiles, string fieldNameStartWith, string fieldType = "", string vName = "One", int nChapter = 0, string ShareID = "", int dpix = 200, int dpiy = 200, int thumbX = 64, int thumbY = 48, bool bInclusive = true, string signZoneType = "sign")
        {
            DataForSign result = new DataForSign();
            result.FieldNameStartWith = fieldNameStartWith;
            result.ShareID = ShareID;
            result.listAttachments = new();

            List<PageForSign> listPageForSign = new();
            int iPage = 0;
            int nChapE = -1;
            ConcurrentBag<List<PageForSign>> listPageForSignBag = new ConcurrentBag<List<PageForSign>>();
            //foreach (var pdfFile in pdfFiles)
            long nTotalPage = 0;
            Parallel.For(0, pdfFiles.Count, chapter =>
            {
                int nChap = chapter;
                byte[]? pdfFile = null;
                lock (lockGetPDFFormToSign)
                {
                    pdfFile = pdfFiles[chapter];
                }

                List<PageForSign> listPageForSignOne = new();

                List<RectPlacement> rp = GetPDFFormFieldInfo(pdfFile, fieldNameStartWith, fieldType, /*string vName =*/ vName, /*int nChapter =*/ nChap, bInclusive, /*bool bExact = */false);
                List<string> attachments = GetAttachmentNames(pdfFile);

                int iii = 0;
                foreach (var attachment in attachments)
                {
                    string str = $"chap{nChap}-index{iii}-{attachment}";
                    result.listAttachments.Add(str);
                }

                PdfDocument doc = new PdfDocument();
                //doc.LoadFromFile(@"..\..\FormField.pdf");
                doc.LoadFromBytes(pdfFile);

                int nPages = doc.Pages.Count;
                for (int iPage0 = 0; iPage0 < nPages; iPage0++)
                {
                    Interlocked.Increment(ref nTotalPage);
                    PageForSign pageForSign = new PageForSign();
                    var aPage = doc.Pages[iPage0];
                    //var image = doc.SaveAsImage(iPage, PdfImageType.Bitmap);
                    var image = doc.SaveAsImage(iPage0, PdfImageType.Bitmap, dpix, dpix);// only PdfImageType.Bitmap

                    //doc.SaveToFile("PDFtoSVG.svg", FileFormat.SVG);

                    //FileFormat.SVG;
                    //FileFormat.DOC;
                    //FileFormat.DOCX;
                    //FileFormat.HTML;
                    //FileFormat.XLSX;
                    //FileFormat.PPTX;
                    //FileFormat.XPS;

                    //MemoryStream ms = new();
                    //doc.SaveToStream(ms, FileFormat.SVG);
                    //PdfImageType.Bitmap;
                    //public Image SaveAsImage(int pageIndex, int dpiX, int dpiY)

                    UseJPEG useJPEG = new UseJPEG();
                    pageForSign.imageData = useJPEG.ImageToDataURL(image, ImageFormat.Jpeg);

                    //MemoryStream ms = new();
                    //image.Save(ms, ImageFormat.Jpeg);
                    //pageForSign.imageData =  UseStreamReader(ms);

                    if (thumbX > 10 && thumbX > 10)
                    {
                        var thumbImage = useJPEG.resizeImage(image, thumbX, thumbY);
                        pageForSign.imageThumb = useJPEG.ImageToDataURL(thumbImage, ImageFormat.Jpeg);
                    }

                    pageForSign.page = iPage++;
                    pageForSign.pageInChapter = iPage0;

                    pageForSign.chapter = nChap;
                    pageForSign.signZones = new();

                    // 1/72 inch as unit in pdf

                    pageForSign.PDFPageWidth = (aPage.Size.Width + 0.5f);
                    pageForSign.PDFPageHeight = (aPage.Size.Height + 0.5f);
                    pageForSign.ImageWidth = image.Width;
                    pageForSign.ImageHeight = image.Height;
                    pageForSign.ImageDPIX = dpix;
                    pageForSign.ImageDPIX = dpiy;

                    float scaleX = pageForSign.ImageWidth / pageForSign.PDFPageWidth;
                    float scaleY = pageForSign.ImageHeight / pageForSign.PDFPageHeight;

                    var fieldList = rp.Where(e => e.Page == iPage0).ToList();
                    int fieldCount = 0;
                    foreach (var field in fieldList)
                    {
                        //List<RectPlacement> rp0 = GetPDFFormFieldInfo(pdfFile, field.Label, "", /*string vName =*/ ""/*,*/ /*int nChapter =*/ );

                        List<RectPlacement> rp0 = GetPDFFormFieldInfo(pdfFile, field.Label/*field name*/, "", /*string vName =*/ "", /*int nChapter =*/ 0, /*bInclusive*/true, /*bool bExact = */true);

                        SignZone signZone = new SignZone();
                        foreach (var onePlacement in rp0)
                        {
                            signZone.Type = signZoneType; // "sign";  // default
                            signZone.ItemID = $"chap{nChap}-page{iPage0}-field{fieldCount}";
                            signZone.hint = $"{nChap}-{iPage0}-{fieldCount}";
                            signZone.FieldName = field.Label;
                            if (field.Top != onePlacement.Top) continue;
                            signZone.Top = (int)(field.Top * scaleY + 0.5);
                            if (field.Left != onePlacement.Left) continue;
                            signZone.Left = (int)(field.Left * scaleX + 0.5);
                            if (field.Width != onePlacement.Width) continue;
                            signZone.Width = (int)(field.Width * scaleX + 0.5);
                            if (field.Height != onePlacement.Height) continue;
                            signZone.Height = (int)(field.Height * scaleY + 0.5);
                            signZone.fieldTypeName = /*rp0[0]*/onePlacement.Description;  //// field type
                            signZone.Value = /*rp0[0]*/onePlacement.Value;  //GetFieldData
                            signZone.ScaleX = scaleX;
                            signZone.ScaleY = scaleY;
                            signZone.JSScript = onePlacement.JSScript;
                            pageForSign.signZones.Add(signZone);
                        }
                        fieldCount++;
                    }

                    listPageForSignOne.Add(pageForSign);

                }
                doc.Close();

                listPageForSignBag.Add(listPageForSignOne);

            });

            int pageIndex = 0;
            for (int chapter = 0; chapter < pdfFiles.Count; chapter++)
            {
                foreach (var pageList in listPageForSignBag)
                {
                    if (pageList[0].chapter == chapter)
                    {
                        foreach (var pageForSign1 in pageList)
                        {
                            pageForSign1.page = pageIndex;
                            foreach (var zone in pageForSign1.signZones)
                            {
                                var segs = zone.ItemID.Split("-");
                                segs[1] = $"page{pageIndex}";
                                zone.ItemID = segs[0] + "-" + segs[1] + "-" + segs[2];

                                segs = zone.hint.Split("-");
                                segs[1] = $"{pageIndex}";
                                zone.hint = segs[0] + "-" + segs[1] + "-" + segs[2];
                            }
                            listPageForSign.Add(pageForSign1);
                            pageIndex++;
                        }
                    }
                }
            }
            result.listPageForSign = listPageForSign;
            return result;
        }

        public DataForSign GetPDFFormToSignOriginal(List<byte[]> pdfFiles, string fieldNameStartWith, string fieldType = "", string vName = "One", int nChapter = 0, string ShareID = "", int dpix = 200, int dpiy = 200, int thumbX = 64, int thumbY = 48, bool bInclusive = true, string signZoneType = "sign")
        {
            DataForSign result = new DataForSign();
            result.FieldNameStartWith = fieldNameStartWith;
            result.ShareID = ShareID;
            result.listAttachments = new();

            List<PageForSign> listPageForSign = new();
            int iPage = 0;
            int nChap = -1;
            foreach (var pdfFile in pdfFiles)
            {
                List<RectPlacement> rp = GetPDFFormFieldInfo(pdfFile, fieldNameStartWith, fieldType, /*string vName =*/ vName, /*int nChapter =*/ ++nChap, bInclusive, /*bool bExact = */false);

                List<string> attachments = GetAttachmentNames(pdfFile);

                int iii = 0;
                foreach (var attachment in attachments)
                {
                    string str = $"chap{nChap}-index{iii}-{attachment}";
                    result.listAttachments.Add(str);
                }

                PdfDocument doc = new PdfDocument();
                //doc.LoadFromFile(@"..\..\FormField.pdf");
                doc.LoadFromBytes(pdfFile);

                int nPages = doc.Pages.Count;
                for (int iPage0 = 0; iPage0 < nPages; iPage0++)
                {
                    PageForSign pageForSign = new PageForSign();
                    var aPage = doc.Pages[iPage0];
                    //var image = doc.SaveAsImage(iPage, PdfImageType.Bitmap);
                    var image = doc.SaveAsImage(iPage0, PdfImageType.Bitmap, dpix, dpix);// only PdfImageType.Bitmap

                    //doc.SaveToFile("PDFtoSVG.svg", FileFormat.SVG);

                    //FileFormat.SVG;
                    //FileFormat.DOC;
                    //FileFormat.DOCX;
                    //FileFormat.HTML;
                    //FileFormat.XLSX;
                    //FileFormat.PPTX;
                    //FileFormat.XPS;

                    //MemoryStream ms = new();
                    //doc.SaveToStream(ms, FileFormat.SVG);
                    //PdfImageType.Bitmap;
                    //public Image SaveAsImage(int pageIndex, int dpiX, int dpiY)

                    UseJPEG useJPEG = new UseJPEG();
                    pageForSign.imageData = useJPEG.ImageToDataURL(image, ImageFormat.Jpeg);

                    //MemoryStream ms = new();
                    //image.Save(ms, ImageFormat.Jpeg);
                    //pageForSign.imageData =  UseStreamReader(ms);

                    if (thumbX > 10 && thumbX > 10)
                    {
                        var thumbImage = useJPEG.resizeImage(image, thumbX, thumbY);
                        pageForSign.imageThumb = useJPEG.ImageToDataURL(thumbImage, ImageFormat.Jpeg);
                    }

                    pageForSign.page = iPage++;
                    pageForSign.pageInChapter = iPage0;

                    pageForSign.chapter = nChap;
                    pageForSign.signZones = new();

                    // 1/72 inch as unit in pdf

                    pageForSign.PDFPageWidth = (aPage.Size.Width + 0.5f);
                    pageForSign.PDFPageHeight = (aPage.Size.Height + 0.5f);
                    pageForSign.ImageWidth = image.Width;
                    pageForSign.ImageHeight = image.Height;
                    pageForSign.ImageDPIX = dpix;
                    pageForSign.ImageDPIX = dpiy;

                    float scaleX = pageForSign.ImageWidth / pageForSign.PDFPageWidth;
                    float scaleY = pageForSign.ImageHeight / pageForSign.PDFPageHeight;

                    var fieldList = rp.Where(e => e.Page == iPage0).ToList();
                    int fieldCount = 0;
                    foreach (var field in fieldList)
                    {
                        //List<RectPlacement> rp0 = GetPDFFormFieldInfo(pdfFile, field.Label, "", /*string vName =*/ ""/*,*/ /*int nChapter =*/ );

                        List<RectPlacement> rp0 = GetPDFFormFieldInfo(pdfFile, field.Label/*field name*/, "", /*string vName =*/ "", /*int nChapter =*/ 0, /*bInclusive*/true, /*bool bExact = */true);

                        SignZone signZone = new SignZone();
                        foreach (var onePlacement in rp0)
                        {
                            signZone.Type = signZoneType; // "sign";  // default
                            signZone.ItemID = $"chap{nChap}-page{iPage0}-field{fieldCount}";
                            signZone.hint = $"{nChap}-{iPage0}-{fieldCount}";
                            signZone.FieldName = field.Label;
                            if (field.Top != onePlacement.Top) continue;
                            signZone.Top = (int)(field.Top * scaleY + 0.5);
                            if (field.Left != onePlacement.Left) continue;
                            signZone.Left = (int)(field.Left * scaleX + 0.5);
                            if (field.Width != onePlacement.Width) continue;
                            signZone.Width = (int)(field.Width * scaleX + 0.5);
                            if (field.Height != onePlacement.Height) continue;
                            signZone.Height = (int)(field.Height * scaleY + 0.5);
                            signZone.fieldTypeName = /*rp0[0]*/onePlacement.Description;  //// field type
                            signZone.Value = /*rp0[0]*/onePlacement.Value;  //GetFieldData
                            signZone.ScaleX = scaleX;
                            signZone.ScaleY = scaleY;
                            signZone.JSScript = onePlacement.JSScript;
                            pageForSign.signZones.Add(signZone);
                        }
                        fieldCount++;
                    }

                    listPageForSign.Add(pageForSign);

                }
                doc.Close();
            }
            result.listPageForSign = listPageForSign;
            return result;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="pdfEmptyFiles"></param>
        /// <param name="pdfFilledFiles"></param>
        /// <param name="fieldNameStartWith"></param>
        /// <param name="fieldType"></param>
        /// <param name="vName"></param>
        /// <param name="nChapter"></param>
        /// <param name="ShareID"></param>
        /// <param name="dpix"></param>
        /// <param name="dpiy"></param>
        /// <param name="thumbX"></param>
        /// <param name="thumbY"></param>
        /// <returns></returns>
        public DataForSign GetPDFFormToSignEx(List<byte[]> pdfEmptyFiles, List<byte[]> pdfFilledFiles, string fieldNameStartWith, string fieldType = "", string vName = "One", int nChapter = 0, string ShareID = "", int dpix = 200, int dpiy = 200, int thumbX = 64, int thumbY = 48, bool bInclusive = true, string signZoneType = "sign")
        {
            DataForSign result = new DataForSign();
            result.FieldNameStartWith = fieldNameStartWith;
            result.ShareID = ShareID;
            result.listAttachments = new();

            List<PageForSign> listPageForSign = new();
            int iPage = 0;
            int nChap = -1;
            foreach (var pdfFile in pdfEmptyFiles)
            {
                List<RectPlacement> rp = GetPDFFormFieldInfoEx(pdfFile, fieldNameStartWith, fieldType, /*string vName =*/ vName, /*int nChapter =*/ ++nChap, bInclusive);
                byte[] filledPdf = pdfFilledFiles[nChap];

                List<string> attachments = GetAttachmentNames(pdfFile);
                int iii = 0;
                foreach (var attachment in attachments)
                {
                    string str = $"chap{nChap}-index{iii}-{attachment}";
                    result.listAttachments.Add(str);
                }

                PdfDocument doc = new PdfDocument();
                //doc.LoadFromFile(@"..\..\FormField.pdf");
                doc.LoadFromBytes(pdfFile);

                PdfDocument docFilled = new PdfDocument();
                //doc.LoadFromFile(@"..\..\FormField.pdf");
                docFilled.LoadFromBytes(filledPdf);

                int nPages = doc.Pages.Count;
                for (int iPage0 = 0; iPage0 < nPages; iPage0++)
                {
                    PageForSign pageForSign = new PageForSign();

                    var aPage = doc.Pages[iPage0];
                    //var image = doc.SaveAsImage(iPage, PdfImageType.Bitmap);
                    //var image = doc.SaveAsImage(iPage0, PdfImageType.Bitmap, dpix, dpix);// only PdfImageType.Bitmap
                    var image = docFilled.SaveAsImage(iPage0, PdfImageType.Bitmap, dpix, dpix);// only PdfImageType.Bitmap

                    //doc.SaveToFile("PDFtoSVG.svg", FileFormat.SVG);

                    //FileFormat.SVG;
                    //FileFormat.DOC;
                    //FileFormat.DOCX;
                    //FileFormat.HTML;
                    //FileFormat.XLSX;
                    //FileFormat.PPTX;
                    //FileFormat.XPS;

                    //MemoryStream ms = new();
                    //doc.SaveToStream(ms, FileFormat.SVG);
                    //PdfImageType.Bitmap;
                    //public Image SaveAsImage(int pageIndex, int dpiX, int dpiY)

                    UseJPEG useJPEG = new UseJPEG();
                    pageForSign.imageData = useJPEG.ImageToDataURL(image, ImageFormat.Jpeg);

                    //MemoryStream ms = new();
                    //image.Save(ms, ImageFormat.Jpeg);
                    //pageForSign.imageData =  UseStreamReader(ms);

                    if (thumbX > 10 && thumbX > 10)
                    {
                        var thumbImage = useJPEG.resizeImage(image, thumbX, thumbY);
                        pageForSign.imageThumb = useJPEG.ImageToDataURL(thumbImage, ImageFormat.Jpeg);
                    }

                    pageForSign.page = iPage++;
                    pageForSign.pageInChapter = iPage0;

                    pageForSign.chapter = nChap;
                    pageForSign.signZones = new();

                    // 1/72 inch as unit in pdf

                    pageForSign.PDFPageWidth = (aPage.Size.Width + 0.5f);
                    pageForSign.PDFPageHeight = (aPage.Size.Height + 0.5f);
                    pageForSign.ImageWidth = image.Width;
                    pageForSign.ImageHeight = image.Height;
                    pageForSign.ImageDPIX = dpix;
                    pageForSign.ImageDPIX = dpiy;

                    float scaleX = pageForSign.ImageWidth / pageForSign.PDFPageWidth;
                    float scaleY = pageForSign.ImageHeight / pageForSign.PDFPageHeight;

                    var fieldList = rp.Where(e => e.Page == iPage0).ToList();
                    int fieldCount = 0;
                    foreach (var field in fieldList)
                    {

                        //List<RectPlacement> rp0 = GetPDFFormFieldInfo(pdfFile, field.Label, "", /*string vName =*/ ""/*,*/ /*int nChapter =*/ );
                        List<RectPlacement> rp0 = GetPDFFormFieldInfo(pdfFile, field.Label/*field name*/, "", /*string vName =*/ "", /*int nChapter =*/ 0, /*bInclusive*/true, /*bool bExact = */true);

                        SignZone signZone = new SignZone();
                        foreach (var onePlacement in rp0)
                        {
                            signZone.Type = signZoneType; // "sign";  // default
                            signZone.ItemID = $"chap{nChap}-page{iPage0}-field{fieldCount}";
                            signZone.hint = $"{nChap}-{iPage0}-{fieldCount}";
                            signZone.FieldName = field.Label;
                            if (field.Top != onePlacement.Top) continue;
                            signZone.Top = (int)(field.Top * scaleY + 0.5);
                            if (field.Left != onePlacement.Left) continue;
                            signZone.Left = (int)(field.Left * scaleX + 0.5);
                            if (field.Width != onePlacement.Width) continue;
                            signZone.Width = (int)(field.Width * scaleX + 0.5);
                            if (field.Height != onePlacement.Height) continue;
                            signZone.Height = (int)(field.Height * scaleY + 0.5);
                            signZone.fieldTypeName = /*rp0[0]*/onePlacement.Description;  //// field type
                            signZone.Value = /*rp0[0]*/onePlacement.Value;  //GetFieldData
                            signZone.ScaleX = scaleX;
                            signZone.ScaleY = scaleY;
                            signZone.JSScript = onePlacement.JSScript;
                            pageForSign.signZones.Add(signZone);
                        }
                        //signZone.Type = "sign";  // default
                        //signZone.ItemID = $"chap{nChap}-page{iPage0}-field{fieldCount}";
                        //signZone.hint = $"{nChap}-{iPage0}-{fieldCount}";
                        //signZone.FieldName = field.Label;
                        //signZone.Top = (int)(field.Top * scaleY + 0.5);
                        //signZone.Left = (int)(field.Left * scaleX + 0.5);
                        //signZone.Width = (int)(field.Width * scaleX + 0.5);
                        //signZone.Height = (int)(field.Height * scaleY + 0.5);
                        //signZone.fieldTypeName = rp0[0].Description;//// field type
                        //signZone.Value = rp0[0].Value;
                        //signZone.ScaleX = scaleX;
                        //signZone.ScaleY = scaleY;
                        //pageForSign.signZones.Add(signZone);
                        fieldCount++;
                    }

                    listPageForSign.Add(pageForSign);

                }
                doc.Close();
            }
            result.listPageForSign = listPageForSign;
            return result;
        }

        public RectangleF GetPDFFormFieldPosition(byte[] pdfFile, string fieldName, string fieldType = "")
        {
            PdfDocument doc = new PdfDocument();
            //doc.LoadFromFile(@"..\..\FormField.pdf");
            doc.LoadFromBytes(pdfFile);
            PdfFormWidget formWidget = doc.Form as PdfFormWidget;

            for (int i = 0; i < formWidget.FieldsWidget.List.Count; i++)
            {
                PdfField field = formWidget.FieldsWidget.List[i] as PdfField;

                var type = field.GetType();
                var name = type.Name;
                if (field.Name == fieldName && (fieldType == "" || name.Contains(fieldType)))
                {
                    var property = type.GetProperty("Bounds");
                    var v = (RectangleF)property.GetValue(field);    //.GetValue();

                    doc.Close();
                    return v;
                }
                else continue;

                /// the following is the old way and not rachable

                if (field is PdfTextBoxFieldWidget)
                {
                    PdfTextBoxFieldWidget textBoxField = field as PdfTextBoxFieldWidget;

                    if (textBoxField.Name == fieldName && fieldType == "TextBox")
                    {
                        RectangleF rect = new RectangleF(textBoxField.Location, textBoxField.Size);
                        return rect;
                    }
                }
                if (field is PdfListBoxWidgetFieldWidget)
                {
                    PdfListBoxWidgetFieldWidget listBoxField = field as PdfListBoxWidgetFieldWidget;
                    if (listBoxField.Name == fieldName && fieldType == "ListBox")
                    {
                        RectangleF rect = new RectangleF(listBoxField.Location, listBoxField.Size);
                        return rect;
                    }
                }

                if (field is PdfComboBoxWidgetFieldWidget)
                {
                    PdfComboBoxWidgetFieldWidget comBoxField = field as PdfComboBoxWidgetFieldWidget;
                    if (comBoxField.Name == fieldName && fieldType == "ComboBox")
                    {
                        RectangleF rect = new RectangleF(comBoxField.Location, comBoxField.Size);
                        return rect;
                    }
                }

                if (field is PdfRadioButtonListFieldWidget)
                {
                    PdfRadioButtonListFieldWidget radioBtnField = field as PdfRadioButtonListFieldWidget;

                    if (radioBtnField.Name == fieldName && fieldType == "RadioButton")
                    {
                        RectangleF rect = new RectangleF(radioBtnField.Location, radioBtnField.Size);
                        return rect;
                    }

                }

                if (field is PdfCheckBoxWidgetFieldWidget)
                {
                    PdfCheckBoxWidgetFieldWidget checkBoxField = field as PdfCheckBoxWidgetFieldWidget;
                    if (checkBoxField.Name == fieldName && fieldType == "CheckBox")
                    {
                        RectangleF rect = new RectangleF(checkBoxField.Location, checkBoxField.Size);
                        return rect;
                    }
                }
                if (field is PdfButtonWidgetFieldWidget)
                {
                    PdfButtonWidgetFieldWidget btnField = field as PdfButtonWidgetFieldWidget;
                    if (btnField.Name == fieldName && fieldType == "Button")
                    {
                        RectangleF rect = new RectangleF(btnField.Location, btnField.Size);
                        return rect;
                    }
                }

                if (field is PdfSignatureFieldWidget)
                {
                    PdfSignatureFieldWidget signatureField = field as PdfSignatureFieldWidget;

                    if (signatureField.Name == fieldName && fieldType == "Signature")
                    {
                        RectangleF rect = new RectangleF(signatureField.Location, signatureField.Size);
                        return rect;
                    }
                }
            }
            return new RectangleF(0, 0, 0, 0);
        }
        public byte[] AddAttachmentByField(byte[] pdfFile, byte[] data, string fieldName,
            string attachmentFileName = "", string attachmentLabel = "回放:", string attacmentTip = "雙擊此處回放",
            bool bRemoveField = true, float scale = 1.0f, float shiftx = 0.0f, float shifty = 0.0f, long widge = 0)
        {
            //Create a PdfDocument object
            PdfDocument doc = new PdfDocument();

            //Load a sample PDF file
            //doc.LoadFromFile("C:\\Users\\Administrator\\Desktop\\Sample.pdf");
            doc.LoadFromBytes(pdfFile);

            PdfFormWidget formWidget = (PdfFormWidget)doc.Form;
            if (formWidget == null) return pdfFile;
            PdfField field = formWidget.FieldsWidget[fieldName/*"Address"*/];
            var page = field.Page;

            RectangleF rectf = GetPDFFormFieldPosition(pdfFile, fieldName, "");

            if (bRemoveField) formWidget.FieldsWidget.Remove(field);
            //Get a specific page
            // PdfPageBase page = doc.Pages[0];

            //Draw a label on PDF
            String label = /*"Here is the report:";*/attachmentLabel; //"這是報告："; "Here is the report:";
            PdfTrueTypeFont font = new PdfTrueTypeFont(new System.Drawing.Font(/*"Arial"*/"標楷體", 13f, FontStyle.Bold), true);
            //PdfCjkStandardFont font = new PdfCjkStandardFont(PdfCjkFontFamily.MonotypeSungLight, 11f /*fBegin1 / 33f * rectangle.Height*/);
            float x = rectf.Left;//35;
            float y = rectf.Top;//doc.Pages[0].ActualSize.Height - 220;
            page.Canvas.DrawString(label, font, PdfBrushes.Red, x, y);

            //Create a PdfAttachmentAnnotation object based on an external file
            //String filePath = "C:\\Users\\Administrator\\Desktop\\Report.pptx";
            //byte[] data = File.ReadAllBytes(filePath);



            SizeF size = font.MeasureString(label);
            //RectangleF bounds = new RectangleF((float)(x + size.Width + 5), (float)y, 20, 30);

            RectangleF bounds = new RectangleF((float)(x + size.Width + 5 - shiftx), (float)y - shifty, 20 * scale, 30 * scale);
            PdfAttachmentAnnotation annotation = new PdfAttachmentAnnotation(bounds, /*"heart.svg"*/attachmentFileName, data);
            annotation.Color = Color.Purple;
            annotation.Flags = PdfAnnotationFlags.Default; //PdfAnnotationFlags.

            if (widge == 0) annotation.Icon = PdfAttachmentIcon.Paperclip;//PdfAttachmentIcon.Graph;
            else if (widge == 1) annotation.Icon = PdfAttachmentIcon.PushPin;
            else if (widge == 2) annotation.Icon = PdfAttachmentIcon.Tag;
            else annotation.Icon = PdfAttachmentIcon.Graph;

            annotation.Text = attacmentTip; // "Click here to open the file";

            //Add the attachment annotation to PDF
            page.AnnotationsWidget.Add(annotation);

            //Save to file
            ////doc.SaveToFile("Annotation.pdf");
            //MemoryStream ms = new();
            //doc.SaveToStream(ms);  /*.SaveToFile("DynamicStamp.pdf", FileFormat.PDF);*/
            ////System.Diagnostics.Process.Start("DynamicStamp.pdf");
            //doc.Close();

            //return UseStreamReader(ms);

            using (MemoryStream ms = new())
            {
                doc.SaveToStream(ms);
                doc.Close();
                return UseStreamReader(ms);
            }
        }

        public byte[] AddAttachmentByFieldEx(byte[] pdfFile, byte[] pdfForm, byte[] data, string fieldName,
            string attachmentFileName = "", string attachmentLabel = "回放:", string attacmentTip = "雙擊此處回放",
            bool bRemoveField = true, float scale = 1.0f, float shiftx = 0.0f, float shifty = 0.0f, long widge = 0)
        {

            PdfDocument doc = new PdfDocument();
            doc.LoadFromBytes(pdfFile);

            PdfDocument docForm = new PdfDocument();
            docForm.LoadFromBytes(pdfForm);

            PdfFormWidget formWidget = (PdfFormWidget)docForm.Form;
            if (formWidget == null) return pdfFile;
            PdfField field = formWidget.FieldsWidget[fieldName/*"Address"*/];
            var pageForm = field.Page;

            int pageIndex = -1;
            int nPages = docForm.Pages.Count;
            for (int iPage0 = 0; iPage0 < nPages; iPage0++)
            {
                var aPage = docForm.Pages[iPage0];
                if (aPage == pageForm)
                {
                    pageIndex = iPage0;
                    break;
                }
            }

            if (pageIndex < 0) return pdfFile;

            var page = doc.Pages[pageIndex];


            RectangleF rectf = GetPDFFormFieldPosition(pdfForm, fieldName, "");

            //if (bRemoveField) formWidget.FieldsWidget.Remove(field);

            if (bRemoveField)
            {
                PdfFormWidget formWidget1 = (PdfFormWidget)doc.Form;
                if (formWidget1 != null)
                {
                    //PdfField field1 = formWidget.FieldsWidget[fieldName];
                    //formWidget1.FieldsWidget.Remove(field1);

                    try
                    {
                        PdfField field1 = formWidget1.FieldsWidget[fieldName];
                        formWidget1.FieldsWidget.Remove(field1);
                    }
                    catch (Exception e)
                    {

                    }

                }

                formWidget.FieldsWidget.Remove(field);

            }
            //Get a specific page
            // PdfPageBase page = doc.Pages[0];

            //Draw a label on PDF
            String label = /*"Here is the report:";*/attachmentLabel; //"這是報告："; "Here is the report:";
            PdfTrueTypeFont font = new PdfTrueTypeFont(new System.Drawing.Font(/*"Arial"*/"標楷體", 13f, FontStyle.Bold), true);
            //PdfCjkStandardFont font = new PdfCjkStandardFont(PdfCjkFontFamily.MonotypeSungLight, 11f /*fBegin1 / 33f * rectangle.Height*/);
            float x = rectf.Left;//35;
            float y = rectf.Top;//doc.Pages[0].ActualSize.Height - 220;
            page.Canvas.DrawString(label, font, PdfBrushes.Red, x, y);


            //Create a PdfAttachmentAnnotation object based on an external file
            //String filePath = "C:\\Users\\Administrator\\Desktop\\Report.pptx";
            //byte[] data = File.ReadAllBytes(filePath);



            SizeF size = font.MeasureString(label);
            //RectangleF bounds = new RectangleF((float)(x + size.Width + 5), (float)y, 20, 30);

            RectangleF bounds = new RectangleF((float)(x + size.Width + 5 - shiftx), (float)y - shifty, 20 * scale, 30 * scale);
            PdfAttachmentAnnotation annotation = new PdfAttachmentAnnotation(bounds, /*"heart.svg"*/attachmentFileName, data);
            annotation.Color = Color.Purple;
            annotation.Flags = PdfAnnotationFlags.Default; //PdfAnnotationFlags.

            if (widge == 0) annotation.Icon = PdfAttachmentIcon.Paperclip;//PdfAttachmentIcon.Graph;
            else if (widge == 1) annotation.Icon = PdfAttachmentIcon.PushPin;
            else if (widge == 2) annotation.Icon = PdfAttachmentIcon.Paperclip;
            else annotation.Icon = PdfAttachmentIcon.Tag;

            annotation.Text = attacmentTip; // "Click here to open the file";

            //Add the attachment annotation to PDF
            page.AnnotationsWidget.Add(annotation);

            //Save to file
            //doc.SaveToFile("Annotation.pdf");
            //MemoryStream ms = new();
            //doc.SaveToStream(ms);  /*.SaveToFile("DynamicStamp.pdf", FileFormat.PDF);*/
            ////System.Diagnostics.Process.Start("DynamicStamp.pdf");
            //doc.Close();

            //return UseStreamReader(ms);

            using (MemoryStream ms = new())
            {
                doc.SaveToStream(ms);
                doc.Close();
                docForm.Close();
                return UseStreamReader(ms);
            }
        }

        public List<string> GetAttachmentNames(byte[] pdfFile)
        {
            List<string> list = new();
            //Create a PdfDocument object
            PdfDocument doc = new PdfDocument();
            //Load a PDF file that contains attachments
            //doc.LoadFromFile("C:\\Users\\Administrator\\Desktop\\Attachments.pdf");
            doc.LoadFromBytes(pdfFile);

            var pages = doc.Pages;

            for (int i = 0; i < pages.Count; i++)
            {
                var page = pages[i];
                var an = page.Annotations;
                for (int j = 0; j < an.Count; j++)
                {
                    var one = an[j] as PdfAttachmentAnnotationWidget;
                    if (one == null) continue;
                    try
                    {
                        if (one.FileName.EndsWith("jpeg")
                             || one.FileName.EndsWith("txt")
                             || one.FileName.EndsWith("webm"))
                        {
                            list.Add(one.FileName + ":" + i);
                        }
                    }
                    catch (Exception ex)
                    {
                    }
                }
                //var type = one.GetType();
                //var properties = type.GetProperties();
                //int len = 0;
                //foreach (var p in properties)
                //{
                //    string name = p.Name;
                //    object onee = (object)p.GetValue(one);
                //    //len = onee.Length + len + 2;
                //}

                //PdfAttachmentAnnotation annotation = (PdfAttachmentAnnotation)one;
            }

            //Get the attachment collection of the PDF document
            //         PdfAttachmentCollection attachments = doc.Attachments;
            //for (int i = 0; i < attachments.Count; i++)
            //{
            //	list.Add(attachments[i].FileName);
            //}
            doc.Close();
            return list;
        }

        public byte[]? ExtractAttachment(byte[] pdfFile, string fileName)
        {
            //Create a PdfDocument object
            PdfDocument doc = new PdfDocument();

            //Load a PDF file that contains attachments
            //doc.LoadFromFile("C:\\Users\\Administrator\\Desktop\\Attachments.pdf");
            doc.LoadFromBytes(pdfFile);

            var pages = doc.Pages;
            var segs = fileName.Split(":");


            for (int i = 0; i < pages.Count; i++)
            {
                if (i != int.Parse(segs[1])) continue;
                var page = pages[i];
                var an = page.Annotations;
                for (int j = 0; j < an.Count; j++)
                {
                    var one = an[j] as PdfAttachmentAnnotationWidget;
                    if (one == null) continue;
                    try
                    {
                        if (one.FileName.Trim() == segs[0].Trim())
                        {
                            byte[] outByte = Enumerable.Repeat((byte)' ', one.Data.Length).ToArray();
                            Array.Copy(one.Data, 0, outByte, 0, one.Data.Length);

                            doc.Close();

                            return outByte;
                        }
                    }
                    catch (Exception ex)
                    {

                    }
                }

            }



            //         //Get the attachment collection of the PDF document
            //         PdfAttachmentCollection attachments = doc.Attachments;

            ////Specific output folder path
            ////string outputFolder = "C:\\Users\\Administrator\\Desktop\\output\\";

            ////Loop through the collection
            //for (int i = 0; i < attachments.Count; i++)
            //{
            //	if (attachments[i].FileName == fileName)
            //	{
            //		return attachments[i].Data;
            //	}
            //	//Write attachment to a file
            //	//File.WriteAllBytes(outputFolder + attachments[i].FileName, attachments[i].Data);
            //}
            //doc.Close();
            return null;
        }


        public AttachmentAnnotation? ExtractAttachmentFull(byte[] pdfFile, string fileName)
        {
            AttachmentAnnotation attacmentAnnotation = new();

            //Create a PdfDocument object
            PdfDocument doc = new PdfDocument();

            //Load a PDF file that contains attachments
            //doc.LoadFromFile("C:\\Users\\Administrator\\Desktop\\Attachments.pdf");
            doc.LoadFromBytes(pdfFile);

            var pages = doc.Pages;
            var segs = fileName.Split(":");


            for (int i = 0; i < pages.Count; i++)
            {
                if (i != int.Parse(segs[1])) continue;
                var page = pages[i];
                var an = page.Annotations;
                for (int j = 0; j < an.Count; j++)
                {
                    var one = an[j] as PdfAttachmentAnnotationWidget;
                    if (one == null) continue;
                    try
                    {
                        if (one.FileName.Trim() == segs[0].Trim())
                        {
                            byte[] outByte = Enumerable.Repeat((byte)' ', one.Data.Length).ToArray();
                            Array.Copy(one.Data, 0, outByte, 0, one.Data.Length);

                            var encoded = Convert.ToBase64String(outByte); // convert to radix 64
                            string encodedDataURL = "";
                            if (segs[0].Trim().EndsWith("jpeg"))
                                encodedDataURL = "data:image/jpeg;base64," + encoded;
                            if (segs[0].Trim().EndsWith("txt"))
                                encodedDataURL = "data:application/json;base64," + encoded;
                            if (segs[0].Trim().EndsWith("webm"))
                                encodedDataURL = "data:video/webm;base64," + encoded;

                            attacmentAnnotation.DataURL = encodedDataURL;
                            attacmentAnnotation.PageIndex = i;
                            attacmentAnnotation.FileName = segs[0];
                            attacmentAnnotation.Text = one.Text;
                            attacmentAnnotation.Bounds = one.Bounds;
                            attacmentAnnotation.Location = one.Location;

                            doc.Close();

                            return attacmentAnnotation;
                        }
                    }
                    catch (Exception ex)
                    {

                    }
                }

            }



            //         //Get the attachment collection of the PDF document
            //         PdfAttachmentCollection attachments = doc.Attachments;

            ////Specific output folder path
            ////string outputFolder = "C:\\Users\\Administrator\\Desktop\\output\\";

            ////Loop through the collection
            //for (int i = 0; i < attachments.Count; i++)
            //{
            //	if (attachments[i].FileName == fileName)
            //	{
            //		return attachments[i].Data;
            //	}
            //	//Write attachment to a file
            //	//File.WriteAllBytes(outputFolder + attachments[i].FileName, attachments[i].Data);
            //}
            //doc.Close();
            return null;
        }


        /// <summary>
        /// Merge bultiple pdf byte array into a single pdf byte array
        /// </summary>
        /// <param name="pdfFiles">Each byte array is a binary represen%tation of a pdf file</param>
        /// <returns></returns>
        public byte[]? MerggePDF(List<byte[]> pdfFiles)
        {
            List<MemoryStream> mmList = new();
            foreach (var one in pdfFiles)
            {
                MemoryStream astream = new MemoryStream(one);
                mmList.Add(astream);
            }
            var outDoc = PdfDocument.MergeFiles(mmList.ToArray());

            //MemoryStream ms = new();
            //outDoc.Save(ms);
            ////System.Diagnostics.Process.Start("DynamicStamp.pdf");
            //outDoc.Close();
            //return UseStreamReader(ms);

            using (MemoryStream ms = new())
            {
                outDoc.Save(ms);
                outDoc.Close();
                return UseStreamReader(ms);
            }

        }

        public byte[]? MakeReadonly(byte[] pdfFile, string strPermissionPassword = "REDACTED_CONFIGURE_LOCALLY")
        {
            // Load the PDF document
            PdfDocument doc = new PdfDocument();

            doc.LoadFromBytes(pdfFile);

            //doc.Security.Encrypt("", "123", PdfPermissionsFlags.FillFields | PdfPermissionsFlags.EditContent, PdfEncryptionKeySize.Key128Bit);
            doc.Security.Encrypt("", strPermissionPassword, PdfPermissionsFlags.None, PdfEncryptionKeySize.Key128Bit);

            // Set the document permissions
            //doc.Permissions.Flags = PdfPermissionsFlags.Print | PdfPermissionsFlags.FullQualityPrint;
            //doc.Permissions.AddDocumentPermission(PdfDocumentPermission.ReadOnly);

            // Set the document to read-only
            //doc.DocumentInformation. = true;

            //// Set the document permissions
            //doc.Permissions.Print = false;

            //MemoryStream ms = new();
            //doc.SaveToStream(ms);  /*.SaveToFile("DynamicStamp.pdf", FileFormat.PDF);*/
            ////System.Diagnostics.Process.Start("DynamicStamp.pdf");
            //doc.Close();

            //return UseStreamReader(ms);

            using (MemoryStream ms = new())
            {
                doc.SaveToStream(ms);
                doc.Close();
                return UseStreamReader(ms);
            }
        }

        public byte[]? MakeEncrypted(byte[] pdfFile, string strPassword = "REDACTED_CONFIGURE_LOCALLY", string strPermissionPassword = "REDACTED_CONFIGURE_LOCALLY")
        {
            // Load the PDF document
            PdfDocument doc = new PdfDocument();

            doc.LoadFromBytes(pdfFile);

            //doc.Security.Encrypt("", "123", PdfPermissionsFlags.FillFields | PdfPermissionsFlags.EditContent, PdfEncryptionKeySize.Key128Bit);
            doc.Security.Encrypt(strPassword, strPermissionPassword, PdfPermissionsFlags.None, PdfEncryptionKeySize.Key128Bit);

            // Set the document permissions
            //doc.Permissions.Flags = PdfPermissionsFlags.Print | PdfPermissionsFlags.FullQualityPrint;
            //doc.Permissions.AddDocumentPermission(PdfDocumentPermission.ReadOnly);

            // Set the document to read-only
            //doc.DocumentInformation. = true;

            //// Set the document permissions
            //doc.Permissions.Print = false;

            //MemoryStream ms = new();
            //doc.SaveToStream(ms);  /*.SaveToFile("DynamicStamp.pdf", FileFormat.PDF);*/
            ////System.Diagnostics.Process.Start("DynamicStamp.pdf");
            //doc.Close();

            //return UseStreamReader(ms);

            using (MemoryStream ms = new())
            {
                doc.SaveToStream(ms);
                doc.Close();
                return UseStreamReader(ms);
            }
        }
        #region layer
        public byte[] AddLayerWatermark(byte[] pdfFile, float fontHeightH = 48, string watermarkText = "CONFIDENTIAL")
        {
            PdfDocument doc = new PdfDocument();
            doc.LoadFromBytes(pdfFile);
            AddLayerWatermark(doc, fontHeightH, watermarkText);
            using (MemoryStream ms = new())
            {
                doc.SaveToStream(ms);
                doc.Close();
                return UseStreamReader(ms);
            }
        }
        public void AddLayerWatermark(PdfDocument doc, float fontHeightH = 48, string watermarkText = "CONFIDENTIAL")
        {
            //Create a layer named "Watermark"
            PdfLayer layer = doc.Layers.AddLayer("Watermark");

            //Create a font
            // PdfTrueTypeFont font = new PdfTrueTypeFont(new Font("Arial", 48), true);
            PdfTrueTypeFont font = new PdfTrueTypeFont(new System.Drawing.Font("新細明體", 48/*fontHeightH*/), true);


            //Specify the watermark text
            //string watermarkText = "CONFIDENTIAL";

            //Get text size
            SizeF fontSize = font.MeasureString(watermarkText);

            //Calculate two offsets
            float offset1 = (float)(fontSize.Width * System.Math.Sqrt(2) / 4);
            float offset2 = (float)(fontSize.Height * System.Math.Sqrt(2) / 4);

            //Get page count
            int pageCount = doc.Pages.Count;

            //Declare two variables
            PdfPageBase page;
            PdfCanvas canvas;

            //Loop through the pages
            for (int i = 0; (i < pageCount); i++)
            {
                page = doc.Pages[i];

                //Create a canvas from layer
                canvas = layer.CreateGraphics(page.Canvas);
                canvas.TranslateTransform(page.Canvas.Size.Width / 2 - offset1 - offset2, page.Canvas.Size.Height / 2 + offset1 - offset2);
                canvas.SetTransparency(0.4f);
                canvas.RotateTransform(-45);

                //Draw sting on the canvas of layer
                canvas.DrawString(watermarkText, font, PdfBrushes.DarkBlue, 0, 0);
            }
        }


        private void AddLayerHeader(PdfDocument doc)
        {
            // Create a layer named "Header"
            PdfLayer layer = doc.Layers.AddLayer("Header");

            //Get page size
            SizeF size = doc.Pages[0].Size;

            //Specify the initial values of X and y
            float x = 90;
            float y = 40;

            //Get page count
            int pageCount = doc.Pages.Count;

            //Declare two variables
            PdfPageBase page;
            PdfCanvas canvas;

            //Loop through the pages
            for (int i = 0; (i < pageCount); i++)
            {
                //Draw an image on the layer
                PdfImage pdfImage = PdfImage.FromFile(@"C:\Users\Administrator\Desktop\img.jpg");
                float width = pdfImage.Width;
                float height = pdfImage.Height;
                page = doc.Pages[i];
                canvas = layer.CreateGraphics(page.Canvas);
                canvas.DrawImage(pdfImage, x, y, width, height);

                //Draw a line on the layer
                PdfPen pen = new PdfPen(PdfBrushes.DarkGray, 2);
                canvas.DrawLine(pen, x, (y + (height + 5)), (size.Width - x), (y + (height + 2)));
            }
        }
        #endregion layer

        #region dynamic filling related
        public byte[]? BlankRect(byte[] pdfFile, int nPage, RectangleF rectangle)
        {
            // Load the PDF document
            PdfDocument doc = new PdfDocument();
            doc.LoadFromBytes(pdfFile);

            //doc.Form.IsFlatten = true;
            PdfPageBase page = doc.Pages[nPage];

            // 創建畫布
            PdfCanvas canvas = page.Canvas;
            // 創建筆刷
            PdfSolidBrush brush = new PdfSolidBrush(new PdfRGBColor(Color.White));

            // 指定區域畫上
            RectangleF rect = rectangle;
            //在指定區域內畫上白色區塊
            canvas.DrawRectangle(brush, rect.X, rect.Y, rect.Width, rect.Height);
            MemoryStream ms = new();
            doc.SaveToStream(ms);  /*.SaveToFile("DynamicStamp.pdf", FileFormat.PDF);*/
            //System.Diagnostics.Process.Start("DynamicStamp.pdf");
            doc.Close();

            byte[] pdfFileOut = UseStreamReader(ms);

            return RemoveRectEx(pdfFileOut, nPage, rectangle);

        }
        public PdfDocument? BlankRect(PdfDocument? doc, int? nPage, RectangleF? rectangle)
        {
            PdfPageBase page = doc.Pages[nPage ?? 0];

            // 創建畫布
            PdfCanvas canvas = page.Canvas;
            // 創建筆刷
            PdfSolidBrush brush = new PdfSolidBrush(new PdfRGBColor(Color.White));

            // 指定區域畫上
            RectangleF rect = rectangle ?? new();
            //在指定區域內畫上白色區塊
            canvas.DrawRectangle(brush, rect.X, rect.Y, rect.Width, rect.Height);
            return RemoveRectEx(doc, nPage, rectangle);

        }
        /// <summary>
        /// rectangle, left top is 0.0 left bottom 0, 512 say
        /// </summary>
        /// <param name="pdfFile"></param>
        /// <param name="nPage"></param>
        /// <param name="rectangle"></param>
        /// <returns></returns>
        public byte[]? CollapseRect(byte[] pdfFile, int nPage, RectangleF rectangle)
        {
            // Load the PDF document
            PdfDocument doc = new PdfDocument();
            doc.LoadFromBytes(pdfFile);

            // 獲取原稿頁面
            doc.Form.IsFlatten = true;
            PdfPageBase page = doc.Pages[nPage];

            var pageWidth = page.Canvas.ClientSize.Width;
            var pageHeight = page.Canvas.ClientSize.Height;
            // 獲取畫筆
            SizeF size = new();
            SizeF size2 = new();

            // 抓出想要的區域大小A (寬: 595.0pt, 高: 842.0pt)
            //size.setSize(595, 200);
            size.Width = pageWidth;// 595;
            size.Height = rectangle.Top; // 200
            float x = 0;
            float y = 0;

            // 抓出想要的區域大小B (寬: 595.0pt, 高: 842.0pt)
            //size2.setSize(595, 342);
            size2.Width = pageWidth;// 595;
            size2.Height = pageHeight - (rectangle.Y + rectangle.Height);
            float x2 = 0;
            float y2 = -(rectangle.Y + rectangle.Height);  // page ccor 200 + 300

            // 建立新PDF
            PdfDocument newPdf = new PdfDocument();
            PdfDocument newPdf2 = new PdfDocument();

            // 根據自定義的尺寸添加頁面到新檔案
            PdfPageBase newPage = newPdf.Pages.Add(size, new PdfMargins(0));
            PdfPageBase newPage2 = newPdf2.Pages.Add(size2, new PdfMargins(0));

            //將於檔案頁面添加到新頁面
            //PdfPageBase.createTemplate().draw(newPage.getCanvas(), x, y);
            //PdfPageBase.createTemplate().draw(newPage2.getCanvas(), x2, y2);
            PdfTemplate template0 = page.CreateTemplate();  // page coor
            template0.Draw(newPage.Canvas, x, y);
            template0.Draw(newPage2.Canvas, x2, y2);
            //====上面是擷取區域用的=====
            //===下面是合併兩個新擷取區域====
            //PdfDocument pdf1 = new PdfDocument();

            //PdfTemplate template = newPdf.getPages().get(0).createTemplate();
            //PdfTemplate template2 = newPdf2.getPages().get(0).createTemplate();
            PdfTemplate template = newPdf.Pages[0].CreateTemplate();
            PdfTemplate template2 = newPdf2.Pages[0].CreateTemplate();

            //設定拼接後的PDF大小跟原始黨一樣大
            //Dimension2D originalSize = new Dimension();
            //PdfPageBase originalPage = pdf.getPages().get(0);
            //originalSize.setSize(originalPage.getSize().getWidth(), originalPage.getSize().getHeight());
            // PdfPageBase page = pdf1.getPages().add(originalSize, new PdfMargins(0));

            //SizeF originalSize = new();
            //PdfPageBase originalPage = doc.Pages[nPage]; // pdf.getPages().get(0);
            //originalSize.Width = originalPage.Size.Width;
            //originalSize.Height = originalPage.Size.Height;
            //PdfPageBase page1 = pdf1.Pages.Add(originalSize, new PdfMargins(0));

            // vertical pending
            PdfSolidBrush brush = new PdfSolidBrush(new PdfRGBColor(Color.White));
            //在指定區域內畫上白色區塊
            page.Canvas.DrawRectangle(brush, 0, template.Height, size.Width/* = 595*/, page.Size.Height - 1 - (template.Height));


            // 設置透明度跟重疊樣式
            //page.Canvas.SetTransparency(1f, 1f, PdfBlendMode.Normal);

            // 把第一個PDF的内容畫到新頁面的指定位置
            //page.getCanvas().drawTemplate(template, new Point2D.Float(0, 0));
            //page.Canvas.DrawTemplate(template, new PointF(0, page.Size.Height - 1));

            // 把第二個PDF的内容畫到新頁面的指定位置，假設放置在第一個PDF内容的下方
            page.Canvas.DrawTemplate(template2, new PointF(0, /*page.Size.Height - 1 - */template.Height));
            //page.getCanvas().drawTemplate(template2, new Point2D.Float(0, template.getHeight() + 10));



            // 指定區域畫上
            //RectangleF rect = rectangle;
            ////在指定區域內畫上白色區塊
            //page.Canvas.DrawRectangle(brush, 0, template.Height + template2.Height, size.Width/* = 595*/, page.Size.Height - 1 - (template.Height + template2.Height));

            using (MemoryStream ms = new())
            {
                doc.SaveToStream(ms);  /*.SaveToFile("DynamicStamp.pdf", FileFormat.PDF);*/
                //System.Diagnostics.Process.Start("DynamicStamp.pdf");

                doc.Close();
                newPdf.Close();
                newPdf2.Close();
                byte[] pdfFileOut = UseStreamReader(ms);
                return pdfFileOut; // CollapseRectEx(pdfFileOut, nPage, rectangle);
            }
            //return UseStreamReader(ms);
        }
        public PdfDocument CollapseRect(PdfDocument? doc, int? nPage, RectangleF? rectangle)
        {
            // Load the PDF document
            //PdfDocument doc = new PdfDocument();
            //doc.LoadFromBytes(pdfFile);

            // 獲取原稿頁面
            doc.Form.IsFlatten = true;
            PdfPageBase page = doc.Pages[nPage ?? 0];

            var pageWidth = page.Canvas.ClientSize.Width;
            var pageHeight = page.Canvas.ClientSize.Height;
            // 獲取畫筆
            SizeF size = new();
            SizeF size2 = new();

            RectangleF rect = rectangle ?? new RectangleF();

            // 抓出想要的區域大小A (寬: 595.0pt, 高: 842.0pt)
            //size.setSize(595, 200);
            size.Width = pageWidth;// 595;
            size.Height = rect.Top; // 200
            float x = 0;
            float y = 0;

            // 抓出想要的區域大小B (寬: 595.0pt, 高: 842.0pt)
            //size2.setSize(595, 342);
            size2.Width = pageWidth;// 595;
            size2.Height = pageHeight - (rect.Y + rect.Height);
            float x2 = 0;
            float y2 = -(rect.Y + rect.Height);  // page ccor 200 + 300

            // 建立新PDF
            PdfDocument newPdf = new PdfDocument();
            PdfDocument newPdf2 = new PdfDocument();

            // 根據自定義的尺寸添加頁面到新檔案
            PdfPageBase newPage = newPdf.Pages.Add(size, new PdfMargins(0));
            PdfPageBase newPage2 = newPdf2.Pages.Add(size2, new PdfMargins(0));

            //將於檔案頁面添加到新頁面
            //PdfPageBase.createTemplate().draw(newPage.getCanvas(), x, y);
            //PdfPageBase.createTemplate().draw(newPage2.getCanvas(), x2, y2);
            PdfTemplate template0 = page.CreateTemplate();  // page coor
            template0.Draw(newPage.Canvas, x, y);
            template0.Draw(newPage2.Canvas, x2, y2);
            //====上面是擷取區域用的=====
            //===下面是合併兩個新擷取區域====
            //PdfDocument pdf1 = new PdfDocument();

            //PdfTemplate template = newPdf.getPages().get(0).createTemplate();
            //PdfTemplate template2 = newPdf2.getPages().get(0).createTemplate();
            PdfTemplate template = newPdf.Pages[0].CreateTemplate();
            PdfTemplate template2 = newPdf2.Pages[0].CreateTemplate();

            //設定拼接後的PDF大小跟原始黨一樣大
            //Dimension2D originalSize = new Dimension();
            //PdfPageBase originalPage = pdf.getPages().get(0);
            //originalSize.setSize(originalPage.getSize().getWidth(), originalPage.getSize().getHeight());
            // PdfPageBase page = pdf1.getPages().add(originalSize, new PdfMargins(0));

            //SizeF originalSize = new();
            //PdfPageBase originalPage = doc.Pages[nPage]; // pdf.getPages().get(0);
            //originalSize.Width = originalPage.Size.Width;
            //originalSize.Height = originalPage.Size.Height;
            //PdfPageBase page1 = pdf1.Pages.Add(originalSize, new PdfMargins(0));

            // vertical pending
            PdfSolidBrush brush = new PdfSolidBrush(new PdfRGBColor(Color.White));
            //在指定區域內畫上白色區塊
            page.Canvas.DrawRectangle(brush, 0, template.Height, size.Width/* = 595*/, page.Size.Height - 1 - (template.Height));


            // 設置透明度跟重疊樣式
            //page.Canvas.SetTransparency(1f, 1f, PdfBlendMode.Normal);

            // 把第一個PDF的内容畫到新頁面的指定位置
            //page.getCanvas().drawTemplate(template, new Point2D.Float(0, 0));
            //page.Canvas.DrawTemplate(template, new PointF(0, page.Size.Height - 1));

            // 把第二個PDF的内容畫到新頁面的指定位置，假設放置在第一個PDF内容的下方
            page.Canvas.DrawTemplate(template2, new PointF(0, /*page.Size.Height - 1 - */template.Height));
            //page.getCanvas().drawTemplate(template2, new Point2D.Float(0, template.getHeight() + 10));

            return doc;

            // 指定區域畫上
            //RectangleF rect = rectangle;
            ////在指定區域內畫上白色區塊
            //page.Canvas.DrawRectangle(brush, 0, template.Height + template2.Height, size.Width/* = 595*/, page.Size.Height - 1 - (template.Height + template2.Height));

            //MemoryStream ms = new();
            //doc.SaveToStream(ms);  /*.SaveToFile("DynamicStamp.pdf", FileFormat.PDF);*/
            ////System.Diagnostics.Process.Start("DynamicStamp.pdf");

            //doc.Close();
            //newPdf.Close();
            //newPdf2.Close();
            //byte[] pdfFileOut = UseStreamReader(ms);
            //return pdfFileOut; // CollapseRectEx(pdfFileOut, nPage, rectangle);

            //return UseStreamReader(ms);
        }
        public byte[]? RemoveRectExOneField(byte[] pdfFile, int nPage, PdfField field, RectangleF rectangle)
        {
            // Load the PDF document
            PdfDocument doc = new PdfDocument();
            doc.LoadFromBytes(pdfFile);

            PdfFormWidget form = doc.Form as PdfFormWidget;

            bool In = IsFieldInPageIndex(doc, nPage, field);
            if (In)
            {
                var type = field.GetType();
                var name = type.Name;
                var property = type.GetProperty("Bounds");
                var v = (RectangleF)property.GetValue(field);    //.GetValue();
                if (v.Top <= rectangle.Top && v.Top >= rectangle.Bottom)
                {
                    // remove
                    form.FieldsWidget.Remove(field);
                }
            }
            MemoryStream ms = new();
            doc.SaveToStream(ms);
            doc.Close();
            return UseStreamReader(ms);
        }
        public byte[]? RemoveRectExOneFieldName(byte[] pdfFile, int nPage, string? fieldName, RectangleF rectangle)
        {
            if (fieldName == null) return pdfFile;
            // Load the PDF document
            PdfDocument doc = new PdfDocument();
            doc.LoadFromBytes(pdfFile);

            PdfFormWidget form = doc.Form as PdfFormWidget;
            var field = form.FieldsWidget[fieldName] as PdfField;
            if (field != null) { return pdfFile; }
            else
            {
                return RemoveRectExOneField(pdfFile, nPage, field, rectangle);

            }
        }
        public PdfDocument? RemoveRectExOneField(PdfDocument? doc, int? nPage, PdfField? field, RectangleF? rectangle)
        {
            // Load the PDF document
            //PdfDocument doc = new PdfDocument();
            //doc.LoadFromBytes(pdfFile);

            PdfFormWidget form = doc.Form as PdfFormWidget;

            bool In = IsFieldInPageIndex(doc, nPage, field);
            if (In)
            {
                var type = field.GetType();
                var name = type.Name;
                var property = type.GetProperty("Bounds");
                RectangleF rect = rectangle ?? new();
                var v = (RectangleF)property.GetValue(field);    //.GetValue();
                if (v.Top <= rect.Top && v.Top >= rect.Bottom)
                {
                    // remove
                    form.FieldsWidget.Remove(field);
                }
            }
            return doc;

        }
        public PdfDocument? RemoveRectExOneFieldName(PdfDocument? doc, int? nPage, string? fieldName, RectangleF rectangle)
        {
            if (fieldName == null) return doc;
            // Load the PDF document
            //PdfDocument doc = new PdfDocument();
            //doc.LoadFromBytes(pdfFile);

            PdfFormWidget form = doc.Form as PdfFormWidget;
            var field = form.FieldsWidget[fieldName] as PdfField;
            if (field != null) { return doc; }
            else
            {
                return RemoveRectExOneField(doc, nPage, field, rectangle);
            }
        }

        public byte[]? RemoveRectEx(byte[] pdfFile, int nPage, RectangleF rectangle)
        {
            byte[] pdfFileClone = pdfFile.ToArray();
            // Load the PDF document
            PdfDocument doc = new PdfDocument();
            doc.LoadFromBytes(pdfFile);

            PdfFormWidget form = doc.Form as PdfFormWidget;

            for (int i = 0; i < form.FieldsWidget.List.Count; i++)
            {
                PdfField field = form.FieldsWidget.List[i] as PdfField;
                if (field.Name != null)
                    pdfFileClone = RemoveRectExOneFieldName(pdfFileClone, nPage, field.Name, rectangle);
            }
            return pdfFileClone;
            //        using (MemoryStream ms = new())
            //        {
            //            doc.SaveToStream(ms);
            //doc.Close();
            //return UseStreamReader(ms);
            //        }
        }
        public PdfDocument? RemoveRectEx(PdfDocument? doc, int? nPage, RectangleF? rectangle)
        {
            PdfFormWidget form = doc.Form as PdfFormWidget;

            for (int i = 0; i < form.FieldsWidget.List.Count; i++)
            {
                PdfField field = form.FieldsWidget.List[i] as PdfField;
                if (field.Name != null)
                    doc = RemoveRectExOneFieldName(doc, nPage, field.Name, rectangle ?? new());
            }
            return doc;
        }

        public byte[]? CollapseRectExOneFieldName(byte[] pdfFile, int nPage, string? fieldName, RectangleF rectangle)
        {
            if (fieldName == null) return pdfFile;
            // Load the PDF document
            PdfDocument doc = new PdfDocument();
            doc.LoadFromBytes(pdfFile);

            PdfFormWidget form = doc.Form as PdfFormWidget;
            var field = form.FieldsWidget[fieldName] as PdfField;
            if (field != null) { return pdfFile; }
            else
            {
                return CollapseRectExOneField(pdfFile, nPage, field, rectangle);

            }
        }
        public byte[]? CollapseRectExOneField(byte[] pdfFile, int nPage, PdfField field, RectangleF rectangle)
        {
            // Load the PDF document
            PdfDocument doc = new PdfDocument();
            doc.LoadFromBytes(pdfFile);

            PdfFormWidget form = doc.Form as PdfFormWidget;

            bool In = IsFieldInPageIndex(doc, nPage, field);
            if (In)
            {
                var type = field.GetType();
                var name = type.Name;
                var property = type.GetProperty("Bounds");
                var v = (RectangleF)property.GetValue(field);    //.GetValue();
                if (v.Top <= rectangle.Top && v.Top >= rectangle.Bottom)
                {
                    // remove
                    form.FieldsWidget.Remove(field);
                }
                else if (v.Top < rectangle.Bottom)
                {
                    RectangleF newRect = rectangle;
                    newRect.X = rectangle.Top + rectangle.Height;
                    property.SetValue(field, newRect);
                }
            }
            MemoryStream ms = new();
            doc.SaveToStream(ms);
            doc.Close();
            return UseStreamReader(ms);
        }
        public byte[]? CollapseRectEx(byte[] pdfFile, int nPage, RectangleF rectangle)
        {
            byte[] pdfFileClone = pdfFile.ToArray();
            // Load the PDF document
            PdfDocument doc = new PdfDocument();
            doc.LoadFromBytes(pdfFile);

            PdfFormWidget form = doc.Form as PdfFormWidget;

            for (int i = 0; i < form.FieldsWidget.List.Count; i++)
            {
                PdfField field = form.FieldsWidget.List[i] as PdfField;
                if (field.Name != null)
                    pdfFileClone = CollapseRectExOneFieldName(pdfFileClone, nPage, field.Name, rectangle);
            }
            MemoryStream ms = new();
            doc.SaveToStream(ms);
            doc.Close();
            return UseStreamReader(ms);
        }

        public byte[]? DynamicProc(byte[] pdfFile)
        {
            byte[] pdfFileClone = pdfFile.ToArray();
            PdfDocument docClone = new PdfDocument();
            docClone.LoadFromBytes(pdfFile);

            PdfDocument doc = new PdfDocument();
            //doc.LoadFromFile(@"..\..\FormField.pdf");
            doc.LoadFromBytes(pdfFile);

            PdfFormWidget form = doc.Form as PdfFormWidget;

            if (form == null) return pdfFile;

            byte[] pdfFileWork = pdfFile;
            //byte[] pdfFileWorkFields = pdfFile;

            for (int i = 0; i < form.FieldsWidget.List.Count; i++)
            {
                PdfField field = form.FieldsWidget.List[i] as PdfField;
                if (!IsField(pdfFileWork, field.Name)) continue;

                int pageIndex = GetFieldPageIndex(doc, field);

                if (pageIndex < 0) continue; ;
                string js = "";
                if (field is PdfTextBoxFieldWidget)
                {
                    PdfTextBoxFieldWidget textbox = field as PdfTextBoxFieldWidget;

                    PdfJavaScriptAction jsa = textbox.Actions.Calculate;
                    if (jsa != null) js = jsa.Script;
                }
                if (field is PdfCheckBoxWidgetFieldWidget)
                {
                    PdfCheckBoxWidgetFieldWidget checkbox = field as PdfCheckBoxWidgetFieldWidget;

                    PdfJavaScriptAction jsa = checkbox.Actions.Calculate;
                    if (jsa != null) js = jsa.Script;
                }
                if (js != "")
                {
                    //var matchGroups = Regex.Match(dataUrl, @"^data:((?<type>[\w\/]+))?;base64,(?<data>.+)$").Groups;
                    //
                    int index0 = js.IndexOf("||");
                    int index1 = js.IndexOf("||", index0);
                    string src = js.Substring(0, index0);  // M,f1,f2,f3,
                    string exp = js.Substring(index0 + 2, index1);  //for(x1,x2,x3)
                    string target = js.Substring(index1 + 2);

                    string[] strList = src.Split(",");
                    Dictionary<string, object> dic = new();
                    //byte[] pdfFileWork = pdfFile;

                    string x = "x";
                    for (int item = 1; item < strList.Length; item++)
                    {
                        string y = x + item;

                        string Value = GetFieldValue(form, strList[item]);
                        object obj = Value;
                        dic.Add(y, obj);
                    }

                    object obj1 = FEELBase.evaluateExpression(exp, dic);
                    string strAct = obj1?.ToString() ?? "Default value";

                    RectangleF boundFileWork = (RectangleF)GetFieldBound(pdfFileWork, field.Name);
                    //RectangleF boundFileWork = (RectangleF)GetFieldBound(pdfFileWorkFields, strList[item]);

                    if (strAct == "1")
                    {
                        pdfFileWork = BlankRect(pdfFileWork, pageIndex, boundFileWork);

                    }
                    if (strAct == "2")
                    {
                        //pdfFileWorkFields = CollapseRectEx(pdfFileWorkFields, pageIndex, boundFileWork);
                        pdfFileWork = CollapseRect(pdfFileWork, pageIndex, boundFileWork);
                        // need to move up all the fields below#pragma warning disable CS8629
                    }

                }
            }
            return pdfFileWork;
        }

        public PdfDocument? DynamicProc(PdfDocument doc)
        {
            PdfDocument docDest = doc.Clone() as PdfDocument;
            PdfFormWidget form = doc.Form as PdfFormWidget;

            if (form == null) return docDest;
            for (int i = 0; i < form.FieldsWidget.List.Count; i++)
            {
                PdfField field = form.FieldsWidget.List[i] as PdfField;
                if (!IsField(docDest, field.Name)) continue;
                int pageIndex = GetFieldPageIndex(doc, field);
                if (pageIndex < 0) continue; ;
                PdfField fieldTarget = GetFieldByName(docDest, field.Name);
                docDest = ProcessJSOfField(docDest, fieldTarget);
            }
            return docDest;
        }
        public bool IsField(byte[] pdfFile, string fieldName)
        {
            PdfDocument doc = new PdfDocument();
            doc.LoadFromBytes(pdfFile);

            PdfFormWidget formWidget = doc.Form as PdfFormWidget;
            var field = formWidget.FieldsWidget[fieldName] as PdfField;
            return field != null;
        }
        public bool IsField(PdfDocument doc, string fieldName)
        {
            //PdfDocument doc = new PdfDocument();
            //doc.LoadFromBytes(pdfFile);

            PdfFormWidget formWidget = doc.Form as PdfFormWidget;
            var field = formWidget.FieldsWidget[fieldName] as PdfField;
            return field != null;
        }
        public string GetFieldValue(byte[] pdfFile, string fieldName)
        {
            PdfDocument doc = new PdfDocument();
            //doc.LoadFromFile(@"..\..\FormField.pdf");
            doc.LoadFromBytes(pdfFile);

            PdfFormWidget formWidget = doc.Form as PdfFormWidget;

            var field = formWidget.FieldsWidget[fieldName] as PdfField;

            if (field is PdfTextBoxFieldWidget)
            {
                PdfTextBoxFieldWidget textbox = field as PdfTextBoxFieldWidget;
                String text = textbox.Text;
                return text;
            }
            else if (field is PdfCheckBoxWidgetFieldWidget)
            {
                PdfCheckBoxWidgetFieldWidget checkBoxField = field as PdfCheckBoxWidgetFieldWidget;
                if (checkBoxField.Checked = true) return "1";
                else return "0";
            }
            else return "";
        }

        public string GetFieldValue(PdfDocument doc, string fieldName)
        {
            //PdfDocument doc = new PdfDocument();
            //doc.LoadFromFile(@"..\..\FormField.pdf");
            //doc.LoadFromBytes(pdfFile);

            PdfFormWidget formWidget = doc.Form as PdfFormWidget;

            var field = formWidget.FieldsWidget[fieldName] as PdfField;

            if (field is PdfTextBoxFieldWidget)
            {
                PdfTextBoxFieldWidget textbox = field as PdfTextBoxFieldWidget;
                String text = textbox.Text;
                return text;
            }
            else if (field is PdfCheckBoxWidgetFieldWidget)
            {
                PdfCheckBoxWidgetFieldWidget checkBoxField = field as PdfCheckBoxWidgetFieldWidget;
                if (checkBoxField.Checked = true) return "1";
                else return "0";
            }
            else return "";
        }
        public string GetFieldValue(PdfFormWidget formWidget, string fieldName)
        {
            var field = formWidget.FieldsWidget[fieldName] as PdfField;

            if (field is PdfTextBoxFieldWidget)
            {
                PdfTextBoxFieldWidget textbox = field as PdfTextBoxFieldWidget;
                String text = textbox.Text;
                return text;
            }
            else if (field is PdfCheckBoxWidgetFieldWidget)
            {
                PdfCheckBoxWidgetFieldWidget checkBoxField = field as PdfCheckBoxWidgetFieldWidget;
                if (checkBoxField.Checked = true) return "1";
                else return "0";
            }
            else return "";
        }
        public PdfField GetFieldByName(PdfDocument doc, string fieldName)
        {
            //PdfDocument doc = new PdfDocument();
            //doc.LoadFromFile(@"..\..\FormField.pdf");
            //doc.LoadFromBytes(pdfFile);

            PdfFormWidget formWidget = doc.Form as PdfFormWidget;
            var field = formWidget.FieldsWidget[fieldName] as PdfField;
            return field;

        }
        public byte[]? CopyFieldsFromPDF(byte[] pdfFile, byte[] pdfFileFields)
        {
            PdfDocument doc = new PdfDocument();
            //doc.LoadFromFile(@"..\..\FormField.pdf");
            doc.LoadFromBytes(pdfFile);


            PdfDocument docFields = new PdfDocument();
            //doc.LoadFromFile(@"..\..\FormField.pdf");
            docFields.LoadFromBytes(pdfFileFields);

            PdfFormWidget formWidget = docFields.Form as PdfFormWidget;

            for (int i = 0; i < formWidget.FieldsWidget.List.Count; i++)
            {
                var formAnnotation = formWidget.FieldsWidget.List[i] as PdfAnnotation;

                var formField = formWidget.FieldsWidget.List[i] as PdfField;
                int nPage = GetFieldPageIndex(docFields, formField);

                PdfPageBase pageObject = doc.Pages[nPage];

                // Add the form field to the page object
                pageObject.AnnotationsWidget.Add((PdfAnnotation)formAnnotation);

                //doc.Form.Fields.Add(field);
            }

            MemoryStream ms = new();
            doc.SaveToStream(ms);
            doc.Close();
            return UseStreamReader(ms);
        }
        public RectangleF? GetFieldBound(byte[] pdfFile, string fieldName)
        {
            PdfDocument doc = new PdfDocument();
            //doc.LoadFromFile(@"..\..\FormField.pdf");
            doc.LoadFromBytes(pdfFile);

            PdfFormWidget formWidget = doc.Form as PdfFormWidget;

            var field = formWidget.FieldsWidget[fieldName] as PdfField;
            if (field is PdfTextBoxFieldWidget)
            {
                PdfTextBoxFieldWidget textbox = field as PdfTextBoxFieldWidget;
                return textbox.Bounds;

            }
            else if (field is PdfCheckBoxWidgetFieldWidget)
            {
                PdfCheckBoxWidgetFieldWidget checkBoxField = field as PdfCheckBoxWidgetFieldWidget;
                return checkBoxField.Bounds;
            }
            else return null;
        }

        public RectangleF? GetFieldBound(PdfDocument doc, string fieldName)
        {
            //PdfDocument doc = new PdfDocument();
            ////doc.LoadFromFile(@"..\..\FormField.pdf");
            //doc.LoadFromBytes(pdfFile);

            PdfFormWidget formWidget = doc.Form as PdfFormWidget;

            var field = formWidget.FieldsWidget[fieldName] as PdfField;
            if (field is PdfTextBoxFieldWidget)
            {
                PdfTextBoxFieldWidget textbox = field as PdfTextBoxFieldWidget;
                return textbox.Bounds;

            }
            else if (field is PdfCheckBoxWidgetFieldWidget)
            {
                PdfCheckBoxWidgetFieldWidget checkBoxField = field as PdfCheckBoxWidgetFieldWidget;
                return checkBoxField.Bounds;
            }
            else return null;
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="field"></param>
        /// <returns></returns>
        public PdfDocument? ProcessJSOfField(PdfDocument doc, PdfField field)
        {
            __jsDataModel = new();

            __jsDataModel.__doc = doc;
            __jsDataModel.__field = field;
            //byte[] pdfFileWork = pdfFile;

            int pageIndex = GetFieldPageIndex(doc, field);
            __jsDataModel.__pageIndex = pageIndex;

            if (pageIndex < 0) return null;
            string js = "";
            if (field is PdfTextBoxFieldWidget)
            {
                PdfTextBoxFieldWidget textbox = field as PdfTextBoxFieldWidget;

                PdfJavaScriptAction jsa = textbox.Actions.Calculate;
                if (jsa != null) js = jsa.Script;
            }
            if (field is PdfCheckBoxWidgetFieldWidget)
            {
                PdfCheckBoxWidgetFieldWidget checkbox = field as PdfCheckBoxWidgetFieldWidget;

                PdfJavaScriptAction jsa = checkbox.Actions.Calculate;
                if (jsa != null) js = jsa.Script;
            }
            if (js != "")
            {
                string validates = "";
                string fields = "";
                string exp = "";
                string target = "";

                //  this is a sample of js 
                //string js = "1@StringValidator(MinLength = 4, MaxLength = 4)@[StringLength(15)@RegularExpression(^[0-9]+$, ErrorMessage = 請輸入有效號碼)||f1,f2,f3||x1+x2>x3||0:();1:Collapse()";


                string pattern = @"(?<=^|\\|\|\|)([^\\|\|\|]+)(?=\\|\|\||$)";  // match pattern for js, || is the separator
                MatchCollection matches = Regex.Matches(js, pattern);
                List<string> listMatches = new List<string>();
                foreach (Match matchV in matches)
                {
                    listMatches.Add(matchV.Groups[1].Value);
                    //Console.WriteLine(match.Groups[1].Value);
                }
                validates = listMatches[0];
                fields = listMatches[1];
                exp = listMatches[2];
                target = listMatches[3];
                __jsDataModel.expFEEL = exp;

                Dictionary<string, string> dicValidates = new();
                string strM = "";
                {
                    //List<string> strValidates = new();
                    //string patternValidate = @"^[12](\[[a-zA-Z0-9=,]+\])+$";
                    string patternValidate = @"^([0-9]+)(@[^@]*)+$";
                    //string input1 = "1[StringValidator(MinLength = 4, MaxLength = 4)][RegularExpression(^[0-9]+$, ErrorMessage = 請輸入有效號碼)][abcd]";
                    // string input1 = "1@StringValidator(MinLength = 4, MaxLength = 4)@abcd@RegularExpression(^[0-9]+$, ErrorMessage = 請輸入有效號碼)";
                    string patternValidateArgs = "@([a-zA-z][a-zA-z0-9_$]*)(\\([^)]*\\))?$";

                    Match match = Regex.Match(validates, patternValidate);
                    if (match.Success)
                    {
                        strM = match.Groups[1].Captures[0].Value;

                        foreach (var validate in match.Groups[2].Captures)
                        {
                            var strValidate = validate.ToString();
                            Match matchA = Regex.Match(strValidate, patternValidateArgs);
                            if (matchA.Success)
                            {
                                try
                                {
                                    string patternArg = @"\(([^)]+)\)";//@"^\\(([^)]*)\\)$";
                                    Match matchB = Regex.Match(matchA.Groups[2].Value, patternArg);
                                    dicValidates.Add(matchA.Groups[1].Value, matchB.Groups[1].Value);
                                }
                                catch (Exception ex) { }
                            }
                        }
                    }
                }
                __jsDataModel.dicValidates = dicValidates;
                //string[] strActionList = target.Split(";");

                //            string patternAction = "@([a-zA-zZ][a-zA-Z0-9_$]*)(\\([^)]*\\))?$";
                //            var matchAction = Regex.Match(target, patternAction);
                //if (matchAction.Success)
                //{
                //}
                __jsDataModel.strM = strM;

                string[] strFieldList = fields.Split(",");
                //string[] strList = src.Split(",");
                Dictionary<string, object> dicFEELFields = new();
                //byte[] pdfFileWork = pdfFile;
                switch (strM)
                {
                    case "1":
                        {
                            string FEELname = "x";
                            for (int item = 0; item < strFieldList.Count(); item++)
                            //foreach(var f in fields)	
                            {
                                try
                                {
                                    FEELname = "x" + (item + 1);
                                    string Value = GetFieldValue(doc, strFieldList[item]);
                                    object obj = Value;
                                    dicFEELFields.Add(FEELname, obj);
                                }
                                catch (Exception ex) { }
                            }
                            break;
                        }
                    case "2":
                        {
                            break;
                        }
                    default:
                        break;
                }

                __jsDataModel.dicFEELFields = dicFEELFields;
                object obj1 = FEELBase.evaluateExpression(exp, dicFEELFields);

                string[] strTargetList = target.Split(";");
                Dictionary<string, object> dicFEELTarget = new();
                foreach (var oneTarget in strTargetList)
                {
                    try
                    {
                        string[] segments = oneTarget.Split(";");
                        dicFEELTarget.Add(segments[0], segments[1]);
                    }
                    catch (Exception ex) { }
                }
                __jsDataModel.dicFEELTarget = dicFEELTarget;

                string strAct = obj1?.ToString() ?? "Default value";

                string theTargetString = dicFEELTarget[strAct].ToString();

                //RectangleF boundFileWork = (RectangleF)GetFieldBound(pdfFileWork, strList[item]);
                RectangleF boundFileWork = (RectangleF)GetFieldBound(doc, field.Name);
                __jsDataModel.__boundFileWork = boundFileWork;

                // call the related methods, reflection is used. each method must be defined in this class as private
                // all parameters of each method is string type
                var args = theTargetString.Split("(");  // the order of the args is meaningful
                var args1 = args[0].Split(")");
                Type type = typeof(SpireService);
                MethodInfo methodInfo = type.GetMethod("___" + args1[0]);
                if (args1 == null)
                {
                    object result = methodInfo.Invoke(this, null);
                }
                else
                {
                    List<string?> newList = args1.Skip(1).ToList();
                    string?[] newArray = newList.ToArray();
                    __jsDataModel.paramArray = newArray;
                    object result = methodInfo.Invoke(this, null);
                    //object result = methodInfo.Invoke(this, newArray);
                }
            }
            return __jsDataModel.__doc;
        }

        public string? ProcessJSOfFieldToGetAction(PdfDocument doc, PdfField field)
        {
            //byte[] pdfFileWork = pdfFile;

            int pageIndex = GetFieldPageIndex(doc, field);

            if (pageIndex < 0) return null;
            string js = "";
            if (field is PdfTextBoxFieldWidget)
            {
                PdfTextBoxFieldWidget textbox = field as PdfTextBoxFieldWidget;

                PdfJavaScriptAction jsa = textbox.Actions.Calculate;
                if (jsa != null) js = jsa.Script;
            }
            if (field is PdfCheckBoxWidgetFieldWidget)
            {
                PdfCheckBoxWidgetFieldWidget checkbox = field as PdfCheckBoxWidgetFieldWidget;

                PdfJavaScriptAction jsa = checkbox.Actions.Calculate;
                if (jsa != null) js = jsa.Script;
            }
            if (js != "")
            {
                //var matchGroups = Regex.Match(dataUrl, @"^data:((?<type>[\w\/]+))?;base64,(?<data>.+)$").Groups;
                //
                int index0 = js.IndexOf("||");
                int index1 = js.IndexOf("||", index0);
                string src = js.Substring(0, index0);  // M,f1,f2,f3,
                string exp = js.Substring(index0 + 2, index1);  //for(x1,x2,x3)
                string target = js.Substring(index1 + 2);

                string[] strList = src.Split(",");
                Dictionary<string, object> dic = new();
                //byte[] pdfFileWork = pdfFile;

                string x = "x";
                for (int item = 1; item < strList.Length; item++)
                {
                    string y = x + item;
                    string Value = GetFieldValue(doc, strList[item]);
                    object obj = Value;
                    dic.Add(y, obj);
                }
                object obj1 = FEELBase.evaluateExpression(exp, dic);
                string strAct = obj1?.ToString() ?? "Default value";
                return strAct;
            }
            return null;
        }

        public int GetFieldPageIndex(PdfDocument? doc, PdfField? field)
        {
            var pageForm = field.Page;
            int pageIndex = -1;
            int nPages = doc.Pages.Count;
            for (int iPage0 = 0; iPage0 < nPages; iPage0++)
            {
                var aPage = doc.Pages[iPage0];
                if (aPage == pageForm)
                {
                    pageIndex = iPage0;
                    break;
                }
            }
            return pageIndex;
        }

        public bool IsFieldInPageIndex(PdfDocument? doc, int? PageIndex, PdfField? field)
        {
            int p = GetFieldPageIndex(doc, field);
            if (p < 0) return false;
            return (p == PageIndex);
        }
        /// ////////////////////////////////////////////////////////////////////////////////////
        /// <summary>
        /// </summary>
        /// <param name="pdfFile"></param>
        /// <param name="PageIndex"></param>
        /// <param name="rectangle"></param>
        /// <param name="strURL"></param>
        /// <returns></returns>
        public byte[] AddSubmitButton(byte[] pdfFile, int PageIndex, RectangleF rectangle, string strURL)
        {
            PdfDocument doc = new PdfDocument();
            doc.LoadFromBytes(pdfFile);
            //doc.Form.IsFlatten = true;
            if (PageIndex == -1) PageIndex = doc.Pages.Count - 1;
            PdfPageBase page = doc.Pages[PageIndex];

            RectangleF buttonBounds = rectangle; // new RectangleF(buttonX, y, buttonWidth, 16f);

            float buttonWidth = 80;
            float buttonX = (page.Canvas.ClientSize.Width - buttonWidth) / 2;

            float PageY = page.Canvas.ClientSize.Height;

            if (buttonBounds.Y == -1.0F) buttonBounds = new RectangleF(buttonX, 10, buttonWidth, 16f);
            if (buttonBounds.Y == -2.0F) buttonBounds = new RectangleF(buttonX, PageY - 10 - 16, buttonWidth, 16f);

            if (strURL == "") strURL = "https://www.chinatimes.com/?chdtv";
            PdfButtonField button = new PdfButtonField(page, "submit");
            button.BackColor = Color.Orange;
            button.Text = "Submit";
            button.Bounds = buttonBounds;
            PdfSubmitAction submitAction = new PdfSubmitAction(strURL);
            button.Actions.MouseUp = submitAction;
            doc.Form.Fields.Add(button);
            MemoryStream ms = new();
            doc.SaveToStream(ms);
            //System.Diagnostics.Process.Start("DynamicStamp.pdf");
            doc.Close();
            return UseStreamReader(ms);
        }
        ///////////////////////////target actions///////////////////////
        private PdfDocument? ___Blank()
        {
            if (__jsDataModel == null) return null;
            PdfDocument? docRrsult = BlankRect(__jsDataModel.__doc, __jsDataModel.__pageIndex, __jsDataModel.__boundFileWork);
            return docRrsult;
        }
        private PdfDocument? ___Collapse()
        {
            if (__jsDataModel == null) return null;
            PdfDocument? docRrsult = CollapseRect(__jsDataModel.__doc, __jsDataModel.__pageIndex, __jsDataModel.__boundFileWork);
            return docRrsult;
        }
        private PdfDocument? ___None()
        {
            if (__jsDataModel == null) return null;
            return __jsDataModel.__doc;
        }

        private PdfDocument? ___Layer()
        {
            if (__jsDataModel == null) return null;
            if (__jsDataModel.paramArray == null) return null;
            string layerName = "";
            string pdfVisibility = "";

            foreach (var arg in __jsDataModel.paramArray)
            {
                string str = arg;
                string[] list = str.Split("=");
                if (list[0].ToUpper() == "NAME") layerName = list[1];
                if (list[0].ToUpper() == "VISIBILITY") pdfVisibility = list[1];
            }
            if (pdfVisibility == "0") __jsDataModel.__doc.Layers[layerName].Visibility = PdfVisibility.Off;
            else __jsDataModel.__doc.Layers[layerName].Visibility = PdfVisibility.On;

            return __jsDataModel.__doc;
        }
        ////////////////////////////////////////////////////////////////
        ///////////////////////validate functions///////////////////////////
        private PdfDocument? ___StringLength()
        {
            if (__jsDataModel == null) return null;

            var validateArg = __jsDataModel.dicValidates["StringLength"];
            if (validateArg != null)
            {
                string patternValidate = @"^([0-9]+)$";
                Match match = Regex.Match(validateArg, patternValidate);
                if (match.Success)
                {
                    if (__jsDataModel.__field is PdfTextBoxFieldWidget)
                    {
                        PdfTextBoxFieldWidget textbox = __jsDataModel.__field as PdfTextBoxFieldWidget;
                        string text = textbox.Text;
                        int lenLimit = int.Parse(validateArg);
                        if (lenLimit >= text.Length) { return __jsDataModel.__doc; }
                        else return null;
                    }
                    return __jsDataModel.__doc;
                }
                else
                {
                    return __jsDataModel.__doc;
                }
            }
            return null;
        }

        ////////////////////////////////////////////////////////////////////

        #endregion dynamic filling related

    }
    public class FieldAttribute
    {
        public string? Type { set; get; } = null;
        public string Name { set; get; }
        public string Value { set; get; }
    }

    public class FieldAttributeContainer
    {
        public Dictionary<string, FieldAttribute> dic { set; get; }
    }


    ////useful models for dynamic filling
    ///
    public class JSDataModel
    {
        public PdfDocument? __doc { set; get; } = null;
        public PdfField? __field { set; get; } = null;
        public RectangleF? __boundFileWork { set; get; } = null;
        public int? __pageIndex = null;

        public string strM { set; get; } = "";
        public string expFEEL { set; get; } = "";
        public Dictionary<string, string> dicValidates { set; get; } = new();
        public Dictionary<string, object> dicFEELFields { set; get; } = new();
        public Dictionary<string, object> dicFEELTarget { set; get; } = new();
        public string[]? paramArray { set; get; } = null;

        public JSDataModel() { }  // constructor
    }

    ////useful models for dynamic filling
}





