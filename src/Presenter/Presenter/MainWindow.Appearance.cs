using System;
using System.Drawing;
using System.Windows.Forms;
using Presentador.Controls;
using Presentador.Manager;
using Presentador.Projection;
using Presentador.Properties;

namespace Presentador
{
    public partial class MainWindow
    {
        private Label _projectionStatus;
        private Label _emptySongDetails;
        private Label _emptySongList;
        private Label _setlistName;
        private Label _setlistSummary;
        private Label _emptySetlist;
        private ToolStripMenuItem _newSetlistMenuItem;
        private ToolStripMenuItem _saveSetlistMenuItem;
        private ToolStripMenuItem _saveSetlistAsMenuItem;

        private void InitializeAppearance()
        {
            SuspendLayout();
            BackColor = WorkspaceStyle.Canvas;
            ForeColor = WorkspaceStyle.Ink;
            Icon = Properties.Resources.Computer;

            ArrangeWorkspace();
            ArrangeProjectionSidebar();
            ArrangeSongLibrary();
            ArrangeVideoControls();
            ArrangeLiveTextControls();
            CreateSetlistMenu();
            WorkspaceStyle.StyleMenu(menuStrip1);
            WorkspaceStyle.StyleToolbar(toolStrip1);
            ConfigureToolbar();
            ConfigureTransitionMenu();
            ConfigureSupportingIcons();
            Controls.Add(CreateOperatorHeader());

            // El panel de trabajo debe ocupar el espacio que dejan las barras superiores.
            splitContainerLayerContent.Parent.BringToFront();

            foreach (var tabs in new[] { tabControl1, tabControlTextLayer, tabControl2 })
            {
                WorkspaceStyle.StyleTabs(tabs);
            }

            WorkspaceStyle.StyleButtons(splitContainerLayerContent.Parent);
            SetListActions();
            WorkspaceStyle.StyleIconButton(buttonToggleLayer2, WorkspaceIcon.HideLayer, "Ocultar primer plano");
            WorkspaceStyle.StyleIconButton(buttonToggleLayer1, WorkspaceIcon.HideLayer, "Ocultar fondo");
            CreateEmptyStates();
            UpdateProjectionStatus();
            ResumeLayout(performLayout: true);
        }

        private void ArrangeWorkspace()
        {
            var workspace = new Panel
            {
                Name = "workspace",
                Dock = DockStyle.Fill,
                Padding = new Padding(14, 10, 14, 12),
                BackColor = WorkspaceStyle.Canvas
            };
            var sidebar = new Panel
            {
                Name = "projectionSidebar",
                Dock = DockStyle.Left,
                Width = customGroupBox1.Width + 12,
                Padding = new Padding(0, 0, 12, 0),
                BackColor = WorkspaceStyle.Canvas
            };

            customGroupBox1.Dock = DockStyle.Fill;
            customGroupBox1.Title = "PROYECCIÓN";
            customGroupBox2.Title = "PRIMER PLANO";
            customGroupBox3.Title = "FONDOS E IMÁGENES";
            foreach (var card in new[] { customGroupBox1, customGroupBox2, customGroupBox3 })
            {
                card.BorderStyle = BorderStyle.None;
                card.BackColor = WorkspaceStyle.Surface;
            }

            splitContainerLayerContent.SplitterWidth = 12;
            splitContainerLayerContent.BackColor = WorkspaceStyle.Canvas;
            sidebar.Controls.Add(customGroupBox1);
            workspace.Controls.Add(splitContainerLayerContent);
            workspace.Controls.Add(sidebar);
            Controls.Add(workspace);
            void AdjustSidebar() => sidebar.Width = Math.Clamp((int)(workspace.DisplayRectangle.Width * 0.25),
                workspace.LogicalToDeviceUnits(234), workspace.LogicalToDeviceUnits(326));
            workspace.ClientSizeChanged += (_, _) => AdjustSidebar();
            workspace.DpiChangedAfterParent += (_, _) => AdjustSidebar();
            AdjustSidebar();

            pictureBoxbeamerPreview.BackColor = WorkspaceStyle.Header;
            pictureBoxbeamerPreview.AccessibleName = "Vista previa de la proyección";
        }

        private void ArrangeProjectionSidebar()
        {
            var body = new TableLayoutPanel
            {
                Name = "projectionSidebarContent",
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                Padding = new Padding(8, 32, 8, 8)
            };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, 134));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));

            tabControl1.Dock = DockStyle.Fill;
            tabControl1.Margin = Padding.Empty;
            body.Controls.Add(tabControl1, 0, 0);

            var previewHeader = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            var previewTitle = new Label
            {
                Text = "Vista previa",
                Font = WorkspaceStyle.HeadingFont,
                ForeColor = WorkspaceStyle.Ink,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            buttonToggleLayerMode.Dock = DockStyle.Right;
            buttonToggleLayerMode.Width = 26;
            buttonToggleLayerMode.AccessibleName = "Vincular primer plano y fondo";
            previewHeader.Controls.Add(previewTitle);
            previewHeader.Controls.Add(buttonToggleLayerMode);
            body.Controls.Add(previewHeader, 0, 1);

            pictureBoxbeamerPreview.Dock = DockStyle.Fill;
            pictureBoxbeamerPreview.Margin = Padding.Empty;
            pictureBoxbeamerPreview.SizeMode = PictureBoxSizeMode.Zoom;
            body.Controls.Add(pictureBoxbeamerPreview, 0, 2);
            body.Controls.Add(CreateLayerControls(), 0, 3);
            void AdjustPreview() => body.RowStyles[2].Height = Math.Max(body.LogicalToDeviceUnits(58),
                Math.Min(body.DisplayRectangle.Width * 9 / 16, body.DisplayRectangle.Height / 4));
            body.ClientSizeChanged += (_, _) => AdjustPreview();
            body.DpiChangedAfterParent += (_, _) => AdjustPreview();

            customGroupBox1.Controls.Add(body);
            body.SendToBack();

            ArrangeSetlist();
        }

        private void ArrangeSetlist()
        {
            tabPage3.Text = "Lista";
            tabPage3.Padding = new Padding(4);

            var information = new Panel { Dock = DockStyle.Top, Height = 47, Padding = new Padding(4, 0, 4, 2) };
            _setlistName = new Label
            {
                Name = "setlistName", Dock = DockStyle.Top, Height = 25, AutoEllipsis = true,
                Font = WorkspaceStyle.HeadingFont, ForeColor = WorkspaceStyle.Ink,
                TextAlign = ContentAlignment.BottomLeft
            };
            _setlistSummary = new Label
            {
                Name = "setlistSummary", Dock = DockStyle.Fill, AutoEllipsis = true,
                Font = WorkspaceStyle.BodyFont, ForeColor = WorkspaceStyle.Muted,
                TextAlign = ContentAlignment.MiddleLeft
            };
            information.Controls.Add(_setlistSummary);
            information.Controls.Add(_setlistName);

            var fileActions = CreateSetlistActions("setlistFileActions", DockStyle.Top,
                buttonSetListClear, buttonOpenSetList, buttonSaveSetList);
            var rowActions = CreateSetlistActions("setlistActions", DockStyle.Bottom,
                buttonSetListUp, buttonSetListDown, buttonSetListRem);

            listViewSetList.Dock = DockStyle.Fill;
            listViewSetList.ShowItemToolTips = true;
            listViewSetList.AccessibleName = "Canciones de la lista en orden de proyección";
            listViewSetList.ClientSizeChanged += (_, _) => FitSetlistColumn();
            listViewSetList.RowsReordered += (_, _) => RefreshSetlist();

            _emptySetlist = new Label
            {
                Name = "emptySetlist", Dock = DockStyle.Fill, BackColor = WorkspaceStyle.Surface,
                ForeColor = WorkspaceStyle.Muted, Font = WorkspaceStyle.BodyFont,
                TextAlign = ContentAlignment.MiddleCenter, Padding = new Padding(8),
                Text = "Selecciona una canción y pulsa «Añadir a la lista», o abre una lista guardada."
            };

            tabPage3.Controls.Add(rowActions);
            tabPage3.Controls.Add(fileActions);
            tabPage3.Controls.Add(information);
            tabPage3.Controls.Add(_emptySetlist);
            listViewSetList.BringToFront();
            _emptySetlist.BringToFront();
            FitSetlistColumn();
        }

        private void FitSetlistColumn()
        {
            listViewSetList.Columns[0].Width = System.Math.Max(1,
                listViewSetList.ClientSize.Width - SystemInformation.VerticalScrollBarWidth);
        }

        private static FlowLayoutPanel CreateSetlistActions(string name, DockStyle dock, params Button[] actions)
        {
            var listActions = WorkspaceStyle.CreateCommandBar(name, dock);
            foreach (var action in actions)
            {
                action.Dock = DockStyle.None;
                action.Margin = new Padding(2);
                listActions.Controls.Add(action);
            }
            return listActions;
        }

        private void ArrangeSongLibrary()
        {
            var grid = new TableLayoutPanel { Name = "songWorkspace", Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var library = new Panel { Name = "songLibrary", Dock = DockStyle.Fill, Margin = new Padding(4) };
            songSearchTextBox.Dock = DockStyle.Top;
            buttonSetListAdd.Dock = DockStyle.Top;
            songSearchTextBox.TabIndex = 0;
            buttonSetListAdd.TabIndex = 2;
            listViewSongs.Dock = DockStyle.Fill;
            listViewSongs.TabIndex = 1;
            listViewSongs.AccessibleName = "Canciones de la biblioteca";
            library.Controls.Add(listViewSongs);
            library.Controls.Add(buttonSetListAdd);
            library.Controls.Add(songSearchTextBox);
            grid.Controls.Add(library, 0, 0);

            var details = new Panel { Name = "songDetails", Dock = DockStyle.Fill, Margin = new Padding(4) };
            var header = new TableLayoutPanel
            {
                Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2, RowCount = 1
            };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            label3.AutoSize = false;
            label3.AutoEllipsis = true;
            label3.Dock = DockStyle.Fill;
            label3.TextAlign = ContentAlignment.MiddleLeft;
            label3.Font = WorkspaceStyle.HeadingFont;
            WorkspaceStyle.SizeCommandButton(buttonSongViewModeStructure);
            WorkspaceStyle.SizeCommandButton(buttonSongViewModeSequence);
            var actions = CreateSetlistActions("songViewModeActions", DockStyle.Fill, buttonSongViewModeStructure, buttonSongViewModeSequence);
            header.Controls.Add(label3, 0, 0);
            header.Controls.Add(actions, 1, 0);
            songDetailElement.Dock = DockStyle.Fill;
            details.Controls.Add(songDetailElement);
            details.Controls.Add(header);
            grid.Controls.Add(details, 1, 0);
            tabPage1.Controls.Add(grid);

            void AdjustLibraryWidth() => grid.ColumnStyles[0].Width = Math.Clamp((int)(grid.DisplayRectangle.Width * 0.32),
                grid.LogicalToDeviceUnits(146), grid.LogicalToDeviceUnits(300));
            grid.ClientSizeChanged += (_, _) => AdjustLibraryWidth();
            grid.DpiChangedAfterParent += (_, _) => AdjustLibraryWidth();
            AdjustLibraryWidth();
        }

        private void ArrangeVideoControls()
        {
            var commands = CreateSetlistActions("webVideoActions", DockStyle.Top, buttonPlayWebVideo, buttonStopWebVideo);
            tabPageWebVideo.Controls.Add(commands);
            var fields = new TableLayoutPanel
            {
                Name = "webVideoFields", Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2, RowCount = 2, Padding = new Padding(6), MaximumSize = new Size(640, 0)
            };
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            labelWebVideoService.AutoSize = true;
            labelVideoId.AutoSize = true;
            labelWebVideoService.Anchor = AnchorStyles.Left;
            labelVideoId.Anchor = AnchorStyles.Left;
            comboBoxWebVideoService.Dock = DockStyle.Fill;
            textBoxWebVideoID.Dock = DockStyle.Fill;
            fields.Controls.Add(labelWebVideoService, 0, 0);
            fields.Controls.Add(comboBoxWebVideoService, 1, 0);
            fields.Controls.Add(labelVideoId, 0, 1);
            fields.Controls.Add(textBoxWebVideoID, 1, 1);
            tabPageWebVideo.Controls.Add(fields);
        }

        private void ArrangeLiveTextControls()
        {
            WorkspaceStyle.StyleCommandButton(buttonShowLiveText, WorkspaceIcon.Play, "Proyectar texto");
            tabPage2.Padding = new Padding(6);
            tabPage2.Controls.Add(CreateSetlistActions("liveTextActions", DockStyle.Bottom, buttonShowLiveText));
            textBoxLiveText.Dock = DockStyle.Fill;
            textBoxLiveText.BringToFront();
            tabPage5.AutoScroll = true;
        }

        private void CreateSetlistMenu()
        {
            var menu = new ToolStripMenuItem("Lista de canciones", WorkspaceIcons.Get(WorkspaceIcon.Playlist, WorkspaceStyle.Accent));
            _newSetlistMenuItem = new ToolStripMenuItem("Nueva lista", null, buttonSetListClear_Click);
            var open = new ToolStripMenuItem("Abrir lista…", null, buttonOpenSetList_Click, Keys.Control | Keys.O);
            _saveSetlistMenuItem = new ToolStripMenuItem("Guardar lista", null, buttonSaveSetList_Click, Keys.Control | Keys.S);
            _saveSetlistAsMenuItem = new ToolStripMenuItem("Guardar lista como…", null, (_, _) => TrySaveSetlist(saveAs: true),
                Keys.Control | Keys.Shift | Keys.S);
            menu.DropDownItems.AddRange([_newSetlistMenuItem, open, _saveSetlistMenuItem, _saveSetlistAsMenuItem]);
            dateiToolStripMenuItem.DropDownItems.Insert(0, menu);
        }

        private Control CreateLayerControls()
        {
            var layers = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 4, 0, 0),
                ColumnCount = 4,
                RowCount = 2
            };
            layers.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 78));
            layers.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layers.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 32));
            layers.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 26));
            layers.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            layers.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

            label6.Text = "Primer plano";
            label14.Text = "Fondo";
            trackBarFadeTime.TickStyle = TickStyle.None;
            trackBarFadeTimeLayer1.TickStyle = TickStyle.None;
            trackBarFadeTime.AccessibleName = "Duración de la transición del primer plano";
            trackBarFadeTimeLayer1.AccessibleName = "Duración de la transición del fondo";

            Control[] row1 = [label6, trackBarFadeTime, labelFadeTime, buttonToggleLayer2];
            Control[] row2 = [label14, trackBarFadeTimeLayer1, labelFadeTimeLayer1, buttonToggleLayer1];
            for (int column = 0; column < row1.Length; column++)
            {
                foreach (var control in new[] { row1[column], row2[column] })
                {
                    control.Dock = DockStyle.Fill;
                    control.Margin = new Padding(1);
                    if (control is Label text)
                    {
                        text.TextAlign = ContentAlignment.MiddleLeft;
                        text.ForeColor = WorkspaceStyle.Muted;
                    }
                }

                layers.Controls.Add(row1[column], column, 0);
                layers.Controls.Add(row2[column], column, 1);
            }
            return layers;
        }

        private Control CreateOperatorHeader()
        {
            var header = new TableLayoutPanel
            {
                Name = "operatorHeader",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 3,
                RowCount = 1,
                Padding = new Padding(16, 12, 16, 12),
                BackColor = WorkspaceStyle.Header
            };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            var logo = new PictureBox
            {
                Size = new Size(29, 29),
                Margin = new Padding(0, 0, 10, 0),
                Anchor = AnchorStyles.Left,
                BackColor = WorkspaceStyle.Header,
                Image = Icon.ToBitmap(),
                SizeMode = PictureBoxSizeMode.Zoom,
                TabStop = false
            };
            var title = new Label
            {
                Text = "Presentador",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = WorkspaceStyle.BrandFont,
                ForeColor = Color.White
            };
            _projectionStatus = new Label
            {
                Name = "projectionStatus",
                AutoSize = true,
                Anchor = AnchorStyles.Right,
                Margin = Padding.Empty,
                Padding = new Padding(11, 5, 11, 5),
                Font = WorkspaceStyle.BodyFont
            };
            header.Controls.Add(logo, 0, 0);
            header.Controls.Add(title, 1, 0);
            header.Controls.Add(_projectionStatus, 2, 0);
            return header;
        }

        private void ConfigureToolbar()
        {
            toolStrip1.Items.Remove(toolStripButtonProjectionOn);
            toolStrip1.Items.Insert(0, toolStripButtonProjectionOn);

            WorkspaceStyle.StyleAction(toolStripButtonProjectionOn, WorkspaceIcon.Play, "Proyectar", primary: true);
            WorkspaceStyle.StyleAction(toolStripButtonProjectionOff, WorkspaceIcon.Stop, "Ocultar");
            WorkspaceStyle.StyleAction(toolStripButtonBlackout, WorkspaceIcon.Blackout, "Pantalla negra");
            WorkspaceStyle.StyleAction(toolStripButton5, WorkspaceIcon.Edit, "Editor");
            WorkspaceStyle.StyleAction(toolStripButton1, WorkspaceIcon.Search);
            WorkspaceStyle.StyleAction(toolStripButtonImportFile, WorkspaceIcon.Import, "Importar");
            WorkspaceStyle.StyleAction(toolStripButtonDataFolder, WorkspaceIcon.Folder);
            WorkspaceStyle.StyleAction(toolStripButton4, WorkspaceIcon.Settings, "Ajustes");
            WorkspaceStyle.StyleAction(toolStripButtonDisplaySettings, WorkspaceIcon.Monitor);
            WorkspaceStyle.StyleAction(toolStripButtonChromaKeying, WorkspaceIcon.ColorFilter);
            WorkspaceStyle.StyleAction(toolStripButtonQA, WorkspaceIcon.Check);
            WorkspaceStyle.StyleAction(toolStripButtonToggleTranslationText, WorkspaceIcon.Translation);
            toolStripButton4.Alignment = ToolStripItemAlignment.Right;
        }

        private void ConfigureSupportingIcons()
        {
            WorkspaceStyle.StyleIconButton(buttonResetImageQueue, WorkspaceIcon.Delete, "Vaciar la cola de imágenes");
            WorkspaceStyle.StyleCommandButton(buttonPlayWebVideo, WorkspaceIcon.Play, "Proyectar video web");
            WorkspaceStyle.StyleCommandButton(buttonStopWebVideo, WorkspaceIcon.Stop, "Detener video web");
            songDetailElement.NextSongIcon = WorkspaceIcons.Get(WorkspaceIcon.Next, WorkspaceStyle.Accent, 16);
            songDetailElement.PreviousSongIcon = WorkspaceIcons.Get(WorkspaceIcon.Previous, WorkspaceStyle.Accent, 16);
            buttonToggleLayerMode.DpiChangedAfterParent += (_, _) => SetLinkLayerUi();
            SetLinkLayerUi();
        }

        private void ConfigureTransitionMenu()
        {
            var menu = new ToolStripMenuItem("Transición de diapositivas") { Name = "projectionTransitionMenu" };
            (ProjectionTransition Effect, string Label)[] choices =
            [
                (ProjectionTransition.Cut, "Inmediata"), (ProjectionTransition.Fade, "Fundido"),
                (ProjectionTransition.Slide, "Deslizamiento"), (ProjectionTransition.Zoom, "Acercamiento")
            ];
            foreach (var (effect, label) in choices)
            {
                var option = new ToolStripMenuItem(label) { Tag = effect };
                option.Click += (_, _) => ChangeTransition(effect);
                menu.DropDownItems.Add(option);
            }

            menu.DropDownOpening += (_, _) =>
            {
                foreach (ToolStripMenuItem option in menu.DropDownItems)
                    option.Checked = (ProjectionTransition)option.Tag == Settings.Default.ProjectionTransition;
            };
            präsentationToolStripMenuItem.DropDownItems.Add(menu);
        }

        private void ChangeTransition(ProjectionTransition effect)
        {
            var previous = Settings.Default.ProjectionTransition;
            try
            {
                Settings.Default.ProjectionTransition = effect;
                Settings.Default.Save();
                log.Information("Se cambió la transición de proyección a {Transicion}", effect);
            }
            catch (System.Exception error)
            {
                Settings.Default.ProjectionTransition = previous;
                log.Error(error, "No se pudo guardar la transición de proyección");
                MessageBox.Show(this, "No se pudo guardar el efecto de transición.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void SetListActions()
        {
            SetListButton(buttonSetListAdd, "Añadir a la lista", "Añadir la canción seleccionada", WorkspaceIcon.Add);
            SetListButton(buttonSetListUp, "Subir", "Subir la canción seleccionada", WorkspaceIcon.Up);
            SetListButton(buttonSetListDown, "Bajar", "Bajar la canción seleccionada", WorkspaceIcon.Down);
            SetListButton(buttonSetListRem, "Quitar", "Quitar la canción seleccionada de la lista", WorkspaceIcon.Close);
            SetListButton(buttonOpenSetList, "Abrir", "Abrir lista (Ctrl+O)", WorkspaceIcon.Folder);
            SetListButton(buttonSaveSetList, "Guardar", "Guardar lista (Ctrl+S)", WorkspaceIcon.Save);
            SetListButton(buttonSetListClear, "Nueva", "Crear una lista nueva", WorkspaceIcon.Playlist);
            buttonSetListAdd.Enabled = false;
        }

        private void SetListButton(Button button, string text, string description, WorkspaceIcon icon)
        {
            button.Text = text;
            WorkspaceStyle.StyleCommandButton(button, icon, description);
            toolTipMyTooltip.SetToolTip(button, description);
        }

        private void CreateEmptyStates()
        {
            _emptySongList = new Label
            {
                Name = "emptySongList",
                Dock = DockStyle.Fill,
                BackColor = WorkspaceStyle.Surface,
                ForeColor = WorkspaceStyle.Muted,
                Font = WorkspaceStyle.BodyFont,
                TextAlign = ContentAlignment.MiddleCenter,
                Padding = new Padding(12),
                Text = "Tu biblioteca está vacía. Usa «Importar» para añadir canciones."
            };
            listViewSongs.Parent.Controls.Add(_emptySongList);
            _emptySongList.BringToFront();
            listViewSongs.SelectedIndexChanged += (_, _) => ShowSelectedLibrarySong();

            _emptySongDetails = new Label
            {
                Name = "emptySongDetails",
                Dock = DockStyle.Fill,
                BackColor = WorkspaceStyle.Canvas,
                ForeColor = WorkspaceStyle.Muted,
                Font = WorkspaceStyle.BodyFont,
                TextAlign = ContentAlignment.MiddleCenter,
                Padding = new Padding(18),
                Text = "Selecciona una canción para ver sus diapositivas."
            };
            songDetailElement.Parent.Controls.Add(_emptySongDetails);
            _emptySongDetails.BringToFront();
        }

        private void UpdateProjectionStatus()
        {
            var (text, background, foreground) = toolStripButtonProjectionOn.Checked
                ? ("Proyección activa", Color.FromArgb(16, 68, 56), Color.FromArgb(173, 249, 218))
                : toolStripButtonBlackout.Checked
                    ? ("Pantalla negra", Color.FromArgb(65, 50, 24), Color.FromArgb(255, 219, 147))
                    : ("Proyección oculta", Color.FromArgb(43, 58, 84), Color.FromArgb(222, 233, 251));

            _projectionStatus.Text = "●  " + text;
            _projectionStatus.AccessibleName = text;
            _projectionStatus.BackColor = background;
            _projectionStatus.ForeColor = foreground;
        }

        private void StyleViewModeButtons(SongViewMode mode)
        {
            WorkspaceStyle.StyleButton(buttonSongViewModeStructure, mode == SongViewMode.Structure);
            WorkspaceStyle.StyleButton(buttonSongViewModeSequence, mode == SongViewMode.Sequence);
        }
    }
}
