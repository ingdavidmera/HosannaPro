using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Presentador.Controls;
using Presentador.Editor;
using Presentador.Manager;
using Presentador.Model;
using Presentador.Model.Song;
using Presentador.Persistence;
using Presentador.Persistence.PowerPraise.Extended;
using Presentador.Persistence.Setlists;
using Presentador.Persistence.ZefaniaXML;
using Presentador.Projection;
using Presentador.Properties;

namespace Presentador.Test;

[TestClass]
[DoNotParallelize]
public class PresentationFlowTests
{
    [STATestMethod]
    public void NuevaCancionSeGuardaReabreEditaYProyectaConSuDiseno()
    {
        var directory = Directory.CreateTempSubdirectory("Presentador-flujo-");
        try
        {
            var files = new SongFiles();
            var images = new ImageManager(directory.FullName, directory.FullName);
            var settings = new Settings { DataDirectory = directory.FullName, ProjectionBackColor = Color.Navy };
            var path = Path.Combine(directory.FullName, "Prueba de proyección.ppl");
            using var editor = new SongEditor(settings, images, files, null) { Opacity = 0, ShowInTaskbar = false };
            editor.Show();
            var toolbar = editor.Controls.OfType<ToolStrip>().Single(strip => strip.Items.ContainsKey("newToolStripButton"));
            toolbar.Items["newToolStripButton"].PerformClick();
            var child = editor.MdiChildren.OfType<SongEditorChild>().Single();
            Find<TextBox>(child, "textBoxSongTitle").Text = "Prueba de proyección";
            Find<TextBox>(child, "textBoxSongText").Text = "Primera letra de prueba";
            Assert.AreEqual("Primera letra de prueba", child.Song.Parts[0].Slides[0].Text);

            var font = new FontSpec("Segoe UI", 32.5f, FontTraits.Bold | FontTraits.Underline);
            child.Song.Formatting.MainText.Font = font;
            Assert.IsTrue(editor.SaveDocumentTo(child, path, files.Writers.OfType<ExtendedPowerPraiseSongFilePlugin>().Single()));
            child.Close();
            editor.OpenSong(path);
            var reopened = editor.MdiChildren.OfType<SongEditorChild>().Single();
            Assert.AreEqual(font, reopened.Song.Formatting.MainText.Font);
            Assert.AreEqual(Color.Navy.ToArgb(), ((ColorBackground)reopened.Song.Parts[0].Slides[0].Background).Color.ToArgb());

            Find<TextBox>(reopened, "textBoxSongText").Text = "Letra actualizada para presentar";
            Find<MenuStrip>(editor, "menuStrip").Items.Find("saveToolStripMenuItem", true).Single().PerformClick();
            var manager = new SongManager(directory.FullName, files);
            manager.Reload();
            var item = manager.SongList.Values.Single();
            manager.CurrentSong = item;
            Assert.AreEqual("Letra actualizada para presentar", item.Song.Parts[0].Slides[0].Text);
            Assert.AreEqual(font, item.Song.Formatting.MainText.Font);
            Assert.IsTrue(File.Exists(path + ".bak"));

            var setlistPath = Path.Combine(directory.FullName, "Lista de prueba.json");
            var setlistStore = new FileSetlistStore();
            setlistStore.Write(setlistPath, new Setlist { Items = { item.Song.Title } });
            using var window = new MainWindow(manager, images, new BibleManager(directory.FullName, new ZefaniaBibleFiles()),
                files, setlistStore, setlistPath);
            var playlist = Find<DragAndDropListView>(window, "listViewSetList");
            _ = playlist.Handle;
            playlist.Items[0].Selected = true;
            using var projection = ProjectionManager.Instance;
            Image frame = null;
            projection.ProjectionChanged += (_, args) =>
            {
                frame?.Dispose();
                frame = args.Image;
            };
            try
            {
                Assert.IsFalse(window.TryPresentSongSlide(new SlideClickEventArgs(item.Song, 0, 99)));
                Assert.IsTrue(window.TryPresentSongSlide(new SlideClickEventArgs(item.Song, 0, 0)));
                Assert.IsInstanceOfType<Bitmap>(frame);
                var bitmap = (Bitmap)frame;
                Assert.AreEqual(Color.Navy.ToArgb(), bitmap.GetPixel(0, 0).ToArgb());
                Assert.IsTrue(Enumerable.Range(1, bitmap.Height - 1).Any(y =>
                    Enumerable.Range(1, bitmap.Width - 1).Any(x => bitmap.GetPixel(x, y).ToArgb() != Color.Navy.ToArgb())));
            }
            finally
            {
                frame?.Dispose();
            }
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [STATestMethod]
    public void ProyeccionCambiaDeEfectoSinMantenerLaTransformacionAnterior()
    {
        using var bitmap = new Bitmap(20, 20, PixelFormat.Format32bppPArgb);
        var surface = new ProjectionControl();
        try
        {
            var text = (System.Windows.Controls.Image)surface.FindName("textImage");
            surface.SetProjectionText(bitmap, 100, ProjectionTransition.Slide);
            Assert.IsInstanceOfType<System.Windows.Media.TranslateTransform>(text.RenderTransform);
            surface.SetProjectionText(bitmap, 100, ProjectionTransition.Zoom);
            Assert.IsInstanceOfType<System.Windows.Media.ScaleTransform>(text.RenderTransform);
            surface.SetProjectionText(bitmap, 100, ProjectionTransition.Cut);
            Assert.IsTrue(text.RenderTransform.Value.IsIdentity);
            Assert.AreEqual(1d, text.Opacity);
            Assert.IsNull(((System.Windows.Controls.Image)surface.FindName("textImageBack")).Source);
        }
        finally
        {
            surface.Dispose();
        }
    }

    [TestMethod]
    public void RegistroSerilogIncluyeActividadYDetalleDeExcepcion()
    {
        var directory = Directory.CreateTempSubdirectory("Presentador-registro-");
        try
        {
            using (var logger = AppLogging.CreateLogger(directory.FullName))
            {
                logger.Information("Canción {Archivo}", "prueba.ppl");
                logger.Error(new InvalidOperationException("error de prueba"), "Operación interrumpida");
            }
            var log = File.ReadAllText(directory.EnumerateFiles("*.log").Single().FullName);
            StringAssert.Contains(log, "prueba.ppl");
            StringAssert.Contains(log, "InvalidOperationException");
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static T Find<T>(Control control, string name) where T : Control =>
        control.Controls.Find(name, searchAllChildren: true).OfType<T>().Single();
}
