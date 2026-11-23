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

using System.Drawing;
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

        public override void WriteOut(Graphics graphics, object[] args)
        {
            var size = graphics.VisibleClipBounds.Size.ToSize();
            using (var brush = new SolidBrush(_backgroundColor))
            {
                graphics.FillRectangle(brush, 0, 0, size.Width, size.Height);
            }
            if (Image != null)
            {
                var bounds = ImageFit == BackgroundImageFit.Stretch
                    ? new Rectangle(Point.Empty, size)
                    : ImageUtils.CenterImage(Image.Size, size, ImageFit == BackgroundImageFit.Fill);
                ImageUtils.DrawResampled(graphics, Image, bounds);
            }
        }
    }
}
