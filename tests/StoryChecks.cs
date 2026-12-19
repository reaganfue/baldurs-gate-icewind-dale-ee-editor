using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace ThreeRealms
{
    internal static class StoryChecks
    {
        static void Need(bool ok,string message) { if (!ok) throw new InvalidDataException(message); }
        static T Field<T>(Control owner,string name) where T : Control
        {
            var field = owner.Controls.Find(name,true).OfType<T>().SingleOrDefault();
            Need(field != null,"Missing " + name);
            return field;
        }
        static void CheckContract()
        {
            var type = typeof(SaveData).Assembly.GetType("ThreeRealms.StoryRule");
            Need(type != null,"No story rule with explicit choices");
            var choice = type.Assembly.GetType("ThreeRealms.StoryChoice");
            Need(choice != null,"No value labels");
            var values = Array.CreateInstance(choice,2);
            for (int i = 0; i < 2; i++)
                values.SetValue(Activator.CreateInstance(choice,BindingFlags.NonPublic | BindingFlags.Instance,
                    null,new object[] { i,"選項 "+i },null),i);
            var rule = Activator.CreateInstance(type,BindingFlags.NonPublic | BindingFlags.Instance,null,
                new object[] { "QUEST","任務進度","任務","說明","EXAMPLE.DLG","REWARD HOSTILE",values },null);
            var label = type.GetMethod("Describe",BindingFlags.Instance | BindingFlags.NonPublic);
            Need((string)label.Invoke(rule,new object[] { null }) == "未記錄" &&
                ((string)label.Invoke(rule,new object[] { 0 })).Contains("選項 0") &&
                ((string)label.Invoke(rule,new object[] { -1 })).Contains("-1"), "Missing, zero or unknown collapsed");
        }
        static void Picture(Control form,string[] args,string name)
        {
            if (args.Length < 7) return;
            Application.DoEvents();
            using (var image = new Bitmap(form.Width,form.Height))
            {
                form.DrawToBitmap(image,new Rectangle(Point.Empty,form.Size));
                image.Save(Path.Combine(args[6],name+".png"));
            }
        }
        static void Choose(ComboBox field,int value)
        {
            field.SelectedItem = field.Items.OfType<StoryChoice>().Single(c => c.Value == value);
        }

        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Control.CheckForIllegalCrossThreadCalls = true;
            int result = 1;
            using (var timer = new Timer { Interval = 20 })
            {
                timer.Tick += delegate {
                    timer.Stop();
                    try { result = Run(args); }
                    finally { Application.ExitThread(); }
                };
                timer.Start();
                Application.Run();
            }
            return result;
        }
        static int Run(string[] args)
        {
            try
            {
                CheckContract();
                using (var form = new Form { Font = new Font("Microsoft JhengHei UI",10), ClientSize = new Size(878,350),
                    ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-6000,-6000) })
                {
                    var world = new WorldStateView(new Preferences()) { Dock = DockStyle.Fill };
                    form.Controls.Add(world);
                    var slot = new SaveSession(args[0]);
                    world.SetContext(GameProfile.All[0],slot,null);
                    form.Show();
                    var tabs = Field<TabControl>(form,"WorldPages");
                    Need(tabs.TabPages.Cast<TabPage>().Any(p => p.Text=="劇情與人物"),"Missing guided story page");
                    Need(tabs.TabPages.Cast<TabPage>().Any(p => p.Text=="NPC 死亡紀錄"),"Missing NPC browser");
                    tabs.SelectedTab = tabs.TabPages.Cast<TabPage>().Single(p => p.Text=="劇情與人物");
                    var find = Field<TextBox>(form,"StorySearch");
                    var key = Field<TextBox>(form,"StoryKey");
                    var choice = Field<ComboBox>(form,"StoryChoice");
                    var apply = Field<Button>(form,"StoryApply");
                    var undo = Field<Button>(form,"StoryUndo");
                    var list = Field<DataGridView>(form,"StoryList");
                    int changes = 0;
                    world.Changed += delegate { changes++; };
                    find.Text = "CHAPTER";
                    Need(key.Text=="CHAPTER" && !apply.Enabled && !undo.Enabled,"Key search and initial controls");
                    Choose(choice,7);
                    Need(!slot.Game.Globals.HasChanges && Field<Label>(form,"StoryPreview").Text.Contains("0 → 7"),"Preview had side effects");
                    apply.PerformClick();
                    Need(slot.Game.Globals.Find("CHAPTER").Value==7 && slot.Game.Globals.Find("BD_CHAPTER_SAVE").Value==-1 &&
                        changes==1 && undo.Enabled && !apply.Enabled,"Changed an unrelated chapter key");
                    undo.PerformClick();
                    Need(changes==2 && !slot.Game.Globals.HasChanges,"Chapter undo");
                    var first = ResourceCatalog.Open(args[4],"zh_CN");
                    world.SetContext(GameProfile.All[0],slot,first);
                    tabs.SelectedTab = tabs.TabPages.Cast<TabPage>().Single(p => p.Text=="NPC 死亡紀錄");
                    var npc = Field<TextBox>(form,"NpcSearch");
                    var npcChoice = Field<ComboBox>(form,"NpcChoice");
                    var npcApply = Field<Button>(form,"NpcApply");
                    var npcKey = Field<TextBox>(form,"NpcKey");
                    var npcGrid = Field<DataGridView>(form,"NpcList");
                    Need(npcGrid.RowCount>1000,"Missing actors without stored flags");
                    npc.Text = "賈希拉";
                    Need(npcKey.Text=="SPRITE_IS_DEADJAHEIRA","Traditional name did not match simplified catalog");
                    npc.Text = "贾希拉";
                    Need(npcKey.Text=="SPRITE_IS_DEADJAHEIRA","Simplified name not searchable");
                    npc.Text = "崔斯特瑞姆";
                    Need(npcKey.Text=="SPRITE_IS_DEADDRIZZT" && !slot.Game.Globals.HasChanges,"Absent actor search " +
                        npcKey.Text + ", found " + npcGrid.RowCount + ", dirty=" + slot.Game.Globals.HasChanges +
                        ", query " + StoryCatalog.Traditional(npc.Text));
                    Choose(npcChoice,0);
                    Need(Field<Label>(form,"NpcPreview").Text.Contains("未記錄 → 0"),"Missing and zero must be distinct");
                    npcApply.PerformClick();
                    Need(slot.Game.Globals.Find(npcKey.Text).Value==0 && changes==3,"Add zero");
                    Field<Button>(form,"NpcUndo").PerformClick();
                    Need(slot.Game.Globals.Find("SPRITE_IS_DEADDRIZZT")==null,"Undo new death flag");
                    var final = new SaveSession(args[1]);
                    world.SetContext(GameProfile.All[0],final,first);
                    npc.Text = "DRIZZT";
                    Need(npcKey.Text=="SPRITE_IS_DEADDRIZZT" && !npcApply.Enabled && (string)npcGrid.CurrentRow.Cells[2].Value=="1","Actual death count");
                    Choose(npcChoice,0);
                    Picture(world,args,"Npc");
                    npcApply.PerformClick();
                    Need(final.Game.Globals.Find("SPRITE_IS_DEADDRIZZT").Value==0 && final.Game.Globals.Find("DRIZZTFIGHT").Value==1,
                        "NPC edit changed combat");
                    Field<Button>(form,"NpcRaw").PerformClick();
                    Need(tabs.SelectedIndex==0 && Field<TextBox>(form,"GlobalName").Text=="SPRITE_IS_DEADDRIZZT","Raw jump failed");
                    Field<Button>(form,"UndoGlobal").PerformClick();
                    Need(!final.Game.Globals.HasChanges,"Cross-tab undo failed");
                    tabs.SelectedIndex=2;
                    find.Text="章節";
                    Picture(world,args,"Chapter");
                    find.Text="崔斯特";
                    Need(list.RowCount==3,"BGEE encounter choices missing");
                    if (args.Length >= 7)
                    {
                        var size = form.ClientSize;
                        form.ClientSize = new Size(1100,446);
                        list.CurrentCell = list.Rows[2].Cells[0];
                        Choose(choice,13);
                        Picture(world,args,"Drizzt");
                        form.ClientSize = size;
                    }
                    find.Text="DRIZZTGNOLLS";
                    Need(key.Text=="DRIZZTGNOLLS" && Field<TextBox>(form,"StoryInfo").Text.Contains("HELPDRIZZT = 1"),
                        "Encounter missing related flags");
                    Choose(choice,13);
                    apply.PerformClick();
                    var reloaded = SaveData.Parse(final.Game.Bytes);
                    Need(reloaded.Globals.Find("DRIZZTGNOLLS").Value==13 && reloaded.Globals.Find("HELPDRIZZT").Value==1 &&
                        reloaded.Globals.Find("SPRITE_IS_DEADDRIZZT").Value==1,"Encounter write touched another key");
                    undo.PerformClick();
                    Need(final.Game.Bytes.SequenceEqual(Slot.ReadGam(args[1])),"Undo did not restore original");
                    JumpRelated(form,"HELPDRIZZT","1");
                    Need(key.Text=="HELPDRIZZT" && !final.Game.Globals.HasChanges,"Related navigation altered save");
                    JumpRelated(form,"SPRITE_IS_DEADDRIZZT","1");
                    Need(tabs.SelectedIndex==3 && npcKey.Text=="SPRITE_IS_DEADDRIZZT","Missing BG1 death target");
                    JumpRelated(form,"DRIZZTGNOLLS","12");
                    Need(tabs.SelectedIndex==2 && key.Text=="DRIZZTGNOLLS" && !final.Game.Globals.HasChanges,
                        "Return from NPC browser changed encounter");
                    find.Text="妮拉";
                    Need(list.RowCount>1,"Neera alias not searchable");
                    var sod = new SaveSession(args[2]);
                    world.SetContext(GameProfile.All[0],sod,first);
                    find.Text="NEERA_ROMANCE";
                    Need(key.Text=="NEERA_ROMANCE" && Field<TextBox>(form,"StoryInfo").Text.Contains("-1"),
                        "SoD must retain the signed value");
                    Picture(world,args,"Neera");
                    var two = new SaveSession(args[3]);
                    world.SetContext(GameProfile.All[1],two,ResourceCatalog.Open(args[5],"zh_CN"));
                    Need(find.Text=="" && !apply.Enabled,"Stale preview after target switch");
                    find.Text="BG1DRIZZTITEM";
                    Need(list.RowCount==1 && key.Text=="BG1DRIZZTITEM" && choice.Items.OfType<StoryChoice>().Count()==2,
                        "Reunion condition missing");
                    CheckReferences(form);
                    Need(!two.Game.Globals.HasChanges,"Inspection altered variables");
                    Need(Field<TextBox>(form,"StoryInfo").Text.Contains("已找到全部列出來源"),
                        "No feedback on installed story references");
                    find.Text="AERIEROMANCEACTIVE";
                    Need(Field<TextBox>(form,"StoryInfo").Text.Contains("AERIEMATCH = 1"),"Missing BG2 link");
                    Choose(choice,2);
                    Picture(world,args,"Aerie");
                    apply.PerformClick();
                    JumpRelated(form,"AERIEMATCH","1");
                    Need(key.Text=="AERIEMATCH" && two.Game.Globals.Find("AERIEROMANCEACTIVE").Value==2 &&
                        two.Game.Globals.Find("AERIEMATCH").Value==1,"Changed more than the selected relationship");
                    Field<Button>(form,"StoryRaw").PerformClick();
                    var guided = Field<Button>(form,"GuidedGlobal");
                    Need(guided.Enabled && tabs.SelectedIndex == 0,"No path back to guided choices");
                    guided.PerformClick();
                    Need(key.Text=="AERIEMATCH" && tabs.SelectedIndex==2,"Wrong guided destination");
                    find.Text = "JAHEIRAROMANCEACTIVE";
                    Choose(choice,2);
                    var preview = Field<Label>(form,"StoryPreview");
                    Need(preview.Text.Contains("確認關係") && apply.Enabled &&
                        two.Game.Globals.Find("JAHEIRAROMANCEACTIVE")==null,"Parallel relationship preview");
                    Choose(choice,1);
                    Need(!preview.Text.Contains("確認關係"),"Stale relationship preview");
                    find.Text = "WORKINGFORARAN";
                    Choose(choice,1);
                    apply.PerformClick();
                    find.Text = "WORKINGFORBODHI";
                    Choose(choice,1);
                    Need(preview.Text.Contains("兩方") && apply.Enabled,"Faction overlap went unreported");
                    apply.PerformClick();
                    Need(two.Game.Globals.Find("WORKINGFORARAN").Value==1 &&
                        two.Game.Globals.Find("WORKINGFORBODHI").Value==1 && preview.Text.Contains("兩方"),
                        "Overlap silently cleared the alternative or hid the notice");
                    undo.PerformClick();
                    Need(!preview.Text.Contains("兩方") && two.Game.Globals.Find("WORKINGFORARAN").Value==1,
                        "Faction undo affected another choice");
                    find.Text = "BG1DRIZZTITEM";
                    tabs.SelectedIndex = 0;
                    var rawSearch = Field<TextBox>(form,"GlobalSearch");
                    var rawList = Field<DataGridView>(form,"GlobalList");
                    rawSearch.Text = "MINDTESTGOOD";
                    Need(rawList.RowCount>0 && two.Game.Globals.Find(rawSearch.Text)==null &&
                        Field<Button>(form,"EditGlobal").Enabled,"Expected an index-only name before rescan");
                    Field<Button>(form,"ScanGlobals").PerformClick();
                    Need(!Field<Button>(form,"ScanGlobals").Enabled &&
                        !Field<TextBox>(form,"StoryInfo").Text.Contains("已找到全部列出來源"),
                        "An obsolete source confirmation survived rescan");
                    Need(rawList.RowCount==0 && !Field<Button>(form,"EditGlobal").Enabled,
                        "An index-only variable remained editable while rescanning");
                    rawSearch.Text = "WORKINGFORARAN";
                    Need(rawList.RowCount==1 && (string)rawList[3,0].Value=="1",
                        "Rescan lost the pending faction change");
                    tabs.SelectedIndex = 2;
                    JumpRelated(form,"SPRITE_IS_DEADDRIZZT","未記錄");
                    Need(tabs.SelectedIndex==3 && npcKey.Text=="SPRITE_IS_DEADDRIZZT" &&
                        two.Game.Globals.Find(npcKey.Text)==null,"Missing death link created or missed target");
                    JumpRelated(form,"BG1DRIZZTITEM","未記錄");
                    Need(tabs.SelectedIndex==2 && key.Text=="BG1DRIZZTITEM","Wrong return to BG2 reunion");
                    world.SetContext(GameProfile.All[0],slot,first);
                    tabs.SelectedIndex = 2;
                    find.Text = "HELPDRIZZT";
                    Field<Button>(form,"StorySources").PerformClick();
                    Need(!Field<Button>(form,"StorySources").Enabled,"Expected pending scan");
                    world.SetContext(GameProfile.All[0],final,first);
                    Need(!Field<Button>(form,"StorySources").Text.Contains("查詢"),"Shared catalog still marks new slot as old request");
                    world.SetContext(GameProfile.All[1],null,null);
                    Need(!apply.Enabled && !npcApply.Enabled && key.Text=="" && npcKey.Text=="","Selection leaked into empty slot");
                    world.SetContext(GameProfile.All[2],null,null);
                    Need(tabs.TabCount==1 && !apply.Enabled && !npcApply.Enabled,"BG campaigns leaked into IWD");
                }
                Console.WriteLine("PASS guided story and NPC checks");
                return 0;
            }
            catch (Exception error) { Console.Error.WriteLine(error); return 1; }
        }

        static void JumpRelated(Form host,string name,string expected)
        {
            var button = Field<Button>(host,Field<TabControl>(host,"WorldPages").SelectedIndex==3 ? "NpcRelated" : "StoryRelated");
            Need(button.Enabled,"No related records for "+name);
            bool visited = false;
            Exception error = null;
            using (var watch = new Timer { Interval = 45 })
            {
                watch.Tick += delegate {
                    watch.Stop();
                    var modal = Application.OpenForms.Cast<Form>().Single(f=>f.Modal);
                    try
                    {
                        var grid = Field<DataGridView>(modal,"RelatedList");
                        var row = grid.Rows.Cast<DataGridViewRow>().SingleOrDefault(r=>(string)r.Cells[1].Value==name);
                        Need(row!=null,"Related record missing: "+name);
                        Need((string)row.Cells[2].Value==expected && (string)row.Cells[3].Value==expected,"Mismatched related values");
                        grid.CurrentCell = row.Cells[0];
                        Field<Button>(modal,"OpenRelated").PerformClick();
                        visited = true;
                    }
                    catch (Exception ex) { error = ex; modal.Close(); }
                };
                watch.Start();
                button.PerformClick();
            }
            if (error != null) throw error;
            Need(visited,"Related button not active");
        }

        static void CheckReferences(Form host)
        {
            var button = Field<Button>(host,"StorySources");
            Need(button.Enabled,"References not available");
            Exception error = null;
            bool inspected = false;
            using (var watch = new Timer { Interval = 40 })
            {
                var clock = System.Diagnostics.Stopwatch.StartNew();
                watch.Tick += delegate {
                    var dialog = Application.OpenForms.Cast<Form>().FirstOrDefault(f => f.Modal && f.Visible);
                    if (dialog == null) return;
                    watch.Stop();
                    try
                    {
                        var list = Field<DataGridView>(dialog,"ReferenceList");
                        var filter = Field<ComboBox>(dialog,"ReferenceKind");
                        filter.SelectedItem = "寫入";
                        Need(list.RowCount > 0 && list.Rows.Cast<DataGridViewRow>().All(r => (string)r.Cells[0].Value=="寫入")
                            && list.Rows.Cast<DataGridViewRow>().Any(r => (string)r.Cells[1].Value=="AR0602.BCS"),
                            "Missing opening write");
                        filter.SelectedItem = "判斷";
                        Field<TextBox>(dialog,"ReferenceSearch").Text="C6DRIZZ1";
                        Need(list.RowCount>0 && list.Rows.Cast<DataGridViewRow>().All(r => (string)r.Cells[1].Value=="C6DRIZZ1.DLG"),
                            "Dialogue filter incorrect");
                        inspected = true;
                    }
                    catch (Exception ex) { error = ex; }
                    finally { dialog.Close(); }
                };
                watch.Start();
                button.PerformClick();
                Need(!button.Enabled && button.Text.Contains("查詢"),"No feedback during scan");
                while (!inspected && error == null && clock.Elapsed.TotalSeconds < 30)
                {
                    Application.DoEvents();
                    System.Threading.Thread.Sleep(15);
                }
            }
            if (error != null) throw error;
            Need(inspected,"Reference dialog missing");
        }
    }
}
