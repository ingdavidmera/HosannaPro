using System.Drawing;
using Presentador.Model;

namespace Presentador.Projection;

internal static class DrawingFont
{
    public static FontSpec ToFontSpec(this Font font) => new(font.Name, font.SizeInPoints, (FontTraits)font.Style);

    public static Font ToDrawingFont(this FontSpec font) => new(font.Name, font.Size, (FontStyle)font.Traits);
}
