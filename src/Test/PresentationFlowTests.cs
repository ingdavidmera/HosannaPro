using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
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
    [TestMethod]
    public void SeMuestranAcordesAlMusicoYElPublicoLeeLaLetra()
    {
        string[] lyrics = ["[Am]Canta [Sol7/Si]al Señor", "[Instrumental]", "[C#m7]"];
        CollectionAssert.AreEqual(new[] { "Canta al Señor", "[Instrumental]", "" }, ChordLyrics.WithoutChords(lyrics));
        Assert.AreEqual(string.Join(Environment.NewLine, "Am    Sol7/Si", "Canta al Señor", "[Instrumental]", "C#m7"),
            ChordLyrics.ForMusicians(lyrics));
    }

    [TestMethod]
    public void SeleccionDePantallasRespetaModoAutomaticoTodasYSeleccionManual()
    {
        var devices = new[] { (Name: "A", IsMain: true), (Name: "B", IsMain: false), (Name: "C", IsMain: false) };
        string[] Select(ProjectionScreenMode mode, params string[] requested) => ScreenManager.SelectScreens(devices,
            mode, requested, device => device.Name, device => device.IsMain).Select(device => device.Name).ToArray();

        CollectionAssert.AreEqual(new[] { "B", "C" }, Select(ProjectionScreenMode.Automatic));
        CollectionAssert.AreEqual(new[] { "A", "B", "C" }, Select(ProjectionScreenMode.All));
        CollectionAssert.AreEqual(new[] { "A", "C" }, Select(ProjectionScreenMode.Selected, "c", "a"));
        Assert.IsEmpty(Select(ProjectionScreenMode.Selected, "Desconectada"));
    }

    [STATestMethod]
    public void ProyectarDesdeLaBibliotecaConElHistorialSeleccionadoRespetaLaCancionYLaEstrofa()
    {
        var directory = Directory.CreateTempSubdirectory("Presentador-seleccion-");
        try
        {
            foreach (var filename in new[] { "A nuestro Padre Dios.xml", "Firmes y adelante.xml", "Santo, santo, santo.xml" })
                File.Copy(Path.Combine(AppContext.BaseDirectory, "Himnos", filename), Path.Combine(directory.FullName, filename));

            var files = new SongFiles();
            var manager = new SongManager(directory.FullName, files);
            manager.Reload();
            using var projection = ProjectionManager.Instance;
            using var window = new MainWindow(manager, new ImageManager(directory.FullName, directory.FullName),
                new BibleManager(directory.FullName, new ZefaniaBibleFiles()), files, new FileSetlistStore(), null);
            var history = Find<ListBoxControl>(window, "listViewSongHistory");
            _ = history.Handle;
            var search = Find<SearchTextBox>(window, "songSearchTextBox");
            search.KeyStrokeDelay = 0;
            var detail = Find<SongDetail>(window, "songDetailElement");
            var songs = manager.SongList.Values.OrderBy(item => item.Filename).ToArray();

            search.Text = songs[0].Song.Title;
            detail.Activate(0);
            search.Text = songs[1].Song.Title;
            detail.Activate(0);
            Assert.AreEqual(2, history.Items.Count);
            history.SelectedIndex = 1;
            Assert.AreSame(songs[0], manager.CurrentSong);

            search.Text = songs[2].Song.Title;
            var grid = Find<GridControl>(window, "listViewSongs");
            Assert.AreEqual(1, ((GridView)grid.MainView).DataRowCount);
            var song = songs[2].Song;
            Assert.IsFalse(window.TryPresentSongSlide(new SlideClickEventArgs(songs[0].Song, 0, 0)));
            SlideClickEventArgs clicked = null;
            detail.SlideClicked += (_, e) => clicked = e;
            detail.Activate(1);

            Assert.AreSame(songs[2], manager.CurrentSong);
            Assert.IsNotNull(clicked);
            Assert.AreSame(song, clicked.Song);
            Assert.AreEqual(1, clicked.PartNumber);
            Assert.IsTrue(projection.IsShowingSong);
            Assert.AreEqual(song.Title, history.Items[0].ToString());
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [TestMethod]
    public void BuscaEnTitulosYLetrasConTildesSignosYSaltosDeLinea()
    {
        var manager = new SongManager(Path.Combine(AppContext.BaseDirectory, "Himnos"), new SongFiles());
        manager.Reload();
        const string title = "Santo, santo, santo";

        foreach (var query in new[] { "santo santo santo", "  ¡SÁNTO!—santo,santo  " })
            Assert.AreEqual(title, manager.GetSearchResults(query, SongSearchMode.Title).Values.Single().Song.Title);

        Assert.AreEqual("Firmes y adelante", manager.GetSearchResults("adelánte firmes", SongSearchMode.Title)
            .Values.Single().Song.Title);

        foreach (var query in new[] { "senor omnipotente siempre el labio mio", "Sen\u0303or Omnipotente,\nsiempre el labio mío" })
        {
            Assert.IsEmpty(manager.GetSearchResults(query, SongSearchMode.Title));
            Assert.AreEqual(title, manager.GetSearchResults(query, SongSearchMode.TitleAndText).Values.Single().Song.Title);
        }
    }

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
            Find<DevExpress.XtraEditors.TextEdit>(child, "textBoxSongTitle").Text = "Prueba de proyección";
            Find<DevExpress.XtraEditors.MemoEdit>(child, "textBoxSongText").Text = "Primera letra de prueba";
            Assert.AreEqual("Primera letra de prueba", child.Song.Parts[0].Slides[0].Text);

            var font = new FontSpec("Segoe UI", 32.5f, FontTraits.Bold | FontTraits.Underline);
            child.Song.Formatting.MainText.Font = font;
            Assert.IsTrue(editor.SaveDocumentTo(child, path, files.Writers.OfType<ExtendedPowerPraiseSongFilePlugin>().Single()));
            child.Close();
            editor.OpenSong(path);
            var reopened = editor.MdiChildren.OfType<SongEditorChild>().Single();
            Assert.AreEqual(font, reopened.Song.Formatting.MainText.Font);
            Assert.AreEqual(Color.Navy.ToArgb(), ((ColorBackground)reopened.Song.Parts[0].Slides[0].Background).Color.ToArgb());

            Find<DevExpress.XtraEditors.MemoEdit>(reopened, "textBoxSongText").Text = "Letra actualizada para presentar";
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

                var timedText = new object();
                projection.DisplayTimedText(timedText, null);
                Assert.IsTrue(projection.OwnsTimedText(timedText));
                Assert.IsTrue(window.TryPresentSongSlide(new SlideClickEventArgs(item.Song, 0, 0)));
                Assert.IsFalse(projection.OwnsTimedText(timedText));
                var currentFrame = frame;
                projection.ReleaseTimedText(timedText);
                Assert.AreSame(currentFrame, frame);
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
            surface.SetProjectionText(bitmap, 100, ProjectionTransition.SlideHorizontal);
            Assert.IsInstanceOfType<System.Windows.Media.TranslateTransform>(text.RenderTransform);
            surface.Measure(new System.Windows.Size(160, 90));
            surface.Arrange(new System.Windows.Rect(0, 0, 160, 90));
            surface.UpdateLayout();
            surface.SetProjectionText(bitmap, 100, ProjectionTransition.Wipe);
            Assert.IsInstanceOfType<System.Windows.Media.RectangleGeometry>(text.Clip);
            surface.SetProjectionText(bitmap, 100, ProjectionTransition.Focus);
            Assert.IsNull(text.Clip);
            Assert.IsInstanceOfType<System.Windows.Media.Effects.BlurEffect>(text.Effect);
            surface.SetProjectionText(bitmap, 100, ProjectionTransition.Cut);
            Assert.IsTrue(text.RenderTransform.Value.IsIdentity);
            Assert.IsNull(text.Effect);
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
