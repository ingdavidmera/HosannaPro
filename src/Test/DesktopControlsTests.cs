using System;
using System.Configuration;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Windows.Forms.Integration;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Presentador.Controls;
using Presentador.Editor;
using Presentador.Forms;
using Presentador.Manager;
using Presentador.Model;
using Presentador.Persistence;
using Presentador.Persistence.Setlists;
using Presentador.Persistence.ZefaniaXML;
using Presentador.Projection;
using Presentador.Properties;
using ComboBoxEdit = DevExpress.XtraEditors.ComboBoxEdit;
using CheckButton = DevExpress.XtraEditors.CheckButton;
using CheckEdit = DevExpress.XtraEditors.CheckEdit;
using ImageComboBoxEdit = DevExpress.XtraEditors.ImageComboBoxEdit;
using LabelControl = DevExpress.XtraEditors.LabelControl;
using ListBoxControl = DevExpress.XtraEditors.ListBoxControl;
using MemoEdit = DevExpress.XtraEditors.MemoEdit;
using PanelControl = DevExpress.XtraEditors.PanelControl;
using ProgressBarControl = DevExpress.XtraEditors.ProgressBarControl;
using SimpleButton = DevExpress.XtraEditors.SimpleButton;
using TextEdit = DevExpress.XtraEditors.TextEdit;

namespace Presentador.Test
{
    [TestClass]
    [DoNotParallelize]
    public class DesktopControlsTests
    {
        [STATestMethod]
        public void DialogoPermiteCorregirElIntervaloSinPerderElTextoNuevo()
        {
            var start = TimeSpan.FromSeconds(3);
            var end = TimeSpan.FromSeconds(4);
            Assert.IsTrue(TimedTextTrack.Empty.TryInsert(start, end, "Línea del análisis", null, out var track, out _));
            using var dialog = new InsertSubtitleDialog(track, (TimeSpan.FromSeconds(2), start), end)
            {
                Opacity = 0
            };
            dialog.Show();
            var text = FindControl<MemoEdit>(dialog, "subtitleText");
            var finish = FindControl<TextEdit>(dialog, "subtitleEnd");
            var button = FindControl<SimpleButton>(dialog, "confirmSubtitleInsertion");
            text.Text = "Frase omitida";
            finish.Text = "00:00:03,500";
            button.PerformClick();
            Assert.IsNull(dialog.Track);
            StringAssert.Contains(FindControl<LabelControl>(dialog, "subtitleTimeFeedback").Text, "línea existente");
            Assert.AreEqual("Frase omitida", text.Text);

            finish.Text = "00:00:03,000";
            button.PerformClick();
            Assert.AreEqual(DialogResult.OK, dialog.DialogResult);
            Assert.AreEqual("Frase omitida", dialog.Track.GetTextAt(TimeSpan.FromSeconds(2)));
            Assert.AreSame(track.Cues[0], dialog.Track.Cues[1]);
        }

        [STATestMethod]
        public void ElSkinActualizaLosColoresDeControlesNativos()
        {
            var look = DevExpress.LookAndFeel.UserLookAndFeel.Default;
            var original = (look.ActiveSkinName, look.ActiveSvgPaletteName);
            try
            {
                using var window = new Form();
                var list = new ListView { View = View.Details };
                list.Columns.Add("Pasaje");
                window.Controls.Add(list);
                look.SetSkinStyle("Office 2019 Colorful");
                WorkspaceStyle.UpdatePalette();
                WorkspaceStyle.ApplyFormColors(window, WorkspaceStyle.Warning);
                var light = list.BackColor;

                look.SetSkinStyle("Office 2019 Black");
                WorkspaceStyle.UpdatePalette();
                WorkspaceStyle.ApplyFormColors(window, WorkspaceStyle.Warning);
                Assert.AreNotEqual(light.ToArgb(), list.BackColor.ToArgb());
                Assert.AreEqual(WorkspaceStyle.Surface, list.BackColor);
                Assert.IsTrue(list.OwnerDraw);
            }
            finally
            {
                if (string.IsNullOrEmpty(original.ActiveSvgPaletteName))
                    look.SetSkinStyle(original.ActiveSkinName);
                else
                    look.SetSkinStyle(original.ActiveSkinName, original.ActiveSvgPaletteName);
                WorkspaceStyle.UpdatePalette();
            }
        }

        [STATestMethod]
        public void ElFondoDeSubtitulosSePrevisualizaYSeAplicaConSuPropioAjuste()
        {
            using var source = new Bitmap(120, 240);
            using (var graphics = Graphics.FromImage(source))
                graphics.Clear(Color.Red);
            var background = new ImageLayer(Color.Black) { Image = source, ImageFit = BackgroundImageFit.Fit };
            ImageLayer selected;
            using (var dialog = new SubtitleStyleDialog(CaptionStyle.Default, background, "Alabanza", "Una línea", @"C:\Fondos\rojo.png"))
            {
                var tabs = FindControl<XtraTabControl>(dialog, "captionOptionsTabs");
                tabs.SelectedTabPage = tabs.TabPages.Single(page => page.Text == "Fondo");
                Assert.IsNotNull(tabs.SelectedTabPage.ImageOptions.Image);
                var fit = FindControl<ComboBoxEdit>(dialog, "captionBackgroundFit");
                var effect = FindControl<ComboBoxEdit>(dialog, "captionBackgroundEffect");
                var preview = FindControl<DevExpress.XtraEditors.PictureEdit>(dialog, "captionStylePreview");
                Assert.AreEqual((int)BackgroundImageFit.Fit, fit.SelectedIndex);
                Assert.AreEqual(Color.Black.ToArgb(), ((Bitmap)preview.Image).GetPixel(20, 60).ToArgb());
                fit.SelectedIndex = (int)BackgroundImageFit.Fill;
                effect.SelectedIndex = (int)ProjectionBackgroundEffect.Grayscale;
                var shown = ((Bitmap)preview.Image).GetPixel(20, 60);
                Assert.IsGreaterThan(0, shown.R);
                Assert.AreEqual(shown.R, shown.G);
                Assert.AreEqual(shown.G, shown.B);
                selected = dialog.TakeBackground();
                Assert.AreEqual(@"C:\Fondos\rojo.png", dialog.BackgroundPath);
            }

            using var result = (Bitmap)selected.Image;
            Assert.AreEqual(Color.Red.ToArgb(), result.GetPixel(0, 0).ToArgb());
            Assert.AreEqual(BackgroundImageFit.Fill, selected.ImageFit);
            Assert.AreEqual(ProjectionBackgroundEffect.Grayscale, selected.Effect);
            Assert.AreEqual(BackgroundImageFit.Fit, background.ImageFit);
        }

        [STATestMethod]
        public void ConfiguracionCargaAmbosFormatosYElValorDelUsuario()
        {
            var settings = new Settings { PreferredSetlistExtension = SetlistWriter.JsonFileExtension };
            using var dialog = new SettingsDialogTestHost(settings);

            dialog.LoadControls();
            var format = FindControl<ComboBoxEdit>(dialog, "comboBoxSetlistFormat");
            CollectionAssert.AreEqual(new[] { "JSON (.json)", "XML (.pbpl)" }, format.Properties.Items.Cast<string>().ToArray());
            Assert.AreEqual("JSON (.json)", format.SelectedItem);
            Assert.AreEqual(DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor, format.Properties.TextEditStyle);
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
        [DataRow("es-ES")]
        [DataRow("en-US")]
        public void FormatoMaestroAjustaLosCamposAlReducirLaVentana(string cultureName)
        {
            var previousCulture = CultureInfo.CurrentUICulture;
            try
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
                var settings = new Settings { ProjectionUseMaster = true, SettingsLastTabIndex = 2 };
                using var dialog = new SettingsDialogTestHost(settings) { Opacity = 0 };
                dialog.Show();
                var tabs = FindControl<XtraTabControl>(dialog, "masterFormatTabs");
                var actions = FindControl<FlowLayoutPanel>(dialog, "settingsActions");
                var master = FindControl<CheckEdit>(dialog, "checkBoxUseMasterFormat");
                var preview = FindControl<SimpleButton>(dialog, "previewMasterFormat");
                var font = FindControl<Label>(dialog, "labelMainTextString");
                font.Text = "Nombre de familia tipográfica particularmente extenso, 72.5, Bold Italic";
                Assert.AreEqual(4, tabs.TabPages.Count);
                Assert.IsTrue(preview.Enabled);

                foreach (var size in new[] { dialog.MinimumSize, new Size(850, 680) })
                {
                    dialog.Size = size;
                    foreach (XtraTabPage page in tabs.TabPages)
                    {
                        tabs.SelectedTabPage = page;
                        dialog.PerformLayout();
                        var sectionRows = page.Controls.OfType<TableLayoutPanel>().Single();
                        Assert.IsTrue(sectionRows.Width <= page.ClientSize.Width, page.Name);
                        Assert.IsFalse(page.HorizontalScroll.Visible, page.Name);
                        if (size == dialog.MinimumSize && page.Name == "masterLayout")
                        {
                            Assert.IsTrue(page.VerticalScroll.Visible);
                            var last = FindControl<Control>(page, "numericUpDownVerticalFooterPadding");
                            page.ScrollControlIntoView(last);
                            Assert.IsTrue(page.VerticalScroll.Value > 0);
                        }
                        foreach (var group in sectionRows.Controls.OfType<GroupBox>())
                        {
                            var fields = group.Controls.OfType<TableLayoutPanel>().Single();
                            Assert.IsTrue(group.ClientRectangle.Contains(fields.Bounds), $"{group.Name} {group.ClientRectangle} {fields.Bounds}");
                            var cells = fields.Controls.Cast<Control>().ToArray();
                            foreach (var cell in cells)
                                Assert.IsTrue(fields.ClientRectangle.Contains(cell.Bounds), $"{group.Name}/{cell.Name}");
                            for (var i = 0; i < cells.Length; i++)
                            for (var j = i + 1; j < cells.Length; j++)
                                Assert.IsFalse(cells[i].Bounds.IntersectsWith(cells[j].Bounds), $"{cells[i].Name}/{cells[j].Name}");
                        }
                    }
                    AssertCommandBarFits(actions);
                    Assert.IsTrue(dialog.ClientRectangle.Contains(actions.Bounds));
                }

                master.Checked = false;
                Assert.IsFalse(preview.Enabled);
                Assert.IsFalse(font.Enabled);
            }
            finally
            {
                CultureInfo.CurrentUICulture = previousCulture;
            }
        }

        [STATestMethod]
        public void VistaPreviaDeFormatoMaestroUsaLosMargenesYElFondoConfigurados()
        {
            var settings = new Settings
            {
                ProjectionMasterHorizontalTextPadding = 65, ProjectionMasterVerticalTextPadding = 12,
                ProjectionBackColor = Color.Navy, ProjectionMasterFontColor = Color.White
            };
            using var dialog = new SettingsDialogTestHost(settings);
            var format = new SlideTextFormatting();
            new SettingsSlideTextFormattingMapper().Map(settings, ref format);
            Assert.AreEqual(65, format.Text.HorizontalPadding);
            Assert.AreEqual(12, format.Text.VerticalPadding);

            using var preview = dialog.CreateMasterFormatPreview();
            Assert.AreEqual(new Size(1280, 720), preview.Size);
            Assert.AreEqual(Color.Navy.ToArgb(), preview.GetPixel(0, 0).ToArgb());
            Assert.IsTrue(Enumerable.Range(0, preview.Height / 8).Any(y => Enumerable.Range(0, preview.Width / 8)
                .Any(x => preview.GetPixel(x * 8, y * 8).ToArgb() != Color.Navy.ToArgb())));
        }

        [STATestMethod]
        public void CerrarAjustesConLaXDescartaLaEdicion()
        {
            var directory = Directory.CreateTempSubdirectory("Presentador-ajustes-cerrar-");
            try
            {
                var settings = new Settings();
                var store = new SqliteUserSettingsStore(Path.Combine(directory.FullName, "configuracion.sqlite3"));
                SettingsUtil.UseSettingsStore(settings, store, directory.FullName, Path.Combine(directory.FullName, "user.config"));
                settings.ProjectionUseMaster = true;
                settings.Save();

                using var dialog = new SettingsDialogTestHost(settings) { Opacity = 0 };
                dialog.Show();
                FindControl<CheckEdit>(dialog, "checkBoxUseMasterFormat").Checked = false;
                Assert.IsFalse(settings.ProjectionUseMaster);
                dialog.Close();
                Assert.IsTrue(settings.ProjectionUseMaster);
            }
            finally
            {
                directory.Delete(recursive: true);
            }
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
                var bibleManager = new BibleManager(directory.FullName, new ZefaniaBibleFiles(Path.Combine(AppContext.BaseDirectory, "Biblias")));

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
                Assert.IsGreaterThan(0, ((GridView)FindControl<GridControl>(window, "songPartsGrid").MainView).DataRowCount);
                Assert.IsFalse(FindControl<SimpleButton>(window, "buttonSaveSetList").Enabled);
                Assert.AreEqual("Abrir", FindControl<SimpleButton>(window, "buttonOpenSetList").Text);
                var addToSetlist = FindControl<SimpleButton>(window, "buttonSetListAdd");
                Assert.AreEqual("Añadir a la lista", addToSetlist.Text);
                Assert.IsNotNull(addToSetlist.ImageOptions.Image);
                Assert.AreSame(FindControl<GridControl>(window, "listViewSongs").Parent, addToSetlist.Parent);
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
                var ribbon = FindControl<RibbonControl>(window, "presenterRibbon");
                var statusBar = FindControl<PanelControl>(window, "systemStatusBar");
                Assert.AreEqual(DockStyle.Bottom, statusBar.Dock);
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
                var textTabs = FindControl<XtraTabControl>(window, "tabControlTextLayer");
                var songTab = textTabs.SelectedTabPage;
                foreach (var size in new[] { window.MinimumSize, new Size(1280, 720), new Size(1920, 1080) })
                {
                    window.Size = size;
                    window.PerformLayout();
                    Assert.AreEqual(workspaceFrame.ClientSize.Width - workspaceFrame.Padding.Right, workspace.Right);
                    Assert.AreEqual(ribbon.Bottom, workspaceFrame.Top);
                    Assert.AreEqual(workspaceFrame.Bottom, statusBar.Top);
                    Assert.AreEqual(window.ClientSize.Height, statusBar.Bottom);
                    Assert.AreEqual(songDetails.Height, songLibrary.Height);
                    Assert.IsLessThanOrEqualTo(songDetails.Left, songLibrary.Right);
                    Assert.IsGreaterThan(0, setlist.Height);
                    AssertCommandBarFits(fileActions);
                    AssertCommandBarFits(actions);
                    textTabs.SelectedTabPage = (XtraTabPage)videoActions.Parent;
                    AssertCommandBarFits(videoActions);
                    textTabs.SelectedTabPage = (XtraTabPage)liveTextActions.Parent;
                    AssertCommandBarFits(liveTextActions);
                    textTabs.SelectedTabPage = songTab;
                }

                Assert.IsTrue(textTabs.TabPages.Cast<XtraTabPage>().Any(page => page.Text == "Biblia"));
                var history = FindControl<ListBoxControl>(window, "listViewSongHistory");
                Assert.AreEqual(DockStyle.Fill, history.Dock);
                var projectVerse = FindControl<DevExpress.XtraEditors.CheckEdit>(window, "checkBoxBibleAutoShowVerse");
                Assert.AreEqual("biblePassageActions", projectVerse.Parent.Name);
                Assert.IsEmpty(window.Controls.Find("checkBoxBibleShowVerseFromListDirectly", true));
                var structure = FindControl<SimpleButton>(window, "buttonSongViewModeStructure");
                var sequence = FindControl<SimpleButton>(window, "buttonSongViewModeSequence");
                Assert.AreEqual(structure.Top, sequence.Top);
                Assert.IsTrue(structure.Right <= sequence.Left);
                var passage = FindControl<DevExpress.XtraEditors.MemoEdit>(window, "biblePassagePreview");
                Assert.IsTrue(passage.Properties.ReadOnly);
                var editions = FindControl<ImageComboBoxEdit>(window, "comboBoxBible");
                bibleManager.LoadBibleInfo();
                var edition = bibleManager.BibleList.Single(pair => pair.Key == ZefaniaBibleFiles.DefaultEditionId);
                editions.Properties.Items.Add(new DevExpress.XtraEditors.Controls.ImageComboBoxItem(edition.Value.ToString(), edition));
                _ = FindControl<GridControl>(window, "listViewBibleVerses").Handle;
                editions.EditValue = edition;
                var searchBible = FindControl<SearchTextBox>(window, "searchTextBoxBible");
                searchBible.KeyStrokeDelay = 0;
                searchBible.Text = "Juan 3:16-18";
                var bible = edition.Value.Bible;
                var verses = bibleManager.SearchPassage(bible, searchBible.Text).Passage;
                var expected = new Presentador.Model.Bible.BibleVerseSelection(verses.Verse, verses.EndVerse);
                Assert.AreEqual(expected.Text, passage.Text);
                var search = FindControl<SearchTextBox>(window, "songSearchTextBox");
                Assert.IsNotNull(search.OptionsMenu);
                Assert.AreEqual(string.Empty, search.Text);
                var songs = (GridView)FindControl<GridControl>(window, "listViewSongs").MainView;
                search.KeyStrokeDelay = 0;
                search.Text = "Título que no está en la biblioteca";
                Assert.AreEqual(0, songs.DataRowCount);
                search.Text = string.Empty;
                Assert.AreEqual(1, songs.DataRowCount);
                var project = ribbon.Items["toolStripButtonProjectionOn"];
                Assert.IsNotNull(project.ImageOptions.Image);
                var blackout = ribbon.Items["toolStripButtonBlackout"];
                Assert.AreNotSame(project.ImageOptions.Image, blackout.ImageOptions.Image);
                Assert.AreEqual(Keys.F8, project.ItemShortcut.Key);
                Assert.AreEqual(Keys.F7, blackout.ItemShortcut.Key);
                Assert.AreEqual(Keys.F6, ribbon.Items["toolStripButtonProjectionOff"].ItemShortcut.Key);
                Assert.AreEqual(Keys.F3, ribbon.Items["toolStripButton5"].ItemShortcut.Key);
                Assert.AreEqual(Keys.F4, ribbon.Items["toolStripButton1"].ItemShortcut.Key);
                Assert.AreEqual(Keys.Control | Keys.O, ribbon.Items["openSetlist"].ItemShortcut.Key);
                Assert.IsFalse(ribbon.Items["saveSetlist"].Enabled);
                Assert.IsNotNull(window.Icon);
                Assert.AreEqual("Proyectar", project.Caption);
                Assert.IsInstanceOfType<SkinDropDownButtonItem>(ribbon.Items["skinSelector"]);
                Assert.IsInstanceOfType<SkinPaletteDropDownButtonItem>(ribbon.Items["skinPaletteSelector"]);
                Assert.IsFalse(ribbon.Items["playTimedAudio"].Enabled);
                Assert.IsFalse(ribbon.Items["projectTimedCaptions"].Enabled);
                Assert.IsFalse(ribbon.Items["stopCountdown"].Enabled);
                Assert.IsNotNull(ribbon.Items["projectionTransitionMenuWipe"].ImageOptions.Image);
                Assert.IsNotNull(ribbon.Items["projectionBackgroundEffectMenuGrayscale"].ImageOptions.Image);
                foreach (var name in new[] { "newSetlist", "openSetlist", "saveSetlist", "saveSetlistAs", "toolStripMenuItemSongStatistics", "infoToolStripMenuItem" })
                    Assert.IsNotNull(ribbon.Items[name].ImageOptions.Image, name);
                var timedTextPage = textTabs.TabPages.Single(page => page.Name == "timedTextPage");
                textTabs.SelectedTabPage = timedTextPage;
                Assert.AreEqual("Multimedia", ribbon.SelectedPage.Text);
                CollectionAssert.AreEqual(new[] { "Audio", "Subtítulos", "Análisis de audio", "Cuenta regresiva" },
                    ribbon.SelectedPage.Groups.Cast<RibbonPageGroup>().Select(group => group.Text).ToArray());
                Assert.AreSame(ribbon.Items["openTimedAudio"], ribbon.SelectedPage.Groups[0].ItemLinks[0].Item);
                Assert.AreSame(ribbon.Items["projectTimedCaptions"], ribbon.SelectedPage.Groups[1].ItemLinks[0].Item);
                Assert.IsEmpty(timedTextPage.Controls.Find("mediaActions", true));
                Assert.IsEmpty(timedTextPage.Controls.Find("mediaFileActions", true));
                Assert.IsFalse(FindControl<SimpleButton>(timedTextPage, "correctCaptionCue").Enabled);
                ribbon.Items["liedSuchenToolStripMenuItem"].PerformClick();
                Assert.AreSame(songTab, textTabs.SelectedTabPage);
                Assert.IsEmpty(window.Controls.Find("operatorHeader", true));
                Assert.IsEmpty(window.Controls.Find("menuStrip1", true));
                Assert.IsEmpty(window.Controls.Find("toolStrip1", true));
                var status = FindControl<LabelControl>(statusBar, "projectionStatus");
                Assert.AreEqual("Proyección oculta", status.AccessibleName);
                Assert.IsTrue(status.Appearance.BackColor.IsEmpty);
                Assert.IsNotNull(ribbon.Items["musicianView"]);
                Assert.IsNotNull(ribbon.Items["downloadOnlineBible"]);
                Assert.IsNotNull(ribbon.Items["sermonDirectory"]);
                Assert.IsNotNull(ribbon.Items["subtitleDirectory"]);
                Assert.IsFalse(FindControl<ProgressBarControl>(statusBar, "systemTaskProgress").Visible);
                Assert.IsNotNull(ribbon.Items["analyzeAudioFolder"]);
                Assert.IsNotNull(ribbon.Items["subtitleStyle"]);
                Assert.IsEmpty(textTabs.Controls.Find("captionHorizontal", true));
            }
            finally
            {
                directory.Delete(recursive: true);
            }
        }

        [STATestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void MinimizarFondosAmpliaElPrimerPlanoYPermiteRestaurarlos(bool showBackgroundOnLoad)
        {
            var settings = Settings.Default;
            var previousForeground = settings.MainWindowForegroundSectionShown;
            var previousBackground = settings.MainWindowBackgroundSectionShown;
            var directory = Directory.CreateTempSubdirectory("Presentador-paneles-");
            try
            {
                settings.MainWindowForegroundSectionShown = true;
                settings.MainWindowBackgroundSectionShown = showBackgroundOnLoad;
                var files = new SongFiles();
                using var window = new MainWindow(new SongManager(directory.FullName, files),
                    new ImageManager(directory.FullName, directory.FullName),
                    new BibleManager(directory.FullName, new ZefaniaBibleFiles()), files, new FileSetlistStore(), null)
                { Opacity = 0, ShowInTaskbar = false };
                window.Show();

                var workspace = FindControl<SplitContainer>(window, "splitContainerLayerContent");
                var foreground = FindControl<CustomGroupBox>(window, "customGroupBox2");
                var minimize = FindControl<SimpleButton>(window, "minimizeBackgroundPanel");
                var restore = FindControl<SimpleButton>(window, "restoreBackgroundPanel");
                var imageQueue = FindControl<ListView>(window, "listViewImageQueue");
                var backgroundCommand = (BarCheckItem)window.Ribbon.Items["hintergrundToolStripMenuItem"];
                var queuedImage = imageQueue.Items.Add("Fondo en espera");

                Assert.AreEqual(!showBackgroundOnLoad, workspace.Panel2Collapsed);
                Assert.AreEqual(showBackgroundOnLoad, backgroundCommand.Checked);
                Assert.AreEqual(!showBackgroundOnLoad, restore.Visible);
                if (!showBackgroundOnLoad)
                    restore.PerformClick();

                var splitPosition = workspace.SplitterDistance;
                var foregroundHeight = foreground.Height;
                Assert.IsTrue(minimize.Visible);
                Assert.IsTrue(minimize.Parent.ClientRectangle.Contains(minimize.Bounds));
                minimize.PerformClick();

                Assert.IsTrue(workspace.Panel2Collapsed);
                Assert.AreEqual(workspace.ClientSize.Height, foreground.Height);
                Assert.IsGreaterThan(foregroundHeight, foreground.Height);
                Assert.IsFalse(backgroundCommand.Checked);
                Assert.IsTrue(restore.Visible);
                Assert.IsTrue(restore.Parent.ClientRectangle.Contains(restore.Bounds));
                restore.PerformClick();

                Assert.IsFalse(workspace.Panel2Collapsed);
                Assert.AreEqual(splitPosition, workspace.SplitterDistance);
                Assert.AreEqual(foregroundHeight, foreground.Height);
                Assert.IsTrue(backgroundCommand.Checked);
                Assert.IsFalse(restore.Visible);
                Assert.AreSame(queuedImage, imageQueue.Items[0]);

                backgroundCommand.PerformClick();
                Assert.IsTrue(workspace.Panel2Collapsed);
                Assert.IsTrue(restore.Visible);
            }
            finally
            {
                settings.MainWindowForegroundSectionShown = previousForeground;
                settings.MainWindowBackgroundSectionShown = previousBackground;
                directory.Delete(recursive: true);
            }
        }

        [STATestMethod]
        public void FavoritasFiltraPorArchivoAunqueDosCancionesSeLlamenIgual()
        {
            var directory = Directory.CreateTempSubdirectory("Presentador-favoritas-");
            var previous = Settings.Default.SongFavorites;
            SettingsSavingEventHandler skipWritingTestProfile = (_, args) => args.Cancel = true;
            Settings.Default.SettingsSaving += skipWritingTestProfile;
            try
            {
                var path = Path.Combine(directory.FullName, "Principal.ppl");
                File.Copy(SampleSong, path);
                File.Copy(SampleSong, Path.Combine(directory.FullName, "Alternativa.ppl"));
                Settings.Default.SongFavorites = [];

                var files = new SongFiles();
                var manager = new SongManager(directory.FullName, files);
                manager.Reload();
                using var window = new MainWindow(manager, new ImageManager(directory.FullName, directory.FullName),
                    new BibleManager(directory.FullName, new ZefaniaBibleFiles()), files, new FileSetlistStore(), null)
                { Opacity = 0, ShowInTaskbar = false };
                window.Show();

                var grid = (GridView)FindControl<GridControl>(window, "listViewSongs").MainView;
                var favorite = FindControl<CheckButton>(window, "toggleSongFavorite");
                var filter = FindControl<CheckEdit>(window, "onlyFavoriteSongs");
                Assert.AreEqual(2, grid.DataRowCount);
                grid.FocusedRowHandle = Array.IndexOf(manager.SongList.Keys.ToArray(), path);
                Assert.AreEqual(path, manager.CurrentSong.Filename);
                favorite.PerformClick();
                Assert.IsTrue(favorite.Checked);
                CollectionAssert.AreEqual(new[] { path }, Settings.Default.SongFavorites);

                filter.Checked = true;
                Assert.AreEqual(1, grid.DataRowCount);
                Assert.AreEqual(path, manager.CurrentSong.Filename);
                favorite.PerformClick();
                Assert.IsEmpty(Settings.Default.SongFavorites);
                Assert.AreEqual(0, grid.DataRowCount);
                Assert.IsFalse(favorite.Enabled);

                filter.Checked = false;
                Assert.AreEqual(2, grid.DataRowCount);
            }
            finally
            {
                Settings.Default.SettingsSaving -= skipWritingTestProfile;
                Settings.Default.SongFavorites = previous;
                directory.Delete(recursive: true);
            }
        }

        [STATestMethod]
        public void TecladoAplicaLaBusquedaPendienteYPreparaLaPrimeraEstrofa()
        {
            var directory = Directory.CreateTempSubdirectory("Presentador-teclado-");
            try
            {
                foreach (var filename in new[] { "Firmes y adelante.xml", "Santo, santo, santo.xml" })
                    File.Copy(Path.Combine(AppContext.BaseDirectory, "Himnos", filename), Path.Combine(directory.FullName, filename));
                var files = new SongFiles();
                var manager = new SongManager(directory.FullName, files);
                manager.Reload();
                using var projection = ProjectionManager.Instance;
                using var window = new MainWindow(manager, new ImageManager(directory.FullName, directory.FullName),
                    new BibleManager(directory.FullName, new ZefaniaBibleFiles()), files, new FileSetlistStore(), null)
                { Opacity = 0, ShowInTaskbar = false };
                window.Show();

                var search = FindControl<SearchTextBox>(window, "songSearchTextBox");
                var results = FindControl<GridControl>(window, "listViewSongs");
                var slides = (GridView)FindControl<GridControl>(window, "songPartsGrid").MainView;
                search.KeyStrokeDelay = 5000;
                search.Text = "adelánte firmes";
                var searchView = (GridView)results.MainView;
                Assert.AreEqual(2, searchView.DataRowCount);

                var keyDown = typeof(Control).GetMethod("OnKeyDown", BindingFlags.Instance | BindingFlags.NonPublic);
                var down = new KeyEventArgs(Keys.Down);
                keyDown.Invoke(search, [down]);
                Assert.IsTrue(down.Handled);
                Assert.AreEqual(1, searchView.DataRowCount);
                Assert.AreEqual("Firmes y adelante", manager.CurrentSong.Song.Title);

                var enter = new KeyEventArgs(Keys.Enter);
                keyDown.Invoke(results, [enter]);
                Assert.IsTrue(enter.Handled);
                Assert.AreEqual(0, slides.FocusedRowHandle);
                Assert.IsFalse(projection.IsShowingSong);

                keyDown.Invoke(slides.GridControl, [new KeyEventArgs(Keys.Enter)]);
                Assert.IsTrue(projection.IsShowingSong);
            }
            finally
            {
                directory.Delete(recursive: true);
            }
        }

        [STATestMethod]
        public void EditorDeMetadatosGuardaDesdeLaCuadriculaDevExpress()
        {
            var directory = Directory.CreateTempSubdirectory("Presentador-metadatos-");
            try
            {
                var path = Path.Combine(directory.FullName, "Canción.ppl");
                File.Copy(SampleSong, path);
                var files = new SongFiles();
                var manager = new SongManager(directory.FullName, files);
                manager.Reload();
                using var dialog = new SongMetadataEditor(manager) { Opacity = 0, ShowInTaskbar = false };
                dialog.Show();
                var grid = FindControl<GridControl>(dialog, "songMetadata");
                var view = (GridView)grid.MainView;
                Assert.AreEqual(1, view.DataRowCount);
                view.FocusedRowHandle = 0;
                view.FocusedColumn = view.Columns["ColumnSongName"];
                grid.Focus();
                view.ShowEditor();
                Assert.IsNotNull(view.ActiveEditor);
                view.ActiveEditor.EditValue = "Título desde la cuadrícula";
                Assert.IsTrue(view.PostEditor());
                Assert.AreEqual("Título desde la cuadrícula", files.Resolve(path).Load(path).Title);
            }
            finally
            {
                directory.Delete(recursive: true);
            }
        }

        [STATestMethod]
        public void PantallaDeCargaUsaElBannerHosannaProYElIndicadorDevExpress()
        {
            using var loading = new LoadingScreen();
            var picture = FindControl<DevExpress.XtraEditors.PictureEdit>(loading, "logoPicture");
            Assert.AreEqual(Resources.StartupBanner.Size, picture.Image.Size);
            Assert.AreEqual(new Size(1280, 720), picture.Image.Size);
            Assert.IsNotNull(FindControl<DevExpress.XtraEditors.MarqueeProgressBarControl>(loading, "startupProgress"));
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
            Assert.IsNotNull(FindControl<SimpleButton>(child, "buttonDuplicateSlide").ImageOptions.Image);
            Assert.AreEqual(child.Song.Parts.Count, parts.Nodes.Count);
            Assert.IsGreaterThan(0, parts.Nodes.Count);
            Assert.IsGreaterThan(0, parts.Nodes[0].Nodes.Count);

            parts.SelectedNode = parts.Nodes[0].Nodes[0];
            var lyrics = FindControl<MemoEdit>(child, "textBoxSongText");
            Assert.AreEqual(child.Song.Parts[0].Slides[0].Text, lyrics.Text);

            var toolbar = editor.Controls.OfType<ToolStrip>().Single(strip => strip.Items.ContainsKey("newToolStripButton"));
            Assert.AreEqual(ToolStripTextDirection.Horizontal, toolbar.Items["newToolStripButton"].TextDirection);
            Assert.IsGreaterThan(FindControl<Label>(child, "labelCopyright").Right,
                FindControl<TextEdit>(child, "textBoxCopyright").Left);
            Assert.IsGreaterThan(FindControl<Label>(child, "labelRightsManagement").Right,
                FindControl<TextEdit>(child, "textBoxRightsManagement").Left);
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
                FindControl<TextEdit>(song, "textBoxSongTitle").Text = "Canción guardada desde el editor";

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
            using var dialog = new SongLibraryMaintenanceDialog(directory, () => new SongLibraryReview(1, 1,
                [new SongLibraryIssue(SongLibraryIssueType.Unreadable, Path.Combine(directory, "ilegible.ppl"), null),
                 new SongLibraryIssue(SongLibraryIssueType.DuplicateTitle, songPath, "Duplicada")]), () => { })
            {
                Opacity = 0
            };
            dialog.Show();
            var view = (GridView)FindControl<GridControl>(dialog, "maintenanceIssues").MainView;
            var edit = FindControl<SimpleButton>(dialog, "editIssueSong");
            view.FocusedRowHandle = 0;
            Assert.IsFalse(edit.Enabled);
            Assert.IsTrue(view.OptionsView.ShowAutoFilterRow);
            view.FocusedRowHandle = GridControl.AutoFilterRowHandle;
            view.FocusedColumn = view.VisibleColumns[1];
            view.ShowEditor();
            Assert.IsNotNull(view.ActiveEditor);
            view.HideEditor();
            view.SetAutoFilterValue(view.VisibleColumns[1], "Duplicada", DevExpress.XtraGrid.Columns.AutoFilterCondition.Contains);
            Assert.AreEqual(1, view.DataRowCount);
            var row = view.GetVisibleRowHandle(0);
            Assert.AreEqual("Título duplicado", view.GetRowCellValue(row, view.VisibleColumns[0]));
            Assert.AreEqual("Duplicada", view.GetRowCellValue(row, view.VisibleColumns[1]));
            Assert.AreEqual(Path.GetFileName(songPath), view.GetRowCellValue(row, view.VisibleColumns[2]));
            StringAssert.Contains(FindControl<Label>(dialog, "maintenanceSummary").Text, "1 canción cargada");
            view.FocusedRowHandle = row;
            edit.PerformClick();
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

        [TestMethod]
        public void CreaLaCarpetaDeDatosDeHosannaProYTodosSusDirectoriosEnElPrimerInicio()
        {
            var documents = Directory.CreateTempSubdirectory("HosannaPro-datos-");
            try
            {
                var settings = new Settings { DataDirectory = string.Empty };
                Assert.IsTrue(SettingsUtil.InitializeDataDirectory(settings, documents.FullName));
                Assert.AreEqual(Path.Combine(documents.FullName, "HosannaPro"), settings.DataDirectory);
                CollectionAssert.AreEquivalent(new[] { "Songs", "Backgrounds", "Bibles", "Setlists", "Sermons", "Subtitles" },
                    Directory.GetDirectories(settings.DataDirectory).Select(Path.GetFileName).ToArray());
                Assert.IsTrue(Directory.Exists(Path.Combine(settings.DataDirectory, "Backgrounds", "[Thumbnails]")));
                Assert.IsFalse(SettingsUtil.InitializeDataDirectory(settings, documents.FullName));
            }
            finally
            {
                documents.Delete(recursive: true);
            }
        }

        [TestMethod]
        public void MigraMediosSinSobrescribirLosArchivosDeHosannaPro()
        {
            var documents = Directory.CreateTempSubdirectory("HosannaPro-migracion-");
            try
            {
                var data = documents.CreateSubdirectory("HosannaPro");
                File.WriteAllText(Path.Combine(data.CreateSubdirectory("Songs").FullName, "Canción.ppl"), "Letra");
                File.WriteAllText(Path.Combine(data.CreateSubdirectory("Sermones").FullName, "Audio.mp3"), "Audio");
                var oldSubtitles = data.CreateSubdirectory("Subtítulos");
                File.WriteAllText(Path.Combine(oldSubtitles.FullName, "Compartido.srt"), "Anterior");
                File.WriteAllText(Path.Combine(oldSubtitles.FullName, "Único.srt"), "Único");
                var currentSubtitles = data.CreateSubdirectory("Subtitles").FullName;
                File.WriteAllText(Path.Combine(currentSubtitles, "Compartido.srt"), "Actual");
                var settings = new Settings { DataDirectory = string.Empty };

                Assert.IsTrue(SettingsUtil.InitializeDataDirectory(settings, documents.FullName));
                Assert.AreEqual("Letra", File.ReadAllText(Path.Combine(settings.DataDirectory, "Songs", "Canción.ppl")));
                Assert.AreEqual("Audio", File.ReadAllText(Path.Combine(settings.DataDirectory, "Sermons", "Audio.mp3")));
                Assert.AreEqual("Actual", File.ReadAllText(Path.Combine(currentSubtitles, "Compartido.srt")));
                Assert.AreEqual("Único", File.ReadAllText(Path.Combine(currentSubtitles, "Único.srt")));
                Assert.AreEqual("Anterior", File.ReadAllText(Path.Combine(data.FullName, "Subtitles-backup", "Compartido.srt")));
                Assert.IsFalse(Directory.Exists(Path.Combine(settings.DataDirectory, "Subtítulos")));
                File.Delete(Path.Combine(currentSubtitles, "Único.srt"));

                Assert.IsFalse(SettingsUtil.InitializeDataDirectory(settings, documents.FullName));
                Assert.IsFalse(File.Exists(Path.Combine(currentSubtitles, "Único.srt")));
            }
            finally
            {
                documents.Delete(recursive: true);
            }
        }

        [TestMethod]
        public void MantieneLaCarpetaPersonalizadaYNormalizaSusSubdirectorios()
        {
            var documents = Directory.CreateTempSubdirectory("HosannaPro-personalizado-");
            try
            {
                var custom = documents.CreateSubdirectory("Mi biblioteca");
                var legacy = custom.CreateSubdirectory("Sermones");
                File.WriteAllText(Path.Combine(legacy.FullName, "Reunión.m4a"), "Audio");
                var settings = new Settings { DataDirectory = custom.FullName };

                Assert.IsFalse(SettingsUtil.InitializeDataDirectory(settings, documents.FullName));
                Assert.AreEqual(custom.FullName, settings.DataDirectory);
                Assert.IsTrue(File.Exists(Path.Combine(custom.FullName, "Sermons", "Reunión.m4a")));
                Assert.IsTrue(Directory.Exists(Path.Combine(custom.FullName, "Subtitles")));
                Assert.IsFalse(Directory.Exists(Path.Combine(documents.FullName, "HosannaPro")));
            }
            finally
            {
                documents.Delete(recursive: true);
            }
        }

        private static string SampleSong =>
            Path.Combine(AppContext.BaseDirectory, "Resources", "powerpraise", "Näher, mein Gott zu Dir.ppl");

        private static T FindControl<T>(Control root, string name) where T : Control =>
            root.Controls.Find(name, searchAllChildren: true).OfType<T>().Single();

        private static void AssertCommandBarFits(FlowLayoutPanel bar)
        {
            bar.PerformLayout();
            foreach (Control button in bar.Controls)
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
