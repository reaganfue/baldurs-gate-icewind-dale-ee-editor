using System;
using System.Drawing;
using System.Linq;
using System.IO;
using System.IO.Compression;
using System.Windows.Forms;
using System.Collections.Generic;

namespace ThreeRealms
{
    // Only reads the supplied cloud copy. Any mutation belongs to the test's own temporary directory.
    static class GuideQueryChecks
    {
        static int failures;
        static byte[] sample;
        static string install;
        static void Check(bool yes,string message) { if(!yes) throw new Exception(message); }
        static void Case(string name,Action run)
        {
            try { run(); Console.WriteLine("PASS "+name); }
            catch(Exception e) { failures++; Console.WriteLine("FAIL "+name+" "+e.Message+" "+e.StackTrace.Split('\n')[0]); }
        }
        static T Get<T>(Control root,string name) where T:Control
        {
            var control=root.Controls.Find(name,true).OfType<T>().SingleOrDefault();
            Check(control!=null,"missing "+name);
            return control;
        }
        static ComboBox Box(Control root,string name) { return Get<ComboBox>(root,"Flow"+name); }
        static ListBox List(Control root) { return Get<ListBox>(root,"FlowList"); }
        static void Pick(Control root,string name,string text)
        {
            var box=Box(root,name);
            int i=Enumerable.Range(0,box.Items.Count).FirstOrDefault(p=>box.GetItemText(box.Items[p]).IndexOf(text,StringComparison.OrdinalIgnoreCase)>=0);
            Check(box.Items.Count!=0 && box.GetItemText(box.Items[i]).IndexOf(text,StringComparison.OrdinalIgnoreCase)>=0,"no "+name+" "+text);
            box.SelectedIndex=i;
        }
        static QuestFlowDialog View(string game,string anchor,SaveData data=null,bool en=false,QuestFlow[] maps=null)
        {
            data=data ?? SaveData.Parse(sample);
            var actors=NpcHistory.PeopleByEvent(StoryCatalog.Npcs(game,data,null,null).ToArray(),NpcPortrait.For(game));
            var dialog=new QuestFlowDialog(SystemFonts.MessageBoxFont,game,maps ?? QuestFlow.For(game),StoryCatalog.Story(game).ToArray(),
                anchor,"slot A",null,data.Globals,null,false,null,actors,null,null,new UiLanguage(en ? "en" : null));
            var attach=typeof(QuestFlowDialog).GetMethod("SetEvidence",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            if(attach!=null) attach.Invoke(dialog,new object[]{data,game=="IWDEE" ? index : null});
            dialog.ShowInTaskbar=false;
            dialog.Show();
            Application.DoEvents();
            return dialog;
        }
        static void DirectoryCases()
        {
            Case("OpenGuideFromBoth",delegate {
                using(var world=new WorldStateView(new Preferences()))
                    Check(Get<Button>(world,"GlobalGuide").Text.Length>0 && Get<Button>(world,"StoryFlow")!=null,"two entries");
            });
            Case("CampaignAndKind",delegate {
                using(var d=View("BGEE","NOBLEDOPPLE"))
                {
                    Pick(d,"Mode","主線");
                    Check(List(d).Items.Cast<QuestFlow>().Any(f=>f.Title.Contains("公爵宮殿到地下神殿")),"main missing");
                    Pick(d,"Mode","支線");
                    Check(!List(d).Items.Cast<QuestFlow>().Any(f=>f.Title.Contains("公爵宮殿到地下神殿")),"main leaked");
                }
                using(var d=View("BG2EE",null))
                {
                    Pick(d,"Mode","支線");
                    foreach(int n in new[]{1,2,0})
                    {
                        Box(d,"Book").SelectedIndex=n;
                        Check(List(d).Items.Cast<QuestFlow>().Count(f=>f.Title.Contains("觀察者堡壘"))==1,"shared book "+n);
                    }
                }
            });
            Case("PersonRoundTrip",delegate {
                using(var d=View("IWDEE","DAMIEN_QUEST"))
                {
                    Pick(d,"Mode","人物");
                    foreach(string s in new[]{"DAMIEN","GASPAR"})
                    {
                        Pick(d,"Subject",s);
                        Check(List(d).Items.Cast<QuestFlow>().Count(f=>f.Steps.Any(t=>t.Key=="DAMIEN_QUEST"))==1,"person "+s);
                        Check(Get<Button>(d,"FlowPeople").Enabled,"biography unavailable");
                    }
                }
            });
            Case("CompanionOrPerson",delegate {
                using(var d=View("BG2EE","KELDORNPASSESHOUSE"))
                {
                    Pick(d,"Mode","夥伴");
                    Pick(d,"Subject","凱東");
                    Check(List(d).Items.Cast<QuestFlow>().Any(f=>f.Title.Contains("宅邸會面")),"Keldorn");
                }
                using(var d=View("IWDEE",null))
                {
                    Pick(d,"Mode","夥伴");
                    Check(List(d).Items.Count==0 && Get<Label>(d,"FlowSummary").Text.Contains("人物"),"false companions");
                }
            });
            Case("SelectSameNode",delegate {
                using(var d=View("IWDEE","DAMIEN_QUEST"))
                {
                    Pick(d,"Branch","留給自己");
                    Check(d.Selection.Value==1,"branch on wrong route");
                    Get<Button>(d,"FlowNode2").PerformClick();
                    Check(d.Selection.Value==2 && Box(d,"Step").Text.Contains("交給") && Box(d,"Branch").Text.Contains("交給"),"chart to dropdown");
                    Pick(d,"Step","留給自己");
                    Check(d.Selection.Value==1 && Box(d,"Branch").Text.Contains("留給"),"dropdown to chart");
                }
            });
            Case("VariableRoundTrip",delegate {
                var game=SaveData.Parse(sample);
                game.Globals.Set("MOD_UNKNOWN",17);
                using(var d=View("BGEE","HELPMINSC",SaveData.Parse(game.Bytes)))
                {
                    Pick(d,"Mode","變數");
                    Pick(d,"Subject","HELPMINSC");
                    Check(d.Selection.Key=="HELPMINSC" && Get<Label>(d,"FlowHits").Text.Contains("/ 3"),"lost sources");
                    Pick(d,"Subject","MOD_UNKNOWN");
                    Check(List(d).Items.Count==0 && Get<TextBox>(d,"FlowValues").Text.Contains("17") &&
                        Get<Label>(d,"FlowSummary").Text.Contains("無對應"),"raw variable lost");
                }
            });
        }
        static WorldReferences index;
        static SaveData With(string key,int value,params int[] journal)
        {
            var save=SaveData.Parse(sample);
            save.Globals.Set(key,value);
            byte[] bytes=save.Bytes;
            int at=BitConverter.ToInt32(bytes,0x50);
            int count=BitConverter.ToInt32(bytes,0x4c);
            Check(count>=journal.Length/2,"insufficient journal fixture");
            for(int i=0;i<count;i++)
            {
                int p=at+12*i;
                int id=BitConverter.ToInt32(bytes,p);
                if(new[]{34119,34144,34194,34189,34187}.Contains(id)) SaveData.PutUInt32(bytes,p,0);
                if(i*2<journal.Length)
                {
                    SaveData.PutUInt32(bytes,p,(uint)journal[i*2]);
                    bytes[p+10]=(byte)journal[i*2+1];
                }
            }
            return SaveData.Parse(bytes);
        }
        static string Proof(Control d) {return Get<TextBox>(d,"FlowDetail").Text;}
        static void ProgressCases()
        {
            index=WorldReferences.Load(install,"en_US");
            Case("TriggerEvidence",delegate {
                foreach(int n in new[]{0,1,-1})
                using(var d=View("BGEE","HELPMINSC",n<0 ? SaveData.Parse(sample) : With("HELPMINSC",n)))
                {
                    Get<TextBox>(d,"FlowSearch").Text="HELPMINSC";
                    Pick(d,"Trigger",n==0 ? "未觸發" : n==1 ? "已觸發" : "無法判定");
                    Check(d.Selection!=null && d.Selection.Value==1,"reminder "+n);
                    Pick(d,"Trigger",n==1 ? "未觸發" : "已觸發");
                    Check(d.Selection==null,"opposite "+n);
                }
            });
            Case("SameValueTwoRoutes",delegate {
                using(var d=View("BGEE","HELPMINSC",With("HELPMINSC",2)))
                {
                    Get<TextBox>(d,"FlowSearch").Text="HELPMINSC";
                    Pick(d,"Trigger","無法判定");
                    Check(Get<Label>(d,"FlowHits").Text.Contains("/ 3") && Proof(d).Contains("多個"),"ambiguous routes");
                    Pick(d,"Trigger","已觸發");
                    Check(d.Selection==null,"false rescue");
                }
            });
            Case("SettlementProof",delegate {
                foreach(var a in new[]{new[]{2,34119,2},new[]{2,34119,4},new[]{1,34119,2},new[]{2,34119,2,34144,1}})
                using(var d=View("IWDEE","DAMIEN_QUEST",With("DAMIEN_QUEST",a[0],a.Skip(1).ToArray())))
                {
                    Get<TextBox>(d,"FlowSearch").Text="DAMIEN_QUEST";
                    Pick(d,"Outcome","已完成");Pick(d,"Trigger","已觸發");
                    bool ok=a.Length==3 && a[0]==2 && a[2]==2;
                    Check(ok ? d.Selection!=null && d.Selection.Value==2 && Proof(d).Contains("#34119") && Proof(d).Contains("加斯帕") :
                        d.Selection==null,"false settlement "+String.Join(",",a));
                }
            });
            Case("EligibilityIsNotHistory",delegate {
                foreach(int deadline in new[]{1501,1500,1499,0})
                {
                    var s=With("LLEW_SHIELD",1);
                    if(deadline>0) s.Globals.Set("LLEW_TIMER",deadline); else s.Globals.Remove("LLEW_TIMER");
                    byte[] b=s.Bytes; SaveData.PutUInt32(b,8,100);
                    var save=SaveData.Parse(b); save.Globals.Set("LLEW_SHIELD",2);
                    using(var d=View("IWDEE","LLEW_SHIELD",save))
                    {
                        Get<TextBox>(d,"FlowSearch").Text="LLEW_SHIELD";
                        Box(d,"Gate").SelectedIndex=deadline==0 ? 3 : deadline==1499 ? 1 : 2;
                        Check(d.Selection!=null && d.Selection.Value==2 && Proof(d).Contains(deadline==0 ? "計時" :
                            deadline==1500 ? "界線" : deadline==1499 ? "詢問" : "等待"),"deadline "+deadline);
                        Pick(d,"Outcome","已完成");
                        Check(d.Selection==null,"draft collection");
                    }
                }
            });
            Case("SameNodeIntersection",delegate {
                using(var d=View("IWDEE","LLEW_SHIELD",With("LLEW_SHIELD",1)))
                {
                    Get<TextBox>(d,"FlowSearch").Text="LLEW_SHIELD";
                    Pick(d,"Trigger","已觸發");
                    Check(d.Selection!=null && d.Selection.Value==1,"commission");
                    Box(d,"Gate").SelectedIndex=2;
                    Check(d.Selection==null,"borrowed gate from collection");
                    Box(d,"Trigger").SelectedIndex=0;
                    Check(d.Selection!=null && d.Selection.Value==2,"recovery");
                }
            });
            Case("ExplainNextStep",delegate {
                using(var d=View("IWDEE","DAMIEN_QUEST",With("DAMIEN_QUEST",2,34119,2),true))
                {
                    Get<Button>(d,"FlowLocate").PerformClick();
                    Check(d.Selection.Value==2 && Proof(d).Contains("Gaspar") && Get<Button>(d,"FlowNode2").AccessibleName.Contains("Completed"),"marker");
                    Pick(d,"Level","Quest");Pick(d,"Outcome","Completed");
                    Check(List(d).Items.Cast<QuestFlow>().Any(f=>f.Steps.Any(s=>s.Key=="DAMIEN_QUEST")),"quest evidence");
                }
            });
        }

        static void GuardCases()
        {
            Case("NoBranchInheritance",delegate {
                using(var d=View("IWDEE","LLEW_SHIELD",With("LLEW_SHIELD",1)))
                {
                    Pick(d,"Level","分支");Pick(d,"Trigger","已觸發");
                    Get<TextBox>(d,"FlowSearch").Text="NYM_SHIELD";
                    Check(d.Selection==null,"Llew cannot prove Nym");
                }
            });
            Case("EstateSharedValue",delegate {
                using(var d=View("BG2EE","KELDORNESTATE",With("KELDORNESTATE",1)))
                {
                    Get<TextBox>(d,"FlowSearch").Text="KELDORNESTATE";
                    Pick(d,"Trigger","已觸發");
                    Check(d.Selection==null,"Maria not confirmed");
                }
            });
            Case("CompanionScripts",delegate {
                using(var d=View("BGEE",null))
                {
                    Pick(d,"Mode","夥伴");
                    Pick(d,"Subject","MKHIIN");
                    Check(List(d).Items.Count>0,"M'Khiin");
                    Pick(d,"Subject","BAELOTH");
                    Check(List(d).Items.Count>0,"Baeloth");
                }
            });
            Case("SearchRawVariable",delegate {
                using(var d=View("BGEE",null,With("MOD_UNKNOWN",17)))
                {
                    Pick(d,"Mode","變數");
                    Get<TextBox>(d,"FlowSearch").Text="mod_unknown";
                    Check(Get<TextBox>(d,"FlowValues").Text.Contains("17") && Get<Button>(d,"OpenFlowRecord").Enabled,"raw value inaccessible");
                    Get<Button>(d,"OpenFlowRecord").PerformClick();
                    Check(d.SelectedName=="MOD_UNKNOWN","raw return");
                }
            });
        }

        static string TempSlot(byte[] bytes)
        {
            string folder=Path.Combine(Path.GetTempPath(),"QuestGuide-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            string path=Path.Combine(folder,"BALDUR.GAM");
            File.WriteAllBytes(path,bytes);
            return path;
        }
        static void Until(Func<bool> ready,string message)
        {
            var timer=System.Diagnostics.Stopwatch.StartNew();
            while(!ready() && timer.ElapsedMilliseconds<12000)
            {
                Application.DoEvents();
                System.Threading.Thread.Sleep(15);
            }
            Check(ready(),message);
        }
        static string Sync(Control dialog) {return Get<Label>(dialog,"FlowSync").Text;}
        static void RefreshMap(Control d)
        {
            Get<Button>(d,"FlowRefresh").PerformClick();
            Until(()=>!Sync(d).Contains("更新中") && !Sync(d).Contains("Updating"),"refresh still running");
        }
        static void Watch(QuestFlowDialog d,SaveSession session,Func<bool> active)
        {
            var start=typeof(QuestFlowDialog).GetMethod("Watch",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            if(start!=null) start.Invoke(d,new object[]{session,active});
            Until(()=>Sync(d).Contains("已同步") || Sync(d).Contains("Synced"),"initial sync: "+Sync(d));
        }
        static void SyncCases(string cloud)
        {
            byte[] early=With("DAMIEN_QUEST",0,34144,1).Bytes,done=With("DAMIEN_QUEST",2,34119,2).Bytes;
            Case("RefreshWhileOpen",delegate {
                var slot=new SaveSession(TempSlot(early));
                using(var d=View("IWDEE","DAMIEN_QUEST",slot.Game))
                {
                    Watch(d,slot,()=>true);
                    Get<TextBox>(d,"FlowSearch").Text="DAMIEN_QUEST";
                    Pick(d,"Level","任務");Pick(d,"Outcome","進行中");
                    Get<Button>(d,"FlowNode2").PerformClick();
                    Check(List(d).Items.Count==1,"initial task");
                    File.WriteAllBytes(slot.Target,done);
                    Until(()=>Proof(d).Contains("#34119") && List(d).Items.Count==0,"timer did not publish");
                    Check(d.Selection.Value==2 && Get<Label>(d,"FlowStatus").Text.Contains("不符合") &&
                        Get<Button>(d,"FlowNode2").AccessibleName.Contains("已完成") &&
                        Get<TextBox>(d,"FlowValues").Text.Contains("已存　2"),"pin, chart, values");
                    File.WriteAllBytes(slot.Target,early);
                    RefreshMap(d);
                    Check(List(d).Items.Count==1 && d.Selection.Value==2 && Proof(d).Contains("#34144"),"rollback");
                }
                Check(File.ReadAllBytes(slot.Target).SequenceEqual(early),"unexpected write");
            });
            Case("SharedClueRefresh",delegate {
                var start=With("KNOW_ORRICK",1);
                var slot=new SaveSession(TempSlot(start.Bytes));
                var answered=SaveData.Parse(start.Bytes);
                answered.Globals.Set("ORRICK_HELP",1);
                using(var d=View("IWDEE","KNOW_ORRICK",slot.Game))
                {
                    Watch(d,slot,()=>true);
                    Get<TextBox>(d,"FlowSearch").Text="KNOW_ORRICK";
                    Pick(d,"Level","任務");
                    var next=Get<Button>(d,"FlowNextHint");
                    var values=Get<TextBox>(d,"FlowValues");
                    Check(next.Enabled && !Get<Button>(d,"FlowCurrent").Enabled,"ambiguous clue was pinned");
                    next.PerformClick();
                    Check(d.Selection.Source=="DORRICK.DLG" && values.Text.Contains("未記錄"),"wrong clue target");
                    File.WriteAllBytes(slot.Target,answered.Bytes);
                    RefreshMap(d);
                    Check(Proof(d).Contains("已完成") && Proof(d).Contains("ORRICK_HELP=1") &&
                        values.Text.Contains("已存　1") && !next.Enabled,"task and value disagree after refresh");
                    Check(Get<Button>(d,"FlowCurrent").Enabled && Get<Button>(d,"FlowNode3").AccessibleName.Contains("已完成"),
                        "confirmed Orrick answer still unmarked");
                    File.WriteAllBytes(slot.Target,start.Bytes);
                    RefreshMap(d);
                    Check(Proof(d).Contains("進行中") && !Proof(d).Contains("ORRICK_HELP=1") &&
                        values.Text.Contains("未記錄") && next.Enabled,"task and value disagree after rollback");
                }
                Check(File.ReadAllBytes(slot.Target).SequenceEqual(start.Bytes),"unexpected clue write");
            });
            Case("PinnedSlotRevision",delegate {
                var slot=new SaveSession(TempSlot(early));
                using(var d=View("IWDEE","DAMIEN_QUEST",slot.Game,true))
                {
                    Watch(d,slot,()=>true);
                    Get<Button>(d,"FlowNode2").PerformClick();
                    string other=TempSlot(done);
                    RefreshMap(d);
                    Check(!Proof(d).Contains("Gaspar about his son.") || !Proof(d).Contains("#34119"),"another slot");
                    var timestamp=File.GetLastWriteTimeUtc(slot.Target);
                    Check(done.Length==early.Length,"fixture must be same length");
                    File.WriteAllBytes(slot.Target,done);File.SetLastWriteTimeUtc(slot.Target,timestamp);
                    RefreshMap(d);
                    Check(Proof(d).Contains("#34119") && Sync(d).Contains("Synced") && File.ReadAllBytes(other).SequenceEqual(done),"same stamp");
                    File.WriteAllBytes(slot.Target,new byte[13]);RefreshMap(d);
                    Check(Sync(d).Contains("Stale") && !Get<Button>(d,"FlowLocate").Enabled,"English stale");
                }
            });
            Case("IncompleteThenRetry",delegate {
                string path=TempSlot(early),sav=Path.ChangeExtension(path,"SAV");
                byte[] valid=System.Text.Encoding.ASCII.GetBytes("SAV V1.0");
                File.WriteAllBytes(sav,valid);
                var slot=new SaveSession(path);
                using(var d=View("IWDEE","DAMIEN_QUEST",slot.Game))
                {
                    Watch(d,slot,()=>true);
                    Get<Button>(d,"FlowNode2").PerformClick();
                    File.Delete(sav);File.WriteAllBytes(path,done);RefreshMap(d);
                    Check(Sync(d).Contains("過期") && !Proof(d).Contains("#34119"),"lost SAV accepted");
                    File.WriteAllBytes(sav,valid.Concat(new byte[]{1}).ToArray());RefreshMap(d);
                    Check(Sync(d).Contains("過期"),"truncated SAV accepted");
                    File.WriteAllBytes(sav,valid);RefreshMap(d);
                    Check(Proof(d).Contains("#34119"),"did not recover");
                    using(var held=File.Open(path,FileMode.Open,FileAccess.ReadWrite,FileShare.None)) RefreshMap(d);
                    Check(Sync(d).Contains("過期") && Proof(d).Contains("#34119"),"lost last good snapshot");
                    RefreshMap(d);Check(Sync(d).Contains("已同步"),"lock retry");
                }
            });
            Case("IgnoreLateSnapshot",delegate {
                var slot=new SaveSession(TempSlot(early)); bool active=true;
                using(var d=View("IWDEE","DAMIEN_QUEST",slot.Game))
                {
                    Watch(d,slot,()=>active);
                    Get<Button>(d,"FlowNode2").PerformClick();
                    File.WriteAllBytes(slot.Target,done);
                    Get<Button>(d,"FlowRefresh").PerformClick();
                    active=false;
                    var timer=System.Diagnostics.Stopwatch.StartNew();
                    Until(()=>timer.ElapsedMilliseconds>500,"message pump");
                    Check(!Proof(d).Contains("#34119"),"obsolete result applied");
                }
            });
            Case("SeparateDraftAndSave",delegate {
                var slot=new SaveSession(TempSlot(early));
                slot.Game.Globals.Set("DAMIEN_QUEST",1);
                using(var d=View("IWDEE","DAMIEN_QUEST",slot.Game))
                {
                    Watch(d,slot,()=>true);
                    Get<Button>(d,"FlowNode2").PerformClick();
                    File.WriteAllBytes(slot.Target,done);RefreshMap(d);
                    Check(Proof(d).Contains("#34119") && !Get<Button>(d,"FlowPlan").Enabled &&
                        slot.Game.Globals.Find("DAMIEN_QUEST").Value==1 && slot.Game.Globals.HasChanges,"draft or version mixed");
                }
            });
            Case("ReadOnlyBoundary",delegate {
                string path=Path.ChangeExtension(TempSlot(early),"cloud");
                File.Copy(cloud,path);
                var slot=new SaveSession(path);
                using(var d=View("IWDEE","LLEW_SHIELD",slot.Game))
                {
                    Watch(d,slot,()=>true);RefreshMap(d);
                    Check(!Get<Button>(d,"FlowPlan").Enabled,"editor available");
                    File.WriteAllBytes(path,new byte[9]); RefreshMap(d);
                    Check(Sync(d).Contains("過期"),"invalid cloud");
                    File.Copy(cloud,path,true); RefreshMap(d);
                    Check(Sync(d).Contains("已同步"),"cloud retry");
                }
                using(var stream=File.Open(path,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
                    Check(stream.Length==new FileInfo(cloud).Length,"left locked");
                Check(File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(cloud)),"cloud changed");
            });
            Case("VariableEntryReturn",delegate {
                var settings=new Preferences();
                var slot=new SaveSession(TempSlot(With("HELPMINSC",1).Bytes));
                using(var host=new Form {ShowInTaskbar=false,ClientSize=new Size(1140,720)})
                using(var world=new WorldStateView(settings){Dock=DockStyle.Fill})
                {
                    host.Controls.Add(world);host.Show();
                    world.SetContext(GameProfile.All.Single(g=>g.Id=="BGEE"),slot,null);
                    var search=Get<TextBox>(world,"GlobalSearch");
                    search.Text="HELPMINSC";
                    Exception failed=null;
                    host.BeginInvoke((Action)delegate {
                        var d=(QuestFlowDialog)Application.OpenForms["QuestFlowDialog"];
                        try
                        {
                            Check(d!=null && d.Selection.Key=="HELPMINSC" && Box(d,"Mode").SelectedIndex==5,"entry selection");
                            Get<Button>(d,"OpenFlowRecord").PerformClick();
                        }
                        catch(Exception ex) {failed=ex;if(d!=null) d.Close();}
                    });
                    Get<Button>(world,"GlobalGuide").PerformClick();
                    Application.DoEvents();
                    Check(failed==null && Get<TabControl>(world,"WorldPages").SelectedIndex==0 &&
                        search.Text=="HELPMINSC" && Get<TextBox>(world,"GlobalName").Text=="HELPMINSC","variable return "+failed);
                }
            });
            Case("CampaignCompanionReset",delegate {
                using(var d=View("BGEE",null))
                {
                    Pick(d,"Mode","夥伴");Pick(d,"Subject","MKHIIN");
                    Box(d,"Book").SelectedIndex=1;
                    Check(Box(d,"Subject").SelectedIndex==0 && List(d).Items.Count>0,"stale companion");
                }
            });
            Case("CheckNpcAvailability",delegate {
                var s=With("NYM_SHIELD",1);s.Globals.Set("NYM_TIMER",1);s.Globals.Set("SPRITE_IS_DEADNYM",1);
                using(var d=View("IWDEE","NYM_SHIELD",SaveData.Parse(s.Bytes)))
                {
                    Get<Button>(d,"FlowNode4").PerformClick();
                    Check(Proof(d).Contains("死亡"),"missing availability warning");
                }
            });
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern IntPtr SendMessage(IntPtr window,int message,IntPtr key,IntPtr flags);
        static void IntegrationCases()
        {
            Case("UnmatchedVariableCount",delegate {
                using(var d=View("BGEE","HELPMINSC"))
                {
                    Pick(d,"Mode","變數");Pick(d,"Subject","HELPMINSC");
                    Get<TextBox>(d,"FlowSearch").Text="ZZZZ_NOT_THE_SELECTED_VARIABLE";
                    Check(d.Selection==null && Get<TextBox>(d,"FlowKey").Text=="" &&
                        d.Controls.Find("FlowTotals",true).OfType<Label>().Any(x=>x.Text.Contains("0 個代碼")),"spurious match");
                }
            });
            Case("SpeakerAndSavedStats",delegate {
                foreach(bool same in new[]{false,true})
                {
                    var s=With("DRUNK_QUEST",0);
                    foreach(var a in s.Actors) {a.Intelligence=10;a.Charisma=10;}
                    s.Actors[0].Intelligence=16;s.Actors[same ? 0 : 1].Charisma=15;
                    var copy=SaveData.Parse(s.Bytes);
                    copy.Actors[0].Charisma=same ? 10 : 15;
                    using(var d=View("IWDEE","DRUNK_QUEST",copy))
                    {
                        Get<TextBox>(d,"FlowSearch").Text="DRUNK_QUEST";
                        Box(d,"Gate").SelectedIndex=same ? 1 : 2;
                        Check(List(d).Items.Count>0 && Get<Button>(d,"FlowNode5").AccessibleName.Contains("S2/R11"),"speaker proof");
                        Get<Button>(d,"FlowNode5").PerformClick();
                        Check(Proof(d).Contains(same ? "下一步條件  符合" : "下一步條件  不符合"),"assembled across speakers or draft");
                    }
                }
            });
            Case("CoffinNotFarewell",delegate {
                using(var d=View("IWDEE","SPAWN_ERRIS",With("SPAWN_ERRIS",1)))
                {
                    Get<TextBox>(d,"FlowSearch").Text="SPAWN_ERRIS";
                    Pick(d,"Trigger","已觸發");
                    Check(d.Selection!=null && Proof(d).Contains("道別"),"coffin");
                    Pick(d,"Outcome","已完成");Check(d.Selection==null,"false farewell");
                }
            });
            Case("KeyboardAndLanguage",delegate {
                using(var d=View("IWDEE","DAMIEN_QUEST",With("DAMIEN_QUEST",2,34119,2)))
                {
                    var steps=Box(d,"Step");
                    steps.Focus();SendMessage(steps.Handle,0x100,(IntPtr)Keys.Down,IntPtr.Zero);
                    Check(d.Selection.Value==2 && Proof(d).Contains("#34119"),"keyboard");
                    var chosen=d.Selection;
                    Pick(d,"Trigger","已觸發");
                    Get<ComboBox>(d,"UiLanguage").SelectedIndex=1;
                    Check(d.Selection==chosen && Box(d,"Trigger").Text=="Triggered" && Proof(d).Contains("Gaspar"),"translation lost selection");
                }
            });
            Case("SnapshotCoalescing",delegate {
                var slot=new SaveSession(TempSlot(With("DAMIEN_QUEST",0,34144,1).Bytes));
                using(var d=View("IWDEE","DAMIEN_QUEST",slot.Game))
                {
                    Watch(d,slot,()=>true);
                    var snapshot=typeof(QuestFlowDialog).GetProperty("Snapshot",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
                    var first=snapshot.GetValue(d,null);
                    RefreshMap(d);RefreshMap(d);
                    Check(snapshot.GetValue(d,null)==first,"unnecessary read");
                    Get<Button>(d,"FlowNode2").PerformClick();
                    File.WriteAllBytes(slot.Target,With("DAMIEN_QUEST",2,34119,2).Bytes);
                    Get<Button>(d,"FlowRefresh").PerformClick();
                    Get<Button>(d,"FlowRefresh").PerformClick();
                    File.WriteAllBytes(slot.Target,With("DAMIEN_QUEST",1).Bytes);
                    Until(()=>Sync(d).Contains("已同步"),"coalescing");
                    Check(!Proof(d).Contains("#34119") && ((SaveSession)snapshot.GetValue(d,null)).Game.Globals.Find("DAMIEN_QUEST").Original==1,"superseded read");
                }
            });
            Case("AllCampaigns",delegate {
                foreach(string game in new[]{"BGEE","BG2EE","IWDEE"})
                using(var d=View(game,null))
                {
                    var all=List(d).Items.Cast<QuestFlow>().ToArray();
                    var classified=new HashSet<QuestFlow>();
                    foreach(int n in new[]{1,2,4})
                    {
                        Box(d,"Mode").SelectedIndex=n;
                        foreach(QuestFlow f in List(d).Items) Check(classified.Add(f),"duplicate category");
                    }
                    int imports=game=="BG2EE" ? 13 : 0;
                    Check(classified.Count==all.Length-imports,game+" classification "+classified.Count+"/"+all.Length);
                    if(imports>0)
                    {
                        Box(d,"Mode").SelectedIndex=6;
                        foreach(QuestFlow f in List(d).Items) Check(classified.Add(f),"duplicate import");
                    }
                    Check(classified.SetEquals(all),game+" incomplete directory");
                    Console.WriteLine("COVERAGE "+game+" "+classified.Count+"/"+all.Length);
                }
            });
            Case("TimedCollectionLocator",delegate {
                var save=With("LLEW_SHIELD",1);save.Globals.Set("LLEW_TIMER",1);
                using(var d=View("IWDEE","LLEW_SHIELD",SaveData.Parse(save.Bytes)))
                {
                    Get<Button>(d,"FlowLocate").PerformClick();
                    Check(d.Selection.Value==2,"old commission obscures eligible action");
                }
            });
        }

        static void CheckGuidePreview(bool moved)
        {
            var slot=new SaveSession(TempSlot(moved ? With("DAMIEN_QUEST",0,34144,1).Bytes : With("DAMIEN_QUEST",2,34119,2).Bytes));
            slot.Game.Globals.Set("DAMIEN_QUEST",1);
            using(var host=new Form {ShowInTaskbar=false,ClientSize=new Size(1140,720)})
            using(var world=new WorldStateView(new Preferences()){Dock=DockStyle.Fill})
            using(var timer=new Timer{Interval=70})
            {
                host.Controls.Add(world);host.Show();
                world.SetContext(GameProfile.All.Single(g=>g.Id=="IWDEE"),slot,ResourceCatalog.Open(install,"en_US"));
                typeof(WorldStateView).GetField("index",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(world,index);
                Get<TabControl>(world,"WorldPages").SelectedIndex=1;
                int stage=0; Exception failure=null;
                var deadline=DateTime.UtcNow.AddSeconds(20);
                timer.Tick+=delegate {
                    var active=Application.OpenForms.Cast<Form>().LastOrDefault(f=>f.Modal && f.Visible);
                    if(active==null) return;
                    try
                    {
                        Check(DateTime.UtcNow<deadline,"guide timeout");
                        if(stage==0)
                        {
                            if(!Sync(active).Contains("已同步")) return;
                            if(moved)
                            {
                                timer.Stop();
                                File.WriteAllBytes(slot.Target,With("DAMIEN_QUEST",2,34119,2).Bytes);
                                RefreshMap(active);
                                Check(Sync(active).Contains("編輯基準已變更"),"external update not observed");
                                timer.Start();
                            }
                            Get<TextBox>(active,"FlowSearch").Text="DAMIEN_QUEST";
                            Get<Button>(active,"FlowNode2").PerformClick();
                            stage++;
                            Get<Button>(active,"FlowGuide").PerformClick();
                        }
                        else if(stage==1)
                        {
                            var detail=Get<TextBox>(active,"GuideDetail").Text;
                            Check(detail.StartsWith("已存進度") && detail.Contains("#34119") && detail.Contains("草稿預覽"),"preview obscures stored result");
                            Check(detail.Contains("已存　2") && detail.Contains("草稿　1"),"guide saved/draft mismatch");
                            var grid=Get<DataGridView>(active,"GuideRows");
                            Check((string)grid[3,0].Value=="2" && (string)grid[4,0].Value=="1","guide grid mismatch");
                            Get<ComboBox>(active,"GuideFilter").SelectedIndex=4;
                            Check(grid.RowCount==3,"draft filter dropped changes");
                            stage++;
                            active.Close();
                        }
                        else {stage++;timer.Stop();active.Close();}
                    }
                    catch(Exception ex){failure=ex;timer.Stop();foreach(var f in Application.OpenForms.Cast<Form>().Where(f=>f.Modal).ToArray())f.DialogResult=DialogResult.Cancel;}
                };
                timer.Start();Get<Button>(world,"StoryFlow").PerformClick();
                if(failure!=null) throw failure;
                Check(stage==3,"guide round trip");
            }
        }

        static void ReviewCases()
        {
            Case("NoLockConflict",delegate {
                var slot=new SaveSession(TempSlot(With("DAMIEN_QUEST",0,34144,1).Bytes));
                slot.Game.Globals.Set("DAMIEN_QUEST",1);
                using(var d=View("IWDEE","DAMIEN_QUEST",slot.Game))
                {
                    Watch(d,slot,()=>true);
                    int changes=0;d.SourceChanged+=delegate {changes++;};
                    using(var held=File.Open(slot.Target,FileMode.Open,FileAccess.ReadWrite,FileShare.None)) RefreshMap(d);
                    RefreshMap(d);
                    Check(changes==0 && Sync(d).Contains("已同步"),"lock caused editor conflict");
                }
            });
            Case("AbsentVariableStillPinned",delegate {
                var slot=new SaveSession(TempSlot(With("MOD_UNKNOWN",17).Bytes));
                using(var d=View("BGEE",null,slot.Game))
                {
                    Watch(d,slot,()=>true);
                    Pick(d,"Mode","變數");Pick(d,"Subject","MOD_UNKNOWN");
                    File.WriteAllBytes(slot.Target,sample);RefreshMap(d);
                    Check(d.Selection==null && Get<TextBox>(d,"FlowKey").Text=="MOD_UNKNOWN" &&
                        Get<TextBox>(d,"FlowValues").Text.Contains("未記錄"),"silently switched variable");
                }
            });
            Case("SavedAdviceBeforePreview",delegate { CheckGuidePreview(false); });
            Case("GuideAfterSync",delegate { CheckGuidePreview(true); });
            Case("FirstReadLocked",delegate {
                var slot=new SaveSession(TempSlot(With("DAMIEN_QUEST",2,34119,2).Bytes));
                using(var d=View("IWDEE","DAMIEN_QUEST",slot.Game))
                {
                    Get<Button>(d,"FlowNode2").PerformClick();
                    using(var held=File.Open(slot.Target,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
                    {
                        typeof(QuestFlowDialog).GetMethod("Watch",System.Reflection.BindingFlags.NonPublic|
                            System.Reflection.BindingFlags.Instance).Invoke(d,new object[]{slot,(Func<bool>)(()=>true)});
                        Until(()=>!Sync(d).Contains("更新中"),"first check");
                        Check(!Proof(d).Contains("#34119") && !Proof(d).Contains("已完成") &&
                            Sync(d).Contains("未能讀取") && !Get<Button>(d,"FlowLocate").Enabled,"first failure showed old evidence");
                        Pick(d,"Trigger","已觸發");
                        Check(List(d).Items.Count==0,"first failure made a positive match");
                        Box(d,"Trigger").SelectedIndex=0;
                    }
                    RefreshMap(d);
                    Get<TextBox>(d,"FlowSearch").Text="DAMIEN_QUEST";
                    Pick(d,"Trigger","已觸發");
                    Check(Proof(d).Contains("#34119"),"same snapshot did not recover");
                }
            });
            Case("DraftColumnParity",delegate {
                var slot=new SaveSession(TempSlot(With("DAMIEN_QUEST",0,34144,1).Bytes));
                slot.Game.Globals.Set("DAMIEN_QUEST",1);
                using(var d=View("IWDEE","DAMIEN_QUEST",slot.Game))
                {
                    Watch(d,slot,()=>true);
                    File.WriteAllBytes(slot.Target,With("DAMIEN_QUEST",2,34119,2).Bytes);
                    RefreshMap(d);
                    Pick(d,"Scope","有草稿變更");
                    Check(List(d).Items.Count==1 && Get<Button>(d,"FlowNode2").AccessibleName.Contains("0 → 1"),"draft vanished");
                    Get<Button>(d,"FlowNode2").PerformClick();
                    Check(Proof(d).Contains("#34119") && Get<TextBox>(d,"FlowValues").Text.Contains("草稿　1"),"version mix");
                }
            });
            Case("QuestWithoutAggregate",delegate {
                // The shipped Minsc map now has a task rule. A separate,
                // unregistered map with the same steps must still fall back.
                var original=QuestFlow.For("BGEE").Single(f=>f.Steps[0].Key=="HELPMINSC");
                var other=new QuestFlow(original.Book,original.Title,original.Summary,original.Steps);
                using(var d=View("BGEE","HELPMINSC",With("HELPMINSC",1),false,new[]{other}))
                {
                    Get<TextBox>(d,"FlowSearch").Text="HELPMINSC";
                    Pick(d,"Level","任務");Pick(d,"Trigger","已觸發");
                    Check(d.Selection!=null && d.Selection.Value==1 && Proof(d).Contains("節點摘要"),"missing fallback");
                }
            });
            Case("RegisteredQuestWithoutIndex",delegate {
                using(var d=View("BGEE","HELPMINSC",With("HELPMINSC",1)))
                {
                    Get<TextBox>(d,"FlowSearch").Text="HELPMINSC";
                    Pick(d,"Level","任務");
                    Check(d.Selection!=null && !Proof(d).Contains("節點摘要") && Proof(d).Contains("待核對") &&
                        !Get<Button>(d,"FlowNextHint").Enabled,"unverified task received a suggestion");
                }
            });
            Case("PersonWindowReturn",delegate {
                var settings=new Preferences();
                var slot=new SaveSession(TempSlot(With("DAMIEN_QUEST",0,34144,1).Bytes));
                using(var host=new Form {ShowInTaskbar=false,ClientSize=new Size(1140,720)})
                using(var world=new WorldStateView(settings){Dock=DockStyle.Fill})
                using(var timer=new Timer{Interval=50})
                {
                    host.Controls.Add(world);host.Show();
                    world.SetContext(GameProfile.All.Single(g=>g.Id=="IWDEE"),slot,null);
                    Get<TabControl>(world,"WorldPages").SelectedIndex=1;
                    Exception failure=null;
                    int stage=0;
                    var deadline=DateTime.UtcNow.AddSeconds(20);
                    timer.Tick+=delegate {
                        var form=Application.OpenForms.Cast<Form>().LastOrDefault(f=>f.Modal && f.Visible);
                        if(form==null) return;
                        try
                        {
                            Check(DateTime.UtcNow<deadline,"modal timeout");
                            if(stage==0)
                            {
                                Pick(form,"Mode","人物");Pick(form,"Subject","GASPAR");
                                Get<TextBox>(form,"FlowSearch").Text="DAMIEN_QUEST";
                                Get<Button>(form,"FlowNode2").PerformClick();
                                stage++; Get<Button>(form,"FlowPeople").PerformClick();
                            }
                            else if(stage==1)
                            {
                                Check(Get<TextBox>(form,"ProfileId").Text=="SPRITE_IS_DEADGASPAR","wrong person");
                                stage++;Get<Button>(form,"ProfileAllFlows").PerformClick();
                            }
                            else
                            {
                                Check(Box(form,"Subject").Text.Contains("GASPAR") && ((QuestFlowDialog)form).Selection.Value==2 &&
                                    Get<TextBox>(form,"FlowSearch").Text=="DAMIEN_QUEST","lost position");
                                timer.Stop();stage++;form.Close();
                            }
                        }
                        catch(Exception ex){failure=ex;timer.Stop();form.DialogResult=DialogResult.Cancel;}
                    };
                    timer.Start();
                    Get<Button>(world,"StoryFlow").PerformClick();
                    if(failure!=null) throw failure;
                    Check(stage==3,"incomplete modal trip");
                }
            });
        }

        static void Pack(string path,byte[] gam,byte[] sav)
        {
            using(var file=File.Create(path))
            using(var zip=new ZipArchive(file,ZipArchiveMode.Create))
            {
                using(var g=zip.CreateEntry("BALDUR.GAM",CompressionLevel.NoCompression).Open()) g.Write(gam,0,gam.Length);
                using(var s=zip.CreateEntry("BALDUR.SAV",CompressionLevel.NoCompression).Open()) s.Write(sav,0,sav.Length);
            }
        }
        static void FileCases(string cloud)
        {
            byte[] sav;
            using(var source=ZipFile.OpenRead(cloud))
            using(var stream=source.Entries.Single(e=>e.FullName.ToUpperInvariant()=="BALDUR.SAV").Open())
            using(var output=new MemoryStream()) {stream.CopyTo(output);sav=output.ToArray();}
            Case("SameStampCloud",delegate {
                string path=Path.ChangeExtension(TempSlot(sample),"cloud");
                Pack(path,With("DAMIEN_QUEST",0,34144,1).Bytes,sav);
                long size=new FileInfo(path).Length;
                var timestamp=File.GetLastWriteTimeUtc(path);
                var slot=new SaveSession(path);
                using(var d=View("IWDEE","DAMIEN_QUEST",slot.Game,true))
                {
                    Watch(d,slot,()=>true);
                    Get<Button>(d,"FlowNode2").PerformClick();
                    Pack(path,With("DAMIEN_QUEST",2,34119,2).Bytes,sav);
                    File.SetLastWriteTimeUtc(path,timestamp);
                    Check(new FileInfo(path).Length==size,"cloud fixture lengths differ");
                    RefreshMap(d);Check(Proof(d).Contains("#34119"),"cloud hash missed");
                }
            });
            Case("OnlyArchiveChanged",delegate {
                string path=TempSlot(sample),archive=Path.ChangeExtension(path,"sav");
                File.WriteAllBytes(archive,System.Text.Encoding.ASCII.GetBytes("SAV V1.0"));
                var slot=new SaveSession(path);
                using(var d=View("IWDEE","DAMIEN_QUEST",slot.Game))
                {
                    Watch(d,slot,()=>true);
                    File.WriteAllBytes(archive,sav);
                    RefreshMap(d);
                    Check(d.Snapshot!=slot && Sync(d).Contains("編輯基準已變更") && !d.Snapshot.ContentChanged() &&
                        File.ReadAllBytes(path).SequenceEqual(sample),"archive-only change missed");
                }
            });
            Case("ResettableZero",delegate {
                using(var d=View("BGEE","TIAXFIGHT",With("TIAXFIGHT",0)))
                {
                    Get<TextBox>(d,"FlowSearch").Text="TIAXFIGHT";
                    Pick(d,"Trigger","無法判定");Check(d.Selection!=null,"resettable flag hidden");
                    Pick(d,"Trigger","未觸發");Check(d.Selection==null,"reset confused with initial state");
                }
            });
            Case("BookLanguageMatrix",delegate {
                foreach(var game in new[]{"BGEE","BG2EE","IWDEE"})
                {
                    var elapsed=System.Diagnostics.Stopwatch.StartNew();
                    using(var d=View(game,null))
                    {
                        var language=Get<ComboBox>(d,"UiLanguage");
                        var book=Box(d,"Book");
                        for(int b=1;b<book.Items.Count;b++)
                        {
                            book.SelectedIndex=b;
                            int total=List(d).Items.Count;
                            var selected=d.Selection;
                            language.SelectedIndex=1;
                            Check(total>0 && List(d).Items.Count==total && d.Selection==selected &&
                                Box(d,"Mode").Text=="All quests" && Box(d,"Trigger").Text=="All triggers","matrix English "+game);
                            language.SelectedIndex=0;
                            Check(selected==d.Selection && Box(d,"Mode").Text=="全部任務","matrix Chinese");
                            var counts=new List<int>();
                            foreach(int kind in game=="BG2EE" ? new[]{1,2,4,6} : new[]{1,2,4})
                            {
                                Box(d,"Mode").SelectedIndex=kind;
                                counts.Add(List(d).Items.Count);
                            }
                            Check(counts.Sum()==total,"missing category "+game+" "+b);
                            Console.WriteLine("BOOK "+game+" "+b+" total="+total+" main/side/companion"+(game=="BG2EE" ? "/imports" : "")+"="+String.Join("/",counts));
                            Box(d,"Mode").SelectedIndex=0;
                        }
                        Console.WriteLine("MATRIX "+game+" ms "+elapsed.ElapsedMilliseconds);
                    }
                }
            });
            Case("SingleChain",delegate {
                using(var d=View("IWDEE","LLEW_SHIELD"))
                    Check(!Box(d,"Branch").Enabled && Box(d,"Step").Items.Count==4,"linear path has fake branches");
            });
        }

        [STAThread]
        static int Main(string[] args)
        {
            AppDomain.CurrentDomain.UnhandledException+=delegate(object sender,UnhandledExceptionEventArgs e) {
                var error=e.ExceptionObject as Exception;
                Console.WriteLine("UNHANDLED "+error.GetType().Name+" "+error.Message+" "+error.StackTrace);
            };
            int phase;
            if(args.Length<3 || args.Length>4 || !Int32.TryParse(args[2],out phase) || phase<1 || phase>6 ||
                (args.Length==4 && !(args[3]=="sync" && phase>=3 || args[3]=="extras" && phase>=4)))
                throw new ArgumentException("GuideQueryChecks <4.cloud copy> <IWDEE install> <phase 1-6> [sync|extras]");
            sample=Slot.ReadGam(args[0]); install=args[1];
            if(args.Length==3) DirectoryCases();
            if(args.Length>3) index=WorldReferences.Load(install,"en_US");
            else if(phase>=2) ProgressCases();
            if(args.Length==3 && phase>=2) GuardCases();
            if(phase>=3 && (args.Length==3 || args[3]=="sync")) SyncCases(args[0]);
            if(phase>=4) IntegrationCases();
            if(phase>=5) ReviewCases();
            if(phase>=6) FileCases(args[0]);
            return failures;
        }
    }
}
