using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed class ReferenceDialog : Form
    {
        readonly ComboBox kind=BagLayout.Choices("引用種類"), result=BagLayout.Choices("條件結果");
        readonly TextBox search=new TextBox {Name="ReferenceSearch",Dock=DockStyle.Fill,AccessibleName="查詢來源或指令"},
            sourceSearch=new TextBox {Name="SourceSearch",Dock=DockStyle.Fill,AccessibleName="同檔變數名稱或代碼"};
        readonly Label count=ReferenceUi.Caption(""), file=ReferenceUi.Caption("");
        readonly TextBox limits;
        readonly string guidance;
        readonly DataGridView list=BagLayout.Grid("引用明細",
            new[]{"行為","來源","腳本條件或動作","參數","已存","草稿","同代對照"},new[]{9,16,36,10,10,10,10});
        readonly DataGridView linked=BagLayout.Grid("同檔變數",
            new[]{"名稱","變數代碼","已存","目前草稿","同代對照","行為"},new[]{26,29,10,11,11,18});
        readonly Button open=ReferenceUi.Button("前往選定紀錄","OpenSourceVariable",true);
        readonly Button showSection=ReferenceUi.Button("同段條件…","ShowSection");
        readonly Button diagnose=ReferenceUi.Button("卡關分析…","DiagnoseReference",true);
        readonly Button showDialogue=ReferenceUi.Button("對話分支…","ShowDialogue");
        DialogueRoute[] routes;
        ReferenceSection[] sections;
        readonly ReferenceResult[] entries;
        readonly WorldReferences index;
        readonly WorldEntry field;
        readonly UiLanguage ui;
        readonly Func<string,StoryRule> story;
        readonly Func<string,WorldEntry> lookup;
        WorldEntry[] fields=new WorldEntry[0];
        string source, partner;
        bool binding;
        bool cancelled;
        internal Func<bool> StillCurrent;
        internal string SelectedName { get; private set; }

        internal ReferenceDialog(Font font,WorldReferences index,WorldEntry field,string slot,string comparison,
            Func<string,WorldEntry> lookup,Func<Form,IWin32Window,DialogResult> inspect,
            Func<string,StoryRule> findRule,Func<Form,ReferenceSection,StoryRule,string> edit,ResourceCatalog catalog,
            GlobalVariables variables,UiLanguage language=null,IwdProgress progress=null)
        {
            this.index=index;
            this.field=field;
            this.lookup=lookup;
            ui=language ?? new UiLanguage();
            story=findRule;
            Font=font;
            Name="ReferenceDialog";
            Text=(ui.English ? "Script and dialogue references" : "腳本與對話引用")+"　｜　"+field.Name;
            StartPosition=FormStartPosition.CenterParent;
            MinimizeBox=false;
            ClientSize=new Size(1008,630);
            MinimumSize=new Size(768,514);
            BackColor=Color.White;
            ForeColor=ReferenceUi.Ink;
            entries=index.Details(field.Name).OrderBy(r=>r.Source,StringComparer.OrdinalIgnoreCase)
                .ThenBy(r=>r.Kind).ThenBy(r=>r.Value).ThenBy(r=>r.Expression)
                .Select(r=>new ReferenceResult(r,field,lookup)).ToArray();

            var layout=ReferenceUi.Table();
            layout.Padding=new Padding(12);
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int height in new[]{34,30,36,-52,36,-48,57,38})
                layout.RowStyles.Add(height<0 ? new RowStyle(SizeType.Percent,-height) : new RowStyle(SizeType.Absolute,height));
            var heading=ReferenceUi.Caption(ui.English ? "  "+Caption(field)+"  |  "+field.Name+"    Saved "+ui.Text(field.OriginalText)+
                "  →  Draft "+ui.Text(field.ValueText)+(comparison==null ? "" : "    Comparison "+ui.Text(field.ComparisonText)) :
                "  "+field.Caption+"　｜　"+field.Name+"　　　已存 "+field.OriginalText+
                "　→　草稿 "+field.ValueText+(comparison==null ? "" : "　　　同代對照 "+field.ComparisonText));
            heading.AutoEllipsis=true;
            heading.BackColor=ReferenceUi.Plum;
            heading.ForeColor=Color.White;
            layout.Controls.Add(heading,0,0);
            var slots=ReferenceUi.Caption(ui.English ? "Slot  "+slot+(comparison==null ? "" : "    Read-only comparison  "+comparison) :
                "目前進度　"+slot+(comparison==null ? "" : "　　　唯讀對照　"+comparison));
            slots.AutoEllipsis=true;
            layout.Controls.Add(slots,0,1);
            kind.Name="ReferenceKind";
            kind.Items.AddRange(new[]{"所有行為","判斷","寫入","增減","計時","其他"});
            result.Name="ReferenceResult";
            result.Items.AddRange(new[]{"全部結果","草稿改變判斷","草稿符合","草稿不符合","草稿缺值或無法判讀"});
            if (comparison!=null) result.Items.Add("與對照判斷不同");
            result.Items.Add("雙變數判斷");
            result.Items.Add("條件有腳本動作");
            result.Items.Add("動作可反查條件");
            result.Items.Add("可查對話分支");
            ui.Format(kind);
            ui.Format(result);
            kind.SelectedIndex=result.SelectedIndex=0;
            var bar=ReferenceUi.Table(4);
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,125));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,183));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,100));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            bar.Controls.Add(kind,0,0);
            bar.Controls.Add(result,1,0);
            bar.Controls.Add(ReferenceUi.Caption("來源或指令"),2,0);
            bar.Controls.Add(search,3,0);
            layout.Controls.Add(bar,0,2);
            list.Name="ReferenceList";
            linked.Name="SourceVariables";
            list.Columns[6].Visible=linked.Columns[4].Visible=comparison!=null;
            foreach(var table in new[]{list,linked})
            {
                table.DefaultCellStyle.WrapMode=DataGridViewTriState.True;
                table.RowTemplate.MinimumHeight=29;
                table.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.DisplayedCellsExceptHeaders;
            }
            layout.Controls.Add(list,0,3);
            var sameFile=ReferenceUi.Table(3);
            sameFile.BackColor=ReferenceUi.Paper;
            sameFile.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,55));
            sameFile.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,109));
            sameFile.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,45));
            file.AutoEllipsis=true;
            file.Name="ReferenceFile";
            sameFile.Controls.Add(file,0,0);
            sameFile.Controls.Add(ReferenceUi.Caption("名稱或代碼"),1,0);
            sameFile.Controls.Add(sourceSearch,2,0);
            layout.Controls.Add(sameFile,0,4);
            layout.Controls.Add(linked,0,5);
            guidance=ui.English ? "Each result covers one integer check. Pairs follow script order. A dash means unknown. A match cannot guarantee a trigger.\r\n"+
                (index.Incomplete ? "Partial index. " : "")+"Direct BCS and DLG references in base archives and overrides only. Separate DLC, user files and dynamic names may be missing." :
                "僅核對單條整數判斷。雙變數依腳本左右順序比較。「—」表示無法直接判斷。符合一條不保證觸發。\r\n"+index.Warning;
            limits=new TextBox {Name="ReferenceLimits",ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,
                BackColor=ReferenceUi.Paper,ForeColor=ReferenceUi.Muted,BorderStyle=BorderStyle.None,
                Text=guidance};
            layout.Controls.Add(limits,0,6);
            var footer=ReferenceUi.Table(6);
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,110));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,151));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,156));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,148));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,100));
            var close=ReferenceUi.Button("關閉","CloseReferences");
            close.DialogResult=DialogResult.Cancel;
            close.Click+=delegate { cancelled=true; };
            FormClosing+=delegate { if(DialogResult!=DialogResult.OK) cancelled=true; };
            CancelButton=close;
            count.AutoEllipsis=true;
            footer.Controls.Add(count,0,0);
            footer.Controls.Add(diagnose,1,0);
            footer.Controls.Add(showDialogue,2,0);
            footer.Controls.Add(showSection,3,0);
            footer.Controls.Add(open,4,0);
            footer.Controls.Add(close,5,0);
            layout.Controls.Add(footer,0,7);
            Controls.Add(layout);
            ui.BindCaptions(this);
            search.TextChanged+=delegate { Filter(); };
            kind.SelectedIndexChanged+=delegate { Filter(); };
            result.SelectedIndexChanged+=delegate { Filter(); };
            list.CurrentCellChanged+=delegate { if(!binding) SelectSource(); };
            sourceSearch.TextChanged+=delegate { ListVariables(); };
            linked.CurrentCellChanged+=delegate { if(!binding) open.Enabled=Current!=null; };
            linked.CellDoubleClick+=delegate(object sender,DataGridViewCellEventArgs e) {
                if (e.RowIndex>=0 && open.Enabled) open.PerformClick();
            };
            open.Click+=delegate {
                if (Current==null) return;
                SelectedName=Current.Name;
                DialogResult=DialogResult.OK;
            };
            diagnose.Click+=delegate {
                if(cancelled || (StillCurrent!=null && !StillCurrent()))
                {
                    DialogResult=DialogResult.Cancel;
                    return;
                }
                var current=list.CurrentRow==null ? null : list.CurrentRow.Tag as ReferenceResult;
                if(current==null || DialogResult!=DialogResult.None || !Visible) return;
                var focus=current.Instruction;
                using(var report=new BranchDiagnosis(Font,index,field.Name,focus.Source,focus.Value,focus,
                    language==null ? focus.Expression : language.Evidence(focus.Expression),slot,comparison,lookup,findRule,language,progress))
                    inspect(report,this);
            };
            showSection.Click+=delegate {
                var current=list.CurrentRow==null ? null : list.CurrentRow.Tag as ReferenceResult;
                if (current==null || sections.Length==0) return;
                using (var section=new SectionDialog(Font,sections,current.Instruction,lookup,slot,comparison,findRule,edit,ui))
                {
                    if (inspect(section,this)!=DialogResult.OK || DialogResult==DialogResult.Cancel) return;
                    SelectedName=section.SelectedName;
                    DialogResult=DialogResult.OK;
                }
            };
            showDialogue.Click+=delegate {
                var current=list.CurrentRow==null ? null : list.CurrentRow.Tag as ReferenceResult;
                if (current==null || routes.Length==0) return;
                using (var dialog=new DialogueDialog(Font,routes,current.Instruction,lookup,slot,comparison,findRule,edit,catalog,index,variables,language:ui))
                {
                    if (inspect(dialog,this)!=DialogResult.OK || DialogResult==DialogResult.Cancel) return;
                    SelectedName=dialog.SelectedName;
                    DialogResult=DialogResult.OK;
                }
            };
            Filter();
        }

        WorldEntry Current { get { return linked.CurrentRow==null ? null : linked.CurrentRow.Tag as WorldEntry; } }
        string Caption(WorldEntry entry)
        {
            if(!ui.English) return entry.Caption;
            var rule=story==null ? null : story(entry.Name);
            return rule==null ? entry.Name : ui.Text(rule.Title);
        }
        bool Includes(ReferenceResult entry)
        {
            string selected=result.SelectedItem as string;
            if (selected=="雙變數判斷") return entry.Instruction.IsPair;
            if (selected=="可查對話分支") return index.DialogueRoutes(entry.Instruction).Length>0;
            if (selected=="條件有腳本動作")
                return index.Sections(entry.Instruction).Any(section=>section.Actions.Length>0);
            if (selected=="動作可反查條件")
                return index.WritingSections(entry.Instruction).Length>0;
            switch(result.SelectedIndex)
            {
                case 1: return entry.Changed;
                case 2: return entry.Draft==true;
                case 3: return entry.Draft==false;
                case 4: return (entry.Instruction.CanEvaluate || entry.Instruction.IsPair) && !entry.Draft.HasValue;
                case 5: return entry.Differs;
                default: return true;
            }
        }
        void Filter()
        {
            string query=search.Text.Trim();
            var keep=list.CurrentRow==null ? null : list.CurrentRow.Tag;
            binding=true;
            try
            {
                list.Rows.Clear();
                int selected=0;
                foreach(var entry in entries)
                {
                    var rule=entry.Instruction;
                    if (kind.SelectedIndex>0 && (string)kind.SelectedItem!=rule.Kind) continue;
                    string expression=ui.Evidence(rule.Expression);
                    if (rule.Source.IndexOf(query,StringComparison.OrdinalIgnoreCase)<0 && expression.IndexOf(query,StringComparison.OrdinalIgnoreCase)<0 &&
                        rule.Expression.IndexOf(query,StringComparison.OrdinalIgnoreCase)<0) continue;
                    if (!Includes(entry)) continue;
                    var row=list.Rows[list.Rows.Add(ui.Text(rule.Kind),rule.Source,expression,
                        rule.IsPair ? ui.Text("雙變數") : rule.Value.HasValue ? WorldEntry.Format(rule.Value) : "—",
                        ui.Evidence(entry.SavedText),ui.Evidence(entry.DraftText),ui.Evidence(entry.OtherText))];
                    row.Tag=entry;
                    if (rule.IsPair && (!entry.Draft.HasValue || list.Columns[6].Visible && !entry.Other.HasValue))
                    {
                        var operands=new[]{rule.LeftKey,rule.RightKey}.Distinct(StringComparer.OrdinalIgnoreCase).Select(lookup).ToArray();
                        row.Cells[4].ToolTipText=row.Cells[5].ToolTipText=Reasons(operands.Select(o=>o.Local),"目前槽");
                        row.Cells[6].ToolTipText=Reasons(operands.Select(o=>o.Compared),"同代對照");
                    }
                    if (entry==keep) selected=row.Index;
                    if (entry.Changed) row.Cells[5].Style.BackColor=ReferenceUi.Gold;
                    if (entry.Differs) row.Cells[6].Style.BackColor=Color.FromArgb(219,237,249);
                }
                if(list.RowCount>0) list.CurrentCell=list[0,selected];
            }
            finally {binding=false;}
            count.Text=ui.English ? (entries.Length==0 ? "No recognized references." :
                list.RowCount+" / "+entries.Length+" references · "+entries.Count(e=>e.Changed)+" changed checks · repeats grouped by file") :
                entries.Length==0 ? "未找到可辨認的引用，仍可能由遊戲引擎或其他腳本處理。" :
                "顯示 "+list.RowCount+" / "+entries.Length+" 條引用　草稿共改變 "+entries.Count(e=>e.Changed)+
                " 條判斷　同檔重複指令已合併";
            SelectSource();
        }
        string Reasons(System.Collections.Generic.IEnumerable<GlobalVariable> variables,string slot)
        {
            return String.Join("\r\n",variables.Where(v=>v!=null && v.ReadOnlyReason!=null)
                .Select(v=>ui.Text(slot)+"　"+v.Name+"　"+ui.Message(v.ReadOnlyReason)));
        }
        void SelectSource()
        {
            var entry=list.CurrentRow==null ? null : list.CurrentRow.Tag as ReferenceResult;
            diagnose.Enabled=entry!=null;
            routes=index.DialogueRoutes(entry==null ? null : entry.Instruction);
            showDialogue.Enabled=routes.Length>0;
            showDialogue.Text=showDialogue.AccessibleName=ui.English ? (showDialogue.Enabled ?
                "Dialogue ("+routes.Length+")…" : "No dialogue") : showDialogue.Enabled ?
                "對話分支（"+routes.Length+"）…" : "無可追查分支";
            sections=index.Sections(entry==null ? null : entry.Instruction);
            bool reverse=entry!=null && sections.Length==0;
            if (reverse) sections=index.WritingSections(entry.Instruction);
            showSection.Enabled=sections.Length>0;
            showSection.Text=showSection.AccessibleName=ui.English ? (showSection.Enabled ?
                (reverse ? "Write checks" : "Section")+" ("+sections.Length+")…" : "No section") : showSection.Enabled ?
                (reverse ? "查寫入條件" : "同段條件")+"（"+sections.Length+"）…" : "無可辨識條件段";
            var cells=list.CurrentRow==null ? null : list.CurrentRow.Cells;
            limits.Text=cells==null ? guidance : String.Join("\r\n",
                new[]{cells[5].ToolTipText,cells[6].ToolTipText,guidance}.Where(s=>!String.IsNullOrEmpty(s)));
            string next=entry==null ? null : entry.Instruction.Source;
            string other=entry==null ? null : entry.Partner;
            if (source==next && partner==other && next!=null) return;
            if (source!=next)
                fields=next==null ? new WorldEntry[0] : index.KeysForSource(next).Select(lookup).ToArray();
            source=next;
            partner=other;
            ListVariables();
        }
        void ListVariables()
        {
            string query=sourceSearch.Text.Trim(), caption=StoryCatalog.Query(query);
            binding=true;
            try
            {
                linked.Rows.Clear();
                int selected=0;
                foreach(var entry in fields)
                {
                    string name=Caption(entry);
                    if (!entry.Matches(query,caption) && name.IndexOf(query,StringComparison.OrdinalIgnoreCase)<0) continue;
                    var kinds=index.Details(entry.Name).Where(r=>String.Equals(r.Source,source,StringComparison.OrdinalIgnoreCase))
                        .Select(r=>ui.Text(r.Kind)).Distinct();
                    var row=linked.Rows[linked.Rows.Add(name,entry.Name,ui.Text(entry.OriginalText),
                        ui.Text(entry.ValueText),ui.Text(entry.ComparisonText),String.Join(ui.English ? ", " : "、",kinds))];
                    row.Tag=entry;
                    if (entry.Local!=null && entry.Local.ReadOnlyReason!=null)
                        row.Cells[2].ToolTipText=row.Cells[3].ToolTipText=ui.Message(entry.Local.ReadOnlyReason);
                    if (entry.Compared!=null && entry.Compared.ReadOnlyReason!=null)
                        row.Cells[4].ToolTipText=ui.Message(entry.Compared.ReadOnlyReason);
                    if (entry.Changed) row.Cells[3].Style.BackColor=ReferenceUi.Gold;
                    if (String.Equals(entry.Name,query.Length==0 ? partner ?? field.Name : query,StringComparison.OrdinalIgnoreCase))
                        selected=row.Index;
                }
                if(linked.RowCount>0) linked.CurrentCell=linked[0,selected];
            }
            finally {binding=false;}
            file.Text=ui.English ? (source==null ? "  No references found" :
                "  Variables in "+source+"   "+linked.RowCount+" / "+fields.Length) : source==null ? "  沒有符合的引用" :
                "  同檔變數　"+source+"　"+linked.RowCount+" / "+fields.Length+" 筆";
            open.Enabled=Current!=null;
        }
    }
}
