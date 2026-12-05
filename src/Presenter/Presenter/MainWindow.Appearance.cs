using System;
using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using Presentador.Controls;
using Presentador.Manager;
using Presentador.Projection;
using Presentador.Properties;

namespace Presentador
{
    public partial class MainWindow
    {
        private Label _emptySongDetails;
        private Label _emptySongList;
        private Label _setlistName;
        private Label _setlistSummary;
        private Label _emptySetlist;
        private ToolStripMenuItem _newSetlistMenuItem;
        private ToolStripMenuItem _saveSetlistMenuItem;
        private ToolStripMenuItem _saveSetlistAsMenuItem;
        private SimpleButton _restoreBackgroundPanelButton;

        private void InitializeAppearance()
        {
            SuspendLayout();
            BackColor = WorkspaceStyle.Canvas;
            ForeColor = WorkspaceStyle.Ink;
            Icon = Properties.Resources.AppIcon;

            ArrangeWorkspace();
            ArrangeSystemStatus();
            ArrangeProjectionSidebar();
            ArrangeSongLibrary();
            ArrangeBible();
            ArrangeVideoControls();
            ArrangeLiveTextControls();
            ArrangeBackgroundTabs();
            CreateSetlistMenu();
            ConfigureProjectionMenus();
            ConfigureSupportingIcons();

            // El área de trabajo ocupa el espacio entre el ribbon y la barra de estado.
            splitContainerLayerContent.Parent.BringToFront();

            foreach (var tabs in new[] { tabControl1, tabControlTextLayer, tabControl2 })
                WorkspaceStyle.StyleTabs(tabs);
            foreach (var (page, icon) in new[]
            {
                (tabPage1, WorkspaceIcon.Playlist), (tabPage2, WorkspaceIcon.Edit),
                (tabPage5, WorkspaceIcon.Document), (tabPageWebVideo, WorkspaceIcon.Globe),
                (tabPage3, WorkspaceIcon.Playlist), (tabPage4, WorkspaceIcon.Clock),
                (tabPageImageBrowser, WorkspaceIcon.Image), (tabPageImageHistory, WorkspaceIcon.Clock),
                (tabPageImageFavorites, WorkspaceIcon.Check), (tabPageSlideShow, WorkspaceIcon.Play)
            })
                WorkspaceStyle.StyleTabPage(page, icon);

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

            var minimizeBackground = new SimpleButton
            {
                Name = "minimizeBackgroundPanel",
                Text = "Minimizar fondo",
                AccessibleName = "Minimizar el panel Fondos e imágenes",
                AutoSize = true,
                Padding = new Padding(6, 0, 6, 0)
            };
            _restoreBackgroundPanelButton = new SimpleButton
            {
                Name = "restoreBackgroundPanel",
                Text = "Mostrar fondo",
                AccessibleName = "Mostrar el panel Fondos e imágenes",
                AutoSize = true,
                Padding = new Padding(6, 0, 6, 0),
                Visible = false
            };
            minimizeBackground.Click += (_, _) =>
            {
                SetWorkspacePanels(showForeground: true, showBackground: false);
                _restoreBackgroundPanelButton.Focus();
            };
            _restoreBackgroundPanelButton.Click += (_, _) =>
            {
                SetWorkspacePanels(showForeground: true, showBackground: true);
                minimizeBackground.Focus();
            };
            customGroupBox3.AddHeaderAction(minimizeBackground);
            customGroupBox2.AddHeaderAction(_restoreBackgroundPanelButton);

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
                Name = "setlistName",
                Dock = DockStyle.Top,
                Height = 25,
                AutoEllipsis = true,
                Font = WorkspaceStyle.HeadingFont,
                ForeColor = WorkspaceStyle.Ink,
                TextAlign = ContentAlignment.BottomLeft
            };
            _setlistSummary = new Label
            {
                Name = "setlistSummary",
                Dock = DockStyle.Fill,
                AutoEllipsis = true,
                Font = WorkspaceStyle.BodyFont,
                ForeColor = WorkspaceStyle.Muted,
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
                Name = "emptySetlist",
                Dock = DockStyle.Fill,
                BackColor = WorkspaceStyle.Surface,
                ForeColor = WorkspaceStyle.Muted,
                Font = WorkspaceStyle.BodyFont,
                TextAlign = ContentAlignment.MiddleCenter,
                Padding = new Padding(8),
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

        private static FlowLayoutPanel CreateSetlistActions(string name, DockStyle dock, params SimpleButton[] actions)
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
            _songLibraryView = WorkspaceStyle.CreateReadOnlyGrid(listViewSongs);
            _songLibraryView.OptionsSelection.EnableAppearanceFocusedCell = false;
            _songLibraryView.Columns.AddVisible(nameof(LibrarySongRow.Title), "Canción");
            songSearchTextBox.KeyDown += SongSearchKeyDown;
            listViewSongs.ProcessGridKey += SongResultsKeyDown;
            _songLibraryView.FocusedRowChanged += (_, args) => SelectLibraryRow(_songLibraryView.GetRow(args.FocusedRowHandle) as LibrarySongRow);
            _songLibraryView.RowClick += (_, args) =>
            {
                if (_songLibraryView.GetRow(args.RowHandle) is not LibrarySongRow row)
                    return;

                if (args.Button == MouseButtons.Right)
                    AddSongToSetList(row.Key);
                else if (args.Button == MouseButtons.Left)
                    SelectLibraryRow(row);
            };
            listViewSongHistory.SelectedIndexChanged += listViewSongHistory_SelectedIndexChanged;
            var modes = new TableLayoutPanel
            {
                Name = "songViewModeActions", Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, RowCount = 1
            };
            modes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            modes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            foreach (var button in new[] { buttonSongViewModeStructure, buttonSongViewModeSequence })
            {
                WorkspaceStyle.SizeCommandButton(button);
                button.AutoSize = false;
                button.Height = button.LogicalToDeviceUnits(30);
                button.Margin = new Padding(0, 3, 0, 3);
                button.Dock = DockStyle.Fill;
                modes.Controls.Add(button);
            }
            library.Controls.Add(listViewSongs);
            library.Controls.Add(buttonSetListAdd);
            library.Controls.Add(modes);
            library.Controls.Add(CreateSongFavoritesBar());
            library.Controls.Add(songSearchTextBox);
            grid.Controls.Add(library, 0, 0);

            var details = new Panel { Name = "songDetails", Dock = DockStyle.Fill, Margin = new Padding(4) };
            label3.AutoSize = false;
            label3.AutoEllipsis = true;
            label3.Dock = DockStyle.Top;
            label3.Height = 24;
            label3.TextAlign = ContentAlignment.MiddleLeft;
            label3.Font = WorkspaceStyle.HeadingFont;
            songDetailElement.Dock = DockStyle.Fill;
            details.Controls.Add(songDetailElement);
            details.Controls.Add(label3);
            grid.Controls.Add(details, 1, 0);
            tabPage1.Controls.Add(grid);

            void AdjustLibraryWidth() => grid.ColumnStyles[0].Width = Math.Clamp((int)(grid.DisplayRectangle.Width * 0.28),
                grid.LogicalToDeviceUnits(146), grid.LogicalToDeviceUnits(300));
            grid.ClientSizeChanged += (_, _) => AdjustLibraryWidth();
            grid.DpiChangedAfterParent += (_, _) => AdjustLibraryWidth();
            AdjustLibraryWidth();
        }

        private Panel CreateSongFavoritesBar()
        {
            var bar = new Panel { Dock = DockStyle.Top, Height = 28, TabIndex = 3 };
            _onlyFavoriteSongs = new CheckEdit
            {
                Name = "onlyFavoriteSongs", Text = "Solo favoritas", Dock = DockStyle.Fill, TabIndex = 0
            };
            _onlyFavoriteSongs.CheckedChanged += (_, _) => SearchSongs(songSearchTextBox.Text);
            _toggleSongFavorite = new CheckButton
            {
                Name = "toggleSongFavorite", Dock = DockStyle.Right, Width = 30, TabIndex = 1, Enabled = false
            };
            WorkspaceStyle.StyleIconButton(_toggleSongFavorite, WorkspaceIcon.Star, "Marcar como favorita");
            _toggleSongFavorite.ToolTip = _toggleSongFavorite.AccessibleName;
            _toggleSongFavorite.Click += (_, _) => ToggleSelectedSongFavorite();
            bar.Controls.Add(_onlyFavoriteSongs);
            bar.Controls.Add(_toggleSongFavorite);
            return bar;
        }

        private void ArrangeVideoControls()
        {
            var commands = CreateSetlistActions("webVideoActions", DockStyle.Top, buttonPlayWebVideo, buttonStopWebVideo);
            tabPageWebVideo.Controls.Add(commands);
            var fields = new TableLayoutPanel
            {
                Name = "webVideoFields",
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 2,
                Padding = new Padding(6),
                MaximumSize = new Size(640, 0)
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
        }

        private void ArrangeBackgroundTabs()
        {
            var gallery = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(6),
                ColumnCount = 2,
                RowCount = 3
            };
            gallery.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            gallery.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70));
            gallery.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            gallery.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            gallery.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            searchTextBoxImages.Dock = DockStyle.Fill;
            searchTextBoxImages.PlaceHolderText = "Buscar imágenes";
            treeViewImageDirectories.Dock = DockStyle.Fill;
            treeViewImageDirectories.AccessibleName = "Carpetas de fondos";
            labelImgDirName.Dock = DockStyle.Fill;
            labelImgDirName.AutoEllipsis = true;
            labelImgDirName.Font = WorkspaceStyle.HeadingFont;
            listViewDirectoryImages.Dock = DockStyle.Fill;
            listViewDirectoryImages.AccessibleName = "Fondos de la carpeta";
            gallery.Controls.Add(searchTextBoxImages, 0, 0);
            gallery.SetColumnSpan(searchTextBoxImages, 2);
            gallery.Controls.Add(treeViewImageDirectories, 0, 1);
            gallery.SetRowSpan(treeViewImageDirectories, 2);
            gallery.Controls.Add(labelImgDirName, 1, 1);
            gallery.Controls.Add(listViewDirectoryImages, 1, 2);
            tabPageImageBrowser.Controls.Add(gallery);

            tabPageImageHistory.Padding = tabPageImageFavorites.Padding = new Padding(6);
            listViewImageHistory.Dock = listViewFavorites.Dock = DockStyle.Fill;
            buttonClearImageHistory.Text = "Limpiar historial";
            WorkspaceStyle.StyleCommandButton(buttonClearImageHistory, WorkspaceIcon.Delete, buttonClearImageHistory.Text);
            tabPageImageHistory.Controls.Add(CreateSetlistActions("imageHistoryActions", DockStyle.Top, buttonClearImageHistory));
            listViewImageHistory.BringToFront();
        }

        private void CreateSetlistMenu()
        {
            var menu = new ToolStripMenuItem("Lista de canciones", WorkspaceIcons.Get(WorkspaceIcon.Playlist, WorkspaceStyle.Accent));
            _newSetlistMenuItem = new ToolStripMenuItem("Nueva lista", null, buttonSetListClear_Click) { Name = "newSetlist" };
            var open = new ToolStripMenuItem("Abrir lista…", null, buttonOpenSetList_Click, Keys.Control | Keys.O) { Name = "openSetlist" };
            _saveSetlistMenuItem = new ToolStripMenuItem("Guardar lista", null, buttonSaveSetList_Click, Keys.Control | Keys.S) { Name = "saveSetlist" };
            _saveSetlistAsMenuItem = new ToolStripMenuItem("Guardar lista como…", null, (_, _) => TrySaveSetlist(saveAs: true),
                Keys.Control | Keys.Shift | Keys.S)
            { Name = "saveSetlistAs" };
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

        private void ConfigureProjectionMenus()
        {
            AddProjectionChoices("projectionTransitionMenu", "Transición de diapositivas",
                () => Settings.Default.ProjectionTransition, effect => Settings.Default.ProjectionTransition = effect,
            [
                (ProjectionTransition.Cut, "Inmediata"), (ProjectionTransition.Fade, "Fundido"),
                (ProjectionTransition.Slide, "Deslizamiento vertical"), (ProjectionTransition.Zoom, "Acercamiento"),
                (ProjectionTransition.SlideHorizontal, "Deslizamiento lateral"), (ProjectionTransition.Wipe, "Barrido"),
                (ProjectionTransition.Focus, "Enfoque")
            ]);
            AddProjectionChoices("projectionBackgroundEffectMenu", "Efectos del fondo",
                () => Settings.Default.ProjectionBackgroundEffect, effect => Settings.Default.ProjectionBackgroundEffect = effect,
            [
                (ProjectionBackgroundEffect.Original, "Color original"),
                (ProjectionBackgroundEffect.Dim, "Atenuar fondo"),
                (ProjectionBackgroundEffect.Grayscale, "Escala de grises")
            ], () => ProjectionManager.Instance.RedrawLayers());
        }

        private void AddProjectionChoices<T>(string name, string title, Func<T> get, Action<T> set,
            (T Value, string Label)[] choices, Action refresh = null) where T : struct, Enum
        {
            var menu = new ToolStripMenuItem(title) { Name = name };
            foreach (var (value, label) in choices)
            {
                var option = new ToolStripMenuItem(label) { Name = name + value, Tag = value, Checked = value.Equals(get()) };
                option.Click += (_, _) =>
                {
                    var previous = get();
                    try
                    {
                        set(value);
                        Settings.Default.Save();
                    }
                    catch (Exception error)
                    {
                        set(previous);
                        log.Error(error, "No se pudo guardar la preferencia de proyección {Preferencia}", name);
                        XtraMessageBox.Show(this, "No se pudo guardar la preferencia de proyección.", Text,
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    foreach (ToolStripMenuItem choice in menu.DropDownItems)
                        choice.Checked = value.Equals(choice.Tag);
                    refresh?.Invoke();
                };
                menu.DropDownItems.Add(option);
            }

            präsentationToolStripMenuItem.DropDownItems.Add(menu);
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

        private void SetListButton(SimpleButton button, string text, string description, WorkspaceIcon icon)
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
                Text = _startupStatus ?? "Tu biblioteca está vacía. Usa «Importar» para añadir canciones."
            };
            listViewSongs.Parent.Controls.Add(_emptySongList);
            _emptySongList.BringToFront();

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
            var text = toolStripButtonProjectionOn.Checked
                ? "Proyección activa"
                : toolStripButtonBlackout.Checked
                    ? "Pantalla negra"
                    : "Proyección oculta";

            _projectionStatus.Text = "●  " + text;
            _projectionStatus.AccessibleName = text;
        }

        private void StyleViewModeButtons(SongViewMode mode)
        {
            WorkspaceStyle.StyleButton(buttonSongViewModeStructure, mode == SongViewMode.Structure);
            WorkspaceStyle.StyleButton(buttonSongViewModeSequence, mode == SongViewMode.Sequence);
        }
    }
}
