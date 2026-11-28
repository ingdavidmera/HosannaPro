using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraTab;
using Presentador.Controls;
using Presentador.Model;
using Presentador.Projection;
using Presentador.Properties;

namespace Presentador.Forms;

internal sealed class SubtitleStyleDialog : XtraForm
{
    private readonly ComboBoxEdit _layout = new() { Name = "captionLayout", Dock = DockStyle.Fill };
    private readonly SpinEdit _columnWidth = new() { Name = "captionColumnWidthPercent", Dock = DockStyle.Fill };
    private readonly ComboBoxEdit _horizontal = new() { Name = "captionHorizontal", Dock = DockStyle.Fill };
    private readonly ComboBoxEdit _vertical = new() { Name = "captionVertical", Dock = DockStyle.Fill };
    private readonly SpinEdit _size = new() { Name = "captionFontPercent", Dock = DockStyle.Fill };
    private readonly SpinEdit _margin = new() { Name = "captionMarginPercent", Dock = DockStyle.Fill };
    private readonly TypefaceEditors _body = new("captionBody");
    private readonly TypefaceEditors _titleFace = new("captionTitle");
    private readonly TypefaceEditors _subtitleFace = new("captionSubtitle");
    private readonly TextEdit _titleText = new() { Name = "captionTitleText", Dock = DockStyle.Fill };
    private readonly TextEdit _subtitleText = new() { Name = "captionSubtitleText", Dock = DockStyle.Fill };
    private readonly CheckEdit _useAudioTitle = new() { Name = "captionUseAudioTitle", Text = "Usar el nombre del audio como título", Dock = DockStyle.Fill };
    private readonly SpinEdit _titleSize = new() { Name = "captionTitleSize", Dock = DockStyle.Fill };
    private readonly ComboBoxEdit _titleHorizontal = new() { Name = "captionTitleHorizontal", Dock = DockStyle.Fill };
    private readonly ComboBoxEdit _titleVertical = new() { Name = "captionTitleVertical", Dock = DockStyle.Fill };
    private readonly SpinEdit _subtitleSize = new() { Name = "captionSubtitleSize", Dock = DockStyle.Fill };
    private readonly SpinEdit _lineSpacing = new() { Name = "captionLineSpacing", Dock = DockStyle.Fill };
    private readonly SpinEdit _outlineWidth = new() { Name = "captionOutlineWidth", Dock = DockStyle.Fill };
    private readonly ColorEdit _outlineColor = CreateColorEditor("captionOutlineColor");
    private readonly CheckEdit _useShadow = new() { Name = "captionUseShadow", Text = "Mostrar sombra", Dock = DockStyle.Fill };
    private readonly ColorEdit _shadowColor = CreateColorEditor("captionShadowColor");
    private readonly TextEdit _backgroundName = new() { Name = "captionBackgroundFile", Dock = DockStyle.Fill };
    private readonly ComboBoxEdit _backgroundFit = new() { Name = "captionBackgroundFit", Dock = DockStyle.Fill };
    private readonly ComboBoxEdit _backgroundEffect = new() { Name = "captionBackgroundEffect", Dock = DockStyle.Fill };
    private readonly SimpleButton _removeBackground = new() { Text = "Quitar imagen", Name = "removeCaptionBackground" };
    private readonly PictureEdit _preview = new() { Name = "captionStylePreview", Dock = DockStyle.Fill, AccessibleName = "Vista previa de los subtítulos" };
    private readonly List<BaseEdit> _editors = [];
    private Bitmap _backgroundImage;
    private readonly string _audioTitle;
    private readonly string _previewText;

    public SubtitleStyleDialog(CaptionStyle style, ImageLayer background, string audioTitle,
        string caption = null, string backgroundPath = null)
    {
        _backgroundImage = background?.Image == null ? null : new Bitmap(background.Image);
        _audioTitle = audioTitle;
        _previewText = string.IsNullOrWhiteSpace(caption)
            ? "Cantemos con alegría y demos gracias al Señor. Que se escuche nuestra voz." : caption;
        BackgroundPath = backgroundPath;
        Text = "Estilo y fondo de subtítulos";
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        ClientSize = new Size(960, 526);
        MinimumSize = new Size(755, 460);
        Padding = new Padding(14);

        ConfigureOptions(_layout, ["Ancho completo", "Columna izquierda", "Columna derecha"]);
        ConfigurePercentage(_columnWidth, CaptionStyle.MinColumnWidthPercent, CaptionStyle.MaxColumnWidthPercent);
        ConfigureOptions(_horizontal, ["Izquierda", "Centro", "Derecha", "Justificado"]);
        ConfigureOptions(_vertical, ["Arriba", "Centro", "Abajo"]);
        ConfigureOptions(_titleHorizontal, ["Según la letra", "Izquierda", "Centro", "Derecha"]);
        ConfigureOptions(_titleVertical, ["Arriba", "Centro", "Abajo"]);
        _titleHorizontal.ToolTip = "Elige la posición del título respecto al ancho de la proyección.";
        ConfigurePercentage(_size, CaptionStyle.MinFontPercent, CaptionStyle.MaxFontPercent);
        ConfigurePercentage(_margin, CaptionStyle.MinMarginPercent, CaptionStyle.MaxMarginPercent);
        ConfigurePercentage(_titleSize, CaptionStyle.MinFontPercent, CaptionStyle.MaxFontPercent);
        ConfigurePercentage(_subtitleSize, CaptionStyle.MinFontPercent, CaptionStyle.MaxFontPercent);
        ConfigurePercentage(_lineSpacing, CaptionAppearance.MinLineSpacingPercent, CaptionAppearance.MaxLineSpacingPercent);
        ConfigurePercentage(_outlineWidth, 0, CaptionAppearance.MaxOutlinePercent);
        _outlineWidth.ToolTip = "Usa 0 para quitar el contorno.";
        _titleText.Properties.MaxLength = _subtitleText.Properties.MaxLength = 180;
        _titleText.Properties.NullValuePrompt = "Título opcional";
        _subtitleText.Properties.NullValuePrompt = "Subtítulo opcional";
        ConfigureOptions(_backgroundFit, ["Rellenar (recortar)", "Ajustar (mostrar completa)", "Estirar"]);
        ConfigureOptions(_backgroundEffect, ["Original", "Oscurecer", "Escala de grises"]);
        _backgroundFit.SelectedIndex = (int)(background?.ImageFit ?? Settings.Default.ProjectionBackgroundImageFit);
        _backgroundEffect.SelectedIndex = (int)(background?.Effect ?? Settings.Default.ProjectionBackgroundEffect);
        _backgroundName.Properties.ReadOnly = true;
        _backgroundName.Properties.NullValuePrompt = "Sin imagen propia";
        _backgroundName.EditValue = Path.GetFileName(BackgroundPath);
        LoadStyle(style);
        _preview.Properties.SizeMode = PictureSizeMode.Zoom;
        _preview.Properties.ShowMenu = false;
        _preview.Properties.ReadOnly = true;
        _preview.Properties.BorderStyle = BorderStyles.NoBorder;
        _preview.Properties.Appearance.BackColor = Color.FromArgb(22, 24, 29);
        _preview.Properties.Appearance.Options.UseBackColor = true;
        Disposed += (_, _) =>
        {
            _preview.Image?.Dispose();
            _backgroundImage?.Dispose();
        };

        var actions = WorkspaceStyle.CreateCommandBar("subtitleStyleActions", DockStyle.Fill);
        actions.FlowDirection = FlowDirection.RightToLeft;
        var cancel = new SimpleButton { Text = "Cancelar", DialogResult = DialogResult.Cancel };
        var apply = new SimpleButton { Text = "Aplicar", DialogResult = DialogResult.OK };
        var reset = new SimpleButton { Text = "Restaurar valores" };
        WorkspaceStyle.StyleCommandButton(cancel, WorkspaceIcon.Close, cancel.Text);
        WorkspaceStyle.StyleCommandButton(apply, WorkspaceIcon.Check, apply.Text);
        WorkspaceStyle.StyleButton(apply, primary: true);
        WorkspaceStyle.StyleCommandButton(reset, WorkspaceIcon.Settings, reset.Text);
        reset.Click += (_, _) => LoadStyle(CaptionStyle.Default);
        actions.Controls.AddRange([cancel, apply, reset]);
        CancelButton = cancel;
        AcceptButton = apply;

        var tabs = new XtraTabControl
        {
            Dock = DockStyle.Fill,
            Name = "captionOptionsTabs",
            HeaderLocation = TabHeaderLocation.Left,
            HeaderOrientation = TabOrientation.Horizontal
        };
        tabs.TabPages.AddRange([
            CreatePage("Diseño",
                ("Distribución del texto", _layout), ("Ancho de columna (% del área útil)", _columnWidth),
                ("Alineación horizontal", _horizontal), ("Posición vertical del texto", _vertical),
                ("Margen (% de cada eje)", _margin), ("Interlineado (%)", _lineSpacing)),
            CreatePage("Letra",
                ("Tipografía", _body.Family), ("Estilo de letra", _body.Traits), ("Color de fuente", _body.Color),
                ("Tamaño de letra (% de la altura)", _size)),
            CreatePage("Título",
                (null, _useAudioTitle), ("Texto", _titleText), ("Alineación horizontal", _titleHorizontal),
                ("Posición vertical", _titleVertical), ("Tipografía", _titleFace.Family),
                ("Estilo de letra", _titleFace.Traits), ("Color de fuente", _titleFace.Color), ("Tamaño (% de la altura)", _titleSize)),
            CreatePage("Subtítulo",
                ("Texto", _subtitleText), ("Tipografía", _subtitleFace.Family), ("Estilo de letra", _subtitleFace.Traits),
                ("Color de fuente", _subtitleFace.Color), ("Tamaño (% de la altura)", _subtitleSize)),
            CreatePage("Contraste",
                ("Grosor del contorno (% de la letra)", _outlineWidth), ("Color del contorno", _outlineColor),
                (null, _useShadow), ("Color de la sombra", _shadowColor)),
            CreatePage("Fondo",
                ("Imagen", _backgroundName), (null, CreateBackgroundActions()),
                ("Ajuste", _backgroundFit), ("Efecto", _backgroundEffect))
        ]);
        WorkspaceStyle.StyleTabs(tabs);
        tabs.MultiLine = DevExpress.Utils.DefaultBoolean.False;
        var icons = new[] { WorkspaceIcon.Monitor, WorkspaceIcon.Document, WorkspaceIcon.Edit, WorkspaceIcon.Translation,
            WorkspaceIcon.ColorFilter, WorkspaceIcon.Image };
        for (var index = 0; index < icons.Length; index++)
            WorkspaceStyle.StyleTabPage(tabs.TabPages[index], icons[index]);

        var previewPanel = new GroupControl { Text = "Vista previa", Dock = DockStyle.Fill, Margin = new Padding(8, 3, 3, 3) };
        previewPanel.AppearanceCaption.Font = WorkspaceStyle.HeadingFont;
        previewPanel.Controls.Add(_preview);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(tabs, 0, 0);
        layout.Controls.Add(previewPanel, 1, 0);
        layout.Controls.Add(actions, 0, 1);
        layout.SetColumnSpan(actions, 2);
        Controls.Add(layout);

        foreach (var editor in _editors)
            editor.EditValueChanged += (_, _) => UpdatePreview();
        UpdatePreview();
    }

    public string BackgroundPath { get; private set; }

    internal ImageLayer TakeBackground()
    {
        var layer = CreateBackgroundLayer();
        _backgroundImage = null;
        return layer;
    }

    private ImageLayer CreateBackgroundLayer() => _backgroundImage == null ? null : new ImageLayer(Color.Black)
    {
        Image = _backgroundImage,
        ImageFit = (BackgroundImageFit)_backgroundFit.SelectedIndex,
        Effect = (ProjectionBackgroundEffect)_backgroundEffect.SelectedIndex
    };

    private FlowLayoutPanel CreateBackgroundActions()
    {
        var actions = WorkspaceStyle.CreateCommandBar("captionBackgroundActions", DockStyle.Fill);
        var choose = new SimpleButton { Text = "Elegir imagen…", Name = "chooseCaptionBackground" };
        WorkspaceStyle.StyleCommandButton(choose, WorkspaceIcon.Image, choose.Text);
        WorkspaceStyle.StyleCommandButton(_removeBackground, WorkspaceIcon.Close, _removeBackground.Text);
        choose.Click += (_, _) =>
        {
            using var dialog = new XtraOpenFileDialog
            {
                Title = "Elegir fondo para los subtítulos",
                Filter = "Imágenes|*.jpg;*.jpeg;*.png;*.webp;*.bmp;*.gif"
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                using var image = Image.FromFile(dialog.FileName);
                SetBackground(new Bitmap(image), dialog.FileName);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or OutOfMemoryException)
            {
                Serilog.Log.Warning(error, "No se pudo abrir el fondo de subtítulos");
                XtraMessageBox.Show(this, "No se pudo abrir la imagen elegida.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
        _removeBackground.Click += (_, _) => SetBackground(null, null);
        actions.Controls.AddRange([choose, _removeBackground]);
        return actions;
    }

    private void SetBackground(Bitmap image, string path)
    {
        _backgroundImage?.Dispose();
        _backgroundImage = image;
        BackgroundPath = path;
        _backgroundName.EditValue = Path.GetFileName(path);
        UpdatePreview();
    }

    public CaptionStyle Style => new CaptionStyle((CaptionAlignment)_horizontal.SelectedIndex, (VerticalOrientation)_vertical.SelectedIndex,
        (int)_size.Value, (int)_margin.Value, (CaptionLayout)_layout.SelectedIndex, (int)_columnWidth.Value)
    {
        Appearance = new CaptionAppearance
        {
            Body = _body.Value,
            Title = new(_titleText.Text.Trim(), (int)_titleSize.Value, _titleFace.Value),
            Subtitle = new(_subtitleText.Text.Trim(), (int)_subtitleSize.Value, _subtitleFace.Value),
            TitleHorizontal = _titleHorizontal.SelectedIndex > 0 ? (CaptionAlignment)(_titleHorizontal.SelectedIndex - 1) : null,
            TitleVertical = (VerticalOrientation)_titleVertical.SelectedIndex,
            UseAudioTitle = _useAudioTitle.Checked,
            LineSpacingPercent = (int)_lineSpacing.Value,
            OutlinePercent = (int)_outlineWidth.Value,
            OutlineColorArgb = _outlineColor.Color.ToArgb(),
            ShadowEnabled = _useShadow.Checked,
            ShadowColorArgb = _shadowColor.Color.ToArgb()
        }
    };

    private void LoadStyle(CaptionStyle style)
    {
        _layout.SelectedIndex = (int)style.Layout;
        _columnWidth.Value = style.ColumnWidthPercent;
        _horizontal.SelectedIndex = (int)style.Horizontal;
        _vertical.SelectedIndex = (int)style.Vertical;
        _size.Value = style.FontPercent;
        _margin.Value = style.MarginPercent;
        var appearance = style.Appearance;
        _body.Value = appearance.Body;
        _titleText.Text = appearance.Title.Text ?? "";
        _titleFace.Value = appearance.Title.Typeface;
        _titleSize.Value = appearance.Title.FontPercent;
        _titleHorizontal.SelectedIndex = appearance.TitleHorizontal is { } alignment ? (int)alignment + 1 : 0;
        _titleVertical.SelectedIndex = (int)appearance.TitleVertical;
        _subtitleText.Text = appearance.Subtitle.Text ?? "";
        _subtitleFace.Value = appearance.Subtitle.Typeface;
        _subtitleSize.Value = appearance.Subtitle.FontPercent;
        _useAudioTitle.Checked = appearance.UseAudioTitle;
        _lineSpacing.Value = appearance.LineSpacingPercent;
        _outlineWidth.Value = appearance.OutlinePercent;
        _outlineColor.Color = Color.FromArgb(appearance.OutlineColorArgb);
        _useShadow.Checked = appearance.ShadowEnabled;
        _shadowColor.Color = Color.FromArgb(appearance.ShadowColorArgb);
    }

    private static void ConfigureOptions(ComboBoxEdit editor, string[] options)
    {
        editor.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        editor.Properties.Items.AddRange(options);
    }

    private static void ConfigurePercentage(SpinEdit editor, int min, int max)
    {
        editor.Properties.IsFloatValue = false;
        editor.Properties.MinValue = min;
        editor.Properties.MaxValue = max;
        editor.Properties.MaskSettings.Set("mask", "d");
    }

    private static ColorEdit CreateColorEditor(string name)
    {
        var editor = new ColorEdit { Name = name, Dock = DockStyle.Fill };
        editor.Properties.ShowAutomaticButton = false;
        editor.Properties.ShowMoreColorsButton = true;
        return editor;
    }

    private XtraTabPage CreatePage(string title, params (string Label, Control Editor)[] fields)
    {
        var page = new XtraTabPage { Text = title };
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = fields.Length,
            Padding = new Padding(6)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var row = 0; row < fields.Length; row++)
        {
            var (label, editor) = fields[row];
            if (editor is BaseEdit edit && edit != _backgroundName)
                _editors.Add(edit);
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            if (label == null)
            {
                layout.Controls.Add(editor, 0, row);
                layout.SetColumnSpan(editor, 2);
                continue;
            }
            editor.AccessibleName = label;
            var fieldLabel = new LabelControl
            {
                Text = label,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(3, 3, 9, 3),
                MaximumSize = new Size(LogicalToDeviceUnits(143), 0)
            };
            fieldLabel.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            layout.Controls.Add(fieldLabel, 0, row);
            layout.Controls.Add(editor, 1, row);
        }
        var scroll = new XtraScrollableControl { Dock = DockStyle.Fill };
        scroll.Controls.Add(layout);
        page.Controls.Add(scroll);
        return page;
    }

    private void UpdatePreview()
    {
        var style = Style;
        _columnWidth.Enabled = style.Layout != CaptionLayout.FullWidth;
        _titleText.Enabled = !_useAudioTitle.Checked;
        _outlineColor.Enabled = _outlineWidth.Value > 0;
        _shadowColor.Enabled = _useShadow.Checked;
        _backgroundFit.Enabled = _backgroundEffect.Enabled = _removeBackground.Enabled = _backgroundImage != null;
        var previewTitle = string.IsNullOrWhiteSpace(_audioTitle) ? "Nombre del audio" : _audioTitle;
        var bitmap = new CaptionTextLayer(_previewText, style, previewTitle)
            .CreatePreview(CreateBackgroundLayer(), Settings.Default.ProjectionBackColor);
        var previous = _preview.Image;
        _preview.Image = bitmap;
        previous?.Dispose();
    }

    private sealed class TypefaceEditors
    {
        public FontEdit Family { get; }
        public ComboBoxEdit Traits { get; }
        public ColorEdit Color { get; }

        public TypefaceEditors(string name)
        {
            Family = new FontEdit { Name = name + "Family", Dock = DockStyle.Fill };
            Family.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            Traits = new ComboBoxEdit { Name = name + "Traits", Dock = DockStyle.Fill };
            ConfigureOptions(Traits, ["Regular", "Negrita", "Cursiva", "Negrita y cursiva"]);
            Color = CreateColorEditor(name + "Color");
        }

        public CaptionTypeface Value
        {
            get => new(Family.Text, (FontTraits)Math.Max(0, Traits.SelectedIndex), Color.Color.ToArgb());
            set
            {
                Family.EditValue = value.Family;
                Traits.SelectedIndex = (int)(value.Traits & (FontTraits.Bold | FontTraits.Italic));
                Color.Color = System.Drawing.Color.FromArgb(value.ColorArgb);
            }
        }
    }
}
