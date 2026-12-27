using System;
using System.Linq;

namespace ThreeRealms
{
    internal sealed partial class QuestProgress
    {
        static bool Opposite(QuestStep a,QuestStep b)
        {
            string key=a.Key.ToUpperInvariant(), other=b.Key.ToUpperInvariant();
            if(key==other)
            {
                if(!a.Value.HasValue || !b.Value.HasValue || a.Value==b.Value) return false;
                if(key=="DRUNK_QUEST") return false;
                if(key=="BD_CAELAR_FATE") return true;
                return (key=="BODHIJOB" && (a.Value==2 || a.Value==3) && (b.Value==2 || b.Value==3)) ||
                    (OneOf(key,"DAMIEN_QUEST","PLAYER1PRIDE","PLAYER1SELFISH","PLAYER1WRATH") && a.Value>0 && b.Value>0);
            }
            if(FortOutcomes.Contains(key)) return FortOutcomes.Contains(other);
            if(OneOf(key,"ANOMENISKNIGHT","ANOMENISNOTKNIGHT")) return OneOf(other,"ANOMENISKNIGHT","ANOMENISNOTKNIGHT");
            return (OneOf(key,"WORKINGFORARAN","ARANJOB") && OneOf(other,"WORKINGFORBODHI","BODHIJOB")) ||
                (OneOf(key,"WORKINGFORBODHI","BODHIJOB") && OneOf(other,"WORKINGFORARAN","ARANJOB"));
        }

        QuestFact CheckChoice(QuestFlow flow,QuestStep step,QuestFact original)
        {
            if(original.Conflict || original.Triggered==true) return original;
            foreach(var alternative in flow.Steps)
            {
                bool wine=step.Journal>0 && alternative.Journal>0 && step.Journal!=alternative.Journal &&
                    Same(step.Key,"DRUNK_QUEST") && Same(alternative.Key,step.Key) && step.Value==3 && alternative.Value==3;
                if(!wine && !Opposite(step,alternative)) continue;
                if(Value(alternative.Key)!=alternative.Value) continue;
                // Inspect the positive evidence directly. Never chain one exclusion into another.
                var chosen=Milestone(flow,alternative) ?? Assess(alternative,false);
                if(chosen.Triggered!=true) continue;
                string proof=alternative.Key+"="+alternative.Value+(wine ? " #"+alternative.Journal : "");
                return new QuestFact {Result=QuestResult.Excluded,Terminal=true}.Explain(
                    "已存紀錄 "+proof+" 指向互斥路線，請核對該選擇。",
                    "Saved evidence "+proof+" points to the other route. Check that choice.");
            }
            return original;
        }

        internal bool HasConflict(QuestFlow flow)
        {
            return (Aggregate(flow) && Read(flow,0,2).Conflict) || Enumerable.Range(0,flow.Steps.Length).Any(i=>Read(flow,i,0).Conflict);
        }

        internal bool CanFollow(QuestStep step)
        {
            if(game!="BGEE" || !Same(step.Key,"BD_NEERA_PLOT") || Value(step.Key)!=13 ||
                (step.Value!=14 && step.Value!=15)) return true;
            int? items=Value("BD_NEERA_ITEMS");
            return items>=0 && Same(step.Source,"BDNEERAJ.DLG") && step.Value==(items<5 ? 14 : 15);
        }

        internal bool VerifiedTarget(QuestStep step)
        {
            if(!step.Value.HasValue || !CanFollow(step)) return false;
            // Verify the destination separately from what the save proves about the starting step.
            return Recorded(step,QuestResult.Active,"","",true).Triggered==true;
        }

        // Targets are checks to make in game. None of these hints sets an event or grants eligibility.
        internal int[] Suggestions(QuestFlow flow)
        {
            var ids=Enumerable.Range(0,flow.Steps.Length).ToArray();
            if(HasConflict(flow) || (Aggregate(flow) && Read(flow,0,2).Terminal)) return new int[0];
            // Neera's saved ingredient count selects a particular dialogue
            // source even when two nodes share value 15. Keep that check below.
            if(GuideTask(flow) && !Same(flow.Steps[0].Key,"BD_NEERA_PLOT"))
                return GuideTargets(flow,Read(flow,0,2));
            Func<int,bool> candidate=i=>{
                var fact=Read(flow,i,0);
                return fact.Triggered!=true && !fact.Terminal && !fact.Blocked;
            };
            Func<string,int,bool> recorded=(key,n)=>ids.Any(i=>Same(flow.Steps[i].Key,key) &&
                flow.Steps[i].Value==n && Read(flow,i,0).Triggered==true);
            Func<string,int,int[]> target=(key,n)=>ids.Where(i=>candidate(i) && Same(flow.Steps[i].Key,key) &&
                flow.Steps[i].Value==n && VerifiedTarget(flow.Steps[i])).ToArray();
            string start=flow.Steps[0].Key.ToUpperInvariant();
            if(Guided(start) && CompanionArc(flow,start))
            {
                int n=Destination(start,Value(start));
                return n>=0 && Read(flow,0,2).Eligible==true ? target(start,n) : new int[0];
            }
            if(start=="ZGARODR1JOB" && StoryArc(flow,start))
            {
                var proof=Read(flow,0,2).EvidenceStep;
                if(proof==null) return new int[0];
                if(Same(proof.Key,"WHEELCANTURNFINALSEAL") && proof.Value==1) return target(proof.Key,2);
                if(Same(proof.Key,"CLOSEDEMOGORGONTEMPLE") && proof.Value==1) return target("HELMRITUALDONE",1);
                if(Same(proof.Key,"ODRENRITUALDONE") && Value("DEMOGORGONWARNED")==0)
                    return target("DEMOGORGONWARNED",1);
                return new int[0];
            }
            if(start=="DORNPLOT" && recorded("DORNPLOT",4)) return target("DORNPLOT",5);
            if(start=="HJOLLDER_QUEST")
            {
                if(recorded("GEM_ACTIVE",1)) return target("HOW_COMPLETED",1);
                if(recorded("HJOLLDER_QUEST",13)) return target("GEM_ACTIVE",1);
                for(int stage=12;stage>=11;stage--)
                    if(recorded("HJOLLDER_QUEST",stage)) return target("HJOLLDER_QUEST",stage+1);
                if(recorded("HJOLLDER_QUEST",10))
                    return recorded("LOOKED_MIRROR",1) ? target("HJOLLDER_QUEST",11) : target("LOOKED_MIRROR",1);
                if(recorded("HJOLLDER_QUEST",6)) return target("HJOLLDER_QUEST",7);
            }
            if(start=="MASTER_QUEST" && recorded("MASTER_QUEST",6))
                return Value("SPRITE_IS_DEADLUREMASTER")==1 ? target("MASTER_QUEST",7) : new int[0];
            if(start=="ANOMENGOESTRIAL" && recorded("ANOMENGOESTRIAL",2))
                return target("ANOMENISKNIGHT",1).Concat(target("ANOMENISNOTKNIGHT",1)).ToArray();
            if(start=="SHADOWWORK")
            {
                if(recorded("BODHIJOB",5)) return new int[0];
                if(recorded("WORKINGFORARAN",1) && !Value("ARANJOB").HasValue) return target("ARANJOB",1);
            }
            if(start=="BEGINCHALLENGE1" && recorded(start,9)) return target(start,12);
            if(start=="BD_NEERA_PLOT" && recorded(start,12)) return target(start,13);
            if(start=="BD_NEERA_PLOT" && recorded(start,13)) return target(start,14).Concat(target(start,15)).ToArray();
            if(start=="JAHEIRACURSED" && recorded(start,8)) return target(start,10);
            if(start=="FLOODED" && recorded(start,2)) return target(start,3);
            if(start=="BD_BF_ATTACK" && ids.Any(i=>Read(flow,i,0).Terminal)) return new int[0];
            return ids.Where(i=>candidate(i) && Read(flow,i,0).Eligible==true &&
                VerifiedTarget(flow.Steps[i])).ToArray();
        }
    }
}
