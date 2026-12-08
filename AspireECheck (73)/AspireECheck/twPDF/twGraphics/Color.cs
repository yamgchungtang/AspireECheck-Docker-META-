using System;
using System.Collections.Generic;
using System.Globalization;

namespace twGraphics
{
    /// <summary>
    /// A color encoded in sRGB.
    /// </summary>
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    public struct Color
    {
        public byte B;
        public byte G;
        public byte R;
        public byte A;

        [System.Runtime.Serialization.IgnoreDataMember]
        public double Red { get { return R / 255.0; } set { R = Round(value); } }
        [System.Runtime.Serialization.IgnoreDataMember]
        public double Green { get { return G / 255.0; } set { G = Round(value); } }
        [System.Runtime.Serialization.IgnoreDataMember]
        public double Blue { get { return B / 255.0; } set { B = Round(value); } }
        [System.Runtime.Serialization.IgnoreDataMember]
        public double Alpha { get { return A / 255.0; } set { A = Round(value); } }
        [System.Runtime.Serialization.IgnoreDataMember]
        public double Hue
        {
            get { return ToHSB()[0]; }
            set
            {
                var hsb = ToHSB();
                var c = Color.FromHSB(value, hsb[1], hsb[2], 1);
                R = c.R; G = c.G; B = c.B;
            }
        }
        [System.Runtime.Serialization.IgnoreDataMember]
        public double Saturation
        {
            get { return ToHSB()[1]; }
            set
            {
                var hsb = ToHSB();
                var c = Color.FromHSB(value, hsb[1], hsb[2], 1);
                R = c.R; G = c.G; B = c.B;
            }
        }
        [System.Runtime.Serialization.IgnoreDataMember]
        public double Brightness
        {
            get { return Value; }
            set
            {
                Value = value;
            }
        }
        [System.Runtime.Serialization.IgnoreDataMember]
        public double Value
        {
            get { return ToHSV()[2]; }
            set
            {
                var c = WithValue(value);
                R = c.R; G = c.G; B = c.B;
            }
        }

        static byte Round(double c)
        {
            return (byte)(Math.Min(255, Math.Max(0, (int)(c * 255 + 0.5))));
        }

        [System.Runtime.Serialization.IgnoreDataMember]
        public int Argb
        {
            get
            {
                return (A << 24) | (R << 16) | (G << 8) | B;
            }
        }
        [System.Runtime.Serialization.IgnoreDataMember]
        public int Rgba
        {
            get
            {
                return (R << 24) | (G << 16) | (B << 8) | A;
            }
        }
        [System.Runtime.Serialization.IgnoreDataMember]
        public int Abgr
        {
            get
            {
                return (A << 24) | (B << 16) | (G << 8) | R;
            }
        }

        Color(byte r, byte g, byte b, byte a)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }

        public Color(double red, double green, double blue, double alpha)
        {
            R = (byte)(Math.Min(255, Math.Max(0, (int)(red * 255 + 0.5))));
            G = (byte)(Math.Min(255, Math.Max(0, (int)(green * 255 + 0.5))));
            B = (byte)(Math.Min(255, Math.Max(0, (int)(blue * 255 + 0.5))));
            A = (byte)(Math.Min(255, Math.Max(0, (int)(alpha * 255 + 0.5))));
        }
        public Color(double red, double green, double blue)
        {
            R = (byte)(Math.Min(255, Math.Max(0, (int)(red * 255 + 0.5))));
            G = (byte)(Math.Min(255, Math.Max(0, (int)(green * 255 + 0.5))));
            B = (byte)(Math.Min(255, Math.Max(0, (int)(blue * 255 + 0.5))));
            A = 255;
        }
        public Color(double white, double alpha = 1.0)
        {
            var W = (byte)(Math.Min(255, Math.Max(0, (int)(white * 255 + 0.5))));
            R = W;
            G = W;
            B = W;
            A = (byte)(Math.Min(255, Math.Max(0, (int)(alpha * 255 + 0.5))));
        }
        public Color(string colorString)
        {
            Color color;
            if (Colors.TryParse(colorString, out color))
            {
                R = color.R;
                G = color.G;
                B = color.B;
                A = color.A;
            }
            else
            {
                throw new ArgumentException("Bad color string: " + colorString);
            }
        }
        public static implicit operator Color(string colorString) => new Color(colorString);

        public override bool Equals(object obj)
        {
            if (obj is Color)
            {
                return this == ((Color)obj);
            }
            return false;
        }

        public override int GetHashCode()
        {
            return R.GetHashCode() * 5 + G.GetHashCode() * 13 + B.GetHashCode() * 19 + A.GetHashCode() * 29;
        }

        public static bool operator ==(Color a, Color b)
        {
            return a.R == b.R && a.G == b.G && a.B == b.B && a.A == b.A;
        }

        public static bool operator !=(Color a, Color b)
        {
            return a.R != b.R || a.G != b.G || a.B != b.B || a.A != b.A;
        }

        public Color BlendWith(Color other, double otherWeight)
        {
            var t = otherWeight;
            var t1 = 1 - t;
            var r = Red * t1 + other.Red * t;
            var g = Green * t1 + other.Green * t;
            var b = Blue * t1 + other.Blue * t;
            var a = Alpha * t1 + other.Alpha * t;
            return new Color(r, g, b, a);
        }

        public Color WithAlpha(double alpha)
        {
            var a = (byte)(Math.Min(255, Math.Max(0, (int)(alpha * 255 + 0.5))));
            return new Color(R, G, B, a);
        }

        public Color WithHue(double hue)
        {
            var hsb = ToHSB();
            return Color.FromHSB(hue, hsb[1], hsb[2], hsb[3]);
        }

        public Color WithSaturation(double saturation)
        {
            var hsb = ToHSB();
            return Color.FromHSB(hsb[0], saturation, hsb[2], hsb[3]);
        }

        public Color WithBrightness(double brightness)
        {
            return WithValue(brightness);
        }

        public Color WithValue(double value)
        {
            var hsb = ToHSB();
            return Color.FromHSV(hsb[0], hsb[1], value, hsb[3]);
        }

        public static Color FromRGB(double red, double green, double blue, double alpha = 1)
        {
            return new Color(red, green, blue, alpha);
        }

        public static Color FromWhite(double white, double alpha = 1)
        {
            return new Color(white, white, white, alpha);
        }

        public static Color FromRGB(int rgb)
        {
            var w = 1.0 / 255;
            var r = ((rgb >> 16) & 0xFF) * w;
            var g = ((rgb >> 8) & 0xFF) * w;
            var b = ((rgb >> 0) & 0xFF) * w;
            return new Color(r, g, b, 1);
        }

        public static Color FromHSL(double hue, double saturation, double lightness, double alpha = 1.0)
        {
            var c = (1 - Math.Abs(2 * lightness - 1)) * saturation;
            var hp = hue;
            if (hp < 0)
                hp = 1 - ((-hp) % 1);
            if (hp > 1)
                hp = hp % 1;
            hp *= 6;
            var x = c * (1 - Math.Abs((hp % 2) - 1));
            double r1, g1, b1;
            if (hp < 1)
            {
                r1 = c;
                g1 = x;
                b1 = 0;
            }
            else if (hp < 2)
            {
                r1 = x;
                g1 = c;
                b1 = 0;
            }
            else if (hp < 3)
            {
                r1 = 0;
                g1 = c;
                b1 = x;
            }
            else if (hp < 4)
            {
                r1 = 0;
                g1 = x;
                b1 = c;
            }
            else if (hp < 5)
            {
                r1 = x;
                g1 = 0;
                b1 = c;
            }
            else
            {
                r1 = c;
                g1 = 0;
                b1 = x;
            }
            var m = lightness - 0.5 * c;
            return new Color(r1 + m, g1 + m, b1 + m, alpha);
        }

        public static Color FromHSB(double hue, double saturation, double brightness, double alpha = 1.0)
        {
            return FromHSV(hue, saturation, brightness, alpha);
        }

        public double[] ToHSB()
        {
            return ToHSV();
        }

        public double[] ToHSV()
        {
            var r = new double[4];

            int cmax = (R > G) ? R : G;
            if (B > cmax)
                cmax = B;
            int cmin = (R < G) ? R : G;
            if (B < cmin)
                cmin = B;

            var brightness = cmax / 255.0;
            double hue, saturation;
            if (cmax != 0)
            {
                saturation = (cmax - cmin) / (double)cmax;
            }
            else
            {
                saturation = 0;
            }
            if (saturation == 0)
            {
                hue = 0;
            }
            else
            {
                var redc = (cmax - R) / (double)(cmax - cmin);
                var greenc = (cmax - G) / (double)(cmax - cmin);
                var bluec = (cmax - B) / (double)(cmax - cmin);
                if (R == cmax)
                    hue = bluec - greenc;
                else if (G == cmax)
                    hue = 2 + redc - bluec;
                else
                    hue = 4 + greenc - redc;
                hue = hue / 6;
                if (hue < 0)
                {
                    hue = hue + 1;
                }
            }
            r[0] = hue;
            r[1] = saturation;
            r[2] = brightness;
            r[3] = Alpha;
            return r;
        }

        public static Color FromHSV(double hue, double saturation, double value, double alpha = 1.0)
        {
            var c = saturation * value;
            var hp = hue;
            if (hp < 0)
                hp = 1 - ((-hp) % 1);
            if (hp > 1)
                hp = hp % 1;
            hp *= 6;
            var x = c * (1 - Math.Abs((hp % 2) - 1));
            double r1, g1, b1;
            if (hp < 1)
            {
                r1 = c;
                g1 = x;
                b1 = 0;
            }
            else if (hp < 2)
            {
                r1 = x;
                g1 = c;
                b1 = 0;
            }
            else if (hp < 3)
            {
                r1 = 0;
                g1 = c;
                b1 = x;
            }
            else if (hp < 4)
            {
                r1 = 0;
                g1 = x;
                b1 = c;
            }
            else if (hp < 5)
            {
                r1 = x;
                g1 = 0;
                b1 = c;
            }
            else
            {
                r1 = c;
                g1 = 0;
                b1 = x;
            }
            var m = value - c;
            return new Color(r1 + m, g1 + m, b1 + m, alpha);
        }

        public string HtmlString
        {
            get
            {
                return string.Format("#{0:X2}{1:X2}{2:X2}", R, G, B);
            }
        }

        public override string ToString()
        {
            return string.Format(CultureInfo.InvariantCulture, "Color ({0}, {1}, {2}, {3})", Red, Green, Blue, Alpha);
        }
    }

    public static class Colors
    {
        public static readonly Color Clear = new Color(0, 0, 0, 0);
        public static readonly Color Black = new Color(0, 0, 0, 1);
        public static readonly Color DarkGray = new Color(0.25, 0.25, 0.25, 1);
        public static readonly Color Gray = new Color(0.5, 0.5, 0.5, 1);
        public static readonly Color LightGray = new Color(0.75, 0.75, 0.75, 1);
        public static readonly Color White = new Color(1, 1, 1, 1);
        public static readonly Color Red = new Color(1, 0, 0, 1);
        public static readonly Color Orange = new Color(1, 0xA5 / 255.0, 0, 1);
        public static readonly Color Yellow = new Color(1, 1, 0, 1);
        public static readonly Color Green = new Color(0, 1, 0, 1);
        public static readonly Color Blue = new Color(0, 0, 1, 1);

        static readonly Dictionary<string, Color> names = new Dictionary<string, Color>();

        static Colors()
        {
            names["transparent"] = Colors.Clear;
            names["clear"] = Colors.Clear;
            names["aliceblue"] = new Color(240 / 255f, 248 / 255f, 255 / 255f);
            names["antiquewhite"] = new Color(250 / 255f, 235 / 255f, 215 / 255f);
            names["aqua"] = new Color(0 / 255f, 255 / 255f, 255 / 255f);
            names["aquamarine"] = new Color(127 / 255f, 255 / 255f, 212 / 255f);
            names["azure"] = new Color(240 / 255f, 255 / 255f, 255 / 255f);
            names["beige"] = new Color(245 / 255f, 245 / 255f, 220 / 255f);
            names["bisque"] = new Color(255 / 255f, 228 / 255f, 196 / 255f);
            names["black"] = new Color(0 / 255f, 0 / 255f, 0 / 255f);
            names["blanchedalmond"] = new Color(255 / 255f, 235 / 255f, 205 / 255f);
            names["blue"] = new Color(0 / 255f, 0 / 255f, 255 / 255f);
            names["blueviolet"] = new Color(138 / 255f, 43 / 255f, 226 / 255f);
            names["brown"] = new Color(165 / 255f, 42 / 255f, 42 / 255f);
            names["burlywood"] = new Color(222 / 255f, 184 / 255f, 135 / 255f);
            names["cadetblue"] = new Color(95 / 255f, 158 / 255f, 160 / 255f);
            names["chartreuse"] = new Color(127 / 255f, 255 / 255f, 0 / 255f);
            names["chocolate"] = new Color(210 / 255f, 105 / 255f, 30 / 255f);
            names["coral"] = new Color(255 / 255f, 127 / 255f, 80 / 255f);
            names["cornflowerblue"] = new Color(100 / 255f, 149 / 255f, 237 / 255f);
            names["cornsilk"] = new Color(255 / 255f, 248 / 255f, 220 / 255f);
            names["crimson"] = new Color(220 / 255f, 20 / 255f, 60 / 255f);
            names["cyan"] = new Color(0 / 255f, 255 / 255f, 255 / 255f);
            names["darkblue"] = new Color(0 / 255f, 0 / 255f, 139 / 255f);
            names["darkcyan"] = new Color(0 / 255f, 139 / 255f, 139 / 255f);
            names["darkgoldenrod"] = new Color(184 / 255f, 134 / 255f, 11 / 255f);
            names["darkgray"] = new Color(169 / 255f, 169 / 255f, 169 / 255f);
            names["darkgreen"] = new Color(0 / 255f, 100 / 255f, 0 / 255f);
            names["darkgrey"] = new Color(169 / 255f, 169 / 255f, 169 / 255f);
            names["darkkhaki"] = new Color(189 / 255f, 183 / 255f, 107 / 255f);
            names["darkmagenta"] = new Color(139 / 255f, 0 / 255f, 139 / 255f);
            names["darkolivegreen"] = new Color(85 / 255f, 107 / 255f, 47 / 255f);
            names["darkorange"] = new Color(255 / 255f, 140 / 255f, 0 / 255f);
            names["darkorchid"] = new Color(153 / 255f, 50 / 255f, 204 / 255f);
            names["darkred"] = new Color(139 / 255f, 0 / 255f, 0 / 255f);
            names["darksalmon"] = new Color(233 / 255f, 150 / 255f, 122 / 255f);
            names["darkseagreen"] = new Color(143 / 255f, 188 / 255f, 143 / 255f);
            names["darkslateblue"] = new Color(72 / 255f, 61 / 255f, 139 / 255f);
            names["darkslategray"] = new Color(47 / 255f, 79 / 255f, 79 / 255f);
            names["darkslategrey"] = new Color(47 / 255f, 79 / 255f, 79 / 255f);
            names["darkturquoise"] = new Color(0 / 255f, 206 / 255f, 209 / 255f);
            names["darkviolet"] = new Color(148 / 255f, 0 / 255f, 211 / 255f);
            names["deeppink"] = new Color(255 / 255f, 20 / 255f, 147 / 255f);
            names["deepskyblue"] = new Color(0 / 255f, 191 / 255f, 255 / 255f);
            names["dimgray"] = new Color(105 / 255f, 105 / 255f, 105 / 255f);
            names["dimgrey"] = new Color(105 / 255f, 105 / 255f, 105 / 255f);
            names["dodgerblue"] = new Color(30 / 255f, 144 / 255f, 255 / 255f);
            names["firebrick"] = new Color(178 / 255f, 34 / 255f, 34 / 255f);
            names["floralwhite"] = new Color(255 / 255f, 250 / 255f, 240 / 255f);
            names["forestgreen"] = new Color(34 / 255f, 139 / 255f, 34 / 255f);
            names["fuchsia"] = new Color(255 / 255f, 0 / 255f, 255 / 255f);
            names["gainsboro"] = new Color(220 / 255f, 220 / 255f, 220 / 255f);
            names["ghostwhite"] = new Color(248 / 255f, 248 / 255f, 255 / 255f);
            names["gold"] = new Color(255, 215, 0);
            names["goldenrod"] = new Color(218, 165, 32);
            names["gray"] = new Color(128, 128, 128);
            names["grey"] = new Color(128, 128, 128);
            names["green"] = new Color(0, 128, 0);
            names["greenyellow"] = new Color(173, 255, 47);
            names["honeydew"] = new Color(240, 255, 240);
            names["hotpink"] = new Color(255, 105, 180);
            names["indianred"] = new Color(205, 92, 92);
            names["indigo"] = new Color(75, 0, 130);
            names["ivory"] = new Color(255, 255, 240);
            names["khaki"] = new Color(240, 230, 140);
            names["lavender"] = new Color(230, 230, 250);
            names["lavenderblush"] = new Color(255, 240, 245);
            names["lawngreen"] = new Color(124, 252, 0);
            names["lemonchiffon"] = new Color(255, 250, 205);
            names["lightblue"] = new Color(173/255f, 216 / 255f, 230 / 255f);
            names["lightcoral"] = new Color(240 / 255f, 128 / 255f, 128 / 255f);
            names["lightcyan"] = new Color(224 / 255f, 255 / 255f, 255 / 255f);
            names["lightgoldenrodyellow"] = new Color(250 / 255f, 250 / 255f, 210 / 255f);
            names["lightgray"] = new Color(211 / 255f, 211 / 255f, 211 / 255f);
            names["lightgreen"] = new Color(144 / 255f, 238 / 255f, 144 / 255f);
            names["lightgrey"] = new Color(211 / 255f, 211 / 255f, 211 / 255f);
            names["lightpink"] = new Color(255 / 255f, 182 / 255f, 193 / 255f);
            names["lightsalmon"] = new Color(255 / 255f, 160 / 255f, 122 / 255f);
            names["lightseagreen"] = new Color(32 / 255f, 178 / 255f, 170 / 255f);
            names["lightskyblue"] = new Color(135 / 255f, 206 / 255f, 250 / 255f);
            names["lightslategray"] = new Color(119 / 255f, 136 / 255f, 153 / 255f);
            names["lightslategrey"] = new Color(119 / 255f, 136 / 255f, 153 / 255f);
            names["lightsteelblue"] = new Color(176 / 255f, 196 / 255f, 222 / 255f);
            names["lightyellow"] = new Color(255 / 255f, 255 / 255f, 224 / 255f);
            names["lime"] = new Color(0 / 255f, 255 / 255f, 0);
            names["limegreen"] = new Color(50 / 255f, 205 / 255f, 50 / 255f);
            names["linen"] = new Color(250 / 255f, 240 / 255f, 230 / 255f);
            names["magenta"] = new Color(255 / 255f, 0 / 255f, 255 / 255f);
            names["maroon"] = new Color(128 / 255f, 0 / 255f, 0 / 255f);
            names["mediumaquamarine"] = new Color(102 / 255f, 205 / 255f, 170 / 255f);
            names["mediumblue"] = new Color(0 / 255f, 0, 205 / 255f);
            names["mediumorchid"] = new Color(186 / 255f, 85 / 255f, 211 / 255f);
            names["mediumpurple"] = new Color(147 / 255f, 112 / 255f, 219 / 255f);
            names["mediumseagreen"] = new Color(60 / 255f, 179 / 255f, 113 / 255f);
            names["mediumslateblue"] = new Color(123 / 255f, 104 / 255f, 238 / 255f);
            names["mediumspringgreen"] = new Color(0 / 255f, 250 / 255f, 154 / 255f);
            names["mediumturquoise"] = new Color(72 / 255f, 209 / 255f, 204 / 255f);
            names["mediumvioletred"] = new Color(199 / 255f, 21 / 255f, 133 / 255f);
            names["midnightblue"] = new Color(25 / 255f, 25 / 255f, 112 / 255f);
            names["mintcream"] = new Color(245 / 255f, 255 / 255f, 250 / 255f);
            names["mistyrose"] = new Color(255 / 255f, 228 / 255f, 225 / 255f);
            names["moccasin"] = new Color(255 / 255f, 228 / 255f, 181 / 255f);
            names["navajowhite"] = new Color(255 / 255f, 222 / 255f, 173 / 255f);
            names["navy"] = new Color(0, 0, 128 / 255f);
            names["oldlace"] = new Color(253 / 255f, 245 / 255f, 230 / 255f);
            names["olive"] = new Color(128 / 255f, 128 / 255f, 0);
            names["olivedrab"] = new Color(107 / 255f, 142 / 255f, 35 / 255f);
            names["orange"] = new Color(255 / 255f, 165 / 255f, 0);
            names["orangered"] = new Color(255 / 255f, 69 / 255f, 0);
            names["orchid"] = new Color(218 / 255f, 112 / 255f, 214 / 255f);
            names["palegoldenrod"] = new Color(238 / 255f, 232 / 255f, 170 / 255f);
            names["palegreen"] = new Color(152 / 255f, 251 / 255f, 152 / 255f);
            names["paleturquoise"] = new Color(175 / 255f, 238 / 255f, 238 / 255f);
            names["palevioletred"] = new Color(219 / 255f, 112 / 255f, 147 / 255f);
            names["papayawhip"] = new Color(255 / 255f, 239 / 255f, 213 / 255f);
            names["peachpuff"] = new Color(255 / 255f, 218 / 255f, 185 / 255f);
            names["peru"] = new Color(205 / 255f, 133 / 255f, 63 / 255f);
            names["pink"] = new Color(255 / 255f, 192 / 255f, 203 / 255f);
            names["plum"] = new Color(221 / 255f, 160 / 255f, 221 / 255f);
            names["powderblue"] = new Color(176 / 255f, 224 / 255f, 230 / 255f);
            names["purple"] = new Color(128 / 255f, 0, 128 / 255f);
            names["red"] = new Color(255 / 255f, 0, 0);
            names["rosybrown"] = new Color(188 / 255f, 143 / 255f, 143 / 255f);
            names["royalblue"] = new Color(65 / 255f, 105 / 255f, 225 / 255f);
            names["saddlebrown"] = new Color(139 / 255f, 69 / 255f, 19 / 255f);
            names["salmon"] = new Color(250 / 255f, 128 / 255f, 114 / 255f);
            names["sandybrown"] = new Color(244 / 255f, 164 / 255f, 96 / 255f);
            names["seagreen"] = new Color(46 / 255f, 139 / 255f, 87 / 255f);
            names["seashell"] = new Color(255 / 255f, 245 / 255f, 238 / 255f);
            names["sienna"] = new Color(160 / 255f, 82 / 255f, 45 / 255f);
            names["silver"] = new Color(192 / 255f, 192 / 255f, 192 / 255f);
            names["skyblue"] = new Color(135 / 255f, 206 / 255f, 235 / 255f);
            names["slateblue"] = new Color(106 / 255f, 90 / 255f, 205 / 255f);
            names["slategray"] = new Color(112 / 255f, 128 / 255f, 144 / 255f);
            names["slategrey"] = new Color(112 / 255f, 128 / 255f, 144 / 255f);
            names["snow"] = new Color(255 / 255f, 250 / 255f, 250 / 255f);
            names["springgreen"] = new Color(0, 255 / 255f, 127 / 255f);
            names["steelblue"] = new Color(70 / 255f, 130 / 255f, 180 / 255f);
            names["tan"] = new Color(210 / 255f, 180 / 255f, 140 / 255f);
            names["teal"] = new Color(0, 128 / 255f, 128 / 255f);
            names["thistle"] = new Color(216 / 255f, 191 / 255f, 216 / 255f);
            names["tomato"] = new Color(255 / 255f, 99 / 255f, 71 / 255f);
            names["turquoise"] = new Color(64 / 255f, 224 / 255f, 208 / 255f);
            names["violet"] = new Color(238 / 255f, 130 / 255f, 238 / 255f);
            names["wheat"] = new Color(245 / 255f, 222 / 255f, 179 / 255f);
            names["white"] = new Color(255 / 255f, 255 / 255f, 255 / 255f);
            names["whitesmoke"] = new Color(245 / 255f, 245 / 255f, 245 / 255f);
            names["yellow"] = new Color(255 / 255f, 255 / 255f, 0 / 255f);
            names["yellowgreen"] = new Color(154 / 255f, 205 / 255f, 50 / 255f);
        }

        public static bool TryParse(string colorString, out Color color)
        {
            if (string.IsNullOrWhiteSpace(colorString))
            {
                color = Colors.Clear;
                return false;
            }

            var s = colorString.Trim();

            if (s.Length == 7 && s[0] == '#')
            {

                var icult = CultureInfo.InvariantCulture;

                var r = int.Parse(s.Substring(1, 2), NumberStyles.HexNumber, icult);
                var g = int.Parse(s.Substring(3, 2), NumberStyles.HexNumber, icult);
                var b = int.Parse(s.Substring(5, 2), NumberStyles.HexNumber, icult);

                color = new Color
                {
                    R = (byte)r,
                    G = (byte)g,
                    B = (byte)b,
                    A = 255
                };
                return true;
            }
            else if (s.Length == 4 && s[0] == '#')
            {

                var icult = CultureInfo.InvariantCulture;

                var r = int.Parse(s.Substring(1, 1), NumberStyles.HexNumber, icult);
                var g = int.Parse(s.Substring(2, 1), NumberStyles.HexNumber, icult);
                var b = int.Parse(s.Substring(3, 1), NumberStyles.HexNumber, icult);

                color = new Color
                {
                    R = (byte)((r << 4) | r),
                    G = (byte)((g << 4) | g),
                    B = (byte)((b << 4) | b),
                    A = 255
                };
                return true;
            }

            Color nc;
            if (names.TryGetValue(s.ToLowerInvariant(), out nc))
            {
                color = nc;
                return true;
            }

            color = Colors.Clear;
            return false;
        }
    }
}

