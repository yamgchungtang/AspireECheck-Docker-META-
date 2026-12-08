using System;
using System.Collections.Generic;
using System.Linq;

namespace twGraphics
{
    public interface IDrawable
    {
        void Draw(ICanvas canvas);
    }
}
