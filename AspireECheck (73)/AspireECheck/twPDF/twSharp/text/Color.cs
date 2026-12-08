using System;

namespace twSharp.text
{
    /// <summary>
    /// Cross-platform color value (ARGB), no System.Drawing dependency.
    /// </summary>
    public class Color
    {
        public static readonly Color WHITE = new Color(255, 255, 255);
        public static readonly Color LIGHT_GRAY = new Color(192, 192, 192);
        public static readonly Color GRAY = new Color(128, 128, 128);
        public static readonly Color DARK_GRAY = new Color(64, 64, 64);
        public static readonly Color BLACK = new Color(0, 0, 0);
        public static readonly Color RED = new Color(255, 0, 0);
        public static readonly Color PINK = new Color(255, 175, 175);
        public static readonly Color ORANGE = new Color(255, 200, 0);
        public static readonly Color YELLOW = new Color(255, 255, 0);
        public static readonly Color GREEN = new Color(0, 255, 0);
        public static readonly Color MAGENTA = new Color(255, 0, 255);
        public static readonly Color CYAN = new Color(0, 255, 255);
        public static readonly Color BLUE = new Color(0, 0, 255);

        private const double FACTOR = 0.7;
        private readonly int a;
        private readonly int r;
        private readonly int g;
        private readonly int b;

        public Color(int red, int green, int blue)
            : this(red, green, blue, 255)
        {
        }

        public Color(int red, int green, int blue, int alpha)
        {
            r = ClampByte(red);
            g = ClampByte(green);
            b = ClampByte(blue);
            a = ClampByte(alpha);
        }

        public Color(float red, float green, float blue)
            : this(red, green, blue, 1f)
        {
        }

        public Color(float red, float green, float blue, float alpha)
            : this(
                (int)(Clamp01(red) * 255 + 0.5f),
                (int)(Clamp01(green) * 255 + 0.5f),
                (int)(Clamp01(blue) * 255 + 0.5f),
                (int)(Clamp01(alpha) * 255 + 0.5f))
        {
        }

        public Color(int argb)
        {
            a = (argb >> 24) & 0xFF;
            r = (argb >> 16) & 0xFF;
            g = (argb >> 8) & 0xFF;
            b = argb & 0xFF;
        }

        public int A => a;
        public int R => r;
        public int G => g;
        public int B => b;

        public Color Brighter()
        {
            int rr = r;
            int gg = g;
            int bb = b;

            int i = (int)(1.0 / (1.0 - FACTOR));
            if (rr == 0 && gg == 0 && bb == 0)
            {
                return new Color(i, i, i, a);
            }
            if (rr > 0 && rr < i) rr = i;
            if (gg > 0 && gg < i) gg = i;
            if (bb > 0 && bb < i) bb = i;

            return new Color(
                Math.Min((int)(rr / FACTOR), 255),
                Math.Min((int)(gg / FACTOR), 255),
                Math.Min((int)(bb / FACTOR), 255),
                a);
        }

        public Color Darker()
        {
            return new Color(
                Math.Max((int)(r * FACTOR), 0),
                Math.Max((int)(g * FACTOR), 0),
                Math.Max((int)(b * FACTOR), 0),
                a);
        }

        public override bool Equals(object obj)
        {
            if (obj is not Color other)
                return false;

            return a == other.a && r == other.r && g == other.g && b == other.b;
        }

        public override int GetHashCode()
        {
            return ToArgb().GetHashCode();
        }

        public int ToArgb()
        {
            return (a << 24) | (r << 16) | (g << 8) | b;
        }

        private static int ClampByte(int value) => Math.Min(255, Math.Max(0, value));

        private static float Clamp01(float value) => Math.Min(1f, Math.Max(0f, value));
    }
}
