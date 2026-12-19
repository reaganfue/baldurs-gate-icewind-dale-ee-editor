using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using ThreeRealms;

internal static class InheritanceChecks
{
    static void Need(bool condition, string message) { if (!condition) throw new Exception(message); }
    static void Word(byte[] data, int offset, int value) { Buffer.BlockCopy(BitConverter.GetBytes((ushort)value), 0, data, offset, 2); }
    static void Int(byte[] data, int offset, int value) { Buffer.BlockCopy(BitConverter.GetBytes(value), 0, data, offset, 4); }
    static void Text(byte[] data, int offset, string value) { Encoding.ASCII.GetBytes(value).CopyTo(data, offset); }

    static byte[] Fixture(string[] items, int referenced, params object[] globals)
    {
        const int party = 0xb4, creature = party + 0x160, slots = 0x2d4, itemTable = slots + 80;
        int actorSize = itemTable + items.Length * 20, vars = creature + actorSize;
        byte[] data = new byte[vars + globals.Length / 2 * 84];
        Text(data, 0, "GAMEV2.0"); Int(data, 0x20, party); Int(data, 0x24, 1);
        Int(data, party + 4, creature); Int(data, party + 8, actorSize);
        Int(data, 0x38, vars); Int(data, 0x3c, globals.Length / 2);
        Text(data, creature, "CRE V1.0"); Int(data, creature + 0x2b8, slots);
        Int(data, creature + 0x2bc, itemTable); Int(data, creature + 0x2c0, items.Length);
        for (int i = 0; i < 38; i++) Word(data, creature + slots + i * 2, 65535);
        for (int i = 0; i < items.Length; i++)
        {
            Text(data, creature + itemTable + i * 20, items[i]);
            if (i < referenced) Word(data, creature + slots + (i == 0 ? 1 : 20 + i) * 2, i);
        }
        for (int i = 0; i < globals.Length; i += 2)
        {
            Text(data, vars + i / 2 * 84, (string)globals[i]);
            Int(data, vars + i / 2 * 84 + 0x28, (int)globals[i + 1]);
        }
        return data;
    }

    static object Call(UserControl view, string name, Type[] types, params object[] args)
    {
        return view.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic, null, types, null).Invoke(view, args);
    }

    static T Control<T>(Control view, string name) where T : Control
    {
        return (T)view.Controls.Find(name, true).Single();
    }

    static void Context(UserControl view, string game, SaveData save, string path)
    {
        Call(view, "SetContext", new[] { typeof(string), typeof(SaveData), typeof(string) }, game, save, path);
    }

    static int? Read(SaveData save, string name)
    {
        byte[] data = save.Bytes;
        int start = BitConverter.ToInt32(data, 0x38), count = BitConverter.ToInt32(data, 0x3c);
        for (int i = 0; i < count; i++)
        {
            int offset = start + i * 84;
            if (String.Equals(SaveData.SaveText(data, offset, 32), name, StringComparison.OrdinalIgnoreCase))
                return BitConverter.ToInt32(data, offset + 0x28);
        }
        return null;
    }

    static void Source(UserControl view, string path)
    {
        Call(view, "LoadSource", new[] { typeof(string) }, path);
    }

    [STAThread]
    static int Main(string[] args)
    {
        try { Run(args); return 0; }
        catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }
    }

    static void Run(string[] args)
    {
        Type type = typeof(SaveData).Assembly.GetType("ThreeRealms.InheritanceView");
        Need(type != null, "The cross-game inheritance panel must be available.");
        string temp = Path.Combine(Path.GetTempPath(), "ThreeRealms-Inheritance-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try
        {
            byte[] sourceBytes = Fixture(new[] { "SW1H15", "MISC47", "SW1H16" }, 2,
                "NEERA_ROMANCE", -2, "DORN_ROMANCE_2", 0, "BD_HAVE_SOD", 1, "CHECK", 350, "SPRITE_IS_DEADDRIZZT", 1);
            string source = Path.Combine(temp, "BALDUR.GAM");
            File.WriteAllBytes(source, sourceBytes);
            string cloud = Path.Combine(temp, "save_sample.cloud");
            using (var zip = ZipFile.Open(cloud, ZipArchiveMode.Create))
            using (var stream = zip.CreateEntry("BALDUR.GAM").Open()) stream.Write(sourceBytes, 0, sourceBytes.Length);
            byte[] cloudBytes = File.ReadAllBytes(cloud);
            var target = SaveData.Parse(Fixture(new string[0], 0, "NEERA_ROMANCE", 2, "RASAAD_ROMANCE", 4, "CHECK", 99));

            using (var form = new Form { Width = 880, Height = 430 })
            using (var view = (UserControl)Activator.CreateInstance(type, true))
            {
                form.Controls.Add(view);
                form.Show();
                var apply = Control<Button>(view, "ApplyInheritance");
                var confirm = Control<CheckBox>(view, "ConfirmInheritanceSource");
                var useNeera = Control<CheckBox>(view, "InheritNEERA_ROMANCE");
                var useDorn = Control<CheckBox>(view, "InheritDORN_ROMANCE_2");
                var useRasaad = Control<CheckBox>(view, "InheritRASAAD_ROMANCE");
                var useSod = Control<CheckBox>(view, "InheritBD_HAVE_SOD");

                var one = SaveData.Parse(sourceBytes);
                Context(view, "BGEE", one, source);
                string evidence = Control<Label>(view, "InheritanceItems").Text;
                Need(evidence.Contains("SW1H15）持有") && evidence.Contains("SW1H16）未發現") &&
                    evidence.Contains("MISC47）持有") && evidence.Contains("死亡計數　1"),
                    "Equipped and carried items count, unreferenced item entries do not, and the death count is independent.");
                Word(one.Actors[0].Creature, 0x2d4 + 2, 65535);
                Context(view, "BGEE", one, source);
                Need(Control<Label>(view, "InheritanceItems").Text.Contains("SW1H15）未發現"),
                    "A refresh of the same target must use the latest inventory.");

                Context(view, "BG2EE", target, Path.Combine(temp, "target", "BALDUR.GAM"));
                Source(view, source);
                Need(confirm.Visible && !useNeera.Enabled && !apply.Enabled, "An unidentified file needs explicit source confirmation.");
                confirm.Checked = true;
                Need(!useRasaad.Enabled && Control<Label>(view, "SourceRASAAD_ROMANCE").Text == "未記錄", "Missing is distinct from zero.");
                useNeera.Checked = true; useDorn.Checked = true;
                Context(view, "BG2EE", target, Path.Combine(temp, "target", "BALDUR.GAM"));
                Need(useNeera.Checked && useDorn.Checked, "Refreshing the same target preserves the selected fields.");
                apply.PerformClick();
                Need(Read(target, "NEERA_ROMANCE") == -2 && Read(target, "DORN_ROMANCE_2") == 0 &&
                    Read(target, "RASAAD_ROMANCE") == 4 && Read(target, "BD_HAVE_SOD") == null &&
                    Read(target, "CHECK") == 99 && sourceBytes.SequenceEqual(File.ReadAllBytes(source)),
                    "Transfer selected signed and zero values, preserve missing, unselected, unrelated and source values.");

                useSod.Checked = true;
                DateTime stamp = File.GetLastWriteTimeUtc(source);
                var changed = (byte[])sourceBytes.Clone();
                changed[0x18] ^= 1;
                File.WriteAllBytes(source,changed);
                File.SetLastWriteTimeUtc(source,stamp);
                apply.PerformClick();
                Need(Read(target,"BD_HAVE_SOD") == null && !apply.Enabled && Read(target,"NEERA_ROMANCE") == -2,
                    "An updated source must not apply stale values or remove an existing draft.");
                File.WriteAllBytes(source,sourceBytes);

                var badTarget = SaveData.Parse(Fixture(new string[0], 0, "NEERA_ROMANCE", 20, "DORN_ROMANCE_2", 8, "DORN_ROMANCE_2", 9));
                Context(view, "BG2EE", badTarget, Path.Combine(temp, "target2", "BALDUR.GAM"));
                Need(!useNeera.Checked && !apply.Enabled, "Changing the target clears pending selections.");
                Source(view, cloud);
                confirm.Checked = true;
                useNeera.Checked = true;
                Need(!useDorn.Enabled && File.ReadAllBytes(cloud).SequenceEqual(cloudBytes), "Duplicate target names cannot be selected and cloud source is read only.");
                useDorn.Checked = true;
                apply.PerformClick();
                Need(Read(badTarget, "NEERA_ROMANCE") == 20 && Read(badTarget, "DORN_ROMANCE_2") == 8,
                    "A batch with a blocked selection must preserve all pending target rows.");
                useDorn.Checked = false;
                apply.PerformClick();
                Need(Read(badTarget, "NEERA_ROMANCE") == -2 && Read(badTarget, "DORN_ROMANCE_2") == 8, "A blocked row preserves ambiguous target data.");

                string otherDir = Path.Combine(temp, "Baldur's Gate II - Enhanced Edition", "save");
                Directory.CreateDirectory(otherDir);
                string other = Path.Combine(otherDir, "BALDUR.GAM");
                File.WriteAllBytes(other, sourceBytes);
                Source(view, other);
                Need(!confirm.Visible && !apply.Enabled, "A known foreign game source must be rejected.");
                Need(!useSod.Enabled, "A rejected source must be cleared.");

                var manual = Control<ComboBox>(view, "DrizztChoice");
                var setDrizzt = Control<Button>(view, "SetDrizzt");
                manual.SelectedIndex = 2;
                Need(setDrizzt.Enabled && Control<Label>(view, "DrizztPreview").Text.Contains("未記錄 → 1"), "A source is optional for the Drizzt preview.");
                setDrizzt.PerformClick();
                Need(Read(badTarget, "BG1DrizztItem") == 1 && Read(badTarget, "BD_HAVE_SOD") == null, "Set only the selected reunion condition.");
                manual.SelectedIndex = 1;
                setDrizzt.PerformClick();
                Need(Read(badTarget, "BG1DrizztItem") == 0, "Setting zero keeps the record and differs from an absent value.");
                Context(view, "IWDEE", badTarget, null);
                Need(!setDrizzt.Visible && !apply.Visible, "A different game cannot use either write action.");
                CheckTransferPreview(view, source, temp);
                CheckDrizztDetails(view, temp);
                CheckItemDetails(view, temp);
                CheckOverview(view, temp, args.Length > 2 ? args[2] : null);
            }
            Console.WriteLine("Inheritance checks passed.");
            if (args.Length >= 2) CheckCloudSlots(type, args[0], args[1]);
        }
        finally { Directory.Delete(temp, true); }
    }

    static void CheckOverview(UserControl view, string root, string images)
    {
        Need(view.Controls.Find("ViewInheritanceOverview", true).Length == 1, "Missing cross-game overview entry");
        var folder = Directory.CreateDirectory(Path.Combine(root, "overview")).FullName;
        var path = Path.Combine(folder, "BALDUR.GAM");
        var first = Fixture(new[] { "SW1H15" }, 1, "NEERA_ROMANCE", 3, "DORN_ROMANCE_2", 0, "BD_HAVE_SOD", 1);
        var death = Fixture(new string[0], 0, "SPRITE_IS_DEADDRIZZT", 1);
        File.WriteAllBytes(path, first);
        string dest = Path.Combine(Directory.CreateDirectory(Path.Combine(folder, "target")).FullName, "BALDUR.GAM");
        var saved = Fixture(new string[0], 0, "NEERA_ROMANCE", 1, "DORN_ROMANCE_2", 4, "BG1DRIZZTITEM", 0,
            "BD_SOD_IMPORT_01", 2, "BD_HAVE_SOD", 0);
        File.WriteAllBytes(dest, saved);
        var session = new SaveSession(dest);
        ((InheritanceView)view).TargetSession = session;
        var target = session.Game;
        target.Globals.Remove("NEERA_ROMANCE");
        target.Globals.Set("DORN_ROMANCE_2", 2);
        target.Globals.Set("BG1DRIZZTITEM", 1);
        var draft = (byte[])target.Bytes.Clone();
        Context(view,"BG2EE",target,dest);
        Action<Action<Form,DataGridView>> inspect = check =>
            InspectDialog(view, "ViewInheritanceOverview", "InheritanceOverview", "OverviewRows", check);
        Func<DataGridView,string,int,string> val = (g,k,c) =>
            (string)g.Rows.Cast<DataGridViewRow>().Single(r => (string)r.Tag == k).Cells[c].Value;
        inspect((f,g) => Need(g.ReadOnly && g.RowCount == 20 && val(g,"SW1H15",1) == "未選一代來源" &&
            val(g,"NEERA_ROMANCE",4) == "待刪除", "Missing source should keep target drafts"));
        var deathPath = Path.Combine(Directory.CreateDirectory(Path.Combine(folder,"death")).FullName,"BALDUR.GAM");
        File.WriteAllBytes(deathPath,death);
        var evidence = Control<Label>(view,"InheritanceItems");
        var confirm = Control<CheckBox>(view,"ConfirmInheritanceSource");
        foreach (string selected in new[]{path,deathPath,path})
        {
            bool hasItem = selected == path;
            Source(view,selected);
            Need(!confirm.Checked && evidence.Text.Contains("待確認") && !evidence.Text.Contains("SW1H15") &&
                Control<Label>(view,"SourceNEERA_ROMANCE").Text == "未能核對","Unconfirmed source exposed on main page");
            confirm.Checked = true;
            Need(evidence.Text.Contains(hasItem ? "SW1H15）持有" : "SW1H15）未發現") &&
                evidence.Text.Contains(hasItem ? "死亡計數　未記錄" : "死亡計數　1"),"Stale equipment or death on main page");
            InspectDrizzt(view,(f,g) => {
                Need(Control<TextBox>(f,"DrizztFirstSlot").Text == selected &&
                    Cell(g,"SW1H15",2) == (hasItem ? "持有" : "未發現") &&
                    Cell(g,"SPRITE_IS_DEADDRIZZT",2) == (hasItem ? "未記錄" : "1") &&
                    Cell(g,"BG1DRIZZTITEM",3).Contains("草稿 1"),"Drizzt details mixed sources");
                var note = Control<TextBox>(f,"DrizztEvidence");
                Need(note.ReadOnly && note.Text.Contains("復仇") && note.Text.Contains("C6DRIZZ1.DLG") &&
                    note.Text.Contains("Drizzt Do'Urden") && note.Text.Contains("精靈") && note.Text.Contains("低於 12") &&
                    note.Text.Contains("58") && note.Text.Contains("敵對"),"Missing separate namesake conditions");
            });
            if (!hasItem)
            {
                confirm.Checked = false;
                Need(!evidence.Text.Contains("SW1H15") && !evidence.Text.Contains("死亡計數　1"),"Revoked source still shown");
                confirm.Checked = true;
            }
        }
        Need(target.Bytes.SequenceEqual(draft) && File.ReadAllBytes(path).SequenceEqual(first) &&
            File.ReadAllBytes(deathPath).SequenceEqual(death) && File.ReadAllBytes(dest).SequenceEqual(saved),
            "A-B-A changed files or draft");
        Console.WriteLine("PASS Drizzt separate item/death sources A-B-A, confirmation, special encounter and unchanged draft");
        Source(view,path);
        inspect((f,g) => Need(val(g,"SW1H15",1) == "未能核對" && val(g,"NEERA_ROMANCE",1) == "未能核對",
            "Unconfirmed source was disclosed"));
        Control<CheckBox>(view,"ConfirmInheritanceSource").Checked = true;
        Control<CheckBox>(view,"InheritNEERA_ROMANCE").Checked = true;
        Control<CheckBox>(view,"InheritBD_HAVE_SOD").Checked = true;
        Control<ComboBox>(view,"DrizztChoice").SelectedIndex = 1;
        inspect((f,g) => {
            f.Size = f.MinimumSize;
            Application.DoEvents();
            Need(val(g,"NEERA_ROMANCE",1) == "3" && val(g,"NEERA_ROMANCE",2) == "1" &&
                val(g,"NEERA_ROMANCE",3) == "待刪除" && val(g,"NEERA_ROMANCE",4) == "3" &&
                val(g,"DORN_ROMANCE_2",1) == "0" && val(g,"DORN_ROMANCE_2",4) == "2" &&
                val(g,"RASAAD_ROMANCE",5).Contains("沒有紀錄"), "Original/draft/checked or missing source mixed up");
            Need(val(g,"SW1H15",1).StartsWith("持有") && val(g,"SW1H16",1) == "未發現" &&
                val(g,"SPRITE_IS_DEADDRIZZT",1) == "未記錄" && val(g,"BDSW1H06",5).Contains("標為已處理"),
                "Possession, death and processed items are different facts");
            var filter = Control<ComboBox>(f,"OverviewScope");
            filter.SelectedItem = "將變更";
            Need(g.RowCount == 2 && val(g,"BD_HAVE_SOD",4) == "1","Wrong change count");
            filter.SelectedIndex = 0;
            var search = Control<TextBox>(f,"OverviewSearch");
            search.Text = "bg1drizztitem";
            Need(g.RowCount == 3 && new[]{"SW1H15","SW1H16","CHAN06"}.All(k => val(g,k,2) == "0" &&
                val(g,k,3) == "1" && val(g,k,4) == "1"),"Separate manual override leaked into prediction");
            Need(Control<TextBox>(f,"OverviewDetail").Text.Contains("另行") && g.DisplayedRowCount(false) >= 3,
                "Missing separate action or clipped grid");
            if (images != null) using (var shot = new System.Drawing.Bitmap(f.Width,f.Height))
            {
                f.DrawToBitmap(shot,new System.Drawing.Rectangle(System.Drawing.Point.Empty, f.Size));
                shot.Save(Path.Combine(images,"OverviewSmall.png"));
            }
            search.Text = "no_such_item";
            Need(g.RowCount == 0 && !Control<Button>(f,"OverviewOpen").Enabled,"Empty search retained an action");
        });
        using (var jump = new Timer { Interval = 25 })
        {
            string found = null;
            jump.Tick += delegate {
                var window = Application.OpenForms.Cast<Form>().FirstOrDefault(w => w.Modal && w.Visible);
                if (window == null) return;
                if (window.Name == "InheritanceOverview")
                {
                    Control<TextBox>(window,"OverviewSearch").Text = "BD_SOD_IMPORT_11";
                    Control<Button>(window,"OverviewOpen").PerformClick();
                    return;
                }
                jump.Stop();
                if (window.Name == "ImportItems")
                    found = (string)Control<DataGridView>(window,"ImportItemsList").CurrentRow.Cells[1].Value;
                window.Close();
            };
            jump.Start();
            Control<Button>(view,"ViewInheritanceOverview").PerformClick();
            Need(found == "BDSW2H01", "Overview must open details at the selected item");
        }
        Need(target.Bytes.SequenceEqual(draft) && File.ReadAllBytes(dest).SequenceEqual(saved) &&
            File.ReadAllBytes(path).SequenceEqual(first) && Control<CheckBox>(view,"InheritNEERA_ROMANCE").Checked,
            "Overview changed draft, selection or a file");
        var time = File.GetLastWriteTimeUtc(path);
        var stamp = File.GetLastWriteTimeUtc(dest);
        var overwritten = (byte[])saved.Clone();
        overwritten[0x18] ^= 1;
        File.WriteAllBytes(dest,overwritten);
        File.SetLastWriteTimeUtc(dest,stamp);
        InspectDrizzt(view,(f,g) => Need(Control<TextBox>(f,"DrizztSecondSlot").Text.Contains("目標已變更") &&
            !Control<Button>(f,"EditDrizztRecords").Enabled && Cell(g,"BG1DRIZZTITEM",3).Contains("草稿 1"),
            "Changed target still presented as current in details"));
        inspect((f,g) => {
            Need(val(g,"NEERA_ROMANCE",4) == "待刪除" && val(g,"BD_HAVE_SOD",4) == "0" &&
                val(g,"NEERA_ROMANCE",5).Contains("目標已變更"),"Changed target still forecasts a write");
            Control<ComboBox>(f,"OverviewScope").SelectedItem = "將變更";
            Need(g.RowCount == 0,"Stale batch counted as changes");
        });
        File.WriteAllBytes(dest,saved);
        File.SetLastWriteTimeUtc(dest,stamp);
        inspect((f,g) => {
            Control<TextBox>(f,"OverviewSearch").Text = "NEERA_ROMANCE";
            Control<Button>(f,"OverviewClose").PerformClick();
            Control<Button>(f,"OverviewOpen").PerformClick();
            Need(f.DialogResult == DialogResult.Cancel,"Late open defeated close");
        });
        File.WriteAllBytes(path,death);
        File.SetLastWriteTimeUtc(path,time);
        inspect((f,g) => Need(val(g,"SW1H15",1) == "未能核對" && val(g,"NEERA_ROMANCE",4) == "待刪除",
            "Stale source still used in overview"));
        Need(evidence.Text.Contains("重新選擇") && !evidence.Text.Contains("SW1H15") &&
            !Control<Button>(view,"ApplyInheritance").Enabled && Control<CheckBox>(view,"InheritNEERA_ROMANCE").Checked &&
            Control<Label>(view,"SourceNEERA_ROMANCE").Text == "未能核對","Stale source retained on main page");
        Source(view,path);
        Control<CheckBox>(view,"ConfirmInheritanceSource").Checked = true;
        inspect((f,g) => Need(val(g,"SW1H15",1) == "未發現" && val(g,"SPRITE_IS_DEADDRIZZT",1) == "1",
            "Source switch did not separate death from equipment"));
        Context(view,"BGEE",SaveData.Parse(first),path);
        inspect((f,g) => Need(val(g,"SW1H15",1).StartsWith("持有") && val(g,"NEERA_ROMANCE",4) == "未選二代目標",
            "First-only slot invented a target"));
        var duplicate = SaveData.Parse(Fixture(new string[0],0,"DORN_ROMANCE_2",1,"DORN_ROMANCE_2",2));
        Context(view,"BG2EE",duplicate,dest);
        File.WriteAllBytes(path,first);
        Source(view,path);
        Control<CheckBox>(view,"ConfirmInheritanceSource").Checked = true;
        inspect((f,g) => {
            Need(val(g,"DORN_ROMANCE_2",2) == "無法判讀" && val(g,"DORN_ROMANCE_2",4) == "無法判讀",
                "Duplicate target was treated as editable");
            Context(view,"IWDEE",target,dest);
            Control<Button>(f,"OverviewOpen").PerformClick();
            Need(f.DialogResult == DialogResult.Cancel,"Obsolete overview survived a target switch");
        });
        Need(!Control<Button>(view,"ViewInheritanceOverview").Enabled,"Wrong game");
        Console.WriteLine("PASS overview, drafts, both slots, missing/unconfirmed/stale source, filters and cancellation");
    }

    static void CheckItemDetails(UserControl view, string root)
    {
        string folder = Directory.CreateDirectory(Path.Combine(root, "import-items")).FullName;
        string sourcePath = Path.Combine(folder, "BALDUR.GAM");
        byte[] sourceBytes = Fixture(new[] { "SW1H15", "SW1H16" }, 1);
        Word(sourceBytes, 0xb4 + 2, 4);
        File.WriteAllBytes(sourcePath, sourceBytes);
        string targetPath = Path.Combine(folder, "target", "BALDUR.GAM");
        byte[] targetSlot = Fixture(new[] { "CHAN06", "BDSW2H01" }, 2,
            "BG1DRIZZTITEM", 0, "BD_HAVE_SOD", 1, "BD_SOD_IMPORT_11", 1);
        Word(targetSlot, 0xb4 + 2, 2);
        var second = SaveData.Parse(targetSlot);
        second.Globals.Remove("BD_HAVE_SOD");
        second.Globals.Remove("BD_SOD_IMPORT_11");
        second.Globals.Set("BG1PANTALOONS", 0);
        byte[] targetBytes = second.Bytes;
        Context(view, "BG2EE", second, targetPath);
        Source(view, sourcePath);
        var confirm = Control<CheckBox>(view, "ConfirmInheritanceSource");
        confirm.Checked = true;

        byte[] changedSource = (byte[])sourceBytes.Clone();
        changedSource[0x18] ^= 1;
        DateTime originalStamp = File.GetLastWriteTimeUtc(sourcePath);
        File.WriteAllBytes(sourcePath, changedSource);
        File.SetLastWriteTimeUtc(sourcePath, originalStamp);
        InspectItems(view, delegate(Form dialog, DataGridView table) {
            Need(Cell(table, "SW1H15", 2) == "未能核對", "The item panel must not report a stale source snapshot as holding equipment.");
        });

        Source(view, sourcePath);
        InspectItems(view, delegate(Form dialog, DataGridView table) {
            Need(Cell(table, "SW1H15", 2) == "未能核對" && Control<TextBox>(dialog, "ImportFirstSlot").Text.Contains("待確認"),
                "An unconfirmed source is distinct from an unchecked or absent item.");
        });
        confirm.Checked = true;
        using (File.Open(sourcePath, FileMode.Open, FileAccess.Read, FileShare.None))
            InspectItems(view, delegate(Form dialog, DataGridView table) {
                Need(Cell(table, "SW1H15", 2) == "未能核對", "An occupied source must not be treated as current.");
            });

        InspectItems(view, delegate(Form dialog, DataGridView table) {
            Need(table.ReadOnly && table.RowCount == 15 && Cell(table, "SW1H15", 2) == "持有 · 隊員 5" &&
                Cell(table, "SW1H16", 2) == "未發現" && Cell(table, "CHAN06", 4) == "持有 · 隊員 3" &&
                Cell(table, "BDSW2H01", 4) == "持有 · 隊員 3", "Holdings must identify saved party positions, including a party with empty positions.");
            Need(Cell(table, "CHAN06", 3) == "BG1DRIZZTITEM" && Cell(table, "SW1H16", 5) == "0" &&
                Cell(table, "SW1H16", 6) == "—" && Cell(table, "SW1H16", 7).Contains("共用"),
                "The three Drizzt items share the originally recorded zero flag.");
            Need(Cell(table, "MISC47", 5) == "未記錄" && Cell(table, "MISC47", 6) == "0" &&
                Cell(table, "BDSW2H01", 5) == "1" && Cell(table, "BDSW2H01", 6) == "待刪除",
                "Absent, zero, saved one, and pending deletion must remain separate in the preview.");
            string sod = Control<Label>(dialog, "ImportSodCondition").Text;
            Need(sod.Contains("BD_HAVE_SOD") && sod.Contains("已存 1") && sod.Contains("草稿 待刪除"),
                "The separate SoD prerequisite must reflect the target's saved flag and deletion draft.");
        });
        Need(targetBytes.SequenceEqual(second.Bytes) && changedSource.SequenceEqual(File.ReadAllBytes(sourcePath)),
            "Item details must preserve the first slot and second-game drafts.");

        string selectedVariable = null;
        Action<string> capture = name => selectedVariable = name;
        var inherit = (InheritanceView)view;
        inherit.InspectVariable += capture;
        try
        {
            InspectItems(view, delegate(Form dialog, DataGridView table) {
                table.CurrentCell = table[0, 14];
                Control<Button>(dialog, "InspectImportKey").PerformClick();
            });
        }
        finally { inherit.InspectVariable -= capture; }
        Need(selectedVariable == "BD_SOD_IMPORT_11", "The existing jump must open the selected second-game variable.");

        second.Actors[0].Creature[0x33] = 2;
        Context(view, "BG2EE", second, Path.Combine(folder, "other-target", "BALDUR.GAM"));
        InspectItems(view, delegate(Form dialog, DataGridView table) {
            Need(Cell(table, "SW1H15", 2) == "未選一代來源" && Cell(table, "CHAN06", 4) == "未能核對",
                "An unreadable target must not assert absence, and changing the slot clears the first game selection.");
        });
        Context(view, "BGEE", SaveData.Parse(sourceBytes), sourcePath);
        InspectItems(view, delegate(Form dialog, DataGridView table) {
            Need(Cell(table, "SW1H15", 2).Contains("持有") && Cell(table, "SW1H15", 5) == "未選二代目標" &&
                !Control<Button>(dialog, "InspectImportKey").Enabled,
                "Starting from the first game supports inspection without a second-game editing entry.");
        });
    }

    static void CheckTransferPreview(UserControl view, string source, string root)
    {
        string targetPath = Path.Combine(root, "preview-target", "BALDUR.GAM");
        Directory.CreateDirectory(Path.GetDirectoryName(targetPath));
        byte[] originalTarget = Fixture(new string[0], 0, "NEERA_ROMANCE", 3, "DORN_ROMANCE_2", 0, "BD_HAVE_SOD", 0);
        File.WriteAllBytes(targetPath, originalTarget);
        var session = new SaveSession(targetPath);
        var target = session.Game;
        var inherit = (InheritanceView)view;
        inherit.TargetSession = session;
        target.Globals.Remove("NEERA_ROMANCE");
        Context(view, "BG2EE", target, targetPath);
        Source(view, source);
        Control<CheckBox>(view, "ConfirmInheritanceSource").Checked = true;
        Control<CheckBox>(view, "InheritNEERA_ROMANCE").Checked = true;
        Control<CheckBox>(view, "InheritDORN_ROMANCE_2").Checked = true;
        Control<CheckBox>(view, "InheritBD_HAVE_SOD").Checked = true;

        var apply = Control<Button>(view, "ApplyInheritance");
        target.Globals.Set("DORN_ROMANCE_2", 2);
        apply.PerformClick();
        Need(Read(target, "NEERA_ROMANCE") == null && Read(target, "DORN_ROMANCE_2") == 2 &&
            Read(target, "BD_HAVE_SOD") == 0,
            "Changing a checked target after preview (even an equal value) stops the entire batch.");

        string sourceDorn = Control<Label>(view, "SourceDORN_ROMANCE_2").Text;
        Need(sourceDorn.Contains("0") && sourceDorn.Contains("未對照"),
            "A first-game value with no independently confirmed interpretation must be shown without borrowing the second game's meaning.");
        string oldNeera = Control<Label>(view, "CurrentNEERA_ROMANCE").Text;
        string newNeera = Control<Label>(view, "PreviewNEERA_ROMANCE").Text;
        Need(oldNeera.Contains("符合一代戀愛延續判斷") && oldNeera.Contains("草稿 待刪除") &&
            newNeera.Contains("-2") && newNeera.Contains("未對照") && newNeera.Contains("取代草稿"),
            "The preview must show the meaning of the saved value, the prior deletion draft, and the raw unknown replacement.");
        Need(Control<Label>(view, "SourceBD_HAVE_SOD").Text.Contains("有龍矛來源標記") &&
            Control<Label>(view, "PreviewBD_HAVE_SOD").Text.Contains("符合龍矛物品條件"),
            "A recorded value must use each game's own interpretation in the source and proposed columns.");

        using (File.Open(targetPath, FileMode.Open, FileAccess.Read, FileShare.None))
            apply.PerformClick();
        Need(Read(target, "NEERA_ROMANCE") == null && Read(target, "DORN_ROMANCE_2") == 2 &&
            Read(target, "BD_HAVE_SOD") == 0 && apply.Enabled &&
            Control<Label>(view, "InheritanceStatus").Text.Contains("目前槽"),
            "An occupied target stops the whole batch and leaves the current source selected.");

        using (File.Open(source, FileMode.Open, FileAccess.Read, FileShare.None))
            apply.PerformClick();
        Need(Read(target, "NEERA_ROMANCE") == null && Read(target, "DORN_ROMANCE_2") == 2 &&
            Read(target, "BD_HAVE_SOD") == 0 && !apply.Enabled && File.ReadAllBytes(targetPath).SequenceEqual(originalTarget),
            "An occupied source stops all selected rows and preserves the current draft.");
        inherit.TargetSession = null;
    }

    static void CheckDrizztDetails(UserControl view, string root)
    {
        string folder = Directory.CreateDirectory(Path.Combine(root, "drizzt")).FullName;
        string firstPath = Path.Combine(folder, "BALDUR.GAM");
        byte[] firstBytes = Fixture(new[] { "SW1H15", "SW1H16" }, 1,
            "HELPDRIZZT", 1, "DRIZZTFIGHT", 0, "DRIZZTGNOLLS", 12, "SPRITE_IS_DEADDRIZZT", 1, "HELPEDDRIZZT", 3);
        File.WriteAllBytes(firstPath, firstBytes);
        var first = SaveData.Parse(firstBytes);
        Context(view, "BGEE", first, firstPath);
        InspectDrizzt(view, delegate(Form dialog, DataGridView table) {
            Need(Control<TextBox>(dialog, "DrizztFirstSlot").Text == firstPath, "The current first-game slot must be shown as the source.");
            Need(table.ReadOnly && table.RowCount == 13 &&
                new[] { "HELPDRIZZT","DRIZZTFIGHT","DRIZZTGNOLLS","SPRITE_IS_DEADDRIZZT","CHAN06","SW1H15","SW1H16","BG1DRIZZTITEM" }
                    .All(key => Cell(table,key,2) != null), "The expanded panel must retain all eight original read-only rows.");
            Need(Cell(table,"HELPEDDRIZZT",2).StartsWith("3") && Cell(table,"HELPEDDRIZZT",3) == "—" &&
                Cell(table,"SPRITE_IS_DEADC6DRIZZ2",2) == "—" && Cell(table,"SPRITE_IS_DEADC6DRIZZ2",3) == "未選二代目標",
                "Do not mix the BGEE mercy dialogue with help or with a BG2 death.");
            Need(Cell(table, "HELPDRIZZT", 2).Contains("已記協助") &&
                Cell(table, "DRIZZTFIGHT", 2).StartsWith("0") &&
                Cell(table, "DRIZZTGNOLLS", 2).Contains("12"), "The first-game encounter readings must stay independent.");
            Need(Cell(table, "SW1H15", 2) == "持有" && Cell(table, "SW1H16", 2) == "未發現",
                "Only items directly held in a party slot count.");
            Need(Cell(table, "SPRITE_IS_DEADDRIZZT", 2) == "1" && Cell(table, "SPRITE_IS_DEADDRIZZT", 3) == "未選二代目標",
                "Only the first-game death counter is available in the first-game view.");
        });
        Need(!first.Globals.HasChanges && first.Bytes.SequenceEqual(firstBytes), "Read-only details must preserve a clean first-game slot.");

        string secondPath = Path.Combine(folder, "target", "BALDUR.GAM");
        var second = SaveData.Parse(Fixture(new[] { "CHAN06" }, 1, "BG1DRIZZTITEM", 1, "SPRITE_IS_DEADDRIZZT", 0,
            "SPRITE_IS_DEADC6DRIZZ2", 1, "DRIZZTENCOUNTER", 1, "DRIZZTFIGHTBODHI", 0));
        Context(view, "BG2EE", second, secondPath);
        Control<ComboBox>(view, "DrizztChoice").SelectedIndex = 1;
        InspectDrizzt(view, delegate(Form dialog, DataGridView table) {
            Need(Cell(table, "SPRITE_IS_DEADDRIZZT", 2) == "未選一代來源" &&
                Cell(table, "SPRITE_IS_DEADDRIZZT", 3) == "0", "A missing source differs from a recorded zero death count.");
            Need(Cell(table,"SPRITE_IS_DEADC6DRIZZ2",3) == "1" && Cell(table,"DRIZZTENCOUNTER",3).StartsWith("1") &&
                Cell(table,"DRIZZTFIGHTBODHI",3).StartsWith("0") && Cell(table,"ATTACKEDDRIZZT",3) == "未記錄",
                "Base and graveyard death counts, encounter, help and hostility must stay separate.");
            Need(Cell(table, "BG1DRIZZTITEM", 3).StartsWith("1") && !Control<Label>(dialog, "DrizztRewriteWarning").Visible,
                "An unapplied choice must not appear as a draft or activate the warning.");
        });
        Need(!second.Globals.HasChanges, "Opening the Drizzt details must not create a draft.");

        Source(view, firstPath);
        InspectDrizzt(view, delegate(Form dialog, DataGridView table) {
            Need(Cell(table, "SW1H15", 2) == "未能核對", "An unconfirmed source must not be treated as evidence.");
        });
        Control<CheckBox>(view, "ConfirmInheritanceSource").Checked = true;
        second.Globals.Set("BG1DRIZZTITEM", 0);
        second.Globals.Remove("SPRITE_IS_DEADDRIZZT");
        byte[] before = second.Bytes;
        InspectDrizzt(view, delegate(Form dialog, DataGridView table) {
            Need(Control<TextBox>(dialog, "DrizztSecondSlot").Text == secondPath &&
                Cell(table, "SW1H15", 2) == "持有" && Cell(table, "CHAN06", 3) == "持有", "The two slots have different inventories.");
            Need(Cell(table,"SPRITE_IS_DEADC6DRIZZ2",3) == "1" &&
                Cell(table, "SPRITE_IS_DEADDRIZZT", 2) == "1" && Cell(table, "SPRITE_IS_DEADDRIZZT", 3).Contains("草稿 待刪除"),
                "A draft deletion must stay distinct from a zero baseline and the first-game value.");
            Need(Cell(table, "BG1DRIZZTITEM", 3).Contains("已存 1") && Cell(table, "BG1DRIZZTITEM", 3).Contains("草稿 0") &&
                Control<Label>(dialog, "DrizztRewriteWarning").Visible, "A draft zero with a held item must warn about the opening script.");
        });
        Need(second.Bytes.SequenceEqual(before) && File.ReadAllBytes(firstPath).SequenceEqual(firstBytes),
            "Details must preserve an existing draft and never write the first-game source.");

        var editedSource = (byte[])firstBytes.Clone();
        editedSource[0x18] ^= 1;
        DateTime originalStamp = File.GetLastWriteTimeUtc(firstPath);
        File.WriteAllBytes(firstPath, editedSource);
        File.SetLastWriteTimeUtc(firstPath, originalStamp);
        InspectDrizzt(view, delegate(Form dialog, DataGridView table) {
            Need(Control<TextBox>(dialog, "DrizztFirstSlot").Text.Contains("請重新選擇") &&
                Cell(table, "SW1H15", 2) == "未能核對" && Cell(table, "CHAN06", 3) == "持有",
                "The dialog must reject a stale source even if its length and timestamp match.");
        });
        Need(Control<Label>(view,"InheritanceItems").Text.Contains("重新選擇") &&
            !Control<Label>(view,"InheritanceItems").Text.Contains("SW1H15"),"Stale source retained after details");
        Need(second.Bytes.SequenceEqual(before) && File.ReadAllBytes(firstPath).SequenceEqual(editedSource),
            "Stale-source checks must preserve the existing draft and the updated source.");

        Context(view, "BG2EE", second, Path.Combine(folder, "other-target", "BALDUR.GAM"));
        second.Actors[0].Creature[0x33] = 2;
        InspectDrizzt(view, delegate(Form dialog, DataGridView table) {
            Need(Cell(table, "CHAN06", 2) == "未選一代來源" && Cell(table, "CHAN06", 3) == "未能核對",
                "Changing the target path clears the source; malformed inventory must never show an absence.");
            Need(!Control<Label>(dialog, "DrizztRewriteWarning").Visible, "Unreadable contents cannot confirm the rewrite condition.");
        });

        var unknown = SaveData.Parse(Fixture(new string[0], 0, "BG1DRIZZTITEM", 32, "SPRITE_IS_DEADDRIZZT", 0, "SPRITE_IS_DEADDRIZZT", 1));
        Context(view, "BG2EE", unknown, secondPath);
        InspectDrizzt(view, delegate(Form dialog, DataGridView table) {
            Need(Cell(table, "BG1DRIZZTITEM", 3).Contains("32") && Cell(table, "BG1DRIZZTITEM", 3).Contains("未對照") &&
                Cell(table, "SPRITE_IS_DEADDRIZZT", 3) == "無法判讀", "Unknown numeric values and unreadable records must be distinguished.");
        });

        var zero = SaveData.Parse(Fixture(new[] { "SW1H16" }, 1, "BG1DRIZZTITEM", 0));
        Context(view, "BG2EE", zero, secondPath);
        InspectDrizzt(view, delegate(Form dialog, DataGridView table) {
            Need(Cell(table, "BG1DRIZZTITEM", 3).StartsWith("0") && Cell(table, "SPRITE_IS_DEADDRIZZT", 3) == "未記錄" &&
                Control<Label>(dialog, "DrizztRewriteWarning").Visible, "A saved zero and a held item must warn, without conflating the missing death record.");
        });
        Need(!zero.Globals.HasChanges, "A warning must not resolve the zero automatically.");
        Directory.CreateDirectory(Path.GetDirectoryName(secondPath));
        File.WriteAllBytes(secondPath, zero.Bytes);
        var loaded = new SaveSession(secondPath);
        ((InheritanceView)view).TargetSession = loaded;
        Context(view,"BG2EE",loaded.Game,secondPath);
        var noItem = Fixture(new string[0],0,"BG1DRIZZTITEM",0);
        File.WriteAllBytes(secondPath,noItem);
        Control<ComboBox>(view,"DrizztChoice").SelectedIndex = 2;
        Control<Button>(view,"SetDrizzt").PerformClick();
        Need(!loaded.Game.Globals.HasChanges && Control<Label>(view,"InheritanceStatus").Text.Contains("目標已變更"),
            "Manual reunion command accepted a stale target");
        InspectDrizzt(view,(f,g) => Need(!Control<Label>(f,"DrizztRewriteWarning").Visible &&
            !Control<Button>(f,"EditDrizztRecords").Enabled && Control<TextBox>(f,"DrizztSecondSlot").Text.Contains("目標已變更"),
            "Stale slot still asserts that the party currently holds an item"));
        Need(noItem.SequenceEqual(File.ReadAllBytes(secondPath)),"Stale snapshot replaced updated target");
        ((InheritanceView)view).TargetSession = null;
    }

    static string Cell(DataGridView table, string key, int column)
    {
        return (string)table.Rows.Cast<DataGridViewRow>().Single(row => (string)row.Cells[1].Value == key).Cells[column].Value;
    }

    static void InspectDrizzt(UserControl view, Action<Form,DataGridView> check)
    {
        InspectDialog(view, "ViewDrizztDetails", "DrizztDetails", "DrizztDetailsList", check);
    }

    static void InspectItems(UserControl view, Action<Form,DataGridView> check)
    {
        InspectDialog(view, "ViewImportItems", "ImportItems", "ImportItemsList", check);
    }

    static void InspectDialog(UserControl view, string buttonName, string formName, string tableName, Action<Form,DataGridView> check)
    {
        var button = Control<Button>(view, buttonName);
        Need(button.Enabled, "The cross-game details button must be available: " + buttonName);
        Exception failure = null;
        bool opened = false;
        using (var timer = new Timer { Interval = 25 })
        {
            timer.Tick += delegate {
                var dialog = Application.OpenForms.Cast<Form>().FirstOrDefault(form => form.Modal && form.Visible);
                if (dialog == null) return;
                timer.Stop();
                opened = true;
                try
                {
                    Need(dialog.Name == formName, "Unexpected modal from " + buttonName);
                    check(dialog, Control<DataGridView>(dialog, tableName));
                }
                catch (Exception ex) { failure = ex; }
                finally { dialog.Close(); }
            };
            timer.Start();
            button.PerformClick();
        }
        if (failure != null) throw failure;
        Need(opened, "The button did not open a modal: " + buttonName);
    }

    // Optional Steam paths are read only. The resulting target bytes stay in memory.
    static void CheckCloudSlots(Type type, string sourcePath, string targetPath)
    {
        byte[] originalSource = File.ReadAllBytes(sourcePath), originalTarget = File.ReadAllBytes(targetPath);
        var source = new SaveSession(sourcePath);
        var target = new SaveSession(targetPath);
        int? expected = Read(source.Game, "NEERA_ROMANCE");
        Need(expected.HasValue, "The cloud source sample must contain NEERA_ROMANCE.");
        using (var form = new Form { Width = 880, Height = 430 })
        using (var view = (UserControl)Activator.CreateInstance(type, true))
        {
            form.Controls.Add(view);
            form.Show();
            ((InheritanceView)view).TargetSession = target;
            Context(view, "BG2EE", target.Game, targetPath);
            Source(view, sourcePath);
            var useNeera = Control<CheckBox>(view, "InheritNEERA_ROMANCE");
            Need(!Control<CheckBox>(view, "ConfirmInheritanceSource").Visible && useNeera.Enabled,
                "A recognized Steam one-game profile must be ready without manual source confirmation.");
            InspectDrizzt(view, delegate(Form dialog, DataGridView table) {
                Need(Control<TextBox>(dialog, "DrizztFirstSlot").Text == sourcePath &&
                    Control<TextBox>(dialog, "DrizztSecondSlot").Text == targetPath,
                    "Both Steam slot paths must be shown in the appropriate column.");
                foreach (var sample in new[] { source, target }.Select((session, index) => new { session, column = index + 2 }))
                {
                    int? death = Read(sample.session.Game, "SPRITE_IS_DEADDRIZZT");
                    Need(Cell(table, "SPRITE_IS_DEADDRIZZT", sample.column) == (death.HasValue ? death.Value.ToString() : "未記錄"),
                        "The Steam death counter must agree with the corresponding binary GAM slot.");
                }
            });
            Need(!target.Game.Globals.HasChanges, "Viewing Steam slots must not stage changes.");
            useNeera.Checked = true;
            Control<Button>(view, "ApplyInheritance").PerformClick();
            Need(Read(SaveData.Parse(target.Game.Bytes), "NEERA_ROMANCE") == expected &&
                originalSource.SequenceEqual(File.ReadAllBytes(sourcePath)) &&
                originalTarget.SequenceEqual(File.ReadAllBytes(targetPath)),
                "The selected real cloud source value must round-trip in memory, with both original files untouched.");
        }
        Console.WriteLine("Read-only cloud slot inheritance checks passed.");
    }
}
