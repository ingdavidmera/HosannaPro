using System;
using System.ComponentModel;
using System.Windows.Forms;
using Presentador.Controls;

namespace Presentador.Forms
{
    public partial class CommentDialog : DevExpress.XtraEditors.XtraForm
    {
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Comment
        {
            get
            {
                return textBoxComment.Text;
            }
            set
            {
                textBoxComment.Text = value;
            }
        }

        public CommentDialog()
        {
            InitializeComponent();
            Padding = new Padding(10);
            textBoxComment.Dock = DockStyle.Fill;
            label1.Dock = DockStyle.Top;
            label1.AutoSize = true;
            label1.SendToBack();
            WorkspaceStyle.AddDialogActions(this, buttonCancl, buttonAccept);
            AcceptButton = buttonAccept;
            CancelButton = buttonCancl;
        }

        private void buttonAccept_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.OK;
            Close();
        }

    }
}
