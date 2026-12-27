using System;
using System.Linq;

namespace ThreeRealms
{
    internal sealed partial class QuestProgress
    {
        // These are exact saved values, never positions in an ordered sequence.
        sealed class SingleStage
        {
            internal int Value;
            internal QuestResult Result;
            internal string Zh,En;
            internal bool Shared,Condition;
            internal int? Next;
        }
        static SingleStage ActiveStage(int n,string zh,string en,int? next=null,bool shared=false)
        {
            return new SingleStage {Value=n,Result=QuestResult.Active,Zh=zh,En=en,Next=next,Shared=shared};
        }
        static SingleStage DoneStage(int n,string zh,string en,bool shared=false)
        {
            return new SingleStage {Value=n,Result=QuestResult.Completed,Zh=zh,En=en,Shared=shared};
        }
        static SingleStage FailedStage(int n,string zh,string en,bool shared=false)
        {
            return new SingleStage {Value=n,Result=QuestResult.Failed,Zh=zh,En=en,Shared=shared};
        }
        static SingleStage ConditionStage(int n,string zh,string en)
        {
            return new SingleStage {Value=n,Result=QuestResult.Unknown,Zh=zh,En=en,Condition=true};
        }
        static SingleStage UncertainStage(int n,string zh,string en)
        {
            return new SingleStage {Value=n,Result=QuestResult.Unknown,Zh=zh,En=en};
        }

        QuestFact SingleSummary(QuestFlow flow,string key,int? n,SingleStage[] stages)
        {
            if(!n.HasValue) return Pending();
            bool counter=key=="XVARTSDEAD";
            string tag=key+"="+n+"\r\n";
            if(counter && n>8)
                return new QuestFact().Explain(tag+"數量超過對話要求的 8 隻，無法確認回報。",
                    tag+"The count exceeds the exact requirement of 8. Report unconfirmed.");
            int reference=counter && n>=0 && n<8 ? 0 : n.Value;
            var stage=stages.SingleOrDefault(s=>s.Value==reference);
            if(stage==null) return Pending();
            var matching=flow.Steps.Where(s=>s.Value==reference).ToArray();
            if(stage.Result!=QuestResult.Unknown)
                return matching.Length>1 ? SharedSummary(key,n.Value,matching,stage) :
                    Stage(flow,key,stage.Result,stage.Zh,stage.En,stage.Shared);

            var fact=new QuestFact();
            if(!stage.Condition) return fact.Explain(tag+stage.Zh,tag+stage.En);
            // Check the actual read in the specified resource. A matching GLOBAL
            // alone cannot establish that a conversation or a reward occurred.
            var reads=BranchEvidence.ForValue(index,key,n.Value,false);
            bool supported=matching.All(step=>reads.Any(p=>p.Exact &&
                Same(p.Source,step.Source) && p.Conditions.Any(c=>Same(c.Name,key) &&
                c.Instruction.Evaluate(n)==true && (!counter || c.Instruction.Value==8 &&
                (n==8 ? c.Instruction.RequiresValue : c.Instruction.Evaluate(8)==false)))));
            if(!supported) return Unverified(fact);
            fact.Eligible=!counter || n==8;
            return fact.Explain(tag+stage.Zh+" 僅核對此條件，未確認事件發生。",
                tag+stage.En+" Only this condition was checked. Event unconfirmed.");
        }

        static SingleStage[] DaleStages(QuestBook book,string key)
        {
            if(book==QuestBook.Expansion && key=="MADE_TIERNON_WEAPON")
                return new[] {
                    ActiveStage(1,"已選定黑冰武器的形狀，回去找提爾農取件。","Weapon shape chosen. Return to Tiernon to collect it.",2),
                    DoneStage(2,"已記錄領取黑冰武器。","Collection of the black ice weapon is recorded.")
                };
            if(book!=QuestBook.Main) return null;
            switch(key)
            {
                case "GASPAR_QUEST":
                    return new[] {
                        ActiveStage(1,"加斯帕已委託調查，前往鎮外查看商隊殘骸。","Gaspar asked for help. Inspect the caravan wreck outside town."),
                        ActiveStage(2,"只回報了空車，查獸人洞穴後再找加斯帕。","Only empty wagons reported. Check the orc cave and return to Gaspar.",3),
                        DoneStage(3,"已向加斯帕完整回報商隊遭遇。","Gaspar has the full caravan report.")
                    };
                case "APSEL_QUEST":
                    return new[] {
                        ActiveStage(2,"暫緩處理工坊的狼，回門外找阿普塞爾可再接洽。","Request deferred. Speak to Apsel outside to reconsider.",1),
                        ActiveStage(1,"已答應處理工坊的狼，清理後找阿普塞爾回報。","Clear the wolf from the workshop and report to Apsel.",3),
                        DoneStage(3,"阿普塞爾已致謝。","Apsel has thanked you.")
                    };
                case "SIREN_QUEST":
                    return new[] {
                        ActiveStage(1,"已聽喬南說夢，沿湖尋找艾莉西亞。","Jhonen described his dreams. Find Elisia on the shore.",2),
                        ActiveStage(2,"已打聽艾莉西亞的心願，核對斷劍後找喬南。","You know Elisia's wish. Check for the broken sword and speak to Jhonen."),
                        ActiveStage(3,"已向喬南轉達，回湖邊找艾莉西亞。","Jhonen has heard the news. Return to Elisia.",4),
                        DoneStage(4,"回報已結算，向誰回報及信物去向須另查日誌。","Report resolved. Check the journal for the recipient and fate of the keepsake.",true)
                    };
                case "GHEREG_HEAD":
                    return new[] {
                        ActiveStage(1,"已聽葛里克說起頭痛，到庫達哈請教阿倫多。","Ghereg described his headache. Consult Arundel in Kuldahar.",2),
                        ActiveStage(2,"已取得配方，回山口告訴葛里克。","Remedy learned. Tell Ghereg at the pass.",3),
                        DoneStage(3,"已把配方告訴葛里克。","Ghereg has heard the remedy.")
                    };
                case "SHEEMISH_ESCAPE":
                    return new[] {
                        ActiveStage(1,"已通知施密，確認出口沿途安全並等他離開。","Sheemish was notified. Check the way out and give him time to leave.",2),
                        ActiveStage(2,"逃生已有進展，回庫達哈鐵匠鋪找施密。","Escape advanced. Visit Sheemish at the smithy in Kuldahar.",3,true),
                        DoneStage(3,"已記錄領取康蘭箱子的鑰匙。","Collection of Conlan's chest key is recorded.")
                    };
                case "CDPRESIODUEL":
                    return new[] {
                        ActiveStage(1,"已接受約戰，讓其他隊員退離橋面。","Challenge accepted. Move the rest of the party off the bridge."),
                        ActiveStage(2,"已進入單挑階段，確認橋面淨空並等普里西赴約。","Single combat stage. Clear the bridge and watch for Presio.",shared:true),
                        DoneStage(7,"約戰腳本已結算，實際交戰及勝負請查戰鬥日誌。","Challenge script resolved. Check the combat log for a fight and its outcome.",true)
                    };
            }
            return null;
        }
    }
}
