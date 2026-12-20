using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal static class BranchDiagnosisChecks
    {
        const string Common="BD_HAVE_SOD", Sword="BD_SOD_IMPORT_01", Hammer="BD_SOD_IMPORT_02";
        static void Need(bool ok,string message) { if(!ok) throw new Exception(message); }
        static T Get<T>(Control parent,string name) where T:Control
        {
            var item=parent.Controls.Find(name,true).OfType<T>().SingleOrDefault();
            Need(item!=null,"Missing "+name);
            return item;
        }
        static string Fixture(string folder,string name,byte[] bytes)
        {
            var path=Path.Combine(Directory.CreateDirectory(Path.Combine(folder,name)).FullName,"BALDUR.GAM");
            File.WriteAllBytes(path,bytes);
            return path;
        }

        static void InModal(Form host,string button,string name,Action<Form> action)
        {
            var trigger=Get<Button>(host,button);
            Need(trigger.Enabled && trigger.Visible,"Unavailable "+button);
            Exception failure=null;
            bool seen=false;
            using(var timer=new Timer {Interval=35})
            {
                timer.Tick+=delegate {
                    var window=Application.OpenForms.Cast<Form>().LastOrDefault(w=>w.Visible && w.Modal && w!=host);
                    if(window==null || window.Owner!=host) return;
                    timer.Stop();
                    seen=true;
                    try { Need(window.Name==name,"Unexpected "+window.Name); action(window); }
                    catch(Exception e) {failure=e;}
                    finally { if(window.Visible) window.Close(); }
                };
                timer.Start();
                trigger.PerformClick();
                var end=DateTime.UtcNow.AddSeconds(65);
                while(!seen && DateTime.UtcNow<end)
                {
                    Application.DoEvents();
                    System.Threading.Thread.Sleep(10);
                }
            }
            if(failure!=null) throw failure;
            Need(seen,"Did not open "+name);
        }

        static string Cell(DataGridView grid,string key,int column)
        {
            return (string)grid.Rows.Cast<DataGridViewRow>().Single(r=>String.Equals((string)r.Tag,key,
                StringComparison.OrdinalIgnoreCase)).Cells[column].Value;
        }
        static void Select(ComboBox choices,string text)
        {
            var choice=choices.Items.Cast<object>().Single(i=>i.ToString().IndexOf(text,StringComparison.OrdinalIgnoreCase)>=0);
            choices.SelectedItem=choice;
        }

        static void Check(Form host,WorldStateView world,string[] args,string folder)
        {
            var data=SaveData.Parse(Slot.ReadGam(args[0]));
            data.Globals.Set(Common,1);
            data.Globals.Set(Sword,1);
            data.Globals.Set(Hammer,0);
            var path=Fixture(folder,"000000021-武器",data.Bytes);
            var session=new SaveSession(path);
            var other=Fixture(folder,"000000022-未記錄",Slot.ReadGam(args[0]));
            var catalog=ResourceCatalog.Open(args[2],"zh_CN");
            world.SetContext(GameProfile.All[1],session,catalog);
            world.SetComparison(other);
            var saved=File.ReadAllBytes(path);
            Get<TabControl>(host,"WorldPages").SelectedIndex=2;
            Get<TextBox>(host,"StorySearch").Text=Common;
            Action<Action<Form>> show=check=>InModal(host,"StoryFlow","QuestFlowDialog",map=>{
                var chart=Get<Panel>(map,"FlowChart");
                var node=chart.Controls.OfType<Button>().Single(b=>b.AccessibleName.Contains("虛空之劍和虛空之錘"));
                node.PerformClick();
                var title=Get<Label>(map,"FlowStepTitle").Text;
                InModal(map,"FlowDiagnosis","BranchDiagnosis",check);
                if(map.Visible && map.DialogResult==DialogResult.None)
                    Need(Get<Label>(map,"FlowStepTitle").Text==title && Get<Button>(map,"FlowSources").Enabled &&
                        Get<TextBox>(map,"FlowDetail").Text.Contains("本機有此引用"),"Lost original step or loaded index: "+
                        Get<Button>(map,"FlowSources").Enabled+" "+Get<TextBox>(map,"FlowDetail").Text);
            });
            // First entry starts the scan. Repeat while the main page is already scanning.
            show(dialog=>Need(Get<ComboBox>(dialog,"DiagnosisLocations").Items.Count==2,"Initial diagnosis scan"));
            Discovery(host,world,session,catalog,args[1]);
            Get<TabControl>(host,"WorldPages").SelectedIndex=2;
            Guides(host,world,folder,session,catalog,args);
            world.SetContext(GameProfile.All[1],session,catalog);
            world.SetComparison(other);
            Get<TextBox>(host,"StorySearch").Text=Common;
            Get<TabControl>(host,"WorldPages").SelectedIndex=0;
            Get<Button>(host,"ScanGlobals").PerformClick();
            Get<TabControl>(host,"WorldPages").SelectedIndex=2;
            show(dialog=>{
                dialog.Size=dialog.MinimumSize;
                var choices=Get<ComboBox>(dialog,"DiagnosisLocations");
                var list=Get<DataGridView>(dialog,"DiagnosisRows");
                var result=Get<Label>(dialog,"DiagnosisSummary");
                var filter=Get<ComboBox>(dialog,"DiagnosisFilter");
                Need(list.ReadOnly && choices.Items.Count==2,"Mixed AR0808 branches");
                Select(choices,"腳本條件 8");
                Need(list.RowCount==2 && Cell(list,Sword,3).StartsWith("符合") && Cell(list,Common,3).StartsWith("符合") &&
                    Cell(list,Sword,4).Contains("無法判定"),"Sword requires both flags, missing comparison must stay unknown");
                Need(Get<TextBox>(dialog,"DiagnosisActions").Text.Contains("設為 2"),"Postcondition missing");
                Select(choices,"腳本條件 9");
                Need(list.RowCount==2 && Cell(list,Hammer,3).StartsWith("不符合") && Cell(list,Common,3).StartsWith("符合") &&
                    result.Text.Contains("不符合 1"),"Only the hammer flag is unsatisfied");
                Need((string)list.CurrentRow.Tag==Hammer && Get<TextBox>(dialog,"DiagnosisDetail").Text.Contains(Hammer),
                    "Select the blocking condition first, not the satisfied prerequisite");
                filter.SelectedItem="不符合";
                Need(list.RowCount==1 && (string)list.CurrentRow.Tag==Hammer &&
                    Get<TextBox>(dialog,"DiagnosisDetail").Text.Contains(Hammer),"Filtered to wrong cause");
                Application.DoEvents();
                Need(list.DisplayedRowCount(false)>0 && list.Width>650,"Minimum size hides evidence");
                using(var image=new Bitmap(dialog.Width,dialog.Height))
                {
                    dialog.DrawToBitmap(image,new Rectangle(Point.Empty,dialog.Size));
                    image.Save(Path.Combine(args[1],"DiagnosisSmall.png"));
                }
                Select(choices,"腳本條件 8");
                Need(list.RowCount==0 && !Get<TextBox>(dialog,"DiagnosisDetail").Text.Contains(Hammer),"Stale filtered row");
            });
            session.Game.Globals.Set(Hammer,1);
            session.Game.Globals.Remove(Common);
            var index=(WorldReferences)typeof(WorldStateView).GetField("index",
                System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(world);
            Func<string,WorldEntry> lookup=k=>new WorldEntry(k,session.Game.Globals.Find(k),null,true,catalog);
            int opened=0;
            using(var refs=new ReferenceDialog(host.Font,index,lookup(Common),"test",null,lookup,
                (form,owner)=>{opened++; return DialogResult.Cancel;},k=>null,null,catalog,session.Game.Globals))
            {
                refs.Shown+=delegate {
                    Get<Button>(refs,"CloseReferences").PerformClick();
                    Get<Button>(refs,"DiagnoseReference").PerformClick();
                    refs.Close();
                };
                refs.ShowDialog(host);
            }
            Need(opened==0,"Late diagnosis reopened a cancelled reference");
            using(var refs=new ReferenceDialog(host.Font,index,lookup(Common),"test",null,lookup,
                (form,owner)=>{opened++; return DialogResult.Cancel;},k=>null,null,catalog,session.Game.Globals))
            {
                refs.StillCurrent=()=>false;
                refs.Shown+=delegate {
                    Get<Button>(refs,"DiagnoseReference").PerformClick();
                    refs.Close();
                };
                refs.ShowDialog(host);
            }
            Need(opened==0,"Diagnosis opened after losing the session");
            var draft=(byte[])session.Game.Bytes.Clone();
            show(dialog=>{
                var choices=Get<ComboBox>(dialog,"DiagnosisLocations");
                Select(choices,"腳本條件 9");
                var list=Get<DataGridView>(dialog,"DiagnosisRows");
                Need(Cell(list,Hammer,2).StartsWith("不符合") && Cell(list,Hammer,3).StartsWith("符合") &&
                    Cell(list,Common,2).StartsWith("符合") && Cell(list,Common,3).Contains("無法判定") &&
                    Cell(list,Common,3).Contains("待刪除"),"Draft, saved and delete were mixed");
                world.SetComparison(null);
                Need(dialog.DialogResult==DialogResult.Cancel,"Stale diagnosis after comparison change");
            });
            Need(session.Game.Bytes.SequenceEqual(draft) && saved.SequenceEqual(File.ReadAllBytes(path)) &&
                File.ReadAllBytes(other).SequenceEqual(Slot.ReadGam(args[0])),"Changed a draft, target or comparison");
            var duplicate=(byte[])saved.Clone();
            System.Text.Encoding.ASCII.GetBytes(Sword).CopyTo(duplicate,SaveData.Parse(saved).Globals.Find(Hammer).Offset);
            const System.Reflection.BindingFlags priv=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            var field=typeof(WorldStateView).GetField("index",priv);
            var completed=(WorldReferences)field.GetValue(world);
            field.SetValue(world,null);
            world.SetContext(GameProfile.All[1],new SaveSession(Fixture(folder,"000000023-重名",duplicate)),catalog);
            Get<TabControl>(host,"WorldPages").SelectedIndex=0;
            Get<TextBox>(host,"GlobalSearch").Text=Sword;
            var original=Get<DataGridView>(host,"GlobalList");
            Need(original.RowCount==2,"Missing duplicate fixture");
            original.CurrentCell=original.Rows[1].Cells[1];
            InModal(host,"DiscoverStories","StoryDiscovery",dialog=>Need(dialog.Visible,"Missing discovery"));
            Need(original.CurrentCell.RowIndex==1 && original.CurrentCell.ColumnIndex==1,"Discovery moved the second duplicate");
            Console.WriteLine("PASS discovery preserved second duplicate and column");
            field.SetValue(world,completed);
            Get<TabControl>(host,"WorldPages").SelectedIndex=2;
            Get<TextBox>(host,"StorySearch").Text=Common;
            show(dialog=>{
                Select(Get<ComboBox>(dialog,"DiagnosisLocations"),"腳本條件 8");
                var list=Get<DataGridView>(dialog,"DiagnosisRows");
                Need(!list.Columns[4].Visible && Cell(list,Sword,3).Contains("無法判定") &&
                    Cell(list,Sword,3).Contains("無法判讀"),"Duplicate flag treated as an integer or comparison leaked");
                world.SetContext(GameProfile.All[1],session,catalog);
                Need(dialog.DialogResult==DialogResult.Cancel,"Old diagnosis survived target switch");
            });
            Console.WriteLine("PASS AR0808 8/9 isolated locations, saved/draft/comparison, pending delete, duplicate, filters, pending scan and stale/late open");
            CheckPlans(host,world,args,folder,session,catalog);
            world.SetContext(GameProfile.All[1],session,catalog);
            var tabs=Get<TabControl>(host,"WorldPages");
            tabs.SelectedIndex=0;
            field.SetValue(world,null);
            world.SetContext(GameProfile.All[1],new SaveSession(path),catalog);
            var search=Get<TextBox>(host,"GlobalSearch");
            var edit=Get<Button>(host,"EditGlobal");
            search.Text="DESTROYC6GUARD";
            Need(!edit.Enabled && search.Text.Length>0,"Expected an unindexed variable without a selection");
            InModal(host,"DiscoverStories","StoryDiscovery",dialog=>{
                Get<TextBox>(dialog,"DiscoverySearch").Text=search.Text;
                Need(Get<ListBox>(dialog,"DiscoveryList").Items.Count>0,"First scan missing");
            });
            Need(!edit.Enabled && Get<DataGridView>(host,"GlobalList").RowCount==0 && field.GetValue(world)==null,
                "Discovery promoted a candidate to editor selection");
            field.SetValue(world,completed);
            InModal(host,"DiscoverStories","StoryDiscovery",dialog=>{
                world.SetContext(GameProfile.All[1],new SaveSession(path),catalog);
                Need(dialog.DialogResult==DialogResult.Cancel,"Stale discovery after switching slot");
            });
            var task=new System.Threading.Tasks.TaskCompletionSource<WorldReferences>();
            field.SetValue(world,null);
            typeof(WorldStateView).GetField("pendingIndex",priv).SetValue(world,task.Task);
            bool late=false;
            using(var timeout=new Timer {Interval=20})
            {
                timeout.Tick+=delegate {
                    var stale=Application.OpenForms.Cast<Form>().FirstOrDefault(f=>f.Name=="StoryDiscovery");
                    if(stale!=null) {late=true;stale.Close();}
                };
                timeout.Start();
                Get<Button>(host,"DiscoverStories").PerformClick();
                tabs.SelectedIndex=2;
                tabs.SelectedIndex=0;
                task.SetResult(completed);
                var end=DateTime.UtcNow.AddSeconds(5);
                while(!Get<Button>(host,"DiscoverStories").Enabled && DateTime.UtcNow<end) Application.DoEvents();
            }
            Need(field.GetValue(world)==null && Get<Button>(host,"DiscoverStories").Enabled && !late,"Discovery reopened after leaving the tab");
            world.SetContext(GameProfile.All[2],session,catalog);
            Need(!Get<Button>(host,"DiscoverStories").Visible,"Discovery on an unsupported game");
            Console.WriteLine("PASS discovery auto-scan, DESTROYC6GUARD remains unselected, full SPRITE_IS_DEADNOBLEORDER, slot switch, late A-B-A and unsupported game");
        }

        static void Discovery(Form host,WorldStateView world,SaveSession session,ResourceCatalog catalog,string folder)
        {
            var pages=Get<TabControl>(host,"WorldPages");
            pages.SelectedIndex=0;
            const System.Reflection.BindingFlags priv=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            var index=(WorldReferences)typeof(WorldStateView).GetField("index",priv).GetValue(world);
            var failures=typeof(WorldReferences).GetField("failureCount",priv);
            object old=failures.GetValue(index);
            failures.SetValue(index,1);
            var bytes=(byte[])session.Game.Bytes.Clone();
            var key=Get<TextBox>(host,"GlobalName").Text;
            try
            {
                InModal(host,"DiscoverStories","StoryDiscovery",dialog=>{
                    dialog.Size=dialog.MinimumSize;
                    var kind=Get<ComboBox>(dialog,"DiscoveryKind");
                    var list=Get<ListBox>(dialog,"DiscoveryList");
                    var query=Get<TextBox>(dialog,"DiscoverySearch");
                    var detail=Get<TextBox>(dialog,"DiscoveryDetail");
                    Need(Get<Label>(dialog,"DiscoveryScope").Text.Contains("索引不完整") && detail.ReadOnly,"Missing partial warning");
                    var source=Get<ComboBox>(dialog,"DiscoverySource");
                    Select(source,"目前僅見生物檔");
                    Need(list.Items.Count>0 && detail.Text.Contains("目前僅見生物檔") &&
                        detail.Text.Contains("可能遺漏"),"Partial scan overstated CRE-only evidence");
                    kind.SelectedIndex=1;
                    Need(list.Items.Count==0 && detail.Text=="","CRE-only leaked into story list");
                    source.SelectedIndex=0;
                    var known=StoryCatalog.Story("BG2EE").Select(r=>r.Key);
                    int expected=index.Names.Where(n=>!n.StartsWith("SPRITE_IS_DEAD",StringComparison.OrdinalIgnoreCase))
                        .Except(known,StringComparer.OrdinalIgnoreCase).Count();
                    Need(expected>0 && expected==list.Items.Count,"Wrong story count "+expected+" vs "+list.Items.Count);
                    var recorded=Get<CheckBox>(dialog,"DiscoveryRecorded");
                    recorded.Checked=true;
                    Select(source,"有對話引用");
                    Need(list.Items.Count==index.Names.Where(n=>!n.StartsWith("SPRITE_IS_DEAD",StringComparison.OrdinalIgnoreCase))
                        .Except(known,StringComparer.OrdinalIgnoreCase).Count(n=>session.Game.Globals.Find(n)!=null &&
                            index.Sources(n).Any(file=>file.EndsWith(".DLG",StringComparison.OrdinalIgnoreCase))),
                        "Progress and dialogue filters did not intersect");
                    source.SelectedIndex=0;
                    Need(list.Items.Count==index.Names.Where(n=>!n.StartsWith("SPRITE_IS_DEAD",StringComparison.OrdinalIgnoreCase))
                        .Except(known,StringComparer.OrdinalIgnoreCase).Count(n=>session.Game.Globals.Find(n)!=null),
                        "Wrong progress filter");
                    recorded.Checked=false;
                    query.Text=".dlg";
                    Need(list.Items.Count>0 && detail.Text.Contains(".DLG"),"Missing DLG reference");
                    query.Text=".bcs";
                    Need(list.Items.Count>0 && detail.Text.Contains(".BCS"),"Missing BCS reference");
                    query.Text="SPRITE_IS_DEAD";
                    Need(list.Items.Count==0 && detail.Text=="","Mixed death counts or stale details");
                    kind.SelectedIndex=2;
                    query.Text="nobleorder";
                    Need(list.Items.Count>0 && detail.Text.Contains(".CRE"),"No CRE source");
                    var byScript=detail.Text;
                    query.Text="SPRITE_IS_DEADNOBLEORDER";
                    Need(list.Items.Count==1 && detail.Text==byScript,"Full death key missed the NPC");
                    using(var image=new Bitmap(dialog.Width,dialog.Height))
                    {
                        dialog.DrawToBitmap(image,new Rectangle(Point.Empty,dialog.Size));
                        image.Save(Path.Combine(folder,"DiscoverySmall.png"));
                    }
                    query.Text="";
                    Console.WriteLine("PASS Discovery BG2 story={0} NPC={1}",expected,list.Items.Count);
                });
                Need(bytes.SequenceEqual(session.Game.Bytes) && Get<TextBox>(host,"GlobalName").Text==key,"Discovery changed selection or draft");
            }
            finally { failures.SetValue(index,old); }
        }

        static void Guides(Form host,WorldStateView world,string folder,SaveSession original,ResourceCatalog catalog,string[] args)
        {
            const string key="KEEPPLOT";
            const System.Reflection.BindingFlags priv=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            var field=typeof(WorldStateView).GetField("index",priv);
            var index=(WorldReferences)field.GetValue(world);
            var failures=typeof(WorldReferences).GetField("failureCount",priv);
            object old=failures.GetValue(index);
            failures.SetValue(index,1);
            try
            {
                InModal(host,"StoryFlow","QuestFlowDialog",map=>InModal(map,"FlowGuide","QuestGuideDialog",guide=>{
                    Need(Get<Label>(guide,"GuideStatus").Text.Contains("索引不完整"),"Partial index not disclosed");
                }));
            }
            finally { failures.SetValue(index,old); }
            Console.WriteLine("PASS guide partial index warning");
            var task=new System.Threading.Tasks.TaskCompletionSource<WorldReferences>();
            field.SetValue(world,null);
            typeof(WorldStateView).GetField("pendingIndex",priv).SetValue(world,task.Task);
            InModal(host,"StoryFlow","QuestFlowDialog",map=>{
                var query=Get<TextBox>(map,"FlowSearch");
                query.Text="城內領務";
                var step=((QuestFlowDialog)map).Selection;
                var button=Get<Button>(map,"FlowGuide");
                button.PerformClick();
                Need(!button.Enabled,"No pending guide");
                query.Text="接管過場同步登記領務";
                Need(((QuestFlowDialog)map).Selection!=step,"Did not switch tasks");
                query.Text="城內領務";
                Need(((QuestFlowDialog)map).Selection==step,"Did not return to initial task");
                bool opened=false;
                using(var timer=new Timer {Interval=30})
                {
                    timer.Tick+=delegate {
                        var stale=Application.OpenForms.Cast<Form>().LastOrDefault(f=>f.Modal && f.Visible && f!=map);
                        if(stale!=null) {opened=true; stale.DialogResult=DialogResult.Cancel;}
                    };
                    timer.Start();
                    map.BeginInvoke(new Action(()=>task.SetResult(index)));
                    var end=DateTime.UtcNow.AddSeconds(5);
                    while(!button.Enabled && DateTime.UtcNow<end) Application.DoEvents();
                }
                Need(!opened && button.Enabled,"Late guide reopened after changing nodes");
            });
            string[] paths=new string[2];
            for(int i=0;i<2;i++)
            {
                var game=SaveData.Parse(Slot.ReadGam(args[0]));
                game.Globals.Set(key,16);
                game.Globals.Set("KPREVOLT",i);
                paths[i]=Fixture(folder,"00000004"+i+"-要塞",game.Bytes);
            }
            foreach(var path in paths)
            {
                var session=new SaveSession(path);
                var saved=File.ReadAllBytes(path);
                world.SetContext(GameProfile.All[1],session,catalog);
                world.SetComparison(paths.First(p=>p!=path));
                Get<TabControl>(host,"WorldPages").SelectedIndex=2;
                Get<TextBox>(host,"StorySearch").Text=key;
                InModal(host,"StoryFlow","QuestFlowDialog",map=>{
                    Get<TextBox>(map,"FlowSearch").Text="接管過場同步登記領務";
                    Need(((QuestFlowDialog)map).Selection.Key==key,"Wrong stronghold chart");
                    InModal(map,"FlowGuide","QuestGuideDialog",guide=>{
                        string all=Get<TextBox>(guide,"GuideDetail").Text;
                        Need(all.Contains("KPROEN01.DLG") && all.Contains("KPROEN02.DLG") && all.Contains("城內領務"),
                            "Lost rejection alternatives when entering from the takeover chart: "+all);
                    });
                    Get<TextBox>(map,"FlowSearch").Text="城內領務";
                    var flow=(QuestFlowDialog)map;
                    InModal(map,"FlowGuide","QuestGuideDialog",guide=>{
                        var grid=Get<DataGridView>(guide,"GuideRows");
                        var filter=Get<ComboBox>(guide,"GuideFilter");
                        Select(filter,"草稿值相符");
                        Need(grid.ReadOnly && grid.RowCount==2,"Rejected a possible route or counted false matches");
                        foreach(DataGridViewRow row in grid.Rows)
                        {
                            grid.CurrentCell=row.Cells[0];
                            string note=Get<TextBox>(guide,"GuideDetail").Text;
                            Need(new[]{"KPROEN01.DLG","KPROEN02.DLG","KPDOMO01.DLG","管家","無法判定","已存　16","草稿　16","對照　16"}.All(note.Contains),
                                "Guessed one history or lost the steward: "+note);
                        }
                        Need(guide.Controls.Find("GuideMode",true).Length==1,"No selector for matching writes and reads");
                        var mode=Get<ComboBox>(guide,"GuideMode");
                        var places=Get<ComboBox>(guide,"GuidePlaces");
                        var gates=Get<TextBox>(guide,"GuideGates");
                        Select(mode,"可能寫入");
                        foreach(var source in new[]{"KPROEN01.DLG","KPROEN02.DLG"})
                        {
                            Select(places,source+"　狀態 2　回應 2");
                            Need(gates.ReadOnly && gates.Text.Contains(source) && gates.Text.ToUpperInvariant().Contains("KEEPPLOT") &&
                                !Get<Button>(guide,"GuideJump").Enabled,"Wrong writer or misleading jump "+source);
                        }
                        Select(mode,"符合的讀取");
                        Select(places,"KPDOMO01.DLG　狀態 77　回應 133");
                        Need(gates.Text.ToUpperInvariant().Contains("KEEPPLOT") && gates.Text.Contains("16") && gates.Text.Contains("將本值設為 5") &&
                            gates.Text.Contains("後續動作"),"Steward condition and action were not separated");
                        mode.SelectedIndex=0;
                        guide.Size=guide.MinimumSize;
                        Application.DoEvents();
                        using(var image=new Bitmap(guide.Width,guide.Height))
                        {
                            guide.DrawToBitmap(image,new Rectangle(Point.Empty,guide.Size));
                            image.Save(Path.Combine(args[1],"KeepGuide.png"));
                        }
                        Get<Button>(guide,"GuideJump").PerformClick();
                    });
                    Need(flow.Selection.Source=="KPROEN02.DLG","Jump lost exact messenger");
                    session.Game.Globals.Set(key,5);
                    InModal(map,"FlowGuide","QuestGuideDialog",guide=>{
                        var text=Get<TextBox>(guide,"GuideDetail").Text;
                        Need(text.Contains("草稿　5") && text.Contains("已存　16") && !text.Contains("請找管家"),"Stale saved advice");
                        Get<Button>(guide,"GuideClose").PerformClick();
                    });
                    Need(flow.Selection.Source=="KPROEN02.DLG","Cancel changed step");
                    session.Game.Globals.Remove(key);
                    InModal(map,"FlowGuide","QuestGuideDialog",guide=>{
                        Need(Get<TextBox>(guide,"GuideDetail").Text.Contains("待刪除"),"Missing treated as zero");
                        Need(Get<ComboBox>(guide,"GuideMode").Items.Count==1,"Deleted draft inferred from saved value");
                        Select(Get<ComboBox>(guide,"GuideFilter"),"草稿值相符");
                        Need(Get<ComboBox>(guide,"GuidePlaces").Items.Count==0 && Get<TextBox>(guide,"GuideGates").Text=="",
                            "Empty filter kept previous locations");
                        Need(Get<DataGridView>(guide,"GuideRows").RowCount==0 && !Get<Button>(guide,"GuideJump").Enabled,
                            "Old guide remained active");
                    });
                    session.Game.Globals.Revert(key);
                });
                Need(saved.SequenceEqual(session.Game.Bytes) && saved.SequenceEqual(File.ReadAllBytes(path)),"Guide mutated progress");
            }
            foreach(string expected in new[]{"未記錄","0","無法判讀"})
            {
                var sample=SaveData.Parse(File.ReadAllBytes(paths[0]));
                if(expected=="未記錄") sample.Globals.Remove(key);
                else sample.Globals.Set(key,0);
                byte[] bytes=sample.Bytes;
                if(expected=="無法判讀")
                {
                    int offset=SaveData.Parse(bytes).Globals.Find("KPREVOLT").Offset;
                    Array.Clear(bytes,offset,32);
                    System.Text.Encoding.ASCII.GetBytes(key).CopyTo(bytes,offset);
                }
                var slot=new SaveSession(Fixture(folder,"000000045-"+expected,bytes));
                world.SetContext(GameProfile.All[1],slot,catalog);
                Get<TextBox>(host,"StorySearch").Text=key;
                InModal(host,"StoryFlow","QuestFlowDialog",map=>{
                    Get<TextBox>(map,"FlowSearch").Text="城內領務";
                    InModal(map,"FlowGuide","QuestGuideDialog",guide=>{
                        string text=Get<TextBox>(guide,"GuideDetail").Text;
                        Need(text.Contains("草稿　"+expected) && !text.Contains("請找管家"),"Wrong guide value "+expected+": "+text);
                        world.SetContext(GameProfile.All[1],original,catalog);
                        Get<Button>(guide,"GuideJump").PerformClick();
                        Need(guide.DialogResult!=DialogResult.OK,"Late jump after slot switch");
                    });
                });
                Need(slot.Game.Bytes.SequenceEqual(bytes),"Changed guard sample");
            }
            Console.WriteLine("PASS guide A-B-A, absent, zero, duplicate and target switch");
            world.SetContext(GameProfile.All[1],original,catalog);
            Get<TextBox>(host,"StorySearch").Text=Common;
            InModal(host,"StoryFlow","QuestFlowDialog",map=>{
                var chart=Get<Panel>(map,"FlowChart");
                chart.Controls.OfType<Button>().Single(b=>b.AccessibleName.Contains("虛空之劍和虛空之錘")).PerformClick();
                InModal(map,"FlowGuide","QuestGuideDialog",guide=>{
                    var options=Get<ComboBox>(guide,"GuidePlaces");
                    Select(options,"腳本條件 8");
                    var gates=Get<TextBox>(guide,"GuideGates");
                    Need(gates.Text.Contains(Sword) && !gates.Text.Contains(Hammer) && gates.Text.Contains("後續動作"),"Sword mixed");
                    Select(options,"腳本條件 9");
                    Need(!gates.Text.Contains(Sword) && gates.Text.Contains(Hammer) && gates.Text.Contains("不符合"),"Hammer missing");
                    world.SetComparison(paths[0]);
                    Get<Button>(guide,"GuideJump").PerformClick();
                    Need(guide.DialogResult!=DialogResult.OK,"Stale guide returned");
                });
            });
            Console.WriteLine("PASS guide two KEEPPLOT=16 saves, ambiguity, steward, jump, deletion, separate item gates and stale comparison");
        }

        static void Plan(Form host,string key,string goal,Action<Form> check)
        {
            Get<TabControl>(host,"WorldPages").SelectedIndex=2;
            Get<TextBox>(host,"StorySearch").Text=key;
            InModal(host,"StoryFlow","QuestFlowDialog",map=>{
                string previous=Get<Label>(map,"FlowStepTitle").Text;
                InModal(map,"FlowPlan","BranchPlanDialog",plan=>{
                    var choices=Get<ComboBox>(plan,"PlanGoal");
                    if(goal!=null) Select(choices,goal);
                    check(plan);
                });
                if(map.DialogResult==DialogResult.None)
                    Need(Get<Label>(map,"FlowStepTitle").Text==previous,"Changed branch on cancel");
            });
        }

        static void Confirm(Form plan)
        {
            var apply=Get<Button>(plan,"PlanApply");
            Need(!apply.Enabled,"Unconfirmed plan could run");
            Get<CheckBox>(plan,"PlanConfirm").Checked=true;
            Need(apply.Enabled,"No applicable proposal: "+Get<Label>(plan,"PlanStatus").Text);
            apply.PerformClick();
        }

        static void VerifyPlans(WorldStateView world,SaveSession session,string game)
        {
            var index=(WorldReferences)typeof(WorldStateView).GetField("index",
                System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(world);
            var rules=StoryCatalog.Story(game).ToDictionary(r=>r.Key,StringComparer.OrdinalIgnoreCase);
            var clean=SaveData.Parse(session.Game.Bytes);
            if(game=="BG2EE") clean.Globals.Set("BD_SOD_IMPORT_02",0);
            var before=(byte[])clean.Bytes.Clone();
            var goals=QuestFlow.For(game).SelectMany(f=>BranchPlan.For(f,index,clean.Globals,
                k=>rules.ContainsKey(k) ? rules[k] : null)).Where(p=>p.Available).ToArray();
            foreach(var goal in goals)
            {
                Need(goal.Fields.Length>=2 && goal.Fields.All(c=>c.Rule.Choices.Any(o=>o.Value==c.After) &&
                    !c.Name.StartsWith("SPRITE_IS_DEAD") && c.Blocked==null),"Unverified field in "+goal.Title);
                Console.WriteLine("Goal "+goal.Evidence+" "+goal.Title+" "+String.Join(",",goal.Fields.Select(f=>f.Name+"="+f.After)));
            }
            if(game=="BGEE")
            {
                Need(goals.Count(p=>p.Source=="DRIZZT.DLG")==2 && !goals.Any(p=>p.Key=="DRIZZTGNOLLS" &&
                    p.Step.Value==13),"Inferred an ambiguous Drizzt outcome");
                var settlements=goals.Where(p=>p.Key=="BD_RESTORE_GOLD").ToArray();
                Need(settlements.Length==2 && settlements.All(p=>p.Fields.Length==2 &&
                    p.Fields.Single(f=>f.Name=="BD_RESTORE_GOLD").After==0 &&
                    p.Fields.Single(f=>f.Name=="BD_OPHYLIS_HAD_GOLD").After==(p.Step.Value==1 ? 1 : 0)),
                    "Ophylis should propose the two gates, not the payout");
                var ambiguous=(System.Collections.Generic.HashSet<string>)typeof(WorldReferences).GetField("ambiguousDialogues",
                    System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(index);
                Need(ambiguous.Add("DRIZZT.DLG"),"Unexpected duplicate in stock data");
                try
                {
                    var encounter=QuestFlow.For(game).Single(f=>f.Steps.Any(s=>s.Key=="HELPDRIZZT" && s.Source=="DRIZZT.DLG"));
                    Need(!BranchPlan.For(encounter,index,clean.Globals,k=>rules.ContainsKey(k)?rules[k]:null)
                        .Any(p=>p.Available),"Ambiguous dialogue source would be writable");
                }
                finally { ambiguous.Remove("DRIZZT.DLG"); }
                var bank=QuestFlow.For(game).Single(f=>f.Steps.Any(s=>s.Key=="BD_TO_THE_BANK"));
                Func<BranchPlan[]> bankPlans=()=>BranchPlan.For(bank,index,clean.Globals,k=>rules.ContainsKey(k)?rules[k]:null);
                var offered=bankPlans().Where(p=>p.Available).ToArray();
                Need(offered.Length==1 && offered[0].Title=="回報帳目已更新" && offered[0].Evidence.Contains("回應 14") &&
                    offered[0].Fields.Length==2 && offered[0].Fields.All(c=>c.After==1) &&
                    offered[0].Fields.Any(c=>c.Name=="BD_TO_THE_BANK") && offered[0].Fields.Any(c=>c.Name=="BD_TEERA_DEPOSITED"),
                    "Expected only Teera reply 14 and its two gates");
                Need(ambiguous.Add("BDTEERA.DLG"),"Unexpected duplicate Teera dialogue");
                try { Need(bankPlans().All(p=>!p.Available),"Ambiguous Teera source"); }
                finally { ambiguous.Remove("BDTEERA.DLG"); }
                foreach(int value in new[]{2,3,-1,88})
                {
                    clean.Globals.Set("BD_TO_THE_BANK",value);
                    Need(bankPlans().All(p=>!p.Available),"Reopened completed or unknown report "+value);
                    var stored=SaveData.Parse(clean.Bytes);
                    stored.Globals.Set("BD_TO_THE_BANK",1);
                    Need(BranchPlan.For(bank,index,stored.Globals,k=>rules.ContainsKey(k)?rules[k]:null)
                        .All(p=>!p.Available),"Ignored saved report "+value);
                    clean.Globals.Revert("BD_TO_THE_BANK");
                }
                clean.Globals.Set("BD_TEERA_DEPOSITED",99);
                Need(bankPlans().All(p=>!p.Available),"Replaced unrecognized deposit");
                clean.Globals.Revert("BD_TEERA_DEPOSITED");
            }
            else
            {
                var items=goals.Where(g=>g.Key.StartsWith("BD_SOD_IMPORT_")).ToArray();
                var expected=Enumerable.Range(1,11).Where(i=>i!=3).Select(i=>"BD_SOD_IMPORT_"+i.ToString("00"));
                Need(items.Select(i=>i.Key).Distinct().OrderBy(k=>k).SequenceEqual(expected) &&
                    items.All(i=>i.Fields.Length==2 && i.Fields.All(f=>f.After==1) &&
                        i.Fields.Any(f=>f.Name==Common) && i.Fields.Any(f=>f.Name==i.Key)),"Inferred unknown item route");
            }
            Need(clean.Bytes.SequenceEqual(before),"Merely building a plan edited the slot");
            Console.WriteLine("PASS "+game+" branch goals: "+goals.Length+" entries, "+
                goals.Select(g=>g.Source+":"+g.Title).Distinct().Count()+" distinct");
        }

        static void CheckPlans(Form host,WorldStateView world,string[] args,string folder,SaveSession session,ResourceCatalog catalog)
        {
            const string count="DRIZZTGNOLLS", help="HELPDRIZZT";
            VerifyPlans(world,session,"BG2EE");
            var data=session.Game;
            data.Globals.Set(Hammer,0);
            data.Globals.Set(Sword,0);
            data.Globals.Set("UNRELATED",42);
            var before=(byte[])data.Bytes.Clone();
            Plan(host,Common,"虛空之劍",plan=>{
                var list=Get<DataGridView>(plan,"PlanRows");
                Need(list.RowCount==2 && Cell(list,Sword,4)=="1" && Cell(list,Common,4)=="1" &&
                    Cell(list,Common,3)=="待刪除" && list.ReadOnly,"Missing draft or inferred a reward");
                var confirm=Get<CheckBox>(plan,"PlanConfirm");
                confirm.Checked=true;
                Select(Get<ComboBox>(plan,"PlanGoal"),"虛空之錘");
                Need(!confirm.Checked && !Get<Button>(plan,"PlanApply").Enabled && Cell(list,Hammer,4)=="1","Stale approval");
                Confirm(plan);
                Get<Button>(plan,"PlanApply").PerformClick();
                Need(plan.DialogResult==DialogResult.OK,"Repeated confirmation lost an already committed batch");
            });
            Need(data.Globals.Find(Hammer).Value==1 && data.Globals.Find(Common).Value==1 &&
                data.Globals.Find(Sword).Value==0 && data.Globals.Find("UNRELATED").Value==42,"Touched wrong flags");
            Get<Button>(host,"StoryRevertBatch").PerformClick();
            Need(before.SequenceEqual(data.Bytes),"Undo lost unrelated or pending delete");
            Plan(host,Common,"虛空之錘",plan=>{
                Confirm(plan);
                world.SetComparison(Fixture(folder,"000000031-確認後對照",Slot.ReadGam(args[0])));
            });
            Need(data.Globals.Find(Hammer).Value==1 && Get<Button>(host,"StoryRevertBatch").Enabled,
                "Late comparison change lost the completed batch");
            Get<Button>(host,"StoryRevertBatch").PerformClick();
            Need(before.SequenceEqual(data.Bytes),"Late comparison change lost original draft");
            world.SetComparison(null);
            data.Globals.Set(Common,1);
            Plan(host,Common,"虛空之錘",plan=>{
                data.Globals.Set(Common,0);
                Confirm(plan);
                Need(plan.DialogResult!=DialogResult.OK && data.Globals.Find(Hammer).Value==0,"Ignored stale unchanged guard");
            });
            data.Globals.Set(Hammer,2);
            Plan(host,Common,"虛空之錘",plan=>{
                Need(!Get<CheckBox>(plan,"PlanConfirm").Enabled &&
                    Get<Label>(plan,"PlanStatus").Text.Contains("已處理"),"Would reset processed item");
            });
            Plan(host,"BD_SOD_IMPORT_03","烈焰紅袍",plan=>{
                Need(!Get<CheckBox>(plan,"PlanConfirm").Enabled,"Unverified Edwin prerequisite");
            });
            Plan(host,Common,"虛空之劍",plan=>{
                Get<CheckBox>(plan,"PlanConfirm").Checked=true;
                world.SetComparison(Fixture(folder,"000000030-改選對照",Slot.ReadGam(args[0])));
                Get<Button>(plan,"PlanApply").PerformClick();
                Need(data.Globals.Find(Sword).Value==0 && plan.DialogResult!=DialogResult.OK,"Applied stale comparison plan");
            });
            if(args.Length<5) return;
            var game=SaveData.Parse(File.ReadAllBytes(args[3]));
            game.Globals.Set("WYVERNP",1);
            game.Globals.Set(count,8);
            game.Globals.Set(help,0);
            var bg=Fixture(folder,"000000028-分支",game.Bytes);
            var saved=File.ReadAllBytes(bg);
            var first=new SaveSession(bg);
            var resources=ResourceCatalog.Open(args[4],"zh_CN");
            world.SetContext(GameProfile.All[0],first,resources);
            var vars=first.Game.Globals;
            vars.Set("UNRELATED",91);
            vars.Set(count,10);
            var draft=(byte[])first.Game.Bytes.Clone();
            Plan(host,count,"協助後致謝",plan=>{
                var list=Get<DataGridView>(plan,"PlanRows");
                Need(Cell(list,count,2)=="8" && Cell(list,count,3)=="10" && Cell(list,count,4)=="12" &&
                    Cell(list,help,4)=="1" && Cell(list,count,5).Length>0,"Counter goal incorrect");
                plan.Size=plan.MinimumSize;
                Application.DoEvents();
                Need(list.DisplayedRowCount(false)>=2,"Clipped preview");
                using(var image=new Bitmap(plan.Width,plan.Height))
                {
                    plan.DrawToBitmap(image,new Rectangle(Point.Empty,plan.Size));
                    image.Save(Path.Combine(args[1],"PlanSmall.png"));
                }
                Confirm(plan);
                Get<Button>(plan,"PlanClose").PerformClick();
                Need(plan.DialogResult==DialogResult.OK,"Late cancel lost the completed batch");
            });
            Need(vars.Find(help).Value==1 && vars.Find(count).Value==12 && vars.Find("UNRELATED").Value==91 &&
                saved.SequenceEqual(File.ReadAllBytes(bg)),"BG1 draft missing or wrote disk");
            Get<Button>(host,"StoryRevertBatch").PerformClick();
            Need(draft.SequenceEqual(first.Game.Bytes),"BG1 undo lost original draft");
            VerifyPlans(world,first,"BGEE");
            const string fight="DORN_SHARTEEL_FIGHT";
            vars.Set(fight,5);
            Get<TextBox>(host,"StorySearch").Text=fight;
            InModal(host,"StoryFlow","QuestFlowDialog",map=>{
                Get<TextBox>(map,"FlowSearch").Text="多恩不服";
                InModal(map,"FlowGuide","QuestGuideDialog",guide=>{
                    var mode=Get<ComboBox>(guide,"GuideMode");
                    var places=Get<ComboBox>(guide,"GuidePlaces");
                    var gates=Get<TextBox>(guide,"GuideGates");
                    Select(mode,"可能寫入");
                    Need(places.Items.Count==2,"Wrong duel locations");
                    Select(places,"DORNJ.DLG　狀態 76　回應 109");
                    Need(gates.Text.Contains("SHARTJ.DLG　狀態 7　回應 7") && gates.Text.Contains("3") &&
                        gates.Text.Contains("不能排除"),"Missed incoming dialogue or ruled it out from current value "+gates.Text);
                    Select(places,"SHARTJ.DLG　狀態 6　回應 6");
                    Need(gates.Text.Contains("4") && !gates.Text.Contains("回應 109"),"Conflated two duel paths");
                    Select(Get<ComboBox>(guide,"GuideFilter"),"草稿值相符");
                    Need(mode.SelectedIndex==0 && Get<Button>(guide,"GuideJump").Enabled,"Filter left evidence active");
                });
            });
            vars.Revert(fight);
            const string bank="BD_TO_THE_BANK",deposit="BD_TEERA_DEPOSITED",theft="BD_ZELMA_PICKPOCKETED";
            vars.Set(bank,2);
            Get<TextBox>(host,"StorySearch").Text=bank;
            InModal(host,"StoryFlow","QuestFlowDialog",map=>{
                Get<TextBox>(map,"FlowSearch").Text="回報遇竊後已補繳";
                InModal(map,"FlowGuide","QuestGuideDialog",guide=>{
                    var mode=Get<ComboBox>(guide,"GuideMode");
                    var places=Get<ComboBox>(guide,"GuidePlaces");
                    Need(places.Text.Contains("回應 15"),"Defaulted to wrong same-file reply "+places.Text);
                    Need(places.Items.Count==1,"Selected reply still offers unrelated locations: "+places.Items.Count);
                    Select(mode,"可能寫入");
                    Need(places.Items.Count==2,"Mixed readers or a different outcome into same-file writers");
                    foreach(int reply in new[]{14,15})
                    {
                        Select(places,"BDTEERA.DLG　狀態 7　回應 "+reply);
                        Need(Get<TextBox>(guide,"GuideGates").Text.ToUpperInvariant().Contains(theft)==(reply==15),"Merged theft condition");
                    }
                    Select(mode,"符合的讀取");
                    Select(places,"BDTEERA.DLG　狀態 14　回應 32");
                    mode.SelectedIndex=0;
                    Need(places.Text.Contains("回應 15"),"Lost original reply");
                    var rows=Get<DataGridView>(guide,"GuideRows");
                    foreach(int reply in new[]{14,16})
                    {
                        rows.CurrentCell=rows.Rows.Cast<DataGridViewRow>().Single(r=>(int)r.Tag==(reply==14 ? 2 : 6)).Cells[0];
                        Need(places.Items.Count==1 && places.Text.Contains("回應 "+reply),"Incorrect node for reply "+reply);
                    }
                });
            });
            vars.Revert(bank);
            Need(draft.SequenceEqual(first.Game.Bytes) && saved.SequenceEqual(File.ReadAllBytes(bg)),"Source lookup changed draft or disk");
            Console.WriteLine("PASS matching writers, incoming duel gate, separate same-file replies and reader");
            vars.Set(theft,1);
            var withTheft=(byte[])first.Game.Bytes.Clone();
            Plan(host,bank,"回報帳目已更新",plan=>{
                var rows=Get<DataGridView>(plan,"PlanRows");
                var confirm=Get<CheckBox>(plan,"PlanConfirm");
                Need(rows.RowCount==2 && Cell(rows,bank,4)=="1" && Cell(rows,deposit,4)=="1" &&
                    Get<Label>(plan,"PlanSource").Text.Contains("回應 14") && confirm.Enabled,"Wrong Teera preview");
                confirm.Checked=true;
                foreach(string title in new[]{"回報遇竊後已補繳","回報失竊而未存入"})
                {
                    Select(Get<ComboBox>(plan,"PlanGoal"),title);
                    Need(rows.RowCount==0 && !confirm.Enabled && !confirm.Checked &&
                        !Get<Button>(plan,"PlanApply").Enabled,"Ambiguous choice offered edits "+title);
                }
                Get<Button>(plan,"PlanClose").PerformClick();
            });
            Need(withTheft.SequenceEqual(first.Game.Bytes),"Cancelled report modified the draft");
            Plan(host,bank,"回報帳目已更新",Confirm);
            Need(vars.Find(bank).Value==1 && vars.Find(deposit).Value==1 && vars.Find(theft).Value==1 &&
                vars.Find("UNRELATED").Value==91 && saved.SequenceEqual(File.ReadAllBytes(bg)),"Applied reply outcome or lost draft");
            Get<Button>(host,"StoryRevertBatch").PerformClick();
            Need(withTheft.SequenceEqual(first.Game.Bytes),"Undo did not restore draft with theft");
            vars.Revert(theft);
            Need(draft.SequenceEqual(first.Game.Bytes),"Teera preview changed other fields");
            Console.WriteLine("PASS Teera reply 14 exact preview, blocked alternatives, cancel, apply and undo");
            Get<TextBox>(host,"StorySearch").Text="WYVERNP";
            InModal(host,"StoryFlow","QuestFlowDialog",map=>{
                Get<TextBox>(map,"FlowSearch").Text="把翼龍頭交給凱達斯";
                InModal(map,"FlowGuide","QuestGuideDialog",guide=>{
                    string note=Get<TextBox>(guide,"GuideDetail").Text;
                    Need(note.Contains("同一來源檔") && note.Contains("KELDDA.DLG") &&
                        note.Contains("帶指定翼龍的頭"),"Two charts sharing a file are not two histories: "+note);
                });
            });
            vars.Set("BD_RESTORE_GOLD",2);
            Plan(host,"BD_RESTORE_GOLD","按原記帳",plan=>{
                Need(!Get<CheckBox>(plan,"PlanConfirm").Enabled && Get<Label>(plan,"PlanStatus").Text.Contains("結算"),
                    "Resetting a settled payout could duplicate a reward");
            });
            vars.Revert("BD_RESTORE_GOLD");
            Plan(host,count,"戰後回應已推進",plan=>{
                Need(!Get<CheckBox>(plan,"PlanConfirm").Enabled && Get<DataGridView>(plan,"PlanRows").RowCount==0,
                    "The same counter outcome cannot imply a path");
            });
            Plan(host,count,"未協助便離場",plan=>{
                Need(Cell(Get<DataGridView>(plan,"PlanRows"),help,4)=="0","Wrong negative choice");
                Get<CheckBox>(plan,"PlanConfirm").Checked=true;
                Get<Button>(plan,"PlanClose").PerformClick();
                Get<Button>(plan,"PlanApply").PerformClick();
            });
            Need(draft.SequenceEqual(first.Game.Bytes),"Late confirmation after cancel");
            var stamp=File.GetLastWriteTimeUtc(bg);
            Plan(host,count,"協助後致謝",plan=>{
                var changed=(byte[])saved.Clone();
                changed[0x18]^=1;
                File.WriteAllBytes(bg,changed);
                File.SetLastWriteTimeUtc(bg,stamp);
                Confirm(plan);
                Need(plan.DialogResult!=DialogResult.OK && draft.SequenceEqual(first.Game.Bytes),"Ignored changed target bytes");
            });
            File.WriteAllBytes(bg,saved);
            File.SetLastWriteTimeUtc(bg,stamp);
            Plan(host,count,"協助後致謝",plan=>{
                Get<CheckBox>(plan,"PlanConfirm").Checked=true;
                world.SetContext(GameProfile.All[1],session,catalog);
                Get<Button>(plan,"PlanApply").PerformClick();
                Need(plan.DialogResult!=DialogResult.OK && draft.SequenceEqual(first.Game.Bytes),"Stale target confirmation");
            });
            Console.WriteLine("PASS branch plan selection, approval reset, guarded batch, processed/uncertain cases, cancellation, slot changes and byte-exact undo");
        }

        [STAThread] static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Control.CheckForIllegalCrossThreadCalls=true;
            string folder=Path.Combine(args[1],"Branch-"+Guid.NewGuid().ToString("N"));
            Exception failure=null;
            try
            {
                using(var host=new Form {ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,
                    Location=new Point(-5000,-5000),ClientSize=new Size(920,445),Font=new Font("Microsoft JhengHei UI",10)})
                {
                    var world=new WorldStateView(new Preferences()) {Dock=DockStyle.Fill};
                    host.Controls.Add(world);
                    Application.ThreadException+=delegate(object sender,System.Threading.ThreadExceptionEventArgs e) {
                        failure=e.Exception; Application.ExitThread();
                    };
                    host.Shown+=delegate {
                        try { Check(host,world,args,folder); }
                        catch(Exception e) {failure=e;}
                        finally {host.Close();}
                    };
                    Application.Run(host);
                }
                if(failure!=null) throw failure;
                return 0;
            }
            catch(Exception e) {Console.Error.WriteLine(e);return 1;}
            finally {if(Directory.Exists(folder)) Directory.Delete(folder,true);}
        }
    }
}
