namespace Presentador.Forms
{
	partial class ImageDialog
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(ImageDialog));
            this.treeViewDirs = new System.Windows.Forms.TreeView();
            this.listViewImages = new System.Windows.Forms.ListView();
            this.buttonCancel = new DevExpress.XtraEditors.SimpleButton();
            this.buttonOK = new DevExpress.XtraEditors.SimpleButton();
            this.checkBoxForAll = new DevExpress.XtraEditors.CheckEdit();
            this.tabControlBackgroundType = new DevExpress.XtraTab.XtraTabControl();
            this.tabPage1 = new DevExpress.XtraTab.XtraTabPage();
            this.tabPage2 = new DevExpress.XtraTab.XtraTabPage();
            this.buttonSelectColor = new DevExpress.XtraEditors.SimpleButton();
            this.pictureBoxColor = new DevExpress.XtraEditors.ColorEdit();
            this.tabControlBackgroundType.SuspendLayout();
            this.tabPage1.SuspendLayout();
            this.tabPage2.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBoxColor.Properties)).BeginInit();
            this.SuspendLayout();
            // 
            // treeViewDirs
            // 
            resources.ApplyResources(this.treeViewDirs, "treeViewDirs");
            this.treeViewDirs.HideSelection = false;
            this.treeViewDirs.Name = "treeViewDirs";
            this.treeViewDirs.AfterSelect += new System.Windows.Forms.TreeViewEventHandler(this.treeViewDirs_AfterSelect);
            // 
            // listViewImages
            // 
            resources.ApplyResources(this.listViewImages, "listViewImages");
            this.listViewImages.HideSelection = false;
            this.listViewImages.MultiSelect = false;
            this.listViewImages.Name = "listViewImages";
            this.listViewImages.UseCompatibleStateImageBehavior = false;
            this.listViewImages.ItemSelectionChanged += new System.Windows.Forms.ListViewItemSelectionChangedEventHandler(this.listViewImages_ItemSelectionChanged);
            this.listViewImages.DoubleClick += new System.EventHandler(this.listViewImages_DoubleClick);
            // 
            // buttonCancel
            // 
            resources.ApplyResources(this.buttonCancel, "buttonCancel");
            this.buttonCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.buttonCancel.Name = "buttonCancel";
            this.buttonCancel.Click += new System.EventHandler(this.buttonCancel_Click);
            // 
            // buttonOK
            // 
            resources.ApplyResources(this.buttonOK, "buttonOK");
            this.buttonOK.Name = "buttonOK";
            this.buttonOK.Click += new System.EventHandler(this.buttonOK_Click);
            // 
            // checkBoxForAll
            // 
            resources.ApplyResources(this.checkBoxForAll, "checkBoxForAll");
            this.checkBoxForAll.Name = "checkBoxForAll";
            // 
            // tabControlBackgroundType
            // 
            this.tabControlBackgroundType.TabPages.Add(this.tabPage1);
            this.tabControlBackgroundType.TabPages.Add(this.tabPage2);
            resources.ApplyResources(this.tabControlBackgroundType, "tabControlBackgroundType");
            this.tabControlBackgroundType.Name = "tabControlBackgroundType";
            this.tabControlBackgroundType.SelectedTabPageIndex = 0;
            this.tabControlBackgroundType.SelectedPageChanged += this.tabControlBackgroundType_SelectedIndexChanged;
            // 
            // tabPage1
            // 
            this.tabPage1.Controls.Add(this.treeViewDirs);
            this.tabPage1.Controls.Add(this.listViewImages);
            resources.ApplyResources(this.tabPage1, "tabPage1");
            this.tabPage1.Name = "tabPage1";
            // 
            // tabPage2
            // 
            this.tabPage2.Controls.Add(this.buttonSelectColor);
            this.tabPage2.Controls.Add(this.pictureBoxColor);
            resources.ApplyResources(this.tabPage2, "tabPage2");
            this.tabPage2.Name = "tabPage2";
            // 
            // buttonSelectColor
            // 
            resources.ApplyResources(this.buttonSelectColor, "buttonSelectColor");
            this.buttonSelectColor.Name = "buttonSelectColor";
            this.buttonSelectColor.Click += new System.EventHandler(this.buttonSelectColor_Click);
            // 
            // pictureBoxColor
            // 
            resources.ApplyResources(this.pictureBoxColor, "pictureBoxColor");
            this.pictureBoxColor.Color = System.Drawing.Color.Black;
            this.pictureBoxColor.Name = "pictureBoxColor";
            // 
            // ImageDialog
            // 
            this.AcceptButton = this.buttonOK;
            resources.ApplyResources(this, "$this");
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.buttonCancel;
            this.Controls.Add(this.tabControlBackgroundType);
            this.Controls.Add(this.checkBoxForAll);
            this.Controls.Add(this.buttonOK);
            this.Controls.Add(this.buttonCancel);
            this.MinimizeBox = false;
            this.Name = "ImageDialog";
            this.ShowIcon = false;
            this.ShowInTaskbar = false;
            this.Load += new System.EventHandler(this.ImageDialog_Load);
            this.tabControlBackgroundType.ResumeLayout(false);
            this.tabPage1.ResumeLayout(false);
            this.tabPage2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.pictureBoxColor.Properties)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

		}

		#endregion

		private System.Windows.Forms.TreeView treeViewDirs;
		private System.Windows.Forms.ListView listViewImages;
		private DevExpress.XtraEditors.SimpleButton buttonCancel;
        private DevExpress.XtraEditors.SimpleButton buttonOK;
		private DevExpress.XtraEditors.CheckEdit checkBoxForAll;
        private DevExpress.XtraTab.XtraTabControl tabControlBackgroundType;
        private DevExpress.XtraTab.XtraTabPage tabPage1;
        private DevExpress.XtraTab.XtraTabPage tabPage2;
        private DevExpress.XtraEditors.SimpleButton buttonSelectColor;
        private DevExpress.XtraEditors.ColorEdit pictureBoxColor;
	}
}
