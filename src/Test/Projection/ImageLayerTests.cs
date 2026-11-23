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
    }
}
