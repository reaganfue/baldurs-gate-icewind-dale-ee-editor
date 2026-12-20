using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace ThreeRealms
{
    // Use a real GAM as a read-only template. Both working files live in a unique test directory.
    internal static class ComparisonChecks
    {
        static void Need(bool ok,string message) { if (!ok) throw new InvalidDataException(message); }
        static T Field<T>(Control host,string name) where T:Control
        {
            var item = host.Controls.Find(name,true).OfType<T>().SingleOrDefault();
            Need(item!=null,"Missing "+name);
            return item;
        }
        static Button Button(Control host,string name) { return Field<Button>(host,name); }
        static void Open(Control host,string name,Action<Form> check)
        {
            Exception error = null;
            bool shown = false;
            using (var watch = new Timer { Interval=55 })
            {
                watch.Tick += delegate {
                    watch.Stop();
                    var modal = Application.OpenForms.Cast<Form>().FirstOrDefault(f=>f.Modal);
                    try
                    {
                        Need(modal!=null && modal.Name=="ComparisonDialog","Missing comparison dialog");
                        shown = true;
                        check(modal);
                    }
                    catch(Exception ex) { error=ex; }
                    finally { if(modal!=null && modal.Visible) modal.Close(); }
                };
                watch.Start();
                Button(host,name).PerformClick();
            }
            if(error!=null) throw error;
            Need(shown,"Inactive "+name);
        }
        static DataGridViewRow Locate(Form dialog,string name)
        {
            Field<TextBox>(dialog,"ComparisonSearch").Text=name;
            var grid=Field<DataGridView>(dialog,"ComparisonList");
            var row=grid.Rows.Cast<DataGridViewRow>().SingleOrDefault(r=>(string)r.Cells[2].Value==name);
            Need(row!=null,"No row "+name);
            grid.CurrentCell=row.Cells[1];
            return row;
        }
        static void Select(Form dialog,string name)
        {
            var row=Locate(dialog,name);
            Need(Button(dialog,"ToggleDifference").Enabled,"Unexpected lock "+name);
            Button(dialog,"ToggleDifference").PerformClick();
            Need((bool)row.Cells[0].Value,"Not checked "+name);
        }
        static void Review(Form dialog,int count)
        {
            var review = Button(dialog,"PreviewDifferences");
            Need(review.Enabled,"Preview disabled");
            review.PerformClick();
            var grid = Field<DataGridView>(dialog,"ComparisonList");
            Need(grid.RowCount==count && Button(dialog,"ApplyDifferences").Visible &&
                grid.Rows.Cast<DataGridViewRow>().All(r=>(bool)r.Cells[0].Value),"Hidden selection or extra values in preview");
        }
        static void Picture(Form dialog,string[] args,string name)
        {
            if(args.Length<2) return;
            Application.DoEvents();
            using (var image=new Bitmap(dialog.ClientSize.Width,dialog.ClientSize.Height))
            {
                dialog.Controls[0].DrawToBitmap(image,new Rectangle(Point.Empty,dialog.Controls[0].Size));
                image.Save(Path.Combine(args[1],name+".png"));
            }
        }
        static string Save(string root,string folder,byte[] data)
        {
            string path=Path.Combine(Directory.CreateDirectory(Path.Combine(root,folder)).FullName,"BALDUR.GAM");
            File.WriteAllBytes(path,data);
            return path;
        }
        static void ChangeFile(string path,byte[] original)
        {
            var changed=(byte[])original.Clone();
            changed[0x18]^=1;
            var time=File.GetLastWriteTimeUtc(path);
            File.WriteAllBytes(path,changed);
            File.SetLastWriteTimeUtc(path,time);
        }
        static void Run(string[] args,string temp)
        {
            byte[] original=Slot.ReadGam(args[0]);
            var local=SaveData.Parse(original);
            local.Globals.Set("LOCAL_ONLY",37);
            local.Globals.Set("DRIZZTGNOLLS",4);
            local.Globals.Set("DREAM",5);
            var other=SaveData.Parse(original);
            other.Globals.Set("DRIZZTGNOLLS",12);
            other.Globals.Set("SPRITE_IS_DEADDRIZZT",0);
            other.Globals.Set("DREAM",-1);
            other.Globals.Set("HELPDRIZZT",1);
            other.Globals.Set("BAD_TYPE",3);
            other.Globals.Set("DUPLICATE_A",1);
            other.Globals.Set("DUPLICATE_B",2);
            other.Globals.Set("MOD_TEST",Int32.MinValue);
            other.Globals.Set("BD_BRIDGEFORT_SAVED",1);
            other.Globals.Set("BD_BRIDGEFORT_SURRENDERED",1);
            byte[] imported=other.Bytes;
            imported[SaveData.Parse(imported).Globals.Find("BAD_TYPE").Offset+0x20]=6;
            System.Text.Encoding.ASCII.GetBytes("duplicate_a").CopyTo(imported,
                SaveData.Parse(imported).Globals.Find("DUPLICATE_B").Offset);
            string path=Save(temp,"000000001-目前進度",local.Bytes);
            string source=Save(temp,"000000002-對照進度",imported);
            var session=new SaveSession(path);
            var v=session.Game.Globals;
            v.Set("DRIZZTGNOLLS",7);
            v.Remove("DREAM");
            v.Set("KEEP_ME",42);
            byte[] initial=session.Game.Bytes;
            using (var host=new Form { Font=new Font("Microsoft JhengHei UI",10), ClientSize=new Size(878,350),
                ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,Location=new Point(-6000,-6000) })
            {
                var prefs=new Preferences();
                var world=new WorldStateView(prefs) { Dock=DockStyle.Fill };
                host.Controls.Add(world);
                host.Show();
                world.SetContext(GameProfile.All[0],session,null);
                var tabs=Field<TabControl>(host,"WorldPages");
                int events=0;
                world.Changed+=delegate { events++; };
                Need(!Button(host,"BringGlobals").Enabled,"Import without a source");
                world.SetComparison(source);
                using(var language=prefs.Ui.Picker())
                {
                    language.SelectedIndex=1;
                    using(var picker=new ReadOnlySlotDialog(GameProfile.All[0],prefs,path,"比較存檔",host.Font))
                        Need(picker.Text.Contains("Compare saves") && Button(picker,"UseSourceSlot").Text=="Use this save",
                            "English source picker missing: "+picker.Text);
                    Open(host,"BringGlobals",dialog=>{
                        var group=Field<ComboBox>(dialog,"ComparisonGroup");
                        var grid=Field<DataGridView>(dialog,"ComparisonList");
                        Need(dialog.Text=="Import save differences" && group.Text=="All differences","English comparison missing");
                        foreach(string name in new[]{"BAD_TYPE","DUPLICATE_A"})
                        {
                            string reason=Locate(dialog,name).Cells[0].ToolTipText;
                            Need(!Button(dialog,"ToggleDifference").Enabled && reason.Contains(name=="BAD_TYPE" ? "type" : "Duplicate"),
                                "Read-only reason: "+reason);
                        }
                        Select(dialog,"HELPDRIZZT");
                        Select(dialog,"MOD_TEST");
                        Field<TextBox>(dialog,"ComparisonSearch").Clear();
                        group.SelectedIndex=4;
                        Need(group.Text=="Selected" && grid.RowCount==2,"Display label broke the selected filter");
                        Locate(dialog,"MOD_TEST");
                        Button(dialog,"ToggleDifference").PerformClick();
                        Need(grid.RowCount==0,"Unchecked entry still visible");
                        Review(dialog,1);
                        Need(grid.Columns[4].HeaderText=="Proposed" && (string)grid[2,0].Value=="HELPDRIZZT" &&
                            Button(dialog,"ApplyDifferences").Text=="Apply to draft","Wrong English preview");
                        Picture(dialog,args,"EnglishPreview");
                        Button(dialog,"CancelDifferences").PerformClick();
                    });
                    Need(events==0 && initial.SequenceEqual(session.Game.Bytes) && imported.SequenceEqual(File.ReadAllBytes(source)),
                        "English comparison wrote to the draft or source");
                    Open(host,"BringGlobals",dialog=>{
                        Select(dialog,"BD_BRIDGEFORT_SAVED");
                        Select(dialog,"BD_BRIDGEFORT_SURRENDERED");
                        Review(dialog,2);
                        Need(Field<Label>(dialog,"ComparisonStatus").Text.Contains("surrender"),
                            "Missing English Bridgefort warning");
                        Button(dialog,"CancelDifferences").PerformClick();
                    });
                    language.SelectedIndex=0;
                }
                Console.WriteLine("PASS English source, selected filter, uncheck, preview and byte-identical cancellation");
                Open(host,"BringGlobals",dialog=>{
                    Need(!Button(dialog,"PreviewDifferences").Enabled,"Preselected a difference");
                    foreach(string name in new[]{"LOCAL_ONLY","BAD_TYPE","DUPLICATE_A"})
                    {
                        Locate(dialog,name);
                        Need(!Button(dialog,"ToggleDifference").Enabled,"Unsafe selection "+name);
                    }
                    Select(dialog,"BD_BRIDGEFORT_SAVED");
                    Select(dialog,"BD_BRIDGEFORT_SURRENDERED");
                    Review(dialog,2);
                    Need(Field<Label>(dialog,"ComparisonStatus").Text.Contains("投降"),"Missing projected conflict");
                    Button(dialog,"BackToDifferences").PerformClick();
                    Button(dialog,"CancelDifferences").PerformClick();
                });
                Need(events==0 && initial.SequenceEqual(session.Game.Bytes),"Cancellation modified draft");
                Open(host,"BringGlobals",dialog=>{
                    Select(dialog,"HELPDRIZZT");
                    Select(dialog,"MOD_TEST");
                    Review(dialog,2);
                    v.Set("MOD_TEST",17);
                    Button(dialog,"ApplyDifferences").PerformClick();
                    Need(dialog.DialogResult!=DialogResult.OK && Field<Label>(dialog,"ComparisonStatus").Text.Contains("MOD_TEST") &&
                        v.Find("HELPDRIZZT")==null && v.Find("MOD_TEST").Value==17,
                        "A stale preview replaced a newer draft or partially applied earlier rows");
                    v.Revert("MOD_TEST");
                });
                Need(events==0 && initial.SequenceEqual(session.Game.Bytes),"Stale preview altered another row");
                tabs.SelectedIndex=2;
                Open(host,"StoryBring",dialog=>{
                    var category=Field<ComboBox>(dialog,"ComparisonGroup");
                    Need((string)category.SelectedItem=="劇情與人物","Unexpected initial group");
                    Select(dialog,"DRIZZTGNOLLS");
                    Select(dialog,"DREAM");
                    category.SelectedItem="NPC 死亡紀錄";
                    Select(dialog,"SPRITE_IS_DEADDRIZZT");
                    category.SelectedIndex=0;
                    Select(dialog,"MOD_TEST");
                    Review(dialog,4);
                    var grid=Field<DataGridView>(dialog,"ComparisonList");
                    Need(grid.Rows.Cast<DataGridViewRow>().Any(r=>(string)r.Cells[2].Value=="DREAM" &&
                        (string)r.Cells[3].Value=="待刪除" && (string)r.Cells[4].Value=="-1"),"Pending deletion not disclosed");
                    Need(Field<Label>(dialog,"ComparisonStatus").Text.Contains("2 筆草稿"),"No overwrite count");
                    Need(initial.SequenceEqual(session.Game.Bytes),"Preview mutated the target");
                    Picture(dialog,args,"BatchPreview");
                    Button(dialog,"ApplyDifferences").PerformClick();
                    Need(dialog.DialogResult==DialogResult.OK,"Apply failed: "+Field<Label>(dialog,"ComparisonStatus").Text);
                });
                Need(events==1 && v.Find("DRIZZTGNOLLS").Value==12 && v.Find("DREAM").Value==-1 &&
                    v.Find("SPRITE_IS_DEADDRIZZT").Value==0 && v.Find("MOD_TEST").Value==Int32.MinValue &&
                    v.Find("HELPDRIZZT")==null && v.Find("LOCAL_ONLY").Value==37 && v.Find("KEEP_ME").Value==42,
                    "Incorrect batch or unselected change");
                Need(File.ReadAllBytes(path).SequenceEqual(local.Bytes) && File.ReadAllBytes(source).SequenceEqual(imported),
                    "Draft wrote to disk");
                tabs.SelectedIndex=3;
                Button(host,"NpcClearCompare").PerformClick();
                Button(host,"NpcRevertBatch").PerformClick();
                Need(events==2 && initial.SequenceEqual(session.Game.Bytes) && v.Find("DREAM").Changed &&
                    !v.Find("DREAM").Value.HasValue && v.Find("MOD_TEST")==null,"Did not restore exact pre-import draft");
                world.SetComparison(source);
                Open(host,"NpcBring",dialog=>{
                    Select(dialog,"SPRITE_IS_DEADDRIZZT");
                    Review(dialog,1);
                    Button(dialog,"ApplyDifferences").PerformClick();
                });
                Field<ComboBox>(host,"NpcState").SelectedIndex=0;
                Field<TextBox>(host,"NpcSearch").Text="DRIZZT";
                Field<ComboBox>(host,"NpcChoice").SelectedIndex=2;
                Button(host,"NpcApply").PerformClick();
                Need(v.Find("SPRITE_IS_DEADDRIZZT").Value==1 && !Button(host,"NpcRevertBatch").Enabled,
                    "Undo could overwrite a later manual change");
                tabs.SelectedIndex=0;
                var pending=session.Game.Bytes;
                // Request rename access without actually renaming or deleting a file.
                // An ordinary shared digest read permits replacement while the other slot is being checked.
                foreach(bool first in new[]{true,false})
                {
                    using(var pendingRename=new FileStream(first?source:path,FileMode.Open,
                        System.Security.AccessControl.FileSystemRights.Delete,FileShare.ReadWrite|FileShare.Delete,
                        4096,FileOptions.None))
                    {
                        Open(host,"BringGlobals",dialog=>{
                            Select(dialog,"HELPDRIZZT");
                            Select(dialog,"MOD_TEST");
                            Review(dialog,2);
                            Button(dialog,"ApplyDifferences").PerformClick();
                            Need(dialog.DialogResult!=DialogResult.OK && Field<Label>(dialog,"ComparisonStatus").Text.Contains(first?"對照":"目前"),
                                "Replaceable slot accepted during validation");
                        });
                    }
                    Need(session.Game.Bytes.SequenceEqual(pending),"Staged values from a replaceable file");
                }
                foreach(bool first in new[]{true,false})
                {
                    Open(host,"BringGlobals",dialog=>{
                        Select(dialog,"HELPDRIZZT");
                        Select(dialog,"MOD_TEST");
                        Review(dialog,2);
                        ChangeFile(first?source:path,first?imported:local.Bytes);
                        Button(dialog,"ApplyDifferences").PerformClick();
                        Need(dialog.Visible && Field<Label>(dialog,"ComparisonStatus").Text.Contains(first?"對照":"目前"),
                            "Changed file not detected");
                    });
                    Need(session.Game.Bytes.SequenceEqual(pending),"Partial import after file conflict");
                    if(first)
                    {
                        File.WriteAllBytes(source,imported);
                        world.SetComparison(source);
                    }
                }
                world.SetContext(GameProfile.All[0],new SaveSession(source),null);
                Need(!Button(host,"RevertBatch").Enabled && !Button(host,"BringGlobals").Enabled,
                    "Previous batch survived a new target");
                // The GAM files match their original bytes here. Only an area archive is changed.
                string cleanTarget=Save(temp,"000000004-目標資料夾",local.Bytes);
                string cleanSource=Save(temp,"000000005-對照資料夾",imported);
                byte[] area=new byte[32];
                foreach(string file in new[]{cleanSource,cleanTarget})
                    File.WriteAllBytes(Path.ChangeExtension(file,"SAV"),area);
                foreach(string file in new[]{cleanSource,cleanTarget})
                {
                    var fullSlot=new SaveSession(cleanTarget);
                    fullSlot.Game.Globals.Set("KEEP_ME",42);
                    byte[] savedDraft=fullSlot.Game.Bytes;
                    world.SetContext(GameProfile.All[0],fullSlot,null);
                    world.SetComparison(cleanSource);
                    Open(host,"BringGlobals",dialog=>{
                        Select(dialog,"DRIZZTGNOLLS");
                        Select(dialog,"MOD_TEST");
                        Review(dialog,2);
                        ChangeFile(Path.ChangeExtension(file,"SAV"),area);
                        Button(dialog,"ApplyDifferences").PerformClick();
                        Need(dialog.DialogResult!=DialogResult.OK &&
                            Field<Label>(dialog,"ComparisonStatus").Text.Contains(file==cleanSource ? "對照" : "目前"),
                            "A changed SAV was ignored");
                    });
                    Need(savedDraft.SequenceEqual(fullSlot.Game.Bytes),"Area conflict did not preserve the draft");
                }
                Console.WriteLine("PASS duplicate keys, changed draft and same-length, same-time SAV conflicts on both sides");
                if (args.Length>=4)
                {
                    var destination=new SaveSession(Save(temp,"000000003-一代早期",original));
                    world.SetContext(GameProfile.All[0],destination,null);
                    var cloud=File.ReadAllBytes(args[2]);
                    world.SetComparison(args[2]);
                    foreach(var invalid in new[]{destination.Target,args[3]})
                    {
                        bool rejected=false;
                        try { world.SetComparison(invalid); }
                        catch(InvalidDataException ex)
                        {
                            rejected=ex.Message.Contains(invalid==destination.Target ? "另一份" : "跨代繼承");
                        }
                        Need(rejected,"Same slot or known BG2 source accepted for BG1");
                    }
                    Open(host,"BringGlobals",dialog=>{
                        Select(dialog,"HELPDRIZZT");
                        Select(dialog,"SPRITE_IS_DEADDRIZZT");
                        Review(dialog,2);
                        Picture(dialog,args,"DrizztBatch");
                        Button(dialog,"ApplyDifferences").PerformClick();
                        Need(dialog.DialogResult==DialogResult.OK,"Steam source rejected");
                    });
                    var draft=destination.Game.Globals;
                    Need(draft.Find("HELPDRIZZT").Value==1 && draft.Find("SPRITE_IS_DEADDRIZZT").Value==1 &&
                        draft.Find("DRIZZTGNOLLS")==null && draft.Find("DRIZZTFIGHT")==null,
                        "Unexpected change to unselected encounter or fight");
                    Button(host,"RevertBatch").PerformClick();
                    Need(!draft.HasChanges && original.SequenceEqual(destination.Game.Bytes) &&
                        original.SequenceEqual(File.ReadAllBytes(destination.Target)) && cloud.SequenceEqual(File.ReadAllBytes(args[2])),
                        "Cloud comparison did not undo exactly or wrote to disk");
                    Console.WriteLine("PASS local/Steam selection, same-slot and foreign-game rejection, unchanged cloud and target");
                }
                Need(original.SequenceEqual(Slot.ReadGam(args[0])),"Source template changed");
            }
        }
        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            string temp=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"Comparison-"+Guid.NewGuid().ToString("N"))).FullName;
            try
            {
                Run(args,temp);
                Console.WriteLine("PASS same-game selection, preview, cancellation, signed values, exact undo and stale files");
                return 0;
            }
            catch(Exception error) { Console.Error.WriteLine(error); return 1; }
            finally { Directory.Delete(temp,true); }
        }
    }
}
