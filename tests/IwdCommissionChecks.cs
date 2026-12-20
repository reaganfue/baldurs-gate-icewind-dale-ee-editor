using System;
using System.IO;
using System.Linq;
using System.Text;

namespace ThreeRealms
{
    // Use isolated cloud copies. Only the in-memory draft is altered.
    internal static class IwdCommissionChecks
    {
        static int failures;
        static readonly UiLanguage en=new UiLanguage("en"),zh=new UiLanguage();
        const string Llew="LLEW_SHIELD",Nym="NYM_SHIELD";
        static void Check(bool ok,string name)
        {
            Console.WriteLine((ok ? "PASS " : "FAIL ")+name);
            if(!ok) failures++;
        }

        static void Equip(SaveData save, string code)
        {
            var data=save.Actors[0].Creature;
            int at=BitConverter.ToInt32(data,0x2bc)+20*new Inventory(data).Entries.First(i=>i.Slots.Count>0).Index;
            Array.Clear(data,at,8);
            Encoding.ASCII.GetBytes(code).CopyTo(data,at);
        }

        static bool Row(string text,string prefix,params string[] parts)
        {
            return text.Split('\n').Any(line=>line.StartsWith(prefix,StringComparison.Ordinal) && parts.All(line.Contains));
        }

        static int Main(string[] args)
        {
            var index=WorldReferences.Load(args[0],"en_US");
            foreach(int sample in new[]{4,8,7})
            {
                string path=Path.Combine(args[1],sample+".cloud");
                var raw=Slot.ReadGam(path);
                var natural=SaveData.Parse(raw);
                var progress=new IwdProgress(natural,index);
                string text=progress.Review(Llew,1,en);
                if(sample!=7) Check(text.Contains("ticks remain") && text.Contains("past the boundary"),
                    "remaining ticks reach the boundary, not the time after it");
                Check(text.Contains("HIDEBEE held") && (sample==7 ?
                    text.Contains("missing or unreadable commission stage") && text.Contains("Gold 7304") :
                    text.Contains("still waiting") && text.Contains(sample==4 ? "275863 ticks" : "279493 ticks") && !text.Contains("S9/R30")),
                    "natural "+sample+" shell alone cannot establish the commission");
                string nym=progress.Review(Nym,1,en);
                Check(nym.Contains("SPRITE_IS_DEADNYM=1") && nym.Contains("death count") &&
                    progress.Review(Nym,1,zh).Contains("死亡計數"),"natural "+sample+" check access before travel");
                Check(raw.SequenceEqual(natural.Bytes) && raw.SequenceEqual(Slot.ReadGam(path)),"read-only "+sample);
            }
            var save=SaveData.Parse(Slot.ReadGam(Path.Combine(args[1],"0.cloud")));
            var v=save.Globals;
            v.Set(Llew,0);
            save.Gold=9000;
            save.Actors[3].Charisma=15;
            save.Actors[4].Charisma=16;
            save.Actors[5].Creature[0x275]=0;
            Func<string,string> review=key=>new IwdProgress(save,index).Review(key,1,en);
            Check(review(Llew).Contains("HIDEBEE not found") && review(Llew).Contains("Material and stage  Not met"),
                "gold does not replace the shell");
            Equip(save,"HIDEBEE");
            string quote=review("LLEW_TIMER");
            Check(quote.Contains("Material and stage  Met") && Row(quote,"#1 ","S0/R0","S9/R30","10000","short 1000") &&
                Row(quote,"#4 ","CHA 15","S1/R7","S10/R35","9000","enough") &&
                Row(quote,"#5 ","CHA 16","S2/R14","S11/R40","5000","enough"),"price for the same speaker and exact funds");
            Check(Row(quote,"#6 ","Unknown") && !Row(quote,"#6 ","S11/R40"),"unknown gender is not female");
            save.Actors[4].Charisma=0;
            Check(Row(review(Llew),"#5 ","Unknown") && !Row(review(Llew),"#5 ","9000"),"invalid base charisma");
            Check(new IwdProgress(save,index).Review(Llew,1,zh).Contains("還差 1000"),"Chinese shortfall");
            v.Set(Nym,0);
            save.Gold=28000;
            Check(review(Nym).Contains("Material and stage  Not met"),"a shell is not the base shield");
            Equip(save,"BEETSHLD");
            string bargain=review(Nym);
            Check(bargain.Contains("Material and stage  Met") && bargain.Contains("S11/R42") &&
                bargain.Contains("prior conversation") && Row(bargain,"S12/R46","30000","short 2000") &&
                Row(bargain,"S12/R48 → S14/R52","33000","short 5000","NYMDAGG") &&
                Row(bargain,"S12/R48 → S14/R54 → S16/R58","28000","enough"),"Nym requires a revisit and consecutive replies");
            save.Gold=33000;
            Check(Row(review(Nym),"S12/R48 → S14/R52","33000","enough"),"dagger offer boundary");
            Equip(save,"NYMDAGG");
            v.Set(Llew,2);
            v.Set(Nym,1);
            v.Set("NYM_TIMER",1);
            Check(review(Llew).Contains("NYM_SHIELD=1") && review(Llew).Contains("takes the base shield") &&
                review(Llew).Contains("Draft only"),"do not seek a second base shield after handing it over");
            string pickup=review("NYM_TIMER");
            Check(pickup.Contains("S19/R67") && pickup.Contains("NYMDAGG held") && pickup.Contains("NYMSHLD not found") &&
                !pickup.Contains("collection is recorded") && !pickup.Contains("S12/R46"),"dagger is not a receipt for the shield");
            v.Set("SPRITE_IS_DEADNYM",1);
            Check(review(Nym).Contains("death count") && !review(Nym).Contains("Return to Nym"),"death count cautions even after deadline");
            v.Remove("NYM_TIMER");
            Check(review(Nym).Contains("death count") && !review(Nym).Contains("Ask Nym"),
                "an unavailable NPC cannot be the only suggestion for an unknown deadline");
            v.Set(Nym,2);
            Check(!review(Nym).Contains("collection is recorded") && review(Nym).Contains("Draft stage 2"),
                "draft stage 2 does not establish receipt");
            string confirmed=new IwdProgress(SaveData.Parse(save.Bytes),index).Review(Nym,2,en);
            Check(confirmed.Contains("collection is recorded") && confirmed.Contains("NYMSHLD not found") &&
                !confirmed.Contains("S19/R67"),"collection is distinct from current inventory");
            v.Set(Llew,0);
            v.Set(Nym,0);
            var changed=WorldReferences.Load(args[2],"en_US");
            Check(changed.DialogueState("DDIRTYLL.DLG",9).Length>0 && changed.DialogueState("DNYM.DLG",12).Length>0,
                "both altered dialogues remain readable");
            foreach(string key in new[]{Llew,Nym})
            {
                var text=new IwdProgress(save,changed).Review(key,1,en);
                Check(text.Contains("Unknown. The local dialogue") && !text.Contains("S9/R30") && !text.Contains("S12/R46"),
                    key+" altered material gate or negotiation target");
            }
            return failures==0 ? 0 : 1;
        }
    }
}
