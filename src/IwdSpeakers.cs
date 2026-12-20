using System;
using System.Collections.Generic;

namespace ThreeRealms
{
    internal sealed partial class IwdProgress
    {
        bool PrankRoutes()
        {
            const string evil="Alignment(LastTalkedToBy,MASK_EVIL)";
            const string opening="Global(\"Talk_Hailee\",\"GLOBAL\",0)";
            const string heard="SetGlobal(\"Know_Hailee\",\"GLOBAL\",1)\nSetGlobal(\"Hailee_Joke\",\"GLOBAL\",1)\n"+
                "SetGlobal(\"Talk_Hailee\",\"GLOBAL\",1)";
            const string ending="SetGlobal(\"Hailee_Joke\",\"GLOBAL\",4)\nAddXP2DA(\"Level_6_Easy\")\n";
            const string direct=ending+"DisplayStringNoNameDlg(Myself,18525)\nAddJournalEntry(34106,INFO)";
            const string later=ending+"DisplayStringNoNameDlg(Myself,18519)\nAddJournalEntry(34105,QUEST)";
            const string check="Global(\"Hailee_Joke\",\"GLOBAL\",1)";
            const string knows="Global(\"Know_Hailee\",\"GLOBAL\",1)";
            const string repeat="GlobalGT(\"Talk_Ambere\",\"GLOBAL\",0)";
            const string returning="GlobalGT(\"Talk_Hailee\",\"GLOBAL\",0)\nGlobalLT(\"Hailee_Joke\",\"GLOBAL\",4)";
            for(int reply=0;reply<=2;reply++)
                if(!Route("DHAILEE",0,reply,1,opening,"",heard)) return false;
            return Route("DHAILEE",1,5,5,"",evil) && Route("DHAILEE",5,12,7,"","",direct) &&
                Route("DHAILEE",1,4,4,"","") && Route("DHAILEE",4,9,6,"","") &&
                Route("DHAILEE",6,13,7,"",evil,direct) &&
                Route("DTYBALD",3,4,4,"",check) &&
                Route("DTYBALD",33,90,4,"NumTimesTalkedToGT(0)\nGlobal(\"Tybald_Pissed\",\"GLOBAL\",0)",check) &&
                Route("DTYBALD",4,12,5,"","","SetGlobal(\"Hailee_Joke\",\"GLOBAL\",2)\nAddJournalEntry(34110,QUEST)") &&
                Route("DTYBALD",12,37,4,"",check,"SetGlobal(\"Hailee_Joke\",\"GLOBAL\",2)") &&
                Route("DAMBERE",2,5,15,"",knows) && Route("DAMBERE",23,63,15,"",knows) &&
                Route("DAMBERE",26,69,15,repeat,knows) &&
                Route("DAMBERE",27,74,15,repeat+"\nGlobal(\"Screwed_Ambere\",\"GLOBAL\",1)",knows) &&
                Route("DAMBERE",15,38,16,"",check,"SetGlobal(\"Hailee_Joke\",\"GLOBAL\",3)\nAddJournalEntry(23563,QUEST)") &&
                Route("DHAILEE",8,19,9,returning,"Global(\"Hailee_Joke\",\"GLOBAL\",2)",later) &&
                Route("DHAILEE",8,20,9,returning,"Global(\"Hailee_Joke\",\"GLOBAL\",3)",later);
        }

        // LastTalkedToBy is the actual speaker. Party membership alone does not select them.
        string Speakers(bool en)
        {
            var evil=new List<string>();
            var unknown=new List<string>();
            foreach(var actor in save.Actors)
            {
                string member="#"+(actor.PartyOrder+1);
                uint code=new CharacterIdentity(actor,null).Get(CharacterIdentityField.Alignment);
                switch(code)
                {
                    case 0x13: case 0x23: case 0x33:
                        evil.Add(member);
                        break;
                    case 0x11: case 0x12: case 0x21: case 0x22: case 0x31: case 0x32:
                        break;
                    default: unknown.Add(member); break;
                }
            }
            string note=evil.Count==0 ? (unknown.Count==0 ? (en ? "No evil speaker." : "隊伍中沒有邪惡陣營的說話者。") : "") :
                (en ? "Use an evil speaker in party slot " : "由邪惡陣營隊員開口，隊伍位置 ")+String.Join(", ",evil);
            if(unknown.Count>0) note+=(en ? " Unknown alignment " : " 陣營無法判定 ")+String.Join(", ",unknown);
            return note;
        }

        string Prank(bool en)
        {
            if(!PrankRoutes()) return null;
            int? joke=Value("HAILEE_JOKE"), talk=Value("Talk_Hailee");
            string head=Changes("HAILEE_JOKE",en)+Changes("Talk_Hailee",en)+
                "DHAILEE.DLG　"+Field("HAILEE_JOKE",en)+"　"+Field("Talk_Hailee",en)+"\r\n";
            if(joke==4)
                return head+(en ? "Prank exposed. This stage alone does not identify the speaker or witness." :
                    "已揭穿惡作劇。這個階段無法單獨判定說話者或求證對象。");
            if(joke==2 || joke==3)
            {
                bool? available=talk.HasValue ? talk>0 : (bool?)null;
                string reply=joke==2 ? "S8/R19" : "S8/R20";
                string witness=joke==2 ? (en ? "Tybald" : "泰柏") : (en ? "Ambere" : "安貝里");
                return head+reply+" "+Result(available,en)+" · "+witness+"\r\n"+
                    (available==true ? (en ? "Return to the well with this answer. Any alignment can report it." :
                        "帶著這份答覆回井邊找海莉，任何陣營都能回報。") :
                        (en ? "Check Talk_Hailee > 0 before using the return reply." : "回報前請核對 Talk_Hailee > 0。"));
            }
            if(joke==1)
            {
                int? upset=Value("Tybald_Pissed"), knows=Value("Know_Hailee");
                return head+(en ? "Check with either parent, then return to the well. Check these flags once in the indicated conversation.\r\n" :
                    "向父母其中一人求證後回井邊。下列旗標須在相應對話中才適用。\r\n")+
                    (en ? "Tybald at the workshop" : "作坊的泰柏")+" · DTYBALD S3/R4 → S4/R12 · S12/R37\r\n"+
                    (en ? "Return visit " : "重談 ")+"S33/R90 "+Result(upset.HasValue ? upset==0 : (bool?)null,en)+
                    " ("+Field("Tybald_Pissed",en)+(en ? ", needs 0)\r\n" : "，須為 0）\r\n")+
                    (en ? "Ambere at the inn" : "旅店的安貝里")+" · DAMBERE S2/R5 · S23/R63 · S26/R69 · S27/R74 → S15/R38 "+
                    Result(knows.HasValue ? knows==1 : (bool?)null,en)+" ("+Field("Know_Hailee",en)+(en ? ", needs 1)" : "，須為 1）");
            }
            if((joke.HasValue && joke!=0) || (talk.HasValue && talk!=0))
                return head+(en ? "Unknown. Check the conversation and prank records together." : "無法判定。請一併核對初談及惡作劇紀錄。");
            return head+"S0 "+Result(talk==0 ? true : (bool?)null,en)+" · Talk_Hailee=0\r\n"+
                Speakers(en)+"\r\n"+(en ?
                    "Only the speaker's alignment counts. Both S1/R5 → S5/R12 and S6/R13 require evil. Any speaker can offer to find rope and check with either parent." :
                    "只查開口者的陣營。S1/R5 → S5/R12 和 S6/R13 都限邪惡陣營。任何人都可先答應找繩子，再向父母其中一人求證。");
        }
    }
}
