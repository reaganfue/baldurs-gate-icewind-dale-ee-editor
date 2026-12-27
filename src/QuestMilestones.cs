using System;
using System.Linq;

namespace ThreeRealms
{
    // Only authored events are eligible. A reference, threshold, counter increment
    // or a parent edge is not a record that a player took a particular route.
    internal sealed partial class QuestProgress
    {
        static bool Same(string a,string b) {return String.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
        static bool OneOf(string key,params string[] options) {return options.Contains(key,StringComparer.OrdinalIgnoreCase);}
        string TaskKey(QuestFlow flow)
        {
            string start=flow.Steps[0].Key.ToUpperInvariant();
            if(StoryArc(flow,start) || CompanionArc(flow,start)) return start;
            if(flow.Book==QuestBook.Main)
            {
                if(game=="BGEE" && OneOf(start,"DORNPLOT","RASAAD_ROMANCE","NEERA_ROMANCE")) return start;
                if(game=="BG2EE" && OneOf(start,"ANOMENGOESTRIAL","JAHEIRACURSED","PLAYER1PRIDE","PLAYER1SELFISH")) return start;
            }
            if(flow.Book==QuestBook.Expansion)
            {
                if(game=="BGEE" && start=="BD_CAELAR_FATE") return start;
                if(game=="BG2EE" && OneOf(start,"BEGINCHALLENGE1","BEGINCHALLENGE2")) return start;
                if(game=="IWDEE" && start=="HJOLLDER_QUEST") return start;
            }
            if(game=="IWDEE" && flow.Book==QuestBook.Trials && start=="MASTER_QUEST" &&
                Same(flow.Steps[0].Source,"DLURE.DLG")) return start;
            return null;
        }

        QuestFact TaskState(QuestFlow flow,string key)
        {
            if(CompanionArc(flow,key)) return CompanionSummary(flow,key);
            if(StoryArc(flow,key)) return StoryState(flow,key);
            if(key=="BEGINCHALLENGE2")
            {
                if(Value("CHALLENGESDONE")==1) key="CHALLENGESDONE";
                else return PendingTrials(flow);
            }
            if(key=="HJOLLDER_QUEST")
            {
                if(Value("HOW_COMPLETED")==1) key="HOW_COMPLETED";
                else if(Value("GEM_ACTIVE")==1) key="GEM_ACTIVE";
            }
            if(key=="ANOMENGOESTRIAL")
            {
                if(Value("ANOMENISKNIGHT")==1) key="ANOMENISKNIGHT";
                else if(Value("ANOMENISNOTKNIGHT")==1) key="ANOMENISNOTKNIGHT";
            }
            var stage=Value(key);
            if(stage.HasValue)
            {
                var step=flow.Steps.FirstOrDefault(s=>Same(s.Key,key) && s.Value==stage);
                var result=step==null ? null : Milestone(flow,step);
                if(result!=null && result.Triggered==true && OneOf(key,"PLAYER1PRIDE","PLAYER1SELFISH"))
                {
                    // The dialogue settles a choice, not the subsequent encounter.
                    return new QuestFact().Occurred(QuestResult.Active).Explain(
                        key=="PLAYER1PRIDE" ? "召龍選項已記錄，請查巨龍及淚滴。" : "代價已選，請另查淚滴。",
                        key=="PLAYER1PRIDE" ? "Choice recorded. Check the dragon and the Tear." : "Cost chosen. Check the Tear separately.");
                }
                if(result!=null) return result;
            }
            return Pending();
        }

        QuestFact Recorded(QuestStep s,QuestResult state,string zh,string en,bool shared=false,string evidenceKey=null)
        {
            var f=new QuestFact();
            if(index==null || index.Incomplete || !index.Readable) return Unverified(f);
            var writers=BranchEvidence.ForValue(index,s.Key,s.Value.Value,true)
                .Where(p=>p.Exact && p.Actions.Any(a=>Same(a.Name,s.Key) && !a.Instruction.IsIncrement &&
                    a.Instruction.Kind=="寫入" && a.Instruction.Value==s.Value))
                .Select(p=>p.Source).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            if(index.IsOverride(s.Source) || writers.Any(index.IsOverride))
                return f.Explain("覆寫資源的動作尚未核對。","The override action has not been verified.");
            if(!writers.Contains(s.Source,StringComparer.OrdinalIgnoreCase))
                return f.Explain("本機未找到對應寫入，請核對版本與模組。","No matching local write. Check the installation and mods.");
            if(writers.Length>1 && !shared)
                return f.Explain("同值有多個寫入來源，請核對日誌。","Several sources set this value. Check the journal.");
            string source=evidenceKey!=null && shared ? String.Join(" / ",writers) : s.Source;
            string tag=(evidenceKey ?? s.Key)+"="+s.Value+" · "+source+"\r\n";
            if(writers.Length>1)
            {
                zh+=" 多處可寫入，僅確認目前狀態。";
                en+=" Multiple writers. Only the current state is known.";
            }
            f.EvidenceStep=s;
            return f.Occurred(state).Explain(tag+zh,tag+en);
        }

        static QuestFact Conflict(string keys)
        {
            return new QuestFact {Conflict=true}.Explain(keys+" 證據衝突，請核對同槽日誌與對話。",keys+" conflict. Check this save's journal and dialogue.");
        }
        bool ConflictingPatrons()
        {
            int? aran=Value("ARANJOB"),bodhi=Value("BODHIJOB");
            return (Value("WORKINGFORARAN")==1 || (aran>=1 && aran<=3)) &&
                (Value("WORKINGFORBODHI")==1 || (bodhi>=1 && bodhi<=5));
        }
        QuestFact Milestone(QuestFlow flow,QuestStep s)
        {
            string key=s.Key.ToUpperInvariant();
            if(!s.Value.HasValue) return null;
            int n=s.Value.Value;
            int? stage=Value(key);
            if(game=="BG2EE" && flow.Book==QuestBook.Main)
            {
                if(OneOf(key,"WORKINGFORARAN","WORKINGFORBODHI","ARANJOB","BODHIJOB") &&
                    ConflictingPatrons())
                    return Conflict("WORKINGFORARAN / ARANJOB / WORKINGFORBODHI / BODHIJOB");
                if(OneOf(key,"ANOMENISKNIGHT","ANOMENISNOTKNIGHT") &&
                    Value("ANOMENISKNIGHT")==1 && Value("ANOMENISNOTKNIGHT")==1)
                    return Conflict("ANOMENISKNIGHT / ANOMENISNOTKNIGHT");
            }
            if(stage!=n) return null;
            var arc=StoryEvent(flow,s,key,n) ?? CompanionEvent(flow,s,key,n);
            if(arc!=null) return arc;
            if(flow.Book==QuestBook.Expansion)
            {
                if(game=="BGEE") return SiegeMilestone(flow,s,key,n);
                if(game=="BG2EE") return ThroneMilestone(s,key,n);
                if(game=="IWDEE") return WinterMilestone(s,key,n);
            }
            if(flow.Book==QuestBook.Trials && game=="IWDEE") return CastleMilestone(flow,s,key,n);
            if(flow.Book!=QuestBook.Main) return null;
            if(game=="BGEE") return CoastMilestone(s,key,n);
            if(game=="BG2EE") return AmnMilestone(s,key,n);
            return null;
        }

        QuestFact CoastMilestone(QuestStep s,string key,int n)
        {
            switch(key)
            {
                case "FLOODED":
                    if(n==1) return new QuestFact().Explain("過場有多個來源，撤離須另查 FREESLAV。","Multiple flood sources. Check FREESLAV separately for evacuation.");
                    if(n==2 || n==3) return Recorded(s,n==3 ? QuestResult.Completed : QuestResult.Active,
                        "已存區域處理階段。另查礦工是否撤離。","Saved area transition. Check the miners' evacuation separately.");
                    break;
                case "NASHKELLADVENTURES":
                    if(n==1 || n==3) return Recorded(s,n==3 ? QuestResult.Completed : QuestResult.Active,
                        "在納西凱找瓦羅核對礦坑後續。","Check Volo in Nashkel for the mine follow-up.");
                    break;
                case "TALKEDTOMAYOR": case "EMERSONPERMISSION": case "GUARDMINEPERMISSION": case "TALKEDTOMULAHEY":
                    return Recorded(s,QuestResult.Active,"核對入礦許可與坑底交涉，未證實消滅木拉。","Check access to the mine and talks below. Mulahey's defeat is unconfirmed.");
                case "ENTEREDBEREGOST": case "ENTEREDBANDITCAMP": case "ENTEREDBALDURSGATE": case "ENTEREDIRONTHRONE":
                    return Recorded(s,QuestResult.Active,"已記錄入場，另查區域內的任務。","Entry recorded. Check local quests separately.");
                case "HELPELTAN":
                    if(n==2) return new QuestFact().Explain("回報與談瑞塔共用 2，請核對公爵對話。","The report and discussion of Rieltar both set 2. Check the duke's dialogue.");
                    if(n==1) return Recorded(s,QuestResult.Active,"調查鐵王座後向伊爾坦回報。","Investigate the Iron Throne and report to Eltan.");
                    break;
                case "SAREVOKBEHAVIOR":
                    if(n==1 || n==2 || n==4 || n==10) return Recorded(s,QuestResult.Active,
                        "核對沙洛佛克在宮殿與神殿的行動。","Check Sarevok's movements at the palace and temple.");
                    break;
                case "NOBLEDOPPLE":
                    return Recorded(s,QuestResult.Active,"在宮殿核對沙洛佛克的動向。","Check Sarevok's movements at the palace.");
                case "ENDOFBG1":
                    if(n==2) return Recorded(s,QuestResult.Completed,"已登記轉入龍矛。另查龍矛開場。","Campaign transition recorded. Check the Siege opening separately.");
                    break;
                case "DORNPLOT":
                    if(n>=1 && n<=5) return Recorded(s,n==5 ? QuestResult.Completed : QuestResult.Active,
                        n==5 ? "已談過復仇結局。" : n==4 ? "與多恩談西莫昂戰後的結果。" : "向多恩核對克瑞爾與西莫昂的線索。",
                        n==5 ? "Revenge discussed." : n==4 ? "Speak to Dorn after the fight with Simmeon." : "Ask Dorn about Kryll and Simmeon.");
                    break;
                case "KRYLL_CONV": case "KRYLLDEAD":
                    return Recorded(s,QuestResult.Active,"核對多恩的對話和字條。","Check Dorn's dialogue and the note.");
                case "NEERA_ROMANCE": case "RASAAD_ROMANCE":
                    if(n==-1) return Recorded(s,QuestResult.Missed,"這條戀愛話題已中止。","This romance thread has ended.",true);
                    if(n>=1 && n<=4) return Recorded(s,n==4 ? QuestResult.Completed : QuestResult.Active,
                        n==4 ? "已談完這一段私人話題。" : "已記錄相處階段。確認同伴仍在隊並等候談話。",
                        n==4 ? "This conversation arc is complete." : "Conversation stage recorded. Check the companion is present and wait for a talk.",true);
                    break;
            }
            return null;
        }

        QuestFact Relationship(QuestStep s,int n)
        {
            if(n<1 || n>3) return null;
            return Recorded(s,n==3 ? QuestResult.Missed : QuestResult.Active,
                n==3 ? "此戀愛線已中止，原因需另查。" : n==2 ? "關係已確立，後續談話另查。" : "戀愛線已啟動，請核對後續談話條件。",
                n==3 ? "The romance ended. Check the cause separately." : n==2 ? "Relationship confirmed. Check later talks separately." :
                    "Romance started. Check the conditions for later talks.",true);
        }

        QuestFact AmnMilestone(QuestStep s,string key,int n)
        {
            switch(key)
            {
                case "SHADOWWORK":
                    return Recorded(s,QuestResult.Active,"向蓋蘭核對籌款與兩方提議。","Ask Gaelan about funding and the two offers.");
                case "WORKINGFORARAN": case "ARANJOB":
                    return Recorded(s,QuestResult.Active,"影賊路線，向艾朗核對差事。","Shadow Thieves. Check your assignment with Aran.");
                case "WORKINGFORBODHI": case "BODHIJOB":
                    bool sailed=key=="BODHIJOB" && n==5;
                    return Recorded(s,sailed ? QuestResult.Completed : QuestResult.Active,
                        sailed ? "已進入出海過場，愛蒙的救援仍待核對。" : "芭荻路線，向芭荻核對委託。",
                        sailed ? "Voyage started. Imoen's rescue is not yet confirmed." : "Bodhi's route. Check the assignment with her.");
                case "PLAYER1PRIDE": case "PLAYER1SELFISH": case "PLAYER1WRATH":
                    if(n==1 || n==2) return Recorded(s,QuestResult.Completed,"已記錄這次試煉的選擇，另查淚滴與大門。",
                        "Trial choice recorded. Check the Tear and the door separately.");
                    break;
                case "DEFEATEDJON":
                    return Recorded(s,n==2 ? QuestResult.Completed : QuestResult.Active,
                        n==2 ? "終戰結束過場已登記。" : "已到生命值門檻，另查結束過場。",
                        n==2 ? "Final battle transition recorded." : "Health threshold reached. Check the final transition.",true);
                case "ANOMENGOESTRIAL":
                    return Recorded(s,QuestResult.Active,"核對騎士團審判結果，邀約及過場不能證明受封。",
                        "Check the Order's verdict. A summons or cutscene does not establish knighthood.",true);
                case "ANOMENISKNIGHT":
                    return Recorded(s,QuestResult.Completed,"阿諾門已受封。","Anomen was knighted.",true);
                case "ANOMENISNOTKNIGHT":
                    return Recorded(s,QuestResult.Failed,"阿諾門未獲受封。","Anomen was denied knighthood.",true);
                case "JAHEIRACURSED":
                    return Recorded(s,n==10 ? QuestResult.Completed : QuestResult.Active,
                        n==10 ? "已談過解除詛咒。" : "向賈希拉確認病況，核對普羅耶的下落。",
                        n==10 ? "The lifting of the curse has been discussed." : "Check Jaheira's condition and track down Ployer.",true);
                case "AERIEROMANCEACTIVE": case "ANOMENROMANCEACTIVE": case "JAHEIRAROMANCEACTIVE":
                case "VICONIAROMANCEACTIVE": case "NEERAROMANCEACTIVE": case "RASAADROMANCEACTIVE":
                case "DORNROMANCEACTIVE": case "HEXXATROMANCEACTIVE":
                    return Relationship(s,n);
                case "OHN_BGEEROMANCE": case "OHR_BGEEROMANCE":
                    if(n==1 || n==3) return Recorded(s,n==3 ? QuestResult.Completed : QuestResult.Active,
                        "僅為重逢話題。安姆的戀愛另查 ROMANCEACTIVE。","Reunion only. Check ROMANCEACTIVE for the Amn relationship.");
                    break;
            }
            return null;
        }
    }
}
