using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed class RelatedDialog : Form
    {
        // Snapshot every offered choice, including its pre-existing draft, when the window opens.
        sealed class Item
        {
            internal readonly WorldEntry Entry;
            internal readonly StoryRule Rule;
            internal readonly ComparisonChange[] Options;
            internal readonly string Title, Before, Reason;
            readonly int? initialValue;
            internal int? Projected { get { return Selected==null ? initialValue : Selected.After; } }
            internal bool MatchesForecast(GlobalVariables variables)
            {
                var current=variables.Find(Entry.Name);
                return current==Entry.Local &&
                    (current==null || current.ReadOnlyReason!=null ? null : current.Value)==initialValue;
            }
            internal ComparisonChange Selected;
            internal Item(WorldEntry entry,StoryRule rule,GlobalVariables variables,UiLanguage ui)
            {
                Entry=entry;
                Rule=rule;
                Title=rule==null ? ui.Caption(entry.Caption) : ui.Caption(rule.Title) +
                    (entry.Name.StartsWith(StoryCatalog.Death,StringComparison.OrdinalIgnoreCase) ? ui.Text(" · 死亡計數") : "");
                Before=ui.Text(entry.ValueText);
                initialValue=entry.Local!=null && entry.Local.ReadOnlyReason==null ? entry.Value : null;
                Options=rule==null ? new ComparisonChange[0] :
                    rule.EditableChoices.Select(c=>new ComparisonChange(entry,rule,variables,c.Value)).ToArray();
                Reason=rule!=null && rule.GuideOnly ? "攻略只供查閱。" :
                    Options.Length==0 ? "這筆尚無中文選項，可前往原始變數查閱。" : Options[0].Blocked;
            }
        }

        readonly GlobalVariables variables;
        readonly Func<string,string> itemEvidence;
        bool ItemFlags { get { return itemEvidence!=null; } }
        readonly bool drizzt;
        readonly ReferenceSection section;
        readonly List<Item> items=new List<Item>();
        readonly DataGridView table=BagLayout.Grid("相關紀錄",
            new[] { "條件","變數代碼","原值","目前草稿","對照","預計調整" },new[] { 24,25,10,12,10,25 });
        readonly ComboBox choice=BagLayout.Choices("調整選定條件");
        readonly Label heading=ReferenceUi.Caption(""), status=ReferenceUi.Caption("");
        readonly TextBox detail=new TextBox { Name="RelatedDetail", Dock=DockStyle.Fill, ReadOnly=true, Multiline=true,
            ScrollBars=ScrollBars.Vertical, BorderStyle=BorderStyle.None, BackColor=ReferenceUi.Paper };
        readonly Button open=ReferenceUi.Button("前往選定紀錄","OpenRelated"),
            preview=ReferenceUi.Button("預覽變更","PreviewRelated",true),
            back=ReferenceUi.Button("返回調整","BackRelated"),
            apply=ReferenceUi.Button("套用至草稿","ApplyRelated",true),
            close=ReferenceUi.Button("關閉","CloseRelated");
        readonly TableLayoutPanel editor=ReferenceUi.Table(2);
        bool binding, reviewing;
        internal string SelectedName { get; private set; }
        internal ComparisonBatch Applied { get; private set; }
        internal Func<ComparisonBatch,string> Commit;

        readonly UiLanguage ui;
        internal RelatedDialog(Font font,StoryRule rule,Func<string,StoryRule> lookup,GlobalVariables variables,
            GlobalVariables comparison,string slot,Func<string,string> itemEvidence=null,string[] drizztKeys=null,
            ReferenceSection section=null,UiLanguage language=null)
        {
            ui=language ?? new UiLanguage();
            this.variables=variables;
            this.section=section;
            this.itemEvidence=itemEvidence;
            drizzt=drizztKeys!=null;
            Name="RelatedDialog";
            if (section!=null) heading.Name="SectionForecast";
            string caption=section!=null ? ui.Text("調整本段條件　")+section.Conditions[0].Instruction.Source+"　"+ui.Evidence(section.Label) :
                ItemFlags ? ui.Text("調整二代物品標記") : drizzt ?
                (drizztKeys.Contains("HELPDRIZZT") ? ui.Text("崔斯特・一代紀錄") : ui.Text("崔斯特・二代紀錄")) : ui.Caption(rule.Title);
            Text=ItemFlags ? caption : ui.Text("相關紀錄　｜　")+caption;
            StartPosition=FormStartPosition.CenterParent;
            Font=font;
            MinimizeBox=false;
            BackColor=Color.White;
            ForeColor=ReferenceUi.Ink;
            ClientSize=new Size(948,ItemFlags ? 650 : section!=null ? 590 : 530);
            MinimumSize=new Size(760,466);
            var body=ReferenceUi.Table();
            body.Padding=new Padding(12);
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int height in new[]{34,section!=null ? 50 : 34,0,39,ItemFlags || section!=null ? 111 : 75,48,37})
                body.RowStyles.Add(height==0 ? new RowStyle(SizeType.Percent,100) : new RowStyle(SizeType.Absolute,height));
            var title=ReferenceUi.Caption("  "+caption+ui.Text("　　　目前槽　")+slot);
            title.AutoEllipsis=true;
            title.BackColor=ReferenceUi.Plum;
            title.ForeColor=Color.White;
            body.Controls.Add(title,0,0);
            body.Controls.Add(heading,0,1);

            var related=section!=null ? SectionDialog.Keys(section) :
                ItemFlags ? new[]{"BD_HAVE_SOD"}.Concat(ImportItem.Rules.Select(i=>i.Variable)) :
                drizztKeys ?? StoryCatalog.RelatedKeys(rule);
            foreach(string key in new[]{rule.Key}.Concat(related).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var entry=new WorldEntry(key,variables.Find(key),comparison==null ? null : comparison.Find(key),true,null);
                items.Add(new Item(entry,key==rule.Key ? rule : lookup(key),variables,ui));
            }
            table.Name="RelatedList";
            table.Columns[4].Visible=comparison!=null;
            table.DefaultCellStyle.WrapMode=DataGridViewTriState.True;
            table.RowTemplate.MinimumHeight=32;
            table.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.DisplayedCellsExceptHeaders;
            table.CurrentCellChanged+=delegate { if(!binding) ShowItem(); };
            table.CellDoubleClick+=delegate(object sender,DataGridViewCellEventArgs e) {
                if (e.RowIndex>=0 && open.Enabled) open.PerformClick();
            };
            body.Controls.Add(table,0,2);
            choice.Name="RelatedChoice";
            choice.SelectedIndexChanged+=delegate { if(!binding) Choose(); };
            editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,103));
            editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            editor.Padding=new Padding(0,4,0,0);
            editor.Controls.Add(ReferenceUi.Caption(ui.Text("調整選定列")),0,0);
            editor.Controls.Add(choice,1,0);
            body.Controls.Add(editor,0,3);
            body.Controls.Add(detail,0,4);
            status.Name="RelatedStatus";
            body.Controls.Add(status,0,5);

            var buttons=ReferenceUi.Table(4);
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,152));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,158));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,106));
            close.DialogResult=DialogResult.Cancel;
            CancelButton=close;
            open.Click+=delegate {
                if(Current==null || reviewing || items.Any(i=>i.Selected!=null)) return;
                SelectedName=Current.Entry.Name;
                DialogResult=DialogResult.OK;
            };
            preview.Click+=delegate { ListItems(true); };
            back.Click+=delegate { ListItems(false); };
            apply.Click+=delegate { Apply(); };
            buttons.Controls.Add(open,0,0);
            buttons.Controls.Add(back,0,0);
            buttons.Controls.Add(preview,2,0);
            buttons.Controls.Add(apply,2,0);
            buttons.Controls.Add(close,3,0);
            body.Controls.Add(buttons,0,6);
            Controls.Add(body);
            ui.BindCaptions(this);
            ui.Format(choice);
            ListItems(false);
        }

        Item Current { get { return table.CurrentRow==null ? null : table.CurrentRow.Tag as Item; } }

        void ListItems(bool review)
        {
            var focused=Current;
            reviewing=review;
            binding=true;
            table.SuspendLayout();
            try
            {
                editor.Visible=preview.Visible=!review;
                open.Visible=!review && !ItemFlags && !drizzt && section==null;
                back.Visible=apply.Visible=review;
                ((TableLayoutPanel)editor.Parent).RowStyles[3].Height=review ? 0 : 39;
                heading.Text=review ? ui.Text("請核對本次調整。只改目前槽的全域變數，不會移轉角色、物品或日誌。") :
                    ui.Text("選取一列，在下方選擇新值。可連續調整多筆，再一起預覽。");
                if (ItemFlags) heading.Text=review ? ui.Text("只調整所列的二代標記，不會搬移或發放物品。持有相關裝備時，開場腳本可能重新設值。") :
                    ui.Text("三件崔斯特裝備共用一筆。龍矛前置請另選，不會自動設值。下方可逐列調整，再一起預覽。");
                if (drizzt) heading.Text=ui.Text("只調整目前槽。死亡計數不會跨代帶入，設為 0 不會復活角色。裝備及未選紀錄維持原狀。");
                table.Rows.Clear();
                int preferred=0;
                foreach(var item in items)
                {
                    if(review && item.Selected==null) continue;
                    var entry=item.Entry;
                    int i=table.Rows.Add(item.Title,entry.Name,ui.Text(entry.OriginalText),item.Before,ui.Text(entry.ComparisonText),"");
                    var row=table.Rows[i];
                    row.Tag=item;
                    SetProposed(row,item);
                    if(entry.Differs && table.Columns[4].Visible) row.Cells[4].Style.BackColor=Color.LightCyan;
                    if(entry.Changed) row.Cells[3].Style.BackColor=ReferenceUi.Gold;
                    if(item==focused) preferred=i;
                }
                if(table.RowCount>0) table.CurrentCell=table[0,preferred];
            }
            finally { table.ResumeLayout(); binding=false; }
            ShowItem();
        }

        void SetProposed(DataGridViewRow row,Item item)
        {
            var cell=row.Cells[5];
            cell.Value=item.Selected==null ? (item.Reason==null ? ui.Text("維持原狀") : ui.Text("僅供查閱")) :
                ui.Describe(item.Rule,item.Selected.After);
            cell.Style.BackColor=item.Selected==null ? Color.Empty : Color.FromArgb(214,238,227);
        }

        void ShowItem()
        {
            var item=Current;
            binding=true;
            try
            {
                choice.Items.Clear();
                choice.Items.Add(ui.Text("維持原狀"));
                choice.Enabled=!reviewing && item!=null && item.Reason==null;
                if(item!=null && item.Reason==null) choice.Items.AddRange(item.Rule.Choices);
                choice.SelectedIndex=item==null || item.Selected==null ? 0 : Array.IndexOf(item.Options,item.Selected)+1;
            }
            finally { binding=false; }
            Describe();
        }

        void Choose()
        {
            var item=Current;
            if(reviewing || item==null || item.Reason!=null || choice.SelectedIndex<0) return;
            var next=choice.SelectedIndex==0 ? null : item.Options[choice.SelectedIndex-1];
            item.Selected=next!=null && next.Before!=next.After ? next : null;
            SetProposed(table.CurrentRow,item);
            Describe();
        }

        string Forecast(Item selected)
        {
            var values=items.ToDictionary(i=>i.Entry.Name,i=>i.Projected,StringComparer.OrdinalIgnoreCase);
            var lines=new List<string>();
            int yes=0, no=0;
            foreach(var condition in section.Conditions)
            {
                var rule=condition.Instruction;
                bool? matches=rule.IsPair ? rule.EvaluatePair(values[rule.LeftKey],values[rule.RightKey]) :
                    rule.Evaluate(values[condition.Name]);
                if(matches==true) yes++;
                if(matches==false) no++;
                if(selected!=null && (String.Equals(condition.Name,selected.Entry.Name,StringComparison.OrdinalIgnoreCase) ||
                    String.Equals(rule.RightKey,selected.Entry.Name,StringComparison.OrdinalIgnoreCase)))
                    lines.Add(condition.Name+"　"+ui.Evidence(rule.Expression)+"　→　"+(matches==null ? ui.Text("無法判讀") : matches.Value ? ui.Text("符合") : ui.Text("不符合")));
            }
            heading.Text=ui.Text("預計逐項判斷　符合 ")+yes+ui.Text("　不符合 ")+no+ui.Text("　無法判讀 ")+(section.Conditions.Length-yes-no)+
                ui.Text("\r\n只改選定條件，不會執行腳本。各列可能有「或」及其他前置，無法據此判定事件必然觸發。");
            return String.Join("\r\n",lines);
        }

        void Describe()
        {
            var item=Current;
            var changes=items.Where(i=>i.Selected!=null).Select(i=>i.Selected).ToArray();
            var proposed=changes.ToDictionary(c=>c.Name,c=>c.After.Value,StringComparer.OrdinalIgnoreCase);
            var warnings=changes.Select(c=>StoryCatalog.Overlap(c.Name,c.After,variables,proposed))
                .Where(s=>s!=null).Distinct().ToArray();
            open.Enabled=!ItemFlags && !drizzt && section==null && !reviewing && changes.Length==0 && item!=null && item!=items[0];
            preview.Enabled=!reviewing && changes.Length!=0;
            apply.Enabled=reviewing && changes.Length!=0;
            close.Text=changes.Length==0 ? ui.Text("關閉") : ui.Text("取消");
            status.ForeColor=warnings.Length==0 ? ReferenceUi.Ink : Color.Firebrick;
            status.Text=changes.Length==0 ? ui.Text("尚未選擇變更。選取相關項目可前往該筆紀錄。") :
                ui.Text("變更 ")+changes.Length+ui.Text(" 筆　新增 ")+changes.Count(c=>!c.Pending && !c.Before.HasValue)+
                ui.Text(" 筆　取代 ")+changes.Count(c=>c.Pending)+ui.Text(" 筆草稿　")+
                (reviewing ? ui.Text("套用後可復原最近一批。") : ui.Text("選「維持原狀」可取消該列調整。"))+
                (warnings.Length==0 ? "" : ui.Text("\r\n請核對　")+String.Join(ui.Text("。"),warnings.Select(ui.Text)));
            if ((drizzt || section!=null) && changes.Length==0) status.Text=ui.Text("請逐列選擇新值，再按「預覽變更」。未選的紀錄不會調整。");
            int resets=changes.Count(c=>ImportItem.Processed(c.Name,c.Before) || ImportItem.Processed(c.Name,c.Entry.Original));
            if (ItemFlags)
            {
                var required=items.Single(i=>i.Entry.Name=="BD_HAVE_SOD");
                string next=required.Selected==null ? required.Before : WorldEntry.Format(required.Projected);
                bool needsSod=items.Any(i=>i.Entry.Name.StartsWith("BD_SOD_IMPORT_",StringComparison.Ordinal) &&
                    i.Projected==1);
                bool missing=needsSod && required.Projected!=1;
                status.ForeColor=missing ? Color.Firebrick : ReferenceUi.Ink;
                if (changes.Length==0) status.Text=ui.Text("尚未選擇變更。未選的標記會維持原狀。");
                status.Text+=ui.Text("\r\n龍矛前置 BD_HAVE_SOD　")+next+
                    (missing ? ui.Text("　有標記為 1，前置未符合或無法確認。") : resets>0 ? "" : ui.Text("　部分地區腳本會檢查前置和個別標記是否都為 1。"));
            }
            if (resets>0)
            {
                status.ForeColor=Color.Firebrick;
                status.Text+=(ItemFlags ? "　" : "\r\n")+ui.Text("將覆蓋 ")+resets+ui.Text(" 筆已處理標記（2），可能重複配置物品。");
            }
            if(item==null) { detail.Clear(); return; }
            var entry=item.Entry;
            string held=section!=null ? Forecast(item) : ItemFlags ? itemEvidence(entry.Name) : null;
            string before=item.Rule!=null && entry.Local!=null && entry.Local.ReadOnlyReason==null && entry.Value.HasValue ?
                ui.Describe(item.Rule,entry.Value) : item.Before;
            detail.Text=item.Title+"　"+before+
                (item.Selected==null ? "" : " → "+ui.Describe(item.Rule,item.Selected.After))+
                (item.Selected!=null && item.Selected.Pending ? ui.Text("　將取代先前草稿") : "")+"\r\n"+
                (String.IsNullOrEmpty(held) ? "" : held+"\r\n")+
                (item.Reason==null ? "" : ui.Message(item.Reason)+"　")+
                (table.Columns[4].Visible && !entry.Comparable ? ui.Text("無法可靠比較。 ") : "")+
                (item.Rule==null ? ui.Detail(entry.Detail) : ui.Text(item.Rule.Description)+ui.Text("\r\n依據　")+ui.Sources(item.Rule.Sources));
        }

        void Apply()
        {
            if(!reviewing || Commit==null) return;
            var batch=new ComparisonBatch(variables,items.Where(i=>i.Selected!=null).Select(i=>i.Selected));
            // The forecast also depends on operands the player chose to leave alone.
            var stale=section==null ? null : items.FirstOrDefault(i=>!i.MatchesForecast(variables));
            string error=stale==null ? Commit(batch) :
                ui.Text("本段條件 ")+stale.Entry.Name+ui.Text(" 已變更，整批未套用。請關閉視窗重新核對。");
            if(error!=null)
            {
                status.ForeColor=Color.Firebrick;
                status.Text=ui.Message(error);
                apply.Enabled=false;
                return;
            }
            Applied=batch;
            if(section!=null) SelectedName=items.First(i=>i.Selected!=null).Entry.Name;
            DialogResult=DialogResult.OK;
        }
    }
}
