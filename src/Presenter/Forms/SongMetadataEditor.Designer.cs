namespace Presentador.Forms
{
    partial class SongMetadataEditor
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(SongMetadataEditor));
            this.statusStrip1 = new System.Windows.Forms.StatusStrip();
            this.toolStripStatusLabelSongs = new System.Windows.Forms.ToolStripStatusLabel();
            this.toolStripStatusLabel3 = new System.Windows.Forms.ToolStripStatusLabel();
            this.toolStripStatusLabelNotification = new System.Windows.Forms.ToolStripStatusLabel();
            this.toolStripStatusLabel1 = new System.Windows.Forms.ToolStripStatusLabel();
            this.timerNotification = new System.Windows.Forms.Timer(this.components);
            this.metadataGrid = new DevExpress.XtraGrid.GridControl();
            this.metadataView = new DevExpress.XtraGrid.Views.Grid.GridView(this.metadataGrid);
            this.statusStrip1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)this.metadataGrid).BeginInit();
            ((System.ComponentModel.ISupportInitialize)this.metadataView).BeginInit();
            this.SuspendLayout();
            // 
            // statusStrip1
            // 
            this.statusStrip1.ImageScalingSize = new System.Drawing.Size(20, 20);
            this.statusStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.toolStripStatusLabelSongs,
            this.toolStripStatusLabel3,
            this.toolStripStatusLabelNotification,
            this.toolStripStatusLabel1});
            resources.ApplyResources(this.statusStrip1, "statusStrip1");
            this.statusStrip1.Name = "statusStrip1";
            // 
            // toolStripStatusLabelSongs
            // 
            this.toolStripStatusLabelSongs.Name = "toolStripStatusLabelSongs";
            resources.ApplyResources(this.toolStripStatusLabelSongs, "toolStripStatusLabelSongs");
            // 
            // toolStripStatusLabel3
            // 
            this.toolStripStatusLabel3.Name = "toolStripStatusLabel3";
            resources.ApplyResources(this.toolStripStatusLabel3, "toolStripStatusLabel3");
            this.toolStripStatusLabel3.Spring = true;
            // 
            // toolStripStatusLabelNotification
            // 
            this.toolStripStatusLabelNotification.Name = "toolStripStatusLabelNotification";
            resources.ApplyResources(this.toolStripStatusLabelNotification, "toolStripStatusLabelNotification");
            // 
            // toolStripStatusLabel1
            // 
            this.toolStripStatusLabel1.Name = "toolStripStatusLabel1";
            resources.ApplyResources(this.toolStripStatusLabel1, "toolStripStatusLabel1");
            this.toolStripStatusLabel1.Spring = true;
            // 
            // timerNotification
            // 
            this.timerNotification.Interval = 1000;
            this.timerNotification.Tick += new System.EventHandler(this.timerNotification_Tick);
            // 
            // metadataGrid
            //
            resources.ApplyResources(this.metadataGrid, "songMetadata");
            this.metadataGrid.Name = "songMetadata";
            this.metadataGrid.MainView = this.metadataView;
            this.metadataView.OptionsBehavior.AutoPopulateColumns = false;
            this.metadataView.OptionsView.ShowGroupPanel = false;
            this.metadataView.OptionsView.ShowIndicator = false;
            this.metadataView.OptionsView.ColumnAutoWidth = false;
            this.metadataView.ShowingEditor += this.metadataView_ShowingEditor;
            this.metadataView.ValidatingEditor += this.metadataView_ValidatingEditor;
            //
            // SongMetadataEditor
            // 
            resources.ApplyResources(this, "$this");
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.metadataGrid);
            this.Controls.Add(this.statusStrip1);
            this.MinimizeBox = false;
            this.Name = "SongMetadataEditor";
            this.ShowIcon = false;
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.SongMetadataEditor_FormClosing);
            this.Load += new System.EventHandler(this.SongMetadataEditor_Load);
            this.statusStrip1.ResumeLayout(false);
            this.statusStrip1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)this.metadataView).EndInit();
            ((System.ComponentModel.ISupportInitialize)this.metadataGrid).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion
        private System.Windows.Forms.StatusStrip statusStrip1;
        private System.Windows.Forms.ToolStripStatusLabel toolStripStatusLabelSongs;
        private System.Windows.Forms.ToolStripStatusLabel toolStripStatusLabel1;
        private System.Windows.Forms.ToolStripStatusLabel toolStripStatusLabel3;
        private System.Windows.Forms.ToolStripStatusLabel toolStripStatusLabelNotification;
        private System.Windows.Forms.Timer timerNotification;
        private DevExpress.XtraGrid.GridControl metadataGrid;
        private DevExpress.XtraGrid.Views.Grid.GridView metadataView;
    }
}
