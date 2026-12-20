using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace ThreeRealms
{
    internal sealed partial class QuestProgress
    {
        // Keep each entry's state, response and destination together. A second
        // character's reply must not satisfy a missing condition in this route.
        static bool TestIs(string actual,string expected)
        {
            return Same(Regex.Replace(actual ?? "",@"\s+",""),Regex.Replace(expected,@"\s+",""));
        }

        DialogueRoute Entry(string file,int state,int reply,string guard,string test="")
        {
            if(index==null || index.Incomplete || index.IsOverride(file)) return null;
            return index.DialogueState(file,state).FirstOrDefault(r=>r.Transition==reply &&
                TestIs(r.StateTest,guard) && TestIs(r.ReplyTest,test));
        }

        static bool Sets(DialogueRoute route,QuestStep step)
        {
            return route!=null && route.Actions.Any(a=>Same(a.Name,step.Key) && a.Instruction.Kind=="寫入" &&
                !a.Instruction.IsIncrement && a.Instruction.Value==step.Value);
        }

        bool LeadsTo(DialogueRoute from,string name,int state,int reply,QuestStep step,string test="")
        {
            return from!=null && !from.Ends && Same(from.NextDialog,name) && from.NextState==state &&
                Sets(Entry(name+".DLG",state,reply,"",test),step);
        }

        SaveData partySnapshot;
        SaveData PartySnapshot {get {return partySnapshot ?? (partySnapshot=data.SavedCopy());}}

        bool? InArea(string area)
        {
            var names=PartySnapshot.SavedPartyAreas.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            if(names.Length!=1 || !Regex.IsMatch(names[0],@"\A[A-Za-z0-9_]{1,8}\z")) return null;
            return Same(names[0],area);
        }

        bool? Present(string name)
        {
            var actors=PartySnapshot.Actors.Where(a=>Same(SaveData.SaveText(a.Creature,0x280,32),name)).ToArray();
            if(actors.Length!=1 || actors[0].CurrentHP<=0 || Value("SPRITE_IS_DEAD"+name)>0) return null;
            return true;
        }

        bool? Carrying(string item)
        {
            bool partial;
            var held=InheritanceView.HeldItems(PartySnapshot,out partial);
            return held.Contains(item) ? true : partial ? (bool?)null : false;
        }

        static string Flag(bool? value) {return value.HasValue ? value.Value ? "+" : "-" : "?";}
        static string Number(int? n) {return n.HasValue ? n.Value.ToString() : "?";}
        static QuestFact Checkpoint(bool? met,string evidence,string zh,string en)
        {
            return new QuestFact {Eligible=met}.Explain(evidence+"\r\n"+zh+" 僅核對已存條件，請在遊戲確認對話。",
                evidence+"\r\n"+en+" Saved checks only. Verify the conversation in game.");
        }

        int Destination(string key,int? stage)
        {
            if(key=="BD_SDD223" && (stage==2 || stage==3 || stage==6)) return stage.Value+1;
            if(key=="OHN_MIRONDA_PLOT" && (stage==1 || stage==2))
            {
                // S14/R25 accepts either stage. Prefer delivery over a duplicate purchase.
                if(stage==2 || (data!=null && Carrying("OHNCASK")==true)) return 3;
                return 2;
            }
            return -1;
        }

        static bool Guided(string key) {return key=="BD_SDD223" || key=="OHN_MIRONDA_PLOT";}

        QuestFact Conditions(QuestFlow flow,QuestStep s)
        {
            string key=s.Key.ToUpperInvariant();
            if(!Guided(key) || !CompanionArc(flow,key)) return null;
            if(s.Value!=Destination(key,Value(key))) return new QuestFact();
            if(data==null || !VerifiedTarget(s) || FirstRecord(flow,key).Triggered!=true) return Unverified(new QuestFact());
            return key=="BD_SDD223" ? Necklace(s) : Mironda(s);
        }

        QuestFact Necklace(QuestStep s)
        {
            int? chapter=Value("CHAPTER");
            int limit=s.Value==3 ? 11 : 13;
            bool? early=chapter>=0 ? (bool?)(chapter<limit) : null;
            string head="CHAPTER "+Number(chapter)+" < "+limit+" ["+Flag(early)+"]";
            bool? jaheira=Present("JAHEIRA"), khalid=Present("KHALID");
            if(s.Value==3)
            {
                bool site=Sets(Entry("BDKHALID.DLG",89,217,
                    "!Dead(\"JAHEIRA\") AreaCheck(\"bd3000\") Global(\"BD_SDD223\",\"GLOBAL\",2) GlobalLT(\"chapter\",\"global\",11)"),s);
                bool joined=Sets(Entry("BDKHALIJ.DLG",70,110,
                    "!Dead(\"JAHEIRA\") Global(\"BD_SDD223\",\"GLOBAL\",2) GlobalLT(\"chapter\",\"global\",11) GlobalGT(\"bd_plot\",\"global\",304)"),s);
                int? plot=Value("BD_PLOT");
                bool? area=InArea("BD3000"), later=plot>=0 ? (bool?)(plot>304) : null;
                bool? a=site ? early & jaheira & area : null;
                bool? b=joined ? early & jaheira & later & khalid : null;
                return Checkpoint(a | b,head+" · JAHEIRA ["+Flag(jaheira)+"]\r\nBDKHALID S89/R217 · BD3000 ["+Flag(a)+
                    "]\r\nBDKHALIJ S70/R110 · KHALID ["+Flag(khalid)+"] · BD_PLOT "+Number(plot)+" > 304 ["+Flag(b)+"]",
                    "找卡立德再談。據點與隊內入口分開核對。", "Ask Khalid again. Check the area and party routes separately.");
            }
            if(s.Value==4)
            {
                if(!Sets(Entry("BDKHALID.DLG",102,246,
                    "!Dead(\"JAHEIRA\") Global(\"BD_SDD223\",\"GLOBAL\",3) GlobalLT(\"chapter\",\"global\",13) PartyHasItem(\"MISC33\")"),s))
                    return Unverified(new QuestFact());
                bool? item=Carrying("MISC33");
                return Checkpoint(early & jaheira & item,head+" · JAHEIRA ["+Flag(jaheira)+"] · BDKHALID S102/R246 · MISC33 ["+Flag(item)+"]",
                    "確認賈希拉，再從容器取出寶石交給卡立德。只查直接攜帶。", "Verify Jaheira and hand Khalid the gem. Only direct possession is checked. Take it out of bags.");
            }
            var start=Entry("BDJAHEIJ.DLG",0,0,
                "!Dead(\"khalid\") Global(\"BD_SDD223\",\"GLOBAL\",6) GlobalLT(\"chapter\",\"global\",13) GlobalTimerExpired(\"bd_sdd223_end_timer\",\"global\")");
            if(!LeadsTo(start,"BDJAHEIJ",1,3,s)) return Unverified(new QuestFact());
            int? deadline=Value("BD_SDD223_END_TIMER");
            long now=PartySnapshot.SavedGameTime*15L;
            bool? elapsed=deadline>0 && now>0 && now<=Int32.MaxValue ? (bool?)(now>deadline) : null;
            var away=Entry("BDJAHEIR.DLG",48,84,
                "!Dead(\"khalid\") Global(\"BD_SDD223\",\"GLOBAL\",6) GlobalLT(\"chapter\",\"global\",13)");
            bool other=LeadsTo(away,"BDJAHEIR",49,87,s);
            // The non-party entry has no timer. Without a party record the save
            // cannot establish which dialogue will be available in the area.
            bool? party=early & elapsed & khalid & jaheira;
            bool? outside=jaheira==true ? false : other ? early & (bool?)null : null;
            return Checkpoint(party | outside,head+" · KHALID ["+Flag(khalid)+"] · JAHEIRA ["+Flag(jaheira)+
                "]\r\nBDJAHEIJ S0/R0 → S1/R3 · BD_SDD223_END_TIMER "+now+" > "+Number(deadline)+" ["+Flag(elapsed)+"]"+
                "\r\nBDJAHEIR S48/R84 → S49/R87 ["+Flag(outside)+"]",
                "隊內贈禮需過期後再找賈希拉。離隊入口 BDJAHEIR 另查，不套用此計時。",
                "Check Jaheira in the party after the deadline. Verify the separate BDJAHEIR route without this timer.");
        }

        QuestFact Mironda(QuestStep s)
        {
            if(s.Value==2)
            {
                var purchase=Entry("TRINNK01.DLG",26,53,"","PartyGoldGT(49)");
                if(!Sets(purchase,s)) return Unverified(new QuestFact());
                uint gold=PartySnapshot.Gold;
                if(!Carrying("OHNCASK").HasValue)
                    return Checkpoint(null,"OHNCASK [?] · TRINNK01 S26/R53 · "+gold+" ≥ 50 ["+Flag(gold>=50)+"]",
                        "有隊員的物品欄無法核對。先查是否已有麥酒，再決定是否購買。",
                        "An inventory could not be read. Verify whether you have the ale before buying it.");
                return Checkpoint(gold>=50,"TRINNK01 S26/R53 · "+gold+" ≥ 50",
                    "到旅店核對五十金幣的買酒選項。","Check the 50 gold purchase at the inn.");
            }
            var start=Entry("OHNMIRON.DLG",14,25,"AreaCheck(\"oh6100\") !NumberOfTimesTalkedTo(0)",
                "OR(2) Global(\"ohn_mironda_plot\",\"global\",1) Global(\"ohn_mironda_plot\",\"global\",2) PartyHasItem(\"ohncask\")");
            if(!LeadsTo(start,"OHNMIRON",15,27,s)) return Unverified(new QuestFact());
            bool? area=InArea("OH6100"), item=Carrying("OHNCASK");
            return Checkpoint(area & item,"OHNMIRON S14/R25 → S15/R27 · OH6100 ["+Flag(area)+"] · OHNCASK ["+Flag(item)+"]",
                "回避難所找米倫達，核對曾交談。只查直接攜帶，請先從容器取出麥酒。",
                "Return to Mironda and verify a previous talk. Only direct possession is checked. Take the ale out of bags.");
        }

        QuestFact CompanionSummary(QuestFlow flow,string key)
        {
            var task=CompanionState(flow,key);
            if(task.Result!=QuestResult.Active || !Guided(key)) return task;
            int n=Destination(key,Value(key));
            if(n<0) return task;
            int i=Array.FindIndex(flow.Steps,s=>Same(s.Key,key) && s.Value==n);
            if(i<0) return task;
            var next=Read(flow,i,0);
            task.Eligible=next.Eligible;
            task.NextBlocked=next.Blocked;
            return task.Explain(task.Zh+"\r\n"+next.Zh,task.En+"\r\n"+next.En);
        }
    }
}
