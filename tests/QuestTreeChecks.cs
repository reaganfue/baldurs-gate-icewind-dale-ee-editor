using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Diagnostics;

namespace ThreeRealms
{
    // Inputs are a private IWDEE GAM/cloud copy and three read-only game roots.
    internal static class QuestTreeChecks
    {
        static byte[] sample;
        static string output;
        static WorldReferences index;
        static string game;
        static int failures;
        static T Find<T>(Control host,string name) where T:Control
        {
            var result=host.Controls.Find(name,true).OfType<T>().SingleOrDefault();
            if(result==null) throw new Exception("Missing "+name);
            return result;
        }
        static Button Node(Control d,int n) {return Find<Button>(d,"FlowNode"+n);}
        static Button Progress(Control d) {return Find<Button>(d,"FlowCurrent");}
        static Button Next(Control d) {return Find<Button>(d,"FlowNextHint");}
        static ContextMenuStrip Menu(Control d)
        {
            return (ContextMenuStrip)typeof(QuestFlowDialog).GetField("choiceMenu",
                System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(d);
        }
        static void Need(bool ok,string message) {if(!ok) throw new Exception(message);}
        static void Case(string name,Action check)
        {
            try {check();Console.WriteLine("PASS "+name);}
            catch(Exception e) {Console.WriteLine("FAIL "+name+" "+e);failures++;}
        }
        static void Wait(Func<bool> ready)
        {
            var timer=Stopwatch.StartNew();
            while(!ready() && timer.Elapsed.TotalSeconds<15)
            {
                Application.DoEvents();
                System.Threading.Thread.Sleep(25);
            }
            Need(ready(),"timed out waiting for automatic save update");
        }
        static void Picture(Form view,string name)
        {
            Application.DoEvents();
            using(var image=new Bitmap(view.Width,view.Height))
            {
                view.DrawToBitmap(image,new Rectangle(Point.Empty,view.Size));
                image.Save(Path.Combine(output,name+".png"));
            }
        }
        static SaveData Data(params string[] fields)
        {
            var data=SaveData.Parse((byte[])sample.Clone());
            foreach(var field in fields)
            {
                var pair=field.Split('=');
                data.Globals.Set(pair[0],Int32.Parse(pair[1]));
            }
            return SaveData.Parse(data.Bytes);
        }
        static QuestFlowDialog View(string key,SaveData data)
        {
            var actors=NpcHistory.PeopleByEvent(StoryCatalog.Npcs(game,data,null,null).ToArray(),NpcPortrait.For(game));
            var d=new QuestFlowDialog(new Font("Microsoft JhengHei UI",10f),game,QuestFlow.For(game),
                StoryCatalog.Story(game).ToArray(),key,"Test",null,data.Globals,null,true,index,actors,null,null,new UiLanguage(null));
            d.SetEvidence(data,index);
            d.ShowInTaskbar=false;
            d.StartPosition=FormStartPosition.Manual;
            d.Location=new Point(-6000,-6000);
            d.Show();
            Application.DoEvents();
            return d;
        }
        static void Load(string id,string install)
        {
            game=id;
            index=WorldReferences.Load(install,"en_US");
            Need(index.Readable && !index.Incomplete,"missing index "+id);
        }
        static void Coast()
        {
            Case("Compact duel reading position",delegate {
                using(var d=View("DORN_SHARTEEL_FIGHT",Data("DORN_SHARTEEL_FIGHT=3")))
                {
                    d.Size=d.MinimumSize;
                    var chart=Find<Panel>(d,"FlowChart");
                    Node(d,4).PerformClick();
                    chart.AutoScrollPosition=new Point(0,52);
                    d.Update();
                    var node=Node(d,4);
                    Picture(d,"CompactDuel");
                    Need(chart.AutoScrollPosition.Y==-52 && chart.ClientRectangle.Contains(node.Bounds),
                        "duel viewport "+chart.ClientRectangle+" node "+node.Bounds);
                }
            });
            Case("Dormant and ambiguous",delegate {
                using(var d=View("HELPMINSC",Data("HELPMINSC=0")))
                {
                    Picture(d,"Dormant");
                    Need(Node(d,1).AccessibleName.Contains("未觸發") && Node(d,1).AccessibleDescription.Contains("鎖"),"no not-triggered lock");
                    Need(Node(d,2).AccessibleDescription.Contains("問號"),"unknown inferred as dormant");
                }
            });
            Case("Dorn saved versus draft",delegate {
                var data=Data("DORNPLOT=4");
                data.Globals.Set("DORNPLOT",5);
                using(var d=View("DORNPLOT",data))
                {
                    Need(Progress(d).Text.Contains("09") && Progress(d).Text.Contains("進行中"),"where is Dorn");
                    Need(Next(d).Text.Contains("復仇結局") && Next(d).Enabled,"next step missing");
                    Next(d).PerformClick();
                    Need(d.Selection.Value==5 && !Node(d,10).AccessibleName.Contains("已完成") &&
                        Node(d,10).AccessibleName.Contains("4 → 5"),"draft became completion");
                    Picture(d,"Dorn");
                    Progress(d).PerformClick();
                    Need(d.Selection.Value==4 && data.Globals.HasChanges,"saved location or draft lost");
                    GetEnglish(d);
                    Need(Next(d).Text.Contains("Next") && Progress(d).Text.Contains("09"),"translation lost directions");
                    Find<TextBox>(d,"FlowSearch").Text="___nothing___";
                    Need(!Next(d).Enabled && !Progress(d).Enabled && !Progress(d).Text.Contains("09"),"empty result retained last task");
                }
            });
            Case("Timer, stale and recovery",delegate {
                var path=Path.Combine(output,"BALDUR.GAM");
                var active=Data("DORNPLOT=4").Bytes;
                var done=Data("DORNPLOT=5").Bytes;
                File.WriteAllBytes(path,active);
                var slot=new SaveSession(path);
                using(var d=View("DORNPLOT",slot.Game))
                {
                    d.Watch(slot,()=>true);
                    Wait(()=>Find<Label>(d,"FlowSync").Text.Contains("已同步"));
                    Need(Next(d).Enabled,"no first recommendation");
                    Node(d,9).PerformClick();
                    File.WriteAllBytes(path,done);
                    Wait(()=>Node(d,10).AccessibleName.Contains("已完成"));
                    Need(!Next(d).Enabled && Progress(d).Text.Contains("已完成") && d.Selection.Value==4,"outdated recommendation or stolen selection");
                    Need(File.ReadAllBytes(path).SequenceEqual(done),"watcher wrote to save");
                    File.WriteAllBytes(path,new byte[4]);
                    Wait(()=>d.Stale);
                    Need(!Progress(d).Enabled && !Next(d).Enabled && Progress(d).Text.Contains("過期"),"stale route offered");
                    Picture(d,"Stale");
                    File.WriteAllBytes(path,active);
                    Wait(()=>!d.Stale && Next(d).Enabled);
                    Need(Progress(d).Text.Contains("09") && File.ReadAllBytes(path).SequenceEqual(active),"failed recovery");
                }
            });
        }
        static void GetEnglish(Form d) {Find<ComboBox>(d,"UiLanguage").SelectedIndex=1;Application.DoEvents();}
        static void Amn()
        {
            Case("Fork and rival faction",delegate {
                var samplePath=Path.Combine(output,"Faction","BALDUR.GAM");
                Directory.CreateDirectory(Path.GetDirectoryName(samplePath));
                File.WriteAllBytes(samplePath,Data("SHADOWWORK=1","WORKINGFORARAN=1").Bytes);
                var slot=new SaveSession(samplePath);
                using(var d=View("WORKINGFORARAN",slot.Game))
                {
                    d.Watch(slot,()=>true);
                    Wait(()=>Find<Label>(d,"FlowSync").Text.Contains("已同步"));
                    Node(d,2).PerformClick();
                    Picture(d,"Factions");
                    d.ClientSize=new Size(1360,925);
                    Picture(d,"Wide");
                    d.ClientSize=new Size(1140,738);
                    var a=Node(d,2);var b=Node(d,6);
                    Need(a.Top==b.Top && a.Right<b.Left && Node(d,1).Bottom<a.Top,"factions still a flat list");
                    Need(a.AccessibleName.Contains("進行中") && b.AccessibleName.Contains("互斥") &&
                        b.AccessibleDescription.Contains("斜線"),"missing faction markers");
                    Need(Node(d,3).AccessibleName.Contains("建議核對") && Next(d).Enabled,"missing dock assignment");
                    Need(Find<Panel>(d,"FlowChart").SelectNextControl(a,true,true,false,false) &&
                        Node(d,3).Focused,"keyboard focus did not follow tab order");
                    var enter=Message.Create(Node(d,3).Handle,0x100,(IntPtr)Keys.Enter,IntPtr.Zero);
                    Need(Node(d,3).PreProcessMessage(ref enter) && d.Selection.Key=="ARANJOB","Enter did not select the next node");
                    Console.WriteLine("KEYBOARD tab to step 03, Enter selected ARANJOB");
                    var chart=Find<Panel>(d,"FlowChart");
                    Need(!chart.HorizontalScroll.Visible && chart.Controls.Count==11,"lost nodes or overflow");
                    GetEnglish(d);
                    Need(b.AccessibleName.Contains("Excluded") && !b.AccessibleDescription.Contains("斜線"),"English exclusion");
                    d.Size=d.MinimumSize;
                    Node(d,11).PerformClick();
                    Picture(d,"NarrowEnglish");
                    Need(!chart.HorizontalScroll.Visible && chart.ClientRectangle.Contains(Node(d,11).Bounds),"deep node cut off");
                }
            });
            Case("Multiple paths",delegate {
                ContextMenuStrip open;
                using(var d=View("ANOMENGOESTRIAL",Data("ANOMENGOESTRIAL=2")))
                {
                    Picture(d,"Trial");
                    Need(Next(d).Enabled && Next(d).Text.Contains("2") && Node(d,3).AccessibleName.Contains("建議核對") &&
                        Node(d,4).AccessibleName.Contains("建議核對"),"choice was hidden or guessed");
                    Next(d).PerformClick(); Application.DoEvents();
                    Need(d.Selection.Key=="ANOMENGOESTRIAL","chose a verdict automatically");
                    open=Menu(d);
                    Need(open!=null && open.Items.Count==2 && open.Visible,"no route selector");
                }
                Application.DoEvents();
                Need(open.IsDisposed,"menu retained after dismissing tree");
            });
            Case("New evidence dismisses old choices",delegate {
                using(var d=View("ANOMENGOESTRIAL",Data("ANOMENGOESTRIAL=2")))
                {
                    Next(d).PerformClick();
                    var old=Menu(d);
                    d.SetEvidence(Data("ANOMENGOESTRIAL=2","ANOMENISKNIGHT=1"),index);
                    Application.DoEvents();
                    Need(old!=null && old.IsDisposed && !Next(d).Enabled && Node(d,4).AccessibleName.Contains("互斥"),
                        "old verdict still actionable after refresh");
                }
            });
            Case("Contradiction",delegate {
                using(var d=View("WORKINGFORARAN",Data("WORKINGFORARAN=1","BODHIJOB=4")))
                    Need(!Next(d).Enabled && !Progress(d).Enabled && Progress(d).Text.Contains("衝突"),"conflicting faction advice");
            });
        }
        static void Dale()
        {
            Case("Journal-backed completion",delegate {
                var bytes=Data("DAMIEN_QUEST=2").Bytes;
                int start=BitConverter.ToInt32(bytes,0x50),count=BitConverter.ToInt32(bytes,0x4c);
                Need(count>0,"journal sample");
                for(int i=0;i<count;i++)
                {
                    int at=start+i*12;
                    if(BitConverter.ToInt32(bytes,at)==34144) SaveData.PutUInt32(bytes,at,0);
                }
                SaveData.PutUInt32(bytes,start,34119);
                bytes[start+10]=2;
                using(var d=View("DAMIEN_QUEST",SaveData.Parse(bytes)))
                {
                    Node(d,2).PerformClick();
                    Picture(d,"Damien");
                    Need(Node(d,2).AccessibleDescription.Contains("勾") && Node(d,3).AccessibleName.Contains("互斥"),"completion/exclusion");
                    Need(Progress(d).Text.Contains("已完成") && !Next(d).Enabled,"terminal recommendation");
                    GetEnglish(d);
                    Need(Progress(d).Text.Contains("Completed"),"English completion");
                }
            });
        }
        static void Layouts()
        {
            using(var host=new Form {ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,Location=new Point(-6000,-6000)})
            using(var chart=new QuestChart())
            {
                host.Font=new Font("Microsoft JhengHei UI",10f);
                host.Controls.Add(chart);host.Show();
                var empty=new GlobalVariables(new byte[0],0,0);
                int total=0;
                foreach(var id in new[]{"BGEE","BG2EE","IWDEE"})
                foreach(var flow in QuestFlow.For(id))
                {
                    chart.SetRoute(flow,empty);
                    foreach(int width in new[]{485,455,470,368,580})
                    {
                        host.ClientSize=new Size(width,300);
                        chart.PerformLayout();
                        var nodes=chart.Controls.OfType<Button>().ToArray();
                        Need(!chart.HorizontalScroll.Visible && nodes.Length==flow.Steps.Length,flow.Title+" overflows");
                        for(int i=0;i<nodes.Length;i++)
                        {
                            int parent=flow.Steps[i].Parent;
                            var node=nodes[i];
                            Need(node.Width>=190 && node.Right<=chart.ClientSize.Width && node.Left>=0,flow.Title+" cropped");
                            Need(parent==0 || nodes[parent-1].Bottom<node.Top,flow.Title+" inverted");
                            if(parent>0 && flow.Steps.Count(s=>s.Parent==parent)>1 &&
                                !nodes.Where((n,k)=>k!=i && flow.Steps[k].Parent==parent).Any(n=>n.Top==node.Top))
                                Need(node.Left-nodes[parent-1].Left>=18,flow.Title+" hidden connector at step "+(i+1));
                            Need(!nodes.Take(i).Any(n=>n.Bounds.IntersectsWith(node.Bounds)),flow.Title+" overlaps");
                        }
                    }
                    total++;
                }
                Console.WriteLine("LAYOUT "+total+" routes at five widths");
            }
        }
        [STAThread]
        static int Main(string[] args)
        {
            if(args.Length!=5) throw new ArgumentException("cloud-copy BGEE BG2EE IWDEE new-temp-directory");
            output=Path.GetFullPath(args[4]);
            if(!output.StartsWith(Path.GetTempPath(),StringComparison.OrdinalIgnoreCase) || Directory.Exists(output)) return 2;
            Directory.CreateDirectory(output);
            sample=Slot.ReadGam(args[0]);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            Case("All authored layouts",Layouts);
            if(args[1]=="layout") return failures;
            Load("BGEE",args[1]); Coast();
            Load("BG2EE",args[2]); Amn();
            Load("IWDEE",args[3]); Dale();
            return failures;
        }
    }
}
