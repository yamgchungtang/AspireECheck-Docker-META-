namespace twSharp.text
{
    /// <summary>
    /// Lightweight integer dimension for cross-platform table sizing.
    /// Keeps compatibility with legacy width/height naming.
    /// </summary>
    public struct Dimension
    {
        public int Width;
        public int Height;

        public int width
        {
            get => Width;
            set => Width = value;
        }

        public int height
        {
            get => Height;
            set => Height = value;
        }

        public Dimension(int width, int height)
        {
            Width = width;
            Height = height;
        }
    }
}
