using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal static class ReferenceViewChecks
    {
        const string Counter="DRIZZTGNOLLS", Death="SPRITE_IS_DEADDRIZZT";
        static void Need(bool ok,string message) { if(!ok) throw new InvalidDataException(message); }
        static T Find<T>(Control host,string name) where T:Control
        {
            var item=host.Controls.Find(name,true).OfType<T>().SingleOrDefault();
            Need(item!=null,"Missing "+name);
            return item;
        }
        static Button Button(Control host,string name) { return Find<Button>(host,name); }
        static DataGridView Grid(Control host,string name) { return Find<DataGridView>(host,name); }
        static void Inspect(Form parent,string button,string name,Action<Form> check)
        {
            bool seen=false;
            Exception failure=null;
            var clock=Stopwatch.StartNew();
            using(var timer=new Timer {Interval=40})
            {
                timer.Tick+=delegate {
                    var dialog=Application.OpenForms.Cast<Form>().LastOrDefault(f=>f!=parent && f.Modal && f.Visible);
                    if(dialog==null) return;
                    timer.Stop();
                    try
                    {
                        Need(!dialog.InvokeRequired && dialog.Name==name,"Unexpected window or thread for "+name);
                        seen=true;
                        check(dialog);
                    }
                    catch(Exception ex) {failure=ex;}
                    finally {if(dialog.Visible) dialog.Close();}
                };
                var trigger=Button(parent,button);
                Need(trigger.Enabled && trigger.Visible,"Inactive "+button);
                timer.Start();
                trigger.PerformClick();
                while(!seen && failure==null && clock.Elapsed.TotalSeconds<40)
                {
                    Application.DoEvents();
                    System.Threading.Thread.Sleep(10);
                }
            }
            if(failure!=null) throw failure;
            Need(seen,"Missing "+name);
        }
        static string SlotPath(string root,string slot,byte[] bytes)
        {
            var path=Path.Combine(Directory.CreateDirectory(Path.Combine(root,slot)).FullName,"BALDUR.GAM");
            File.WriteAllBytes(path,bytes);
            return path;
        }
        static void Dialogue(string folder,string file,string commands)
        {
            var code=Encoding.ASCII.GetBytes(commands);
            using(var writer=new BinaryWriter(File.Create(Path.Combine(folder,file+".DLG"))))
            {
                writer.Write(Encoding.ASCII.GetBytes("DLG V1.0"));
                foreach(int field in new[]{0,52,0,52,52,1,60,0,60,0,0,60,code.Length}) writer.Write(field);
                writer.Write(code);
            }
        }
        static ResourceCatalog Catalog(string root)
        {
            var folder=Directory.CreateDirectory(Path.Combine(root,"override")).FullName;
            var locale=Directory.CreateDirectory(Path.Combine(root,"lang","zh_TW")).FullName;
            using(var writer=new BinaryWriter(File.Create(Path.Combine(locale,"dialog.tlk"))))
            {
                writer.Write(Encoding.ASCII.GetBytes("TLK V1  "));
                writer.Write((ushort)0); writer.Write(0); writer.Write(18);
            }
            using(var writer=new BinaryWriter(File.Create(Path.Combine(root,"chitin.key"))))
            {
                writer.Write(Encoding.ASCII.GetBytes("KEY V1  "));
                writer.Write(0); writer.Write(0); writer.Write(24); writer.Write(24);
            }
            Dialogue(folder,"DRIZZT",
                "Global(\"DRIZZTGNOLLS\",\"GLOBAL\",12)\nGlobal(\"drizztgnolls\",\"GLOBAL\",11)\n"+
                "GlobalGT(\"DRIZZTGNOLLS\",\"GLOBAL\",5)\nSetGlobal(\"DRIZZTGNOLLS\",\"GLOBAL\",12)\n"+
                "!Dead(\"DRIZZT\")\nGlobal(\"HELPDRIZZT\",\"GLOBAL\",0)\n"+
                "Global(\"LOCAL_ONLY\",\"LOCALS\",1)\nGlobal(\"MOD_OTHER\",\"GLOBAL\",-9)\n"+
                "Global(\"AMOD_OTHER_FLAG\",\"GLOBAL\",0)\nGlobal(\"GONE\",\"GLOBAL\",0)\n"+
                "Global(\"BADTYPE\",\"GLOBAL\",1)\nGlobal(\"TIMERONLY\",\"GLOBAL\",TIME_DAY)\n"+
                "Global(\"UNSAVED\",\"GLOBAL\",0)\n");
            Dialogue(folder,"DRIZZT2","Global(\"DRIZZTGNOLLS\",\"GLOBAL\",13)\nGlobal(\"ELSEWHERE\",\"GLOBAL\",1)\n");
            return ResourceCatalog.Open(root,"zh_TW");
        }
        static void Picture(Form form,string[] args,string name)
        {
            if(args.Length<2) return;
            Application.DoEvents();
            using(var bmp=new Bitmap(form.Width,form.Height))
            {
                form.DrawToBitmap(bmp,new Rectangle(Point.Empty,form.Size));
                bmp.Save(Path.Combine(args[1],name+".png"));
            }
        }
        static void Run(string root,string[] args)
        {
            var catalog=Catalog(root);
            var data=SaveData.Parse(Slot.ReadGam(args[0]));
            data.Globals.Set(Counter,11);
            data.Globals.Set("GONE",0);
            data.Globals.Set("MOD_OTHER",-9);
            data.Globals.Set("BADTYPE",1);
            data.Globals.Set("UNUSED",1);
            var saved=data.Bytes;
            saved[SaveData.Parse(saved).Globals.Find("BADTYPE").Offset+0x20]=8;
            var session=new SaveSession(SlotPath(root,"000000001-遭遇",saved));
            var other=SaveData.Parse(saved);
            other.Globals.Set(Counter,13);
            other.Globals.Set(Death,1);
            string source=SlotPath(root,"000000002-對照",other.Bytes);
            var local=session.Game.Globals;
            local.Set(Counter,12);
            local.Set("HELPDRIZZT",0);
            local.Set("MOD_OTHER",-8);
            local.Set("UNUSED",2);
            local.Remove("GONE");
            var before=session.Game.Bytes;
            using(var form=new Form {ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,
                Location=new Point(-5000,-5000),ClientSize=new Size(920,420),Font=new Font("Microsoft JhengHei UI",10)})
            {
                var world=new WorldStateView(new Preferences()){Dock=DockStyle.Fill};
                form.Controls.Add(world);
                form.Show();
                world.SetContext(GameProfile.All[0],session,catalog);
                world.SetComparison(source);
                int changed=0;
                world.Changed+=delegate {changed++;};
                var tabs=Find<TabControl>(form,"WorldPages");
                // Keep the scan unresolved until the modal has opened, regardless of machine speed.
                var pending=typeof(WorldStateView).GetField("pendingIndex",BindingFlags.NonPublic|BindingFlags.Instance);
                var delayed=new TaskCompletionSource<WorldReferences>();
                pending.SetValue(world,delayed.Task);
                Inspect(form,"CheckProgress","ProgressDialog",review=>{
                    var read=Button(review,"ReviewSources");
                    Need(!read.Enabled && read.Text=="查詢中…","Progress did not automatically join the main scan");
                    world.SetContext(GameProfile.All[0],session,Catalog(Path.Combine(root,"replacement")));
                    Need(review.DialogResult==DialogResult.Cancel,"A catalog switch did not cancel the waiting review");
                    delayed.SetResult(WorldReferences.Load(root,"zh_TW"));
                    Application.DoEvents();
                    Need(typeof(WorldStateView).GetField("index",BindingFlags.NonPublic|BindingFlags.Instance)
                        .GetValue(world)==null,"A delayed scan repopulated the replacement catalog");
                });
                var replacement=Path.Combine(root,"replacement");
                File.WriteAllText(Path.Combine(replacement,"override","MISSING.DLG"),"bad");
                var partial=new TaskCompletionSource<WorldReferences>();
                pending.SetValue(world,partial.Task);
                Inspect(form,"CheckProgress","ProgressDialog",review=>{
                    Find<TextBox>(review,"ReviewSearch").Text="does_not_exist";
                    partial.SetResult(WorldReferences.Load(replacement,"zh_TW"));
                    Application.DoEvents();
                    Need(Find<Label>(review,"ReviewImpact").Text.Contains("部分"),
                        "A partial scan must stay visible even with an empty filter");
                });
                world.SetContext(GameProfile.All[0],session,catalog);
                Inspect(form,"CheckProgress","ProgressDialog",review=>{
                    var button=Button(review,"ReviewSources");
                    var impact=Find<Label>(review,"ReviewImpact");
                    Need(button.Enabled && button.Text=="載入腳本索引" && impact.Text.Contains("尚未載入"),
                        "Unloaded index mistaken for no change");
                    button.PerformClick();
                    var watch=Stopwatch.StartNew();
                    while(button.Text!="查看引用…" && watch.Elapsed.TotalSeconds<8)
                    {
                        Application.DoEvents();
                        System.Threading.Thread.Sleep(12);
                    }
                    var filter=Find<ComboBox>(review,"ReviewGroup");
                    filter.SelectedItem="判斷改變";
                    Need(button.Enabled && Grid(review,"ReviewList").RowCount==2,"Expected exactly two changed keys");
                    var query=Find<TextBox>(review,"ReviewSearch");
                    query.Text=Counter;
                    Need(impact.Text.Contains("變為符合 1") && impact.Text.Contains("不再符合 1"),
                        "Wrong impact direction or count");
                    Picture(review,args,"ProgressImpact");
                    Inspect(review,"ReviewSources","ReferenceDialog",refs=>{
                        Find<ComboBox>(refs,"ReferenceResult").SelectedItem="與對照判斷不同";
                        Need(Grid(refs,"ReferenceList").RowCount==2,"Wrong comparison verdict filter");
                    });
                    Need(query.Text==Counter && (string)Grid(review,"ReviewFields")[1,0].Value==Counter,
                        "Closing references lost progress selection");
                    filter.SelectedItem="待儲存";
                    query.Text="GONE";
                    Need(impact.Text.Contains("待刪除"),"Deletion lost its unknown status");
                    query.Text="HELPDRIZZT";
                    Need(impact.Text.Contains("未記錄"),"New field shown as zero before editing");
                    query.Text="UNUSED";
                    Need(impact.Text.Contains("未找到"),"No references reported as unchanged");
                    query.Text="ZZZ_UNKNOWN";
                    Need(!button.Enabled && Grid(review,"ReviewList").RowCount==0,"Button still targets filtered-out key");
                    query.Text=Counter;
                    Inspect(review,"ReviewSources","ReferenceDialog",refs=>{
                        Find<TextBox>(refs,"ReferenceSearch").Text="drizzt.dlg";
                        Find<TextBox>(refs,"SourceSearch").Text=Death;
                        Button(refs,"OpenSourceVariable").PerformClick();
                    });
                });
                Need(tabs.SelectedIndex==3 && Find<TextBox>(form,"NpcKey").Text==Death,"Nested navigation lost NPC");
                tabs.SelectedIndex=2;
                Find<TextBox>(form,"StorySearch").Text=Counter;
                Need(Find<TextBox>(form,"StoryKey").Text==Counter,"Wrong story selected");
                Inspect(form,"StorySources","ReferenceDialog",dialog=>{
                    var list=Grid(dialog,"ReferenceList");
                    Need(list.Columns.Count>=7,"No saved, draft and comparison verdicts on the reference rows");
                    var linked=Grid(dialog,"SourceVariables");
                    Need(list.ReadOnly && linked.ReadOnly && list.Columns[6].Visible,"Cannot compare read-only judgments");
                    var kind=Find<ComboBox>(dialog,"ReferenceKind");
                    var result=Find<ComboBox>(dialog,"ReferenceResult");
                    var search=Find<TextBox>(dialog,"ReferenceSearch");
                    kind.SelectedItem="判斷";
                    search.Text="drizzt.dlg";
                    result.SelectedItem="草稿改變判斷";
                    Need(list.RowCount==2,"Wrong number of changed checks");
                    var equal=list.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Cells[3].Value=="12");
                    Need((string)equal.Cells[4].Value=="不符合" && (string)equal.Cells[5].Value=="符合" &&
                        (string)equal.Cells[6].Value=="不符合","Equality not evaluated independently");
                    Need(linked.RowCount==9 && !linked.Rows.Cast<DataGridViewRow>().Any(r=>
                        (string)r.Cells[1].Value=="ELSEWHERE" || (string)r.Cells[1].Value=="LOCAL_ONLY"),
                        "Wrong exact-source set or duplicate keys");
                    var byName=Find<TextBox>(dialog,"SourceSearch");
                    Picture(dialog,args,"ReferenceImpact");
                    byName.Text="崔斯特瑞姆";
                    Need(linked.Rows.Cast<DataGridViewRow>().Any(r=>(string)r.Cells[1].Value==Death),
                        "Indirect death key missing from alias search");
                    byName.Text="MOD_OTHER";
                    Need((string)linked.CurrentRow.Cells[1].Value=="MOD_OTHER","Partial key took precedence");
                    byName.Clear();
                    result.SelectedItem="草稿符合";
                    Need(list.RowCount==2,"Wrong true checks");
                    result.SelectedItem="草稿不符合";
                    Need(list.RowCount==1,"Wrong false checks");
                    result.SelectedItem="全部結果";
                    kind.SelectedItem="寫入";
                    Need(list.RowCount==1 && (string)list[5,0].Value=="—","Assignment misreported as condition");
                    search.Text="no_such_file";
                    Need(list.RowCount==0 && linked.RowCount==0 && !Button(dialog,"OpenSourceVariable").Enabled,
                        "Stale source after empty filter");
                    search.Clear();
                    byName.Text=Death;
                    Need(linked.RowCount==1 && (string)linked[2,0].Value=="未記錄" &&
                        (string)linked[4,0].Value=="1","Death value imported or absent");
                    Button(dialog,"OpenSourceVariable").PerformClick();
                });
                Need(tabs.SelectedIndex==3 && Find<TextBox>(form,"NpcKey").Text==Death,"Wrong NPC jump");
                Inspect(form,"NpcSources","ReferenceDialog",dialog=>{
                    var list=Grid(dialog,"ReferenceList");
                    Need(list.RowCount==1 && (string)list[5,0].Value=="—","Death inferred from a counter");
                    Find<TextBox>(dialog,"SourceSearch").Text="MOD_OTHER";
                    Button(dialog,"OpenSourceVariable").PerformClick();
                });
                Need(tabs.SelectedIndex==0 && Find<TextBox>(form,"GlobalName").Text=="MOD_OTHER","Wrong raw jump");
                Inspect(form,"GlobalSources","ReferenceDialog",dialog=>{
                    var list=Grid(dialog,"ReferenceList");
                    Need((string)list[4,0].Value=="符合" && (string)list[5,0].Value=="不符合","Signed comparison");
                    Find<TextBox>(dialog,"SourceSearch").Text="HELPDRIZZT";
                    Button(dialog,"OpenSourceVariable").PerformClick();
                });
                Need(tabs.SelectedIndex==2 && Find<TextBox>(form,"StoryKey").Text=="HELPDRIZZT","Wrong story jump");
                Inspect(form,"StorySources","ReferenceDialog",dialog=>{
                    var list=Grid(dialog,"ReferenceList");
                    Need((string)list[4,0].Value=="未記錄" && (string)list[5,0].Value=="符合" &&
                        (string)list[6,0].Value=="未記錄","Missing value treated as zero");
                    Find<ComboBox>(dialog,"ReferenceResult").SelectedItem="草稿改變判斷";
                    Need(list.RowCount==0,"Unknown to true treated as a proven change");
                });
                world.SetComparison(null);
                tabs.SelectedIndex=0;
                foreach(var key in new[]{"GONE","BADTYPE","TIMERONLY"})
                {
                    Find<TextBox>(form,"GlobalSearch").Text=key;
                    Inspect(form,"GlobalSources","ReferenceDialog",dialog=>{
                        var list=Grid(dialog,"ReferenceList");
                        Need(!list.Columns[6].Visible && !Grid(dialog,"SourceVariables").Columns[4].Visible,
                            "Comparison leaked after clearing");
                        string expected=key=="GONE" ? "待刪除" : key=="BADTYPE" ? "無法判讀" : "—";
                        Need((string)list[5,0].Value==expected,"Wrong draft verdict for "+key);
                    });
                }
                Find<TextBox>(form,"GlobalSearch").Text=Counter;
                var otherFolder=Directory.CreateDirectory(Path.Combine(root,"second-install")).FullName;
                var otherCatalog=Catalog(otherFolder);
                Dialogue(Path.Combine(otherFolder,"override"),"DRIZZT","Global(\"DRIZZTGNOLLS\",\"GLOBAL\",9)\n");
                Inspect(form,"CheckProgress","ProgressDialog",review=>{
                    Find<TextBox>(review,"ReviewSearch").Text=Counter;
                    Inspect(review,"ReviewSources","ReferenceDialog",dialog=>{
                        Find<TextBox>(dialog,"ReferenceSearch").Text="DRIZZT.DLG";
                        Find<ComboBox>(dialog,"ReferenceKind").SelectedItem="判斷";
                        Inspect(dialog,"ShowSection","SectionDialog",section=>{
                            Inspect(section,"EditSection","RelatedDialog",plan=>{
                                var choice=Find<ComboBox>(plan,"RelatedChoice");
                                choice.SelectedItem=choice.Items.OfType<StoryChoice>().Single(c=>c.Value==0);
                                Button(plan,"PreviewRelated").PerformClick();
                                Need(Button(plan,"ApplyRelated").Enabled,"No section preview before catalog switch");
                                world.SetContext(GameProfile.All[0],session,otherCatalog);
                                Need(plan.DialogResult==DialogResult.Cancel,"Old plan survived a catalog switch");
                                Button(plan,"ApplyRelated").PerformClick();
                            });
                            Need(section.DialogResult==DialogResult.Cancel,"Old condition block remained open");
                        });
                        Need(dialog.DialogResult==DialogResult.Cancel,"Old references stayed open after the catalog changed");
                    });
                    Need(review.DialogResult==DialogResult.Cancel,"Progress remained tied to a stale catalog");
                });
                Inspect(form,"GlobalSources","ReferenceDialog",dialog=>{
                    Need(Grid(dialog,"ReferenceList").Rows.Cast<DataGridViewRow>().Any(r=>(string)r.Cells[3].Value=="9") &&
                        !Grid(dialog,"ReferenceList").Rows.Cast<DataGridViewRow>().Any(r=>(string)r.Cells[3].Value=="12"),
                        "Old override survived a catalog refresh");
                    world.SetContext(GameProfile.All[0],new SaveSession(source),otherCatalog);
                    Need(dialog.DialogResult==DialogResult.Cancel,"Reference dialog survived a slot change");
                });
                Need(tabs.SelectedIndex==0,"Late selection crossed into a different save");
                world.SetContext(GameProfile.All[0],session,null);
                Inspect(form,"CheckProgress","ProgressDialog",review=>{
                    Need(!Button(review,"ReviewSources").Enabled && Find<Label>(review,"ReviewImpact").Text.Contains("圖鑑"),
                        "Missing catalog must not reuse the previous installation");
                });
                Need(changed==0 && session.Game.Bytes.SequenceEqual(before) &&
                    File.ReadAllBytes(session.Target).SequenceEqual(saved) && File.ReadAllBytes(source).SequenceEqual(other.Bytes),
                    "Inspection changed a draft or file");
            }
        }
        static void CheckPairs(string root,string[] args)
        {
            var catalog=Catalog(root);
            Dialogue(Path.Combine(root,"override"),"PAIR",
                "GlobalsGT(\"Score_A\",\"Score_B\")\nGlobalsLT(\"Score_A\",\"Absent\")\n"+
                "GlobalsEqual(\"Score_A\",\"REMOVED\")\nGlobalsGT(\"Score_A\",\"Dupe\")\n"+
                "GlobalsEqual(\"Score_A\",\"BadField\")\nGlobalsGT(\"Score_B\",\"Score_C\")\n");
            var data=SaveData.Parse(Slot.ReadGam(args[0]));
            data.Globals.Set("SCORE_A",-8);
            Dialogue(Path.Combine(root,"override"),"KNOWN",
                "GlobalsGT(\"DrizztGnolls\",\"HelpDrizzt\")\nGlobal(\"HELPDRIZZT\",\"GLOBAL\",1)\n"+
                "Global(\"DUPE\",\"GLOBAL\",3)\nGlobal(\"REMOVED\",\"GLOBAL\",0)\n");
            data.Globals.Set(Counter,12);
            data.Globals.Set("HELPDRIZZT",0);
            data.Globals.Set("SCORE_B",-4);
            data.Globals.Set("REMOVED",-8);
            data.Globals.Set("DUPE",3);
            data.Globals.Set("COPY",2);
            data.Globals.Set("BADFIELD",0);
            var other=SaveData.Parse(data.Bytes);
            other.Globals.Set("SCORE_A",7);
            other.Globals.Set("SCORE_B",8);
            other.Globals.Set("ABSENT",11);
            var bytes=data.Bytes;
            var entries=SaveData.Parse(bytes).Globals;
            Encoding.ASCII.GetBytes("dupe").CopyTo(bytes,entries.Find("COPY").Offset);
            bytes[entries.Find("BADFIELD").Offset+0x20]=8;
            var target=new SaveSession(SlotPath(root,"000000004-比分",bytes));
            target.Game.Globals.Set("SCORE_A",5);
            target.Game.Globals.Set("SCORE_B",4);
            target.Game.Globals.Remove("REMOVED");
            var comparisonBytes=other.Bytes;
            comparisonBytes[SaveData.Parse(comparisonBytes).Globals.Find("DUPE").Offset+0x20]=8;
            var compared=SlotPath(root,"000000005-對照",comparisonBytes);
            var draft=target.Game.Bytes;
            using(var form=new Form {ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,
                Location=new Point(-5000,-5000),ClientSize=new Size(920,420),Font=new Font("Microsoft JhengHei UI",10)})
            {
                var world=new WorldStateView(new Preferences()){Dock=DockStyle.Fill};
                form.Controls.Add(world);
                form.Show();
                world.SetContext(GameProfile.All[0],target,catalog);
                world.SetComparison(compared);
                Find<TextBox>(form,"GlobalSearch").Text="SCORE_A";
                Inspect(form,"GlobalSources","ReferenceDialog",dialog=>{
                    var linked=Grid(dialog,"SourceVariables");
                    var duplicate=linked.Rows.Cast<DataGridViewRow>().Single(r=>
                        String.Equals((string)r.Cells[1].Value,"dupe",StringComparison.OrdinalIgnoreCase));
                    Need((string)duplicate.Cells[1].Value=="DUPE" && (string)duplicate.Cells[3].Value=="無法判讀",
                        "Mixed-case ambiguous variable must keep the first spelling and stay unreadable");
                    var list=Grid(dialog,"ReferenceList");
                    var filter=Find<ComboBox>(dialog,"ReferenceResult");
                    filter.SelectedItem="草稿改變判斷";
                    Need(list.RowCount==1 && (string)list[4,0].Value=="不符合" && (string)list[5,0].Value=="符合" &&
                        (string)list[6,0].Value=="不符合","Pair verdicts did not use both operands from each snapshot");
                    Need((string)linked.CurrentRow.Cells[1].Value=="SCORE_B","Other operand not selected");
                    Inspect(dialog,"ShowSection","SectionDialog",section=>{
                        var grid=Grid(section,"SectionList");
                        Need(grid.ReadOnly && grid.RowCount==6 && grid.Columns[4].Visible &&
                            Find<ComboBox>(section,"SectionPicker").Items.Count==1,
                            "Expected a single dialogue section and six distinct comparisons");
                        Need(grid.CurrentRow.Cells[1].Value.ToString().Contains("> Score_B") &&
                            (string)grid.CurrentRow.Cells[2].Value=="不符合" && (string)grid.CurrentRow.Cells[3].Value=="符合" &&
                            (string)grid.CurrentRow.Cells[4].Value=="不符合","Lost selected condition or mixed snapshots");
                        var dup=grid.Rows.Cast<DataGridViewRow>().Single(r=>r.Cells[1].Value.ToString().Contains("Dupe"));
                        grid.CurrentCell=dup.Cells[0];
                        var details=Find<TextBox>(section,"SectionDetail");
                        Need(details.Text.Contains("同名") && details.Text.Contains("型別 8") &&
                            grid.Rows.Cast<DataGridViewRow>().Any(r=>r.Cells[3].Value.ToString().Contains("待刪除")),
                            "Lost ambiguous operands in the section");
                        Picture(section,args,"PairSection");
                        Need(!Button(section,"EditSection").Enabled && Find<TabControl>(section,"SectionPages").TabCount==1,
                            "Unknown pair offered edits or invented a dialogue response");
                    });
                    filter.SelectedItem="條件有腳本動作";
                    Need(filter.Text=="條件有腳本動作" && list.RowCount==0 && !Button(dialog,"ShowSection").Enabled,
                        "Missing action filter or a spurious dialogue action");
                    filter.SelectedItem="動作可反查條件";
                    Need(filter.Text=="動作可反查條件" && list.RowCount==0,
                        "A dialogue expression was treated as an indexed write");
                    filter.SelectedItem="與對照判斷不同";
                    Need(list.RowCount==1,"Pair difference missing");
                    filter.SelectedItem="草稿缺值或無法判讀";
                    var unknown=list.Rows.Cast<DataGridViewRow>().ToArray();
                    Need(unknown.Length==4 && unknown.Count(r=>r.Cells[5].Value.ToString().Contains("無法判讀"))==2 &&
                        unknown.Any(r=>r.Cells[5].Value.ToString().Contains("待刪除") && (string)r.Cells[4].Value=="符合") &&
                        unknown.Any(r=>r.Cells[5].Value.ToString().Contains("未記錄") && (string)r.Cells[6].Value=="符合"),
                        "A missing, removed, unreadable or duplicate operand was treated as numeric");
                    var dupe=unknown.Single(r=>r.Cells[2].Value.ToString().Contains("Dupe"));
                    var bad=unknown.Single(r=>r.Cells[2].Value.ToString().Contains("BadField"));
                    Need(dupe.Cells[4].ToolTipText.Contains("同名") && dupe.Cells[5].ToolTipText.Contains("同名") &&
                        dupe.Cells[6].ToolTipText.Contains("型別 8") && bad.Cells[5].ToolTipText.Contains("型別 8") &&
                        bad.Cells[6].ToolTipText.Length==0 && duplicate.Cells[3].ToolTipText.Contains("同名") &&
                        duplicate.Cells[4].ToolTipText.Contains("型別 8"),"Missing or mixed reasons for unknown pair operands");
                    list.CurrentCell=dupe.Cells[0];
                    var note=Find<TextBox>(dialog,"ReferenceLimits");
                    Need(note.Text.Contains("DUPE") && note.Text.Contains("同名") && note.Text.Contains("型別 8"),
                        "Selecting a pair must explain ambiguous values without a mouse");
                    Picture(dialog,args,"PairReasons");
                    list.CurrentCell=bad.Cells[0];
                    Need(!note.Text.Contains("同名") && note.Text.Contains("型別 8"),"Stale explanation after changing pair");
                    filter.SelectedItem="雙變數判斷";
                    Need(list.RowCount==5 && filter.Text=="雙變數判斷","No pair filter");
                    Picture(dialog,args,"PairChecks");
                });
                Find<TextBox>(form,"GlobalSearch").Text="SCORE_B";
                Inspect(form,"GlobalSources","ReferenceDialog",dialog=>{
                    var list=Grid(dialog,"ReferenceList");
                    var linked=Grid(dialog,"SourceVariables");
                    int row=list.Rows.Cast<DataGridViewRow>().Single(r=>r.Cells[2].Value.ToString().Contains("Score_C")).Index;
                    list.CurrentCell=list[0,row];
                    Need(String.Equals((string)linked.CurrentRow.Cells[1].Value,"SCORE_C",StringComparison.OrdinalIgnoreCase),
                        "Same file did not update the selected pair");
                    Find<ComboBox>(dialog,"ReferenceResult").SelectedItem="草稿改變判斷";
                    Need(list.RowCount==1 && (string)list[5,0].Value=="符合" &&
                        (string)linked.CurrentRow.Cells[1].Value=="SCORE_A","Comparison reversed when entered from its right operand");
                    Button(dialog,"OpenSourceVariable").PerformClick();
                });
                Need(Find<TextBox>(form,"GlobalName").Text=="SCORE_A","Pair navigation missed its other key");
                Inspect(form,"GlobalSources","ReferenceDialog",dialog=>{
                    Find<ComboBox>(dialog,"ReferenceResult").SelectedItem="草稿改變判斷";
                    Inspect(dialog,"ShowSection","SectionDialog",section=>Button(section,"OpenSectionRight").PerformClick());
                });
                Need(Find<TextBox>(form,"GlobalName").Text=="SCORE_B","Wrong operand after section jump");
                Inspect(form,"CheckProgress","ProgressDialog",review=>{
                    Find<ComboBox>(review,"ReviewGroup").SelectedItem="判斷改變";
                    Need(Grid(review,"ReviewList").RowCount==2 && Find<Label>(review,"ReviewImpact").Text.Contains("變為符合 1") &&
                        Find<Label>(review,"ReviewImpact").Text.Contains("無法比較"),"Pair impact missing or incomplete checks hidden");
                });
                Need(bytes.SequenceEqual(File.ReadAllBytes(target.Target)) && comparisonBytes.SequenceEqual(File.ReadAllBytes(compared)) &&
                    draft.SequenceEqual(target.Game.Bytes),"Pair inspection changed a save or draft");
                Find<TextBox>(form,"GlobalSearch").Text=Counter;
                Action<Action<Form>> pair=check=>Inspect(form,"GlobalSources","ReferenceDialog",dialog=>{
                    Find<TextBox>(dialog,"ReferenceSearch").Text="KNOWN.DLG";
                    Inspect(dialog,"ShowSection","SectionDialog",section=>{
                        Inspect(section,"EditSection","RelatedDialog",plan=>{
                            var table=Grid(plan,"RelatedList");
                            Need(table.Columns[4].Visible && table.RowCount==4,"Unrelated keys or missing comparison");
                            Action<string> select=key=>table.CurrentCell=table.Rows.Cast<DataGridViewRow>().Single(r=>
                                String.Equals((string)r.Cells[1].Value,key,StringComparison.OrdinalIgnoreCase)).Cells[0];
                            var choice=Find<ComboBox>(plan,"RelatedChoice");
                            select("DUPE");
                            Need(!choice.Enabled,"Ambiguous pair condition editable");
                            select("REMOVED");
                            Need(!choice.Enabled && table.CurrentRow.Cells[3].Value.ToString().Contains("待刪除"),"Deletion lost");
                            select(Counter);
                            choice.SelectedItem=choice.Items.OfType<StoryChoice>().Single(c=>c.Value==0);
                            select("HELPDRIZZT");
                            choice.SelectedItem=choice.Items.OfType<StoryChoice>().Single(c=>c.Value==1);
                            Button(plan,"PreviewRelated").PerformClick();
                            var forecast=Find<Label>(plan,"SectionForecast").Text;
                            Need(table.RowCount==2 && forecast.Contains("符合 1") && forecast.Contains("不符合 1") &&
                                forecast.Contains("無法判讀 2") && Find<TextBox>(plan,"RelatedDetail").Text.Contains("不符合"),
                                "Pair forecast ignored a chosen operand, a deletion or an unknown");
                            Picture(plan,args,"PairForecast");
                            check(plan);
                        });
                    });
                });
                pair(plan=>Button(plan,"ApplyRelated").PerformClick());
                Need(target.Game.Globals.Find(Counter).Value==0 && target.Game.Globals.Find("HELPDRIZZT").Value==1,
                    "Did not apply both operands");
                Button(form,"StoryRevertBatch").PerformClick();
                Need(draft.SequenceEqual(target.Game.Bytes),"Pair undo changed an unrelated draft");
                Find<TabControl>(form,"WorldPages").SelectedIndex=0;
                Find<TextBox>(form,"GlobalSearch").Text=Counter;
                pair(plan=>{
                    world.SetComparison(null);
                    Need(plan.DialogResult==DialogResult.Cancel,"Stale preview survived source invalidation");
                    Button(plan,"ApplyRelated").PerformClick();
                });
                Need(bytes.SequenceEqual(File.ReadAllBytes(target.Target)) && comparisonBytes.SequenceEqual(File.ReadAllBytes(compared)) &&
                    draft.SequenceEqual(target.Game.Bytes),"Stale section modified the draft or comparison");
                Console.WriteLine("PASS known pair, case folding, unknown, comparison invalidation and precise undo");
            }
        }
        static void CheckDialogueRoutes(string root,string[] args)
        {
            Catalog(root);
            // Missing speaker text and an invalid UTF-8 reply must not block navigation or searching.
            using(var w=new BinaryWriter(File.Create(Path.Combine(root,"lang","zh_TW","dialog.tlk"))))
            {
                w.Write(Encoding.ASCII.GetBytes("TLK V1  "));
                w.Write((ushort)0); w.Write(717); w.Write(18+717*26);
                w.Write(new byte[716*26]);
                w.Write((ushort)1); w.Write(new byte[20]); w.Write(1); w.Write((byte)0xff);
            }
            var catalog=ResourceCatalog.Open(root,"zh_TW");
            using(var w=new BinaryWriter(File.Create(Path.Combine(root,"override","PATH.DLG"))))
            {
                w.Write(Encoding.ASCII.GetBytes("DLG V1.0"));
                foreach(int value in new[]{4,52,4,116,244,0,244,0,244,0,0, 800,0,1,-1, 801,1,2,-1, 802,3,0,-1, 803,3,1,-1}) w.Write(value);
                foreach(int destination in new[]{1,0,2})
                {
                    foreach(int value in new[]{0,-1,-1,-1,-1}) w.Write(value);
                    w.Write(Encoding.ASCII.GetBytes("PATH\0\0\0\0"));
                    w.Write(destination);
                }
                foreach(int value in new[]{0,-1,-1,-1,-1}) w.Write(value);
                w.Write(Encoding.ASCII.GetBytes("ABSENT\0\0"));
                w.Write(3);
            }
            string[] text={
                "GlobalsGT(\"DrizztGnolls\",\"HelpDrizzt\")",
                "Global(\"DRIZZTFIGHT\",\"GLOBAL\",1)",
                "Global(\"HELPEDDRIZZT\",\"GLOBAL\",3)",
                "SetGlobal(\"MOD_OUT\",\"GLOBAL\",8)",
                "SetGlobal(\"OTHER_OUT\",\"GLOBAL\",9)"
            };
            using(var w=new BinaryWriter(File.Create(Path.Combine(root,"override","BRANCH.DLG"))))
            {
                w.Write(Encoding.ASCII.GetBytes("DLG V1.0"));
                foreach(int value in new[]{1,52,2,68,132,1,140,2,156,2,0, 715,0,2,0}) w.Write(value);
                foreach(int value in new[]{7,716,0,0,0}) w.Write(value);
                w.Write(Encoding.ASCII.GetBytes("DRIZZT\0\0"));
                w.Write(6);
                foreach(int value in new[]{14,717,0,1,1,0,0,0}) w.Write(value);
                int offset=172;
                foreach(var s in text) { w.Write(offset); w.Write(s.Length); offset+=s.Length; }
                foreach(var s in text) w.Write(Encoding.ASCII.GetBytes(s));
            }
            var data=SaveData.Parse(Slot.ReadGam(args[0]));
            data.Globals.Set(Counter,11);
            data.Globals.Set("HELPDRIZZT",0);
            data.Globals.Set("DRIZZTFIGHT",0);
            var baseline=data.Bytes;
            var path=SlotPath(root,"000000011-對話",baseline);
            var session=new SaveSession(path);
            session.Game.Globals.Set(Counter,12);
            var before=session.Game.Bytes;
            data.Globals.Set(Counter,13);
            data.Globals.Set("DRIZZTFIGHT",1);
            var other=data.Bytes;
            string compared=SlotPath(root,"000000012-對照",other);
            using(var host=new Form {ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,
                Location=new Point(-5000,-5000),ClientSize=new Size(920,420),Font=new Font("Microsoft JhengHei UI",10)})
            {
                var world=new WorldStateView(new Preferences()){Dock=DockStyle.Fill};
                host.Controls.Add(world);
                host.Show();
                world.SetContext(GameProfile.All[0],session,catalog);
                world.SetComparison(compared);
                var tabs=Find<TabControl>(host,"WorldPages");
                Action<Action<Form>> route=check=>{
                    tabs.SelectedIndex=2;
                    Find<TextBox>(host,"StorySearch").Text=Counter;
                    Inspect(host,"StorySources","ReferenceDialog",dialog=>{
                        var filter=Find<ComboBox>(dialog,"ReferenceResult");
                        Need(filter.Items.Contains("可查對話分支"),"No dialogue route filter");
                        filter.SelectedItem="可查對話分支";
                        Need(Grid(dialog,"ReferenceList").RowCount==1 && Button(dialog,"ShowDialogue").Enabled,
                            "Unlinked text tables joined as dialogue branches");
                        Inspect(dialog,"ShowDialogue","DialogueDialog",check);
                    });
                };
                route(dialog=>{
                    var grid=Grid(dialog,"DialogueRows");
                    var picker=Find<ComboBox>(dialog,"DialoguePicker");
                    Need(picker.Items.Count==2 && grid.ReadOnly && grid.RowCount==3 && grid.Columns[5].Visible &&
                        (string)grid[4,1].Value=="不符合" && (string)grid[5,1].Value=="符合" &&
                        (string)grid[1,2].Value=="MOD_OUT","Mixed sibling or comparison conditions");
                    Need(Find<TextBox>(dialog,"DialogueActor").Text.Contains("715") &&
                        Find<TextBox>(dialog,"DialogueReply").Text.Contains("716") &&
                        Find<TextBox>(dialog,"DialogueReply").Text.Contains("找不到文字") &&
                        Find<Label>(dialog,"DialogueTarget").Text.Contains("DRIZZT"),"Lost missing text or next state");
                    Need(!Button(dialog,"FollowDialogue").Enabled && Button(dialog,"FollowDialogue").Text.Contains("狀態"),
                        "Missing destination was navigable or looked like a normal ending");
                    Button(dialog,"NextDialogue").PerformClick();
                    Need(picker.SelectedIndex==1 && (string)grid[1,1].Value=="HELPEDDRIZZT" &&
                        (string)grid[1,2].Value=="OTHER_OUT" && Find<TextBox>(dialog,"DialogueReply").Text.Contains("無答覆") &&
                        Find<Label>(dialog,"DialogueTarget").Text.Contains("結束"),"Flags or branch switch retained a previous answer");
                    var search=Find<TextBox>(dialog,"DialogueSearch");
                    search.Text="absent_route_zzz";
                    Need(picker.Items.Count==0 && grid.RowCount==0 && !Button(dialog,"EditDialogue").Enabled &&
                        Find<TextBox>(dialog,"DialogueDetail").Text=="" &&
                        !Button(dialog,"OpenDialogueVariable").Enabled && Find<TextBox>(dialog,"DialogueActor").Text=="",
                        "No-match filter left an old target");
                    search.Text="MOD_OUT";
                    Need(picker.Items.Count==1 && (string)grid[1,2].Value=="MOD_OUT","Wrong action search");
                    Picture(dialog,args,"BranchMissing");
                    search.Clear();
                    grid.CurrentCell=grid[0,0];
                    var detail=Find<TextBox>(dialog,"DialogueDetail");
                    Need(detail.ReadOnly && detail.Text.Contains("DRIZZTGNOLLS") && detail.Text.Contains("HELPDRIZZT") &&
                        detail.Text.Contains("已存 11") && detail.Text.Contains("草稿 12") && detail.Text.Contains("對照 13"),
                        "Equal verdicts hid different values on the two sides of a pair");
                    grid.CurrentCell=grid[0,1];
                    Need(detail.Text.Contains("DRIZZTFIGHT") && detail.Text.Contains("草稿 0") &&
                        detail.Text.Contains("對照 1") && !detail.Text.Contains("HELPDRIZZT"),
                        "Dialogue detail retained the previous variable");
                    grid.CurrentCell=grid[0,0];
                    Button(dialog,"OpenDialogueRight").PerformClick();
                });
                Need(Find<TextBox>(host,"StoryKey").Text=="HELPDRIZZT" && before.SequenceEqual(session.Game.Bytes),
                    "Dialogue navigation lost the right operand or edited a value");
                Inspect(host,"StoryDialogues","DialogueSearchDialog",dialog=>{
                    var hits=Grid(dialog,"DialogueHits");
                    var mode=Find<ComboBox>(dialog,"DialogueMode");
                    mode.SelectedItem="變數代碼";
                    SearchLines(dialog,"HELPDRIZZT");
                    Need(hits.RowCount==2,"Right operand missing from search");
                    SearchLines(dialog,"MOD_OUT");
                    Need(hits.RowCount==1 && (string)hits[0,0].Value=="BRANCH.DLG","Search ignored an action-only key");
                    mode.SelectedItem="玩家答覆";
                    SearchLines(dialog,"#716");
                    Need(hits.RowCount==1 && hits[3,0].Value.ToString().Contains("找不到文字"),"Invalid reply bytes lost their ID");
                    SearchLines(dialog,"#717");
                    Need(hits.RowCount==0,"Unused reply number matched a search");
                    mode.SelectedItem="角色台詞";
                    SearchLines(dialog,"#803");
                    Inspect(dialog,"OpenDialogueHit","DialogueDialog",view=>{
                        Need(!Button(view,"FollowDialogue").Enabled && Button(view,"FollowDialogue").Text.Contains("對話檔"),
                            "Absent file was not distinguished from an invalid state");
                    });
                    SearchLines(dialog,"#800");
                    Inspect(dialog,"OpenDialogueHit","DialogueDialog",view=>{
                        var follow=Button(view,"FollowDialogue");
                        follow.PerformClick();
                        Need(follow.Enabled && follow.Text.Contains("重訪"),"No loop cue before returning to a visited state");
                        follow.PerformClick();
                        Need(Find<TextBox>(view,"DialogueActor").Text.Contains("#800"),"Loop was auto-followed or lost");
                        Button(view,"DialogueBack").PerformClick();
                        Button(view,"NextDialogue").PerformClick();
                        follow.PerformClick();
                        Need(Find<TextBox>(view,"DialogueActor").Text.Contains("#802") && !follow.Enabled &&
                            Find<TextBox>(view,"DialogueReply").Text.Contains("沒有回應") &&
                            !Button(view,"EditDialogue").Enabled,"Zero-reply line lost or invented a transition");
                    });
                });
                Action<Action<Form>> change=check=>route(dialog=>Inspect(dialog,"EditDialogue","RelatedDialog",plan=>{
                    var rows=Grid(plan,"RelatedList");
                    Need(rows.RowCount==3 && rows.Columns[4].Visible,"Edit included a write or unrelated response");
                    rows.CurrentCell=rows.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Cells[1].Value=="DRIZZTFIGHT").Cells[0];
                    var choice=Find<ComboBox>(plan,"RelatedChoice");
                    choice.SelectedItem=choice.Items.OfType<StoryChoice>().Single(c=>c.Value==1);
                    Button(plan,"PreviewRelated").PerformClick();
                    Need(rows.RowCount==1 && Find<Label>(plan,"SectionForecast").Text.Contains("符合 2"),
                        "Forecast missing actor or response condition");
                    check(plan);
                }));
                change(plan=>Button(plan,"CloseRelated").PerformClick());
                Need(before.SequenceEqual(session.Game.Bytes),"Cancel changed the dialogue");
                change(plan=>Button(plan,"ApplyRelated").PerformClick());
                Need(session.Game.Globals.Find("DRIZZTFIGHT").Value==1 && session.Game.Globals.Find("MOD_OUT")==null &&
                    session.Game.Globals.Find("OTHER_OUT")==null && session.Game.Globals.Find(Counter).Value==12,
                    "Reply action executed or wrong condition changed");
                tabs.SelectedIndex=3;
                Button(host,"NpcRevertBatch").PerformClick();
                Need(before.SequenceEqual(session.Game.Bytes),"Branch undo lost an earlier draft");
                change(plan=>{
                    world.SetComparison(null);
                    Need(plan.DialogResult==DialogResult.Cancel,"Branch did not cancel on comparison switch");
                    Button(plan,"ApplyRelated").PerformClick();
                });
                Need(before.SequenceEqual(session.Game.Bytes) && baseline.SequenceEqual(File.ReadAllBytes(path)) &&
                    other.SequenceEqual(File.ReadAllBytes(compared)),"Invalidated branch changed one of the slots");
            }
        }
        static void SearchLines(Form dialog,string query)
        {
            var find=Button(dialog,"FindDialogue");
            Find<TextBox>(dialog,"DialogueQuery").Text=query;
            Need(find.Enabled,"Search button stayed disabled");
            find.PerformClick();
            var watch=Stopwatch.StartNew();
            while(!find.Enabled && watch.Elapsed.TotalSeconds<25)
            {
                Application.DoEvents();
                System.Threading.Thread.Sleep(10);
            }
            Need(find.Enabled,"Dialogue search timed out");
        }
        static void CheckAllLines(Form dialog)
        {
            var hits=Grid(dialog,"DialogueHits");
            var mode=Find<ComboBox>(dialog,"DialogueMode");
            mode.SelectedItem="對話檔";
            SearchLines(dialog,".DLG");
            int last=hits.RowCount-1;
            Need(last>0 && Find<Label>(dialog,"DialogueStatus").Text.Contains(hits.RowCount+" 筆"),
                "Missing count for full dialogue search");
            hits.CurrentCell=hits[0,last];
            string source=(string)hits[0,last].Value;
            string position=(string)hits[1,last].Value;
            string actor=hits[2,last].Value.ToString().Split('　')[0];
            Inspect(dialog,"OpenDialogueHit","DialogueDialog",view=>{
                var picker=Find<ComboBox>(view,"DialoguePicker");
                Need(view.Text.Contains(source) && picker.Text.Contains("狀態 "+position.Split(' ')[0]) &&
                    Find<TextBox>(view,"DialogueActor").Text.StartsWith("角色台詞　"+actor+"\r\n"),
                    "Opening the last virtual row showed a different line");
            });
            Need(hits.CurrentRow.Index==last,"Lost the last virtual row on return");
            Console.WriteLine("PASS all {0} dialogue rows, last {1} {2} {3}",hits.RowCount,source,position,actor);
            mode.SelectedIndex=0;
        }
        static void CheckDrizztReplies(string root,string[] args)
        {
            var catalog=ResourceCatalog.Open(args[4],"zh_CN");
            var data=SaveData.Parse(Slot.ReadGam(args[0]));
            data.Globals.Set(Counter,12);
            data.Globals.Set("HELPDRIZZT",1);
            var path=SlotPath(root,"000000004-戰後",data.Bytes);
            var session=new SaveSession(path);
            using(var host=new Form {ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,
                Location=new Point(-5000,-5000),ClientSize=new Size(920,420),Font=new Font("Microsoft JhengHei UI",10)})
            {
                var world=new WorldStateView(new Preferences()){Dock=DockStyle.Fill};
                host.Controls.Add(world);
                host.Show();
                world.SetContext(GameProfile.All[0],session,catalog);
                Find<TabControl>(host,"WorldPages").SelectedIndex=2;
                Find<TextBox>(host,"StorySearch").Text="no_matching_story_534061";
                Inspect(host,"StoryDialogues","DialogueSearchDialog",dialog=>{
                    var hits=Grid(dialog,"DialogueHits");
                    var query=Find<TextBox>(dialog,"DialogueQuery");
                    var mode=Find<ComboBox>(dialog,"DialogueMode");
                    var open=Button(dialog,"OpenDialogueHit");
                    Need(hits.ReadOnly && hits.RowCount==0 && !open.Enabled && !Button(dialog,"FindDialogue").Enabled,
                        "Blank search exposed an old selection");
                    CheckAllLines(dialog);
                    SearchLines(dialog,"DRIZZT.DLG");
                    Need(hits.RowCount>=28 && open.Enabled,"File search missed branches");
                    mode.SelectedItem="玩家答覆";
                    Need(!open.Enabled && hits.RowCount==0,"Changing the field retained old search hits");
                    SearchLines(dialog,"#2462");
                    Need(hits.RowCount>=4,"Same answer reused in multiple positions was collapsed");
                    SearchLines(dialog,StoryCatalog.Traditional(catalog.GetText(2459)));
                    Need(Enumerable.Range(0,hits.RowCount).Any(i=>(string)hits[0,i].Value=="DRIZZT.DLG" &&
                        (string)hits[1,i].Value=="6 / 9"),"Traditional query did not locate the Simplified dialogue");
                    SearchLines(dialog,catalog.GetText(2459));
                    int row=Enumerable.Range(0,hits.RowCount).Single(i=>(string)hits[0,i].Value=="DRIZZT.DLG" &&
                        (string)hits[1,i].Value=="6 / 9");
                    hits.CurrentCell=hits[0,row];
                    Need(hits[3,row].Value.ToString().Contains(catalog.GetText(2459)) &&
                        hits[4,row].Value.ToString().Contains("DRIZZTGNOLLS"),"Reply search did not lead to the counter");
                    Picture(dialog,args,"FindDrizzt");
                    Inspect(dialog,"OpenDialogueHit","DialogueDialog",view=>{
                        var picker=Find<ComboBox>(view,"DialoguePicker");
                        var grid=Grid(view,"DialogueRows");
                        var back=Button(view,"DialogueBack");
                        var follow=Button(view,"FollowDialogue");
                        var parents=Button(view,"DialogueParents");
                        var filter=Find<TextBox>(view,"DialogueSearch");
                        Need(picker.Text.Contains("回應 9") && !back.Enabled && follow.Enabled,"Wrong starting response");
                        filter.Text=StoryCatalog.Traditional(catalog.GetText(2459));
                        Need(picker.Items.Count==1,"Traditional branch filter lost the original reply");
                        filter.Text="2459";
                        follow.PerformClick();
                        Need(picker.Items.Count==4 && filter.Text=="" && picker.Text.Contains("回應 12") &&
                            grid.RowCount==1 && (string)grid[4,0].Value=="不符合" && back.Enabled,
                            "Chapter test or non-GLOBAL sibling lost on follow");
                        string text=Find<TextBox>(view,"DialogueReply").Text;
                        Button(view,"NextDialogue").PerformClick();
                        Need(picker.Text.Contains("回應 13") && text==Find<TextBox>(view,"DialogueReply").Text &&
                            (string)grid[4,0].Value=="符合","Identical reply text lost a different condition");
                        Picture(view,args,"ChapterRoutes");
                        follow.PerformClick();
                        Need(!follow.Enabled && parents.Enabled && grid.RowCount==0 && !Button(view,"EditDialogue").Enabled &&
                            !Button(view,"OpenDialogueVariable").Enabled && Find<TextBox>(view,"DialogueDetail").Text=="" &&
                            Find<TextBox>(view,"DialogueActor").Text.Contains("2454"),"Terminal speech retained an old condition");
                        parents.PerformClick();
                        Need(picker.Items.Count==6,"Expected six incoming chapter checks");
                        picker.SelectedIndex=5;
                        Need(picker.Text.Contains("回應 21"),"Reading incoming transitions jumped to the destination");
                        filter.Text="nowhere-in-these-lines";
                        Need(!follow.Enabled && !parents.Enabled && back.Enabled,"Empty result retained navigation target");
                        back.PerformClick();
                        Need(picker.Text.Contains("回應 24"),"Back followed a different parent");
                        back.PerformClick();
                        Need(picker.Text.Contains("回應 13"),"History forgot the second identical reply");
                        back.PerformClick();
                        Need(filter.Text=="2459" && picker.Text.Contains("回應 9") && !back.Enabled,
                            "History failed to restore the starting query");
                        follow.PerformClick();
                        Inspect(view,"EditDialogue","RelatedDialog",plan=>{
                            var items=Grid(plan,"RelatedList");
                            Need(items.RowCount==1 && String.Equals((string)items[1,0].Value,"CHAPTER",
                                StringComparison.OrdinalIgnoreCase),"Previous state leaked into editable conditions");
                            var choice=Find<ComboBox>(plan,"RelatedChoice");
                            choice.SelectedItem=choice.Items.OfType<StoryChoice>().Single(c=>c.Value==4);
                            Button(plan,"PreviewRelated").PerformClick();
                            Need(Find<Label>(plan,"SectionForecast").Text.Contains("符合 1"),"Wrong selected reply preview");
                            Button(plan,"CloseRelated").PerformClick();
                        });
                    });
                    Need(hits.CurrentRow.Index==row && open.Enabled,"Returning from a path lost search selection");
                    query.Text="   ";
                    Need(!open.Enabled && !Button(dialog,"FindDialogue").Enabled && hits.RowCount==0,"Blank search reused a stale row");
                    SearchLines(dialog,"no_dialogue_here_834145");
                    Need(!open.Enabled && hits.RowCount==0,"Nonexistent text retained a target");
                    mode.SelectedItem="角色台詞";
                    SearchLines(dialog,"#2454");
                    Need(hits.RowCount>0,"Unreferenced ending could not be searched");
                    query.Text="a";
                    Button(dialog,"FindDialogue").PerformClick();
                    SearchLines(dialog,"#2450");
                    Need(hits.RowCount==3,"Late background search replaced the newer result");
                });
                Need(data.Bytes.SequenceEqual(session.Game.Bytes),"Reading or cancelling the following chapter changed data");
                var tabs=Find<TabControl>(host,"WorldPages");
                var other=SaveData.Parse(data.Bytes);
                other.Globals.Set("CHAPTER",5);
                string compared=SlotPath(root,"000000005-章節對照",other.Bytes);
                world.SetComparison(compared);
                Action<bool> chapter=swap=>{
                    tabs.SelectedIndex=2;
                    Inspect(host,"StoryDialogues","DialogueSearchDialog",dialog=>{
                        SearchLines(dialog,"#2459");
                        var hits=Grid(dialog,"DialogueHits");
                        hits.CurrentCell=hits[0,Enumerable.Range(0,hits.RowCount).Single(i=>
                            (string)hits[0,i].Value=="DRIZZT.DLG" && (string)hits[1,i].Value=="6 / 9")];
                        Inspect(dialog,"OpenDialogueHit","DialogueDialog",view=>{
                            Button(view,"FollowDialogue").PerformClick();
                            var grid=Grid(view,"DialogueRows");
                            Need(grid.RowCount==1 && grid.Columns[5].Visible && (string)grid[5,0].Value=="符合",
                                "Comparison was lost at the chapter condition");
                            Inspect(view,"EditDialogue","RelatedDialog",plan=>{
                                var values=Find<ComboBox>(plan,"RelatedChoice");
                                values.SelectedItem=values.Items.OfType<StoryChoice>().Single(c=>c.Value==4);
                                Button(plan,"PreviewRelated").PerformClick();
                                Need(Button(plan,"ApplyRelated").Enabled,"No pending chapter change");
                                if(swap)
                                {
                                    world.SetComparison(null);
                                    Need(plan.DialogResult==DialogResult.Cancel && view.DialogResult==DialogResult.Cancel &&
                                        dialog.DialogResult==DialogResult.Cancel,"Search retained the old comparison");
                                }
                                Button(plan,"ApplyRelated").PerformClick();
                            });
                        });
                    });
                };
                chapter(false);
                Need(session.Game.Globals.Find("CHAPTER").Value==4 && session.Game.Globals.Find(Counter).Value==12,
                    "Following the path applied its action or skipped the selected condition");
                tabs.SelectedIndex=3;
                Button(host,"NpcRevertBatch").PerformClick();
                Need(data.Bytes.SequenceEqual(session.Game.Bytes),"Undo did not restore the original draft");
                chapter(true);
                Need(data.Bytes.SequenceEqual(session.Game.Bytes) && other.Bytes.SequenceEqual(File.ReadAllBytes(compared)),
                    "Comparison invalidation allowed a stale edit");
                Console.WriteLine("PASS search to chapter preview, comparison, cross-tab undo and stale apply rejection");
                tabs.SelectedIndex=2;
                Find<TextBox>(host,"StorySearch").Text=Counter;
                Inspect(host,"StorySources","ReferenceDialog",dialog=>{
                    Find<TextBox>(dialog,"ReferenceSearch").Text="DRIZZT.DLG";
                    Find<ComboBox>(dialog,"ReferenceKind").SelectedItem="增減";
                    Find<ComboBox>(dialog,"ReferenceResult").SelectedItem="可查對話分支";
                    Inspect(dialog,"ShowDialogue","DialogueDialog",view=>{
                        var picker=Find<ComboBox>(view,"DialoguePicker");
                        var reply=Find<TextBox>(view,"DialogueReply");
                        var grid=Grid(view,"DialogueRows");
                        Need(picker.Items.Count==4 && reply.Text.Contains("無答覆") &&
                            !Button(view,"PreviousDialogue").Enabled,"Expected the automatic transition first");
                        for(int i=1;i<=3;i++)
                        {
                            string answer=catalog.GetText(2458+i);
                            Button(view,"NextDialogue").PerformClick();
                            Need(!String.IsNullOrWhiteSpace(answer) && reply.Text.Contains(answer) &&
                                Find<TextBox>(view,"DialogueActor").Text.Contains(catalog.GetText(2450)) &&
                                grid.RowCount==3 && (string)grid[3,0].Value=="符合" && (string)grid[3,1].Value=="符合" &&
                                !grid.Columns[5].Visible && (string)grid[4,2].Value=="12","Wrong reply or state for "+i);
                            if(i==1) Picture(view,args,"DrizztReply");
                        }
                        Need(!Button(view,"NextDialogue").Enabled,"Unexpected response after 11");
                        var query=Find<TextBox>(view,"DialogueSearch");
                        query.Text=catalog.GetText(2460);
                        Need(picker.Items.Count==1 && picker.Text.Contains("回應 10"),"Reply text search failed");
                        view.Size=view.MinimumSize;
                        Picture(view,args,"DrizztReplySmall");
                        query.Text="2450";
                        Need(picker.Items.Count==3,"State text reference search failed");
                        query.Clear();
                        Need(picker.Items.Count==4,"Clearing reply search failed");
                        picker.SelectedIndex=1;
                        Button(view,"FollowDialogue").PerformClick();
                        Need(picker.Items.Count==4 && grid.RowCount==1,"Direct reference could not follow the reply");
                        var english=ResourceCatalog.Open(args[4],"en_US");
                        Inspect(view,"EditDialogue","RelatedDialog",plan=>{
                            var values=Find<ComboBox>(plan,"RelatedChoice");
                            values.SelectedItem=values.Items.OfType<StoryChoice>().Single(c=>c.Value==4);
                            Button(plan,"PreviewRelated").PerformClick();
                            Need(Button(plan,"ApplyRelated").Enabled,"Expected a pending branch change");
                            world.SetContext(GameProfile.All[0],session,english);
                            Need(plan.DialogResult==DialogResult.Cancel && view.DialogResult==DialogResult.Cancel &&
                                dialog.DialogResult==DialogResult.Cancel,"Language change retained an old dialogue preview");
                            Button(plan,"ApplyRelated").PerformClick();
                        });
                    });
                });
                Find<TabControl>(host,"WorldPages").SelectedIndex=2;
                Find<TextBox>(host,"StorySearch").Text=Counter;
                Inspect(host,"StorySources","ReferenceDialog",source=>{
                    Find<TextBox>(source,"ReferenceSearch").Text="DRIZZT.DLG";
                    Find<ComboBox>(source,"ReferenceKind").SelectedItem="增減";
                    Inspect(source,"ShowDialogue","DialogueDialog",view=>{
                        Find<TextBox>(view,"DialogueSearch").Text="2459";
                        var words=Find<TextBox>(view,"DialogueReply").Text;
                        var english=new DialogTable(Path.Combine(args[4],"lang","en_US","dialog.tlk"));
                        Need(words.Contains(english.GetText(2459)) && !words.Contains(catalog.GetText(2459)),
                            "Previous language survived reopening the same slot");
                        Picture(view,args,"DrizztEnglish");
                    });
                });
                Need(session.Game.Bytes.SequenceEqual(data.Bytes) && data.Bytes.SequenceEqual(File.ReadAllBytes(path)),
                    "Dialogue inspection changed a value");
                var duplicate=SaveData.Parse(data.Bytes);
                duplicate.Globals.Set("EXTRA12",1);
                var bytes=duplicate.Bytes;
                Encoding.ASCII.GetBytes("chapter").CopyTo(bytes,SaveData.Parse(bytes).Globals.Find("EXTRA12").Offset);
                var ambiguous=new SaveSession(SlotPath(root,"000000006-重名",bytes));
                Need(ambiguous.Game.Globals.Find("CHAPTER").ReadOnlyReason.Contains("同名"),"Invalid duplicate fixture");
                world.SetContext(GameProfile.All[0],ambiguous,catalog);
                tabs.SelectedIndex=2;
                Inspect(host,"StoryDialogues","DialogueSearchDialog",dialog=>{
                    SearchLines(dialog,"#2459");
                    var hits=Grid(dialog,"DialogueHits");
                    hits.CurrentCell=hits[0,Enumerable.Range(0,hits.RowCount).Single(i=>
                        (string)hits[0,i].Value=="DRIZZT.DLG" && (string)hits[1,i].Value=="6 / 9")];
                    Inspect(dialog,"OpenDialogueHit","DialogueDialog",view=>{
                        Need(Button(view,"EditDialogue").Enabled,"Unrelated duplicate disabled an editable branch");
                        Button(view,"FollowDialogue").PerformClick();
                        Need(Button(view,"OpenDialogueVariable").Enabled && !Button(view,"EditDialogue").Enabled,
                            "Ambiguous CHAPTER should be readable without offering a blocked edit");
                        Need(Find<Label>(view,"DialogueHint").Text.Contains("同名"),"Missing reason for read-only CHAPTER");
                    });
                });
                Need(bytes.SequenceEqual(ambiguous.Game.Bytes),"Inspecting a duplicate changed the slot");
                Console.WriteLine("PASS ambiguous chapter stays readable, only its branch blocks the edit");
            }
        }

        static void CheckReunion(string root,string[] args)
        {
            const string key="BG1DRIZZTITEM";
            var saved=SaveData.Parse(Slot.ReadGam(args[2]));
            saved.Globals.Set(key,0);
            saved.Globals.Set("MINDTESTGOOD",4);
            saved.Globals.Set("MINDTESTBAD",2);
            saved.Globals.Set("BD_HAVE_SOD",1);
            saved.Globals.Set("BD_SOD_IMPORT_01",0);
            saved.Globals.Set("BD_SOD_IMPORT_02",2);
            var path=SlotPath(root,"000000003-二代重逢",saved.Bytes);
            var session=new SaveSession(path);
            session.Game.Globals.Set(key,1);
            session.Game.Globals.Set("MINDTESTBAD",5);
            byte[] before=session.Game.Bytes;
            using(var host=new Form {ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,
                Location=new Point(-5000,-5000),ClientSize=new Size(920,420),Font=new Font("Microsoft JhengHei UI",10)})
            {
                var world=new WorldStateView(new Preferences()){Dock=DockStyle.Fill};
                host.Controls.Add(world);
                host.Show();
                world.SetContext(GameProfile.All[1],session,ResourceCatalog.Open(args[3],"zh_CN"));
                var tabs=Find<TabControl>(host,"WorldPages");
                var scan=Button(host,"ScanGlobals");
                scan.PerformClick();
                Need(!scan.Enabled,"The main index scan did not start");
                Inspect(host,"CheckProgress","ProgressDialog",review=>{
                    var read=Button(review,"ReviewSources");
                    Need(read.Text!="載入腳本索引","Opening review lost a running scan");
                    var watch=Stopwatch.StartNew();
                    while((!scan.Enabled || read.Text=="查詢中…") && watch.Elapsed.TotalSeconds<40)
                    {
                        Application.DoEvents();
                        System.Threading.Thread.Sleep(15);
                    }
                    Need(scan.Enabled && read.Text=="查看引用…","The review did not pick up the scan already running");
                    Need(Find<Label>(review,"ReviewImpact").Text.Contains("變為符合 1") &&
                        Find<Label>(review,"ReviewImpact").Text.Contains("不再符合 2"),"Wrong reunion totals");
                });
                tabs.SelectedIndex=2;
                Inspect(host,"StoryDialogues","DialogueSearchDialog",CheckAllLines);
                Find<TextBox>(host,"StorySearch").Text=key;
                Inspect(host,"StorySources","ReferenceDialog",dialog=>{
                    var result=Find<ComboBox>(dialog,"ReferenceResult");
                    result.SelectedItem="草稿改變判斷";
                    var list=Grid(dialog,"ReferenceList");
                    Need(!list.Columns[6].Visible && !result.Items.Contains("與對照判斷不同"),"Unexpected other slot");
                    Need(list.Rows.Cast<DataGridViewRow>().Any(r=>(string)r.Cells[1].Value=="AR0602.BCS" &&
                        (string)r.Cells[3].Value=="0" && (string)r.Cells[5].Value=="不符合"),"Lost the opening test");
                    Find<TextBox>(dialog,"ReferenceSearch").Text="C6DRIZZ1";
                    var changed=list.Rows.Cast<DataGridViewRow>().ToArray();
                    Need(changed.Any(r=>(string)r.Cells[3].Value=="0" && (string)r.Cells[4].Value=="符合" &&
                        (string)r.Cells[5].Value=="不符合") && changed.Any(r=>(string)r.Cells[3].Value=="1" &&
                        (string)r.Cells[4].Value=="不符合" && (string)r.Cells[5].Value=="符合"),
                        "Wrong reunion checks at 0 and 1");
                    list.CurrentCell=changed.Single(r=>(string)r.Cells[3].Value=="0").Cells[0];
                    Inspect(dialog,"ShowDialogue","DialogueDialog",view=>{
                        var grid=Grid(view,"DialogueRows");
                        Need(Find<TextBox>(view,"DialogueActor").Text.Contains("53422") &&
                            Find<ComboBox>(view,"DialoguePicker").Text.Contains("回應 92") &&
                            Find<TextBox>(view,"DialogueReply").Text.Contains("無答覆") &&
                            (string)grid[3,0].Value=="符合" && (string)grid[4,0].Value=="不符合",
                            "Wrong BG2 reunion branch in the current draft");
                        Picture(view,args,"ReunionBranch");
                        var follow=Button(view,"FollowDialogue");
                        follow.PerformClick();
                        Need(view.Text.Contains("C6BRUEN1.DLG") && grid.RowCount==0 && !Button(view,"EditDialogue").Enabled &&
                            Find<TextBox>(view,"DialogueActor").Text.Contains("53423"),"Missing the other speaker without a GLOBAL");
                        follow.PerformClick();
                        Need(view.Text.Contains("C6WULF1.DLG"),"Second hop went to the wrong resource");
                        Picture(view,args,"DrizztChain");
                        Button(view,"DialogueStart").PerformClick();
                        Need(view.Text.Contains("C6DRIZZ1.DLG") && grid.RowCount==1 && !Button(view,"DialogueBack").Enabled,
                            "Did not return to initial speaker");
                    });
                    Picture(dialog,args,"ReunionImpact");
                    dialog.Size=dialog.MinimumSize;
                    Find<TextBox>(dialog,"SourceSearch").Text="WORKINGFORBODHI";
                    Need(Grid(dialog,"SourceVariables").RowCount==1 && Button(dialog,"OpenSourceVariable").Enabled,
                        "Bodhi missing from the same dialogue");
                    Picture(dialog,args,"ReunionSmall");
                    Button(dialog,"OpenSourceVariable").PerformClick();
                });
                Need(tabs.SelectedIndex==2 && Find<TextBox>(host,"StoryKey").Text=="WORKINGFORBODHI" &&
                    session.Game.Bytes.SequenceEqual(before) && File.ReadAllBytes(path).SequenceEqual(saved.Bytes),
                    "Wrong reunion target or modification during inspection");
                Find<TextBox>(host,"StorySearch").Text="DRIZZTFIGHTBODHI";
                Inspect(host,"StorySources","ReferenceDialog",dialog=>{
                    Find<TextBox>(dialog,"ReferenceSearch").Text="C6DRIZZ1.DLG";
                    Find<ComboBox>(dialog,"ReferenceKind").SelectedItem="寫入";
                    var list=Grid(dialog,"ReferenceList");
                    list.CurrentCell=list.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Cells[3].Value=="1").Cells[0];
                    Inspect(dialog,"ShowDialogue","DialogueDialog",view=>{
                        Find<TextBox>(view,"DialogueSearch").Text="53420";
                        var picker=Find<ComboBox>(view,"DialoguePicker");
                        Need(picker.Items.Count==5,"Lost party branches for the Bodhi action");
                        picker.SelectedIndex=1;
                        var target=Find<Label>(view,"DialogueTarget").Text;
                        var grid=Grid(view,"DialogueRows");
                        Need(target.Contains("JANJ") && target.Contains("回應判斷 未辨認") && grid.RowCount==1 &&
                            (string)grid[1,0].Value=="DRIZZTFIGHTBODHI" && !Button(view,"EditDialogue").Enabled,
                            "Unrecognised companion trigger appeared absent or became editable");
                        Picture(view,args,"BodhiBranch");
                        Button(view,"OpenDialogueVariable").PerformClick();
                    });
                });
                Need(Find<TextBox>(host,"StoryKey").Text=="DRIZZTFIGHTBODHI" && session.Game.Bytes.SequenceEqual(before),
                    "Following an action executed it or changed targets");
                tabs.SelectedIndex=0;
                Find<TextBox>(host,"GlobalSearch").Text="心智試煉";
                var raw=Grid(host,"GlobalList");
                Need(raw.RowCount==2 && raw.Rows.Cast<DataGridViewRow>().All(r=>
                    ((string)r.Cells[1].Value).StartsWith("MINDTEST")) &&
                    Find<TextBox>(host,"GlobalInfo").Text.Contains("ELEARB11.DLG"),"Missing Chinese comparison names for MindTest");
                Find<TextBox>(host,"GlobalSearch").Text="黑坑競技場";
                Need(raw.Rows.Cast<DataGridViewRow>().Any(r=>String.Equals((string)r.Cells[1].Value,"OHB_HERO",StringComparison.OrdinalIgnoreCase)) &&
                    raw.Rows.Cast<DataGridViewRow>().Any(r=>String.Equals((string)r.Cells[1].Value,"OHB_VILLAIN",StringComparison.OrdinalIgnoreCase)) &&
                    Find<TextBox>(host,"GlobalInfo").Text.Contains("OHBVIC01.BCS"),"Missing Black Pits paired reputation");
                Find<TextBox>(host,"GlobalSearch").Text="MINDTESTGOOD";
                Inspect(host,"GlobalSources","ReferenceDialog",dialog=>{
                    Find<TextBox>(dialog,"ReferenceSearch").Text="ELEARB11";
                    Find<ComboBox>(dialog,"ReferenceResult").SelectedItem="雙變數判斷";
                    var list=Grid(dialog,"ReferenceList");
                    var greater=list.Rows.Cast<DataGridViewRow>().Single(r=>r.Cells[2].Value.ToString().Contains("> MindTestBad"));
                    Need((string)greater.Cells[4].Value=="符合" && (string)greater.Cells[5].Value=="不符合",
                        "Changing only the other operand did not change ELEARB11.DLG");
                    list.CurrentCell=greater.Cells[0];
                    Picture(dialog,args,"MindTest");
                });
                session.Game.Globals.Set("BD_SOD_IMPORT_01",1);
                before=session.Game.Bytes;
                Find<TextBox>(host,"GlobalSearch").Text="BD_HAVE_SOD";
                Inspect(host,"GlobalSources","ReferenceDialog",dialog=>{
                    Find<TextBox>(dialog,"ReferenceSearch").Text="AR0808.BCS";
                    Find<ComboBox>(dialog,"ReferenceKind").SelectedItem="判斷";
                    Need(Grid(dialog,"ReferenceList").RowCount==1,"Original condition should still be folded");
                    var related=Find<ComboBox>(dialog,"ReferenceResult");
                    related.SelectedItem="條件有腳本動作";
                    Need(related.Text=="條件有腳本動作" && Grid(dialog,"ReferenceList").RowCount==1,
                        "No conditional route through the action filter");
                    Inspect(dialog,"ShowSection","SectionDialog",section=>{
                        var picker=Find<ComboBox>(section,"SectionPicker");
                        var grid=Grid(section,"SectionList");
                        Need(!grid.Columns[4].Visible && grid.RowCount==2 && picker.Items.Count==2 &&
                            picker.Text.Contains("腳本條件 8") && (string)grid[0,1].Value=="BD_SOD_IMPORT_01" &&
                            (string)grid[2,1].Value=="不符合" && (string)grid[3,1].Value=="符合",
                            "Collapsed separate area blocks, extra action, or incorrect first verdict");
                        grid.CurrentCell=grid[0,1];
                        Picture(section,args,"AreaSection");
                        var pages=Find<TabControl>(section,"SectionPages");
                        Need(pages.TabCount==2,"No response for the sword block");
                        pages.SelectedIndex=1;
                        var actions=Grid(section,"SectionActions");
                        Need(actions.ReadOnly && actions.Visible && actions.RowCount==1 &&
                            (string)actions[1,0].Value=="BD_SOD_IMPORT_01" && actions[2,0].Value.ToString().Contains("設為 2") &&
                            !Button(section,"EditSection").Visible,"Wrong sword response or writable action");
                        Picture(section,args,"AreaActions");
                        picker.SelectedIndex=1;
                        Need(actions.RowCount==1 && (string)actions[1,0].Value=="BD_SOD_IMPORT_02" &&
                            (string)actions[4,0].Value=="2","Switching rules retained the sword action");
                        pages.SelectedIndex=0;
                        Need(grid.RowCount==2 && (string)grid[0,1].Value=="BD_SOD_IMPORT_02" &&
                            (string)grid[3,1].Value=="不符合" && !Button(section,"OpenSectionRight").Enabled,
                            "Old section leaked into the hammer block");
                        grid.CurrentCell=grid[0,1];
                        Button(section,"OpenSectionVariable").PerformClick();
                    });
                });
                Need(tabs.SelectedIndex==2 && Find<TextBox>(host,"StoryKey").Text=="BD_SOD_IMPORT_02" &&
                    session.Game.Bytes.SequenceEqual(before) && File.ReadAllBytes(path).SequenceEqual(saved.Bytes),
                    "Section jump changed a draft or opened the wrong rule");
                Inspect(host,"StorySources","ReferenceDialog",dialog=>{
                    Find<TextBox>(dialog,"ReferenceSearch").Text="AR0808.BCS";
                    var result=Find<ComboBox>(dialog,"ReferenceResult");
                    result.SelectedItem="動作可反查條件";
                    Need(result.Text=="動作可反查條件" && (string)Grid(dialog,"ReferenceList")[0,0].Value=="寫入" &&
                        Button(dialog,"ShowSection").Text.Contains("查寫入條件"),"Action filter did not exclude triggers");
                    Picture(dialog,args,"FindWrites");
                    Find<ComboBox>(dialog,"ReferenceKind").SelectedItem="寫入";
                    Need(Grid(dialog,"ReferenceList").RowCount==1 && Button(dialog,"ShowSection").Enabled,
                        "A write did not lead back to its conditions");
                    Inspect(dialog,"ShowSection","SectionDialog",section=>{
                        var grid=Grid(section,"SectionList");
                        Need(grid.RowCount==2 && (string)grid[0,1].Value=="BD_SOD_IMPORT_02" &&
                            Find<ComboBox>(section,"SectionPicker").Items.Count==1,"Write selected the wrong area block");
                        Find<TabControl>(section,"SectionPages").SelectedIndex=1;
                        Button(section,"OpenSectionVariable").PerformClick();
                    });
                });
                Need(Find<TextBox>(host,"StoryKey").Text=="BD_SOD_IMPORT_02" && session.Game.Bytes.SequenceEqual(before),
                    "Action navigation selected a different flag or edited the draft");
                Action<Action<Form>> edit=check=>Inspect(host,"StorySources","ReferenceDialog",dialog=>{
                    Find<TextBox>(dialog,"ReferenceSearch").Text="AR0808.BCS";
                    Find<ComboBox>(dialog,"ReferenceKind").SelectedItem="判斷";
                    Inspect(dialog,"ShowSection","SectionDialog",section=>{
                        Inspect(section,"EditSection","RelatedDialog",plan=>{
                            var grid=Grid(plan,"RelatedList");
                            Need(grid.RowCount==2 && (string)grid[1,0].Value=="BD_SOD_IMPORT_02" &&
                                (string)grid[1,1].Value=="BD_HAVE_SOD","Imported sibling rule, unrelated story or action");
                            var choices=Find<ComboBox>(plan,"RelatedChoice");
                            choices.SelectedItem=choices.Items.OfType<StoryChoice>().Single(c=>c.Value==1);
                            Need(Find<Label>(plan,"RelatedStatus").Text.Contains("重複配置") &&
                                Find<Label>(plan,"SectionForecast").Text.Contains("符合 2"),"No conditional preview or reset warning");
                            grid.CurrentCell=grid[0,1];
                            choices.SelectedItem=choices.Items.OfType<StoryChoice>().Single(c=>c.Value==0);
                            Button(plan,"PreviewRelated").PerformClick();
                            var forecast=Find<Label>(plan,"SectionForecast").Text;
                            Need(grid.RowCount==2 && forecast.Contains("符合 1") && forecast.Contains("不符合 1") &&
                                forecast.Contains("無法判讀 0"),"Preview did not re-evaluate both operands");
                            Picture(plan,args,"SectionPreview");
                            check(plan);
                        });
                    });
                });
                edit(plan=>Button(plan,"CloseRelated").PerformClick());
                Need(session.Game.Bytes.SequenceEqual(before),"Cancel modified a section");
                edit(plan=>{
                    Button(plan,"BackRelated").PerformClick();
                    var rows=Grid(plan,"RelatedList");
                    rows.CurrentCell=rows.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Cells[1].Value=="BD_HAVE_SOD").Cells[0];
                    Find<ComboBox>(plan,"RelatedChoice").SelectedIndex=0;
                    Button(plan,"PreviewRelated").PerformClick();
                    Need(rows.RowCount==1,"Returning to the editor did not clear the prerequisite choice");
                    session.Game.Globals.Set("BD_HAVE_SOD",0);
                    Button(plan,"ApplyRelated").PerformClick();
                    Need(!Button(plan,"ApplyRelated").Enabled && session.Game.Globals.Find("BD_SOD_IMPORT_02").Value==2 &&
                        session.Game.Globals.Find("BD_HAVE_SOD").Value==0,"Ignored a change to an unselected forecast operand");
                    session.Game.Globals.Revert("BD_HAVE_SOD");
                });
                edit(plan=>{
                    session.Game.Globals.Set("BD_HAVE_SOD",7);
                    Button(plan,"ApplyRelated").PerformClick();
                    Need(!Button(plan,"ApplyRelated").Enabled && session.Game.Globals.Find("BD_SOD_IMPORT_02").Value==2,
                        "Stale prerequisite partially applied an item");
                    session.Game.Globals.Revert("BD_HAVE_SOD");
                });
                edit(plan=>Button(plan,"ApplyRelated").PerformClick());
                Need(session.Game.Globals.Find("BD_HAVE_SOD").Value==0 && session.Game.Globals.Find("BD_SOD_IMPORT_02").Value==1 &&
                    session.Game.Globals.Find("BD_SOD_IMPORT_01").Value==1 && File.ReadAllBytes(path).SequenceEqual(saved.Bytes),
                    "Section wrote actions, another rule or the disk");
                tabs.SelectedIndex=3;
                var undo=Button(host,"NpcRevertBatch");
                Need(undo.Enabled && undo.Text=="復原調整","No section undo on the NPC page");
                undo.PerformClick();
                Need(before.SequenceEqual(session.Game.Bytes),"Section undo discarded earlier drafts");
                tabs.SelectedIndex=2;
                Find<TextBox>(host,"StorySearch").Text="BD_SOD_IMPORT_02";
                string otherPath=SlotPath(root,"000000006-同值的另一槽",before);
                var replacement=new SaveSession(otherPath);
                edit(plan=>{
                    world.SetContext(GameProfile.All[1],replacement,null);
                    Need(plan.DialogResult==DialogResult.Cancel,"Preview survived a slot switch");
                    Button(plan,"ApplyRelated").PerformClick();
                });
                Need(before.SequenceEqual(session.Game.Bytes) && before.SequenceEqual(replacement.Game.Bytes) &&
                    saved.Bytes.SequenceEqual(File.ReadAllBytes(path)) && before.SequenceEqual(File.ReadAllBytes(otherPath)),
                    "Nested section preview changed an old or new slot after switching");
                Console.WriteLine("PASS nested section preview invalidation on catalog and same-value slot changes");
                Console.WriteLine("PASS BCS responses, reverse navigation, section preview, stale draft, cancel and cross-tab undo");
            }
        }
        [STAThread]
        static int Main(string[] args)
        {
            var root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"ReferenceView-"+Guid.NewGuid().ToString("N"))).FullName;
            try
            {
                Application.EnableVisualStyles();
                Control.CheckForIllegalCrossThreadCalls=true;
                // Keep the WinForms synchronization context alive across nested dialogs and asynchronous scans.
                Exception failure=null;
                EventHandler start=null;
                start=delegate
                {
                    Application.Idle-=start;
                    try
                    {
                        Run(root,args);
                        Console.WriteLine("PASS reference judgments and same-source navigation");
                        CheckDialogueRoutes(Path.Combine(root,"RouteCheck"),args);
                        Console.WriteLine("PASS dialogue branch filters, mixed conditions, missing text, navigation, cancel, undo and invalidation");
                        CheckPairs(Path.Combine(root,"PairCheck"),args);
                        Console.WriteLine("PASS paired conditions, unknown operands, direction, navigation and changes");
                        if(args.Length>=4)
                        {
                            CheckReunion(root,args);
                            Console.WriteLine("PASS BG2EE 0 to 1 opening, reunion dialogue and faction navigation");
                        }
                        if(args.Length>=5)
                        {
                            CheckDrizztReplies(root,args);
                            Console.WriteLine("PASS BGEE dialogue text, four routes, response search and zh_CN to en_US preview invalidation");
                            Console.WriteLine("PASS dialogue text lookup, incoming branches, cross-file follow, history and chapter-only preview");
                        }
                    }
                    catch(Exception ex) { failure=ex; }
                    finally {Application.ExitThread();}
                };
                Application.Idle+=start;
                Application.Run();
                if(failure!=null) throw failure;
                return 0;
            }
            catch(Exception ex) {Console.Error.WriteLine(ex); return 1;}
            finally { Directory.Delete(root,true); }
        }
    }
}
