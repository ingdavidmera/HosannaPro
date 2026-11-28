using System;
using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using Presentador.Controls;
using Presentador.Projection;

namespace Presentador.Forms;

internal sealed class InsertSubtitleDialog : XtraForm
{
    private readonly TextEdit _start = new() { Dock = DockStyle.Fill, Name = "subtitleStart", AccessibleName = "Inicio" };
    private readonly TextEdit _end = new() { Dock = DockStyle.Fill, Name = "subtitleEnd", AccessibleName = "Fin" };
    private readonly MemoEdit _text = new() { Dock = DockStyle.Fill, Name = "subtitleText", AccessibleName = "Texto del subtítulo" };
    private readonly LabelControl _message = new()
    {
        Dock = DockStyle.Fill, Name = "subtitleTimeFeedback", AutoSizeMode = LabelAutoSizeMode.Vertical,
        Text = "Ajusta el intervalo con el formato 00:01:30,500."
    };

    public InsertSubtitleDialog(TimedTextTrack track, (TimeSpan Start, TimeSpan End) suggestion, TimeSpan? audioDuration)
    {
        Text = "Añadir subtítulo";
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MaximizeBox = MinimizeBox = false;
        ClientSize = new Size(465, 245);
        MinimumSize = SizeFromClientSize(new Size(385, 230));
        Padding = new Padding(10);
        _message.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _start.Text = TimedTextTrack.FormatTimestamp(suggestion.Start);
        _end.Text = TimedTextTrack.FormatTimestamp(suggestion.End);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 5 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        for (var row = 0; row < 4; row++)
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(new LabelControl { Text = "Inicio" }, 0, 0);
        layout.Controls.Add(new LabelControl { Text = "Fin" }, 1, 0);
        layout.Controls.Add(_start, 0, 1);
        layout.Controls.Add(_end, 1, 1);
        layout.Controls.Add(_message, 0, 2);
        layout.SetColumnSpan(_message, 2);
        var textLabel = new LabelControl { Text = "Texto del subtítulo", Margin = new Padding(3, 7, 3, 3) };
        layout.Controls.Add(textLabel, 0, 3);
        layout.SetColumnSpan(textLabel, 2);
        layout.Controls.Add(_text, 0, 4);
        layout.SetColumnSpan(_text, 2);
        Controls.Add(layout);

        var add = new SimpleButton { Name = "confirmSubtitleInsertion", Text = "Añadir" };
        WorkspaceStyle.StyleCommandButton(add, WorkspaceIcon.Add, add.Text);
        WorkspaceStyle.StyleButton(add, primary: true);
        var cancel = new SimpleButton { Text = "Cancelar", DialogResult = DialogResult.Cancel };
        WorkspaceStyle.AddDialogActions(this, cancel, add);
        AcceptButton = add;
        CancelButton = cancel;
        ActiveControl = _text;

        add.Click += (_, _) =>
        {
            if (!TimedTextTrack.TryTimestamp(_start.Text.Trim(), out var start)
                || !TimedTextTrack.TryTimestamp(_end.Text.Trim(), out var end))
            {
                ShowError("Ingresa tiempos válidos, como 00:01:30,500.");
                return;
            }
            if (!track.TryInsert(start, end, _text.Text, audioDuration, out var updated, out var error))
            {
                ShowError(error);
                return;
            }

            Track = updated;
            InsertedStart = start;
            DialogResult = DialogResult.OK;
        };
    }

    public TimedTextTrack Track { get; private set; }
    public TimeSpan InsertedStart { get; private set; }

    private void ShowError(string message)
    {
        _message.Appearance.ForeColor = WorkspaceStyle.Warning;
        _message.Text = message;
    }
}
