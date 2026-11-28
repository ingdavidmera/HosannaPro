/*
 *   HosannaPro
 *   The open source lyrics and image projection software for churches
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
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace Presentador.Util
{
    public class ImageUtils
    {
        private static Serilog.ILogger log => Serilog.Log.ForContext(typeof(ImageUtils));

        public static Rectangle CenterImage(Size imageSize, Size canvasSize, bool fill)
        {
            var horizontal = (double)canvasSize.Width / imageSize.Width;
            var vertical = (double)canvasSize.Height / imageSize.Height;
            var scale = fill ? Math.Max(horizontal, vertical) : Math.Min(horizontal, vertical);
            var width = Math.Max(1, (int)Math.Round(imageSize.Width * scale));
            var height = Math.Max(1, (int)Math.Round(imageSize.Height * scale));

            return new Rectangle((canvasSize.Width - width) / 2, (canvasSize.Height - height) / 2,
                width, height);
        }

        public static void DrawResampled(Graphics graphics, Image source, Rectangle destination) =>
            DrawResampled(graphics, source, destination, null);

        public static void DrawResampled(Graphics graphics, Image source, Rectangle destination, ColorMatrix colorMatrix)
        {
            var state = graphics.Save();
            try
            {
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                using (var attributes = new ImageAttributes())
                {
                    attributes.SetWrapMode(WrapMode.TileFlipXY);
                    if (colorMatrix != null)
                        attributes.SetColorMatrix(colorMatrix);
                    graphics.DrawImage(source, destination, 0, 0, source.Width, source.Height,
                        GraphicsUnit.Pixel, attributes);
                }
            }
            finally
            {
                graphics.Restore(state);
            }
        }

        public static Bitmap ResizeBitmap(Image sourceImage, Size newSize)
        {
            var result = new Bitmap(newSize.Width, newSize.Height);
            using (var graphics = Graphics.FromImage(result))
            {
                DrawResampled(graphics, sourceImage, new Rectangle(Point.Empty, newSize));
            }
            return result;
        }

        public static void CreateThumb(string inFile, string outFile, Size thumbSize)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(outFile));
                var isPng = string.Equals(Path.GetExtension(outFile), ".png", StringComparison.OrdinalIgnoreCase);
                using (var image = Image.FromFile(inFile))
                using (var thumbnail = new Bitmap(thumbSize.Width, thumbSize.Height))
                {
                    using (var graphics = Graphics.FromImage(thumbnail))
                    {
                        graphics.Clear(isPng ? Color.Transparent : Color.Black);
                        DrawResampled(graphics, image, CenterImage(image.Size, thumbSize, false));
                    }
                    using (var stream = new FileStream(outFile, FileMode.Create, FileAccess.Write))
                    {
                        thumbnail.Save(stream, isPng ? ImageFormat.Png : ImageFormat.Jpeg);
                    }
                }
            }
            catch (Exception exception)
            {
                log.Warning(exception, "No se pudo generar la miniatura de {Archivo}", inFile);
            }
        }

        public static Image GetEmptyImage(Size size, Color backColor)
        {
            var image = new Bitmap(size.Width, size.Height);
            using (var graphics = Graphics.FromImage(image))
            {
                graphics.Clear(backColor);
            }
            return image;
        }
    }
}
