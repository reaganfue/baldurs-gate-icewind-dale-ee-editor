using System;
using System.Linq;

namespace ThreeRealms
{
    internal sealed partial class IwdProgress
    {
        string SideQuest(string key,bool en)
        {
            switch(key)
            {
                case "DAMIEN_QUEST": return Fish(en);
                case "DRUNK_QUEST": return Wine(en);
                case "SPAWN_ERRIS": return Tale(key,"CPERRIST.BCS","TALE3",en);
                case "SPAWN_GEDDIAN": return Tale(key,"CPGEDDIT.BCS","TALE1",en);
                case "SPAWN_GILES": return Tale(key,"CPGILEST.BCS","TALE2",en);
                case "SPAWN_ZIERKKI": return Tale(key,"CPZIERKT.BCS","TALE4",en);
                default: return "";
            }
        }

        internal bool FishRoutes()
        {
            const string fish="PartyHasItem(\"fish\")", take="TakePartyItem(\"fish\")";
            const string returning="NumTimesTalkedToGT(0)\nGlobal(\"Damien_Quest\",\"GLOBAL\",0)";
            const string handover="SetGlobal(\"Damien_Quest\",\"GLOBAL\",2)\nAddXP2DA(\"Level_1_Easy\")\n"+
                "DisplayStringNoNameDlg(Myself,17345)\nAddJournalEntry(34119,QUEST_DONE)\nEraseJournalEntry(34144)";
            if(!PlayerReply("DDAMIEN",2,5,5,"",fish,take+"\nAddJournalEntry(34144,QUEST)") ||
                !PlayerReply("DDAMIEN",6,14,5,returning,fish,take) ||
                !PlayerReply("DDAMIEN",6,15,7,returning,fish) ||
                !PlayerReply("DDAMIEN",7,17,8,"","") || !PlayerReply("DDAMIEN",7,18,5,"","",take) ||
                !PlayerReply("DDAMIEN",8,19,5,"","",take) ||
                !PlayerReply("DDAMIEN",5,13,-1,"","",handover) ||
                !PlayerReply("DDAMIEN",8,20,-1,"","","SetGlobal(\"Damien_Quest\",\"GLOBAL\",1)")) return false;
            return true;
        }

        string Fish(bool en)
        {
            const string key="DAMIEN_QUEST";
            if(!FishRoutes()) return null;
            int? stage=Value(key), saved=SavedSideStage(key);
            bool returned=save.SavedJournal(2).Contains(34119), active=save.SavedJournal(1).Contains(34144);
            bool conflict=(returned && (active || (saved.HasValue && saved!=2))) || (saved==2 && active);
            string head=Changes(key,en)+Field(key,en)+" · DDAMIEN.DLG\r\n";
            if(returned) head+=(en ? "Saved Journal #34119 (QUEST_DONE) · S5/R13\r\n" : "已存完成日誌 #34119（QUEST_DONE）　S5/R13\r\n");
            if(active) head+=(en ? "Saved Journal #34144 (QUEST)\r\n" : "已存進行中日誌 #34144（QUEST）\r\n");
            if(conflict)
                head+=en ? "Saved stage or journal entries are conflicting. Check the log.\r\n"
                    : "已存階段或日誌互相衝突，請核對紀錄。\r\n";
            if(stage==saved && conflict) return head+Result(null,en);
            if(stage==2)
            {
                if(saved!=2) return head+(en ? "S5/R13 is the return route. The draft does not confirm completion."
                    : "S5/R13 是歸還路線，草稿無法確認結算。");
                if(!returned) return head+(en ? "Saved stage 2 points to S5/R13. The completion journal missing from this slot prevents confirmation."
                    : "已存階段 2 指向 S5/R13，缺少完成日誌。");
                return head+(en ? "Fish returned. Ask Gaspar about his son." : "已歸還漁獲，向加斯帕問起兒子。");
            }
            if(stage==1) return head+(en ? "Keep the fish · S8/R20. Check Gaspar's reaction." :
                "決定留下魚（S8/R20），可查加斯帕的反應。");
            if(stage!=0) head+=(en ? "Stage unknown. " : "階段不明。")+
                (returned && !saved.HasValue ? (en ? "Check the saved stage against the completion journal. " : "請用已存階段核對完成日誌。") : "");
            return head+Item("FISH",en)+BagClues(en,"FISH")+"\r\n"+
                (en ? "If the fish is already held, give it at S2/R5 on the first visit or at S6/R14 on return. Asking for a reward at S6/R15 leads to the choice at S7/R17 or R18. You can still give it back at S8/R19. End the return at S5/R13."
                    : "帶著魚可在初談 S2/R5 或重談 S6/R14 交還。S6/R15 要求報酬後，可在 S7/R17 或 R18 選擇，S8/R19 仍可改口歸還，最後在 S5/R13 道別。");
        }

        internal bool WineRoutes()
        {
            const string delivery="SetGlobal(\"Drunk_Quest\",\"GLOBAL\",3)\nGivePartyGold(6)\nAddXP2DA(\"Level_1_Easy\")\n"+
                "DisplayStringNoNameDlg(Myself,14968)\nTakePartyItem(\"Wine\")\nAddJournalEntry(34194,QUEST_DONE)\nEraseJournalEntry(34187)";
            const string advice="SetGlobal(\"Drunk_Quest\",\"GLOBAL\",3)\nAddXP2DA(\"Level_1_Easy\")\n"+
                "DisplayStringNoNameDlg(Myself,14971)\nGivePartyGold(6)\nAddJournalEntry(34189,INFO)";
            const string speaker="CheckStatGT(LastTalkedToBy,15,INT)\nCheckStatGT(LastTalkedToBy,14,CHR)";
            const string wine="PartyHasItem(\"Wine\")";
            const string opening="Global(\"Drunk_Quest\",\"GLOBAL\",0)", accepted="Global(\"Drunk_Quest\",\"GLOBAL\",1)";
            const string declined="Global(\"Drunk_Quest\",\"GLOBAL\",2)";
            if(!PlayerReply("DOLDJED",0,0,1,opening,"") ||
                !PlayerReply("DOLDJED",2,11,11,"",speaker) || !PlayerReply("DOLDJED",12,39,11,"",speaker) ||
                !PlayerReply("DOLDJED",4,19,7,"",wine) || !PlayerReply("DOLDJED",6,24,7,"",wine) ||
                !PlayerReply("DOLDJED",8,30,7,declined,wine) || !PlayerReply("DOLDJED",8,31,5,declined,"!"+wine) ||
                !PlayerReply("DOLDJED",11,37,-1,"","",advice)) return false;
            for(int reply=26;reply<=28;reply++)
                if(!PlayerReply("DOLDJED",7,reply,-1,accepted+"\n"+wine,"",delivery))
                    return false;
            return true;
        }

        string Wine(bool en)
        {
            const string key="DRUNK_QUEST";
            if(!WineRoutes()) return null;

            int? stage=Value(key), saved=SavedSideStage(key);
            string head=Changes(key,en)+Field(key,en)+" · DOLDJED.DLG\r\n";
            bool gaveWine=save.SavedJournal(2).Contains(34194), counsel=save.SavedJournal(4).Contains(34189);
            bool conflict=(gaveWine && (counsel || save.SavedJournal(1).Contains(34187))) ||
                ((gaveWine || counsel) && saved.HasValue && saved!=3);
            if(saved==3 && !conflict && (gaveWine || counsel))
            {
                head+=gaveWine ? (en ? "Delivery · Journal #34194 (QUEST_DONE) · S7/R26–R28" : "已交酒　日誌 #34194（QUEST_DONE）　S7/R26–R28") :
                    (en ? "Advice · Journal #34189 (INFO) · S11/R37" : "已勸說　日誌 #34189（INFO）　S11/R37");
                if(stage==3) return head;
                head+="\r\n";
            }
            else
            {
                if(gaveWine) head+=en ? "Saved Journal #34194 (QUEST_DONE)\r\n" : "已存完成日誌 #34194（QUEST_DONE）\r\n";
                if(counsel) head+=en ? "Saved Journal #34189 (INFO)\r\n" : "已存資訊日誌 #34189（INFO）\r\n";
                if(conflict) head+=en ? "Saved stage or journal entries are conflicting. Check the log.\r\n"
                    : "已存階段或日誌互相衝突，請核對紀錄。\r\n";
                if(saved==3 || stage==3)
                {
                    head+=en ? "Final stage, route unknown. Check the delivery and advice entries."
                        : "結案階段，路線無法判定。請核對交酒與勸說日誌。";
                    if(stage==3) return head;
                    head+="\r\n";
                }
            }

            bool? carried=Has("WINE");
            head+=Item("WINE",en)+BagClues(en,"WINE")+"\r\n";
            if(stage==1) return head+"S7/R26–R28 "+Result(carried,en)+
                (en ? " · Return with wine after accepting the errand." : "　接受委託後，帶酒回去交付。");
            if(stage==2) return head+"S8/R30 "+Result(carried,en)+" → S7/R26–R28\r\n"+
                "S8/R31 "+Result(!carried,en)+(en ? " → S5 · Accept the errand when returning without wine."
                    : " → S5　回去時手上沒酒，可改口接受委託。");
            if(stage.HasValue && stage!=0)
                return head+(en ? "Unknown stage. Check the quest in game." : "無法判定這個階段，請在遊戲中核對。");
            if(!stage.HasValue)
                head+=en ? "Opening unknown. The list checks base stats only. Verify stage 0 before using these replies.\r\n"
                    : "無法確定能否初談。以下只核對基礎屬性，請先確認階段為 0 再參考這些回應。\r\n";
            return head+(en ? "In the opening conversation (stage 0), wine opens S4/R19 or S6/R24 → S7/R26–R28.\r\n"
                : "在初談（階段 0）時，帶酒可走 S4/R19 或 S6/R24 → S7/R26–R28。\r\n")+AdviceSpeakers(en);
        }

        int? SavedSideStage(string key)
        {
            var row=save.Globals.Find(key);
            return row==null || row.ReadOnlyReason!=null ? null : row.Original;
        }

        string Tale(string key,string script,string item,bool en)
        {
            if(!index.ContainerTransfer(script,key,item)) return null;
            string head=Changes(key,en)+Field(key,en)+" · "+script+"\r\n";
            if(Value(key)==1)
                return head+(en ? "Sarcophagus triggered. Check the farewell separately." :
                    "石棺已觸發，請另查騎士道別進度。");
            if(Value(key)!=0) return head+(en ? "Trigger status unknown. " : "觸發狀態無法判定。")+
                Item(item,en)+BagClues(en,item);
            return head+Item(item,en)+BagClues(en,item)+"\r\n"+
                (en ? "Place "+item+" inside the matching sarcophagus. Carrying it does not trigger the script." :
                    "將 "+item+" 放進對應石棺。只帶在身上不會觸發腳本。");
        }
    }
}
