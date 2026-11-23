using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Presentador.Controls
{
    [DefaultEvent("TextChanged")]
    public partial class SearchTextBox : UserControl
    {
        #region Delegates

        public delegate void TextChange(object sender, EventArgs e);

        #endregion Delegates

        private readonly PictureBox _cmPictureBox = new PictureBox();
        private ContextMenuStrip _contextMenu;

        private string _placeHolderText = "Buscar";
        private string _currentText = String.Empty;

        public SearchTextBox()
        {
            InitializeComponent();

            SuspendLayout();

            Paint += UserControl1_Paint;
            Resize += UserControl1_Resize;

            textBox.Multiline = false;
            textBox.BorderStyle = BorderStyle.None;
            textBox.BackColor = Color.White;
            textBox.Font = WorkspaceStyle.BodyFont;
            textBox.Enter += textBox_Enter;
            textBox.Leave += textBox_Leave;
            textBox.Click += textBox_Click;
            textBox.KeyDown += textBox_KeyDown;
            textBox.TextChanged += textBox_TextChanged;

            EnabledChanged += SearchTextBox_EnabledChanged;

            xPictureBox.Image = WorkspaceIcons.Get(WorkspaceIcon.Close, WorkspaceStyle.Muted, 14);
            xPictureBox.Cursor = Cursors.Hand;
            xPictureBox.Click += xPictureBox_Click;
            xPictureBox.Visible = false;

            keyStrokeTimer.Interval = 250;
            keyStrokeTimer.Tick += keyStrokeTimer_Tick;

            _cmPictureBox.SizeMode = PictureBoxSizeMode.StretchImage;
            _cmPictureBox.Image = WorkspaceIcons.Get(WorkspaceIcon.Chevron, WorkspaceStyle.Muted, 12);
            _cmPictureBox.Cursor = Cursors.Hand;
            _cmPictureBox.Size = new Size(10, 10);
            _cmPictureBox.Location = new Point(19, 7);
            _cmPictureBox.MouseClick += cmPictureBox_MouseClick;
            _cmPictureBox.Visible = false;

            Controls.Add(textBox);
            Controls.Add(xPictureBox);
            Controls.Add(_cmPictureBox);

            ResumeLayout(false);

            textBox.ForeColor = WorkspaceStyle.Muted;
            textBox.Text = _placeHolderText;
            UpdateTextBoxPosition();
        }

        [Description("The placeholder is displayed when the field is empty and does not have the focus."),
         Category("SearchTextBox"), DefaultValue("Buscar"), Localizable(true)]
        public string PlaceHolderText
        {
            get { return _placeHolderText; }
            set
            {
                _placeHolderText = value;
                textBox.AccessibleName = value;
                textBox.ForeColor = WorkspaceStyle.Muted;
                textBox.Text = _placeHolderText;
            }
        }

        [Description("Assign a context menu to set search options"), Category("SearchTextBox")]
        [DefaultValue(null)]
        public ContextMenuStrip OptionsMenu
        {
            get { return _contextMenu; }
            set
            {
                _contextMenu = value;
                _cmPictureBox.Visible = (value != null);
                UpdateTextBoxPosition();
            }
        }

        [Description("If greater than 0, waits this amount of miliseconds after a key has been pressed before raising the TextChanged event."), 
         Category("SearchTextBox"), DefaultValue(250)]
        public int KeyStrokeDelay
        {
            get { return keyStrokeTimer.Interval; }
            set { keyStrokeTimer.Interval = value; }
        }


        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public new Font Font
        {
            get { return textBox.Font; }
            set { textBox.Font = value; }
        }

        [DefaultValue("")]
        public new string Text
        {
            get { return textBox.Text != _placeHolderText ? textBox.Text : String.Empty; }
            set
            {
                textBox.Text = value;
                textBox.ForeColor = WorkspaceStyle.Ink;
            }
        }

        public new event TextChange TextChanged;

        private void cmPictureBox_MouseClick(object sender, MouseEventArgs e)
        {
            if (_contextMenu != null)
            {
                Point loc = Parent.PointToScreen(Location);
                _contextMenu.Show(loc.X + 3, loc.Y + Height);
            }
        }

        private void SearchTextBox_EnabledChanged(object sender, EventArgs e)
        {
            if (!Enabled)
            {
                BackColor = WorkspaceStyle.Canvas;
                textBox.BackColor = WorkspaceStyle.Canvas;
            }
            else
            {
                BackColor = Color.White;
                textBox.BackColor = Color.White;
            }
        }

        /// <summary>
        /// Occurs when the Text property value changes.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void textBox_TextChanged(object sender, EventArgs e)
        {
            if (keyStrokeTimer.Enabled)
                keyStrokeTimer.Stop();
            if (textBox.Text == String.Empty || textBox.Text == _placeHolderText)
            {
                if (_currentText != textBox.Text && textBox.Text == String.Empty && TextChanged != null)
                {
                    _currentText = textBox.Text;
                    TextChanged(this, e);
                }
                xPictureBox.Visible = false;
            }
            else
            {
                xPictureBox.Visible = true;
                if (_currentText != textBox.Text)
                {
                    _currentText = textBox.Text;
                    keyStrokeTimer.Start();
                }
            }
        }

        private void keyStrokeTimer_Tick(object sender, EventArgs e)
        {
            if (textBox.Text != _placeHolderText && TextChanged != null)
                TextChanged(this, e);
            keyStrokeTimer.Stop();
        }

        private void xPictureBox_Click(object sender, EventArgs e)
        {
            textBox.Text = String.Empty;
            textBox.Focus();
        }

        private void textBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                textBox.Text = String.Empty;
            }
        }

        private void textBox_Click(object sender, EventArgs e)
        {
            textBox.SelectAll();
        }

        private void textBox_Enter(object sender, EventArgs e)
        {
            Invalidate();
            if (textBox.Text == _placeHolderText)
            {
                textBox.ForeColor = WorkspaceStyle.Ink;
                textBox.Text = string.Empty;
            }
            else
            {
                textBox.SelectAll();
            }
        }

        private void textBox_Leave(object sender, EventArgs e)
        {
            Invalidate();
            if (textBox.Text == string.Empty)
            {
                textBox.ForeColor = WorkspaceStyle.Muted;
                textBox.Text = _placeHolderText;
            }
        }

        private void UserControl1_Resize(object sender, EventArgs e)
        {
            UpdateTextBoxPosition();
            xPictureBox.Size = new Size(15, 15);
            xPictureBox.Location = new Point(Width - 18, (Height - 15) / 2);
        }

        private void UpdateTextBoxPosition()
        {
            int offset = _contextMenu != null ? 10 : 0;
            textBox.Location = new Point(21 + offset, Math.Max(0, (Height - textBox.PreferredHeight) / 2));
            textBox.Width = Math.Max(1, Width - textBox.Left - 20);
            _cmPictureBox.Location = new Point(18, (Height - _cmPictureBox.Height) / 2);
        }

        private void UserControl1_Paint(object sender, PaintEventArgs e)
        {
            e.Graphics.DrawImage(WorkspaceIcons.Get(WorkspaceIcon.Search, WorkspaceStyle.Muted, 17),
                3, (Height - 17) / 2, 17, 17);
            var border = ContainsFocus ? WorkspaceStyle.Accent : WorkspaceStyle.Border;
            ControlPaint.DrawBorder(e.Graphics, ClientRectangle, border, ButtonBorderStyle.Solid);
        }

        public void Select(int start, int length)
        {
            textBox.Select(start, length);
        }

        private void SearchTextBox_Load(object sender, EventArgs e)
        {
        }
    }
}