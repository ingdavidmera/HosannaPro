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

using System.Drawing;
using System.Drawing.Imaging;
using Presentador.Util;

namespace Presentador.Projection
{
    public class ImageLayer : BaseLayer
    {
        private readonly Color _backgroundColor;

        public ImageLayer(Color backgroundColor)
        {
            _backgroundColor = backgroundColor;
        }

        public Image Image { get; set; }

        public BackgroundImageFit ImageFit { get; set; } = BackgroundImageFit.Stretch;
        internal ProjectionBackgroundEffect Effect { get; set; }

        private static readonly ColorMatrix DimMatrix = new([
            [0.65f, 0, 0, 0, 0], [0, 0.65f, 0, 0, 0], [0, 0, 0.65f, 0, 0],
            [0, 0, 0, 1, 0], [0, 0, 0, 0, 1]
        ]);

        private static readonly ColorMatrix GrayscaleMatrix = new([
            [0.2126f, 0.2126f, 0.2126f, 0, 0], [0.7152f, 0.7152f, 0.7152f, 0, 0], [0.0722f, 0.0722f, 0.0722f, 0, 0],
            [0, 0, 0, 1, 0], [0, 0, 0, 0, 1]
        ]);

        public override void WriteOut(Graphics graphics, object[] args)
        {
            var size = graphics.VisibleClipBounds.Size.ToSize();
            using (var brush = new SolidBrush(GetBackgroundColor()))
            {
                graphics.FillRectangle(brush, 0, 0, size.Width, size.Height);
            }
            if (Image != null)
            {
                var bounds = ImageFit == BackgroundImageFit.Stretch
                    ? new Rectangle(Point.Empty, size)
                    : ImageUtils.CenterImage(Image.Size, size, ImageFit == BackgroundImageFit.Fill);
                var matrix = Effect switch
                {
                    ProjectionBackgroundEffect.Dim => DimMatrix,
                    ProjectionBackgroundEffect.Grayscale => GrayscaleMatrix,
                    _ => null
                };
                ImageUtils.DrawResampled(graphics, Image, bounds, matrix);
            }
        }

        private Color GetBackgroundColor()
        {
            var color = _backgroundColor;
            switch (Effect)
            {
                case ProjectionBackgroundEffect.Dim:
                    return Color.FromArgb(color.A, (int)(color.R * 0.65), (int)(color.G * 0.65), (int)(color.B * 0.65));
                case ProjectionBackgroundEffect.Grayscale:
                    int gray = (int)(color.R * 0.2126 + color.G * 0.7152 + color.B * 0.0722);
                    return Color.FromArgb(color.A, gray, gray, gray);
                default:
                    return color;
            }
        }
    }
}
