/*
 *   HosannaPro
 *   The open source lyrics and image projection software for churches
 *
 *   This program is free software; you can redistribute it and/or
 *   modify it under the terms of the GNU General Public License
 *   as published by the Free Software Foundation; either version 2
 *   of the License, or (at your option) any later version.
 *
 *   This program is distributed in the hope that it will be useful,
 *   but WITHOUT ANY WARRANTY; without even the implied warranty of
 *   MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 *   GNU General Public License for more details.
 *
 *   You should have received a copy of the GNU General Public License
 *   along with this program; if not, write to the Free Software
 *   Foundation, Inc., 51 Franklin Street, Fifth Floor, Boston, MA  02110-1301, USA.
 *
 */

using System;
using System.ComponentModel;
using System.IO;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using Presentador.Controls;
using Presentador.Manager;
using Presentador.Model.Song;
using Presentador.Properties;

namespace Presentador.Forms
{
    public partial class ImageDialog : DevExpress.XtraEditors.XtraForm
    {
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IBackground Background { get; set; }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool UseForAll
        {
            get
            {
                return checkBoxForAll.Checked;
            }
            set
            {
                checkBoxForAll.Checked = value;
            }
        }

        private readonly ImageManager _imgManager;

        public ImageDialog(ImageManager imgManager)
        {
            _imgManager = imgManager;
            InitializeComponent();
            WorkspaceStyle.StyleTabs(tabControlBackgroundType);
            WorkspaceStyle.StyleTabPage(tabPage1, WorkspaceIcon.Image);
            WorkspaceStyle.StyleTabPage(tabPage2, WorkspaceIcon.ColorFilter);
            Padding = new Padding(10);
            tabControlBackgroundType.Dock = DockStyle.Fill;
            treeViewDirs.Dock = DockStyle.Left;
            treeViewDirs.Width = 170;
            listViewImages.Dock = DockStyle.Fill;
            listViewImages.BringToFront();
            pictureBoxColor.Dock = DockStyle.Fill;
            buttonSelectColor.Dock = DockStyle.Bottom;
            WorkspaceStyle.SizeCommandButton(buttonSelectColor);
            checkBoxForAll.Dock = DockStyle.Bottom;
            checkBoxForAll.AutoSize = true;
            checkBoxForAll.SendToBack();
            WorkspaceStyle.AddDialogActions(this, buttonCancel, buttonOK);
            AcceptButton = buttonOK;
            CancelButton = buttonCancel;
        }

        private void buttonOK_Click(object sender, EventArgs e)
        {
            if (tabControlBackgroundType.SelectedTabPageIndex == 0)
            {
                if (listViewImages.SelectedItems.Count > 0)
                {
                    string image = (string)listViewImages.SelectedItems[0].Tag;
                    if (!string.IsNullOrEmpty(image))
                    {
                        Background = new ImageBackground(image);
                        DialogResult = DialogResult.OK;
                    }
                }
                else
                {
                    XtraMessageBox.Show(this, "Selecciona una imagen.", "Selector de fondos", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                }
            }
            else if (tabControlBackgroundType.SelectedTabPageIndex == 1)
            {
                Background = new ColorBackground(pictureBoxColor.Color);
                DialogResult = DialogResult.OK;
            }
        }

        private void buttonCancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
        }

        private void ImageDialog_Load(object sender, EventArgs e)
        {
            Application.DoEvents();
            ImageTreeViewInit();

            if (Background != null && Background.GetType() == typeof(ImageBackground))
            {
                tabControlBackgroundType.SelectedTabPageIndex = 0;
            }
            else if (Background != null && Background.GetType() == typeof(ColorBackground))
            {
                pictureBoxColor.Color = ((ColorBackground)Background).Color;
                tabControlBackgroundType.SelectedTabPageIndex = 1;
            }
        }

        public void ImageTreeViewInit()
        {
            string rootDir = Settings.Default.DataDirectory + Path.DirectorySeparatorChar + Settings.Default.ImageDir;

            Application.DoEvents();
            treeViewDirs.Nodes.Clear();
            TreeNode rootTreeNode = new TreeNode("Bilder")
            {
                Tag = "."
            };
            treeViewDirs.Nodes.Add(rootTreeNode);
            PopulateTreeView(rootDir, treeViewDirs.Nodes[0]);
            if (treeViewDirs.SelectedNode == null)
            {
                treeViewDirs.SelectedNode = rootTreeNode;
            }
            treeViewDirs.Nodes[0].Expand();
            listViewImages.Focus();
        }

        public void PopulateTreeView(string directoryValue, TreeNode parentNode)
        {
            try
            {
                if (Directory.Exists(directoryValue))
                {
                    string[] directoryArray =
                    Directory.GetDirectories(directoryValue);

                    if (directoryArray.Length != 0)
                    {
                        int subLen = (Settings.Default.DataDirectory + Path.DirectorySeparatorChar + Settings.Default.ImageDir + Path.DirectorySeparatorChar).Length;
                        foreach (string directory in directoryArray)
                        {
                            string dName = Path.GetFileName(directory);
                            if (dName != null && dName.Substring(0, 1) != "[" && dName.Substring(0, 1) != ".")
                            {
                                TreeNode myNode = new TreeNode(dName)
                                {
                                    Tag = directory.Substring(subLen)
                                };
                                parentNode.Nodes.Add(myNode);

                                if (Background != null && Background.GetType() == typeof(ImageBackground))
                                {
                                    String imagePath = ((ImageBackground)Background).ImagePath;
                                    if (imagePath != string.Empty && directory.Substring(subLen) == Path.GetDirectoryName(imagePath))
                                    {
                                        treeViewDirs.SelectedNode = myNode;
                                    }
                                }

                                PopulateTreeView(directory, myNode);
                            }
                        }
                    }
                }
            }
            catch (UnauthorizedAccessException)
            {
            } // end catch
        }

        private void treeViewDirs_AfterSelect(object sender, TreeViewEventArgs e)
        {
            listViewImages.Items.Clear();
            buttonOK.Enabled = false;
            if (listViewImages.LargeImageList != null)
            {
                listViewImages.LargeImageList.Dispose();
            }

            string relativeDir = (string)treeViewDirs.SelectedNode.Tag;
            string absoluteDir = Settings.Default.DataDirectory + Path.DirectorySeparatorChar + Settings.Default.ImageDir + Path.DirectorySeparatorChar + relativeDir;

            if (Directory.Exists(absoluteDir))
            {
                ImageList imList = new ImageList
                {
                    ImageSize = Settings.Default.ThumbSize,
                    ColorDepth = ColorDepth.Depth32Bit
                };

                var imagePaths = ImageManager.GetImageFiles(absoluteDir, SearchOption.TopDirectoryOnly);
                int i = 0;
                foreach (string file in imagePaths)
                {
                    string relativePath = relativeDir + Path.DirectorySeparatorChar + Path.GetFileName(file);
                    Application.DoEvents();
                    ListViewItem lvi = new ListViewItem(Path.GetFileNameWithoutExtension(file))
                    {
                        Tag = relativePath,
                        ImageIndex = i
                    };
                    listViewImages.Items.Add(lvi);
                    imList.Images.Add(_imgManager.GetThumbFromRelPath(relativePath));
                    if (Background != null && Background.GetType() == typeof(ImageBackground) && relativePath == ((ImageBackground)Background).ImagePath)
                    {
                        listViewImages.Items[i].Selected = true;
                    }
                    i++;
                }
                listViewImages.LargeImageList = imList;
            }
        }

        private void listViewImages_ItemSelectionChanged(object sender, ListViewItemSelectionChangedEventArgs e)
        {
            buttonOK.Enabled = listViewImages.SelectedItems.Count > 0;
        }

        private void listViewImages_DoubleClick(object sender, EventArgs e)
        {
            if (listViewImages.SelectedItems.Count > 0)
                buttonOK_Click(sender, e);
        }

        private void buttonSelectColor_Click(object sender, EventArgs e)
        {
            pictureBoxColor.ShowPopup();
        }

        private void tabControlBackgroundType_SelectedIndexChanged(object sender, DevExpress.XtraTab.TabPageChangedEventArgs e)
        {
            if (tabControlBackgroundType.SelectedTabPageIndex == 1)
            {
                buttonOK.Enabled = true;
            }
        }
    }
}
