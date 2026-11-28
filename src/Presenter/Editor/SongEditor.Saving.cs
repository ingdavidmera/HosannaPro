using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Presentador.Controls;
using Presentador.Model.Song;
using Presentador.Persistence;
using Presentador.Properties;
using Presentador.Util;

namespace Presentador.Editor;

public partial class SongEditor
{
    private enum SaveMode { Save, SaveAs, Copy }

    private void ConfigureSaveMenu()
    {
        saveAsToolStripMenuItem.ShortcutKeys = Keys.Control | Keys.Shift | Keys.S;
        var copy = new ToolStripMenuItem("Guardar una copia…", WorkspaceIcons.Get(WorkspaceIcon.Duplicate, WorkspaceStyle.Ink),
            (_, _) => SaveActive(SaveMode.Copy))
        { Name = "saveSongCopyMenuItem" };
        var all = new ToolStripMenuItem("Guardar todas las canciones", WorkspaceIcons.Get(WorkspaceIcon.Save, WorkspaceStyle.Ink),
            (_, _) => SaveAll())
        { Name = "saveAllSongsMenuItem", ShortcutKeys = Keys.Control | Keys.Alt | Keys.S };
        var index = fileMenu.DropDownItems.IndexOf(saveAsToolStripMenuItem) + 1;
        fileMenu.DropDownItems.Insert(index, copy);
        fileMenu.DropDownItems.Insert(index + 1, all);
        void UpdateAvailability()
        {
            var hasDocument = ActiveMdiChild is SongEditorChild;
            saveToolStripMenuItem.Enabled = hasDocument;
            saveAsToolStripMenuItem.Enabled = hasDocument;
            copy.Enabled = hasDocument;
            all.Enabled = hasDocument;
        }

        MdiChildActivate += (_, _) => UpdateAvailability();
        fileMenu.DropDownOpening += (_, _) => UpdateAvailability();
        UpdateAvailability();
    }

    private void SaveChild(object sender, EventArgs e) => SaveActive(SaveMode.Save);

    private void SaveChildAs(object sender, EventArgs e) => SaveActive(SaveMode.SaveAs);

    private void SaveActive(SaveMode mode)
    {
        if (ActiveMdiChild is SongEditorChild document)
            TrySave(document, mode);
    }

    private void SaveAll()
    {
        foreach (var document in MdiChildren.OfType<SongEditorChild>().Where(HasChanges).ToArray())
        {
            document.Activate();
            if (!TrySave(document, SaveMode.Save))
                return;
        }
    }

    private static bool HasChanges(SongEditorChild document)
    {
        var metadata = (EditorChildMetaData)document.Tag;
        return metadata.HashCode != GetDocumentHash(document.Song) ||
            (!string.IsNullOrEmpty(metadata.Filename) && !File.Exists(metadata.Filename));
    }

    private static int GetDocumentHash(Song song) => HashCode.Combine(song, song.Formatting);

    private bool TrySave(SongEditorChild document, SaveMode mode)
    {
        if (!document.ValidateChildren())
            return false;

        var metadata = (EditorChildMetaData)document.Tag;
        var filename = metadata.Filename;
        var format = metadata.Format;
        if (mode == SaveMode.Save && File.Exists(filename) && !HasChanges(document))
        {
            SetStatus("La canción ya está guardada.");
            return true;
        }

        if (string.IsNullOrWhiteSpace(document.Song.Title))
        {
            MessageBox.Show(this, "Escribe un título antes de guardar la canción.", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        try
        {
            var canWriteOriginal = File.Exists(filename) && format?.IsWritingSupported() == true;
            if (mode != SaveMode.Save || !canWriteOriginal)
            {
                if (mode == SaveMode.Save && File.Exists(filename))
                {
                    MessageBox.Show(this, "El formato original es de solo lectura. Elige un formato para guardar la canción.",
                        Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                if (!ChooseSaveDestination(document, metadata, mode, out filename, out format))
                    return false;
            }

            return SaveDocumentTo(document, filename, format, saveCopy: mode == SaveMode.Copy);
        }
        catch (Exception error)
        {
            Serilog.Log.ForContext(typeof(SongEditor)).Error(error, "No se pudo guardar la canción.");
            MessageBox.Show(this, "No se pudo guardar la canción." + Environment.NewLine + error.Message,
                Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }

    }

    internal bool SaveDocumentTo(SongEditorChild document, string filename, ISongFilePlugin format, bool saveCopy = false)
    {
        _songFiles.Save(document.Song, filename, format);
        var logger = Serilog.Log.ForContext<SongEditor>();
        logger.Information("Canción guardada: {Archivo}, formato {Formato}, copia {Copia}",
            filename, format.GetFileTypeDescription(), saveCopy);

        if (!saveCopy)
        {
            var metadata = (EditorChildMetaData)document.Tag;
            metadata.Filename = filename;
            metadata.Format = format;
            metadata.HashCode = GetDocumentHash(document.Song);
            document.SetWindowTitle(document.Song.Title);
        }

        SetStatus(saveCopy ? $"Copia guardada en {filename}" : string.Format(StringResources.SongSavedAs, filename));
        try
        {
            SongSaved?.Invoke(this, new SongSavedEventArgs(document.Song, filename));
        }
        catch (Exception error)
        {
            logger.Warning(error, "La canción {Archivo} se guardó, pero no se actualizó la biblioteca", filename);
            SetStatus("Se guardó la canción. Actualiza la biblioteca para verla.");
        }

        return true;
    }

    private bool ChooseSaveDestination(SongEditorChild document, EditorChildMetaData metadata, SaveMode mode,
        out string filename, out ISongFilePlugin format)
    {
        filename = null;
        format = null;
        var writers = _songFiles.Writers;
        if (writers.Count == 0)
            throw new InvalidOperationException("No hay formatos de guardado disponibles.");

        var originalIndex = Array.FindIndex(writers.ToArray(), writer => writer.GetType() == metadata.Format?.GetType());
        var originalDirectory = Path.GetDirectoryName(metadata.Filename);
        var defaultName = FileUtils.SongFileName(document.Song.Title);
        if (mode == SaveMode.Copy)
            defaultName += " - copia";

        using var dialog = new SaveFileDialog
        {
            InitialDirectory = Directory.Exists(originalDirectory) ? originalDirectory : SettingsUtil.GetSongDirPath(_settings),
            FileName = defaultName,
            Filter = string.Join("|", writers.Select(writer =>
                $"{writer.GetFileTypeDescription()} (*{writer.GetFileExtension()})|*{writer.GetFileExtension()}")),
            FilterIndex = originalIndex >= 0 ? originalIndex + 1 : Math.Clamp(_fileSaveBoxFilterIndex, 1, writers.Count),
            AddExtension = true,
            OverwritePrompt = true,
            Title = mode == SaveMode.Copy ? "Guardar una copia de la canción" : "Guardar canción como"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return false;

        var target = Path.GetFullPath(dialog.FileName);
        var openInAnotherTab = MdiChildren.OfType<SongEditorChild>().Any(other =>
            !ReferenceEquals(other, document) && SameFile(((EditorChildMetaData)other.Tag).Filename, target));
        if (openInAnotherTab || (mode == SaveMode.Copy && SameFile(metadata.Filename, target)))
        {
            MessageBox.Show(this, "Elige otro destino. El archivo seleccionado ya está abierto en el editor.", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        format = writers[dialog.FilterIndex - 1];
        if (metadata.Format?.IsWritingSupported() == true && format.GetType() != metadata.Format.GetType() &&
            MessageBox.Show(this, "Al cambiar de formato podrían omitirse campos compatibles solo con el formato original. ¿Continuar?",
                Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            return false;

        filename = target;
        _fileSaveBoxFilterIndex = dialog.FilterIndex;
        return true;
    }

    private static bool SameFile(string path, string fullPath) => !string.IsNullOrEmpty(path) &&
        string.Equals(Path.GetFullPath(path), fullPath, StringComparison.OrdinalIgnoreCase);

    private void childForm_FormClosing(object sender, FormClosingEventArgs e)
    {
        if (e.Cancel || sender is not SongEditorChild document || !HasChanges(document))
            return;

        var answer = MessageBox.Show(this, string.Format(StringResources.SaveChangesMadeToTheSong, document.Song.Title),
            Text, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        e.Cancel = answer == DialogResult.Cancel || (answer == DialogResult.Yes && !TrySave(document, SaveMode.Save));
    }
}
