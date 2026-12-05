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
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using Presentador.Controls;
using Presentador.Editor;
using Presentador.Forms;
using Presentador.Importer;
using Presentador.Manager;
using Presentador.Model;
using Presentador.Model.Bible;
using Presentador.Model.Song;
using Presentador.Persistence;
using Presentador.Persistence.ZefaniaXML;
using Presentador.Projection;
using Presentador.Properties;
using Presentador.Setlists;
using Presentador.Util;
using Timer = System.Windows.Forms.Timer;

namespace Presentador
{
    /// <summary>
    /// The main window class provides the central
    /// gui of this software, including the songlist,
    /// setlist, imagelist and the diashow interface.
    /// </summary>
    public partial class MainWindow : RibbonForm
    {

        private static Serilog.ILogger log => Serilog.Log.ForContext(typeof(MainWindow));

        private Timer _diaTimer;
        private List<String> _imageSearchResults;

        private bool _linkLayers = true;
        private MusicianView _musicianView;
        private string _musicianSection;
        private string _musicianLyrics;

        private SongEditor _songEditor;

        private readonly ISongFiles _songFiles;
        private readonly ISetlistStore _setlistStore;
        private readonly IUserSettingsStore _settingsStore;
        private readonly SetlistSession _setlist;

        private readonly string _originalFormTitle;

        private readonly SongManager _songManager;

        private readonly ImageManager _imgManager;

        private readonly BibleManager _bibleManager;
        private readonly bool _prepareLibrariesOnStartup;

        public MainWindow(SongManager songManager, ImageManager imgManager, BibleManager bibleManager,
            ISongFiles songFiles, ISetlistStore setlistStore, string setlistFile, IUserSettingsStore settingsStore = null,
            bool prepareLibrariesOnStartup = false)
        {
            _songManager = songManager;
            _imgManager = imgManager;
            _bibleManager = bibleManager;

            _songFiles = songFiles;
            _setlistStore = setlistStore;
            _settingsStore = settingsStore;
            _setlist = new SetlistSession(setlistStore);
            _prepareLibrariesOnStartup = prepareLibrariesOnStartup;
            if (prepareLibrariesOnStartup)
                _startupStatus = LoadingSongsStatus;

            InitializeComponent();
            SuspendLayout();
            _originalFormTitle = Text;
            InitializeAppearance();
            ConfigureMaintenanceMenu();
            InitializeRibbon();
            RefreshSetlist();

            Size = Settings.Default.MainWindowSize;

            // Load setlist file if specified
            LoadSetListIfExists(setlistFile);

            songDetailElement.ImageManager = imgManager;
            WorkspaceStyle.ApplyInitialFormColors(this);
            ResumeLayout(performLayout: true);
        }

        /// <summary>
        /// Initializes some basic form stuff
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void Form1_Load(object sender, EventArgs e)
        {
            WindowState = Settings.Default.ViewerWindowState;
            //Text += " " + Assembly.GetExecutingAssembly().GetName().Version;

            if (Settings.Default.LayerContentSplitterPosition > 0)
            {
                var split = splitContainerLayerContent;
                var length = split.Orientation == Orientation.Horizontal ? split.ClientSize.Height : split.ClientSize.Width;
                var max = length - split.Panel2MinSize - split.SplitterWidth;
                if (max >= split.Panel1MinSize)
                    split.SplitterDistance = Math.Clamp(Settings.Default.LayerContentSplitterPosition, split.Panel1MinSize, max);
            }
            SetWorkspacePanels(Settings.Default.MainWindowForegroundSectionShown, Settings.Default.MainWindowBackgroundSectionShown);

            tabControl1.SelectedTabPage = tabPage3;
            if (!_prepareLibrariesOnStartup)
                LoadSongList();

            trackBarFadeTime.Value = Settings.Default.ProjectionFadeTime / 500;
            labelFadeTime.Text = (trackBarFadeTime.Value * 0.5) + @" s";

            trackBarFadeTimeLayer1.Value = Settings.Default.ProjectionFadeTimeLayer1 / 500;
            labelFadeTimeLayer1.Text = (trackBarFadeTimeLayer1.Value * 0.5) + @" s";

            _linkLayers = Settings.Default.LinkLayers;
            SetLinkLayerUi();

            if (Settings.Default.SongSearchMode == SongSearchMode.Title)
            {
                titelToolStripMenuItem.Checked = true;
                titelUndTextToolStripMenuItem.Checked = false;
            }
            else
            {
                titelToolStripMenuItem.Checked = false;
                titelUndTextToolStripMenuItem.Checked = true;
            }


            UpdatePresenterSongViewModeButtons(Settings.Default.PresenterSongViewMode);

            checkBoxBibleAutoShowVerse.Checked = Settings.Default.AutoShowBibleVerse;

            comboBoxWebVideoService.Properties.Items.Clear();
            comboBoxWebVideoService.Properties.Items.AddRange(Enum.GetValues<WebVideoService>().Cast<object>().ToArray());
            comboBoxWebVideoService.SelectedIndex = 0;

            toolStripButtonChromaKeying.Checked = Settings.Default.ChromaKeyingEnabled;
        }

        #region SongEditor

        private SongEditor GetSongEditor()
        {
            if (_songEditor == null || _songEditor.IsDisposed)
            {
                _songEditor = CreateSongEditorInstance();
            }
            return _songEditor;
        }

        private SongEditor CreateSongEditorInstance()
        {
            var se = new SongEditor(Settings.Default, _imgManager, _songFiles, null);
            se.SongSaved += SongEditorWndOnSongSaved;
            se.DataDirChanged += se_DataDirChanged;
            return se;
        }

        private void SongEditorWndOnSongSaved(object sender, SongSavedEventArgs songSavedEventArgs)
        {
            UpdateSongListItem(songSavedEventArgs.FileName);
        }

        private void UpdateSongListItem(string filename)
        {
            var relativePath = Path.GetRelativePath(_songManager.SongDirPath, filename);
            if (Path.IsPathRooted(relativePath) || relativePath == ".." ||
                relativePath.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                return;

            var item = _songManager.GetSongItemByPath(filename);
            if (item != null)
            {
                _songManager.ReloadSongItem(item);
                if (_songManager.CurrentSong == item)
                {
                    ShowCurrentSongDetails();
                }
            }
            else
            {
                _songManager.Reload();
            }
            SearchSongs(songSearchTextBox.Text);
            RelinkSetlistSongs();
        }

        void se_DataDirChanged(object sender, EventArgs e)
        {
            UpdateDataDir();
        }

        private void ShowAndFocusSongEditor()
        {
            var se = GetSongEditor();
            se.Show();
            se.Focus();
        }

        private void ShowAndBringSongEditorToFront()
        {
            var se = GetSongEditor();
            se.Show();
            se.BringToFront();
        }

        private void OpenSongInSongEditor(Song song)
        {
            ShowAndBringSongEditorToFront();
            var se = GetSongEditor();
            se.OpenNewSongObject(song);
        }

        #endregion

        void Instance_ProjectionChanged(object sender, ProjectionManager.ProjectionChangedEventArgs e)
        {
            var previous = pictureBoxbeamerPreview.Image;
            pictureBoxbeamerPreview.Image = e.Image;
            previous?.Dispose();
        }

        private void beendenToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void infoToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using var ab = new AboutDialog();
            ab.ShowDialog(this);
        }

        private void songSearchBox_TextChanged(object sender, EventArgs e)
        {
            SearchSongs(songSearchTextBox.Text);
        }

        /**
         * Load Songs
         */

        private void LoadSongList()
        {
            SearchSongs(null);
        }

        private GridView _songLibraryView;
        private CheckEdit _onlyFavoriteSongs;
        private CheckButton _toggleSongFavorite;
        private bool _searchingLibrary;
        private bool _updatingSongHistory;
        private LibrarySongRow _librarySelection;

        private sealed record LibrarySongRow(string Key, string Title)
        {
            public override string ToString() => Title;
        }

        private void SearchSongs(string needle)
        {
            var songs = string.IsNullOrEmpty(needle) ? _songManager.SongList : _songManager.GetSearchResults(needle, Settings.Default.SongSearchMode);
            var favorites = _onlyFavoriteSongs.Checked ? new HashSet<string>(Settings.Default.SongFavorites ?? [], StringComparer.OrdinalIgnoreCase) : null;
            var rows = songs.Where(song => favorites == null || favorites.Contains(song.Key))
                .Select(song => new LibrarySongRow(song.Key, song.Value.Song.Title)).ToList();
            var selectedIndex = rows.Count == 1 ? 0 : rows.FindIndex(row => row.Key == _librarySelection?.Key);
            _searchingLibrary = true;
            try
            {
                listViewSongs.DataSource = rows;
                _songLibraryView.FocusedRowHandle = selectedIndex >= 0 ? _songLibraryView.GetRowHandle(selectedIndex)
                    : DevExpress.XtraGrid.GridControl.InvalidRowHandle;
            }
            finally
            {
                _searchingLibrary = false;
            }
            _librarySelection = selectedIndex >= 0 ? rows[selectedIndex] : null;
            ShowSelectedLibrarySong();
            _emptySongList.Text = _startupStatus == LoadingSongsStatus && rows.Count == 0
                ? LoadingSongsStatus
                : _onlyFavoriteSongs.Checked
                    ? "No hay favoritas que coincidan. Puedes desactivar el filtro."
                    : string.IsNullOrWhiteSpace(needle)
                        ? "Tu biblioteca está vacía. Usa «Importar» para añadir canciones."
                        : "No hay resultados. Prueba con otras palabras.";
            _emptySongList.Visible = rows.Count == 0;
        }

        private void SongSearchKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyData is not (Keys.Down or Keys.Enter))
                return;

            songSearchTextBox.SubmitPendingQuery();
            if (_songLibraryView.DataRowCount > 0)
            {
                if (_songLibraryView.GetFocusedRow() is not LibrarySongRow)
                    _songLibraryView.FocusedRowHandle = _songLibraryView.GetVisibleRowHandle(0);

                listViewSongs.Focus();
            }
            e.Handled = e.SuppressKeyPress = true;
        }

        private void SongResultsKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyData != Keys.Enter || _songLibraryView.GetFocusedRow() is not LibrarySongRow row)
                return;

            SelectLibraryRow(row);
            songDetailElement.FocusFirstSlide();
            e.Handled = e.SuppressKeyPress = true;
        }

        private void ToggleSelectedSongFavorite()
        {
            if (_librarySelection is not { Key: var key })
                return;

            var settings = Settings.Default;
            var previous = settings.SongFavorites;
            var favorites = new HashSet<string>(previous ?? [], StringComparer.OrdinalIgnoreCase);
            if (!favorites.Add(key))
                favorites.Remove(key);

            settings.SongFavorites = favorites.ToArray();
            try
            {
                settings.Save();
            }
            catch (Exception error)
            {
                settings.SongFavorites = previous;
                UpdateSongFavoriteAction();
                log.Error(error, "No se pudo guardar el favorito de {Archivo}", key);
                XtraMessageBox.Show(this, "No se pudo guardar el cambio en tus favoritas.", Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_onlyFavoriteSongs.Checked)
                SearchSongs(songSearchTextBox.Text);
            else
                UpdateSongFavoriteAction();
        }

        private void UpdateSongFavoriteAction()
        {
            _toggleSongFavorite.Enabled = _librarySelection != null;
            _toggleSongFavorite.Checked = _librarySelection is { Key: var key } &&
                Settings.Default.SongFavorites?.Contains(key, StringComparer.OrdinalIgnoreCase) == true;
            _toggleSongFavorite.AccessibleName = _toggleSongFavorite.ToolTip = _toggleSongFavorite.Checked
                ? "Quitar de favoritas" : "Marcar como favorita";
        }

        private void ToggleProjection(object sender, EventArgs e)
        {
            // Disable projection
            if (sender == toolStripButtonProjectionOff)
            {
                toolStripButtonProjectionOff.CheckState = CheckState.Checked;
                toolStripButtonProjectionOn.CheckState = CheckState.Unchecked;
                toolStripButtonBlackout.CheckState = CheckState.Unchecked;

                ProjectionManager.Instance.HideProjectionWindow();
            }
            // Blackout
            else if (sender == toolStripButtonBlackout)
            {
                toolStripButtonProjectionOff.CheckState = CheckState.Unchecked;
                toolStripButtonBlackout.CheckState = CheckState.Checked;
                toolStripButtonProjectionOn.CheckState = CheckState.Unchecked;

                ProjectionManager.Instance.ShowBlackout();
            }
            // Show projection
            else if (sender == toolStripButtonProjectionOn)
            {
                toolStripButtonProjectionOff.CheckState = CheckState.Unchecked;
                toolStripButtonBlackout.CheckState = CheckState.Unchecked;
                toolStripButtonProjectionOn.CheckState = CheckState.Checked;

                ProjectionManager.Instance.ShowProjectionWindow();
            }
            UpdateProjectionStatus();
            songSearchTextBox.Focus();
        }

        private void toolStripButton4_Click(object sender, EventArgs e)
        {
            OpenSettingsDialog();
        }

        private void OpenSettingsDialog()
        {
            String dataDirectory = Settings.Default.DataDirectory;
            new ProgramSettingsDialog(Settings.Default).ShowDialog(this);

            var captionStyle = CaptionStyle.FromSettings(Settings.Default);
            if (_captionStyle != captionStyle)
            {
                _captionStyle = captionStyle;
                _timedTextPanel.SetCaptionPresentation(captionStyle, _timedTextPanel.BackgroundLayer, _timedTextPanel.BackgroundPath);
            }

            // Reload songs and images if data directory changed
            if (dataDirectory != Settings.Default.DataDirectory)
            {
                UpdateDataDir();
            }
        }

        private void UpdateDataDir()
        {
            SettingsUtil.EnsureDataDirectories(Settings.Default);
            _songManager.SongDirPath = SettingsUtil.GetSongDirPath(Settings.Default);
            StarterHymns.Install(_songManager.SongDirPath);
            _imgManager.ImageDirPath = SettingsUtil.GetImageDirPath(Settings.Default);
            _imgManager.ThumbDirPath = SettingsUtil.GetThumbDirPath(Settings.Default);
            _bibleManager.BibleDirectory = SettingsUtil.GetBibleDirPath(Settings.Default);
            ReloadSongList();
            ReloadImageList();
            CheckThumbnails();
            reloadBibles();
        }

        private void liederlisteNeuLadenToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ReloadSongList();
        }

        private void ReloadSongList()
        {
            songSearchTextBox.Text = "";
            _songManager.Reload();
            LoadSongList();

            RelinkSetlistSongs();
            RefreshSystemStatus();

            songSearchTextBox.Focus();
            GC.Collect();
        }

        private void SelectLibraryRow(LibrarySongRow row)
        {
            if (_searchingLibrary)
                return;

            _librarySelection = row;
            ShowSelectedLibrarySong();
        }

        private void ShowSelectedLibrarySong()
        {
            buttonSetListAdd.Enabled = _librarySelection != null;
            UpdateSongFavoriteAction();
            if (_librarySelection is { Key: var key } &&
                _songManager.SongList.TryGetValue(key, out var item) &&
                (!ReferenceEquals(_songManager.CurrentSong, item) || _emptySongDetails.Visible))
            {
                _songManager.CurrentSong = item;
                ShowCurrentSongDetails();
            }
        }

        private void ShowCurrentSongDetails(Song previousSong = null, Song nextSong = null)
        {
            _emptySongDetails.Visible = false;
            label3.Text = _songManager.CurrentSong.Song.Title;
            songDetailElement.SetSong(_songManager.CurrentSong.Song, previousSong, nextSong);

            toolStripButtonQA.Enabled = true;
            UpdateQaButtonState();
            qaSpellingToolStripMenuItem.Checked = _songManager.CurrentSong.Song.QualityIssues.Contains(SongQualityAssuranceIndicator.Spelling);
            qaTranslationToolStripMenuItem.Checked = _songManager.CurrentSong.Song.QualityIssues.Contains(SongQualityAssuranceIndicator.Translation);
            qaImagesToolStripMenuItem.Checked = _songManager.CurrentSong.Song.QualityIssues.Contains(SongQualityAssuranceIndicator.Images);
            qaSegmentationToolStripMenuItem.Checked = _songManager.CurrentSong.Song.QualityIssues.Contains(SongQualityAssuranceIndicator.Segmentation);

            if (_songManager.CurrentSong.Song.HasTranslation())
            {
                toolStripButtonToggleTranslationText.Enabled = true;
                toolStripButtonToggleTranslationText.Checked = _songManager.CurrentSong.SwitchTextAndTranlation;
            }
            else
            {
                toolStripButtonToggleTranslationText.Enabled = false;
                toolStripButtonToggleTranslationText.Checked = false;
            }
        }

        private void songDetailElement_SlideClicked(object sender, SlideClickEventArgs e) => TryPresentSongSlide(e);

        internal bool TryPresentSongSlide(SlideClickEventArgs e)
        {
            var item = _songManager.CurrentSong;
            var song = item?.Song;
            if (song == null || !ReferenceEquals(song, e.Song) || e.PartNumber < 0 || e.PartNumber >= song.Parts.Count ||
                e.SlideNumber < 0 || e.SlideNumber >= song.Parts[e.PartNumber].Slides.Count)
                return false;

            try
            {
                PresentSongSlide(item, e);
                RememberPresentedSong(item);
                log.Information("Diapositiva preparada para proyección: {Archivo}, sección {Seccion}, diapositiva {Diapositiva}",
                    Path.GetFileName(item.Filename), e.PartNumber + 1, e.SlideNumber + 1);
                return true;
            }
            catch (Exception error)
            {
                log.Error(error, "No se pudo preparar la diapositiva {Diapositiva} de {Archivo}",
                    e.SlideNumber + 1, item.Filename);
                MessageBox.Show(this, "No se pudo presentar la diapositiva. Consulta el registro de actividad.",
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }

        private void RememberPresentedSong(SongItem item)
        {
            if (listViewSongHistory.Items.Count > 0 && ((LibrarySongRow)listViewSongHistory.Items[0]).Key == item.Filename)
                return;

            _updatingSongHistory = true;
            try
            {
                listViewSongHistory.Items.Insert(0, new LibrarySongRow(item.Filename, item.Song.Title));
                listViewSongHistory.SelectedIndex = -1;
            }
            finally
            {
                _updatingSongHistory = false;
            }
        }

        private void PresentSongSlide(SongItem item, SlideClickEventArgs e)
        {
            var s = item.Song;
            SongSlide cs = s.Parts[e.PartNumber].Slides[e.SlideNumber];
            _musicianSection = $"{s.Title} · {s.Parts[e.PartNumber].Caption}";
            _musicianLyrics = ChordLyrics.ForMusicians(cs.Lines);

            SlideTextFormatting slideFormatting = new SlideTextFormatting();

            AdditionalInformationPosition copyrightPosition;
            AdditionalInformationPosition licenseNumberPosition;
            AdditionalInformationPosition songBookPosition;
            AdditionalInformationPosition authorPosition;
            AdditionalInformationPosition publisherPosition;

            // Formatting based on master styling
            if (Settings.Default.ProjectionUseMaster || s.Formatting == null)
            {
                ISlideTextFormattingMapper<Settings> mapper = new SettingsSlideTextFormattingMapper();
                mapper.Map(Settings.Default, ref slideFormatting);
                licenseNumberPosition = Settings.Default.ProjectionMasterLicenseNumberPosition;
                copyrightPosition = Settings.Default.ProjectionMasterCopyrightPosition;
                songBookPosition = Settings.Default.ProjectionMasterSongBookPosition;
                authorPosition = Settings.Default.ProjectionMasterAuthorPosition;
                publisherPosition = Settings.Default.ProjectionMasterPublisherPosition;
            }
            // Formatting based on song settings
            else
            {
                ISlideTextFormattingMapper<Song> mapper = new SongSlideTextFormattingMapper();
                mapper.Map(s, ref slideFormatting);
                licenseNumberPosition = s.Formatting.LicenseNumberPosition;
                copyrightPosition = s.Formatting.CopyrightPosition;
                songBookPosition = s.Formatting.SongBookPosition;
                authorPosition = s.Formatting.AuthorPosition;
                publisherPosition = s.Formatting.PublisherPosition;
            }
            slideFormatting.ScaleFontSize = Settings.Default.ProjectionFontScaling;
            slideFormatting.SmoothShadow = Settings.Default.ProjectionSmoothShadow;

            TextLayer ssl = new TextLayer(slideFormatting);
            ssl.DrawBordersForDebugging = Settings.Default.DebugMode;

            // Set text and translation (based on translation switch state)
            if (cs.Translated && item.SwitchTextAndTranlation)
            {
                ssl.MainText = ChordLyrics.WithoutChords(cs.Translation);
                ssl.SubText = ChordLyrics.WithoutChords(cs.Lines);
            }
            else
            {
                ssl.MainText = ChordLyrics.WithoutChords(cs.Lines);
                ssl.SubText = ChordLyrics.WithoutChords(cs.Translation);
            }

            // Set header text (song book, author)
            List<string> headerLines = new List<string>();
            // Song book
            if (s.SongBooks.Count > 0 && (
                songBookPosition == AdditionalInformationPosition.FirstSlide && e.isFirst ||
                songBookPosition == AdditionalInformationPosition.LastSlide && e.isLast ||
                songBookPosition == AdditionalInformationPosition.Always))
            {
                headerLines.Add(s.SongBooks.ToString());
            }
            // Author
            if (s.Authors.Count > 0 && (
                authorPosition == AdditionalInformationPosition.FirstSlide && e.isFirst ||
                authorPosition == AdditionalInformationPosition.LastSlide && e.isLast ||
                authorPosition == AdditionalInformationPosition.Always))
            {
                headerLines.Add(s.Authors.ToString());
            }
            if (headerLines.Count > 0)
            {
                ssl.HeaderText = headerLines.ToArray();
            }

            // Set footer text (copyright, CCLI #, publisher)
            List<string> footerLines = new List<string>();
            // Copyright
            if (s.Copyright != null && (
                copyrightPosition == AdditionalInformationPosition.FirstSlide && e.isFirst ||
                copyrightPosition == AdditionalInformationPosition.LastSlide && e.isLast ||
                copyrightPosition == AdditionalInformationPosition.Always))
            {
                footerLines.AddRange(s.Copyright.Split(new[] { Environment.NewLine }, StringSplitOptions.None).ToList());
            }
            if (s.Publisher != null && (
                publisherPosition == AdditionalInformationPosition.FirstSlide && e.isFirst ||
                publisherPosition == AdditionalInformationPosition.LastSlide && e.isLast ||
                publisherPosition == AdditionalInformationPosition.Always))
            {
                footerLines.Add(s.Publisher);
            }
            // License number
            if (!string.IsNullOrEmpty(s.CcliIdentifier) && (
                licenseNumberPosition == AdditionalInformationPosition.FirstSlide && e.isFirst ||
                licenseNumberPosition == AdditionalInformationPosition.LastSlide && e.isLast ||
                licenseNumberPosition == AdditionalInformationPosition.Always))
            {
                footerLines.Add("CCLI #" + s.CcliIdentifier);
            }
            if (footerLines.Count > 0)
            {
                ssl.FooterText = footerLines.ToArray();
            }

            // CTRL pressed, use image stack
            if ((ModifierKeys & Keys.Control) == Keys.Control)
            {
                if (listViewImageQueue.Items.Count > 0)
                {
                    ImageLayer iml = new ImageLayer(Settings.Default.ProjectionBackColor);
                    IBackground bg = (IBackground)listViewImageQueue.Items[0].Tag;
                    iml.Image = _imgManager.GetImage(bg);
                    ProjectionManager.Instance.DisplayImage(iml, Settings.Default.ProjectionFadeTimeLayer1);
                    ProjectionManager.Instance.DisplaySongText(ssl);
                    if (bg != null && bg.GetType() == typeof(ImageBackground))
                    {
                        ImageHistoryAdd(((ImageBackground)bg).ImagePath);
                    }
                    listViewImageQueue.Items[0].Remove();
                }
                else
                {
                    ProjectionManager.Instance.DisplaySongText(ssl);
                }
            }

            // SHIFT pressed, use current slide
            else if (!_linkLayers ^ ((ModifierKeys & Keys.Shift) == Keys.Shift))
            {
                ProjectionManager.Instance.DisplaySongText(ssl);
            }

            // Current slide + attached image
            else
            {
                ImageLayer iml = new ImageLayer(Settings.Default.ProjectionBackColor)
                {
                    Image = _imgManager.GetImage(cs.Background)
                };
                ProjectionManager.Instance.DisplayImage(iml, Settings.Default.ProjectionFadeTimeLayer1);
                ProjectionManager.Instance.DisplaySongText(ssl);

                if (cs.Background != null && cs.Background.GetType() == typeof(ImageBackground))
                {
                    ImageHistoryAdd(((ImageBackground)cs.Background).ImagePath);
                }
            }
            _musicianView?.ShowSlide(_musicianSection, _musicianLyrics);
        }

        private void ShowMusicianView()
        {
            if (_musicianView is { IsDisposed: false })
            {
                _musicianView.Activate();
                return;
            }

            var projection = ProjectionManager.Instance;
            var view = new MusicianView();
            _musicianView = view;
            void UpdateStage(object sender, EventArgs args)
            {
                if (projection.IsShowingSong)
                    view.ShowSlide(_musicianSection, _musicianLyrics);
                else
                    view.ShowSlide(null, null);
            }
            projection.ForegroundOwnerChanged += UpdateStage;
            view.Disposed += (_, _) =>
            {
                projection.ForegroundOwnerChanged -= UpdateStage;
                _musicianView = null;
            };
            UpdateStage(null, EventArgs.Empty);
            view.Show(this);
        }

        private void songDetailElement_ImageClicked(object sender, SlideImageClickEventArgs e)
        {
            Application.DoEvents();

            // Stack
            if ((ModifierKeys & Keys.Control) == Keys.Control)
            {
                listViewImageQueue.LargeImageList.Images.Add(_imgManager.GetThumb(e.Background));
                var lvi = new ListViewItem("")
                {
                    Tag = e.Background,
                    ImageIndex = listViewImageQueue.LargeImageList.Images.Count - 1
                };
                listViewImageQueue.Items.Add(lvi);
            }

            // Favorite
            else if ((ModifierKeys & Keys.Alt) == Keys.Alt)
            {
                if (e.Background != null && e.Background.GetType() == typeof(ImageBackground))
                {
                    ImageFavoriteAdd(((ImageBackground)e.Background).ImagePath);
                }
            }
            else
            {
                // Hide text if layers are linked OR shift is pressed and the layers are not linked
                if (!(!_linkLayers ^ ((ModifierKeys & Keys.Shift) == Keys.Shift)))
                {
                    ProjectionManager.Instance.HideText();
                }

                // Show image
                ImageLayer iml = new ImageLayer(Settings.Default.ProjectionBackColor)
                {
                    Image = _imgManager.GetImage(e.Background)
                };
                ProjectionManager.Instance.DisplayImage(iml, Settings.Default.ProjectionFadeTimeLayer1);

                if (e.Background != null && e.Background.GetType() == typeof(ImageBackground))
                {
                    ImageHistoryAdd(((ImageBackground)e.Background).ImagePath);
                }
            }
        }

        private void TextLayerPageChanged(object sender, TabPageChangedEventArgs e)
        {
            if (e.Page == tabPage1)
            {
                songSearchTextBox.Focus();
            }
            else if (e.Page == tabPage2)
            {
                textBoxLiveText.Focus();
            }
            else if (e.Page == tabPageWebVideo)
            {
                textBoxWebVideoID.Focus();
                textBoxWebVideoID.SelectAll();
            }
        }

        private void webToolStripMenuItem_Click(object sender, EventArgs e)
        {
            WindowsShell.Open(Settings.Default.Weburl);
        }

        public void ImageTreeViewInit()
        {
            string rootDir = _imgManager.ImageDirPath;
            treeViewImageDirectories.Nodes.Clear();
            PopulateTreeView(rootDir, null);
            treeViewImageDirectories.ExpandAll();
            treeViewImageDirectories.Nodes.Add(StringResources.SearchResults);
            treeViewImageDirectories.SelectedNode = treeViewImageDirectories.Nodes[0];

            _imageSearchResults = new List<String>();

            var iml = new ImageList
            {
                ImageSize = Settings.Default.ThumbSize,
                ColorDepth = ColorDepth.Depth32Bit
            };
            listViewImageHistory.LargeImageList = iml;
            listViewImageHistory.TileSize = new Size(Settings.Default.ThumbSize.Width + 8,
                                                     Settings.Default.ThumbSize.Height + 5);

            var iml2 = new ImageList
            {
                ImageSize = Settings.Default.ThumbSize,
                ColorDepth = ColorDepth.Depth32Bit
            };
            listViewImageQueue.LargeImageList = iml2;
            listViewImageQueue.TileSize = new Size(Settings.Default.ThumbSize.Width + 8,
                                                   Settings.Default.ThumbSize.Height + 5);

            if (Settings.Default.ImageFavorites == null)
                Settings.Default.ImageFavorites = new ArrayList();

            var iml3 = new ImageList
            {
                ImageSize = Settings.Default.ThumbSize,
                ColorDepth = ColorDepth.Depth32Bit
            };
            listViewFavorites.LargeImageList = iml3;
            listViewFavorites.TileSize = new Size(Settings.Default.ThumbSize.Width + 8,
                                                  Settings.Default.ThumbSize.Height + 5);

            foreach (string relImagePath in Settings.Default.ImageFavorites)
            {
                var thumbnail = _imgManager.GetThumbFromRelPath(relImagePath);
                if (thumbnail == null)
                    continue;
                listViewFavorites.LargeImageList.Images.Add(thumbnail);
                var lvi = new ListViewItem("")
                {
                    Tag = relImagePath,
                    ImageIndex = listViewFavorites.LargeImageList.Images.Count - 1
                };
                listViewFavorites.Items.Add(lvi);
                listViewFavorites.EnsureVisible(listViewFavorites.Items.Count - 1);
            }
            tabPageImageFavorites.Text = StringResources.Favorites + @" (" + Settings.Default.ImageFavorites.Count + @")";
        }

        public void PopulateTreeView(string directoryValue, TreeNode parentNode)
        {
            try
            {
                if (Directory.Exists(directoryValue))
                {
                    if (parentNode == null)
                    {
                        var myNode = new TreeNode(StringResources.TopDirectory)
                        {
                            Tag = ""
                        };
                        treeViewImageDirectories.Nodes.Add(myNode);
                        parentNode = myNode;
                    }

                    string[] directoryArray =
                        Directory.GetDirectories(directoryValue);

                    if (directoryArray.Length != 0)
                    {
                        int subLen = (_imgManager.ImageDirPath + Path.DirectorySeparatorChar).Length;
                        foreach (string directory in directoryArray)
                        {
                            string dName = Path.GetFileName(directory);
                            if (dName.Substring(0, 1) != "[" && dName.Substring(0, 1) != ".")
                            {
                                var myNode = new TreeNode(dName)
                                {
                                    Tag = directory.Substring(subLen)
                                };

                                if (parentNode == null)
                                    treeViewImageDirectories.Nodes.Add(myNode);
                                else
                                    parentNode.Nodes.Add(myNode);
                                PopulateTreeView(directory, myNode);
                            }
                        }
                    }
                }
            }
            catch (UnauthorizedAccessException)
            {
            } // end catch
        }

        private void treeViewImageDirectories_AfterSelect(object sender, TreeViewEventArgs e)
        {
            if (treeViewImageDirectories.Nodes.Count > 1)
            {
                // Search
                if (treeViewImageDirectories.SelectedNode.Level == 0 && treeViewImageDirectories.SelectedNode.Index == treeViewImageDirectories.Nodes.Count - 1)
                {
                    PopulateImageListFromSearch(_imageSearchResults);
                }
                else
                {
                    string relativeImageDir = ((string)treeViewImageDirectories.SelectedNode.Tag) + Path.DirectorySeparatorChar;
                    PopulateImageListFromDirectory(relativeImageDir);
                }
            }
        }

        private void PrepareImageListViewUpdate()
        {
            listViewDirectoryImages.BeginUpdate();
            listViewDirectoryImages.SuspendLayout();
            listViewDirectoryImages.Items.Clear();
            if (listViewDirectoryImages.LargeImageList != null)
            {
                listViewDirectoryImages.LargeImageList.Dispose();
            }
        }

        private void FinishImageListViewUpdate()
        {
            listViewDirectoryImages.ResumeLayout();
            listViewDirectoryImages.EndUpdate();
        }

        private void PopulateImageListFromSearch(List<string> searchResults)
        {
            PrepareImageListViewUpdate();

            var imList = new ImageList
            {
                ImageSize = Settings.Default.ThumbSize,
                ColorDepth = ColorDepth.Depth32Bit
            };

            var lviList = new List<ListViewItem>();

            int i = 0;

            foreach (string file in searchResults)
            {
                var lvi = new ListViewItem(Path.GetFileNameWithoutExtension(file))
                {
                    Tag = file,
                    ImageIndex = i
                };
                imList.Images.Add(_imgManager.GetThumbFromRelPath(file));
                lviList.Add(lvi);
                i++;
            }
            listViewDirectoryImages.Items.AddRange(lviList.ToArray());
            listViewDirectoryImages.LargeImageList = imList;

            listViewDirectoryImages.Tag = null;

            labelImgDirName.Text = StringResources.SearchResults + @" (" + i + @" " + StringResources.Images + @")";

            FinishImageListViewUpdate();
        }

        private void PopulateImageListFromDirectory(string relativeImageDir)
        {
            string imDir = _imgManager.ThumbDirPath + Path.DirectorySeparatorChar + relativeImageDir;
            if (Directory.Exists(imDir))
            {
                PrepareImageListViewUpdate();

                var imList = new ImageList
                {
                    ImageSize = Settings.Default.ThumbSize,
                    ColorDepth = ColorDepth.Depth32Bit
                };

                var imagePaths = ImageManager.GetImageFiles(imDir, SearchOption.TopDirectoryOnly);
                int i = 0;
                foreach (string file in imagePaths)
                {
                    var lvi = new ListViewItem(Path.GetFileNameWithoutExtension(file))
                    {
                        Tag = relativeImageDir + Path.GetFileName(file),
                        ImageIndex = i
                    };
                    listViewDirectoryImages.Items.Add(lvi);
                    imList.Images.Add(_imgManager.GetThumbFromRelPath(relativeImageDir + Path.GetFileName(file)));
                    i++;
                }
                listViewDirectoryImages.LargeImageList = imList;

                string categoryName;
                if (treeViewImageDirectories.SelectedNode.Level == 0)
                {
                    categoryName = StringResources.TopDirectory;
                }
                else
                {
                    categoryName = StringResources.Category + " '" + Path.GetFileName(((string)treeViewImageDirectories.SelectedNode.Tag));
                }

                labelImgDirName.Text = categoryName + @"' (" + i + @" " + StringResources.Images + @"):";

                listViewDirectoryImages.Tag = relativeImageDir;

                FinishImageListViewUpdate();
            }
        }

        private void listViewDirectoryImages_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listViewDirectoryImages.SelectedIndices.Count > 0)
            {
                Application.DoEvents();
                int idx = listViewDirectoryImages.SelectedIndices[0];

                // Stack
                if ((ModifierKeys & Keys.Control) == Keys.Control)
                {
                    listViewImageQueue.LargeImageList.Images.Add(
                        _imgManager.GetThumbFromRelPath((string)listViewDirectoryImages.Items[idx].Tag));
                    var lvi = new ListViewItem("")
                    {
                        Tag = listViewDirectoryImages.Items[idx].Tag,
                        ImageIndex = listViewImageQueue.LargeImageList.Images.Count - 1
                    };
                    listViewImageQueue.Items.Add(lvi);

                    //listViewImageQueue.EnsureVisible(listViewImageHistory.Items.Count - 1);
                }

                // Favorite
                else if ((ModifierKeys & Keys.Alt) == Keys.Alt)
                {
                    ImageFavoriteAdd((string)listViewDirectoryImages.Items[idx].Tag);
                }
                else
                {
                    // Linked layers
                    if (!ProjectionManager.Instance.IsShowingBible &&
                        !(!_linkLayers ^
                           ((ModifierKeys & Keys.Shift) == Keys.Shift && _songManager.CurrentSong != null)))
                    {
                        ProjectionManager.Instance.HideText(Settings.Default.ProjectionFadeTime);
                    }

                    ImageLayer iml = new ImageLayer(Settings.Default.ProjectionBackColor)
                    {
                        Image = _imgManager.GetImageFromRelPath((string)listViewDirectoryImages.Items[idx].Tag)
                    };
                    ProjectionManager.Instance.DisplayImage(iml, Settings.Default.ProjectionFadeTimeLayer1);

                    // Add image to history
                    ImageHistoryAdd((string)listViewDirectoryImages.Items[idx].Tag);
                }
            }
        }

        private void ImageHistoryAdd(string relImagePath)
        {
            if (listViewImageHistory.Items.Count == 0 ||
                (string)listViewImageHistory.Items[listViewImageHistory.Items.Count - 1].Tag != relImagePath)
            {
                for (int i = 0; i < listViewImageHistory.Items.Count; i++)
                {
                    if ((string)listViewImageHistory.Items[i].Tag == relImagePath)
                    {
                        listViewImageHistory.Items.RemoveAt(i);
                    }
                }
                var img = _imgManager.GetThumbFromRelPath(relImagePath);
                if (img != null)
                {
                    listViewImageHistory.LargeImageList.Images.Add(img);
                    var lvi = new ListViewItem("")
                    {
                        Tag = relImagePath,
                        ImageIndex = listViewImageHistory.LargeImageList.Images.Count - 1
                    };
                    listViewImageHistory.Items.Add(lvi);
                    listViewImageHistory.EnsureVisible(listViewImageHistory.Items.Count - 1);
                }
            }
        }

        private void ImageFavoriteAdd(string relImagePath)
        {
            if (!Settings.Default.ImageFavorites.Contains(relImagePath))
            {
                listViewFavorites.LargeImageList.Images.Add(_imgManager.GetThumbFromRelPath(relImagePath));
                var lvi = new ListViewItem("")
                {
                    Tag = relImagePath,
                    ImageIndex = listViewFavorites.LargeImageList.Images.Count - 1
                };
                listViewFavorites.Items.Add(lvi);
                listViewFavorites.EnsureVisible(listViewFavorites.Items.Count - 1);
                Settings.Default.ImageFavorites.Add(relImagePath);
                Settings.Default.Save();
                tabPageImageFavorites.Text = StringResources.Favorites + @" (" + Settings.Default.ImageFavorites.Count + @")";
            }
        }

        private void ImageFavoriterRemove(string relImagePath)
        {
            if (Settings.Default.ImageFavorites.Contains(relImagePath))
            {
                Settings.Default.ImageFavorites.Remove(relImagePath);
                Settings.Default.Save();
                tabPageImageFavorites.Text = StringResources.Favorites + @" (" + Settings.Default.ImageFavorites.Count + @")";
            }
        }

        private void bilderlisteNeuLadenToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ReloadImageList();
        }

        private void ReloadImageList()
        {
            ImageTreeViewInit();
            listViewDirectoryImages.Items.Clear();
            GC.Collect();

            if (listViewDirectoryImages.Tag != null)
            {
                PopulateImageListFromDirectory((string)listViewDirectoryImages.Tag);
            }
        }

        private void toolStripButton5_Click(object sender, EventArgs e)
        {
            ShowAndFocusSongEditor();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            var dlg = new FolderBrowserDialog();
            if (listViewDias.Tag != null)
                dlg.SelectedPath = (string)listViewDias.Tag;
            else
                dlg.SelectedPath = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);

            if (dlg.ShowDialog() == DialogResult.OK)
            {
                LoadDias(dlg.SelectedPath);
                labelDiaDirectory.Text = dlg.SelectedPath;
                listViewDias.Tag = dlg.SelectedPath;
            }
        }

        private void LoadDias(string searchDir)
        {
            if (Directory.Exists(searchDir))
            {
                listViewDias.Items.Clear();
                if (listViewDias.LargeImageList != null)
                {
                    listViewDias.LargeImageList.Dispose();
                }

                var imList = new ImageList
                {
                    ImageSize = Settings.Default.ThumbSize,
                    ColorDepth = ColorDepth.Depth32Bit
                };

                string[] extensions = { "*.jpg", "*.jpeg", "*.png", "*.bmp", "*.gif" };
                int i = 0;
                foreach (string ext in extensions)
                {
                    string[] filePaths = Directory.GetFiles(searchDir, ext, SearchOption.TopDirectoryOnly);
                    foreach (string file in filePaths)
                    {
                        var lvi = new ListViewItem(Path.GetFileNameWithoutExtension(file))
                        {
                            Tag = file,
                            ImageIndex = i,
                            Checked = true
                        };
                        listViewDias.Items.Add(lvi);
                        i++;
                    }
                    foreach (string file in filePaths)
                    {
                        Application.DoEvents();
                        imList.Images.Add(Image.FromFile(file));
                    }
                }
                listViewDias.LargeImageList = imList;
            }
        }

        private void buttonEnableAllDias_Click(object sender, EventArgs e)
        {
            if (listViewDias.Items.Count > 0)
            {
                foreach (ListViewItem lvi in listViewDias.Items)
                {
                    lvi.Checked = true;
                }
            }
        }

        private void buttonDisableAllDias_Click(object sender, EventArgs e)
        {
            if (listViewDias.Items.Count > 0)
            {
                foreach (ListViewItem lvi in listViewDias.Items)
                {
                    lvi.Checked = false;
                }
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            if (_diaTimer != null && _diaTimer.Enabled)
            {
                _diaTimer.Stop();
                ProjectionManager.Instance.HideImage();
                buttonDiaShow.Text = StringResources.StartSlideshow;
                return;
            }

            if (listViewDias.Items.Count == 0)
            {
                MessageBox.Show(StringResources.NoImagesSelected, StringResources.Error);
                return;
            }
            buttonDiaShow.Text = StringResources.StopSlideshow;

            if (radioButtonAutoDiaShow.Checked)
            {
                int duration;
                try
                {
                    duration = int.Parse(textBoxDiaDuration.Text);
                }
                catch
                {
                    duration = 3;
                }
                duration = duration > 0 ? duration : 3;
                textBoxDiaDuration.Text = duration.ToString();

                _diaTimer = new Timer
                {
                    Interval = duration * 1000
                };
                _diaTimer.Tick += diaTimer_Tick;

                var diaStack = new Queue<string>();
                foreach (ListViewItem lvi in listViewDias.Items)
                {
                    if (lvi.Checked)
                    {
                        diaStack.Enqueue((string)lvi.Tag);
                    }
                }
                if (diaStack.Count == 0)
                {
                    MessageBox.Show(StringResources.NoImagesSelected, StringResources.Error);
                    return;
                }
                _diaTimer.Tag = diaStack;
                ImageLayer iml = new ImageLayer(Settings.Default.ProjectionBackColor)
                {
                    Image = Image.FromFile(diaStack.Dequeue())
                };
                ProjectionManager.Instance.DisplayImage(iml, Settings.Default.ProjectionFadeTimeLayer1);
                _diaTimer.Start();
            }
        }

        private void diaTimer_Tick(object sender, EventArgs e)
        {
            if (((Queue<string>)((Timer)sender).Tag).Count == 0)
            {
                ((Timer)sender).Stop();
                ProjectionManager.Instance.HideImage();
                buttonDiaShow.Text = StringResources.StartSlideshow;
                return;
            }
            ImageLayer iml = new ImageLayer(Settings.Default.ProjectionBackColor)
            {
                Image = Image.FromFile(((Queue<string>)((Timer)sender).Tag).Dequeue())
            };
            ProjectionManager.Instance.DisplayImage(iml, Settings.Default.ProjectionFadeTimeLayer1);
        }

        private void radioButton2_CheckedChanged(object sender, EventArgs e)
        {
            textBoxDiaDuration.Enabled = true;
        }

        private void radioButton1_CheckedChanged(object sender, EventArgs e)
        {
            textBoxDiaDuration.Enabled = false;
        }

        private void listViewDirectoryImages_Leave(object sender, EventArgs e)
        {
            if (listViewDirectoryImages.SelectedIndices.Count > 0)
            {
                int idx = listViewDirectoryImages.SelectedIndices[0];
                listViewDirectoryImages.Items[idx].Selected = false;
            }
        }

        /// <summary>
        /// Show image from history
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void listViewImageHistory_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listViewImageHistory.SelectedIndices.Count > 0)
            {
                Application.DoEvents();
                int idx = listViewImageHistory.SelectedIndices[0];

                // Stack
                if ((ModifierKeys & Keys.Control) == Keys.Control)
                {
                    listViewImageQueue.LargeImageList.Images.Add(
                        _imgManager.GetThumbFromRelPath((string)listViewImageHistory.Items[idx].Tag));
                    var lvi = new ListViewItem("")
                    {
                        Tag = listViewImageHistory.Items[idx].Tag,
                        ImageIndex = listViewImageQueue.LargeImageList.Images.Count - 1
                    };
                    listViewImageQueue.Items.Add(lvi);
                }
                else if ((ModifierKeys & Keys.Alt) == Keys.Alt)
                {
                    ImageFavoriteAdd((string)listViewImageHistory.Items[idx].Tag);
                }
                else
                {
                    if (!ProjectionManager.Instance.IsShowingBible &&
                        !(!_linkLayers ^
                          ((ModifierKeys & Keys.Shift) == Keys.Shift && _songManager.CurrentSong != null)))
                    {
                        ProjectionManager.Instance.HideText();
                    }

                    ImageLayer iml = new ImageLayer(Settings.Default.ProjectionBackColor)
                    {
                        Image = _imgManager.GetImageFromRelPath((string)listViewImageHistory.Items[idx].Tag)
                    };
                    ProjectionManager.Instance.DisplayImage(iml, Settings.Default.ProjectionFadeTimeLayer1);
                }
            }
        }

        private void buttonClearImageHistory_Click(object sender, EventArgs e)
        {
            listViewImageHistory.Items.Clear();
            listViewImageHistory.LargeImageList.Images.Clear();
            GC.Collect();
        }

        private void searchTextBoxImages_TextChanged(object sender, EventArgs e)
        {
            string needle = searchTextBoxImages.Text.ToLower().Trim();
            if (needle != String.Empty && needle.Length > 2)
            {
                treeViewImageDirectories.SelectedNode = null;
                _imageSearchResults.Clear();
                log.Debug("Search: " + needle);
                foreach (string ims in _imgManager.SearchImages(needle))
                {
                    log.Debug("Found: " + ims);
                    _imageSearchResults.Add(ims);
                }
                treeViewImageDirectories.SelectedNode = treeViewImageDirectories.Nodes[treeViewImageDirectories.Nodes.Count - 1];
            }
        }

        private void mainWindow_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!ConfirmSetlistReplacement())
            {
                e.Cancel = true;
                return;
            }

            _folderAnalysis.Cancel();
            _timedTextPanel.CancelAnalysis();

            // Remember last active bible
            if (comboBoxBible.EditValue is KeyValuePair<string, BibleManager.BibleItem> bi)
            {
                Settings.Default.LastActiveBible = bi.Key;
            }

            Settings.Default.ViewerWindowState = WindowState;
            if (WindowState == FormWindowState.Normal)
            {
                Settings.Default.MainWindowSize = Size;
            }
            Settings.Default.AutoShowBibleVerse = checkBoxBibleAutoShowVerse.Checked;
            Settings.Default.ChromaKeyingEnabled = ProjectionManager.Instance.ChromaKeyingEnabled;
            Settings.Default.LayerContentSplitterPosition = splitContainerLayerContent.SplitterDistance;
            Settings.Default.MainWindowForegroundSectionShown = !splitContainerLayerContent.Panel1Collapsed;
            Settings.Default.MainWindowBackgroundSectionShown = !splitContainerLayerContent.Panel2Collapsed;
            RememberAppearance(Settings.Default);
            Settings.Default.Save();

            _timedTextPanel.StopPlayback();
            StopCountdown();
            ReleaseTimedText();
            ProjectionManager.Instance.Dispose();
            var preview = pictureBoxbeamerPreview.Image;
            pictureBoxbeamerPreview.Image = null;
            preview?.Dispose();
        }

        private void datenverzeichnisOeffnenToolStripMenuItem_Click(object sender, EventArgs e)
        {
            WindowsShell.Open(Settings.Default.DataDirectory);
        }

        private void toolStripButtonDisplaySettings_Click(object sender, EventArgs e)
        {
            try
            {
                WindowsShell.Open(Settings.Default.DisplaySwitchCommand);
            }
            catch
            {
                WindowsShell.Open(Settings.Default.SystemControlCommand, Settings.Default.DisplayControlCommand);
            }
        }

        private void liederToolStripMenuItem_Click(object sender, EventArgs e)
        {
            WindowsShell.Open(Settings.Default.DataDirectory + Path.DirectorySeparatorChar + Settings.Default.SongDir);
        }

        private void bilderToolStripMenuItem_Click(object sender, EventArgs e)
        {
            WindowsShell.Open(_imgManager.ImageDirPath);
        }

        private void setlistenToolStripMenuItem_Click(object sender, EventArgs e)
        {
            WindowsShell.Open(SettingsUtil.GetSetlistDirPath(Settings.Default));
        }

        private void toolStripMenuItem3_Click(object sender, EventArgs e)
        {
            SongBrowserDialog dlg = new SongBrowserDialog(_songManager)
            {
                Tags = Settings.Default.Tags
            };
            dlg.ShowDialog(this);
            if (dlg.SelectedAction == SongBrowserDialog.SongBrowseDialogAction.OpenInEditor && dlg.SelectedItems.Any())
            {
                foreach (var fn in dlg.SelectedItems)
                {
                    GetSongEditor().OpenSong(fn);
                }
                ShowAndBringSongEditorToFront();
            }
            else if (dlg.SelectedAction == SongBrowserDialog.SongBrowseDialogAction.LoadInSetList && dlg.SelectedItems.Any())
            {
                foreach (var fn in dlg.SelectedItems)
                {
                    AddSongToSetList(fn);
                }
            }
        }

        private void fehlerMeldenToolStripMenuItem_Click(object sender, EventArgs e)
        {
            WindowsShell.Open(Settings.Default.BugReportUrl);
        }

        private void praiseBoxDatenbankToolStripMenuItem_Click(object sender, EventArgs e)
        {
            OpenSongImporter(ImportFormat.PraiseBox);
        }

        private void worToolStripMenuItem_Click(object sender, EventArgs e)
        {
            OpenSongImporter(ImportFormat.WorshipSystem);
        }

        private void OpenSongImporter(ImportFormat format)
        {
            var dlg = new SongImporter(Settings.Default, _songFiles, format);
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                ReloadSongList();
                if (dlg.OpenInEditor.Any())
                {
                    foreach (var fn in dlg.OpenInEditor)
                    {
                        GetSongEditor().OpenSong(fn);
                    }
                    ShowAndBringSongEditorToFront();
                }
            }
        }

        private void miniaturbilderPrüfenToolStripMenuItem_Click(object sender, EventArgs e)
        {
            CheckThumbnails();
        }

        private void CheckThumbnails()
        {
            SimpleProgressWindow wnd = new SimpleProgressWindow(StringResources.Thumbnails);
            wnd.SetLabel(StringResources.CreatingThumbnails + "...");
            wnd.Show();

            BackgroundWorker bw = new BackgroundWorker();

            // what to do in the background thread
            bw.DoWork += new DoWorkEventHandler(
            delegate (object o, DoWorkEventArgs args)
            {
                BackgroundWorker b = o as BackgroundWorker;
                _imgManager.CheckThumbs(true);
            });

            // what to do when worker completes its task (notify the user)
            bw.RunWorkerCompleted += new RunWorkerCompletedEventHandler(
            delegate (object o, RunWorkerCompletedEventArgs args)
            {
                wnd.Close();
            });

            bw.RunWorkerAsync();
        }

        private void button1_Click_1(object sender, EventArgs e)
        {
            listViewImageQueue.Items.Clear();
            listViewImageQueue.LargeImageList.Images.Clear();
        }

        /// <summary>
        /// Show image from image queue
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void listViewImageQueue_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listViewImageQueue.SelectedIndices.Count > 0)
            {
                Application.DoEvents();

                if (!ProjectionManager.Instance.IsShowingBible &&
                    !((ModifierKeys & Keys.Shift) == Keys.Shift && _songManager.CurrentSong != null))
                {
                    ProjectionManager.Instance.HideText();
                }

                int idx = listViewImageQueue.SelectedIndices[0];
                ImageLayer iml = new ImageLayer(Settings.Default.ProjectionBackColor)
                {
                    Image = _imgManager.GetImageFromRelPath((string)listViewImageQueue.Items[idx].Tag)
                };
                ProjectionManager.Instance.DisplayImage(iml, Settings.Default.ProjectionFadeTimeLayer1);
            }
        }

        private void button2_Click_1(object sender, EventArgs e)
        {
            _linkLayers = !_linkLayers;
            Settings.Default.LinkLayers = _linkLayers;
            Settings.Default.Save();
            SetLinkLayerUi();
        }

        private void SetLinkLayerUi()
        {
            buttonToggleLayerMode.ImageOptions.Image = WorkspaceIcons.Get(_linkLayers ? WorkspaceIcon.Link : WorkspaceIcon.Unlink,
                _linkLayers ? WorkspaceStyle.Accent : WorkspaceStyle.Muted, buttonToggleLayerMode.LogicalToDeviceUnits(16));
            var action = _linkLayers ? "Separar primer plano y fondo" : "Vincular primer plano y fondo";
            buttonToggleLayerMode.AccessibleName = action;
            toolTipMyTooltip.SetToolTip(buttonToggleLayerMode, action);
        }

        private void listViewFavorites_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listViewFavorites.SelectedIndices.Count > 0)
            {
                Application.DoEvents();
                int idx = listViewFavorites.SelectedIndices[0];

                // Stack
                if ((ModifierKeys & Keys.Control) == Keys.Control)
                {
                    listViewImageQueue.LargeImageList.Images.Add(
                        _imgManager.GetThumbFromRelPath((string)listViewFavorites.Items[idx].Tag));
                    var lvi = new ListViewItem("")
                    {
                        Tag = listViewFavorites.Items[idx].Tag,
                        ImageIndex = listViewImageQueue.LargeImageList.Images.Count - 1
                    };
                    listViewImageQueue.Items.Add(lvi);
                }

                // ALT remove from favorites
                else if ((ModifierKeys & Keys.Alt) == Keys.Alt)
                {
                    ImageFavoriterRemove((string)listViewFavorites.Items[idx].Tag);
                    listViewFavorites.Items.RemoveAt(idx);
                }
                else
                {
                    if (!ProjectionManager.Instance.IsShowingBible &&
                        !(!_linkLayers ^
                           ((ModifierKeys & Keys.Shift) == Keys.Shift && _songManager.CurrentSong != null)))
                    {
                        ProjectionManager.Instance.HideText();
                    }
                    ImageLayer iml = new ImageLayer(Settings.Default.ProjectionBackColor)
                    {
                        Image = _imgManager.GetImageFromRelPath((string)listViewFavorites.Items[idx].Tag)
                    };
                    ProjectionManager.Instance.DisplayImage(iml, Settings.Default.ProjectionFadeTimeLayer1);

                    // Add image to history
                    ImageHistoryAdd((string)listViewFavorites.Items[idx].Tag);
                }
            }
        }

        private void buttonShowLiveText_Click(object sender, EventArgs e)
        {
            String text = textBoxLiveText.SelectedText != String.Empty
                                 ? textBoxLiveText.SelectedText
                                 : textBoxLiveText.Text;

            ProjectionManager.Instance.DisplayText(CreateLiveTextLayer(text));
        }

        private static TextLayer CreateLiveTextLayer(string text)
        {
            SlideTextFormatting slideFormatting = new SlideTextFormatting();
            ISlideTextFormattingMapper<Settings> mapper = new SettingsSlideTextFormattingMapper();
            mapper.Map(Settings.Default, ref slideFormatting);
            slideFormatting.ScaleFontSize = Settings.Default.ProjectionFontScaling;
            slideFormatting.SmoothShadow = Settings.Default.ProjectionSmoothShadow;

            slideFormatting.LineWrap = true;

            TextLayer lt = new TextLayer(slideFormatting)
            {
                MainText = text.ReplaceLineEndings(Environment.NewLine).Split(Environment.NewLine, StringSplitOptions.None)
            };
            lt.DrawBordersForDebugging = Settings.Default.DebugMode;
            return lt;
        }

        private void liedSuchenToolStripMenuItem_Click(object sender, EventArgs e)
        {
            SetWorkspacePanels(showForeground: true, showBackground: !splitContainerLayerContent.Panel2Collapsed);
            tabControlTextLayer.SelectedTabPage = tabPage1;
            timerElementHighlight.Tag = songSearchTextBox;
            timerElementHighlight.Start();
            songSearchTextBox.Text = "";
            songSearchTextBox.Focus();
        }

        private void toolStripMenuItem2_Click(object sender, EventArgs e)
        {
            WindowsShell.OpenUserGuide(this);
        }

        private void timerSearchBoxHL_Tick(object sender, EventArgs e)
        {
            ((Control)((Timer)sender).Tag).BackColor = SystemColors.Window;
            ((Timer)sender).Stop();
        }

        private void bildschirmeSuchenToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (!ProjectionManager.Instance.InitializeWindows() && Settings.Default.ProjectionScreenMode == ProjectionScreenMode.Automatic)
            {
                MessageBox.Show(StringResources.NoSecondScreenFoundUsingMainScreen, StringResources.Projection, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            }
        }

        private void listViewFavorites_Leave(object sender, EventArgs e)
        {
            if (((ListView)sender).SelectedIndices.Count > 0)
            {
                ((ListView)sender).Items[((ListView)sender).SelectedIndices[0]].Selected = false;
            }
        }

        private void listViewImageHistory_Leave_1(object sender, EventArgs e)
        {
            if (((ListView)sender).SelectedIndices.Count > 0)
            {
                ((ListView)sender).Items[((ListView)sender).SelectedIndices[0]].Selected = false;
            }
        }

        private void trackBarFadeTime_Scroll(object sender, EventArgs e)
        {
            labelFadeTime.Text = (trackBarFadeTime.Value * 0.5) + @" s";
            Settings.Default.ProjectionFadeTime = trackBarFadeTime.Value * 500;
        }

        private void trackBarFadeTimeLayer1_Scroll(object sender, EventArgs e)
        {
            labelFadeTimeLayer1.Text = (trackBarFadeTimeLayer1.Value * 0.5) + @" s";
            Settings.Default.ProjectionFadeTimeLayer1 = trackBarFadeTimeLayer1.Value * 500;
        }

        private void listViewSongHistory_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!_updatingSongHistory && listViewSongHistory.SelectedItem is LibrarySongRow row &&
                _songManager.SongList.TryGetValue(row.Key, out var song))
            {
                _songManager.CurrentSong = song;
                ShowCurrentSongDetails();
            }
        }

        #region Bible

        private int _bookIdx = -1, _chapterIdx = -1;
        private int _verseIdx = -1, _verseToIdx = -1;
        private int _chapterJumpIdx = -1, _verseJumpIdx = -1;
        private async void LoadBiblesInBackground()
        {
            if (_readingBibles)
            {
                _reloadBibleAfterReading = true;
                return;
            }

            _readingBibles = true;
            do
            {
                _reloadBibleAfterReading = false;
                _bibleReadStatus = "Buscando ediciones bíblicas…";
                _bibleReadPercent = null;
                RefreshSystemStatus();
                var progress = new Progress<(int Read, int Total)>(update =>
                {
                    if (!_readingBibles || _reloadBibleAfterReading || IsDisposed || update.Total == 0)
                        return;
                    _bibleReadStatus = $"Leyendo Biblias · {update.Read}/{update.Total}";
                    _bibleReadPercent = (int)(100L * update.Read / update.Total);
                    RefreshSystemStatus();
                });
                try
                {
                    await Task.Run(() => _bibleManager.LoadBibleInfo(progress));
                    if (!IsDisposed && !_reloadBibleAfterReading)
                        PopulateBibleList(_bibleManager);
                    _bibleReadStatus = null;
                }
                catch (Exception error)
                {
                    log.Error(error, "No se pudo cargar la biblioteca bíblica");
                    _bibleReadStatus = "Error al leer las Biblias";
                    if (!IsDisposed)
                        labelBibleSearchMsg.Text = "No se pudieron cargar las Biblias. Consulta el registro.";
                }
            }
            while (!IsDisposed && _reloadBibleAfterReading);
            _readingBibles = false;
            _bibleReadPercent = null;
            RefreshSystemStatus();
        }

        private void reloadBibles() => LoadBiblesInBackground();

        private void PopulateBibleList(BibleManager bibleManager)
        {
            var preferred = _pendingBibleEdition ??
                (comboBoxBible.EditValue is KeyValuePair<string, BibleManager.BibleItem> current
                    ? current.Key : Settings.Default.LastActiveBible);
            _pendingBibleEdition = null;
            comboBoxBible.EditValue = null;
            comboBoxBible.Properties.Items.Clear();
            foreach (var edition in bibleManager.BibleList)
                comboBoxBible.Properties.Items.Add(new ImageComboBoxItem(edition.Value.ToString(), edition));
            var keys = bibleManager.BibleList.Keys.ToList();
            var selected = keys.FindIndex(key => string.Equals(key, preferred, StringComparison.OrdinalIgnoreCase));
            if (selected < 0)
                selected = keys.IndexOf(ZefaniaBibleFiles.DefaultEditionId);
            if (comboBoxBible.Properties.Items.Count > 0)
                comboBoxBible.EditValue = comboBoxBible.Properties.Items[Math.Max(0, selected)].Value;
            searchTextBoxBible.Enabled = comboBoxBible.Properties.Items.Count > 0 && listBoxBibleBook.Properties.Items.Count > 0;
            log.Information("Ediciones bíblicas disponibles: {Ediciones}", bibleManager.BibleList.Count);
        }

        private void comboBoxBible_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateBiblePreview(null);
            listViewBibleVerses.DataSource = null;
            listBoxBibleChapter.Properties.Items.Clear();

            listBoxBibleBook.Properties.Items.Clear();

            searchTextBoxBible.Enabled = false;
            if (comboBoxBible.EditValue is KeyValuePair<string, BibleManager.BibleItem> bi)
            {
                if (bi.Value.Bible.Books == null && !_bibleManager.LoadBibleData(bi.Key))
                {
                    labelBibleSearchMsg.Text = "No se pudieron abrir los versículos de esta edición.";
                    return;
                }

                searchTextBoxBible.Enabled = true;
                labelBibleSearchMsg.Text = string.Empty;

                foreach (BibleBook bk in bi.Value.Bible.Books)
                {
                    listBoxBibleBook.Properties.Items.Add(bk);
                }

                if (_bookIdx >= 0 && _bookIdx < listBoxBibleBook.Properties.Items.Count)
                {
                    listBoxBibleBook.SelectedIndex = _bookIdx;
                }
            }

        }

        private void listBoxBibleBook_SelectedIndexChanged(object sender, EventArgs e)
        {
            buttonBibleTextShow.Enabled = false;
            UpdateBiblePreview(null);

            var bk = ((BibleBook)listBoxBibleBook.SelectedItem);
            if (bk == null)
            {
                return;
            }

            listViewBibleVerses.DataSource = null;

            listBoxBibleChapter.Properties.Items.Clear();

            foreach (BibleChapter cp in bk.Chapters)
            {
                listBoxBibleChapter.Properties.Items.Add(cp);
            }

            if (_chapterJumpIdx >= 0 && _chapterJumpIdx < listBoxBibleChapter.Properties.Items.Count)
            {
                listBoxBibleChapter.SelectedIndex = _chapterJumpIdx;
                _chapterJumpIdx = -1;
            }
            else if (_bookIdx == listBoxBibleBook.SelectedIndex && _chapterIdx >= 0 && listBoxBibleChapter.Properties.Items.Count > _chapterIdx)
            {
                listBoxBibleChapter.SelectedIndex = _chapterIdx;
            }

            _bookIdx = listBoxBibleBook.SelectedIndex;
        }

        private void listBoxBibleChapter_SelectedIndexChanged(object sender, EventArgs e)
        {
            buttonBibleTextShow.Enabled = false;
            UpdateBiblePreview(null);

            // Get number of selected chapter
            var cp = ((BibleChapter)listBoxBibleChapter.SelectedItem);
            if (cp == null)
            {
                return;
            }

            var selectingPassage = _selectingBiblePassage;
            _selectingBiblePassage = true;
            try
            {
                listViewBibleVerses.DataSource = cp.Verses.ToList();
                _bibleVerses.ClearSelection();
                var preferred = _verseJumpIdx >= 0 ? _verseJumpIdx
                    : _chapterIdx == listBoxBibleChapter.SelectedIndex ? _verseIdx : -1;
                if (_bibleVerses.IsDataRow(preferred))
                {
                    _bibleVerses.FocusedRowHandle = preferred;
                    _bibleVerses.SelectRow(preferred);
                    _bibleVerses.MakeRowVisible(preferred);
                }
                _verseJumpIdx = -1;
            }
            finally
            {
                _selectingBiblePassage = selectingPassage;
            }

            _chapterIdx = listBoxBibleChapter.SelectedIndex;
            UpdateSelectedBibleVerses();
        }

        private BibleVerseSelection SelectedBiblePassage()
        {
            var verses = _bibleVerses.GetSelectedRows().Select(_bibleVerses.GetRow).OfType<BibleVerse>()
                .OrderBy(verse => verse.Number).ToArray();
            return verses.Length == 0 ? null : new BibleVerseSelection(verses[0], verses[^1]);
        }

        private void UpdateSelectedBibleVerses()
        {
            if (_selectingBiblePassage)
                return;
            var passage = SelectedBiblePassage();
            buttonBibleTextShow.Enabled = buttonAddToBibleVerseList.Enabled = passage != null;
            UpdateBiblePreview(passage);
            if (passage == null)
                return;

            var rows = _bibleVerses.GetSelectedRows();
            _verseIdx = rows.Min();
            _verseToIdx = rows.Max();
            if (checkBoxBibleAutoShowVerse.Checked)
                displayBibleVerseSelection(passage);
        }

        private void buttonBibleTextShow_Click(object sender, EventArgs e)
        {
            if ((_preparedBiblePreview ?? SelectedBiblePassage()) is { } passage)
                displayBibleVerseSelection(passage);
        }

        private void displayBibleVerseSelection(BibleVerseSelection vs)
        {
            var bible = vs.Chapter.Book.Bible;
            List<string> copyrightItems = new List<string>
            {
                bible.Title
            };
            if (!string.IsNullOrEmpty(bible.Publisher)
                && bible.Publisher != "nobody")
            {
                copyrightItems.Add(bible.Publisher);
            }

            string title = vs.ToString();
            log.Information("Se seleccionó {Pasaje} de {Edicion} para proyectar", title, bible.Title);
            string text = vs.Text;

            // TODO Dedicated formatting for bible text
            SlideTextFormatting slideFormatting = new SlideTextFormatting();
            ISlideTextFormattingMapper<Settings> mapper = new SettingsSlideTextFormattingMapper();
            mapper.Map(Settings.Default, ref slideFormatting);
            slideFormatting.ScaleFontSize = Settings.Default.ProjectionFontScaling;
            slideFormatting.SmoothShadow = Settings.Default.ProjectionSmoothShadow;

            slideFormatting.LineWrap = true;

            TextLayer lt = new TextLayer(slideFormatting)
            {
                MainText = text.Split(new[] { Environment.NewLine }, StringSplitOptions.None),
                HeaderText = new[] { title },
                FooterText = copyrightItems.ToArray()
            };
            lt.DrawBordersForDebugging = Settings.Default.DebugMode;

            ProjectionManager.Instance.DisplayBibleText(lt);
        }

        private void buttonAddToBibleVerseList_Click(object sender, EventArgs e)
        {
            if (SelectedBiblePassage() is { } passage)
            {
                listViewBibleVerseList.Items.Add(new ListViewItem(passage.ToString()) { Tag = passage });
                _biblePassageTabs.SelectedTabPage = _preparedBiblePage;
                FitPreparedBibleColumn();
            }
        }

        private void buttonRemoveFromBibleVerseList_Click(object sender, EventArgs e)
        {
            if (listViewBibleVerseList.SelectedIndices.Count > 0)
                listViewBibleVerseList.Items.RemoveAt(listViewBibleVerseList.SelectedIndices[0]);
            buttonRemoveFromBibleVerseList.Enabled = listViewBibleVerseList.SelectedIndices.Count > 0;
            FitPreparedBibleColumn();
        }

        private bool _selectingBiblePassage;

        private void listViewBibleVerseList_SelectedIndexChanged(object sender, EventArgs e)
        {
            buttonRemoveFromBibleVerseList.Enabled = listViewBibleVerseList.SelectedItems.Count > 0;
            if (!buttonRemoveFromBibleVerseList.Enabled)
            {
                if (_preparedBiblePreview != null)
                    UpdateSelectedBibleVerses();
                return;
            }
            var verses = (BibleVerseSelection)listViewBibleVerseList.SelectedItems[0].Tag;
            foreach (ImageComboBoxItem item in comboBoxBible.Properties.Items)
            {
                var edition = (KeyValuePair<string, BibleManager.BibleItem>)item.Value;
                if (!ReferenceEquals(edition.Value.Bible, verses.Chapter.Book.Bible))
                    continue;

                _selectingBiblePassage = true;
                try
                {
                    comboBoxBible.EditValue = edition;
                }
                finally
                {
                    _selectingBiblePassage = false;
                }
                SelectBiblePassage(verses.Chapter.Book, verses.Chapter, verses.StartVerse, verses.EndVerse);
                return;
            }

            UpdateBiblePreview(verses);
            _preparedBiblePreview = verses;
            buttonBibleTextShow.Enabled = true;
            if (checkBoxBibleAutoShowVerse.Checked)
                displayBibleVerseSelection(verses);
        }

        private void searchTextBoxBible_TextChanged(object sender, EventArgs e)
        {
            if (comboBoxBible.EditValue is not KeyValuePair<string, BibleManager.BibleItem> edition)
                return;

            var result = _bibleManager.SearchPassage(edition.Value.Bible, searchTextBoxBible.Text);
            labelBibleSearchMsg.Text = result.Status == BibleManager.BiblePassageSearchStatus.NotFound
                ? "No se encontró el pasaje." : string.Empty;
            labelBibleSearchMsg.ForeColor = result.Status == BibleManager.BiblePassageSearchStatus.NotFound
                ? WorkspaceStyle.Warning : WorkspaceStyle.Ink;
            if (result.Status == BibleManager.BiblePassageSearchStatus.Found)
            {
                var passage = result.Passage;
                SelectBiblePassage(passage.Book, passage.Chapter, passage.Verse, passage.EndVerse);
            }
        }

        private void SelectBiblePassage(BibleBook book, BibleChapter chapter, BibleVerse start, BibleVerse end)
        {
            _selectingBiblePassage = true;
            try
            {
                listBoxBibleBook.SelectedItem = book;
                if (chapter != null)
                    listBoxBibleChapter.SelectedItem = chapter;
                if (start == null)
                    return;

                _bibleVerses.BeginSelection();
                try
                {
                    _bibleVerses.ClearSelection();
                    for (var row = 0; row < _bibleVerses.DataRowCount; row++)
                    {
                        if (_bibleVerses.GetRow(row) is not BibleVerse verse)
                            continue;
                        if (verse == start)
                        {
                            _bibleVerses.FocusedRowHandle = row;
                            _bibleVerses.MakeRowVisible(row);
                        }
                        if (verse.Number >= start.Number && verse.Number <= (end?.Number ?? start.Number))
                            _bibleVerses.SelectRow(row);
                    }
                }
                finally
                {
                    _bibleVerses.EndSelection();
                }
            }
            finally
            {
                _selectingBiblePassage = false;
            }

            UpdateSelectedBibleVerses();
        }

        #endregion Bible

        private void buttonToggleLayer2_Click(object sender, EventArgs e)
        {
            ProjectionManager.Instance.HideText();
        }

        private void buttonToggleLayer1_Click(object sender, EventArgs e)
        {
            ProjectionManager.Instance.HideImage();
        }

        private void titelToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Settings.Default.SongSearchMode = SongSearchMode.Title;
            titelToolStripMenuItem.Checked = true;
            titelUndTextToolStripMenuItem.Checked = false;
            SearchSongs(songSearchTextBox.Text);
        }

        private void titelUndTextToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Settings.Default.SongSearchMode = SongSearchMode.TitleAndText;
            titelToolStripMenuItem.Checked = false;
            titelUndTextToolStripMenuItem.Checked = true;
            SearchSongs(songSearchTextBox.Text);
        }

        private void toolStripButtonDataFolder_Click(object sender, EventArgs e)
        {
            WindowsShell.Open(Settings.Default.DataDirectory);
        }

        private void toolStripButtonToggleTranslationText_Click(object sender, EventArgs e)
        {
            if (_songManager.CurrentSong is not { } song)
                return;

            song.SwitchTextAndTranlation = !song.SwitchTextAndTranlation;
            toolStripButtonToggleTranslationText.Checked = song.SwitchTextAndTranlation;
        }

        private void openSongEditorToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if ((_librarySelection != null || listViewSetList.SelectedItems.Count > 0) && _songManager.CurrentSong != null)
            {
                String fn = _songManager.CurrentSong.Filename;
                GetSongEditor().OpenSong(fn);
            }
            ShowAndFocusSongEditor();
        }

        private void qaSpellingToolStripMenuItem_Click(object sender, EventArgs e)
        {
            _songManager.CurrentSong.Song.QualityIssues.Set(SongQualityAssuranceIndicator.Spelling, qaSpellingToolStripMenuItem.Checked);
            if (SaveCurrentSong())
            {
                UpdateQaButtonState();
            }
        }

        private void qaTranslationToolStripMenuItem_Click(object sender, EventArgs e)
        {
            _songManager.CurrentSong.Song.QualityIssues.Set(SongQualityAssuranceIndicator.Translation, qaTranslationToolStripMenuItem.Checked);
            if (SaveCurrentSong())
            {
                UpdateQaButtonState();
            }
        }

        private void qaImagesToolStripMenuItem_Click(object sender, EventArgs e)
        {
            _songManager.CurrentSong.Song.QualityIssues.Set(SongQualityAssuranceIndicator.Images, qaImagesToolStripMenuItem.Checked);
            if (SaveCurrentSong())
            {
                UpdateQaButtonState();
            }
        }

        private void qaSegmentationToolStripMenuItem_Click(object sender, EventArgs e)
        {
            _songManager.CurrentSong.Song.QualityIssues.Set(SongQualityAssuranceIndicator.Segmentation, qaSegmentationToolStripMenuItem.Checked);
            if (SaveCurrentSong())
            {
                UpdateQaButtonState();
            }
        }

        private bool SaveCurrentSong()
        {
            try
            {
                _songManager.SaveCurrentSong();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, StringResources.Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private void UpdateQaButtonState()
        {
            var song = _songManager.CurrentSong.Song;
            var hasIssues = !string.IsNullOrEmpty(song.Comment) || song.QualityIssues.Any();
            if (Ribbon?.Items[toolStripButtonQA.Name] is { } item)
                SetRibbonIcon(item, hasIssues ? WorkspaceIcon.Alert : WorkspaceIcon.Check);
        }

        /// <summary>
        /// Shows a dialog box for editing a song comment
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void qAcommentsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (_songManager.CurrentSong != null)
            {
                CommentDialog qd = new CommentDialog
                {
                    Comment = _songManager.CurrentSong.Song.Comment
                };
                qd.ShowDialog(this);
                if (qd.DialogResult == DialogResult.OK)
                {
                    _songManager.CurrentSong.Song.Comment = qd.Comment;
                    if (SaveCurrentSong())
                    {
                        UpdateQaButtonState();
                    }
                }
            }
            else
            {
                MessageBox.Show(StringResources.NoActiveSong);
            }
        }

        private void songDetailElement_PreviousSongClicked(object sender, SongSwitchEventArgs e)
        {
            if (e.Song != null)
            {
                int idx = listViewSetList.SelectedIndices[0];
                if (idx > 0)
                {
                    listViewSetList.Items[idx - 1].Selected = true;
                    songDetailElement.Focus();
                }
            }
        }

        private void songDetailElement_NextSongClicked(object sender, SongSwitchEventArgs e)
        {
            if (e.Song != null)
            {
                int idx = listViewSetList.SelectedIndices[0];
                if (idx < listViewSetList.Items.Count - 1)
                {
                    listViewSetList.Items[idx + 1].Selected = true;
                    songDetailElement.Focus();
                }
            }
        }

        private void buttonToggleSongViewMode_Click(object sender, EventArgs e)
        {
            UpdatePresenterSongViewModeButtons(SongViewMode.Structure);
            UpdatePresenterSongViewMode(SongViewMode.Structure);
        }

        private void toolStripMenuItemLogFile_Click(object sender, EventArgs e)
        {
            try
            {
                var file = AppLogging.LatestFile();
                if (file == null)
                {
                    MessageBox.Show(this, "Todavía no hay un archivo de registro disponible.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using var viewer = new TextFileViewer { FilePath = file, Text = "Registro de actividad de Presentador" };
                viewer.ShowDialog(this);
            }
            catch (Exception error)
            {
                log.Error(error, "No se pudo abrir el registro de actividad");
                MessageBox.Show(this, "No se pudo abrir el registro de actividad.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void cCLISongSelectDateiToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DoImportSong();
        }

        private void Importer_SongSaved(object sender, SongSavedEventArgs e)
        {
            UpdateSongListItem(e.FileName);
        }

        private void DoImportSong()
        {
            try
            {
                SongFileImporter importer = new SongFileImporter(Settings.Default, _songFiles);
                importer.SongSaved += Importer_SongSaved;
                importer.ImportDialog(this);
            }
            catch (Exception e)
            {
                MessageBox.Show(e.Message, StringResources.Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void textBoxWebVideoID_TextChanged(object sender, EventArgs e)
        {
            buttonPlayWebVideo.Enabled = textBoxWebVideoID.Text.Length > 0;
        }

        private void buttonPlayWebVideo_Click(object sender, EventArgs e)
        {
            string videoID = textBoxWebVideoID.Text;
            Uri uri = null;

            // YouTube
            if ((WebVideoService)comboBoxWebVideoService.SelectedItem == WebVideoService.YouTube)
            {
                // See API documentation at https://developers.google.com/youtube/player_parameters
                uri = new Uri("https://www.youtube.com/embed/" + videoID + "?autoplay=1&amp;controls=0&amp;modestbranding=1&amp;rel=0&amp;showinfo=0");
            }
            // Vimeo
            if ((WebVideoService)comboBoxWebVideoService.SelectedItem == WebVideoService.Vimeo)
            {
                // See API documentation at https://developer.vimeo.com/player/embedding
                uri = new Uri("https://player.vimeo.com/video/" + videoID + "?autoplay=1&badge=0&byline=0&portrait=0&title=0&api=0&player_id=Presentador");
            }

            if (uri != null)
            {
                buttonStopWebVideo.Enabled = true;
                ProjectionManager.Instance.DisplayWebsite(uri);
            }
        }

        private void buttonStopWebVideo_Click(object sender, EventArgs e)
        {
            buttonStopWebVideo.Enabled = false;
            ProjectionManager.Instance.HideWebsite();
        }

        private void comboBoxWebVideoService_SelectedIndexChanged(object sender, EventArgs e)
        {
            textBoxWebVideoID.Focus();
        }

        private void toolStripButtonChromaKeying_Click(object sender, EventArgs e)
        {
            ToggleChromaKeying(!toolStripButtonChromaKeying.Checked);
        }

        private void ToggleChromaKeying(bool enable)
        {
            ProjectionManager.Instance.ChromaKeyingEnabled = enable;
            ProjectionManager.Instance.RedrawLayers();
            toolStripButtonChromaKeying.Checked = enable;
        }

        private void toolStripMenuItemImportText_Click(object sender, EventArgs e)
        {
            TextImportDialog dlg = new TextImportDialog(Settings.Default);
            DialogResult result = dlg.ShowDialog(this);
            if (result == DialogResult.OK)
            {
                OpenSongInSongEditor(dlg.ImportedSong);
            }
        }

        private void toolStripMenuItemSongStatistics_Click(object sender, EventArgs e)
        {
            SongStatsticsViewer window = new SongStatsticsViewer(_songManager, _setlistStore);
            window.SongDoubleClicked += SongStatisticsViewer_SongDoubleClicked;
            window.Show();
        }

        private void SongStatisticsViewer_SongDoubleClicked(string title)
        {
            string key = _songManager.GetKeyByTitle(title);
            if (key != null && _songManager.SongList.TryGetValue(key, out var si))
            {
                GetSongEditor().OpenSong(si.Filename);
                ShowAndBringSongEditorToFront();
            }
        }

        private void toolStripMenuItemMetadataEditor_Click(object sender, EventArgs e)
        {
            using var window = new SongMetadataEditor(_songManager);
            window.ShowDialog(this);
            LoadSongList();
            RelinkSetlistSongs();
        }

        private void importImageToolStripMenuItem_Click(object sender, EventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog
            {
                Title = StringResources.ImportImages,
                Filter = StringResources.Images + @" (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png",
                Multiselect = true
            };
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                string dir = null;
                if (listViewDirectoryImages.Tag != null)
                {
                    dir = (string)listViewDirectoryImages.Tag;
                }
                foreach (string file in dlg.FileNames)
                {
                    if (File.Exists(file))
                    {
                        _imgManager.ImportImage(file, dir);
                    }
                }
                ReloadImageList();
            }
        }

        private void importBibleToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using var dlg = new OpenFileDialog
            {
                Title = "Importar una edición bíblica",
                Filter = "Biblias XML Zefania, OSIS o USFX (*.xml;*.osis;*.usfx)|*.xml;*.osis;*.usfx"
            };
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    _bibleManager.ImportFile(dlg.FileName);
                    log.Information("Se importó la edición bíblica {Archivo}", Path.GetFileName(dlg.FileName));
                    reloadBibles();
                }
                catch (Exception ex)
                {
                    log.Error(ex, "No se pudo importar la edición bíblica {Archivo}", dlg.FileName);
                    MessageBox.Show(ex.Message, StringResources.Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void vordergrundToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var showForeground = splitContainerLayerContent.Panel1Collapsed;
            SetWorkspacePanels(showForeground, !showForeground || !splitContainerLayerContent.Panel2Collapsed);
        }

        private void hintergrundToolStripMenuItem_Click(object sender, EventArgs e)
        {
            SetWorkspacePanels(!splitContainerLayerContent.Panel1Collapsed, splitContainerLayerContent.Panel2Collapsed);
        }

        private void SetWorkspacePanels(bool showForeground, bool showBackground)
        {
            splitContainerLayerContent.Panel1Collapsed = !showForeground && showBackground;
            splitContainerLayerContent.Panel2Collapsed = !showBackground;

            vordergrundToolStripMenuItem.Checked = !splitContainerLayerContent.Panel1Collapsed;
            hintergrundToolStripMenuItem.Checked = !splitContainerLayerContent.Panel2Collapsed;
            _restoreBackgroundPanelButton.Visible = splitContainerLayerContent.Panel2Collapsed;
        }

        private void buttonSongViewModeSequence_Click(object sender, EventArgs e)
        {
            UpdatePresenterSongViewModeButtons(SongViewMode.Sequence);
            UpdatePresenterSongViewMode(SongViewMode.Sequence);
        }

        private void UpdatePresenterSongViewModeButtons(SongViewMode mode)
        {
            StyleViewModeButtons(mode);
            songDetailElement.SongViewMode = mode;

            if (_songManager.CurrentSong != null)
            {
                ShowCurrentSongDetails();
            }
        }

        private void UpdatePresenterSongViewMode(SongViewMode mode)
        {
            Settings.Default.PresenterSongViewMode = mode;
            Settings.Default.Save();
        }

    }
}
