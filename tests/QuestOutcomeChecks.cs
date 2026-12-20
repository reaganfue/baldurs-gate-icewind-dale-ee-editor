using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal static class QuestOutcomeChecks
    {
        const string Coast="BGEE", Amn="BG2EE", Dale="IWDEE";
        static readonly Dictionary<string,WorldReferences> indexes=new Dictionary<string,WorldReferences>();
        static readonly Dictionary<string,QuestFlow[]> books=new Dictionary<string,QuestFlow[]>();
        static byte[] sample;
        static int failures;
        static void Check(bool ok,string message) { if(!ok) throw new InvalidOperationException(message); }
        static void Case(string name,Action run)
        {
            try {run();Console.WriteLine("PASS "+name);}
            catch(Exception e) {failures++;Console.WriteLine("FAIL "+name+" "+e.Message);}
        }
        static bool Same(string a,string b) {return String.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
        static QuestFlow Flow(string game,string opening,QuestBook book=QuestBook.Main)
        {
            return books[game].Single(f=>f.Book==book && Same(f.Steps[0].Key,opening));
        }
        // Independent GAM integer records. A missing record must remain distinct from zero.
        static GlobalVariables Rows(params string[] inputs)
        {
            var raw=new byte[84*inputs.Length];
            for(int i=0;i<inputs.Length;i++)
            {
                var kv=inputs[i].Split('=');
                Encoding.ASCII.GetBytes(kv[0]).CopyTo(raw,84*i);
                BitConverter.GetBytes(Int32.Parse(kv[1])).CopyTo(raw,84*i+40);
            }
            return new GlobalVariables(raw,0,inputs.Length);
        }
        static QuestFact Read(string game,QuestFlow flow,string target,params string[] inputs)
        {
            int i=target=="task" ? 0 : Array.FindIndex(flow.Steps,s=>Same(s.Key+"="+s.Value,target));
            Check(i>=0,"fixture "+target);
            var progress=new QuestProgress(game,Rows(inputs),null,indexes[game]);
            return progress.Read(flow,i,target=="task" ? 2 : 0);
        }
        static void Expect(QuestFact f,QuestResult result,string label)
        {
            Check(f.Result==result && (result==QuestResult.Unknown ? !f.Triggered.HasValue : f.Triggered==true),
                label+" expected "+result+" got "+f.Result+"/"+f.Triggered);
        }
        static void At(string game,string opening,string target,QuestResult result,QuestBook book=QuestBook.Main)
        {
            Expect(Read(game,Flow(game,opening,book),target,target),result,target);
        }
        static T Get<T>(Control d,string name) where T:Control
        {
            var c=d.Controls.Find(name,true).OfType<T>().SingleOrDefault();
            Check(c!=null,"missing "+name);return c;
        }
        static QuestFlowDialog View(string game,SaveData data,string key,bool english=false)
        {
            var roster=NpcHistory.PeopleByEvent(StoryCatalog.Npcs(game,data,null,null).ToArray(),NpcPortrait.For(game));
            var d=new QuestFlowDialog(SystemFonts.MessageBoxFont,game,books[game],StoryCatalog.Story(game).ToArray(),
                key,"isolated",null,data.Globals,null,true,indexes[game],roster,null,null,new UiLanguage(english ? "en" : null));
            d.SetEvidence(data,indexes[game]);
            d.ShowInTaskbar=false;d.Show();Application.DoEvents();return d;
        }
        static void BaseGames()
        {
            Case("ImportDirectory",delegate {
                using(var d=View(Amn,SaveData.Parse(sample),null))
                {
                    var mode=Get<ComboBox>(d,"FlowMode");
                    int n=mode.FindStringExact("跨代繼承");
                    Check(n>=0,"no import category");
                    mode.SelectedIndex=n;
                    var expected=Enumerable.Range(1,11).Select(i=>"BD_SOD_IMPORT_"+i.ToString("00"))
                        .Concat(new[]{"BG1PANTALOONS","BD_HAVE_SOD"}).OrderBy(x=>x);
                    var list=Get<ListBox>(d,"FlowList");
                    Check(list.Items.Cast<QuestFlow>().Select(f=>f.Steps[0].Key).OrderBy(x=>x).SequenceEqual(expected),"wrong imports");
                    Get<ComboBox>(d,"UiLanguage").SelectedIndex=1;
                    Check(mode.Text=="Cross-game imports" && list.Items.Count==13,"English imports");
                    Get<ComboBox>(d,"FlowBook").SelectedIndex=2;
                    Check(list.Items.Count==0,"Throne has imports");
                    Get<Button>(d,"FlowReset").PerformClick();
                    Check(list.Items.Count==179,"reset lost maps");
                }
            });
            Case("CoastStory",delegate {
                At(Coast,"FLOODED","FLOODED=3",QuestResult.Completed);
                At(Coast,"FLOODED","FLOODED=2",QuestResult.Active);
                At(Coast,"FLOODED","FLOODED=1",QuestResult.Unknown);
                At(Coast,"NOBLEDOPPLE","ENDOFBG1=2",QuestResult.Completed);
                At(Coast,"NOBLEDOPPLE","SAREVOKBEHAVIOR=3",QuestResult.Unknown);
                At(Coast,"HELPELTAN","HELPELTAN=2",QuestResult.Unknown);
            });
            Case("AmnStory",delegate {
                At(Amn,"SHADOWWORK","WORKINGFORARAN=1",QuestResult.Active);
                At(Amn,"SHADOWWORK","BODHIJOB=5",QuestResult.Completed);
                At(Amn,"PLAYER1PRIDE","PLAYER1PRIDE=2",QuestResult.Completed);
                At(Amn,"PLAYER1FEAR","PLAYER1FEAR=1",QuestResult.Unknown);
                var f=Read(Amn,Flow(Amn,"SHADOWWORK"),"WORKINGFORARAN=1","WORKINGFORARAN=1","WORKINGFORBODHI=1");
                Check(f.Triggered==null && f.En.Contains("conflict"),"two patrons");
            });
            Case("CompanionCases",delegate {
                At(Coast,"DORNPLOT","DORNPLOT=4",QuestResult.Active);
                At(Coast,"DORNPLOT","DORNPLOT=5",QuestResult.Completed);
                At(Amn,"JAHEIRACURSED","JAHEIRACURSED=10",QuestResult.Completed);
                At(Amn,"ANOMENGOESTRIAL","ANOMENGOESTRIAL=2",QuestResult.Active);
                At(Amn,"ANOMENGOESTRIAL","ANOMENISKNIGHT=1",QuestResult.Completed);
                At(Amn,"ANOMENGOESTRIAL","ANOMENISNOTKNIGHT=1",QuestResult.Failed);
                var trial=Flow(Amn,"ANOMENGOESTRIAL");
                foreach(var key in new[]{"ANOMENISKNIGHT=1","ANOMENISNOTKNIGHT=1","task"})
                    Expect(Read(Amn,trial,key,"ANOMENISKNIGHT=1","ANOMENISNOTKNIGHT=1"),QuestResult.Unknown,key);
            });
            Case("QuestResolution",delegate {
                Expect(Read(Coast,Flow(Coast,"DORNPLOT"),"task","DORNPLOT=5"),QuestResult.Completed,"Dorn");
                Expect(Read(Amn,Flow(Amn,"ANOMENGOESTRIAL"),"task","ANOMENGOESTRIAL=2","ANOMENISKNIGHT=1"),QuestResult.Completed,"trial");
                Expect(Read(Amn,Flow(Amn,"JAHEIRACURSED"),"task","JAHEIRACURSED=4"),QuestResult.Active,"curse");
            });
            Case("RomanceCases",delegate {
                At(Coast,"RASAAD_ROMANCE","RASAAD_ROMANCE=4",QuestResult.Completed);
                At(Coast,"NEERA_ROMANCE","NEERA_ROMANCE=-1",QuestResult.Missed);
                At(Amn,"AERIEMATCH","AERIEROMANCEACTIVE=2",QuestResult.Active);
                At(Amn,"NEERAROMANCEACTIVE","NEERAROMANCEACTIVE=3",QuestResult.Missed);
                At(Amn,"NEERA_ROMANCE","NEERA_ROMANCE=3",QuestResult.Unknown);
                var f=Read(Amn,Flow(Amn,"AERIEMATCH"),"AERIEROMANCEACTIVE=1","AERIEMATCH=1");
                Check(f.Triggered==null,"qualification became romance");
            });
            Case("EvidenceGuard",delegate {
                var f=Flow(Coast,"DORNPLOT");
                var fake=new QuestFlow("test","test",new QuestStep(0,"","","DORNPLOT",5,"DORN.BCS",""));
                Check(new QuestProgress(Coast,Rows("DORNPLOT=5"),null,null).Read(f,9,0).Triggered==null,"missing index");
                Expect(Read(Coast,f,"DORNPLOT=5"),QuestResult.Unknown,"missing");
                Expect(Read(Coast,f,"DORNPLOT=5","DORNPLOT=5","dornplot=5"),QuestResult.Unknown,"duplicate");
                Expect(Read(Coast,fake,"DORNPLOT=5","DORNPLOT=5"),QuestResult.Unknown,"source");
                var absent=Read(Coast,f,"DORNPLOT=4","DORNPLOT=5");
                Check(absent.Triggered==null,"history extrapolated");
                Check(Read(Coast,f,"DORNPLOT=5","DORNPLOT=5").En.Contains("DORNJ.DLG"),"missing provenance");
            });
        }
        static void SourceCases()
        {
            Case("PrideStillOpen",delegate {
                var f=Read(Amn,Flow(Amn,"PLAYER1PRIDE"),"task","PLAYER1PRIDE=2");
                Check(f.Result==QuestResult.Active && f.En.Contains("dragon"),"summoning a dragon completed the trial");
            });
            Case("CrossedJobs",delegate {
                foreach(string target in new[]{"WORKINGFORARAN=1","BODHIJOB=5"})
                    Expect(Read(Amn,Flow(Amn,"SHADOWWORK"),target,"WORKINGFORARAN=1","BODHIJOB=5"),QuestResult.Unknown,target);
            });
            Case("NoPalaceIndex",delegate {
                var f=Flow(Coast,"NOBLEDOPPLE");
                Check(new QuestProgress(Coast,Rows("SAREVOKBEHAVIOR=4"),null,null).Read(f,1,0).Triggered==null,"unverified palace");
            });
            Case("UnboundWrite",delegate {
                string root=Path.Combine(Path.GetTempPath(),"Outcome-"+Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Path.Combine(root,"override"));
                using(var w=new BinaryWriter(File.Create(Path.Combine(root,"chitin.key"))))
                {
                    w.Write(Encoding.ASCII.GetBytes("KEY V1  "));
                    foreach(int n in new[]{0,0,24,24}) w.Write(n);
                }
                using(var w=new BinaryWriter(File.Create(Path.Combine(root,"override","DORNJ.DLG"))))
                {
                    var action=Encoding.ASCII.GetBytes("SetGlobal(\"DORNPLOT\",\"GLOBAL\",5)");
                    w.Write(Encoding.ASCII.GetBytes("DLG V1.0"));
                    foreach(int n in new[]{0,52,0,52,52,0,52,0,52,1,0,60,action.Length}) w.Write(n);
                    w.Write(action);
                }
                File.WriteAllText(Path.Combine(root,"engine.lua"),"engine_mode = 0");
                var ix=WorldReferences.Load(root,"en_US");
                Check(!ix.Incomplete && ix.Details("DORNPLOT").Any(x=>x.Value==5),"invalid test archive");
                var progress=new QuestProgress(Coast,Rows("DORNPLOT=5"),null,ix);
                Check(progress.Read(Flow(Coast,"DORNPLOT"),9,0).Triggered==null,"orphaned dialogue action accepted");
            });
        }

        static void Expansions()
        {
            const QuestBook expansion=QuestBook.Expansion,trials=QuestBook.Trials;
            Case("SiegeCases",delegate {
                foreach(int n in new[]{1,2,3}) At(Coast,"BD_CAELAR_FATE","BD_CAELAR_FATE="+n,QuestResult.Completed,expansion);
                var fate=Read(Coast,Flow(Coast,"BD_CAELAR_FATE",expansion),"task","BD_CAELAR_FATE=2");
                Check(fate.Result==QuestResult.Completed && fate.En.Contains("decision") && fate.En.Contains("battle"),"decision versus ending");
                At(Coast,"BD_SDD350_DISCOVERED_CABAL","BD_SDD350_DISCOVERED_CABAL=1",QuestResult.Active,expansion);
                At(Coast,"BD_NEERA_PLOT","BD_NEERA_PLOT=13",QuestResult.Completed,expansion);
                At(Coast,"BD_NEERA_PLOT","BD_NEERA_PLOT=15",QuestResult.Unknown,expansion);
            });
            Case("SiegeRomances",delegate {
                At(Coast,"BD_CORWIN_ROMANCEACTIVE","BD_CORWIN_ROMANCEACTIVE=2",QuestResult.Active,expansion);
                At(Coast,"BD_DORN_ROMANCEACTIVE","BD_DORN_ROMANCEACTIVE=3",QuestResult.Missed,expansion);
                At(Coast,"BD_GLINT_ROMANCECHECK","BD_GLINT_ROMANCECHECK=1",QuestResult.Unknown,expansion);
                At(Coast,"BD_SAFANA_ROMANCECHECK","BD_SAFANA_ROMANCEACTIVE=3",QuestResult.Unknown,expansion);
            });
            Case("ThroneCases",delegate {
                int[] finish={12,3,3,6,4};
                for(int i=0;i<5;i++)
                {
                    string opening=i==0 ? "BEGINCHALLENGE1" : "BEGINCHALLENGE2";
                    string key="BEGINCHALLENGE"+(i+1)+"=";
                    At(Amn,opening,key+"1",QuestResult.Active,expansion);
                    At(Amn,opening,key+finish[i],QuestResult.Completed,expansion);
                }
                At(Amn,"BEGINCHALLENGE1","GAVEPOCKETPLANE=1",QuestResult.Unknown,expansion);
            });
            Case("FiveTrials",delegate {
                var flow=Flow(Amn,"BEGINCHALLENGE2",expansion);
                var results=new[]{"BEGINCHALLENGE1=12","BEGINCHALLENGE2=3","BEGINCHALLENGE3=3","BEGINCHALLENGE4=6",
                    "BEGINCHALLENGE5=4","CHALLENGESDONE=1"};
                Expect(Read(Amn,flow,"task",results),QuestResult.Completed,"all five");
                Expect(Read(Amn,flow,"CHALLENGESDONE=1",results.Skip(1).ToArray()),QuestResult.Unknown,"missing first");
                results[3]="BEGINCHALLENGE4=4";
                Expect(Read(Amn,flow,"task",results),QuestResult.Unknown,"contradiction");
                Check(Read(Amn,flow,"CHALLENGESDONE=1",results).En.Contains("BEGINCHALLENGE4"),"missing reason");
            });
            Case("SummonNotRecruit",delegate {
                At(Amn,"KELDORNSUMMONED","KELDORNSUMMONED=1",QuestResult.Active,expansion);
                var summon=Flow(Amn,"KELDORNSUMMONED",expansion);
                var p=new QuestProgress(Amn,Rows("KELDORNSUMMONED=2"),null,indexes[Amn]);
                Check(p.Read(summon,3,0).Triggered==null && p.Read(summon,4,0).Triggered==null,"reunion guessed");
                Check(new QuestProgress(Amn,Rows("KELDORNSUMMONED=1"),null,indexes[Amn]).Read(summon,2,0).Triggered==null,"read became request");
                At(Amn,"RASAADROMANCEACTIVE","RASAADROMANCEACTIVE=2",QuestResult.Unknown,expansion);
            });
            Case("WinterCases",delegate {
                var f=Flow(Dale,"HJOLLDER_QUEST",expansion);
                foreach(int n in new[]{2,7,10,11,12,13}) At(Dale,"HJOLLDER_QUEST","HJOLLDER_QUEST="+n,QuestResult.Active,expansion);
                Expect(Read(Dale,f,"HJOLLDER_QUEST=11","LOOKED_MIRROR=1","HJOLLDER_QUEST=10"),QuestResult.Unknown,"mirror");
                Expect(Read(Dale,f,"task","GEM_ACTIVE=1","HJOLLDER_QUEST=13"),QuestResult.Active,"gem fight");
                Expect(Read(Dale,f,"task","HOW_COMPLETED=1","GEM_ACTIVE=1","HJOLLDER_QUEST=13"),QuestResult.Completed,"finale");
                At(Dale,"HJOLLDER_QUEST","HOW_COMPLETED=1",QuestResult.Completed,expansion);
            });
            Case("CastleCases",delegate {
                var start=books[Dale].Single(f=>f.Steps[0].Source=="DHOBART.DLG" && Same(f.Steps[0].Key,"MASTER_QUEST"));
                var end=books[Dale].Single(f=>f.Steps[0].Source=="DLURE.DLG" && Same(f.Steps[0].Key,"MASTER_QUEST"));
                Expect(Read(Dale,start,"MASTER_QUEST=1","MASTER_QUEST=1"),QuestResult.Active,"invitation");
                Expect(Read(Dale,end,"task","MASTER_QUEST=6","SPRITE_IS_DEADLUREMASTER=1"),QuestResult.Active,"return pending");
                Expect(Read(Dale,end,"task","MASTER_QUEST=7"),QuestResult.Completed,"returned");
                Expect(Read(Dale,end,"MASTER_QUEST=7","AR9717_visited=1"),QuestResult.Unknown,"visited only");
                Check(end.Book==trials && Read(Dale,start,"MASTER_QUEST=2","MASTER_QUEST=7").Triggered==null,"wrong map");
            });
        }

        // A small, self-contained KEY/BIFF containing a real script block and no game assets.
        static WorldReferences TrialArchive(bool overlay,bool dorn=false,bool gate=false)
        {
            string root=Path.Combine(Path.GetTempPath(),"Trial-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(root,"data"));
            byte[] path=Encoding.ASCII.GetBytes("data\\test.bif\0");
            using(var w=new BinaryWriter(File.Create(Path.Combine(root,"chitin.key"))))
            {
                w.Write(Encoding.ASCII.GetBytes("KEY V1  "));
                foreach(int n in new[]{1,1,24,36,0,50}) w.Write(n);
                w.Write((ushort)path.Length); w.Write((ushort)1);
                w.Write(Encoding.ASCII.GetBytes(dorn ? "DORN\0\0\0\0" : "AR4500\0\0"));w.Write((ushort)1007);w.Write(0);w.Write(path);
            }
            const string obj="0 0 0 0 0 0 0 0 0 0 0 0 \"\"OB\n";
            byte[] script=Encoding.ASCII.GetBytes("SC\nCR\nCO\nCO\nRS\nRE\n100AC\n30OB\n"+obj+"OB\n"+obj+"OB\n"+obj+
                "1 0 0 0 0\"GLOBALCHALLENGESDONE\" \"\" AC\nRE\nRS\nCR\nSC\n");
            if(dorn) script=Encoding.ASCII.GetBytes(Encoding.ASCII.GetString(script).Replace("1 0 0 0 0\"GLOBALCHALLENGESDONE","4 0 0 0 0\"GLOBALDORNPLOT"));
            using(var w=new BinaryWriter(File.Create(Path.Combine(root,"data","test.bif"))))
            {
                w.Write(Encoding.ASCII.GetBytes("BIFFV1  "));
                foreach(int n in new[]{1,0,20,0,36,script.Length}) w.Write(n);
                w.Write((ushort)1007); w.Write((ushort)0);w.Write(script);
            }
            if(gate)
            {
                string folder=Directory.CreateDirectory(Path.Combine(root,"override")).FullName;
                string trigger="TR\n16437 4 0 0 0 \"GLOBALFLOODED\" \"\" OB\n"+obj+"TR\n";
                File.WriteAllBytes(Path.Combine(folder,"AR1807.BCS"),Encoding.ASCII.GetBytes(
                    Encoding.ASCII.GetString(script).Replace("CO\nCO","CO\n"+trigger+"CO").Replace("CHALLENGESDONE","OTHER")));
            }
            if(overlay) File.WriteAllBytes(Path.Combine(Directory.CreateDirectory(Path.Combine(root,"override")).FullName,"AR4500.BCS"),script);
            File.WriteAllText(Path.Combine(root,"engine.lua"),"engine_mode = "+(gate || dorn ? 0 : 1));
            var ix=WorldReferences.Load(root,"en_US");
            Check(!ix.Incomplete && BranchEvidence.ForValue(ix,dorn ? "DORNPLOT" : "CHALLENGESDONE",dorn ? 4 : 1,true).Length==1,"invalid script fixture");
            return ix;
        }

        static void ExpansionGuards()
        {
            Case("MissingTrialSource",delegate {
                var flow=Flow(Amn,"BEGINCHALLENGE2",QuestBook.Expansion);
                var rows=Rows("BEGINCHALLENGE1=12","BEGINCHALLENGE2=3","BEGINCHALLENGE3=3","BEGINCHALLENGE4=6",
                    "BEGINCHALLENGE5=4","CHALLENGESDONE=1");
                foreach(bool overlay in new[]{true,false})
                {
                    var progress=new QuestProgress(Amn,rows,null,TrialArchive(overlay));
                    Check(!progress.Read(flow,0,2).Triggered.HasValue,"missing trial scripts accepted");
                }
            });
            Case("IntermediateJobs",delegate {
                var f=Flow(Amn,"SHADOWWORK");
                foreach(int i in new[]{1,2,3,4,5})
                    Expect(Read(Amn,f,"WORKINGFORARAN=1","WORKINGFORARAN=1","BODHIJOB="+i),QuestResult.Unknown,"Bodhi "+i);
                Expect(Read(Amn,f,"WORKINGFORBODHI=1","WORKINGFORBODHI=1","ARANJOB=2"),QuestResult.Unknown,"Aran 2");
            });
            Case("SkipYoshimo",delegate {
                var v=Read(Amn,Flow(Amn,"YOSHIMOSUMMONED",QuestBook.Expansion),"YOSHIMOSUMMONED=2","YOSHIMOSUMMONED=2");
                Check(v.Triggered==null && v.En.Contains("skipped") && v.Zh.Contains("跳過"),"Yoshimo reunion");
            });
            Case("HobartNotYet",delegate {
                var f=books[Dale].Single(x=>Same(x.Steps[0].Key,"MASTER_QUEST") && x.Steps[0].Value==3);
                Expect(Read(Dale,f,"MASTER_QUEST=3","MASTER_QUEST=3"),QuestResult.Unknown,"Hobart");
            });
            Case("CutsceneNotDeath",delegate {
                var s=Flow(Coast,"BD_CAELAR_FATE",QuestBook.Expansion).Steps[2];
                Check(s.Title.Contains("過場") && !s.Title.Contains("遇害"),"Caelar death inferred");
            });
            Case("DepartureCheck",delegate {
                var v=Read(Dale,Flow(Dale,"HJOLLDER_QUEST",QuestBook.Expansion),"HJOLLDER_QUEST=13","HJOLLDER_QUEST=13");
                Check(v.En.Contains("boat") && v.Zh.Contains("船"),"check actual boat location");
            });
        }

        static SaveData Variant(params string[] fields)
        {
            var game=SaveData.Parse(sample);
            foreach(string field in fields)
            {
                var pair=field.Split('=');
                game.Globals.Set(pair[0],Int32.Parse(pair[1]));
            }
            return SaveData.Parse(game.Bytes);
        }
        static string Marker(Control d,int n) {return Get<Button>(d,"FlowNode"+n).AccessibleName;}
        static string Detail(Control d) {return Get<TextBox>(d,"FlowDetail").Text;}
        static void Pick(Control d,string name,string value)
        {
            var box=Get<ComboBox>(d,"Flow"+name);
            int i=box.FindStringExact(value);
            Check(i>=0,"missing "+value);box.SelectedIndex=i;
        }
        static void WaitSync(Control d)
        {
            var end=DateTime.UtcNow.AddSeconds(12);
            while(DateTime.UtcNow<end)
            {
                Application.DoEvents();
                var state=Get<Label>(d,"FlowSync").Text;
                if(state.Contains("已同步") || state.Contains("Synced")) return;
                System.Threading.Thread.Sleep(15);
            }
            throw new TimeoutException("sync");
        }

        static void GuideCases()
        {
            Case("MapMarkers",delegate {
                var game=Variant("BD_CAELAR_FATE=2");
                game.Globals.Set("BD_CAELAR_FATE",3);
                using(var d=View(Coast,game,"BD_CAELAR_FATE"))
                {
                    Check(Marker(d,2).Contains("已完成") && Marker(d,3).Contains("互斥") && Marker(d,1).Contains("互斥"),"draft overruled outcome");
                    Check(!Marker(d,3).Contains("已完成") && Marker(d,3).Contains("2 → 3"),"hidden draft");
                    Get<Button>(d,"FlowNode3").PerformClick();
                    Check(Detail(d).Contains("互斥") && Detail(d).Contains("BD_CAELAR_FATE=2"),"missing exclusion proof");
                    Pick(d,"Outcome","互斥");
                    Check(Get<Label>(d,"FlowHits").Text.Contains("/ 2"),"wrong exclusive count");
                    Get<ComboBox>(d,"UiLanguage").SelectedIndex=1;
                    Check(Marker(d,3).Contains("Excluded") && Get<ComboBox>(d,"FlowOutcome").Text=="Excluded","translated exclusion");
                }
            });
            Case("ExclusivePaths",delegate {
                using(var d=View(Amn,Variant("WORKINGFORARAN=1"),"WORKINGFORARAN"))
                {
                    Check(Marker(d,6).Contains("WORKINGFORBODHI") && Marker(d,8).Contains("BODHIJOB"),"rival nodes");
                    for(int i=2;i<=11;i++)
                    {
                        Check(Marker(d,i).Contains("互斥")== (i>=6),"missing rival block "+i);
                        if(i>=6) Check(!Marker(d,i).Contains("未觸發"),"excluded guessed history");
                    }
                }
                using(var d=View(Amn,Variant("WORKINGFORARAN=1","BODHIJOB=4"),"WORKINGFORARAN"))
                    Check(!Marker(d,6).Contains("互斥") && Detail(d).Contains("衝突"),"contradiction chose faction");
                using(var d=View(Dale,Variant("DAMIEN_QUEST=2"),"DAMIEN_QUEST"))
                    Check(Marker(d,3).Contains("互斥") && !Marker(d,1).Contains("互斥"),"other fish route");
            });
            Case("BlockerCases",delegate {
                var data=Variant("LLEW_SHIELD=1","LLEW_TIMER=2000000000");
                using(var d=View(Dale,data,"LLEW_SHIELD"))
                {
                    Get<TextBox>(d,"FlowSearch").Text="LLEW_SHIELD";
                    Pick(d,"Outcome","卡關");
                    Check(d.Selection!=null && d.Selection.Value==2 && Detail(d).Contains("卡關原因") && Detail(d).Contains("等待期限"),"timer not explained");
                    Get<ComboBox>(d,"UiLanguage").SelectedIndex=1;
                    Check(Detail(d).Contains("Blocked") && Detail(d).Contains("Waiting"),"English blocker");
                }
                using(var d=View(Coast,Variant("DORNPLOT=5"),"DORNPLOT"))
                    Check(!Marker(d,10).Contains("卡關"),"completed blocked");
            });
            Case("NextActions",delegate {
                var data=Variant("DORNPLOT=4");data.Globals.Set("DORNPLOT",5);
                using(var d=View(Coast,data,"DORNPLOT"))
                {
                    Get<Button>(d,"FlowNode9").PerformClick();
                    Check(Marker(d,10).Contains("建議核對") && Detail(d).Contains("復仇結局"),"Dorn recommendation");
                    string heading=d.SavedHeading(Flow(Coast,"DORNPLOT"),d.Selection);
                    Check(heading.Contains("復仇結局") && heading.Contains("建議核對"),"guide lost next step");
                    Get<Button>(d,"FlowLocate").PerformClick();
                    Check(d.Selection.Value==5 && !Marker(d,10).Contains("已完成"),"recommendation asserted completion");
                    Get<ComboBox>(d,"UiLanguage").SelectedIndex=1;
                    Check(Marker(d,10).Contains("Check next") && Detail(d).Contains("Check next"),"English recommendation");
                }
            });
            Case("NoGuessOnConflict",delegate {
                using(var d=View(Amn,Variant("ANOMENISKNIGHT=1","ANOMENISNOTKNIGHT=1","ANOMENGOESTRIAL=2"),"ANOMENGOESTRIAL"))
                {
                    Get<Button>(d,"FlowNode3").PerformClick();
                    Check(Detail(d).Contains("衝突") && !Marker(d,4).Contains("互斥"),"verdict conflict");
                    Get<Button>(d,"FlowLocate").PerformClick();
                    Check(d.Selection.Key=="ANOMENISKNIGHT" && Get<Label>(d,"FlowStatus").Text.Contains("衝突"),"jumped on conflict");
                }
            });
            Case("LiveRoutes",delegate {
                var folder=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"GuideLive-"+Guid.NewGuid().ToString("N")));
                string path=Path.Combine(folder.FullName,"BALDUR.GAM");
                var first=Variant("PLAYER1PRIDE=1").Bytes;
                File.WriteAllBytes(path,first);
                var slot=new SaveSession(path);
                using(var d=View(Amn,slot.Game,"PLAYER1PRIDE"))
                {
                    d.Watch(slot,()=>true);WaitSync(d);
                    Get<Button>(d,"FlowNode2").PerformClick();
                    Check(Marker(d,3).Contains("互斥"),"initial choice absent");
                    Get<ComboBox>(d,"UiLanguage").SelectedIndex=1;
                    File.WriteAllBytes(path,Variant("PLAYER1PRIDE=2").Bytes);
                    Get<Button>(d,"FlowRefresh").PerformClick();WaitSync(d);
                    Check(Marker(d,2).Contains("Excluded") && Marker(d,3).Contains("Completed") &&
                        Detail(d).Contains("PLAYER1PRIDE=2"),"new choice stale");
                    File.WriteAllBytes(path,first);
                    Get<Button>(d,"FlowRefresh").PerformClick();WaitSync(d);
                    Check(Marker(d,3).Contains("Excluded") && !Marker(d,2).Contains("Excluded"),"rollback did not restore");
                }
                Check(File.ReadAllBytes(path).SequenceEqual(first),"read path wrote to GAM");
            });
        }

        static string coastRoot,amnRoot;
        static void VerifyAdvice(string key,int saved,int draft,WorldReferences index,Action<Form> verify)
        {
            var folder=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"Outcomes-"+Guid.NewGuid().ToString("N")));
            string path=Path.Combine(folder.FullName,"BALDUR.GAM");
            var bytes=Variant(key+"="+saved).Bytes;
            bool keep=key=="KEEPPLOT";
            string game=keep ? Amn : Coast;
            string entry=key=="BD_CAELAR_FATE" ? "StoryFlow" : "GlobalGuide";
            File.WriteAllBytes(path,bytes);
            var slot=new SaveSession(path);
            slot.Game.Globals.Set(key,draft);
            using(var host=new Form {ShowInTaskbar=false,ClientSize=new Size(1150,730)})
            using(var world=new WorldStateView(new Preferences()){Dock=DockStyle.Fill})
            using(var timer=new Timer{Interval=80})
            {
                host.Controls.Add(world);host.Show();
                world.SetContext(GameProfile.All.Single(g=>g.Id==game),slot,ResourceCatalog.Open(keep ? amnRoot : coastRoot,"en_US"));
                typeof(WorldStateView).GetField("index",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(world,index);
                var pages=Get<TabControl>(world,"WorldPages");
                pages.SelectedTab=pages.TabPages.Cast<TabPage>().Single(p=>p.Controls.Find(entry,true).Length!=0);
                if(entry=="GlobalGuide") Get<TextBox>(world,"GlobalSearch").Text=key;
                int stage=0;Exception failure=null;
                var deadline=DateTime.UtcNow.AddSeconds(30);
                timer.Tick+=delegate {
                    var active=Application.OpenForms.Cast<Form>().LastOrDefault(f=>f.Modal && f.Visible);
                    if(active==null) return;
                    try
                    {
                        Check(DateTime.UtcNow<deadline,"modal timeout");
                        if(stage==0)
                        {
                            if(!Get<Label>(active,"FlowSync").Text.Contains("已同步")) return;
                            if(entry=="GlobalGuide") Check(Get<ComboBox>(active,"FlowMode").SelectedIndex==5 && ((QuestFlowDialog)active).Selection.Key==key,"variable entry");
                            Get<TextBox>(active,"FlowSearch").Text=key;
                            if(!keep) Get<Button>(active,key=="DORNPLOT" ? "FlowNode9" : "FlowNode3").PerformClick();
                            stage++;
                            Check(Get<Button>(active,"FlowGuide").Enabled,"guide unavailable");
                            Get<Button>(active,"FlowGuide").PerformClick();
                        }
                        else if(stage==1)
                        {
                            verify(active);
                            stage++;active.Close();
                        }
                        else {stage++;timer.Stop();active.Close();}
                    }
                    catch(Exception e)
                    {
                        failure=e;timer.Stop();
                        foreach(var f in Application.OpenForms.Cast<Form>().Where(f=>f.Modal).ToArray()) f.DialogResult=DialogResult.Cancel;
                    }
                };
                Check(Get<Button>(world,entry).Enabled,entry+" disabled");
                timer.Start();Get<Button>(world,entry).PerformClick();
                if(failure!=null) throw failure;
                Check(stage==3 && File.ReadAllBytes(path).SequenceEqual(bytes) && slot.Game.Globals.Find(key).Value==draft,"read-only return stage="+stage);
            }
        }
        static void RoutingGuards()
        {
            Case("GuideExclusion",delegate {
                VerifyAdvice("BD_CAELAR_FATE",2,3,indexes[Coast],active=>{
                    var detail=Get<TextBox>(active,"GuideDetail").Text;
                    Check(detail.Contains("互斥") && detail.Contains("BD_CAELAR_FATE=2") &&
                        detail.Contains("已存　2") && detail.Contains("草稿　3"),"child lost saved evidence or draft");
                    Check(detail.Contains("不建議") && !detail.Contains("可再查的分支"),"guide proposed excluded scene");
                    Get<ComboBox>(active,"UiLanguage").SelectedIndex=1;
                    Check(Get<TextBox>(active,"GuideDetail").Text.Contains("Excluded") &&
                        Get<TextBox>(active,"GuideDetail").Text.Contains("not recommended"),"English guide");
                });
            });
            Case("OnlyWrittenChoice",delegate {
                var flow=Flow(Amn,"PLAYER1WRATH");
                var p=new QuestProgress(Amn,Rows("PLAYER1WRATH=2"),null,indexes[Amn]);
                Check(p.Read(flow,1,0).Result==QuestResult.Completed && p.Read(flow,2,0).Triggered==null,"read counted as choice");
            });
            Case("ConflictBlocksFollowup",delegate {
                using(var d=View(Amn,Variant("WORKINGFORARAN=1","WORKINGFORBODHI=1","SHADOWWORK=1"),"SHADOWWORK"))
                {
                    Get<Button>(d,"FlowNode1").PerformClick();
                    Check(Detail(d).Contains("衝突") && !Detail(d).Contains("建議核對"),"unrelated first step hid conflict");
                }
            });
            Case("NoStaleAction",delegate {
                var folder=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"Stale-"+Guid.NewGuid().ToString("N")));
                string path=Path.Combine(folder.FullName,"BALDUR.GAM");
                File.WriteAllBytes(path,Variant("DORNPLOT=4").Bytes);
                var slot=new SaveSession(path);
                using(var d=View(Coast,slot.Game,"DORNPLOT"))
                {
                    d.Watch(slot,()=>true);WaitSync(d);
                    Check(Marker(d,10).Contains("建議核對"),"missing initial recommendation");
                    File.WriteAllBytes(path,new byte[10]);
                    Get<Button>(d,"FlowRefresh").PerformClick();
                    var deadline=DateTime.UtcNow.AddSeconds(8);
                    while(!d.Stale && DateTime.UtcNow<deadline) {Application.DoEvents();System.Threading.Thread.Sleep(15);}
                    Check(d.Stale && !Marker(d,10).Contains("建議核對") && !Get<Button>(d,"FlowLocate").Enabled,"stale action active");
                    Get<ComboBox>(d,"FlowTrigger").SelectedIndex=1;
                    Check(Marker(d,9).Contains("舊快照") && Get<Label>(d,"FlowHits").Text.Contains("舊快照"),"unmarked stale match");
                    Get<ComboBox>(d,"UiLanguage").SelectedIndex=1;
                    Check(Marker(d,9).Contains("Stale") && Get<Label>(d,"FlowHits").Text.Contains("Stale"),"unmarked stale English match");
                    File.WriteAllBytes(path,Variant("DORNPLOT=4").Bytes);
                    Get<Button>(d,"FlowRefresh").PerformClick();WaitSync(d);
                    Check(!Marker(d,9).Contains("Stale") && Marker(d,10).Contains("Check next"),"retry");
                }
            });
        }

        static void ReviewCases()
        {
            Case("DestinationWriter",delegate {
                var flow=Flow(Coast,"DORNPLOT");
                var p=new QuestProgress(Coast,Rows("DORNPLOT=4"),null,TrialArchive(false,true));
                Check(p.Read(flow,8,0).Triggered==true,"missing setup");
                Check(!p.Suggestions(flow).Any(),"unverified destination");
            });
            Case("NeeraIngredients",delegate {
                var flow=Flow(Coast,"BD_NEERA_PLOT",QuestBook.Expansion);
                foreach(int i in new[]{5,4,-1,0,6})
                {
                    var items=i<0 ? Rows("BD_NEERA_PLOT=13") : Rows("BD_NEERA_PLOT=13","BD_NEERA_ITEMS="+i);
                    var p=new QuestProgress(Coast,items,null,indexes[Coast]);
                    Check(p.Suggestions(flow).SequenceEqual(i<0 ? new int[0] : new[]{i>4 ? 11 : 10}),"ingredient count "+i);
                }
            });
            Case("SinglePatron",delegate {
                var f=Flow(Amn,"SHADOWWORK");
                foreach(string stage in new[]{"ARANJOB=2","BODHIJOB=1","BODHIJOB=4"})
                {
                    string rival=stage.StartsWith("A") ? "WORKINGFORBODHI=1" : "WORKINGFORARAN=1";
                    Check(Read(Amn,f,rival,stage).Excluded,stage+" missed rival");
                    Expect(Read(Amn,f,stage,stage),QuestResult.Active,stage);
                }
            });
        }

        // Count reachable positive markers with one isolated input per node. No playthrough is implied.
        static SaveData JournalFixture(QuestStep step)
        {
            var bytes=(byte[])sample.Clone();
            int start=BitConverter.ToInt32(bytes,0x50), count=BitConverter.ToInt32(bytes,0x4c);
            Check(count>0,"missing journal");
            for(int i=0;i<count;i++) SaveData.PutUInt32(bytes,start+i*12,0);
            int entry=0;
            if(Same(step.Key,"DAMIEN_QUEST")) entry=step.Value==2 ? 34119 : step.Value==0 ? 34144 : 0;
            if(Same(step.Key,"DRUNK_QUEST") && step.Value==3) entry=step.Journal;
            SaveData.PutUInt32(bytes,start,(uint)entry);
            bytes[start+10]=(byte)(entry==34144 ? 1 : entry==34189 ? 4 : 2);
            return SaveData.Parse(bytes);
        }
        static void Measure()
        {
            foreach(string game in new[]{Coast,Amn,Dale})
            foreach(var book in books[game].GroupBy(f=>f.Book))
            {
                int total=0,triggered=0,completed=0;
                foreach(var flow in book)
                for(int i=0;i<flow.Steps.Length;i++)
                {
                    total++;
                    var step=flow.Steps[i];
                    if(!step.Value.HasValue) continue;
                    string input=step.Key+"="+step.Value;
                    var rows=Same(step.Key,"CHALLENGESDONE") ?
                        Rows(input,"BEGINCHALLENGE1=12","BEGINCHALLENGE2=3","BEGINCHALLENGE3=3","BEGINCHALLENGE4=6","BEGINCHALLENGE5=4") : Rows(input);
                    var data=game==Dale && new[]{"DAMIEN_QUEST","DRUNK_QUEST","LLEW_SHIELD","NYM_SHIELD"}.Any(k=>Same(k,step.Key)) ?
                        JournalFixture(step) : null;
                    var f=new QuestProgress(game,rows,data,indexes[game]).Read(flow,i,0);
                    if(f.Triggered==true) triggered++;
                    if(f.Result==QuestResult.Completed) completed++;
                }
                Console.WriteLine("MARKERS "+game+" "+book.Key+" total="+total+" triggered="+triggered+" completed="+completed);
            }
        }

        static void ReceiverCases()
        {
            Case("ReadOnlyGate",delegate {
                var flow=Flow(Coast,"FLOODED");
                var p=new QuestProgress(Coast,Rows("FLOODED=0"),null,TrialArchive(false,false,true));
                Check(p.Read(flow,5,0).Eligible==true,"gate fixture");
                Check(!p.Suggestions(flow).Contains(5),"read-only gate suggested as a write");
            });
            Case("MissingGuideWriter",delegate {
                VerifyAdvice("DORNPLOT",4,4,TrialArchive(false,true),active=>{
                    string detail=Get<TextBox>(active,"GuideDetail").Text;
                    Check(detail.Contains("DORNPLOT=4"),"stage 4");
                    Check(!detail.Contains("可再查的分支") && !detail.Contains("建議核對"),"missing writer listed in guide");
                });
            });
            Case("VariableGuideAdvice",delegate {
                VerifyAdvice("DORNPLOT",4,4,indexes[Coast],active=>{
                    string detail=Get<TextBox>(active,"GuideDetail").Text;
                    Check(detail.Contains("建議核對") && detail.Contains("與多恩談復仇結局"),"no saved recommendation");
                    Get<ComboBox>(active,"UiLanguage").SelectedIndex=1;
                    Check(Get<TextBox>(active,"GuideDetail").Text.Contains("Check next"),"English recommendation");
                });
            });
            Case("DraftSteward",delegate {
                VerifyAdvice("KEEPPLOT",15,16,indexes[Amn],active=>{
                    string detail=Get<TextBox>(active,"GuideDetail").Text;
                    Check(detail.Contains("已存　15") && detail.Contains("草稿　16"),"keep fixture");
                    Check(!detail.Contains("請找管家"),"draft generated directions");
                    Get<ComboBox>(active,"UiLanguage").SelectedIndex=1;
                    Check(!Get<TextBox>(active,"GuideDetail").Text.Contains("Check with the majordomo"),"English draft generated directions");
                });
            });
        }

        [STAThread]
        static int Main(string[] args)
        {
            if(args.Length!=5 || !new[]{"59","60","61"}.Contains(args[4])) throw new ArgumentException("4.cloud IWDEE BGEE BG2EE 59|60|61");
            Control.CheckForIllegalCrossThreadCalls=true;
            sample=Slot.ReadGam(args[0]);coastRoot=args[2];amnRoot=args[3];
            int i=1;
            foreach(string game in new[]{Dale,Coast,Amn})
            {
                indexes.Add(game,WorldReferences.Load(args[i++],"en_US"));
                Check(!indexes[game].Incomplete && indexes[game].Readable,game+" index");
                books.Add(game,QuestFlow.For(game));
            }
            BaseGames();
            SourceCases();
            if(Int32.Parse(args[4])>=60) Expansions();
            if(Int32.Parse(args[4])>=60) ExpansionGuards();
            if(Int32.Parse(args[4])>=61) GuideCases();
            if(Int32.Parse(args[4])>=61) RoutingGuards();
            if(Int32.Parse(args[4])>=61) ReviewCases();
            if(Int32.Parse(args[4])>=61) Measure();
            if(Int32.Parse(args[4])>=61) ReceiverCases();
            return failures;
        }
    }
}
