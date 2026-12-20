using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed class EffectReferencePicker : Form
    {
        private readonly TextBox search = new TextBox { Dock = DockStyle.Fill };
        private readonly ListView results = new ListView { Dock = DockStyle.Fill, View = View.Details,
            FullRowSelect = true, HideSelection = false, MultiSelect = false };
        private readonly Label status = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        private readonly Button use = new Button { Text = "選用", Dock = DockStyle.Fill };
        private readonly Timer filterDelay = new Timer { Interval = 180 };
        private readonly Func<string, IEnumerable<KeyValuePair<string,string>>> find;
        private readonly string guidance;
        private readonly bool english;
        internal string SelectedCode { get; private set; }

        internal EffectReferencePicker(Font font, string title, string initial, string guidance,
            Func<string, IEnumerable<KeyValuePair<string,string>>> find, UiLanguage language = null)
        {
            english = language != null && language.English;
            if (english) use.Text = "Use";
            this.find = find;
            this.guidance = guidance;
            Text = title;
            Font = font;
            BackColor = Color.White;
            ClientSize = new Size(625, 405);
            MinimumSize = new Size(490, 315);
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = MaximizeBox = MinimizeBox = false;

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 3, RowCount = 4 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 85));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 85));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 27));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            var caption = new Label { Text = guidance, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
            search.AccessibleName = guidance;
            search.Text = initial ?? "";
            results.AccessibleName = english ? "Search results" : "搜尋結果";
            results.Columns.Add(english ? "Name or text" : "名稱或文字", 460);
            results.Columns.Add(english ? "ID" : "代碼", 100);
            layout.Controls.Add(caption, 0, 0);
            layout.SetColumnSpan(caption, 3);
            layout.Controls.Add(search, 0, 1);
            layout.SetColumnSpan(search, 3);
            layout.Controls.Add(results, 0, 2);
            layout.SetColumnSpan(results, 3);
            layout.Controls.Add(status, 0, 3);
            layout.Controls.Add(use, 1, 3);
            var cancel = new Button { Text = english ? "Cancel" : "取消", DialogResult = DialogResult.Cancel, Dock = DockStyle.Fill };
            layout.Controls.Add(cancel, 2, 3);
            Controls.Add(layout);
            AcceptButton = use;
            CancelButton = cancel;
            use.Click += delegate { AcceptSelection(); };
            results.DoubleClick += delegate { AcceptSelection(); };
            results.SelectedIndexChanged += delegate { use.Enabled = results.SelectedItems.Count != 0; };
            search.TextChanged += delegate { use.Enabled = false; filterDelay.Stop(); filterDelay.Start(); };
            search.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode != Keys.Down || results.Items.Count == 0) return;
                if (results.SelectedItems.Count == 0) results.Items[0].Selected = true;
                results.Focus();
                e.Handled = true;
            };
            filterDelay.Tick += delegate { filterDelay.Stop(); RefreshResults(); };
            Disposed += delegate { filterDelay.Dispose(); };
            Shown += delegate { search.Focus(); search.SelectAll(); };
            RefreshResults();
        }

        private void RefreshResults()
        {
            string query = search.Text.Trim();
            var rows = find(query).Take(151).ToArray();
            results.BeginUpdate();
            try
            {
                results.Items.Clear();
                foreach (var row in rows.Take(150))
                {
                    string label = String.Join(" ", row.Value.Split(new[] { '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries));
                    results.Items.Add(new ListViewItem(new[] { label, row.Key }) { Tag = row.Key });
                }
                if (results.Items.Count == 1) results.Items[0].Selected = true;
            }
            finally { results.EndUpdate(); }
            status.Text = rows.Length > 150
                ? (english ? "Showing the first 150 matches. Narrow your search." : "顯示前 150 筆，可縮小搜尋範圍")
                : rows.Length == 0 && query.Length == 0 ? guidance
                : english ? "Matches: " + rows.Length : "符合結果 " + rows.Length + " 筆";
            use.Enabled = results.SelectedItems.Count != 0;
        }

        private void AcceptSelection()
        {
            if (filterDelay.Enabled || results.SelectedItems.Count != 1) return;
            SelectedCode = (string)results.SelectedItems[0].Tag;
            DialogResult = DialogResult.OK;
        }
    }
}
