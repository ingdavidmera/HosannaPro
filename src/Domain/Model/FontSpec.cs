using System;

namespace Presentador.Model;

[Flags]
public enum FontTraits
{
    Regular = 0,
    Bold = 1,
    Italic = 2,
    Underline = 4,
    Strikeout = 8
}

public sealed record FontSpec(string Name, float Size, FontTraits Traits = FontTraits.Regular)
{
    public bool Bold => (Traits & FontTraits.Bold) != 0;
    public bool Italic => (Traits & FontTraits.Italic) != 0;
}
