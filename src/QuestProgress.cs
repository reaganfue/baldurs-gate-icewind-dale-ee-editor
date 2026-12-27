using System;
using System.Collections.Generic;
using System.Linq;

namespace ThreeRealms
{
    // Historical evidence, resolution, and current eligibility are independent axes.
    internal enum QuestResult { Active=1, Completed, Failed, Missed, Unknown, Excluded }
    internal sealed class QuestFact
    {
        internal bool? Triggered,Eligible;
        internal QuestResult Result=QuestResult.Unknown;
        internal string Zh="",En="",Route;
        internal bool Terminal,Conflict,NextBlocked;
        internal QuestStep EvidenceStep,SuggestedStep;
        internal bool Excluded {get {return Result==QuestResult.Excluded;}}
        internal bool Blocked {get {return !Terminal && !Conflict && (Triggered!=true || NextBlocked) && Eligible==false;}}
        internal QuestFact Explain(string zh,string en) { Zh=zh;En=en;return this; }
        internal QuestFact Occurred(QuestResult result)
        {
            Triggered=true; Result=result;
            Terminal=result!=QuestResult.Active && result!=QuestResult.Unknown;
            return this;
        }
        internal static int Choice(bool? value) {return !value.HasValue ? 3 : value.Value ? 1 : 2;}
        internal bool Matches(int trigger,int outcome,int gate)
        {
            return (trigger==0 || trigger==Choice(Triggered)) && (outcome==0 || outcome==(int)Result || (outcome==7 && Blocked)) &&
                (gate==0 || (!Terminal && gate==Choice(Eligible)));
        }
    }

    internal sealed partial class QuestProgress
    {
        readonly string game;
        readonly GlobalVariables globals;
        readonly SaveData data;
        readonly WorldReferences index;
        readonly Dictionary<QuestStep,QuestFact> facts=new Dictionary<QuestStep,QuestFact>();
        readonly Dictionary<QuestFlow,QuestFact> tasks=new Dictionary<QuestFlow,QuestFact>();
        readonly bool fish,wine,llew,nym,unreadable;
        readonly HashSet<string> inventory;
        internal QuestProgress(string game,GlobalVariables globals,SaveData data,WorldReferences index)
        {
            // Some shipped games share identical script names, variable names and values.
            if(index!=null && index.GameId!=game) index=null;
            this.game=game; this.globals=globals; this.data=data; this.index=index;
            if(game=="IWDEE" && data!=null && index!=null)
            {
                this.data=data.SavedCopy();
                inventory=InheritanceView.HeldItems(this.data,out unreadable);
                var routes=new IwdProgress(this.data,index);
                fish=routes.FishRoutes(); wine=routes.WineRoutes();
                llew=IwdTimers.LlewRoutes(index); nym=IwdTimers.NymRoutes(index);
            }
        }
        int? Value(string key)
        {
            var row=globals.Find(key);
            return row==null || row.ReadOnlyReason!=null ? null : row.Original;
        }
        internal bool Aggregate(QuestFlow flow)
        {
            return TaskKey(flow)!=null || game=="IWDEE" && (flow.Steps.All(s=>s.Key.Equals("DAMIEN_QUEST",StringComparison.OrdinalIgnoreCase)) ||
                flow.Steps.All(s=>s.Key.Equals("DRUNK_QUEST",StringComparison.OrdinalIgnoreCase))) || GuideTask(flow);
        }
        internal QuestFact Read(QuestFlow flow,int position,int level)
        {
            if(level==2 && Aggregate(flow))
            {
                QuestFact task;
                if(!tasks.TryGetValue(flow,out task))
                {
                    string key=TaskKey(flow);
                    task=key!=null ? TaskState(flow,key) : GuideTask(flow) ? GuideSummary(flow) : Assess(flow.Steps[0],true);
                    tasks[flow]=task;
                }
                return task;
            }
            // Branches without an authored aggregate show evidence for each matching
            // step. Parent only controls navigation, never event history.
            var step=flow.Steps[position];
            QuestFact fact;
            if(!facts.TryGetValue(step,out fact))
            {
                fact=Milestone(flow,step) ?? Conditions(flow,step) ?? Assess(step,false);
                facts[step]=fact=CheckChoice(flow,step,fact);
            }
            return fact;
        }
        internal static bool IsBranch(QuestFlow flow,int position)
        {
            var step=flow.Steps[position];
            return step.Parent==0 || flow.Steps.Count(s=>s.Parent==step.Parent)>1;
        }
        QuestFact Assess(QuestStep step,bool task)
        {
            string key=step.Key.ToUpperInvariant();
            int? stage=Value(key);
            var f=new QuestFact();
            if(game=="IWDEE" && (key=="DAMIEN_QUEST" || key=="DRUNK_QUEST"))
            {
                if(key=="DAMIEN_QUEST" ? !fish : !wine) return Unverified(f);
                return key=="DAMIEN_QUEST" ? Fish(f,stage,step.Value,task) : Wine(f,stage,step,task);
            }
            if(game=="IWDEE" && (key=="LLEW_SHIELD" || key=="NYM_SHIELD"))
                return Shield(f,stage,step.Value,key=="NYM_SHIELD");
            if(game=="IWDEE" && key.StartsWith("SPAWN_",StringComparison.Ordinal))
            {
                string item=key=="SPAWN_ERRIS" ? "TALE3" : key=="SPAWN_GEDDIAN" ? "TALE1" :
                    key=="SPAWN_GILES" ? "TALE2" : key=="SPAWN_ZIERKKI" ? "TALE4" : null;
                if(item!=null && stage==1 && index!=null && index.ContainerTransfer(step.Source,key,item))
                    return f.Occurred(QuestResult.Active).Explain("石棺已觸發，請另查道別進度。",
                        "Sarcophagus triggered. Verify the farewell separately.");
            }
            if(!stage.HasValue)
                f.Explain("沒有可判讀的已存值。","No readable saved value.");
            else if(game=="BGEE" && key=="HELPMINSC")
            {
                if(stage==2) return f.Explain("多個來源都會寫入 2。請核對救援、離隊及死亡紀錄。",
                    "Multiple sources set 2. Check the rescue, departure and death records.");
                if(step.Value==1 && (stage==0 || stage==1))
                {
                    f.Triggered=stage==1;
                    if(stage==1) f.Result=QuestResult.Active;
                }
            }
            else if(game=="BGEE" && step.Value==stage)
            {
                switch(key)
                {
                    case "BEATSHARTEEL": if(stage==1) f.Occurred(QuestResult.Failed); break;
                    case "HELPTREMAIN": if(stage==3) f.Occurred(QuestResult.Missed); else if(stage==1) f.Occurred(QuestResult.Active); break;
                    case "TREMAINMOVE": if(stage==4) f.Occurred(QuestResult.Completed); break;
                }
            }
            else if(game=="BG2EE" && stage==step.Value &&
                (key=="KELDORNPASSESHOUSE" || key=="KELDORNLEAVE" || key=="KELDORNFAMILYGONE"))
                f.Occurred(key=="KELDORNLEAVE" && stage==99 ? QuestResult.Completed : QuestResult.Active);

            if(game=="BG2EE" && key=="KELDORNESTATE" && stage==1)
                return f.Explain("凱東與瑪利雅都可留下這筆會面紀錄。","Both Keldorn and Maria can set this meeting flag.");
            if(!f.Terminal) f.Eligible=Gate(step);
            return f;
        }
        static QuestFact Unverified(QuestFact f)
        {
            return f.Explain("請先載入腳本索引並核對本機對話。","Load the script index and check local dialogue.");
        }
        QuestFact Fish(QuestFact f,int? stage,int? reference,bool task)
        {
            bool done=data.SavedJournal(2).Contains(34119), active=data.SavedJournal(1).Contains(34144);
            if((done && (active || (stage.HasValue && stage!=2))) || (stage==2 && active))
                return new QuestFact {Conflict=true}.Explain("日誌與階段互相衝突，核對 #34119、#34144。","Conflicting stage or journal. Check #34119 and #34144.");
            if(stage==2 && !done)
                return f.Explain("缺完成日誌 #34119。","Missing completion journal #34119.");
            if(stage==2 && done && (task || reference==2))
                return f.Occurred(QuestResult.Completed).Explain("#34119 已歸還漁獲，向加斯帕問起兒子。","#34119 Fish returned. Ask Gaspar about his son.");
            if(stage==1 && (task || reference==1))
                return f.Occurred(QuestResult.Completed).Explain("留下漁獲，查看加斯帕的反應。","Fish kept. Check Gaspar's reaction.");
            if(stage==0 && reference==2 && !task)
            {
                f.Eligible=Has("FISH");
                return f.Explain("S2/R5 或 S6/R14，確認直接攜帶 FISH。","S2/R5 or S6/R14. Check direct possession of FISH.");
            }
            if(stage==0 && active && (task || reference==0))
                return f.Occurred(QuestResult.Active).Explain("#34144 到橋另一端湖岸找魚。","#34144 Search the lakeshore across the bridge.");
            return f;
        }
        bool? Has(string item)
        {
            return inventory.Contains(item) ? true : unreadable ? (bool?)null : false;
        }
        QuestFact Wine(QuestFact f,int? stage,QuestStep step,bool task)
        {
            bool delivered=data.SavedJournal(2).Contains(34194), advised=data.SavedJournal(4).Contains(34189);
            if((delivered && (advised || data.SavedJournal(1).Contains(34187))) ||
                ((delivered || advised) && stage!=3))
                return new QuestFact {Conflict=true}.Explain("請核對結算日誌與階段。","Check conflicting stage and journal entries.");
            if(stage==3)
            {
                if(!delivered && !advised)
                    return f.Explain("已到結算階段，路線不明。","Final stage. Route unknown.");
                if(task || (step.Value==3 && step.Journal==(delivered ? 34194 : 34189)))
                    return f.Occurred(QuestResult.Completed).Explain(delivered ? "#34194 交酒" : "#34189 勸說",
                        delivered ? "#34194 Wine delivered" : "#34189 Advice given");
            }
            if(!task && stage==0 && step.Journal==34189)
            {
                f.Route="S2/R11 · S12/R39";
                bool? any=false;
                var eligible=new List<string>();
                foreach(var actor in data.Actors)
                {
                    var qualifies=IwdProgress.AdviceEligible(actor);
                    any|=qualifies;
                    if(qualifies==true) eligible.Add("#"+(actor.PartyOrder+1));
                }
                f.Eligible=any;
                string names=String.Join(", ",eligible);
                return f.Explain(f.Route+" 同一人基礎智力 16、魅力 15。符合者 "+names,
                    f.Route+" Base INT 16 and CHA 15 on one speaker. Eligible "+names);
            }
            if(!task && (stage==0 || stage==1 || stage==2) && step.Journal==34194)
            {
                f.Eligible=Has("WINE");
                return f.Explain("核對直接攜帶的酒 WINE。","Check direct possession of WINE.");
            }
            if(stage==1 && (task || step.Value==1)) f.Occurred(QuestResult.Active);
            return f;
        }
        QuestFact Shield(QuestFact f,int? stage,int? reference,bool enchanted)
        {
            if(!(enchanted ? nym : llew)) return Unverified(f);
            if(reference==1)
            {
                if(stage==0) f.Triggered=false;
                if(stage==1)
                {
                    f.Occurred(QuestResult.Active);
                    f.Terminal=true; // The offer has already been accepted. Test the timer at collection.
                }
                return f;
            }
            if(stage==2) return f.Occurred(QuestResult.Completed);
            if(stage!=1) return f;
            f.Triggered=false;
            int? deadline=Value(enchanted ? "NYM_TIMER" : "LLEW_TIMER");
            long now=data.SavedGameTime*15L;
            if(!deadline.HasValue || deadline<=0 || now==0 || now>Int32.MaxValue)
                return f.Explain("計時資料不足。","Missing or invalid timer.");
            if(now>deadline.Value && Value(enchanted ? "SPRITE_IS_DEADNYM" : "SPRITE_IS_DEADDIRTLLEW")>0)
                return f.Explain("計時已過，但有死亡計數。請先確認能否交談。","Timer passed. A death was recorded. Check availability first.");
            f.Eligible=now>deadline.Value;
            string ticks=now+" / "+deadline.Value;
            if(now<deadline) return f.Explain("等待期限 "+ticks,"Waiting for timer "+ticks);
            if(now==deadline) return f.Explain("正好在到期界線，繼續等待。","At the timer boundary. Wait a little longer.");
            return f.Explain("已過期限，可詢問。尚未領取。","Timer passed. Ask about the shield. Collection is unconfirmed.");
        }
        bool? Gate(QuestStep step)
        {
            if(index==null || index.Incomplete || !step.Value.HasValue) return null;
            var places=BranchEvidence.Locate(index,step.Key,step.Source,step.Value);
            if(step.Reply>=0) places=BranchEvidence.ForReply(index,places,step.Reply);
            if(places.Length!=1 || !places[0].Simple || !places[0].Exact || places[0].Conditions.Length==0) return null;
            bool? result=true;
            foreach(var condition in places[0].Conditions)
            {
                var rule=condition.Instruction;
                result &= rule.IsPair ? rule.EvaluatePair(Value(rule.LeftKey),Value(rule.RightKey)) :
                    rule.Evaluate(Value(condition.Name));
            }
            return result;
        }
    }
}
