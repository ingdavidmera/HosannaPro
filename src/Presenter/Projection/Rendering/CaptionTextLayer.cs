using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Presentador.Model;
using Presentador.Properties;

namespace Presentador.Projection;

public enum CaptionAlignment { Left, Center, Right, Justified }
public enum CaptionLayout { FullWidth, LeftColumn, RightColumn }

internal readonly record struct CaptionStyle(CaptionAlignment Horizontal, VerticalOrientation Vertical, int FontPercent, int MarginPercent,
    CaptionLayout Layout = CaptionLayout.FullWidth, int ColumnWidthPercent = 40)
{
    public const int MinFontPercent = 3;
    public const int MaxFontPercent = 12;
    public const int MinMarginPercent = 2;
    public const int MaxMarginPercent = 20;
    public const int MinColumnWidthPercent = 20;
    public const int MaxColumnWidthPercent = 50;
    public CaptionAppearance Appearance { get; init; } = CaptionAppearance.Default;
    public static CaptionStyle Default => new(CaptionAlignment.Center, VerticalOrientation.Bottom, 5, 8);

    public static CaptionStyle FromSettings(Settings settings) => new CaptionStyle(
        Enum.IsDefined(settings.CaptionHorizontal) ? settings.CaptionHorizontal : Default.Horizontal,
        Enum.IsDefined(settings.CaptionVertical) ? settings.CaptionVertical : Default.Vertical,
        Math.Clamp(settings.CaptionFontPercent, MinFontPercent, MaxFontPercent),
        Math.Clamp(settings.CaptionMarginPercent, MinMarginPercent, MaxMarginPercent),
        Enum.IsDefined(settings.CaptionLayout) ? settings.CaptionLayout : Default.Layout,
        Math.Clamp(settings.CaptionColumnWidthPercent, MinColumnWidthPercent, MaxColumnWidthPercent))
    {
        Appearance = CaptionAppearance.Load(settings.CaptionAppearanceProfile)
    };

    public void Apply(Settings settings)
    {
        settings.CaptionHorizontal = Horizontal;
        settings.CaptionVertical = Vertical;
        settings.CaptionFontPercent = FontPercent;
        settings.CaptionMarginPercent = MarginPercent;
        settings.CaptionLayout = Layout;
        settings.CaptionColumnWidthPercent = ColumnWidthPercent;
        settings.CaptionAppearanceProfile = JsonSerializer.Serialize(Appearance);
    }
}

internal sealed class CaptionTextLayer(string text, CaptionStyle style, string audioTitle = null) : BaseLayer
{
    private readonly CaptionAppearance _appearance = style.Appearance ?? CaptionAppearance.Default;
    private readonly string _title = (style.Appearance ?? CaptionAppearance.Default).GetTitle(audioTitle);

    internal bool HasText => !string.IsNullOrWhiteSpace(text) || !string.IsNullOrWhiteSpace(_title)
        || !string.IsNullOrWhiteSpace(_appearance.Subtitle.Text);

    internal Bitmap CreatePreview(ImageLayer background, Color canvas)
    {
        var bitmap = new Bitmap(640, 360);
        try
        {
            using var graphics = Graphics.FromImage(bitmap);
            graphics.Clear(canvas);
            background?.WriteOut(graphics);
            WriteOut(graphics);
            return bitmap;
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }
    }

    public override void WriteOut(Graphics graphics, object[] args)
    {
        if (!HasText)
            return;

        var bounds = graphics.VisibleClipBounds;
        var margin = Math.Clamp(style.MarginPercent, CaptionStyle.MinMarginPercent, CaptionStyle.MaxMarginPercent) / 100f;
        var safeArea = RectangleF.Inflate(bounds, -bounds.Width * margin, -bounds.Height * margin);
        var area = safeArea;
        var useColumn = style.Layout is CaptionLayout.LeftColumn or CaptionLayout.RightColumn;
        if (useColumn)
        {
            var columnWidth = Math.Clamp(style.ColumnWidthPercent, CaptionStyle.MinColumnWidthPercent, CaptionStyle.MaxColumnWidthPercent);
            var width = area.Width * columnWidth / 100f;
            area = new RectangleF(style.Layout == CaptionLayout.RightColumn ? area.Right - width : area.Left,
                area.Top, width, area.Height);
        }

        var em = bounds.Height / 100f;
        var bodyPercent = Math.Clamp(style.FontPercent, CaptionStyle.MinFontPercent, CaptionStyle.MaxFontPercent);
        var titlePercent = string.IsNullOrWhiteSpace(_title) ? 0 : _appearance.Title.FontPercent;
        var subtitlePercent = string.IsNullOrWhiteSpace(_appearance.Subtitle.Text) ? 0 : _appearance.Subtitle.FontPercent;
        var largestPercent = Math.Max(bodyPercent, Math.Max(titlePercent, subtitlePercent));
        var titleUsesFullWidth = titlePercent > 0 && _appearance.TitleHorizontal.HasValue;
        using var format = new StringFormat(StringFormat.GenericTypographic) { FormatFlags = StringFormatFlags.NoWrap };
        var state = graphics.Save();
        try
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            while (true)
            {
                var largestSize = Math.Max(1, em * largestPercent);
                var inset = useColumn ? Math.Min(area.Width / 4, Math.Max(1, largestSize * 0.19f)) : 0;
                var lineArea = RectangleF.Inflate(area, -inset, 0);
                var headingArea = titleUsesFullWidth ? safeArea : lineArea;
                var width = Math.Max(1, lineArea.Width);
                var headingWidth = Math.Max(1, headingArea.Width);
                using var title = MeasureBlock(_title, _appearance.Title.Typeface, em * titlePercent,
                    headingWidth, wrapLongWords: true, graphics, format);
                using var subtitle = MeasureBlock(_appearance.Subtitle.Text, _appearance.Subtitle.Typeface,
                    em * subtitlePercent, headingWidth, wrapLongWords: true, graphics, format);
                using var body = MeasureBlock(text, _appearance.Body, em * bodyPercent, width, wrapLongWords: useColumn, graphics, format);
                var gap = Math.Max(1, largestSize * 0.24f);
                var atMinimumSize = largestSize <= 1;
                var widthsFit = (title?.Width ?? 0) <= headingWidth && (subtitle?.Width ?? 0) <= headingWidth && (body?.Width ?? 0) <= width;
                if ((atMinimumSize || widthsFit) && TryDrawBlocks(graphics, lineArea, headingArea, title, subtitle, body,
                    gap, format, useColumn ? area : null, titleUsesFullWidth, atMinimumSize))
                    break;
                em *= 0.87f;
            }
        }
        finally
        {
            graphics.Restore(state);
        }
    }

    private CaptionBlock MeasureBlock(string value, CaptionTypeface typeface, float size, float width, bool wrapLongWords,
        Graphics graphics, StringFormat format)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var font = CreateFont(typeface, Math.Max(1, size));
        try
        {
            var lines = BreakLines(value, width, word => Measure(graphics, word, font, format), wrapLongWords);
            return new CaptionBlock(font, lines, font.GetHeight(graphics) * _appearance.LineSpacingPercent / 100f,
                Color.FromArgb(typeface.ColorArgb));
        }
        catch
        {
            font.Dispose();
            throw;
        }
    }

    private static Font CreateFont(CaptionTypeface typeface, float size)
    {
        var requested = (FontStyle)(typeface.Traits & (FontTraits.Bold | FontTraits.Italic));
        if (!string.IsNullOrWhiteSpace(typeface.Family))
        {
            try
            {
                using var family = new FontFamily(typeface.Family);
                var available = family.IsStyleAvailable(requested) ? requested
                    : new[] { FontStyle.Regular, FontStyle.Bold, FontStyle.Italic, FontStyle.Bold | FontStyle.Italic }
                        .FirstOrDefault(family.IsStyleAvailable);
                return new Font(family.Name, size, available, GraphicsUnit.Pixel);
            }
            catch (ArgumentException)
            {
                // A font may have been removed after the profile was saved.
            }
        }
        return new Font("Segoe UI", size, requested, GraphicsUnit.Pixel);
    }

    private static float Measure(Graphics graphics, string text, Font font, StringFormat format) =>
        graphics.MeasureString(text, font, PointF.Empty, format).Width;

    private bool TryDrawBlocks(Graphics graphics, RectangleF area, RectangleF headingArea, CaptionBlock title, CaptionBlock subtitle,
        CaptionBlock body, float gap, StringFormat format, RectangleF? column, bool titleUsesFullWidth, bool atMinimumSize)
    {
        var headingHeight = (title?.Height ?? 0) + (subtitle?.Height ?? 0) + (title != null && subtitle != null ? gap : 0);
        var headingVertical = title == null ? VerticalOrientation.Top : _appearance.TitleVertical;
        var headingHorizontal = title == null ? style.Horizontal : _appearance.TitleHorizontal ?? style.Horizontal;
        var headingTop = GetVerticalStart(headingArea, headingHeight, headingVertical);
        var subtitleTop = title == null ? headingTop : headingTop + title.Height + gap;
        var bodyTop = area.Top;
        if (!atMinimumSize && headingHeight > headingArea.Height)
            return false;

        if (body != null)
        {
            var customTitlePosition = title != null && (titleUsesFullWidth || headingVertical != VerticalOrientation.Top);
            if (!customTitlePosition)
            {
                var start = headingHeight > 0 ? headingTop + headingHeight + gap : area.Top;
                var bodyArea = RectangleF.FromLTRB(area.Left, start, area.Right, area.Bottom);
                if (!atMinimumSize && body.Height > bodyArea.Height)
                    return false;
                bodyTop = GetVerticalStart(bodyArea, body.Height, style.Vertical);
            }
            else
            {
                if (!atMinimumSize && body.Height > area.Height)
                    return false;

                bodyTop = GetVerticalStart(area, body.Height, style.Vertical);
                var bodyBounds = GetBlockBounds(area, body, bodyTop, style.Horizontal);
                if (OverlapsHeading(bodyBounds, title, headingArea, headingTop, headingHorizontal, gap) ||
                    OverlapsHeading(bodyBounds, subtitle, headingArea, subtitleTop, headingHorizontal, gap))
                {
                    var alternate = FindAvailableBodyTop(area, body.Height, bodyTop, headingTop, headingTop + headingHeight, gap);
                    if (!atMinimumSize && !alternate.HasValue)
                        return false;
                    bodyTop = alternate ?? bodyTop;
                }
            }
        }

        if (column is { } columnBounds && !titleUsesFullWidth)
            graphics.SetClip(columnBounds, CombineMode.Intersect);
        if (title != null)
            DrawGlyphs(graphics, headingArea, title, headingTop, headingHorizontal, format);
        if (subtitle != null)
            DrawGlyphs(graphics, headingArea, subtitle, subtitleTop, headingHorizontal, format);
        if (body != null)
        {
            if (column is { } bodyColumn && titleUsesFullWidth)
                graphics.SetClip(bodyColumn, CombineMode.Intersect);
            DrawGlyphs(graphics, area, body, bodyTop, style.Horizontal, format);
        }
        return true;
    }

    private static float GetVerticalStart(RectangleF area, float height, VerticalOrientation orientation) => orientation switch
    {
        VerticalOrientation.Middle => area.Top + Math.Max(0, (area.Height - height) / 2),
        VerticalOrientation.Bottom => Math.Max(area.Top, area.Bottom - height),
        _ => area.Top
    };

    private static bool OverlapsHeading(RectangleF body, CaptionBlock heading, RectangleF headingArea, float top,
        CaptionAlignment horizontal, float gap)
    {
        if (heading == null)
            return false;

        var bounds = GetBlockBounds(headingArea, heading, top, horizontal);
        bounds.Inflate(gap, gap);
        return body.IntersectsWith(bounds);
    }

    private static float? FindAvailableBodyTop(RectangleF area, float height, float preferred, float headingTop, float headingBottom,
        float gap)
    {
        var above = headingTop - gap - height;
        var below = headingBottom + gap;
        var fitsAbove = above >= area.Top;
        var fitsBelow = below + height <= area.Bottom;
        if (fitsAbove && (!fitsBelow || Math.Abs(preferred - above) <= Math.Abs(preferred - below)))
            return above;
        return fitsBelow ? below : null;
    }

    private static RectangleF GetBlockBounds(RectangleF area, CaptionBlock block, float y, CaptionAlignment horizontal)
    {
        var textWidth = horizontal == CaptionAlignment.Justified && block.Lines.Any(line => line.Stretch)
            ? area.Width : Math.Min(area.Width, block.Width);
        var x = horizontal switch
        {
            CaptionAlignment.Left or CaptionAlignment.Justified => area.Left,
            CaptionAlignment.Right => area.Right - textWidth,
            _ => area.Left + (area.Width - textWidth) / 2
        };
        return new RectangleF(x, y, textWidth, block.Height);
    }

    private void DrawGlyphs(Graphics graphics, RectangleF area, CaptionBlock block, float y, CaptionAlignment horizontal, StringFormat format)
    {
        var lines = block.Lines;
        var font = block.Font;
        var bounds = GetBlockBounds(area, block, y, horizontal);
        using var glyphs = new GraphicsPath(FillMode.Winding);
        for (var row = 0; row < lines.Count; row++)
        {
            var line = lines[row];
            if (line.Text.Length == 0)
                continue;
            var top = y + row * block.LineHeight;
            var left = bounds.Left;
            if (horizontal == CaptionAlignment.Justified && line.Stretch)
            {
                var words = line.Text.Split(' ');
                var wordWidths = words.Select(word => Measure(graphics, word, font, format)).ToArray();
                var gap = (bounds.Width - wordWidths.Sum()) / (words.Length - 1);
                for (var index = 0; index < words.Length; index++)
                {
                    glyphs.AddString(words[index], font.FontFamily, (int)font.Style, font.Size, new PointF(left, top), format);
                    left += wordWidths[index] + gap;
                }
            }
            else
            {
                left += horizontal == CaptionAlignment.Center ? (bounds.Width - line.Width) / 2
                    : horizontal == CaptionAlignment.Right ? bounds.Width - line.Width : 0;
                glyphs.AddString(line.Text, font.FontFamily, (int)font.Style, font.Size, new PointF(left, top), format);
            }
        }
        if (glyphs.PointCount == 0)
            return;

        if (_appearance.ShadowEnabled)
        {
            using var shadow = (GraphicsPath)glyphs.Clone();
            using var offset = new Matrix();
            var distance = Math.Max(1, font.Size * 0.1f);
            offset.Translate(distance, distance);
            shadow.Transform(offset);
            using var shadowColor = new SolidBrush(Color.FromArgb(_appearance.ShadowColorArgb));
            graphics.FillPath(shadowColor, shadow);
        }
        if (_appearance.OutlinePercent > 0)
        {
            using var outline = new Pen(Color.FromArgb(_appearance.OutlineColorArgb),
                Math.Max(1, font.Size * _appearance.OutlinePercent / 100f))
            { LineJoin = LineJoin.Round };
            graphics.DrawPath(outline, glyphs);
        }
        using var fill = new SolidBrush(block.Color);
        graphics.FillPath(fill, glyphs);
    }

    private static List<CaptionLine> BreakLines(string text, float width, Func<string, float> measure, bool wrapLongWords)
    {
        var lines = new List<CaptionLine>();
        foreach (var paragraph in text.ReplaceLineEndings("\n").Split('\n'))
        {
            var current = string.Empty;
            foreach (var word in paragraph.Split((char[])null, StringSplitOptions.RemoveEmptyEntries))
            {
                var next = current.Length == 0 ? word : $"{current} {word}";
                if (current.Length > 0 && measure(next) > width)
                {
                    lines.Add(new(current, measure(current), current.Contains(' ')));
                    next = word;
                }
                current = wrapLongWords && next == word && measure(word) > width
                    ? WrapWord(word, width, measure, lines) : next;
            }
            lines.Add(new(current, measure(current), false));
        }
        return lines;
    }

    private static string WrapWord(string word, float width, Func<string, float> measure, List<CaptionLine> lines)
    {
        var segment = string.Empty;
        var elements = StringInfo.GetTextElementEnumerator(word);
        while (elements.MoveNext())
        {
            var element = elements.GetTextElement();
            var next = segment + element;
            if (segment.Length > 0 && measure(next) > width)
            {
                lines.Add(new(segment, measure(segment), false));
                next = element;
            }
            segment = next;
        }
        return segment;
    }

    private readonly record struct CaptionLine(string Text, float Width, bool Stretch);

    private sealed class CaptionBlock(Font font, List<CaptionLine> lines, float lineHeight, Color color) : IDisposable
    {
        public Font Font { get; } = font;
        public List<CaptionLine> Lines { get; } = lines;
        public float LineHeight { get; } = lineHeight;
        public Color Color { get; } = color;
        public float Width { get; } = lines.Max(line => line.Width);
        public float Height => Lines.Count * LineHeight;
        public void Dispose() => Font.Dispose();
    }
}
