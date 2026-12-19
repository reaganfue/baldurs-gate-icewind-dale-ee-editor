using System;
using System.IO;
using System.Linq;
using System.Text;
using ThreeRealms;

// Compile with the application sources. Optional BG:EE/BG2:EE installations are read only.
internal static class CreatureNamesChecks
{
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidDataException(message);
    }

    private static byte[] Creature(string script, int name, int fallback = -1)
    {
        var data = new byte[0x2D4];
        Encoding.ASCII.GetBytes("CRE V1.0").CopyTo(data, 0);
        BitConverter.GetBytes(name).CopyTo(data, 8);
        BitConverter.GetBytes(fallback).CopyTo(data, 12);
        Encoding.ASCII.GetBytes(script).CopyTo(data, 0x280);
        return data;
    }

    private static void WriteDialog(string path)
    {
        var rows = new[] { "", "甲", "乙", "<NO TEXT>", "過期名稱" }.Select(Encoding.UTF8.GetBytes).ToArray();
        using (var w = new BinaryWriter(File.Create(path)))
        {
            w.Write(Encoding.ASCII.GetBytes("TLK V1  "));
            w.Write((ushort)0); w.Write(rows.Length); w.Write(18 + 26 * rows.Length);
            int start = 0;
            foreach (var row in rows)
            {
                w.Write((ushort)1); w.Write(new byte[16]); w.Write(start); w.Write(row.Length);
                start += row.Length;
            }
            foreach (var row in rows) w.Write(row);
        }
    }

    private static void WriteArchive(string root)
    {
        byte[] data = Creature("Group", 1);
        using (var w = new BinaryWriter(File.Create(Path.Combine(root, "test.bif"))))
        {
            w.Write(Encoding.ASCII.GetBytes("BIFFV1  "));
            w.Write(1); w.Write(0); w.Write(20);
            w.Write(0); w.Write(36); w.Write(data.Length); w.Write(0x3F1);
            w.Write(data);
        }
        using (var w = new BinaryWriter(File.Create(Path.Combine(root, "chitin.key"))))
        {
            w.Write(Encoding.ASCII.GetBytes("KEY V1  "));
            w.Write(1); w.Write(1); w.Write(24); w.Write(36);
            w.Write(36 + data.Length); w.Write(50); w.Write((ushort)8); w.Write((ushort)0);
            w.Write(Encoding.ASCII.GetBytes("RESOURCE")); w.Write((ushort)0x3F1); w.Write(0);
            w.Write(Encoding.ASCII.GetBytes("test.bif"));
        }
    }

    private static void Synthetic(string root)
    {
        var folder = Directory.CreateDirectory(Path.Combine(root, "override")).FullName;
        var locale = Directory.CreateDirectory(Path.Combine(root, "lang", "zh_TW")).FullName;
        var translated = Directory.CreateDirectory(Path.Combine(locale, "override")).FullName;
        WriteDialog(Path.Combine(locale, "dialog.tlk"));
        WriteArchive(root);
        File.WriteAllBytes(Path.Combine(folder, "second.cre"), Creature("gRoUp", 3, 2));
        File.WriteAllBytes(Path.Combine(folder, "third.cre"), Creature("GROUP", 2));
        File.WriteAllBytes(Path.Combine(folder, "same.cre"), Creature("Twin", 1));
        File.WriteAllBytes(Path.Combine(folder, "hero.cre"), Creature("DrIzZt", 1));
        File.WriteAllBytes(Path.Combine(folder, "unnamed.cre"), Creature("NoName", 3));
        File.WriteAllBytes(Path.Combine(folder, "empty.cre"), Creature("", 2));
        File.WriteAllBytes(Path.Combine(folder, "none.cre"), Creature("None", 2));
        var lossy = Creature("MODX",2);
        lossy[0x283] = 0xe9;
        File.WriteAllBytes(Path.Combine(folder,"lossy.cre"),lossy);
        File.WriteAllBytes(Path.Combine(folder,"spaces.cre"),Creature(" MOD ",2));
        File.WriteAllBytes(Path.Combine(folder, "update.cre"), Creature("Old", 4));
        File.WriteAllBytes(Path.Combine(translated, "update.cre"), Creature(new string('A', 32), 2));
        File.WriteAllBytes(Path.Combine(folder, "short.cre"), Creature("Older", 4));
        File.WriteAllBytes(Path.Combine(translated, "short.cre"), Creature("Hidden", 1).Take(16).ToArray());
        File.WriteAllBytes(Path.Combine(folder, "broken.cre"), Creature("Invalid", 4));
        File.WriteAllBytes(Path.Combine(translated, "broken.cre"), new byte[1]);
        var catalog = new ResourceCatalog(root, "zh_TW");
        Check(catalog.CreatureNames("MOD?").Length==0 && catalog.CreatureNames("MOD").Length==0 &&
            catalog.EffectCreatures["lossy"]=="乙","Lossy or trimmed death code proposed for editing");
        Check(catalog.EffectCreatures["RESOURCE"] == "甲" && catalog.EffectCreatures["short"] == "甲" &&
            catalog.EffectCreatures["unnamed"] == "" && !catalog.EffectCreatures.ContainsKey("broken"),
            "Retain existing effect resource behavior for valid, short, unnamed and invalid creatures");
        var names = catalog.CreatureNames("group");
        Check(names.Length == 2 && names.Contains("甲") && names.Contains("乙"),
            "Resolve archive and loose aliases, with short name fallback and no duplicates");
        Check(catalog.CreatureNames(new string('a', 32)).Single() == "乙", "Read the entire fixed-width script name");
        foreach (string key in new[] { null, "", " ", "NONE", "NoName", "RESOURCE", "Old", "Older", "Hidden", "Invalid" })
            Check(catalog.CreatureNames(key).Length == 0, "Unexpected name for " + key);
        string triggers=String.Concat(new[]{"Ghost","gRoUp","DRIZZT","GLOBALkeeppLot","GLOBALNewQuest","GLOBALnewQUEST"}.Select(
            key=>"TR\n"+(key.StartsWith("GLOBAL") ? 16399 : 16465)+" 0 0 0 0 \""+key+"\" \"\" OB\n0 0 0 0 0 0 0 0 0 0 0 0 \"\"OB\nTR\n"));
        File.WriteAllText(Path.Combine(folder,"mod.bcs"),"SC\nCR\nCO\n"+triggers+"CO\nRS\nRS\nCR\nSC\n",Encoding.ASCII);
        var index=WorldReferences.Load(root,"zh_TW");
        Check(index.Details("SPRITE_IS_DEADGHOST").Length==1 && index.Sources("SPRITE_IS_DEADGHOST").Length==0,
            "Missing script-only death fixture");
        var found=DiscoveryCandidate.Collect("BG2EE",catalog,index);
        Check(found.Where(x=>!x.Person).Single().Id=="NEWQUEST","Known event leaked or repeated variable");
        var group=found.Single(x=>x.Id=="GROUP");
        Check(group.Title.Contains("甲") && group.Title.Contains("乙") && group.Files.Length==4 &&
            group.Files.Contains("RESOURCE.CRE") && group.Files.Contains("mod.bcs"),"Lost an alias or death source "+group.Title+" "+String.Join(" ",group.Files));
        Check(found.Single(x=>x.Id=="TWIN").Title.Contains("甲") &&
            found.Single(x=>x.Id=="GHOST").Files.Single()=="mod.bcs" &&
            found.Single(x=>x.Id=="NONAME").Files.Single()=="UNNAMED.CRE" &&
            found.Single(x=>x.Id==new string('A',32)).Files.Single()=="UPDATE.CRE" &&
            found.Count(x=>x.Person)==5 && !catalog.CreatureScripts.Contains("NoName"),
            "Same title, unknown name, override, known portrait or script-only death");
        Console.WriteLine("PASS discovery aliases, overrides, script-only death, same names, known entries, no edit promotion");

        // Same display name, distinct IDs. A death check may have no direct GLOBAL source.
        byte[] text=Encoding.ASCII.GetBytes("Dead(\"group\")\nGlobal(\"NEWQUEST\",\"GLOBAL\",1)");
        using(var writer=new BinaryWriter(File.Create(Path.Combine(folder,"visit.dlg"))))
        {
            writer.Write(Encoding.ASCII.GetBytes("DLG V1.0"));
            foreach(int field in new[]{0,52,0,52,52,1,60,0,60,0,0,60,text.Length}) writer.Write(field);
            writer.Write(text);
        }
        index=WorldReferences.Load(root,"zh_TW");
        var progress=new GlobalVariables(new byte[0],0,0);
        progress.Set("SPRITE_IS_DEADGROUP",0);
        progress.Set("SPRITE_IS_DEADGHOST",1);
        using(var dialog=new StoryDiscovery(System.Drawing.SystemFonts.MessageBoxFont,"BG2EE",catalog,index,progress))
        {
            var source=dialog.Controls.Find("DiscoverySource",true).OfType<System.Windows.Forms.ComboBox>().SingleOrDefault();
            Check(source!=null,"Missing candidate source filter");
            var list=(System.Windows.Forms.ListBox)dialog.Controls.Find("DiscoveryList",true).Single();
            var query=(System.Windows.Forms.TextBox)dialog.Controls.Find("DiscoverySearch",true).Single();
            var detail=(System.Windows.Forms.TextBox)dialog.Controls.Find("DiscoveryDetail",true).Single();
            Func<string> ids=()=>String.Join(",",list.Items.Cast<DiscoveryCandidate>().Select(c=>c.Id));
            query.Text="甲";
            Check(ids()=="GROUP,TWIN","Same-name candidates missing");
            source.SelectedItem="目前僅見生物檔";
            Check(ids()=="TWIN" && detail.Text.Contains("SAME.CRE") && detail.Text.Contains("目前僅見生物檔"),"Wrong CRE-only evidence");
            source.SelectedItem="全部來源";
            Check(ids()=="GROUP,TWIN" && ((DiscoveryCandidate)list.SelectedItem).Id=="TWIN","Lost selected ID after clearing");
            source.SelectedItem="有對話引用";
            Check(ids()=="GROUP" && detail.Text.Contains("有對話引用") && detail.Text.Contains("有腳本引用") &&
                detail.Text.Contains("visit.dlg") && detail.Text.Contains("mod.bcs"),"Lost overlap or supporting sources");
            query.Clear();
            Check(ids()=="NEWQUEST,GROUP","Incorrect dialogue-only result "+ids());
            var recorded=(System.Windows.Forms.CheckBox)dialog.Controls.Find("DiscoveryRecorded",true).Single();
            var kind=(System.Windows.Forms.ComboBox)dialog.Controls.Find("DiscoveryKind",true).Single();
            recorded.Checked=true;
            Check(ids()=="GROUP","Recorded zero or unrecorded story misclassified");
            kind.SelectedItem="人物代號";
            query.Text="甲";
            Check(ids()=="GROUP" && detail.Text.Contains("草稿 0"),"Missing recorded NPC with matching title and dialogue");
            query.Clear();
            recorded.Checked=false;
            kind.SelectedIndex=0;
            source.SelectedItem="有腳本引用";
            Check(ids()=="NEWQUEST,GHOST,GROUP","Missing script-only death or repeated candidate "+ids());
            query.Text="同名不存在";
            Check(list.Items.Count==0 && detail.Text=="","Stale empty result");
        }
        Console.WriteLine("PASS source overlap, same-name CRE only, script-only death and preserved selection");
    }

    private static void Installed(string root)
    {
        var catalog = ResourceCatalog.Open(root, "zh_CN");
        string game=GameProfile.All[1].IsValidInstall(root) ? "BG2EE" : "BGEE";
        var index=WorldReferences.Load(root,"zh_CN");
        var candidates=DiscoveryCandidate.Collect(game,catalog,index);
        var flags=candidates.Where(x=>!x.Person).ToArray();
        Check(!flags.Any(x=>x.Id=="BD_ARKION_QUEST" || x.Id=="HELPARKION" || x.Id=="JERMIENJOB") &&
            new[]{"BD_CUTSCENE_BREAKABLE","ACH_GRANDMASTER"}.All(id=>flags.Any(x=>x.Id==id && x.HasScript)),
            "Guide events and unconfirmed script flags must stay separate in "+game);
        Check(!candidates.Any(x=>x.Files.Length==0 || (x.Person && x.Id=="DRIZZT")) &&
            candidates.Any(x=>!x.Person && x.Files.Any(f=>f.EndsWith(".DLG")) && x.Files.Any(f=>f.EndsWith(".BCS"))),
            "Missing installation sources, or Drizzt listed as unreviewed");
        Console.WriteLine("PASS {0} story={1} actors={2} incomplete={3}",game,candidates.Count(x=>!x.Person),
            candidates.Count(x=>x.Person),index.Incomplete);
        Check(catalog.CreatureNames("DRIZZT").SequenceEqual(new[] { "崔斯特" }), "Localized DRIZZT");
        bool sequel = game=="BG2EE";
        string code = sequel ? "NobleOrder" : "Ogre";
        var names = catalog.CreatureNames(code);
        Check(names.Length > 1 && names.All(SpellPicker.HasText) && names.Distinct().Count() == names.Length,
            "Return all distinct localized titles sharing " + code);
        Console.WriteLine("PASS zh_CN DRIZZT and {0} ({1} different names)", code, names.Length);
    }

    public static int Main(string[] args)
    {
        string root = Path.Combine(Path.GetTempPath(), "ThreeRealms-Creatures-" + Guid.NewGuid().ToString("N"));
        try
        {
            Synthetic(root);
            Console.WriteLine("PASS CRE archive, script aliases, translations, overrides and effect names");
            foreach (string path in args) Installed(path);
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }
}
