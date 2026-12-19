using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal static class RelatedChecks
    {
        static void Need(bool ok,string error) { if (!ok) throw new InvalidDataException(error); }
        static T Find<T>(Control parent,string name) where T:Control
        {
            var result = parent.Controls.Find(name,true).OfType<T>().SingleOrDefault();
            Need(result!=null,"Missing control "+name);
            return result;
        }
        static Button Button(Control parent,string name) { return Find<Button>(parent,name); }
        static DataGridView Table(Control window) { return Find<DataGridView>(window,"RelatedList"); }
        static void Choose(Form dialog,string key,int? value)
        {
            var grid=Table(dialog);
            var row=grid.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Cells[1].Value==key);
            grid.CurrentCell=row.Cells[0];
            var box=Find<ComboBox>(dialog,"RelatedChoice");
            Need(box.Enabled,"No choice for "+key);
            if (value.HasValue)
                box.SelectedItem=box.Items.OfType<StoryChoice>().Single(c=>c.Value==value);
            else box.SelectedIndex=0;
        }
        static void Open(Form host,string name,Action<Form> check)
        {
            Exception failure=null;
            bool ran=false;
            using(var timer=new Timer {Interval=55})
            {
                timer.Tick+=delegate {
                    timer.Stop();
                    var modal=Application.OpenForms.Cast<Form>().SingleOrDefault(f=>f.Modal);
                    try { Need(modal!=null,"Missing dialog"); ran=true; check(modal); }
                    catch(Exception ex) { failure=ex; }
                    finally { if(modal!=null && modal.Visible) modal.Close(); }
                };
                timer.Start();
                Button(host,name).PerformClick();
            }
            if(failure!=null) throw failure;
            Need(ran,"Could not open "+name);
        }
        static void Preview(Form dialog,int count)
        {
            Button(dialog,"PreviewRelated").PerformClick();
            Need(Button(dialog,"ApplyRelated").Visible && Button(dialog,"ApplyRelated").Enabled &&
                Table(dialog).RowCount==count,"Preview row count or submit state");
        }
        static string Save(string root,string folder,byte[] data)
        {
            string path=Path.Combine(Directory.CreateDirectory(Path.Combine(root,folder)).FullName,"BALDUR.GAM");
            File.WriteAllBytes(path,data);
            return path;
        }
        static void Picture(Form dialog,string[] args,string label)
        {
            if(args.Length<3) return;
            Application.DoEvents();
            var body=dialog.Controls[0];
            using(var bitmap=new Bitmap(body.Width,body.Height))
            {
                body.DrawToBitmap(bitmap,new Rectangle(Point.Empty,bitmap.Size));
                bitmap.Save(Path.Combine(args[2],label+".png"));
            }
        }
        static void Run(string[] args,string temp)
        {
            var one=SaveData.Parse(Slot.ReadGam(args[0]));
            one.Globals.Set("HELPDRIZZT",1);
            one.Globals.Set("DRIZZTGNOLLS",5);
            one.Globals.Set("DRIZZTFIGHT",1);
            string path=Save(temp,"000000001-一代測試",one.Bytes);
            var session=new SaveSession(path);
            var values=session.Game.Globals;
            values.Remove("HELPDRIZZT");
            values.Set("DRIZZTGNOLLS",8);
            var initial=session.Game.Bytes;
            using(var host=new Form {Font=new Font("Microsoft JhengHei UI",10),ClientSize=new Size(980,480),
                ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,Location=new Point(-5500,-5500)})
            {
                var world=new WorldStateView(new Preferences()){Dock=DockStyle.Fill};
                host.Controls.Add(world);
                host.Show();
                world.SetContext(GameProfile.All[0],session,null);
                var tabs=Find<TabControl>(host,"WorldPages");
                int events=0;
                world.Changed+=delegate {events++;};
                tabs.SelectedIndex=2;
                Find<TextBox>(host,"StorySearch").Text="DRIZZTGNOLLS";
                Open(host,"StoryRelated",dialog=>{
                    Need(!Button(dialog,"PreviewRelated").Enabled && !Table(dialog).Columns[4].Visible,
                        "Preview selected by default or extra comparison");
                    Choose(dialog,"DRIZZTFIGHT",1);
                    Need(!Button(dialog,"PreviewRelated").Enabled,"Identical value counted as change");
                    Choose(dialog,"HELPDRIZZT",0);
                    Choose(dialog,"SPRITE_IS_DEADDRIZZT",1);
                    Choose(dialog,"DRIZZTGNOLLS",13);
                    Need(!Button(dialog,"OpenRelated").Enabled,"Could lose unsaved choices when jumping");
                    Picture(dialog,args,"RelatedEdit");
                    Preview(dialog,3);
                    Need(Find<Label>(dialog,"RelatedStatus").Text.Contains("2 筆草稿"),"Pending drafts not disclosed");
                    Button(dialog,"BackRelated").PerformClick();
                    Choose(dialog,"DRIZZTGNOLLS",null);
                    Preview(dialog,2);
                    Button(dialog,"CloseRelated").PerformClick();
                });
                Need(events==0 && initial.SequenceEqual(session.Game.Bytes),"Cancel modified draft");
                tabs.SelectedIndex=3;
                Find<TextBox>(host,"NpcSearch").Text="崔斯特瑞姆";
                Open(host,"NpcRelated",dialog=>{
                    Choose(dialog,"SPRITE_IS_DEADDRIZZT",0);
                    Choose(dialog,"DRIZZTGNOLLS",12);
                    Choose(dialog,"HELPDRIZZT",1);
                    Preview(dialog,3);
                    Picture(dialog,args,"RelatedPreview");
                    Need(initial.SequenceEqual(session.Game.Bytes),"Preview changed draft");
                    Button(dialog,"ApplyRelated").PerformClick();
                    Need(dialog.DialogResult==DialogResult.OK,"Manual set failed");
                });
                Need(events==1 && values.Find("HELPDRIZZT").Value==1 && values.Find("DRIZZTGNOLLS").Value==12 &&
                    values.Find("SPRITE_IS_DEADDRIZZT").Value==0 && values.Find("DRIZZTFIGHT").Value==1 &&
                    File.ReadAllBytes(path).SequenceEqual(one.Bytes),"Applied incorrect values or changed the file");
                values.Set("KEEP_THIS",17);
                tabs.SelectedIndex=2;
                Find<TextBox>(host,"StorySearch").Text="DRIZZTFIGHT";
                var fight=Find<ComboBox>(host,"StoryChoice");
                fight.SelectedItem=fight.Items.OfType<StoryChoice>().Single(c=>c.Value==0);
                Button(host,"StoryApply").PerformClick();
                Need(events==2 && values.Find("DRIZZTFIGHT").Value==0,"Could not edit an unselected row");
                Need(Button(host,"StoryRevertBatch").Text=="復原調整","Wrong undo action");
                Button(host,"StoryRevertBatch").PerformClick();
                Need(events==3 && values.Find("DRIZZTFIGHT").Value==0 &&
                    values.Find("KEEP_THIS").Value==17 && !values.Find("HELPDRIZZT").Value.HasValue &&
                    values.Find("HELPDRIZZT").Changed && values.Find("SPRITE_IS_DEADDRIZZT")==null,"Incorrect undo");
                Button(host,"StoryUndo").PerformClick();
                values.Revert("KEEP_THIS");
                Need(initial.SequenceEqual(session.Game.Bytes),"Undo failed byte comparison");
                var comparison=SaveData.Parse(Slot.ReadGam(args[0]));
                comparison.Globals.Set("SPRITE_IS_DEADDRIZZT",1);
                comparison.Globals.Set("DRIZZTGNOLLS",13);
                byte[] bytes=comparison.Bytes;
                bytes[SaveData.Parse(bytes).Globals.Find("SPRITE_IS_DEADDRIZZT").Offset+0x20]=7;
                string other=Save(temp,"000000004-唯讀對照",bytes);
                world.SetComparison(other);
                Find<TextBox>(host,"StorySearch").Text="DRIZZTGNOLLS";
                Open(host,"StoryRelated",dialog=>{
                    var grid=Table(dialog);
                    var death=grid.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Cells[1].Value=="SPRITE_IS_DEADDRIZZT");
                    grid.CurrentCell=death.Cells[0];
                    Need(grid.Columns[4].Visible && (string)death.Cells[4].Value=="無法判讀" &&
                        !Find<ComboBox>(dialog,"RelatedChoice").Enabled,"Ambiguous comparison enabled a new death record");
                    Choose(dialog,"DRIZZTGNOLLS",12);
                    Preview(dialog,1);
                    Need((string)grid[4,0].Value=="13","Preview lost the independent comparison value");
                    Button(dialog,"ApplyRelated").PerformClick();
                });
                Need(values.Find("DRIZZTGNOLLS").Value==12 && values.Find("SPRITE_IS_DEADDRIZZT")==null &&
                    bytes.SequenceEqual(File.ReadAllBytes(other)),"Manual selection imported from unrelated source");
                Button(host,"StoryRevertBatch").PerformClick();
                world.SetComparison(null);
                Need(initial.SequenceEqual(session.Game.Bytes),"Undo after comparison failed");
                Find<TextBox>(host,"StorySearch").Text="DRIZZTGNOLLS";
                Open(host,"StoryRelated",dialog=>{
                    Choose(dialog,"DRIZZTGNOLLS",13);
                    Choose(dialog,"HELPDRIZZT",0);
                    Preview(dialog,2);
                    values.Set("HELPDRIZZT",1);
                    Button(dialog,"ApplyRelated").PerformClick();
                    Need(dialog.DialogResult!=DialogResult.OK && values.Find("HELPDRIZZT").Value==1 &&
                        values.Find("DRIZZTGNOLLS").Value==8,"Stale preview overwrote another draft");
                    values.Remove("HELPDRIZZT");
                });
                Open(host,"StoryRelated",dialog=>{
                    Choose(dialog,"DRIZZTGNOLLS",13);
                    Preview(dialog,1);
                    var time=File.GetLastWriteTimeUtc(path);
                    var edited=one.Bytes;
                    edited[0x18]^=1;
                    File.WriteAllBytes(path,edited);
                    File.SetLastWriteTimeUtc(path,time);
                    Button(dialog,"ApplyRelated").PerformClick();
                    Need(dialog.DialogResult!=DialogResult.OK && initial.SequenceEqual(session.Game.Bytes),
                        "Changed target accepted");
                });
                var two=SaveData.Parse(Slot.ReadGam(args[1]));
                two.Globals.Set("GORFWONFIGHT",1);
                two.Globals.Set("NEERA_ROMANCE",3);
                two.Globals.Set("DORN_ROMANCE_2",2);
                var second=new SaveSession(Save(temp,"000000002-二代測試",two.Bytes));
                world.SetContext(GameProfile.All[1],second,null);
                tabs.SelectedIndex=2;
                Find<TextBox>(host,"StorySearch").Text="MAZZYWONFIGHT";
                Open(host,"StoryRelated",dialog=>{
                    Choose(dialog,"MAZZYWONFIGHT",1);
                    Preview(dialog,1);
                    Need(Find<Label>(dialog,"RelatedStatus").Text.Contains("戈爾夫"),"Missing duel overlap");
                    Button(dialog,"BackRelated").PerformClick();
                    Choose(dialog,"GORFWONFIGHT",0);
                    Preview(dialog,2);
                    Need(!Find<Label>(dialog,"RelatedStatus").Text.Contains("戈爾夫"),"False projected overlap");
                    Button(dialog,"ApplyRelated").PerformClick();
                });
                Need(second.Game.Globals.Find("GORFWONFIGHT").Value==0 &&
                    second.Game.Globals.Find("MAZZYWONFIGHT").Value==1 &&
                    second.Game.Globals.Find("SPRITE_IS_DEADGORF")==null,"Duel changed unselected opponent");
                Console.WriteLine("PASS related story/NPC preview, conflicts, cancellation, exact undo and duel branch updates");
                CheckInheritance(host,tabs,second,one,temp);
                world.SetContext(GameProfile.All[0],new SaveSession(path),null);
                Need(!Button(host,"StoryRevertBatch").Enabled && !Button(host,"InheritanceRevertBatch").Enabled,
                    "Old batch remained available for another game");
            }
        }
        static void CheckInheritance(Form host,TabControl tabs,SaveSession second,SaveData one,string temp)
        {
            const string neera="NEERA_ROMANCE", dorn="DORN_ROMANCE_2";
            one.Globals.Set(neera,0);
            one.Globals.Set(dorn,2);
            one.Globals.Set("SPRITE_IS_DEADDRIZZT",1);
            byte[] source=one.Bytes;
            string path=Save(temp,"000000003-一代來源",source);
            var values=second.Game.Globals;
            values.Remove(neera);
            values.Set(dorn,0);
            var before=second.Game.Bytes;
            var disk=File.ReadAllBytes(second.Target);
            tabs.SelectedIndex=1;
            var view=tabs.SelectedTab.Controls.OfType<InheritanceView>().Single();
            var undo=Button(view,"InheritanceRevertBatch");
            Need(!undo.Enabled,"Unrelated batch shown as inheritance");
            typeof(InheritanceView).GetMethod("LoadSource",BindingFlags.NonPublic|BindingFlags.Instance)
                .Invoke(view,new object[]{path});
            Find<CheckBox>(view,"ConfirmInheritanceSource").Checked=true;
            Find<CheckBox>(view,"Inherit"+neera).Checked=true;
            Find<CheckBox>(view,"Inherit"+dorn).Checked=true;
            var apply=Button(view,"ApplyInheritance");
            Need(apply.Enabled,"No selectable inheritance");
            apply.PerformClick();
            Need(undo.Enabled && values.Find(neera).Value==0 && values.Find(dorn).Value==2 &&
                values.Find("SPRITE_IS_DEADDRIZZT")==null && values.Find("MAZZYWONFIGHT").Value==1,
                "Unselected fields moved on cross-game transfer");
            Button(view,"ClearInheritance").PerformClick();
            Need(undo.Enabled,"Clearing a source lost the previous batch");
            undo.PerformClick();
            Need(!undo.Enabled && before.SequenceEqual(second.Game.Bytes) && values.Find(neera).Changed &&
                !values.Find(neera).Value.HasValue && values.Find(dorn).Value==0,
                "Cross-game undo failed to restore deleted or edited drafts");
            typeof(InheritanceView).GetMethod("LoadSource",BindingFlags.NonPublic|BindingFlags.Instance)
                .Invoke(view,new object[]{path});
            Find<CheckBox>(view,"ConfirmInheritanceSource").Checked=true;
            Find<CheckBox>(view,"Inherit"+neera).Checked=true;
            apply.PerformClick();
            tabs.SelectedIndex=2;
            var across=Button(host,"StoryRevertBatch");
            Need(across.Enabled && across.Text=="復原繼承","Cross-tab undo caption");
            across.PerformClick();
            Need(before.SequenceEqual(second.Game.Bytes) && !across.Enabled && !undo.Enabled,
                "Another tab did not undo the same batch");
            tabs.SelectedIndex=1;
            Need(apply.Enabled,"Checkbox did not survive undo");
            Need(!Find<Label>(view,"InheritanceStatus").Text.Contains("已帶入 1 項至二代草稿"),
                "The inheritance page still claims success after cross-tab undo");
            using(var handle=new FileStream(second.Target,FileMode.Open,FileAccess.ReadWrite,FileShare.Read))
            {
                apply.PerformClick();
                Need(!undo.Enabled && before.SequenceEqual(second.Game.Bytes),"Occupied target changed through inheritance");
            }
            Need(source.SequenceEqual(File.ReadAllBytes(path)) && disk.SequenceEqual(File.ReadAllBytes(second.Target)),
                "Cross-game preview, transfer or undo wrote to disk");
            Console.WriteLine("PASS cross-game apply, clear source, cross-tab undo of prior edits and occupied target");
        }
        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            var temp=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"Related-"+Guid.NewGuid().ToString("N"))).FullName;
            try { Run(args,temp); return 0; }
            catch(Exception ex) {Console.Error.WriteLine(ex);return 1;}
            finally {Directory.Delete(temp,true);}
        }
    }
}
