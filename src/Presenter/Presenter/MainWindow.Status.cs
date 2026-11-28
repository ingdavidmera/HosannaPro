using System.Drawing;
using System.Windows.Forms;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using Presentador.Controls;

namespace Presentador;

public partial class MainWindow
{
    private LabelControl _projectionStatus;
    private LabelControl _taskStatus;
    private LabelControl _libraryStatus;
    private ProgressBarControl _taskProgress;
    private MarqueeProgressBarControl _taskMarquee;
    private bool _readingBibles;
    private bool _reloadBibleAfterReading;
    private int? _bibleReadPercent;
    private string _bibleReadStatus;
    private string _startupStatus;

    private void ArrangeSystemStatus()
    {
        var bar = new PanelControl
        {
            Name = "systemStatusBar",
            Dock = DockStyle.Bottom,
            Height = 33,
            Padding = new Padding(6, 3, 6, 3)
        };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Color.Transparent };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _projectionStatus = new LabelControl
        {
            Name = "projectionStatus",
            Anchor = AnchorStyles.Left,
            Padding = new Padding(6, 2, 6, 2)
        };
        _projectionStatus.Appearance.Font = WorkspaceStyle.BodyFont;
        _taskStatus = new LabelControl
        {
            Name = "systemTaskStatus",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Margin = new Padding(8, 0, 4, 0)
        };
        _taskStatus.Appearance.TextOptions.Trimming = Trimming.EllipsisCharacter;
        _taskStatus.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        _libraryStatus = new LabelControl { Name = "libraryStatus", Anchor = AnchorStyles.Right, Margin = new Padding(8, 0, 2, 0) };
        _taskProgress = new ProgressBarControl
        {
            Name = "systemTaskProgress",
            AccessibleName = "Avance de la tarea",
            Dock = DockStyle.Fill
        };
        _taskProgress.Properties.ShowTitle = true;
        _taskMarquee = new MarqueeProgressBarControl
        {
            Name = "systemTaskMarquee",
            AccessibleName = "Tarea en curso",
            Dock = DockStyle.Fill
        };
        var progress = new Panel { Width = 122, Height = 15, Margin = new Padding(3, 0, 3, 0), Anchor = AnchorStyles.None };
        progress.Controls.AddRange([_taskProgress, _taskMarquee]);
        layout.Controls.Add(_projectionStatus, 0, 0);
        layout.Controls.Add(_taskStatus, 1, 0);
        layout.Controls.Add(progress, 2, 0);
        layout.Controls.Add(_libraryStatus, 3, 0);
        bar.Controls.Add(layout);
        Controls.Add(bar);
        bar.SendToBack();
        RefreshSystemStatus();
    }

    private void RefreshSystemStatus()
    {
        if (_taskStatus == null || IsDisposed || Disposing)
            return;

        var text = _startupStatus ?? _bibleReadStatus ?? "Listo";
        var active = _startupStatus != null || _readingBibles;
        var percent = _startupStatus == null ? _bibleReadPercent : null;
        if (_folderAnalysis is { IsRunning: true })
        {
            text = _folderAnalysis.Status;
            active = true;
            percent = _folderAnalysis.Percent;
        }
        else if (!active && !string.IsNullOrEmpty(_folderAnalysis?.Status))
        {
            text = _folderAnalysis.Status;
        }
        if (_timedTextPanel?.AnalysisStatus is { } audio)
        {
            text = "Audio · " + audio.Stage;
            active = true;
            percent = audio.Percent;
        }

        if (_taskStatus.Text != text)
            _taskStatus.Text = _taskStatus.ToolTip = text;
        _taskProgress.Position = percent ?? 0;
        _taskProgress.Parent.Visible = active;
        _taskProgress.Visible = active && percent.HasValue;
        _taskMarquee.Visible = active && !percent.HasValue;
        _libraryStatus.Text = $"{_songManager.SongList.Count} canciones · {_bibleManager.BibleList.Count} Biblias";
    }
}
