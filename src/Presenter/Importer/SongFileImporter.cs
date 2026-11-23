using Presentador.Editor;
using Presentador.Persistence;
using Presentador.Persistence.CCLI;
using Presentador.Properties;
using Presentador.Template;
using Presentador.Util;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Presentador.Importer
{
    class SongFileImporter
    {
        /// <summary>
        /// Delegate to inform subscribers that a song has been saved
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        public delegate void SongSave(object sender, SongSavedEventArgs e);

        /// <summary>
        /// Song saved event
        /// </summary>
        public event SongSave SongSaved;

        private readonly Settings _settings;

        private readonly ISongFiles _songFiles;

        public SongFileImporter(Settings settings, ISongFiles songFiles)
        {
            _songFiles = songFiles;
            _settings = settings;
        }

        public void ImportDialog(IWin32Window owner)
        {
            string defaultDirectory = !string.IsNullOrEmpty(_settings.CurrentSongImporterDirectory) && Directory.Exists(_settings.CurrentSongImporterDirectory) ? _settings.CurrentSongImporterDirectory : _settings.DataDirectory;

            var plugins = _songFiles.Importers;
            List<string> filters = new List<string>();
            foreach (ISongFilePlugin plugin in plugins)
            {
                filters.Add(string.Format("{0} (*{1})|*{1}", plugin.GetFileTypeDescription(), plugin.GetFileExtension()));
            }

            using var dlg = new OpenFileDialog
            {
                AddExtension = true,
                CheckPathExists = true,
                CheckFileExists = true,
                Filter = string.Join("|", filters.ToArray()),
                InitialDirectory = defaultDirectory,
                Title = StringResources.SongImporter,
                Multiselect = true
            };            
            if (dlg.ShowDialog(owner) == DialogResult.OK)
            {
                var plugin = plugins[dlg.FilterIndex - 1];

                SongTemplateMapper stm = new SongTemplateMapper(_settings);

                // Save selected directory
                if (dlg.FileNames.Length > 0)
                {
                    _settings.CurrentSongImporterDirectory = Path.GetDirectoryName(dlg.FileNames[0]);
                }

                var writer = _songFiles.Writers.First();
                var destination = SettingsUtil.GetSongDirPath(_settings);
                var failures = new List<string>();
                var imported = 0;
                foreach (var source in dlg.FileNames)
                {
                    try
                    {
                        var song = plugin.Load(source);
                        stm.ApplyFormattingFromSettings(song);
                        foreach (var slide in song.Parts.SelectMany(part => part.Slides))
                            slide.Background ??= stm.GetDefaultBackground();

                        var path = Path.Combine(destination, FileUtils.SongFileName(song.Title) + writer.GetFileExtension());
                        if (File.Exists(path) && MessageBox.Show(owner,
                            $"Ya existe «{song.Title}». ¿Quieres sustituirlo y conservar un respaldo?", StringResources.SongImporter,
                            MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                            continue;

                        _songFiles.Save(song, path, writer);
                        imported++;
                        SongSaved?.Invoke(this, new SongSavedEventArgs(song, path));
                    }
                    catch (Exception error)
                    {
                        failures.Add($"{Path.GetFileName(source)} · {error.Message}");
                    }
                }

                var summary = string.Format(StringResources.nSongsHaveBeenImported, imported);
                if (failures.Count > 0)
                {
                    summary += $"{Environment.NewLine}{failures.Count} archivos con incidencias." + Environment.NewLine +
                        string.Join(Environment.NewLine, failures.Take(5));
                }
                MessageBox.Show(owner, summary, StringResources.SongImporter, MessageBoxButtons.OK,
                    failures.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            }
        }
    }
}
