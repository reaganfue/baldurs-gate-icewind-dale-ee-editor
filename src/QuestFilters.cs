using System;
using System.Linq;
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

        internal void SetEvidence(SaveData saved,WorldReferences references)
        {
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
            locate.Click+=delegate {
                if(Current==null) return;
                var positions=Enumerable.Range(0,Current.Steps.Length);
                var choices=positions.Where(i=>evidence.Read(Current,i,0).Eligible==true).ToArray();
                if(choices.Length==0)
                    choices=positions.Where(i=>evidence.Read(Current,i,0).Triggered==true).ToArray();
                if(choices.Length==1) SelectStep(choices[0]);
                else if(choices.Length==0)
                    status.Text=T("目前位置無法判定，請核對已存證據。","No clear progress. Check saved evidence.");
                else
                {
                    var menu=new ContextMenuStrip();
                    foreach(int i in choices)
                    {
                        int n=i;
                        menu.Items.Add(stepBox.Items[i].ToString(),null,delegate {SelectStep(n);});
                    }
                    menu.Closed+=delegate {menu.Dispose();};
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
            Labels(outcome,T("進展","Outcome"),ui.English ? new[]{"All outcomes","In progress","Completed","Failed","Missed","Unconfirmed"} :
                new[]{"全部進展","進行中","已完成","已失敗","已錯過","待核對"});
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
            return trigger.Items[QuestFact.Choice(fact.Triggered)]+" · "+outcome.Items[(int)fact.Result];
        }
        void MarkChart()
        {
            if(Current==null) return;
            var selected=hits.Where(h=>h.Flow==Current).Select(h=>h.Position).ToArray();
            chart.Mark(i=>{
                var fact=evidence.Read(Current,i,0);
                return Marker(fact)+(fact.Route==null ? "" : " · "+fact.Route);
            },i=>selected.Contains(i));
        }
        internal string SavedHeading(QuestFlow flow,QuestStep step)
        {
            int i=Array.IndexOf(flow.Steps,step);
            var fact=evidence.Read(flow,i,0);
            string message=T("已存進度  ","Saved progress  ")+Marker(fact)+"\r\n"+(ui.English ? fact.En : fact.Zh)+"\r\n";
            if(Moved) return message;
            return message+(Draft.HasChanges ? T("草稿預覽與來源核對","Draft preview and sources") : T("條件與來源核對","Conditions and sources"))+"\r\n";
        }
        string Explain()
        {
            var f=evidence.Read(Current,at,level.SelectedIndex);
            string reason=ui.English ? f.En : f.Zh;
            if(reason.Length==0 && !f.Triggered.HasValue)
                reason=T("證據不足，請核對來源與日誌。","Insufficient evidence. Check the source and journal.");
            return (level.SelectedIndex==1 ? T("分支內節點","Step in branch") :
                level.SelectedIndex==2 && !evidence.Aggregate(Current) ? T("任務 · 節點摘要","Quest · Step summary") : level.Text)+" · "+Marker(f)+"\r\n"+T("下一步條件  ","Conditions  ")+
                (f.Terminal ? T("不適用","N/A") : gate.Items[QuestFact.Choice(f.Eligible)].ToString())+"\r\n"+
                (reason.Length>0 ? reason+"\r\n" : "");
        }
    }
}
