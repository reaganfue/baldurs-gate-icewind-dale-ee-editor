using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed class DrizztDialog : Form
    {
        private const string SecondUnavailable = "未選二代目標";
        private const string Inapplicable = "—";

        internal DrizztDialog(SaveData first, string firstSlot, string firstUnavailable, SaveData second,
            string secondSlot, Font font)
        {
            Name = "DrizztDetails";
            Text = "崔斯特的跨代紀錄";
            StartPosition = FormStartPosition.CenterParent;
            Font = font;
            BackColor = Color.White;
            ForeColor = ReferenceUi.Ink;
            ClientSize = new Size(880, 505);
            MinimumSize = new Size(740, 420);
            Padding = new Padding(12);

            var layout = ReferenceUi.Table(2);
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bool firstUnreadable = false, secondUnreadable = false;
            var firstItems = first == null ? null : InheritanceView.HeldItems(first, out firstUnreadable);
            var secondItems = second == null ? null : InheritanceView.HeldItems(second, out secondUnreadable);
            var reunion = second == null ? null : second.Globals.Find(InheritanceView.Drizzt);
            var equipment = ImportItem.Rules.Where(item =>
                String.Equals(item.Variable, InheritanceView.Drizzt, StringComparison.OrdinalIgnoreCase)).ToArray();
            var warn = reunion != null && reunion.ReadOnlyReason == null && reunion.Value == 0 &&
                equipment.Any(item => secondItems.Contains(item.Code));

            AddSlot(layout, 0, "一代來源", "DrizztFirstSlot", firstSlot);
            AddSlot(layout, 1, "二代目標", "DrizztSecondSlot", secondSlot);

            var table = BagLayout.Grid("崔斯特的跨代紀錄",
                new[] { "紀錄", "代碼", "一代", "二代" }, new[] { 23, 24, 25, 28 });
            table.Name = "DrizztDetailsList";
            table.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            table.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            AddWide(layout, table, 2);

            AddEncounter(table, first, firstUnavailable, "協助對抗豺狼人", "HELPDRIZZT");
            AddEncounter(table, first, firstUnavailable, "豺狼人遭遇交戰", "DRIZZTFIGHT");
            AddEncounter(table, first, firstUnavailable, "豺狼人計數", "DRIZZTGNOLLS");
            table.Rows.Add("崔斯特死亡計數", InheritanceView.DrizztDeath,
                first == null ? firstUnavailable : Variable(first.Globals.Find(InheritanceView.DrizztDeath), Count),
                second == null ? SecondUnavailable : Variable(second.Globals.Find(InheritanceView.DrizztDeath), Count));
            foreach (var item in equipment)
                table.Rows.Add(item.Name, item.Code,
                    Holding(firstItems, firstUnreadable, firstUnavailable, item.Code),
                    Holding(secondItems, secondUnreadable, SecondUnavailable, item.Code));
            table.Rows.Add("二代重逢條件", InheritanceView.Drizzt.ToUpperInvariant(), Inapplicable,
                second == null ? SecondUnavailable : Variable(reunion, Reunion));
            table.Rows[table.Rows.Count - 1].Cells[0].ToolTipText =
                "重逢對話檢查裝備紀錄。開場腳本核對三件裝備。依據　C6DRIZZ1.DLG、AR0602.BCS";

            var note = ReferenceUi.Caption("裝備列核對目前隊伍直接持有的物品，包含背包或裝備草稿。死亡計數僅代表各代存檔紀錄，無法據此判定擊殺者。");
            note.ForeColor = ReferenceUi.Muted;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            AddWide(layout, note, 3);

            var warning = ReferenceUi.Caption("目前二代重逢條件為 0，隊伍持有相關裝備。二代開場的 AR0602.BCS 可能將此值改回 1。");
            warning.Name = "DrizztRewriteWarning";
            warning.ForeColor = ReferenceUi.Plum;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, warn ? 42 : 0));
            AddWide(layout, warning, 4);
            warning.Visible = warn;

            var close = ReferenceUi.Button("關閉", "CloseDrizztDetails");
            close.Anchor = AnchorStyles.Right | AnchorStyles.Top;
            close.Size = new Size(100, 28);
            close.DialogResult = DialogResult.Cancel;
            CancelButton = close;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 33));
            AddWide(layout, close, 5);
            Controls.Add(layout);
        }

        private static void AddSlot(TableLayoutPanel layout, int row, string caption, string name, string slot)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 27));
            layout.Controls.Add(ReferenceUi.Caption(caption), 0, row);
            layout.Controls.Add(new TextBox {
                Text = slot, Name = name, AccessibleName = caption, ReadOnly = true, Dock = DockStyle.Fill,
                BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle
            }, 1, row);
        }

        private static void AddWide(TableLayoutPanel layout, Control control, int row)
        {
            layout.Controls.Add(control, 0, row);
            layout.SetColumnSpan(control, 2);
        }

        private static void AddEncounter(DataGridView table, SaveData first, string unavailable, string caption, string key)
        {
            var rule = BgeeStory.Rules.First(r => r.Key == key);
            int row = table.Rows.Add(caption, key,
                first == null ? unavailable : Variable(first.Globals.Find(key), rule.Describe), Inapplicable);
            table.Rows[row].Cells[0].ToolTipText = rule.Description + " 依據　" + rule.Sources;
        }

        private static string Variable(GlobalVariable variable, Func<int?, string> describe)
        {
            if (variable == null) return "未記錄";
            if (variable.ReadOnlyReason != null) return "無法判讀";
            if (!variable.Changed) return describe(variable.Value);
            return "已存 " + describe(variable.Original) + Environment.NewLine +
                "草稿 " + (variable.Value.HasValue ? describe(variable.Value) : "待刪除");
        }

        private static string Count(int? value)
        {
            return value.HasValue ? value.Value.ToString(CultureInfo.InvariantCulture) : "未記錄";
        }

        private static string Reunion(int? value)
        {
            if (value == 0) return "0 · 未標記持有裝備";
            if (value == 1) return "1 · 標記持有裝備";
            return value.HasValue ? Count(value) + " · 未對照" : "未記錄";
        }

        private static string Holding(HashSet<string> held, bool unreadable, string unavailable, string code)
        {
            if (held == null) return unavailable;
            if (held.Contains(code)) return "持有";
            return unreadable ? "未能核對" : "未發現";
        }
    }
}
