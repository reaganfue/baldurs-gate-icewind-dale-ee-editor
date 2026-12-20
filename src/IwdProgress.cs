using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace ThreeRealms
{
    // A checkpoint supplements the selected node. Its rows are alternatives, not a reconstructed play history.
    internal sealed partial class IwdProgress
    {
        readonly SaveData save;
        readonly WorldReferences index;
        readonly HashSet<string> items;
        readonly bool unreadable;
        readonly SaveSession session;
        readonly Lazy<IwdContainers> archive;

        internal IwdProgress(SaveSession session,WorldReferences index,ResourceCatalog catalog)
            : this(session.Game,index)
        {
            this.session=session;
            archive=new Lazy<IwdContainers>(()=>IwdContainers.Read(session,items,catalog));
        }

        IwdContainers Contents
        {
            // A replaced SAV can keep both its old size and timestamp. The initial
            // read already holds and checks the slot. Validate the bytes on reuse.
            get { return archive==null || (archive.IsValueCreated && session.ContentChanged()) ? null : archive.Value; }
        }

        internal IwdProgress(SaveData save,WorldReferences index)
        {
            this.save=save;
            this.index=index;
            items=InheritanceView.HeldItems(save,out unreadable);
        }

        int? Value(string name)
        {
            var row=save.Globals.Find(name);
            return row==null || row.ReadOnlyReason!=null ? null : row.Value;
        }

        bool? Has(string code)
        {
            return items.Contains(code) ? true : unreadable ? (bool?)null : false;
        }

        string BagClues(bool en,params string[] codes)
        {
            var contents=Contents;
            var notes=new List<string>();
            if(contents!=null)
                foreach(string code in codes)
                {
                    string bag=contents.Find(code);
                    if(bag.Length>0) notes.Add(code+(en ? " in " : " 在 ")+bag);
                }
            string message=notes.Count==0 ? "" : "\r\n"+String.Join(", ",notes)+
                (en ? " · If needed, take it out before speaking." : "　若要交付，建議先取出再交談。");
            if(unreadable || contents==null || contents.Unknown)
                message+=en ? "\r\nContainer check incomplete. Check bags in game." : "\r\n容器資料不完整，請在遊戲確認。";
            return message;
        }

        // A modified, missing or ambiguous dialogue invalidates the claimed route, even if the ID still exists.
        bool PlayerReply(string file,int state,int reply,int next,string opening,string response,string action="")
        {
            return Route(file,state,reply,next,opening,response,action,true);
        }

        bool Route(string file,int state,int reply,int next,string opening,string response,string action="",bool selectable=false)
        {
            return index.DialogueState(file+".DLG",state).Any(r=>(!selectable || r.HasReply) && r.Transition==reply && r.NextState==next &&
                (next<0 ? r.Ends : String.Equals(r.NextDialog,file,StringComparison.OrdinalIgnoreCase)) &&
                String.Equals(r.StateTest,opening,StringComparison.OrdinalIgnoreCase) &&
                String.Equals(r.ReplyTest,response,StringComparison.OrdinalIgnoreCase) &&
                String.Equals(r.ActionText,action,StringComparison.OrdinalIgnoreCase));
        }

        static string Result(bool? value,bool en)
        {
            if(!value.HasValue) return en ? "Unknown" : "無法判定";
            if(en) return value.Value ? "Met" : "Not met";
            return value.Value ? "符合" : "不符合";
        }

        string Field(string name,bool en)
        {
            var n=Value(name);
            return name+"="+(n.HasValue ? n.ToString() : Result(null,en));
        }

        string Item(string name,bool en)
        {
            var present=Has(name);
            return name+" "+(!present.HasValue ? Result(null,en) :
                present.Value ? (en ? "held" : "持有") : (en ? "not found" : "未見"));
        }

        string Areas(bool en,string destination)
        {
            var areas=save.SavedPartyAreas.Select(a=>Regex.IsMatch(a,@"\A[A-Za-z0-9_]{1,8}\z") ?
                a.ToUpperInvariant() : Result(null,en)).Distinct().ToArray();
            string text=(en ? "Saved party areas  " : "存檔隊員所在地　")+String.Join(" / ",areas);
            if(destination==null || areas.Contains(destination) || areas.Contains(Result(null,en))) return text;
            return text+"　"+(en ? "Travel to "+destination+" to check this route." : "要核對這條路線，請前往 "+destination+"。");
        }

        internal string Review(string key,int? selected,UiLanguage ui)
        {
            bool en=ui.English;
            string text;
            string destination=null;
            key=key.ToUpperInvariant();
            bool verified;
            string timer=IwdTimers.Review(save,index,key,en,out verified);
            if(timer.Length>0)
            {
                bool nym=key.StartsWith("NYM_",StringComparison.Ordinal);
                text=Changes(nym ? "NYM_SHIELD" : "LLEW_SHIELD",en)+Changes(nym ? "NYM_TIMER" : "LLEW_TIMER",en)+
                    timer+(verified ? Commission(nym,en) : "");
            }
            else if(key=="HAILEE_JOKE") text=Prank(en);
            else if(key=="CARAVAN_QUEST")
            {
                text=Caravan(en);
                if(text!=null) text=ReportEvidence(en)+text;
            }
            else if((key=="HJOLLDER_QUEST" && (selected>=10 || Value(key)>=10)) ||
                key=="FOUND_SEER" || key=="LOOKED_MIRROR")
            {
                int? stage=Value("HJOLLDER_QUEST");
                if(stage>=11 || Value("Looked_Mirror")==1 || key=="LOOKED_MIRROR")
                    text=Audience(en,stage);
                else
                {
                    text=Camp(en);
                    if(text!=null) text=Changes("HJOLLDER_QUEST",en)+Changes("FOUND_SEER",en)+
                        Changes("Passed_Test",en)+text+BagClues(en,"MIRROR","MIRROR2","WYLFINS");
                    destination="AR9200";
                }
            }
            else if(key=="AR9717_VISITED")
            {
                int? stage=Value("MASTER_QUEST");
                var contents=Contents;
                int? flag=MouthFlag(contents==null ? null : contents.DungeonArea);
                if(flag==1)
                    text=(en ? "Saved Magic Mouth completion flag" : "存檔魔嘴完成旗標")+
                        "　AR9717.ARE　MAGICMOUTH_DONE=1\r\n"+Field("MASTER_QUEST",en)+
                        (en ? " · Check the passage below. This area record does not identify how it was opened."
                            : "　可查通往下層的通道。這筆區域紀錄無法證明開通的方式。");
                else if(stage>=5 && stage<=7)
                    text=Field("MASTER_QUEST",en)+(en ? " · A later stage is recorded. Check the lower dungeon, throne room or return. The visit cannot prove the hand-in. Earlier conditions below are for reference."
                        : "　已有後續進度，請查深層地牢、王座廳或返程。造訪不能證明曾交付頭骨，以下條件供回顧。");
                else
                {
                    text=Mouth(en);
                    if(text!=null) text+=BagClues(en,"SKULL1","SKULL2");
                    destination="AR9717";
                }
                if(flag!=1 && text!=null)
                    text+="\r\nAR9717.ARE　MAGICMOUTH_DONE="+(flag==0 ? "0" : Result(null,en));
                if(text!=null) text=Changes("MASTER_QUEST",en)+text;
            }
            else
            {
                text=SideQuest(key,en);
                if(text=="") return "";
            }
            if(text==null)
                return Unverified(en)+"\r\n"+Areas(en,null);
            return text+"\r\n"+Areas(en,destination)+"\r\n"+(en
                ? "Draft conditions do not prove completion. Check the current area and replies in game."
                : "草稿條件符合不代表已完成。請在遊戲確認所在地及可用回應。");
        }

        static string Unverified(bool en)
        {
            return en ? "Unknown. The local dialogue does not confirm this path. Check the installed version. The standard guide below may not apply."
                : "無法判定。本機對話未能確認此路線，請核對安裝版本。下方原版說明可能不適用。";
        }

        bool ReportPath(bool wreck)
        {
            string reply="Global(\"Caravan_Quest\",\"GLOBAL\","+(wreck ? 2 : 3)+")";
            const string repeat="Global(\"Join_Posse\",\"GLOBAL\",3)\nGlobalLT(\"Caravan_Quest\",\"GLOBAL\",4)";
            int next=wreck ? 34 : 35;
            const string journal=",QUEST_DONE)\nEraseJournalEntry(2331)";
            const string report="SetGlobal(\"Caravan_Quest\",\"GLOBAL\",4)\nSetGlobal(\"Join_Posse\",\"GLOBAL\",3)";
            return Route("DHROTH",33,wreck ? 64 : 65,next,"",reply,"AddJournalEntry("+(wreck ? 34231 : 22928)+journal) &&
                Route("DHROTH",39,wreck ? 72 : 73,next,repeat,reply,"AddJournalEntry("+(wreck ? 351 : 349)+journal) &&
                (wreck ? Route("DHROTH",34,66,37,"","","AddXP2DA(\"Level_1_Easy\")\nDisplayStringNoNameDlg(Myself,18529)\n"+report) :
                    Route("DHROTH",35,67,36,"","") &&
                    Route("DHROTH",36,68,37,"","","AddXP2DA(\"Level_1_Hard\")\nDisplayStringNoNameDlg(Myself,18528)\n"+report));
        }

        string Caravan(bool en)
        {
            int? stage=Value("Caravan_Quest"), joined=Value("Join_Posse");
            string title=(en ? "Hrothgar · report in Easthaven" : "東避風港　向赫洛瑟加回報")+"　DHROTH.DLG\r\n"+
                Field("Caravan_Quest",en)+"　"+Field("Join_Posse",en)+"\r\n";
            if(stage==4) return !ReportPath(true) || !ReportPath(false) ? null :
                title+(en ? "Report stage 4. Both 2 and 3 lead here. This value alone cannot establish a cave visit."
                : "回報階段 4。2 和 3 都能進入 4，只憑數值無法反推是否到過洞穴。");
            if(stage!=2 && stage!=3)
                return title+(stage!=0 && stage!=1 ? (en ? "Unknown. Check the caravan record." : "無法判定。請核對商隊紀錄。") :
                    en ? "Check the wreck in AR1200 and the supplies in AR1201 before reporting." : "回報前可查 AR1200 的車隊殘骸與 AR1201 的物資。");
            bool wreck=stage==2;
            int first=wreck ? 64 : 65, again=wreck ? 72 : 73;
            if(!ReportPath(wreck)) return null;
            return title+(en ? "During the invitation " : "初談邀請時 ")+"S33/R"+first+" "+Result(true,en)+
                (en ? " if already at S33" : "（須已談到 S33）")+"\r\n"+
                (en ? "When returning " : "重談 ")+"S39/R"+again+" "+Result(joined.HasValue ? joined==3 : (bool?)null,en)+
                "  (Join_Posse=3, Caravan_Quest<4)\r\n"+
                (wreck ? (en ? "Report the wreck now or look for supplies in AR1201." : "可回報殘骸，或先到 AR1201 查看補給。") :
                    en ? "Use the reply about recovering supplies." : "選擇可取回補給的回應。");
        }

        string Camp(bool en)
        {
            string title=(en ? "Angaar · audience at the camp · direct inventory" : "因加　入營求見　裝備及直接攜帶")+"　AR9200　DANGAAR.DLG\r\n";
            if(!Route("DANGAAR",30,58,31,"PartyHasItem(\"Mirror\")\nGlobalGT(\"Found_Seer\",\"GLOBAL\",0)","") ||
               !Route("DANGAAR",38,69,31,"PartyHasItem(\"Mirror2\")\nGlobalGT(\"Found_Seer\",\"GLOBAL\",0)","") ||
               !Route("DANGAAR",31,59,33,"","Global(\"Passed_Test\",\"GLOBAL\",1)") ||
               !Route("DANGAAR",31,60,35,"","PartyHasItem(\"Wylfins\")","TakePartyItem(\"Wylfins\")\nDestroyItem(\"Wylfins\")")) return null;
            int? seer=Value("FOUND_SEER"), test=Value("Passed_Test");
            bool? mirror=Has("MIRROR") | Has("MIRROR2");
            bool? opening=mirror & (seer.HasValue ? seer>0 : (bool?)null);
            bool? passed=opening & (test.HasValue ? test==1 : (bool?)null);
            bool? badge=opening & Has("WYLFINS");
            return title+(en ? "S30 or S38 · Seer and either mirror  " : "S30 或 S38　先知與任一面冰鏡　")+
                Result(opening,en)+"  "+Field("FOUND_SEER",en)+"  "+Item("MIRROR",en)+" / "+Item("MIRROR2",en)+"\r\n"+
                "S31/R59 "+Result(passed,en)+(en ? " · passed the test  " : "　通過考驗　")+Field("Passed_Test",en)+"\r\n"+
                "S31/R60 "+Result(badge,en)+(en ? " · surrender the insignia  " : "　交出勳章　")+Item("WYLFINS",en)+"\r\n"+
                (opening!=true ? (en ? "First check FOUND_SEER > 0 and bring either mirror." : "先確認 FOUND_SEER > 0 並帶上其中一面冰鏡。") :
                passed==true ? (en ? "Ask for an audience using the test reply. It does not consume the insignia." : "可先選考驗回應求見，該回應不收走勳章。") :
                badge==true ? (en ? "You can offer the insignia to request an audience." : "可用勳章求見。") :
                en ? "Check Passed_Test=1 or recover the insignia from Hjollder." : "核對 Passed_Test=1，或向約勒戴爾取回勳章。");
        }

        string Mouth(bool en)
        {
            string title=(en ? "Magic Mouth · dungeon level two · direct inventory" : "魔嘴　地牢第二層　裝備及直接攜帶")+"　AR9717　DMOUTH.DLG\r\n";
            if(!Route("DMOUTH",4,9,-1,"PartyHasItem(\"Skull1\")\nPartyHasItem(\"Skull2\")","",
                "TakePartyItem(\"skull1\")\nTakePartyItem(\"skull2\")\nAddXP2DA(\"Level_12_Hard\")\nStartCutSceneMode()\nStartCutScene(\"duMMBye\")"))
                return null;
            bool? pair=Has("SKULL1") & Has("SKULL2");
            return title+"S4/R9 "+Result(pair,en)+"　"+Item("SKULL1",en)+" + "+Item("SKULL2",en)+"\r\n"+
                (pair==true ? (en ? "Talk to the mouth with both skulls. The hand-in takes both." : "帶著兩種頭骨與魔嘴交談，交付時會收走兩顆。") :
                en ? "Check the bodies in the east and west cells. A visit or missing skulls cannot prove a hand-in."
                   : "查東西兩側囚室的遺體。造訪過地牢或身上缺少頭骨都不能證明已交付。");
        }
    }
}
