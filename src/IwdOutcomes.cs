using System;
using System.Linq;
using System.Text;

namespace ThreeRealms
{
    internal sealed partial class IwdProgress
    {
        string Changes(string key,bool en)
        {
            var row=save.Globals.Find(key);
            if(row==null || !row.Changed || row.ReadOnlyReason!=null) return "";
            string unknown=Result(null,en);
            return key+(en ? " · Saved " : "　已存 ")+(row.Original.HasValue ? row.Original.ToString() : unknown)+
                (en ? " · Draft " : "　草稿 ")+(row.Value.HasValue ? row.Value.ToString() : unknown)+
                (en ? " · Draft only. The following stage is a preview.\r\n" : "　僅為草稿，以下階段為預覽。\r\n");
        }

        string ReportEvidence(bool en)
        {
            string change=Changes("Caravan_Quest",en);
            int[] ids={34231,22928,351,349};
            string[] replies={"S33/R64","S33/R65","S39/R72","S39/R73"};
            var entries=save.SavedJournal(2).Where(id=>ids.Contains(id)).Take(2).ToArray();
            if(entries.Length==0) return change;
            if(entries.Length!=1) return change+(en ? "Saved journal has conflicting reports. Check the log.\r\n" :
                "已存日誌有多筆回報，請核對紀錄。\r\n");
            int i=Array.IndexOf(ids,entries[0]);
            string label=(en ? "Journal #" : "已存日誌 #")+entries[0];
            if(!ReportPath(i%2==0)) return change+label+" · "+Result(null,en)+"\r\n";
            string route=en ? (i%2==0 ? "Wreck report" : "Supplies report") : (i%2==0 ? "回報殘骸" : "回報補給");
            var row=save.Globals.Find("Caravan_Quest");
            if(row==null || row.Original!=4 || row.ReadOnlyReason!=null)
                route+=en ? " · Check the saved stage. Completion is uncertain." : "　請核對已存階段，無法確認完成。";
            return change+label+" · DHROTH "+replies[i]+" · "+route+"\r\n";
        }

        string Audience(bool en,int? stage)
        {
            const string use="TakePartyItem(\"Mirror\")\nTakePartyItem(\"Mirror2\")\nDestroyItem(\"Mirror\")\n"+
                "DestroyItem(\"Mirror2\")\nSetGlobal(\"Looked_Mirror\",\"GLOBAL\",1)";
            const string expose="SetGlobal(\"Hjollder_Quest\",\"GLOBAL\",11)\nAddXP2DA(\"Level_9_Hard\")\n"+
                "DisplayStringNoNameDlg(Myself,18522)\nAddJournalEntry(23527,QUEST)\nEraseJournalEntry(26329)\n"+
                "EraseJournalEntry(23533)\nEraseJournalEntry(26333)";
            const string depart="SetGlobal(\"Hjollder_Quest\",\"GLOBAL\",13)\nClearAllActions()\nStartCutSceneMode()\n"+
                "StartCutScene(\"BCtoIL\")\nAddJournalEntry(26331,QUEST)";
            if(!Route("DWYLF",58,89,59,"","Global(\"SPRITE_IS_DEADSeer\",\"GLOBAL\",0)",use) ||
                !Route("DWYLF",58,90,69,"","Global(\"SPRITE_IS_DEADSeer\",\"GLOBAL\",1)",use) ||
                !Route("DWYLF",59,91,60,"","","SetGlobal(\"Seer_Ghost_State\",\"GLOBAL\",1)\n"+
                    "SetGlobal(\"Wylf_Seer_Showdown\",\"GLOBAL\",1)\n"+expose) ||
                !Route("DWYLF",69,102,70,"","",expose)) return null;
            string record=Changes("HJOLLDER_QUEST",en)+Changes("Looked_Mirror",en)+
                Field("HJOLLDER_QUEST",en)+"　"+Field("Looked_Mirror",en)+"\r\n";
            if(stage==13)
            {
                if(!Route("DHJOLLDE",80,157,-1,"","",depart) ||
                    !Route("DHJOLLDE",82,160,-1,"Global(\"Hjollder_Quest\",\"GLOBAL\",12)","",depart)) return null;
                return record+(en ? "Departure recorded. Check the journey to the Sea of Moving Ice." :
                    "已記錄出航，請查前往浮冰之海的後續。");
            }
            if(stage==12)
            {
                if(!Route("DHJOLLDE",75,149,76,"","","SetGlobal(\"Hjollder_Quest\",\"GLOBAL\",12)")) return null;
                return record+(en ? "Pursuit accepted. Ask Hjollder about departure." : "已答應追擊，找約勒戴爾確認出航。");
            }
            if(stage==11) return record+(en ? "Confrontation recorded. Ask Hjollder about the fleeing spirit." :
                "已記錄對質，向約勒戴爾打聽逃亡的靈魂。");
            if(stage>13 || stage<0) return record+Result(null,en);
            if(Value("Looked_Mirror")==1)
                return record+(en ? "DWYLF S58/R89 or S58/R90 records use of the mirror. The confrontation is not confirmed. Check S59/R91 or S69/R102." :
                    "DWYLF S58/R89 或 S58/R90 記錄照鏡。尚未確認對質結果，請核對 S59/R91 或 S69/R102。");
            return record+(en ? "Check access to the mead hall and the mirror dialogue. No confirmed result." :
                "核對蜜酒之廳的入場和照鏡對話，尚未確認結果。");
        }

        // Local variables in a V1.0 area share the GAM's 84-byte integer record layout.
        internal static int? MouthFlag(byte[] area)
        {
            if(area==null || area.Length<0x11c || Encoding.ASCII.GetString(area,0,16)!="AREAV1.0AR9717\0\0")
                return null;
            int at=BitConverter.ToInt32(area,0x88), count=BitConverter.ToInt32(area,0x8c);
            if(at<0x11c || count<=0 || count>(area.Length-at)/GlobalVariables.RowSize) return null;
            int? result=null;
            for(int i=0;i<count;i++,at+=GlobalVariables.RowSize)
            {
                if(!String.Equals(SaveData.SaveText(area,at,32),"MAGICMOUTH_DONE",StringComparison.OrdinalIgnoreCase))
                    continue;
                if(result.HasValue || BitConverter.ToUInt16(area,at+0x20)>1) return null;
                result=BitConverter.ToInt32(area,at+0x28);
            }
            return result==0 || result==1 ? result : null;
        }
    }
}
