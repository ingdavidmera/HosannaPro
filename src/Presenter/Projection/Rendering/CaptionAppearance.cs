using System;
using System.Drawing;
using System.Text.Json;
using Presentador.Model;

namespace Presentador.Projection;

internal sealed record CaptionTypeface(string Family, FontTraits Traits, int ColorArgb);

internal sealed record CaptionHeading(string Text, int FontPercent, CaptionTypeface Typeface);

internal sealed record CaptionAppearance
{
    private static readonly CaptionTypeface DefaultTypeface = new("Segoe UI", FontTraits.Bold, Color.White.ToArgb());
    internal const int MinLineSpacingPercent = 100;
    internal const int MaxLineSpacingPercent = 170;
    internal const int MaxOutlinePercent = 35;

    public CaptionTypeface Body { get; init; } = DefaultTypeface;
    public CaptionHeading Title { get; init; } = new("", 6, DefaultTypeface);
    public CaptionHeading Subtitle { get; init; } = new("", 4, DefaultTypeface with { Traits = FontTraits.Regular });
    public CaptionAlignment? TitleHorizontal { get; init; }
    public VerticalOrientation TitleVertical { get; init; } = VerticalOrientation.Top;
    public bool UseAudioTitle { get; init; }
    public int LineSpacingPercent { get; init; } = 112;
    public int OutlinePercent { get; init; } = 17;
    public int OutlineColorArgb { get; init; } = Color.Black.ToArgb();
    public bool ShadowEnabled { get; init; }
    public int ShadowColorArgb { get; init; } = Color.FromArgb(180, Color.Black).ToArgb();

    public static CaptionAppearance Default { get; } = new();

    public string GetTitle(string audioTitle) => UseAudioTitle ? audioTitle : Title.Text;

    public static CaptionAppearance Load(string serialized)
    {
        if (string.IsNullOrWhiteSpace(serialized))
            return Default;

        try
        {
            var appearance = JsonSerializer.Deserialize<CaptionAppearance>(serialized);
            if (appearance == null)
                return Default;

            return appearance with
            {
                Body = appearance.Body ?? Default.Body,
                Title = NormalizeHeading(appearance.Title, Default.Title),
                Subtitle = NormalizeHeading(appearance.Subtitle, Default.Subtitle),
                TitleHorizontal = appearance.TitleHorizontal is CaptionAlignment.Left or CaptionAlignment.Center or CaptionAlignment.Right
                    ? appearance.TitleHorizontal : null,
                TitleVertical = Enum.IsDefined(appearance.TitleVertical) ? appearance.TitleVertical : Default.TitleVertical,
                LineSpacingPercent = Math.Clamp(appearance.LineSpacingPercent, MinLineSpacingPercent, MaxLineSpacingPercent),
                OutlinePercent = Math.Clamp(appearance.OutlinePercent, 0, MaxOutlinePercent)
            };
        }
        catch (JsonException error)
        {
            Serilog.Log.Warning(error, "No se pudo leer el estilo guardado de los subtítulos");
            return Default;
        }
    }

    private static CaptionHeading NormalizeHeading(CaptionHeading heading, CaptionHeading fallback) => heading == null
        ? fallback
        : heading with
        {
            Typeface = heading.Typeface ?? fallback.Typeface,
            FontPercent = Math.Clamp(heading.FontPercent, CaptionStyle.MinFontPercent, CaptionStyle.MaxFontPercent)
        };
}
