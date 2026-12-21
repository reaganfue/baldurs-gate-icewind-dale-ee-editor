using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Xml.Linq;

namespace ThreeRealms
{
    // Compile with src/*.cs into a private temporary directory. Supply game ID, GAM, install,
    // a different GAM in a sibling slot, and a GAM for the first other title in GameProfile.All.
    internal static class GameGuideChecks
    {
        static void Check(bool ok,string description)
        {
            if(!ok) throw new Exception(description);
            Console.WriteLine("PASS "+description);
        }
        static T Get<T>(Control root,string name) where T:Control
        {
            return root.Controls.Find(name,true).OfType<T>().Single();
        }
        static void WaitFor(Func<bool> ready)
        {
            var elapsed=Stopwatch.StartNew();
            while(!ready() && elapsed.Elapsed.TotalSeconds<50)
            {
                Application.DoEvents();
                System.Threading.Thread.Sleep(30);
            }
            Check(ready(),"private slot and catalog ready");
        }
        static void Inspect(Button trigger,string expected,Action<Form> verify,bool jump=false)
        {
            Check(trigger.Enabled && trigger.Visible,trigger.Name+" available");
            bool seen=false;
            Exception failure=null;
            var watch=Stopwatch.StartNew();
            using(var timer=new Timer {Interval=100})
            {
                timer.Tick+=delegate {
                    var dialog=Application.OpenForms.Cast<Form>().LastOrDefault(f=>!(f is EditorForm) && f.Visible && f.Enabled);
                    if(dialog==null) return;
                    if(!seen && failure==null && dialog.Name==expected)
                    {
                        seen=true;
                        try
                        {
                            verify(dialog);
                            if(jump) {Get<Button>(dialog,"OpenFlowRecord").PerformClick();return;}
                        }
                        catch(Exception e) {failure=e;}
                    }
                    if(seen || failure!=null || watch.Elapsed.TotalSeconds>50) dialog.Close();
                };
                timer.Start();
                trigger.PerformClick();
                timer.Stop();
            }
            if(failure!=null) throw failure;
            Check(seen,expected+" opened");
        }
        static void Capture(Form editor,string file)
        {
            using(var bmp=new Bitmap(editor.Width,editor.Height))
            {
                editor.DrawToBitmap(bmp,new Rectangle(Point.Empty,editor.Size));
                bmp.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,file));
            }
        }
        static SaveSession Current(EditorForm editor)
        {
            return (SaveSession)typeof(EditorForm).GetField("session",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(editor);
        }
        static void Run(EditorForm editor,string id,string path,string second,GameProfile other,string otherPath)
        {
            var tabs=Get<TabControl>(editor,"Pages");
            Check(tabs.TabCount==7 && tabs.SelectedTab.Text=="遊戲攻略" && tabs.SelectedIndex==6,"guide is the startup page");
            var page=tabs.SelectedTab;
            var maps=Get<ListBox>(page,"GuideQuests");
            var people=Get<ListBox>(page,"GuidePeople");
            var steps=Get<ComboBox>(page,"GuideSteps");
            var query=Get<TextBox>(page,"GuideQuestSearch");
            var personQuery=Get<TextBox>(page,"GuidePersonSearch");
            var map=Get<Button>(page,"GuideFlow");
            var next=Get<Button>(page,"GuideNext");
            var profile=Get<Button>(page,"GuideProfile");
            var links=Get<Button>(page,"GuideRelations");
            var linked=Get<CheckBox>(page,"GuideLinked");
            WaitFor(()=>next.Enabled);
            Check(Current(editor).Target==path,"only the selected private slot");
            var flows=QuestFlow.For(id);
            var roster=NpcPortrait.For(id);
            Check(maps.Items.Count==flows.Length && people.Items.Count==roster.Length,"complete catalog for "+id);
            Capture(editor,"home.png");
            var language=Get<ComboBox>(editor,"UiLanguage");
            bool ready=links.Enabled;
            var games=Get<ComboBox>(editor,"Game");
            query.Text=personQuery.Text="___previous___";
            games.SelectedItem=other;
            WaitFor(()=>Current(editor)!=null && Current(editor).Target==otherPath && next.Enabled);
            Check(query.Text=="" && personQuery.Text=="" && maps.Items.Count==QuestFlow.For(other.Id).Length &&
                people.Items.Count==NpcPortrait.For(other.Id).Length && tabs.SelectedTab==page,"game picker switches both catalogs");
            games.SelectedItem=GameProfile.All.Single(g=>g.Id==id);
            WaitFor(()=>Current(editor)!=null && Current(editor).Target==path && next.Enabled);
            Check(maps.Items.Count==flows.Length && people.Items.Count==roster.Length,"return to original game");
            if(id=="BGEE")
            {
                personQuery.Text="TIAX";
                var expansion=roster.Single(p=>p.Script=="BDTIAX");
                people.SelectedItem=expansion;
                language.SelectedIndex=1;
                Check(people.SelectedItem==expansion,"manual selection over an exact search match survives translation");
                language.SelectedIndex=0;
            }
            Check(ready,"startup selection has a usable relationship map");
            query.Text=personQuery.Text="___missing___";
            Check(!next.Enabled && !map.Enabled && !profile.Enabled && !links.Enabled && steps.Items.Count==0,"no stale actions on empty search");
            query.Clear();personQuery.Clear();
            var route=flows.First(f=>f.Steps.Length>=2 && f.Steps.Any(s=>f.Steps.Count(t=>t.Key==s.Key)>1));
            int at=Array.FindLastIndex(route.Steps,s=>route.Steps.Count(t=>t.Key==s.Key)>1);
            query.Text=route.Steps[at].Key;
            maps.SelectedItem=route;
            steps.SelectedIndex=at;
            linked.Checked=true;
            var person=(NpcPortrait)people.SelectedItem;
            Check(NpcRelation.For(id).Any(r=>r.Left==person.Script || r.Right==person.Script),"only sourced relationships");
            personQuery.Text=person.Title;
            Check(people.Items.Contains(person),"name search "+person.Title);
            personQuery.Text=person.Script.ToLowerInvariant();
            people.SelectedItem=person;
            editor.Size=editor.MinimumSize;
            language.SelectedIndex=1;
            Application.DoEvents();
            Check(page.Text=="Game guide" && tabs.GetTabRect(6).Right<=tabs.ClientSize.Width && page==tabs.SelectedTab,"English tab visible at minimum size");
            Check(maps.SelectedItem==route && steps.SelectedIndex==at && people.SelectedItem==person && linked.Checked,"bilingual selection retained");
            Check(new Control[]{next,map,profile,links}.All(c=>c.Visible && c.Height>=24 && c.Width>=TextRenderer.MeasureText(c.Text,c.Font).Width),"all actions fit");
            Capture(editor,"minimum-en.png");
            language.SelectedIndex=0;
            var slots=Get<ComboBox>(editor,"Slot");
            slots.SelectedItem=slots.Items.Cast<Slot>().Single(s=>s.GamPath==second);
            Check(Current(editor).Target==second && maps.SelectedItem==route && steps.SelectedIndex==at &&
                people.SelectedItem==person && tabs.SelectedTab==page,"slot picker retains the route and person");
            Inspect(map,"QuestFlowDialog",f=>{
                var chart=(QuestFlowDialog)f;
                Check(chart.Snapshot.Target==second && chart.Selection==route.Steps[at],"map watches the second slot");
                Check(chart.Snapshot.Game.Bytes.SequenceEqual(File.ReadAllBytes(second)) &&
                    !chart.Snapshot.Game.Bytes.SequenceEqual(File.ReadAllBytes(path)),"map reads different progress after slot change");
            });
            slots.SelectedItem=slots.Items.Cast<Slot>().Single(s=>s.GamPath==path);
            var session=Current(editor);
            Check(session.Target==path && !Get<Button>(editor,"Save").Enabled,"return to first slot without edits");
            var gold=Get<NumericUpDown>(editor,"Gold");
            gold.Value++;
            decimal draft=gold.Value;
            Inspect(profile,"NpcProfileDialog",f=>Check(Get<TextBox>(f,"ProfileId").Text==StoryCatalog.Death+person.Script,"exact profile "+person.Script));
            Inspect(links,"NpcRelationDialog",f=>Check(Get<ComboBox>(f,"RelationCenter").Text.Contains(person.Script),"relationship center "+person.Script));
            Inspect(next,"QuestGuideDialog",f=>{
                var parent=Application.OpenForms.OfType<QuestFlowDialog>().Single();
                Check(parent.Snapshot.Target==path && parent.Selection==route.Steps[at],"guide starts at selected node");
                var rows=Get<DataGridView>(f,"GuideRows");
                Check(rows.ReadOnly && (int)rows.CurrentRow.Tag==at &&
                    (string)rows.CurrentRow.Cells[2].Value==route.Steps[at].Key,"guide highlights the same step and code");
            });
            Check(tabs.SelectedTab==page,"dismiss returns to guide");
            Inspect(map,"QuestFlowDialog",f=>Check(((QuestFlowDialog)f).Selection==route.Steps[at],"exact shared-key route and node"),true);
            Check(tabs.SelectedIndex==5 && Get<TabControl>(editor,"WorldPages").Visible,"record navigation reveals original world tab");
            Check(Get<TextBox>(editor,"StoryKey").Text==route.Steps[at].Key ||
                Get<TextBox>(editor,"GlobalName").Text==route.Steps[at].Key ||
                Get<TextBox>(editor,"NpcKey").Text==route.Steps[at].Key,"record key matches selected node");
            Check(gold.Value==draft && Get<Button>(editor,"Save").Enabled && !session.ContentChanged(),"draft retained and no slot write");
            tabs.SelectedTab=page;
            var world=Get<WorldStateView>(editor,"WorldState");
            var game=GameProfile.All.Single(g=>g.Id==id);
            world.SetContext(game,session,null);
            Check(!next.Enabled && map.Enabled && profile.Enabled && links.Enabled,"only resource-dependent guide unavailable");
            world.SetContext(game,null,null);
            Check(!map.Enabled && !profile.Enabled && !links.Enabled && maps.SelectedItem==route && people.SelectedItem==person,"static browsing without a slot");
            world.SetContext(other,null,null);
            Check(query.Text=="" && personQuery.Text=="" && maps.Items.Count==QuestFlow.For(other.Id).Length && people.Items.Count==NpcPortrait.For(other.Id).Length,"game switch clears filters and old content");
        }
        static XElement Settings(string id,string path,string install)
        {
            return new XElement("profile",new XAttribute("id",id),
                new XAttribute("folder",Directory.GetParent(Path.GetDirectoryName(path)).FullName),new XAttribute("slot",path),
                new XAttribute("install",install),new XAttribute("language",id=="BG2EE" ? "en_US" : "zh_CN"));
        }
        [STAThread]
        static int Main(string[] args)
        {
            var dir=AppDomain.CurrentDomain.BaseDirectory;
            var settings=Path.Combine(dir,"使用設定.xml");
            string temp=Path.GetFullPath(Path.GetTempPath());
            if(args.Length!=5 || !dir.StartsWith(temp,StringComparison.OrdinalIgnoreCase) || File.Exists(settings)) return 2;
            foreach(int n in new[]{1,3,4})
            {
                args[n]=Path.GetFullPath(args[n]);
                if(!args[n].StartsWith(temp,StringComparison.OrdinalIgnoreCase) || !File.Exists(args[n])) return 2;
            }
            var other=GameProfile.All.First(g=>g.Id!=args[0]);
            new XElement("settings",new XAttribute("game",args[0]),Settings(args[0],args[1],args[2]),
                Settings(other.Id,args[4],"")).Save(settings);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            int result=1;
            using(var editor=new EditorForm {StartPosition=FormStartPosition.Manual,Location=new Point(-6000,-6000),ShowInTaskbar=false})
            {
                editor.Shown+=delegate {editor.BeginInvoke(new Action(delegate {
                    try {Run(editor,args[0],args[1],args[3],other,args[4]);result=0;}
                    catch(Exception e) {Console.Error.WriteLine(e);}
                    finally {editor.Dispose();Application.ExitThread();}
                }));};
                Application.Run(editor);
            }
            return result;
        }
    }
}
