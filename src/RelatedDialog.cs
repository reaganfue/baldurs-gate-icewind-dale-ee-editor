using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed class RelatedDialog : Form
    {
        internal string SelectedName { get; private set; }

        internal RelatedDialog(Font font,StoryRule rule,StoryRule[] rules,GlobalVariables variables,GlobalVariables comparison)
        {
            Text = "相關紀錄　｜　" + rule.Title;
            StartPosition = FormStartPosition.CenterParent;
            Font = font;
            MinimizeBox = false;
            ClientSize = new Size(770,355);
            MinimumSize = new Size(620,270);
            Padding = new Padding(12);
            var body = ReferenceUi.Table();
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute,36));
            body.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute,43));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute,38));
            body.Controls.Add(ReferenceUi.Caption("這些紀錄可供交叉核對。開啟另一個條件不會更改任何數值。"),0,0);
            var table = BagLayout.Grid("相關紀錄",new[] { "條件", "變數代碼", "原值", "草稿", "對照", "目前說明" },
                new[] { 24,30,11,11,11,24 });
            table.Columns[4].Visible = comparison != null;
            table.Name = "RelatedList";
            table.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            table.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.DisplayedCellsExceptHeaders;
            foreach (string name in StoryCatalog.RelatedKeys(rule).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var related = rules.FirstOrDefault(r => String.Equals(r.Key,name,StringComparison.OrdinalIgnoreCase));
                var row = variables.Find(name);
                var entry = new WorldEntry(name,row,comparison == null ? null : comparison.Find(name),true,null);
                string description = row != null && row.ReadOnlyReason != null ? row.ReadOnlyReason :
                    row == null || !row.Value.HasValue ? entry.ValueText : related == null ? "查閱原始變數" : related.Describe(row.Value);
                if (comparison != null && !entry.Comparable) description = "無法可靠比較。" + description;
                int i = table.Rows.Add(related == null ? entry.Caption : related.Title,name,entry.OriginalText,entry.ValueText,
                    entry.ComparisonText,description);
                if (comparison != null && entry.Differs) table[4,i].Style.BackColor = Color.LightCyan;
                if (entry.Changed) table[3,i].Style.BackColor = ReferenceUi.Gold;
            }
            body.Controls.Add(table,0,1);
            body.Controls.Add(ReferenceUi.Caption("相關欄位不一定是必要條件。隊伍成員、場景、時間及其他前置事件仍可能影響結果。"),0,2);
            var buttons = ReferenceUi.Table(2);
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,120));
            var open = ReferenceUi.Button("前往選定紀錄","OpenRelated",true);
            var close = ReferenceUi.Button("關閉","CloseRelated");
            close.DialogResult = DialogResult.Cancel;
            CancelButton = close;
            AcceptButton = open;
            open.Click += delegate {
                if (table.CurrentRow == null) return;
                SelectedName = (string)table.CurrentRow.Cells[1].Value;
                DialogResult = DialogResult.OK;
            };
            table.CellDoubleClick += delegate(object sender,DataGridViewCellEventArgs e) {
                if (e.RowIndex >= 0) open.PerformClick();
            };
            buttons.Controls.Add(open,0,0);
            buttons.Controls.Add(close,1,0);
            body.Controls.Add(buttons,0,3);
            Controls.Add(body);
        }
    }
}
