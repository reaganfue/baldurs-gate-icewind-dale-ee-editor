using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed class ComparisonDialog : Form
    {
        readonly GlobalVariables current;
        readonly List<ComparisonChange> changes = new List<ComparisonChange>();
        readonly HashSet<ComparisonChange> selected = new HashSet<ComparisonChange>();
        readonly ComboBox group = BagLayout.Choices("差異類別");
        readonly TextBox search = new TextBox { Name="ComparisonSearch", AccessibleName="搜尋名稱或代碼", Dock=DockStyle.Fill };
        readonly Label status = ReferenceUi.Caption(""), heading = ReferenceUi.Caption("");
        readonly TextBox detail = new TextBox { Name="ComparisonDetail", Multiline=true, ReadOnly=true, Dock=DockStyle.Fill,
            ScrollBars=ScrollBars.Vertical, BorderStyle=BorderStyle.None, BackColor=ReferenceUi.Paper };
        readonly DataGridView table = BagLayout.Grid("兩槽差異",
            new[] { "項目", "變數代碼", "目前草稿", "對照值", "動作" },new[] { 29,29,15,15,12 });
        readonly Button toggle = ReferenceUi.Button("勾選此筆","ToggleDifference"),
            preview = ReferenceUi.Button("預覽已選","PreviewDifferences",true),
            back = ReferenceUi.Button("返回選取","BackToDifferences"),
            apply = ReferenceUi.Button("套用至草稿","ApplyDifferences",true);
        readonly ToolTip tips = new ToolTip();
        bool reviewing, binding;
        internal Func<ComparisonBatch,string> Commit;
        internal ComparisonBatch Applied { get; private set; }

        readonly UiLanguage ui;
        internal ComparisonDialog(Font font,SaveSession target,SaveSession source,IEnumerable<WorldEntry> rows,
            StoryRule[] rules,string initialGroup,string focus,UiLanguage language=null)
        {
            ui=language ?? new UiLanguage();
            Font = font;
            Name = "ComparisonDialog";
            Text = "帶入同款遊戲的存檔差異";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(925,558);
            MinimumSize = new Size(766,468);
            BackColor = Color.White;
            ForeColor = ReferenceUi.Ink;
            MinimizeBox = false;
            current = target.Game.Globals;
            var known = rules.ToDictionary(r=>r.Key,StringComparer.OrdinalIgnoreCase);
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in rows)
            {
                if (!row.Differs || !seen.Add(row.Name)) continue;
                StoryRule rule;
                known.TryGetValue(row.Name,out rule);
                changes.Add(new ComparisonChange(row,rule,current));
            }
            var body = ReferenceUi.Table();
            body.Padding = new Padding(12);
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach (int height in new[] { 35,41,0,73,49,37 })
                body.RowStyles.Add(height==0 ? new RowStyle(SizeType.Percent,100) : new RowStyle(SizeType.Absolute,height));
            var paths = ReferenceUi.Table(2);
            for (int i=0; i<2; i++)
            {
                paths.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
                var slot = i==0 ? target : source;
                var label = ReferenceUi.Caption((ui.English ? (i==0 ? "  Current  " : "  Source (read only)  ") : i==0 ? "  目前槽　" : "  唯讀對照　") +
                    Path.GetFileName(slot.Cloud ? slot.Target : Path.GetDirectoryName(slot.Target)));
                label.BackColor = i==0 ? ReferenceUi.Plum : ReferenceUi.Paper;
                label.ForeColor = i==0 ? Color.White : ReferenceUi.Ink;
                label.AutoEllipsis = true;
                tips.SetToolTip(label,slot.Target);
                paths.Controls.Add(label,i,0);
            }
            body.Controls.Add(paths,0,0);
            var bar = ReferenceUi.Table(4);
            bar.Padding = new Padding(0,6,0,0);
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,156));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,114));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,117));
            group.Name = "ComparisonGroup";
            ui.Format(group);
            group.Items.AddRange(new[] { "全部差異","劇情與人物","NPC 死亡紀錄","其他變數","已勾選","僅供查閱" });
            group.SelectedIndex = Math.Max(0,group.Items.IndexOf(initialGroup));
            bar.Controls.Add(group,0,0);
            bar.Controls.Add(ReferenceUi.Caption("名稱或代碼"),1,0);
            bar.Controls.Add(search,2,0);
            bar.Controls.Add(toggle,3,0);
            body.Controls.Add(bar,0,1);
            heading.Text = "逐筆核對下列變更。只更新目前槽的全域變數草稿，不會移轉角色、日誌或物品。";
            heading.Visible = false;
            body.Controls.Add(heading,0,1);

            table.Name = "ComparisonList";
            table.Columns.Insert(0,new DataGridViewCheckBoxColumn { HeaderText="選取", FillWeight=7,
                MinimumWidth=52, SortMode=DataGridViewColumnSortMode.NotSortable });
            table.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            table.RowTemplate.MinimumHeight = 28;
            table.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.DisplayedCellsExceptHeaders;
            body.Controls.Add(table,0,2);
            body.Controls.Add(detail,0,3);
            status.Name = "ComparisonStatus";
            body.Controls.Add(status,0,4);
            var footer = ReferenceUi.Table(3);
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,168));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,104));
            var cancel = ReferenceUi.Button("取消","CancelDifferences");
            cancel.DialogResult = DialogResult.Cancel;
            CancelButton = cancel;
            back.Dock = DockStyle.None;
            back.Anchor = AnchorStyles.Left;
            back.Size = new Size(112,31);
            back.Visible = apply.Visible = false;
            footer.Controls.Add(back,0,0);
            footer.Controls.Add(preview,1,0);
            footer.Controls.Add(apply,1,0);
            footer.Controls.Add(cancel,2,0);
            body.Controls.Add(footer,0,5);
            Controls.Add(body);
            ui.BindCaptions(this);

            search.TextChanged += delegate { Filter(search.Text.Trim()); };
            group.SelectedIndexChanged += delegate { Filter(null); };
            table.CurrentCellChanged += delegate { if (!binding) ShowItem(); };
            table.CellClick += delegate(object sender,DataGridViewCellEventArgs e) {
                if (e.RowIndex>=0 && e.ColumnIndex==0) Toggle();
            };
            table.CellDoubleClick += delegate(object sender,DataGridViewCellEventArgs e) {
                if (e.RowIndex>=0 && e.ColumnIndex>0) Toggle();
            };
            table.KeyDown += delegate(object sender,KeyEventArgs e) {
                if (e.KeyCode==Keys.Space) { e.SuppressKeyPress=true; Toggle(); }
            };
            toggle.Click += delegate { Toggle(); };
            preview.Click += delegate { Review(true,bar); };
            back.Click += delegate { Review(false,bar); };
            apply.Click += delegate { Apply(); };
            Filter(focus);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) tips.Dispose();
            base.Dispose(disposing);
        }

        ComparisonChange Item { get { return table.CurrentRow == null ? null : table.CurrentRow.Tag as ComparisonChange; } }

        void Review(bool show,Control bar)
        {
            if (show && selected.Count==0) return;
            string key = Item==null ? null : Item.Name;
            reviewing = show;
            bar.Visible = preview.Visible = !show;
            heading.Visible = back.Visible = apply.Visible = show;
            table.Columns[0].ReadOnly = true;
            table.Columns[4].HeaderText = show ? ui.Text("預計值") : ui.Text("對照值");
            Filter(key);
        }

        void Filter(string focus)
        {
            string query = search.Text.Trim(), caption = StoryCatalog.Query(query);
            string category = (string)group.SelectedItem;
            int preferred = 0;
            binding = true;
            table.SuspendLayout();
            try
            {
                table.Rows.Clear();
                foreach (var change in changes)
                {
                    bool marked = selected.Contains(change);
                    if (reviewing) { if (!marked) continue; }
                    else
                    {
                        if (group.SelectedIndex>0 && category!=change.Group &&
                            !(category=="已勾選" && marked) && !(category=="僅供查閱" && change.Blocked!=null)) continue;
                        if (!change.Entry.Matches(query,caption) && !UiLanguage.Matches(change.Entry.Caption,caption)) continue;
                    }
                    var item = change.Entry;
                    int i = table.Rows.Add(marked,ui.Caption(item.Caption),item.Name,ui.Text(item.ValueText),ui.Text(item.ComparisonText),ui.Text(change.ActionText));
                    var row = table.Rows[i];
                    row.Tag = change;
                    if (change.Blocked!=null)
                    {
                        row.DefaultCellStyle.ForeColor = ReferenceUi.Muted;
                        row.Cells[0] = new DataGridViewTextBoxCell { Value="—", ToolTipText=ui.Message(change.Blocked) };
                    }
                    else if (change.Pending) row.Cells[5].Style.BackColor = ReferenceUi.Gold;
                    if (String.Equals(item.Name,focus,StringComparison.OrdinalIgnoreCase)) preferred=i;
                }
                if (table.RowCount!=0) table.CurrentCell = table[1,preferred];
            }
            finally { binding=false; table.ResumeLayout(); }
            ShowItem();
            UpdateStatus();
        }

        void ShowItem()
        {
            var change=Item;
            toggle.Enabled = change!=null && change.Blocked==null && !reviewing;
            toggle.Text = change!=null && selected.Contains(change) ? ui.Text("取消勾選") : ui.Text("勾選此筆");
            if (change==null)
            {
                detail.Text = changes.Count==0 ? ui.Text("兩份進度沒有全域變數差異。") : ui.Text("沒有符合的紀錄。請更換分類或搜尋條件。");
                return;
            }
            string before = ui.Text(change.Entry.ValueText), after = ui.Text(change.Entry.ComparisonText);
            if (change.Rule!=null && change.Blocked==null)
            {
                if (change.Before.HasValue) before=ui.Describe(change.Rule,change.Before);
                after=ui.Describe(change.Rule,change.After);
            }
            detail.Text = change.Name + "　" + (ui.Message(change.Blocked) ??
                (before+" → "+after+(change.Pending ? (ui.English ? "  Replaces draft. Saved value: " : "　將取代先前草稿，存檔原值 ")+ui.Text(change.Entry.OriginalText) : ""))) +
                "\r\n" + ui.Detail(change.Entry.Detail);
        }

        void Toggle()
        {
            var item=Item;
            if (reviewing || item==null || item.Blocked!=null) return;
            if (!selected.Add(item)) selected.Remove(item);
            if ((string)group.SelectedItem=="已勾選") { Filter(null); return; }
            table.CurrentRow.Cells[0].Value=selected.Contains(item);
            ShowItem();
            UpdateStatus();
        }

        void UpdateStatus()
        {
            preview.Enabled = selected.Count!=0;
            apply.Enabled = reviewing && selected.Count!=0;
            var proposed = selected.ToDictionary(c=>c.Name,c=>c.After.Value,StringComparer.OrdinalIgnoreCase);
            var warnings = selected.Select(c=>StoryCatalog.Overlap(c.Name,c.After,current,proposed))
                .Where(s=>s!=null).Distinct().ToArray();
            status.ForeColor = warnings.Length==0 ? ReferenceUi.Ink : Color.Firebrick;
            status.Text = ui.English ? "Selected "+selected.Count+" · New "+selected.Count(c=>!c.Pending && !c.Before.HasValue)+
                " · Replacing "+selected.Count(c=>c.Pending)+" drafts. "+
                ui.Text(reviewing ? "儲存前可復原最近一批。" : "切換篩選會保留勾選。")+
                (warnings.Length==0 ? "" : "\r\nCheck: "+String.Join(" · ",warnings.Select(ui.Text))) :
                "已選 "+selected.Count+" 筆　新增 "+selected.Count(c=>!c.Pending && !c.Before.HasValue)+
                " 筆　取代 "+selected.Count(c=>c.Pending)+" 筆草稿　" +
                (reviewing ? "儲存前可復原最近一批。" : "切換篩選會保留勾選。") +
                (warnings.Length==0 ? "" : "\r\n請核對　"+String.Join("。",warnings));
        }

        void Apply()
        {
            if (!reviewing || selected.Count==0 || Commit==null) return;
            var batch = new ComparisonBatch(current,changes.Where(selected.Contains));
            string problem=Commit(batch);
            if (problem!=null)
            {
                status.Text=ui.Message(problem);
                status.ForeColor=Color.Firebrick;
                apply.Enabled=false;
                return;
            }
            Applied=batch;
            DialogResult=DialogResult.OK;
        }
    }
}
