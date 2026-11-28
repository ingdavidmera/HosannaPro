namespace Presentador.Forms
{
    partial class SongStatsticsViewer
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(SongStatsticsViewer));
            this.listViewTable = new DevExpress.XtraGrid.GridControl();
            this.statusStrip1 = new System.Windows.Forms.StatusStrip();
            this.toolStripStatusLabelSongs = new System.Windows.Forms.ToolStripStatusLabel();
            this.toolStripStatusLabel3 = new System.Windows.Forms.ToolStripStatusLabel();
            this.toolStripStatusLabelNotification = new System.Windows.Forms.ToolStripStatusLabel();
            this.toolStripStatusLabel1 = new System.Windows.Forms.ToolStripStatusLabel();
            this.toolStripStatusLabelTimeRange = new System.Windows.Forms.ToolStripStatusLabel();
            this.dateTimePickerStart = new DevExpress.XtraEditors.DateEdit();
            this.dateTimePickerEnd = new DevExpress.XtraEditors.DateEdit();
            this.labelEndDate = new System.Windows.Forms.Label();
            this.labelStartDate = new System.Windows.Forms.Label();
            this.timerNotification = new System.Windows.Forms.Timer(this.components);
            this.statusStrip1.SuspendLayout();
            this.SuspendLayout();
            // 
            // listViewTable
            // 
            resources.ApplyResources(this.listViewTable, "listViewTable");
            this.listViewTable.Name = "listViewTable";
            // 
            // statusStrip1
            // 
            this.statusStrip1.ImageScalingSize = new System.Drawing.Size(20, 20);
            this.statusStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.toolStripStatusLabelSongs,
            this.toolStripStatusLabel3,
            this.toolStripStatusLabelNotification,
            this.toolStripStatusLabel1,
            this.toolStripStatusLabelTimeRange});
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
            // toolStripStatusLabelTimeRange
            // 
            this.toolStripStatusLabelTimeRange.Name = "toolStripStatusLabelTimeRange";
            resources.ApplyResources(this.toolStripStatusLabelTimeRange, "toolStripStatusLabelTimeRange");
            // 
            // dateTimePickerStart
            // 
            resources.ApplyResources(this.dateTimePickerStart, "dateTimePickerStart");
            this.dateTimePickerStart.Name = "dateTimePickerStart";
            this.dateTimePickerStart.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.False;
            this.dateTimePickerStart.EditValueChanged += this.DateRangeChanged;
            // 
            // dateTimePickerEnd
            // 
            resources.ApplyResources(this.dateTimePickerEnd, "dateTimePickerEnd");
            this.dateTimePickerEnd.Name = "dateTimePickerEnd";
            this.dateTimePickerEnd.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.False;
            this.dateTimePickerEnd.EditValueChanged += this.DateRangeChanged;
            // 
            // labelEndDate
            // 
            resources.ApplyResources(this.labelEndDate, "labelEndDate");
            this.labelEndDate.Name = "labelEndDate";
            // 
            // labelStartDate
            // 
            resources.ApplyResources(this.labelStartDate, "labelStartDate");
            this.labelStartDate.Name = "labelStartDate";
            // 
            // timerNotification
            // 
            this.timerNotification.Interval = 1000;
            this.timerNotification.Tick += new System.EventHandler(this.timerNotification_Tick);
            // 
            // SongStatsticsViewer
            // 
            resources.ApplyResources(this, "$this");
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.labelStartDate);
            this.Controls.Add(this.labelEndDate);
            this.Controls.Add(this.dateTimePickerEnd);
            this.Controls.Add(this.dateTimePickerStart);
            this.Controls.Add(this.statusStrip1);
            this.Controls.Add(this.listViewTable);
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "SongStatsticsViewer";
            this.ShowIcon = false;
            this.Load += new System.EventHandler(this.SongStatsticsViewer_Load);
            this.statusStrip1.ResumeLayout(false);
            this.statusStrip1.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private DevExpress.XtraGrid.GridControl listViewTable;
        private System.Windows.Forms.StatusStrip statusStrip1;
        private System.Windows.Forms.ToolStripStatusLabel toolStripStatusLabelSongs;
        private System.Windows.Forms.ToolStripStatusLabel toolStripStatusLabel1;
        private System.Windows.Forms.ToolStripStatusLabel toolStripStatusLabelTimeRange;
        private DevExpress.XtraEditors.DateEdit dateTimePickerStart;
        private DevExpress.XtraEditors.DateEdit dateTimePickerEnd;
        private System.Windows.Forms.Label labelEndDate;
        private System.Windows.Forms.Label labelStartDate;
        private System.Windows.Forms.ToolStripStatusLabel toolStripStatusLabel3;
        private System.Windows.Forms.ToolStripStatusLabel toolStripStatusLabelNotification;
        private System.Windows.Forms.Timer timerNotification;
    }
}
