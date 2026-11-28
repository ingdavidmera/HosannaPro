using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;

namespace Presentador.Controls
{
    internal static partial class WorkspaceStyle
    {
        public static readonly Color Header = Color.FromArgb(20, 33, 57);

        public static readonly Font BodyFont = new("Segoe UI", 9);
        public static readonly Font HeadingFont = new("Segoe UI Semibold", 10);

        public static void StyleMenu(MenuStrip menu)
        {
            menu.BackColor = Surface;
            menu.ForeColor = Ink;
            menu.Font = BodyFont;
            menu.Padding = new Padding(12, 3, 10, 3);
            menu.Renderer = new WorkspaceRenderer();
        }

        public static void StyleToolbar(ToolStrip toolbar)
        {
            toolbar.BackColor = Surface;
            toolbar.ForeColor = Ink;
            toolbar.Font = BodyFont;
            toolbar.GripStyle = ToolStripGripStyle.Hidden;
            toolbar.Padding = new Padding(12, 4, 12, 5);
            void ResizeImages()
            {
                var size = toolbar.LogicalToDeviceUnits(19);
                toolbar.ImageScalingSize = new Size(size, size);
            }
            ResizeImages();
            toolbar.DpiChangedAfterParent += (_, _) => ResizeImages();
            toolbar.CanOverflow = true;
            toolbar.LayoutStyle = ToolStripLayoutStyle.HorizontalStackWithOverflow;
            toolbar.Renderer = new WorkspaceRenderer();

            foreach (ToolStripItem item in toolbar.Items)
            {
                if (item is not ToolStripSeparator)
                {
                    item.Padding = new Padding(6, 6, 6, 6);
                    item.Margin = new Padding(2, 0, 2, 0);
                }
            }
        }

        public static void StyleAction(ToolStripItem item, WorkspaceIcon icon, string text = null, bool primary = false)
        {
            if (!string.IsNullOrEmpty(text))
            {
                item.AccessibleName = text;
                item.ToolTipText = text;
                item.Text = text;
                item.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
            }

            ActionAppearance.Remove(item);
            ActionAppearance.Add(item, new(icon, primary));
            item.Image = WorkspaceIcons.Get(icon, primary ? AccentText : Ink);
            item.ImageAlign = ContentAlignment.MiddleCenter;
            item.TextAlign = ContentAlignment.MiddleCenter;
            item.TextImageRelation = TextImageRelation.ImageBeforeText;
            item.ImageScaling = ToolStripItemImageScaling.SizeToFit;
            item.AutoSize = true;
            item.Overflow = ToolStripItemOverflow.AsNeeded;
            item.ForeColor = primary ? AccentText : Ink;
            item.BackColor = primary ? Accent : Surface;
        }

        public static void StyleTabs(XtraTabControl tabs)
        {
            tabs.AppearancePage.Header.Font = BodyFont;
            tabs.AppearancePage.HeaderActive.Font = HeadingFont;
            tabs.AppearancePage.HeaderHotTracked.Font = BodyFont;
            tabs.MultiLine = DefaultBoolean.True;
            tabs.HeaderAutoFill = DefaultBoolean.False;
        }

        public static void StyleTabPage(XtraTabPage page, WorkspaceIcon icon)
        {
            void UpdateIcon() => page.ImageOptions.Image = WorkspaceIcons.Get(icon, Color.FromArgb(40, 62, 90),
                page.LogicalToDeviceUnits(16));
            UpdateIcon();
            page.ImageOptions.AllowGlyphSkinning = DefaultBoolean.True;
            page.DpiChangedAfterParent += (_, _) => UpdateIcon();
        }

        public static GridView CreateReadOnlyGrid(GridControl grid, bool multiSelect = false)
        {
            var view = new GridView(grid);
            grid.MainView = view;
            view.OptionsBehavior.Editable = false;
            view.OptionsBehavior.AutoPopulateColumns = false;
            view.OptionsView.ShowGroupPanel = false;
            view.OptionsView.ShowIndicator = false;
            view.OptionsView.EnableAppearanceEvenRow = true;
            view.OptionsCustomization.AllowGroup = false;
            view.OptionsSelection.MultiSelect = multiSelect;
            return view;
        }

        public static void StyleButtons(Control parent)
        {
            foreach (Control control in parent.Controls)
            {
                if (control is Button button)
                {
                    StyleButton(button);
                }
                StyleButtons(control);
            }
        }

        public static void StyleButton(Button button, bool primary = false)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.UseVisualStyleBackColor = false;
            button.BackColor = primary ? Accent : Surface;
            button.ForeColor = primary ? AccentText : Ink;
            button.FlatAppearance.BorderColor = primary ? Accent : Border;
            button.FlatAppearance.MouseOverBackColor = primary ? AccentPressed : Tinted;
            button.FlatAppearance.MouseDownBackColor = primary ? AccentPressed : Canvas;
        }

        public static void StyleButton(SimpleButton button, bool primary)
        {
            ButtonAppearance.Remove(button);
            ButtonAppearance.Add(button, new(primary));
            ApplyButtonAppearance(button, primary);
        }

        public static void StyleIconButton(SimpleButton button, WorkspaceIcon icon, string name)
        {
            void RefreshIcon() => button.ImageOptions.Image = WorkspaceIcons.Get(icon, Ink, button.LogicalToDeviceUnits(16));
            RefreshIcon();
            button.DpiChangedAfterParent += (_, _) => RefreshIcon();
            button.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
            button.AllowGlyphSkinning = DefaultBoolean.True;
            button.AccessibleName = name;
        }

        public static void StyleCommandButton(SimpleButton button, WorkspaceIcon icon, string name)
        {
            StyleIconButton(button, icon, name);
            SizeCommandButton(button);
        }

        public static void SizeCommandButton(SimpleButton button)
        {
            button.AutoSize = true;
            button.Font = BodyFont;

            void ResizeForContent() => button.MinimumSize = new Size(0, button.LogicalToDeviceUnits(30));
            ResizeForContent();
            button.DpiChangedAfterParent += (_, _) => ResizeForContent();
        }

        public static FlowLayoutPanel CreateCommandBar(string name, DockStyle dock) => new()
        {
            Name = name,
            Dock = dock,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Margin = Padding.Empty,
            Padding = new Padding(2),
            BackColor = Surface
        };

        public static void AddDialogActions(Form form, params SimpleButton[] buttons)
        {
            var actions = CreateCommandBar("dialogActions", DockStyle.Bottom);
            actions.FlowDirection = FlowDirection.RightToLeft;
            foreach (var button in buttons)
            {
                SizeCommandButton(button);
                button.Anchor = AnchorStyles.None;
                actions.Controls.Add(button);
            }
            form.Controls.Add(actions);
            actions.SendToBack();
        }

        private sealed class WorkspaceRenderer : ToolStripProfessionalRenderer
        {
            public WorkspaceRenderer() : base(new WorkspaceColors())
            {
                RoundedEdges = false;
            }

            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
                if (e.ToolStrip is ToolStripDropDown)
                {
                    base.OnRenderToolStripBorder(e);
                    return;
                }

                using var border = new Pen(Border);
                e.Graphics.DrawLine(border, 0, e.ToolStrip.Height - 1, e.ToolStrip.Width, e.ToolStrip.Height - 1);
            }

            protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
            {
                if (e.Item is not ToolStripButton button)
                {
                    base.OnRenderButtonBackground(e);
                    return;
                }
                bool primary = button.BackColor == Accent;
                var fill = primary
                    ? button.Checked || button.Selected ? AccentPressed : Accent
                    : button.Checked || button.Selected ? Tinted : Surface;

                var bounds = new Rectangle(Point.Empty, button.Size);
                bounds.Inflate(-1, -1);
                using var path = new GraphicsPath();
                path.AddRoundedRectangle(bounds, new Size(7, 7));
                using var brush = new SolidBrush(fill);
                var state = e.Graphics.Save();
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.FillPath(brush, path);

                if (!primary && button.Checked)
                {
                    using var border = new Pen(Accent);
                    e.Graphics.DrawPath(border, path);
                }
                e.Graphics.Restore(state);
            }
        }

        private sealed class WorkspaceColors : ProfessionalColorTable
        {
            public override Color ToolStripGradientBegin => Surface;
            public override Color ToolStripGradientMiddle => Surface;
            public override Color ToolStripGradientEnd => Surface;
            public override Color MenuStripGradientBegin => Surface;
            public override Color MenuStripGradientEnd => Surface;
            public override Color ToolStripDropDownBackground => Surface;
            public override Color ImageMarginGradientBegin => Canvas;
            public override Color ImageMarginGradientMiddle => Canvas;
            public override Color ImageMarginGradientEnd => Canvas;
            public override Color MenuItemSelected => Tinted;
            public override Color MenuItemBorder => Border;
            public override Color MenuItemSelectedGradientBegin => Tinted;
            public override Color MenuItemSelectedGradientEnd => Tinted;
            public override Color MenuItemPressedGradientBegin => Tinted;
            public override Color MenuItemPressedGradientEnd => Tinted;
            public override Color SeparatorLight => Surface;
            public override Color SeparatorDark => Border;
        }
    }
}
