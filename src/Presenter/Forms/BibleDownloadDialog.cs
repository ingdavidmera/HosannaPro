using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Presentador.Controls;
using Presentador.Persistence.ZefaniaXML;

namespace Presentador.Forms;

internal sealed class BibleDownloadDialog : XtraForm
{
    private readonly ComboBoxEdit _editions = new() { Dock = DockStyle.Fill, AccessibleName = "Edición Reina-Valera" };
    private readonly LabelControl _status = new() { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
    private readonly SimpleButton _download = new() { Text = "Descargar" };
    private readonly SimpleButton _close = new() { Text = "Cerrar" };
    private CancellationTokenSource _pending;

    public BibleDownloadDialog(string directory)
    {
        Text = "Descargar Biblias";
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        ClientSize = new Size(470, 140);
        MinimumSize = new Size(420, 178);
        Padding = new Padding(12);
        _editions.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        foreach (var edition in OnlineBibleCatalog.Editions)
            _editions.Properties.Items.Add(edition);
        _editions.SelectedIndexChanged += (_, _) => _status.Text = Selected.Rights;
        _editions.SelectedIndex = 0;
        _status.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;

        WorkspaceStyle.StyleCommandButton(_download, WorkspaceIcon.Import, "Descargar la edición seleccionada");
        WorkspaceStyle.StyleButton(_download, primary: true);
        WorkspaceStyle.StyleCommandButton(_close, WorkspaceIcon.Close, "Cerrar o cancelar la descarga");
        var source = new SimpleButton { Text = "Fuente" };
        WorkspaceStyle.StyleCommandButton(source, WorkspaceIcon.Globe, "Ver la fuente y las condiciones de la edición");
        source.Click += (_, _) => WindowsShell.Open(Selected.Source.AbsoluteUri);
        var actions = WorkspaceStyle.CreateCommandBar("bibleDownloadActions", DockStyle.Bottom);
        actions.FlowDirection = FlowDirection.RightToLeft;
        actions.Controls.AddRange([_close, _download, source]);

        Controls.Add(_status);
        Controls.Add(actions);
        _editions.Dock = DockStyle.Top;
        Controls.Add(_editions);
        _close.Click += (_, _) => Close();
        _download.Click += async (_, _) =>
        {
            using var request = new CancellationTokenSource();
            _pending = request;
            var edition = Selected;
            _download.Enabled = _editions.Enabled = source.Enabled = false;
            _close.Text = "Cancelar";
            _status.Text = $"Descargando {edition.Name}…";
            try
            {
                await OnlineBibleCatalog.InstallAsync(edition, directory, request.Token);
                InstalledEdition = edition;
                _pending = null;
                DialogResult = DialogResult.OK;
            }
            catch (OperationCanceledException) when (request.IsCancellationRequested)
            {
                _status.Text = "Descarga cancelada.";
            }
            catch (Exception error)
            {
                Serilog.Log.Warning(error, "No se pudo descargar la edición {Edicion}", edition.Id);
                _status.Text = "No se pudo descargar la edición. Revisa la conexión e inténtalo de nuevo.";
            }
            finally
            {
                _pending = null;
                if (!IsDisposed)
                {
                    _download.Enabled = _editions.Enabled = source.Enabled = true;
                    _close.Text = "Cerrar";
                }
            }
        };
        FormClosing += (_, args) =>
        {
            if (_pending == null)
                return;
            _pending.Cancel();
            args.Cancel = true;
        };
        AcceptButton = _download;
        CancelButton = _close;
    }

    public OnlineBibleEdition InstalledEdition { get; private set; }
    private OnlineBibleEdition Selected => (OnlineBibleEdition)_editions.SelectedItem;
}
