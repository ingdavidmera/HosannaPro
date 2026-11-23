using System.ComponentModel;
using System;
using System.IO;
using System.Windows.Forms;

namespace Presentador.Forms
{
    public partial class TextFileViewer : Form
    {
        private string _filePath;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string FilePath {
            get {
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
        }

        private void TextFileViewer_Load(object sender, EventArgs e)
        {

        }
    }
}
