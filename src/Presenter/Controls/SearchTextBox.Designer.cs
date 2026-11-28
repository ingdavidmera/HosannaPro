namespace Presentador.Controls
{
    partial class SearchTextBox
    {
        private System.ComponentModel.IContainer components;
        private System.Windows.Forms.Timer keyStrokeTimer;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                components?.Dispose();

            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            keyStrokeTimer = new System.Windows.Forms.Timer(components) { Interval = 250 };
            Name = "SearchTextBox";
        }
    }
}
