/*
 *   PraiseBase Presenter
 *   The open source lyrics and image projection software for churches
 *
 *   http://praisebase.org
 *
 *   This program is free software; you can redistribute it and/or
 *   modify it under the terms of the GNU General Public License
 *   as published by the Free Software Foundation; either version 2
 *   of the License, or (at your option) any later version.
 *
 *   This program is distributed in the hope that it will be useful,
 *   but WITHOUT ANY WARRANTY; without even the implied warranty of
 *   MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 *   GNU General Public License for more details.
 *
 *   You should have received a copy of the GNU General Public License
 *   along with this program; if not, write to the Free Software
 *   Foundation, Inc., 51 Franklin Street, Fifth Floor, Boston, MA  02110-1301, USA.
 *
 */

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Presentador.Forms;
using Presentador.Controls;
using Presentador.Manager;
using Presentador.Model.Song;
using Presentador.Persistence;
using Presentador.Properties;
using Presentador.Template;
using Timer = System.Windows.Forms.Timer;

namespace Presentador.Editor
{
    public partial class SongEditor : Form
    {
        #region Internal variables

        /// <summary>
        /// Initial directory of file open/save dialog
        /// </summary>
        private string _fileBoxInitialDir;

        /// <summary>
        /// Type filter index of file open dialog
        /// </summary>
        private int _fileOpenBoxFilterIndex;

        /// <summary>
        /// Type filter index of file save dialog
        /// </summary>
        private int _fileSaveBoxFilterIndex;

        /// <summary>
        /// Number of open child forms
        /// </summary>
        private int _childFormNumber;
        
        /// <summary>
        /// Settings instance holder
        /// </summary>
        private readonly Settings _settings;

        /// <summary>
        /// Image manager instance
        /// </summary>
        private readonly ImageManager _imgManager;

        #endregion

        #region Constants

        /// <summary>
        /// Specifies how long the status message is shown
        /// </summary>
        private const int StatusMessageDuration = 2000;

        #endregion

        #region Delegates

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

        /// <summary>
        /// Delegate to inform subscribers that the data directory has been changed in the settings
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        public delegate void DataDirChange(object sender, EventArgs e);

        /// <summary>
        /// Data directory changed event
        /// </summary>
        public event DataDirChange DataDirChanged;

        #endregion

        private readonly ISongFiles _songFiles;

        public SongEditor(Settings settings, ImageManager imgManager, ISongFiles songFiles, string filename)
        {
            _songFiles = songFiles;
            // Initialize internal variables
            _settings = settings;
            _imgManager = imgManager;
            _fileBoxInitialDir = _settings.DataDirectory + Path.DirectorySeparatorChar + _settings.SongDir;
            _fileOpenBoxFilterIndex = 0;
            _fileSaveBoxFilterIndex = 1;

            InitializeComponent();
            ApplyEditorAppearance();
            ConfigureSaveMenu();

            // Open song if given as startup argument
            if (!String.IsNullOrEmpty(filename) && File.Exists(filename))
            {
                OpenSong(filename);
            }
        }

        /// <summary>
        /// Event handler for creating a new file
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void ApplyEditorAppearance()
        {
            Icon = Properties.Resources.Computer;
            WorkspaceStyle.StyleMenu(menuStrip);
            WorkspaceStyle.StyleToolbar(toolStrip);
            WorkspaceStyle.StyleAction(newToolStripButton, WorkspaceIcon.Add, "Nueva canción", primary: true);
            WorkspaceStyle.StyleAction(openToolStripButton, WorkspaceIcon.Folder, "Abrir");
            WorkspaceStyle.StyleAction(saveToolStripButton, WorkspaceIcon.Save, "Guardar");
            WorkspaceStyle.StyleAction(toolStripButton1, WorkspaceIcon.Settings);
            WorkspaceStyle.StyleAction(toolStripButton2, WorkspaceIcon.Folder);
            WorkspaceStyle.StyleAction(toolStripButtonSwitchInputMode, WorkspaceIcon.Edit);
            WorkspaceStyle.StyleAction(toolStripButtonEnableTranslation, WorkspaceIcon.Translation);
            statusStrip1.BackColor = WorkspaceStyle.Surface;
            statusStrip1.ForeColor = WorkspaceStyle.Muted;
            foreach (var client in Controls.OfType<MdiClient>())
            {
                client.BackColor = WorkspaceStyle.Canvas;
            }
        }

        private void ShowNewForm(object sender, EventArgs e) => CreateNewSong();

        internal void CreateNewSong()
        {
            SongTemplateMapper stm = new SongTemplateMapper(_settings);
            Song sng = stm.CreateNewSong();
            stm.ApplyFormattingFromSettings(sng);

            CreateSongEditorChildForm(sng, null, false);
            Serilog.Log.ForContext<SongEditor>().Information("Se abrió una canción nueva en el editor");
        }

        /// <summary>
        /// Opens a new song file editor based on the given song object
        /// </summary>
        /// <param name="sng"></param>
        public void OpenNewSongObject(Song sng)
        {
            SongTemplateMapper stm = new SongTemplateMapper(_settings);
            stm.ApplyFormattingFromSettings(sng);

            CreateSongEditorChildForm(sng, null, true);
        }

        /// <summary>
        /// Event handler for opening an existing file
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void OpenFile(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                InitialDirectory = _fileBoxInitialDir,
                CheckFileExists = true,
                CheckPathExists = true,
                Multiselect = false,
                Title = StringResources.OpenSong,
                Filter = GetOpenFileBoxFilter(),
                FilterIndex = _fileOpenBoxFilterIndex
            };

            if (openFileDialog.ShowDialog(this) == DialogResult.OK)
            {
                string fileName = openFileDialog.FileName;
                _fileBoxInitialDir = Path.GetDirectoryName(fileName);
                _fileOpenBoxFilterIndex = openFileDialog.FilterIndex;

                ISongFilePlugin plugin = null;
                var  plugins = GetOpenFilePlugins();
                if (_fileOpenBoxFilterIndex > 1 && _fileOpenBoxFilterIndex  <= plugins.Count + 1)
                {
                    plugin = plugins[_fileOpenBoxFilterIndex - 2];
                }

                OpenSong(fileName, plugin);
            }
        }

        /// <summary>
        /// Opens a new song in a song editor child window
        /// </summary>
        /// <param name="fileName"></param>
        /// <param name="plugin"></param>
        public void OpenSong(string fileName, ISongFilePlugin plugin = null)
        {
            for (int i = 0; i < MdiChildren.Count(); i++)
            {
                EditorChildMetaData md = (EditorChildMetaData)MdiChildren[i].Tag;
                if (!string.IsNullOrEmpty(md.Filename) && 
                    String.Compare(
                    Path.GetFullPath(md.Filename).TrimEnd('\\'),
                    Path.GetFullPath(fileName).TrimEnd('\\'),
                    StringComparison.InvariantCultureIgnoreCase) == 0)
                {
                    MdiChildren[i].Show();
                    MdiChildren[i].Focus();
                    return;
                }
            }

            try
            {
                if (plugin == null)
                {
                    plugin = _songFiles.Resolve(fileName);
                }
                var sng = plugin.Load(fileName);

                SongTemplateMapper stm = new SongTemplateMapper(_settings);
                // Set default formattig if none exists
                if (sng.Formatting == null) {
                    stm.ApplyFormattingFromSettings(sng);
                }
                // Set default background if none is set
                foreach (var p in sng.Parts)
                {
                    foreach (var s in p.Slides)
                    {
                        if (s.Background == null)
                        {
                            s.Background = stm.GetDefaultBackground();
                        }
                    }
                }

                CreateSongEditorChildForm(sng, fileName, false, plugin);
            }
            catch (NotImplementedException)
            {
                MessageBox.Show(StringResources.SongFormatNotSupported, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception e)
            {
                Serilog.Log.ForContext<SongEditor>().Error(e, "No se pudo abrir la canción {Archivo}", fileName);
                MessageBox.Show(StringResources.SongFileHasErrors + @" (" + e.Message + @")!", Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Creates a song editor child form with the given song and file name
        /// </summary>
        /// <param name="sng">Song</param>
        /// <param name="fileName">File name, may be null</param>
        /// <param name="forceSaveCheck">Force check for save file</param>
        /// <returns></returns>
        private void CreateSongEditorChildForm(Song sng, string fileName, bool forceSaveCheck, ISongFilePlugin format = null)
        {
            int? hashCode = forceSaveCheck ? null : GetDocumentHash(sng);
            SongEditorChild childForm = new SongEditorChild(_settings, _imgManager, sng)
            {
                Tag = new EditorChildMetaData(fileName, hashCode, format),
                MdiParent = this
            };
            childForm.FormClosing += childForm_FormClosing;
            childForm.Show();
            
            // Se status
            SetStatus(string.Format(StringResources.LoadedSong, sng.Title));

            // Set window title if new song
            if (fileName == null)
            {
                childForm.SetWindowTitle(sng.Title + @" " + ++_childFormNumber);
            }
        }

        /// <summary>
        /// Returns the filter string used in open file dialogs
        /// </summary>
        /// <returns></returns>
        private string GetOpenFileBoxFilter()
        {
            String exts = String.Empty;
            String fltr = String.Empty;
            foreach (var t in GetOpenFilePlugins())
            {
                if (exts != String.Empty)
                {
                    exts += ";";
                }
                exts += "*" + t.GetFileExtension();
                if (fltr != string.Empty)
                {
                    fltr += "|";
                }
                fltr += t.GetFileTypeDescription() + " (*" + t.GetFileExtension() + ")|*" + t.GetFileExtension();
            }
            return "Todas las canciones (" + exts + ")|" + exts + "|" + fltr + "|Todos los archivos (*.*)|*.*";
        }

        /// <summary>
        /// Get song file plugins which can open files
        /// </summary>
        /// <returns></returns>
        private IReadOnlyList<ISongFilePlugin> GetOpenFilePlugins() => _songFiles.Writers;

        private void ExitToolsStripMenuItem_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void DoCopy(Control control)
        {
            if (control is ContainerControl)
                DoCopy(((ContainerControl)control).ActiveControl);
            else if (control.GetType() == typeof(TextBox))
                ((TextBox)control).Copy();
            else if (control.GetType() == typeof(RichTextBox))
                ((RichTextBox)control).Copy();
        }

        private void DoCut(Control control)
        {
            if (control is ContainerControl)
                DoCut(((ContainerControl)control).ActiveControl);
            else if (control.GetType() == typeof(TextBox))
                ((TextBox)control).Cut();
            else if (control.GetType() == typeof(RichTextBox))
                ((RichTextBox)control).Cut();
        }

        private void DoPaste(Control control)
        {
            if (control is ContainerControl)
                DoPaste(((ContainerControl)control).ActiveControl);
            else if (control.GetType() == typeof(TextBox))
                ((TextBox)control).Paste();
            else if (control.GetType() == typeof(RichTextBox))
                ((RichTextBox)control).Paste();
        }

        private void CutToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (ActiveMdiChild != null)
            {
                DoCut(ActiveMdiChild.ActiveControl);
            }
        }

        private void CopyToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (ActiveMdiChild != null)
            {
                DoCopy(ActiveMdiChild.ActiveControl);
            }
        }

        private void PasteToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (ActiveMdiChild != null)
            {
                DoPaste(ActiveMdiChild.ActiveControl);
            }
        }

        private void ToolBarToolStripMenuItem_Click(object sender, EventArgs e)
        {
            toolStrip.Visible = toolBarToolStripMenuItem.Checked;
        }

        private void StatusBarToolStripMenuItem_Click(object sender, EventArgs e)
        {
            statusStrip1.Visible = statusBarToolStripMenuItem.Checked;
        }

        private void CascadeToolStripMenuItem_Click(object sender, EventArgs e)
        {
            LayoutMdi(MdiLayout.Cascade);
        }

        private void TileVerticalToolStripMenuItem_Click(object sender, EventArgs e)
        {
            LayoutMdi(MdiLayout.TileVertical);
        }

        private void TileHorizontalToolStripMenuItem_Click(object sender, EventArgs e)
        {
            LayoutMdi(MdiLayout.TileHorizontal);
        }

        private void ArrangeIconsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            LayoutMdi(MdiLayout.ArrangeIcons);
        }

        private void CloseAllToolStripMenuItem_Click(object sender, EventArgs e)
        {
            foreach (Form childForm in MdiChildren)
            {
                childForm.Close();
            }
        }

        private void aboutToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AboutDialog ab = new AboutDialog(_settings.UpdateCheckUrl, _settings.AuthorInfo);
            ab.ShowDialog(this);
        }

        private void webToolStripMenuItem_Click(object sender, EventArgs e)
        {
            WindowsShell.Open(_settings.Weburl);
        }

        private void optionsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ProgramSettingsDialog stWnd = new ProgramSettingsDialog(_settings);
            String dataDirectory = Settings.Default.DataDirectory;
            stWnd.ShowDialog(this);
            if (dataDirectory != Settings.Default.DataDirectory)
            {
                _fileBoxInitialDir = _settings.DataDirectory + Path.DirectorySeparatorChar + _settings.SongDir;

                // Fire event
                if (DataDirChanged != null)
                {
                    DataDirChanged(this, new EventArgs());
                }
            }
        }

        private void EditorWindow_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (WindowState != FormWindowState.Maximized)
            {
                _settings.EditorWindowSize = Size;
            }
            _settings.EditorWindowState = WindowState;
        }

        /// <summary>
        /// Displays a message in the status bar for 2 seconds
        /// </summary>
        /// <param name="text"></param>
        private void SetStatus(string text)
        {
            toolStripStatusLabel1.Text = text;
            Timer statusTimer = new Timer
            {
                Interval = StatusMessageDuration
            };
            statusTimer.Tick += statusTimer_Tick;
            statusTimer.Start();
        }

        private void statusTimer_Tick(object sender, EventArgs e)
        {
            toolStripStatusLabel1.Text = string.Empty;
            ((Timer)sender).Stop();
            ((Timer)sender).Dispose();
        }

        private void selectAllToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (ActiveMdiChild != null && ActiveMdiChild.ActiveControl != null)
            {
                DoSelectAll(ActiveMdiChild.ActiveControl);
            }
        }

        private void DoSelectAll(Control control)
        {
            if (control is ContainerControl)
            {
                DoSelectAll(((ContainerControl)control).ActiveControl);
            }
            else if (control.GetType() == typeof(TextBox))
            {
                ((TextBox)control).SelectAll();
            }
            else if (control.GetType() == typeof(RichTextBox))
            {
                ((RichTextBox)control).SelectAll();
            }
        }

        private void undoToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (ActiveMdiChild != null && ActiveMdiChild.ActiveControl != null)
            {
                DoUndo(ActiveMdiChild.ActiveControl);
            }
        }

        private void DoUndo(Control control)
        {
            if (control is ContainerControl)
            {
                DoUndo(((ContainerControl)control).ActiveControl);
            }
            else if (control.GetType() == typeof(TextBox))
            {
                ((TextBox)control).Undo();
            }
            else if (control.GetType() == typeof(RichTextBox))
            {
                ((RichTextBox)control).Undo();
            }
        }

        private void redoToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (ActiveMdiChild != null && ActiveMdiChild.ActiveControl != null)
            {
                DoRedo(ActiveMdiChild.ActiveControl);
            }
        }

        private void DoRedo(Control control)
        {
            if (control is ContainerControl)
            {
                DoRedo(((ContainerControl)control).ActiveControl);
            }
            else if (control.GetType() == typeof(TextBox))
            {
                ((TextBox)control).ClearUndo();
            }
            else if (control.GetType() == typeof(RichTextBox))
            {
                ((RichTextBox)control).ClearUndo();
            }
        }

        private void liedSchliessenToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (ActiveMdiChild != null)
            {
                ActiveMdiChild.Close();
            }
        }

        private void allesSchliessenToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (MdiChildren.Any())
            {
                foreach (var c in MdiChildren)
                {
                    c.Close();
                }
            }
        }

        private void EditorWindow_Load(object sender, EventArgs e)
        {
            // Set size and window state
            WindowState = _settings.EditorWindowState;
            Size = _settings.EditorWindowSize;

        }

        private void datenverzeichnisAnzeigenToolStripMenuItem_Click(object sender, EventArgs e)
        {
            WindowsShell.Open(_settings.DataDirectory);
        }

        private void toolStripButton2_Click(object sender, EventArgs e)
        {
            WindowsShell.Open(_settings.DataDirectory);
        }

        private void fehlerMeldenToolStripMenuItem_Click(object sender, EventArgs e)
        {
            WindowsShell.Open(_settings.BugReportUrl);
        }

        private void EditorWindow_FormClosed(object sender, FormClosedEventArgs e)
        {
            GC.Collect();
        }

        private void contentsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            WindowsShell.Open(_settings.HelpUrl);
        }

        private void toolStripButtonEnableTranslation_Click(object sender, EventArgs e)
        {
            toolStripMenuItem1_Click(sender, e);
        }

        private void toolStripMenuItem1_Click(object sender, EventArgs e)
        {
            if (ActiveMdiChild != null)
            {
                var wnd = ((SongEditorChild)ActiveMdiChild);
                wnd.EnableTranslation(!wnd.Song.HasTranslation());
            }
        }

        private void toolStripButtonSwitchInputMode_Click(object sender, EventArgs e)
        {
            if (ActiveMdiChild != null)
            {
                var wnd = ((SongEditorChild)ActiveMdiChild);
                wnd.InputMode = wnd.InputMode == SongEditorChild.SongStructureDisplayMode.Structured 
                    ? SongEditorChild.SongStructureDisplayMode.Textual 
                    : SongEditorChild.SongStructureDisplayMode.Structured;
            }
        }
    }
}
