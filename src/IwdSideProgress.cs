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

        string Fish(bool en)
        {
            const string key="DAMIEN_QUEST";
            const string returning="NumTimesTalkedToGT(0)\nGlobal(\"Damien_Quest\",\"GLOBAL\",0)";
            const string handover="SetGlobal(\"Damien_Quest\",\"GLOBAL\",2)\nAddXP2DA(\"Level_1_Easy\")\n"+
                "DisplayStringNoNameDlg(Myself,17345)\nAddJournalEntry(34119,QUEST_DONE)\nEraseJournalEntry(34144)";
            if(!Route("DDAMIEN",6,14,5,returning,"PartyHasItem(\"fish\")","TakePartyItem(\"fish\")") ||
                !Route("DDAMIEN",5,13,-1,"","",handover) ||
                !Route("DDAMIEN",8,20,-1,"","","SetGlobal(\"Damien_Quest\",\"GLOBAL\",1)")) return null;
            string head=Changes(key,en)+Field(key,en)+" · DDAMIEN.DLG\r\n";
            if(Value(key)==2)
                return head+(en ? "Fish returned. Ask Gaspar about his son." : "已歸還漁獲，向加斯帕問起兒子。")+
                    (save.SavedJournal(2).Contains(34119) ? (en ? " Saved Journal #34119" : "　已存日誌 #34119") : "");
            if(Value(key)==1) return head+(en ? "Keep the fish · S8/R20. Check Gaspar's reaction." :
                "決定留下魚（S8/R20），可查加斯帕的反應。");
            return head+(Value(key)==0 ? (en ? "On a return visit check S6/R14. " : "重談時可查 S6/R14。") :
                (en ? "Stage unknown. " : "階段不明。"))+Item("FISH",en)+BagClues(en,"FISH");
        }

        string Wine(bool en)
        {
            const string key="DRUNK_QUEST";
            const string delivery="SetGlobal(\"Drunk_Quest\",\"GLOBAL\",3)\nGivePartyGold(6)\nAddXP2DA(\"Level_1_Easy\")\n"+
                "DisplayStringNoNameDlg(Myself,14968)\nTakePartyItem(\"Wine\")\nAddJournalEntry(34194,QUEST_DONE)\nEraseJournalEntry(34187)";
            const string advice="SetGlobal(\"Drunk_Quest\",\"GLOBAL\",3)\nAddXP2DA(\"Level_1_Easy\")\n"+
                "DisplayStringNoNameDlg(Myself,14971)\nGivePartyGold(6)\nAddJournalEntry(34189,INFO)";
            const string speaker="CheckStatGT(LastTalkedToBy,15,INT)\nCheckStatGT(LastTalkedToBy,14,CHR)";
            if(!Route("DOLDJED",2,11,11,"",speaker) || !Route("DOLDJED",12,39,11,"",speaker) ||
                !Route("DOLDJED",11,37,-1,"","",advice)) return null;
            for(int reply=26;reply<=28;reply++)
                if(!Route("DOLDJED",7,reply,-1,"Global(\"Drunk_Quest\",\"GLOBAL\",1)\nPartyHasItem(\"Wine\")","",delivery))
                    return null;
            string head=Changes(key,en)+Field(key,en)+" · DOLDJED.DLG\r\n";
            if(Value(key)!=3)
                return head+Item("WINE",en)+BagClues(en,"WINE")+"\r\n"+
                    (en ? "Check the delivery replies at S7. For advice at S2/R11 or S12/R39, check the speaker's INT ≥ 16 and CHA ≥ 15." :
                    "交酒可查 S7。勸說另查 S2/R11 或 S12/R39，開口者須智力至少 16、魅力至少 15。");
            bool wine=save.SavedJournal(2).Contains(34194), counsel=save.SavedJournal(4).Contains(34189);
            if(wine==counsel || save.Globals.Find(key).Original!=3)
                return head+(en ? "Final stage, route unknown. Check the delivery and advice entries." :
                    "結案階段，路線無法判定。查交酒與勸說兩種日誌。");
            return head+(wine ? (en ? "Delivery · Journal #34194" : "已交酒　日誌 #34194") :
                (en ? "Advice · Journal #34189" : "已勸說　日誌 #34189"));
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
