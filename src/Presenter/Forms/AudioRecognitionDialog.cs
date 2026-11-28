using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Presentador.Controls;
using Presentador.Projection;

namespace Presentador.Forms;

internal sealed class AudioRecognitionDialog : XtraForm
{
    private readonly ComboBoxEdit _quality = new() { Dock = DockStyle.Fill, AccessibleName = "Modo de transcripción" };
    private readonly ComboBoxEdit _language = new() { Dock = DockStyle.Fill, AccessibleName = "Idioma del audio" };

    public AudioRecognitionDialog(AudioRecognitionOptions options)
    {
        Text = "Análisis de audio";
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        ClientSize = new Size(487, 151);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = MaximizeBox = false;
        Padding = new Padding(12);

        _quality.Properties.TextEditStyle = _language.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _quality.Properties.Items.AddRange(["Preciso · modelo de mayor fidelidad", "Rápido · modelo ligero"]);
        _quality.SelectedIndex = options.PreferAccuracy ? 0 : 1;
        _language.Properties.Items.AddRange(["Detectar automáticamente", "Español"]);
        _language.SelectedIndex = options.LanguageCode == "es" ? 1 : 0;

        var layout = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, RowCount = 2 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.Controls.Add(new LabelControl { Text = "Modo", Anchor = AnchorStyles.Left, Margin = new Padding(3, 3, 12, 3) }, 0, 0);
        layout.Controls.Add(new LabelControl { Text = "Idioma", Anchor = AnchorStyles.Left, Margin = new Padding(3, 3, 12, 3) }, 0, 1);
        layout.Controls.Add(_quality, 1, 0);
        layout.Controls.Add(_language, 1, 1);

        var buttons = WorkspaceStyle.CreateCommandBar("audioRecognitionActions", DockStyle.Bottom);
        buttons.FlowDirection = FlowDirection.RightToLeft;
        var cancel = new SimpleButton { Text = "Cancelar", DialogResult = DialogResult.Cancel };
        var apply = new SimpleButton { Text = "Aplicar", DialogResult = DialogResult.OK };
        WorkspaceStyle.StyleCommandButton(cancel, WorkspaceIcon.Close, cancel.Text);
        WorkspaceStyle.StyleCommandButton(apply, WorkspaceIcon.Check, apply.Text);
        WorkspaceStyle.StyleButton(apply, primary: true);
        buttons.Controls.AddRange([cancel, apply]);
        Controls.Add(layout);
        Controls.Add(buttons);
        CancelButton = cancel;
        AcceptButton = apply;
    }

    public AudioRecognitionOptions Options => new(_quality.SelectedIndex == 0, _language.SelectedIndex == 1 ? "es" : "auto");
}
