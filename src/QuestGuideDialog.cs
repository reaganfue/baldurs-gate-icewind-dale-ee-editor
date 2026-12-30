using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed class QuestGuideDialog : Form
    {
        readonly QuestFlow flow;
        readonly UiLanguage ui;
        readonly IwdProgress progress;
        readonly Func<QuestFlow,QuestStep,string> savedHeading;
        readonly Func<QuestFlow,QuestStep,bool,bool> allowPreview;
        readonly QuestFlow[] charts;
        readonly WorldReferences index;
        readonly ResourceCatalog catalog;
        readonly GlobalVariables local,other,draft;
        readonly Func<string,WorldEntry> lookup;
        readonly Func<string,StoryRule> rule;
        readonly ComboBox filter=BagLayout.Choices("篩選任務節點"),places=BagLayout.Choices("本機判斷位置");
        readonly ComboBox mode=BagLayout.Choices("選取節點或依草稿值查來源");
        BranchEvidence[] writers,readers,locations;
        readonly Label heading=ReferenceUi.Caption(""),status=ReferenceUi.Caption("");
        readonly Button jump=ReferenceUi.Button("定位到任務圖","GuideJump",true);
        readonly DataGridView rows=BagLayout.Grid("攻略節點",
            new[]{"目前線索","節點","變數","已存","草稿","參照","來源"},new[]{14,24,21,8,8,7,18});
        readonly TextBox detail=Readout("GuideDetail","下一步與其他可能來源"),
            gates=Readout("GuideGates","條件及後續動作");
        bool binding,cancelled;
        internal int Position {get;private set;}
        int At {get {return rows.CurrentRow==null || rows.CurrentRow.Tag==null ? -1 : (int)rows.CurrentRow.Tag;}}

        internal QuestGuideDialog(Font font,QuestFlow[] charts,QuestFlow flow,QuestStep step,WorldReferences index,string slot,string comparison,
            GlobalVariables local,GlobalVariables other,Func<string,WorldEntry> lookup,Func<string,StoryRule> rule,ResourceCatalog catalog,UiLanguage ui,Func<bool> current,
            IwdProgress progress=null,Func<QuestFlow,QuestStep,string> savedHeading=null,GlobalVariables draft=null,
            Func<QuestFlow,QuestStep,bool,bool> allowPreview=null)
        {
            this.draft=draft;
            this.savedHeading=savedHeading;
            this.allowPreview=allowPreview;
            this.ui=ui;
            this.progress=progress;
            this.flow=flow;
            this.charts=charts;
            this.index=index;
            this.catalog=catalog;
            this.local=local;
            this.other=other;
            this.lookup=lookup;
            this.rule=rule;
            Position=-1;
            Name="QuestGuideDialog";
            Text="下一步攻略　·　依目前進度查閱";
            Font=font;
            StartPosition=FormStartPosition.CenterParent;
            MinimumSize=new Size(900,588);
            ClientSize=new Size(1090,678);
            BackColor=Color.White;
            ForeColor=ReferenceUi.Ink;
            MinimizeBox=false;
            var body=ReferenceUi.Table();
            body.Padding=new Padding(12);
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int h in new[]{37,36,-42,-58,42})
                body.RowStyles.Add(new RowStyle(h<0 ? SizeType.Percent : SizeType.Absolute,Math.Abs(h)));
            heading.AutoEllipsis=true;
            heading.BackColor=ReferenceUi.Plum;
            heading.ForeColor=Color.White;
            body.Controls.Add(ui.Header(heading),0,0);
            var bar=ReferenceUi.Table(2);
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,186));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            filter.Name="GuideFilter";
            filter.Items.AddRange(new[]{"本任務全部節點","草稿值相符","與參照不同","仍待核對","草稿有變更"});
            filter.SelectedIndex=0;
            bar.Controls.Add(filter,0,0);
            status.Name="GuideStatus";
            bar.Controls.Add(status,1,0);
            body.Controls.Add(bar,0,1);
            rows.Name="GuideRows";
            rows.ReadOnly=true;
            rows.DefaultCellStyle.WrapMode=DataGridViewTriState.True;
            rows.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.DisplayedCellsExceptHeaders;
            body.Controls.Add(rows,0,2);
            var panes=ReferenceUi.Table(2);
            panes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,51));
            panes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,49));
            panes.RowStyles.Add(new RowStyle(SizeType.Absolute,35));
            panes.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            mode.Name="GuideMode";
            panes.Controls.Add(mode,0,0);
            places.Name="GuidePlaces";
            places.DropDownWidth=620;
            panes.Controls.Add(places,1,0);
            panes.Controls.Add(detail,0,1);
            panes.Controls.Add(gates,1,1);
            body.Controls.Add(panes,0,3);
            var footer=ReferenceUi.Table(3);
            footer.Padding=new Padding(0,6,0,0);
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,155));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,110));
            footer.Controls.Add(ReferenceUi.Caption("只供查閱。相符值不證明事件已發生，也不保證可觸發。"),0,0);
            footer.Controls.Add(jump,1,0);
            var close=ReferenceUi.Button("取消","GuideClose");
            CancelButton=close;
            close.DialogResult=DialogResult.Cancel;
            close.Click+=delegate {cancelled=true;};
            FormClosing+=delegate {if(DialogResult!=DialogResult.OK) cancelled=true;};
            footer.Controls.Add(close,2,0);
            body.Controls.Add(footer,0,4);
            Controls.Add(body);
            ui.BindCaptions(this);
            ui.Format(filter);
            filter.SelectedIndexChanged+=delegate {if(!binding) Populate(At);};
            rows.CurrentCellChanged+=delegate {if(!binding) Describe();};
            mode.SelectedIndexChanged+=delegate {if(!binding) ShowLocations();};
            places.SelectedIndexChanged+=delegate {if(!binding) Explain();};
            jump.Click+=delegate {
                if(cancelled || !Visible || !current()) { DialogResult=DialogResult.Cancel; return; }
                if(At<0 || mode.SelectedIndex!=0) return;
                Position=At;
                DialogResult=DialogResult.OK;
            };
            int initial=Array.IndexOf(flow.Steps,step);
            ui.Observe(this,delegate {
                heading.Text="   "+ui.Text(flow.Title)+(ui.English ? "      Slot  " : "　　　目前槽　")+slot+
                    (other==null ? "" : "　　"+ui.Text("對照")+"　"+comparison);
                binding=true;
                UiLanguage.RefreshLabels(filter);
                Populate(At<0 ? initial : At,mode.SelectedIndex,places.SelectedIndex);
            });
        }

        static TextBox Readout(string name,string caption)
        {
            return new TextBox { Name=name,AccessibleName=caption,Dock=DockStyle.Fill,ReadOnly=true,Multiline=true,
                ScrollBars=ScrollBars.Vertical,BackColor=ReferenceUi.Paper,ForeColor=ReferenceUi.Ink };
        }
        void Populate(int preferred,int sourceMode=0,int place=0)
        {
            int matches=0,chosen=0;
            binding=true;
            rows.Rows.Clear();
            for(int i=0;i<flow.Steps.Length;i++)
            {
                var s=flow.Steps[i];
                var field=lookup(s.Key);
                bool known=s.Value.HasValue && field.Value.HasValue && !ProgressReview.Invalid(field);
                bool match=known && field.Value==s.Value;
                if(match) matches++;
                int group=!known ? 3 : match ? 1 : 2;
                if(filter.SelectedIndex!=0 && filter.SelectedIndex!=group && !(filter.SelectedIndex==4 && field.Changed)) continue;
                string label=!known ? "待核對" : !match ? "值不同" : flow.Shared(s) ? "相符 · 多支" : "值相符";
                var row=rows.Rows[rows.Rows.Add(ui.Text(label),ui.Text(s.Title),s.Key,ui.Text(field.OriginalText),ui.Text(field.ValueText),
                    s.Value.HasValue ? s.Value.ToString() : "—",s.Source)];
                row.Tag=i;
                if(i==preferred) chosen=row.Index;
                row.Cells[0].Style.BackColor=match ? Color.Honeydew : known ? ReferenceUi.Paper : Color.LemonChiffon;
            }
            if(rows.RowCount>0) rows.CurrentCell=rows[0,chosen];
            binding=false;
            status.Text=ui.English ? (index.Incomplete ? "Partial index · " : "")+
                rows.RowCount+" / "+flow.Steps.Length+" steps · "+matches+" draft matches in map · Several sources can give the same value" :
                (index.Incomplete ? "索引不完整，僅列可讀部分　·　" : "")+
                "顯示 "+rows.RowCount+" / "+flow.Steps.Length+" 個節點　·　全圖草稿相符 "+matches+
                "　·　相同數值可有不同來源";
            Describe(sourceMode,place);
        }

        string Advice(QuestStep step)
        {
            if(allowPreview!=null && !allowPreview(flow,step,false))
                return ui.English ? "This route is not recommended. Check the saved evidence above." :
                    "不建議沿此路線前進，請先核對上方已存證據。";
            var field=lookup(step.Key);
            if(ProgressReview.Invalid(field) || !field.Value.HasValue)
                return ui.English ? "Check "+ui.Text(rule(step.Key).Title)+". Missing or unreadable records do not count as 0." :
                    "先查「"+rule(step.Key).Title+"」的實際進度。缺漏或無法判讀的紀錄不當作 0。";
            var sources=readers.Select(r=>r.Source)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            string advice;
            bool previewOnly=savedHeading!=null && field.Value!=field.Original;
            if(previewOnly)
                advice=ui.English ? "The draft differs from the save. The sources below describe the draft only." :
                    "草稿與已存值不同。下列來源僅供核對草稿。";
            else if(step.Key=="KEEPPLOT" && field.Value==16 && readers.Any(p=>p.Source=="KPDOMO01.DLG" &&
                p.Conditions.Any(c=>String.Equals(c.Name,step.Key,StringComparison.OrdinalIgnoreCase) &&
                    c.Instruction.RequiresValue && c.Instruction.Value==16)))
                advice=ui.Text("請找管家核對要塞後續。KPDOMO01.DLG 會查 16，仍要確認當前場景及談話是否可用。");
            else if(sources.Length>0)
                advice=ui.English ? "Check "+String.Join(", ",sources.Take(5))+(sources.Length>5 ? " ("+sources.Length+" sources)" : "")+
                    ". Each has a matching read. Check the other conditions in the same section." :
                    "可查 "+String.Join("、",sources.Take(5))+(sources.Length>5 ? " 等 "+sources.Length+" 份來源" : "")+
                    "。這些來源有讀取目前值且單項符合的條件，請再查同段限制。";
            else advice=ui.Text("未找到可直接對照目前值的讀取條件。先查此節點的對話、場景與其他紀錄。");
            advice+="\r\n\r\n"+(writers.Length==0 ? ui.Text("未定位到直接寫入此值的位置，仍可能來自計數變化或未解析的動作。") :
                (ui.English ? "Possible writes for draft "+field.Value+" (select above to compare)" : "草稿 "+field.Value+" 的可能寫入（切換上方選單逐一核對）")+
                "\r\n"+String.Join("\r\n",writers.Take(6).Select(p=>p.Source+"　"+ui.Evidence(p.Label)))+
                (writers.Length<=6 ? "" : ui.English ? "\r\nSee all "+writers.Length+" in the list." : "\r\n共 "+writers.Length+" 處，完整清單見選單。")+
                "\r\n"+ui.Text("缺少當時的選項與場景紀錄，無法判定實際經過。"));
            var same=flow.Steps.Where(s=>s.Key==step.Key && s.Value==field.Value).ToArray();
            var matches=charts.SelectMany(f=>f.Steps.Where(s=>s.Key==step.Key && s.Value==field.Value)
                .Select(s=>new {s.Source,Text=ui.Text(s.Title)+"　"+s.Source+(f==flow ? "" :
                    ui.English ? " (see "+ui.Text(f.Title)+")" : "　（另查 "+f.Title+"）")})).ToArray();
            if(matches.Length>1)
            {
                bool shared=matches.All(m=>String.Equals(m.Source,matches[0].Source,StringComparison.OrdinalIgnoreCase));
                advice+="\r\n\r\n"+ui.Text(shared ? "同一來源檔的多個節點，不代表不同經過" :
                    "不同來源檔　·　單憑此值無法判定經過")+"\r\n"+String.Join("\r\n",matches.Select(m=>m.Text));
            }
            else if(matches.Length==1) advice+="\r\n\r\n"+ui.Text("相符線索")+"　"+matches[0].Text;
            var follow=flow.Steps.Where(s=>s.Parent>0 && same.Contains(flow.Steps[s.Parent-1]) &&
                !previewOnly && (allowPreview==null || allowPreview(flow,s,true))).ToArray();
            string group=rule(step.Key).Category;
            bool ice=group==IwdStory.Main || group==IwdStory.Winter || group==IwdStory.Trials;
            if(follow.Length>0)
            {
                string actions=String.Join("\r\n",follow.Select(s=>ui.Text(s.Title)+"　"+s.Source+"\r\n"+ui.Text(s.Note)));
                advice+="\r\n\r\n"+ui.Text("可再查的分支（圖上連線不代表已解鎖）")+"\r\n"+actions;
            }
            if(!previewOnly && ice && same.Length>0)
            {
                string lead=ui.English ? "Next check · draft "+field.Value+" (availability unconfirmed)" :
                    "下一步核對　·　草稿 "+field.Value+"（尚未確認能否觸發）";
                if(same.Length>1 || writers.Select(w=>w.Source).Distinct(StringComparer.OrdinalIgnoreCase).Skip(1).Any())
                    lead+=ui.English ? " · multiple possible sources" : "　·　可能有多個來源";
                if(same.Any(s=>!BranchEvidence.Locate(index,s.Key,s.Source,s.Value).Any(p=>p.Exact)))
                    lead+=ui.English ? " · local evidence missing" : "　·　本機來源待查";
                return lead+"\r\n"+String.Join("\r\n",same.Select(s=>s.Source+"　"+ui.Text(s.Note)))+"\r\n\r\n"+advice;
            }
            return advice;
        }

        void Describe(int sourceMode=0,int place=0)
        {
            binding=true;
            mode.Items.Clear();
            writers=readers=new BranchEvidence[0];
            if(At<0) detail.Text=ui.Text("沒有符合篩選的節點。請改選「本任務全部節點」。");
            else
            {
                var s=flow.Steps[At];
                mode.Items.Add(ui.Text("選取節點　·　下一步攻略"));
                var field=lookup(s.Key);
                if(!ProgressReview.Invalid(field) && field.Value.HasValue)
                {
                    writers=BranchEvidence.ForValue(index,s.Key,field.Value.Value,true);
                    readers=BranchEvidence.ForValue(index,s.Key,field.Value.Value,false);
                    mode.Items.Add(ui.English ? "Draft "+field.Value+" · Possible writes ("+writers.Length+")" :
                        "草稿 "+field.Value+"　·　可能寫入（"+writers.Length+" 處）");
                    mode.Items.Add(ui.English ? "Draft "+field.Value+" · Matching reads ("+readers.Length+")" :
                        "草稿 "+field.Value+"　·　符合的讀取條件（"+readers.Length+" 處）");
                }
                mode.SelectedIndex=sourceMode>=0 && sourceMode<mode.Items.Count ? sourceMode : 0;
                string checkpoint=progress==null ? "" : progress.Review(s.Key,s.Value,ui);
                string preview=draft==null ? "" : ui.English ? "Draft preview and sources (previous editor revision)\r\n" :
                    "草稿預覽與來源核對（編輯基準已變更）\r\n";
                detail.Text=(savedHeading==null ? "" : savedHeading(flow,s))+(checkpoint.Length==0 ? "" : checkpoint+"\r\n\r\n")+preview+Advice(s)+"\r\n\r\n"+ui.Text("選取節點")+"　"+ui.Text(s.Title)+"\r\n"+s.Key+"　"+s.Source+"\r\n"+
                    ui.Compare(rule(s.Key),local,other,draft)+"\r\n\r\n"+ui.Text(s.Note);
            }
            mode.Enabled=mode.Items.Count>1;
            ShowLocations(place);
        }

        void ShowLocations(int place=0)
        {
            binding=true;
            places.Items.Clear();
            var step=At<0 ? null : flow.Steps[At];
            jump.Enabled=step!=null && mode.SelectedIndex==0;
            locations=step==null ? new BranchEvidence[0] : mode.SelectedIndex==1 ? writers : mode.SelectedIndex==2 ?
                readers : BranchEvidence.Locate(index,step.Key,step.Source,step.Value);
            if(mode.SelectedIndex==0 && step.Reply>=0)
                locations=BranchEvidence.ForReply(index,locations,step.Reply);

            foreach(var p in locations) places.Items.Add(mode.SelectedIndex==0 ? p.Describe(ui.Evidence) : p.Source+"　"+ui.Evidence(p.Label));
            places.Enabled=locations.Length>0;
            if(places.Enabled) places.SelectedIndex=place>=0 && place<locations.Length ? place : 0;
            binding=false;
            Explain();
        }

        void Explain()
        {
            var p=places.SelectedIndex<0 ? null : locations[places.SelectedIndex];
            if(p==null)
            {
                gates.Text=At<0 ? "" : ui.Text(mode.SelectedIndex>0 ? "未定位到相符位置。仍須核對未解析的條件、計數與安裝版本。" :
                    "本機未定位到判斷。請核對安裝版本與模組，不能推定已完成。");
                return;
            }
            var lines=p.Conditions.Select((condition,i)=>{
                var result=new ReferenceResult(condition.Instruction,lookup(condition.Name),lookup);
                return ui.Text(p.Origin(i))+"　"+condition.Name+"　"+ui.Evidence(condition.Instruction.Expression)+
                    "\r\n"+ui.Text("草稿")+"　"+ui.Text(result.DraftText)+"　｜　"+ui.Text("已存")+"　"+ui.Text(result.SavedText)+
                    "　｜　"+ui.Text("對照")+"　"+ui.Text(result.OtherText);
            }).ToArray();
            string note=!p.Exact ? "候選位置，不能反推進度" : lines.Length==0 ? "未解析到變數前置，仍須核對遊戲內條件" :
                !p.Simple ? "只核對單項，整段仍待確認" : "逐項核對此段前置";
            var route=p.Route;
            string speech=route==null ? "" : "\r\n\r\n"+ui.Text("角色台詞")+"　"+DialogueDialog.Words(catalog,route.ActorText,ui)+
                (route.HasReply ? "\r\n\r\n"+ui.Text("玩家答覆")+"　"+DialogueDialog.Words(catalog,route.ReplyText,ui) : "");
            string context=mode.SelectedIndex==0 ? "" : p.Source+"　"+ui.Evidence(p.Label)+"\r\n"+ui.Text(mode.SelectedIndex==1 ?
                "寫入前的條件可能已改變。現在不符合，仍不能排除這條路徑。" :
                "只有讀取目前值的單項符合，請再核對其他條件。")+"\r\n";
            gates.Text=context+ui.Text(note)+"　"+ui.Evidence(p.Hint)+"\r\n"+String.Join("\r\n",lines)+
                (mode.SelectedIndex==1 ? p.Incoming(index,ui.Evidence) : "")+
                "\r\n\r\n"+ui.Text("後續動作（不當作前置）")+"\r\n"+(p.Actions.Length==0 ? ui.Text("未解析到變數動作") :
                String.Join("\r\n",p.Actions.Select(a=>(p.Dialogue ? "" : ui.Text("回應")+" "+a.Response+"　")+a.Name+"　"+ui.Evidence(a.Instruction.Expression))))+speech;
        }
    }
}
