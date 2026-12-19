using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal static class StoryMapChecks
    {
        static void Need(bool ok,string message) { if(!ok) throw new InvalidDataException(message); }
        static T Get<T>(Control root,string name) where T:Control
        {
            var item=root.Controls.Find(name,true).OfType<T>().SingleOrDefault();
            Need(item!=null,"Missing "+name);
            return item;
        }
        static Button Btn(Control root,string name) { return Get<Button>(root,name); }
        static TextBox Box(Control root,string name) { return Get<TextBox>(root,name); }
        static void Inspect(Form owner,string button,string expected,Action<Form> check)
        {
            Exception failure=null;
            bool seen=false;
            var trigger=Btn(owner,button);
            Need(trigger.Visible && trigger.Enabled,"Unavailable "+button);
            using(var timer=new Timer {Interval=40})
            {
                timer.Tick+=delegate {
                    var form=Application.OpenForms.Cast<Form>().LastOrDefault(f=>f.Modal && f.Visible && f!=owner);
                    if(form==null) return;
                    timer.Stop();
                    seen=true;
                    try { Need(form.Name==expected,"Unexpected "+form.Name); check(form); }
                    catch(Exception error) {failure=error;}
                    finally {if(form.Visible) form.Close();}
                };
                timer.Start();
                trigger.PerformClick();
            }
            if(failure!=null) throw failure;
            Need(seen,"Did not open "+expected);
        }
        static void Picture(Form form,string root,string name)
        {
            Application.DoEvents();
            using(var image=new Bitmap(form.Width,form.Height))
            {
                form.DrawToBitmap(image,new Rectangle(Point.Empty,form.Size));
                image.Save(Path.Combine(root,name+".png"));
            }
        }
        static string Fixture(string root,string slot,byte[] bytes)
        {
            var path=Path.Combine(Directory.CreateDirectory(Path.Combine(root,slot)).FullName,"BALDUR.GAM");
            File.WriteAllBytes(path,bytes);
            return path;
        }
        const string Counter="DRIZZTGNOLLS", Help="HELPDRIZZT";
        static void First(Form host,WorldStateView world,string[] args,string root)
        {
            var data=SaveData.Parse(Slot.ReadGam(args[0]));
            data.Globals.Set(Counter,0);
            data.Globals.Set(Help,1);
            var original=data.Bytes;
            var path=Fixture(root,"000000021-戰後",original);
            var session=new SaveSession(path);
            session.Game.Globals.Set(Counter,12);
            session.Game.Globals.Remove(Help);
            var draft=session.Game.Bytes;
            data.Globals.Set(Counter,77);
            var compared=data.Bytes;
            var other=Fixture(root,"000000022-對照",compared);
            world.SetContext(GameProfile.All[0],session,null);
            world.SetComparison(other);
            var pages=Get<TabControl>(host,"WorldPages");
            pages.SelectedIndex=2;
            Box(host,"StorySearch").Text=Counter;
            Inspect(host,"StoryFlow","QuestFlowDialog",dialog=>{
                var key=Box(dialog,"FlowKey");
                var values=Box(dialog,"FlowValues");
                Need(key.Text==Counter && values.Text.Contains("已存　0") && values.Text.Contains("草稿　12") &&
                    values.Text.Contains("對照　77") && values.Text.Contains("未對照"),"Wrong selected record or slot labels");
                Need(Btn(dialog,"OpenFlowRecord").Enabled && Box(dialog,"FlowDetail").Text.Contains("DRIZZT"),
                    "Missing source for the selected branch");
                Need(!Btn(dialog,"FlowSources").Enabled,"No catalog should disable source lookup");
                Picture(dialog,args[2],"QuestFlow");
                var scope=Get<ComboBox>(dialog,"FlowScope");
                scope.SelectedItem="有草稿變更";
                Need(key.Text==Counter && Get<ListBox>(dialog,"FlowList").Items.Count>0,"Changed route filter lost draft");
                scope.SelectedIndex=0;
                var search=Box(dialog,"FlowSearch");
                search.Text="不可能找到的任務7777";
                Need(Get<ListBox>(dialog,"FlowList").Items.Count==0 && key.Text=="" && values.Text=="" &&
                    Box(dialog,"FlowDetail").Text=="" && !Btn(dialog,"OpenFlowRecord").Enabled &&
                    Get<Panel>(dialog,"FlowChart").Controls.Count==0,"Empty search retained an old branch");
                search.Text="崔斯特瑞姆";
                Need(Get<ListBox>(dialog,"FlowList").Items.Count>0,"Traditional alias failed");
                search.Text=Help.ToLowerInvariant();
                Need(key.Text==Help && values.Text.Contains("待刪除"),"Missing pending deletion");
                var nodes=Get<Panel>(dialog,"FlowChart").Controls.OfType<Button>().ToArray();
                Need(nodes.Length>1 && nodes.Select(n=>n.Left).Distinct().Count()>1,"Expected connected levels");
                nodes.First(n=>n.AccessibleName.Contains(Counter) && n.AccessibleName.Contains("12")).PerformClick();
                Need(key.Text==Counter && values.Text.Contains("草稿　12"),"Chart click lost the selected record");
                dialog.Size=dialog.MinimumSize;
                Picture(dialog,args[2],"QuestSmall");
                var canvas=Get<Panel>(dialog,"FlowChart");
                Need(!canvas.HorizontalScroll.Visible,"Diagram overflows at minimum size "+canvas.Size+" "+canvas.ClientSize+
                    " display="+canvas.DisplayRectangle+" last="+nodes.Last().Bounds);
                search.Text=Help;
                Btn(dialog,"FlowParent").PerformClick();
                Need(key.Text==Counter,"A child lost its parent");
                search.Text=Help.ToLowerInvariant();
                Btn(dialog,"OpenFlowRecord").PerformClick();
            });
            Need(Box(host,"StorySearch").Text==Help && pages.SelectedIndex==2,"Flow did not open the selected condition");
            Inspect(host,"StoryFlow","QuestFlowDialog",dialog=>{
                world.SetComparison(null);
                Need(dialog.DialogResult==DialogResult.Cancel,"Old comparison still active");
                Btn(dialog,"OpenFlowRecord").PerformClick();
            });
            Need(draft.SequenceEqual(session.Game.Bytes) && original.SequenceEqual(File.ReadAllBytes(path)) &&
                compared.SequenceEqual(File.ReadAllBytes(other)),"Browsing changed a draft or file");
            world.SetContext(GameProfile.All[0],new SaveSession(path),null);
            pages.SelectedIndex=2;
            Box(host,"StorySearch").Text="CHAPTER";
            Inspect(host,"StoryFlow","QuestFlowDialog",dialog=>{
                if(!QuestFlow.For("BGEE").Any(f=>f.Steps.Any(s=>s.Key=="CHAPTER")))
                    Need(Get<Label>(dialog,"FlowStatus").Text.Contains("未收錄"),"Missing scope boundary");
                Get<ComboBox>(dialog,"FlowScope").SelectedItem="有草稿變更";
                Need(!Btn(dialog,"OpenFlowRecord").Enabled,"Empty draft filter offered unrelated choice");
            });
            Box(host,"StorySearch").Text="zzz-no-such-key";
            Inspect(host,"StoryFlow","QuestFlowDialog",dialog=>{
                var search=Box(dialog,"FlowSearch");
                search.Text=Counter;
                Need(Box(dialog,"FlowKey").Text==Counter && Box(dialog,"FlowValues").Text.Contains("未選對照"),
                    "Flow library requires a matching selected story or retains comparison");
                world.SetContext(GameProfile.All[0],session,null);
                Need(dialog.DialogResult==DialogResult.Cancel,"Changing slot did not invalidate diagram");
            });
            data.Globals.Set("SECONDENTRY1",5);
            var dup=data.Bytes;
            Encoding.ASCII.GetBytes("drizztgnolls").CopyTo(dup,SaveData.Parse(dup).Globals.Find("SECONDENTRY1").Offset);
            var ambiguous=new SaveSession(Fixture(root,"000000023-重名",dup));
            world.SetContext(GameProfile.All[0],ambiguous,null);
            pages.SelectedIndex=2;
            Box(host,"StorySearch").Text=Counter;
            Inspect(host,"StoryFlow","QuestFlowDialog",dialog=>{
                Need(Box(dialog,"FlowValues").Text.Contains("同名") && !Box(dialog,"FlowValues").Text.Contains("77"),
                    "Duplicate value was treated as evidence");
            });
            world.SetContext(GameProfile.All[0],session,ResourceCatalog.Open(args[3],"zh_CN"));
            pages.SelectedIndex=0;
            Application.DoEvents();
            var scan=Btn(host,"ScanGlobals");
            Need(scan.Visible && scan.Enabled && host.Enabled,"Unable to scan "+scan.Text+" / "+scan.Visible+" / "+host.Enabled);
            scan.PerformClick();
            var watch=System.Diagnostics.Stopwatch.StartNew();
            while(!scan.Enabled && watch.Elapsed.TotalSeconds<45)
            {
                Application.DoEvents();
                System.Threading.Thread.Sleep(15);
            }
            Need(scan.Enabled && scan.Text.Contains("重掃"),"Index not ready "+scan.Text+" / "+watch.Elapsed);
            pages.SelectedIndex=2;
            Box(host,"StorySearch").Text=Counter;
            bool reached=false;
            using(var timer=new Timer {Interval=40})
            {
                timer.Tick+=delegate {
                    var reference=Application.OpenForms["ReferenceDialog"];
                    if(reference==null) return;
                    timer.Stop();
                    reached=reference.Text.ToUpperInvariant().Contains(Counter);
                    reference.Close();
                };
                Inspect(host,"StoryFlow","QuestFlowDialog",dialog=>{
                    Need(Box(dialog,"FlowDetail").Text.Contains("本機有此引用"),"Source did not reflect loaded index");
                    timer.Start();
                    Btn(dialog,"FlowSources").PerformClick();
                });
            }
            Need(reached && draft.SequenceEqual(session.Game.Bytes),"Source jump changed the draft or lost its record");
            Console.WriteLine("PASS BGEE flow anchor, branch search, labels, click, return, invalidation, ambiguous rows and unchanged files");
        }
        static void Second(Form host,WorldStateView world,string[] args,string root)
        {
            const string child="RESCUEDSVIRFCHILD";
            var data=SaveData.Parse(Slot.ReadGam(args[1]));
            data.Globals.Set(child,2);
            var session=new SaveSession(Fixture(root,"000000024-二代",data.Bytes));
            world.SetContext(GameProfile.All[1],session,null);
            Get<TabControl>(host,"WorldPages").SelectedIndex=2;
            Box(host,"StorySearch").Text=child;
            Inspect(host,"StoryFlow","QuestFlowDialog",dialog=>{
                var nodes=Get<Panel>(dialog,"FlowChart").Controls.OfType<Button>()
                    .Where(b=>b.AccessibleName.Contains(child+" = 2")).ToArray();
                Need(nodes.Length>=2,"Lost alternatives with the same result");
                string details="";
                foreach(var node in nodes)
                {
                    node.PerformClick();
                    details+=Box(dialog,"FlowDetail").Text;
                    Need(Box(dialog,"FlowValues").Text.Contains("共用"),"Shared number claimed one result");
                }
                Need(details.Contains("死訊") && details.Contains("謝禮"),"Reward and death report not distinguishable");
                string last=Get<Label>(dialog,"FlowStepTitle").Text;
                Btn(dialog,"FlowShared").PerformClick();
                Need(Get<Label>(dialog,"FlowStepTitle").Text!=last && Box(dialog,"FlowKey").Text==child,
                    "Same-value navigation switched records or did not move");
                Picture(dialog,args[2],"QuestChild");
                Box(dialog,"FlowSearch").Text=Counter;
                Need(Get<ListBox>(dialog,"FlowList").Items.Count==0,"First campaign leaked into second");
            });
            Need(data.Bytes.SequenceEqual(session.Game.Bytes),"Viewing BG2 changed a value");
            Console.WriteLine("PASS BG2 shared outcomes, no cross-game leakage");
        }
        static void VerifyRoutes(string game,string install)
        {
            var index=WorldReferences.Load(install,"zh_CN");
            var rules=StoryCatalog.Story(game).ToDictionary(r=>r.Key);
            var flows=QuestFlow.For(game);
            Need(flows.Length>0 && flows.Select(f=>f.Title).Distinct().Count()==flows.Length,"Missing or duplicate quest");
            foreach(var flow in flows)
            {
                Need(flow.Steps.Length>=2 && flow.Summary.Length>0,flow.Title);
                for(int i=0;i<flow.Steps.Length;i++)
                {
                    var step=flow.Steps[i];
                    string id=flow.Title+" / "+step.Title+" / "+step.Key;
                    Need(step.Parent>=0 && step.Parent<=i && step.Kind.Length!=0 && step.Note.Length!=0,id+" malformed");
                    int p=i;
                    while(p>0 && p!=step.Parent) p=flow.Steps[p-1].Parent;
                    Need(p==step.Parent,id+" branch crosses an unrelated subtree");
                    Need(rules.ContainsKey(step.Key),id+" unknown key");
                    var rule=rules[step.Key];
                    Need(step.Value==null || rule.Choices.Any(c=>c.Value==step.Value),id+" unmapped value");
                    Need(rule.Sources.Split('、').Contains(step.Source) &&
                        index.Sources(step.Key).Contains(step.Source,StringComparer.OrdinalIgnoreCase),
                        id+" missing source "+step.Source);
                }
            }
            var steps=flows.SelectMany(f=>f.Steps).ToArray();
            Console.WriteLine("PASS {0} {1} flows, {2} steps, {3} distinct story keys, {4} sources",game,
                flows.Length,steps.Length,steps.Select(s=>s.Key).Distinct().Count(),steps.Select(s=>s.Source).Distinct().Count());
        }
        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Control.CheckForIllegalCrossThreadCalls=true;
            string root=Path.Combine(args[2],"Map-"+Guid.NewGuid().ToString("N"));
            try
            {
                using(var host=new Form {ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,
                    Location=new Point(-5000,-5000),ClientSize=new Size(920,445),Font=new Font("Microsoft JhengHei UI",10)})
                {
                    var world=new WorldStateView(new Preferences()) {Dock=DockStyle.Fill};
                    host.Controls.Add(world);
                    Exception failure=null;
                    Application.ThreadException+=delegate(object sender,System.Threading.ThreadExceptionEventArgs e) {
                        failure=e.Exception;
                        Application.ExitThread();
                    };
                    host.Shown+=delegate {
                        try
                        {
                            First(host,world,args,root);
                            Second(host,world,args,root);
                        }
                        catch(Exception ex) {failure=ex;}
                        finally {host.Close();}
                    };
                    Application.Run(host);
                    if(failure!=null) throw failure;
                    Need(QuestFlow.For("IWDEE").Length==0,"Unsupported campaign");
                    VerifyRoutes("BGEE",args[3]);
                    VerifyRoutes("BG2EE",args[4]);
                }
                return 0;
            }
            catch(Exception ex) {Console.Error.WriteLine(ex);return 1;}
            finally {if(Directory.Exists(root)) Directory.Delete(root,true);}
        }
    }
}
