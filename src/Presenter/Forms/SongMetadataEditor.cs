using System;
using System.ComponentModel;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors.Controls;
using Presentador.Manager;
using Presentador.Model.Song;
using Presentador.Properties;

namespace Presentador.Forms
{
    public partial class SongMetadataEditor : DevExpress.XtraEditors.XtraForm
    {
        private static Serilog.ILogger log => Serilog.Log.ForContext(typeof(SongMetadataEditor));

        private readonly SongManager _songManager;
        private const string SongKeyColumn = "SongKey";
        private static readonly string[] MetadataColumns =
        [
            "ColumnSongName", "ColumnAuthor", "ColumnCCLI", "ColumnCopyright", "ColumnSongBook",
            "ColumnPublisher", "ColumnRightsManagement"
        ];

        public SongMetadataEditor(SongManager songManager)
        {
            InitializeComponent();
            metadataGrid.Dock = DockStyle.Fill;
            statusStrip1.Dock = DockStyle.Bottom;
            metadataGrid.BringToFront();
            var resources = new ComponentResourceManager(typeof(SongMetadataEditor));
            foreach (var name in MetadataColumns)
            {
                var column = metadataView.Columns.AddVisible(name, resources.GetString(name + ".HeaderText") ?? name);
                if (resources.GetObject(name + ".Width") is int width)
                    column.Width = width;
            }
            _songManager = songManager;
            WindowState = Settings.Default.MetaDataEditorWindowState;
            if (WindowState == FormWindowState.Normal && Settings.Default.MetaDataEditorWindowSize.Width > 0 && Settings.Default.MetaDataEditorWindowSize.Height > 0)
            {
                Size = Settings.Default.MetaDataEditorWindowSize;
            }
        }

        private void SongMetadataEditor_Load(object sender, EventArgs e)
        {
            var table = new DataTable();
            table.Columns.Add(SongKeyColumn, typeof(string));
            foreach (var column in MetadataColumns)
                table.Columns.Add(column, typeof(string));

            foreach (var (key, item) in _songManager.SongList)
            {
                var row = table.NewRow();
                row[SongKeyColumn] = key;
                var values = MetadataCells(item.Song);
                for (var column = 0; column < values.Length; column++)
                    row[MetadataColumns[column]] = values[column] ?? string.Empty;
                table.Rows.Add(row);
            }
            metadataGrid.DataSource = table;
            toolStripStatusLabelSongs.Text = string.Format(StringResources.SongsCount, table.Rows.Count);
            metadataView.BestFitColumns();
            var widths = Settings.Default.MetaDataEditorColumnWidths;
            for (int index = 0; widths != null && index < Math.Min(widths.Length, MetadataColumns.Length); index++)
                metadataView.Columns[MetadataColumns[index]].Width = widths[index];
        }

        private void ShowNotification(string text)
        {
            timerNotification.Stop();
            toolStripStatusLabelNotification.Text = text;
            timerNotification.Start();
        }

        private void timerNotification_Tick(object sender, EventArgs e)
        {
            toolStripStatusLabelNotification.Text = string.Empty;
            timerNotification.Stop();
        }

        private string FocusedSongKey() => metadataView.GetFocusedDataRow()?[SongKeyColumn] as string;

        private void metadataView_ShowingEditor(object sender, CancelEventArgs e)
        {
            if (FocusedSongKey() is { } key && !_songManager.SongList[key].Plugin.IsWritingSupported())
            {
                e.Cancel = true;
                ShowNotification("Formato de solo lectura. Guarda una copia editable desde el editor.");
            }
        }

        private void metadataView_ValidatingEditor(object sender, BaseContainerValidateEditorEventArgs e)
        {
            var key = FocusedSongKey();
            var column = Array.IndexOf(MetadataColumns, metadataView.FocusedColumn?.FieldName);
            if (key == null || column < 0)
                return;

            var song = _songManager.SongList[key].Song;
            var before = (song.Title, song.Authors, song.CcliIdentifier, song.Copyright,
                song.SongBooks, song.Publisher, song.RightsManagement);
            var value = e.Value?.ToString()?.Trim() ?? string.Empty;
            e.Value = value;
            if (value == (MetadataCells(song)[column] ?? string.Empty))
                return;

            try
            {
                switch (column)
                {
                    case 0:
                        if (value.Length == 0)
                            throw new ArgumentException("El título de la canción es obligatorio.");
                        song.Title = value;
                        break;
                    case 1:
                        song.Authors = new SongAuthors();
                        song.Authors.FromString(value);
                        break;
                    case 2: song.CcliIdentifier = value; break;
                    case 3: song.Copyright = value; break;
                    case 4:
                        song.SongBooks = new SongBooks();
                        song.SongBooks.FromString(value);
                        break;
                    case 5: song.Publisher = value; break;
                    case 6: song.RightsManagement = value; break;
                }

                _songManager.SaveSong(key);
                e.Value = MetadataCells(song)[column] ?? string.Empty;
                ShowNotification(string.Format(StringResources.SongHasBeenUpdated, song.Title));
            }
            catch (Exception error)
            {
                (song.Title, song.Authors, song.CcliIdentifier, song.Copyright, song.SongBooks,
                    song.Publisher, song.RightsManagement) = before;
                log.Warning(error, "No se pudieron guardar los metadatos de la canción.");
                e.Valid = false;
                e.ErrorText = "No se guardaron los cambios. " + error.Message;
            }
        }

        private static string[] MetadataCells(Song song) =>
            [song.Title, song.Authors.ToString(), song.CcliIdentifier, song.Copyright,
                song.SongBooks.ToString(), song.Publisher, song.RightsManagement];

        private void SongMetadataEditor_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (metadataView.ActiveEditor != null && !metadataView.PostEditor())
            {
                e.Cancel = true;
                return;
            }

            Settings.Default.MetaDataEditorWindowState = WindowState;
            if (WindowState == FormWindowState.Normal)
            {
                Settings.Default.MetaDataEditorWindowSize = Size;
            }
            Settings.Default.MetaDataEditorColumnWidths = MetadataColumns.Select(name => metadataView.Columns[name].Width).ToArray();
            Settings.Default.Save();
        }
    }
}
