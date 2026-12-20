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
        ContextMenuStrip choiceMenu;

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
                }
                if(choices.Length==0) choices=positions.Where(i=>evidence.Read(Current,i,0).Triggered==true &&
                    evidence.Read(Current,i,0).Terminal).ToArray();
                if(choices.Length==0) choices=positions.Where(i=>evidence.Read(Current,i,0).Triggered==true).ToArray();
                if(choices.Length==1) SelectStep(choices[0]);
                else if(choices.Length==0)
                    status.Text=T("目前位置無法判定，請核對已存證據。","No clear progress. Check saved evidence.");
                else
                {
                    var menu=choiceMenu=new ContextMenuStrip();
                    var original=Current;
                    var snapshot=evidence;
                    foreach(int i in choices)
                    {
                        int n=i;
                        menu.Items.Add(stepBox.Items[i].ToString(),null,delegate {
                            if(!stale && original==Current && snapshot==evidence) SelectStep(n);
                        });
                    }
                    menu.Closed+=delegate {
                        choiceMenu=null;
                        // WinForms still accesses the dropdown while unwinding Close().
                        BeginInvoke(new Action(menu.Dispose));
                    };
                    menu.Show(locate,0,locate.Height);
                }
            };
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
            suggested=Current==null || stale ? new int[0] : evidence.Suggestions(Current);
            if(Current==null) return;
            var selected=hits.Where(h=>h.Flow==Current).Select(h=>h.Position).ToArray();
            chart.Mark(i=>{
                var fact=evidence.Read(Current,i,0);
                return (stale && verified ? T("舊快照 · ","Stale · ") : "")+(suggested.Contains(i) ? T("建議核對 · ","Check next · ") : "")+Marker(fact)+(fact.Route==null ? "" : " · "+fact.Route);
            },i=>selected.Contains(i),i=>{
                var f=evidence.Read(Current,i,0);
                if(stale) return ReferenceUi.Muted;
                if(f.Excluded || f.Conflict || f.Result==QuestResult.Failed || f.Result==QuestResult.Missed) return Color.Firebrick;
                if(suggested.Contains(i)) return Color.FromArgb(34,84,160);
                if(f.Blocked) return Color.FromArgb(150,79,12);
                if(f.Result==QuestResult.Completed) return Color.FromArgb(22,103,77);
                return f.Triggered==true ? ReferenceUi.Plum : ReferenceUi.Muted;
            });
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
                if(key=="ZGARODR1JOB" || key=="BD_SDD223" || key=="OHN_MIRONDA_PLOT")
                    return !stale && evidence.Suggestions(flow).Contains(position);
            }
            return !stale && !fact.Excluded && !fact.Blocked && !evidence.HasConflict(flow) &&
                (follow ? !fact.Terminal && evidence.VerifiedTarget(step) : evidence.CanFollow(step));
        }
        internal string SavedHeading(QuestFlow flow,QuestStep step)
        {
            int i=Array.IndexOf(flow.Steps,step);
            var fact=evidence.Read(flow,i,0);
            string message=T("已存進度  ","Saved progress  ")+Marker(fact)+"\r\n"+Directions(flow,fact)+(fact.Blocked ? "" : (ui.English ? fact.En : fact.Zh)+"\r\n");
            if(evidence.Aggregate(flow))
            {
                var task=evidence.Read(flow,0,2);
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
