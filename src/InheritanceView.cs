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
        private SaveSession source;
        private SaveData target;
        private bool identified, refreshing;

        internal event EventHandler Changed;
        internal event Action<string> InspectVariable;
        internal event Action<ComparisonBatch> Imported;
        internal event Action UndoBatch;
        internal Preferences Preferences { get; set; }
        internal SaveSession TargetSession { get; set; }

        internal InheritanceView()
        {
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

            AddRow(Fields(0, new[] { 156, 156 }, goal, drizztDetails, itemRules), 32);
            itemRules.Click += delegate { ShowItemRules(); };
            drizztDetails.Click += delegate { ShowDrizztDetails(); };
            AddRow(Fields(1, new[] { 98 }, ReferenceUi.Caption("目前進度"), targetField), 26);
            var sourceRow = Fields(1, new[] { 98, 128, 86 }, ReferenceUi.Caption("一代來源"), sourceField, browse, clear);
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
                var description = new LinkLabel { Text = Descriptions[i] + Environment.NewLine + key, Dock = DockStyle.Fill,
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
            var applyRow = Fields(0, new[] { 136, 100 }, ReferenceUi.Caption("帶入只更新二代草稿，按「儲存存檔」才寫入。"), apply, undo);
            AddRow(applyRow, 26);

            drizztChoice.Items.AddRange(new object[] { "選擇重逢條件", "0 · 沒有裝備紀錄", "1 · 有裝備紀錄" });
            var drizztRow = Fields(2, new[] { 183, 182, 136 }, ReferenceUi.Caption("崔斯特 · BG1DrizztItem"),
                drizztChoice, drizztPreview, setDrizzt);
            AddRow(drizztRow, 28);
            AddRow(drizztHelp, 36);
            AddRow(evidence, 42);

            browse.Click += delegate { BrowseSource(); };
            clear.Click += delegate { ResetSource(); RefreshView(); };
            confirm.CheckedChanged += delegate { SelectionChanged(); };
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
            RefreshView();
        }

        private static Dictionary<string, StoryRule> LegacyRules(string game)
        {
            return StoryCatalog.Story(game).Where(rule => Names.Contains(rule.Key)).ToDictionary(rule => rule.Key);
        }

        internal void BatchStatus(bool canUndo)
        {
            undo.Enabled = canUndo;
            if (canUndo || importResult == null) return;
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
                BatchStatus(false);
            }
            gameId = id;
            target = game;
            targetPath = path;
            RefreshView();
        }

        private bool One { get { return gameId == "BGEE" && target != null; } }
        private bool Two { get { return gameId == "BG2EE" && target != null; } }
        private bool SourceReady { get { return source != null && (identified || confirm.Checked); } }

        private void RefreshView()
        {
            bool one = One, two = Two;
            itemRules.Enabled = drizztDetails.Enabled = one || two;
            body.SuspendLayout();
            refreshing = true;
            try
            {
                goal.Text = one ? "跨代繼承 · 查看一代進度的原版繼承值與隊伍裝備" :
                    two ? "跨代繼承 · 將原版繼承欄位帶入目前二代進度" :
                    target == null ? "請先選擇《柏德之門 1／2：加強版》的存檔槽。" : "跨代繼承適用於《柏德之門 1／2：加強版》。";
                targetField.Text = !one && !two ? "" : String.IsNullOrEmpty(targetPath) ?
                    (one ? "上方選取的一代存檔槽" : "上方選取的二代存檔槽") : targetPath;
                currentHeading.Text = two ? "二代目前值" : "一代目前值";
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
                ShowRow(6, two ? 26 : 0);
                ShowRow(7, two ? 28 : 0);
                ShowRow(8, two ? 36 : 0);
                ShowRow(9, one || two ? 74 : 0);
                body.Height = body.Padding.Vertical + (int)body.RowStyles.Cast<RowStyle>().Sum(r => r.Height);
                evidence.Text = one ? InventoryEvidence(target) : two ?
                    (source == null ? "黃金泡褲（MISC47／BG1Pantaloons）與《龍矛圍城》（BDSODIMP）由各自的開場腳本處理。"
                        : InventoryEvidence(source.Game)) : "";
                drizztHelp.Text = "二代開場如果持有崔斯特的任一件裝備，可能把 0 改回 1。這個值是重逢條件之一，已發生的對話不會重播。";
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
            var sourceStatus = source == null ? "選擇一代來源，或點選下方欄位名稱手動調整目前值。"
                : !SourceReady ? "這個路徑無法辨識遊戲，請核對上方來源。"
                : "一代來源已就緒（唯讀）。來源缺值的欄位會保留二代現值。";
            sourceNote.Text = (Two ? target.Globals.InsertError : null) ?? sourceProblem ?? result ?? importResult ?? sourceStatus;
        }

        private void UpdateSelection()
        {
            if (refreshing) return;
            bool two = Two;
            UpdateSourceNote();
            bool changed = false;
            var currentRules = two ? TargetRules : SourceRules;
            for (int i = 0; i < Names.Length; i++)
            {
                string name = Names[i];
                var input = source == null ? null : source.Game.Globals.Find(name);
                var output = target == null ? null : target.Globals.Find(name);
                var change = two && SourceReady ? new ComparisonChange(new WorldEntry(name, output, input, true, null), null, target.Globals) : null;
                previews[i] = change;
                selected[i].Enabled = change != null && change.Blocked == null;
                from[i].Text = source == null ? "—" : SourceReady ? Describe(name, input, SourceRules) : ValueText(input);
                current[i].Text = Describe(name, output, currentRules);
                after[i].Text = "—";
                if (selected[i].Checked && change != null && change.Blocked == null)
                {
                    string status = change.Before == change.After ? "維持目前值" : change.Pending ? "取代草稿" : null;
                    after[i].Text = (status == null ? "" : status + Environment.NewLine) + DescribeValue(name, change.After, TargetRules);
                    changed |= change.Before != change.After;
                }
                tips.SetToolTip(selected[i], change == null ? null : change.Blocked);
                tips.SetToolTip(from[i], input == null ? from[i].Text : input.ReadOnlyReason ?? from[i].Text);
                tips.SetToolTip(current[i], output == null ? current[i].Text : output.ReadOnlyReason ?? current[i].Text);
                tips.SetToolTip(after[i], after[i].Text);
            }
            apply.Enabled = two && changed;

            var drizzt = target == null ? null : target.Globals.Find(Drizzt);
            string drizztBlock = drizzt == null ? (two ? target.Globals.InsertError : null) : drizzt.ReadOnlyReason;
            int next = drizztChoice.SelectedIndex - 1;
            drizztChoice.Enabled = two && String.IsNullOrEmpty(drizztBlock);
            drizztPreview.Text = two && next >= 0 && drizztChoice.Enabled ?
                ValueText(drizzt) + " → " + next.ToString(CultureInfo.InvariantCulture) : "目前 " + ValueText(drizzt);
            if (two && !String.IsNullOrEmpty(drizztBlock)) drizztPreview.Text = "唯讀 · " + ValueText(drizzt);
            tips.SetToolTip(drizztPreview, drizztBlock);
            setDrizzt.Enabled = drizztChoice.Enabled && next >= 0 && (drizzt == null || drizzt.Value != next);
        }

        private static string ValueText(GlobalVariable variable)
        {
            if (variable == null) return "未記錄";
            if (variable.ReadOnlyReason != null) return "無法判讀";
            if (variable.Changed && !variable.Value.HasValue) return "待刪除";
            return variable.Value.HasValue ? variable.Value.Value.ToString(CultureInfo.InvariantCulture) : "不可讀";
        }

        private static string Describe(string name, GlobalVariable entry, Dictionary<string, StoryRule> rules)
        {
            if (entry == null || entry.ReadOnlyReason != null) return ValueText(entry);
            if (!entry.Changed) return DescribeValue(name, entry.Value, rules);
            return "已存 " + DescribeValue(name, entry.Original, rules) + Environment.NewLine +
                "草稿 " + (entry.Value.HasValue ? DescribeValue(name, entry.Value, rules) : "待刪除");
        }

        private static string DescribeValue(string name, int? value, Dictionary<string, StoryRule> rules)
        {
            StoryRule rule;
            if (rules.TryGetValue(name, out rule)) return rule.Describe(value);
            return WorldEntry.Format(value) + (value.HasValue ? "  ·  未對照" : "");
        }

        internal static HashSet<string> HeldItems(SaveData save, out bool unreadable)
        {
            var held = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            unreadable = false;
            foreach (Actor actor in save.Actors)
            {
                try
                {
                    foreach (InventoryEntry item in new Inventory(actor.Creature).Entries.Where(item => item.Slots.Count != 0))
                        held.Add(item.Code);
                }
                catch (InvalidDataException) { unreadable = true; }
            }
            return held;
        }

        private static string InventoryEvidence(SaveData save)
        {
            bool unreadable;
            var held = HeldItems(save,out unreadable);
            var items = ImportItem.Rules.Take(4).Select(item => item.Name + "（" + item.Code + "）" +
                (held.Contains(item.Code) ? "持有" : unreadable ? "無法完整核對" : "未發現"));
            return "崔斯特死亡計數　" + ValueText(save.Globals.Find(DrizztDeath)) +
                "。缺少紀錄無法判定生死，有計數也無法判定擊殺者。" + Environment.NewLine +
                "一代隊伍裝備　" + String.Join("　", items);
        }

        private void ShowDrizztDetails()
        {
            if (!One && !Two) return;
            SaveData first = One ? target : null;
            string firstSlot = One ? targetField.Text : "未選一代來源";
            string firstUnavailable = "未選一代來源";
            if (Two && source != null)
            {
                firstSlot = source.Target;
                if (!SourceReady)
                    firstSlot += "（待確認為一代來源）";
                else if (SourceChanged())
                    firstSlot += "（來源已變更或無法核對，請重新選擇）";
                else
                    first = source.Game;
                firstUnavailable = "未能核對";
            }
            else if (Two && sourceProblem != null)
            {
                firstSlot = sourceProblem;
                firstUnavailable = "未能核對";
            }

            using (var dialog = new DrizztDialog(first, firstSlot, firstUnavailable,
                Two ? target : null, Two ? targetField.Text : "未選二代目標", Font))
                dialog.ShowDialog(this);
        }

        private void ShowItemRules()
        {
            if (!One && !Two) return;
            var before = target;
            var first = One ? target : SourceReady ? source.Game : null;
            bool unreadable = false;
            var held = first == null ? null : HeldItems(first,out unreadable);
            using (var dialog = new Form { Name = "ImportItems", Text = "跨代物品條件", StartPosition = FormStartPosition.CenterParent,
                ClientSize = new Size(830,555), MinimumSize = new Size(715,370), Font = Font, Padding = new Padding(12) })
            {
                var layout = ReferenceUi.Table();
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute,58));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute,40));
                layout.Controls.Add(ReferenceUi.Caption("只核對一代隊伍直接持有的裝備與背包。二代開場另檢查物品，《龍矛圍城》另需 BD_HAVE_SOD = 1。\r\n標記無法證明已領取物品。查閱或調整變數都不會搬移物品。"),0,0);
                var table = BagLayout.Grid("跨代物品條件",new[] { "物品", "代碼", "一代持有", "二代開場標記", "二代草稿" },
                    new[] { 25,16,15,28,16 });
                table.Name = "ImportItemsList";
                foreach (var item in ImportItem.Rules)
                    table.Rows.Add(item.Name,item.Code,held == null ? "未選來源" :
                        held.Contains(item.Code) ? "持有" : unreadable ? "未能核對" : "未發現",
                        item.Variable, Two ? ValueText(target.Globals.Find(item.Variable)) : "未選目標");
                layout.Controls.Add(table,0,1);
                var jump = ReferenceUi.Button("查看選定的二代變數","InspectImportKey",true);
                var close = ReferenceUi.Button("關閉","CloseItems");
                close.DialogResult = DialogResult.Cancel;
                jump.Enabled = Two;
                jump.DialogResult = DialogResult.OK;
                dialog.CancelButton = close;
                layout.Controls.Add(Fields(0,new[] { 132 },jump,close),0,2);
                dialog.Controls.Add(layout);
                if (dialog.ShowDialog(this) == DialogResult.OK && target == before && Two && InspectVariable != null &&
                    table.CurrentRow != null) InspectVariable((string)table.CurrentRow.Cells[3].Value);
            }
        }

        private void ResetSource()
        {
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

        private bool SourceChanged()
        {
            try { return source.ContentChanged(); }
            catch (InvalidDataException) { return true; }
        }

        private void ApplyDrizzt()
        {
            if (!Two || !setDrizzt.Enabled) return;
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
