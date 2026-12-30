using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed class InheritanceOverview : Form
    {
        sealed class Line
        {
            internal string Key, Variable, Note;
            internal string[] Values;
            internal bool Chosen, Changed, Blocked;
            internal bool Legacy { get { return WorldEntry.LegacyNames.Contains(Key); } }
        }

        readonly List<Line> lines = new List<Line>();
        readonly DataGridView table = BagLayout.Grid("繼承總覽",
            new[] { "項目與代號", "一代來源", "二代已存", "二代草稿", "勾選帶入後", "處理方式" },
            new[] { 24, 16, 11, 11, 13, 21 });
        readonly TextBox search = new TextBox { Name = "OverviewSearch", AccessibleName = "搜尋項目、代號或變數", Dock = DockStyle.Fill };
        readonly ComboBox scope = new ComboBox { Name = "OverviewScope", AccessibleName = "篩選範圍",
            Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        readonly Label count = ReferenceUi.Caption("");
        readonly TextBox detail = new TextBox { Name = "OverviewDetail", ReadOnly = true, Multiline = true,
            Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical, BackColor = ReferenceUi.Paper, ForeColor = ReferenceUi.Ink };
        readonly Button open = ReferenceUi.Button("返回核對", "OverviewOpen", true);
        internal string OpenKey { get; private set; }
        bool cancelled;

        readonly UiLanguage ui;
        internal InheritanceOverview(string source, string target, Font font,UiLanguage language=null)
        {
            ui=language ?? new UiLanguage();
            Name = "InheritanceOverview";
            Text = ui.Text("跨代繼承總覽");
            Font = font;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;
            ForeColor = ReferenceUi.Ink;
            ClientSize = new Size(1040, 678);
            MinimumSize = new Size(864, 508);
            Padding = new Padding(12);
            var body = ReferenceUi.Table();
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            Controls.Add(body);
            AddRow(body, Slot(ui.Text("一代"), source), 27);
            AddRow(body, Slot(ui.Text("二代"), target), 27);
            var tools = ReferenceUi.Table(4);
            foreach (int width in new[]{ 146, 131, 0, 226 })
                tools.ColumnStyles.Add(width == 0 ? new ColumnStyle(SizeType.Percent,100) : new ColumnStyle(SizeType.Absolute,width));
            scope.Items.AddRange(new[]{ui.Text("全部項目"),ui.Text("原版欄位"),ui.Text("已勾選"),ui.Text("將變更"),ui.Text("無法帶入的欄位"),ui.Text("崔斯特"),ui.Text("物品條件"),ui.Text("龍矛物品")});
            scope.SelectedIndex = 0;
            tools.Controls.Add(scope,0,0);
            tools.Controls.Add(ReferenceUi.Caption(ui.Text("名稱、代號或變數")),1,0);
            tools.Controls.Add(search,2,0);
            count.TextAlign = ContentAlignment.MiddleRight;
            tools.Controls.Add(count,3,0);
            AddRow(body,tools,34);
            table.Name = "OverviewRows";
            table.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            table.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            table.ColumnHeadersHeight = 30;
            AddRow(body,table,0);
            AddRow(body,detail,91);
            var footer = ReferenceUi.Table(3);
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,165));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,92));
            footer.Controls.Add(ReferenceUi.Caption(ui.Text("唯讀預覽　只帶入勾選的原版欄位。物品列的二代數字是標記。")),0,0);
            footer.Controls.Add(open,1,0);
            var close = ReferenceUi.Button(ui.Text("關閉"),"OverviewClose");
            close.DialogResult = DialogResult.Cancel;
            close.Click += delegate { CancelOverview(); };
            FormClosing += delegate { if (DialogResult != DialogResult.OK) CancelOverview(); };
            CancelButton = close;
            footer.Controls.Add(close,2,0);
            AddRow(body,footer,34);
            ui.BindCaptions(this);
            table.SelectionChanged += delegate { Describe(); };
            scope.SelectedIndexChanged += delegate { RefreshRows(); };
            search.TextChanged += delegate { RefreshRows(); };
            Shown += delegate { RefreshRows(); search.Focus(); };
            open.Click += delegate {
                if (cancelled) { CancelOverview(); return; }
                if (table.CurrentRow == null) return;
                OpenKey = (string)table.CurrentRow.Tag;
                DialogResult = DialogResult.OK;
            };
        }

        internal void CancelOverview()
        {
            cancelled = true;
            OpenKey = null;
            DialogResult = DialogResult.Cancel;
        }

        Control Slot(string title, string path)
        {
            return new TextBox { Text = title + "　" + path, AccessibleName = title + ui.Text("存檔"), ReadOnly = true,
                Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, BackColor = Color.White, ForeColor = ReferenceUi.Muted };
        }

        static void AddRow(TableLayoutPanel body, Control control, int height)
        {
            int row = body.RowStyles.Count;
            body.RowStyles.Add(height == 0 ? new RowStyle(SizeType.Percent,100) : new RowStyle(SizeType.Absolute,height));
            body.Controls.Add(control,0,row);
        }

        internal string Add(string key, string label, string source, SaveData target, string variable,
            string projected, string status, string note, bool chosen = false, bool changed = false, bool blocked = false)
        {
            var record = target == null ? null : target.Globals.Find(variable);
            string saved = target == null ? ImportItemsDialog.SecondUnavailable : ImportItemsDialog.Saved(record);
            string draft = target == null ? ImportItemsDialog.SecondUnavailable : InheritanceView.ValueText(record);
            var line = new Line { Key = key, Variable = variable, Chosen = chosen, Changed = changed, Blocked = blocked,
                Values = new[] { ui.Text(label) + Environment.NewLine + key, source, ui.Text(saved), ui.Text(draft), ui.Text(projected ?? draft), status },
                Note = ui.Text(label) + "　" + variable + "　·　" + status + Environment.NewLine + note };
            if (record != null && record.ReadOnlyReason != null) line.Note += "　" + ui.Message(record.ReadOnlyReason);
            lines.Add(line);
            return ui.Text(projected ?? draft);
        }

        bool Matches(Line line)
        {
            switch (scope.SelectedIndex)
            {
                case 1: return line.Legacy;
                case 2: return line.Chosen;
                case 3: return line.Changed;
                case 4: return line.Blocked;
                case 5: return line.Variable == "BG1DRIZZTITEM" || line.Key == InheritanceView.DrizztDeath;
                case 6: return line.Key != line.Variable;
                case 7: return line.Variable.StartsWith("BD_SOD_IMPORT_",StringComparison.Ordinal);
                default: return true;
            }
        }

        void RefreshRows()
        {
            string query = search.Text.Trim();
            table.Rows.Clear();
            foreach (var line in lines.Where(Matches))
            {
                if ((line.Values[0] + " " + line.Variable).IndexOf(query,StringComparison.OrdinalIgnoreCase) < 0) continue;
                var row = table.Rows[table.Rows.Add(line.Values)];
                row.Tag = line.Key;
                if (line.Changed) row.DefaultCellStyle.BackColor = Color.FromArgb(222,243,230);
                if (line.Blocked) row.DefaultCellStyle.ForeColor = ReferenceUi.Muted;
            }
            count.Text = table.RowCount + " / " + lines.Count + ui.Text(" 項　整批將變更 ") + lines.Count(l => l.Changed) + ui.Text(" 欄");
            Describe();
        }

        void Describe()
        {
            string key = table.CurrentRow == null ? null : table.CurrentRow.Tag as string;
            var line = lines.FirstOrDefault(l => l.Key == key);
            open.Enabled = line != null;
            open.Text = line == null || line.Legacy ? ui.Text("返回核對") :
                key == InheritanceView.DrizztDeath ? ui.Text("查看崔斯特紀錄…") : ui.Text("查看物品條件…");
            open.AccessibleName = open.Text;
            detail.Text = line == null ? ui.Text("沒有符合的項目。請清除搜尋文字或切換篩選範圍。") : line.Note;
        }
    }
}
