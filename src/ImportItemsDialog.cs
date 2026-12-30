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

        readonly UiLanguage ui;
        internal ImportItemsDialog(SaveData first, string firstSlot, string firstUnavailable, SaveData second,
            string secondSlot, Font font,UiLanguage language=null)
        {
            ui=language ?? new UiLanguage();
            Name = "ImportItems";
            Text = ui.Text("跨代物品條件");
            Font = font;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;
            ForeColor = ReferenceUi.Ink;
            ClientSize = new Size(1030, 612);
            MinimumSize = new Size(920, 460);
            Padding = new Padding(12);

            var layout = ReferenceUi.Table(2);
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            AddSlot(layout, 0, ui.Text("一代來源"), "ImportFirstSlot", firstSlot);
            AddSlot(layout, 1, ui.Text("二代目標"), "ImportSecondSlot", secondSlot);

            var sod = second == null ? null : second.Globals.Find(Sod);
            string sodStatus = second == null ? ui.Text(SecondUnavailable) : ui.Text("已存 ") + ui.Text(Saved(sod)) + ui.Text("　草稿 ") + Draft(sod);
            var prerequisite = ReferenceUi.Caption(ui.Text("龍矛物品另須 ") + Sod + ui.Text(" = 1（BDSODIMP）　") + sodStatus);
            prerequisite.Name = "ImportSodCondition";
            AddWide(layout, prerequisite, 2, SizeType.Absolute, 27);

            table = BagLayout.Grid(ui.Text("跨代物品條件"),
                new[] { ui.Text("物品"), ui.Text("代碼"), ui.Text("一代持有"), ui.Text("二代開場標記"), ui.Text("二代持有"), ui.Text("二代已存"), ui.Text("二代草稿"), ui.Text("判斷條件") },
                new[] { 15, 10, 12, 18, 12, 10, 9, 14 });
            table.Name = "ImportItemsList";
            table.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            table.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            table.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            table.ColumnHeadersHeight = 29;
            var firstItems = new Holdings(first, firstUnavailable, ui);
            var secondItems = new Holdings(second, SecondUnavailable, ui);
            foreach (var item in ImportItem.Rules)
            {
                var variable = second == null ? null : second.Globals.Find(item.Variable);
                bool drizzt = item.Variable == "BG1DRIZZTITEM";
                bool sodItem = item.Followup != null;
                int row = table.Rows.Add(ui.Text(item.Name), item.Code, firstItems.Describe(item.Code), item.Variable,
                    secondItems.Describe(item.Code), second == null ? ui.Text(SecondUnavailable) : ui.Text(Saved(variable)), Draft(variable),
                    drizzt ? ui.Text("崔斯特共用標記") : sodItem ? item.Followup : ui.Text("開場檢查物品"));
                table.Rows[row].Tag = item;
                table.Rows[row].Cells[7].ToolTipText = drizzt ? ui.Text("AR0602.BCS 檢查這三件裝備是否至少持有一件。") :
                    sodItem ? ui.ImportRoute(item) :
                    ui.Text("AR0602.BCS 另檢查是否持有黃金泡褲。");
            }
            if (firstItems.Incomplete) table.Columns[2].ToolTipText = ui.Text("部分隊員的物品欄無法核對，僅列已確認的持有者。");
            if (secondItems.Incomplete) table.Columns[4].ToolTipText = ui.Text("部分隊員的物品欄無法核對，僅列已確認的持有者。");
            AddWide(layout, table, 3, SizeType.Percent, 100);

            var route = ReferenceUi.Caption("");
            route.Name = "ImportRoute";
            route.BackColor = ReferenceUi.Paper;
            AddWide(layout, route, 4, SizeType.Absolute, 55);
            Action showRoute = () => {
                var row = table.CurrentRow;
                if (row == null) { route.Text = ""; return; }
                var item = (ImportItem)row.Tag;
                var flag = second == null ? null : second.Globals.Find(item.Variable);
                string stage = second == null ? ui.Text(SecondUnavailable) :
                    flag != null && flag.Changed ? Draft(flag) : ui.Text(Saved(flag));
                bool processed = flag != null && flag.ReadOnlyReason == null && ImportItem.Processed(item.Variable,flag.Value);
                route.ForeColor = processed ? Color.Firebrick : ReferenceUi.Ink;
                route.Text = ui.Text(item.Name) + "　" + item.Variable + "　" + stage +
                    (processed ? ui.Text(" · 後續腳本已處理標記，調回 1 可能重複配置。") : "") +
                    "\r\n" + row.Cells[7].ToolTipText;
            };
            table.CurrentCellChanged += delegate { showRoute(); };
            Shown += delegate { showRoute(); };

            var note = ReferenceUi.Caption(ui.Text("持有欄核對裝備與背包欄位，包含二代物品草稿。隊員編號依存檔的隊伍位置。\r\n") +
                ui.Text("此處不檢查容器內物品。持有與旗標都無法證明二代已發放物品。"));
            note.ForeColor = ReferenceUi.Muted;
            AddWide(layout, note, 5, SizeType.Absolute, 45);

            var adjust = ReferenceUi.Button(ui.Text("調整二代標記…"), "AdjustImportFlags", true);
            adjust.Enabled = second != null;
            adjust.Click += delegate {
                if (second == null || SelectedVariable == null || CommitFlags == null) return;
                var rules = StoryCatalog.Story("BG2EE").ToDictionary(r => r.Key, StringComparer.OrdinalIgnoreCase);
                string slot = Path.GetFileName(String.Equals(Path.GetFileName(secondSlot), "BALDUR.GAM",
                    StringComparison.OrdinalIgnoreCase) ? Path.GetDirectoryName(secondSlot) : secondSlot);
                Func<string,string> evidence = key => String.Join("\r\n", ImportItem.Rules
                    .Where(item => item.Variable == key)
                    .Select(item => ui.Text(item.Name) + ui.Text("（") + item.Code + ui.Text("）　一代 ") + firstItems.Describe(item.Code) +
                        ui.Text("　　二代 ") + secondItems.Describe(item.Code)));
                using (var plan = new RelatedDialog(Font, rules[SelectedVariable], key => rules[key],
                    second.Globals, null, slot, evidence, language: ui))
                {
                    plan.Commit = CommitFlags;
                    if (plan.ShowDialog(this) != DialogResult.OK || plan.Applied == null) return;
                    Applied = plan.Applied;
                    DialogResult = DialogResult.OK;
                }
            };
            var jump = ReferenceUi.Button(ui.Text("查看選定的二代變數"), "InspectImportKey");
            jump.Enabled = second != null;
            jump.DialogResult = DialogResult.OK;
            var close = ReferenceUi.Button(ui.Text("關閉"), "CloseItems");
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
            AddWide(layout, buttons, 6, SizeType.Absolute, 32);
            Controls.Add(layout);
            ui.BindCaptions(this);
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

        internal void SelectItem(string code)
        {
            foreach (DataGridViewRow row in table.Rows)
                if (((ImportItem)row.Tag).Code == code) { table.CurrentCell = row.Cells[0]; return; }
        }

        internal static string Saved(GlobalVariable variable)
        {
            if (variable == null) return "未記錄";
            return variable.ReadOnlyReason == null ? WorldEntry.Format(variable.Original) : "無法判讀";
        }

        private string Draft(GlobalVariable variable)
        {
            if (variable == null || !variable.Changed) return "—";
            return variable.Value.HasValue ? WorldEntry.Format(variable.Value) : ui.Text("待刪除");
        }

        internal sealed class Holdings
        {
            private readonly Dictionary<string, List<int>> holders;
            private readonly string unavailable;
            internal readonly bool Incomplete;

            readonly UiLanguage ui;
            internal Holdings(SaveData save, string unavailable, UiLanguage ui)
            {
                this.ui = ui;
                this.unavailable = ui.Text(unavailable);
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
                if (holders.TryGetValue(code, out positions)) return ui.Text("持有 · 隊員 ") + String.Join(ui.Text("、"), positions);
                return Incomplete ? ui.Text("未能核對") : ui.Text("未發現");
            }
        }
    }
}
