using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraGrid.Views.Grid;
using Presentador.Controls;
using Presentador.Manager;
using Presentador.Model;
using Presentador.Model.Song;
using Presentador.Persistence;
using Presentador.Properties;
using Presentador.Setlists;

namespace Presentador.Forms
{
    public partial class SongStatsticsViewer : DevExpress.XtraEditors.XtraForm
    {
        private static Serilog.ILogger log => Serilog.Log.ForContext(typeof(SongStatsticsViewer));

        private string _setlistDir;
        private readonly SongManager _songManager;
        private readonly ISetlistStore _setlistStore;

        private readonly GridView _view;

        public delegate void SongDoubleClick(string message);
        public event SongDoubleClick SongDoubleClicked;

        public SongStatsticsViewer(SongManager songManager, ISetlistStore setlistStore)
        {
            InitializeComponent();
            Padding = new Padding(8);
            listViewTable.Dock = DockStyle.Fill;
            statusStrip1.Dock = DockStyle.Bottom;
            var dates = new TableLayoutPanel
            {
                Dock = DockStyle.Top, AutoSize = true, ColumnCount = 4, RowCount = 1
            };
            dates.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            dates.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            dates.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            dates.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            labelStartDate.AutoSize = labelEndDate.AutoSize = true;
            labelStartDate.Anchor = labelEndDate.Anchor = AnchorStyles.Left;
            dateTimePickerStart.Dock = dateTimePickerEnd.Dock = DockStyle.Fill;
            dates.Controls.Add(labelStartDate, 0, 0);
            dates.Controls.Add(dateTimePickerStart, 1, 0);
            dates.Controls.Add(labelEndDate, 2, 0);
            dates.Controls.Add(dateTimePickerEnd, 3, 0);
            Controls.Add(dates);
            listViewTable.BringToFront();
            _view = WorkspaceStyle.CreateReadOnlyGrid(listViewTable);
            var labels = new ComponentResourceManager(typeof(SongStatsticsViewer));
            var title = _view.Columns.AddVisible(nameof(SongStatisticsItem.Title), labels.GetString("columnHeaderName.Text"));
            title.Width = 240;
            title.SortOrder = DevExpress.Data.ColumnSortOrder.Ascending;
            _view.Columns.AddVisible(nameof(SongStatisticsItem.Author), labels.GetString("columnHeaderAuthor.Text")).Width = 160;
            _view.Columns.AddVisible(nameof(SongStatisticsItem.CCLI), labels.GetString("columnHeaderCCLI.Text")).Width = 85;
            _view.Columns.AddVisible(nameof(SongStatisticsItem.Count), labels.GetString("columnHeaderNumber.Text")).Width = 65;
            var last = _view.Columns.AddVisible(nameof(SongStatisticsItem.LastUsed), labels.GetString("columnHeaderLatestUsed.Text"));
            last.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
            last.DisplayFormat.FormatString = "d";
            _view.RowCellClick += (_, _) => CopyFocusedTitle();
            _view.FocusedRowChanged += (_, _) =>
            {
                if (listViewTable.ContainsFocus)
                    CopyFocusedTitle();
            };
            _view.DoubleClick += (_, _) =>
            {
                if (_view.CalcHitInfo(listViewTable.PointToClient(MousePosition)).InRow &&
                    _view.GetFocusedRow() is SongStatisticsItem song)
                    SongDoubleClicked?.Invoke(song.Title);
            };
            _songManager = songManager;
            _setlistStore = setlistStore;
            _setlistDir = Settings.Default.DataDirectory + Path.DirectorySeparatorChar + Settings.Default.SetListDir;
        }

        private void SongStatsticsViewer_Load(object sender, EventArgs e)
        {
            var startTime = new DateTime(DateTime.Now.Year, 1, 1, 0, 0, 0);
            var endTime = DateTime.Now;

            dateTimePickerStart.DateTime = startTime;
            dateTimePickerEnd.DateTime = endTime;
        }

        private void PopulateTable(string setlistDir, DateTime startTime, DateTime endTime)
        {
            if (Directory.Exists(setlistDir))
            {
                listViewTable.DataSource = null;
                if (startTime.Date <= endTime.Date)
                {
                    Dictionary<string, SongStatisticsItem> entries = new Dictionary<string, SongStatisticsItem>();
                    var myFiles = Directory.EnumerateFiles(setlistDir, "*", SearchOption.AllDirectories)
                        .Where(SetlistFormats.Supports);
                    foreach (string f in myFiles)
                    {
                        var fileWriteTime = File.GetLastWriteTime(f);
                        if (startTime.Date <= fileWriteTime.Date && fileWriteTime.Date <= endTime.Date)
                        {
                            foreach (Song s in ReadSetListFile(f).DistinctBy(item => item.Title))
                            {
                                if (entries.ContainsKey(s.Title))
                                {
                                    entries[s.Title].Count++;
                                    if (fileWriteTime > entries[s.Title].LastUsed)
                                    {
                                        entries[s.Title].LastUsed = fileWriteTime;
                                    }
                                }
                                else
                                {
                                    entries.Add(s.Title, new SongStatisticsItem()
                                    {
                                        Title = s.Title,
                                        Count = 1,
                                        LastUsed = fileWriteTime,
                                        CCLI = s.CcliIdentifier,
                                        Author = s.Authors.ToString()
                                    });
                                }
                            }
                        }
                    }

                    listViewTable.DataSource = entries.Values.ToList();
                    toolStripStatusLabelSongs.Text = string.Format(StringResources.SongsCount, entries.Count);
                    toolStripStatusLabelTimeRange.Text = string.Format(StringResources.TimeRangeFromTo, startTime.ToString("d"), endTime.ToString("d"));
                }
                else
                {
                    toolStripStatusLabelSongs.Text = string.Format(StringResources.SongsCount, 0);
                    toolStripStatusLabelTimeRange.Text = string.Format(StringResources.InvalidTimeRange);
                }
            }
        }

        private List<Song> ReadSetListFile(string fileName)
        {
            List<Song> list = new List<Song>();
            try
            {
                Setlist sl = _setlistStore.Read(fileName);
                if (sl.Items.Count > 0)
                {
                    foreach (var i in sl.Items)
                    {
                        var key = _songManager.GetKeyByTitle(i);
                        if (key != null)
                        {
                            var s = _songManager.SongList[key].Song;
                            list.Add(s);
                        }
                        else
                        {
                            list.Add(new Song()
                            {
                                Title = i
                            });
                            log.Warning("La canción {Titulo} de la lista {Archivo} no está en la biblioteca", i, fileName);
                        }
                    }
                }
            }
            catch (Exception err)
            {
                log.Error(err, "No se pudo leer la lista {Archivo}", fileName);
            }
            return list;
        }

        private void DateRangeChanged(object sender, EventArgs e)
        {
            if (dateTimePickerStart.EditValue is DateTime start && dateTimePickerEnd.EditValue is DateTime end)
                PopulateTable(_setlistDir, start, end);
        }

        private void CopyFocusedTitle()
        {
            if (_view.GetFocusedRow() is SongStatisticsItem { Title.Length: > 0 } song)
            {
                Clipboard.SetText(song.Title);
                ShowNotification(string.Format(StringResources.CopiedIntoClipBoard, song.Title));
            }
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

    }

    class SongStatisticsItem
    {
        public string Title { get; init; }
        public string Author { get; set; }
        public string CCLI { get; set; }
        public int Count { get; set; }
        public DateTime LastUsed { get; set; }
    }

}
