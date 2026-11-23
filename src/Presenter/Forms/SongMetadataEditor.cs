using Presentador.Manager;
using Presentador.Properties;
using Presentador.Model.Song;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Forms;

namespace Presentador.Forms
{
    public partial class SongMetadataEditor : Form
    {
        private static Serilog.ILogger log => Serilog.Log.ForContext(typeof(SongMetadataEditor));

        private readonly SongManager _songManager;

        public SongMetadataEditor(SongManager songManager)
        {
            InitializeComponent();
            _songManager = songManager;
            WindowState = Settings.Default.MetaDataEditorWindowState;
            if (WindowState == FormWindowState.Normal && Settings.Default.MetaDataEditorWindowSize.Width > 0 && Settings.Default.MetaDataEditorWindowSize.Height > 0)
            {
                Size = Settings.Default.MetaDataEditorWindowSize;
            }
        }

        private void SongStatsticsViewer_Load(object sender, EventArgs e)
        {
            int i = 0;
            foreach (var s in _songManager.SongList)
            {
                DataGridViewRow row = new DataGridViewRow();
                row.CreateCells(dataGridView1);
                row.Tag = s.Key;
                PopulateMetadata(row, s.Value.Song);
                row.ReadOnly = !s.Value.Plugin.IsWritingSupported();
                if (row.ReadOnly)
                    row.Cells[0].ToolTipText = "Formato de solo lectura. Guarda una copia editable desde el editor.";
                dataGridView1.Rows.Add(row);
                i++;
            }
            toolStripStatusLabelSongs.Text = string.Format(StringResources.SongsCount, i);
            dataGridView1.AutoResizeColumns(DataGridViewAutoSizeColumnsMode.AllCells);
            SetColumnWidths(Settings.Default.MetaDataEditorColumnWidths);

            dataGridView1.ColumnWidthChanged += dataGridView1_ColumnWidthChanged;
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

        private void dataGridView1_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            var row = dataGridView1.Rows[e.RowIndex];
            var key = (string)row.Tag;
            var song = _songManager.SongList[key].Song;
            var before = (song.Title, song.Authors, song.CcliIdentifier, song.Copyright,
                song.SongBooks, song.Publisher, song.RightsManagement);
            var value = row.Cells[e.ColumnIndex].Value?.ToString()?.Trim() ?? string.Empty;
            if (value == (MetadataCells(song)[e.ColumnIndex] ?? string.Empty))
                return;

            try
            {
                switch (e.ColumnIndex)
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
                PopulateMetadata(row, song);
                ShowNotification(string.Format(StringResources.SongHasBeenUpdated, song.Title));
            }
            catch (Exception error)
            {
                (song.Title, song.Authors, song.CcliIdentifier, song.Copyright, song.SongBooks,
                    song.Publisher, song.RightsManagement) = before;
                PopulateMetadata(row, song);
                log.Warning(error, "No se pudieron guardar los metadatos de la canción.");
                MessageBox.Show(this, "No se guardaron los cambios." + Environment.NewLine + error.Message,
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static string[] MetadataCells(Song song) =>
            [song.Title, song.Authors.ToString(), song.CcliIdentifier, song.Copyright,
                song.SongBooks.ToString(), song.Publisher, song.RightsManagement];

        private static void PopulateMetadata(DataGridViewRow row, Song song)
        {
            var values = MetadataCells(song);
            for (var column = 0; column < values.Length; column++)
                row.Cells[column].Value = values[column];
        }

        private void SongMetadataEditor_FormClosing(object sender, FormClosingEventArgs e)
        {
            Settings.Default.MetaDataEditorWindowState = WindowState;
            if (WindowState == FormWindowState.Normal)
            {
                Settings.Default.MetaDataEditorWindowSize = Size;
            }
            Settings.Default.Save();
        }

        private int[] GetColumWidths()
        {
            List<int> widths = new List<int>();
            foreach (DataGridViewColumn col in dataGridView1.Columns)
            {
                widths.Add(col.Width);
            }
            return widths.ToArray();
        }

        private void SetColumnWidths(int[] widths)
        {
            if (widths != null && widths.Length > 0)
            {
                for (int i = 0; i < Math.Min(widths.Length, dataGridView1.Columns.Count); i++)
                {
                    dataGridView1.Columns[i].Width = widths[i];
                }
            }
        }

        private void dataGridView1_ColumnWidthChanged(object sender, DataGridViewColumnEventArgs e)
        {
            Settings.Default.MetaDataEditorColumnWidths = GetColumWidths();
        }
    }
}
