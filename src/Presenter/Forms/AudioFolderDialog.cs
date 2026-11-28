using System;
using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Presentador.Controls;
using Presentador.Projection;

namespace Presentador.Forms;

internal sealed class AudioFolderDialog : XtraForm
{
    private readonly AudioFolderAnalysis _analysis;
    private readonly TextEdit _folder = new() { Dock = DockStyle.Fill, Name = "audioFolderPath", AccessibleName = "Carpeta de audios" };
    private readonly LabelControl _summary = new() { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
    private readonly SimpleButton _choose = new() { Text = "Elegir carpeta…", Dock = DockStyle.Fill };
    private readonly SimpleButton _start = new() { Text = "Analizar carpeta", Name = "startAudioFolderAnalysis" };
    private readonly SimpleButton _cancel = new() { Text = "Cancelar análisis", Name = "cancelAudioFolderAnalysis" };

    public AudioFolderDialog(AudioFolderAnalysis analysis, string defaultFolder)
    {
        _analysis = analysis;
        Text = "Análisis de audios por carpeta";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(780, 395);
        MinimumSize = new Size(560, 300);
        Padding = new Padding(12);

        _folder.Properties.ReadOnly = true;
        _folder.EditValue = string.IsNullOrEmpty(analysis.Folder) ? defaultFolder : analysis.Folder;
        _folder.Properties.NullValuePrompt = "Selecciona una carpeta con archivos MP3, MP4 o M4A";
        WorkspaceStyle.StyleCommandButton(_choose, WorkspaceIcon.Folder, _choose.Text);
        _choose.Click += (_, _) => ChooseFolder();

        var grid = new GridControl { Dock = DockStyle.Fill, Name = "audioFolderGrid", AccessibleName = "Estado de cada audio" };
        var view = new GridView(grid);
        grid.MainView = view;
        view.OptionsBehavior.Editable = false;
        view.OptionsBehavior.AutoPopulateColumns = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.ShowIndicator = false;
        view.OptionsCustomization.AllowGroup = false;
        view.Columns.AddVisible(nameof(AudioFolderItem.Name), "Archivo").Width = 230;
        view.Columns.AddVisible(nameof(AudioFolderItem.Status), "Estado").Width = 95;
        var progress = view.Columns.AddVisible(nameof(AudioFolderItem.Percent), "Avance");
        progress.Width = 66;
        progress.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        progress.DisplayFormat.FormatString = "0'%'";
        view.Columns.AddVisible(nameof(AudioFolderItem.Detail), "Detalle").Width = 300;
        grid.DataSource = analysis.Items;

        var actions = WorkspaceStyle.CreateCommandBar("audioFolderActions", DockStyle.Fill);
        actions.FlowDirection = FlowDirection.RightToLeft;
        var close = new SimpleButton { Text = "Cerrar" };
        WorkspaceStyle.StyleCommandButton(close, WorkspaceIcon.Close, close.Text);
        WorkspaceStyle.StyleCommandButton(_cancel, WorkspaceIcon.Stop, _cancel.Text);
        WorkspaceStyle.StyleCommandButton(_start, WorkspaceIcon.Play, _start.Text);
        actions.Controls.AddRange([close, _cancel, _start]);
        close.Click += (_, _) => Close();
        _cancel.Click += (_, _) => _analysis.Cancel();
        _start.Click += async (_, _) => await _analysis.StartAsync(_folder.Text);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 27));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(_folder, 0, 0);
        layout.Controls.Add(_choose, 1, 0);
        layout.Controls.Add(_summary, 0, 1);
        layout.Controls.Add(grid, 0, 2);
        layout.Controls.Add(actions, 0, 3);
        layout.SetColumnSpan(_summary, 2);
        layout.SetColumnSpan(grid, 2);
        layout.SetColumnSpan(actions, 2);
        Controls.Add(layout);

        _analysis.Changed += AnalysisChanged;
        Disposed += (_, _) => _analysis.Changed -= AnalysisChanged;
        RefreshStatus();
    }

    private void ChooseFolder()
    {
        using var dialog = new XtraFolderBrowserDialog
        {
            Description = "Elige la carpeta de audios",
            SelectedPath = _folder.Text,
            ShowNewFolderButton = false
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;
        _folder.Text = dialog.SelectedPath;
        RefreshStatus();
    }

    private void AnalysisChanged(object sender, EventArgs args) => RefreshStatus();

    private void RefreshStatus()
    {
        _choose.Enabled = !_analysis.IsRunning;
        _start.Enabled = !_analysis.IsRunning && !string.IsNullOrWhiteSpace(_folder.Text);
        _cancel.Enabled = _analysis.IsRunning;
        _summary.Text = string.IsNullOrEmpty(_analysis.Status)
            ? "Los subtítulos detectados quedan disponibles al abrir cada audio."
            : _analysis.Status;
        _summary.ToolTip = _summary.Text;
    }
}
