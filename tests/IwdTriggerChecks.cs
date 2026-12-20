using System;
using System.IO;
using System.Linq;

namespace ThreeRealms
{
    // First argument: IWDEE install. Optional second argument: directory of isolated .cloud copies.
    internal static class IwdTriggerChecks
    {
        static int failures;
        static void Check(bool ok,string message)
        {
            Console.WriteLine((ok ? "PASS " : "FAIL ")+message);
            if(!ok) failures++;
        }

        static void Notes(string key,int value,params string[] anchors)
        {
            var step=QuestFlow.For("IWDEE").SelectMany(f=>f.Steps).Single(s=>s.Key==key && s.Value==value);
            foreach(var ui in new[]{new UiLanguage(),new UiLanguage("en")})
            {
                var text=ui.Text(step.Note);
                Check(anchors.All(t=>text.Contains(t)),key+"="+value+" "+(ui.English ? "en" : "zh-Hant")+" "+String.Join(", ",anchors));
            }
        }

        static int Main(string[] args)
        {
            var index=WorldReferences.Load(args[0],"en_US");
            Check(!index.Incomplete,"Complete installation index");
            Notes("Caravan_Quest",2,"Join_Posse","AR1201");
            Notes("Caravan_Quest",3,"Join_Posse","DHROTH");
            Notes("Caravan_Quest",4,"2","3");
            Notes("HJOLLDER_QUEST",10,"MIRROR","MIRROR2","FOUND_SEER","Passed_Test","WYLFINS");
            Notes("AR9717_visited",1,"SKULL1","SKULL2","DMOUTH");
            foreach(int state in new[]{33,39})
            {
                var paths=index.DialogueState("DHROTH.DLG",state);
                foreach(int value in new[]{2,3})
                {
                    var entry=paths.Single(r=>r.NextState==(value==2 ? 34 : 35));
                    Check(entry.ReplyConditions.Any(c=>c.Name=="Caravan_Quest" && c.Instruction.RequiresValue &&
                        c.Instruction.Value==value) && entry.StateConditions.Length==(state==33 ? 0 : 2),
                        "DHROTH S"+state+" stage "+value+" distinct hand-in");
                }
            }
            foreach(int state in new[]{30,38})
                Check(index.DialogueState("DANGAAR.DLG",state).Single().NextState==31,"Angaar mirror route "+state);
            var camp=index.DialogueState("DANGAAR.DLG",31);
            Check(camp.Any(r=>r.NextState==33 && r.ReplyConditions.Any(c=>c.Name=="Passed_Test" && c.Instruction.Value==1)) &&
                camp.Any(r=>r.NextState==35 && r.ReplyHint.ToUpperInvariant().Contains("WYLFINS")),"Two separate audience replies");
            var skulls=index.DialogueState("DMOUTH.DLG",4).Single();
            Check(skulls.Transition==9 && skulls.StateHint.ToUpperInvariant().Contains("SKULL1") &&
                skulls.StateHint.ToUpperInvariant().Contains("SKULL2"),"DMOUTH S4/R9 needs both skulls");
            if(args.Length>1)
            {
                var copies=Directory.GetFiles(args[1],"*.cloud");
                Check(copies.Length>0,"Found isolated archives");
                foreach(var copy in copies.OrderBy(p=>p))
                {
                    var slot=new SaveSession(copy);
                    var rows=slot.Game.Globals;
                    string summary=String.Join(" ",new[]{"CHAPTER","Caravan_Quest","Join_Posse","HJOLLDER_QUEST",
                        "MASTER_QUEST","AR9717_visited","Passed_Test","FOUND_SEER"}.Select(k=>rows.Find(k))
                        .Where(v=>v!=null).Select(v=>v.Name+"="+v.Value));
                    Check(!rows.HasChanges && !slot.ContentChanged(),Path.GetFileName(copy)+" "+summary);
                }
            }
            return failures==0 ? 0 : 1;
        }
    }
}
