using Presentador.Persistence;
using Presentador.Persistence.ZefaniaXML;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.Integration;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Presentador.Controls;
using Presentador.Editor;
using Presentador.Forms;
using Presentador.Manager;
using Presentador.Model;
using Presentador.Persistence.Setlists;
using Presentador.Projection;
using Presentador.Properties;

namespace Presentador.Test
{
    [TestClass]
    [DoNotParallelize]
    public class DesktopControlsTests
    {
        [STATestMethod]
        public void ConfiguracionCargaAmbosFormatosYElValorDelUsuario()
        {
            var settings = new Settings { PreferredSetlistExtension = SetlistWriter.JsonFileExtension };
            using var dialog = new SettingsDialogTestHost(settings);

            dialog.LoadControls();
            var format = FindControl<ComboBox>(dialog, "comboBoxSetlistFormat");
            CollectionAssert.AreEqual(new[] { "JSON (.json)", "XML (.pbpl)" }, format.Items.Cast<string>().ToArray());
            Assert.AreEqual("JSON (.json)", format.SelectedItem);
            Assert.AreEqual(ComboBoxStyle.DropDownList, format.DropDownStyle);
            Assert.IsLessThanOrEqualTo(format.Parent.ClientSize.Width, format.Right);

            settings.PreferredSetlistExtension = SetlistWriter.FileExtension;
            dialog.LoadControls();
            Assert.AreEqual("XML (.pbpl)", format.SelectedItem);

            var actions = FindControl<FlowLayoutPanel>(dialog, "settingsActions");
            dialog.Size = dialog.MinimumSize;
            dialog.PerformLayout();
            AssertCommandBarFits(actions);
        }

        [STATestMethod]
        [DataRow(SetlistWriter.JsonFileExtension)]
        [DataRow(SetlistWriter.FileExtension)]
        public void VentanaPrincipalCargaIconosPestanasYListasDeAmbosFormatos(string extension)
        {
            var directory = Directory.CreateTempSubdirectory("Presentador-pruebas-");
            try
            {
                var songDirectory = directory.CreateSubdirectory("Songs").FullName;
                var songPath = Path.Combine(songDirectory, Path.GetFileName(SampleSong));
                File.Copy(SampleSong, songPath);
                var songManager = new SongManager(songDirectory, new SongFiles());
                songManager.Reload();
                var song = songManager.SongList.Values.Single().Song;
                var titles = new[] { song.Title, "Una canción ausente", song.Title };
                var list = new Setlist { Items = titles.ToList() };
                var imageManager = new ImageManager(directory.FullName, directory.FullName);
                var bibleManager = new BibleManager(directory.FullName, new ZefaniaBibleFiles());

                var path = Path.Combine(directory.FullName, "Lista." + extension);
                new SetlistWriter().Write(path, list);
                using var window = new MainWindow(songManager, imageManager, bibleManager, new SongFiles(), new FileSetlistStore(), path);
                var setlist = FindControl<DragAndDropListView>(window, "listViewSetList");
                CollectionAssert.AreEqual(titles, setlist.Items.Cast<ListViewItem>().Select(row => row.Text).ToArray());
                Assert.IsNull(setlist.Items[1].Tag);
                Assert.IsNotNull(setlist.Items[0].Tag);
                Assert.AreEqual("Lista", FindControl<Label>(window, "setlistName").Text);
                Assert.AreEqual("3 canciones · 1 no disponible", FindControl<Label>(window, "setlistSummary").Text);
                _ = setlist.Handle;
                setlist.Items[1].Selected = true;
                StringAssert.Contains(FindControl<Label>(window, "emptySongDetails").Text, "no está en la biblioteca");
                Assert.IsNull(songManager.CurrentSong);
                setlist.Items[0].Selected = true;
                Assert.AreSame(song, songManager.CurrentSong.Song);
                Assert.IsFalse(FindControl<Button>(window, "buttonSaveSetList").Enabled);
                Assert.AreEqual("Abrir", FindControl<Button>(window, "buttonOpenSetList").Text);
                var addToSetlist = FindControl<Button>(window, "buttonSetListAdd");
                Assert.AreEqual("Añadir a la lista", addToSetlist.Text);
                Assert.IsNotNull(addToSetlist.Image);
                Assert.AreSame(FindControl<ListView>(window, "listViewSongs").Parent, addToSetlist.Parent);
                Assert.IsTrue(setlist.AllowRowReorder);
                Assert.AreEqual(DockStyle.Fill, setlist.Dock);
                var actions = FindControl<FlowLayoutPanel>(window, "setlistActions");
                Assert.AreSame(setlist.Parent, actions.Parent);
                Assert.AreEqual(DockStyle.Bottom, actions.Dock);
                var sidebar = FindControl<CustomGroupBox>(window, "customGroupBox1");
                var sidebarContent = FindControl<TableLayoutPanel>(sidebar, "projectionSidebarContent");
                var sidebarHeading = FindControl<Panel>(sidebar, "panelTitleBG");
                Assert.IsLessThan(sidebar.Controls.GetChildIndex(sidebarContent),
                    sidebar.Controls.GetChildIndex(sidebarHeading));
                var workspace = FindControl<SplitContainer>(window, "splitContainerLayerContent");
                var workspaceFrame = FindControl<Panel>(window, "workspace");
                Assert.AreEqual(workspaceFrame.ClientSize.Width - workspaceFrame.Padding.Right, workspace.Right);
                Assert.AreEqual(workspace.Panel1.ClientRectangle,
                    FindControl<CustomGroupBox>(workspace.Panel1, "customGroupBox2").Bounds);
                Assert.AreEqual(workspace.Panel2.ClientRectangle,
                    FindControl<CustomGroupBox>(workspace.Panel2, "customGroupBox3").Bounds);
                var songLibrary = FindControl<Panel>(window, "songLibrary");
                var songDetails = FindControl<Panel>(window, "songDetails");
                var fileActions = FindControl<FlowLayoutPanel>(window, "setlistFileActions");
                var videoActions = FindControl<FlowLayoutPanel>(window, "webVideoActions");
                var liveTextActions = FindControl<FlowLayoutPanel>(window, "liveTextActions");
                var textTabs = FindControl<TabControl>(window, "tabControlTextLayer");
                var songTab = textTabs.SelectedTab;
                foreach (var size in new[] { window.MinimumSize, new Size(1280, 720), new Size(1920, 1080) })
                {
                    window.Size = size;
                    window.PerformLayout();
                    Assert.AreEqual(workspaceFrame.ClientSize.Width - workspaceFrame.Padding.Right, workspace.Right);
                    Assert.AreEqual(songDetails.Height, songLibrary.Height);
                    Assert.IsLessThanOrEqualTo(songDetails.Left, songLibrary.Right);
                    Assert.IsGreaterThan(0, setlist.Height);
                    AssertCommandBarFits(fileActions);
                    AssertCommandBarFits(actions);
                    textTabs.SelectedTab = (TabPage)videoActions.Parent;
                    AssertCommandBarFits(videoActions);
                    textTabs.SelectedTab = (TabPage)liveTextActions.Parent;
                    AssertCommandBarFits(liveTextActions);
                    textTabs.SelectedTab = songTab;
                }

                Assert.IsTrue(textTabs.TabPages.Cast<TabPage>().Any(page => page.Text == "Biblia"));
                var history = FindControl<ListView>(window, "listViewSongHistory");
                Assert.AreEqual(DockStyle.Fill, history.Dock);
                var projectVerse = FindControl<CheckBox>(window, "checkBoxBibleShowVerseFromListDirectly");
                Assert.AreEqual(AnchorStyles.Bottom | AnchorStyles.Left, projectVerse.Anchor);
                var search = FindControl<SearchTextBox>(window, "songSearchTextBox");
                Assert.IsNotNull(search.OptionsMenu);
                var toolbar = FindControl<ToolStrip>(window, "toolStrip1");
                var project = toolbar.Items["toolStripButtonProjectionOn"];
                Assert.IsNotNull(project.Image);
                var blackout = (Bitmap)toolbar.Items["toolStripButtonBlackout"].Image;
                Assert.AreNotEqual(((Bitmap)project.Image).GetPixel(20, 20), blackout.GetPixel(20, 20));
                Assert.IsNotNull(window.Icon);
                Assert.AreEqual("Proyectar", project.Text);
                Assert.AreEqual(ToolStripItemDisplayStyle.ImageAndText, project.DisplayStyle);
                var status = FindControl<Label>(window, "projectionStatus");
                Assert.AreEqual("Proyección oculta", status.AccessibleName);
            }
            finally
            {
                directory.Delete(recursive: true);
            }
        }

        [STATestMethod]
        public void EditorAbreUnaCancionYPermiteSeleccionarSusPartes()
        {
            var images = new ImageManager(Path.GetTempPath(), Path.GetTempPath());
            using var editor = new SongEditor(new Settings(), images, new SongFiles(), null)
            {
                Opacity = 0,
                ShowInTaskbar = false
            };
            editor.Show();
            editor.OpenSong(SampleSong);
            var child = (SongEditorChild)editor.MdiChildren.Single();
            var parts = FindControl<TreeView>(child, "treeViewContents");
            Assert.IsNotNull(FindControl<Button>(child, "buttonDuplicateSlide").Image);
            Assert.AreEqual(child.Song.Parts.Count, parts.Nodes.Count);
            Assert.IsGreaterThan(0, parts.Nodes.Count);
            Assert.IsGreaterThan(0, parts.Nodes[0].Nodes.Count);

            parts.SelectedNode = parts.Nodes[0].Nodes[0];
            var lyrics = FindControl<TextBox>(child, "textBoxSongText");
            Assert.AreEqual(child.Song.Parts[0].Slides[0].Text, lyrics.Text);

            var toolbar = editor.Controls.OfType<ToolStrip>().Single(strip => strip.Items.ContainsKey("newToolStripButton"));
            Assert.AreEqual(ToolStripTextDirection.Horizontal, toolbar.Items["newToolStripButton"].TextDirection);
            Assert.IsGreaterThan(FindControl<Label>(child, "labelCopyright").Right,
                FindControl<TextBox>(child, "textBoxCopyright").Left);
            Assert.IsGreaterThan(FindControl<Label>(child, "labelRightsManagement").Right,
                FindControl<TextBox>(child, "textBoxRightsManagement").Left);
            foreach (var size in new[] { new Size(760, 580), new Size(1280, 720) })
            {
                editor.Size = size;
                editor.PerformLayout();
                foreach (var action in toolbar.Items.OfType<ToolStripButton>().Where(item => item.Placement == ToolStripItemPlacement.Main))
                    Assert.IsGreaterThanOrEqualTo(action.GetPreferredSize(Size.Empty).Width, action.Width, action.Name);
            }
        }

        [STATestMethod]
        public void EditorGuardaEnSuFormatoYConservaElRespaldoAlGuardarSinCambios()
        {
            var directory = Directory.CreateTempSubdirectory("Presentador-editor-guardar-");
            try
            {
                var path = Path.Combine(directory.FullName, "Canción.ppl");
                File.Copy(SampleSong, path);
                var original = File.ReadAllBytes(path);
                var files = new SongFiles();
                var format = files.Resolve(path).GetType();
                var images = new ImageManager(directory.FullName, directory.FullName);
                using var editor = new SongEditor(new Settings { DataDirectory = directory.FullName }, images, files, null)
                {
                    Opacity = 0,
                    ShowInTaskbar = false
                };
                editor.Show();
                editor.OpenSong(path);
                var song = editor.MdiChildren.OfType<SongEditorChild>().Single();
                FindControl<TextBox>(song, "textBoxSongTitle").Text = "Canción guardada desde el editor";

                var menu = FindControl<MenuStrip>(editor, "menuStrip");
                Assert.IsNotNull(menu.Items.Find("saveSongCopyMenuItem", true).Single());
                Assert.IsNotNull(menu.Items.Find("saveAllSongsMenuItem", true).Single());
                var button = menu.Items.Find("saveToolStripMenuItem", true).Single();
                button.PerformClick();
                button.PerformClick();

                Assert.AreEqual(format, files.Resolve(path).GetType());
                Assert.AreEqual("Canción guardada desde el editor", files.Resolve(path).Load(path).Title);
                CollectionAssert.AreEqual(original, File.ReadAllBytes(path + ".bak"));
            }
            finally
            {
                directory.Delete(recursive: true);
            }
        }

        [STATestMethod]
        public void MantenimientoMuestraLosArchivosYLlevaLasCancionesAlEditor()
        {
            var directory = Path.GetTempPath();
            var songPath = Path.Combine(directory, "Con un título duplicado.ppl");
            using var dialog = new SongLibraryMaintenanceDialog(directory, () => new SongLibraryReview(1, 0,
                [new SongLibraryIssue(SongLibraryIssueType.DuplicateTitle, songPath, "Duplicada")]), () => { })
            {
                Opacity = 0
            };
            dialog.Show();
            var grid = FindControl<DataGridView>(dialog, "maintenanceIssues");
            Assert.AreEqual("Título duplicado", grid.Rows[0].Cells[0].Value);
            Assert.AreEqual("Duplicada", grid.Rows[0].Cells[1].Value);
            Assert.AreEqual(Path.GetFileName(songPath), grid.Rows[0].Cells[2].Value);
            StringAssert.Contains(FindControl<Label>(dialog, "maintenanceSummary").Text, "1 canción cargada");
            grid.Rows[0].Selected = true;
            FindControl<Button>(dialog, "editIssueSong").PerformClick();
            Assert.AreEqual(songPath, dialog.SelectedSongPath);
        }

        [STATestMethod]
        public void ProyeccionWinFormsYWpfMuestraOcultaYAtenuaLasCapas()
        {
            using var projection = new ProjectionWindow(Screen.PrimaryScreen);
            Assert.AreEqual(Screen.PrimaryScreen.Bounds, projection.Bounds);

            var host = projection.Controls.OfType<ElementHost>().Single();
            var control = (ProjectionControl)host.Child;
            var layer = new Bitmap(8, 8, PixelFormat.Format32bppPArgb);
            using (var graphics = Graphics.FromImage(layer))
            {
                graphics.Clear(Color.Red);
            }
            projection.DisplayImage(layer, 0);
            var image = (System.Windows.Controls.Image)control.FindName("projectionImage");
            Assert.IsNotNull(image.Source);
            using (var preview = (Bitmap)projection.GetPreviewImage())
            {
                Assert.AreEqual(Color.Red.ToArgb(), preview.GetPixel(5, 5).ToArgb());
            }

            projection.HideImage(0);
            Assert.IsNull(image.Source);
            var text = (System.Windows.Controls.Image)control.FindName("textImage");
            projection.DisplayText(new Bitmap(8, 8, PixelFormat.Format32bppPArgb), 0);
            Assert.IsNotNull(text.Source);
            projection.HideText(0);
            Assert.IsNull(text.Source);

            var blackout = (System.Windows.Shapes.Rectangle)control.FindName("blackoutImage");
            projection.SetBlackout(true, false);
            Assert.AreEqual(1d, blackout.Opacity);
            projection.SetBlackout(false, false);
            Assert.AreEqual(0d, blackout.Opacity);

            var browser = (System.Windows.Controls.WebBrowser)control.FindName("webBrowser");
            projection.ShowWebsite(new Uri("about:blank"));
            Assert.IsTrue(projection.IsShowingWebsite);
            Assert.AreEqual(System.Windows.Visibility.Visible, browser.Visibility);
            projection.SetBlackout(true, false);
            Assert.AreEqual(System.Windows.Visibility.Collapsed, browser.Visibility);
            projection.HideWebsite();
            Assert.IsFalse(projection.IsShowingWebsite);
        }

        [TestMethod]
        public void AjustesAnterioresSeImportanSinPisarLaPreferenciaGuardadaEnNet10()
        {
            var directory = Directory.CreateTempSubdirectory("Presentador-ajustes-");
            try
            {
                var profile = directory.CreateSubdirectory(@"Presentador.exe_Url_anterior\1.5.0.0");
                File.WriteAllText(Path.Combine(profile.FullName, "user.config"), """
                    <configuration>
                      <userSettings>
                        <Presentador.Properties.Settings>
                          <setting name="PreferredSetlistExtension" serializeAs="String"><value>pbpl</value></setting>
                          <setting name="DataDirectory" serializeAs="String"><value>C:\Datos Presentador</value></setting>
                          <setting name="SongParts" serializeAs="Xml"><value><ArrayOfString><string>Coro</string></ArrayOfString></value></setting>
                        </Presentador.Properties.Settings>
                      </userSettings>
                    </configuration>
                    """);
                var currentPath = Path.Combine(directory.FullName, "user.config");
                var settings = new Settings();
                SettingsUtil.ImportLegacySettings(settings, directory.FullName, currentPath);
                Assert.AreEqual("pbpl", settings.PreferredSetlistExtension);
                Assert.AreEqual(@"C:\Datos Presentador", settings.DataDirectory);
                CollectionAssert.AreEqual(new[] { "Coro" }, settings.SongParts.Cast<string>().ToArray());

                File.WriteAllText(currentPath, """
                    <configuration>
                      <userSettings>
                        <Presentador.Properties.Settings>
                          <setting name="PreferredSetlistExtension" serializeAs="String"><value>json</value></setting>
                        </Presentador.Properties.Settings>
                      </userSettings>
                    </configuration>
                    """);
                settings.PreferredSetlistExtension = "json";
                SettingsUtil.ImportLegacySettings(settings, directory.FullName, currentPath);
                Assert.AreEqual("json", settings.PreferredSetlistExtension);
            }
            finally
            {
                directory.Delete(recursive: true);
            }
        }

        private static string SampleSong =>
            Path.Combine(AppContext.BaseDirectory, "Resources", "powerpraise", "Näher, mein Gott zu Dir.ppl");

        private static T FindControl<T>(Control root, string name) where T : Control =>
            root.Controls.Find(name, searchAllChildren: true).OfType<T>().Single();

        private static void AssertCommandBarFits(FlowLayoutPanel bar)
        {
            bar.PerformLayout();
            foreach (var button in bar.Controls.OfType<Button>())
            {
                var minimum = button.GetPreferredSize(Size.Empty);
                Assert.IsGreaterThanOrEqualTo(minimum.Width, button.Width, button.Name);
                Assert.IsGreaterThanOrEqualTo(minimum.Height, button.Height, button.Name);
                Assert.IsLessThanOrEqualTo(bar.ClientSize.Width, button.Right, button.Name);
                Assert.IsLessThanOrEqualTo(bar.ClientSize.Height, button.Bottom, button.Name);
            }
        }

        private sealed class SettingsDialogTestHost(Settings settings) : ProgramSettingsDialog(settings)
        {
            public void LoadControls()
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("es-ES");
                OnLoad(EventArgs.Empty);
            }
        }
    }
}
