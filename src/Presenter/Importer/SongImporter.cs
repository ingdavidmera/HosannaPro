using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using Presentador.Controls;
using Presentador.Model.Song;
using Presentador.Persistence;
using Presentador.Persistence.PraiseBox;
using Presentador.Persistence.WorshipSystem;
using Presentador.Properties;
using Presentador.Template;
using Presentador.Util;

namespace Presentador.Importer
{
    public partial class SongImporter : DevExpress.XtraEditors.XtraForm
    {
        private readonly ImportFormat _format;

        private readonly Settings _settings;
        private readonly BindingList<ImportRow> _songs = [];
        private readonly GridView _songView;

        /// <summary>
        /// List of songs to be opened in the editor
        /// </summary>
        public List<string> OpenInEditor { get; private set; }

        /// <summary>
        /// Imports songs from other systems
        /// </summary>
        /// <param name="settings"></param>
        /// <param name="importFormat">Import type</param>
        private readonly ISongFiles _songFiles;

        public SongImporter(Settings settings, ISongFiles songFiles, ImportFormat importFormat)
        {
            _songFiles = songFiles;
            _settings = settings;
            _format = importFormat;
            OpenInEditor = new List<string>();
            InitializeComponent();
            _songView = WorkspaceStyle.CreateReadOnlyGrid(listViewSongs);
            _songView.OptionsBehavior.Editable = true;
            var include = _songView.Columns.AddVisible(nameof(ImportRow.Include), "Importar");
            include.Width = 62;
            include.OptionsColumn.FixedWidth = true;
            _songView.Columns.AddVisible(nameof(ImportRow.Title), "Canción").OptionsColumn.AllowEdit = false;
            _songView.FocusedRowChanged += (_, _) => UpdateSongDetails();
            var details = WorkspaceStyle.CreateReadOnlyGrid(listViewDetails);
            details.Columns.AddVisible(nameof(SlideRow.Part), "Parte").Width = 100;
            details.Columns.AddVisible(nameof(SlideRow.Text), "Texto").Width = 265;
            listViewSongs.DataSource = _songs;
            Padding = new Padding(10);
            MinimumSize = SizeFromClientSize(new System.Drawing.Size(600, 330));
            listViewSongs.Dock = listViewDetails.Dock = DockStyle.Fill;
            label1.Dock = label2.Dock = DockStyle.Top;
            label1.AutoSize = label2.AutoSize = true;
            var selection = WorkspaceStyle.CreateCommandBar("songImportSelection", DockStyle.Top);
            WorkspaceStyle.SizeCommandButton(buttonSelAll);
            WorkspaceStyle.SizeCommandButton(buttonDSelAll);
            selection.Controls.AddRange([buttonSelAll, buttonDSelAll]);
            var songs = new Panel { Dock = DockStyle.Fill };
            songs.Controls.AddRange([listViewSongs, selection, label1]);
            var preview = new Panel { Dock = DockStyle.Fill };
            preview.Controls.AddRange([listViewDetails, label2]);
            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
            body.Controls.Add(songs, 0, 0);
            body.Controls.Add(preview, 1, 0);
            checkBoxUseEditor.Dock = DockStyle.Bottom;
            checkBoxUseEditor.AutoSize = true;
            Controls.Add(body);
            body.BringToFront();
            WorkspaceStyle.AddDialogActions(this, buttonCancel, buttonImport);
        }

        private void PraiseBoxImporter_Load(object sender, EventArgs e)
        {
            switch (_format)
            {
                case ImportFormat.PraiseBox:
                    LoadPraiseBoxFile();
                    break;
                case ImportFormat.WorshipSystem:
                    LoadWorshipSystemFile();
                    break;
                default:
                    MessageBox.Show(StringResources.Sorry + "! " + StringResources.NoSongImporterAvailable,
                        StringResources.SongImporter, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    DialogResult = DialogResult.Cancel;
                    Close();
                    return;
            }
        }

        private void UpdateSongDetails()
        {
            listViewDetails.DataSource = _songView.GetFocusedRow() is ImportRow row
                ? row.Song.Parts.SelectMany(part => part.Slides.Select(slide => new SlideRow(part.Caption, slide.GetOneLineText()))).ToArray()
                : null;
        }

        private void buttonSelAll_Click(object sender, EventArgs e)
        {
            SetAll(true);
        }

        private void buttonDSelAll_Click(object sender, EventArgs e)
        {
            SetAll(false);
        }

        private void SetAll(bool include)
        {
            _songView.CloseEditor();
            foreach (var row in _songs)
                row.Include = include;
            _songView.RefreshData();
        }

        private void buttonImport_Click(object sender, EventArgs e)
        {
            SongTemplateMapper stm = new SongTemplateMapper(_settings);

            List<String> filesToOpen = new List<string>();
            var destination = SettingsUtil.GetSongDirPath(_settings);
            int cnt = 0;
            _songView.CloseEditor();
            _songView.UpdateCurrentRow();
            foreach (var row in _songs.Where(row => row.Include))
            {
                Song sng = row.Song;
                stm.ApplyFormattingFromSettings(sng);
                foreach (var part in sng.Parts)
                    foreach (var slide in part.Slides)
                    {
                        slide.Background ??= stm.GetDefaultBackground();
                    }

                ISongFilePlugin filePlugin = _songFiles.Writers.First();
                var fileName = Path.Combine(destination, FileUtils.SongFileName(sng.Title) + filePlugin.GetFileExtension());
                if (File.Exists(fileName) && XtraMessageBox.Show(this,
                    string.Format(StringResources.SongExistsAlready, sng.Title) + " " + StringResources.Overwrite + "?",
                    StringResources.SongImporter, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    continue;

                try
                {
                    _songFiles.Save(sng, fileName, filePlugin);
                    filesToOpen.Add(fileName);
                    cnt++;
                }
                catch (Exception error)
                {
                    XtraMessageBox.Show(this, $"No se pudo guardar «{sng.Title}»." + Environment.NewLine + error.Message,
                        StringResources.SongImporter, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            if (cnt > 0)
            {
                MessageBox.Show(string.Format(StringResources.SongsImported, cnt), StringResources.SongImporter,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                if (checkBoxUseEditor.Checked)
                {
                    foreach (var f in filesToOpen)
                    {
                        OpenInEditor.Add(f);
                    }
                }

                DialogResult = DialogResult.OK;
            }
            Close();
        }

        private void buttonCancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
        }

        private void LoadPraiseBoxFile()
        {
            using var dlg = new XtraOpenFileDialog
            {
                Title = StringResources.OpenPraiseBoxDatabase,
                Filter = StringResources.OpenPraiseBoxDatabase + @" (*.pbd)|*.pbd|" + StringResources.AllFiles + @" (*.*)|*.*"
            };

            if (dlg.ShowDialog() == DialogResult.OK)
            {
                String filename = dlg.FileName;
                ISongImporter importer = new PraiseBoxDatabaseImporter();
                try
                {
                    foreach (Song sng in importer.ImportFromFile(filename))
                    {
                        _songs.Add(new ImportRow(sng));
                    }
                    UpdateSongDetails();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(StringResources.Sorry + "! " + ex.Message, StringResources.DatabaseError,
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    DialogResult = DialogResult.Cancel;
                    Close();
                }
            }
            else
            {
                Close();
            }
        }

        private void LoadWorshipSystemFile()
        {
            using var dlg = new XtraOpenFileDialog
            {
                Title = StringResources.OpenWorshipSystemDatabase,
                Filter = StringResources.OpenWorshipSystemDatabase + @" (*.mdb)|*.mdb|" + StringResources.AllFiles + @" (*.*)|*.*"
            };

            if (dlg.ShowDialog() == DialogResult.OK)
            {
                String filename = dlg.FileName;
                ISongImporter importer = new WorshipSystemDatabaseImporter();
                try
                {
                    foreach (Song sng in importer.ImportFromFile(filename))
                    {
                        _songs.Add(new ImportRow(sng));
                    }
                    UpdateSongDetails();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(StringResources.Sorry + "! " + ex.Message, StringResources.DatabaseError,
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    DialogResult = DialogResult.Cancel;
                    Close();
                }
            }
            else
            {
                Close();
            }

        }

        private sealed class ImportRow(Song song)
        {
            public Song Song { get; } = song;
            public string Title => Song.Title;
            public bool Include { get; set; } = true;
        }

        private sealed record SlideRow(string Part, string Text);
    }
}
