using System;
using System.ComponentModel;
using System.Windows.Forms;
using Presentador.Controls;

namespace Presentador.Forms
{
    public partial class InputDialog : DevExpress.XtraEditors.XtraForm
    {
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public String InputValue
        {
            get { return textBoxResponseValue.Text; }
            set { textBoxResponseValue.Text = value; }
        }

        public InputDialog(string title, string text)
        {
            InitializeComponent();

            Text = title;
            labelText.Text = text;
            Padding = new Padding(10);
            ClientSize = new System.Drawing.Size(460, 116);
            panel1.Dock = DockStyle.Top;
            panel1.AutoSize = true;
            labelText.Dock = DockStyle.Top;
            labelText.AutoSize = true;
            textBoxResponseValue.Dock = DockStyle.Top;
            labelText.SendToBack();
            WorkspaceStyle.AddDialogActions(this, buttonCancel, buttonAccept);
            AcceptButton = buttonAccept;
            CancelButton = buttonCancel;
        }

        private void buttonAccept_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.OK;
            Close();
        }

        private void buttonCancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void InputDialog_Load(object sender, EventArgs e)
        {
            textBoxResponseValue.Focus();
        }
    }
}
