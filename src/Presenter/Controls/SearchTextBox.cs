using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace Presentador.Controls
{
    [DefaultEvent(nameof(TextChanged))]
    public partial class SearchTextBox : ButtonEdit
    {
        public delegate void TextChange(object sender, EventArgs e);

        private readonly EditorButton _optionsButton = new(ButtonPredefines.Combo)
        {
            IsLeft = true,
            Visible = false,
            ToolTip = "Opciones de búsqueda"
        };

        private readonly EditorButton _clearButton = new(ButtonPredefines.Clear)
        {
            Visible = false,
            ToolTip = "Limpiar búsqueda"
        };

        private int _keyStrokeDelay = 250;
        private ContextMenuStrip _optionsMenu;

        public SearchTextBox()
        {
            InitializeComponent();

            Properties.AutoHeight = false;
            Properties.Appearance.Font = WorkspaceStyle.BodyFont;
            Properties.AllowButtonNavigation = DefaultBoolean.True;
            Properties.ShowNullValuePrompt = ShowNullValuePromptOptions.EmptyValue | ShowNullValuePromptOptions.NullValue;
            Properties.Buttons.Clear();
            Properties.Buttons.AddRange([_optionsButton, _clearButton]);
            PlaceHolderText = "Buscar";

            ButtonClick += OnButtonClick;
            EditValueChanged += (_, _) => OnQueryChanged();
            keyStrokeTimer.Tick += (_, _) => RaiseQueryChanged();
        }

        [Category("SearchTextBox"), DefaultValue("Buscar"), Localizable(true)]
        public string PlaceHolderText
        {
            get => Properties.NullValuePrompt;
            set
            {
                Properties.NullValuePrompt = value;
                AccessibleName = value;
            }
        }

        [Category("SearchTextBox"), DefaultValue(null)]
        public ContextMenuStrip OptionsMenu
        {
            get => _optionsMenu;
            set
            {
                _optionsMenu = value;
                _optionsButton.Visible = value != null;
            }
        }

        [Category("SearchTextBox"), DefaultValue(250)]
        public int KeyStrokeDelay
        {
            get => _keyStrokeDelay;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value);
                _keyStrokeDelay = value;
                keyStrokeTimer.Interval = Math.Max(1, value);
            }
        }

        public new event TextChange TextChanged;

        internal void SubmitPendingQuery()
        {
            if (keyStrokeTimer.Enabled)
                RaiseQueryChanged();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape && !string.IsNullOrEmpty(Text))
            {
                Text = string.Empty;
                e.Handled = true;
                e.SuppressKeyPress = true;
            }

            base.OnKeyDown(e);
        }

        private void OnButtonClick(object sender, ButtonPressedEventArgs e)
        {
            if (e.Button == _optionsButton)
                OptionsMenu?.Show(this, new Point(0, Height));
            else if (e.Button == _clearButton)
            {
                Text = string.Empty;
                Focus();
            }
        }

        private void OnQueryChanged()
        {
            keyStrokeTimer.Stop();
            _clearButton.Visible = !string.IsNullOrEmpty(Text);

            if (!_clearButton.Visible || KeyStrokeDelay == 0)
                RaiseQueryChanged();
            else
                keyStrokeTimer.Start();
        }

        private void RaiseQueryChanged()
        {
            keyStrokeTimer.Stop();
            TextChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
