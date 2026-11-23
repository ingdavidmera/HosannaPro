using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Presentador.Controls;
using Presentador.Manager;
using Presentador.Properties;
using Presentador.Setlists;

namespace Presentador;

public partial class MainWindow
{
    private void buttonSetListAdd_Click(object sender, EventArgs e)
    {
        if (listViewSongs.SelectedItems.Count > 0 && listViewSongs.SelectedItems[0].Tag is string key)
            AddSongToSetList(key);
    }

    private void AddSongToSetList(string key)
    {
        if (!_songManager.SongList.TryGetValue(key, out var song))
            return;

        var row = listViewSetList.Items.Add(song.Song.Title);
        SetSetlistRowAvailability(row, key);
        tabControl1.SelectedTab = tabPage3;
        row.EnsureVisible();
        RefreshSetlist();
    }

    private void listViewSetList_SelectedIndexChanged(object sender, EventArgs e)
    {
        UpdateSetlistSelectionActions();
        if (listViewSetList.SelectedIndices.Count == 0)
            return;

        SelectSetlistEntry(listViewSetList.SelectedIndices[0]);
    }

    private void SelectSetlistEntry(int index)
    {
        if (index < 0 || index >= listViewSetList.Items.Count)
            return;

        if (tabControlTextLayer.SelectedTab != tabPage1)
            tabControlTextLayer.SelectedTab = tabPage1;
        _songManager.CurrentSong = SongAtSetlistIndex(index);
        if (_songManager.CurrentSong == null)
        {
            _emptySongDetails.Text = "Esta canción no está en la biblioteca. Importa su archivo para usarla en la lista.";
            _emptySongDetails.Visible = true;
            songDetailElement.SetSong(null);
            toolStripButtonQA.Enabled = false;
            toolStripButtonToggleTranslationText.Enabled = false;
            label3.Text = listViewSetList.Items[index].Text;
            return;
        }

        ShowCurrentSongDetails(SongAtSetlistIndex(index - 1)?.Song, SongAtSetlistIndex(index + 1)?.Song);
    }

    private SongItem SongAtSetlistIndex(int index)
    {
        if (index >= 0 && index < listViewSetList.Items.Count &&
            listViewSetList.Items[index].Tag is string key && _songManager.SongList.TryGetValue(key, out var song))
            return song;

        return null;
    }

    private void buttonSetListUp_Click(object sender, EventArgs e) => MoveSelectedSetlistRow(-1);

    private void buttonSetListDown_Click(object sender, EventArgs e) => MoveSelectedSetlistRow(1);

    private void MoveSelectedSetlistRow(int offset)
    {
        if (listViewSetList.SelectedIndices.Count == 0)
            return;

        var index = listViewSetList.SelectedIndices[0];
        var target = index + offset;
        if (target < 0 || target >= listViewSetList.Items.Count)
            return;

        var row = listViewSetList.Items[index];
        listViewSetList.Items.RemoveAt(index);
        listViewSetList.Items.Insert(target, row);
        row.Selected = true;
        row.EnsureVisible();
        RefreshSetlist();
    }

    private void buttonSetListRem_Click(object sender, EventArgs e)
    {
        if (listViewSetList.SelectedIndices.Count == 0)
            return;

        var index = listViewSetList.SelectedIndices[0];
        listViewSetList.Items.RemoveAt(index);
        RefreshSetlist();
    }

    private void buttonSetListClear_Click(object sender, EventArgs e)
    {
        if (!ConfirmSetlistReplacement())
            return;

        _setlist.Reset();
        listViewSetList.Items.Clear();
        RefreshSetlist();
    }

    private void buttonOpenSetList_Click(object sender, EventArgs e)
    {
        try
        {
            using var dialog = new OpenFileDialog
            {
                CheckFileExists = true,
                Filter = "Listas de canciones (*.json;*.pbpl)|*.json;*.pbpl",
                InitialDirectory = GetSetlistDirectory(),
                Title = "Abrir lista de canciones"
            };
            if (dialog.ShowDialog(this) == DialogResult.OK && ConfirmSetlistReplacement())
                LoadSetList(dialog.FileName);
        }
        catch (Exception error)
        {
            ShowSetlistError("No se pudo abrir la lista de canciones.", error);
        }
    }

    private void LoadSetListIfExists(string path)
    {
        if (!File.Exists(path))
            return;

        try
        {
            LoadSetList(path);
        }
        catch (Exception error)
        {
            ShowSetlistError("No se pudo abrir la lista de canciones.", error);
        }
    }

    private void LoadSetList(string path)
    {
        var titles = _setlist.Open(path);
        listViewSetList.BeginUpdate();
        try
        {
            listViewSetList.Items.Clear();
            foreach (var title in titles)
            {
                var row = listViewSetList.Items.Add(title);
                SetSetlistRowAvailability(row, _songManager.GetKeyByTitle(title));
            }
        }
        finally
        {
            listViewSetList.EndUpdate();
        }

        tabControl1.SelectedTab = tabPage3;
        RefreshSetlist();
        log.Information("Lista abierta: {Archivo}, {Canciones} canciones", path, titles.Count);
    }

    private void buttonSaveSetList_Click(object sender, EventArgs e) => TrySaveSetlist();

    private bool TrySaveSetlist(bool saveAs = false)
    {
        try
        {
            var path = _setlist.FilePath;
            if (path == null || saveAs)
            {
                var preferredExtension = Settings.Default.PreferredSetlistExtension;
                var preferXml = string.Equals(preferredExtension, SetlistFormats.XmlExtension, StringComparison.OrdinalIgnoreCase);
                using var dialog = new SaveFileDialog
                {
                    AddExtension = true,
                    CheckPathExists = true,
                    Filter = "Lista de canciones JSON (*.json)|*.json|Lista de canciones XML (*.pbpl)|*.pbpl",
                    FilterIndex = preferXml ? 2 : 1,
                    InitialDirectory = GetSetlistDirectory(),
                    Title = "Guardar lista de canciones como",
                    FileName = path == null ? DateTime.Now.ToString("yyyy-MM-dd") : Path.GetFileNameWithoutExtension(path)
                };
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return false;

                path = dialog.FileName;
            }

            _setlist.Save(path, GetSetlistTitles());
            RefreshSetlist();
            log.Information("Lista guardada: {Archivo}, {Canciones} canciones", path, listViewSetList.Items.Count);
            return true;
        }
        catch (Exception error)
        {
            ShowSetlistError("No se pudo guardar la lista de canciones.", error);
            return false;
        }
    }

    private string GetSetlistDirectory()
    {
        var currentDirectory = Path.GetDirectoryName(_setlist.FilePath);
        if (Directory.Exists(currentDirectory))
            return currentDirectory;

        return Directory.CreateDirectory(Path.Combine(Settings.Default.DataDirectory, Settings.Default.SetListDir)).FullName;
    }

    private bool ConfirmSetlistReplacement()
    {
        if (!_setlist.HasChanges(GetSetlistTitles()))
            return true;

        var result = MessageBox.Show(this, "¿Quieres guardar los cambios de la lista actual?", _originalFormTitle,
            MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        return result == DialogResult.No || (result == DialogResult.Yes && TrySaveSetlist());
    }

    private IEnumerable<string> GetSetlistTitles() => listViewSetList.Items.Cast<ListViewItem>()
        .Select(row => SongAtSetlistIndex(row.Index)?.Song.Title ?? row.Text);

    private void RelinkSetlistSongs()
    {
        foreach (ListViewItem row in listViewSetList.Items)
        {
            var song = SongAtSetlistIndex(row.Index);
            if (song != null)
                row.Text = song.Song.Title;

            SetSetlistRowAvailability(row, song?.Filename ?? _songManager.GetKeyByTitle(row.Text));
        }

        if (listViewSetList.SelectedIndices.Count > 0)
            listViewSetList_SelectedIndexChanged(listViewSetList, EventArgs.Empty);
        RefreshSetlist();
    }

    private static void SetSetlistRowAvailability(ListViewItem row, string key)
    {
        row.Tag = key;
        row.ForeColor = key == null ? WorkspaceStyle.Warning : WorkspaceStyle.Ink;
        row.ToolTipText = key == null ? "No se encontró esta canción en la biblioteca." : row.Text;
    }

    private void UpdateSetlistSelectionActions()
    {
        var selected = listViewSetList.SelectedIndices.Count > 0;
        var index = selected ? listViewSetList.SelectedIndices[0] : -1;
        buttonSetListRem.Enabled = selected;
        buttonSetListUp.Enabled = index > 0;
        buttonSetListDown.Enabled = selected && index < listViewSetList.Items.Count - 1;
    }

    private void RefreshSetlist()
    {
        var count = listViewSetList.Items.Count;
        var missing = listViewSetList.Items.Cast<ListViewItem>().Count(row => row.Tag == null);
        var changed = _setlist.HasChanges(GetSetlistTitles());
        var name = Path.GetFileNameWithoutExtension(_setlist.FilePath);

        _setlistName.Text = name ?? "Lista sin nombre";
        _setlistSummary.Text = count == 1 ? "1 canción" : $"{count} canciones";
        if (missing > 0)
            _setlistSummary.Text += missing == 1 ? " · 1 no disponible" : $" · {missing} no disponibles";
        _setlistSummary.ForeColor = missing > 0 ? WorkspaceStyle.Warning : WorkspaceStyle.Muted;
        _setlistName.AccessibleDescription = changed ? "Cambios sin guardar" : null;
        toolTipMyTooltip.SetToolTip(_setlistName, changed ? "Cambios sin guardar" : name);
        if (changed)
            _setlistName.Text += " *";

        Text = name == null ? _originalFormTitle : $"{_originalFormTitle} — {name}";
        _emptySetlist.Visible = count == 0;
        buttonSaveSetList.Enabled = changed;
        buttonSetListClear.Enabled = count > 0 || _setlist.FilePath != null;
        _saveSetlistAsMenuItem.Enabled = count > 0 || _setlist.FilePath != null;
        _saveSetlistMenuItem.Enabled = buttonSaveSetList.Enabled;
        _newSetlistMenuItem.Enabled = buttonSetListClear.Enabled;
        UpdateSetlistSelectionActions();
    }

    private void ShowSetlistError(string message, Exception error)
    {
        log.Error(error, message);
        MessageBox.Show(this, message + Environment.NewLine + error.Message,
            _originalFormTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
