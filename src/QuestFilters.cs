using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal sealed partial class QuestFlowDialog
    {
        readonly ComboBox level=Picker("Level"), trigger=Picker("Trigger"), outcome=Picker("Outcome"), gate=Picker("Gate");
        readonly Button locate=ReferenceUi.Button("目前進度","FlowLocate");
        static readonly GlobalVariables EmptyGlobals=new GlobalVariables(new byte[0],0,0);
        QuestProgress evidence;
        SaveData savedData;
        int[] suggested=new int[0];
        int[] savedSteps=new int[0];
        readonly Button currentStep=TrailButton("FlowCurrent",Color.FromArgb(225,238,241));
        readonly Button nextHint=TrailButton("FlowNextHint",Color.FromArgb(251,232,193));
        ContextMenuStrip choiceMenu;

        static Button TrailButton(string name,Color paper)
        {
            var button=new Button {Name=name,Dock=DockStyle.Fill,Margin=Padding.Empty,FlatStyle=FlatStyle.Flat,
                BackColor=paper,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(6,0,0,0),
                AutoEllipsis=true,UseMnemonic=false,Cursor=Cursors.Hand};
            button.FlatAppearance.BorderSize=0;
            return button;
        }

        internal void SetEvidence(SaveData saved,WorldReferences references)
        {
            if(choiceMenu!=null) choiceMenu.Close();
            savedData=saved;
            index=references;
            evidence=NoSnapshot ? new QuestProgress(gameId,EmptyGlobals,null,null) :
                new QuestProgress(gameId,saved==null ? variables : saved.Globals,saved,references);
            var location=at<0 ? null : LocationInBook();
            Filter(location==null ? null : location.Key,location,null,true);
        }
        void SetupFilters()
        {
            evidence=new QuestProgress(gameId,variables,null,index);
            foreach(var box in new[]{level,trigger,outcome,gate})
                box.SelectedIndexChanged+=delegate {if(!binding) Filter(null);};
            VersionChanged+=delegate {if(choiceMenu!=null) choiceMenu.Close();};
            FormClosed+=delegate {if(choiceMenu!=null) choiceMenu.Close();};
            Disposed+=delegate {if(choiceMenu!=null) choiceMenu.Close();};
            currentStep.Click+=delegate { ChooseStep(currentStep,savedSteps); };
            nextHint.Click+=delegate { ChooseStep(nextHint,suggested); };
            locate.Click+=delegate {
                if(Current==null || stale) return;
                if(evidence.HasConflict(Current))
                {
                    status.Text=T("證據衝突，請先核對同槽紀錄。","Conflicting evidence. Verify this save first.");
                    return;
                }
                var positions=Enumerable.Range(0,Current.Steps.Length);
                var choices=suggested;
                if(choices.Length==0 && evidence.Aggregate(Current))
                {
                    var step=evidence.Read(Current,0,2).EvidenceStep;
                    if(step!=null) choices=new[]{Array.IndexOf(Current.Steps,step)};
                    if(evidence.GuideTask(Current)) { ChooseStep(locate,choices); return; }
                }
                if(choices.Length==0) choices=positions.Where(i=>evidence.Read(Current,i,0).Triggered==true &&
                    evidence.Read(Current,i,0).Terminal).ToArray();
                if(choices.Length==0) choices=positions.Where(i=>evidence.Read(Current,i,0).Triggered==true).ToArray();
                ChooseStep(locate,choices);
            };
        }
        void ChooseStep(Button anchor,int[] choices)
        {
            if(stale || Current==null) return;
            if(choices.Length==1) {SelectStep(choices[0]);return;}
            if(choices.Length==0)
            {
                status.Text=T("目前位置無法判定，請核對已存證據。","No clear progress. Check saved evidence.");
                return;
            }
            var menu=choiceMenu=new ContextMenuStrip();
            var original=Current;
            var snapshot=evidence;
            var dispatcher=System.Threading.SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
            foreach(int i in choices)
            {
                int n=i;
                menu.Items.Add(stepBox.Items[i].ToString(),null,delegate {
                    if(!stale && original==Current && snapshot==evidence) SelectStep(n);
                });
            }
            menu.Closed+=delegate {
                choiceMenu=null;
                // Both window handles may already be gone. Let the UI thread unwind Close
                // before it disposes the menu, even when the entire tree was dismissed.
                dispatcher.Post(delegate {menu.Dispose();},null);
            };
            menu.Show(anchor,0,anchor.Height);
        }
        void Labels(ComboBox box,string name,string[] labels)
        {
            int selected=Math.Max(0,box.SelectedIndex);
            box.Items.Clear();
            box.Items.AddRange(labels);
            box.AccessibleName=name;
            box.SelectedIndex=selected;
        }
        void FormatFilters()
        {
            Labels(level,T("判斷層級","Level"),ui.English ? new[]{"Step","Branch","Quest"} : new[]{"節點","分支","任務"});
            Labels(trigger,T("觸發","Trigger"),ui.English ? new[]{"All triggers","Triggered","Not triggered","Unknown"} :
                new[]{"全部觸發狀態","已觸發","未觸發","無法判定"});
            Labels(outcome,T("進展","Outcome"),ui.English ? new[]{"All outcomes","In progress","Completed","Failed","Missed","Unconfirmed","Excluded","Blocked"} :
                new[]{"全部進展","進行中","已完成","已失敗","已錯過","待核對","互斥","卡關"});
            Labels(gate,T("下一步條件","Next step"),ui.English ? new[]{"All conditions","Met","Not met","Unknown"} :
                new[]{"全部下一步條件","符合","不符合","無法判定"});
            locate.Text=T("回到目前進度","Find progress");
        }
        bool StatusMatches(QuestFlow flow,int position)
        {
            return (trigger.SelectedIndex==0 && outcome.SelectedIndex==0 && gate.SelectedIndex==0) ||
                evidence.Read(flow,position,level.SelectedIndex).Matches(trigger.SelectedIndex,outcome.SelectedIndex,gate.SelectedIndex);
        }
        string Marker(QuestFact fact)
        {
            if(fact.Excluded) return T("互斥","Excluded");
            if(fact.Conflict) return T("證據衝突 · 待核對","Conflict · Unconfirmed");
            return (fact.Blocked ? T("卡關 · ","Blocked · ") : "")+trigger.Items[QuestFact.Choice(fact.Triggered)]+" · "+outcome.Items[(int)fact.Result];
        }
        void MarkChart()
        {
            var flow=Current;
            suggested=flow==null || stale ? new int[0] : evidence.Suggestions(flow);
            var facts=flow==null ? new QuestFact[0] :
                Enumerable.Range(0,flow.Steps.Length).Select(i=>evidence.Read(flow,i,0)).ToArray();
            UpdateTrail(flow,facts);
            if(flow==null) return;
            // The quest view may identify exactly one saved milestone even if
            // the step view cannot establish the full history of that branch.
            if(level.SelectedIndex==2 && savedSteps.Length==1 && evidence.GuideTask(flow))
                facts[savedSteps[0]]=evidence.Read(flow,0,2);
            var selected=hits.Where(h=>h.Flow==Current).Select(h=>h.Position).ToArray();
            for(int i=0;i<facts.Length;i++)
            {
                var fact=facts[i];
                bool target=suggested.Contains(i);
                string label=(stale && verified ? T("舊快照 · ","Stale · ") : "")+
                    (target ? T("建議核對 · ","Check next · ") : "")+Marker(fact)+(fact.Route==null ? "" : " · "+fact.Route);
                chart.Mark(i,fact,label,selected.Contains(i),savedSteps.Contains(i),target,stale,ui.English);
            }
        }
        string StepName(int i)
        {
            return (i+1).ToString("00")+"  "+ui.Text(Current.Steps[i].Title);
        }
        void UpdateTrail(QuestFlow flow,QuestFact[] facts)
        {
            savedSteps=new int[0];
            string here="",hint="";
            if(flow==null) {here=T("未選取任務","No quest selected");}
            else if(stale)
            {
                here=T("資料過期","Stale save");
                hint=T("等待存檔完成，再按「立即更新」。","Wait for saving to finish, then refresh.");
            }
            else if(evidence.HasConflict(flow))
            {
                here=T("證據衝突","Conflicting evidence");
                hint=T("請先核對同槽的日誌與對話。","Check this save's journal and dialogue.");
            }
            else
            {
                var task=evidence.Aggregate(flow) ? evidence.Read(flow,0,2) : null;
                int proof=task==null || task.EvidenceStep==null ? -1 : Array.IndexOf(flow.Steps,task.EvidenceStep);
                // Never use display order, the selected node, or a draft/reference match as progress.
                bool authored=evidence.GuideTask(flow);
                savedSteps=proof>=0 ? new[]{proof} : authored ? new int[0] : Enumerable.Range(0,facts.Length)
                    .Where(i=>facts[i].Triggered==true && !facts[i].Excluded &&
                        (task==null || !task.Terminal || facts[i].Result==task.Result)).ToArray();
                var known=task!=null && (authored || task.Triggered==true) ? task : savedSteps.Length==1 ? facts[savedSteps[0]] : null;
                if(savedSteps.Length==1)
                    here=(known.Blocked ? T("卡關","Blocked") : outcome.Items[(int)known.Result].ToString())+"   "+StepName(savedSteps[0]);
                else if(savedSteps.Length>1)
                    here=savedSteps.Length+T(" 個已存節點，點選查看"," recorded steps. Choose one");
                else here=known!=null ? Marker(known) : T("尚無法定位","Position unconfirmed");
                if(suggested.Length>0)
                    hint=suggested.Length==1 ? StepName(suggested[0]) :
                        suggested.Length+T(" 條可能路線，點選查看"," possible routes. Choose one");
                else if(known!=null)
                    hint=(ui.English ? known.En : known.Zh).Split('\n').Last().Trim();
                if(hint.Length==0)
                    hint=index==null ? T("請核對日誌並載入遊戲資料。","Check the journal and load game data.") :
                        T("選取節點，核對日誌與對話條件。","Select a step to check the journal and dialogue.");
            }
            currentStep.Enabled=savedSteps.Length>0;
            nextHint.Enabled=suggested.Length>0;
            currentStep.AccessibleName=currentStep.Text=T("已存進度   ","Saved   ")+here;
            nextHint.AccessibleName=nextHint.Text=hint=="" ? "" :
                (nextHint.Enabled ? T("下一步   ","Next   ") : T("提示   ","Hint   "))+hint;
        }
        string Directions(QuestFlow flow,QuestFact fact)
        {
            if(stale) return T("資料過期，請重試。","Stale. Retry.")+"\r\n";
            if(!fact.Conflict && evidence.HasConflict(flow))
                return T("同一任務有證據衝突，請核對同槽日誌及對話。","Conflicting evidence in this quest. Check this save's journal and dialogue.")+"\r\n";
            if(fact.Excluded || fact.Conflict) return "";
            if(fact.Blocked)
                return T("卡關原因  ","Blocked · ")+(String.IsNullOrEmpty(fact.En) ?
                    T("前置尚未滿足。請開啟卡關分析核對條件。","Requirements unmet. Inspect conditions for details.") :
                    ui.English ? fact.En : fact.Zh)+"\r\n";
            if(flow!=Current || suggested.Length==0) return "";
            return T("建議核對  ","Check next · ")+String.Join(" / ",suggested.Select(i=>
                (i+1).ToString("00")+" "+ui.Text(flow.Steps[i].Title)))+"\r\n";
        }
        internal bool AllowPreview(QuestFlow flow,QuestStep step,bool follow)
        {
            int position=Array.IndexOf(flow.Steps,step);
            var fact=evidence.Read(flow,position,0);
            if(follow && evidence.Aggregate(flow))
            {
                if(evidence.Read(flow,0,2).Terminal) return false;
                string key=flow.Steps[0].Key.ToUpperInvariant();
                if(evidence.GuideTask(flow) || key=="ZGARODR1JOB" || key=="BD_SDD223" || key=="OHN_MIRONDA_PLOT")
                    return !stale && evidence.Suggestions(flow).Contains(position);
            }
            return !stale && !fact.Excluded && !fact.Blocked && !evidence.HasConflict(flow) &&
                (follow ? !fact.Terminal && evidence.VerifiedTarget(step) : evidence.CanFollow(step));
        }
        internal string SavedHeading(QuestFlow flow,QuestStep step)
        {
            int i=Array.IndexOf(flow.Steps,step);
            var task=evidence.Aggregate(flow) ? evidence.Read(flow,0,2) : null;
            bool direct=task!=null && task.EvidenceStep==step && evidence.GuideTask(flow);
            var fact=direct ? task : evidence.Read(flow,i,0);
            string title=direct ? T("已存任務  ","Saved quest  ") : T("已存進度  ","Saved progress  ");
            string message=title+Marker(fact)+"\r\n"+Directions(flow,fact)+(fact.Blocked ? "" : (ui.English ? fact.En : fact.Zh)+"\r\n");
            if(task!=null && !direct)
            {
                message+=T("已存任務  ","Saved quest  ")+Marker(task)+"\r\n"+(ui.English ? task.En : task.Zh)+"\r\n";
            }
            if(Moved) return message;
            return message+(Draft.HasChanges ? T("草稿預覽與來源核對","Draft preview and sources") : T("條件與來源核對","Conditions and sources"))+"\r\n";
        }
        string Explain()
        {
            var f=evidence.Read(Current,at,level.SelectedIndex);
            string reason=ui.English ? f.En : f.Zh;
            if(reason.Length==0 && !f.Triggered.HasValue && !f.Blocked)
                reason=T("證據不足，請核對來源與日誌。","Insufficient evidence. Check the source and journal.");
            return (level.SelectedIndex==1 ? T("分支內節點","Step in branch") :
                level.SelectedIndex==2 && !evidence.Aggregate(Current) ? T("任務 · 節點摘要","Quest · Step summary") : level.Text)+" · "+Marker(f)+"\r\n"+T("下一步條件  ","Conditions  ")+
                (f.Terminal ? T("不適用","N/A") : gate.Items[QuestFact.Choice(f.Eligible)].ToString())+"\r\n"+
                Directions(Current,f)+(reason.Length>0 && !f.Blocked ? reason+"\r\n" : "");
        }
    }
}
