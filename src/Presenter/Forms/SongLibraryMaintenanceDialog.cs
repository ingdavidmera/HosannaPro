using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Presentador.Controls;
using Presentador.Manager;

namespace Presentador.Forms;

internal sealed class SongLibraryMaintenanceDialog : XtraForm
{
    private readonly Func<SongLibraryReview> _review;
    private readonly Action _rescan;
    private readonly string _directory;
    private readonly Label _summary;
    private readonly GridControl _issues;
    private readonly GridView _issuesView;
    private readonly SimpleButton _edit;

    public SongLibraryMaintenanceDialog(string directory, Func<SongLibraryReview> review, Action rescan)
    {
        _directory = directory;
        _review = review;
        _rescan = rescan;
        Text = "Mantenimiento de la biblioteca";
        Name = "songLibraryMaintenance";
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = WorkspaceStyle.BodyFont;
        BackColor = WorkspaceStyle.Surface;
        ClientSize = new Size(770, 420);
        MinimumSize = new Size(610, 340);
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14),
            ColumnCount = 1,
            RowCount = 3
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _summary = new Label
        {
            Dock = DockStyle.Fill,
            Name = "maintenanceSummary",
            Font = WorkspaceStyle.HeadingFont,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = WorkspaceStyle.Ink
        };

        _issues = new GridControl
        {
            Dock = DockStyle.Fill,
            Name = "maintenanceIssues",
            AccessibleName = "Observaciones de la biblioteca"
        };
        _issuesView = new GridView(_issues);
        _issues.MainView = _issuesView;
        _issuesView.OptionsBehavior.Editable = false;
        _issuesView.OptionsBehavior.AutoPopulateColumns = false;
        _issuesView.OptionsSelection.EnableAppearanceFocusedCell = false;
        _issuesView.OptionsView.ShowGroupPanel = false;
        _issuesView.OptionsView.ShowIndicator = false;
        _issuesView.OptionsView.ShowAutoFilterRow = true;
        _issuesView.Columns.AddVisible(nameof(IssueRow.Review), "Revisión").Width = 170;
        _issuesView.Columns.AddVisible(nameof(IssueRow.Name), "Canción o archivo").Width = 220;
        _issuesView.Columns.AddVisible(nameof(IssueRow.Details), "Detalle").Width = 330;
        _issuesView.FocusedRowObjectChanged += (_, _) => UpdateSelection();
        _issuesView.ColumnFilterChanged += (_, _) => UpdateSelection();
        _issuesView.DoubleClick += (_, e) =>
        {
            if (e is MouseEventArgs mouse && _issuesView.CalcHitInfo(mouse.Location).InRow)
                OpenSelection();
        };

        var actions = WorkspaceStyle.CreateCommandBar("maintenanceActions", DockStyle.Fill);
        var refresh = NewButton("Revisar otra vez", WorkspaceIcon.Search, (_, _) => Rescan(), primary: true);
        _edit = NewButton("Abrir en editor", WorkspaceIcon.Edit, (_, _) => OpenSelection());
        _edit.Name = "editIssueSong";
        var folder = NewButton("Abrir carpeta", WorkspaceIcon.Folder, (_, _) => WindowsShell.Open(_directory));
        var close = NewButton("Cerrar", WorkspaceIcon.Close, (_, _) => Close());
        close.DialogResult = DialogResult.Cancel;
        CancelButton = close;
        actions.Controls.AddRange([refresh, _edit, folder, close]);

        layout.Controls.Add(_summary, 0, 0);
        layout.Controls.Add(_issues, 0, 1);
        layout.Controls.Add(actions, 0, 2);
        Controls.Add(layout);
        PopulateReport();
    }

    public string SelectedSongPath { get; private set; }

    private static SimpleButton NewButton(string text, WorkspaceIcon icon, EventHandler onClick, bool primary = false)
    {
        var button = new SimpleButton { Text = text };
        WorkspaceStyle.StyleCommandButton(button, icon, text);
        WorkspaceStyle.StyleButton(button, primary);
        button.Click += onClick;
        return button;
    }

    private void Rescan()
    {
        UseWaitCursor = true;
        try
        {
            _rescan();
            PopulateReport();
        }
        catch (Exception error)
        {
            MessageBox.Show(this, "No se pudo revisar la biblioteca." + Environment.NewLine + error.Message,
                Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            UseWaitCursor = false;
        }
    }

    private void PopulateReport()
    {
        var report = _review();
        var loaded = report.Loaded == 1 ? "1 canción cargada" : $"{report.Loaded} canciones cargadas";
        var unreadable = report.Unreadable == 1 ? "1 archivo ilegible" : $"{report.Unreadable} archivos ilegibles";
        var result = report.Issues.Count switch
        {
            0 => "Sin observaciones",
            1 => "1 observación",
            _ => $"{report.Issues.Count} observaciones"
        };
        _summary.Text = $"{loaded}   ·   {unreadable}   ·   {result}";
        _issues.DataSource = report.Issues.Select(CreateIssueRow).ToList();
        UpdateSelection();
    }

    private IssueRow CreateIssueRow(SongLibraryIssue issue)
    {
        var review = issue.Type switch
        {
            SongLibraryIssueType.Unreadable => "Archivo ilegible",
            SongLibraryIssueType.DuplicateTitle => "Título duplicado",
            SongLibraryIssueType.MissingTitle => "Falta el título",
            _ => "Sin letra"
        };
        var path = Path.GetRelativePath(_directory, issue.Path);
        var name = string.IsNullOrWhiteSpace(issue.Title) ? Path.GetFileName(issue.Path) : issue.Title;
        var details = string.IsNullOrWhiteSpace(issue.Detail) ? path : $"{path} · {issue.Detail}";
        return new IssueRow(review, name, details, issue);
    }

    private SongLibraryIssue SelectedIssue => (_issuesView.GetFocusedRow() as IssueRow)?.Issue;

    private void UpdateSelection()
    {
        if (_edit != null)
            _edit.Enabled = SelectedIssue is { Type: not SongLibraryIssueType.Unreadable };
    }

    private void OpenSelection()
    {
        if (SelectedIssue is not { Type: not SongLibraryIssueType.Unreadable } issue)
            return;

        SelectedSongPath = issue.Path;
        DialogResult = DialogResult.OK;
    }

    private sealed record IssueRow(string Review, string Name, string Details, SongLibraryIssue Issue);
}
