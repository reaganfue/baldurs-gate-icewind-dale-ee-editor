using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed class ImportItemsDialog : Form
    {
        internal const string SecondUnavailable = "未選二代目標";
        private const string Sod = "BD_HAVE_SOD";
        private readonly DataGridView table;
        internal Func<ComparisonBatch,string> CommitFlags;
        internal ComparisonBatch Applied { get; private set; }

        internal string SelectedVariable { get { return table.CurrentRow == null ? null : (string)table.CurrentRow.Cells[3].Value; } }

        internal ImportItemsDialog(SaveData first, string firstSlot, string firstUnavailable, SaveData second,
            string secondSlot, Font font)
        {
            Name = "ImportItems";
            Text = "跨代物品條件";
            Font = font;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;
            ForeColor = ReferenceUi.Ink;
            ClientSize = new Size(1030, 560);
            MinimumSize = new Size(920, 460);
            Padding = new Padding(12);

            var layout = ReferenceUi.Table(2);
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            AddSlot(layout, 0, "一代來源", "ImportFirstSlot", firstSlot);
            AddSlot(layout, 1, "二代目標", "ImportSecondSlot", secondSlot);

            var sod = second == null ? null : second.Globals.Find(Sod);
            string sodStatus = second == null ? SecondUnavailable : "已存 " + Saved(sod) + "　草稿 " + Draft(sod);
            var prerequisite = ReferenceUi.Caption("龍矛物品另須 " + Sod + " = 1（BDSODIMP）　" + sodStatus);
            prerequisite.Name = "ImportSodCondition";
            AddWide(layout, prerequisite, 2, SizeType.Absolute, 27);

            table = BagLayout.Grid("跨代物品條件",
                new[] { "物品", "代碼", "一代持有", "二代開場標記", "二代持有", "二代已存", "二代草稿", "判斷條件" },
                new[] { 15, 10, 12, 18, 12, 10, 9, 14 });
            table.Name = "ImportItemsList";
            table.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            table.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            table.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            table.ColumnHeadersHeight = 29;
            var firstItems = new Holdings(first, firstUnavailable);
            var secondItems = new Holdings(second, SecondUnavailable);
            foreach (var item in ImportItem.Rules)
            {
                var variable = second == null ? null : second.Globals.Find(item.Variable);
                bool drizzt = item.Variable == "BG1DRIZZTITEM";
                bool sodItem = item.Variable.StartsWith("BD_SOD_IMPORT_", StringComparison.Ordinal);
                int row = table.Rows.Add(item.Name, item.Code, firstItems.Describe(item.Code), item.Variable,
                    secondItems.Describe(item.Code), second == null ? SecondUnavailable : Saved(variable), Draft(variable),
                    drizzt ? "崔斯特共用標記" : sodItem ? "另查龍矛前置" : "開場檢查物品");
                table.Rows[row].Cells[7].ToolTipText = drizzt ? "AR0602.BCS 檢查這三件裝備是否至少持有一件。" :
                    sodItem ? "BDSODIMP 開場檢查 BD_HAVE_SOD = 1、個別標記為 0 且隊伍持有這件物品，符合時將標記設為 1。" :
                    "AR0602.BCS 另檢查是否持有黃金泡褲。";
            }
            if (firstItems.Incomplete) table.Columns[2].ToolTipText = "部分隊員的物品欄無法核對，僅列已確認的持有者。";
            if (secondItems.Incomplete) table.Columns[4].ToolTipText = "部分隊員的物品欄無法核對，僅列已確認的持有者。";
            AddWide(layout, table, 3, SizeType.Percent, 100);

            var note = ReferenceUi.Caption("持有欄核對裝備與背包欄位，包含二代物品草稿。隊員編號依存檔的隊伍位置。\r\n" +
                "此處不檢查容器內物品。持有與旗標都無法證明二代已發放物品。");
            note.ForeColor = ReferenceUi.Muted;
            AddWide(layout, note, 4, SizeType.Absolute, 45);

            var adjust = ReferenceUi.Button("調整二代標記…", "AdjustImportFlags", true);
            adjust.Enabled = second != null;
            adjust.Click += delegate {
                if (second == null || SelectedVariable == null || CommitFlags == null) return;
                var rules = StoryCatalog.Story("BG2EE").ToDictionary(r => r.Key, StringComparer.OrdinalIgnoreCase);
                string slot = Path.GetFileName(String.Equals(Path.GetFileName(secondSlot), "BALDUR.GAM",
                    StringComparison.OrdinalIgnoreCase) ? Path.GetDirectoryName(secondSlot) : secondSlot);
                Func<string,string> evidence = key => String.Join("\r\n", ImportItem.Rules
                    .Where(item => item.Variable == key)
                    .Select(item => item.Name + "（" + item.Code + "）　一代 " + firstItems.Describe(item.Code) +
                        "　　二代 " + secondItems.Describe(item.Code)));
                using (var plan = new RelatedDialog(Font, rules[SelectedVariable], key => rules[key],
                    second.Globals, null, slot, evidence))
                {
                    plan.Commit = CommitFlags;
                    if (plan.ShowDialog(this) != DialogResult.OK || plan.Applied == null) return;
                    Applied = plan.Applied;
                    DialogResult = DialogResult.OK;
                }
            };
            var jump = ReferenceUi.Button("查看選定的二代變數", "InspectImportKey");
            jump.Enabled = second != null;
            jump.DialogResult = DialogResult.OK;
            var close = ReferenceUi.Button("關閉", "CloseItems");
            close.DialogResult = DialogResult.Cancel;
            CancelButton = close;
            var buttons = ReferenceUi.Table(4);
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 168));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 158));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
            buttons.Controls.Add(jump, 1, 0);
            buttons.Controls.Add(adjust, 2, 0);
            buttons.Controls.Add(close, 3, 0);
            AddWide(layout, buttons, 5, SizeType.Absolute, 32);
            Controls.Add(layout);
            ActiveControl = table;
        }

        private static void AddSlot(TableLayoutPanel layout, int row, string caption, string name, string slot)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 27));
            layout.Controls.Add(ReferenceUi.Caption(caption), 0, row);
            layout.Controls.Add(new TextBox { Text = slot, Name = name, AccessibleName = caption, ReadOnly = true,
                Dock = DockStyle.Fill, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle }, 1, row);
        }

        private static void AddWide(TableLayoutPanel layout, Control control, int row, SizeType size, int height)
        {
            layout.RowStyles.Add(new RowStyle(size, height));
            layout.Controls.Add(control, 0, row);
            layout.SetColumnSpan(control, 2);
        }

        private static string Saved(GlobalVariable variable)
        {
            if (variable == null) return "未記錄";
            return variable.ReadOnlyReason == null ? WorldEntry.Format(variable.Original) : "無法判讀";
        }

        private static string Draft(GlobalVariable variable)
        {
            if (variable == null || !variable.Changed) return "—";
            return variable.Value.HasValue ? WorldEntry.Format(variable.Value) : "待刪除";
        }

        private sealed class Holdings
        {
            private readonly Dictionary<string, List<int>> holders;
            private readonly string unavailable;
            internal readonly bool Incomplete;

            internal Holdings(SaveData save, string unavailable)
            {
                this.unavailable = unavailable;
                if (save == null) return;
                holders = new Dictionary<string, List<int>>(StringComparer.OrdinalIgnoreCase);
                Incomplete = !InheritanceView.ReadHeldItems(save, (actor, code) => {
                    List<int> positions;
                    if (!holders.TryGetValue(code, out positions)) holders.Add(code, positions = new List<int>());
                    positions.Add(actor.PartyOrder + 1);
                });
            }

            internal string Describe(string code)
            {
                if (holders == null) return unavailable;
                List<int> positions;
                if (holders.TryGetValue(code, out positions)) return "持有 · 隊員 " + String.Join("、", positions);
                return Incomplete ? "未能核對" : "未發現";
            }
        }
    }
}
