namespace twSharp.text
{
    /// <summary>
    /// Lightweight integer point for cross-platform table/RTF/WMF coordinates.
    /// </summary>
    public struct Point
    {
        public int X;
        public int Y;

        public Point(int x, int y)
        {
            X = x;
            Y = y;
        }
    }
}
