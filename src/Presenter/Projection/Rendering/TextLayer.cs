/*
 *   PraiseBase Presenter
 *   The open source lyrics and image projection software for churches
 *
 *   http://praisebase.org
 *
 *   This program is free software; you can redistribute it and/or
 *   modify it under the terms of the GNU General Public License
 *   as published by the Free Software Foundation; either version 2
 *   of the License, or (at your option) any later version.
 *
 *   This program is distributed in the hope that it will be useful,
 *   but WITHOUT ANY WARRANTY; without even the implied warranty of
 *   MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 *   GNU General Public License for more details.
 *
 *   You should have received a copy of the GNU General Public License
 *   along with this program; if not, write to the Free Software
 *   Foundation, Inc., 51 Franklin Street, Fifth Floor, Boston, MA  02110-1301, USA.
 *
 */

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Presentador.Model;
using Presentador.Util;

namespace Presentador.Projection
{
    public class TextLayer : BaseLayer
    {
        private SlideTextFormatting _formatting;

        public TextLayer(SlideTextFormatting formatting)
        {
            _formatting = formatting;
        }

        /// <summary>
        ///     Main text
        /// </summary>
        public string[] MainText { get; set; }

        /// <summary>
        ///     Sub text (below main text)
        /// </summary>
        public string[] SubText { get; set; }

        /// <summary>
        ///     Header text
        /// </summary>
        public string[] HeaderText { get; set; }

        /// <summary>
        ///     Footer text
        /// </summary>
        public string[] FooterText { get; set; }

        /// <summary>
        ///     If set to true, will draw text box borders for debugging purposes
        /// </summary>
        public bool DrawBordersForDebugging { get; set; }

        public override void WriteOut(Graphics gr, object[] args)
        {
            var canvasWidth = gr.VisibleClipBounds.Width;
            var canvasHeight = gr.VisibleClipBounds.Height;

            if (DrawBordersForDebugging)
            {
                DrawDebugRectangle(gr, new Rectangle(0, 0, (int)canvasWidth, (int)canvasHeight), Brushes.Red);
            }

            //
            // Main text
            //
            var lines = MainText ?? [];
            if (lines.Length > 0)
            {
                var mainTextFormat = (TextFormatting) _formatting.Text.MainText.Clone();
                var subTextFormat = (TextFormatting) _formatting.Text.SubText.Clone();
                using var mainFont = mainTextFormat.Font.ToDrawingFont();

                // Width and height of text box
                var horizontalPadding = Math.Clamp(_formatting.Text.HorizontalPadding, 0, Math.Max(0, (canvasWidth - 1) / 2));
                var verticalPadding = Math.Clamp(_formatting.Text.VerticalPadding, 0, Math.Max(0, (canvasHeight - 1) / 2));
                var usableWidth = Math.Max(1, canvasWidth - 2 * horizontalPadding);
                var usableHeight = Math.Max(1, canvasHeight - 2 * verticalPadding);

                // Draw borders of usable area
                if (DrawBordersForDebugging)
                {
                    DrawDebugRectangle(gr, new Rectangle(_formatting.Text.HorizontalPadding, _formatting.Text.VerticalPadding,
                            (int)usableWidth, (int)usableHeight), Brushes.Yellow);
                }

                // Line spacing
                var mainTextLineSpacing = _formatting.Text.MainTextLineSpacing;
                var subTextLineSpacing = _formatting.Text.SubTextLineSpacing;

                // Wrap long lines
                if (_formatting.LineWrap)
                {
                    var wrappedLines = new List<string>();
                    foreach (var l in lines)
                    {
                        var lm = gr.MeasureString(l, mainFont);
                        if (lm.Width > usableWidth)
                        {
                            var nc = Math.Max(1, l.Length / (int)Math.Ceiling(lm.Width / usableWidth));
                            wrappedLines.AddRange(StringUtils.Wrap(l, nc));
                        }
                        else
                        {
                            wrappedLines.Add(l);
                        }
                    }
                    lines = wrappedLines.ToArray();
                }

                // Numer of lines (always use greater value)
                var numberOfLines = Math.Max(1, lines.Length);
                var numberOfSubTextLines = SubText != null ? SubText.Length : 0;
                numberOfLines = Math.Max(numberOfLines, numberOfSubTextLines);

                // True if sub text is set
                var hasSubText = (SubText != null && numberOfSubTextLines > 0);

                // Measure main text
                var strMeasureMain = gr.MeasureString(string.Join(Environment.NewLine, lines), mainFont);
                var mainTextBlockWidth = strMeasureMain.Width;
                var mainTextBlockHeight = strMeasureMain.Height;
                var mainTextLineHeight = mainTextBlockHeight/numberOfLines;

                // Measure sub text
                var subTextBlockWidth = 0f;
                var subTextBlockHeight = 0f;
                var subTextLineHeight = 0f;
                if (hasSubText)
                {
                    using var subFont = subTextFormat.Font.ToDrawingFont();
                    var strMeasureSub = gr.MeasureString(string.Join(Environment.NewLine, SubText), subFont);
                    subTextBlockWidth = strMeasureSub.Width;
                    subTextBlockHeight = strMeasureSub.Height;
                    subTextLineHeight = subTextBlockHeight/numberOfLines;
                }

                // Calculate used width
                var usedWidth = Math.Max(mainTextBlockWidth, subTextBlockWidth);

                // Calculate used height (text block + spacing beween lines)
                var usedHeight = mainTextBlockHeight + ((numberOfLines - 1)*mainTextLineSpacing);
                if (hasSubText)
                {
                    // Add one sub text line height with spacing)
                    usedHeight += subTextBlockHeight + (numberOfLines*subTextLineSpacing);
                }

                // Scale text
                if (_formatting.ScaleFontSize && (usedWidth > usableWidth || usedHeight > usableHeight))
                {
                    // Calculate scaling factor
                    var scalingFactor = Math.Min(usableWidth/usedWidth, usableHeight/usedHeight);

                    // Adapt main text format
                    mainTextFormat.Font = mainTextFormat.Font with { Size = mainTextFormat.Font.Size * scalingFactor };
                    mainTextLineSpacing = (int) (mainTextLineSpacing*scalingFactor);

                    // Adapt sub text format
                    subTextFormat.Font = subTextFormat.Font with { Size = subTextFormat.Font.Size * scalingFactor };
                    subTextLineSpacing = (int) (subTextLineSpacing*scalingFactor);

                    // Adapt used width and height
                    usedWidth *= scalingFactor;
                    usedHeight *= scalingFactor;

                    // Adapt line height
                    mainTextLineHeight *= scalingFactor;
                    subTextLineHeight *= scalingFactor;
                }

                // Set horizontal starting position
                float textStartX = horizontalPadding;
                if (_formatting.Text.Orientation.Horizontal == HorizontalOrientation.Center)
                {
                    textStartX = canvasWidth/2;
                }
                else if (_formatting.Text.Orientation.Horizontal == HorizontalOrientation.Right)
                {
                    textStartX = textStartX + usableWidth;
                }

                // Set vertical starting position
                float textStartY = verticalPadding;
                if (_formatting.Text.Orientation.Vertical == VerticalOrientation.Middle)
                {
                    textStartY = textStartY + (usableHeight/2) - (usedHeight/2);
                }
                else if (_formatting.Text.Orientation.Vertical == VerticalOrientation.Bottom)
                {
                    textStartY = textStartY + usableHeight - usedHeight;
                }

                // Sub text starting position
                var subTextStartX = textStartX;
                if (_formatting.Text.Orientation.Horizontal == HorizontalOrientation.Left)
                {
                    subTextStartX += _formatting.Text.HorizontalSubTextOffset;
                }
                else if (_formatting.Text.Orientation.Horizontal == HorizontalOrientation.Right)
                {
                    subTextStartX -= _formatting.Text.HorizontalSubTextOffset;
                }
                var subTextStartY = textStartY + (mainTextLineHeight + subTextLineSpacing);

                // Total line heights
                var lineHeight = mainTextLineHeight + mainTextLineSpacing;
                if (hasSubText)
                {
                    lineHeight += subTextLineSpacing + subTextLineHeight;
                }

                // Draw borders of used area
                if (DrawBordersForDebugging)
                {
                    int debugX = (int)textStartX;
                    if (_formatting.Text.Orientation.Horizontal == HorizontalOrientation.Center)
                    {
                        debugX -= (int)(usedWidth / 2);
                    }
                    else if (_formatting.Text.Orientation.Horizontal == HorizontalOrientation.Right)
                    {
                        debugX -= (int)usedWidth;
                    }
                    DrawDebugRectangle(gr, new Rectangle(debugX, (int)textStartY, (int)usedWidth, (int)usedHeight), Brushes.Green);
                }

                // Draw main text
                DrawLines(gr, lines, textStartX, textStartY, mainTextFormat, _formatting.Text.Orientation.Horizontal,
                    lineHeight);

                // Sub-text (translation)
                if (hasSubText)
                {
                    DrawLines(gr, SubText, subTextStartX, subTextStartY, subTextFormat,
                        _formatting.Text.Orientation.Horizontal, lineHeight);
                }
            }

            //
            // Header text (source)
            //
            if (HeaderText != null && HeaderText.Length > 0)
            {
                // Get X
                var x = GetXPosition(_formatting.Header, canvasWidth);

                // Get Y
                float y = _formatting.Header.VerticalPadding;

                // Draw
                DrawTextBox(gr, HeaderText, x, y, _formatting.Header, false, 0);
            }

            //
            // Footer text (copyright)
            //
            if (FooterText != null && FooterText.Length > 0)
            {
                // Get X
                var x = GetXPosition(_formatting.Footer, canvasWidth);

                // Get Y
                var y = canvasHeight - _formatting.Footer.VerticalPadding;

                // Draw
                DrawTextBox(gr, FooterText, x, y, _formatting.Footer, true, 0);
            }
        }

        /// <summary>
        ///     Draws a text box at the given coordinates
        /// </summary>
        /// <param name="gr">Graphics area to draw on</param>
        /// <param name="text">Text (array element per line)</param>
        /// <param name="x">Horizontal starting position</param>
        /// <param name="y">Vertical starting position</param>
        /// <param name="formatting">Formatting</param>
        /// <param name="upwards">Calculate upwards from vertical starting position</param>
        /// <param name="lineSpacing">Line spacing</param>
        private void DrawTextBox(Graphics gr, string[] text, float x, float y,
            SlideTextFormatting.TextBoxFormatting formatting, bool upwards, int lineSpacing)
        {
            var numberOfLines = text.Length;

            // Measure text height
            using var font = formatting.Text.Font.ToDrawingFont();
            var textBlockHeight = gr.MeasureString(string.Join(Environment.NewLine, text), font).Height;

            // Calculate y starting position if measuring upwards
            if (upwards)
            {
                var lineSpacingHeight = ((numberOfLines - 1)*lineSpacing);
                y -= textBlockHeight + lineSpacingHeight;
            }

            // Text height
            var textLineHeight = (textBlockHeight/numberOfLines);
            var lineHeight = textLineHeight + lineSpacing;

            // Draw lines
            DrawLines(gr, text, x, y, formatting.Text, formatting.HorizontalOrientation, lineHeight);
        }

        /// <summary>
        ///     Get X position on canvas based on canvas width, padding and horizontal orientation
        /// </summary>
        /// <param name="formatting"></param>
        /// <param name="canvasWidth"></param>
        /// <returns></returns>
        private static float GetXPosition(SlideTextFormatting.TextBoxFormatting formatting, float canvasWidth)
        {
            float x = formatting.HorizontalPadding;
            if (formatting.HorizontalOrientation == HorizontalOrientation.Center)
            {
                x = canvasWidth/2f;
            }
            else if (formatting.HorizontalOrientation == HorizontalOrientation.Right)
            {
                x = canvasWidth - formatting.HorizontalPadding;
            }
            return x;
        }

        /// <summary>
        ///     Maps horizontal text orientation to string format alignment
        /// </summary>
        /// <param name="to"></param>
        /// <param name="strFormat"></param>
        private static void MapStringFormatAlignment(HorizontalOrientation to, StringFormat strFormat)
        {
            switch (to)
            {
                case HorizontalOrientation.Left:
                    strFormat.Alignment = StringAlignment.Near;
                    break;
                case HorizontalOrientation.Center:
                    strFormat.Alignment = StringAlignment.Center;
                    break;
                case HorizontalOrientation.Right:
                    strFormat.Alignment = StringAlignment.Far;
                    break;
            }
        }

        /// <summary>
        ///     Draws lines onto the graphics area
        /// </summary>
        /// <param name="gr">Graphics area</param>
        /// <param name="lines">Lines</param>
        /// <param name="textStartX">Horizontal starting position</param>
        /// <param name="textStartY">Vertical starting position</param>
        /// <param name="textFormatting">Formatting</param>
        /// <param name="orientation">Horizontal orientation</param>
        /// <param name="lineHeight">Line height (text + spacing)</param>
        private void DrawLines(Graphics gr, string[] lines, float textStartX, float textStartY,
            TextFormatting textFormatting, HorizontalOrientation orientation, float lineHeight)
        {
            var textX = textStartX;
            var textY = textStartY;

            // Set string format
            using var font = textFormatting.Font.ToDrawingFont();
            using var strFormat = new StringFormat();
            MapStringFormatAlignment(orientation, strFormat);

            // Shadow
            if (_formatting.ShadowEnabled)
            {
                var size = textFormatting.Shadow.Size;
                var distance = textFormatting.Shadow.Distance;

                var shadowX = textX - (distance*(float) Math.Cos(Math.PI*(90 + textFormatting.Shadow.Direction)/180));
                var shadowY = textY - (distance*(float) Math.Sin(Math.PI*(90 + textFormatting.Shadow.Direction)/180));

                using Brush shadowBrush = new SolidBrush(Color.FromArgb(15, textFormatting.Shadow.Color));
                if (_formatting.SmoothShadow)
                {
                    gr.SmoothingMode = SmoothingMode.HighQuality;
                    gr.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    gr.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                }

                foreach (var s in lines)
                {
                    for (var x = shadowX - size; x <= shadowX + size; x++)
                    {
                        for (var y = shadowY - size; y <= shadowY + size; y++)
                        {
                            gr.DrawString(s, font, shadowBrush, x, y, strFormat);
                        }
                    }
                    shadowY += lineHeight;
                }
            }

            // Outline
            if (_formatting.OutlineEnabled)
            {
                var outLineThickness = textFormatting.Outline.Width;
                if (outLineThickness > 0)
                {
                    var outlineX = textX;
                    var outlineY = textY;

                    gr.SmoothingMode = SmoothingMode.None;
                    gr.InterpolationMode = InterpolationMode.Low;
                    gr.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                    using Brush outlineBrush = new SolidBrush(textFormatting.Outline.Color);

                    foreach (var s in lines)
                    {
                        for (var x = outlineX - outLineThickness * 2; x <= outlineX + outLineThickness * 2; x += 2)
                        {
                            for (var y = outlineY - outLineThickness * 2; y <= outlineY + outLineThickness * 2; y += 2)
                            {
                                gr.DrawString(s, font, outlineBrush, x, y, strFormat);
                            }
                        }
                        outlineY += lineHeight;
                    }
                }
            }
            else
            {
                gr.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
            }

            // Text
            using var textBrush = new SolidBrush(textFormatting.Color);
            foreach (var s in lines)
            {
                gr.DrawString(s, font, textBrush, textX, textY, strFormat);
                textY += lineHeight;
            }
        }

        private void DrawDebugRectangle(Graphics gr, Rectangle rect, Brush brush)
        {
            gr.DrawString(rect.Width + " x " + rect.Height, SystemFonts.DefaultFont, brush, new Point(rect.X + 10, rect.Y + 10));
                gr.DrawRectangle(new Pen(brush, 1f), new Rectangle(rect.X, rect.Y, rect.Width - 1, rect.Height - 1));
        }
    }
}
