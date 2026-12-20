using System;
using System.Linq;

namespace ThreeRealms
{
    internal sealed partial class QuestProgress
    {
        // Book + game scope the opening key. A transfer flag does not start a second campaign.
        bool StoryArc(QuestFlow flow,string start)
        {
            if(game=="BGEE")
            {
                if(flow.Book==QuestBook.Main) return OneOf(start,"FLOODED","IRONTHRONEMURDER","NOBLEDOPPLE");
                return flow.Book==QuestBook.Expansion && OneOf(start,"SOD_FROMIMPORT","BD_FINAL_SPEECH","BD_BF_ATTACK");
            }
            if(game!="BG2EE") return false;
            if(flow.Book==QuestBook.Both) return start=="ZGARODR1JOB";
            if(flow.Book==QuestBook.Main) return OneOf(start,"SHADOWWORK","ASYLUMPLOT","TEARDOOR");
            return flow.Book==QuestBook.Expansion && OneOf(start,"ENCLAVE","TALKEDTOSOLAR");
        }

        // Read the most decisive recorded field first. Do not fall through a missing
        // writer to a less decisive historical flag, or use chart order as chronology.
        QuestFact FirstRecord(QuestFlow flow,params string[] keys)
        {
            foreach(string key in keys)
            {
                int? n=Value(key);
                if(!n.HasValue) continue;
                var step=flow.Steps.FirstOrDefault(s=>Same(s.Key,key) && s.Value==n);
                if(step==null) continue;
                var f=Milestone(flow,step);
                if(f!=null) return f;
            }
            return Pending();
        }

        static QuestFact Pending()
        {
            return new QuestFact().Explain("尚無可確認的任務階段，請查節點及日誌。",
                "No confirmed quest stage. Check individual steps and the journal.");
        }

        // Each listed source must actually set the value. Report a common state,
        // never the first candidate's scene as the player's history.
        QuestFact CommonRecord(QuestFlow flow,string key,QuestResult result,string zh,string en)
        {
            int? n=Value(key);
            var steps=flow.Steps.Where(s=>Same(s.Key,key) && n.HasValue && s.Value==n).ToArray();
            if(steps.Length==0) return Pending();
            foreach(var step in steps)
            {
                var f=Recorded(step,result,"","",true);
                if(f.Triggered!=true) return f;
            }
            string tag=key+"="+n+"\r\n";
            return new QuestFact().Occurred(result).Explain(tag+zh,tag+en);
        }

        QuestFact StoryState(QuestFlow flow,string key)
        {
            switch(key)
            {
                case "ZGARODR1JOB":
                    if(Value("CLOSEDEMOGORGONTEMPLE")==2) return FirstRecord(flow,"CLOSEDEMOGORGONTEMPLE");
                    if(Value("HELMRITUALDONE")==1) return FirstRecord(flow,"HELMRITUALDONE");
                    if(Value("CLOSEDEMOGORGONTEMPLE")==1) return FirstRecord(flow,"CLOSEDEMOGORGONTEMPLE");
                    if(Value("DEMOGORGONISDEAD")==1)
                        return CommonRecord(flow,"DEMOGORGONISDEAD",QuestResult.Active,
                            "已記錄魔王死亡，地點和酬勞未明。回堡壘外核對奧德倫及封印。",
                            "Death recorded. Location and reward unconfirmed. Check Odren and the seal outside the keep.");
                    return FirstRecord(flow,"DEMOGORGONWARNED","ODRENRITUALDONE","DEMOGORGONCHANGE",
                        "ZGORDEMOJOB","WHEELCANTURNFINALSEAL","ZGARODR1JOB");
                case "FLOODED":
                    if(Value(key)==1) return CommonRecord(flow,key,QuestResult.Active,
                        "淹礦過場已記錄，核對礦坑外的礦工。撤離另查 FREESLAV。",
                        "Flood scene recorded. Check outside the mine. Verify evacuation via FREESLAV.");
                    return FirstRecord(flow,key);
                case "IRONTHRONEMURDER": return FirstRecord(flow,"TETH","ARRESTED","CRIMINAL");
                case "NOBLEDOPPLE":
                    if(Value("ENDOFBG1")==2) return FirstRecord(flow,"ENDOFBG1");
                    if(Value("SAREVOKBEHAVIOR")==3) return CommonRecord(flow,"SAREVOKBEHAVIOR",QuestResult.Active,
                        "對決階段有多個來源。另查神殿與結束過場。","Several confrontations share this value. Check the temple and ending separately.");
                    return FirstRecord(flow,"SAREVOKBEHAVIOR","DUKETHANKS","NOBLEDOPPLE");
                case "SOD_FROMIMPORT": return FirstRecord(flow,"BD_IMOEN_ITEMS","BD_IMOEN_TRAPS","BD_LIIA_TRAINS_IMMY");
                case "BD_FINAL_SPEECH": return FirstRecord(flow,"BD_LEFT_THE_PALACE","BD_FINAL_SPEECH");
                case "BD_BF_ATTACK":
                    if(FortOutcomes.Any(k=>Value(k)==1)) return FirstRecord(flow,FortOutcomes);
                    return FirstRecord(flow,"BD_BF_ATTACK","BD_BRIDGEFORT_PLOT");
                case "SHADOWWORK":
                    if(ConflictingPatrons()) return Conflict("ARANJOB / BODHIJOB / WORKINGFORARAN / WORKINGFORBODHI");
                    if(Value("BODHIJOB")==5) return CommonRecord(flow,"BODHIJOB",QuestResult.Active,
                        "已出航。到布林羅島核對 ASYLUMPLOT，尚未確認救出愛蒙。",
                        "Voyage underway. Check ASYLUMPLOT in Brynnlaw. Imoen's rescue is unconfirmed.");
                    return FirstRecord(flow,"ARANJOB","BODHIJOB","WORKINGFORARAN","WORKINGFORBODHI","SHADOWWORK");
                case "ASYLUMPLOT":
                    if(Value(key)>=66) return FirstRecord(flow,key);
                    return FirstRecord(flow,"STEALSHIP",key,"PIRATEOPEN","PIRATEREFUSED");
                case "TEARDOOR": return FirstRecord(flow,"DEFEATEDJON","TEARDOOR");
                case "ENCLAVE":
                    if(Value(key)==1 || Value(key)==2)
                        return CommonRecord(flow,key,Value(key)==2 ? QuestResult.Completed : QuestResult.Active,
                            Value(key)==2 ? "兩座巢穴均已結算。無法判定先後，核對伊爾明斯特。" : "一座巢穴已結算。順序未明，查另一處的日誌。",
                            Value(key)==2 ? "Both strongholds resolved. The order is unknown. Check Elminster." :
                            "One stronghold resolved. Check the journal for the other. The order is unknown.");
                    return Pending();
                case "TALKEDTOSOLAR": return FirstRecord(flow,"PLAYERCHOSEESSENCE",key,"HADBHAAL25DREAM5","HADBHAAL25DREAM1");
            }
            return Pending();
        }

        QuestFact KeepEvent(QuestStep s,string key,int n)
        {
            switch(key)
            {
                case "ZGARODR1JOB":
                    if(n==1) return Recorded(s,QuestResult.Active,"已接下委託，登頂後找奧德倫。","Assignment accepted. Meet Odren on the roof.");
                    return Recorded(s,QuestResult.Active,"已開啟圓頂入口。前往下層核對最後封印。",
                    "The dome entrance opened. Check the final seal on the lower floor.");
                case "WHEELCANTURNFINALSEAL":
                    if(n==1) return Recorded(s,QuestResult.Active,"到堡壘底層轉動輪盤，尚未開啟封印。","Turn the wheel on the lowest level. The seal is still closed.");
                    return Recorded(s,QuestResult.Active,"已轉動輪盤。進入監牢，先聽囚禁者的提議。",
                    "Wheel turned. Enter the prison and hear the captive's offer.");
                case "ZGORDEMOJOB":
                    if(n==0) return null;
                    return Recorded(s,QuestResult.Active,"交易已接受。核對奧德倫及監牢儀式。","Deal accepted. Check Odren and the prison ritual.");
                case "CLOSEDEMOGORGONTEMPLE":
                    if(n==2) return Recorded(s,QuestResult.Completed,"已選告別結算。實得經驗及封印狀態另查。",
                        "Farewell settlement recorded. Check actual experience and sealing separately.");
                    return Recorded(s,QuestResult.Active,"已交辦封閉，返回堡壘外核對 HELMRITUALDONE。",
                        "Closure requested. Check HELMRITUALDONE outside the keep.");
                case "HELMRITUALDONE": return Recorded(s,QuestResult.Completed,"赫姆封印已處理，魔王生死及酬勞另查。",
                    "Helm's seal was processed. Verify the demon's fate and rewards separately.");
                case "ODRENRITUALDONE": return Recorded(s,QuestResult.Active,"已記錄監牢儀式，向囚禁者核對警告。",
                    "Prison ritual recorded. Check the captive's warning.");
                case "DEMOGORGONWARNED": return Recorded(s,QuestResult.Active,
                    n==1 ? "聽過首次警告。再談封路與交易。" : "已再談封路。另查 ZGORDEMOJOB 及封印。",
                    n==1 ? "First warning heard. Discuss the blocked exit and offer again." : "Exit discussed. Verify ZGORDEMOJOB and the seal.");
                case "DEMOGORGONCHANGE": return Recorded(s,QuestResult.Active,"已要求現形。戰果另查 DEMOGORGONISDEAD。",
                    "Transformation requested. Check DEMOGORGONISDEAD separately.");
                case "DEMOGORGONISDEAD": return new QuestFact().Explain(
                    "兩個地區可登記死亡，請切到任務核對共同進度。","Two areas can record death. Check the shared progress at quest level.");
            }
            return null;
        }

        QuestFact StoryEvent(QuestFlow flow,QuestStep s,string key,int n)
        {
            if(!StoryArc(flow,flow.Steps[0].Key.ToUpperInvariant())) return null;
            if(flow.Book==QuestBook.Both) return KeepEvent(s,key,n);
            switch(key)
            {
                case "TETH": return Recorded(s,n==3 ? QuestResult.Completed : QuestResult.Active,
                    n==3 ? "燭堡脫身已交接下一章，另查宮殿。" : "查密室出口與燭堡守衛。",
                    n==3 ? "Candlekeep escape recorded. Check the palace next." : "Check the chamber exit and Candlekeep guards.",true);
                case "CRIMINAL": case "ARRESTED": return Recorded(s,QuestResult.Active,"核對燭堡通緝、守衛及密室。",
                    "Check the warrant, guards and secret chamber at Candlekeep.",true);
                case "DUKETHANKS": return Recorded(s,QuestResult.Active,"核對大公爵指引的入口。","Check the entrance indicated by the dukes.",true);
                case "SOD_FROMIMPORT":
                    if(n==1) return Recorded(s,QuestResult.Active,"只確認通關交接。墓穴進度另查。",
                        "Transfer recorded. Check the tomb separately.");
                    break;
                case "BD_IMOEN_ITEMS": return Recorded(s,n==2 ? QuestResult.Completed : QuestResult.Active,
                    n==2 ? "開場物品已轉存。另查宮殿致詞。" : "已收起物品，另查後續容器。",
                    n==2 ? "Opening item transfer complete. Check the palace speech." : "Items stowed. Check the next container.");
                case "BD_IMOEN_TRAPS": case "BD_LIIA_TRAINS_IMMY": return Recorded(s,QuestResult.Active,
                    "核對墓穴行程與愛蒙的去向。","Check the tomb journey and Imoen's whereabouts.");
                case "BD_LEFT_THE_PALACE":
                    if(n==2) return Recorded(s,QuestResult.Completed,"已離開宮殿。核對行軍隊伍。","Palace departure recorded. Check the expedition.");
                    break;
                case "ASYLUMPLOT":
                    if(n==201) return Recorded(s,QuestResult.Completed,"海上遭遇已轉場，下一區另查隊伍位置。",
                        "The sea encounter has ended. Check where the party arrives.");
                    if(n==200 || n==80) return CommonRecord(flow,key,QuestResult.Active,
                        n==200 ? "核對船員退場及轉場。" : "已在海上，核對船員及遭遇。",
                        n==200 ? "Check the sailors' departure and transition." : "At sea. Check the sailors and the encounter.");
                    if(n==66) return Recorded(s,QuestResult.Active,"核對奪船所需的號角及碼頭。","Check the horn for the theft and head to the docks.");
                    return Recorded(s,QuestResult.Active,
                    n>=40 ? "核對迷宮出口、工作人員和離島方式。" : "核對進入法術要塞的路線及艾瑞尼卡斯的儀式。",
                    n>=40 ? "Check the maze exit, staff and escape route." : "Check access to Spellhold and Irenicus's ritual.",true);
                case "PIRATEOPEN": case "PIRATEREFUSED": case "STEALSHIP":
                    return Recorded(s,QuestResult.Active,"核對戴夏里克與哈瓦里安的提議。","Check Desharik and Saemon's offers.");
                case "TEARDOOR":
                    if(n==6) return Recorded(s,QuestResult.Active,"已召來對手。終戰另查 DEFEATEDJON。",
                        "Opponent summoned. Check DEFEATEDJON for the ending.");
                    break;
                case "TALKEDTOSOLAR": case "HADBHAAL25DREAM1": case "HADBHAAL25DREAM5":
                    return Recorded(s,QuestResult.Active,"核對熾天神侍會談。最終選擇另查 PLAYERCHOSEESSENCE。",
                        "Check the Solar's revelations. Verify PLAYERCHOSEESSENCE separately.",true);
                case "PLAYERCHOSEESSENCE": return Recorded(s,QuestResult.Completed,"已選保留精華，結局演出另查。",
                    "Keeping the essence was chosen. Check the epilogue separately.");
            }
            return null;
        }
    }
}
