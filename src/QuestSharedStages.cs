using System;
using System.Linq;

namespace ThreeRealms
{
    internal sealed partial class QuestProgress
    {
        static SingleStage[] SharedStages(string id,QuestBook book,string key)
        {
            if(id=="BGEE") return CoastShared(book,key);
            if(id=="IWDEE") return DaleShared(book,key);
            if(book==QuestBook.Expansion && OneOf(key,
                "ANOMENSUMMONED","CERNDSUMMONED","EDWINSUMMONED","HAERDALISSUMMONED",
                "JAHEIRASUMMONED","JANSUMMONED","KELDORNSUMMONED","KORGANSUMMONED",
                "MAZZYSUMMONED","MINSCSUMMONED","NALIASUMMONED","VALYGARSUMMONED",
                "VICONIASUMMONED","OHD_DORNSUMMONED","OHN_NEERASUMMONED","OHR_RASAADSUMMONED",
                "OHR_WILSONSUMMONED"))
                return new[] {
                    ConditionStage(0,"尚無請求紀錄，向命運之靈查詢，另核對生死及個人條件。",
                        "Check the Fate Spirit's options, death records and personal prerequisites."),
                    ActiveStage(1,"已向命運之靈提出召喚，回袖珍位面確認是否登場。",
                        "Summon requested. Check the Pocket Plane for the companion's arrival.",shared:true),
                    DoneStage(2,"召喚紀錄已結算。重逢及開場在隊共用此值，請另查隊伍和對話。",
                        "Summon record resolved. Reunion and starting in the party share this value. Check the roster and dialogue.",true)
                };
            return AmnShared(book,key);
        }

        // A reader of an existing value is not a second event. Require a bound
        // writer in this map and verify each other source as a writer or reader.
        QuestFact SharedSummary(string key,int n,QuestStep[] steps,SingleStage stage)
        {
            var writes=BranchEvidence.ForValue(index,key,n,true).Where(p=>p.Exact && p.Actions.Any(a=>
                Same(a.Name,key) && !a.Instruction.IsIncrement && a.Instruction.Kind=="寫入" &&
                a.Instruction.Value==n)).Select(p=>p.Source).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            var reads=BranchEvidence.ForValue(index,key,n,false);
            if(writes.Any(index.IsOverride) || !steps.Any(s=>writes.Contains(s.Source,StringComparer.OrdinalIgnoreCase)))
                return Unverified(new QuestFact());
            foreach(var step in steps)
            {
                if(writes.Contains(step.Source,StringComparer.OrdinalIgnoreCase)) continue;
                if(!reads.Any(p=>p.Exact && Same(p.Source,step.Source) &&
                    p.Conditions.Any(c=>Same(c.Name,key) && c.Instruction.Evaluate(n)==true))) return Unverified(new QuestFact());
            }
            string tag=key+"="+n+"\r\n";
            return new QuestFact().Occurred(stage.Result).Explain(tag+stage.Zh,tag+stage.En);
        }

        QuestFact ImportSummary(ImportItem item,int? n)
        {
            const string sod="BD_HAVE_SOD";
            int? enabled=Value(sod);
            string key=item.Variable;
            if(!n.HasValue || n<0 || n>2 || !enabled.HasValue || enabled<0 || enabled>1)
                return Pending();
            string tag=key+"="+n+" · "+sod+"="+enabled+" · "+item.Code+"\r\n";
            if(enabled==0 && n!=0) return Conflict(key+" / "+sod);
            if(enabled==0) return Checkpoint(false,tag.TrimEnd(),"先確認龍矛匯入條件。","Check the Dragonspear import requirement.");
            // In the later script 1 is a read, not a second award. The script
            // writes 2 when processing the item, including Edwin's extra checks.
            int before=n==2 ? 1 : 0;
            string source=before==1 ? item.Followup : "BDSODIMP.BCS";
            bool matched=BranchEvidence.ForValue(index,key,before+1,true).Any(p=>p.Exact && Same(p.Source,source) &&
                p.Conditions.Any(c=>Same(c.Name,sod) && c.Instruction.RequiresValue && c.Instruction.Value==1) &&
                p.Conditions.Any(c=>Same(c.Name,key) && c.Instruction.RequiresValue && c.Instruction.Value==before) &&
                p.Actions.Any(a=>Same(a.Name,key) && a.Instruction.Kind=="寫入" && !a.Instruction.IsIncrement && a.Instruction.Value==before+1));
            if(!matched) return Unverified(new QuestFact());
            if(n==0)
                return Checkpoint(data==null ? (bool?)null : Carrying(item.Code),tag.TrimEnd(),
                    "尚未登記。開場另查是否直接攜帶這件物品。","No registration. Check direct possession at the opening.");
            if(n==2) return new QuestFact().Occurred(QuestResult.Completed).Explain(
                tag+source+" 已處理配置，仍請核對實物去向。",tag+source+" processed placement. Verify possession separately.");
            return new QuestFact().Occurred(QuestResult.Active).Explain(
                tag+"開場已登記，核對 "+item.Followup+" 的配置條件。"+(item.Code=="BDROBE05" ? "另查艾德溫換袍條件。" : ""),
                tag+"Registered at the opening. Check placement in "+item.Followup+"."+(item.Code=="BDROBE05" ? " Check Edwin's robe conditions too." : ""));
        }

        static SingleStage[] DaleShared(QuestBook book,string key)
        {
            if(book==QuestBook.Main && key=="BEORN_QUEST")
                return new[] {
                    ActiveStage(1,"已聽貝翁的請託，向他打聽礦坑。","Beorn asked for help. Ask about the mines.",2),
                    ActiveStage(2,"進入礦坑尋找桂洛，調查希卡塔。","Find Guello in the mines and investigate Shikata."),
                    ActiveStage(3,"下層進度已更新，路線無法確認。回避難所查看桂洛是否抵達。","Lower area reached. Route unknown. Look for Guello in the refuge.",4,true),
                    ActiveStage(4,"已和獲救的桂洛交談，留意土巨怪襲村。","Guello spoke after the rescue. Watch for umber hulks.",5),
                    ActiveStage(5,"村落防守已開始，清除敵人後找桂洛。","Defend the village. Speak to Guello once the enemies are gone.",6),
                    DoneStage(6,"答謝對話已結算，收下或婉拒請核對背包。","Reward dialogue resolved. Check the pack to distinguish acceptance from refusal.",true)
                };
            if(book==QuestBook.Main && key=="CDPELTS")
                return new[] {
                    ActiveStage(1,"已從米雷克取得線索。帶毛皮找歐瑞克，披風與皮甲的付款及交期須分開查。",
                        "Mirek gave a lead. Bring pelts to Orrick. Check the two fees and timers separately.",shared:true)
                };
            if(book==QuestBook.Expansion && key=="CDYOUNG")
                return new[] {
                    ActiveStage(1,"提爾農已辨認戰斧，詢問安息怨靈的方法。","Tiernon identified the axe. Ask how to lay the spirit to rest."),
                    ActiveStage(4,"已請提爾農寫下方法，前往埋骨島找伊迪恩。","Instructions requested. Find Edion on the Burial Isle.",5),
                    ActiveStage(5,"已請伊迪恩讀說明，再問他能否進行儀式。","Edion has read the instructions. Ask him about the ritual."),
                    ActiveStage(6,"已提議由隊伍施法，帶死靈法師找提爾農。","Party ritual proposed. Bring a necromancer to Tiernon."),
                    DoneStage(8,"儀式已結算，施法者及戰斧去向另查。","Ritual resolved. Check the caster and the axe separately.",true)
                };
            if(book==QuestBook.Expansion && key=="KNOW_EMMERICH")
                return new[] {
                    DoneStage(1,"已取得埃瑪奇的身分線索，無法確認消息來源。可找本人核對。","Emmerich is known. The source is unclear. Speak to him to confirm.",true)
                };
            return null;
        }
    }
}
