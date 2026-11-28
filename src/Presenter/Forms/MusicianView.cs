using System;
using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using Presentador.Controls;

namespace Presentador.Forms;

internal sealed class MusicianView : XtraForm
{
    private readonly LabelControl _song = new()
    {
        Dock = DockStyle.Top, Padding = new Padding(8), AutoSizeMode = LabelAutoSizeMode.Vertical
    };
    private readonly MemoEdit _lyrics = new() { Dock = DockStyle.Fill, AccessibleName = "Letra con acordes" };
    private readonly Font _chordFont = new("Consolas", 23);
    private Rectangle? _windowBounds;
    private FormWindowState _windowState;

    public MusicianView()
    {
        Text = "Vista de músicos";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(760, 465);
        MinimumSize = new Size(390, 260);
        Padding = new Padding(10);
        _song.Appearance.Font = WorkspaceStyle.HeadingFont;
        _song.ToolTip = "F11 cambia a pantalla completa. Escape vuelve a la ventana.";
        _lyrics.Properties.ReadOnly = true;
        _lyrics.Properties.WordWrap = false;
        _lyrics.Properties.ScrollBars = ScrollBars.Both;
        _lyrics.Properties.Appearance.Font = _chordFont;
        Controls.Add(_lyrics);
        Controls.Add(_song);
        ShowSlide(null, null);
    }

    public void ShowSlide(string section, string lyrics)
    {
        _song.Text = section ?? "Sin canción en proyección";
        _lyrics.Text = lyrics ?? "Selecciona una diapositiva en el presentador.";
        _lyrics.SelectionStart = 0;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (_windowBounds is { } bounds && keyData is Keys.F11 or Keys.Escape)
        {
            FormBorderStyle = FormBorderStyle.Sizable;
            Bounds = bounds;
            WindowState = _windowState;
            _windowBounds = null;
            return true;
        }
        if (keyData == Keys.F11)
        {
            var screen = Screen.FromControl(this);
            _windowState = WindowState;
            _windowBounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            WindowState = FormWindowState.Normal;
            FormBorderStyle = FormBorderStyle.None;
            Bounds = screen.Bounds;
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _chordFont.Dispose();
    }
}
