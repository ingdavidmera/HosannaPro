using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using Presentador.Controls;
using Presentador.Forms;
using Presentador.Model.Bible;
using Presentador.Projection;
using Presentador.Properties;

namespace Presentador;

public partial class MainWindow
{
    private MemoEdit _biblePassagePreview;
    private GridView _bibleVerses;
    private XtraTabControl _biblePassageTabs;
    private XtraTabPage _preparedBiblePage;
    private string _pendingBibleEdition;
    private BibleVerseSelection _preparedBiblePreview;

    private void ArrangeBible()
    {
        tabPage5.SuspendLayout();
        tabPage5.AutoScroll = false;
        var layout = new TableLayoutPanel
        {
            Name = "bibleWorkspace",
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(8)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        label2.Text = "Edición";
        label4.Text = "Libro";
        label7.Text = "Capítulo";
        labelBibleVerses.Text = "Referencia";
        searchTextBoxBible.PlaceHolderText = "Ej. Juan 3:16-18";
        searchTextBoxBible.MinimumSize = new Size(0, 25);
        comboBoxBible.AccessibleName = label2.Text;
        listBoxBibleBook.AccessibleName = label4.Text;
        listBoxBibleChapter.AccessibleName = label7.Text;
        listBoxBibleBook.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        listBoxBibleChapter.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

        var download = new SimpleButton { Name = "downloadBible", Text = "Descargar…" };
        WorkspaceStyle.StyleCommandButton(download, WorkspaceIcon.Import, "Descargar una edición bíblica");
        download.Click += (_, _) => ShowBibleDownloads();
        var selectors = new TableLayoutPanel
        {
            Name = "bibleSelectors", Dock = DockStyle.Fill, AutoSize = true,
            ColumnCount = 5, RowCount = 2, Margin = Padding.Empty
        };
        (Label Caption, Control Editor, float Width)[] fields =
        [
            (label2, comboBoxBible, 32), (label4, listBoxBibleBook, 25),
            (label7, listBoxBibleChapter, 12), (labelBibleVerses, searchTextBoxBible, 31)
        ];
        for (var column = 0; column < fields.Length; column++)
        {
            var (caption, editor, width) = fields[column];
            selectors.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, width));
            caption.AutoSize = true;
            caption.Dock = DockStyle.Top;
            editor.Dock = DockStyle.Fill;
            selectors.Controls.Add(caption, column, 0);
            selectors.Controls.Add(editor, column, 1);
        }
        selectors.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        selectors.Controls.Add(download, 4, 1);
        layout.Controls.Add(selectors, 0, 0);
        labelBibleSearchMsg.AutoSize = true;
        labelBibleSearchMsg.Dock = DockStyle.Top;
        labelBibleSearchMsg.Margin = new Padding(3, 1, 3, 1);
        labelBibleSearchMsg.Visible = false;
        labelBibleSearchMsg.TextChanged += (_, _) => labelBibleSearchMsg.Visible = labelBibleSearchMsg.Text.Length > 0;
        layout.Controls.Add(labelBibleSearchMsg, 0, 1);

        var reading = new SplitContainer
        {
            Name = "bibleReading",
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterWidth = 6,
            Panel1MinSize = 60,
            Panel2MinSize = 60
        };
        reading.FixedPanel = FixedPanel.Panel2;
        listViewBibleVerses.Dock = DockStyle.Fill;
        listViewBibleVerses.AccessibleName = "Versículos del capítulo. Usa Mayús para seleccionar un rango.";
        _bibleVerses = WorkspaceStyle.CreateReadOnlyGrid(listViewBibleVerses, multiSelect: true);
        _bibleVerses.OptionsSelection.EnableAppearanceFocusedCell = false;
        _bibleVerses.OptionsCustomization.AllowSort = false;
        _bibleVerses.OptionsCustomization.AllowFilter = false;
        _bibleVerses.OptionsView.RowAutoHeight = true;
        var number = _bibleVerses.Columns.AddVisible(nameof(BibleVerse.Number), "N.º");
        number.Width = 46;
        number.OptionsColumn.FixedWidth = true;
        var verseText = new RepositoryItemMemoEdit();
        listViewBibleVerses.RepositoryItems.Add(verseText);
        _bibleVerses.Columns.AddVisible(nameof(BibleVerse.Text), "Versículo").ColumnEdit = verseText;
        _bibleVerses.SelectionChanged += (_, _) => UpdateSelectedBibleVerses();
        _biblePassagePreview = new MemoEdit { Name = "biblePassagePreview", Dock = DockStyle.Fill, AccessibleName = "Texto completo del pasaje seleccionado" };
        _biblePassagePreview.Properties.ReadOnly = true;
        _biblePassagePreview.Properties.Appearance.Font = WorkspaceStyle.BodyFont;
        reading.Panel1.Controls.Add(listViewBibleVerses);
        labelBibleTextName.Dock = DockStyle.Top;
        labelBibleTextName.AutoSize = false;
        labelBibleTextName.AutoEllipsis = true;
        labelBibleTextName.Height = 23;
        labelBibleTextName.Font = WorkspaceStyle.HeadingFont;
        labelBibleTextName.Margin = new Padding(3, 6, 6, 2);
        buttonBibleTextShow.Text = "Proyectar";
        buttonBibleTextShow.Enabled = false;
        buttonAddToBibleVerseList.Text = "Preparar";
        buttonAddToBibleVerseList.Visible = true;
        buttonAddToBibleVerseList.Enabled = false;
        WorkspaceStyle.StyleCommandButton(buttonBibleTextShow, WorkspaceIcon.Play, "Proyectar pasaje seleccionado");
        WorkspaceStyle.StyleButton(buttonBibleTextShow, primary: true);
        WorkspaceStyle.StyleCommandButton(buttonAddToBibleVerseList, WorkspaceIcon.Add, "Añadir pasaje a los preparados");
        var background = new SimpleButton { Name = "bibleBackground", Text = "Fondo…" };
        WorkspaceStyle.StyleCommandButton(background, WorkspaceIcon.Image, "Elegir la imagen de fondo del pasaje");
        background.Click += (_, _) => ChangeBibleBackground();
        var actions = CreateSetlistActions("biblePassageActions", DockStyle.Fill,
            buttonBibleTextShow, buttonAddToBibleVerseList, background);
        checkBoxBibleAutoShowVerse.Text = "Proyectar al seleccionar";
        checkBoxBibleAutoShowVerse.ToolTip = "Proyecta al elegir versículos o un pasaje preparado.";
        checkBoxBibleAutoShowVerse.Dock = DockStyle.None;
        checkBoxBibleAutoShowVerse.AutoSize = true;
        checkBoxBibleAutoShowVerse.Margin = new Padding(6, 8, 0, 0);
        actions.Controls.Add(checkBoxBibleAutoShowVerse);
        var preview = new XtraTabPage { Text = "Vista previa" };
        preview.Controls.Add(_biblePassagePreview);
        preview.Controls.Add(labelBibleTextName);

        _preparedBiblePage = new XtraTabPage { Text = "Preparados" };
        listViewBibleVerseList.Dock = DockStyle.Fill;
        listViewBibleVerseList.Visible = true;
        listViewBibleVerseList.View = View.Details;
        listViewBibleVerseList.HeaderStyle = ColumnHeaderStyle.None;
        listViewBibleVerseList.FullRowSelect = true;
        listViewBibleVerseList.HideSelection = false;
        listViewBibleVerseList.MultiSelect = false;
        listViewBibleVerseList.Columns.Add(string.Empty);
        listViewBibleVerseList.ClientSizeChanged += (_, _) => FitPreparedBibleColumn();
        listViewBibleVerseList.SelectedIndexChanged += listViewBibleVerseList_SelectedIndexChanged;
        _preparedBiblePage.Controls.Add(listViewBibleVerseList);
        var queueActions = WorkspaceStyle.CreateCommandBar("bibleQueueActions", DockStyle.Bottom);
        buttonRemoveFromBibleVerseList.Text = "Quitar";
        buttonRemoveFromBibleVerseList.Visible = true;
        buttonRemoveFromBibleVerseList.Enabled = false;
        WorkspaceStyle.StyleCommandButton(buttonRemoveFromBibleVerseList, WorkspaceIcon.Close, "Quitar pasaje preparado");
        queueActions.Controls.Add(buttonRemoveFromBibleVerseList);
        _preparedBiblePage.Controls.Add(queueActions);
        _biblePassageTabs = new XtraTabControl { Name = "biblePassageTabs", Dock = DockStyle.Fill };
        WorkspaceStyle.StyleTabs(_biblePassageTabs);
        _biblePassageTabs.TabPages.AddRange([preview, _preparedBiblePage]);
        WorkspaceStyle.StyleTabPage(preview, WorkspaceIcon.Document);
        WorkspaceStyle.StyleTabPage(_preparedBiblePage, WorkspaceIcon.Playlist);
        reading.Panel2.Controls.Add(_biblePassageTabs);
        layout.Controls.Add(reading, 0, 2);
        layout.Controls.Add(actions, 0, 3);

        tabPage5.Controls.Add(layout);
        tabPage5.ResumeLayout(true);
        void ResizeReading()
        {
            if (reading.ClientSize.Width > reading.Panel1MinSize + reading.Panel2MinSize + reading.SplitterWidth)
                reading.SplitterDistance = Math.Clamp((int)(reading.ClientSize.Width * 0.42), reading.Panel1MinSize,
                    reading.ClientSize.Width - reading.Panel2MinSize - reading.SplitterWidth);
        }
        reading.SizeChanged += (_, _) => ResizeReading();
        ResizeReading();
        UpdateBiblePreview(null);
    }

    private void UpdateBiblePreview(Model.Bible.BibleVerseSelection selection)
    {
        _preparedBiblePreview = null;
        labelBibleTextName.Text = selection?.ToString() ?? string.Empty;
        labelBibleTextName.Visible = selection != null;
        if (_biblePassagePreview != null)
            _biblePassagePreview.Text = selection?.Text ?? "Selecciona un versículo para leerlo completo.";
    }

    private void FitPreparedBibleColumn() => listViewBibleVerseList.Columns[0].Width =
        Math.Max(25, listViewBibleVerseList.ClientSize.Width - SystemInformation.VerticalScrollBarWidth);

    private void ChangeBibleBackground()
    {
        using var dialog = new XtraOpenFileDialog
        {
            Title = "Elegir fondo bíblico",
            Filter = "Imágenes|*.png;*.jpg;*.jpeg;*.bmp;*.gif",
            InitialDirectory = _imgManager.ImageDirPath
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            using var image = Image.FromFile(dialog.FileName);
            var layer = new ImageLayer(Settings.Default.ProjectionBackColor) { Image = new Bitmap(image) };
            ProjectionManager.Instance.DisplayImage(layer, Settings.Default.ProjectionFadeTimeLayer1, ProjectionTransition.Fade);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or OutOfMemoryException)
        {
            log.Warning(error, "No se pudo abrir el fondo bíblico");
            XtraMessageBox.Show(this, "No se pudo abrir la imagen seleccionada.", "Fondo bíblico",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ShowBibleDownloads()
    {
        using var dialog = new BibleDownloadDialog(_bibleManager.BibleDirectory);
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        _pendingBibleEdition = dialog.InstalledEdition.Id;
        LoadBiblesInBackground();
    }
}
