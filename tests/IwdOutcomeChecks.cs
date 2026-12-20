using System;
using System.IO;
using System.Linq;

namespace ThreeRealms
{
    // Use a disposable save whose journal contains the supplies report (DHROTH S39/R73).
    internal static class IwdOutcomeChecks
    {
        static int failures;
        static readonly UiLanguage en=new UiLanguage("en"),zh=new UiLanguage();

        static void Check(bool result,string name)
        {
            Console.WriteLine((result ? "PASS " : "FAIL ")+name);
            if(!result) failures++;
        }

        static int Main(string[] args)
        {
            var slot=new SaveSession(args[1]);
            var bytes=Slot.ReadGam(args[1]);
            int start=BitConverter.ToInt32(bytes,0x50), count=BitConverter.ToInt32(bytes,0x4c);
            int row=Enumerable.Range(0,count).Select(i=>start+i*12).Single(i=>
                BitConverter.ToInt32(bytes,i)==349 && bytes[i+10]==2);
            var index=WorldReferences.Load(args[0],"en_US");
            Check(index.DialogueState("DHAILEE.DLG",1).Single(r=>r.Transition==5).ReplyTest==
                "Alignment(LastTalkedToBy,MASK_EVIL)" &&
                index.DialogueState("DHAILEE.DLG",6).Single(r=>r.Transition==13).ReplyTest==
                "Alignment(LastTalkedToBy,MASK_EVIL)","both evil speaker gates retain the actual mask");
            Check(index.DialogueState("DDIRTYLL.DLG",9).Single(r=>r.Transition==30).ReplyTest!=null &&
                index.DialogueState("DNYM.DLG",18).Single(r=>r.Transition==64).ActionText!=null,
                "price and store actions retained with the timer routes");
            var progress=new IwdProgress(slot.Game,index);
            string key="Caravan_Quest";
            Check(progress.Review(key,4,en).Contains("Journal #349") &&
                progress.Review(key,4,en).Contains("S39/R73") && progress.Review(key,4,zh).Contains("日誌 #349"),
                "saved supplies report identifies the returning reply in both languages");
            foreach(var pair in new[]{new {Id=34231,Reply="S33/R64"},new {Id=22928,Reply="S33/R65"},
                new {Id=351,Reply="S39/R72"},new {Id=349,Reply="S39/R73"}})
            {
                BitConverter.GetBytes(pair.Id).CopyTo(bytes,row);
                var review=new IwdProgress(SaveData.Parse(bytes),index).Review(key,4,en);
                Check(review.Contains("Journal #"+pair.Id) && review.Contains(pair.Reply),pair.Reply+" has its own journal");
            }
            bytes[row+10]=1;
            Check(!new IwdProgress(SaveData.Parse(bytes),index).Review(key,4,en).Contains("S39/R73"),
                "an active entry does not prove which report was made");
            bytes[row+10]=2;
            int other=row==start ? start+12 : start;
            BitConverter.GetBytes(351).CopyTo(bytes,other);
            bytes[other+10]=2;
            string conflict=new IwdProgress(SaveData.Parse(bytes),index).Review(key,4,en);
            Check(conflict.Contains("conflicting") && !conflict.Contains("S39/R73"),"conflicting records cannot identify one reply");
            var globals=slot.Game.Globals;
            globals.Set(key,2);
            string draft=progress.Review(key,2,en);
            Check(draft.Contains("Saved 4") && draft.Contains("Draft 2") && draft.Contains("Journal #349") &&
                draft.Contains("S33/R64 Met"),"saved evidence is separate from the changed draft");
            globals.Set("HJOLLDER_QUEST",10);
            globals.Set("Looked_Mirror",1);
            string mirror=progress.Review("Looked_Mirror",1,en);
            Check(mirror.Contains("Looked_Mirror=1") && mirror.Contains("S58/R89") &&
                mirror.Contains("S58/R90") && mirror.Contains("not confirmed") &&
                !mirror.Contains("bring either mirror"),"mirror use alone is not a completed confrontation");
            globals.Set("HJOLLDER_QUEST",11);
            Check(progress.Review("HJOLLDER_QUEST",11,en).Contains("Confrontation recorded") &&
                progress.Review("Looked_Mirror",1,zh).Contains("已記錄對質"),"recorded confrontation after the mirror");
            globals.Set("HJOLLDER_QUEST",13);
            Check(progress.Review("HJOLLDER_QUEST",13,en).Contains("Departure recorded"),"departure is a separate stage");
            Check(progress.Review("HJOLLDER_QUEST",13,en).Contains("Draft only") &&
                progress.Review("Looked_Mirror",1,zh).Contains("僅為草稿"),"draft departure must not appear as a saved outcome");
            globals.Set("MASTER_QUEST",7);
            Check(progress.Review("AR9717_visited",1,en).Contains("Draft only"),"draft return must not imply a saved return");
            globals.Set("LLEW_SHIELD",2);
            Check(progress.Review("LLEW_SHIELD",2,en).Contains("Draft only") &&
                progress.Review("LLEW_SHIELD",2,zh).Contains("僅為草稿"),"draft collection must not claim a saved reward");
            globals.Set("LLEW_SHIELD",0);
            string cancelled=progress.Review("LLEW_SHIELD",1,en);
            Check(cancelled.Contains("Saved 1") && cancelled.Contains("Draft 0") &&
                !cancelled.Contains("The save shows that no commission"),"draft cancellation cannot negate a saved commission");
            Check(!new IwdProgress(slot.Game,new WorldReferences()).Review("Looked_Mirror",1,en)
                .Contains("Departure recorded"),"unknown installation cannot confirm route");
            Speakers(slot.Game,index);
            Check(progress.Review("DAMIEN_QUEST",2,en).Contains("Journal #34119") &&
                progress.Review("DAMIEN_QUEST",2,zh).Contains("已歸還"),"saved fish return with the matching completed journal");
            globals.Set("DAMIEN_QUEST",1);
            Check(progress.Review("DAMIEN_QUEST",1,en).Contains("Keep the fish") &&
                !progress.Review("DAMIEN_QUEST",1,en).Contains("Fish returned"),"saved journal cannot override a different draft branch");
            globals.Set("DRUNK_QUEST",3);
            Check(progress.Review("Drunk_Quest",3,en).Contains("route unknown"),"a shared finish is not proof of delivery");
            globals.Set("SPAWN_ERRIS",0);
            Check(progress.Review("SPAWN_ERRIS",1,en).Contains("TALE3") &&
                !progress.Review("SPAWN_ERRIS",1,en).Contains("TALE4"),"Erris uses his own tale");
            globals.Set("SPAWN_ERRIS",1);
            Check(progress.Review("SPAWN_ERRIS",1,en).Contains("Check the farewell") &&
                !progress.Review("SPAWN_ERRIS",1,en).Contains("TALE3 not found"),"do not send a party back for a consumed tale");
            if(args.Length==3)
            {
                var changed=WorldReferences.Load(args[2],"en_US");
                Check(!changed.Incomplete && changed.Details("SPAWN_ERRIS").Any(r=>r.Value==1) &&
                    !changed.ContainerTransfer("CPERRIST.BCS","SPAWN_ERRIS","TALE3"),
                    "same item and stage with a different DestroyItem target must remain unconfirmed");
            }
            Check(!slot.ContentChanged(),"isolated slot unchanged");
            return failures==0 ? 0 : 1;
        }

        static void Speakers(SaveData game,WorldReferences index)
        {
            var progress=new IwdProgress(game,index);
            const string key="HAILEE_JOKE";
            Func<string> text=()=>progress.Review(key,4,en);
            var party=game.Actors;
            if(party.Count<2) throw new InvalidDataException("Use a party of two or more.");
            foreach(var actor in party) actor.Creature[0x27b]=0x11;
            game.Globals.Set("Talk_Hailee",0);
            game.Globals.Set(key,0);
            Check(text().Contains("No evil speaker") && text().Contains("either parent"),"all good alignment, use the family route");
            foreach(byte alignment in new byte[]{0x13,0x23,0x33})
            {
                party[1].Creature[0x27b]=alignment;
                string review=text();
                string[] rows=review.Split(new[]{"\r\n"},StringSplitOptions.None);
                Check(review.Contains("S1/R5") && review.Contains("S6/R13") &&
                    rows.Count(r=>r.StartsWith("#") && r.EndsWith(" · Met"))==1 &&
                    rows.Any(r=>r.StartsWith("#2 ") && r.EndsWith(" · Met")) &&
                    rows.Any(r=>r.StartsWith("#1 ") && r.EndsWith(" · Not met")) &&
                    progress.Review(key,4,zh).Contains("邪惡陣營"),
                    "specific evil speaker "+alignment+" only");
            }
            party[1].Creature[0x27b]=0xff;
            Check(text().Contains("Unknown") && !text().Contains("No evil speaker"),"unsupported alignment remains unknown");
            party[1].Creature[0x27b]=0x13;
            game.Globals.Set("Talk_Hailee",1);
            game.Globals.Set(key,1);
            Check(text().Contains("DTYBALD") && text().Contains("DAMBERE") && !text().Contains("S1/R5"),
                "a returning evil speaker does not restart the initial route");
            game.Globals.Set("TYBALD_PISSED",1);
            game.Globals.Set("KNOW_HAILEE",0);
            Check(text().Contains("S3/R4") && text().Contains("S33/R90 Not met") && text().Contains("S4/R12")
                && text().Contains("S2/R5") && text().Contains("S15/R38 Not met"),"parent entry conditions on the same stage");
            game.Globals.Set("TYBALD_PISSED",0);
            game.Globals.Set("KNOW_HAILEE",1);
            Check(text().Contains("S33/R90 Met") && text().Contains("S15/R38 Met") && text().Contains("S26/R69"),
                "alternative parent entries and the remaining conversation checks");
            game.Globals.Set(key,2);
            Check(text().Contains("S8/R19 Met") && !text().Contains("R20 Met"),"father, not mother");
            game.Globals.Set(key,3);
            Check(text().Contains("S8/R20 Met") && !text().Contains("R19 Met"),"mother, not father");
            game.Globals.Remove("Talk_Hailee");
            Check(text().Contains("S8/R20 Unknown") && !text().Contains("R20 Met"),"missing state gate is not zero");
            game.Globals.Set("Talk_Hailee",0);
            Check(text().Contains("S8/R20 Not met"),"parent reply needs an earlier conversation");
            game.Globals.Set(key,4);
            Check(text().Contains("Prank exposed") && !text().Contains("R20 Met"),"closed stage cannot identify one route");
            Check(text().Contains("Draft only"),"draft reveal is not a saved outcome");
            Check(new IwdProgress(game,new WorldReferences()).Review(key,4,en).Contains("Unknown"),
                "no installed dialogue cannot confirm prank routes");
        }
    }
}
