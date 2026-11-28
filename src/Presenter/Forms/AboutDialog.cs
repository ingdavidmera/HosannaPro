using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Presentador.Controls;
using Presentador.Properties;

namespace Presentador.Forms;

public sealed class AboutDialog : XtraForm
{
    public AboutDialog()
    {
        Text = "Acerca de HosannaPro";
        Icon = Resources.AppIcon;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MaximizeBox = MinimizeBox = false;
        ClientSize = new Size(485, 243);
        MinimumSize = SizeFromClientSize(new Size(430, 243));
        Padding = new Padding(14);

        var logo = new PictureEdit
        {
            Name = "aboutBrandLogo", Dock = DockStyle.Top, Height = 90,
            TabStop = false, AccessibleName = "HosannaPro",
            Image = WorkspaceStyle.Surface.GetBrightness() < .48f ? Resources.BrandLogoDark : Resources.BrandLogoLight
        };
        logo.Properties.BorderStyle = BorderStyles.NoBorder;
        logo.Properties.Appearance.BackColor = WorkspaceStyle.Surface;
        logo.Properties.SizeMode = PictureSizeMode.Zoom;
        logo.Properties.ReadOnly = true;
        logo.Properties.ShowMenu = false;
        var developer = new LabelControl
        {
            Text = "iNextsoft · Desarrollo de Ing. Rogger David Mera Obaco",
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical
        };
        var version = new LabelControl { Text = $"Versión {typeof(AboutDialog).Assembly.GetName().Version}", Dock = DockStyle.Top };
        var acknowledgments = new LabelControl
        {
            Text = "GNU GPL v2 o posterior, sin garantía." + Environment.NewLine +
                   "Avisos de autoría en el archivo NOTICE.",
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Dock = DockStyle.Top,
            Padding = new Padding(0, 12, 0, 0)
        };
        var license = new SimpleButton { Text = "Ver licencia" };
        license.Click += (_, _) =>
        {
            var path = Path.Combine(AppContext.BaseDirectory, "COPYING");
            if (!File.Exists(path))
            {
                WindowsShell.Open("https://www.gnu.org/licenses/old-licenses/gpl-2.0.html");
                return;
            }
            using var viewer = new TextFileViewer { Text = "Licencia GNU GPL v2", FilePath = path };
            viewer.ShowDialog(this);
        };
        var close = new SimpleButton { Text = "Cerrar", DialogResult = DialogResult.Cancel };
        WorkspaceStyle.StyleCommandButton(license, WorkspaceIcon.Document, license.Text);
        WorkspaceStyle.StyleCommandButton(close, WorkspaceIcon.Close, close.Text);
        var actions = WorkspaceStyle.CreateCommandBar("aboutActions", DockStyle.Bottom);
        actions.FlowDirection = FlowDirection.RightToLeft;
        actions.Controls.AddRange([close, license]);
        Controls.AddRange([actions, acknowledgments, version, developer, logo]);
        AcceptButton = CancelButton = close;
    }
}
