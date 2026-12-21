using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace ThreeRealms
{
    // Arguments: BGEE slot 27, Prologue Start, Final Save, SoD, BG2EE auto-save, optional screenshot folder.
    internal static class WorldStateChecks
    {
        const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

        static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidDataException(message);
        }
        static T Find<T>(Control parent, string name) where T : Control
        {
            var result = parent.Controls.Find(name, true).OfType<T>().SingleOrDefault();
            Check(result != null, "Missing control " + name);
            return result;
        }
        static void Bind(EditorForm editor, string game, SaveSession session)
        {
            typeof(EditorForm).GetField("game", Private).SetValue(editor, GameProfile.All.Single(p => p.Id == game));
            typeof(EditorForm).GetField("session", Private).SetValue(editor, session);
            typeof(EditorForm).GetMethod("BindActors", Private).Invoke(editor, new object[] { 0 });
            typeof(EditorForm).GetMethod("EnableState", Private).Invoke(editor, null);
        }
        static void Picture(Control form, string[] args, string name)
        {
            if (args.Length < 6) return;
            Application.DoEvents();
            using (var bitmap = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(bitmap,new Rectangle(Point.Empty, form.Size));
                bitmap.Save(Path.Combine(args[5], name + ".png"));
            }
        }
        static void Edit(Control host, string action, string name, string value)
        {
            Exception error = null;
            using (var timer = new Timer { Interval = 60 })
            {
                timer.Tick += delegate {
                    timer.Stop();
                    var dialog = Application.OpenForms.Cast<Form>().SingleOrDefault(f => f.Name == "VariableDialog");
                    try
                    {
                        Check(dialog != null, "Dialog missing");
                        var field = Find<TextBox>(dialog, "VariableValue");
                        var key = Find<TextBox>(dialog, "VariableName");
                        var apply = Find<Button>(dialog, "ApplyVariable");
                        if (action == "AddGlobal")
                        {
                            key.Text = "chapter";
                            field.Text = "5";
                            apply.PerformClick();
                            Check(dialog.Visible, "Case-insensitive duplicate accepted");
                            key.Text = name;
                        }
                        else Check(key.ReadOnly && key.Text == name, "Wrong variable selected");
                        field.Text = "2147483648";
                        apply.PerformClick();
                        Check(dialog.Visible, "Overflow accepted");
                        field.Text = value;
                        apply.PerformClick();
                        Check(dialog.DialogResult == DialogResult.OK, "Edit was not accepted");
                    }
                    catch (Exception ex) { error = ex; if (dialog != null) dialog.Close(); }
                };
                timer.Start();
                Find<Button>(host, action).PerformClick();
                Check(!timer.Enabled, "Button disabled " + action);
                if (error != null) throw error;
            }
        }
        [STAThread]
        static int Main(string[] args)
        {
            try
            {
                Application.EnableVisualStyles();
                using (var editor = new EditorForm())
                using (var host = new Form { Font = editor.Font, ClientSize = editor.ClientSize, ShowInTaskbar = false,
                    StartPosition = FormStartPosition.Manual, Location = new Point(-5000, -5000) })
                {
                    var pages = Find<TabControl>(editor, "Pages");
                    Check(pages.TabCount == 7 && pages.TabPages[5].Text == "世界狀態與遊戲變數" &&
                        pages.TabPages[6].Text == "遊戲攻略", "Expected world and guide as sixth and seventh tabs");
                    // Host the real controls without starting discovery, monitoring or preference writes.
                    host.Controls.Add(editor.Controls[0]);
                    var session = new SaveSession(args[0]);
                    Bind(editor, "BGEE", session);
                    host.Show();
                    pages.SelectedIndex = 5;
                    Application.DoEvents();
                    var grid = Find<DataGridView>(pages, "GlobalList");
                    var search = Find<TextBox>(pages, "GlobalSearch");
                    Check(grid.RowCount == 10, "Expected ten globals in slot 27");
                    foreach (string query in new[] { "章節", "CHAPTER" })
                    {
                        search.Text = query;
                        Check(grid.Rows.Cast<DataGridViewRow>().Any(r => (string)r.Cells[1].Value == "CHAPTER"), "Chapter search");
                    }
                    Check(!Find<Button>(host, "Save").Enabled, "Search dirtied slot");
                    var world = Find<WorldStateView>(pages,"WorldState");
                    var tabs = Find<TabControl>(pages, "WorldPages");
                    var groups = Find<ListBox>(pages, "GlobalGroups");
                    var save = Find<Button>(host, "Save");
                    Pick(pages,"CompareGlobals",args[1]);
                    Check(grid.RowCount == 3 && grid.Columns[4].Visible, "Incorrect save comparison");
                    Check(grid.Rows.Cast<DataGridViewRow>().Count(r => (string)r.Cells[4].Value == "未記錄") == 2,
                        "Missing records treated as zero");
                    Check(!save.Enabled, "Compare changed the slot");
                    Find<Button>(pages,"ClearCompare").PerformClick();
                    tabs.SelectedIndex = 2;
                    Pick(pages,"StoryCompare",args[1]);
                    Check(Find<DataGridView>(pages,"StoryList").Columns[3].Visible && !save.Enabled,
                        "Story picker changed the save or failed to compare");
                    Find<Button>(pages,"StoryClearCompare").PerformClick();
                    tabs.SelectedIndex = 3;
                    Pick(pages,"NpcCompare",args[1]);
                    Check(grid.Columns[4].Visible && !save.Enabled,"NPC picker did not share the comparison");
                    Find<Button>(pages,"NpcClearCompare").PerformClick();
                    tabs.SelectedIndex = 0;
                    search.Text = "DREAM";
                    Edit(pages, "EditGlobal", "DREAM", "0");
                    Check(save.Enabled && session.Game.Globals.Find("DREAM").Value == 0, "Zero edit failed");
                    Find<Button>(pages, "StarGlobal").PerformClick();
                    groups.SelectedIndex = 1;
                    Check(grid.RowCount == 1 && (string)grid[1,0].Value == "DREAM", "Favorite missing");
                    Edit(pages, "AddGlobal", "new_test", "-2147483648");
                    Check(session.Game.Globals.Find("NEW_TEST").Value == Int32.MinValue, "New signed int");
                    Check(session.Game.Globals.Find("CHAPTER").Value == 0, "Duplicate changed another key");
                    groups.SelectedIndex = 2;
                    Check(grid.RowCount == 2, "Two changes expected");
                    Find<Button>(pages,"UndoGlobal").PerformClick();
                    Check(grid.RowCount == 1 && save.Enabled && session.Game.Globals.Find("NEW_TEST") == null, "Undo new");
                    Find<Button>(pages,"UndoGlobal").PerformClick();
                    Check(!save.Enabled && !session.Game.Globals.HasChanges && session.Game.Bytes.SequenceEqual(File.ReadAllBytes(args[0])),
                        "Revert left a pending write");
                    Bind(editor, "BGEE", new SaveSession(args[2]));
                    search.Text = "崔斯特";
                    var encounter = grid.Rows.Cast<DataGridViewRow>().Select(r=>(string)r.Cells[1].Value).ToArray();
                    Check(grid.RowCount == 5 && new[]{"HELPDRIZZT","DRIZZTFIGHT","DRIZZTGNOLLS","HELPEDDRIZZT"}
                        .All(k=>encounter.Contains(k)) && grid.Rows.Cast<DataGridViewRow>().Any(r =>
                        (string)r.Cells[1].Value == "SPRITE_IS_DEADDRIZZT" && (string)r.Cells[3].Value == "1"), "NPC death evidence");
                    grid.CurrentCell = grid[0,grid.RowCount-1];
                    Check(Find<TextBox>(pages,"GlobalName").Text == (string)grid.CurrentRow.Cells[1].Value,
                        "Selected row and detail card disagree");
                    Picture(host.Controls[0],args,"Globals");
                    host.ClientSize = new Size(934,641);
                    Picture(host.Controls[0],args,"Small");
                    Check(pages.Right <= host.ClientSize.Width && Find<Button>(pages,"AddGlobal").Right < host.ClientSize.Width,
                        "Tab exceeds minimum window width " + pages.Right);
                    tabs.SelectedIndex = 1;
                    Picture(host.Controls[0],args,"Source");
                    var two = new SaveSession(args[4]);
                    Bind(editor, "BG2EE", two);
                    var legacy = tabs.TabPages[1].Controls.OfType<InheritanceView>().Single();
                    CompareSources(pages,world,two,args);
                    Check(!save.Enabled && !two.Game.Globals.HasChanges,"Cross-game inspection marked the save dirty");
                    Pick(pages,"BrowseInheritance",args[3]);
                    Picture(host.Controls[0],args,"Transfer");
                    var evidence = Find<Label>(legacy,"InheritanceItems");
                    Check(evidence.Height >= TextRenderer.MeasureText(evidence.Text, evidence.Font,
                        new Size(evidence.Width,Int32.MaxValue), TextFormatFlags.WordBreak).Height, "Clipped NPC evidence");
                    InspectItems(pages);
                    Check(tabs.SelectedIndex == 0 && Find<TextBox>(pages,"GlobalName").Text == "BD_SOD_IMPORT_11"
                        && !two.Game.Globals.HasChanges, "Looking at an import rule must only navigate");
                    search.Text = "虛空之劍";
                    Check(grid.RowCount == 1 && (string)grid[1,0].Value == "BD_SOD_IMPORT_01", "Missing first SoD rule");
                    tabs.SelectedIndex = 1;
                    Find<ComboBox>(pages,"DrizztChoice").SelectedIndex = 2;
                    Find<Button>(pages,"SetDrizzt").PerformClick();
                    Check(save.Enabled && two.Game.Globals.Find("BG1DRIZZTITEM").Value == 1, "Drizzt edit not pending");
                    tabs.SelectedIndex = 0;
                    search.Text = "崔斯特";
                    Check(grid.Rows.Cast<DataGridViewRow>().Any(r=>(string)r.Cells[1].Value=="SPRITE_IS_DEADC6DRIZZ2" &&
                        ((string)r.Cells[0].Value).Contains("墓園") && (string)r.Cells[3].Value=="未記錄") &&
                        grid.Rows.Cast<DataGridViewRow>().Any(r=>(string)r.Cells[1].Value=="SPRITE_IS_DEADDRIZZT") &&
                        two.Game.Globals.Find("SPRITE_IS_DEADC6DRIZZ2")==null,"Missing distinct BG2 graveyard counter in raw search");
                    groups.SelectedIndex = 2;
                    Check(grid.RowCount == 1 && (string)grid[1,0].Value == "BG1DRIZZTITEM", "Transfer not visible in draft");
                    typeof(EditorForm).GetMethod("MarkDirty",Private).Invoke(editor,null);
                    Find<Button>(pages,"UndoGlobal").PerformClick();
                    Check(save.Enabled && !two.Game.Globals.HasChanges, "Lost unrelated changes");
                    Bind(editor,"IWDEE",null);
                    Check(tabs.TabCount == 1 && grid.RowCount == 0, "Stale selection after switching");
                    var sample = File.ReadAllBytes(args[0]);
                    var globals = BitConverter.ToInt32(sample,0x38);
                    sample[globals+0x20] = 2;
                    var unknown = SaveData.Parse(sample).Globals.Entries.First();
                    var other = session.Game.Globals.Find(unknown.Name);
                    var row = new WorldEntry(unknown.Name,unknown,other,true,null);
                    Check(row.Differs, "Unreadable variable silently treated as identical to an integer");
                    Check(row.Matches("TUTORIALITEMCHECK"), "Read-only code lost");
                    Check(row.ValueText == "無法判讀" && row.ComparisonText == "1", "Non-integer labeled as a known number");
                    VerifyCopies(editor,world,pages,args);
                }
                Console.WriteLine("World state checks passed");
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        }

        static void CompareSources(Control pages,WorldStateView world,SaveSession two,string[] args)
        {
            string firstGame = args[2];
            var temp = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"TwoSources-"+Guid.NewGuid().ToString("N"))).FullName;
            var path = Path.Combine(temp,"BALDUR.GAM");
            var original = Slot.ReadGam(firstGame);
            try
            {
                Pick(pages,"BrowseInheritance",firstGame);
                var snapshot = SaveData.Parse(two.Game.Bytes);
                snapshot.Globals.Set("SPRITE_IS_DEADDRIZZT",8);
                var bytes = snapshot.Bytes;
                File.WriteAllBytes(path,bytes);
                world.SetComparison(path);
                var tabs = Find<TabControl>(pages,"WorldPages");
                tabs.SelectedIndex = 3;
                Find<TextBox>(pages,"NpcSearch").Text = "DRIZZT";
                var npc = Find<DataGridView>(pages,"NpcList");
                Check((string)npc[3,0].Value=="8","NPC page confused the comparison with the BGEE source");
                tabs.SelectedIndex = 1;
                Exception error = null;
                using (var timer = new Timer { Interval = 80 })
                {
                    timer.Tick += delegate {
                        timer.Stop();
                        var dialog = Application.OpenForms.Cast<Form>().Single(f=>f.Modal);
                        try
                        {
                            var grid = Find<DataGridView>(dialog,"DrizztDetailsList");
                            Picture(grid,args,"DrizztTable");
                            var row = grid.Rows.Cast<DataGridViewRow>().Single(r=>(string)r.Cells[1].Value=="SPRITE_IS_DEADDRIZZT");
                            Check((string)row.Cells[2].Value=="1" && (string)row.Cells[3].Value=="未記錄",
                                "Drizzt details used the BG2 comparison or inferred an unrecorded death");
                        }
                        catch (Exception ex) { error=ex; }
                        finally { dialog.Close(); }
                    };
                    timer.Start();
                    Find<Button>(pages,"ViewDrizztDetails").PerformClick();
                    Check(!timer.Enabled,"No Drizzt details available");
                }
                if (error!=null) throw error;
                world.SetComparison(null);
                Check(original.SequenceEqual(Slot.ReadGam(firstGame)) && bytes.SequenceEqual(File.ReadAllBytes(path)) &&
                    two.Game.Bytes.SequenceEqual(Slot.ReadGam(two.Target)),"Inspection changed a source or target");
            }
            finally { File.Delete(path); Directory.Delete(temp); }
        }

        static void InspectItems(Control host)
        {
            var button = Find<Button>(host,"ViewImportItems");
            Exception error = null;
            using (var timer = new Timer { Interval = 75 })
            {
                timer.Tick += delegate {
                    timer.Stop();
                    var dialog = Application.OpenForms.Cast<Form>().Single(f => f.Name == "ImportItems");
                    try
                    {
                        var table = Find<DataGridView>(dialog,"ImportItemsList");
                        Check(table.RowCount == 15 && (string)table[1,3].Value == "MISC47" &&
                            (string)table[1,14].Value == "BDSW2H01" && (string)table[3,14].Value == "BD_SOD_IMPORT_11", "Item conditions");
                        table.CurrentCell = table[0,14];
                        Find<Button>(dialog,"InspectImportKey").PerformClick();
                    }
                    catch (Exception e) { error = e; dialog.Close(); }
                };
                timer.Start();
                button.PerformClick();
            }
            if (error != null) throw error;
        }

        static void Pick(Control host,string action,string path)
        {
            Check(typeof(EditorForm).Assembly.GetType("ThreeRealms.ReadOnlySlotDialog") != null,
                "No automatic slot list for comparison and inheritance");
            bool chosen = false;
            using (var timer = new Timer { Interval = 80 })
            {
                int attempt = 0;
                timer.Tick += delegate {
                    var dialog = Application.OpenForms.Cast<Form>().FirstOrDefault(f => f.Name == "ReadOnlySlotDialog");
                    if (dialog == null) return;
                    var list = Find<ListBox>(dialog,"SourceSlots");
                    var slot = list.Items.Cast<Slot>().FirstOrDefault(s => String.Equals(s.GamPath,path,StringComparison.OrdinalIgnoreCase));
                    if (slot != null)
                    {
                        list.SelectedItem = slot;
                        chosen = true;
                        timer.Stop();
                        Find<Button>(dialog,"UseSourceSlot").PerformClick();
                    }
                    else if (++attempt >= 100) dialog.Close();
                };
                timer.Start();
                Find<Button>(host,action).PerformClick();
            }
            Check(chosen, "Expected sample not discoverable via " + action);
        }
        static void VerifyCopies(EditorForm editor,WorldStateView world,TabControl pages,string[] args)
        {
            string temp = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"WorldSession-" + Guid.NewGuid().ToString("N"))).FullName;
            try
            {
                string backup = Path.Combine(temp,"backup");
                string file = Path.Combine(Directory.CreateDirectory(Path.Combine(temp,"save","000000027-Test")).FullName,"BALDUR.GAM");
                File.Copy(args[0],file);
                var local = new SaveSession(file);
                Bind(editor,"BGEE",local);
                var foreign = File.ReadAllBytes(args[0]);
                int start = BitConverter.ToInt32(foreign,0x38);
                foreign[start+1] = 1;
                string bad = Path.Combine(temp,"BALDUR.GAM");
                File.WriteAllBytes(bad,foreign);
                world.SetComparison(bad);
                var grid = Find<DataGridView>(pages,"GlobalList");
                int invalid = grid.Rows.Cast<DataGridViewRow>().Single(r => ((string)r.Cells[1].Value).Contains("\u0001")).Index;
                grid.CurrentCell = grid[0,invalid];
                Check(!Find<Button>(pages,"StarGlobal").Enabled && !Find<Button>(pages,"EditGlobal").Enabled,
                    "Invalid external name may be saved in preferences or used as an edit target");
                world.SetComparison(null);
                byte[] empty = File.ReadAllBytes(args[0]);
                Buffer.BlockCopy(BitConverter.GetBytes(BitConverter.ToInt32(empty,0x20)+1),0,empty,0x38,4);
                Array.Clear(empty,0x3c,4);
                File.WriteAllBytes(bad,empty);
                Bind(editor,"BG2EE",new SaveSession(bad));
                Check(!Find<Button>(pages,"AddGlobal").Enabled && !Find<ComboBox>(pages,"DrizztChoice").Enabled,
                    "Cannot add to an empty GLOBAL table overlapping another section");
                Bind(editor,"BGEE",local);
                Find<TextBox>(pages,"GlobalSearch").Text = "DREAM";
                Edit(pages,"EditGlobal","DREAM","0");
                string output;
                string original = local.Commit(GameProfile.All[0],backup,null,out output);
                var expected = File.ReadAllBytes(args[0]);
                Array.Clear(expected,local.Game.Globals.Find("DREAM").Offset+0x28,4);
                Check(output == file && expected.SequenceEqual(File.ReadAllBytes(file)) &&
                    new SaveSession(file).Game.Globals.Find("DREAM").Value == 0, "Unexpected changed bytes in saved GAM");
                string restored = Path.Combine(original,"BALDUR.GAM");
                Check(File.ReadAllBytes(args[0]).SequenceEqual(File.ReadAllBytes(restored)), "Backup did not match the slot");
                File.Copy(restored,file,true);
                var restoredSave = new SaveSession(file);
                Check(restoredSave.Game.Globals.Find("DREAM").Value == -1,"Backup could not restore original");
                restoredSave.Game.Globals.Set("DREAM",7);
                DateTime stamp = File.GetLastWriteTimeUtc(file);
                File.WriteAllBytes(file,expected);
                File.SetLastWriteTimeUtc(file,stamp);
                bool stopped = false;
                try { restoredSave.Commit(GameProfile.All[0],backup,null,out output); }
                catch (IOException error) { stopped = error.Message.Contains("重新載入"); }
                Check(stopped && File.ReadAllBytes(file).SequenceEqual(expected) &&
                    restoredSave.Game.Globals.Find("DREAM").Value == 7,"External change or draft lost");
                var combined = SaveData.Load(restored);
                combined.Gold += 1;
                var hero = combined.Actors[0];
                var beforeItems = new Inventory(hero.Creature);
                hero.Creature = beforeItems.Remove(0,null,1);
                combined.Globals.Set("CHAPTER",6);
                combined.Globals.Remove("DREAM");
                combined.Globals.Revert("CHAPTER");
                var again = SaveData.Parse(combined.Bytes);
                Check(again.Gold == combined.Gold && again.Globals.Find("DREAM") == null &&
                    again.Globals.Find("CHAPTER").Value == 0 && new Inventory(again.Actors[0].Creature).Entries.Count == beforeItems.Entries.Count-1,
                    "Undoing one variable lost another column, gold, or backpack change");
                string cloud = Path.Combine(temp,Path.GetFileName(args[4]));
                File.Copy(args[4],cloud);
                var target = new SaveSession(cloud);
                target.Game.Globals.Set("BG1DRIZZTITEM",1);
                target.Game.Globals.Set("NEERA_ROMANCE",-1);
                target.Commit(GameProfile.All[1],backup,Path.Combine(temp,"export","save"),out output);
                var exported = new SaveSession(output);
                Check(exported.Game.Globals.Find("BG1DRIZZTITEM").Value == 1 &&
                    exported.Game.Globals.Find("NEERA_ROMANCE").Value == -1 && !exported.Cloud &&
                    File.ReadAllBytes(cloud).SequenceEqual(File.ReadAllBytes(args[4])),"BG2 export changed source or lost globals");
                Console.WriteLine("PASS local commit, backup, restore, external conflict, BG2EE export and reopen");
            }
            finally { Directory.Delete(temp,true); }
        }
    }
}
