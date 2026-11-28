using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Presentador.Projection;
using Presentador.Properties;

namespace Presentador;

public partial class MainWindow
{
    private const string LoadingSongsStatus = "Cargando canciones…";

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (IsDisposed)
            return;

        Application.Idle += FinishStartupAfterPaint;
        Disposed += (_, _) => Application.Idle -= FinishStartupAfterPaint;
    }

    private async void FinishStartupAfterPaint(object sender, EventArgs e)
    {
        Application.Idle -= FinishStartupAfterPaint;
        if (IsDisposed)
            return;

        var projection = ProjectionManager.Instance;
        projection.ProjectionChanged += Instance_ProjectionChanged;
        Disposed += (_, _) => projection.ProjectionChanged -= Instance_ProjectionChanged;
        projection.MonitorScreens(this);
        ToggleChromaKeying(Settings.Default.ChromaKeyingEnabled);
        LoadBiblesInBackground();

        if (_prepareLibrariesOnStartup)
            await PrepareLibrariesAsync();
        else
            ImageTreeViewInit();
    }

    private async Task PrepareLibrariesAsync()
    {
        var commands = dateiToolStripMenuItem.DropDownItems.Cast<ToolStripItem>()
            .Concat(new ToolStripItem[] { toolStripButton5, toolStripButton4, importSongTextToolStripMenuItem,
                importToolStripMenuItem, liederlisteNeuLadenToolStripMenuItem, bilderlisteNeuLadenToolStripMenuItem,
                miniaturbilderPrüfenToolStripMenuItem })
            .Where(command => command.Enabled && command != beendenToolStripMenuItem && command != liedSuchenToolStripMenuItem)
            .ToArray();

        foreach (var command in commands)
            command.Enabled = false;
        customGroupBox3.Enabled = false;

        try
        {
            var timer = Stopwatch.StartNew();
            try
            {
                await Task.Run(() =>
                {
                    StarterHymns.Install(_songManager.SongDirPath);
                    _songManager.Reload();
                });

                if (IsDisposed)
                    return;
                _startupStatus = "Preparando miniaturas…";
                SearchSongs(songSearchTextBox.Text);
                RelinkSetlistSongs();
                log.Information("Biblioteca lista: {Canciones} canciones, {Ilegibles} archivos ilegibles en {Milisegundos} ms",
                    _songManager.SongList.Count, _songManager.LoadFailures.Count, timer.ElapsedMilliseconds);
            }
            catch (Exception error)
            {
                log.Error(error, "No se pudo preparar la biblioteca de canciones al iniciar");
                if (!IsDisposed)
                {
                    _emptySongList.Text = "No se pudieron cargar las canciones. Consulta el registro.";
                    _emptySongList.Visible = true;
                }
            }

            if (IsDisposed)
                return;
            _startupStatus = "Preparando miniaturas…";
            RefreshSystemStatus();

            try
            {
                await Task.Run(() => _imgManager.CheckThumbs(true));
            }
            catch (Exception error)
            {
                log.Warning(error, "HosannaPro inició con miniaturas pendientes de generar");
            }

            if (!IsDisposed)
                ImageTreeViewInit();
        }
        finally
        {
            if (!IsDisposed)
            {
                foreach (var command in commands)
                    command.Enabled = true;
                customGroupBox3.Enabled = true;
                _startupStatus = null;
                RefreshSystemStatus();
            }
        }
    }
}
