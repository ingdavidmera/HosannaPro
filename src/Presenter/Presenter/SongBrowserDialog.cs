using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using Presentador.Controls;
using Presentador.Manager;
using Presentador.Model.Song;
using Presentador.Properties;

namespace Presentador
{
    public partial class SongBrowserDialog : DevExpress.XtraEditors.XtraForm
    {
        public enum SongBrowseDialogAction
        {
            None,
            LoadInSetList,
            OpenInEditor
        }

        /// <summary>
        /// List of tags (categories)
        /// </summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public StringCollection Tags { get; set; }

        /// <summary>
        /// List of songs to be opened in the editor
        /// </summary>
        public List<string> SelectedItems { get; private set; }

        public SongBrowseDialogAction SelectedAction { get; private set; }

        private readonly SongManager _songManager;
        private readonly GridView _results;

        public SongBrowserDialog(SongManager songManager)
        {
            _songManager = songManager;
            SelectedItems = new List<string>();
            InitializeComponent();
            _results = WorkspaceStyle.CreateReadOnlyGrid(listViewItems, multiSelect: true);
            _results.Columns.AddVisible(nameof(SearchResult.Title), "Canción");
            textBoxSearch.Properties.NullValuePrompt = "Buscar canciones";
            Padding = new Padding(10);
            MinimumSize = SizeFromClientSize(new System.Drawing.Size(620, 390));
            WorkspaceStyle.AddDialogActions(this, buttonCancel, buttonUseInEditor, buttonUseInSetlist);
            CancelButton = buttonCancel;
            groupBox1.Dock = DockStyle.Left;
            groupBox1.Width = 285;
            label1.Dock = DockStyle.Top;
            label1.AutoSize = true;
            textBoxSearch.Dock = DockStyle.Top;
            var conditions = WorkspaceStyle.CreateCommandBar("songSearchFilters", DockStyle.Top);
            foreach (var check in new[] { checkBoxHasImages, checkBoxHasNoTranslation, checkBoxHasComments,
                checkBoxQASpelling, checkBoxQATranslation, checkBoxQAImages, checkBoxQASegmentation })
            {
                check.AutoSize = true;
                conditions.Controls.Add(check);
            }
            var search = WorkspaceStyle.CreateCommandBar("songSearchActions", DockStyle.Bottom);
            WorkspaceStyle.SizeCommandButton(buttonSearch);
            WorkspaceStyle.SizeCommandButton(buttonReset);
            search.Controls.AddRange([buttonSearch, buttonReset]);
            checkedListBoxTags.Dock = DockStyle.Fill;
            groupBox1.Controls.Add(conditions);
            groupBox1.Controls.Add(search);
            textBoxSearch.SendToBack();
            label1.SendToBack();
            checkedListBoxTags.BringToFront();

            var results = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 0, 0, 0) };
            listViewItems.Dock = DockStyle.Fill;
            labelResults.Dock = DockStyle.Top;
            labelResults.AutoSize = true;
            results.Controls.Add(listViewItems);
            results.Controls.Add(labelResults);
            Controls.Add(results);
            results.BringToFront();
        }

        private void SongDialog_Load(object sender, EventArgs e)
        {
            checkedListBoxTags.Items.Clear();
            foreach (String str in Tags)
            {
                checkedListBoxTags.Items.Add(str);
            }
            FillList();
            textBoxSearch.Focus();
        }

        private void buttonCancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
        }

        private void buttonUseInEditor_Click(object sender, EventArgs e)
        {
            if (CollectSelectedItems())
            {
                SelectedAction = SongBrowseDialogAction.OpenInEditor;
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        private void buttonUseInSetlist_Click(object sender, EventArgs e)
        {
            if (CollectSelectedItems())
            {
                SelectedAction = SongBrowseDialogAction.LoadInSetList;
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        private bool CollectSelectedItems()
        {
            var selected = _results.GetSelectedRows().Select(_results.GetRow).OfType<SearchResult>().ToArray();
            if (selected.Length > 0)
            {
                SelectedItems = selected.Select(song => song.Filename).ToList();
                return true;
            }
            XtraMessageBox.Show(this, StringResources.NoSongsSelected, StringResources.SongBrowser);
            return false;
        }

        private void buttonSearch_Click(object sender, EventArgs e)
        {
            FillList();
        }

        private void FillList()
        {
            var results = new List<SearchResult>();
            string searchText = textBoxSearch.Text.Trim().ToLower();
            foreach (KeyValuePair<string, SongItem> kvp in _songManager.SongList)
            {
                Song sng = kvp.Value.Song;
                bool use = !(searchText != String.Empty && !kvp.Value.SearchText.Contains(searchText));

                if (checkBoxHasImages.Checked && sng.GetNumberOfBackgroundImages() > 0)
                    use = false;

                if (checkBoxHasComments.Checked && sng.Comment == string.Empty)
                    use = false;

                if (checkBoxQAImages.Checked && !sng.QualityIssues.Contains(SongQualityAssuranceIndicator.Images))
                    use = false;
                if (checkBoxQASegmentation.Checked && !sng.QualityIssues.Contains(SongQualityAssuranceIndicator.Segmentation))
                    use = false;
                if (checkBoxQASpelling.Checked && !sng.QualityIssues.Contains(SongQualityAssuranceIndicator.Spelling))
                    use = false;
                if (checkBoxQATranslation.Checked && !sng.QualityIssues.Contains(SongQualityAssuranceIndicator.Translation))
                    use = false;

                foreach (int i in checkedListBoxTags.CheckedIndices)
                {
                    if (!sng.Themes.Contains(checkedListBoxTags.Items[i].ToString()))
                        use = false;
                }

                if (use)
                    results.Add(new SearchResult(sng.Title, kvp.Value.Filename));
            }
            listViewItems.DataSource = results;
            _results.ClearSelection();
            labelResults.Text = results.Count + @" " + StringResources.Matches;
            textBoxSearch.Focus();
        }

        private void buttonReset_Click(object sender, EventArgs e)
        {
            textBoxSearch.Text = String.Empty;
            checkBoxHasImages.Checked = false;
            checkBoxHasNoTranslation.Checked = false;
            checkBoxHasComments.Checked = false;
            checkBoxQAImages.Checked = false;
            checkBoxQASegmentation.Checked = false;
            checkBoxQASpelling.Checked = false;
            checkBoxQATranslation.Checked = false;
            for (int i = 0; i < checkedListBoxTags.Items.Count; i++)
            {
                checkedListBoxTags.SetItemCheckState(i, CheckState.Unchecked);
            }
            FillList();
            textBoxSearch.Focus();
        }

        private void SongDialog_Shown(object sender, EventArgs e)
        {
            textBoxSearch.Focus();
        }

        private void textBoxSearch_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
                buttonSearch_Click(sender, e);
        }

        private sealed record SearchResult(string Title, string Filename);
    }
}
