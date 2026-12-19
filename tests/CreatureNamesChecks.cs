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
    }

    private static void Installed(string root)
    {
        var catalog = ResourceCatalog.Open(root, "zh_CN");
        Check(catalog.CreatureNames("DRIZZT").SequenceEqual(new[] { "崔斯特" }), "Localized DRIZZT");
        bool sequel = GameProfile.All.Single(game => game.Id == "BG2EE").IsValidInstall(root);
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
