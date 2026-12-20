using System;
using System.Collections.Generic;
using System.Linq;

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
                if(!PlayerReply("DHAILEE",0,reply,1,opening,"",heard)) return false;
            return PlayerReply("DHAILEE",1,5,5,"",evil) && PlayerReply("DHAILEE",5,12,7,"","",direct) &&
                PlayerReply("DHAILEE",1,4,4,"","") && PlayerReply("DHAILEE",4,9,6,"","") &&
                PlayerReply("DHAILEE",6,13,7,"",evil,direct) &&
                PlayerReply("DTYBALD",3,4,4,"",check) &&
                PlayerReply("DTYBALD",33,90,4,"NumTimesTalkedToGT(0)\nGlobal(\"Tybald_Pissed\",\"GLOBAL\",0)",check) &&
                PlayerReply("DTYBALD",4,12,5,"","","SetGlobal(\"Hailee_Joke\",\"GLOBAL\",2)\nAddJournalEntry(34110,QUEST)") &&
                PlayerReply("DTYBALD",12,37,4,"",check,"SetGlobal(\"Hailee_Joke\",\"GLOBAL\",2)") &&
                PlayerReply("DAMBERE",2,5,15,"",knows) && PlayerReply("DAMBERE",23,63,15,"",knows) &&
                PlayerReply("DAMBERE",26,69,15,repeat,knows) &&
                PlayerReply("DAMBERE",27,74,15,repeat+"\nGlobal(\"Screwed_Ambere\",\"GLOBAL\",1)",knows) &&
                PlayerReply("DAMBERE",15,38,16,"",check,"SetGlobal(\"Hailee_Joke\",\"GLOBAL\",3)\nAddJournalEntry(23563,QUEST)") &&
                PlayerReply("DHAILEE",8,19,9,returning,"Global(\"Hailee_Joke\",\"GLOBAL\",2)",later) &&
                PlayerReply("DHAILEE",8,20,9,returning,"Global(\"Hailee_Joke\",\"GLOBAL\",3)",later);
        }

        static string SpeakerName(Actor actor)
        {
            int slot=actor.PartyOrder+1;
            string name=actor.Name.Replace('\r',' ').Replace('\n',' ').Trim();
            return "#"+slot+(name.Length==0 || name=="隊員 "+slot ? "" : " "+name);
        }

        static bool? EvilAlignment(Actor actor,bool en,out string alignment)
        {
            uint code=new CharacterIdentity(actor,null).Get(CharacterIdentityField.Alignment);
            switch(code)
            {
                case 0x13: case 0x23: case 0x33:
                    alignment=en ? "Evil" : "邪惡陣營";
                    return true;
                case 0x11: case 0x21: case 0x31:
                    alignment=en ? "Good" : "善良陣營";
                    return false;
                case 0x12: case 0x22: case 0x32:
                    alignment=en ? "Neutral" : "中立陣營";
                    return false;
                default:
                    alignment=Result(null,en);
                    return null;
            }
        }

        // LastTalkedToBy is the character who opens the conversation.
        string Speakers(bool en)
        {
            var lines=new List<string>();
            bool allKnownNonEvil=true;
            foreach(var actor in save.Actors)
            {
                string alignment;
                bool? evil=EvilAlignment(actor,en,out alignment);
                allKnownNonEvil &= evil==false;
                lines.Add(SpeakerName(actor)+" · "+alignment+" · "+Result(evil,en));
            }
            if(allKnownNonEvil)
                lines.Add(en ? "No evil speaker in the saved alignment values." : "依存檔陣營，隊伍中沒有邪惡陣營的說話者。");
            return String.Join("\r\n",lines);
        }

        internal static bool? AdviceEligible(Actor actor)
        {
            int? intelligence=BaseAbility(actor.Intelligence), charisma=BaseAbility(actor.Charisma);
            return (intelligence.HasValue ? intelligence>=16 : (bool?)null) &
                (charisma.HasValue ? charisma>=15 : (bool?)null);
        }
        string AdviceSpeakers(bool en)
        {
            var members=save.Actors.Select(actor=>{
                int? intelligence=BaseAbility(actor.Intelligence), charisma=BaseAbility(actor.Charisma);
                string first=(en ? "INT=" : "智力=")+(intelligence.HasValue ? intelligence.ToString() : Result(null,en));
                string second=(en ? "CHA=" : "魅力=")+(charisma.HasValue ? charisma.ToString() : Result(null,en));
                bool? eligible=AdviceEligible(actor);
                return SpeakerName(actor)+" · "+first+" · "+second+" · "+Result(eligible,en);
            });
            return (en ? "S2/R11 or S12/R39 · The same speaker needs INT ≥ 16 and CHA ≥ 15. Base stats in this slot:\r\n"
                       : "S2/R11 或 S12/R39　同一位說話者須智力至少 16、魅力至少 15。本槽基礎數值\r\n")+
                String.Join("\r\n",members)+"\r\n"+
                (en ? "Choose the speaker and check effective stats and available replies in game."
                    : "請在遊戲中選定開口者，再確認當下生效的屬性及可選回應。");
        }

        static int? BaseAbility(int value)
        {
            return value>=1 && value<=25 ? value : (int?)null;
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
                    "Both S1/R5 → S5/R12 and S6/R13 require an evil speaker. Check the selected speaker's current alignment in game. Any speaker can offer to find rope and check with either parent." :
                    "S1/R5 → S5/R12 和 S6/R13 都限邪惡陣營。請在遊戲確認開口者當下的陣營。任何人都可先答應找繩子，再向父母其中一人求證。");
        }
    }
}
