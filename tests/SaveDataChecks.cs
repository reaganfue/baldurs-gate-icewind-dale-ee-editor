using System;
using System.IO;
using System.Linq;
using ThreeRealms;

// Compile together with src/SaveData.cs. Arguments are unpacked BALDUR.GAM files;
// the checks only read the supplied paths, and make all edits on in-memory copies.
internal static class SaveDataChecks
{
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidDataException(message);
    }

    private static void Rejected(byte[] data)
    {
        try { SaveData.Parse(data); }
        catch (InvalidDataException) { return; }
        throw new InvalidDataException("Invalid GAM accepted");
    }

    private static int FindEntry(byte[] data, int order)
    {
        int start = BitConverter.ToInt32(data, 0x20), count = BitConverter.ToInt32(data, 0x24);
        for (int i = 0; i < count; i++)
        {
            int entry = start + 0x160 * i;
            if (BitConverter.ToUInt16(data, entry + 2) == order) return entry;
        }
        throw new InvalidDataException("Missing party slot");
    }

    private static void CheckFile(string path)
    {
        byte[] original = File.ReadAllBytes(path);
        SaveData save = SaveData.Load(path);
        Check(save.Bytes.SequenceEqual(original), "Initial byte-for-byte roundtrip");
        Actor hero = save.Actors[0];
        int entry = FindEntry(original, hero.PartyOrder);
        int start = BitConverter.ToInt32(original, entry + 4);
        byte[] expected = (byte[])original.Clone();
        Action<int, byte[]> patch = (at, bytes) => Buffer.BlockCopy(bytes, 0, expected, at, bytes.Length);
        save.Gold = 1234567;
        patch(0x18, BitConverter.GetBytes(1234567));
        Check(save.ReputationTenths == BitConverter.ToUInt32(original, 0x54), "Read original party reputation");
        save.ReputationTenths = 173;
        patch(0x54, BitConverter.GetBytes(173u));
        hero.Experience = 7654321;
        patch(start + 0x18, BitConverter.GetBytes(7654321));
        hero.CurrentHP = -3;
        hero.MaxHP = 321;
        patch(start + 0x24, BitConverter.GetBytes((short)-3));
        patch(start + 0x26, BitConverter.GetBytes((short)321));
        hero.Strength = 18; hero.ExStrength = 73; hero.Intelligence = 13; hero.Wisdom = 14;
        hero.Dexterity = 15; hero.Constitution = 16; hero.Charisma = 17;
        patch(start + 0x238, new byte[] { 18, 73, 13, 14, 15, 16, 17 });
        Check(save.Bytes.SequenceEqual(expected), "Edits must only change the specific field bytes");
        SaveData read = SaveData.Parse(save.Bytes);
        Check(read.Gold == 1234567 && read.ReputationTenths == 173 && read.Actors[0].CurrentHP == -3 && read.Actors[0].ExStrength == 73,
            "Reopen edited values");

        byte[] extra = { 0x3f, 0x4a, 0x81, 0x55, 0x92 };
        hero.Creature = hero.Creature.Concat(extra).ToArray();
        byte[] grown = save.Bytes;
        Check(grown.Length == expected.Length + extra.Length, "CRE expansion");
        SaveData rebuilt = SaveData.Parse(grown);
        Check(rebuilt.Actors.Count == save.Actors.Count && rebuilt.Gold == save.Gold && rebuilt.ReputationTenths == save.ReputationTenths,
            "Reopen resized GAM");
        foreach (Actor member in save.Actors)
            Check(rebuilt.Actors.Single(a => a.PartyOrder == member.PartyOrder).Creature.SequenceEqual(member.Creature),
                "Each embedded CRE preserved after relocation");
        Actor reopenedHero = rebuilt.Actors[0];
        reopenedHero.Creature = reopenedHero.Creature.Take(reopenedHero.Creature.Length - extra.Length).ToArray();
        Check(rebuilt.Bytes.SequenceEqual(expected), "Normalized pointer values and all opaque bytes must survive");

        byte[] broken = (byte[])original.Clone();
        Array.Copy(BitConverter.GetBytes((uint)original.Length), 0, broken, entry + 4, 4);
        Rejected(broken);
        broken = (byte[])original.Clone();
        Array.Copy(BitConverter.GetBytes((uint)entry), 0, broken, entry + 4, 4);
        Rejected(broken);
        broken = (byte[])original.Clone();
        Array.Copy(BitConverter.GetBytes(UInt32.MaxValue), 0, broken, 0x24, 4);
        Rejected(broken);
        Check(File.ReadAllBytes(path).SequenceEqual(original), "Test source remained unmodified");
        Console.WriteLine("{0}: {1}, {2} actors, fields and resize/restore byte-exact", Path.GetFileName(path),
            System.Text.Encoding.ASCII.GetString(original, 0, 8), save.Actors.Count);
    }

    public static int Main(string[] args)
    {
        if (args.Length == 0) return 2;
        foreach (string path in args) CheckFile(path);
        return 0;
    }
}
