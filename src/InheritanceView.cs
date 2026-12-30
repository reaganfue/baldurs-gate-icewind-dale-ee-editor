using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed class InheritanceView : UserControl
    {
        internal const string Drizzt = "BG1DrizztItem";
        internal const string DrizztDeath = "SPRITE_IS_DEADDRIZZT";
        private static readonly string[] Names = WorldEntry.LegacyNames;
        private static readonly string[] Descriptions = { "涅拉的感情進度", "多恩的熟識紀錄", "拉薩德的感情進度", "《龍矛圍城》繼承標記" };
        private static readonly Dictionary<string, StoryRule> SourceRules = LegacyRules("BGEE"), TargetRules = LegacyRules("BG2EE");
        private const int HeaderHeight = 24, ValueHeight = 50;
        private readonly Button overview = ReferenceUi.Button("繼承總覽…", "ViewInheritanceOverview", true);
        private InheritanceOverview activeOverview;
        private readonly Button itemRules = ReferenceUi.Button("查看物品條件…","ViewImportItems");
        private readonly Button drizztDetails = ReferenceUi.Button("查看崔斯特紀錄…", "ViewDrizztDetails");

        private readonly TableLayoutPanel body = ReferenceUi.Table(), grid = ReferenceUi.Table(5);
        private readonly Label goal = ReferenceUi.Caption(""), sourceNote = ReferenceUi.Caption(""), currentHeading = ReferenceUi.Caption(""),
            evidence = ReferenceUi.Caption(""), drizztPreview = ReferenceUi.Caption(""), drizztHelp = ReferenceUi.Caption("");
        private readonly TextBox targetField = PathField("目前目標槽"), sourceField = PathField("一代來源存檔（唯讀）");
        private readonly CheckBox confirm = new CheckBox { Name = "ConfirmInheritanceSource", Dock = DockStyle.Fill,
            AutoSize = true, Text = "已核對這份存檔原屬《柏德之門 1：加強版》" };
        private readonly ComboBox drizztChoice = new ComboBox { Name = "DrizztChoice", AccessibleName = "崔斯特重逢條件",
            Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly Button browse = ReferenceUi.Button("選擇一代來源…", "BrowseInheritance"),
            clear = ReferenceUi.Button("清除來源", "ClearInheritance"),
            apply = ReferenceUi.Button("帶入勾選項目", "ApplyInheritance", true),
            undo = ReferenceUi.Button("復原繼承", "InheritanceRevertBatch"),
            setDrizzt = ReferenceUi.Button("套用重逢條件", "SetDrizzt", true);
        private readonly CheckBox[] selected = new CheckBox[Names.Length];
        private readonly Label[] from = new Label[Names.Length], current = new Label[Names.Length], after = new Label[Names.Length];
        private readonly ComparisonChange[] previews = new ComparisonChange[Names.Length];
        private readonly ToolTip tips = new ToolTip();
        private string gameId, targetPath, sourceProblem, result, importResult;
        private ComparisonBatch drizztBatch;
        private readonly Label commitNote = ReferenceUi.Caption("");
        private SaveSession source;
        private SaveData target;
        private bool identified, refreshing;

        internal event EventHandler Changed;
        internal event Action<string> InspectVariable;
        internal event Action<ComparisonBatch> Imported;
        internal event Action UndoBatch;
        internal Preferences Preferences { get; set; }
        internal SaveSession TargetSession { get; set; }

        readonly UiLanguage ui;
        readonly LinkLabel[] links = new LinkLabel[Names.Length];
        internal InheritanceView() : this(new UiLanguage()) {}
        internal InheritanceView(UiLanguage language)
        {
            ui = language;
            Dock = DockStyle.Fill;
            BackColor = Color.White;
            ForeColor = ReferenceUi.Ink;
            AutoScroll = true;
            Controls.Add(body);
            body.Dock = DockStyle.Top;
            body.Padding = new Padding(12, 7, 12, 0);
            evidence.Name = "InheritanceItems";
            sourceNote.Name = "InheritanceStatus";
            drizztPreview.Name = "DrizztPreview";
            foreach (var label in new[] { sourceNote, evidence, drizztHelp }) label.ForeColor = ReferenceUi.Muted;

            AddRow(Fields(0, new[] { 119, 145, 135 }, goal, overview, drizztDetails, itemRules), 32);
            overview.Click += delegate { ShowOverview(); };
            itemRules.Click += delegate { ShowItemRules(); };
            drizztDetails.Click += delegate { ShowDrizztDetails(); };
            AddRow(Fields(1, new[] { 98 }, ReferenceUi.Caption("目前進度"), targetField), 26);
            var sourceRow = Fields(1, new[] { 98, 138, 86 }, ReferenceUi.Caption("一代來源"), sourceField, browse, clear);
            AddRow(sourceRow, 26);
            AddRow(confirm, 22);
            AddRow(sourceNote, 22);

            grid.Margin = new Padding(3, 0, 3, 0);
            grid.BackColor = ReferenceUi.Paper;
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22));
            for (int i = 0; i < 3; i++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, HeaderHeight));
            for (int i = 0; i < Names.Length; i++) grid.RowStyles.Add(new RowStyle(SizeType.Absolute, ValueHeight));
            var headings = new[] { ReferenceUi.Caption("帶入"), ReferenceUi.Caption("原版繼承欄位"),
                ReferenceUi.Caption("一代來源（唯讀）"), currentHeading, ReferenceUi.Caption("二代帶入後") };
            for (int i = 0; i < headings.Length; i++) grid.Controls.Add(headings[i], i, 0);
            for (int i = 0; i < Names.Length; i++)
            {
                selected[i] = new CheckBox { Name = "Inherit" + Names[i], AccessibleName = "帶入" + Descriptions[i],
                    Anchor = AnchorStyles.None, AutoSize = true, Margin = Padding.Empty };
                from[i] = ReferenceUi.Caption("");
                from[i].Name = "Source" + Names[i];
                current[i] = ReferenceUi.Caption("");
                current[i].Name = "Current" + Names[i];
                after[i] = ReferenceUi.Caption("");
                after[i].Name = "Preview" + Names[i];
                string key = Names[i];
                var description = links[i] = new LinkLabel { Text = Descriptions[i] + Environment.NewLine + key, Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleLeft, LinkColor = ReferenceUi.Plum, AutoEllipsis = true };
                description.LinkClicked += delegate { if (InspectVariable != null) InspectVariable(key); };
                tips.SetToolTip(description, i == Names.Length - 1 ?
                    description.Text + "。開場裝備另由 BDSODIMP 處理。" : description.Text);
                grid.Controls.Add(selected[i], 0, i + 1);
                grid.Controls.Add(description, 1, i + 1);
                grid.Controls.Add(from[i], 2, i + 1);
                grid.Controls.Add(current[i], 3, i + 1);
                grid.Controls.Add(after[i], 4, i + 1);
                selected[i].CheckedChanged += delegate { SelectionChanged(); };
            }
            AddRow(grid, HeaderHeight + Names.Length * ValueHeight);
            var applyRow = Fields(0, new[] { 155, 120 }, commitNote, apply, undo);
            AddRow(applyRow, 26);

            var reunionOptions = new[] { "選擇重逢條件", "0 · 沒有裝備紀錄", "1 · 有裝備紀錄" };
            var drizztRow = Fields(2, new[] { 183, 182, 136 }, ReferenceUi.Caption("崔斯特 · BG1DrizztItem"),
                drizztChoice, drizztPreview, setDrizzt);
            AddRow(drizztRow, 28);
            AddRow(drizztHelp, 36);
            AddRow(evidence, 42);

            browse.Click += delegate { BrowseSource(); };
            clear.Click += delegate { ResetSource(); RefreshView(); };
            confirm.CheckedChanged += delegate {
                if (refreshing) return;
                CheckSource();
                SelectionChanged();
            };
            apply.Click += delegate { ApplyVariables(); };
            undo.Enabled = false;
            undo.Click += delegate {
                if (UndoBatch == null) return;
                UndoBatch();
                importResult = null;
                RefreshView();
            };
            drizztChoice.SelectedIndexChanged += delegate { SelectionChanged(); };
            setDrizzt.Click += delegate { ApplyDrizzt(); };
            ui.BindCaptions(this);
            ui.Observe(this,delegate {
                refreshing = true;
                try
                {
                    // Only the index carries game state. Refresh the selected text even before
                    // Windows creates the combo box handle for this tab.
                    int choice = drizztChoice.SelectedIndex;
                    drizztChoice.Items.Clear();
                    drizztChoice.Items.AddRange(reunionOptions.Select(ui.Text).ToArray());
                    drizztChoice.SelectedIndex = choice;
                    for (int i = 0; i < Names.Length; i++)
                    {
                        selected[i].AccessibleName = (ui.English ? "Import " : "帶入") + ui.Text(Descriptions[i]);
                        links[i].Text = ui.Text(Descriptions[i]) + Environment.NewLine + Names[i];
                        tips.SetToolTip(links[i], links[i].Text + (i == Names.Length - 1 ? ui.Text("。開場裝備另由 BDSODIMP 處理。") : ""));
                    }
                }
                finally { refreshing = false; }
                RefreshView();
            });
        }

        private static Dictionary<string, StoryRule> LegacyRules(string game)
        {
            return StoryCatalog.Story(game).Where(rule => Names.Contains(rule.Key)).ToDictionary(rule => rule.Key);
        }

        internal void BatchStatus(ComparisonBatch last)
        {
            bool wasDrizzt = drizztBatch != null;
            if (last != drizztBatch) drizztBatch = null;
            undo.Enabled = last != null && (last.Inherited || last.ItemFlags || last == drizztBatch);
            undo.Text = undo.AccessibleName = ui.Text(undo.Enabled ? last.UndoText : "復原繼承");
            if (One && wasDrizzt) RefreshView();
            if (undo.Enabled || importResult == null) return;
            importResult = null;
            UpdateSourceNote();
        }

        private static TextBox PathField(string accessibleName)
        {
            return new TextBox { AccessibleName = accessibleName, BorderStyle = BorderStyle.FixedSingle,
                Dock = DockStyle.Fill, ReadOnly = true, BackColor = Color.White };
        }

        // Give the longest field the space remaining after labels and actions.
        private static TableLayoutPanel Fields(int flexible, int[] widths, params Control[] controls)
        {
            var row = ReferenceUi.Table(controls.Length);
            for (int column = 0, fixedColumn = 0; column < controls.Length; column++)
            {

                row.ColumnStyles.Add(column == flexible ? new ColumnStyle(SizeType.Percent, 100) :
                    new ColumnStyle(SizeType.Absolute, widths[fixedColumn++]));
                row.Controls.Add(controls[column], column, 0);
            }
            return row;
        }

        private void AddRow(Control control, int height)
        {
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
            body.Controls.Add(control, 0, body.RowStyles.Count - 1);
        }

        private void ShowRow(int index, int height)
        {
            body.GetControlFromPosition(0, index).Visible = height != 0;
            body.RowStyles[index].Height = height;
        }

        internal void SetContext(string id, SaveData game)
        {
            SetContext(id, game, ReferenceEquals(game, target) ? targetPath : null);
        }

        internal void SetContext(string id, SaveData game, string path)
        {
            if (!ReferenceEquals(game, target) || id != gameId ||
                !String.Equals(path, targetPath, StringComparison.OrdinalIgnoreCase))
            {
                ResetSource();
                drizztChoice.SelectedIndex = 0;
                BatchStatus(null);
            }
            gameId = id;
            target = game;
            targetPath = path;
            RefreshView();
        }

        private bool One { get { return gameId == "BGEE" && target != null; } }
        private bool Two { get { return gameId == "BG2EE" && target != null; } }
        private bool SourceConfirmed { get { return source != null && (identified || confirm.Checked); } }
        private bool SourceReady { get { return SourceConfirmed && sourceProblem == null; } }
        private const string TargetWarning = "目標已變更或無法核對，請重載。以下為載入時的紀錄與草稿。　";

        private void CheckSource()
        {
            if (source != null)
                sourceProblem = SourceConfirmed && SlotChanged(source) ? "來源已變更或無法核對，請重新選擇。" : null;
        }

        private void RefreshView()
        {
            bool one = One, two = Two;
            overview.Enabled = itemRules.Enabled = drizztDetails.Enabled = one || two;
            body.SuspendLayout();
            refreshing = true;
            try
            {
                goal.Text = one ? ui.Text("跨代繼承 · 查看一代進度的原版繼承值與隊伍裝備") :
                    two ? ui.Text("跨代繼承 · 將原版繼承欄位帶入目前二代進度") :
                    target == null ? ui.Text("請先選擇《柏德之門 1／2：加強版》的存檔槽。") : ui.Text("跨代繼承適用於《柏德之門 1／2：加強版》。");
                targetField.Text = !one && !two ? "" : String.IsNullOrEmpty(targetPath) ?
                    (one ? ui.Text("上方選取的一代存檔槽") : ui.Text("上方選取的二代存檔槽")) : targetPath;
                currentHeading.Text = two ? ui.Text("二代目前值") : ui.Text("一代目前值");
                sourceField.Text = source == null ? "" : source.Target;
                tips.SetToolTip(targetField, targetField.Text);
                tips.SetToolTip(sourceField, sourceField.Text);
                clear.Enabled = source != null || !String.IsNullOrEmpty(sourceProblem);
                ShowRow(1, one || two ? 26 : 0);
                ShowRow(2, two ? 26 : 0);
                ShowRow(3, two && source != null && !identified ? 22 : 0);
                ShowRow(4, two ? 22 : 0);
                ShowRow(5, one || two ? HeaderHeight + Names.Length * ValueHeight : 0);
                ShowTransferColumns(two);
                commitNote.Text = one ? ui.Text("已調整一代崔斯特紀錄，按「儲存存檔」才寫入。") : ui.Text("只更新二代草稿，按「儲存存檔」才寫入。");
                apply.Visible = two;
                ShowRow(6, two || one && drizztBatch != null ? 26 : 0);
                ShowRow(7, two ? 28 : 0);
                ShowRow(8, two ? 36 : 0);
                ShowRow(9, one || two ? 74 : 0);
                body.Height = body.Padding.Vertical + (int)body.RowStyles.Cast<RowStyle>().Sum(r => r.Height);
                CheckSource();
                drizztHelp.Text = ui.Text("二代開場如果持有崔斯特的任一件裝備，可能把 0 改回 1。這個值是重逢條件之一，已發生的對話不會重播。");
            }
            finally
            {
                refreshing = false;
                body.ResumeLayout();
            }
            UpdateSelection();
        }

        private void ShowTransferColumns(bool visible)
        {
            grid.ColumnStyles[0].Width = visible ? 42 : 0;
            foreach (int column in new[] { 2, 4 })
            {
                grid.ColumnStyles[column].SizeType = visible ? SizeType.Percent : SizeType.Absolute;
                grid.ColumnStyles[column].Width = visible ? 26 : 0;
            }
            foreach (int column in new[] { 0, 2, 4 })
                for (int row = 0; row <= Names.Length; row++)
                    grid.GetControlFromPosition(column, row).Visible = visible;
        }

        private void SelectionChanged()
        {
            if (refreshing) return;
            result = importResult = null;
            UpdateSelection();
        }

        private void UpdateSourceNote()
        {
            var sourceStatus = source == null ? ui.Text("選擇一代來源，或點選下方欄位名稱手動調整目前值。")
                : !SourceReady ? ui.Text("這個路徑無法辨識遊戲，請核對上方來源。")
                : ui.Text("一代來源已就緒（唯讀）。來源缺值的欄位會保留二代現值。");
            sourceNote.Text = ui.ImportStatus((Two ? target.Globals.InsertError : null) ?? sourceProblem ?? result ?? importResult ?? sourceStatus);
        }

        private void UpdateSelection()
        {
            if (refreshing) return;
            bool two = Two;
            UpdateSourceNote();
            evidence.Text = One ? InventoryEvidence(target) : !two ? "" : ui.Message(sourceProblem) ??
                (source == null ? ui.Text("黃金泡褲（MISC47／BG1Pantaloons）與《龍矛圍城》（BDSODIMP）由各自的開場腳本處理。")
                : SourceReady ? InventoryEvidence(source.Game) : ui.Text("待確認為一代來源，暫不列出隊伍裝備與死亡紀錄。"));
            bool changed = false;
            var currentRules = two ? TargetRules : SourceRules;
            for (int i = 0; i < Names.Length; i++)
            {
                string name = Names[i];
                var input = SourceReady ? source.Game.Globals.Find(name) : null;
                var output = target == null ? null : target.Globals.Find(name);
                var change = two && SourceReady ? new ComparisonChange(new WorldEntry(name, output, input, true, null), null, target.Globals) : null;
                previews[i] = change;
                selected[i].Enabled = change != null && change.Blocked == null;
                from[i].Text = source == null ? "—" : SourceReady ? Describe(name, input, SourceRules) : ui.Text("未能核對");
                current[i].Text = Describe(name, output, currentRules);
                after[i].Text = "—";
                if (selected[i].Checked && change != null && change.Blocked == null)
                {
                    string status = change.Before == change.After ? ui.Text("維持目前值") : change.Pending ? ui.Text("取代草稿") : null;
                    after[i].Text = (status == null ? "" : status + Environment.NewLine) + DescribeValue(name, change.After, TargetRules);
                    changed |= change.Before != change.After;
                }
                tips.SetToolTip(selected[i], change == null ? null : ui.Message(change.Blocked));
                tips.SetToolTip(from[i], input == null ? from[i].Text : ui.Message(input.ReadOnlyReason) ?? from[i].Text);
                tips.SetToolTip(current[i], output == null ? current[i].Text : ui.Message(output.ReadOnlyReason) ?? current[i].Text);
                tips.SetToolTip(after[i], after[i].Text);
            }
            apply.Enabled = two && changed;

            var drizzt = target == null ? null : target.Globals.Find(Drizzt);
            string drizztBlock = drizzt == null ? (two ? target.Globals.InsertError : null) : drizzt.ReadOnlyReason;
            int next = drizztChoice.SelectedIndex - 1;
            drizztChoice.Enabled = two && String.IsNullOrEmpty(drizztBlock);
            drizztPreview.Text = two && next >= 0 && drizztChoice.Enabled ?
                ui.Text(ValueText(drizzt)) + " → " + next.ToString(CultureInfo.InvariantCulture) : ui.Text("目前 ") + ui.Text(ValueText(drizzt));
            if (two && !String.IsNullOrEmpty(drizztBlock)) drizztPreview.Text = ui.Text("唯讀 · ") + ui.Text(ValueText(drizzt));
            tips.SetToolTip(drizztPreview, ui.Message(drizztBlock));
            setDrizzt.Enabled = drizztChoice.Enabled && next >= 0 && (drizzt == null || drizzt.Value != next);
        }

        internal static string ValueText(GlobalVariable variable)
        {
            if (variable == null) return "未記錄";
            if (variable.ReadOnlyReason != null) return "無法判讀";
            if (variable.Changed && !variable.Value.HasValue) return "待刪除";
            return variable.Value.HasValue ? variable.Value.Value.ToString(CultureInfo.InvariantCulture) : "不可讀";
        }

        private string Describe(string name, GlobalVariable entry, Dictionary<string, StoryRule> rules)
        {
            if (entry == null || entry.ReadOnlyReason != null) return ui.Text(ValueText(entry));
            if (!entry.Changed) return DescribeValue(name, entry.Value, rules);
            return ui.Text("已存 ") + DescribeValue(name, entry.Original, rules) + Environment.NewLine +
                ui.Text("草稿 ") + (entry.Value.HasValue ? DescribeValue(name, entry.Value, rules) : ui.Text("待刪除"));
        }

        private string DescribeValue(string name, int? value, Dictionary<string, StoryRule> rules)
        {
            StoryRule rule;
            if (rules.TryGetValue(name, out rule)) return ui.Describe(rule,value);
            return ui.Text(WorldEntry.Format(value)) + (value.HasValue ? ui.Text("  ·  未對照") : "");
        }

        internal static HashSet<string> HeldItems(SaveData save, out bool unreadable)
        {
            var held = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            unreadable = !ReadHeldItems(save, (actor, code) => held.Add(code));
            return held;
        }

        internal static bool ReadHeldItems(SaveData save, Action<Actor, string> found)
        {
            bool complete = true;
            foreach (Actor actor in save.Actors)
            {
                Inventory inventory;
                try
                {
                    inventory = new Inventory(actor.Creature);
                }
                catch (InvalidDataException) { complete = false; continue; }
                foreach (string code in inventory.Entries.Where(item => item.Slots.Count != 0)
                    .Select(item => item.Code).Distinct(StringComparer.OrdinalIgnoreCase))
                    found(actor, code);
            }
            return complete;
        }

        private string InventoryEvidence(SaveData save)
        {
            bool unreadable;
            var held = HeldItems(save,out unreadable);
            var items = ImportItem.Rules.Take(4).Select(item => ui.Text(item.Name) + ui.Text("（") + item.Code + ui.Text("）") +
                (held.Contains(item.Code) ? ui.Text("持有") : unreadable ? ui.Text("無法完整核對") : ui.Text("未發現")));
            return ui.Text("崔斯特死亡計數　") + ui.Text(ValueText(save.Globals.Find(DrizztDeath))) +
                ui.Text("。缺少紀錄無法判定生死，有計數也無法判定擊殺者。") + Environment.NewLine +
                ui.Text("一代隊伍裝備　") + String.Join("　", items);
        }

        private void ShowDrizztDetails()
        {
            if (!One && !Two) return;
            var session = TargetSession;
            var before = target;
            string game = gameId;
            string firstSlot, firstUnavailable;
            var first = FirstGameForInspection(out firstSlot, out firstUnavailable);
            bool stale = session != null && (session.Game != target || SlotChanged(session));
            string secondSlot = Two ? targetField.Text : ui.Text("未選二代目標");
            if (stale && One) firstSlot = ui.Text(TargetWarning) + firstSlot;
            if (stale && Two) secondSlot = ui.Text(TargetWarning) + secondSlot;
            using (var dialog = new DrizztDialog(first, firstSlot, firstUnavailable,
                Two ? target : null, secondSlot, Font, stale, ui))
            {
                if (session != null && !stale)
                    dialog.Commit = batch => session == TargetSession && game == gameId && before == target ?
                        batch.ApplyRelated(session) : "目前槽已切換，請重新核對崔斯特紀錄。";
                if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Applied == null ||
                    session != TargetSession || game != gameId || before != target) return;
                drizztBatch = dialog.Applied;
                if (Imported != null) Imported(drizztBatch);
                drizztChoice.SelectedIndex = 0;
                NotifyChanged("已更新目前槽的崔斯特紀錄。未選項目和裝備維持原狀。", true);
            }
        }

        private SaveData FirstGameForInspection(out string slot, out string unavailable)
        {
            slot = ui.Text("未選一代來源");
            unavailable = slot;
            if (One)
            {
                slot = targetField.Text;
                return target;
            }
            if (source != null)
            {
                bool wasReady = SourceReady;
                CheckSource();
                if (wasReady != SourceReady) UpdateSelection();
                slot = source.Target;
                unavailable = ui.Text("未能核對");
                if (!SourceConfirmed)
                    slot = ui.Text("待確認為一代來源　") + slot;
                else if (!SourceReady)
                    slot = ui.Message(sourceProblem) + "　" + slot;
                else
                    return source.Game;
            }
            else if (sourceProblem != null)
            {
                slot = ui.Message(sourceProblem);
                unavailable = ui.Text("未能核對");
            }
            return null;
        }

        private void ShowOverview()
        {
            if ((!One && !Two) || activeOverview != null) return;
            string slot, unavailable;
            var first = FirstGameForInspection(out slot, out unavailable);
            var second = Two ? target : null;
            var before = TargetSession;
            var sourceSession = source;
            var currentTarget = target;
            bool targetChanged = before != null && (before.Game != target || SlotChanged(before));
            string key;
            string targetSlot = Two ? targetField.Text : ui.Text(ImportItemsDialog.SecondUnavailable);
            if (targetChanged && One) slot = ui.Text(TargetWarning) + slot;
            if (targetChanged && Two) targetSlot = ui.Text(TargetWarning) + targetSlot;
            using (var dialog = new InheritanceOverview(slot, targetSlot, Font, ui))
            {
                bool stale = Two && first != null && Enumerable.Range(0, Names.Length).Any(i =>
                    selected[i].Checked && (previews[i] == null || !previews[i].MatchesPreview(second.Globals, first.Globals)));
                string sod = ImportItemsDialog.SecondUnavailable;
                for (int i = 0; i < Names.Length; i++)
                {
                    string name = Names[i];
                    var fromRow = first == null ? null : first.Globals.Find(name);
                    var toRow = Two ? second.Globals.Find(name) : null;
                    var change = previews[i];
                    string block = One ? ImportItemsDialog.SecondUnavailable : targetChanged ? ui.Text("目標已變更或無法核對") : first == null ? unavailable :
                        change == null ? ui.Text("請重新預覽") : change.Blocked;
                    bool chosen = Two && selected[i].Checked;
                    if (stale && chosen && block == null) block = ui.Text("整批需重新核對");
                    bool applyRow = chosen && block == null;
                    bool changed = applyRow && change.Before != change.After;
                    string status = ui.Message(block) ?? (!chosen ? ui.Text("未勾選，保留草稿") : !changed ? ui.Text("已勾選，維持原值") : ui.Text(change.ActionText));
                    string note = (first == null ? slot : ui.Text("一代　") + Describe(name,fromRow,SourceRules)) +
                        (Two ? ui.Text("　　二代　") + Describe(name,toRow,TargetRules) : "") + Environment.NewLine +
                        (applyRow ? ui.Text("帶入後　") + DescribeValue(name,change.After,TargetRules) : status);
                    if (stale) note += ui.Text("　勾選資料與預覽不符，請返回重新核對。");
                    string projected = dialog.Add(name, Descriptions[i], first == null ? unavailable : ui.Text(ValueText(fromRow)),
                        second, name, changed ? WorldEntry.Format(change.After) : null, status, note,
                        chosen, changed, block != null);
                    if (name == "BD_HAVE_SOD") sod = projected;
                }
                dialog.Add(DrizztDeath, ui.Text("崔斯特死亡計數"), first == null ? unavailable : ui.Text(ValueText(first.Globals.Find(DrizztDeath))),
                    second, DrizztDeath, null, ui.Text("各代獨立，僅供對照"),
                    ui.Text("死亡次數不能辨認擊殺者。勾選帶入不會改寫死亡計數，也不會設定重逢對話。"));
                var firstItems = new ImportItemsDialog.Holdings(first, unavailable, ui);
                var secondItems = new ImportItemsDialog.Holdings(second, ImportItemsDialog.SecondUnavailable, ui);
                foreach (var item in ImportItem.Rules)
                {
                    bool shared = item.Variable == "BG1DRIZZTITEM";
                    var flag = Two ? second.Globals.Find(item.Variable) : null;
                    bool processed = flag != null && flag.ReadOnlyReason == null && ImportItem.Processed(item.Variable, flag.Value);
                    string status = shared ? ui.Text("三件共用重逢標記") : processed ? ui.Text("標為已處理，非領取證明") :
                        item.Followup == null ? ui.Text("開場另查黃金泡褲") : ui.Text("另查 ") + item.Followup;
                    string note = ui.Text("二代隊伍　") + secondItems.Describe(item.Code) + ui.Text("　只查隊員直接持有，不移動物品。");
                    if (shared) note += ui.Text("　AR0602.BCS 查三件裝備中的任一件。重逢條件須另行套用") +
                        (Two && setDrizzt.Enabled ? ui.Text("（已選 ") + (drizztChoice.SelectedIndex - 1) + ui.Text("）") : "") + ui.Text("，不在本次預計值內。");
                    else if (item.Followup != null) note += Environment.NewLine + ui.Text("預計 BD_HAVE_SOD　") + sod + ui.Text("。") + ui.ImportRoute(item);
                    else note += ui.Text("　AR0602.BCS 另查黃金泡褲，帶入四欄不會更新此標記。");
                    dialog.Add(item.Code, item.Name, firstItems.Describe(item.Code), second, item.Variable, null, status, note);
                }
                activeOverview = dialog;
                try
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK || before != TargetSession ||
                        sourceSession != source || currentTarget != target) return;
                    key = dialog.OpenKey;
                }
                finally { activeOverview = null; }
            }
            int index = Array.IndexOf(Names, key);
            if (index >= 0)
            {
                if (selected[index].Enabled && Two) selected[index].Focus();
                else if (Two) browse.Focus();
                return;
            }
            if (key == DrizztDeath) ShowDrizztDetails();
            else if (key != null) ShowItemRules(key);
        }

        private void ShowItemRules(string code = null)
        {
            if (!One && !Two) return;
            var before = target;
            string firstSlot, firstUnavailable;
            var first = FirstGameForInspection(out firstSlot, out firstUnavailable);
            var session = TargetSession;
            using (var dialog = new ImportItemsDialog(first, firstSlot, firstUnavailable,
                Two ? target : null, Two ? targetField.Text : ui.Text(ImportItemsDialog.SecondUnavailable), Font, ui))
            {
                if (code != null) dialog.SelectItem(code);
                dialog.CommitFlags = batch => Two && before == target && session == TargetSession ?
                    batch.ApplyItemFlags(session) : "目前槽已切換。請重新核對二代物品標記。";
                if (dialog.ShowDialog(this) != DialogResult.OK || target != before || !Two || session != TargetSession) return;
                if (dialog.Applied != null)
                {
                    if (Imported != null) Imported(dialog.Applied);
                    drizztChoice.SelectedIndex = 0;
                    NotifyChanged("已調整二代物品標記。物品和一代來源維持原狀。", true);
                }
                else if (InspectVariable != null && dialog.SelectedVariable != null) InspectVariable(dialog.SelectedVariable);
            }
        }

        private void ResetSource()
        {
            if (activeOverview != null) activeOverview.CancelOverview();
            refreshing = true;
            try
            {
                source = null;
                identified = false;
                sourceProblem = result = importResult = null;
                confirm.Checked = false;
                foreach (var check in selected) check.Checked = false;
            }
            finally { refreshing = false; }
        }

        private void BrowseSource()
        {
            if (!Two) return;
            var before = target;
            using (var dialog = new ReadOnlySlotDialog(GameProfile.All[0],Preferences,null,"選擇一代來源（唯讀）",Font))
                if (dialog.ShowDialog(this) == DialogResult.OK && before == target) LoadSource(dialog.SelectedPath);
        }

        private void LoadSource(string path)
        {
            if (!Two) return;
            ResetSource();
            try
            {
                string full = Path.GetFullPath(path);
                if (String.Equals(full, targetPath, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("選到目前二代目標槽。請改選一代來源。");
                if (!String.Equals(Path.GetFileName(full), "BALDUR.GAM", StringComparison.OrdinalIgnoreCase) &&
                    !String.Equals(Path.GetExtension(full), ".cloud", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("請選擇 BALDUR.GAM 或 .cloud。");
                string folder = Path.GetDirectoryName(full);
                if (GameProfile.All[0].IsKnownOtherRoot(folder))
                    throw new InvalidDataException("來源路徑屬於其他遊戲。請改選一代存檔。");
                identified = GameProfile.All[1].IsKnownOtherRoot(folder);
                source = new SaveSession(full);
            }
            catch (IOException ex) { sourceProblem = ex.Message; }
            catch (InvalidDataException ex) { sourceProblem = ex.Message; }
            catch (UnauthorizedAccessException ex) { sourceProblem = ex.Message; }
            catch (ArgumentException ex) { sourceProblem = ex.Message; }
            catch (NotSupportedException ex) { sourceProblem = ex.Message; }
            catch (System.Security.SecurityException ex) { sourceProblem = ex.Message; }
            RefreshView();
        }

        private void ApplyVariables()
        {
            if (!Two || !SourceReady) return;
            var changes = new List<ComparisonChange>();
            for (int i = 0; i < Names.Length; i++)
            {
                if (!selected[i].Checked) continue;
                var change = previews[i];
                if (change == null || !change.MatchesPreview(target.Globals, source.Game.Globals))
                {
                    string reason = change == null ? null : change.Blocked;
                    result = "這批尚未帶入。" + Names[i] + " · " + (reason ?? "資料與預覽不符，請重新核對。");
                    UpdateSelection();
                    return;
                }
                if (change.Before != change.After) changes.Add(change);
            }
            if (changes.Count == 0) return;
            var batch = new ComparisonBatch(target.Globals, changes);
            string error = batch.ApplyInheritance(TargetSession, source);
            if (error != null)
            {
                if (batch.SourceConflict)
                {
                    ResetSource();
                    sourceProblem = error;
                    RefreshView();
                }
                else
                {
                    result = error;
                    UpdateSelection();
                }
                return;
            }
            if (Imported != null) Imported(batch);
            NotifyChanged("已帶入 " + changes.Count + " 項至二代草稿。", true);
        }

        private static bool SlotChanged(SaveSession session)
        {
            try { return session.ContentChanged(); }
            catch (InvalidDataException) { return true; }
        }

        private void ApplyDrizzt()
        {
            if (!Two || !setDrizzt.Enabled) return;
            if (TargetSession != null && (TargetSession.Game != target || SlotChanged(TargetSession)))
            {
                result = "目標已變更或無法核對，請重載後再調整重逢條件。";
                UpdateSourceNote();
                return;
            }
            var original = target.Globals.Find(Drizzt);
            int next = drizztChoice.SelectedIndex - 1;
            if (next < 0 || next > 1 || (original != null && !String.IsNullOrEmpty(original.ReadOnlyReason))) return;
            target.Globals.Set(Drizzt.ToUpperInvariant(), next);
            NotifyChanged("崔斯特重逢條件已更新至二代草稿。");
        }

        private void NotifyChanged(string message, bool imported = false)
        {
            result = imported ? null : message;
            importResult = imported ? message : null;
            UpdateSelection();
            var handler = Changed;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) tips.Dispose();
            base.Dispose(disposing);
        }
    }
}
