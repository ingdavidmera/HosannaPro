using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Presentador.Controls
{
    public partial class CustomGroupBox : Panel
    {
        [Description("Title of the groupbox"), Category("CustomGroupBox"), DefaultValue("Title"), Localizable(true)]
        public String Title
        {
            get
            {
                return labelTitle.Text;
            }
            set
            {
                labelTitle.Text = value;
            }
        }

        public CustomGroupBox()
        {
            InitializeComponent();
        }

        internal void AddHeaderAction(Control action)
        {
            action.Dock = DockStyle.Right;
            panelTitleBG.Controls.Add(action);
            panelTitleBG.BringToFront();
        }

        protected override void OnClientSizeChanged(EventArgs e)
        {
            base.OnClientSizeChanged(e);
            if (panelTitleBG != null)
            {
                panelTitleBG.Width = ClientSize.Width;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var border = new Pen(WorkspaceStyle.Border);
            if (ClientRectangle.Width > 0 && ClientRectangle.Height > 0)
            {
                e.Graphics.DrawRectangle(border, 0, 0, ClientRectangle.Width - 1, ClientRectangle.Height - 1);
            }
        }
    }
}
