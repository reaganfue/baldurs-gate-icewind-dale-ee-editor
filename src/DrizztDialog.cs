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
        internal Func<ComparisonBatch,string> Commit;
        internal ComparisonBatch Applied { get; private set; }

        internal DrizztDialog(SaveData first, string firstSlot, string firstUnavailable, SaveData second,
            string secondSlot, Font font, bool stale)
        {
            Name = "DrizztDetails";
            Text = "崔斯特的跨代紀錄";
            StartPosition = FormStartPosition.CenterParent;
            Font = font;
            BackColor = Color.White;
            ForeColor = ReferenceUi.Ink;
            ClientSize = new Size(960, 640);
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
            var warn = !stale && reunion != null && reunion.ReadOnlyReason == null && reunion.Value == 0 &&
                equipment.Any(item => secondItems.Contains(item.Code));

            bool two = second != null;
            AddSlot(layout, 0, two ? "一代來源" : "一代目前槽", "DrizztFirstSlot", firstSlot);
            AddSlot(layout, 1, "二代目標", "DrizztSecondSlot", secondSlot);

            var table = BagLayout.Grid("崔斯特的跨代紀錄",
                new[] { "紀錄", "代碼", "一代", "二代" }, new[] { 20, 26, 25, 29 });
            table.Name = "DrizztDetailsList";
            table.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            table.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            AddWide(layout, table, 2);

            AddEncounter(table, first, firstUnavailable, "協助對抗豺狼人", "HELPDRIZZT");
            AddEncounter(table, first, firstUnavailable, "豺狼人遭遇交戰", "DRIZZTFIGHT");
            AddEncounter(table, first, firstUnavailable, "豺狼人計數", "DRIZZTGNOLLS");
            AddEncounter(table, first, firstUnavailable, "饒命後離場", "HELPEDDRIZZT");
            table.Rows.Add("崔斯特死亡計數（DRIZZT）", InheritanceView.DrizztDeath,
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
            AddEncounter(table, second, SecondUnavailable, "返程重逢", "DRIZZTENCOUNTER", true);
            AddEncounter(table, second, SecondUnavailable, "承諾討伐芭荻", "DRIZZTFIGHTBODHI", true);
            AddEncounter(table, second, SecondUnavailable, "墓園同行者敵對", "ATTACKEDDRIZZT", true);
            const string graveyard = StoryCatalog.GraveyardDrizzt;
            int deathRow = table.Rows.Add("墓園崔斯特死亡計數", graveyard, Inapplicable,
                second == null ? SecondUnavailable : Variable(second.Globals.Find(graveyard), Count));
            table.Rows[deathRow].Cells[0].ToolTipText =
                "芭荻巢穴的 AR0809.BCS 檢查 C6DRIZZ2 的死亡狀態。此代號與 DRIZZT 分開記錄。";

            var note = new TextBox { Name = "DrizztEvidence", AccessibleName = "跨代紀錄與同名遭遇依據",
                Dock = DockStyle.Fill, ReadOnly = true, Multiline = true, ScrollBars = ScrollBars.Vertical,
                BackColor = Color.White, ForeColor = ReferenceUi.Ink, BorderStyle = BorderStyle.None,
                Text = "裝備列核對隊伍直接持有的物品，含草稿。芭荻巢穴另查墓園的 C6DRIZZ2。死亡計數不會跨代複製，也無法判定擊殺者。" +
                    Environment.NewLine + Bg2QuestFlows.Namesake };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 86));
            AddWide(layout, note, 3);

            var warning = ReferenceUi.Caption("目前二代重逢條件為 0，隊伍持有相關裝備。二代開場的 AR0602.BCS 可能將此值改回 1。");
            warning.Name = "DrizztRewriteWarning";
            warning.ForeColor = ReferenceUi.Plum;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, warn ? 42 : 0));
            AddWide(layout, warning, 4);
            warning.Visible = warn;

            var current = two ? second : first;
            string game = two ? "BG2EE" : "BGEE";
            var keys = two ? new[] { "BG1DRIZZTITEM", "DRIZZTENCOUNTER", "DRIZZTFIGHTBODHI", "ATTACKEDDRIZZT",
                InheritanceView.DrizztDeath, graveyard } : new[] { "HELPDRIZZT", "DRIZZTFIGHT", "DRIZZTGNOLLS",
                "HELPEDDRIZZT", InheritanceView.DrizztDeath };
            var actions = ReferenceUi.Table(3);
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 175));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
            var reason = ReferenceUi.Caption("");
            var edit = ReferenceUi.Button(two ? "調整二代紀錄…" : "調整一代紀錄…", "EditDrizztRecords", true);
            Func<string> selection = () => table.CurrentRow == null ? null : (string)table.CurrentRow.Cells[1].Value;
            Action update = () => {
                string key = selection();
                edit.Enabled = current != null && Commit != null && keys.Contains(key);
                reason.Text = stale ? "目標已變更或無法核對，請重載後再調整。" :
                    edit.Enabled ? "只改目前槽的草稿。設為 0 不會復活角色。" :
                    equipment.Any(item => item.Code == key) ? "裝備列只供核對。請到「查看物品條件」查閱標記。" :
                    two ? "一代來源唯讀。請選二代的紀錄。" : "此列只適用於二代。請選一代的紀錄。";
            };
            Shown += delegate {
                table.CurrentCell = table.Rows.Cast<DataGridViewRow>().First(r =>
                    (string)r.Cells[1].Value == keys[0]).Cells[0];
                update();
            };
            table.CurrentCellChanged += delegate { update(); };
            edit.Click += delegate {
                string key = selection();
                if (Commit == null || current == null || !keys.Contains(key)) return;
                var rules = StoryCatalog.Story(game).Concat(StoryCatalog.Npcs(game, current, null, null))
                    .Where(r => keys.Contains(r.Key)).ToDictionary(r => r.Key);
                string path = two ? secondSlot : firstSlot;
                string slot = System.IO.Path.GetFileName(String.Equals(System.IO.Path.GetFileName(path), "BALDUR.GAM",
                    StringComparison.OrdinalIgnoreCase) ? System.IO.Path.GetDirectoryName(path) : path);
                using (var plan = new RelatedDialog(Font, rules[key], name => rules[name], current.Globals, null,
                    slot, drizztKeys: keys))
                {
                    plan.Commit = Commit;
                    if (plan.ShowDialog(this) != DialogResult.OK || plan.Applied == null) return;
                    Applied = plan.Applied;
                    DialogResult = DialogResult.OK;
                }
            };
            var close = ReferenceUi.Button("關閉", "CloseDrizztDetails");
            close.DialogResult = DialogResult.Cancel;
            CancelButton = close;
            actions.Controls.Add(reason, 0, 0);
            actions.Controls.Add(edit, 1, 0);
            actions.Controls.Add(close, 2, 0);
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 33));
            AddWide(layout, actions, 5);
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

        private static void AddEncounter(DataGridView table, SaveData save, string unavailable, string caption, string key,
            bool secondGame = false)
        {
            var rule = (secondGame ? Bg2Story.Rules : BgeeStory.Rules).First(r => r.Key == key);
            var text = save == null ? unavailable : Variable(save.Globals.Find(key), rule.Describe);
            int row = table.Rows.Add(caption, key, secondGame ? Inapplicable : text, secondGame ? text : Inapplicable);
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
