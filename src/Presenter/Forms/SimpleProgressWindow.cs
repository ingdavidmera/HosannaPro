using System;
using System.Windows.Forms;

namespace Presentador.Forms
{
    public partial class SimpleProgressWindow : DevExpress.XtraEditors.XtraForm
    {
        public SimpleProgressWindow(string title)
        {
            InitializeComponent();

            Text = title;
        }

        private void SimpleProgressWindow_Load(object sender, EventArgs e)
        {

        }

        public void SetLabel(string label)
        {
            label1.Text = label;
        }
    }
}
