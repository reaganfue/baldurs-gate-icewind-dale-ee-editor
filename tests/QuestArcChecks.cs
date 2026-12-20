using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal static class QuestArcChecks
    {
        const string BG="BGEE", Amn="BG2EE", Ice="IWDEE";
        const QuestBook MainBook=QuestBook.Main, Expansion=QuestBook.Expansion, Both=QuestBook.Both;
        static readonly Dictionary<string,WorldReferences> indexes=new Dictionary<string,WorldReferences>();
        static readonly Dictionary<string,QuestFlow[]> flows=new Dictionary<string,QuestFlow[]>();
        static byte[] sample;
        static string[] paths;
        static int failures;
        static void Need(bool ok,string why) { if(!ok) throw new Exception(why); }
        static void Case(string id,Action test)
        {
            try {test();Console.WriteLine("PASS "+id);}
            catch(Exception e) {failures++;Console.WriteLine("FAIL "+id+" "+e.Message);}
        }
        static QuestFlow Map(string game,string key,QuestBook book=MainBook)
        {
            return flows[game].Single(f=>f.Book==book && f.Steps[0].Key.ToUpperInvariant()==key);
        }
        static SaveData Saved(params string[] rows)
        {
            var d=SaveData.Parse((byte[])sample.Clone());
            foreach(string row in rows)
            {
                var parts=row.Split('=');
                d.Globals.Set(parts[0],Int32.Parse(parts[1]));
            }
            return SaveData.Parse(d.Bytes);
        }
        static QuestProgress Progress(string game,SaveData save)
        {
            return new QuestProgress(game,save.Globals,save,indexes[game]);
        }
        static QuestFact TaskAt(string game,string key,QuestBook book,params string[] rows)
        {
            var f=Map(game,key,book);
            var p=Progress(game,Saved(rows));
            Need(p.Aggregate(f),key+" missing quest summary");
            var result=p.Read(f,0,2);
            Need(p.Read(f,f.Steps.Length-1,2)==result,key+" summary depends on selection");
            return result;
        }
        static void State(QuestFact fact,QuestResult result,string proof)
        {
            Need(fact.Result==result && (result==QuestResult.Unknown ? !fact.Triggered.HasValue : fact.Triggered==true),
                proof+" expected "+result+" got "+fact.Result+" "+fact.En);
            Need(fact.En.Contains(proof) && fact.Zh.Contains(proof),"missing bilingual evidence "+proof+" "+fact.En);
        }
        static void Core()
        {
            string keep="ZGARODR1JOB";
            var f=Map(Amn,keep,Both);
            Case("KeepStages",delegate {
                foreach(string code in new[]{"ZGARODR1JOB=2","WHEELCANTURNFINALSEAL=2","ZGORDEMOJOB=1","ODRENRITUALDONE=1",
                    "DEMOGORGONWARNED=1","DEMOGORGONWARNED=2","DEMOGORGONCHANGE=1"})
                {
                    var p=Progress(Amn,Saved(code));
                    int i=Array.FindIndex(f.Steps,s=>s.Key+"="+s.Value==code);
                    State(p.Read(f,i,0),QuestResult.Active,code);
                    State(TaskAt(Amn,keep,Both,code),QuestResult.Active,code);
                }
            });
            Case("KeepOutcomes",delegate {
                State(TaskAt(Amn,keep,Both,"CLOSEDEMOGORGONTEMPLE=1"),QuestResult.Active,"CLOSEDEMOGORGONTEMPLE=1");
                State(TaskAt(Amn,keep,Both,"CLOSEDEMOGORGONTEMPLE=1","HELMRITUALDONE=1"),QuestResult.Completed,"HELMRITUALDONE=1");
                State(TaskAt(Amn,keep,Both,"CLOSEDEMOGORGONTEMPLE=2","DEMOGORGONISDEAD=1"),QuestResult.Completed,"CLOSEDEMOGORGONTEMPLE=2");
            });
            Case("KeepAmbiguity",delegate {
                var p=Progress(Amn,Saved("ZGORDEMOJOB=0","DEMOGORGONISDEAD=1"));
                int[] ambiguous=Enumerable.Range(0,f.Steps.Length).Where(i=>f.Steps[i].Key=="DEMOGORGONISDEAD" ||
                    (f.Steps[i].Key=="ZGORDEMOJOB" && f.Steps[i].Value==0)).ToArray();
                Need(ambiguous.Length==3 && ambiguous.All(i=>p.Read(f,i,0).Triggered==null),"guessed history");
                var a=p.Read(f,0,2);
                State(a,QuestResult.Active,"DEMOGORGONISDEAD=1");
                Need(!a.En.Contains("AR30") && a.En.Contains("unconfirmed"),"guessed location/reward");
                Need(TaskAt(Amn,keep,Both,"ZGORDEMOJOB=0").Triggered==null,"zero inferred refusal");
            });
            Case("CoastArcs",delegate {
                State(TaskAt(BG,"FLOODED",MainBook,"FLOODED=2"),QuestResult.Active,"FLOODED=2");
                State(TaskAt(BG,"FLOODED",MainBook,"FLOODED=3"),QuestResult.Completed,"FLOODED=3");
                State(TaskAt(BG,"IRONTHRONEMURDER",MainBook,"TETH=3","ARRESTED=1"),QuestResult.Completed,"TETH=3");
                State(TaskAt(BG,"NOBLEDOPPLE",MainBook,"SAREVOKBEHAVIOR=3"),QuestResult.Active,"SAREVOKBEHAVIOR=3");
                State(TaskAt(BG,"NOBLEDOPPLE",MainBook,"ENDOFBG1=2","NOBLEDOPPLE=1"),QuestResult.Completed,"ENDOFBG1=2");
            });
            Case("SiegeArcs",delegate {
                Need(TaskAt(BG,"SOD_FROMIMPORT",Expansion,"ENDOFBG1=2","SOD_FROMIMPORT=1").Triggered==null,"transition inferred new campaign");
                State(TaskAt(BG,"SOD_FROMIMPORT",Expansion,"BD_IMOEN_ITEMS=2"),QuestResult.Completed,"BD_IMOEN_ITEMS=2");
                State(TaskAt(BG,"BD_FINAL_SPEECH",Expansion,"BD_LEFT_THE_PALACE=2"),QuestResult.Completed,"BD_LEFT_THE_PALACE=2");
                State(TaskAt(BG,"BD_BF_ATTACK",Expansion,"BD_BRIDGEFORT_SAVED=1"),QuestResult.Completed,"BD_BRIDGEFORT_SAVED=1");
                Need(TaskAt(BG,"BD_BF_ATTACK",Expansion,"BD_BRIDGEFORT_SAVED=1","BD_BRIDGEFORT_SURRENDERED=1").Conflict,"bridge conflict");
            });
            Case("AmnArcs",delegate {
                State(TaskAt(Amn,"SHADOWWORK",MainBook,"BODHIJOB=5"),QuestResult.Active,"BODHIJOB=5");
                Need(TaskAt(Amn,"SHADOWWORK",MainBook,"ARANJOB=2","BODHIJOB=4").Conflict,"guild conflict");
                State(TaskAt(Amn,"ASYLUMPLOT",MainBook,"ASYLUMPLOT=12"),QuestResult.Active,"ASYLUMPLOT=12");
                State(TaskAt(Amn,"TEARDOOR",MainBook,"TEARDOOR=6"),QuestResult.Active,"TEARDOOR=6");
                State(TaskAt(Amn,"TEARDOOR",MainBook,"DEFEATEDJON=1"),QuestResult.Active,"DEFEATEDJON=1");
                State(TaskAt(Amn,"TEARDOOR",MainBook,"TEARDOOR=6","DEFEATEDJON=2"),QuestResult.Completed,"DEFEATEDJON=2");
            });
            Case("ThroneArcs",delegate {
                foreach(int n in new[]{1,2})
                {
                    var fact=TaskAt(Amn,"ENCLAVE",Expansion,"ENCLAVE="+n);
                    State(fact,n==1 ? QuestResult.Active : QuestResult.Completed,"ENCLAVE="+n);
                    Need(!fact.En.Contains(".DLG") && fact.En.Contains("order"),"invented order");
                }
                State(TaskAt(Amn,"TALKEDTOSOLAR",Expansion,"TALKEDTOSOLAR=6"),QuestResult.Active,"TALKEDTOSOLAR=6");
                State(TaskAt(Amn,"TALKEDTOSOLAR",Expansion,"TALKEDTOSOLAR=6","PLAYERCHOSEESSENCE=1"),QuestResult.Completed,"PLAYERCHOSEESSENCE=1");
            });
            Case("Untrusted",delegate {
                var d=Saved("HELMRITUALDONE=1","ZGORDEMOJOB=1");
                Need(Progress(Amn,d).Read(f,0,2).Result==QuestResult.Completed,"missing positive control");
                Need(!Progress(BG,d).Aggregate(f),"wrong game");
                Need(!Progress(Amn,d).Aggregate(new QuestFlow(Expansion,"","",f.Steps)),"wrong campaign");
                foreach(var ix in new[]{null,indexes[BG],indexes[Ice]})
                    Need(new QuestProgress(Amn,d.Globals,d,ix).Read(f,0,2).Triggered==null,"unsupported source");
            });
            Case("CoastCopies",delegate {
                int seen=0;
                foreach(string path in Directory.GetFiles(paths[4],"*.cloud"))
                {
                    var bytes=File.ReadAllBytes(path);
                    var d=SaveData.Parse(Slot.ReadGam(path));
                    var t=d.Globals.Find("TETH");
                    if(t==null || t.Original!=3) continue;
                    var p=Progress(BG,d);
                    State(p.Read(Map(BG,"IRONTHRONEMURDER"),0,2),QuestResult.Completed,"TETH=3");
                    var end=d.Globals.Find("ENDOFBG1");
                    if(end!=null && end.Original==2)
                        State(p.Read(Map(BG,"BD_FINAL_SPEECH",Expansion),0,2),QuestResult.Completed,"BD_LEFT_THE_PALACE=2");
                    Need(File.ReadAllBytes(path).SequenceEqual(bytes),"changed cloud");
                    seen++;
                }
                Need(seen>0,"no Coast fixture");
            });
        }

        static void People()
        {
            Case("CompanionArcs",delegate {
                foreach(int n in new[]{1,2,3,4,5,6,7})
                    State(TaskAt(BG,"BD_SDD223",Expansion,"BD_SDD223="+n),n==7 ? QuestResult.Completed : QuestResult.Active,"BD_SDD223="+n);
                foreach(int n in new[]{4,5,99})
                    State(TaskAt(Amn,"KELDORNPASSESHOUSE",MainBook,"KELDORNLEAVE="+n),n==99 ? QuestResult.Completed : QuestResult.Active,"KELDORNLEAVE="+n);
            });
            Case("Refuge",delegate {
                State(TaskAt(Amn,"OHN_PLOT",MainBook,"OHN_REFUGE_BURNED=1","OHN_PLOT=3"),QuestResult.Active,"OHN_REFUGE_BURNED=1");
                State(TaskAt(Amn,"OHN_PLOT",MainBook,"OHN_REFUGE_BURNED=1","OHN_PLOT=6"),QuestResult.Completed,"OHN_PLOT=6");
                foreach(int n in new[]{1,2,3,4,5})
                    State(TaskAt(Amn,"OHN_MIRONDA_PLOT",MainBook,"OHN_MIRONDA_PLOT="+n),n<4 ? QuestResult.Active : QuestResult.Completed,"OHN_MIRONDA_PLOT="+n);
            });
            Case("RelationshipArcs",delegate {
                State(TaskAt(Amn,"NEERA_ROMANCE",MainBook,"NEERA_ROMANCE=3","OHN_BGEEROMANCE=3"),QuestResult.Completed,"OHN_BGEEROMANCE=3");
                Need(TaskAt(Amn,"NEERAROMANCEACTIVE",MainBook,"OHN_BGEEROMANCE=3").Triggered==null,"import became partner");
                var match=TaskAt(Amn,"AERIEMATCH",MainBook,"AERIEMATCH=1");
                Need(match.Triggered==null && match.En.Contains("Eligibility"),"qualification");
                State(TaskAt(Amn,"AERIEMATCH",MainBook,"AERIEROMANCEACTIVE=2"),QuestResult.Active,"AERIEROMANCEACTIVE=2");
                State(TaskAt(Amn,"HAERDALISROMANCEACTIVE",MainBook,"HAERDALISROMANCEACTIVE=2"),QuestResult.Active,"HAERDALISROMANCEACTIVE=2");
            });
            Case("SiegeEligibility",delegate {
                var a=TaskAt(BG,"BD_NEERA_ROMANCECHECK",Expansion,"BD_NEERA_ROMANCECHECK=2");
                Need(a.Triggered==null && a.Eligible==false && a.Blocked && a.En.Contains("Eligibility"),"eligibility confused with ending");
                State(TaskAt(BG,"BD_SAFANA_ROMANCECHECK",Expansion,"BD_SAFANA_ROMANCEACTIVE=3"),QuestResult.Missed,"BD_SAFANA_ROMANCEACTIVE=3");
                Need(TaskAt(BG,"BD_NEERA_ROMANCECHECK",Expansion,"BD_NEERA_ROMANCEACTIVE=2","BD_NEERA_ROMANCECHECK=2").Conflict,"failed check plus confirmation");
            });
            Case("Rivals",delegate {
                var f=Map(Amn,"AERIEMATCH");
                var p=Progress(Amn,Saved("AERIEROMANCEACTIVE=2","JAHEIRAROMANCEACTIVE=2"));
                Need(p.Read(f,0,2).Conflict && p.Read(f,0,2).Zh.Contains("JAHEIRAROMANCEACTIVE") &&
                    p.Read(f,3,0).Triggered==true && !p.Suggestions(f).Any(),"rivals concealed or auto-selected");
                var ended=TaskAt(Amn,"AERIEMATCH",MainBook,"JAHEIRAROMANCEACTIVE=2","AERIEROMANCEACTIVE=3");
                State(ended,QuestResult.Missed,"AERIEROMANCEACTIVE=3");
                Need(ended.En.Contains("cause"),"invented breakup reason");
                foreach(string other in new[]{"HAERDALISROMANCEACTIVE=2","BD_NEERA_ROMANCEACTIVE=2","JAHEIRAROMANCEACTIVE=1"})
                    Need(!TaskAt(Amn,"AERIEMATCH",MainBook,"AERIEROMANCEACTIVE=2",other).Conflict,"not a rival "+other);
            });
            Case("Rescue",delegate {
                foreach(string name in new[]{"AERIE","ANOMEN","JAHEIRA","VICONIA"})
                for(int n=1;n<=6;n++)
                {
                    string field=name+"VAMPIRE="+n;
                    State(TaskAt(Amn,"ROMANCEVAMPIRE",MainBook,"ROMANCEVAMPIRE=1",field),n==6 ? QuestResult.Completed : QuestResult.Active,field);
                }
            });
            Case("RescueAmbiguity",delegate {
                var common=TaskAt(Amn,"ROMANCEVAMPIRE",MainBook,"ROMANCEVAMPIRE=1");
                Need(common.Triggered==true && common.En.Contains("identity"),"guessed identity");
                Need(TaskAt(Amn,"ROMANCEVAMPIRE",MainBook,"AERIEVAMPIRE=6","VICONIAVAMPIRE=4").Conflict,"picked one captive");
            });
            Case("Missed",delegate {
                var declined=TaskAt(BG,"HELPVARCI",MainBook,"HELPTREMAIN=2");
                Need(declined.Result==QuestResult.Active && declined.En.Contains("again"),"refusal permanent");
                State(TaskAt(BG,"HELPVARCI",MainBook,"HELPTREMAIN=3"),QuestResult.Missed,"HELPTREMAIN=3");
                State(TaskAt(BG,"HELPVARCI",MainBook,"TREMAINMOVE=6"),QuestResult.Missed,"TREMAINMOVE=6");
                State(TaskAt(BG,"HELPVARCI",MainBook,"TREMAINMOVE=4","HELPTREMAIN=1"),QuestResult.Completed,"TREMAINMOVE=4");
                Need(TaskAt(BG,"HELPVARCI",MainBook,"TREMAINMOVE=4","HELPTREMAIN=3").Conflict,"expired and rewarded");
            });
            Case("Execution",delegate {
                State(TaskAt(Amn,"ASANAPLOT",Expansion,"ASANAPLOT=2"),QuestResult.Missed,"ASANAPLOT=2");
                State(TaskAt(Amn,"ASANAPLOT",Expansion,"ASANAPLOT=3"),QuestResult.Active,"ASANAPLOT=3");
                var unclear=TaskAt(Amn,"ASANAPLOT",Expansion,"ASANAPLOT=10");
                Need(unclear.Triggered==null && unclear.En.Contains("10"),"ambiguous reward");
                var scene=TaskAt(Amn,"ASANAPLOT",Expansion,"AMASANADEAD=1");
                Need(scene.Result!=QuestResult.Completed && scene.En.Contains("death"),"execution inferred");
                State(TaskAt(Amn,"ASANAPLOT",Expansion,"ASANAPLOT=10","SPRITE_IS_DEADAMASANA=1"),QuestResult.Missed,"SPRITE_IS_DEADAMASANA=1");
            });
        }

        static WorldReferences KeepArchive(bool overlay,bool writer,bool identified=true)
        {
            string root=Path.Combine(Path.GetTempPath(),"Keep-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(root,"data"));
            byte[] path=Encoding.ASCII.GetBytes("data\\test.bif\0");
            using(var w=new BinaryWriter(File.Create(Path.Combine(root,"chitin.key"))))
            {
                w.Write(Encoding.ASCII.GetBytes("KEY V1  "));
                foreach(int n in new[]{1,1,24,36,0,50}) w.Write(n);
                w.Write((ushort)path.Length); w.Write((ushort)1);
                w.Write(Encoding.ASCII.GetBytes("AR3000\0\0"));w.Write((ushort)1007);w.Write(0);w.Write(path);
            }
            const string obj="0 0 0 0 0 0 0 0 0 0 0 0 \"\"OB\n";
            byte[] script=Encoding.ASCII.GetBytes("SC\nCR\nCO\nCO\nRS\nRE\n100AC\n30OB\n"+obj+"OB\n"+obj+"OB\n"+obj+
                "1 0 0 0 0\"GLOBALHELMRITUALDONE\" \"\" AC\nRE\nRS\nCR\nSC\n");
            if(!writer) script=Encoding.ASCII.GetBytes(Encoding.ASCII.GetString(script).Replace("HELMRITUALDONE","OTHER"));
            using(var w=new BinaryWriter(File.Create(Path.Combine(root,"data","test.bif"))))
            {
                w.Write(Encoding.ASCII.GetBytes("BIFFV1  "));
                foreach(int n in new[]{1,0,20,0,36,script.Length}) w.Write(n);
                w.Write((ushort)1007); w.Write((ushort)0);w.Write(script);
            }
            if(overlay) File.WriteAllBytes(Path.Combine(Directory.CreateDirectory(Path.Combine(root,"override")).FullName,"AR3000.BCS"),script);
            if(identified) File.WriteAllText(Path.Combine(root,"engine.lua"),"engine_mode = 1");
            var index=WorldReferences.Load(root,"en_US");
            Need(!index.Incomplete && index.GameId==(identified ? Amn : null) && index.IsOverride("AR3000.BCS")==overlay,"archive setup");
            return index;
        }

        static void SourceCases()
        {
            Case("KeepWriter",delegate {
                var f=Map(Amn,"ZGARODR1JOB",Both);
                var d=Saved("HELMRITUALDONE=1");
                foreach(var ix in new[]{KeepArchive(false,true),KeepArchive(true,true),KeepArchive(false,false)})
                {
                    var a=new QuestProgress(Amn,d.Globals,d,ix).Read(f,0,2);
                    bool valid=!ix.IsOverride("AR3000.BCS") && ix.Details("HELMRITUALDONE").Any();
                    Need(valid ? a.Result==QuestResult.Completed : a.Triggered==null,"unverified keep source");
                }
            });
            Case("SharedFileWrongGame",delegate {
                var map=Map(BG,"IRONTHRONEMURDER");
                var d=Saved("TETH=3");
                Need(BranchEvidence.ForValue(indexes[Amn],"TETH",3,true).Any(w=>w.Source=="AR2626.BCS"),"missing collision");
                Need(new QuestProgress(BG,d.Globals,d,indexes[Amn]).Read(map,0,2).Triggered==null,"accepted BG2 Candlekeep writer");
            });
            Case("KeepAccess",delegate {
                foreach(string code in new[]{"ZGARODR1JOB=1","WHEELCANTURNFINALSEAL=1"})
                    State(TaskAt(Amn,"ZGARODR1JOB",Both,code),QuestResult.Active,code);
            });
            Case("SeaEncounter",delegate {
                foreach(int n in new[]{66,80,200,201})
                    State(TaskAt(Amn,"ASYLUMPLOT",MainBook,"STEALSHIP=1","ASYLUMPLOT="+n),
                        n==201 ? QuestResult.Completed : QuestResult.Active,"ASYLUMPLOT="+n);
            });
        }

        static void AsanaProof()
        {
            Case("ExecutionAmbiguity",delegate {
                var p=Progress(Amn,Saved("AMASANADEAD=1"));
                var f=Map(Amn,"ASANAPLOT",Expansion);
                foreach(int level in new[]{0,2})
                {
                    var a=p.Read(f,2,level);
                    Need(!a.En.Contains("Execution scene started") && a.En.Contains("or death") &&
                        a.Zh.Contains("行刑或死亡"),"claimed cutscene "+a.En);
                }
            });
            Case("Mayor",delegate {
                foreach(int n in new[]{4,6})
                    State(TaskAt(Amn,"ASANAPLOT",Expansion,"ASANAPLOT="+n,"AMASANADEAD=1","SPRITE_IS_DEADAMASANA=1"),
                        QuestResult.Missed,"ASANAPLOT="+n);
                State(TaskAt(Amn,"ASANAPLOT",Expansion,"ASANAPLOT=6","SPRITE_IS_DEADAMASANA=1"),QuestResult.Missed,"ASANAPLOT=6");
            });
        }

        static void SourceIdentity()
        {
            Case("UnknownIndex",delegate {
                var d=Saved("HELMRITUALDONE=1");
                var p=new QuestProgress(Amn,d.Globals,d,KeepArchive(false,true,false));
                var f=Map(Amn,"ZGARODR1JOB",Both);
                Need(p.Read(f,0,2).Triggered==null && p.Read(f,7,0).Triggered==null,"unidentified index accepted");
            });
        }

        static SaveData Party(string area,string item,params string[] fields)
        {
            var d=Saved(fields);
            var bytes=d.Bytes;
            int head=BitConverter.ToInt32(bytes,0x20);
            SaveData.PutUInt32(bytes,8,100);
            for(int i=0;i<d.Actors.Count;i++)
            {
                int pos=head+0x160*i+0x18;
                Array.Clear(bytes,pos,8); Encoding.ASCII.GetBytes(area).CopyTo(bytes,pos);
            }
            d=SaveData.Parse(bytes);
            Need(d.Actors.Count>=2,"party fixture");
            int member=0; bool given=false;
            foreach(var a in d.Actors)
            {
                Array.Clear(a.Creature,0x280,32);
                Encoding.ASCII.GetBytes(member==0 ? "JAHEIRA" : member==1 ? "KHALID" : "OTHER").CopyTo(a.Creature,0x280);
                a.CurrentHP=10;member++;
                if(item==null || given) continue;
                var slot=new Inventory(a.Creature).Entries.FirstOrDefault(e=>e.Slots.Count>0);
                if(slot==null) continue;
                int at=BitConverter.ToInt32(a.Creature,0x2bc)+20*slot.Index;
                Array.Clear(a.Creature,at,8);Encoding.ASCII.GetBytes(item).CopyTo(a.Creature,at);given=true;
            }
            Need(item==null || given,"inventory fixture");
            return SaveData.Parse(d.Bytes);
        }

        static void GateAt(SaveData d,string game,string key,int pos,bool? met,params string[] reasons)
        {
            var p=Progress(game,d);
            var f=Map(game,key,game==BG ? Expansion : MainBook);
            var a=p.Read(f,pos,0);
            Need(a.Eligible==met && a.Triggered!=true && !a.Terminal && a.Blocked==(met==false),
                key+" expected gate "+met+" got "+a.Eligible+" "+a.En);
            foreach(string token in reasons) Need(a.En.Contains(token) && a.Zh.Contains(token),"gate missing "+token+" "+a.En);
            Need(p.Suggestions(f).SequenceEqual(met==true ? new[]{pos} : new int[0]),"next "+key+" "+a.En);
        }

        static T Get<T>(Control d,string name) where T:Control
        {
            var c=d.Controls.Find(name,true).OfType<T>().SingleOrDefault();
            Need(c!=null,"missing "+name);return c;
        }
        static QuestFlowDialog View(string game,SaveData data,string key,bool english=false)
        {
            var roster=NpcHistory.PeopleByEvent(StoryCatalog.Npcs(game,data,null,null).ToArray(),NpcPortrait.For(game));
            var d=new QuestFlowDialog(SystemFonts.MessageBoxFont,game,flows[game],StoryCatalog.Story(game).ToArray(),
                key,"isolated",null,data.Globals,null,true,indexes[game],roster,null,null,new UiLanguage(english ? "en" : null));
            d.SetEvidence(data,indexes[game]);
            d.ShowInTaskbar=false;d.Show();Application.DoEvents();return d;
        }
        static string Marker(Control d,int n) {return Get<Button>(d,"FlowNode"+n).AccessibleName;}
        static string Detail(Control d) {return Get<TextBox>(d,"FlowDetail").Text;}
        static void Pick(Control d,string name,string value)
        {
            var box=Get<ComboBox>(d,"Flow"+name);
            int i=box.FindStringExact(value);
            Need(i>=0,"missing "+value);box.SelectedIndex=i;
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

        static void GuideEntry(string entry,bool terminal=false,bool interrupt=false)
        {
            var folder=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"ArcGuide-"+Guid.NewGuid().ToString("N")));
            string path=Path.Combine(folder.FullName,"BALDUR.GAM");
            string key=terminal ? "ZGARODR1JOB" : "BD_SDD223",game=terminal ? Amn : BG;
            int draft=terminal ? 2 : 7;
            var bytes=terminal ? Saved("ZGARODR1JOB=2","CLOSEDEMOGORGONTEMPLE=2").Bytes :
                Party("BD3000","MISC33","BD_SDD223=3","CHAPTER=13").Bytes;
            File.WriteAllBytes(path,bytes);
            var slot=new SaveSession(path);
            slot.Game.Globals.Set(key,draft);
            using(var host=new Form {ShowInTaskbar=false,ClientSize=new Size(1150,730)})
            using(var world=new WorldStateView(new Preferences()){Dock=DockStyle.Fill})
            using(var timer=new Timer{Interval=80})
            {
                host.Controls.Add(world);host.Show();
                world.SetContext(GameProfile.All.Single(g=>g.Id==game),slot,ResourceCatalog.Open(paths[terminal ? 1 : 0],"en_US"));
                typeof(WorldStateView).GetField("index",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(world,indexes[game]);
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
                        Need(DateTime.UtcNow<deadline,"modal timeout");
                        if(stage==0)
                        {
                            if(!Get<Label>(active,"FlowSync").Text.Contains("已同步")) return;
                            if(entry=="GlobalGuide") Need(Get<ComboBox>(active,"FlowMode").SelectedIndex==5 && ((QuestFlowDialog)active).Selection.Key==key,"variable entry");
                            Get<TextBox>(active,"FlowSearch").Text=key;
                            Get<Button>(active,terminal ? "FlowNode2" : "FlowNode4").PerformClick();
                            stage++;
                            Need(Get<Button>(active,"FlowGuide").Enabled,"guide unavailable");
                            Get<Button>(active,"FlowGuide").PerformClick();
                        }
                        else if(stage==1)
                        {
                            var detail=Get<TextBox>(active,"GuideDetail");
                            if(terminal)
                            {
                                Need(detail.Text.Contains("CLOSEDEMOGORGONTEMPLE=2") && !detail.Text.Contains("可再查的分支"),"old wheel suggestion");
                                stage=2;active.Close();return;
                            }
                            if(interrupt)
                            {
                                Need(detail.Text.Contains("BD_SDD223=3"),"guide absent");
                                File.WriteAllBytes(path,new byte[10]);stage=4;return;
                            }
                            Need(detail.Text.Contains("已存任務") && detail.Text.Contains("BD_SDD223=3") &&
                                detail.Text.Contains("CHAPTER") && detail.Text.Contains("草稿　7"),entry+" missing quest or saved gate");
                            Get<ComboBox>(active,"UiLanguage").SelectedIndex=1;
                            Need(detail.Text.Contains("Saved quest") && detail.Text.Contains("BD_SDD223=3") &&
                                detail.Text.Contains("CHAPTER") && detail.Text.Contains("Blocked"),entry+" English advice");
                            stage++;active.Close();
                        }
                        else if(stage==4)
                        {
                            if(!(active is QuestFlowDialog)) return;
                            Need(((QuestFlowDialog)active).Stale && !Get<Button>(active,"FlowGuide").Enabled,"guide still active");
                            File.WriteAllBytes(path,bytes);stage=5;
                            Get<Button>(active,"FlowRefresh").PerformClick();
                        }
                        else if(stage==5)
                        {
                            if(!Get<Label>(active,"FlowSync").Text.Contains("已同步")) return;
                            Need(Get<Button>(active,"FlowGuide").Enabled,"guide did not recover");
                            stage=6;Get<Button>(active,"FlowGuide").PerformClick();
                        }
                        else if(stage==6)
                        {
                            Need(Get<TextBox>(active,"GuideDetail").Text.Contains("BD_SDD223=3"),"reopened stale guide");
                            stage=2;active.Close();
                        }
                        else {stage++;timer.Stop();active.Close();}
                    }
                    catch(Exception e)
                    {
                        failure=e;
                        if(active is QuestFlowDialog) timer.Stop();
                        else stage=2;
                        active.Close();
                    }
                };
                Need(Get<Button>(world,entry).Enabled,entry+" disabled");
                timer.Start();Get<Button>(world,entry).PerformClick();
                if(failure!=null) throw failure;
                Need(stage==3 && File.ReadAllBytes(path).SequenceEqual(bytes) && slot.Game.Globals.Find(key).Value==draft,"read-only return stage="+stage);
            }
        }
        static void Journeys()
        {
            const string gem="BD_SDD223",ale="OHN_MIRONDA_PLOT",keep="ZGARODR1JOB";
            Case("Requirements",delegate {
                GateAt(Party("BD3000",null,gem+"=2","CHAPTER=10","BD_PLOT=304"),BG,gem,2,true,"BD3000","BD_PLOT","304","S89/R217","S70/R110");
                GateAt(Party("BD3100",null,gem+"=2","CHAPTER=10","BD_PLOT=305"),BG,gem,2,true,"305","S70/R110");
                GateAt(Party("BD3100",null,gem+"=2","CHAPTER=10","BD_PLOT=304"),BG,gem,2,false,"BD3000","BD_PLOT");
                GateAt(Party("BD3000",null,gem+"=2","CHAPTER=11","BD_PLOT=305"),BG,gem,2,false,"CHAPTER","11");
                var absent=Party("BD3000",null,gem+"=2","CHAPTER=10","BD_PLOT=305");
                absent.Actors[0].CurrentHP=0;
                GateAt(SaveData.Parse(absent.Bytes),BG,gem,2,null,"JAHEIRA");
            });
            Case("Inventory",delegate {
                GateAt(Party("BD3000","MISC33",gem+"=3","CHAPTER=12"),BG,gem,3,true,"MISC33","S102/R246");
                GateAt(Party("BD3000",null,gem+"=3","CHAPTER=12"),BG,gem,3,false,"MISC33");
                GateAt(Party("BD3000","MISC33",gem+"=3","CHAPTER=13"),BG,gem,3,false,"CHAPTER");
                GateAt(Party("OH6100","OHNCASK",ale+"=2"),Amn,ale,2,true,"S14/R25","OHNCASK","OH6100");
                GateAt(Party("OH6200","OHNCASK",ale+"=2"),Amn,ale,2,false,"OH6100");
                GateAt(Party("OH6100",null,ale+"=2"),Amn,ale,2,false,"OHNCASK");
            });
            Case("Price",delegate {
                foreach(uint n in new uint[]{49,50,51})
                {
                    var d=Saved(ale+"=1");d.Gold=n;
                    var saved=SaveData.Parse(d.Bytes);
                    saved.Gold=n==49 ? 50u : 49u;
                    GateAt(saved,Amn,ale,1,n>=50,"S26/R53","50",n.ToString());
                }
            });
            Case("NextChecks",delegate {
                foreach(int deadline in new[]{1499,1500,1501,0})
                    GateAt(Party("BD3000",null,gem+"=6","CHAPTER=12","BD_SDD223_END_TIMER="+deadline),
                        BG,gem,6,deadline==0 ? (bool?)null : deadline<1500,"BD_SDD223_END_TIMER","1500","BDJAHEIJ","BDJAHEIR");
                GateAt(Party("BD3000",null,gem+"=6","CHAPTER=13","BD_SDD223_END_TIMER=1499"),BG,gem,6,false,"CHAPTER");
            });
            Case("KeepAdvice",delegate {
                var f=Map(Amn,keep,Both);
                Need(Progress(Amn,Saved("WHEELCANTURNFINALSEAL=1")).Suggestions(f).SequenceEqual(new[]{3}),"wheel");
                Need(Progress(Amn,Saved("CLOSEDEMOGORGONTEMPLE=1")).Suggestions(f).SequenceEqual(new[]{7}),"seal");
                Need(Progress(Amn,Saved("ODRENRITUALDONE=1","DEMOGORGONWARNED=0")).Suggestions(f).SequenceEqual(new[]{10}),"warning");
                foreach(var row in new[]{"HELMRITUALDONE=1","DEMOGORGONISDEAD=1","CLOSEDEMOGORGONTEMPLE=2"})
                    Need(!Progress(Amn,Saved(row,"ODRENRITUALDONE=1","DEMOGORGONWARNED=0")).Suggestions(f).Any(),"stale "+row);
                Need(!Progress(Amn,Saved("ODRENRITUALDONE=1")).Suggestions(f).Any(),"missing warning");
            });
            Case("GuideJourney",delegate { GuideEntry("StoryFlow"); });
            Case("GuideVariable",delegate { GuideEntry("GlobalGuide"); });
            Case("LiveJourney",delegate {
                var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"ArcSync-"+Guid.NewGuid().ToString("N")));
                string path=Path.Combine(dir.FullName,"BALDUR.GAM");
                var first=Party("BD3000",null,gem+"=3","CHAPTER=10").Bytes;
                File.WriteAllBytes(path,first);
                var slot=new SaveSession(path);
                using(var d=View(BG,slot.Game,gem))
                {
                    d.Watch(slot,()=>true);WaitSync(d);
                    Get<ComboBox>(d,"FlowLevel").SelectedIndex=2;
                    Need(Detail(d).Contains("MISC33") && Detail(d).Contains("卡關") && Marker(d,4).Contains("卡關"),"missing item in summary");
                    Get<ComboBox>(d,"UiLanguage").SelectedIndex=1;
                    File.WriteAllBytes(path,Party("BD3000","MISC33",gem+"=3","CHAPTER=10").Bytes);
                    Get<Button>(d,"FlowRefresh").PerformClick();WaitSync(d);
                    Need(Marker(d,4).Contains("Check next") && Detail(d).Contains("MISC33") && Detail(d).Contains("BD_SDD223=3"),"new suggestion");
                    File.WriteAllBytes(path,first);Get<Button>(d,"FlowRefresh").PerformClick();WaitSync(d);
                    Need(Marker(d,4).Contains("Blocked") && !Detail(d).Contains("Check next"),"rollback");
                }
                Need(File.ReadAllBytes(path).SequenceEqual(first),"changed slot");
            });
            Case("ReadBoundary",delegate {
                var d=Party("BD3000",null,gem+"=3","CHAPTER=10");
                d.Globals.Set(gem,7);
                d.Globals.Set("CHAPTER",14);
                var draft=d.Bytes;
                GateAt(d,BG,gem,3,false,"CHAPTER","10","MISC33");
                Need(d.Bytes.SequenceEqual(draft),"draft changed");
                var p=new QuestProgress(BG,d.Globals,d,null);
                var f=Map(BG,gem,Expansion);
                Need(p.Read(f,3,0).Eligible==null && !p.Suggestions(f).Any(),"advice without index");
            });
            Case("MapJourney",delegate {
                using(var d=View(Amn,Saved("ZGARODR1JOB=2","CLOSEDEMOGORGONTEMPLE=2","HELMRITUALDONE=1"),keep))
                {
                    Get<ComboBox>(d,"FlowLevel").SelectedIndex=2;
                    Get<ComboBox>(d,"FlowOutcome").SelectedIndex=2;
                    foreach(int book in new[]{1,2})
                    {
                        Get<ComboBox>(d,"FlowBook").SelectedIndex=book;
                        Need(Detail(d).Contains("CLOSEDEMOGORGONTEMPLE=2") && Marker(d,9).Contains(book==1 ? "已完成" : "Completed"),"book "+book);
                        Get<Button>(d,"FlowNode1").PerformClick();
                        Get<Button>(d,"FlowLocate").PerformClick();
                        var menu=(ContextMenuStrip)typeof(QuestFlowDialog).GetField("choiceMenu",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(d);
                        if(menu!=null) menu.Close();
                        Need(d.Selection.Key=="CLOSEDEMOGORGONTEMPLE" && d.Selection.Value==2,"ambiguous locate "+d.Selection.Key);
                        Get<ComboBox>(d,"UiLanguage").SelectedIndex=1;
                    }
                }
            });
            foreach(string game in new[]{BG,Amn,Ice})
            {
                var p=Progress(game,SaveData.Parse(sample));
                Console.WriteLine("ARCS "+game+" "+flows[game].Count(p.Aggregate)+"/"+flows[game].Length+" nodes "+flows[game].Sum(f=>f.Steps.Length));
            }
        }

        static void MenuSafety()
        {
            Case("ChoiceClose",delegate {
                using(var d=View(Amn,Saved("ANOMENGOESTRIAL=2"),"ANOMENGOESTRIAL"))
                {
                    for(int attempt=0;attempt<2;attempt++)
                    {
                        Get<Button>(d,"FlowLocate").PerformClick();
                        var menu=(ContextMenuStrip)typeof(QuestFlowDialog).GetField("choiceMenu",
                            System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(d);
                        Need(menu!=null && menu.Items.Count==2,"missing choice");
                        menu.Close();Application.DoEvents();
                        Need(menu.IsDisposed,"menu retained");
                    }
                }
            });
        }

        static void AlternateEntry()
        {
            const string key="BD_SDD223";
            var flow=Map(BG,key,Expansion);
            Case("AwayFromParty",delegate {
                foreach(int time in new[]{1499,1501})
                {
                    var d=Party("BD3000",null,key+"=6","CHAPTER=12","BD_SDD223_END_TIMER="+time);
                    Array.Clear(d.Actors[0].Creature,0x280,32);
                    var p=Progress(BG,SaveData.Parse(d.Bytes));
                    foreach(int level in new[]{0,2})
                    {
                        var a=p.Read(flow,6,level);
                        Need(!a.Blocked && a.Eligible==null && a.En.Contains("S48/R84") &&
                            a.Zh.Contains("BDJAHEIR") && !p.Suggestions(flow).Any(),"off-party timer applied "+a.En);
                    }
                }
            });
            Case("PendingGuide",delegate {
                using(var d=View(BG,Party("BD3000",null,key+"=6","CHAPTER=11","BD_SDD223_END_TIMER=0"),key))
                {
                    var selected=d.Selection;
                    var f=flows[BG].Single(x=>x.Steps.Contains(selected));
                    Need(!d.AllowPreview(f,f.Steps[6],true),"guide followed unknown timer");
                }
            });
            Case("ResolvedGuide",delegate {
                using(var d=View(Amn,Saved("CLOSEDEMOGORGONTEMPLE=2","WHEELCANTURNFINALSEAL=1"),"ZGARODR1JOB"))
                {
                    var f=flows[Amn].Single(x=>x.Steps.Contains(d.Selection));
                    Need(!d.AllowPreview(f,f.Steps[3],true),"guide suggested wheel after farewell");
                }
            });
        }

        static void AlreadyCarrying()
        {
            Case("AleBeforePayment",delegate {
                const string key="OHN_MIRONDA_PLOT";
                foreach(uint n in new uint[]{49,50})
                {
                    var d=Party("OH6100","OHNCASK",key+"=1");
                    d.Gold=n;
                    var p=Progress(Amn,SaveData.Parse(d.Bytes));
                    var f=Map(Amn,key);
                    Need(p.Read(f,2,0).Eligible==true && p.Read(f,0,2).Eligible==true && !p.Read(f,0,2).Blocked &&
                        p.Suggestions(f).SequenceEqual(new[]{2}),"missed delivery from stage 1");
                    using(var dialog=View(Amn,SaveData.Parse(d.Bytes),key))
                        Need(!dialog.AllowPreview(f,f.Steps[1],true),"suggested paying twice");
                }
            });
        }

        static void ReceiverCases()
        {
            Case("SettledWindow",delegate {GuideEntry("StoryFlow",true);});
            Case("GuideInterruption",delegate {GuideEntry("GlobalGuide",false,true);});
        }

        static void UnreadableParty()
        {
            Case("AleUncertain",delegate {
                const string key="OHN_MIRONDA_PLOT";
                var flow=Map(Amn,key);
                foreach(uint gold in new uint[]{49,50})
                {
                    var d=Party("OH6100",null,key+"=1");
                    d.Gold=gold;
                    SaveData.PutUInt32(d.Actors[0].Creature,0x2b8,0x7fffffff);
                    d=SaveData.Parse(d.Bytes);
                    bool partial;
                    Need(!InheritanceView.HeldItems(d,out partial).Contains("OHNCASK") && partial,"inventory test setup");
                    var p=Progress(Amn,d);
                    var task=p.Read(flow,0,2);
                    Need(!task.Blocked && task.Eligible==null && !p.Suggestions(flow).Any() &&
                        task.En.Contains("OHNCASK") && task.Zh.Contains("OHNCASK") && task.En.Contains(gold.ToString()),
                        "unknown possession forced purchase "+task.En);
                    using(var dialog=View(Amn,d,key))
                        Need(!dialog.AllowPreview(flow,flow.Steps[1],true),"suggested purchase without inventory");
                }
            });
        }

        static void SharedScenes()
        {
            Case("ExecutionNode",delegate {
                var d=Saved("AMASANADEAD=1");
                var p=Progress(Amn,d);
                var flow=Map(Amn,"ASANAPLOT",Expansion);
                Need(p.Read(flow,2,0).Triggered==null && p.Read(flow,2,2).Triggered==true,"inferred sentencing from death flag");
                using(var dialog=View(Amn,d,"AMASANADEAD"))
                    Need(Marker(dialog,3).Contains("無法判定") && !Marker(dialog,3).Contains("已觸發"),"sentencing marked triggered");
            });
            Case("Sailors",delegate {
                var rule=StoryCatalog.Story(Amn).Single(r=>r.Key=="ASYLUMPLOT");
                foreach(string source in new[]{"CUT41Q.BCS","PPSAILOR.BCS","PPSAILOR.DLG","PPSAEM3.DLG"})
                    Need(rule.Sources.Split('、').Contains(source) && indexes[Amn].Details(rule.Key).Any(r=>
                        String.Equals(r.Source,source,StringComparison.OrdinalIgnoreCase) && r.Kind=="寫入" &&
                        (r.Value==80 || r.Value==200)),"missing sea source "+source);
            });
        }

        [STAThread]
        static int Main(string[] args)
        {
            paths=args;
            if(args.Length!=6) throw new ArgumentException("BGEE BG2EE IWDEE 4.cloud BGEE-copies 62|63|64");
            Control.CheckForIllegalCrossThreadCalls=true;
            sample=Slot.ReadGam(args[3]);
            int i=0;
            foreach(string game in new[]{BG,Amn,Ice})
            {
                var ix=WorldReferences.Load(args[i++],"en_US");
                Need(ix.Readable && !ix.Incomplete,"index "+game);
                indexes.Add(game,ix);
                flows.Add(game,QuestFlow.For(game));
            }
            Core();
            if(Int32.Parse(args[5])>=63) People();
            if(Int32.Parse(args[5])>=62) SourceCases();
            if(Int32.Parse(args[5])>=63) AsanaProof();
            if(Int32.Parse(args[5])>=63) SourceIdentity();
            if(Int32.Parse(args[5])>=64) Journeys();
            if(Int32.Parse(args[5])>=64) MenuSafety();
            if(Int32.Parse(args[5])>=64) AlternateEntry();
            if(Int32.Parse(args[5])>=64) AlreadyCarrying();
            if(Int32.Parse(args[5])>=64) ReceiverCases();
            if(Int32.Parse(args[5])>=64) UnreadableParty();
            if(Int32.Parse(args[5])>=64) SharedScenes();
            return failures;
        }
    }
}
