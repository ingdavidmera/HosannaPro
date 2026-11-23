using System.ComponentModel;
using System;
using System.Windows.Forms;

namespace Presentador.Forms
{
    public partial class CommentDialog : Form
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
        }

        private void buttonAccept_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.OK;
            Close();
        }

        private void CommentDialog_Load(object sender, EventArgs e)
        {

        }
    }
}