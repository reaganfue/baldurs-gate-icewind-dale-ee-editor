using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed class StoryView : UserControl
    {
        readonly bool npc;
        readonly TextBox search = new TextBox { Dock = DockStyle.Fill };
        readonly ComboBox category = BagLayout.Choices("分類"), state = BagLayout.Choices("紀錄狀態"),
            options = BagLayout.Choices("要套用的條件");
        readonly DataGridView list;
        readonly Label title = ReferenceUi.Caption(""), preview = ReferenceUi.Caption(""), summary = ReferenceUi.Caption("");
        readonly TextBox key = new TextBox { Dock = DockStyle.Fill, ReadOnly = true, BackColor = Color.White },
            info = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, BorderStyle = BorderStyle.None,
                BackColor = ReferenceUi.Paper, ScrollBars = ScrollBars.Vertical };
        readonly Button apply, undo, raw, references, relatedButton, compare, clearComparison;
        readonly Button bring, revertBatch, progress, dialogues;
        readonly Button browse;
        readonly List<StoryRule> rows = new List<StoryRule>(), shown = new List<StoryRule>();
        SaveData data;
        GlobalVariables comparison;
        string comparisonSlot;
        ResourceCatalog catalog;
        WorldReferences index;
        string game;
        bool busy, canRead;
        internal event Action<string> Changed, Inspect;
        internal event Action<StoryRule> Related;
        internal event Action Sources, Compare, ClearComparison, Bring, UndoBatch, Review, SearchDialogue;
        internal event Action<string> Browse;

        readonly UiLanguage ui;
        internal StoryView(bool deaths,UiLanguage ui)
        {
            this.ui=ui;
            npc = deaths;
            string prefix = npc ? "Npc" : "Story";
            Dock = DockStyle.Fill;
            Name = prefix + "View";
            BackColor = Color.White;
            Padding = new Padding(6);
            list = BagLayout.Grid(npc ? "人物死亡紀錄" : "劇情條件", npc ?
                new[] { "人物或生物", "腳本代號", "計數", "對照" } : new[] { "劇情與人物", "目前條件", "值", "對照" },
                npc ? new[] { 47, 34, 19, 19 } : new[] { 48, 34, 18, 18 });
            list.Columns[3].Visible = false;
            list.Name = prefix+"List";
            list.VirtualMode = true;
            list.RowTemplate.MinimumHeight = list.RowTemplate.Height;
            list.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            list.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.DisplayedCellsExceptHeaders;
            list.CellValueNeeded += Display;
            list.CellFormatting += delegate(object sender, DataGridViewCellFormattingEventArgs e) {
                if (data == null || e.RowIndex < 0 || e.RowIndex >= shown.Count || e.ColumnIndex < 2) return;
                string name = shown[e.RowIndex].Key;
                var local = data.Globals.Find(name);
                if (e.ColumnIndex == 2 && ChangedRow(local)) e.CellStyle.BackColor = ReferenceUi.Gold;
                if (e.ColumnIndex == 3 && comparison != null && WorldEntry.Different(local,comparison.Find(name)))
                    e.CellStyle.BackColor = Color.LightCyan;
            };
            search.Name = prefix+"Search";
            search.AccessibleName = npc ? "搜尋人物名稱或腳本代號" : "搜尋劇情、人物、代碼或來源";
            state.Name = prefix+"State";
            category.Name = prefix+"Category";
            options.Name = prefix+"Choice";
            options.DropDownWidth = 550;
            options.DropDownHeight = 305;
            key.Name = prefix+"Key";
            key.AccessibleName = "變數代碼";
            info.Name = prefix+"Info";
            info.AccessibleName = "選項、相關紀錄與依據";
            preview.Name = prefix+"Preview";
            summary.Name = prefix+"Summary";
            apply = ReferenceUi.Button("套用草稿",prefix+"Apply",true);
            undo = ReferenceUi.Button("復原",prefix+"Undo");
            raw = ReferenceUi.Button("原始變數",prefix+"Raw");
            references = ReferenceUi.Button("查看引用",prefix+"Sources");
            relatedButton = ReferenceUi.Button("相關紀錄…",prefix+"Related");
            compare = ReferenceUi.Button("比較存檔…",prefix+"Compare");
            clearComparison = ReferenceUi.Button("結束比較",prefix+"ClearCompare");
            bring = ReferenceUi.Button("帶入差異…",prefix+"Bring");
            progress = ReferenceUi.Button("檢查進度…",prefix+"Progress");
            dialogues = ReferenceUi.Button("搜尋對話…",prefix+"Dialogues");
            browse=npc ? ReferenceUi.Button("個人履歷…","NpcProfile",true) :
                ReferenceUi.Button("任務流程…","StoryFlow",true);
            revertBatch = ReferenceUi.Button("復原帶入",prefix+"RevertBatch");
            state.Items.AddRange(new[] { "全部紀錄", "已記錄", "未記錄", "已修改" });
            if (npc) state.Items.Add("計數大於零");
            state.SelectedIndex = 0;
            Controls.Add(LayoutPanel());
            ui.BindCaptions(this);
            ui.Format(state);
            ui.Format(category);
            ui.Format(options);
            ui.Observe(this,delegate {
                busy=true;
                try
                {
                    UiLanguage.RefreshLabels(category);
                    UiLanguage.RefreshLabels(state);
                    UiLanguage.RefreshLabels(options);
                }
                finally {busy=false;}
                list.Invalidate();
                UpdateSummary();
                RefreshInfo();
                Preview();
            });
            list.CurrentCellChanged += delegate { if (!busy) Details(); };
            search.TextChanged += delegate { if (!busy) Filter(search.Text.Trim()); };
            state.SelectedIndexChanged += delegate { if (!busy) Filter(SelectedKey); };
            category.SelectedIndexChanged += delegate { if (!busy) Filter(SelectedKey); };
            options.SelectedIndexChanged += delegate { if (!busy) Preview(); };
            apply.Click += delegate { UpdateDraft(false); };
            undo.Click += delegate { UpdateDraft(true); };
            raw.Click += delegate { if (Selected != null && Inspect != null) Inspect(Selected.Key); };
            references.Click += delegate { if (Selected != null && Sources != null) Sources(); };
            dialogues.Click += delegate { if (SearchDialogue != null) SearchDialogue(); };
            browse.Click += delegate { if (Browse!=null) Browse(SelectedKey); };
            relatedButton.Click += delegate { if (Selected != null && Related != null) Related(Selected); };
            compare.Click += delegate { if (Compare != null) Compare(); };
            clearComparison.Click += delegate { if (ClearComparison != null) ClearComparison(); };
            bring.Click += delegate { if (Bring!=null) Bring(); };
            progress.Click += delegate { if (Review!=null) Review(); };
            revertBatch.Click += delegate { if (UndoBatch!=null) UndoBatch(); };
        }

        static TableLayoutPanel Columns(params int[] widths)
        {
            var table = ReferenceUi.Table(widths.Length);
            foreach (int width in widths)
                table.ColumnStyles.Add(width == 0 ? new ColumnStyle(SizeType.Percent,100) : new ColumnStyle(SizeType.Absolute,width));
            return table;
        }

        Control LayoutPanel()
        {
            var body = Columns(0);
            body.RowStyles.Add(new RowStyle(SizeType.Absolute,36));
            body.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute,34));
            var bar = Columns(76,0,npc ? 1 : 138,135,112,97);
            bar.Controls.Add(ReferenceUi.Caption("搜尋"),0,0);
            bar.Controls.Add(search,1,0);
            category.Visible = !npc;
            bar.Controls.Add(category,2,0);
            bar.Controls.Add(state,3,0);
            bar.Controls.Add(compare,4,0);
            bar.Controls.Add(clearComparison,5,0);
            body.Controls.Add(bar,0,0);
            var split = ReferenceUi.Table(2);
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,52));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,48));
            split.Controls.Add(list,0,0);

            var panel = Columns(0);
            panel.Padding = new Padding(7,5,7,2);
            panel.Margin = new Padding(5,3,3,3);
            panel.BackColor = ReferenceUi.Paper;
            foreach (int height in new[] { 29,31,0,31,23,36 })
                panel.RowStyles.Add(height == 0 ? new RowStyle(SizeType.Percent,100) : new RowStyle(SizeType.Absolute,height));
            title.ForeColor = Color.White;
            title.BackColor = ReferenceUi.Plum;
            title.AutoEllipsis = true;
            title.Padding = new Padding(5,0,0,0);
            var heading = Columns(0,110);
            heading.Controls.Add(title,0,0);
            heading.Controls.Add(relatedButton,1,0);
            panel.Controls.Add(heading,0,0);
            panel.Controls.Add(key,0,1);
            panel.Controls.Add(info,0,2);
            panel.Controls.Add(options,0,3);
            preview.AutoEllipsis = true;
            panel.Controls.Add(preview,0,4);
            var buttons = Columns(0,63,92,92);
            buttons.Controls.Add(apply,0,0);
            buttons.Controls.Add(undo,1,0);
            buttons.Controls.Add(raw,2,0);
            buttons.Controls.Add(references,3,0);
            panel.Controls.Add(buttons,0,5);
            split.Controls.Add(panel,1,0);
            body.Controls.Add(split,0,1);
            summary.AutoEllipsis = true;
            summary.ForeColor = ReferenceUi.Muted;
            var footer = Columns(0,112,115,112,115,109);
            footer.Controls.Add(summary,0,0);
            footer.Controls.Add(browse,1,0);
            footer.Controls.Add(dialogues,2,0);
            footer.Controls.Add(progress,3,0);
            footer.Controls.Add(bring,4,0);
            footer.Controls.Add(revertBatch,5,0);
            body.Controls.Add(footer,0,2);
            return body;
        }

        internal void BatchStatus(bool canBring,bool canUndo,string undoText)
        {
            bring.Enabled=canBring && game!="IWDEE";
            revertBatch.Enabled=canUndo && game!="IWDEE";
            revertBatch.AccessibleName=revertBatch.Text=undoText;
        }

        internal void SetContext(string id,SaveData save,ResourceCatalog resources,StoryRule[] story,
            GlobalVariables other,string otherSlot)
        {
            bool switched = data != save || game != id;
            bool comparing = comparison != other;
            if (!switched && !comparing && catalog == resources && rows.Count != 0) return;
            string previous = switched ? null : SelectedKey;
            game = id;
            data = save;
            browse.Enabled = data!=null;
            catalog = resources;
            comparison = other;
            comparisonSlot = other == null ? null : otherSlot;
            busy = true;
            try
            {
                if (switched)
                {
                    search.Clear();
                    state.SelectedIndex = 0;
                }
                if (comparing)
                {
                    if (comparison == null)
                    {
                        if (DifferencesOnly) state.SelectedIndex = 0;
                        state.Items.Remove(WorldEntry.Differences);
                    }
                    else
                    {
                        if (!state.Items.Contains(WorldEntry.Differences)) state.Items.Add(WorldEntry.Differences);
                        state.SelectedItem = WorldEntry.Differences;
                    }
                    list.Columns[3].Visible = comparison != null;
                }
                progress.Enabled = compare.Enabled = data != null;
                clearComparison.Enabled = comparison != null;
                rows.Clear();
                if (data != null)
                {
                    if (npc) rows.AddRange(StoryCatalog.Npcs(game,data,catalog,comparison));
                    else rows.AddRange(story);
                }
                string last = switched ? null : category.SelectedItem as string;
                category.Items.Clear();
                category.Items.Add("所有分類");
                if (!npc) category.Items.AddRange(rows.Select(r=>r.Category).Distinct().ToArray());
                category.SelectedIndex = Math.Max(0,category.Items.IndexOf(last ?? ""));
                search.Enabled = category.Enabled = state.Enabled = data != null;
            }
            finally { busy = false; }
            Filter(previous);
        }
        internal void RefreshDraft(string name)
        {
            if (data == null) return;
            if (npc && (name == null || name.StartsWith(StoryCatalog.Death,StringComparison.OrdinalIgnoreCase)))
            {
                rows.Clear();
                rows.AddRange(StoryCatalog.Npcs(game,data,catalog,comparison));
            }
            Filter(SelectedKey);
        }
        internal StoryRule[] AllRules() { return rows.ToArray(); }
        internal StoryRule FindRule(string name)
        {
            return rows.FirstOrDefault(r=>String.Equals(r.Key,name,StringComparison.OrdinalIgnoreCase));
        }
        internal bool HasRule(string name) { return FindRule(name)!=null; }
        internal void OpenRule(string name)
        {
            busy = true;
            state.SelectedIndex = 0;
            category.SelectedIndex = 0;
            search.Text = name;
            busy = false;
            Filter(name);
        }
        internal void SourceStatus(bool available,bool scanning,WorldReferences referencesIndex)
        {
            canRead = available && !scanning;
            dialogues.Enabled = canRead && data!=null;
            dialogues.AccessibleName=dialogues.Text=ui.Text(scanning ? "查詢中…" : "搜尋對話…");
            references.AccessibleName=references.Text=ui.Text(scanning ? "查詢中…" : "查看引用");
            references.Enabled = canRead && Selected != null;
            if (index != referencesIndex)
            {
                index = referencesIndex;
                RefreshInfo();
            }
        }
        StoryRule Selected { get {
            int index = list.CurrentCell == null ? -1 : list.CurrentCell.RowIndex;
            return index < 0 || index >= shown.Count ? null : shown[index];
        } }
        internal string SelectedKey { get { return Selected == null ? null : Selected.Key; } }

        static bool Contains(string source,string query)
        {
            return source.IndexOf(query,StringComparison.OrdinalIgnoreCase) >= 0;
        }
        static bool ChangedRow(GlobalVariable item) { return item != null && item.Changed; }
        bool DifferencesOnly { get { return (string)state.SelectedItem == WorldEntry.Differences; } }

        void Filter(string select)
        {
            busy = true;
            try
            {
                string original = search.Text.Trim();
                string q = StoryCatalog.Query(original);
                string group = category.SelectedItem as string;
                bool differences = comparison != null && DifferencesOnly;
                list.RowCount = 0;
                shown.Clear();
                foreach (var rule in rows)
                {
                    if (category.SelectedIndex > 0 && rule.Category != group) continue;
                    var value = data.Globals.Find(rule.Key);
                    if (state.SelectedIndex == 1 && (value == null || !value.Value.HasValue)) continue;
                    if (state.SelectedIndex == 2 && value != null && value.Value.HasValue) continue;
                    if (state.SelectedIndex == 3 && !ChangedRow(value)) continue;
                    if (npc && state.SelectedIndex == 4 && (value == null || value.ReadOnlyReason != null || !(value.Value > 0))) continue;
                    if (differences && !WorldEntry.Different(value,comparison.Find(rule.Key))) continue;
                    if (q.Length == 0 || Contains(rule.Key,original) || UiLanguage.Matches(rule.Title,q) ||
                        (!npc && (Contains(rule.Sources,original) || rule.Choices.Any(c => UiLanguage.Matches(c.Label,q)))))
                        shown.Add(rule);
                }
                list.RowCount = shown.Count;
                if (shown.Count != 0)
                {
                    int selected = shown.FindIndex(rule => String.Equals(rule.Key,select,StringComparison.OrdinalIgnoreCase) ||
                        (npc && String.Equals(rule.Key,StoryCatalog.Death + select,StringComparison.OrdinalIgnoreCase)));
                    if (selected < 0 && q.Length > 0) selected = shown.FindIndex(rule => rule.Title == q);
                    list.CurrentCell = list.Rows[Math.Max(0,selected)].Cells[0];
                }
                UpdateSummary();
            }
            finally { busy = false; }
            Details();
        }
        void UpdateSummary()
        {
                summary.Text = ui.English ? (data==null ? "Select a save first." : shown.Count+" / "+rows.Count+
                    (comparison!=null ? " · Compare: "+comparisonSlot : npc ? " · Counts do not revive NPCs." : " · Changes are drafts until saved.")) :
                    data == null ? "請先在上方選擇存檔。" : "顯示 " + shown.Count + " / " + rows.Count + " 筆　" +
                    (comparison != null ? "唯讀對照　" + comparisonSlot + "　｜　淡藍色標示不同或無法判讀的紀錄。" :
                    npc ? catalog == null ? "載入圖鑑後可查更多人物。修改計數不會復活角色。" :
                        "未記錄無法判定生死。共用代號的生物會共用計數。" :
                        "「套用草稿」調整單筆。「相關紀錄…」可一起調整多筆。模組可能改寫條件。");
        }

        string ValueText(GlobalVariable row)
        {
            if (row == null) return ui.Text("未記錄");
            if (row.ReadOnlyReason != null) return ui.Text("無法判讀");
            return row.Value.HasValue ? WorldEntry.Format(row.Value) : ui.Text("待刪除");
        }
        void Display(object sender,DataGridViewCellValueEventArgs e)
        {
            if (data == null || e.RowIndex < 0 || e.RowIndex >= shown.Count) return;
            var rule = shown[e.RowIndex];
            var row = data.Globals.Find(rule.Key);
            if (e.ColumnIndex == 0) e.Value = ui.Caption(rule.Title);
            else if (e.ColumnIndex == 3) e.Value = comparison == null ? "" : ValueText(comparison.Find(rule.Key));
            else if (e.ColumnIndex == 2) e.Value = ValueText(row);
            else if (npc) e.Value = rule.Key.Substring(StoryCatalog.Death.Length);
            else if (row == null || row.ReadOnlyReason != null || !row.Value.HasValue) e.Value = "—";
            else e.Value = ui.Text(rule.Label(row.Value) ?? "未對照");
        }

        string Blocked(StoryRule rule,GlobalVariable row)
        {
            if (rule.GuideOnly) return "攻略只供查閱。可從「任務流程」查看條件與對話原文。";
            if (row != null) return row.ReadOnlyReason;
            var other = comparison == null ? null : comparison.Find(rule.Key);
            return data.Globals.InsertError ?? GlobalVariables.NameError(rule.Key) ??
                (other == null || other.ReadOnlyReason == null ? null : "對照檔無法判讀，已停用新增。");
        }
        string Describe(StoryRule rule,GlobalVariable row)
        {
            return row == null || row.ReadOnlyReason != null || !row.Value.HasValue ? ValueText(row) : ui.Describe(rule,row.Value);
        }
        void RefreshInfo()
        {
            var rule = Selected;
            var row = rule == null ? null : data.Globals.Find(rule.Key);
            var reason = rule == null ? null : Blocked(rule,row);
            title.Text = ui.Caption(rule == null ? "沒有符合的紀錄" : rule.Title);
            key.Text = rule == null ? "" : rule.Key;
            if (rule == null) info.Text = ui.English ? (data==null ? "Select a save." : "Try a different search or filter.") :
                data == null ? "請先選擇存檔。" :
                DifferencesOnly ? "找不到符合篩選的差異。切到「全部紀錄」可查看相同的值，選「已修改」可復原草稿。" :
                "請試試其他關鍵字或紀錄狀態。";
            else
            {
                string related = String.Join("　",rule.Related.Select(name => name + " = " + ValueText(data.Globals.Find(name))));
                var missing = StoryCatalog.MissingSources(rule,index);
                var other = comparison == null ? null : comparison.Find(rule.Key);
                info.Text = ui.English ? (reason==null ? "" : ui.Message(reason)+"\r\n")+ui.Compare(rule,data.Globals,comparison)+
                    (comparison!=null && !WorldEntry.CanCompare(row,other) ? "\r\nCannot compare reliably." : "")+
                    "\r\n"+ui.Text(rule.Description)+(related=="" ? "" : "\r\nRelated: "+related)+"\r\nSources: "+ui.Sources(rule.Sources)+
                    (missing==null ? "" : missing.Length==0 ? "\r\nAll listed sources found." :
                    "\r\nDirect references not found: "+String.Join(", ",missing)+". Check your version and mods.") :
                    (reason == null ? "" : reason+"\r\n") + "目前　" + Describe(rule,row) +
                    (ChangedRow(row) ? "　原值 " + WorldEntry.Format(row.Original) : "") + "\r\n" +
                    (comparison == null ? "" : "對照　" + Describe(rule,other) +
                        (WorldEntry.CanCompare(row,other) ? "" : "　無法可靠比較") + "\r\n") +
                    (missing != null && missing.Length != 0 ? "本機未核對到 " + String.Join("、",missing) +
                        " 的直接引用。請檢查版本、模組或索引範圍。\r\n" : "") +
                    (npc ? rule.Title + "　" : "") + rule.Description +
                    (related == "" ? "" : "\r\n相關　" + related) + "\r\n依據　" + rule.Sources +
                    (missing != null && missing.Length == 0 ? "\r\n本機已找到全部列出來源的直接引用，細節請按「查看引用」。" : "");
            }
            info.Select(0,0);
            info.ScrollToCaret();
        }
        void Details()
        {
            var rule = Selected;
            var row = rule == null ? null : data.Globals.Find(rule.Key);
            var reason = rule == null ? null : Blocked(rule,row);
            RefreshInfo();
            busy = true;
            options.BeginUpdate();
            try
            {
                options.Items.Clear();
                options.Items.Add(rule!=null && rule.GuideOnly ? "攻略只供查閱" : "選擇要設定的" + (npc ? "死亡計數" : "劇情條件"));
                if (rule != null) options.Items.AddRange(rule.EditableChoices);
                options.SelectedIndex = 0;
            }
            finally { options.EndUpdate(); busy = false; }
            options.Enabled = rule != null && reason == null && rule.EditableChoices.Length > 0;
            undo.Enabled = rule!=null && !rule.GuideOnly && ChangedRow(row);
            relatedButton.Enabled = rule != null && StoryCatalog.RelatedKeys(rule).Any();
            references.Enabled = rule != null && canRead;
            raw.Enabled = rule != null && !rule.GuideOnly;
            Preview();
        }
        void Preview()
        {
            var rule = Selected;
            var pick = options.SelectedItem as StoryChoice;
            var row = rule == null ? null : data.Globals.Find(rule.Key);
            apply.Enabled = pick != null && options.Enabled && rule != null && rule.EditableChoices.Contains(pick) &&
                (row == null || row.Value != pick.Value);
            if(rule!=null && rule.GuideOnly)
            {
                preview.ForeColor=ReferenceUi.Ink;
                preview.Text=ui.Text("從任務流程開啟「下一步攻略」。");
                return;
            }
            int? next = pick != null ? (int?)pick.Value : row == null ? null : row.Value;
            string note = npc || rule == null || (row != null && row.ReadOnlyReason != null) ? null :
                StoryCatalog.Overlap(rule.Key,next,data.Globals);
            if (apply.Enabled && row!=null &&
                (ImportItem.Processed(rule.Key,row.Value) || ImportItem.Processed(rule.Key,row.Original)))
                note = "覆蓋已處理標記可能重複配置物品";
            preview.ForeColor = note == null ? ReferenceUi.Ink : Color.Firebrick;
            string delta = pick == null ? "" : ValueText(row) + " → " + pick.Value + "　";
            preview.Text = rule == null ? "" : delta + (note != null ? ui.Text(note) + (ui.English ? " – check before applying." : "，請核對。") :
                ui.Text(pick == null ? "只更新草稿，儲存後請重新讀檔。" : apply.Enabled ? "只調整此欄位" : "與目前相同"));
        }
        void UpdateDraft(bool revert)
        {
            var rule = Selected;
            if (rule == null || data == null || key.Text != rule.Key) return;
            var row = data.Globals.Find(rule.Key);
            if (Blocked(rule,row) != null) return;
            if (revert)
            {
                if (!ChangedRow(row)) return;
                data.Globals.Revert(rule.Key);
            }
            else
            {
                var choice = options.SelectedItem as StoryChoice;
                if (choice == null || !rule.EditableChoices.Contains(choice) || (row != null && row.Value == choice.Value)) return;
                data.Globals.Set(rule.Key,choice.Value);
            }
            if (Changed != null) Changed(rule.Key);
        }
    }
}
