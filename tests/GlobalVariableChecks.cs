using System;
using System.IO;
using System.Linq;
using System.Text;
using ThreeRealms;

// Compile with src/SaveData.cs. Optional BALDUR.GAM files are read only.
internal static class GlobalVariableChecks
{
    private const int Start = 0xB4, Row = 84;

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidDataException(message);
    }

    private static void Put(byte[] b, int at, int value)
    {
        BitConverter.GetBytes(value).CopyTo(b, at);
    }

    private static int Get(byte[] b, int at) { return BitConverter.ToInt32(b, at); }

    // Place globals before the actors to exercise relocation of both a pointer and its target.
    private static byte[] Fixture(params string[] names)
    {
        int party = Start + Row * names.Length, hero = party + 0x160;
        int npc = hero + 0x2D4, npcCre = npc + 0x160, inventory = npcCre + 20;
        int journal = inventory + 20, familiar = journal + 12, locations = familiar + 400;
        byte[] b = new byte[locations + 32];
        Encoding.ASCII.GetBytes("GAMEV2.0").CopyTo(b, 0);
        Put(b, 0x20, party); Put(b, 0x24, 1); Put(b, party + 4, hero); Put(b, party + 8, 0x2D4);
        Encoding.ASCII.GetBytes("CRE V1.0").CopyTo(b, hero);
        Put(b, 0x28, inventory); Put(b, 0x2C, 1); b[inventory] = 0xCA;
        Put(b, 0x30, npc); Put(b, 0x34, 1); Put(b, npc + 4, npcCre); Put(b, npc + 8, 20);
        b[npcCre] = 0x7A;
        Put(b, 0x38, Start); Put(b, 0x3C, names.Length);
        for (int i = 0; i < names.Length; i++)
        {
            int at = Start + i * Row;
            Encoding.ASCII.GetBytes(names[i]).CopyTo(b, at);
            b[at + 0x22] = 0x8A; b[at + 0x53] = 0xCB;
            Put(b, at + 0x28, i - 1);
        }
        Put(b, 0x48, -1); Put(b, 0x4C, 1); Put(b, 0x50, journal); b[journal] = 0xBC;
        Put(b, 0x68, familiar); Put(b, familiar + 0x48, locations + 24); Put(b, familiar + 0x4C, 1);
        Put(b, 0x6C, locations); Put(b, 0x70, 1); Put(b, 0x78, locations + 12); Put(b, 0x7C, 1);
        b[locations] = 0x12; b[locations + 12] = 0x34; b[locations + 24] = 0x56;
        return b;
    }

    private static void Edit()
    {
        byte[] input = Fixture("ChApTeR", "CONTROL");
        var save = SaveData.Parse(input);
        Check(input.SequenceEqual(save.Bytes), "Unedited roundtrip");
        var globals = save.Globals;
        Check(globals != null, "SaveData must expose editable GLOBAL rows");
        Check(globals.Find("chapter").Original == -1 && globals.Find("CONTROL").Value == 0,
            "Read signed integer and distinguish zero");
        foreach (int value in new[] { 0, Int32.MinValue, Int32.MaxValue, -1 })
        {
            globals.Set("CHAPTER", value);
            byte[] expected = (byte[])input.Clone();
            Put(expected, Start + 0x28, value);
            Check(save.Bytes.SequenceEqual(expected), "Only change the selected integer bytes");
        }
        Check(!globals.HasChanges, "Returning to the original value clears the draft");
        globals.Remove("chapter");
        Check(globals.Entries.Count() == 2 && globals.Find("chapter").Changed &&
            globals.Find("CHAPTER").Value == null, "Keep a deleted row in the draft");
        globals.Set("chapter", -1);
        Check(!globals.HasChanges && input.SequenceEqual(save.Bytes), "Set restores deleted row");
        globals.Set("Added", 0);
        globals.Set("aDDED", 2);
        Check(globals.Entries.Count() == 3 && globals.Find("added").Original == null,
            "No duplicate insert on repeated set");
        globals.Remove("chapter");
        save.Gold = 123;
        byte[] replaced = save.Bytes;
        Check(replaced.Length == input.Length && Get(replaced, 0x3C) == 2 &&
            replaced.Skip(Start).Take(Row).SequenceEqual(input.Skip(Start + Row).Take(Row)),
            "Replace one row without shifting any other section");
        var reopened = SaveData.Parse(replaced).Globals;
        Check(reopened.Find("chapter") == null && reopened.Find("Added").Value == 2,
            "Reopen combined deletion and insertion");
        globals.Revert("chapter");
        Check(save.Gold == 123 && globals.Find("added").Value == 2 && globals.HasChanges,
            "Revert only one row");
        globals.Revert("added");
        Check(globals.Find("added") == null && !globals.HasChanges, "Cancel addition");
    }

    private static void Resize(byte[] input)
    {
        var save = SaveData.Parse(input);
        Check(input.SequenceEqual(save.Bytes), "Original data preserved");
        string name = new string('A', 32);
        save.Globals.Set(name, Int32.MinValue);
        var hero = save.Actors[0];
        int heroLength = hero.Creature.Length;
        hero.Creature = hero.Creature.Concat(new byte[20]).ToArray();
        byte[] output = save.Bytes;
        Check(output.Length == input.Length + 104 && Get(output, 0x3C) == Get(input, 0x3C) + 1,
            "Grow by one GLOBAL and one item");
        int at = Get(output, 0x38) + Get(input, 0x3C) * Row;
        Check(Encoding.ASCII.GetString(output, at, 32) == name && Get(output, at + 0x20) == 0 &&
            Get(output, at + 0x28) == Int32.MinValue, "Added row bytes");
        Check(Get(output, 0x48) == Get(input, 0x48), "Preserve header sentinel");
        var reopened = SaveData.Parse(output);
        Check(reopened.Globals.Find(name).Value == Int32.MinValue &&
            reopened.Actors[0].Creature.SequenceEqual(hero.Creature), "Reopen both resized sections");
        reopened.Globals.Remove(name);
        reopened.Actors[0].Creature = hero.Creature.Take(heroLength).ToArray();
        Check(reopened.Bytes.SequenceEqual(input), "Restore every pointer and unknown byte");
    }

    private static void EmptyTable()
    {
        byte[] input = Fixture();
        Resize(input);
        Put(input, 0x38, Get(input, Start + 4));
        Resize(input);
        Put(input, 0x38, 0);
        var save = SaveData.Parse(input);
        save.Globals.Set("ONE", 1);
        save.Globals.Remove("ONE");
        Check(save.Bytes.SequenceEqual(input), "Cancel the first addition");
        save.Globals.Set("ONE", 0);
        var next = SaveData.Parse(save.Bytes);
        Check(next.Globals.Find("ONE").Value == 0, "Insert into absent table");
        next.Globals.Remove("ONE");
        Check(!SaveData.Parse(next.Bytes).Globals.Entries.Any(), "Delete the last row");
    }

    private static void Relocation()
    {
        byte[] input = Fixture("CHAPTER", "DREAM");
        var save = SaveData.Parse(input);
        save.Globals.Remove("CHAPTER");
        var hero = save.Actors[0];
        hero.Creature = hero.Creature.Concat(new byte[20]).ToArray();
        byte[] b = save.Bytes;
        Check(Get(b, 0x38) == Start && Get(b, 0x3C) == 1 && Get(b, 0x20) == Start + Row &&
            Get(b, Start + Row + 4) == Start + Row + 0x160, "Move party entry and embedded CRE");
        foreach (int field in new[] { 0x28, 0x30, 0x50, 0x68, 0x6C, 0x78 })
            Check(Get(b, field) == Get(input, field) - 64, "Adjust offsets by both size deltas");
        Check(b[Get(b, Get(b, 0x30) + 4)] == 0x7A && b[Get(b, 0x28)] == 0xCA &&
            b[Get(b, 0x50)] == 0xBC && b[Get(b, Get(b, 0x68) + 0x48)] == 0x56 &&
            b[Get(b, 0x6C)] == 0x12 && b[Get(b, 0x78)] == 0x34,
            "Retain NPC, party inventory, journal, familiar extra, stored and pocket plane locations");
    }

    private static void Reject(Action operation)
    {
        try { operation(); }
        catch (InvalidOperationException) { return; }
        throw new InvalidDataException("Unsafe operation accepted");
    }

    private static void ProtectedRows()
    {
        byte[] input = Fixture("Dupe", "dupe", "FLOAT", "VALID", "UNKNOWN");
        input[Start + Row * 2 + 0x20] = 2;
        input[Start + Row * 3 + 0x20] = 1;
        input[Start + Row * 4] = 0xFF;
        var save = SaveData.Parse(input);
        var g = save.Globals;
        Check(g.Entries.Count() == 5 && g.Find("DUPE").Original == -1 &&
            g.Entries.Count(x => !String.IsNullOrEmpty(x.ReadOnlyReason)) == 4, "Protect ambiguous rows");
        foreach (string name in new[] { null, "", " A", "A ", "A\0B", "A\nB", "中文", new string('X', 33),
            "Dupe", "float" }) Reject(() => g.Set(name, 1));
        Reject(() => g.Remove("Dupe"));
        Reject(() => g.Remove("float"));
        Check(!g.HasChanges && save.Bytes.SequenceEqual(input), "Rejected operations must preserve the draft");
        g.Set("valid", 11);
        Put(input, Start + Row * 3 + 0x28, 11);
        Check(input.SequenceEqual(save.Bytes), "Preserve read-only records and non-integer fields");
        g.Set("New", 1);
        Check(input.Skip(Start).Take(5 * Row).SequenceEqual(save.Bytes.Skip(Start).Take(5 * Row)),
            "Preserve protected rows on resize");
    }

    private static void Boundaries()
    {
        foreach (int offset in new[] { Int32.MaxValue, 0, Start + 1 })
        {
            byte[] b = Fixture("A");
            Put(b, 0x38, offset);
            try { SaveData.Parse(b); }
            catch (InvalidDataException) { continue; }
            throw new InvalidDataException("Invalid GLOBAL span accepted");
        }
        byte[] empty = Fixture();
        Put(empty, 0x38, Start + 1);
        var save = SaveData.Parse(empty);
        save.Globals.Set("ZERO", 0);
        try { byte[] ignored = save.Bytes; }
        catch (InvalidDataException) { return; }
        throw new InvalidDataException("Inserted into the middle of an actor record");
    }

    public static int Main(string[] args)
    {
        try
        {
            Edit();
            Resize(Fixture("CHAPTER", "DREAM"));
            Relocation();
            EmptyTable();
            ProtectedRows();
            Boundaries();
            foreach (string path in args) Resize(File.ReadAllBytes(path));
        }
        catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
        Console.WriteLine("PASS GLOBAL edit, draft, add/remove, resize, malformed data, and {0} GAM files", args.Length);
        return 0;
    }
}
