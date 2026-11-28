using System;
using System.Windows.Forms;
using Presentador.Controls;
using Presentador.Forms;
using Presentador.Manager;
using Presentador.Properties;

namespace Presentador;

public partial class MainWindow
{
    private void ConfigureMaintenanceMenu()
    {
        var newSong = new ToolStripMenuItem("Nueva canción…", WorkspaceIcons.Get(WorkspaceIcon.Add, WorkspaceStyle.Ink), (_, _) =>
        {
            GetSongEditor().CreateNewSong();
            ShowAndBringSongEditorToFront();
        })
        { Name = "newSongMenuItem" };
        dateiToolStripMenuItem.DropDownItems.Insert(0, newSong);

        var review = new ToolStripMenuItem("Mantenimiento de la biblioteca…",
            WorkspaceIcons.Get(WorkspaceIcon.Check, WorkspaceStyle.Ink), (_, _) => ShowLibraryMaintenance())
        { Name = "libraryMaintenanceMenuItem" };
        dateiToolStripMenuItem.DropDownItems.Insert(dateiToolStripMenuItem.DropDownItems.IndexOf(toolStripMenuItemMetadataEditor), review);

        var backup = new ToolStripMenuItem("Guardar copia de configuración…",
            WorkspaceIcons.Get(WorkspaceIcon.Save, WorkspaceStyle.Ink), (_, _) => BackupConfiguration())
        { Name = "backupConfigurationMenuItem", Enabled = _settingsStore != null };
        einstellungenToolStripMenuItem.DropDownItems.Add(backup);

        var bible = new ToolStripMenuItem("Reina-Valera SBT 2023 en el sitio oficial…", null, (_, _) => OpenCurrentReinaValera())
        {
            Name = "reinaValeraOnlineMenuItem"
        };
        importToolStripMenuItem.DropDownItems.Insert(importToolStripMenuItem.DropDownItems.IndexOf(importBibleToolStripMenuItem) + 1, bible);
    }

    private void OpenCurrentReinaValera()
    {
        try
        {
            WindowsShell.Open("https://www.reinavalera.online/app/");
        }
        catch (Exception error)
        {
            log.Error(error, "No se pudo abrir la aplicación oficial de la Reina-Valera SBT");
            MessageBox.Show(this, "No se pudo abrir el sitio oficial de la Reina-Valera SBT.", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ShowLibraryMaintenance()
    {
        using var dialog = new SongLibraryMaintenanceDialog(_songManager.SongDirPath,
            () => SongLibraryReview.Create(_songManager.SongList.Values, _songManager.LoadFailures), ReloadSongList);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            GetSongEditor().OpenSong(dialog.SelectedSongPath);
            ShowAndBringSongEditorToFront();
        }
    }

    private void BackupConfiguration()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Guardar copia de la configuración",
            Filter = "Base de datos SQLite (*.sqlite3)|*.sqlite3",
            DefaultExt = "sqlite3",
            AddExtension = true,
            FileName = $"Presentador-configuracion-{DateTime.Today:yyyy-MM-dd}"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            Settings.Default.Save();
            _settingsStore.Backup(dialog.FileName);
            log.Information("Se creó una copia de configuración en {Archivo}", dialog.FileName);
            MessageBox.Show(this, "Copia de la configuración guardada." + Environment.NewLine + dialog.FileName,
                "Configuración", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception error)
        {
            log.Error(error, "No se pudo guardar la copia de configuración.");
            MessageBox.Show(this, "No se pudo guardar la copia." + Environment.NewLine + error.Message,
                "Configuración", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
