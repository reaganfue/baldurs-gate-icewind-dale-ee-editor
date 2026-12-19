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
            world.SetContext(GameProfile.All[1],new SaveSession(Fixture(folder,"000000023-重名",duplicate)),catalog);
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
