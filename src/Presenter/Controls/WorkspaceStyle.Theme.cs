using System;
using System.Drawing;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using Presentador.Forms;
using Presentador.Projection;

namespace Presentador.Controls;

internal static partial class WorkspaceStyle
{
    private static readonly ConditionalWeakTable<Form, object> ThemedForms = new();
    private static readonly ConditionalWeakTable<ToolStripItem, ToolbarAppearance> ActionAppearance = new();
    private static readonly ConditionalWeakTable<SimpleButton, CommandAppearance> ButtonAppearance = new();
    private static WorkspacePalette _palette = ReadPalette();

    public static Color Canvas => _palette.Canvas;
    public static Color Surface => _palette.Surface;
    public static Color Ink => _palette.Ink;
    public static Color Accent => _palette.Accent;
    public static Color AccentText => _palette.AccentText;
    public static Color Muted => Blend(Surface, Ink, .72);
    public static Color Border => Blend(Surface, Ink, .22);
    public static Color Tinted => Blend(Surface, Accent, .15);
    public static Color AccentPressed => Blend(Accent, AccentText, .18);
    public static Color Warning => Surface.GetBrightness() < .5 ? Color.FromArgb(248, 196, 105) : Color.FromArgb(145, 74, 12);

    public static void FollowApplicationSkin()
    {
        UpdatePalette();
        UserLookAndFeel.Default.StyleChanged += OnSkinChanged;
        Application.Idle += ApplyToNewForms;
        Application.ApplicationExit += StopFollowing;
    }

    private static void StopFollowing(object sender, EventArgs e)
    {
        UserLookAndFeel.Default.StyleChanged -= OnSkinChanged;
        Application.Idle -= ApplyToNewForms;
        Application.ApplicationExit -= StopFollowing;
    }

    private static void OnSkinChanged(object sender, EventArgs e)
    {
        var previousWarning = Warning;
        UpdatePalette();
        foreach (var form in Application.OpenForms.Cast<Form>().ToArray())
            ApplyFormColors(form, previousWarning);
    }

    private static void ApplyToNewForms(object sender, EventArgs e)
    {
        foreach (var form in Application.OpenForms.Cast<Form>().ToArray())
            ApplyInitialFormColors(form);
    }

    internal static void ApplyInitialFormColors(Form form)
    {
        if (ThemedForms.TryAdd(form, new object()))
            ApplyFormColors(form, Warning);
    }

    internal static void UpdatePalette() => _palette = ReadPalette();

    internal static Color RibbonGlyphColor(Color color) => Blend(color, Accent, .2);

    internal static void ApplyFormColors(Form form, Color previousWarning)
    {
        if (form is ProjectionWindow or LoadingScreen)
            return;

        form.BackColor = Canvas;
        form.ForeColor = Ink;
        ApplyChildColors(form, previousWarning);
        form.Invalidate(true);
    }

    private static void ApplyChildColors(Control parent, Color previousWarning)
    {
        foreach (Control control in parent.Controls)
        {
            if (control is SimpleButton button && ButtonAppearance.TryGetValue(button, out var command))
                ApplyButtonAppearance(button, command.Primary);
            else if (control is ToolStrip strip)
                ApplyToolbarColors(strip);
            else if (control is ListView list)
            {
                list.BackColor = Surface;
                list.ForeColor = Ink;
                foreach (ListViewItem item in list.Items)
                    item.ForeColor = item.ForeColor.ToArgb() == previousWarning.ToArgb() ? Warning : Ink;
                if (list.View == View.Details && !list.OwnerDraw && !list.CheckBoxes && list.SmallImageList == null)
                    ThemeListView(list);
            }
            else if (control is System.Windows.Forms.ComboBox or ListBox or TreeView or TextBoxBase)
            {
                control.BackColor = Surface;
                control.ForeColor = Ink;
            }
            else if (control is Panel or SplitContainer or MdiClient or TabPage)
            {
                if (control is TabPage page)
                    page.UseVisualStyleBackColor = false;
                if (control.BackColor != Color.Transparent)
                    control.BackColor = control is CustomGroupBox or TabPage ? Surface : control.Name == "panelTitleBG" ? Tinted : Canvas;
                control.ForeColor = Ink;
            }
            else if (control is Label or CheckBox or RadioButton or GroupBox or TrackBar)
            {
                control.BackColor = parent.BackColor;
                control.ForeColor = control.ForeColor.ToArgb() == previousWarning.ToArgb() ? Warning : Ink;
            }

            if (control.ContextMenuStrip is { } menu)
                ApplyToolbarColors(menu);
            if (control is SearchTextBox { OptionsMenu: { } options })
                ApplyToolbarColors(options);
            if (control is not DevExpress.XtraBars.Ribbon.RibbonControl and not DevExpress.XtraGrid.GridControl and not BaseEdit)
                ApplyChildColors(control, previousWarning);
        }
    }

    private static void ApplyButtonAppearance(SimpleButton button, bool primary)
    {
        button.Appearance.BackColor = primary ? Accent : Color.Empty;
        button.Appearance.ForeColor = primary ? AccentText : Color.Empty;
    }

    private static void ApplyToolbarColors(ToolStrip toolbar)
    {
        toolbar.BackColor = Surface;
        toolbar.ForeColor = Ink;
        foreach (ToolStripItem item in toolbar.Items)
        {
            if (ActionAppearance.TryGetValue(item, out var appearance))
            {
                item.BackColor = appearance.Primary ? Accent : Surface;
                item.ForeColor = appearance.Primary ? AccentText : Ink;
                item.Image = WorkspaceIcons.Get(appearance.Icon, item.ForeColor);
            }
            else
            {
                item.ForeColor = Ink;
            }
            if (item is ToolStripDropDownItem { HasDropDownItems: true } dropdown)
                ApplyToolbarColors(dropdown.DropDown);
        }
    }

    private static void ThemeListView(ListView list)
    {
        list.OwnerDraw = true;
        list.DrawColumnHeader += (_, e) =>
        {
            using var fill = new SolidBrush(Canvas);
            e.Graphics.FillRectangle(fill, e.Bounds);
            RenderListText(e.Graphics, e.Header.Text, e.Font, e.Bounds, Ink, e.Header.TextAlign);
        };
        list.DrawItem += (_, e) => e.DrawDefault = list.View != View.Details;
        list.DrawSubItem += (_, e) =>
        {
            using var fill = new SolidBrush(e.Item.Selected ? Accent : Surface);
            e.Graphics.FillRectangle(fill, e.Bounds);
            RenderListText(e.Graphics, e.SubItem.Text, e.SubItem.Font, e.Bounds, e.Item.Selected ? AccentText : e.Item.ForeColor,
                e.Header?.TextAlign ?? HorizontalAlignment.Left);
            if (e.Item.Focused && list.Focused && e.ColumnIndex == 0)
                ControlPaint.DrawFocusRectangle(e.Graphics, e.Bounds);
        };
    }

    private static void RenderListText(Graphics graphics, string text, Font font, Rectangle bounds, Color color, HorizontalAlignment alignment)
    {
        bounds.Inflate(-5, 0);
        var align = alignment switch { HorizontalAlignment.Right => TextFormatFlags.Right, HorizontalAlignment.Center => TextFormatFlags.HorizontalCenter, _ => TextFormatFlags.Left };
        TextRenderer.DrawText(graphics, text, font, bounds, color,
            align | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    private static WorkspacePalette ReadPalette()
    {
        var skin = UserLookAndFeel.Default.ActiveLookAndFeel;
        Color FromSkin(Color color) => LookAndFeelHelper.GetSystemColor(skin, color);
        var surface = FromSkin(SystemColors.Window);
        var canvas = FromSkin(SystemColors.Control);
        var ink = Contrast(surface, FromSkin(SystemColors.WindowText));
        var accent = FromSkin(SystemColors.Highlight);
        return new(canvas, surface, ink, accent, Contrast(accent, FromSkin(SystemColors.HighlightText)));
    }

    private static Color Contrast(Color background, Color foreground) =>
        Math.Abs(background.GetBrightness() - foreground.GetBrightness()) >= .32 ? foreground
        : background.GetBrightness() < .5 ? Color.White : Color.Black;

    private static Color Blend(Color from, Color to, double amount) => Color.FromArgb(
        (int)(from.R + (to.R - from.R) * amount), (int)(from.G + (to.G - from.G) * amount), (int)(from.B + (to.B - from.B) * amount));

    private sealed record WorkspacePalette(Color Canvas, Color Surface, Color Ink, Color Accent, Color AccentText);
    private sealed record ToolbarAppearance(WorkspaceIcon Icon, bool Primary);
    private sealed record CommandAppearance(bool Primary);
}
