using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Presentador.Controls;
using Presentador.Projection;

namespace Presentador.Forms;

internal sealed class ProjectionScreensDialog : XtraForm
{
    private readonly ComboBoxEdit _mode = new() { Name = "projectionScreenMode", Dock = DockStyle.Top };
    private readonly CheckedListBoxControl _screens = new() { Name = "projectionScreenDevices", Dock = DockStyle.Fill };

    public ProjectionScreensDialog(ProjectionScreenMode mode, string devices)
    {
        Text = "Pantallas de proyección";
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        ClientSize = new Size(520, 325);
        MinimumSize = new Size(430, 270);
        Padding = new Padding(12);
        _mode.AccessibleName = "Destino de proyección";
        _mode.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _mode.Properties.Items.AddRange(["Automático · secundarias si existen", "Todas las pantallas, incluida la principal", "Solo las pantallas seleccionadas"]);
        _mode.SelectedIndex = Enum.IsDefined(mode) ? (int)mode : 0;

        var selected = devices.Split('|', StringSplitOptions.RemoveEmptyEntries);
        var displays = Screen.AllScreens.OrderBy(screen => screen.DeviceName, StringComparer.OrdinalIgnoreCase).ToArray();
        foreach (var screen in displays)
        {
            var identifier = screen.DeviceName.Split('\\').Last();
            var number = identifier.StartsWith("DISPLAY", StringComparison.OrdinalIgnoreCase) ? identifier[7..] : identifier;
            var label = $"Pantalla {number}{(screen.Primary ? " · principal" : "")}   {screen.Bounds.Width} × {screen.Bounds.Height}";
            _screens.Items.Add(new CheckedListBoxItem(screen.DeviceName, label,
                selected.Contains(screen.DeviceName, StringComparer.OrdinalIgnoreCase) || (selected.Length == 0 && !screen.Primary)
                    ? CheckState.Checked : CheckState.Unchecked));
        }
        foreach (var disconnected in selected.Where(device => !displays.Any(screen => screen.DeviceName.Equals(device, StringComparison.OrdinalIgnoreCase))))
            _screens.Items.Add(new CheckedListBoxItem(disconnected, $"{disconnected} · desconectada", CheckState.Checked));

        _screens.AccessibleName = "Pantallas disponibles para proyectar";
        _screens.CheckOnClick = true;
        _screens.Enabled = Mode == ProjectionScreenMode.Selected;
        _mode.SelectedIndexChanged += (_, _) => _screens.Enabled = Mode == ProjectionScreenMode.Selected;

        var actions = WorkspaceStyle.CreateCommandBar("screenActions", DockStyle.Bottom);
        actions.FlowDirection = FlowDirection.RightToLeft;
        var cancel = new SimpleButton { Text = "Cancelar", DialogResult = DialogResult.Cancel };
        var apply = new SimpleButton { Text = "Aplicar" };
        WorkspaceStyle.StyleCommandButton(cancel, WorkspaceIcon.Close, cancel.Text);
        WorkspaceStyle.StyleCommandButton(apply, WorkspaceIcon.Check, apply.Text);
        apply.Click += (_, _) =>
        {
            if (Mode == ProjectionScreenMode.Selected && _screens.CheckedItems.Count == 0)
            {
                XtraMessageBox.Show(this, "Selecciona al menos una pantalla.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            DialogResult = DialogResult.OK;
        };
        CancelButton = cancel;
        AcceptButton = apply;
        actions.Controls.AddRange([cancel, apply]);
        Controls.Add(_screens);
        Controls.Add(_mode);
        Controls.Add(actions);
    }

    public ProjectionScreenMode Mode => (ProjectionScreenMode)Math.Max(0, _mode.SelectedIndex);
    public string Devices => string.Join('|', _screens.Items.Cast<CheckedListBoxItem>()
        .Where(item => item.CheckState == CheckState.Checked).Select(item => (string)item.Value));
}
