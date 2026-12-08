using SkiaSharp;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace twService
{
    public static class SKBitmapExtensions
    {
        public static void SaveAsPng(this SKBitmap bitmap, Stream output, int quality = 100)
        {
            using var image = SKImage.FromBitmap(bitmap);
            using var data = image.Encode(SKEncodedImageFormat.Png, quality);
            data.SaveTo(output);
        }
    }

    //public class SvgPercentageDimensionCalculator
    public partial class OneSVG
    {
        public static void Main00()
        {
            string svgContent = @"
            <svg width='400px' height='300px' xmlns='http://www.w3.org/2000/svg'>
                <g id='parentGroup' width='200px' height='150px'>
                    <rect x='10%' y='10%' width='40%' height='50%' fill='blue' />
                </g>
            </svg>";

            XDocument doc = XDocument.Parse(svgContent);

            // Find the <rect> element
            XElement rectElement = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "rect");

            if (rectElement != null)
            {
                //var parentDimensions = GetParentDimensions(rectElement);
                //var absoluteDimensions = GetAbsoluteDimensions(rectElement, parentDimensions.Width, parentDimensions.Height);

                //Console.WriteLine($"Rectangle Absolute Dimensions: X={absoluteDimensions.X}, Y={absoluteDimensions.Y}, Width={absoluteDimensions.Width}, Height={absoluteDimensions.Height}");
            }
        }

        private float ConvertToPixels(string value)
        {
            return ConvertToPixelsOrPercentage(value, 1); // Here, 1 serves as a placeholder since this doesn't handle %
        }
        private float XConvertToPixels(string value)
        {
            return XConvertToPixelsOrPercentage(value, 1); // Here, 1 serves as a placeholder since this doesn't handle %
        }
        private float YConvertToPixels(string value)
        {
            return YConvertToPixelsOrPercentage(value, 1); // Here, 1 serves as a placeholder since this doesn't handle %
        }
        public  (float Width, float Height) GetAbsoluteParentDimensions(XElement element)
        {
            XElement parent = element.Parent;

            while (parent != null)
            {
                // Retrieve width and height attributes
                string widthAttr = parent.Attribute("width")?.Value;
                string heightAttr = parent.Attribute("height")?.Value;

                // If width and height are present, convert them
                if (!string.IsNullOrEmpty(widthAttr) && !string.IsNullOrEmpty(heightAttr))
                {
                    // Recursive call if width or height are percentages
                    if (widthAttr.Contains("%") || heightAttr.Contains("%"))
                    {
                        var ancestorDimensions = GetAbsoluteParentDimensions(parent);

                        float width = XConvertToPixelsOrPercentage(widthAttr, ancestorDimensions.Width);
                        float height = YConvertToPixelsOrPercentage(heightAttr, ancestorDimensions.Height);
                        return (width, height);
                    }
                    else if (widthAttr.Contains("vw") || heightAttr.Contains("vw"))  //Percentage of the viewport’s width (1 vw = 1% of the viewport width)
                    {
                        float width = (float)_bounds.Width * XConvertToPixelsOrPercentage(widthAttr, 1);
                        float height = (float)_bounds.Width * YConvertToPixelsOrPercentage(heightAttr, 1);
                        return (width, height);
                    }
                    else if (widthAttr.Contains("vh") || heightAttr.Contains("vh"))  //Percentage of the viewport’s height (1 vw = 1% of the viewport height)
                    {
                        float width = (float)_bounds.Height * XConvertToPixelsOrPercentage(widthAttr, 1);
                        float height = (float)_bounds.Height * YConvertToPixelsOrPercentage(heightAttr, 1);
                        return (width, height);
                    }
                    else if (widthAttr.Contains("vmin") || heightAttr.Contains("vmin"))  
                    {
                        float width = (float)Math.Min(_bounds.Height, _bounds.Width) * XConvertToPixelsOrPercentage(widthAttr, 1);
                        float height = (float)Math.Min(_bounds.Height, _bounds.Width) * YConvertToPixelsOrPercentage(heightAttr, 1);
                        return (width, height);
                    }
                    else if (widthAttr.Contains("vmax") || heightAttr.Contains("vmax"))  
                    {
                        float width = (float)Math.Max(_bounds.Height, _bounds.Width) * XConvertToPixelsOrPercentage(widthAttr, 1);
                        float height = (float)Math.Max(_bounds.Height, _bounds.Width) * YConvertToPixelsOrPercentage(heightAttr, 1);
                        return (width, height);
                    }
                    else
                    {
                        // Convert width and height if they are in absolute units
                        float width = XConvertToPixels(widthAttr);
                        float height = YConvertToPixels(heightAttr);
                        return (width, height);
                    }
                }

                // Move up to the next parent if width/height are not defined
                parent = parent.Parent;
            }

            // Default to 0 if no explicit absolute dimensions are found in the hierarchy
            return (0, 0);
        }
        public (float X, float Y, float Width, float Height) GetAbsoluteDimensions(XElement element)
        {
            var parentDim = GetAbsoluteParentDimensions(element);
            return GetAbsoluteDimensions(element, parentDim.Width, parentDim.Height);
       
        }
        private (float X, float Y, float Width, float Height) GetAbsoluteDimensions(XElement element, float containerWidth, float containerHeight)
        {
            float x = ConvertToPixelsOrPercentage(element.Attribute("x")?.Value ?? "0", containerWidth);
            float y = ConvertToPixelsOrPercentage(element.Attribute("y")?.Value ?? "0", containerHeight);
            float width = ConvertToPixelsOrPercentage(element.Attribute("width")?.Value ?? "0", containerWidth);
            float height = ConvertToPixelsOrPercentage(element.Attribute("height")?.Value ?? "0", containerHeight);

            return (x, y, width, height);
        }

        private float ConvertToPixelsOrPercentage(string value, float relativeTo)
        {
            if (string.IsNullOrEmpty(value))
                return 0;

            // user unit per inch
           
            // Regex to capture the numeric value and unit (e.g., "50%", "20px")
            // Previously "([\d.]+)([a-z%]*)" with no leading "-?", so a negative coordinate like "-10"
            // matched as "10" - the sign was silently dropped instead of erroring, producing wrong
            // (mirrored) layout math rather than a visible failure.
            var match = Regex.Match(value, @"(-?[\d.]+)([a-z%]*)", RegexOptions.IgnoreCase);

            if (match.Success)
            {
                float number = float.Parse(match.Groups[1].Value);
                string unit = match.Groups[2].Value.ToLower();

                // Convert units to pixels based on SVG defaults
                switch (unit)
                {
                    case "px":
                        return number * (currentDPI / 96);
                    case "": // Assume px if no unit is provided
                        return number;
                    case "in":
                        return number * 96 * (currentDPI/96); // 1 inch = 96 pixels
                    case "cm":
                        return number * 37.8f * (currentDPI / 96); // 1 cm ≈ 37.8 pixels
                    case "mm":
                        return number * 3.78f * (currentDPI / 96); // 1 mm ≈ 3.78 pixels
                    case "pt":
                        return number * 1.333f * (currentDPI / 96); // 1 point ≈ 1.333 pixels
                    case "pc":
                        return number * 16 * (currentDPI / 96); // 1 pica = 16 pixels
                    case "%": // Percentage (relative to the containing element or viewport dimensions)
                        return (number / 100) * relativeTo;
                    case "em": //Relative to the font size of the element (1 em is equal to the font size)
                        return (number ) * relativeTo;
                    case "ex": //Relative to the x-height of the font (often about half the height of em)
                    case "ch": //Width of the "0" character in the font
                    case "rem": //Relative to the root element’s font size
                    case "vw": // Percentage of the viewport’s width (1 vw = 1% of the viewport width)
                    case "vh": //Percentage of the viewport’s height (1 vh = 1% of the viewport height)
                    case "vmin": // Percentage of the smaller dimension (width or height) of the viewport
                    case "vmax": //Percentage of the larger dimension (width or height) of the viewport
                     // Calculate percentage relative to the given container dimension
                        return (number / 100) * relativeTo;
                    default:
                        throw new NotSupportedException($"Unit '{unit}' is not supported.");
                }
            }

            throw new FormatException("Invalid format for dimension value.");
        }
        private float ConvertToPixelsOrPercentage0(string value, float relativeTo)
        {
            if (string.IsNullOrEmpty(value))
                return 0;

            // Regex to capture the numeric value and unit (e.g., "50%", "20px")
            // Previously "([\d.]+)([a-z%]*)" with no leading "-?", so a negative coordinate like "-10"
            // matched as "10" - the sign was silently dropped instead of erroring, producing wrong
            // (mirrored) layout math rather than a visible failure.
            var match = Regex.Match(value, @"(-?[\d.]+)([a-z%]*)", RegexOptions.IgnoreCase);

            if (match.Success)
            {
                float number = float.Parse(match.Groups[1].Value);
                string unit = match.Groups[2].Value.ToLower();

                // Convert units to pixels based on SVG defaults
                switch (unit)
                {
                    case "px":
                        return number * (currentDPI / 96);
                    case "": // Assume px if no unit is provided
                        return number;
                    case "in":
                        return number * 96 * (currentDPI / 96); // 1 inch = 96 pixels
                    case "cm":
                        return number * 37.8f * (currentDPI / 96); // 1 cm ≈ 37.8 pixels
                    case "mm":
                        return number * 3.78f * (currentDPI / 96); // 1 mm ≈ 3.78 pixels
                    case "pt":
                        return number * 1.333f * (currentDPI / 96); // 1 point ≈ 1.333 pixels
                    case "pc":
                        return number * 16 * (currentDPI / 96); // 1 pica = 16 pixels
                    case "%": // Percentage (relative to the containing element or viewport dimensions)
                        return (number / 100) * relativeTo;
                    case "em": //Relative to the font size of the element (1 em is equal to the font size)
                        return (number) * relativeTo;
                    case "ex": //Relative to the x-height of the font (often about half the height of em)
                    case "ch": //Width of the "0" character in the font
                    case "rem": //Relative to the root element’s font size
                    case "vw": // Percentage of the viewport’s width (1 vw = 1% of the viewport width)
                    case "vh": //Percentage of the viewport’s height (1 vh = 1% of the viewport height)
                    case "vmin": // Percentage of the smaller dimension (width or height) of the viewport
                    case "vmax": //Percentage of the larger dimension (width or height) of the viewport
                                 // Calculate percentage relative to the given container dimension
                        return (number / 100) * relativeTo;
                    default:
                        throw new NotSupportedException($"Unit '{unit}' is not supported.");
                }
            }

            throw new FormatException("Invalid format for dimension value.");
        }

        private float XConvertToPixelsOrPercentage(string value, float relativeTo)
        {
            if (string.IsNullOrEmpty(value))
                return 0;

            // user unit per inch

            // Regex to capture the numeric value and unit (e.g., "50%", "20px")
            // Previously "([\d.]+)([a-z%]*)" with no leading "-?", so a negative coordinate like "-10"
            // matched as "10" - the sign was silently dropped instead of erroring, producing wrong
            // (mirrored) layout math rather than a visible failure.
            var match = Regex.Match(value, @"(-?[\d.]+)([a-z%]*)", RegexOptions.IgnoreCase);

            if (match.Success)
            {
                float number = float.Parse(match.Groups[1].Value);
                string unit = match.Groups[2].Value.ToLower();

                // Convert units to pixels based on SVG defaults
                switch (unit)
                {
                    case "px":
                        return number * (useDPIx / 96);
                    case "": // Assume px if no unit is provided
                        return number;
                    case "in":
                        return number * 96 * (useDPIx / 96); // 1 inch = 96 pixels
                    case "cm":
                        return number * 37.8f * (useDPIx / 96); // 1 cm ≈ 37.8 pixels
                    case "mm":
                        return number * 3.78f * (useDPIx / 96); // 1 mm ≈ 3.78 pixels
                    case "pt":
                        return number * 1.333f * (useDPIx / 96); // 1 point ≈ 1.333 pixels
                    case "pc":
                        return number * 16 * (useDPIx / 96); // 1 pica = 16 pixels
                    case "%": // Percentage (relative to the containing element or viewport dimensions)
                        return (number / 100) * relativeTo;
                    case "em": //Relative to the font size of the element (1 em is equal to the font size)
                        return (number) * relativeTo;
                    case "ex": //Relative to the x-height of the font (often about half the height of em)
                    case "ch": //Width of the "0" character in the font
                    case "rem": //Relative to the root element’s font size
                    case "vw": // Percentage of the viewport’s width (1 vw = 1% of the viewport width)
                    case "vh": //Percentage of the viewport’s height (1 vh = 1% of the viewport height)
                    case "vmin": // Percentage of the smaller dimension (width or height) of the viewport
                    case "vmax": //Percentage of the larger dimension (width or height) of the viewport
                                 // Calculate percentage relative to the given container dimension
                        return (number / 100) * relativeTo;
                    default:
                        throw new NotSupportedException($"Unit '{unit}' is not supported.");
                }
            }

            throw new FormatException("Invalid format for dimension value.");
        }
        private float YConvertToPixelsOrPercentage(string value, float relativeTo)
        {
            if (string.IsNullOrEmpty(value))
                return 0;

            // user unit per inch

            // Regex to capture the numeric value and unit (e.g., "50%", "20px")
            // Previously "([\d.]+)([a-z%]*)" with no leading "-?", so a negative coordinate like "-10"
            // matched as "10" - the sign was silently dropped instead of erroring, producing wrong
            // (mirrored) layout math rather than a visible failure.
            var match = Regex.Match(value, @"(-?[\d.]+)([a-z%]*)", RegexOptions.IgnoreCase);

            if (match.Success)
            {
                float number = float.Parse(match.Groups[1].Value);
                string unit = match.Groups[2].Value.ToLower();

                // Convert units to pixels based on SVG defaults
                switch (unit)
                {
                    case "px":
                        return number * (useDPIy / 96);
                    case "": // Assume px if no unit is provided
                        return number;
                    case "in":
                        return number * 96 * (useDPIy / 96); // 1 inch = 96 pixels
                    case "cm":
                        return number * 37.8f * (useDPIy / 96); // 1 cm ≈ 37.8 pixels
                    case "mm":
                        return number * 3.78f * (useDPIy / 96); // 1 mm ≈ 3.78 pixels
                    case "pt":
                        return number * 1.333f * (useDPIy / 96); // 1 point ≈ 1.333 pixels
                    case "pc":
                        return number * 16 * (useDPIy / 96); // 1 pica = 16 pixels
                    case "%": // Percentage (relative to the containing element or viewport dimensions)
                        return (number / 100) * relativeTo;
                    case "em": //Relative to the font size of the element (1 em is equal to the font size)
                        return (number) * relativeTo;
                    case "ex": //Relative to the x-height of the font (often about half the height of em)
                    case "ch": //Width of the "0" character in the font
                    case "rem": //Relative to the root element’s font size
                    case "vw": // Percentage of the viewport’s width (1 vw = 1% of the viewport width)
                    case "vh": //Percentage of the viewport’s height (1 vh = 1% of the viewport height)
                    case "vmin": // Percentage of the smaller dimension (width or height) of the viewport
                    case "vmax": //Percentage of the larger dimension (width or height) of the viewport
                                 // Calculate percentage relative to the given container dimension
                        return (number / 100) * relativeTo;
                    default:
                        throw new NotSupportedException($"Unit '{unit}' is not supported.");
                }
            }

            throw new FormatException("Invalid format for dimension value.");
        }
    }

    public partial class OneSVG
    {
        private string _svgContent = "";

        private twGraphics.Rect _bounds = new();
        public float useDPIx { get; set; } = 160F;
        public float useDPIy { get; set; } = 160F;
        public twGraphics.Rect bounds { get { return _bounds;} set { _bounds = value; } }

        public float currentDPI { get; set; } = 160F;
        public OneSVG() { currentDPI = 160F; }
        public OneSVG(string strSVG)
        {
            _svgContent = strSVG;
            var svgReader0 = new twGraphics.SvgReader(new System.IO.StringReader(strSVG));
            currentDPI = 160F;
            var graphic0 = svgReader0.Graphic;
            _bounds = graphic0.ViewBox;
            useDPIx = (float)(_bounds.Width / (graphic0.Size.Width / currentDPI));
            useDPIy = (float)(_bounds.Height / (graphic0.Size.Height / currentDPI));
        }

        public OneSVG(string strSVG, float pixelPerInch)
        {
            _svgContent = strSVG;
            var svgReader0 = new twGraphics.SvgReader(new System.IO.StringReader(strSVG), pixelPerInch);
            currentDPI = pixelPerInch;
            var graphic0 = svgReader0.Graphic;
            _bounds = graphic0.ViewBox;
            useDPIx = (float)(_bounds.Width / (graphic0.Size.Width / currentDPI));
            useDPIy = (float)(_bounds.Height / (graphic0.Size.Height / currentDPI));
        }

        bool IsRelativeUnit(string strValue)
        {
            if (strValue.EndsWith("in"))
                return false;
            else if (strValue.EndsWith("cm"))
                return false;
            else if (strValue.EndsWith("mm"))
                return false;
            else if (strValue.EndsWith("pt"))
                return false;
            else if (strValue.EndsWith("pc"))
                return false;
            else if (strValue.EndsWith("px"))
                return false;
            else return true;
        }

        float Parse(string strValue)
        {
           // absolute unit
            if (strValue.EndsWith("in"))
                return ParseInch(strValue);
            else if (strValue.EndsWith("cm"))
                return ParseCm(strValue);
            else if (strValue.EndsWith("mm"))
                return ParseMm(strValue);
            else if (strValue.EndsWith("pt"))
                return ParsePt(strValue);
            else if (strValue.EndsWith("pc"))
                return ParsePc(strValue);
            else if (strValue.EndsWith("px"))
                return ParsePx(strValue);
            else return float.Parse(strValue);
            // relative unit
        }

        float ParsePercent(string strValue, XElement element, bool xDIRECTION = true)
        {
            var eParent = element.Parent;

            strValue = strValue.Trim();
            if (strValue.EndsWith("%"))
            {
                var value = strValue.Substring(0, strValue.Length -2);
                if (_bounds.Width > 0) return float.Parse(strValue) * (float)_bounds.Width;
                else
                {
                    return 0;
                }
            }
            else
            {
                return float.Parse(strValue);
            }
        }

        float ParseInch(string strValue)
        {
            strValue = strValue.Trim();
            if (strValue.EndsWith("in"))
            {
                var value = strValue.Substring(0, strValue.Length - 3);
                if (_bounds.Width > 0) return float.Parse(strValue) * (float)currentDPI;
                else
                {
                    return 0;
                }
            }
            else
            {
                return float.Parse(strValue);
            }
        }

        float ParseCm(string strValue)
        {
            strValue = strValue.Trim();
            if (strValue.EndsWith("cm"))
            {
                var value = strValue.Substring(0, strValue.Length - 3);
                if (_bounds.Width > 0) return float.Parse(strValue) * ((float)currentDPI/2.54f);
                else
                {
                    return 0;
                }
            }
            else
            {
                return float.Parse(strValue);
            }
        }

        float ParseMm(string strValue)
        {
            strValue = strValue.Trim();
            if (strValue.EndsWith("mm"))
            {
                var value = strValue.Substring(0, strValue.Length - 3);
                if (_bounds.Width > 0) return float.Parse(strValue) * ((float)currentDPI / 25.4f);
                else
                {
                    return 0;
                }
            }
            else
            {
                return float.Parse(strValue);
            }
        }

        float ParsePt(string strValue)  // point
        {
            strValue = strValue.Trim();
            if (strValue.EndsWith("pt"))
            {
                var value = strValue.Substring(0, strValue.Length - 3);
                if (_bounds.Width > 0) return float.Parse(strValue) * ((float)currentDPI / 72f);
                else
                {
                    return 0;
                }
            }
            else
            {
                return float.Parse(strValue);
            }
        }

        float ParsePc(string strValue)  // pica
        {
            strValue = strValue.Trim();
            if (strValue.EndsWith("pc"))
            {
                var value = strValue.Substring(0, strValue.Length - 3);
                if (_bounds.Width > 0) return float.Parse(strValue) * ((float)currentDPI / 12f);
                else
                {
                    return 0;
                }
            }
            else
            {
                return float.Parse(strValue);
            }
        }

        float ParsePx(string strValue)  // pica
        {
            strValue = strValue.Trim();
            if (strValue.EndsWith("px"))
            {
                var value = strValue.Substring(0, strValue.Length - 3);
                if (_bounds.Width > 0) return float.Parse(strValue) * ((float)currentDPI / 96f);
                else
                {
                    return 0;
                }
            }
            else
            {
                return float.Parse(strValue);
            }
        }

        public void testSVG()
        {
            string svgContent = @"
            <svg xmlns='http://www.w3.org/2000/svg'>
                <circle cx='50' cy='50' r='40' />
                <rect x='10' y='10' width='30' height='40' />
                <line x1='20' y1='20' x2='80' y2='80' />
                <ellipse cx='60' cy='60' rx='20' ry='15' />
                <polygon points='50,150 150,150 100,200' />
            </svg>";

            // Calculate bounds for all objects
            var boundsList = GetSvgObjectBounds(svgContent);
            foreach (var bounds in boundsList)
            {
               // Console.WriteLine($"{bounds.Type} Bounds: X={bounds.X}, Y={bounds.Y}, Width={bounds.Width}, Height={bounds.Height}");
            }
        }

        //public (float width, float height) GetSvgObjectBounds0(string svgContent)
        //{
        //    var svgDoc = XDocument.Parse(svgContent);

        //    float width = this.Parse(svgDoc.Root.Attribute("width")?.Value ?? "0");
        //    float height = this.Parse(svgDoc.Root.Attribute("height")?.Value ?? "0");
        //    return (width, height);
        //}
        public List<(string Type, float X, float Y, float Width, float Height)> GetSvgObjectBoundsNoUse(string svgContent)
        {
            var svgDoc = XDocument.Parse(svgContent);
            var boundsList = new List<(string, float, float, float, float)>();

            foreach (var element in svgDoc.Descendants())
            {
                string type = element.Name.LocalName;
                var dim = GetAbsoluteDimensions(element);

                boundsList.Add((type,dim.X,dim.Y,dim.Width,dim.Height));
            }
            return boundsList;
        }
        /// <summary>
        /// get the object bounds of all objects i%n ser unit
        /// </summary>
        /// <param name="svgContent"></param>
        /// <returns></returns>
        public List<(string Type, float XMin, float XMax, float YMin, float YMax)> GetSvgObjectBounds(string svgContent)
        {
            var svgDoc = XDocument.Parse(svgContent);
            var boundsList = new List<(string, float, float, float, float)>();

            foreach (var element in svgDoc.Descendants())
            {
                string type = element.Name.LocalName;
                float xMin = 0, xMax = 0, yMin = 0, yMax = 0;

                switch (type)
                {
                    //1. Basic Shapes
                    case "circle":
                        boundsList.Add(GetCircle(element));
                        break;

                    case "rect":
                        boundsList.Add(GetRect(element));
                        break;

                    case "line":
                        boundsList.Add(GetLine(element));
                        break;

                    case "ellipse":
                        boundsList.Add(GetEllipse(element));
                        break;

                    case "polygon":
                        boundsList.Add(GetPolygon(element));
                        break;
                    case "polyline":
                        boundsList.Add(GetPolyline(element));
                        break;
                    case "path":
                        boundsList.Add(GetPath(element));
                        break;
                    case "text":
                        boundsList.Add(GetText(element));
                        break;
                    case "image":
                        boundsList.Add(GetImage(element));
                        break;
                    // Add other cases as needed

                    default:
                        continue;
                }

                //boundsList.Add((type, xMin, xMax, yMin, yMax));
            }

            return boundsList;
        }
        /// <summary>
        /// get the bound of the visible objects of the svg in user unit
        /// </summary>
        /// <param name="svgContent"></param>
        /// <returns></returns>
        public (float XMin, float XMax, float YMin, float YMax) GetSvgBound(string svgContent)
        {
            List<(string Type, float XMin, float XMax, float YMin, float YMax)> bounds = GetSvgObjectBounds(svgContent);
            float xMin = float.MaxValue; float xMax = float.MinValue; float yMin = float.MaxValue; float yMax = float.MinValue;
            foreach(var item in bounds)
            {
                if(item.XMin < xMin) xMin = item.XMin;
                if(item.YMin < yMin) yMin = item.YMin;
                if (item.XMax > xMax) xMax = item.XMax;
                if (item.YMax > yMax) yMax = item.YMax;
            }
            return (xMin, xMax, yMin, yMax);
        }


        public List<(string Type, float XMin, float XMax, float YMin, float YMax)> GetSvgObjectBounds0(string svgContent)
        {
            var svgDoc = XDocument.Parse(svgContent);
            var boundsList = new List<(string, float, float, float, float)>();

            foreach (var element in svgDoc.Descendants())
            {
                string type = element.Name.LocalName;
                float xMin = 0, xMax = 0, yMin = 0, yMax = 0;

                switch (type)
                {
                    case "circle":
                        float cx = this.Parse(element.Attribute("cx")?.Value ?? "0");
                        float cy = this.Parse(element.Attribute("cy")?.Value ?? "0");
                        float r = this.Parse(element.Attribute("r")?.Value ?? "0");
                        xMin = cx - r; xMax = cx + r; yMin = cy - r; yMax = cy + r;
                        break;

                    case "rect":
                        float x = this.Parse(element.Attribute("x")?.Value ?? "0");
                        float y = this.Parse(element.Attribute("y")?.Value ?? "0");
                        float width = this.Parse(element.Attribute("width")?.Value ?? "0");
                        float height = this.Parse(element.Attribute("height")?.Value ?? "0");
                        xMin = x; xMax = x + width; yMin = y; yMax = y + height;
                        break;

                    case "line":
                        float x1 = this.Parse(element.Attribute("x1")?.Value ?? "0");
                        float y1 = this.Parse(element.Attribute("y1")?.Value ?? "0");
                        float x2 = this.Parse(element.Attribute("x2")?.Value ?? "0");
                        float y2 = this.Parse(element.Attribute("y2")?.Value ?? "0");
                        xMin = Math.Min(x1, x2); xMax = Math.Max(x1, x2); yMin = Math.Min(y1, y2); yMax = Math.Max(y1, y2);
                        break;

                    case "ellipse":
                        float ecx = this.Parse(element.Attribute("cx")?.Value ?? "0");
                        float ecy = this.Parse(element.Attribute("cy")?.Value ?? "0");
                        float rx = this.Parse(element.Attribute("rx")?.Value ?? "0");
                        float ry = this.Parse(element.Attribute("ry")?.Value ?? "0");
                        xMin = ecx - rx; xMax = ecx + rx; yMin = ecy - ry; yMax = ecy + ry;
                        break;

                    case "polygon":
                    case "polyline":
                        var points = element.Attribute("points")?.Value.Split(' ')
                            .Select(p => p.Split(',').Select(this.Parse).ToArray())
                            .ToList();
                        xMin = points.Min(p => p[0]);
                        xMax = points.Max(p => p[0]);
                        yMin = points.Min(p => p[1]);
                        yMax = points.Max(p => p[1]);
                        break;

                    // Add other cases as needed

                    default:
                        continue;
                }

                boundsList.Add((type, xMin, xMax, yMin, yMax));
            }

            return boundsList;
        }
        public (string Type, float XMin, float XMax, float YMin, float YMax) GetCircle(XElement element)
        {
            var parentDim = GetAbsoluteParentDimensions(element);
            float cx = ConvertToPixelsOrPercentage(element.Attribute("cx")?.Value ?? "0", parentDim.Width);
            float cy = ConvertToPixelsOrPercentage(element.Attribute("cy")?.Value ?? "0", parentDim.Height);
            // Was raw float.Parse, unlike every other dimension on this (and every other) element here -
            // threw FormatException on a unit-suffixed radius like "40px"/"5%" while cx/cy on the same
            // <circle> handled units fine. Route through the same unit-aware conversion for consistency.
            float r = ConvertToPixelsOrPercentage(element.Attribute("r")?.Value ?? "0", parentDim.Width);
            float xMin = cx - r; float xMax = cx + r; float yMin = cy - r; float yMax = cy + r;
            return ("circle", xMin, xMax, yMin, yMax); 
        }
        public (string Type, float XMin, float XMax, float YMin, float YMax) GetRect(XElement element)
        {
            var parentDim = GetAbsoluteParentDimensions(element);
            float x = ConvertToPixelsOrPercentage(element.Attribute("x")?.Value ?? "0", parentDim.Width);
            float y = ConvertToPixelsOrPercentage(element.Attribute("y")?.Value ?? "0", parentDim.Height);
            float width = ConvertToPixelsOrPercentage(element.Attribute("width")?.Value ?? "0", parentDim.Width);
            float height = ConvertToPixelsOrPercentage(element.Attribute("height")?.Value ?? "0", parentDim.Height);
            float xMin = x; float xMax = x + width; float yMin = y; float yMax = y + height;
            return ("rect", xMin, xMax, yMin, yMax);
        }
        public (string Type, float XMin, float XMax, float YMin, float YMax) GetLine(XElement element)
        {
            var parentDim = GetAbsoluteParentDimensions(element);
            float x1 = ConvertToPixelsOrPercentage(element.Attribute("x1")?.Value ?? "0", parentDim.Width);
            float y1 = ConvertToPixelsOrPercentage(element.Attribute("y1")?.Value ?? "0", parentDim.Height);
            float x2 = ConvertToPixelsOrPercentage(element.Attribute("x2")?.Value ?? "0", parentDim.Width);
            float y2 = ConvertToPixelsOrPercentage(element.Attribute("y2")?.Value ?? "0", parentDim.Height);
            float xMin = Math.Min(x1, x2); float xMax = Math.Max(x1, x2); float yMin = Math.Min(y1, y2); float yMax = Math.Max(y1, y2);
            return ("line", xMin, xMax, yMin, yMax);
        }
        public (string Type, float XMin, float XMax, float YMin, float YMax) GetEllipse(XElement element)
        {
            var parentDim = GetAbsoluteParentDimensions(element);
            float xMin; float xMax; float yMin; float yMax;
            float ecx = ConvertToPixelsOrPercentage(element.Attribute("cx")?.Value ?? "0", parentDim.Width);
            float ecy = ConvertToPixelsOrPercentage(element.Attribute("cy")?.Value ?? "0", parentDim.Height);
            float rx = ConvertToPixelsOrPercentage(element.Attribute("rx")?.Value ?? "0", parentDim.Width);
            float ry = ConvertToPixelsOrPercentage(element.Attribute("ry")?.Value ?? "0", parentDim.Height);
            xMin = ecx - rx; xMax = ecx + rx; yMin = ecy - ry; yMax = ecy + ry;
            return ("ellipse", xMin, xMax, yMin, yMax);
        }
        /// <summary>Parses a "points" attribute (e.g. "10,20 30,40") into (x,y) float pairs. Previously
        /// this was inlined separately in GetPolygon/GetPolyline with no null-check (NullReferenceException
        /// when "points" is missing) and no length-check per group (IndexOutOfRangeException on malformed
        /// input like "50" with no comma) - untrusted SVG input, so both were real crash risks.</summary>
        private static List<float[]> ParsePointsAttribute(XElement element, string elementDescription)
        {
            string? raw = element.Attribute("points")?.Value;
            if (string.IsNullOrWhiteSpace(raw))
                throw new FormatException($"{elementDescription} has no 'points' attribute.");

            var points = raw.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(p => p.Split(',').Select(float.Parse).ToArray())
                .Where(p => p.Length >= 2)
                .ToList();

            if (points.Count == 0)
                throw new FormatException($"{elementDescription} 'points' attribute has no valid \"x,y\" pairs: '{raw}'.");

            return points;
        }

        public (string Type, float XMin, float XMax, float YMin, float YMax) GetPolygon(XElement element)
        {
            var parentDim = GetAbsoluteParentDimensions(element);
            var points = ParsePointsAttribute(element, "<polygon>");
            float xMin = points.Min(p => ConvertToPixelsOrPercentage((p[0]+""), parentDim.Width));
            float xMax = points.Max(p => ConvertToPixelsOrPercentage((p[0] + ""), parentDim.Width));
            float yMin = points.Min(p => ConvertToPixelsOrPercentage((p[1] + ""), parentDim.Height));
            float yMax = points.Max(p => ConvertToPixelsOrPercentage((p[1] + ""), parentDim.Height));
            return ("polygon", xMin, xMax, yMin, yMax);
        }
        public (string Type, float XMin, float XMax, float YMin, float YMax) GetPolyline(XElement element)
        {
            var parentDim = GetAbsoluteParentDimensions(element);
            var points = ParsePointsAttribute(element, "<polyline>");
            float xMin = points.Min(p => ConvertToPixelsOrPercentage((p[0] + ""), parentDim.Width));
            float xMax = points.Max(p => ConvertToPixelsOrPercentage((p[0] + ""), parentDim.Width));
            float yMin = points.Min(p => ConvertToPixelsOrPercentage((p[1] + ""), parentDim.Height));
            float yMax = points.Max(p => ConvertToPixelsOrPercentage((p[1] + ""), parentDim.Height));
            // Was "polygon" here too (copy-pasted from GetPolygon) - mislabels every polyline's bounds
            // entry, breaking any downstream code that filters/switches on Type.
            return ("polyline", xMin, xMax, yMin, yMax);
        }
        public (string Type, float XMin, float XMax, float YMin, float YMax) GetPath(XElement element)
        {
            // Was reading "cx" (copy-pasted from GetCircle) instead of "d" - <path> geometry lives in the
            // "d" attribute, so every path was silently computing bounds for the degenerate path "0"
            // instead of its actual outline.
            string pathData = element.Attribute("d")?.Value ?? "";
            using (var skpath = SKPath.ParseSvgPathData(pathData))
            {
                float xMin; float xMax; float yMin; float yMax;
                // Calculate and return the bounds
                var srect =  skpath.Bounds;
                xMin = Math.Min(srect.Left, srect.Right);
                xMax = Math.Max(srect.Left, srect.Right);
                yMin = Math.Min(srect.Bottom, srect.Top);
                yMax = Math.Max(srect.Bottom, srect.Top);
                return ("path", xMin, xMax, yMin, yMax);
            }
        }
        public (string Type, float XMin, float XMax, float YMin, float YMax) GetText(XElement element)
        {
            var parentDim = GetAbsoluteParentDimensions(element);
            float xMin; float xMax; float yMin; float yMax;
            float x1 = ConvertToPixelsOrPercentage(element.Attribute("x")?.Value ?? "0", parentDim.Width);
            float y1 = ConvertToPixelsOrPercentage(element.Attribute("y")?.Value ?? "0", parentDim.Height);
            float fontSize = ConvertToPixelsOrPercentage(element.Attribute("font-size")?.Value ?? "0", parentDim.Height);
            string text = element.Value;
            SKRect srect = GetTextBounds(text, fontSize, x1, y1);
            xMin = Math.Min(srect.Left, srect.Right);
            xMax = Math.Max(srect.Left, srect.Right);
            yMin = Math.Min(srect.Bottom, srect.Top);
            yMax = Math.Max(srect.Bottom, srect.Top);
            return ("text", xMin, xMax, yMin, yMax);
        }
        //private SKRect GetTextBounds(string text, float fontSize, float x, float y)
        //{
        //    using (var paint = new SKPaint())
        //    {
        //        paint.TextSize = fontSize;
        //        paint.IsAntialias = true;
        //        paint.Typeface = SKTypeface.Default;

        //        // Measure the text bounds
        //        SKRect textBounds = new SKRect();
        //        paint.MeasureText(text, ref textBounds);

        //        // Offset by the text position (x, y)
        //        textBounds.Offset(x, y);

        //        return textBounds;
        //    }
        //}

        private SKRect GetTextBounds(string text, float fontSize, float x, float y)
        {
            using var typeface = SKTypeface.Default;
            using var font = new SKFont(typeface, fontSize);
            using var paint = new SKPaint
            {
                IsAntialias = true
            };

            font.MeasureText(text, out SKRect textBounds, paint);
            textBounds.Offset(x, y);
            return textBounds;
        }




        public (string Type, float XMin, float XMax, float YMin, float YMax) GetImage(XElement element)
        {
            var parentDim = GetAbsoluteParentDimensions(element);
            float x = ConvertToPixelsOrPercentage(element.Attribute("x")?.Value ?? "0", parentDim.Width);
            float y = ConvertToPixelsOrPercentage(element.Attribute("y")?.Value ?? "0", parentDim.Height);
            float width = ConvertToPixelsOrPercentage(element.Attribute("width")?.Value ?? "0", parentDim.Width);
            float height = ConvertToPixelsOrPercentage(element.Attribute("height")?.Value ?? "0", parentDim.Height);
            float xMin = x; float xMax = x + width; float yMin = y; float yMax = y + height;
            // Was "rect" here - mislabels every <image> element's bounds entry as a rectangle, breaking
            // any downstream code that filters/switches on Type.
            return ("image", xMin, xMax, yMin, yMax);
        }
    }

}
