using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraTab;
using Presentador.Controls;
using Presentador.Projection;

namespace Presentador.Forms;

public partial class ProgramSettingsDialog
{
    private static readonly ComponentResourceManager LayoutResources = new(typeof(ProgramSettingsDialog));
    private readonly SimpleButton _masterPreviewButton = new() { Name = "previewMasterFormat" };

    private void ArrangeResizableDialog()
    {
        SuspendLayout();
        Control[] containers = [tabControl1, tabPage1, tabPage3, tabPage5, groupBoxDataDirectory, groupBoxProjection,
            groupBoxMisc, groupBoxFonts, groupBoxTextOrientation, groupBoxLineSpacings, groupBoxBorders,
            groupBoxOutline, groupBoxShadow, groupBoxAdditionalInfo];
        foreach (var container in containers)
            container.SuspendLayout();

        FormBorderStyle = FormBorderStyle.Sizable;
        ControlBox = true;
        MinimizeBox = MaximizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = SizeFromClientSize(new Size(490, 365));
        ClientSize = new Size(755, 565);
        Padding = new Padding(10);

        ArrangeGeneralSettings();
        ArrangeCatalogSettings();
        ArrangeMasterSettings();

        WorkspaceStyle.StyleTabs(tabControl1);
        WorkspaceStyle.StyleTabPage(tabPage1, WorkspaceIcon.Settings);
        WorkspaceStyle.StyleTabPage(tabPage3, WorkspaceIcon.Playlist);
        WorkspaceStyle.StyleTabPage(tabPage5, WorkspaceIcon.Edit);

        var actions = WorkspaceStyle.CreateCommandBar("settingsActions", DockStyle.Bottom);
        actions.FlowDirection = FlowDirection.RightToLeft;
        foreach (var button in new[] { exitButton, cancelButton, buttonResetFactoryDefaults })
        {
            WorkspaceStyle.SizeCommandButton(button);
            actions.Controls.Add(button);
        }
        WorkspaceStyle.StyleButton(exitButton, primary: true);
        tabControl1.Dock = DockStyle.Fill;
        Controls.Add(actions);
        tabControl1.BringToFront();
        foreach (var container in containers)
            container.ResumeLayout(false);
        ResumeLayout(true);
    }

    private void ArrangeGeneralSettings()
    {
        var directory = CreateRows(new(SizeType.Percent, 100), new(SizeType.AutoSize));
        AddRow(directory, label1);
        AddRow(directory, textBox1, button1);
        textBox1.AccessibleName = FieldName(label1);
        SetSectionLayout(groupBoxDataDirectory, directory);

        var projection = CreateFields();
        AddField(projection, labelBackgroundColor, buttonProjectionBackgroundColor);
        AddField(projection, label7, comboBoxProjectionBackgroundImageFit);
        AddField(projection, labelChromaKeyingColor, buttonChromaKeyingColor);
        AddRow(projection, checkBoxProjectionFontScaling);
        AddRow(projection, checkBoxSmoothShadow);
        SetSectionLayout(groupBoxProjection, projection);

        var preferences = CreateFields();
        AddField(preferences, labelSetlistFormat, comboBoxSetlistFormat);
        AddRow(preferences, checkBoxShowLoadingScreen);
        AddRow(preferences, checkBoxEnableDebugMode);
        SetSectionLayout(groupBoxMisc, preferences);

        AddScrollableSections(tabPage1, groupBoxDataDirectory, groupBoxProjection, groupBoxMisc);
    }

    private void ArrangeCatalogSettings()
    {
        var tabs = CreateSettingsTabs("catalogSettingsTabs");
        tabs.TabPages.AddRange([
            CreateCatalogPage(label4, listBoxTags, textBoxNewTag, buttonAddTag, buttonDelTags),
            CreateCatalogPage(label5, listBoxLanguages, textBoxNewLang, buttonAddLang, buttonDelLang),
            CreateCatalogPage(label6, listBoxSongParts, textBoxNewSongPart, buttonAddSongPart, buttonDelSongParts)
        ]);
        tabPage3.Padding = new Padding(10);
        tabPage3.Controls.Add(tabs);
    }

    private static XtraTabPage CreateCatalogPage(Label caption, ListBoxControl entries, TextEdit input, SimpleButton add, SimpleButton remove)
    {
        var title = FieldName(caption);
        var page = new XtraTabPage { Text = title };
        caption.Dispose();
        var rows = CreateRows(new(SizeType.Percent, 100), new(SizeType.AutoSize));
        rows.Dock = DockStyle.Fill;
        rows.AutoSize = false;
        rows.Padding = new Padding(8);
        AddRow(rows, entries);
        rows.RowStyles[0] = new RowStyle(SizeType.Percent, 100);
        AddRow(rows, input, add);
        AddRow(rows, remove);

        entries.AccessibleName = title;
        input.AccessibleName = title + " · " + LayoutText("LayoutCatalogNewEntry");
        input.Properties.NullValuePrompt = LayoutText("LayoutCatalogNewEntry");
        remove.Enabled = entries.SelectedItems.Count > 0;
        entries.SelectedIndexChanged += (_, _) => remove.Enabled = entries.SelectedItems.Count > 0;
        input.KeyDown += (_, args) =>
        {
            if (args.KeyData != Keys.Enter)
                return;

            add.PerformClick();
            args.Handled = args.SuppressKeyPress = true;
        };
        page.Controls.Add(rows);
        return page;
    }

    private void ArrangeMasterSettings()
    {
        var tabs = CreateSettingsTabs("masterFormatTabs");
        var fonts = new XtraTabPage { Name = "masterFonts", Text = groupBoxFonts.Text };
        var layout = new XtraTabPage { Name = "masterLayout", Text = LayoutText("LayoutMasterLayout") };
        var effects = new XtraTabPage { Name = "masterEffects", Text = LayoutText("LayoutMasterEffects") };
        var metadata = new XtraTabPage { Name = "masterMetadata", Text = LayoutText("LayoutMasterMetadata") };
        tabs.TabPages.AddRange([fonts, layout, effects, metadata]);
        groupBoxFonts.Text = string.Empty;

        ArrangeMasterFonts();
        ArrangeMasterLayout();
        ArrangeMasterEffects();
        var extra = CreateFields();
        AddField(extra, labelShowSongBook, comboBoxSongBookPosition);
        AddField(extra, labelShowAuthor, comboBoxAuthorPosition);
        AddField(extra, labelShowPublisher, comboBoxPublisherPosition);
        AddField(extra, label13, comboBoxCopyrightPosition);
        AddField(extra, labelShowLicenseNumber, comboBoxLicenseNumberPosition);
        SetSectionLayout(groupBoxAdditionalInfo, extra);

        AddScrollableSections(fonts, groupBoxFonts);
        AddScrollableSections(layout, groupBoxTextOrientation, groupBoxLineSpacings, groupBoxBorders);
        AddScrollableSections(effects, groupBoxOutline, groupBoxShadow);
        AddScrollableSections(metadata, groupBoxAdditionalInfo);

        var header = CreateRows(new(SizeType.Percent, 100), new(SizeType.AutoSize));
        _masterPreviewButton.Text = LayoutText("LayoutMasterPreview");
        WorkspaceStyle.StyleIconButton(_masterPreviewButton, WorkspaceIcon.Monitor, _masterPreviewButton.Text);
        _masterPreviewButton.Click += (_, _) => ShowMasterFormatPreview();
        AddRow(header, checkBoxUseMasterFormat, _masterPreviewButton);
        tabPage5.Padding = new Padding(10);
        tabPage5.Controls.Add(tabs);
        tabPage5.Controls.Add(header);
        tabs.BringToFront();
    }

    private void ArrangeMasterFonts()
    {
        var rows = CreateRows(new(SizeType.AutoSize), new(SizeType.Percent, 100), new(SizeType.AutoSize), new(SizeType.AutoSize));
        AddFontRow(labelMainText, labelMainTextString, buttonTextFont, buttonTextColor, label17);
        AddFontRow(labelTranslationText, labelTranslationTextString, buttonTranslationFont, buttonTranslationColor, label18);
        AddFontRow(labelSourceText, labelSourceTextString, buttonSourceFont, buttonSourceColor, label20);
        AddFontRow(labelCopyrightText, labelCopyrightTextString, buttonCopyrightFont, buttonCopyrightColor, label19);
        SetSectionLayout(groupBoxFonts, rows);

        void AddFontRow(Label role, Label summary, SimpleButton selectFont, SimpleButton selectColor, Label colorLabel)
        {
            selectFont.AccessibleName = FieldName(role) + " · " + selectFont.Text;
            selectColor.Text = FieldName(colorLabel);
            selectColor.AccessibleName = FieldName(role) + " · " + selectColor.Text;
            colorLabel.Dispose();
            AddRow(rows, role, summary, selectFont, selectColor);
        }
    }

    private void ArrangeMasterLayout()
    {
        var alignment = CreateFields();
        label10.Text = LayoutText("LayoutTextHorizontal");
        AddField(alignment, label10, comboBoxHorizontalTextOrientation);
        AddField(alignment, new Label { Text = LayoutText("LayoutTextVertical") }, comboBoxVerticalTextOrientation);
        AddField(alignment, label16, comboBoxTranslationPosition);
        AddField(alignment, label11, comboBoxHeaderOrientation);
        AddField(alignment, label12, comboBoxFooterOrientation);
        SetSectionLayout(groupBoxTextOrientation, alignment);

        var spacing = CreateFields();
        AddField(spacing, labelLineSpacing, numericUpDownLineSpacing);
        AddField(spacing, labelTranslationLineSpacing, numericUpDownTranslationLineSpacing);
        AddField(spacing, labelHorizontalTranslationTextOffset, numericUpDownHorizontalTranslationTextOffset);
        SetSectionLayout(groupBoxLineSpacings, spacing);

        var borders = CreateRows(new(SizeType.Percent, 42), new(SizeType.Percent, 29), new(SizeType.Percent, 29));
        AddRow(borders, null, label2, label3);
        AddMargins(label8, numericUpDownHorizontalTextPadding, numericUpDownVerticalTextPadding);
        AddMargins(label9, numericUpDownHorizontalHeaderPadding, numericUpDownVerticalHeaderPadding);
        AddMargins(label15, numericUpDownHorizontalFooterPadding, numericUpDownVerticalFooterPadding);
        SetSectionLayout(groupBoxBorders, borders);

        void AddMargins(Label role, SpinEdit horizontal, SpinEdit vertical)
        {
            horizontal.AccessibleName = FieldName(role) + " · " + FieldName(label2);
            vertical.AccessibleName = FieldName(role) + " · " + FieldName(label3);
            AddRow(borders, role, horizontal, vertical);
        }
    }

    private void ArrangeMasterEffects()
    {
        var outline = CreateFields();
        AddRow(outline, checkBoxOutlineEnabled);
        AddField(outline, labelOutlineSize, numericUpDownOutlineSize);
        AddField(outline, label1OutlineColor, buttonOutlineColor);
        SetSectionLayout(groupBoxOutline, outline);

        var shadow = CreateFields();
        AddRow(shadow, checkBoxShadowEnabled);
        AddField(shadow, labelShadowDistance, numericUpDownShadowDistance);
        AddField(shadow, labelShadowDirection, numericUpDownShadowDirection);
        AddField(shadow, labelShadowSize, numericUpDownShadowSize);
        AddField(shadow, labelShadowColor, buttonShadowColor);
        SetSectionLayout(groupBoxShadow, shadow);
    }

    private static TableLayoutPanel CreateFields() => CreateRows(new(SizeType.Percent, 55), new(SizeType.Percent, 45));

    private static TableLayoutPanel CreateRows(params ColumnStyle[] columns)
    {
        var rows = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = columns.Length
        };
        foreach (var column in columns)
            rows.ColumnStyles.Add(column);
        return rows;
    }

    private static void AddField(TableLayoutPanel rows, Label caption, Control editor)
    {
        editor.AccessibleName = FieldName(caption);
        if (editor is SimpleButton button && string.IsNullOrWhiteSpace(button.Text))
            button.Text = LayoutText("LayoutChooseColor");
        AddRow(rows, caption, editor);
    }

    private static void AddRow(TableLayoutPanel rows, params Control[] cells)
    {
        var row = rows.RowCount++;
        rows.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        for (var column = 0; column < cells.Length; column++)
        {
            if (cells[column] is not { } control)
                continue;

            control.Margin = new Padding(4, 4, 8, 4);
            control.TabIndex = row * rows.ColumnCount + column;
            control.Dock = DockStyle.Fill;
            if (control is SimpleButton button)
            {
                WorkspaceStyle.SizeCommandButton(button);
                button.Dock = DockStyle.None;
                button.Anchor = AnchorStyles.Left;
            }
            else if (control is Label label)
            {
                label.AutoSize = true;
                label.TextAlign = ContentAlignment.MiddleLeft;
            }
            rows.Controls.Add(control, column, row);
            if (cells.Length == 1)
                rows.SetColumnSpan(control, rows.ColumnCount);
        }
    }

    private static void SetSectionLayout(GroupBox section, TableLayoutPanel rows)
    {
        section.Padding = new Padding(10, 6, 10, 8);
        section.AutoSize = true;
        section.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        section.Controls.Add(rows);
        rows.SizeChanged += (_, _) => FitRows();
        FitRows();

        void FitRows()
        {
            var minimum = new Size(0, rows.Bottom + section.Padding.Bottom);
            if (section.MinimumSize != minimum)
                section.MinimumSize = minimum;
        }
    }

    private static void AddScrollableSections(XtraTabPage page, params GroupBox[] sections)
    {
        var rows = CreateRows(new ColumnStyle(SizeType.Percent, 100));
        rows.Padding = new Padding(8);
        foreach (var section in sections)
            AddRow(rows, section);
        page.AutoScroll = true;
        page.Controls.Add(rows);
    }

    private static XtraTabControl CreateSettingsTabs(string name)
    {
        var tabs = new XtraTabControl { Name = name, Dock = DockStyle.Fill };
        WorkspaceStyle.StyleTabs(tabs);
        return tabs;
    }

    private static string FieldName(Label caption) => caption.Text.TrimEnd(':').Replace("&", string.Empty);
    private static string LayoutText(string name) => LayoutResources.GetString(name);

    private static void SetColorSample(SimpleButton button, Color color)
    {
        button.Appearance.BackColor = color;
        button.Appearance.ForeColor = color.GetBrightness() < 0.55 ? Color.White : Color.Black;
        button.ToolTip = $"#{color.ToArgb() & 0xffffff:X6}";
    }

    internal Bitmap CreateMasterFormatPreview()
    {
        var formatting = new SlideTextFormatting();
        new SettingsSlideTextFormattingMapper().Map(_settings, ref formatting);
        formatting.ScaleFontSize = _settings.ProjectionFontScaling;
        formatting.SmoothShadow = _settings.ProjectionSmoothShadow;
        var slide = new TextLayer(formatting)
        {
            HeaderText = [LayoutText("LayoutSampleHeader")],
            MainText = [LayoutText("LayoutSampleFirstLine"), LayoutText("LayoutSampleSecondLine")],
            SubText = [LayoutText("LayoutSampleTranslation")],
            FooterText = [LayoutText("LayoutSampleFooter")]
        };
        var bitmap = new Bitmap(1280, 720);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(_settings.ProjectionBackColor);
        slide.WriteOut(graphics);
        return bitmap;
    }

    private void ShowMasterFormatPreview()
    {
        using var image = CreateMasterFormatPreview();
        using var dialog = new XtraForm
        {
            Text = _masterPreviewButton.Text, StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(730, 445), ShowInTaskbar = false, MinimizeBox = false, MaximizeBox = false
        };
        var picture = new PictureBox
        {
            Image = image, Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, AccessibleName = dialog.Text
        };
        var close = new SimpleButton { Text = LayoutText("LayoutPreviewClose"), DialogResult = DialogResult.Cancel };
        dialog.Controls.Add(picture);
        WorkspaceStyle.AddDialogActions(dialog, close);
        dialog.AcceptButton = dialog.CancelButton = close;
        dialog.ShowDialog(this);
    }
}
