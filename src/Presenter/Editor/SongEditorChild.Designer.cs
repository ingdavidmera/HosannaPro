using Presentador.Controls;

namespace Presentador.Editor
{
    partial class SongEditorChild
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
            if (disposing)
            {
                pictureBoxPreview?.Image?.Dispose();
                components?.Dispose();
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(SongEditorChild));
            this.splitContainer1 = new System.Windows.Forms.SplitContainer();
            this.labelSongText = new System.Windows.Forms.Label();
            this.textBoxSongText = new DevExpress.XtraEditors.MemoEdit();
            this.labelTranslation = new System.Windows.Forms.Label();
            this.textBoxSongTranslation = new DevExpress.XtraEditors.MemoEdit();
            this.splitContainerStrctureSequence = new System.Windows.Forms.SplitContainer();
            this.buttonAddItem = new DevExpress.XtraEditors.SimpleButton();
            this.buttonAddSlide = new DevExpress.XtraEditors.SimpleButton();
            this.labelStructure = new System.Windows.Forms.Label();
            this.buttonDuplicateSlide = new DevExpress.XtraEditors.SimpleButton();
            this.treeViewContents = new System.Windows.Forms.TreeView();
            this.buttonMoveUp = new DevExpress.XtraEditors.SimpleButton();
            this.buttonMoveDown = new DevExpress.XtraEditors.SimpleButton();
            this.buttonDelItem = new DevExpress.XtraEditors.SimpleButton();
            this.buttonSequencePartRemove = new DevExpress.XtraEditors.SimpleButton();
            this.buttonSequencePartDown = new DevExpress.XtraEditors.SimpleButton();
            this.buttonSequencePartUp = new DevExpress.XtraEditors.SimpleButton();
            this.buttonSequencePartAdd = new DevExpress.XtraEditors.SimpleButton();
            this.listBoxSequence = new DevExpress.XtraEditors.ListBoxControl();
            this.labelSequence = new System.Windows.Forms.Label();
            this.addContextMenu = new System.Windows.Forms.ContextMenuStrip(this.components);
            this.slideContextMenu = new System.Windows.Forms.ContextMenuStrip(this.components);
            this.neueFolieToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.aufToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.abToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.löschenToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.teilenToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.löschenToolStripMenuItem1 = new System.Windows.Forms.ToolStripMenuItem();
            this.partContextMenu = new System.Windows.Forms.ContextMenuStrip(this.components);
            this.umbenennenToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.löschenToolStripMenuItem2 = new System.Windows.Forms.ToolStripMenuItem();
            this.pictureBoxPreview = new DevExpress.XtraEditors.PictureEdit();
            this.textBoxSongTitle = new DevExpress.XtraEditors.TextEdit();
            this.toolTip1 = new System.Windows.Forms.ToolTip(this.components);
            this.tabControlMeta = new DevExpress.XtraTab.XtraTabControl();
            this.tabPageInformation = new DevExpress.XtraTab.XtraTabPage();
            this.labelTitle = new System.Windows.Forms.Label();
            this.labelLanguage = new System.Windows.Forms.Label();
            this.labelRightsManagement = new System.Windows.Forms.Label();
            this.textBoxSongbooks = new DevExpress.XtraEditors.TextEdit();
            this.textBoxRightsManagement = new DevExpress.XtraEditors.TextEdit();
            this.labelSongbook = new System.Windows.Forms.Label();
            this.textBoxPublisher = new DevExpress.XtraEditors.TextEdit();
            this.comboBoxLanguage = new DevExpress.XtraEditors.ComboBoxEdit();
            this.labelPublisher = new System.Windows.Forms.Label();
            this.labelCopyright = new System.Windows.Forms.Label();
            this.textBoxAuthors = new DevExpress.XtraEditors.TextEdit();
            this.labelCcliIdentifier = new System.Windows.Forms.Label();
            this.labelAuthor = new System.Windows.Forms.Label();
            this.labelThemes = new System.Windows.Forms.Label();
            this.textBoxCopyright = new DevExpress.XtraEditors.TextEdit();
            this.textBoxCCLISongID = new DevExpress.XtraEditors.TextEdit();
            this.checkedListBoxThemes = new System.Windows.Forms.CheckedListBox();
            this.tabPageQA = new DevExpress.XtraTab.XtraTabPage();
            this.textBoxComment = new DevExpress.XtraEditors.MemoEdit();
            this.labelMarkers = new System.Windows.Forms.Label();
            this.checkBoxQAImages = new System.Windows.Forms.CheckBox();
            this.checkBoxQASegmentation = new System.Windows.Forms.CheckBox();
            this.checkBoxQATranslation = new System.Windows.Forms.CheckBox();
            this.labelComment = new System.Windows.Forms.Label();
            this.checkBoxQASpelling = new System.Windows.Forms.CheckBox();
            this.addSequencePartContextMenu = new System.Windows.Forms.ContextMenuStrip(this.components);
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer1)).BeginInit();
            this.splitContainer1.Panel1.SuspendLayout();
            this.splitContainer1.Panel2.SuspendLayout();
            this.splitContainer1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.splitContainerStrctureSequence)).BeginInit();
            this.splitContainerStrctureSequence.Panel1.SuspendLayout();
            this.splitContainerStrctureSequence.Panel2.SuspendLayout();
            this.splitContainerStrctureSequence.SuspendLayout();
            this.slideContextMenu.SuspendLayout();
            this.partContextMenu.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBoxPreview.Properties)).BeginInit();
            this.tabControlMeta.SuspendLayout();
            this.tabPageInformation.SuspendLayout();
            this.tabPageQA.SuspendLayout();
            this.SuspendLayout();
            // 
            // splitContainer1
            // 
            resources.ApplyResources(this.splitContainer1, "splitContainer1");
            this.splitContainer1.Name = "splitContainer1";
            // 
            // splitContainer1.Panel1
            // 
            this.splitContainer1.Panel1.Controls.Add(this.labelSongText);
            this.splitContainer1.Panel1.Controls.Add(this.textBoxSongText);
            // 
            // splitContainer1.Panel2
            // 
            this.splitContainer1.Panel2.Controls.Add(this.labelTranslation);
            this.splitContainer1.Panel2.Controls.Add(this.textBoxSongTranslation);
            // 
            // labelSongText
            // 
            resources.ApplyResources(this.labelSongText, "labelSongText");
            this.labelSongText.Name = "labelSongText";
            // 
            // textBoxSongText
            // 
            this.textBoxSongText.Properties.AcceptsReturn = true;
            this.textBoxSongText.Properties.AcceptsTab = true;
            this.textBoxSongText.AllowDrop = true;
            resources.ApplyResources(this.textBoxSongText, "textBoxSongText");
            this.textBoxSongText.Name = "textBoxSongText";

            // 
            // labelTranslation
            // 
            resources.ApplyResources(this.labelTranslation, "labelTranslation");
            this.labelTranslation.Name = "labelTranslation";
            // 
            // textBoxSongTranslation
            // 
            this.textBoxSongTranslation.Properties.AcceptsReturn = true;
            this.textBoxSongTranslation.Properties.AcceptsTab = true;
            this.textBoxSongTranslation.AllowDrop = true;
            resources.ApplyResources(this.textBoxSongTranslation, "textBoxSongTranslation");
            this.textBoxSongTranslation.Name = "textBoxSongTranslation";

            // 
            // splitContainerStrctureSequence
            // 
            resources.ApplyResources(this.splitContainerStrctureSequence, "splitContainerStrctureSequence");
            this.splitContainerStrctureSequence.Name = "splitContainerStrctureSequence";
            // 
            // splitContainerStrctureSequence.Panel1
            // 
            this.splitContainerStrctureSequence.Panel1.Controls.Add(this.buttonAddItem);
            this.splitContainerStrctureSequence.Panel1.Controls.Add(this.buttonAddSlide);
            this.splitContainerStrctureSequence.Panel1.Controls.Add(this.labelStructure);
            this.splitContainerStrctureSequence.Panel1.Controls.Add(this.buttonDuplicateSlide);
            this.splitContainerStrctureSequence.Panel1.Controls.Add(this.treeViewContents);
            this.splitContainerStrctureSequence.Panel1.Controls.Add(this.buttonMoveUp);
            this.splitContainerStrctureSequence.Panel1.Controls.Add(this.buttonMoveDown);
            this.splitContainerStrctureSequence.Panel1.Controls.Add(this.buttonDelItem);
            // 
            // splitContainerStrctureSequence.Panel2
            // 
            this.splitContainerStrctureSequence.Panel2.Controls.Add(this.buttonSequencePartRemove);
            this.splitContainerStrctureSequence.Panel2.Controls.Add(this.buttonSequencePartDown);
            this.splitContainerStrctureSequence.Panel2.Controls.Add(this.buttonSequencePartUp);
            this.splitContainerStrctureSequence.Panel2.Controls.Add(this.buttonSequencePartAdd);
            this.splitContainerStrctureSequence.Panel2.Controls.Add(this.listBoxSequence);
            this.splitContainerStrctureSequence.Panel2.Controls.Add(this.labelSequence);
            // 
            // buttonAddItem
            // 
            resources.ApplyResources(this.buttonAddItem, "buttonAddItem");
            this.buttonAddItem.ImageOptions.Image = global::Presentador.Properties.Resources.Add_16x16;
            this.buttonAddItem.Name = "buttonAddItem";
            this.toolTip1.SetToolTip(this.buttonAddItem, resources.GetString("buttonAddItem.ToolTip"));
            this.buttonAddItem.MouseDown += new System.Windows.Forms.MouseEventHandler(this.buttonAddItem_MouseDown);
            // 
            // buttonAddSlide
            // 
            resources.ApplyResources(this.buttonAddSlide, "buttonAddSlide");
            this.buttonAddSlide.ImageOptions.Image = global::Presentador.Properties.Resources.Action_LinkUnlink_Link;
            this.buttonAddSlide.Name = "buttonAddSlide";
            this.toolTip1.SetToolTip(this.buttonAddSlide, resources.GetString("buttonAddSlide.ToolTip"));
            this.buttonAddSlide.Click += new System.EventHandler(this.buttonAddSlide_Click);
            // 
            // labelStructure
            // 
            resources.ApplyResources(this.labelStructure, "labelStructure");
            this.labelStructure.Name = "labelStructure";
            // 
            // buttonDuplicateSlide
            // 
            resources.ApplyResources(this.buttonDuplicateSlide, "buttonDuplicateSlide");
            this.buttonDuplicateSlide.ImageOptions.Image = global::Presentador.Properties.Resources.Action_Copy;
            this.buttonDuplicateSlide.Name = "buttonDuplicateSlide";
            this.toolTip1.SetToolTip(this.buttonDuplicateSlide, resources.GetString("buttonDuplicateSlide.ToolTip"));
            this.buttonDuplicateSlide.Click += new System.EventHandler(this.buttonSlideDuplicate_Click);
            // 
            // treeViewContents
            // 
            resources.ApplyResources(this.treeViewContents, "treeViewContents");
            this.treeViewContents.HideSelection = false;
            this.treeViewContents.Name = "treeViewContents";
            this.treeViewContents.AfterSelect += new System.Windows.Forms.TreeViewEventHandler(this.treeViewContents_AfterSelect);
            this.treeViewContents.NodeMouseClick += new System.Windows.Forms.TreeNodeMouseClickEventHandler(this.treeViewContents_NodeMouseClick);
            this.treeViewContents.KeyDown += new System.Windows.Forms.KeyEventHandler(this.treeViewContents_KeyDown);
            // 
            // buttonMoveUp
            // 
            resources.ApplyResources(this.buttonMoveUp, "buttonMoveUp");
            this.buttonMoveUp.ImageOptions.Image = global::Presentador.Properties.Resources.Previous_16x16;
            this.buttonMoveUp.Name = "buttonMoveUp";
            this.toolTip1.SetToolTip(this.buttonMoveUp, resources.GetString("buttonMoveUp.ToolTip"));
            this.buttonMoveUp.Click += new System.EventHandler(this.buttonMoveUp_Click);
            // 
            // buttonMoveDown
            // 
            resources.ApplyResources(this.buttonMoveDown, "buttonMoveDown");
            this.buttonMoveDown.ImageOptions.Image = global::Presentador.Properties.Resources.Next_16x16;
            this.buttonMoveDown.Name = "buttonMoveDown";
            this.toolTip1.SetToolTip(this.buttonMoveDown, resources.GetString("buttonMoveDown.ToolTip"));
            this.buttonMoveDown.Click += new System.EventHandler(this.buttonMoveDown_Click);
            // 
            // buttonDelItem
            // 
            resources.ApplyResources(this.buttonDelItem, "buttonDelItem");
            this.buttonDelItem.ImageOptions.Image = global::Presentador.Properties.Resources.Remove_16x16;
            this.buttonDelItem.Name = "buttonDelItem";
            this.toolTip1.SetToolTip(this.buttonDelItem, resources.GetString("buttonDelItem.ToolTip"));
            this.buttonDelItem.Click += new System.EventHandler(this.buttonDelItem_Click);
            // 
            // buttonSequencePartRemove
            // 
            resources.ApplyResources(this.buttonSequencePartRemove, "buttonSequencePartRemove");
            this.buttonSequencePartRemove.ImageOptions.Image = global::Presentador.Properties.Resources.Remove_16x16;
            this.buttonSequencePartRemove.Name = "buttonSequencePartRemove";
            this.toolTip1.SetToolTip(this.buttonSequencePartRemove, resources.GetString("buttonSequencePartRemove.ToolTip"));
            this.buttonSequencePartRemove.Click += new System.EventHandler(this.buttonSequencePartRemove_Click);
            // 
            // buttonSequencePartDown
            // 
            resources.ApplyResources(this.buttonSequencePartDown, "buttonSequencePartDown");
            this.buttonSequencePartDown.ImageOptions.Image = global::Presentador.Properties.Resources.Next_16x16;
            this.buttonSequencePartDown.Name = "buttonSequencePartDown";
            this.toolTip1.SetToolTip(this.buttonSequencePartDown, resources.GetString("buttonSequencePartDown.ToolTip"));
            this.buttonSequencePartDown.Click += new System.EventHandler(this.buttonSequencePartDown_Click);
            // 
            // buttonSequencePartUp
            // 
            resources.ApplyResources(this.buttonSequencePartUp, "buttonSequencePartUp");
            this.buttonSequencePartUp.ImageOptions.Image = global::Presentador.Properties.Resources.Previous_16x16;
            this.buttonSequencePartUp.Name = "buttonSequencePartUp";
            this.toolTip1.SetToolTip(this.buttonSequencePartUp, resources.GetString("buttonSequencePartUp.ToolTip"));
            this.buttonSequencePartUp.Click += new System.EventHandler(this.buttonSequencePartUp_Click);
            // 
            // buttonSequencePartAdd
            // 
            resources.ApplyResources(this.buttonSequencePartAdd, "buttonSequencePartAdd");
            this.buttonSequencePartAdd.ImageOptions.Image = global::Presentador.Properties.Resources.Add_16x16;
            this.buttonSequencePartAdd.Name = "buttonSequencePartAdd";
            this.toolTip1.SetToolTip(this.buttonSequencePartAdd, resources.GetString("buttonSequencePartAdd.ToolTip"));
            this.buttonSequencePartAdd.MouseDown += new System.Windows.Forms.MouseEventHandler(this.buttonSequencePartAdd_MouseDown);
            // 
            // listBoxSequence
            // 
            resources.ApplyResources(this.listBoxSequence, "listBoxSequence");
            this.listBoxSequence.Name = "listBoxSequence";
            this.listBoxSequence.SelectedIndexChanged += new System.EventHandler(this.listBoxSequence_SelectedIndexChanged);
            // 
            // labelSequence
            // 
            resources.ApplyResources(this.labelSequence, "labelSequence");
            this.labelSequence.Name = "labelSequence";
            // 
            // addContextMenu
            // 
            this.addContextMenu.ImageScalingSize = new System.Drawing.Size(19, 19);
            this.addContextMenu.Name = "addContextMenu";
            resources.ApplyResources(this.addContextMenu, "addContextMenu");

            // 
            // slideContextMenu
            // 
            this.slideContextMenu.ImageScalingSize = new System.Drawing.Size(19, 19);
            this.slideContextMenu.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.neueFolieToolStripMenuItem,
            this.aufToolStripMenuItem,
            this.abToolStripMenuItem,
            this.löschenToolStripMenuItem,
            this.teilenToolStripMenuItem,
            this.löschenToolStripMenuItem1});
            this.slideContextMenu.Name = "slideContextMenu";
            resources.ApplyResources(this.slideContextMenu, "slideContextMenu");
            // 
            // neueFolieToolStripMenuItem
            // 
            this.neueFolieToolStripMenuItem.Name = "neueFolieToolStripMenuItem";
            resources.ApplyResources(this.neueFolieToolStripMenuItem, "neueFolieToolStripMenuItem");
            this.neueFolieToolStripMenuItem.Click += new System.EventHandler(this.neueFolieToolStripMenuItem_Click);
            // 
            // aufToolStripMenuItem
            // 
            this.aufToolStripMenuItem.Name = "aufToolStripMenuItem";
            resources.ApplyResources(this.aufToolStripMenuItem, "aufToolStripMenuItem");
            this.aufToolStripMenuItem.Click += new System.EventHandler(this.aufToolStripMenuItem_Click);
            // 
            // abToolStripMenuItem
            // 
            this.abToolStripMenuItem.Name = "abToolStripMenuItem";
            resources.ApplyResources(this.abToolStripMenuItem, "abToolStripMenuItem");
            this.abToolStripMenuItem.Click += new System.EventHandler(this.abToolStripMenuItem_Click);
            // 
            // löschenToolStripMenuItem
            // 
            this.löschenToolStripMenuItem.Name = "löschenToolStripMenuItem";
            resources.ApplyResources(this.löschenToolStripMenuItem, "löschenToolStripMenuItem");
            this.löschenToolStripMenuItem.Click += new System.EventHandler(this.löschenToolStripMenuItem_Click);
            // 
            // teilenToolStripMenuItem
            // 
            this.teilenToolStripMenuItem.Name = "teilenToolStripMenuItem";
            resources.ApplyResources(this.teilenToolStripMenuItem, "teilenToolStripMenuItem");
            this.teilenToolStripMenuItem.Click += new System.EventHandler(this.teilenToolStripMenuItem_Click);
            // 
            // löschenToolStripMenuItem1
            // 
            this.löschenToolStripMenuItem1.Name = "löschenToolStripMenuItem1";
            resources.ApplyResources(this.löschenToolStripMenuItem1, "löschenToolStripMenuItem1");
            this.löschenToolStripMenuItem1.Click += new System.EventHandler(this.löschenToolStripMenuItem1_Click);
            // 
            // partContextMenu
            // 
            this.partContextMenu.ImageScalingSize = new System.Drawing.Size(19, 19);
            this.partContextMenu.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.umbenennenToolStripMenuItem,
            this.löschenToolStripMenuItem2});
            this.partContextMenu.Name = "partContextMenu";
            resources.ApplyResources(this.partContextMenu, "partContextMenu");
            // 
            // umbenennenToolStripMenuItem
            // 
            this.umbenennenToolStripMenuItem.Name = "umbenennenToolStripMenuItem";
            resources.ApplyResources(this.umbenennenToolStripMenuItem, "umbenennenToolStripMenuItem");
            this.umbenennenToolStripMenuItem.Click += new System.EventHandler(this.umbenennenToolStripMenuItem_Click);
            // 
            // löschenToolStripMenuItem2
            // 
            this.löschenToolStripMenuItem2.Name = "löschenToolStripMenuItem2";
            resources.ApplyResources(this.löschenToolStripMenuItem2, "löschenToolStripMenuItem2");
            this.löschenToolStripMenuItem2.Click += new System.EventHandler(this.löschenToolStripMenuItem2_Click);
            // 
            // pictureBoxPreview
            // 
            resources.ApplyResources(this.pictureBoxPreview, "pictureBoxPreview");
            this.pictureBoxPreview.BackColor = System.Drawing.Color.Black;
            this.pictureBoxPreview.Cursor = System.Windows.Forms.Cursors.Hand;
            this.pictureBoxPreview.Properties.SizeMode = DevExpress.XtraEditors.Controls.PictureSizeMode.Zoom;
            this.pictureBoxPreview.Properties.ReadOnly = true;
            this.pictureBoxPreview.Properties.ShowMenu = false;
            this.pictureBoxPreview.Name = "pictureBoxPreview";
            this.pictureBoxPreview.TabStop = false;
            this.pictureBoxPreview.Click += new System.EventHandler(this.buttonSlideBackground_Click);
            // 
            // textBoxSongTitle
            // 
            resources.ApplyResources(this.textBoxSongTitle, "textBoxSongTitle");
            this.textBoxSongTitle.Name = "textBoxSongTitle";
            this.textBoxSongTitle.TextChanged += new System.EventHandler(this.textBoxSongTitle_TextChanged);
            this.textBoxSongTitle.Enter += new System.EventHandler(this.textBoxSongTitle_Enter);
            // 
            // tabControlMeta
            // 
            resources.ApplyResources(this.tabControlMeta, "tabControlMeta");
            this.tabControlMeta.TabPages.Add(this.tabPageInformation);
            this.tabControlMeta.TabPages.Add(this.tabPageQA);
            this.tabControlMeta.Name = "tabControlMeta";
            this.tabControlMeta.SelectedTabPageIndex = 0;
            // 
            // tabPageInformation
            // 
            this.tabPageInformation.Controls.Add(this.labelTitle);
            this.tabPageInformation.Controls.Add(this.labelLanguage);
            this.tabPageInformation.Controls.Add(this.labelRightsManagement);
            this.tabPageInformation.Controls.Add(this.textBoxSongbooks);
            this.tabPageInformation.Controls.Add(this.textBoxRightsManagement);
            this.tabPageInformation.Controls.Add(this.labelSongbook);
            this.tabPageInformation.Controls.Add(this.textBoxPublisher);
            this.tabPageInformation.Controls.Add(this.comboBoxLanguage);
            this.tabPageInformation.Controls.Add(this.labelPublisher);
            this.tabPageInformation.Controls.Add(this.textBoxSongTitle);
            this.tabPageInformation.Controls.Add(this.labelCopyright);
            this.tabPageInformation.Controls.Add(this.textBoxAuthors);
            this.tabPageInformation.Controls.Add(this.labelCcliIdentifier);
            this.tabPageInformation.Controls.Add(this.labelAuthor);
            this.tabPageInformation.Controls.Add(this.labelThemes);
            this.tabPageInformation.Controls.Add(this.textBoxCopyright);
            this.tabPageInformation.Controls.Add(this.textBoxCCLISongID);
            this.tabPageInformation.Controls.Add(this.checkedListBoxThemes);
            resources.ApplyResources(this.tabPageInformation, "tabPageInformation");
            this.tabPageInformation.Name = "tabPageInformation";
            // 
            // labelTitle
            // 
            resources.ApplyResources(this.labelTitle, "labelTitle");
            this.labelTitle.Name = "labelTitle";
            // 
            // labelLanguage
            // 
            resources.ApplyResources(this.labelLanguage, "labelLanguage");
            this.labelLanguage.Name = "labelLanguage";
            // 
            // labelRightsManagement
            // 
            resources.ApplyResources(this.labelRightsManagement, "labelRightsManagement");
            this.labelRightsManagement.Name = "labelRightsManagement";
            // 
            // textBoxSongbooks
            // 
            resources.ApplyResources(this.textBoxSongbooks, "textBoxSongbooks");
            this.textBoxSongbooks.Name = "textBoxSongbooks";

            // 
            // textBoxRightsManagement
            // 
            resources.ApplyResources(this.textBoxRightsManagement, "textBoxRightsManagement");
            this.textBoxRightsManagement.Name = "textBoxRightsManagement";
            // 
            // labelSongbook
            // 
            resources.ApplyResources(this.labelSongbook, "labelSongbook");
            this.labelSongbook.Name = "labelSongbook";
            // 
            // textBoxPublisher
            // 
            resources.ApplyResources(this.textBoxPublisher, "textBoxPublisher");
            this.textBoxPublisher.Name = "textBoxPublisher";
            // 
            // comboBoxLanguage
            // 
            resources.ApplyResources(this.comboBoxLanguage, "comboBoxLanguage");
            this.comboBoxLanguage.Name = "comboBoxLanguage";
            this.comboBoxLanguage.SelectedIndexChanged += new System.EventHandler(this.comboBoxLanguage_SelectedIndexChanged);
            this.comboBoxLanguage.Enter += new System.EventHandler(this.comboBoxLanguage_Enter);
            // 
            // labelPublisher
            // 
            resources.ApplyResources(this.labelPublisher, "labelPublisher");
            this.labelPublisher.Name = "labelPublisher";
            // 
            // labelCopyright
            // 
            resources.ApplyResources(this.labelCopyright, "labelCopyright");
            this.labelCopyright.Name = "labelCopyright";
            // 
            // textBoxAuthors
            // 
            resources.ApplyResources(this.textBoxAuthors, "textBoxAuthors");
            this.textBoxAuthors.Name = "textBoxAuthors";

            // 
            // labelCcliIdentifier
            // 
            resources.ApplyResources(this.labelCcliIdentifier, "labelCcliIdentifier");
            this.labelCcliIdentifier.Name = "labelCcliIdentifier";
            // 
            // labelAuthor
            // 
            resources.ApplyResources(this.labelAuthor, "labelAuthor");
            this.labelAuthor.Name = "labelAuthor";
            // 
            // labelThemes
            // 
            resources.ApplyResources(this.labelThemes, "labelThemes");
            this.labelThemes.Name = "labelThemes";
            // 
            // textBoxCopyright
            // 
            resources.ApplyResources(this.textBoxCopyright, "textBoxCopyright");
            this.textBoxCopyright.Name = "textBoxCopyright";
            // 
            // textBoxCCLISongID
            // 
            resources.ApplyResources(this.textBoxCCLISongID, "textBoxCCLISongID");
            this.textBoxCCLISongID.Name = "textBoxCCLISongID";
            // 
            // checkedListBoxThemes
            // 
            resources.ApplyResources(this.checkedListBoxThemes, "checkedListBoxThemes");
            this.checkedListBoxThemes.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.checkedListBoxThemes.CheckOnClick = true;
            this.checkedListBoxThemes.FormattingEnabled = true;
            this.checkedListBoxThemes.Name = "checkedListBoxThemes";
            this.checkedListBoxThemes.ItemCheck += new System.Windows.Forms.ItemCheckEventHandler(this.checkedListBoxTags_ItemCheck);
            // 
            // tabPageQA
            // 
            this.tabPageQA.Controls.Add(this.textBoxComment);
            this.tabPageQA.Controls.Add(this.labelMarkers);
            this.tabPageQA.Controls.Add(this.checkBoxQAImages);
            this.tabPageQA.Controls.Add(this.checkBoxQASegmentation);
            this.tabPageQA.Controls.Add(this.checkBoxQATranslation);
            this.tabPageQA.Controls.Add(this.labelComment);
            this.tabPageQA.Controls.Add(this.checkBoxQASpelling);
            resources.ApplyResources(this.tabPageQA, "tabPageQA");
            this.tabPageQA.Name = "tabPageQA";
            // 
            // textBoxComment
            // 
            resources.ApplyResources(this.textBoxComment, "textBoxComment");
            this.textBoxComment.Name = "textBoxComment";
            // 
            // labelMarkers
            // 
            resources.ApplyResources(this.labelMarkers, "labelMarkers");
            this.labelMarkers.Name = "labelMarkers";
            // 
            // checkBoxQAImages
            // 
            resources.ApplyResources(this.checkBoxQAImages, "checkBoxQAImages");
            this.checkBoxQAImages.Name = "checkBoxQAImages";
            this.checkBoxQAImages.UseVisualStyleBackColor = true;
            this.checkBoxQAImages.CheckedChanged += new System.EventHandler(this.checkBoxQAImages_CheckedChanged);
            // 
            // checkBoxQASegmentation
            // 
            resources.ApplyResources(this.checkBoxQASegmentation, "checkBoxQASegmentation");
            this.checkBoxQASegmentation.Name = "checkBoxQASegmentation";
            this.checkBoxQASegmentation.UseVisualStyleBackColor = true;
            this.checkBoxQASegmentation.CheckedChanged += new System.EventHandler(this.checkBoxQASegmentation_CheckedChanged);
            // 
            // checkBoxQATranslation
            // 
            resources.ApplyResources(this.checkBoxQATranslation, "checkBoxQATranslation");
            this.checkBoxQATranslation.Name = "checkBoxQATranslation";
            this.checkBoxQATranslation.UseVisualStyleBackColor = true;
            this.checkBoxQATranslation.CheckedChanged += new System.EventHandler(this.checkBoxQATranslation_CheckedChanged);
            // 
            // labelComment
            // 
            resources.ApplyResources(this.labelComment, "labelComment");
            this.labelComment.Name = "labelComment";
            // 
            // checkBoxQASpelling
            // 
            resources.ApplyResources(this.checkBoxQASpelling, "checkBoxQASpelling");
            this.checkBoxQASpelling.Name = "checkBoxQASpelling";
            this.checkBoxQASpelling.UseVisualStyleBackColor = true;
            this.checkBoxQASpelling.CheckedChanged += new System.EventHandler(this.checkBoxQASpelling_CheckedChanged);
            // 
            // addSequencePartContextMenu
            // 
            this.addSequencePartContextMenu.ImageScalingSize = new System.Drawing.Size(19, 19);
            this.addSequencePartContextMenu.Name = "addContextMenu";
            resources.ApplyResources(this.addSequencePartContextMenu, "addSequencePartContextMenu");
            this.addSequencePartContextMenu.VisibleChanged += new System.EventHandler(this.addSequencePartContextMenu_VisibleChanged);
            // 
            // SongEditorChild
            // 
            resources.ApplyResources(this, "$this");
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.splitContainerStrctureSequence);
            this.Controls.Add(this.tabControlMeta);
            this.Controls.Add(this.pictureBoxPreview);
            this.Controls.Add(this.splitContainer1);
            this.Name = "SongEditorChild";
            this.ShowInTaskbar = false;
            this.Load += new System.EventHandler(this.EditorChild_Load);
            this.Shown += new System.EventHandler(this.EditorChild_Shown);
            this.splitContainer1.Panel1.ResumeLayout(false);
            this.splitContainer1.Panel1.PerformLayout();
            this.splitContainer1.Panel2.ResumeLayout(false);
            this.splitContainer1.Panel2.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer1)).EndInit();
            this.splitContainer1.ResumeLayout(false);
            this.splitContainerStrctureSequence.Panel1.ResumeLayout(false);
            this.splitContainerStrctureSequence.Panel1.PerformLayout();
            this.splitContainerStrctureSequence.Panel2.ResumeLayout(false);
            this.splitContainerStrctureSequence.Panel2.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.splitContainerStrctureSequence)).EndInit();
            this.splitContainerStrctureSequence.ResumeLayout(false);
            this.slideContextMenu.ResumeLayout(false);
            this.partContextMenu.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.pictureBoxPreview.Properties)).EndInit();
            this.tabControlMeta.ResumeLayout(false);
            this.tabPageInformation.ResumeLayout(false);
            this.tabPageInformation.PerformLayout();
            this.tabPageQA.ResumeLayout(false);
            this.tabPageQA.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.ContextMenuStrip addContextMenu;
		private System.Windows.Forms.ContextMenuStrip slideContextMenu;
		private System.Windows.Forms.ToolStripMenuItem aufToolStripMenuItem;
		private System.Windows.Forms.ToolStripMenuItem abToolStripMenuItem;
		private System.Windows.Forms.ToolStripMenuItem löschenToolStripMenuItem;
		private System.Windows.Forms.ToolStripMenuItem teilenToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem löschenToolStripMenuItem1;
		private System.Windows.Forms.ToolStripMenuItem neueFolieToolStripMenuItem;
		private System.Windows.Forms.ContextMenuStrip partContextMenu;
		private System.Windows.Forms.ToolStripMenuItem umbenennenToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem löschenToolStripMenuItem2;
        private DevExpress.XtraEditors.SimpleButton buttonDuplicateSlide;
        private DevExpress.XtraEditors.TextEdit textBoxSongTitle;
        private DevExpress.XtraEditors.SimpleButton buttonAddSlide;
        private System.Windows.Forms.SplitContainer splitContainer1;
        private System.Windows.Forms.Label labelSongText;
        private DevExpress.XtraEditors.MemoEdit textBoxSongText;
        private System.Windows.Forms.Label labelTranslation;
        private DevExpress.XtraEditors.MemoEdit textBoxSongTranslation;
        private DevExpress.XtraEditors.PictureEdit pictureBoxPreview;
        private System.Windows.Forms.TreeView treeViewContents;
        private DevExpress.XtraEditors.SimpleButton buttonAddItem;
        private DevExpress.XtraEditors.SimpleButton buttonMoveUp;
        private DevExpress.XtraEditors.SimpleButton buttonDelItem;
        private DevExpress.XtraEditors.SimpleButton buttonMoveDown;
        private System.Windows.Forms.ToolTip toolTip1;
        private DevExpress.XtraTab.XtraTabControl tabControlMeta;
        private DevExpress.XtraTab.XtraTabPage tabPageInformation;
        private System.Windows.Forms.Label labelLanguage;
        private System.Windows.Forms.Label labelRightsManagement;
        private DevExpress.XtraEditors.TextEdit textBoxSongbooks;
        private DevExpress.XtraEditors.TextEdit textBoxRightsManagement;
        private System.Windows.Forms.Label labelSongbook;
        private DevExpress.XtraEditors.TextEdit textBoxPublisher;
        private DevExpress.XtraEditors.ComboBoxEdit comboBoxLanguage;
        private System.Windows.Forms.Label labelPublisher;
        private System.Windows.Forms.Label labelCopyright;
        private DevExpress.XtraEditors.TextEdit textBoxAuthors;
        private System.Windows.Forms.Label labelCcliIdentifier;
        private System.Windows.Forms.Label labelAuthor;
        private System.Windows.Forms.Label labelThemes;
        private DevExpress.XtraEditors.TextEdit textBoxCopyright;
        private DevExpress.XtraEditors.TextEdit textBoxCCLISongID;
        private System.Windows.Forms.CheckedListBox checkedListBoxThemes;
        private DevExpress.XtraTab.XtraTabPage tabPageQA;
        private DevExpress.XtraEditors.MemoEdit textBoxComment;
        private System.Windows.Forms.Label labelMarkers;
        private System.Windows.Forms.CheckBox checkBoxQAImages;
        private System.Windows.Forms.CheckBox checkBoxQASegmentation;
        private System.Windows.Forms.CheckBox checkBoxQATranslation;
        private System.Windows.Forms.Label labelComment;
        private System.Windows.Forms.CheckBox checkBoxQASpelling;
        private System.Windows.Forms.Label labelTitle;
        private System.Windows.Forms.Label labelStructure;
        private System.Windows.Forms.SplitContainer splitContainerStrctureSequence;
        private System.Windows.Forms.Label labelSequence;
        private DevExpress.XtraEditors.ListBoxControl listBoxSequence;
        private DevExpress.XtraEditors.SimpleButton buttonSequencePartRemove;
        private DevExpress.XtraEditors.SimpleButton buttonSequencePartDown;
        private DevExpress.XtraEditors.SimpleButton buttonSequencePartUp;
        private DevExpress.XtraEditors.SimpleButton buttonSequencePartAdd;
        private System.Windows.Forms.ContextMenuStrip addSequencePartContextMenu;
    }
}
