//using Org.BouncyCastle.Utilities.IO.Pem;


//using System.Security.Policy;
//using Patagames.Pdf.Net.Wrappers;
//using Telerik.Windows.Documents.Flow.Model;
using Microsoft.ClearScript;
//using Microsoft.AspNetCore.Identity;
//using NIAdminV1Fubon.Identity;
//using QuikGraph.Serialization;
using Microsoft.ClearScript.JavaScript;
//using Telerik.Documents.Primitives;
using Org.BouncyCastle.Cms;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Signers;
//using Net.Pkcs11Interop.Common;
//using Net.Pkcs11Interop.HighLevelAPI;
//using Net.Pkcs11Interop.HighLevelAPI.MechanismParams;
using Org.BouncyCastle.Pkcs;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.X509;
using Org.BouncyCastle.X509.Store;
//using iTextSharp.text.pdf.security;

//using SkiaSharp;
//using Svg.Skia;
using System;
//using System.Drawing;

using System;
using System;
//using twGraphics;
//using Spire.Additions.Xps.Schema;
//using twGraphics;
//using Telerik.Windows.Documents.Fixed.Model.Data;

//using Microsoft.CodeAnalysis.CSharp.Syntax;
//using Microsoft.AspNetCore.Razor.Language;


//using Humanizer;
//using System.Numerics;
//using System.Runtime.Intrinsics.X86;
//using NuGet.ContentModel;
//using Spire.Pdf.Graphics;
//using Microsoft.VisualStudio.Web.CodeGenerators.Mvc.Templates.BlazorIdentity.Pages.Manage;
//using System.Security.Cryptography.X509Certificates;
using System.Collections;
//using NIAdminV1Fubon.SignModels;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Generic;

using SkiaSharp;
using SkiaSharp.Skottie;
using SkiaSharp.Extended.Svg;
using PointF = twService.Geometry.PointF;
using SizeF = twService.Geometry.SizeF;
using RectangleF = twService.Geometry.RectangleF;



//using System.Drawing;

//using static MigraDoc.DocumentObjectModel.Font;
using System.IO;
using System.IO;
//using SKSvg = SkiaSharp.SKSvg;

using System.Linq;
using System.Net.Mime;

//using StackExchange.Redis;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
//using ICSharpCode.SharpZipLib.Core;
//using Net.Pkcs11Interop.HighLevelAPI81;
////using Net.Pkcs11Interop.HighLevelAPI41;
////using iTextSharp.text;
using System.Runtime.InteropServices;
//using NuGet.Configuration;
//using Net.Pkcs11Interop.HighLevelAPI.Factories;
//using Microsoft.VisualStudio.Web.CodeGenerators.Mvc.Templates.Blazor;
//using Telerik.Windows.Documents.Fixed.Model.InteractiveForms;
using System.Text;
//using System;
//using System.IO;
//using System.Security.Cryptography.X509Certificates;
//using Org.BouncyCastle.Cms;
//using Org.BouncyCastle.Security;
//using twSharp.text.pdf;
//using Org.BouncyCastle.X509;
//using Org.BouncyCastle.Pkcs;
//using Org.BouncyCastle.Crypto.Parameters;
//using Org.BouncyCastle.Crypto;
//using Org.BouncyCastle.OpenSsl;
//using System.Runtime.Intrinsics.Arm;

//using Net.Pkcs11Interop.Common;
//using Net.Pkcs11Interop.HighLevelAPI;
//using Net.Pkcs11Interop.HighLevelAPI.MechanismParams;
//using NLog.Config;
//using OfficeOpenXml.FormulaParsing.Excel.Functions.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;

using twSharp.text;
using twSharp.text.pdf;
//using System.IO.Pipelines;
using static System.Net.WebRequestMethods;


//using System.Drawing;
//using twGraphics;




//using System.Drawing;
//using System.Drawing; cause confusing

//using twGraphics;

namespace twService
{
    public interface IJSEngine
    {
        public Microsoft.ClearScript.V8.V8ScriptEngine? GetEngine();
        public bool IsJavaScriptCode(string input);
    }
    public class JSEngine : IJSEngine
    {
        private Microsoft.ClearScript.V8.V8ScriptEngine _engine;
        public JSEngine()
        {
            _engine = new Microsoft.ClearScript.V8.V8ScriptEngine();
        }
        public Microsoft.ClearScript.V8.V8ScriptEngine? GetEngine()
        {
            return _engine;
        }

        public bool IsJavaScriptCode(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return false;
            }

            if (input.StartsWith("$js$")) return true;
            return false;

            //// Common JavaScript patterns: function, var, let, const, if, else, return, document, window, etc.
            //string jsPattern = @"\b(function|var|let|const|if|else|return|document|window|=>|console\.log|for|while|new)\b";

            //// Using Regex to match common JavaScript syntax or keywords
            //return Regex.IsMatch(input, jsPattern);
        }
    }

    #region twCanvas
    /// <summary>
    /// inherit from ICanvas.
    /// </summary>
    public class twCanvas : twGraphics.ICanvas
    {
        //public PdfContentByte pdfContentByte { get; set; }
        public twSharp.text.pdf.PdfTemplate pdfTemplate { get; set; }
        public PdfStamper pdfStamper { get; set; }
        public PdfReader pdfReader { get; set; }
        public Rectangle pageSize { get; set; }
        public int nPage { get; set; } = 1;
        public float rotation { get; set; } = 0;//in degrees counterclockwise
        public IFontExtra _iFontExtra { get; set; } = null;

        public twCanvas() { }

        public twCanvas(IFontExtra iFontExtra)
        {
            _iFontExtra = iFontExtra;

        }

        public void SaveState() { }
        public void Transform(twGraphics.Transform transform) { }
        public void RestoreState() { }

        public twGraphics.TextMetrics MeasureText(string text, twGraphics.Font font)
        {
            //return twGraphics.GraphicCanvas..MeasureText(text, font);
            //return new twGraphics.TextMetrics();
            // Step 1: Create a BaseFont object using the font from twGraphics.Font
            BaseFont baseFont = GetBaseFontFromTwGraphicsFont(font);

            // Step 2: Calculate the width of the text in points
            float fontSize = (float)font.Size; // font.Size;  // Get the font size from the twGraphics.Font object
            float textWidth = baseFont.GetWidthPoint(text, fontSize);

            float ascent = baseFont.GetAscentPoint(text, fontSize);
            float descent = baseFont.GetDescentPoint(text, fontSize);
            // Step 3: Calculate the height of the text (font size typically determines the height)
            float textHeight = fontSize;  // For most fonts, the height is approximately the font size

            // Step 4: Return the results as a twGraphics.TextMetrics object
            return new twGraphics.TextMetrics
            {
                Width = textWidth,
                Ascent = ascent,
                Descent = descent
            };
        }
        public void DrawText(string text, twGraphics.Rect frame, twGraphics.Font font, twGraphics.TextAlignment alignment = twGraphics.TextAlignment.Left, twGraphics.Pen pen = null, twGraphics.Brush brush = null)
        {
            InitialPen(pdfTemplate, pen);
            InitialBrush(pdfTemplate, brush);

            //pdfContentByte = pdfStamper.GetOverContent(nPage);
            int alignment0 = twSharp.text.Element.ALIGN_LEFT;
            switch (alignment)
            {
                case twGraphics.TextAlignment.Left:
                    alignment0 = twSharp.text.Element.ALIGN_LEFT;
                    break;
                case twGraphics.TextAlignment.Center:
                    alignment0 = twSharp.text.Element.ALIGN_CENTER;
                    break;
                case twGraphics.TextAlignment.Right:
                    alignment0 = twSharp.text.Element.ALIGN_RIGHT;
                    break;
                default:
                    break;
            }
            //var pageSize = new Rectangle(0,0, pdfTemplate.Width-1, pdfTemplate.Height-1);
            //var pageSize = pdfReader.GetPageSize(nPage);
            float x = (float)frame.X;
            float y = (float)pageSize.Height - (float)frame.Y;
            var baseFONT = _iFontExtra.GetBaseFont(font.Family);
            var fontsize = font.Size;
            pdfTemplate.BeginText();

            pdfTemplate.SetFontAndSize(baseFONT, (float)fontsize);
            pdfTemplate.ShowTextAligned(alignment0,
            text,
            x,
            y,
            rotation
            );
            pdfTemplate.EndText();
        }

        public void DrawPath(IEnumerable<twGraphics.PathOp> ops, twGraphics.Pen pen = null, twGraphics.Brush brush = null)
        {
            //pdfContentByte = pdfStamper.GetOverContent(nPage);
            //var pageSize = pdfReader.GetPageSize(nPage);

            InitialPen(pdfTemplate, pen);
            InitialBrush(pdfTemplate, brush);
            pdfTemplate.NewPath();
            twGraphics.Point pointEnd = new twGraphics.Point();
            foreach (var op in ops)
            {
                if (op is twGraphics.MoveTo moveTo)
                {
                    var p = moveTo.Point;
                    pdfTemplate.MoveTo((float)p.X, (float)pageSize.Height - (float)p.Y);
                    pointEnd = moveTo.EndPoint;
                }
                else if (op is twGraphics.LineTo lineTo)
                {
                    var p = lineTo.Point;
                    pdfTemplate.LineTo((float)p.X, (float)pageSize.Height - (float)p.Y);
                    pointEnd = lineTo.EndPoint;
                }
                else if (op is twGraphics.ArcTo arcTo)
                {
                    var p = arcTo.SweepClockwise;
                    var radius = arcTo.Radius;
                    var large = arcTo.LargeArc;
                    //var pt = arcTo.Point;
                    var newend = arcTo.GetEndPoint(pointEnd);
                    arcTo.GetCircles(newend, out twGraphics.Point circle1Center, out twGraphics.Point circle2Center);

                    twGraphics.Point pt = DetermineCorrectCircle(arcTo, pointEnd, newend, circle1Center, circle2Center);

                    float x1 = (float)pt.X - (float)radius.Width;
                    float y1 = (float)pageSize.Height - (float)pt.Y - (float)radius.Height;
                    float x2 = (float)pt.X + (float)radius.Width;
                    float y2 = (float)pageSize.Height - (float)pt.Y + (float)radius.Height;

                    // Center point of the bounding box
                    float centerX = (x1 + x2) / 2;
                    float centerY = (y1 + y2) / 2;

                    // Assuming you have the start point (currentPosition) and end point (arcTo.EndPoint)
                    float startX = (float)pointEnd.X;
                    float startY = pageSize.Height - (float)pointEnd.Y; // Convert to PDF coordinates

                    float endX = (float)arcTo.EndPoint.X;
                    float endY = pageSize.Height - (float)arcTo.EndPoint.Y; // Convert to PDF coordinates

                    // Angles in radians
                    double startAngleRad = Math.Atan2(startY - centerY, startX - centerX);
                    double endAngleRad = Math.Atan2(endY - centerY, endX - centerX);
                    // Convert radians to degrees
                    double startAngleDeg = startAngleRad * (180.0 / Math.PI);
                    double endAngleDeg = endAngleRad * (180.0 / Math.PI);

                    double extentDeg = endAngleDeg - startAngleDeg;

                    // Adjust extent based on SweepDirection and IsLargeArc
                    bool sweepClockwise = arcTo.SweepClockwise; // arcTo.SweepDirection == SweepDirection.CW;

                    if (sweepClockwise)
                    {
                        if (extentDeg > 0)
                            extentDeg -= 360;
                    }
                    else
                    {
                        if (extentDeg < 0)
                            extentDeg += 360;
                    }

                    // If IsLargeArc is true, adjust extent to ensure it's greater than or less than 180 degrees
                    if (arcTo.LargeArc)
                    {
                        if (sweepClockwise)
                        {
                            if (extentDeg > -180)
                                extentDeg -= 360;
                        }
                        else
                        {
                            if (extentDeg < 180)
                                extentDeg += 360;
                        }
                    }
                    else
                    {
                        if (sweepClockwise)
                        {
                            if (extentDeg < -180)
                                extentDeg += 360;
                        }
                        else
                        {
                            if (extentDeg > 180)
                                extentDeg -= 360;
                        }
                    }
                    float startAng = (float)startAngleDeg;
                    float extent = (float)extentDeg;
                    pdfTemplate.Arc(x1, y1, x2, y2, startAng, extent);
                    pointEnd = newend;
                }
                else if (op is twGraphics.CurveTo curveTo)
                {
                    //cubic Bézier curve
                    var c1 = curveTo.Control1;
                    var c2 = curveTo.Control2;

                    float x1 = (float)curveTo.Control1.X;
                    float y1 = pageSize.Height - (float)curveTo.Control1.Y;
                    float x2 = (float)curveTo.Control2.X;
                    float y2 = pageSize.Height - (float)curveTo.Control2.Y;
                    float x3 = (float)curveTo.Point.X;
                    float y3 = pageSize.Height - (float)curveTo.Point.Y;

                    // Draw a cubic Bezier curve in iTextSharp using the extracted parameters
                    pdfTemplate.CurveTo(x1, y1, x2, y2, x3, y3);

                    // Stroke the path to render it on the PDF

                    //pdfTemplate.Fill();
                    pointEnd = curveTo.Point;
                }
                else if (op is twGraphics.ClosePath closePath)
                {
                    //pdfTemplate.Fill();
                    //pdfTemplate.ClosePath();
                    pdfTemplate.ClosePathFillStroke();
                    return;
                }
            }
            //pdfTemplate.FillStroke();
            pdfTemplate.Stroke();
            //pdfTemplate.Fill();
            //pdfContentByte.ClosePath();
        }
        public void DrawRectangle(twGraphics.Rect frame, twGraphics.Size corner, twGraphics.Pen pen = null, twGraphics.Brush brush = null)
        {
            //pdfContentByte = pdfStamper.GetOverContent(nPage);

            var diagnal = corner.Diagonal;

            if (pen == null) pen = twGraphics.Pens.Black;

            var penWidth = pen.Width;
            var penColor = pen.Color;
            var penPattern = pen.DashPattern;

            InitialPen(pdfTemplate, pen);
            InitialBrush(pdfTemplate, brush);

            var colorStroke = new twSharp.text.Color(penColor.R, penColor.G, penColor.B);

            if (brush is twGraphics.SolidBrush solidBrush)
            {
                //var pageSize = pdfReader.GetPageSize(nPage);
                pdfTemplate.SetRGBColorFillF((float)solidBrush.Color.Red, (float)solidBrush.Color.Green, (float)solidBrush.Color.Blue);
                //pdfTemplate.SetColorFill(new Color((float)solidBrush.Color.Red, (float)solidBrush.Color.Green, (float)solidBrush.Color.Blue));
                pdfTemplate.SetLineWidth((float)penWidth);
                pdfTemplate.SetColorStroke(colorStroke);
                pdfTemplate.SetLineJoin((int)corner.Diagonal);
                //pdfTemplate.NewPath();
                float x = (float)frame.Left;
                float y = (float)pageSize.Height - (float)frame.Bottom;
                float w = (float)frame.Width;
                float h = (float)frame.Height;
                pdfTemplate.RoundRectangle(x, y, w, h, (float)diagnal);
                //pdfTemplate.Fill();
                pdfTemplate.FillStroke();
            }
            else if (brush is twGraphics.RadialGradientBrush radialGradientBrush)
            {
                InitialPen(pdfTemplate, pen);
                InitialBrush(pdfTemplate, brush);
                //var pageSize = pdfReader.GetPageSize(nPage);
                float x = (float)frame.Left;
                float y = (float)pageSize.Height - (float)frame.Bottom;
                float w = (float)frame.Width;
                float h = (float)frame.Height;

                pdfTemplate.SetLineJoin((int)corner.Diagonal);
                pdfTemplate.RoundRectangle(x, y, w, h, (float)diagnal);
                pdfTemplate.Stroke();
                pdfTemplate.Fill();

            }
            else if (brush is twGraphics.LinearGradientBrush linearGradientBrush)
            {
                InitialPen(pdfTemplate, pen);
                InitialBrush(pdfTemplate, brush);
                //var pageSize = pdfReader.GetPageSize(nPage);
                float x = (float)frame.Left;
                float y = (float)pageSize.Height - (float)frame.Bottom;
                float w = (float)frame.Width;
                float h = (float)frame.Height;

                pdfTemplate.SetLineJoin((int)corner.Diagonal);
                pdfTemplate.RoundRectangle(x, y, w, h, (float)diagnal);
                pdfTemplate.Stroke();
                pdfTemplate.Fill();

            }
            else // no filling
            {
                InitialPen(pdfTemplate, pen);
                InitialBrush(pdfTemplate, brush);
                //var pageSize = pdfReader.GetPageSize(nPage);
                float x = (float)frame.Left;
                float y = (float)pageSize.Height - (float)frame.Bottom;
                float w = (float)frame.Width;
                float h = (float)frame.Height;

                pdfTemplate.SetLineJoin((int)corner.Diagonal);
                pdfTemplate.RoundRectangle(x, y, w, h, (float)diagnal);
                pdfTemplate.Stroke();
            }
        }
        public void DrawEllipse(twGraphics.Rect frame, twGraphics.Pen pen = null, twGraphics.Brush brush = null)
        {
            //pdfContentByte = pdfStamper.GetOverContent(nPage);

            var penWidth = pen.Width;
            var penColor = pen.Color;
            var penPattern = pen.DashPattern;

            var colorStroke = new twSharp.text.Color(penColor.R, penColor.G, penColor.B);

            if (brush is twGraphics.SolidBrush solidBrush)
            {
                //var pageSize = pdfReader.GetPageSize(nPage);
                pdfTemplate.SetRGBColorFillF((float)solidBrush.Color.Red, (float)solidBrush.Color.Green, (float)solidBrush.Color.Blue);
                pdfTemplate.SetLineWidth((float)penWidth);
                pdfTemplate.SetColorStroke(colorStroke);
                pdfTemplate.NewPath();
                float x = (float)frame.Left;
                float y = (float)pageSize.Height - (float)frame.Bottom;
                float w = (float)frame.Width;
                float h = (float)frame.Height;
                pdfTemplate.Ellipse(x, y, w, h);
                pdfTemplate.Fill();
            }
            else if (brush is twGraphics.RadialGradientBrush radialGradientBrush)
            {
                InitialPen(pdfTemplate, pen);
                InitialBrush(pdfTemplate, brush);
                //var pageSize = pdfReader.GetPageSize(nPage);
                float x = (float)frame.Left;
                float y = (float)pageSize.Height - (float)frame.Bottom;
                float w = (float)frame.Width;
                float h = (float)frame.Height;
                pdfTemplate.Ellipse(x, y, w, h);
                pdfTemplate.Stroke();
                pdfTemplate.Fill();

            }
            else if (brush is twGraphics.LinearGradientBrush linearGradientBrush)
            {
                InitialPen(pdfTemplate, pen);
                InitialBrush(pdfTemplate, brush);
                //var pageSize = pdfReader.GetPageSize(nPage);
                float x = (float)frame.Left;
                float y = (float)pageSize.Height - (float)frame.Bottom;
                float w = (float)frame.Width;
                float h = (float)frame.Height;

                pdfTemplate.Ellipse(x, y, w, h);
                pdfTemplate.Stroke();
                pdfTemplate.Fill();

            }
            else // no filling
            {
                InitialPen(pdfTemplate, pen);
                InitialBrush(pdfTemplate, brush);
                //var pageSize = pdfReader.GetPageSize(nPage);
                float x = (float)frame.Left;
                float y = (float)pageSize.Height - (float)frame.Bottom;
                float w = (float)frame.Width;
                float h = (float)frame.Height;
                pdfTemplate.Ellipse(x, y, w, h);
                pdfTemplate.Stroke();
            }
        }
        public void DrawImage(twGraphics.IImage image, twGraphics.Rect frame, double alpha = 1.0)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                //pdfTemplate = pdfStamper.GetOverContent(nPage);
                image.SaveAsPng(ms);
                twSharp.text.Image imagTW = twSharp.text.Image.GetInstance(ms);
                // To position an image at(x, y) use AddImage(image, image_width, 0, 0, image_height, x, y). The image can be placed inline.
                float x = (float)frame.X;
                float y = (float)frame.Y;
                pdfTemplate.AddImage(imagTW, imagTW.Width, 0, 0, imagTW.Height, x, y);
            }
        }

        // Method to determine which circle to use based on IsLargeArc and SweepDirection
        private twGraphics.Point DetermineCorrectCircle(twGraphics.ArcTo arc, twGraphics.Point startPoint, twGraphics.Point endPoint, twGraphics.Point circle1, twGraphics.Point circle2)
        {
            // Calculate the midpoint between the start and end points of the arc
            var midpoint = new twGraphics.Point(
                (startPoint.X + endPoint.X) / 2,
                (startPoint.Y + endPoint.Y) / 2
            );

            // Calculate distances from the midpoint to each circle center
            double distanceToCircle1 = Distance(midpoint, circle1);
            double distanceToCircle2 = Distance(midpoint, circle2);

            // Check IsLargeArc to select the larger or smaller arc
            if (arc.LargeArc)
            {
                // Choose the circle that results in the larger arc
                if (distanceToCircle1 > distanceToCircle2)
                {
                    return circle1;  // Circle 1 results in the larger arc
                }
                else
                {
                    return circle2;  // Circle 2 results in the larger arc
                }
            }
            else
            {
                // Choose the circle that results in the smaller arc
                if (distanceToCircle1 < distanceToCircle2)
                {
                    return circle1;  // Circle 1 results in the smaller arc
                }
                else
                {
                    return circle2;  // Circle 2 results in the smaller arc
                }
            }
        }

        // Helper method to calculate the distance between two points
        private double Distance(twGraphics.Point p1, twGraphics.Point p2)
        {
            return Math.Sqrt(Math.Pow(p2.X - p1.X, 2) + Math.Pow(p2.Y - p1.Y, 2));
        }

        private void InitialPen(PdfContentByte pdfContentByte, twGraphics.Pen pen = null)
        {
            if (pen == null) return;
            var penWidth = pen.Width;
            var penColor = pen.Color;
            var penPattern = pen.DashPattern;
            var colorStroke = new twSharp.text.Color(penColor.R, penColor.G, penColor.B);
            //var colorStroke = new twSharp.text.Color(penColor.Red, penColor.Green, penColor.Blue);
            pdfContentByte.SetLineWidth((float)pen.Width);
            pdfContentByte.SetColorStroke(colorStroke);
        }
        private void InitialBrush(PdfContentByte pdfContentByte, twGraphics.Brush brush = null)
        {
            if (brush == null) return;
            if (brush is twGraphics.SolidBrush solidBrush)
            {
                pdfContentByte.SetRGBColorFillF((float)solidBrush.Color.Red, (float)solidBrush.Color.Green, (float)solidBrush.Color.Blue);
            }
            else if (brush is twGraphics.LinearGradientBrush linearGradientBrush)
            {
                var ptStart = linearGradientBrush.Start;
                var ptEnd = linearGradientBrush.End;
                //var pageSize = pdfReader.GetPageSize(nPage);

                PointF ptStartPDF = new((float)ptStart.X, pageSize.Height - (float)ptStart.Y);
                PointF ptEndPDF = new((float)ptEnd.X, pageSize.Height - (float)ptEnd.Y);

                List<PointF> stopsPDF = new List<PointF>();
                List<twSharp.text.Color> stopsColor = new List<twSharp.text.Color>();
                PointF pt0PDF = ptStartPDF;
                // Calculate the position of the stop in the PDF space
                foreach (var stop in linearGradientBrush.Stops)
                {
                    PointF one = new();
                    one.X = ptStartPDF.X + (ptEndPDF.X - ptStartPDF.X) * (float)stop.Offset;
                    one.Y = ptStartPDF.Y + (ptEndPDF.Y - ptStartPDF.Y) * (float)stop.Offset;
                    stopsPDF.Add(one);
                    twSharp.text.Color twColor = new twSharp.text.Color((int)stop.Color.Red, (int)stop.Color.Green, (int)stop.Color.Blue);
                    stopsColor.Add(twColor);
                }   // Create and apply shading for each segment between gradient stops
                for (int i = 1; i < stopsPDF.Count; i++)
                {
                    PdfShading pdfShadingAxial = PdfShading.SimpleAxial(
                        pdfStamper.Writer,               // Use the PdfWriter instance here
                        stopsPDF[i - 1].X, stopsPDF[i - 1].Y,    // Start point (X, Y)
                        stopsPDF[i].X, stopsPDF[i].Y,        // End point (X, Y)
                        stopsColor[i - 1],          // First color (start of gradient)
                        stopsColor[i]           // Last color (end of gradient)
                        );
                    PdfShadingPattern pdfShadingPattern = new PdfShadingPattern(pdfShadingAxial);
                    // Apply the shading fill to the PdfContentByte
                    pdfContentByte.SetShadingFill(pdfShadingPattern);
                }
            }
            else if (brush is twGraphics.RadialGradientBrush radialGradientBrush)
            {
                //var pageSize = pdfReader.GetPageSize(nPage);
                var stops = radialGradientBrush.Stops;
                var center = radialGradientBrush.Center;
                var radius = radialGradientBrush.Radius.Diagonal;

                var focus = radialGradientBrush.Focus;

                var ab = radialGradientBrush.Absolute;


                // Get the center of the radial gradient
                float centerX = (float)radialGradientBrush.Center.X;
                float centerY = pageSize.Height - (float)radialGradientBrush.Center.Y;
                // Loop through the stops to create radial shading
                for (int i = 1; i < stops.Count; i++)
                {
                    // Get the previous and current gradient stops
                    var prevStop = stops[i - 1];
                    var currentStop = stops[i];

                    // Calculate the radius for each stop (r0 for previous stop, r1 for current stop)
                    float r0 = (float)(prevStop.Offset * radius);  // Radius for the previous stop
                    float r1 = (float)(currentStop.Offset * radius);  // Radius for the current stop

                    // Get the start and end colors for the gradient stops
                    twSharp.text.Color startColor = new twSharp.text.Color((int)(prevStop.Color.R * 255), (int)(prevStop.Color.G * 255), (int)(prevStop.Color.B * 255));
                    twSharp.text.Color endColor = new twSharp.text.Color((int)(currentStop.Color.R * 255), (int)(currentStop.Color.G * 255), (int)(currentStop.Color.B * 255));

                    // Create a radial shading pattern for this segment of the gradient
                    PdfShading radialShading = PdfShading.SimpleRadial(
                        pdfStamper.Writer,  // PdfWriter instance
                        centerX, centerY, r0,  // Inner circle: center and radius
                        centerX, centerY, r1,  // Outer circle: center and radius
                        startColor,  // Start color
                        endColor     // End color
                    );
                    // Create the shading pattern
                    PdfShadingPattern radialPattern = new PdfShadingPattern(radialShading);

                    // Apply the shading pattern to the content
                    pdfContentByte.SetShadingFill(radialPattern);
                }
            }
        }

        public static BaseFont GetBaseFontFromTwGraphicsFont(twGraphics.Font font)
        {
            var font0 = twSharp.text.FontFactory.GetFont(font.Family, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);
            return font0.BaseFont;
        }
    }
    #endregion twCanvas
    #region FontExtra
    public interface IFontExtra
    {
        public BaseFont? GetBaseFont(string fontFamilyName);
        public float GetOptimalFontSize(float xsize, float ysize, BaseFont baseFont, string text, float initialFontHeight, float minFontHeight);
        public float GetOptimalFontSizeExtend(float xsize, float ysize, BaseFont baseFont, string text, float initialFontHeight, float minFontHeight, ref SizeF newSize);

        public float CalculateFontSizeToFit0(string text, string fontFamilyName, float width, float height, float initialHeight = 12, float minFontHeight = 5);
        public void InitializeBaseFont();
        public Dictionary<string, twSharp.text.pdf.BaseFont> CreateBaseFontCache(string? directoryPath = null, string fileExtension = "*.ttf");
    }

    public class FontExtra : IFontExtra
    {
        private static readonly string[] FontSearchExtensions = ["*.ttf", "*.ttc", "*.otf"];

        public FontExtra()
        {
            InitializeBaseFont();
        }

        public void InitializeBaseFont()
        {
            foreach (var extension in FontSearchExtensions)
            {
                RegisterAllFilesInDirctory(fileExtension: extension);
            }
        }

        private static IEnumerable<string> GetFontDirectories()
        {
            var directories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var configured = Environment.GetEnvironmentVariable("TWPDF_FONT_DIRS");
            if (!string.IsNullOrWhiteSpace(configured))
            {
                foreach (var dir in configured.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    if (Directory.Exists(dir))
                    {
                        directories.Add(dir);
                    }
                }
            }

            var localFontsDir = Path.Combine(AppContext.BaseDirectory, "Fonts");
            if (Directory.Exists(localFontsDir))
            {
                directories.Add(localFontsDir);
            }

            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                var windowsFonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
                if (!string.IsNullOrWhiteSpace(windowsFonts) && Directory.Exists(windowsFonts))
                {
                    directories.Add(windowsFonts);
                }
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                directories.Add("/usr/share/fonts");
                directories.Add("/usr/local/share/fonts");

                var userFonts = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".fonts");
                if (Directory.Exists(userFonts))
                {
                    directories.Add(userFonts);
                }
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                directories.Add("/System/Library/Fonts");
                directories.Add("/Library/Fonts");

                var userFonts = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Fonts");
                if (Directory.Exists(userFonts))
                {
                    directories.Add(userFonts);
                }
            }

            return directories.Where(Directory.Exists);
        }

        private static IEnumerable<string> EnumerateFontFiles(string? directoryPath, string fileExtension)
        {
            var roots = string.IsNullOrWhiteSpace(directoryPath) ? GetFontDirectories() : [directoryPath];
            var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var root in roots)
            {
                if (!Directory.Exists(root))
                {
                    continue;
                }

                try
                {
                    foreach (var file in Directory.GetFiles(root, fileExtension, SearchOption.AllDirectories))
                    {
                        files.Add(file);
                    }
                }
                catch
                {
                }
            }

            return files;
        }

        private static SizeF MeasureTextSize(BaseFont baseFont, string text, float fontSize, float maxWidth)
        {
            var safeText = text ?? string.Empty;
            var safeWidth = Math.Max(1f, maxWidth);

            if (safeText.Length == 0)
            {
                return new SizeF(0, fontSize * 1.2f);
            }

            float textWidth = baseFont.GetWidthPoint(safeText, fontSize);
            int lineCount = Math.Max(1, (int)Math.Ceiling(textWidth / safeWidth));
            float measuredWidth = Math.Min(safeWidth, textWidth);
            float measuredHeight = lineCount * fontSize * 1.2f;

            return new SizeF(measuredWidth, measuredHeight);
        }

        public BaseFont? GetBaseFont(string fontFamilyName)
        {
            var font = twSharp.text.FontFactory.GetFont(fontFamilyName, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);
            return font?.BaseFont;
        }

        public twSharp.text.Font? GettwFont(string fontFamilyName)
        {
            return twSharp.text.FontFactory.GetFont(fontFamilyName, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);
        }

        public static float GetOptimalFontSize(RectangleF rect, BaseFont baseFont, string text, float initialFontHeight, float minFontHeight)
        {
            return GetOptimalFontSizeInternal(rect.Width, rect.Height, baseFont, text, initialFontHeight, minFontHeight, out _);
        }

        public float GetOptimalFontSize(float xsize, float ysize, BaseFont baseFont, string text, float initialFontHeight, float minFontHeight)
        {
            return GetOptimalFontSizeInternal(xsize, ysize, baseFont, text, initialFontHeight, minFontHeight, out _);
        }

        public float GetOptimalFontSizeExtend(float xsize, float ysize, BaseFont baseFont, string text, float initialFontHeight, float minFontHeight, ref SizeF newSize)
        {
            return GetOptimalFontSizeInternal(xsize, ysize, baseFont, text, initialFontHeight, minFontHeight, out newSize);
        }

        private static float GetOptimalFontSizeInternal(float xsize, float ysize, BaseFont baseFont, string text, float initialFontHeight, float minFontHeight, out SizeF measuredSize)
        {
            measuredSize = new SizeF(xsize, ysize);

            if (baseFont == null)
            {
                return minFontHeight;
            }

            float fontSize = initialFontHeight;
            while (fontSize > minFontHeight)
            {
                measuredSize = MeasureTextSize(baseFont, text, fontSize, xsize);
                if (measuredSize.Height <= ysize && measuredSize.Width <= xsize)
                {
                    break;
                }

                fontSize *= 0.85f;
            }

            if (fontSize < minFontHeight)
            {
                fontSize = minFontHeight;
                measuredSize = MeasureTextSize(baseFont, text, fontSize, xsize);
            }

            measuredSize = new SizeF(measuredSize.Width, measuredSize.Height * 2.0F);
            return fontSize;
        }

        /// <summary>
        /// Calculates the best font size that fits the text within the given rectangle, single line.
        /// </summary>
        /// <param name="text">Text to fit</param>
        /// <param name="rect">Field rectangle</param>
        /// <returns>Calculated font size</returns>
        public float CalculateFontSizeToFit0(string text, string fontFamilyName, float width, float height, float initialHeight = 12, float minFontHeight = 5)
        {
            float fontSize = initialHeight;
            twSharp.text.pdf.BaseFont? baseFont = GetBaseFont(fontFamilyName);
            if (baseFont == null)
            {
                return Math.Max(minFontHeight, Math.Min(initialHeight, height));
            }

            while (fontSize > minFontHeight)
            {
                float textWidth = baseFont.GetWidthPoint(text, fontSize);
                if (textWidth <= width && fontSize * 1.2 <= height)
                {
                    break;
                }

                fontSize -= 0.5f;
            }

            return fontSize;
        }

        public static string? GetFontPathFromTypeface(string typefaceName)
        {
            foreach (var extension in FontSearchExtensions)
            {
                foreach (var file in EnumerateFontFiles(null, extension))
                {
                    try
                    {
                        var baseFont = BaseFont.CreateFont(file, BaseFont.IDENTITY_H, BaseFont.NOT_EMBEDDED);
                        foreach (var names in baseFont.FamilyFontName)
                        {
                            if (names.Length > 3 && names[3].StartsWith(typefaceName, StringComparison.OrdinalIgnoreCase))
                            {
                                return file;
                            }
                        }
                    }
                    catch
                    {
                    }
                }
            }

            return null;
        }

        public static List<string> GetAllFontPathFromTypeface()
        {
            var output = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var extension in FontSearchExtensions)
            {
                foreach (var file in EnumerateFontFiles(null, extension))
                {
                    output.Add(file);
                }
            }

            return output.ToList();
        }

        public static List<string> GetAllInstalledFamilies()
        {
            var families = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var extension in FontSearchExtensions)
            {
                foreach (var file in EnumerateFontFiles(null, extension))
                {
                    try
                    {
                        var baseFont = BaseFont.CreateFont(file, BaseFont.IDENTITY_H, BaseFont.NOT_EMBEDDED);
                        foreach (var names in baseFont.FamilyFontName)
                        {
                            if (names.Length > 3)
                            {
                                families.Add(names[3]);
                            }
                        }
                    }
                    catch
                    {
                    }
                }
            }

            return families.ToList();
        }

        public static List<string> AllFilesInDirctory(string? directoryPath = null, string fileExtension = "*.ttf")
        {
            return EnumerateFontFiles(directoryPath, fileExtension).ToList();
        }

        public static void RegisterAllFilesInDirctory(string? directoryPath = null, string fileExtension = "*.ttf")
        {
            foreach (string file in EnumerateFontFiles(directoryPath, fileExtension))
            {
                try
                {
                    twSharp.text.FontFactory.Register(file);
                }
                catch
                {
                }
            }
        }

        public Dictionary<string, twSharp.text.pdf.BaseFont> CreateBaseFontCache(string? directoryPath = null, string fileExtension = "*.ttf")
        {
            Dictionary<string, twSharp.text.pdf.BaseFont> dic = new(StringComparer.OrdinalIgnoreCase);

            foreach (string file in EnumerateFontFiles(directoryPath, fileExtension))
            {
                try
                {
                    twSharp.text.pdf.BaseFont baseFont = twSharp.text.pdf.BaseFont.CreateFont(file, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);
                    foreach (var name in baseFont.FamilyFontName)
                    {
                        if (name.Length > 3)
                        {
                            dic.TryAdd(name[3], baseFont);
                        }
                    }
                }
                catch
                {
                }
            }

            return dic;
        }
    }
    #endregion FontExtra
    #region twDocument
    public class twFont
    {
        public string fontName { get; set; } // Font name (usually prefixed with '/')
        public string fontSize { get; set; }
        public string fontStyle { get; set; }
        public string fontColor { get; set; }
    }
    public class twDocument : IDisposable
    {
        public PdfReader reader { get; set; }
        public PdfStamper stamper { get; set; }
        private Stream outputStream;
        private twSharp.text.Document document;
        private PdfWriter writer;
        public IFontExtra fontExtra { get; set; } = new FontExtra();
        public IJSEngine jsEngine { get; set; } = new JSEngine();
        public string basePath { get; set; } = AppContext.BaseDirectory;
        public string fontPath { get; set; } = AppContext.BaseDirectory + @"Yuanta.ttf";
        public AcroFields formFields
        {
            get
            {
                if (stamper == null)
                    throw new InvalidOperationException("Stamper is not initialized. Call OpenEdit/CreateSignature first.");
                return stamper.AcroFields;
            }
        }
        public twDocument() {
            fontExtra  = new FontExtra();
        }
        #region constructors
        /// <summary>
        /// create a twDocument instance with the intension to modify and to add digital signature.
        /// </summary>
        /// <param name="pdfFilePath"></param>
        /// <param name="ownerPass">owner password, can be null</param>
        /// <param name="outputPdfPath"></param>
        /// <param name="append">false: new signature true: append a signature</param>
        public void CreateSignature(string pdfFilePath, string ownerPass, string outputPdfPath, bool append)
        {
            reader = new PdfReader(pdfFilePath);
            outputStream = new FileStream(outputPdfPath, FileMode.Create);
            try
            {
                //stamper = PdfStamper.CreateSignature(reader, signedPdf, '\0');
                stamper = PdfStamper.CreateSignature(reader, outputStream, '\0', null, append);
            }
            catch (twSharp.text.pdf.BadPasswordException)
            {
                if (string.IsNullOrWhiteSpace(ownerPass))
                    throw;

                // Close the reader opened above before replacing it - it was never handed to a
                // stamper (CreateSignature threw before that), so nothing else will dispose it.
                reader.Close();
                reader = new PdfReader(pdfFilePath, Encoding.UTF8.GetBytes(/*"123"*/ownerPass));
                //stamper = PdfStamper.CreateSignature(reader, signedPdf, '\0');
                stamper = PdfStamper.CreateSignature(reader, outputStream, '\0', null, append);
            }
        }
        /// <summary>
        /// create a twDocument instance with the intension to modify and to add digital signature.
        /// </summary>
        /// <param name="bytes">byte[] contains the pdf to be signed or modify</param>
        /// <param name="ownerPass">owner password, can be null</param>
        /// <param name="outputPdfPath"></param>
        /// <param name="append"></param>
        public void CreateSignature(byte[] bytes, string ownerPass, string outputPdfPath, bool append)
        {
            outputStream = string.IsNullOrWhiteSpace(outputPdfPath)
                ? new MemoryStream()
                : new FileStream(outputPdfPath, FileMode.Create, FileAccess.Write, FileShare.None);

            reader = new PdfReader(bytes);
            try
            {
                //stamper = PdfStamper.CreateSignature(reader, signedPdf, '\0');
                stamper = PdfStamper.CreateSignature(reader, outputStream, '\0', null, append);
            }
            catch (twSharp.text.pdf.BadPasswordException)
            {
                if (string.IsNullOrWhiteSpace(ownerPass))
                    throw;

                reader.Close();
                reader = new PdfReader(bytes, Encoding.UTF8.GetBytes(/*"123"*/ownerPass));
                //stamper = PdfStamper.CreateSignature(reader, signedPdf, '\0');
                stamper = PdfStamper.CreateSignature(reader, outputStream, '\0', null, append);
            }
        }

        /// <summary>
        /// create a twDocument instance with the intension to modify and not to add digital signature.
        /// </summary>
        /// <param name="pdfFile">byte[] contains the pdf to be modified</param>
        /// <param name="ownerPass"></param>
        public void OpenEdit(byte[] pdfFile, string ownerPass)
        {
            outputStream = new MemoryStream();
            try
            {
                reader = new PdfReader(pdfFile);
                stamper = new PdfStamper(reader, outputStream);

            }
            catch (twSharp.text.pdf.BadPasswordException)
            {
                if (string.IsNullOrWhiteSpace(ownerPass))
                    throw;

                reader.Close();
                reader = new PdfReader(pdfFile, Encoding.UTF8.GetBytes(/*"123"*/ownerPass));
                stamper = new PdfStamper(reader, outputStream);
            }
        }

        /// <summary>
        /// create a twDocument instance with the intension to modify and not to add digital signature.
        /// </summary>
        /// <param name="pdfFilePath"></param>
        /// <param name="ownerPass"></param>
        /// <param name="outputPdfPath"></param>
        public void OpenEdit(string pdfFilePath, string ownerPass, string outputPdfPath)
        {
            outputStream = new FileStream(outputPdfPath, FileMode.Create);
            try
            {
                reader = new PdfReader(pdfFilePath);
                stamper = new PdfStamper(reader, outputStream);

            }
            catch (twSharp.text.pdf.BadPasswordException)
            {
                if (string.IsNullOrWhiteSpace(ownerPass))
                    throw;

                reader.Close();
                reader = new PdfReader(pdfFilePath, Encoding.UTF8.GetBytes(/*"123"*/ownerPass));
                stamper = new PdfStamper(reader, outputStream);
            }
        }

        public void CreateNew(string pdfFilePath)
        {
            // Step 1: Create a Document object
            document = new twSharp.text.Document();
            outputStream = new FileStream(pdfFilePath, FileMode.Create, FileAccess.Write);
            writer = PdfWriter.GetInstance(document, outputStream);
            document.Open();
        }
        //PageSize.A4
        public void CreateNew(string pdfFilePath, Rectangle pageSize, float marginLeft, float marginRight, float marginTop, float marginBottom, HeaderFooter? header, HeaderFooter? footer)
        {
            // creation of the document with a certain size and certain margins
            document = new twSharp.text.Document(pageSize, marginLeft, marginRight, marginTop, marginBottom);
            try
            {
                outputStream = new FileStream(pdfFilePath, FileMode.Create, FileAccess.Write);
                // creation of the different writers
                // HtmlWriter.GetInstance(document , System.out);
                writer = PdfWriter.GetInstance(document, outputStream);

                // we define a header and a footer
                //HeaderFooter header = new HeaderFooter(new Phrase("This is a header."), false);
                //HeaderFooter footer = new HeaderFooter(new Phrase("This is page "), new Phrase("."));
                if (footer != null) footer.Alignment = twSharp.text.HeaderFooter.ALIGN_CENTER;
                document.Header = header;
                document.Footer = footer;
                // we open the document for writing
                document.Open();
                // document.Add(new Paragraph("Hello world"));
            }
            catch (DocumentException de)
            {
                Console.Error.WriteLine(de.Message);
            }

        }
        public void CreateNew(Rectangle pageSize, float marginLeft, float marginRight, float marginTop, float marginBottom, HeaderFooter? header, HeaderFooter? footer)
        {
            // creation of the document with a certain size and certain margins
            document = new twSharp.text.Document(pageSize, marginLeft, marginRight, marginTop, marginBottom);
            try
            {
                outputStream = new MemoryStream();
                // creation of the different writers
                // HtmlWriter.GetInstance(document , System.out);
                writer = PdfWriter.GetInstance(document, outputStream);

                // we define a header and a footer
                //HeaderFooter header = new HeaderFooter(new Phrase("This is a header."), false);
                //HeaderFooter footer = new HeaderFooter(new Phrase("This is page "), new Phrase("."));
                if (footer != null) footer.Alignment = twSharp.text.HeaderFooter.ALIGN_CENTER;
                document.Header = header;
                document.Footer = footer;
                // we open the document for writing
                document.Open();
                // document.Add(new Paragraph("Hello world"));
            }
            catch (DocumentException de)
            {
                Console.Error.WriteLine(de.Message);
            }

        }

        #endregion constructors
        #region signature
        public string strReason { get; set; } = "Test Signing PDFSigner";
        public string strLocation { get; set; } = "Taipei";
        public string strContact { get; set; } = "myemail@example.com";
        public string strName { get; set; } = "author";
        public bool invisible { get; set; } = false;
        public int estimateContentSize { get; set; } = 15000;
        // NOTE: this method (and SignPdfDetachedField below) predates TwPdfSigningService.cs and has two
        // known issues TwPdfSigningService.SignDetached was written specifically to avoid: it always signs
        // page 1 (no page parameter - see the hardcoded "1" in SetVisibleSignature below), and it relies on
        // this class's CreateSignature(byte[], ...), whose outputStream is `new MemoryStream(bytes)` - a
        // fixed, non-expandable buffer that throws NotSupportedException once the signature dictionary makes
        // the output larger than the input. Confirmed unused by NIECheck/NIBankECheck (TwPdfSigningService is
        // the wired-up path) - kept here rather than deleted in case something still depends on it, but new
        // code should use TwPdfSigningService.DigitalSign/DigitalSignBytes instead.
        public void SignPdfDetached(string certPath, string certPass, twSharp.text.Rectangle rectangleF, twSharp.text.Font? font, bool invisible = false)
        {
            AcroFields acroFields = reader.AcroFields;
            // 獲取所有簽章域
            var signatureNames = acroFields.GetSignatureNames();

            // Step 2: Load the certificate
            X509Certificate2 cert = new X509Certificate2(certPath, certPass);
            // Convert X509Certificate2 (signer's certificate) to BouncyCastle X509Certificate
            Org.BouncyCastle.X509.X509Certificate bcSignerCert0 = DotNetUtilities.FromX509Certificate(cert);
            // Retrieve the public key from the certificate
            Org.BouncyCastle.Crypto.Parameters.RsaKeyParameters rsaPublicKey = (Org.BouncyCastle.Crypto.Parameters.RsaKeyParameters)bcSignerCert0.GetPublicKey();
            // Get the modulus (N) of the RSA key, which determines the key length
            int rsaKeyLength = rsaPublicKey.Modulus.BitLength;

            // Get the signature algorithm used for the certificate
            string signatureAlgorithm = bcSignerCert0.SigAlgName; // Example: "SHA256withRSA"
                                                                  // Determine the hash length based on the algorithm
                                                                  //CmsSignedDataGenerator csdg;
            string csdg;
            //CmsSignedDataGenerator.DigestSha256
            if (signatureAlgorithm.Contains("SHA1"))
            {
                csdg = CmsSignedDataGenerator.DigestSha1; // SHA-1 produces a 160-bit hash
            }
            else if (signatureAlgorithm.Contains("SHA-256"))
            {
                csdg = CmsSignedDataGenerator.DigestSha256; // SHA-256 produces a 256-bit hash
            }
            else if (signatureAlgorithm.Contains("SHA-384"))
            {
                csdg = CmsSignedDataGenerator.DigestSha384; // SHA-384 produces a 384-bit hash
            }
            else if (signatureAlgorithm.Contains("SHA-512"))
            {
                csdg = CmsSignedDataGenerator.DigestSha512; // SHA-512 produces a 512-bit hash
            }
            else
            {
                csdg = CmsSignedDataGenerator.DigestSha256;
                //throw new Exception("Unsupported hash algorithm");
            }

            // Extract the private key and certificate chain from the PFX file

            Pkcs12Store store;
            using (FileStream fs = new FileStream(certPath, FileMode.Open, FileAccess.Read))
            {
                store = new Pkcs12Store(fs, certPass.ToCharArray());
                // Use the store object as needed
            }

            //Pkcs12Store store = new Pkcs12Store(new FileStream(certPath, FileMode.Open, FileAccess.Read), certPass.ToCharArray());
            // Find the alias (certificate entry)
            string alias = null;
            foreach (string currentAlias in store.Aliases)
            {
                if (store.IsKeyEntry(currentAlias))
                {
                    alias = currentAlias;
                    break;
                }
            }
            AsymmetricKeyEntry keyEntry = store.GetKey(alias);
            X509CertificateEntry[] certificateChain = store.GetCertificateChain(alias);

            Org.BouncyCastle.X509.X509Certificate signingCert = certificateChain[0].Certificate;
            AsymmetricKeyParameter privateKey = keyEntry.Key;

            // Step 3: Extract private key and certificate
            //AsymmetricKeyParameter privateKey = GetPrivateKey(privateKeyPath);
            X509Certificate2 signerCert = new X509Certificate2(certPath, certPass);
            // Step 4: Create BouncyCastle certificate
            Org.BouncyCastle.X509.X509Certificate bcSignerCert = DotNetUtilities.FromX509Certificate(signerCert);

            // Step 5: Create CMS signer and signed attributes (detached mode)
            CmsSignedDataGenerator generator = new CmsSignedDataGenerator();
            //generator.AddSigner(privateKey, bcSignerCert, CmsSignedDataGenerator.DigestSha256);

            generator.AddSigner(privateKey, bcSignerCert, csdg /*CmsSignedDataGenerator.DigestSha1*/);

            // Step 6: Add certificates to CMS generator
            X509CertificateEntry[] chain = store.GetCertificateChain(alias);//certificateChain
            Org.BouncyCastle.X509.X509Certificate[] bcCertChain = new Org.BouncyCastle.X509.X509Certificate[chain.Length + 1];
            //ICipherParameters privateKey = keyEntry.Key;
            bcCertChain[0] = bcSignerCert;
            for (int k = 0; k < chain.Length; ++k)
            {
                bcCertChain[k + 1] = chain[k].Certificate;
            }
            // Add the certificate chain
            var certList = new List<Org.BouncyCastle.X509.X509Certificate>(bcCertChain);
            Org.BouncyCastle.X509.Store.X509CollectionStoreParameters storeParams = new Org.BouncyCastle.X509.Store.X509CollectionStoreParameters(certList);
            Org.BouncyCastle.X509.Store.IX509Store certs = Org.BouncyCastle.X509.Store.X509StoreFactory.Create(
                "CERTIFICATE/COLLECTION", storeParams);

            generator.AddCertificates(certs);

            // Step 8: Set the signature appearance (visual representation, if needed)
            PdfSignatureAppearance appearance = stamper.SignatureAppearance;
            if (invisible == false)
                appearance.SetVisibleSignature(rectangleF, 1, $"Signature[{signatureNames.Count + 1}]");
            else appearance.SetVisibleSignature(new twSharp.text.Rectangle(0, 0, 0, 0), 1, $"Signature[{signatureNames.Count + 1}]"); // Invisible signature

            // Step 9: Create the PdfSignature object and setup details
            PdfSignature pdfSignature = new PdfSignature(PdfName.ADOBE_PPKLITE, PdfName.ADBE_PKCS7_DETACHED);
            pdfSignature.Reason = strReason/*"Test Signing"*/;
            pdfSignature.Location = strLocation/*"My Location"*/;
            pdfSignature.Contact = strContact;//"myemail@example.com";
            pdfSignature.Name = strName;
            pdfSignature.Date = new PdfDate(DateTime.UtcNow); // Use UTC time for signing

            // Attach the signature object to the appearance
            appearance.CryptoDictionary = pdfSignature;
            // Reserve space in the PDF for the signature
            int estimatedSize = estimateContentSize/*15000*/;// 8192;
            Hashtable exclusionSizes = new Hashtable();
            exclusionSizes.Add(PdfName.CONTENTS, estimatedSize * 2 + 2);

            appearance.Layer2Font = font;

            appearance.SetCrypto(keyEntry.Key, bcCertChain, null, PdfName.ADOBE_PPKLITE);

            appearance.PreClose(exclusionSizes);

            // Step 10: get the range of data to be signed

            byte[] rangeByte;
            Stream rangeStream = appearance.RangeStream;
            using (MemoryStream memoryStream = new MemoryStream())
            {
                // Read the content of the stream into a buffer and write to memory stream
                byte[] buffer = new byte[8192]; // Read in chunks of 8 KB
                int bytesRead;

                while ((bytesRead = rangeStream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    memoryStream.Write(buffer, 0, bytesRead);
                }

                // Convert memory stream to byte array
                rangeByte = memoryStream.ToArray();
            }
            CmsProcessableByteArray pdfContent = new CmsProcessableByteArray(rangeByte);

            // Step 11: Create the detached signature
            CmsSignedData signedData = generator.Generate(pdfContent, false);

            // Step 12: Add the signature to the PDF content

            byte[] signatureBytes = signedData.GetEncoded();
            byte[] paddedSignature = new byte[estimatedSize];
            Array.Copy(/*signedBytes*/signatureBytes, 0, paddedSignature, 0, signatureBytes.Length);
            PdfString pdfSignatureString = new PdfString(paddedSignature);
            pdfSignatureString.SetHexWriting(true);

            // Update the signature content in the PDF
            PdfDictionary dic2 = new PdfDictionary();
            dic2.Put(PdfName.CONTENTS, new PdfString(paddedSignature).SetHexWriting(true));
            appearance.Close(dic2);

            // stamper.Close(); redundant
            //reader.Close();
        }
        public void SignPdfDetachedField(string fieldNameTarget, string certPath, string certPass, twSharp.text.Font? font, bool invisible = false)
        {

            AcroFields acroFields = reader.AcroFields;
            AcroFields.Item field = formFields.GetFieldItem(fieldNameTarget);
            float[] fieldPosition = new float[0];
            int nWidgets = 0;
            if (field != null)
            {
                fieldPosition = GetFieldPositions(fieldNameTarget);
                nWidgets = fieldPosition.Count() / 5;
            }
            // 獲取所有簽章域
            var signatureNames = acroFields.GetSignatureNames();

            // Step 2: Load the certificate
            X509Certificate2 cert = new X509Certificate2(certPath, certPass);
            // Convert X509Certificate2 (signer's certificate) to BouncyCastle X509Certificate
            Org.BouncyCastle.X509.X509Certificate bcSignerCert0 = DotNetUtilities.FromX509Certificate(cert);
            // Retrieve the public key from the certificate
            Org.BouncyCastle.Crypto.Parameters.RsaKeyParameters rsaPublicKey = (Org.BouncyCastle.Crypto.Parameters.RsaKeyParameters)bcSignerCert0.GetPublicKey();
            // Get the modulus (N) of the RSA key, which determines the key length
            int rsaKeyLength = rsaPublicKey.Modulus.BitLength;

            // Get the signature algorithm used for the certificate
            string signatureAlgorithm = bcSignerCert0.SigAlgName; // Example: "SHA256withRSA"
                                                                  //CmsSignedDataGenerator csdg;
            string csdg;
            //CmsSignedDataGenerator.DigestSha256
            if (signatureAlgorithm.Contains("SHA1"))
            {
                csdg = CmsSignedDataGenerator.DigestSha1; // SHA-1 produces a 160-bit hash
            }
            else if (signatureAlgorithm.Contains("SHA-256"))
            {
                csdg = CmsSignedDataGenerator.DigestSha256; // SHA-256 produces a 256-bit hash
            }
            else if (signatureAlgorithm.Contains("SHA-384"))
            {
                csdg = CmsSignedDataGenerator.DigestSha384; // SHA-384 produces a 384-bit hash
            }
            else if (signatureAlgorithm.Contains("SHA-512"))
            {
                csdg = CmsSignedDataGenerator.DigestSha512; // SHA-512 produces a 512-bit hash
            }
            else
            {
                csdg = CmsSignedDataGenerator.DigestSha256;
                //throw new Exception("Unsupported hash algorithm");
            }

            // Extract the private key and certificate chain from the PFX file

            Pkcs12Store store;
            using (FileStream fs = new FileStream(certPath, FileMode.Open, FileAccess.Read))
            {
                store = new Pkcs12Store(fs, certPass.ToCharArray());
                // Use the store object as needed
            }

            //Pkcs12Store store = new Pkcs12Store(new FileStream(certPath, FileMode.Open, FileAccess.Read), certPass.ToCharArray());
            // Find the alias (certificate entry)
            string alias = null;
            foreach (string currentAlias in store.Aliases)
            {
                if (store.IsKeyEntry(currentAlias))
                {
                    alias = currentAlias;
                    break;
                }
            }
            AsymmetricKeyEntry keyEntry = store.GetKey(alias);
            X509CertificateEntry[] certificateChain = store.GetCertificateChain(alias);

            Org.BouncyCastle.X509.X509Certificate signingCert = certificateChain[0].Certificate;
            AsymmetricKeyParameter privateKey = keyEntry.Key;

            // Step 3: Extract private key and certificate
            //AsymmetricKeyParameter privateKey = GetPrivateKey(privateKeyPath);
            X509Certificate2 signerCert = new X509Certificate2(certPath, certPass);
            // Step 4: Create BouncyCastle certificate
            Org.BouncyCastle.X509.X509Certificate bcSignerCert = DotNetUtilities.FromX509Certificate(signerCert);

            // Step 5: Create CMS signer and signed attributes (detached mode)
            CmsSignedDataGenerator generator = new CmsSignedDataGenerator();
            //generator.AddSigner(privateKey, bcSignerCert, CmsSignedDataGenerator.DigestSha256);

            generator.AddSigner(privateKey, bcSignerCert, csdg /*CmsSignedDataGenerator.DigestSha1*/);

            // Step 6: Add certificates to CMS generator
            X509CertificateEntry[] chain = store.GetCertificateChain(alias);//certificateChain
            Org.BouncyCastle.X509.X509Certificate[] bcCertChain = new Org.BouncyCastle.X509.X509Certificate[chain.Length + 1];
            //ICipherParameters privateKey = keyEntry.Key;
            bcCertChain[0] = bcSignerCert;
            for (int k = 0; k < chain.Length; ++k)
            {
                bcCertChain[k + 1] = chain[k].Certificate;
            }
            // Add the certificate chain
            var certList = new List<Org.BouncyCastle.X509.X509Certificate>(bcCertChain);
            Org.BouncyCastle.X509.Store.X509CollectionStoreParameters storeParams = new Org.BouncyCastle.X509.Store.X509CollectionStoreParameters(certList);
            Org.BouncyCastle.X509.Store.IX509Store certs = Org.BouncyCastle.X509.Store.X509StoreFactory.Create(
                "CERTIFICATE/COLLECTION", storeParams);

            generator.AddCertificates(certs);

            // Step 8: Set the signature appearance (visual representation, if needed)
            PdfSignatureAppearance appearance = stamper.SignatureAppearance;
            for (int k = 0; k < nWidgets; k++)
            {
                if (invisible == false)
                    appearance.SetVisibleSignature(new twSharp.text.Rectangle(fieldPosition[k * 5 + 1], fieldPosition[k * 5 + 2], fieldPosition[k * 5 + 3], fieldPosition[k * 5 + 4]),
                        (int)fieldPosition[k * 5], $"Signature[{signatureNames.Count + 1}]");
                else appearance.SetVisibleSignature(new twSharp.text.Rectangle(0, 0, 0, 0), (int)fieldPosition[k * 5], $"Signature[{signatureNames.Count + 1}]"); // Invisible signature
            }
            // Step 9: Create the PdfSignature object and setup details
            PdfSignature pdfSignature = new PdfSignature(PdfName.ADOBE_PPKLITE, PdfName.ADBE_PKCS7_DETACHED);
            pdfSignature.Reason = strReason/*"Test Signing"*/;
            pdfSignature.Location = strLocation/*"My Location"*/;
            pdfSignature.Contact = strContact;//"myemail@example.com";
            pdfSignature.Name = strName;
            pdfSignature.Date = new PdfDate(DateTime.UtcNow); // Use UTC time for signing

            // Attach the signature object to the appearance
            appearance.CryptoDictionary = pdfSignature;
            // Reserve space in the PDF for the signature
            int estimatedSize = estimateContentSize/*15000*/;// 8192;
            Hashtable exclusionSizes = new Hashtable();
            exclusionSizes.Add(PdfName.CONTENTS, estimatedSize * 2 + 2);

            appearance.Layer2Font = font;

            appearance.SetCrypto(keyEntry.Key, bcCertChain, null, PdfName.ADOBE_PPKLITE);

            appearance.PreClose(exclusionSizes);

            // Step 10: get the range of data to be signed

            byte[] rangeByte;
            Stream rangeStream = appearance.RangeStream;
            using (MemoryStream memoryStream = new MemoryStream())
            {
                // Read the content of the stream into a buffer and write to memory stream
                byte[] buffer = new byte[8192]; // Read in chunks of 8 KB
                int bytesRead;

                while ((bytesRead = rangeStream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    memoryStream.Write(buffer, 0, bytesRead);
                }

                // Convert memory stream to byte array
                rangeByte = memoryStream.ToArray();
            }
            CmsProcessableByteArray pdfContent = new CmsProcessableByteArray(rangeByte);

            // Step 11: Create the detached signature
            CmsSignedData signedData = generator.Generate(pdfContent, false);

            // Step 12: Add the signature to the PDF content

            byte[] signatureBytes = signedData.GetEncoded();
            byte[] paddedSignature = new byte[estimatedSize];
            Array.Copy(/*signedBytes*/signatureBytes, 0, paddedSignature, 0, signatureBytes.Length);
            PdfString pdfSignatureString = new PdfString(paddedSignature);
            pdfSignatureString.SetHexWriting(true);

            // Update the signature content in the PDF
            PdfDictionary dic2 = new PdfDictionary();
            dic2.Put(PdfName.CONTENTS, new PdfString(paddedSignature).SetHexWriting(true));
            appearance.Close(dic2);

            // stamper.Close(); redundant
            //reader.Close();
        }
        #endregion signature
        #region stamp
        public void AddRubberStampFieldEx(string text, string FieldName, string fontface = "標楷體")
        {
            PdfReader pdfReader = reader;
            PdfStamper pdfStamper = stamper;
            // Load the form document
            PdfReader formReader = reader;

            if (!formFields.Fields.ContainsKey(FieldName)) return;

            // Get the field's page
            //AcroFields.FieldPosition fieldPosition = formFields.GetFieldPositions(FieldName)[0];
            // [page, llx, lly, urx, ury]
            var fieldPosition = formFields.GetFieldPositions(FieldName);

            int nWidgets = fieldPosition.Count() / 5;
            for (int i = 0; i < nWidgets; i++)
            {
                int pageIndex = (int)fieldPosition[i*5];
                if (pageIndex < 0) return;
                PdfContentByte canvas = pdfStamper.GetOverContent(pageIndex);
                // Get the field's position
                Rectangle rectangle = new Rectangle(fieldPosition[i * 5 + 1], fieldPosition[i * 5 + 2], fieldPosition[i * 5 + 3], fieldPosition[i * 5 + 4]);

                float fCenteX = (fieldPosition[i * 5 + 1] + fieldPosition[i * 5 + 3]) / 2;
                float fCenteY = (fieldPosition[i * 5 + 2] + fieldPosition[i * 5 + 4]) / 2;

                RectangleF rectangle1 = new RectangleF(rectangle.Left, rectangle.Top, rectangle.Width, rectangle.Height);
                twSharp.text.pdf.BaseFont baseFont = fontExtra.GetBaseFont(fontface/*"標楷體"*/);

                twSharp.text.Font font1 = new twSharp.text.Font(baseFont, 12f, Font.ITALIC, twSharp.text.Color.BLACK);
                twSharp.text.Font font12 = new twSharp.text.Font(baseFont, 9f, Font.BOLD, twSharp.text.Color.BLACK);

                string sText = text /*+ "\n"*/;
                DateTime dt = DateTime.Now;
                string sDate = (dt.Year - 1911).ToString() + "/" + dt.ToString("MM/dd HH:mm");

                float width = 48;
                float height = 16;
                Rectangle rectStampstd = new(0, 0, width, height);
                rectStampstd.Left = 0 + fCenteX - width / 2;
                rectStampstd.Bottom = 0 + fCenteY - height / 2;
                rectStampstd.Right = fCenteX + width / 2;//119;// 225;/*150*//*;*/
                rectStampstd.Top = fCenteY + height / 2; // 40;// 75;//13

                // Draw the rubber stamp
                twSharp.text.pdf.PdfTemplate template = canvas.CreateTemplate(width, height);

                var customColor = new Color(255, 47, 47);
                // Add the rounded rectangle shape for the rubber stamp
                template.RoundRectangle(0, 0, width, height, 5);
                //template.SetColorStroke(twSharp.text.Color.RED);
                //template.SetColorFill(twSharp.text.Color.GREEN);
                template.SetColorStroke(customColor);
                template.SetColorFill(customColor);
                template.Stroke();

                // Add the text and date to the stamp
                template.BeginText();
                Rectangle rectangleText = new Rectangle(rectStampstd.Left, (rectStampstd.Height) * 0.4f + rectStampstd.Bottom, rectStampstd.Right, rectStampstd.Top);
                Rectangle rectangleDate = new Rectangle(rectStampstd.Left, rectStampstd.Bottom, rectStampstd.Right, (rectangle.Height) * 0.4f + rectStampstd.Bottom);
                //////////////////initial guess of font height
                double ratio = (rectangleText.Height / 12.0f);
                if (ratio <= 1) ratio = Math.Sqrt(ratio); else ratio = Math.Log10(ratio * 10.0f);
                float fontHeightText = (float)(11.0f * ratio);  // initial guess of font height
                float fontHeightDate = fontHeightText * 0.66f;

                float fontsizeText = fontExtra.CalculateFontSizeToFit0(sText, fontface, rectangleText.Width, rectangleText.Height, /*float initialHeight = 12*/fontHeightText, /*float minFontHeight =*/ 4);
                float fontsizeDate = fontExtra.CalculateFontSizeToFit0(sDate, fontface/*"標楷體"*/, rectangleDate.Width, rectangleDate.Height, /*float initialHeight = 12*/fontHeightDate, /*float minFontHeight =*/ 4.0f * 0.66f);
                template.SetFontAndSize(baseFont, /*12f*/fontsizeText);

                Phrase phrase = new Phrase(sText, new Font(baseFont, fontsizeText, Font.BOLD));
                ColumnText.ShowTextAligned(template, Element.ALIGN_CENTER, phrase, width / 2, height * 0.62f, 0);

                /// template.ShowTextAligned(Element.ALIGN_CENTER, sText, width / 2, height * 0.62f, 0);
                template.SetFontAndSize(baseFont, fontsizeDate);
                template.ShowTextAligned(Element.ALIGN_CENTER, sDate, width / 2, height * 0.15f, 0);
                template.EndText();

                PdfAnnotation rubberStamp = PdfAnnotation.CreateStamp(pdfStamper.Writer, /*rectangle*/rectStampstd, "", "RubberStamp");
                rubberStamp.SetAppearance(PdfAnnotation.APPEARANCE_NORMAL, template);
                pdfStamper.AddAnnotation(rubberStamp, pageIndex);
            }
        }
        public void AddRubberStampFieldSVGNoUse(string strSVG, string FieldName/*, string fontface = "標楷體"*/)
        {
            var oneSVG = new OneSVG();
            var svgReader0 = new twGraphics.SvgReader(new System.IO.StringReader(strSVG), oneSVG.currentDPI); ;
            var graphic0 = svgReader0.Graphic;
            var bounds = graphic0.ViewBox;

            var svg = new SkiaSharp.Extended.Svg.SKSvg();
            //var svg = new SkiaSharp.SKSvg();
           
                // Load the SVG content
            using (var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(strSVG)))
            {
                svg.Load(stream);
            }

            // Get the entire SVG bounds
            var svgBounds = svg.CanvasSize;

            // at oneSVG.currentDPI
            (float XMin, float XMax, float YMin, float YMax) bound = oneSVG.GetSvgBound(strSVG);

            
            PdfReader pdfReader = reader;
            PdfStamper pdfStamper = stamper;
            // Load the form document
            PdfReader formReader = reader;

            if (!formFields.Fields.ContainsKey(FieldName)) return;

            // Get the field's page
            //AcroFields.FieldPosition fieldPosition = formFields.GetFieldPositions(FieldName)[0];
            // [page, llx, lly, urx, ury]
            var fieldPosition = formFields.GetFieldPositions(FieldName);

            int nWidgets = fieldPosition.Count() / 5;
            for (int i = 0; i < nWidgets; i++)
            {
                int pageIndex = (int)fieldPosition[i * 5];
                if (pageIndex < 0) return;
                PdfContentByte /*canvas*/contentByte = pdfStamper.GetOverContent(pageIndex);
                byte[] byteArraySVG = Encoding.UTF8.GetBytes(strSVG);
                // Get the field's position
                twSharp.text.Rectangle rectangleField = new twSharp.text.Rectangle(fieldPosition[i * 5 + 1], fieldPosition[i * 5 + 2], fieldPosition[i * 5 + 3], fieldPosition[i * 5 + 4]);
                float fCenteX = (fieldPosition[i * 5 + 1] + fieldPosition[i * 5 + 3]) / 2;
                float fCenteY = (fieldPosition[i * 5 + 2] + fieldPosition[i * 5 + 4]) / 2;
                using (MemoryStream svgStream = new MemoryStream(byteArraySVG))
                {
                    // mapping svg user unit to pdf unit(72 dpi0 
                    // mapping to viewing window  based on width and height on svg



                    var dpiSvg = CalculateDpiFromSvg(strSVG);

                    float ratioX = 1f;
                    float ratioY = 1f;
                    float ratioXY = ratioY < ratioX ? ratioY : ratioX;
                    twGraphics.Graphic graphic;
                    twGraphics.Size graphicSize;
                    if (dpiSvg.Width <= 0 || dpiSvg.Height <= 0)
                    {
                        var svgReader = new twGraphics.SvgReader(svgStream, 200/*72.0f*/, /*Brush defaultBrush =*/ null, /*Font defaultFont =*/ null);
                        graphic = svgReader.Graphic;
                        graphicSize = graphic.Size;

                        ratioX = rectangleField.Width / (float)graphicSize.Width;
                        ratioY = rectangleField.Height / (float)graphicSize.Height;
                        ratioXY = ratioY < ratioX ? ratioY : ratioX;
                    }
                    else
                    {
                        //ratioX = 72.0f / dpiSvg.Width;
                        //ratioY = 72.0f / dpiSvg.Height;
                        //ratioXY = ratioY < ratioX ? ratioY : ratioX;
                    
                    //var dpiSuze = GetPdfPageResolution(i, int targetWidthPixels, int targetHeightPixels);

                        var svgReader = new twGraphics.SvgReader(svgStream, 200/*72.0f*/, /*Brush defaultBrush =*/ null, /*Font defaultFont =*/ null);
                        graphic = svgReader.Graphic;
                        graphicSize = graphic.Size;

                        ratioX = rectangleField.Width / (float)graphicSize.Width;
                        ratioY = rectangleField.Height / (float)graphicSize.Height;
                        ratioXY = ratioY < ratioX ? ratioY : ratioX;
                    }

                    var template = contentByte.CreateTemplate((float)graphicSize.Width, (float)graphicSize.Height);

                    var canvas = new twCanvas(fontExtra);

                    canvas.pdfTemplate = template;
                    canvas.pdfReader = reader;
                    canvas.pdfStamper = stamper;
                    canvas.pageSize = new twSharp.text.Rectangle(0, 0, template.Width - 1, template.Height - 1);
                    canvas.nPage = (int)fieldPosition[i * 5];
                    graphic.Draw(canvas);
                    //contentByte.AddTemplate(canvas.pdfTemplate, fieldPosition[i * 5+1], fieldPosition[i * 5 + 2]);

                    float ty = (float)graphic.Size.Height* ratioXY;
                    float tx = (float)graphic.Size.Width * ratioXY;
                    float lly = fCenteY - ty / 2;
                    float llx= fCenteX - tx / 2;


                    contentByte.AddTemplate(canvas.pdfTemplate, ratioXY, 0, 0, ratioXY, llx, lly);
                    //contentByte.AddTemplate(canvas.pdfTemplate, ratioXY, 0,0, ratioXY, fieldPosition[i * 5 + 1], fieldPosition[i * 5 + 2]);
                    //AddTemplate(template, 1, 0, 0, 1, x, y);
                    //contentByte.AddTemplate(template, 1/ratioXY, 0, 0, 1/ratioXY, fCenteX - (float)(graphicSize.Width * 0.5), fCenteY - (float)(graphicSize.Height * 0.5));
                }
            }
        }
        public void AddRubberStampFieldSVG(string strSVG, string FieldName/*, string fontface = "標楷體"*/)
        {
            var oneSVG = new OneSVG();
            var svgReader0 = new twGraphics.SvgReader(new System.IO.StringReader(strSVG), oneSVG.currentDPI); ;
            var graphic0 = svgReader0.Graphic;
            var viewboxbound = graphic0.ViewBox;

            var svg = new SkiaSharp.Extended.Svg.SKSvg();
            //var svg = new SkiaSharp.SKSvg();

            // Load the SVG content
            using (var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(strSVG)))
            {
                svg.Load(stream);
            }

            // Get the entire SVG bounds
            var svgBounds = svg.CanvasSize;

            var t = graphic0.Transform;


            //////////////
            /*
           <svg width = '2in' height = '2in' viewBox = '10 5 640 640'
                xmlns='http://www.w3.org/2000/svg'>
              <polygon points='100,10 40,198 190,78 10,78 160,198' 
                style='fill:lime;stroke:purple;stroke-width:5;fill-rule:evenodd;' />
            </svg>";
            */

            // at oneSVG.currentDPI
            (float XMin, float XMax, float YMin, float YMax) bound = oneSVG.GetSvgBound(strSVG); // 10 190 10 198
            float boundCenterX = (bound.XMax + bound.XMin)/2;
            float boundCenterY = (bound.YMax + bound.YMin) / 2;
            
            twGraphics.Point boundCenterPt = new(boundCenterX, boundCenterY); // 48, 53.76  45 49.5

            float viewboxCenterX = (float)viewboxbound.Center.X; // 330
            float viewboxCenterY = (float)viewboxbound.Center.Y; // 325


            twGraphics.Point viewboxCenterPt = new(viewboxCenterX, viewboxCenterY); // 160 160

            float boundCenterXL = (float)boundCenterX - (float)viewboxbound.Left;
            float boundCenterYL = (float)boundCenterY - (float)viewboxbound.Bottom;
            boundCenterYL = -boundCenterYL;
            twGraphics.Point boundCenterLPt = new(boundCenterXL, boundCenterYL);
           
            viewboxCenterPt = t.TransformPoint(viewboxCenterPt);  // 160, 160
            boundCenterPt = t.TransformPoint(boundCenterPt);  // 48, 63.36 ... 45 49.5
            boundCenterLPt = t.TransformPoint(boundCenterLPt); // 42, 253.44

            twGraphics.Point boundMin = new(bound.XMin, bound.YMin);
            //boundMin = t.TransformPoint(boundMin);
            twGraphics.Point boundMax = new(bound.XMax, bound.YMax);
            //boundMax = t.TransformPoint(boundMax);
            twGraphics.Point boundCenter = new((boundMin.X + boundMax.X)/2, (boundMin.Y + boundMax.Y) / 2); // 48  63.36

            twGraphics.Point LLpt = new(10 , 5);
            twGraphics.Point LLpt1 = t.TransformPoint(LLpt); 


            PdfReader pdfReader = reader;
            PdfStamper pdfStamper = stamper;
            // Load the form document
            PdfReader formReader = reader;

            if (!formFields.Fields.ContainsKey(FieldName)) return;

            // Get the field's page
            //AcroFields.FieldPosition fieldPosition = formFields.GetFieldPositions(FieldName)[0];
            // [page, llx, lly, urx, ury]
            var fieldPosition = formFields.GetFieldPositions(FieldName);

            int nWidgets = fieldPosition.Count() / 5;
            for (int i = 0; i < nWidgets; i++)
            { /// for each widget, try to get a scale transform and translaie
                twGraphics.Transform tscale = twGraphics.Transform.Scale(72f / oneSVG.currentDPI, 72f / oneSVG.currentDPI);
                
                //twGraphics.Transform tcenter = twGraphics.Translate(double x, double y);

                int pageIndex = (int)fieldPosition[i * 5];
                if (pageIndex < 0) return;
                PdfContentByte contentByte = pdfStamper.GetOverContent(pageIndex);
                byte[] byteArraySVG = Encoding.UTF8.GetBytes(strSVG);
                // Get the field's position w.r.t ll
                twSharp.text.Rectangle rectangleField = new twSharp.text.Rectangle(fieldPosition[i * 5 + 1], fieldPosition[i * 5 + 2], fieldPosition[i * 5 + 3], fieldPosition[i * 5 + 4]);
                float fieldCenteX = (fieldPosition[i * 5 + 1] + fieldPosition[i * 5 + 3]) / 2 - fieldPosition[i * 5 + 1];
                float fieldCenteY = (fieldPosition[i * 5 + 2] + fieldPosition[i * 5 + 4]) / 2 - fieldPosition[i * 5 + 2];

                // ll
                float fieldLLX = fieldPosition[i * 5 + 1];
                float fieldLLY = fieldPosition[i * 5 + 2];

                //320 320
                //var template = contentByte.CreateTemplate((float)graphic0.Size.Width, (float)graphic0.Size.Height);
                var template = contentByte.CreateTemplate((float)viewboxbound.Width, (float)viewboxbound.Height);
                var canvas = new twCanvas(fontExtra);
                canvas.pdfTemplate = template;
                canvas.pdfReader = reader;
                canvas.pdfStamper = stamper;
                canvas.pageSize = new twSharp.text.Rectangle(0, 0, template.Width - 1, template.Height - 1);
                canvas.nPage = (int)fieldPosition[i * 5];
                graphic0.Draw(canvas);

                //float ratioX = 72f / oneSVG.currentDPI;
                //float ratioY = 72f / oneSVG.currentDPI;

                //float ratioX = 72f / oneSVG.currentDPI;
                //float ratioY = 72f / oneSVG.currentDPI;
                float dpix = template.Width/(svgBounds.Width / oneSVG.currentDPI);
                float dpiy = template.Height / (svgBounds.Height / oneSVG.currentDPI);

                float ratioX = 72f / dpix;
                float ratioY = 72f / dpiy;

                float ratioXY = ratioY < ratioX ? ratioY : ratioX;

                float ty = (float)graphic0.Size.Height * ratioXY;  // 144 pdf
                float tx = (float)graphic0.Size.Width * ratioXY;  // 144 pdf
                //float dy = ((float)graphic0.Size.Height - (float)(boundCenter.Y)) * ratioXY;  // 115.48
                float dy = ((float)template.Height - (float)(boundCenter.Y)) * ratioXY;  // 115.48
                float dx = (float)(boundCenter.X) * ratioXY;  // 21.59
                float dy1 = fieldCenteY - dy;
                float dx1 = fieldCenteX - dx;

                float lly = fieldLLY + dy1;
                float llx = fieldLLX + dx1;

                //float lly = fieldLLY + (fieldCenteY - dy/*((float)graphic0.Size.Height-(float)(boundCenter.Y)) * ratioXY)*/);  //pdf coor  297   148.2
                //float llx = fieldLLX + (fieldCenteX - dx/*(float)(boundCenter.X) * ratioXY*/) ;  //413  // 119.7

                //float lly = fieldLLY;  //pdf coor
               // float llx = fieldLLX;
                contentByte.AddTemplate(canvas.pdfTemplate, ratioXY, 0, 0, ratioXY, llx, lly);
            }
        }


        private SizeF GetPdfPageResolution(int pageNumber, int targetWidthPixels, int targetHeightPixels)
        {
                var pageSize = reader.GetPageSize(pageNumber);
                // Width and Height in points
                float widthPoints = pageSize.Width;
                float heightPoints = pageSize.Height;

                // Convert points to inches (1 point = 1/72 inch)
                float widthInches = widthPoints / 72;
                float heightInches = heightPoints / 72;

                // Calculate DPI
                float dpiWidth = targetWidthPixels / widthInches;
                float dpiHeight = targetHeightPixels / heightInches;
                SizeF sizeF = new SizeF(dpiWidth, dpiHeight);
                return sizeF;
        }
        private SizeF CalculateDpiFromSvg(string svgContent)
        {
            // Parse the SVG using XDocument to access attributes
            XDocument svgDoc = XDocument.Parse(svgContent);
            XElement svgElement = svgDoc.Root;

            // Get 'viewBox' attribute and parse its values
            string viewBox = svgElement.Attribute("viewBox")?.Value;
            if (viewBox == null)
            {
                //Console.WriteLine("No viewBox found in SVG.");
                return new SizeF(0,0);
            }

            // Split viewBox into coordinates
            var viewBoxValues = viewBox.Split(' ');
            float viewBoxWidth = float.Parse(viewBoxValues[2]);
            float viewBoxHeight = float.Parse(viewBoxValues[3]);



            // Get 'width' and 'height' attributes and convert them to inches if specified in inches
            float svgWidth = ParseDimension(svgElement.Attribute("width")?.Value);
            float svgHeight = ParseDimension(svgElement.Attribute("height")?.Value);

            // Calculate DPI for width and height
            float dpiWidth = viewBoxWidth / svgWidth;
            float dpiHeight = viewBoxHeight / svgHeight;
            return new SizeF(dpiWidth, dpiHeight); 
        }
        private static float ParseDimension(string dimension)
        {
            if (dimension == null)
                throw new ArgumentNullException(nameof(dimension));

            if (dimension.EndsWith("in"))
            {
                return float.Parse(dimension.Replace("in", ""));
            }
            else if (dimension.EndsWith("px"))
            {
                return float.Parse(dimension.Replace("px", "")) / 96f; // Assuming 96 DPI for pixels to inches
            }
            else
            {
                // Default to pixels (96 DPI) if no unit is specified
                return float.Parse(dimension) / 96f;
            }
        }
        #endregion stamp
        #region svg
        public void DrawSVGOnField(byte[] svgFile, string fieldNameTarget, bool bRemoveField = true)
        {
            string svg = Encoding.UTF8.GetString(svgFile);
            TextBoxFillingSVG(fieldNameTarget, svg/*, string fontPath*/);
            if (bRemoveField) formFields.RemoveField(fieldNameTarget);
            return;
        }
        #endregion svg
        #region automation form filling
        #region get
        /// <summary>
        /// get the page index and location of all the associated widgets of the field
        /// </summary>
        /// <param name="fieldName"></param>
        /// <returns>multiple of 5 i.e. (page, llx, lly,  lux, luy)</returns>
        /// <remarks>Each field has a name, type , and value. It has one or many associated widgets which are the appearance of the field.  
        /// </remarks>
        public float[] GetFieldPositions(string fieldName)
        {
            float[] floats = new float[0];
            foreach (var fName in formFields.Fields.Keys)
            {
                int fType = formFields.GetFieldType(fName.ToString());
                if (fName == fieldName)
                {
                    floats = formFields.GetFieldPositions(fName.ToString());
                }
            }
            return floats;
        }
        /// <summary>
		/// the page index of the associated widgets of the field.
		/// </summary>
		/// <param name="fieldName"></param>
		/// <returns></returns>
		public float[] GetFieldPages(string fieldName)
        {
            float[] floats = new float[0];
            foreach (var fName in formFields.Fields.Keys)
            {
                int fType = formFields.GetFieldType(fName.ToString());
                if (fName == fieldName)
                {
                    var f0 = formFields.GetFieldPositions(fName.ToString());
                    long nCount = f0.Length / 5;
                    for (int i = 0; i < nCount; i++)
                    {
                        floats.Append(f0[i * 5]);
                    }
                }
            }
            return floats;
        }
        /// <summary>
        /// the location rectangle of on the page of the associated widgets of the field.
        /// </summary>
        /// <param name="fieldName"></param>
        /// <returns></returns>
        public twSharp.text.Rectangle[] GetFieldRectangles(string fieldName)
        {
            twSharp.text.Rectangle[] rects = new twSharp.text.Rectangle[0];
            foreach (var fName in formFields.Fields.Keys)
            {
                int fType = formFields.GetFieldType(fName.ToString());
                if (fName == fieldName)
                {
                    var f0 = formFields.GetFieldPositions(fName.ToString());
                    long nCount = f0.Length / 5;
                    for (int i = 0; i < nCount; i++)
                    {
                        twSharp.text.Rectangle r = new twSharp.text.Rectangle(f0[i * 5 + 1], f0[i * 5 + 2], f0[i * 5 + 3], f0[i * 5 + 4]);
                        rects.Append(r);
                    }
                }
            }
            return rects;
        }
        /// <summary>
		/// the font info  of the associated widgets of the field.
		/// </summary>
		/// <param name="fieldName"></param>
		/// <returns></returns>
		public twFont[] GetTextFieldFontInfo(string fieldName)
        {
            twFont[] myFonts = new twFont[0];
            twFont myFont = new();
            // Get the field item by the field name
            AcroFields.Item field = formFields.GetFieldItem(fieldName);

            if (field != null)
            {
                int numberOfInstances = field.Size; // Number of instances (widgets) of the field
                //Console.WriteLine($"Number of field instances for '{fieldName}': {numberOfInstances}");

                for (int i = 0; i < numberOfInstances; i++)
                {
                    // Get the merged appearance dictionary for each instance of the field
                    PdfDictionary merged = field.GetMerged(i);
                    // Check if the field is a text field (TX)
                    PdfName fieldType = merged.GetAsName(PdfName.FT);
                    if (fieldType != null && fieldType.Equals(PdfName.TX)) // TX stands for text field
                    {
                        // Extract the default appearance (DA) string which contains font info
                        PdfString da = merged.GetAsString(PdfName.DA);
                        if (da != null)
                        {
                            string defaultAppearance = da.ToString();
                            Console.WriteLine($"Instance {i + 1} Default Appearance (DA): {defaultAppearance}");

                            // Parse the DA string to extract font details
                            string[] daParts = defaultAppearance.Split(' ');

                            // Font name and size
                            myFont.fontName = daParts[0]; // Font name (usually prefixed with '/')
                            myFont.fontSize = daParts[1]; // Font size
                            //Console.WriteLine($"Instance {i + 1} Font Name: {fontName}");
                            //Console.WriteLine($"Instance {i + 1} Font Size: {fontSize}");

                            // Check if the font name suggests bold or italic styling
                            myFont.fontStyle = GetFontStyle(myFont.fontName);
                            //Console.WriteLine($"Instance {i + 1} Font Style: {fontStyle}");

                            // Extract font color (in grayscale or RGB)
                            myFont.fontColor = GetFontColor(daParts);
                            //Console.WriteLine($"Instance {i + 1} Font Color: {fontColor}");

                            myFonts.Append(myFont);
                        }
                        else
                        {
                            //Console.WriteLine($"Instance {i + 1}: No default appearance (DA) found for the text field.");
                        }
                    }
                    else
                    {
                        //Console.WriteLine($"Instance {i + 1}: The field is not a text field.");
                    }
                }
            }
            else
            {
                //Console.WriteLine($"Field '{fieldName}' not found.");
            }
            return myFonts;
        }
        /// <summary>
        /// the value of the field
        /// </summary>
        /// <param name="fieldName"></param>
        /// <returns></returns>
        public string GetFieldValue(string fieldName)
        {
            string value = "";
            foreach (var fName in formFields.Fields.Keys)
            {
                int fType = formFields.GetFieldType(fName.ToString());
                if (fName == fieldName)
                {
                    value = formFields.GetField(fName.ToString());
                    break;
                }
            }
            return value;
        }
		/// <summary>
		/// Gets the AcroForm field type constant for the specified field name.
		/// </summary>
		/// <param name="fieldName"></param>
		/// <returns>FIELD_TYPE_NONE = 0; FIELD_TYPE_PUSHBUTTON = 1;FIELD_TYPE_CHECKBOX = 2;FIELD_TYPE_RADIOBUTTON = 3;FIELD_TYPE_TEXT = 4; FIELD_TYPE_LIST = 5; FIELD_TYPE_COMBO = 6;FIELD_TYPE_SIGNATURE = 7</returns>
		public int GetFieldType(string fieldName)
        {
            foreach (var fName in formFields.Fields.Keys)
            {
                int fType = formFields.GetFieldType(fName.ToString());
                if (fName == fieldName)
                {
                    return fType;
                }
            }
            return -1;
        }
        // Helper method to detect if the font is bold, italic, etc.
        private string GetFontStyle(string fontName)
        {
            if (fontName.Contains("Bold"))
            {
                return "Bold";
            }
            else if (fontName.Contains("Italic"))
            {
                return "Italic";
            }
            else
            {
                return "Regular";
            }
        }
        // Helper method to get font color from the DA string
        private string GetFontColor(string[] daParts)
        {
            // Font color in grayscale (g) or RGB (rg)
            for (int i = 0; i < daParts.Length; i++)
            {
                if (daParts[i].Equals("g")) // Grayscale color
                {
                    return $"Gray Color: {daParts[i - 1]}";
                }
                else if (daParts[i].Equals("rg")) // RGB color
                {
                    return $"RGB Color: {daParts[i - 3]} {daParts[i - 2]} {daParts[i - 1]}";
                }
            }
            return "Default (black)";
        }

        private string GetDocumentJavaScript()
        {

            PdfDictionary catalog = reader.Catalog;
            PdfDictionary action = catalog.GetAsDict(PdfName.OPENACTION);

            if (action != null && action.Contains(PdfName.JS))
            {
                PdfString jsString = action.GetAsString(PdfName.JS);
                if (jsString != null)
                {
                    return jsString.ToString();
                }
            }
            return null;
        }
        private Dictionary<string, string> GetFieldActions(string fieldName)
        {
            var actions = new Dictionary<string, string>();
            {
                // Get the AcroFields from the PDF
                AcroFields fields = reader.AcroFields;
                // Retrieve the specific field
                AcroFields.Item field = fields.GetFieldItem(fieldName);

                if (field != null)
                {
                    // Loop through each widget associated with the field
                    for (int i = 0; i < field.Size; i++)
                    {
                        PdfDictionary widgetDict = field.GetWidget(i);

                        // Get the primary action (A)
                        PdfDictionary action = widgetDict.GetAsDict(PdfName.A);
                        if (action != null)
                        {
                            string jsAction = ExtractActionJavaScript(action);
                            if (jsAction != null)
                            {
                                actions[$"Widget {i} - Primary Action"] = jsAction;
                            }
                        }

                        // Get additional actions (AA)
                        PdfDictionary additionalActions = widgetDict.GetAsDict(PdfName.AA);
                        if (additionalActions != null)
                        {
                            foreach (PdfName actionType in additionalActions.Keys)
                            {
                                PdfObject actionObject = additionalActions.Get(actionType);
                                if (actionObject is PdfDictionary actionDict)
                                {
                                    string jsAction = ExtractActionJavaScript(actionDict);
                                    if (jsAction != null)
                                    {
                                        actions[$"Widget {i} - {actionType} Action"] = jsAction;
                                    }
                                }
                            }
                        }
                    }
                }
            }

            return actions;
        }

        private string ExtractActionJavaScript(PdfDictionary action)
        {
            // Check for JavaScript in the action dictionary
            if (action.Contains(PdfName.S) && action.Get(PdfName.S).Equals(PdfName.JAVASCRIPT))
            {
                PdfObject js = action.Get(PdfName.JS);
                if (js is PdfString jsString)
                {
                    return jsString.ToString();
                }
                else if (js is PdfStream jsStream)
                {
                    byte[] jsBytes = PdfReader.GetStreamBytes((PRStream)jsStream);
                    return System.Text.Encoding.UTF8.GetString(jsBytes);
                }
            }
            return null;
        }

        public string GetCalculateAction(string pdfPath, string fieldName)
        {
            AcroFields fields = reader.AcroFields;
            AcroFields.Item field = fields.GetFieldItem(fieldName);

            if (field != null)
            {
                for (int i = 0; i < field.Size; i++)
                {
                    PdfDictionary widgetDict = field.GetWidget(i);
                    PdfDictionary additionalActions = widgetDict.GetAsDict(PdfName.AA);

                    if (additionalActions != null)
                    {
                        PdfDictionary calculateAction = additionalActions.GetAsDict(PdfName.C);
                        if (calculateAction != null)
                        {
                            return ExtractJavaScript(calculateAction);
                        }
                    }
                }
            }
            return null;

        }

        private string ExtractJavaScript(PdfDictionary action)
        {
            if (action.Contains(PdfName.S) && action.Get(PdfName.S).Equals(PdfName.JAVASCRIPT))
            {
                PdfObject js = action.Get(PdfName.JS);
                if (js is PdfString jsString)
                {
                    return jsString.ToString();
                }
                else if (js is PdfStream jsStream)
                {
                    byte[] jsBytes = PdfReader.GetStreamBytes((PRStream)jsStream);
                    return System.Text.Encoding.UTF8.GetString(jsBytes);
                }
            }
            return null; ;
        }

        #endregion get
        #region set
        /// <summary>
        /// set the font attributes of the widget assocated with the field.
        /// </summary>
        /// <param name="fieldName"></param>
        /// <param name="font">twFont</param>
        /// <param name="nthWidget">widget index</param>
        public void SetFontForFieldWidget(string fieldName, twFont font, int nthWidget)
        {
            var fields = formFields.GetFieldItem(fieldName);
            if (fields != null && fields.Size > 0)
            {
                PdfDictionary widget = fields.GetWidget(nthWidget);
                SetWidgetFont(widget, font);
            }
        }
        /// <summary>
		/// set the font attributes of some of the widgets assocated with the field.
		/// </summary>
		/// <param name="fieldName"></param>
		/// <param name="twfont">twFont[], twFont array coresponding to the indexed widgets</param>
		/// <param name="items">int[]? an array of integers of the index of the widgets to be affected.</param>
		public void SetFontForField(string fieldName, twFont[] twfont, int[]? items)
        {      // Get the AcroFields from the PDF
            var form = stamper.AcroFields;
            // Get the field item by the field name
            AcroFields.Item field = formFields.GetFieldItem(fieldName);

            if (field != null)
            {
                int numberOfInstances = field.Size; // Number of instances (widgets) of the field
                int nCount = 0;
                for (int i = 0; i < numberOfInstances; i++)
                {
                    if (items.Contains(i))
                    {
                        BaseFont baseFont = BaseFont.CreateFont(twfont[nCount].fontName, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);
                        // Convert fontSize to float
                        float fontSize = float.TryParse(twfont[nCount].fontSize, out float result) ? result : 12f;

                        // Create a font with size and style
                        Font pdfFont = new twSharp.text.Font(baseFont, fontSize, ParseFontStyle(twfont[nCount].fontStyle), ParseFontColor(twfont[nCount].fontColor));
                        //Font pdfFont = new twSharp.text.Font(baseFont, fontSize);
                        // Set the field's font and appearance
                        form.SetFieldProperty(fieldName, "textfont", pdfFont, items/*null*/);
                        form.SetFieldProperty(fieldName, "textsize", fontSize, items/*null*/);
                        form.SetFieldProperty(fieldName, "textcolor", ParseFontColor(twfont[nCount].fontColor), items/*null*/);
                        form.RegenerateField(fieldName.ToString());

                        // Optional: Set the field value again to refresh its appearance
                        stamper.AcroFields.SetField(fieldName, form.GetField(fieldName));

                        nCount++;
                    }
                }
            }
        }
        public void RegenerateField(string fieldName)
        {
            var form = stamper.AcroFields;
            if (form.GetField(fieldName) != null)
            {
                form.RegenerateField(fieldName.ToString());
            }
        }
        private int ParseFontStyle(string fontStyle)
        {
            return fontStyle.ToLower() switch
            {
                "bold" => Font.BOLD,
                "italic" => Font.ITALIC,
                "bolditalic" => Font.BOLDITALIC,
                _ => Font.NORMAL
            };
        }
        private twSharp.text.Color ParseFontColor(string fontColor)
        {
            // Default to black
            return fontColor.ToLower() switch
            {
                "red" => Color.RED,
                "green" => Color.GREEN,
                "blue" => Color.BLUE,
                _ => Color.BLACK
            };
        }
		/// <summary>
		/// Sets the value of a named form field through AcroFields.
		/// </summary>
		/// <param name="fieldName"></param>
		/// <param name="value"></param>
		public void SetFieldValue(string fieldName, string value)
        {
            formFields.SetField(fieldName, value);
        }
        //public void SetValueFontForFieldWidget(string fieldName, string value,twFont font, int nthWidget)
        //{
        //    var fields = formFields.GetFieldItem(fieldName);
        //    if (fields != null && fields.Size > 0)
        //    {
        //        PdfDictionary widget = fields.GetWidget(nthWidget);
        //        SetWidgetFont(widget, font);
        //        formFields.SetField(fieldName, value);
        //    }
        //}
        // Helper method to set the font size, font name, and color for a specific widget
        private void SetWidgetFont(PdfDictionary widget, twFont font)
        {
            // Get the appearance dictionary (AP)
            PdfDictionary appearanceDictionary = widget.GetAsDict(PdfName.AP);

            // Get the default appearance (DA) stream
            if (appearanceDictionary != null)
            {
                PdfString defaultAppearance = widget.GetAsString(PdfName.DA);
                if (defaultAppearance != null)
                {
                    // Extract and modify the font appearance in the DA string
                    string daString = defaultAppearance.ToString();

                    // Modify the font name, size, and color
                    // Example DA string: "/Helv 12 Tf 0 g" (font name, size, Tf for text font, color)
                    // Replace font name (e.g., /Helv), font size (e.g., 12), and font color (e.g., 0 g)

                    // Update font name
                    string updatedDaString = Regex.Replace(daString, @"/\w+", font.fontName);

                    // Update font size
                    updatedDaString = Regex.Replace(updatedDaString, @"\d+\.?\d*\s+Tf", font.fontSize + " Tf");

                    // Update font color (color is usually in RGB format; e.g., "0 g" for black)
                    updatedDaString = Regex.Replace(updatedDaString, @"\d+\.?\d*\s+g", font.fontColor + " g");

                    // Set the updated appearance back to the widget
                    widget.Put(PdfName.DA, new PdfString(updatedDaString));
                }
            }
        }
		/// <summary>
		/// Moves a specific field widget to a new rectangle and binds it to a target page.
		/// </summary>
		/// <param name="fieldName"></param>
		/// <param name="widgetIndex"></param>
		/// <param name="newPosition"></param>
		/// <param name="targetPage"></param>
		public void SetWidgetPosition(string fieldName, int widgetIndex, float[] newPosition, int targetPage)
        {
            // Access the form fields (AcroFields)
            AcroFields form = stamper.AcroFields;

            // Get the field item (which contains all widgets) for the specified field name
            AcroFields.Item fieldItem = form.GetFieldItem(fieldName);

            if (fieldItem != null && widgetIndex < fieldItem.Size)
            {
                // Access the specific widget using the widget index
                PdfDictionary widget = fieldItem.GetWidget(widgetIndex);

                // Define the new rectangle for the widget (position and size)
                PdfArray newRect = new PdfArray(newPosition); // Example: [x1, y1, x2, y2]

                // Set the new rectangle position
                widget.Put(PdfName.RECT, newRect);

                // Get the reference to the page dictionary where the widget should be moved
                PdfIndirectReference newPageRef = stamper.Writer.GetPageReference(targetPage);

                // Set the widget to point to the new page
                widget.Put(PdfName.P, newPageRef);

                // If necessary, you can update other properties of the widget (appearance, etc.)
            }
        }
        /// <summary>
        /// Fills AcroForm fields from <paramref name="fieldAttributeContainer"/>, including text, list,
        /// combo, radio, check, and push-button fields; for text fields, supports SVG content,
        /// JavaScript directives, and auto-sized text rendering with the provided font settings.
        /// </summary>
        /// <param name="customFont"></param>
        /// <param name="fieldAttributeContainer"></param>
        /// <param name="forPartialFilled"></param>
        /// <param name="minFontHeight"></param>
        /// <param name="fontfaceForSizing"></param>
        public FormFillReport FillPDFFormTextBox(BaseFont customFont, FieldAttributeContainer fieldAttributeContainer, bool forPartialFilled = false, float minFontHeight = 8.5f, string fontfaceForSizing = "細明體")
        {
            //BaseFont customFont = BaseFont.CreateFont(fontPath, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);

            var report = new FormFillReport();

            // Guard against a missing/empty data container instead of NRE-ing on fieldAttributeContainer.dic below.
            if (fieldAttributeContainer?.dic == null)
                return report;

            // Get the AcroFields object to access the form fields. Goes through the guarded `formFields`
            // property (throws a clear InvalidOperationException if the stamper isn't initialized) instead
            // of reading stamper.AcroFields directly.
            AcroFields form = formFields;

            // Diagnose data keys that don't correspond to any real field in the PDF at all - typically a typo
            // in the caller's field name, or a field that was renamed/removed in the PDF template. This is
            // exactly the class of bug that silently drops data with no trace otherwise.
            // form.Fields is a plain non-generic System.Collections.Hashtable (see AcroFields.cs), so
            // .Keys is a non-generic ICollection - LINQ's Select can't infer a type parameter from it.
            // Build the set with a plain loop instead.
            var formFieldNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (var k in form.Fields.Keys)
            {
                formFieldNames.Add(k.ToString());
            }
            foreach (var dataKey in fieldAttributeContainer.dic.Keys)
            {
                if (!formFieldNames.Contains(dataKey))
                    report.UnmatchedDataKeys.Add(dataKey);
            }

            // Iterate through all the form fields
            foreach (var fieldNameObj in form.Fields.Keys)
            {
                string fieldName = fieldNameObj.ToString();
                if (forPartialFilled && form.GetField(fieldName) != "")
                    continue;

                if (!fieldAttributeContainer.dic.TryGetValue(fieldName, out var fieldValue))
                    continue; // no data supplied for this field - not an error, expected for partial fills

                var fieldType = form.GetFieldType(fieldName);
                string expectedTypeName = fieldType switch
                {
                    AcroFields.FIELD_TYPE_TEXT => "TextBox",
                    AcroFields.FIELD_TYPE_LIST => "ListBox",
                    AcroFields.FIELD_TYPE_COMBO => "ComboBox",
                    AcroFields.FIELD_TYPE_RADIOBUTTON => "RadioButtonList",
                    AcroFields.FIELD_TYPE_CHECKBOX => "CheckBox",
                    AcroFields.FIELD_TYPE_PUSHBUTTON => "Button",
                    _ => null,
                };

                // PDF forms occasionally contain two widgets sharing the same fully-qualified field name
                // but with different underlying field types (e.g. a Text field and a Checkbox both named
                // "Foo") - normally an authoring mistake (spec requires sibling names to be unique), but
                // AcroFields doesn't reject it: it silently merges all same-named widgets into one Item and
                // GetFieldType() only reflects whichever widget was encountered first. Filling that field
                // would push its value onto every merged widget, corrupting the ones of the "other" type.
                // Detect the mismatch here and skip rather than risk corrupting the PDF.
                AcroFields.Item fieldItem = form.GetFieldItem(fieldName);
                if (fieldItem != null && fieldItem.Size > 1)
                {
                    bool typesInconsistent = false;
                    for (int wIdx = 1; wIdx < fieldItem.Size; wIdx++)
                    {
                        string widgetTypeName = GetWidgetTypeName(fieldItem.GetMerged(wIdx));
                        if (widgetTypeName != null && widgetTypeName != expectedTypeName)
                        {
                            typesInconsistent = true;
                            break;
                        }
                    }
                    if (typesInconsistent)
                    {
                        report.AmbiguousTypeFieldNames.Add($"{fieldName} (multiple widgets share this name but have inconsistent field types - PDF form is malformed; skipped to avoid corrupting the mismatched widget)");
                        continue;
                    }
                }

                // "Svg", "Script" and "DataURL" are only meaningful for FIELD_TYPE_TEXT widgets: they tell
                // this method to render the value as SVG, execute it as script, or render it as a raster
                // image from a data URL, instead of literal text - a caller's explicit choice, not something
                // to be inferred by sniffing the value string's content (see the FIELD_TYPE_TEXT case below).
                bool isTextRenderModeOverride = fieldType == AcroFields.FIELD_TYPE_TEXT &&
                    (fieldValue.Type == "Svg" || fieldValue.Type == "Script" || fieldValue.Type == "DataURL");

                // A non-null Type that doesn't match the field's real type is almost always a caller bug
                // (e.g. building FieldAttribute.Type from a data-kind label like "Text"/"Date"/"Number"
                // instead of the widget-kind labels this method expects) - flag it instead of silently
                // skipping the field with no trace.
                if (fieldValue.Type != null && fieldValue.Type != expectedTypeName && !isTextRenderModeOverride)
                {
                    report.FailedFieldNames.Add($"{fieldName} (type mismatch: data says '{fieldValue.Type}', PDF field is '{expectedTypeName ?? "unsupported"}')");
                    continue;
                }

                if (expectedTypeName == null)
                    continue; // unsupported/unknown AcroForm field type - nothing we can fill

                if (fieldValue.Value == null)
                    continue; // no value supplied - skip rather than NRE downstream

                bool filled;
                switch (fieldType)
                {
                    case AcroFields.FIELD_TYPE_TEXT:
                        // Dispatch on the caller's explicit FieldAttribute.Type instead of sniffing the
                        // value string for "<svg>...</svg>" or a "$js$" prefix - sniffing meant any literal
                        // text value that happened to look like markup or script got silently reinterpreted
                        // and, worse, meant untrusted data could trigger SVG rendering or JS execution just
                        // by matching a pattern.
                        if (fieldValue.Type == "Svg")
                        {
                            filled = TextBoxFillingSVG(fieldName, fieldValue.Value/*, fontPath*/);
                        }
                        else if (fieldValue.Type == "Script")
                        {
                            jsEngine.GetEngine().Execute(fieldValue.Value);
                            filled = true;
                        }
                        else if (fieldValue.Type == "DataURL")
                        {
                            filled = TextBoxFillingDataUrl(fieldName, fieldValue.Value);
                        }
                        else
                        {
                            filled = TextBoxFilling(fieldName, customFont, fieldValue.Value, fontPath, minFontHeight, fontfaceForSizing);
                        }
                        break;
                    case AcroFields.FIELD_TYPE_LIST:
                        filled = ListBoxFilling(fieldName, fieldValue.Value);
                        break;
                    case AcroFields.FIELD_TYPE_COMBO:
                        filled = ComboBoxFilling(fieldName, fieldValue.Value);
                        break;
                    case AcroFields.FIELD_TYPE_RADIOBUTTON:
                        filled = RadioButtonFilling(fieldName, fieldValue.Value);
                        break;
                    case AcroFields.FIELD_TYPE_CHECKBOX:
                        filled = CheckBoxFilling(fieldName, fieldValue.Value);
                        break;
                    case AcroFields.FIELD_TYPE_PUSHBUTTON:
                        filled = PushFilling(fieldName, fieldValue.Value);
                        break;
                    default:
                        filled = false;
                        break;
                }

                if (filled)
                    report.FilledFieldNames.Add(fieldName);
                else
                    report.FailedFieldNames.Add(fieldName);
            }
            return report;
        }
        /// <summary>
        /// Fills a text field, applies font settings, and auto-calculates a fitting font size and box height.
        /// </summary>
        /// <param name="fieldNameTarget"></param>
        /// <param name="customFont"></param>
        /// <param name="text"></param>
        /// <param name="fontPath"></param>
        /// <param name="minFontHeight"></param>
        /// <param name="fontfaceForSizing">a typeface used to calculate dynamically font size, like "Yuanta"</param>
        /// <returns></returns>
        /// <summary>
        /// Resolves the FieldAttribute.Type-style name ("TextBox"/"ListBox"/"ComboBox"/"RadioButtonList"/
        /// "CheckBox"/"Button") for a single widget's merged dictionary, mirroring the same /FT + /FF logic
        /// AcroFields.GetFieldType uses - but per-widget, so callers can detect a same-named field whose
        /// widgets don't all agree on a type. Returns null if the widget's /FT is missing/unrecognized.
        /// </summary>
        private static string GetWidgetTypeName(PdfDictionary widgetDict)
        {
            PdfName type = widgetDict?.GetAsName(PdfName.FT);
            if (type == null)
                return null;
            int ff = 0;
            PdfNumber ffo = widgetDict.GetAsNumber(PdfName.FF);
            if (ffo != null) ff = ffo.IntValue;
            if (PdfName.BTN.Equals(type))
            {
                if ((ff & PdfFormField.FF_PUSHBUTTON) != 0) return "Button";
                if ((ff & PdfFormField.FF_RADIO) != 0) return "RadioButtonList";
                return "CheckBox";
            }
            else if (PdfName.TX.Equals(type))
            {
                return "TextBox";
            }
            else if (PdfName.CH.Equals(type))
            {
                return (ff & PdfFormField.FF_COMBO) != 0 ? "ComboBox" : "ListBox";
            }
            else if (PdfName.SIG.Equals(type))
            {
                return "Signature";
            }
            return null;
        }
        private bool TextBoxFilling(string fieldNameTarget, BaseFont? customFont, string text, string fontPath, float minFontHeight, string fontfaceForSizing = "細明體")
        {
            AcroFields form = stamper.AcroFields;
            AcroFields.Item field = formFields.GetFieldItem(fieldNameTarget);
            if (field != null)
            {
                float[] fieldPosition = GetFieldPositions(fieldNameTarget);
                twFont[] myfonts = GetTextFieldFontInfo(fieldNameTarget);
                int numberOfInstances = field.Size; // Number of instances (widgets) of the field
                int nCount = 0;

                var sizingFont = fontExtra.GetBaseFont(fontfaceForSizing) ?? customFont;
                if (sizingFont == null)
                {
                    sizingFont = BaseFont.CreateFont(BaseFont.HELVETICA, BaseFont.CP1252, BaseFont.NOT_EMBEDDED);
                }

                for (int i = 0; i < numberOfInstances; i++)
                {
                    int[] nthwidget = new int[1];
                    nthwidget[0] = i;
                    int off = i * 5;
                    twSharp.text.Rectangle rect = new twSharp.text.Rectangle(fieldPosition[off + 1], fieldPosition[off + 2], fieldPosition[off + 3], fieldPosition[off + 4]);
                    double ratio = (rect.Height / 22.0f);
                    if (ratio <= 1) ratio = Math.Sqrt(ratio); else ratio = Math.Log10(ratio * 10.0f);
                    float fontHeightH = (float)(11.0f * ratio);  // initial guess of font height

                    if (customFont != null) form.SetFieldProperty(fieldNameTarget, "textfont", customFont, nthwidget);

                    SizeF newSize = new();
                    float fontSize = fontExtra.GetOptimalFontSizeExtend(rect.Width, rect.Height, sizingFont, text, /*float initialFontHeight*/fontHeightH, /*float minFontHeight*/8.5F, ref newSize);

                    var widgetRef = form.GetFieldItem(fieldNameTarget).GetWidgetRef(i);
                    PdfDictionary fieldDict = (PdfDictionary)PdfReader.GetPdfObject(widgetRef);
                    fieldDict.Put(PdfName.RECT, new PdfRectangle(fieldPosition[1], fieldPosition[2] - newSize.Height, fieldPosition[1] + newSize.Width, fieldPosition[4]));

                    form.SetFieldProperty(fieldNameTarget, "textsize", fontSize, nthwidget);
                    form.SetFieldProperty(fieldNameTarget, "setflags", PdfFormField.FF_MULTILINE, nthwidget);
                }

                form.RegenerateField(fieldNameTarget);

                form.SetField(fieldNameTarget, text);
                string? js = GetFieldJavaScript(fieldNameTarget);
                if (!String.IsNullOrEmpty(js)) jsEngine.GetEngine().Execute(js);
                return true;
            }
            else { return false; }
        }
		/// <summary>
		/// Fills a text field by rendering SVG content into the field area.
		/// </summary>
		/// <param name="fieldNameTarget"></param>
		/// <param name="svg"></param>
		/// <param name="fontPath"></param>
		/// <param name="minFontHeight"></param>
		/// <returns></returns>
		private bool TextBoxFillingSVG(string fieldNameTarget, string svg/*, string fontPath*/)
        {
            // Get the AcroFields object to access the form fields
            //string fontPath = "path_to_new_ttf/new.ttf"; // Replace with the actual path
            // BaseFont customFont = BaseFont.CreateFont(fontPath, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);

            AcroFields.Item field = formFields.GetFieldItem(fieldNameTarget);
            if (field != null)
            {
                float[] fieldPosition = GetFieldPositions(fieldNameTarget);
                twFont[] myfonts = GetTextFieldFontInfo(fieldNameTarget);
                int numberOfInstances = field.Size; // Number of instances (widgets) of the field
                int nCount = 0;
                for (int i = 0; i < numberOfInstances; i++)
                {
                    int[] nthwidget = new int[1];
                    nthwidget[0] = i;
                    int off = i * 5;
                    twSharp.text.Rectangle rectangleField = new twSharp.text.Rectangle(fieldPosition[off + 1], fieldPosition[off + 2], fieldPosition[off + 3], fieldPosition[off + 4]);

                    PdfContentByte contentByte = stamper.GetOverContent((int)fieldPosition[off]);
                    byte[] byteArraySVG = Encoding.UTF8.GetBytes(svg);
                    using (MemoryStream svgStream = new MemoryStream(byteArraySVG))
                    {
                        var svgReader = new twGraphics.SvgReader(svgStream, 200.0, /*Brush defaultBrush =*/ null, /*Font defaultFont =*/ null);
                        var graphic = svgReader.Graphic;

                        var graphicSize = graphic.Size;

                        float ratioX = rectangleField.Width / (float)graphicSize.Width;
                        float ratioY = rectangleField.Height / (float)graphicSize.Height;
                        float ratioXY = ratioY < ratioX ? ratioY : ratioX;

                        var template = contentByte.CreateTemplate((float)graphicSize.Width, (float)graphicSize.Height);

                        var canvas = new twCanvas(fontExtra);

                        canvas.pdfTemplate = template;
                        canvas.pdfReader = reader;
                        canvas.pdfStamper = stamper;
                        canvas.pageSize = new Rectangle(0, 0, template.Width - 1, template.Height - 1);
                        canvas.nPage = (int)fieldPosition[0];
                        graphic.Draw(canvas);
                        //contentByte.AddTemplate(canvas.pdfTemplate, fieldPosition[1], fieldPosition[2]);
                        contentByte.AddTemplate(template, ratioXY, 0, 0, ratioXY, fieldPosition[1], fieldPosition[2]);
                    }
                    string? js = GetFieldJavaScript(fieldNameTarget);
                    if (!String.IsNullOrEmpty(js)) jsEngine.GetEngine().Execute(js);
                }
                return true;
            }
            else { return false; }
        }
        /// <summary>
        /// Decodes a "data:&lt;mediatype&gt;;base64,&lt;data&gt;" data URL into raw bytes. Only the
        /// base64-encoded form is supported - image data URLs are effectively always base64 in practice,
        /// and the non-base64 (percent-encoded) form has no realistic image use case here. Returns null
        /// (rather than throwing) for anything malformed, so callers can report a clean diagnostic.
        /// </summary>
        private static byte[]? ParseDataUrl(string dataUrl)
        {
            if (string.IsNullOrEmpty(dataUrl) || !dataUrl.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                return null;
            int commaIdx = dataUrl.IndexOf(',');
            if (commaIdx < 0)
                return null;
            string header = dataUrl.Substring(5, commaIdx - 5); // between "data:" and the comma
            if (!header.EndsWith(";base64", StringComparison.OrdinalIgnoreCase))
                return null;
            string payload = dataUrl.Substring(commaIdx + 1);
            try
            {
                return Convert.FromBase64String(payload);
            }
            catch (FormatException)
            {
                return null;
            }
        }
        /// <summary>
        /// Fills a text field by rendering a "data:image/...;base64,..." data URL as a raster image,
        /// scaled to fit (and centered within) the field's widget rect, preserving aspect ratio.
        /// </summary>
        /// <param name="fieldNameTarget"></param>
        /// <param name="dataUrl"></param>
        /// <returns></returns>
        private bool TextBoxFillingDataUrl(string fieldNameTarget, string dataUrl)
        {
            AcroFields.Item field = formFields.GetFieldItem(fieldNameTarget);
            if (field == null)
                return false;

            byte[]? imageBytes = ParseDataUrl(dataUrl);
            if (imageBytes == null)
            {
                Console.Error.WriteLine($"TextBoxFillingDataUrl: field '{fieldNameTarget}' has a malformed or unsupported data URL (expected \"data:<mediatype>;base64,<data>\").");
                return false;
            }

            float[] fieldPosition = GetFieldPositions(fieldNameTarget);
            int numberOfInstances = field.Size; // Number of instances (widgets) of the field
            for (int i = 0; i < numberOfInstances; i++)
            {
                int off = i * 5;
                float llx = fieldPosition[off + 1];
                float lly = fieldPosition[off + 2];
                float urx = fieldPosition[off + 3];
                float ury = fieldPosition[off + 4];
                float rectWidth = urx - llx;
                float rectHeight = ury - lly;

                PdfContentByte contentByte = stamper.GetOverContent((int)fieldPosition[off]);

                twSharp.text.Image image;
                try
                {
                    image = twSharp.text.Image.GetInstance(imageBytes);
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"TextBoxFillingDataUrl: field '{fieldNameTarget}' data URL could not be decoded as an image: {ex.Message}");
                    return false;
                }

                image.ScaleToFit(rectWidth, rectHeight);
                // Center the (possibly letterboxed, since aspect ratio is preserved) image within the rect.
                float offsetX = llx + (rectWidth - image.ScaledWidth) / 2f;
                float offsetY = lly + (rectHeight - image.ScaledHeight) / 2f;
                image.SetAbsolutePosition(offsetX, offsetY);
                contentByte.AddImage(image);
            }

            string? js2 = GetFieldJavaScript(fieldNameTarget);
            if (!String.IsNullOrEmpty(js2)) jsEngine.GetEngine().Execute(js2);

            return true;
        }
        private string? GetFieldJavaScript(string fieldNameIn)
        {
            // Get the AcroFields object to access the form fields
            AcroFields form = stamper.AcroFields;
            foreach (var fieldName in form.Fields.Keys)
            {
                var fieldType = form.GetFieldType(fieldName.ToString());
                if (fieldType == AcroFields.FIELD_TYPE_TEXT || fieldType == AcroFields.FIELD_TYPE_CHECKBOX)
                {
                    try
                    {
                        if (fieldName.ToString() == fieldNameIn)
                        {
                            // Get the field dictionary for the specified field. GetFieldItem can return
                            // null for a field name AcroFields itself doesn't recognize as having any
                            // widget instances, and GetValue(0) throws if the item has zero values -
                            // guard both instead of letting them fall through to the catch below.
                            AcroFields.Item fieldItem = form.GetFieldItem(fieldName.ToString());
                            if (fieldItem == null || fieldItem.Size == 0)
                                continue;

                            PdfDictionary fieldDict = fieldItem.GetValue(0);
                            // Check if the field contains additional actions (like JavaScript)
                            if (fieldDict != null && fieldDict.Contains(PdfName.AA))
                            {
                                PdfDictionary actionDict = fieldDict.GetAsDict(PdfName.AA);
                                // Check for a JavaScript ("JS") entry and extract the JavaScript string.
                                PdfObject jsActionObject = actionDict?.Get(PdfName.JS);
                                if (jsActionObject == null)
                                {
                                    //Console.WriteLine("No JavaScript associated with this field.");
                                    return null;
                                }

                                // Check if it's a stream or string
                                if (jsActionObject.IsString())
                                {
                                    PdfString jsString = (PdfString)jsActionObject;
                                    string jsCode = jsString.ToUnicodeString();
                                    //Console.WriteLine("JavaScript Code: " + jsCode);
                                    return jsCode;
                                }
                                else if (jsActionObject.IsStream())
                                {
                                    PdfStream jsStream = (PdfStream)jsActionObject;
                                    byte[] jsBytes = jsStream.GetBytes();
                                    string jsCode = Encoding.UTF8.GetString(jsBytes);
                                    //Console.WriteLine("JavaScript Code: " + jsCode);
                                    return jsCode;
                                }
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        // Previously swallowed silently, which hid parsing failures (e.g. malformed
                        // AcroForm actions) from callers with no diagnostic trail. Log and continue
                        // scanning the remaining fields instead of aborting the whole lookup.
                        Console.Error.WriteLine($"GetFieldJavaScript: failed to read JS for field '{fieldNameIn}': {e.Message}");
                    }
                }
            }
            return null;
        }
        private bool CheckBoxFilling(string fieldNameTarget, string value)
        {
            AcroFields form = stamper.AcroFields;
            AcroFields.Item field = formFields.GetFieldItem(fieldNameTarget);
            if (field != null)
            {
                bool isChecked = value.ToLower() == "true" || value == "1";
                form.SetField(fieldNameTarget, isChecked ? "Yes" : "Off");

                string? js = GetFieldJavaScript(fieldNameTarget);
                if (!String.IsNullOrEmpty(js)) jsEngine.GetEngine().Execute(js);

                return true;
            }
            else { return false; }
        }
        private bool ListBoxFilling(string fieldNameTarget, string value)
        {
            AcroFields form = stamper.AcroFields;
            AcroFields.Item field = formFields.GetFieldItem(fieldNameTarget);
            if (field != null)
            {
                var selectedIndices = value.Split(",");
                form.SetListSelection(fieldNameTarget, selectedIndices);

                string? js = GetFieldJavaScript(fieldNameTarget);
                if (!String.IsNullOrEmpty(js)) jsEngine.GetEngine().Execute(js);

                return true;
            }
            else { return false; }
        }
        private bool ComboBoxFilling(string fieldNameTarget, string value)
        {
            AcroFields form = stamper.AcroFields;
            AcroFields.Item field = formFields.GetFieldItem(fieldNameTarget);
            if (field != null)
            {
                form.SetField(fieldNameTarget, value);
                string? js = GetFieldJavaScript(fieldNameTarget);
                if (!String.IsNullOrEmpty(js)) jsEngine.GetEngine().Execute(js);

                return true;
            }
            else { return false; }
        }
        private bool RadioButtonFilling(string fieldNameTarget, string value)
        {
            AcroFields form = stamper.AcroFields;
            AcroFields.Item field = formFields.GetFieldItem(fieldNameTarget);
            if (field != null)
            {
                form.SetField(fieldNameTarget, value);

                string? js = GetFieldJavaScript(fieldNameTarget);
                if (!String.IsNullOrEmpty(js)) jsEngine.GetEngine().Execute(js);

                return true;
            }
            else { return false; }
        }
        private bool PushFilling(string fieldNameTarget, string value)
        {
            AcroFields form = stamper.AcroFields;
            AcroFields.Item field = formFields.GetFieldItem(fieldNameTarget);
            if (field != null)
            {
                form.SetField(fieldNameTarget, value);

                string? js = GetFieldJavaScript(fieldNameTarget);
                if (!String.IsNullOrEmpty(js)) jsEngine.GetEngine().Execute(js);

                return true;
            }
            else { return false; }
        }
        #endregion set
        #region execute
        /// <summary>
        /// to execute the js associated with the document. 
        /// </summary>
        public void ExecuteDocumentJS()
        {
            string? js = GetDocumentJavaScript();
            if (!String.IsNullOrEmpty(js)) jsEngine.GetEngine().Execute(js);
        }
        #endregion execute
        #endregion automation form filling
        #region finish
        public byte[] GetFinalBytes()
        {
            if (outputStream is MemoryStream ms)
            {
                return ms.ToArray();
            }

            if (outputStream is FileStream fs)
            {
                fs.Flush();
                if (fs.CanSeek)
                {
                    fs.Position = 0;
                }

                using MemoryStream ms1 = new();
                fs.CopyTo(ms1);
                return ms1.ToArray();
            }

            return Array.Empty<byte>();
        }
        public void Close()
        {
            if (stamper != null)
            {
                stamper.Close();
                stamper = null;
            }

            if (reader != null)
            {
                reader.Close();
                reader = null;
            }

            // Must close `document` (which flushes the xref table/trailer through its registered
            // PdfWriter) BEFORE disposing outputStream. Previously outputStream was disposed
            // directly without ever closing document, which silently produced a truncated/corrupt
            // PDF for anything built via the CreateNew(...) overloads.
            if (document != null)
            {
                document.Close();
                document = null;
            }
            writer = null;

            if (outputStream != null)
            {
                outputStream.Dispose();
                outputStream = null;
            }
        }
        public void CloseReader()
        {
            if (reader != null)
            {
                reader.Close();
                reader = null;
            }
        }
        public void CloseSignature()
        {
            if (stamper != null)
            {
                stamper.Close();
                stamper = null;
            }

            if (reader != null)
            {
                reader.Close();
                reader = null;
            }
        }
        public void CloseStamper()
        {
            if (stamper != null)
            {
                stamper.Close();
                stamper = null;
            }
        }
        public void Dispose()
        {
            Close();
            GC.SuppressFinalize(this);
        }
        #endregion finish
        #region nested class
        public class twField
        {
            public twDocument twDoc { get; set; }
            public string _value = "";
            public string name { get; set; }
            public string value { get { return _value; } set { _value = value; twDoc.SetFieldValue(name, value); } }
            public int type { get; set; }
        }
        public twField getField(string fieldName)
        {
            twField twfield = new();
            twfield.twDoc = this;
            //AcroFields.Item field = formFields.GetFieldItem(fieldName);
            twfield._value = GetFieldValue(fieldName);
            twfield.type = GetFieldType(fieldName);
            twfield.name = fieldName;
            return twfield;
        }
        //public void SetFieldValue(string fieldName, string value);
        //public twField setField(string fieldName)
        //{
        //    twField twfield = new();
        //    //AcroFields.Item field = formFields.GetFieldItem(fieldName);
        //    twfield._value = GetFieldValue(fieldName);
        //    twfield.type = GetFieldType(fieldName);
        //    twfield.name = fieldName;
        //    return twfield;
        //}

        #endregion nested class
     
    }
    /// <summary>
    /// Describes one field's fill data for FillPDFFormTextBox / FillPDFForm-style APIs.
    /// </summary>
    public class FieldAttribute
    {
        /// <summary>
        /// The kind of PDF form widget this data is meant for, or how a text field's value should be
        /// interpreted. Must be one of "TextBox", "ListBox", "ComboBox", "RadioButtonList", "CheckBox",
        /// "Button", or null (meaning "match whatever type the PDF field actually is"). For a text field
        /// specifically: "Svg" renders Value as inline SVG markup, "Script" executes Value as script
        /// against the embedded JS engine, and "DataURL" renders Value (a "data:&lt;mediatype&gt;;base64,..."
        /// data URL) as a raster image scaled to fit the field's box - instead of setting Value as literal
        /// text. These must be requested explicitly via Type rather than inferred from Value's content.
        /// </summary>
        public string? Type { set; get; } = null;
        public string Name { set; get; }
        public string Value { set; get; }
    }
    public class FieldAttributeContainer
    {
        public Dictionary<string, FieldAttribute> dic { set; get; }
    }

    /// <summary>
    /// Diagnostic result of a FillPDFFormTextBox call. Callers previously had no way to tell whether
    /// their data actually landed - a typo'd field name, or a Type string that doesn't match the PDF
    /// widget's real type, would silently and untraceably drop that field's data.
    /// </summary>
    public class FormFillReport
    {
        /// <summary>Field names successfully filled.</summary>
        public List<string> FilledFieldNames { get; } = new();
        /// <summary>
        /// Keys present in the caller's FieldAttributeContainer.dic that don't correspond to any
        /// field name in the PDF at all - almost always a typo or a stale field name.
        /// </summary>
        public List<string> UnmatchedDataKeys { get; } = new();
        /// <summary>
        /// Field names that had matching data but were not filled - either because the underlying
        /// Filling method reported the widget couldn't be found, or because FieldAttribute.Type
        /// didn't match the PDF field's actual type (message includes the mismatch detail in that case).
        /// </summary>
        public List<string> FailedFieldNames { get; } = new();
        /// <summary>
        /// Field names where multiple widgets in the PDF share the same fully-qualified name but
        /// disagree on field type (e.g. a Text field and a Checkbox both named "Foo") - a malformed
        /// PDF template, not a data problem. These are always skipped rather than filled, since filling
        /// them would apply the value to every merged widget regardless of its real type.
        /// </summary>
        public List<string> AmbiguousTypeFieldNames { get; } = new();
    }
    #endregion twDocument
}


