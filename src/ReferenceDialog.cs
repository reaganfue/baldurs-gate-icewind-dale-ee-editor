using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed class ReferenceDialog : Form
    {
        readonly ComboBox kind = BagLayout.Choices("引用種類");
        readonly TextBox search = new TextBox { Name = "ReferenceSearch", Dock = DockStyle.Fill, AccessibleName = "查詢來源或指令" };
        readonly Label count = ReferenceUi.Caption("");
        readonly DataGridView list = BagLayout.Grid("引用明細",new[] { "行為", "來源", "腳本條件或動作", "數值參數" },
            new[] { 10,21,56,13 });
        readonly WorldReference[] entries;

        internal ReferenceDialog(Font font,WorldReferences index,string name, GlobalVariable variable)
        {
            Font = font;
            Name = "ReferenceDialog";
            Text = "腳本與對話引用　" + name;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            Padding = new Padding(12);
            ClientSize = new Size(820,460);
            MinimumSize = new Size(660,380);
            string value = variable == null ? "未記錄" : variable.ReadOnlyReason != null ? "無法判讀" :
                !variable.Value.HasValue ? "待刪除" : WorldEntry.Format(variable.Value);
            entries = index.Details(name).OrderBy(row=>row.Source,StringComparer.OrdinalIgnoreCase)
                .ThenBy(row=>row.Kind).ThenBy(row=>row.Value).ThenBy(row=>row.Expression).ToArray();

            var layout = ReferenceUi.Table();
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach (int h in new[] { 32,39,0,68,37 })
                layout.RowStyles.Add(h == 0 ? new RowStyle(SizeType.Percent,100) : new RowStyle(SizeType.Absolute,h));
            var heading = ReferenceUi.Caption("  " + name + "    ｜    草稿 " + value);
            heading.AutoEllipsis = true;
            heading.BackColor = ReferenceUi.Plum;
            heading.ForeColor = Color.White;
            layout.Controls.Add(heading,0,0);
            kind.Name = "ReferenceKind";
            kind.Items.AddRange(new[] { "所有行為", "判斷", "寫入", "增減", "計時", "其他" });
            kind.SelectedIndex = 0;
            var bar = ReferenceUi.Table(3);
            bar.Padding = new Padding(0,4,0,0);
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,143));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,92));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            bar.Controls.Add(kind,0,0);
            bar.Controls.Add(ReferenceUi.Caption("來源或指令"),1,0);
            bar.Controls.Add(search,2,0);
            layout.Controls.Add(bar,0,1);
            list.Name = "ReferenceList";
            list.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            list.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.DisplayedCellsExceptHeaders;
            layout.Controls.Add(list,0,2);
            var limits = new TextBox { ReadOnly = true, Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill,
                BackColor = ReferenceUi.Paper, ForeColor = ReferenceUi.Muted, BorderStyle = BorderStyle.None,
                Text = "每列為單一指令，其他前置條件仍可能阻止事件觸發。增減量與計時參數不能直接當成劇情階段。\r\n" +
                    index.Warning };
            layout.Controls.Add(limits,0,3);
            var footer = ReferenceUi.Table(2);
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,110));
            var close = ReferenceUi.Button("關閉","CloseReferences");
            close.DialogResult = DialogResult.Cancel;
            CancelButton = close;
            footer.Controls.Add(count,0,0);
            footer.Controls.Add(close,1,0);
            layout.Controls.Add(footer,0,4);
            Controls.Add(layout);
            search.TextChanged += delegate { Filter(); };
            kind.SelectedIndexChanged += delegate { Filter(); };
            Filter();
        }

        void Filter()
        {
            string query = search.Text.Trim();
            list.Rows.Clear();
            foreach (var row in entries)
            {
                if (kind.SelectedIndex > 0 && (string)kind.SelectedItem != row.Kind) continue;
                if (row.Source.IndexOf(query,StringComparison.OrdinalIgnoreCase) < 0 &&
                    row.Expression.IndexOf(query,StringComparison.OrdinalIgnoreCase) < 0) continue;
                list.Rows.Add(row.Kind,row.Source,row.Expression,
                    row.Value.HasValue ? row.Value.Value.ToString(CultureInfo.InvariantCulture) : "—");
            }
            count.Text = entries.Length == 0 ? "未找到可辨認的引用，仍可能由遊戲引擎或其他腳本處理。" :
                "顯示 " + list.RowCount + " / " + entries.Length + " 條引用　相同來源的重複指令已合併";
        }
    }
}
