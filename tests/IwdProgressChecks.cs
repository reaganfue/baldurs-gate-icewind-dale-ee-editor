using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace ThreeRealms
{
    // UI checks on an isolated GAM or cloud copy. All test changes live in memory.
    internal static class IwdProgressChecks
    {
        static int failures;
        static void Check(bool ok,string message)
        {
            Console.WriteLine((ok ? "PASS " : "FAIL ")+message);
            if(!ok) failures++;
        }

        static T Get<T>(Control parent,string name) where T:Control
        {
            return parent.Controls.Find(name,true).OfType<T>().Single();
        }

        static void Open(Control owner,string button,Action<Form> inspect)
        {
            Exception error=null;
            bool seen=false;
            using(var timer=new Timer {Interval=45})
            {
                timer.Tick+=delegate {
                    var form=Application.OpenForms.Cast<Form>().LastOrDefault(f=>f.Modal && f.Visible);
                    if(form==null || form==owner) return;
                    timer.Stop();
                    try { seen=true; inspect(form); }
                    catch(Exception ex) { error=ex; }
                    finally { form.DialogResult=DialogResult.Cancel; }
                };
                timer.Start();
                Get<Button>(owner,button).PerformClick();
            }
            if(error!=null) throw new InvalidOperationException(button,error);
            if(!seen) throw new InvalidOperationException("Not opened: "+button);
        }

        static void Route(WorldStateView world,string key,int stage,string zh,params string[] expected)
        {
            Get<TextBox>(world,"StorySearch").Text=key;
            Open(world,"StoryFlow",form=>{
                var map=(QuestFlowDialog)form;
                Get<TextBox>(map,"FlowSearch").Text=key;
                for(int n=0;n<30 && (map.Selection.Key!=key || map.Selection.Value!=stage);n++)
                    Get<Button>(map,"FlowNextHit").PerformClick();
                if(map.Selection.Key!=key || map.Selection.Value!=stage) throw new InvalidOperationException("Wrong step "+key);
                Get<ComboBox>(map,"UiLanguage").SelectedIndex=0;
                Open(map,"FlowGuide",guide=>{
                    var detail=Get<TextBox>(guide,"GuideDetail");
                    Check(detail.ReadOnly && detail.Text.Contains(zh),key+" guide zh-Hant "+zh);
                    Get<ComboBox>(guide,"UiLanguage").SelectedIndex=1;
                    Check(expected.All(s=>detail.Text.Contains(s)),key+" guide en "+String.Join(" / ",expected));
                });
                Open(map,"FlowDiagnosis",report=>{
                    var panel=report.Controls.Find("DiagnosisCheckpoint",true).OfType<TextBox>().SingleOrDefault();
                    Check(panel!=null && panel.Visible && panel.ReadOnly && expected.All(s=>panel.Text.Contains(s)),
                        key+" diagnosis "+String.Join(" / ",expected));
                    if(panel!=null) Console.WriteLine(panel.Text);
                });
            });
        }

        static void Pelts(WorldStateView world)
        {
            Get<TextBox>(world,"StorySearch").Text="CDPelts";
            Open(world,"StoryFlow",form=>{
                var map=(QuestFlowDialog)form;
                Get<TextBox>(map,"FlowSearch").Text="CDPelts";
                foreach(int reply in new[]{5,6})
                {
                    for(int n=0;n<4 && map.Selection.Reply!=reply;n++)
                        Get<Button>(map,"FlowNextHit").PerformClick();
                    Check(map.Selection.Reply==reply && map.Selection.Source=="DORRICK.DLG","selected pelt R"+reply);
                    foreach(int language in new[]{0,1})
                    {
                        Get<ComboBox>(map,"UiLanguage").SelectedIndex=language;
                        Open(map,"FlowGuide",guide=>{
                            var places=Get<ComboBox>(guide,"GuidePlaces");
                            Check(places.Items.Count==1 && places.Text.Contains(reply.ToString()),
                                "guide keeps selected R"+reply+" language "+language);
                        });
                        Open(map,"FlowDiagnosis",report=>{
                            var locations=Get<ComboBox>(report,"DiagnosisLocations");
                            var current=locations.SelectedItem as BranchEvidence;
                            Check(locations.Items.Count==1 && current!=null && current.Exact &&
                                current.Route.Transition==reply,"diagnosis keeps selected R"+reply+" language "+language);
                        });
                    }
                }
            });
        }

        // Replace item IDs in existing occupied slots. A second copy of one skull is not its counterpart.
        static void Equip(SaveData save,params string[] codes)
        {
            int n=0;
            foreach(var actor in save.Actors)
            {
                var data=actor.Creature;
                int first=BitConverter.ToInt32(data,0x2bc);
                foreach(var item in new Inventory(data).Entries.Where(i=>i.Slots.Count>0))
                {
                    int at=first+20*item.Index;
                    Array.Clear(data,at,8);
                    Encoding.ASCII.GetBytes(n<codes.Length ? codes[n] : "CONTROL").CopyTo(data,at);
                    n++;
                }
            }
            if(n<codes.Length) throw new InvalidDataException("Use a fixture with at least two occupied slots.");
        }

        [STAThread]
        static int Main(string[] args)
        {
            var slot=new SaveSession(args[1]);
            var save=slot.Game;
            var v=save.Globals;
            bool returned=args.Length==3 && args[2]=="--returned";
            if(!returned) CheckContext(args[0],args[1],args.Length==3 ? args[2] : null);
            var settings=new Preferences();
            using(var host=new Form {ShowInTaskbar=false,Width=1150,Height=770})
            using(var world=new WorldStateView(settings) {Dock=DockStyle.Fill})
            {
                host.Controls.Add(world);
                host.Show();
                world.SetContext(GameProfile.All.Single(g=>g.Id=="IWDEE"),slot,ResourceCatalog.Open(args[0],"en_US"));
                var scan=Get<Button>(world,"ScanGlobals");
                scan.PerformClick();
                var limit=DateTime.UtcNow.AddSeconds(40);
                while(!scan.Enabled && DateTime.UtcNow<limit) { Application.DoEvents(); System.Threading.Thread.Sleep(20); }
                if(!scan.Enabled) throw new TimeoutException("Installation index");
                Get<TabControl>(world,"WorldPages").SelectedIndex=1;
                if(returned)
                {
                    Route(world,"HAILEE_JOKE",4,"已揭穿","Prank exposed","HAILEE_JOKE=4");
                    Route(world,"SPAWN_GEDDIAN",1,"道別","SPAWN_GEDDIAN=1","Check the farewell");
                    Route(world,"AR9717_visited",1,"魔嘴完成旗標","MAGICMOUTH_DONE=1","AR9717.ARE","MASTER_QUEST=7");
                    Open(world,"StorySources",reference=>Open(reference,"DiagnoseReference",report=>{
                        var detail=Get<TextBox>(report,"DiagnosisCheckpoint").Text;
                        Check(detail.Contains("MAGICMOUTH_DONE=1") && !detail.Contains("Check the bodies"),
                            "saved area marker also appears from references");
                    }));
                    Check(!slot.ContentChanged(),"Isolated returned slot unchanged");
                    return failures==0 ? 0 : 1;
                }
                v.Set("Caravan_Quest",2);
                Pelts(world);
                v.Set("Llew_Shield",1);
                v.Set("Llew_Timer",2000000000);
                Route(world,"Llew_Shield",1,"存檔遊戲時間（刻度）","LLEW_TIMER (ticks) = 2000000000","DDIRTYLL.DLG");
                v.Set("Llew_Shield",0);
                Equip(save,"HIDEBEE");
                save.Gold=9000;
                Route(world,"Llew_Shield",1,"還差 1000","HIDEBEE held","S9/R30","short 1000");
                v.Set("Nym_Shield",0);
                Equip(save,"BEETSHLD");
                Route(world,"Nym_Shield",1,"曾與尼姆交談","BEETSHLD held","S14/R54","S16/R58");
                v.Set("Talk_Hailee",1);
                v.Set("HAILEE_JOKE",2);
                Route(world,"HAILEE_JOKE",2,"泰柏","S8/R19 Met","DHAILEE.DLG");
                if(v.Find("Join_Posse")!=null) v.Remove("Join_Posse");
                Route(world,"Caravan_Quest",2,"重談","S33/R64 Met","S39/R72 Unknown");
                v.Set("Join_Posse",2);
                Route(world,"Caravan_Quest",2,"重談","S33/R64 Met","S39/R72 Not met");
                v.Set("Join_Posse",3);
                v.Set("Caravan_Quest",3);
                Route(world,"Caravan_Quest",3,"重談","S33/R65 Met","S39/R73 Met");
                v.Set("HJOLLDER_QUEST",10);
                v.Set("FOUND_SEER",1);
                v.Set("Passed_Test",1);
                Equip(save,"MIRROR2");
                Route(world,"HJOLLDER_QUEST",10,"考驗","MIRROR2","S31/R59 Met","S31/R60 Not met","AR9200");
                v.Set("Passed_Test",0);
                Equip(save,"MIRROR","WYLFINS");
                Route(world,"HJOLLDER_QUEST",10,"勳章","S31/R59 Not met","S31/R60 Met");
                v.Set("FOUND_SEER",0);
                Route(world,"HJOLLDER_QUEST",10,"先知","S31/R59 Not met","S31/R60 Not met");
                v.Set("AR9717_visited",1);
                v.Set("MASTER_QUEST",4);
                Equip(save,"SKULL1","SKULL1");
                Route(world,"AR9717_visited",1,"頭骨","S4/R9 Not met","SKULL2","AR9717");
                Open(world,"StorySources",reference=>Open(reference,"DiagnoseReference",report=>{
                    Check(report.Controls.Find("DiagnosisCheckpoint",true).OfType<TextBox>().Any(t=>
                        t.Text.Contains("S4/R9 Not met") && t.Text.Contains("SKULL2")),"Same evidence through reference diagnosis");
                }));
                Equip(save,"SKULL1","SKULL2");
                Route(world,"AR9717_visited",1,"頭骨","S4/R9 Met","SKULL1","SKULL2");
                foreach(var actor in save.Actors) actor.Creature[0x33]=255;
                Route(world,"AR9717_visited",1,"頭骨","S4/R9 Unknown");
                Check(!slot.ContentChanged(),"Isolated slot unchanged");
            }
            return failures==0 ? 0 : 1;
        }

        static void CheckContext(string installation,string file,string modified)
        {
            var index=WorldReferences.Load(installation,"en_US");
            var data=Slot.ReadGam(file);
            int start=BitConverter.ToInt32(data,0x20), count=BitConverter.ToInt32(data,0x24);
            Encoding.ASCII.GetBytes("AR9717\0\0").CopyTo(data,0x40);
            for(int i=0;i<count;i++) Encoding.ASCII.GetBytes("AR9711\0\0").CopyTo(data,start+0x160*i+0x18);
            var save=SaveData.Parse(data);
            var ui=new UiLanguage("en");
            save.Globals.Set("MASTER_QUEST",4);
            var progress=new IwdProgress(save,index);
            var text=progress.Review("AR9717_visited",1,ui);
            Check(text.Contains("Saved party areas  AR9711") && text.Contains("Travel to AR9717"),
                "Use party area instead of the world header");
            save.Globals.Set("MASTER_QUEST",7);
            text=progress.Review("AR9717_visited",1,ui);
            Check(text.Contains("MASTER_QUEST=7") && !text.Contains("Travel to") && !text.Contains("Check the bodies"),
                "Do not direct a returned party back to the skull puzzle");
            save.Globals.Set("HJOLLDER_QUEST",11);
            text=progress.Review("HJOLLDER_QUEST",10,ui);
            Check(text.Contains("HJOLLDER_QUEST=11") && !text.Contains("First check FOUND_SEER"),
                "Do not send a later party back for the insignia");
            var missing=new IwdProgress(save,new WorldReferences());
            save.Globals.Set("MASTER_QUEST",4);
            Check(missing.Review("AR9717_visited",1,ui).Contains("Unknown") &&
                !missing.Review("AR9717_visited",1,ui).Contains("S4/R9 Met"),"Unverified dialogue stays unknown");
            save.Globals.Set("Caravan_Quest",4);
            Check(missing.Review("Caravan_Quest",4,ui).Contains("The local dialogue does not confirm"),"Missing hand-in cannot establish stage 4");
            if(modified==null) return;
            var changed=WorldReferences.Load(modified,"en_US");
            Check(!changed.Incomplete && changed.DialogueState("DMOUTH.DLG",4).Single().StateHint.Contains("Skull2") &&
                changed.DialogueState("DANGAAR.DLG",31).Any(r=>r.Transition==60) &&
                changed.DialogueState("DHROTH.DLG",34).Single().Actions.Any(a=>a.Instruction.Value==5),
                "Overrides preserve original triggers but change actions");
            var alternate=new IwdProgress(save,changed);
            save.Globals.Set("HJOLLDER_QUEST",10);
            foreach(string key in new[]{"AR9717_visited","HJOLLDER_QUEST","Caravan_Quest"})
                Check(alternate.Review(key,save.Globals.Find(key)==null ? 1 : save.Globals.Find(key).Value,ui)
                    .Contains("The local dialogue does not confirm"),"Changed action "+key);
        }
    }
}
