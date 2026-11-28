using System;
using System.ComponentModel;
using System.IO;
using System.Windows.Forms;
using Presentador.Controls;

namespace Presentador.Forms
{
    public partial class TextFileViewer : DevExpress.XtraEditors.XtraForm
    {
        private string _filePath;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string FilePath
        {
            get
            {
                return _filePath;
            }
            set
            {
                _filePath = value;
                try
                {
                    using (FileStream logFileStream = new FileStream(_filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        using (StreamReader sr = new StreamReader(logFileStream))
                        {
                            string line = sr.ReadToEnd();
                            textBoxContent.Text = line;
                        }
                    }
                }
                catch (Exception e)
                {
                    textBoxContent.Text = "No se pudo leer el archivo: " + e.Message;
                }
            }
        }

        public TextFileViewer()
        {
            InitializeComponent();
            Padding = new Padding(10);
            textBoxContent.Dock = DockStyle.Fill;
            WorkspaceStyle.AddDialogActions(this, buttonClose);
            CancelButton = buttonClose;
        }
    }
}
