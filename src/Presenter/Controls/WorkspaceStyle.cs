using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Presentador.Controls
{
    internal static class WorkspaceStyle
    {
        public static readonly Color Canvas = Color.FromArgb(239, 244, 251);
        public static readonly Color Surface = Color.White;
        public static readonly Color Ink = Color.FromArgb(29, 42, 65);
        public static readonly Color Muted = Color.FromArgb(79, 99, 126);
        public static readonly Color Border = Color.FromArgb(211, 222, 237);
        public static readonly Color Tinted = Color.FromArgb(231, 239, 255);
        public static readonly Color Accent = Color.FromArgb(44, 84, 193);
        public static readonly Color AccentPressed = Color.FromArgb(35, 67, 151);
        public static readonly Color Header = Color.FromArgb(20, 33, 57);
        public static readonly Color Warning = Color.FromArgb(153, 86, 18);

        public static readonly Font BodyFont = new("Segoe UI", 9);
        public static readonly Font HeadingFont = new("Segoe UI Semibold", 10);
        public static readonly Font BrandFont = new("Segoe UI Semibold", 17);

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

            item.Image = WorkspaceIcons.Get(icon, primary ? Color.White : Ink);
            item.ImageAlign = ContentAlignment.MiddleCenter;
            item.TextAlign = ContentAlignment.MiddleCenter;
            item.TextImageRelation = TextImageRelation.ImageBeforeText;
            item.ImageScaling = ToolStripItemImageScaling.SizeToFit;
            item.AutoSize = true;
            item.Overflow = ToolStripItemOverflow.AsNeeded;
            item.ForeColor = primary ? Color.White : Ink;
            item.BackColor = primary ? Accent : Surface;
        }

        public static void StyleTabs(TabControl tabs)
        {
            tabs.Font = BodyFont;
            tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
            tabs.Padding = new Point(12, 5);
            foreach (TabPage page in tabs.TabPages)
            {
                page.UseVisualStyleBackColor = false;
                page.BackColor = Surface;
                page.ForeColor = Ink;
            }
            tabs.DrawItem += DrawTab;
        }

        private static void DrawTab(object sender, DrawItemEventArgs e)
        {
            var tabs = (TabControl)sender;
            var bounds = e.Bounds;
            bool selected = e.Index == tabs.SelectedIndex;
            using var background = new SolidBrush(selected ? Tinted : Surface);
            e.Graphics.FillRectangle(background, bounds);

            if (selected)
            {
                using var indicator = new SolidBrush(Accent);
                e.Graphics.FillRectangle(indicator, bounds.Left + 2, bounds.Bottom - 3, bounds.Width - 4, 3);
            }

            bounds.Inflate(-5, -2);
            TextRenderer.DrawText(e.Graphics, tabs.TabPages[e.Index].Text, tabs.Font, bounds, selected ? AccentPressed : Ink,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            if (tabs.Focused && selected)
            {
                ControlPaint.DrawFocusRectangle(e.Graphics, bounds);
            }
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
            button.ForeColor = primary ? Color.White : Ink;
            button.FlatAppearance.BorderColor = primary ? Accent : Border;
            button.FlatAppearance.MouseOverBackColor = primary ? AccentPressed : Tinted;
            button.FlatAppearance.MouseDownBackColor = primary ? AccentPressed : Canvas;
        }

        public static void StyleIconButton(Button button, WorkspaceIcon icon, string name, bool primary = false)
        {
            StyleButton(button, primary);
            button.ImageAlign = ContentAlignment.MiddleCenter;
            button.TextAlign = ContentAlignment.MiddleCenter;
            button.TextImageRelation = TextImageRelation.ImageBeforeText;
            var color = primary ? Color.White : Ink;
            void RefreshIcon() => button.Image = WorkspaceIcons.Get(icon, color, button.LogicalToDeviceUnits(16));
            RefreshIcon();
            button.DpiChangedAfterParent += (_, _) => RefreshIcon();
            button.AccessibleName = name;
        }

        public static void StyleCommandButton(Button button, WorkspaceIcon icon, string name, bool primary = false)
        {
            StyleIconButton(button, icon, name, primary);
            SizeCommandButton(button);
        }

        public static void SizeCommandButton(Button button)
        {
            button.AutoSize = true;
            button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            button.Font = BodyFont;
            button.TextAlign = ContentAlignment.MiddleCenter;

            void ResizeForContent()
            {
                button.Padding = new Padding(button.LogicalToDeviceUnits(6), button.LogicalToDeviceUnits(3),
                    button.LogicalToDeviceUnits(6), button.LogicalToDeviceUnits(3));
                button.MinimumSize = new Size(0, button.LogicalToDeviceUnits(30));
            }

            ResizeForContent();
            button.DpiChangedAfterParent += (_, _) => ResizeForContent();
        }

        public static FlowLayoutPanel CreateCommandBar(string name, DockStyle dock) => new()
        {
            Name = name, Dock = dock, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true, Margin = Padding.Empty, Padding = new Padding(2), BackColor = Surface
        };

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
