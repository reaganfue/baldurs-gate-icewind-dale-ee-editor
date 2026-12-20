using System;
using System.IO;
using System.Linq;
using System.Text;

namespace ThreeRealms
{
    internal static class IwdSettlementChecks
    {
        static readonly UiLanguage En=new UiLanguage("en"), Zh=new UiLanguage();
        static int failures;

        static void Check(bool condition,string label)
        {
            Console.WriteLine((condition ? "PASS " : "FAIL ")+label);
            if(!condition) failures++;
        }

        static SaveData Fixture(byte[] sample,string key,int stage,params int[] journals)
        {
            var game=SaveData.Parse(sample);
            game.Globals.Set(key,stage);
            byte[] bytes=game.Bytes;
            int table=BitConverter.ToInt32(bytes,0x50);
            foreach(int i in Enumerable.Range(0,BitConverter.ToInt32(bytes,0x4c)))
            {
                int row=table+i*12, id=BitConverter.ToInt32(bytes,row);
                if(id==34119 || id==34144 || id==34187 || id==34189 || id==34194)
                    SaveData.PutUInt32(bytes,row,0);
            }
            for(int i=0;i<journals.Length;i+=2)
            {
                int row=table+i/2*12;
                SaveData.PutUInt32(bytes,row,(uint)journals[i]);
                bytes[row+10]=(byte)journals[i+1];
            }
            return SaveData.Parse(bytes);
        }

        static string Review(SaveData game,WorldReferences index,string key,UiLanguage ui)
        {
            return new IwdProgress(game,index).Review(key,game.Globals.Find(key).Value,ui);
        }

        static void GiveWine(SaveData game)
        {
            var actor=game.Actors.First(a=>new Inventory(a.Creature).Entries.Any(i=>i.Slots.Count>0));
            var item=new Inventory(actor.Creature).Entries.First(i=>i.Slots.Count>0);
            int offset=BitConverter.ToInt32(actor.Creature,0x2bc)+20*item.Index;
            Array.Clear(actor.Creature,offset,8);
            Encoding.ASCII.GetBytes("WINE").CopyTo(actor.Creature,offset);
        }

        static int Main(string[] args)
        {
            byte[] exact=File.ReadAllBytes(args[1]), sample=Slot.ReadGam(args[1]);
            var index=WorldReferences.Load(args[0],"en_US");
            Fish(sample,index);
            Wine(sample,index);
            Speakers(sample,index);
            if(args.Length==3)
            {
                var changed=WorldReferences.Load(args[2],"en_US");
                var game=Fixture(sample,"DRUNK_QUEST",0);
                foreach(var c in new[]{
                    new {Key="DAMIEN_QUEST",File="DDAMIEN",State=5,Reply=13},
                    new {Key="DRUNK_QUEST",File="DOLDJED",State=2,Reply=11},
                    new {Key="HAILEE_JOKE",File="DHAILEE",State=1,Reply=5}})
                {
                    string source=c.File+".DLG";
                    var original=index.DialogueState(source,c.State).Single(r=>r.Transition==c.Reply);
                    var auto=changed.DialogueState(source,c.State).Single(r=>r.Transition==c.Reply);
                    Check(original.HasReply && !auto.HasReply && auto.ActionText==original.ActionText &&
                        auto.ReplyTest==original.ReplyTest && auto.NextState==original.NextState &&
                        new IwdProgress(game,changed).Review(c.Key,0,En).Contains("local dialogue"),
                        c.File+" automatic transition is not a selectable reply");
                }
            }
            Check(exact.SequenceEqual(File.ReadAllBytes(args[1])),"isolated cloud unchanged byte for byte");
            return failures==0 ? 0 : 1;
        }

        static void Fish(byte[] sample,WorldReferences index)
        {
            const string key="DAMIEN_QUEST";
            Func<SaveData,UiLanguage,string> review=(game,ui)=>Review(game,index,key,ui);
            var saved=SaveData.Parse(sample);
            Check(review(saved,En).Contains("S5/R13") && review(saved,Zh).Contains("已歸還") &&
                review(saved,Zh).Contains("日誌 #34119"),"natural fish return has its own farewell and completed journal");
            var early=Fixture(sample,key,0,34144,1);
            string clue=review(early,En);
            Check(clue.Contains("S2/R5") && clue.Contains("S6/R14") && clue.Contains("S7/R17") &&
                !clue.Contains("Fish returned"),"fish has first visit, return and keep paths before settlement");
            Check(review(Fixture(sample,key,2),En).Contains("completion journal missing"),"fish stage 2 without a journal is qualified");
            Check(review(Fixture(sample,key,2,34119,4),En).Contains("completion journal missing"),
                "same fish strref in INFO cannot count as completion");
            Check(review(Fixture(sample,key,1,34119,2),En).Contains("conflicting") &&
                !review(Fixture(sample,key,1,34119,2),En).Contains("Keep the fish"),"saved keep stage conflicts with completed return journal");
            saved.Globals.Set(key,1);
            string draft=review(saved,En);
            Check(draft.Contains("Draft only") && draft.Contains("Saved Journal #34119") &&
                draft.Contains("Keep the fish") && !draft.Contains("Fish returned"),"draft keep and saved return evidence stay separate");
        }

        static void Wine(byte[] sample,WorldReferences index)
        {
            const string key="DRUNK_QUEST";
            Func<SaveData,UiLanguage,string> review=(game,ui)=>Review(game,index,key,ui);
            var missing=SaveData.Parse(sample);
            if(missing.Globals.Find(key)!=null) missing.Globals.Remove(key);
            var absent=new IwdProgress(missing,index).Review(key,0,En);
            Check(absent.Contains("Opening unknown") && absent.Contains("stats only"),
                "no saved stage cannot confirm the opening even for qualified speakers");
            string unsupported=review(Fixture(sample,key,9),En);
            Check(unsupported.Contains("Unknown") && !unsupported.Contains("S2/R11"),
                "unknown wine stage does not select the opening");
            var declined=Fixture(sample,key,2);
            GiveWine(declined);
            string reopened=review(declined,En);
            Check(reopened.Contains("S8/R30 Met") && reopened.Contains("S7/R26") && !reopened.Contains("S8/R31 Met"),
                "stage 2 plus wine enters S7 directly without the stage 1 opening");
            var delivery=Fixture(sample,key,3,34194,2);
            Check(review(delivery,En).Contains("Delivery · Journal #34194") && review(delivery,En).Contains("S7/R26") &&
                review(delivery,Zh).Contains("已交酒"),"completed delivery journal and stage settle the wine route");
            var advice=Fixture(sample,key,3,34189,4,34187,1);
            GiveWine(advice);
            Check(review(advice,En).Contains("Advice · Journal #34189") && review(advice,En).Contains("S11/R37") &&
                review(advice,En).Contains("INFO") && !review(advice,En).Contains("Delivery ·"),"INFO plus saved stage identifies advice despite wine and active errand");
            Check(review(Fixture(sample,key,3,34189,2),En).Contains("route unknown"),"wrong journal section cannot prove advice");
            Check(review(Fixture(sample,key,0,34189,4),En).Contains("INFO") &&
                !review(Fixture(sample,key,0,34189,4),En).Contains("Advice · Journal"),"INFO alone cannot prove saved advice");
            Check(review(Fixture(sample,key,3,34189,4,34194,2),En).Contains("conflicting"),
                "competing completion evidence leaves route unknown");
            var draft=Fixture(sample,key,1,34189,4);
            draft.Globals.Set(key,3);
            Check(review(draft,En).Contains("Draft only") && review(draft,En).Contains("route unknown") &&
                !review(draft,En).Contains("Advice · Journal"),"draft final stage cannot upgrade saved INFO to advice outcome");
        }

        static void Speakers(byte[] sample,WorldReferences index)
        {
            const string wine="DRUNK_QUEST", hailee="HAILEE_JOKE";
            var game=Fixture(sample,wine,0);
            var party=game.Actors;
            foreach(var actor in party) { actor.Intelligence=14; actor.Charisma=14; actor.Creature[0x27b]=0x11; }
            party[0].Intelligence=16;
            party[1].Charisma=15;
            string split=Review(game,index,wine,En);
            Check(Row(split,party[0]).Contains("INT=16") && Row(split,party[0]).Contains("CHA=14") &&
                Row(split,party[0]).EndsWith("Not met") && Row(split,party[1]).EndsWith("Not met") &&
                split.Contains("same speaker"),"different speakers cannot combine intelligence and charisma");
            party[0].Charisma=15;
            party[1].Intelligence=255;
            string qualified=Review(game,index,wine,En);
            Check(Row(qualified,party[0]).EndsWith(" · Met") && Row(qualified,party[0]).Contains(party[0].Name) &&
                Row(qualified,party[1]).Contains("INT=Unknown") && Row(qualified,party[1]).EndsWith("Unknown") &&
                qualified.Contains("in game") && Review(game,index,wine,Zh).Contains("智力=16"),
                "old Jed thresholds, names, unknown values, and effective stats");
            game.Globals.Set(hailee,0);
            game.Globals.Set("Talk_Hailee",0);
            party[1].Creature[0x27b]=0x33;
            party[2].Creature[0x27b]=0xff;
            string alignment=Review(game,index,hailee,En);
            Check(Row(alignment,party[0]).EndsWith("Not met") && Row(alignment,party[1]).EndsWith(" · Met") &&
                Row(alignment,party[2]).EndsWith("Unknown") && Review(game,index,hailee,Zh).Contains("邪惡陣營"),
                "Hailee checks each known or unknown alignment");
            var missing=new WorldReferences();
            Check(!Review(game,missing,wine,En).Contains("INT=16") && !Review(game,missing,hailee,En).Contains("S1/R5"),
                "missing installed proof suppresses speaker assessments");
        }

        static string Row(string review,Actor actor)
        {
            return review.Split(new[]{"\r\n"},StringSplitOptions.None)
                .FirstOrDefault(line=>line.StartsWith("#"+(actor.PartyOrder+1)+" ",StringComparison.Ordinal)) ?? "";
        }
    }
}
