using System.Drawing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Presentador.Projection
{
    [TestClass]
    public class ImageLayerTests
    {
        [TestMethod]
        public void AjustarCentraUnaImagenVerticalSinDeformarla()
        {
            using (var source = new Bitmap(4, 8))
            using (var result = new Bitmap(16, 9))
            using (var graphics = Graphics.FromImage(result))
            {
                using (var sourceGraphics = Graphics.FromImage(source))
                {
                    sourceGraphics.Clear(Color.White);
                }

                new ImageLayer(Color.Black) { Image = source, ImageFit = BackgroundImageFit.Fit }.WriteOut(graphics);
                Assert.AreEqual(Color.Black.ToArgb(), result.GetPixel(0, 4).ToArgb());
                Assert.AreEqual(Color.White.ToArgb(), result.GetPixel(8, 4).ToArgb());
                Assert.AreEqual(Color.Black.ToArgb(), result.GetPixel(15, 4).ToArgb());
            }
        }

        [TestMethod]
        public void RellenarCubreTodosLosBordesDeUnaPantallaPanoramica()
        {
            using (var source = new Bitmap(4, 8))
            using (var result = new Bitmap(16, 9))
            using (var graphics = Graphics.FromImage(result))
            {
                using (var sourceGraphics = Graphics.FromImage(source))
                {
                    sourceGraphics.Clear(Color.White);
                }

                new ImageLayer(Color.Black) { Image = source, ImageFit = BackgroundImageFit.Fill }.WriteOut(graphics);
                Assert.AreEqual(Color.White.ToArgb(), result.GetPixel(0, 0).ToArgb());
                Assert.AreEqual(Color.White.ToArgb(), result.GetPixel(15, 8).ToArgb());
            }
        }

        [TestMethod]
        public void EfectosAtenuanYDesaturanElFondoEnElMismoRenderQueLaVistaPrevia()
        {
            using var source = new Bitmap(4, 4);
            using (var graphics = Graphics.FromImage(source))
                graphics.Clear(Color.Red);
            using var result = new Bitmap(12, 8);
            using var target = Graphics.FromImage(result);
            var layer = new ImageLayer(Color.Blue) { Image = source, ImageFit = BackgroundImageFit.Fit };
            layer.Effect = ProjectionBackgroundEffect.Dim;
            layer.WriteOut(target);
            Assert.IsTrue(result.GetPixel(6, 4).R is >= 160 and <= 170);
            Assert.IsTrue(result.GetPixel(0, 4).B is >= 160 and <= 170);

            layer.Effect = ProjectionBackgroundEffect.Grayscale;
            layer.WriteOut(target);
            foreach (var x in new[] { 0, 6 })
            {
                var gray = result.GetPixel(x, 4);
                Assert.AreEqual(gray.R, gray.G);
                Assert.AreEqual(gray.G, gray.B);
            }
        }

        [TestMethod]
        public void SubtitulosRespetanLaPosicionYUsanContrasteSobreLaImagen()
        {
            using var upper = new Bitmap(360, 200);
            using (var graphics = Graphics.FromImage(upper))
                new CaptionTextLayer("Una letra visible", new CaptionStyle(CaptionAlignment.Left, Model.VerticalOrientation.Top, 8, 8))
                    .WriteOut(graphics);
            using var lower = new Bitmap(360, 200);
            using (var graphics = Graphics.FromImage(lower))
                new CaptionTextLayer("Una letra visible", new CaptionStyle(CaptionAlignment.Right, Model.VerticalOrientation.Bottom, 8, 8))
                    .WriteOut(graphics);

            var upperBounds = CheckGlyphs(upper);
            var lowerBounds = CheckGlyphs(lower);
            Assert.IsLessThan(upper.Width / 2, upperBounds.Right);
            Assert.IsLessThan(upper.Height / 2, upperBounds.Bottom);
            Assert.IsGreaterThan(lower.Width / 2, lowerBounds.Left);
            Assert.IsGreaterThan(lower.Height / 2, lowerBounds.Top);
            Assert.AreEqual(0, upper.GetPixel(27, 19).A);
            Assert.AreEqual(0, lower.GetPixel(333, 181).A);
        }

        [TestMethod]
        public void SubtitulosRespetanElTamanoYElMargenConfigurados()
        {
            using var small = new Bitmap(640, 360);
            using (var graphics = Graphics.FromImage(small))
                new CaptionTextLayer("Letra", new CaptionStyle(CaptionAlignment.Left, Model.VerticalOrientation.Top, 4, 5))
                    .WriteOut(graphics);
            using var large = new Bitmap(640, 360);
            using (var graphics = Graphics.FromImage(large))
                new CaptionTextLayer("Letra", new CaptionStyle(CaptionAlignment.Left, Model.VerticalOrientation.Top, 10, 12))
                    .WriteOut(graphics);

            var smallBounds = CheckGlyphs(small);
            var largeBounds = CheckGlyphs(large);
            Assert.IsGreaterThan(smallBounds.Height, largeBounds.Height);
            Assert.IsGreaterThan(smallBounds.Left, largeBounds.Left);
            Assert.IsGreaterThan(smallBounds.Top, largeBounds.Top);
        }

        [TestMethod]
        [DataRow(CaptionLayout.LeftColumn)]
        [DataRow(CaptionLayout.RightColumn)]
        public void LosSubtitulosSeEnvuelvenDentroDeLaColumnaSeleccionada(CaptionLayout layout)
        {
            const int width = 640;
            const int margin = 32;
            const int columnWidth = 144;
            using var image = new Bitmap(width, 360);
            using (var graphics = Graphics.FromImage(image))
            {
                var style = new CaptionStyle(CaptionAlignment.Center, Model.VerticalOrientation.Middle, 8, 5, layout, 25);
                new CaptionTextLayer("Cantemos extraordinariamente alto", style).WriteOut(graphics);
            }

            var glyphs = CheckGlyphs(image);
            var columnLeft = layout == CaptionLayout.LeftColumn ? margin : width - margin - columnWidth;
            Assert.IsGreaterThanOrEqualTo(columnLeft, glyphs.Left);
            Assert.IsLessThanOrEqualTo(columnLeft + columnWidth, glyphs.Right);
            Assert.IsGreaterThan(75, glyphs.Height);
        }

        [TestMethod]
        public void LosEncabezadosConservanSuEstiloEnLaColumnaInclusoEntreFrases()
        {
            var style = new CaptionStyle(CaptionAlignment.Center, Model.VerticalOrientation.Bottom, 8, 6, CaptionLayout.RightColumn, 42)
            {
                Appearance = CaptionAppearance.Default with
                {
                    UseAudioTitle = true,
                    Title = new("", 8, new("Arial", Model.FontTraits.Bold, Color.Red.ToArgb())),
                    Subtitle = new("Versión acústica", 6, new("Georgia", Model.FontTraits.Italic, Color.Cyan.ToArgb())),
                    Body = new("Tahoma", Model.FontTraits.Bold, Color.Lime.ToArgb()),
                    OutlinePercent = 0
                }
            };
            using var full = new Bitmap(640, 360);
            using (var graphics = Graphics.FromImage(full))
                new CaptionTextLayer("Cantemos con alegría", style, "Alabanza del domingo").WriteOut(graphics);
            using var gap = new Bitmap(640, 360);
            var titleOnly = new CaptionTextLayer("", style, "Alabanza del domingo");
            using (var graphics = Graphics.FromImage(gap))
                titleOnly.WriteOut(graphics);

            var title = FindColorBounds(full, Color.Red);
            var subtitle = FindColorBounds(full, Color.Cyan);
            var body = FindColorBounds(full, Color.Lime);
            Assert.IsTrue(titleOnly.HasText);
            Assert.IsFalse(title.IsEmpty);
            Assert.IsFalse(subtitle.IsEmpty);
            Assert.IsFalse(body.IsEmpty);
            Assert.IsLessThan(subtitle.Top, title.Bottom);
            Assert.IsLessThan(body.Top, subtitle.Bottom);
            Assert.IsGreaterThanOrEqualTo(full.Width / 2, Rectangle.Union(Rectangle.Union(title, subtitle), body).Left);
            Assert.AreEqual(title, FindColorBounds(gap, Color.Red));
            Assert.AreEqual(subtitle, FindColorBounds(gap, Color.Cyan));
            Assert.IsTrue(FindColorBounds(gap, Color.Lime).IsEmpty);
        }

        [TestMethod]
        [DataRow(CaptionAlignment.Left, Model.VerticalOrientation.Top, 0, 0)]
        [DataRow(CaptionAlignment.Center, Model.VerticalOrientation.Middle, 1, 1)]
        [DataRow(CaptionAlignment.Right, Model.VerticalOrientation.Bottom, 2, 2)]
        [DataRow(CaptionAlignment.Left, Model.VerticalOrientation.Bottom, 0, 2)]
        public void ElTituloSeUbicaEnLaPantallaAunqueLaLetraEsteEnUnaColumna(CaptionAlignment horizontal,
            Model.VerticalOrientation vertical, int xBand, int yBand)
        {
            using var image = new Bitmap(640, 360);
            using var graphics = Graphics.FromImage(image);
            var style = new CaptionStyle(CaptionAlignment.Left, Model.VerticalOrientation.Bottom, 5, 6, CaptionLayout.LeftColumn)
            {
                Appearance = CaptionAppearance.Default with
                {
                    Title = new("Alabanza", 8, new("Arial", Model.FontTraits.Bold, Color.Red.ToArgb())),
                    TitleHorizontal = horizontal,
                    TitleVertical = vertical
                }
            };
            new CaptionTextLayer("Cantemos", style).WriteOut(graphics);

            var title = FindColorBounds(image, Color.Red);
            var body = FindColorBounds(image, Color.White);
            Assert.IsFalse(title.IsEmpty);
            Assert.IsFalse(body.IsEmpty);
            Assert.AreEqual(xBand, (title.Left + title.Width / 2) * 3 / image.Width);
            Assert.AreEqual(yBand, (title.Top + title.Height / 2) * 3 / image.Height);
            Assert.IsLessThan(image.Width / 2, body.Right);
            Assert.IsFalse(title.IntersectsWith(body));
            if (horizontal == CaptionAlignment.Right && vertical == Model.VerticalOrientation.Bottom)
                Assert.AreEqual(2, body.Top * 3 / image.Height);
            if (horizontal == CaptionAlignment.Left && vertical == Model.VerticalOrientation.Bottom)
                Assert.IsLessThan(title.Top, body.Bottom);
        }

        private static Rectangle FindColorBounds(Bitmap image, Color color)
        {
            var bounds = Rectangle.Empty;
            var argb = color.ToArgb();
            for (var y = 0; y < image.Height; y++)
                for (var x = 0; x < image.Width; x++)
                {
                    if (image.GetPixel(x, y).ToArgb() != argb)
                        continue;

                    var pixel = new Rectangle(x, y, 1, 1);
                    bounds = bounds.IsEmpty ? pixel : Rectangle.Union(bounds, pixel);
                }
            return bounds;
        }

        private static Rectangle CheckGlyphs(Bitmap image)
        {
            var bounds = Rectangle.Empty;
            var hasWhite = false;
            var hasBlack = false;
            var painted = 0;
            for (var y = 0; y < image.Height; y++)
                for (var x = 0; x < image.Width; x++)
                {
                    var color = image.GetPixel(x, y);
                    if (color.A == 0)
                        continue;
                    var pixel = new Rectangle(x, y, 1, 1);
                    bounds = bounds.IsEmpty ? pixel : Rectangle.Union(bounds, pixel);
                    painted++;
                    hasWhite |= color.A > 230 && color.R > 245;
                    hasBlack |= color.A > 170 && color.R < 20;
                }

            Assert.IsTrue(hasWhite);
            Assert.IsTrue(hasBlack);
            Assert.IsLessThan(bounds.Width * bounds.Height, painted);
            return bounds;
        }
    }
}
