using System;
using System.IO;
using System.Linq;
using System.Text;
using ThreeRealms;

internal static class BonusChecks
{
    static void Assert(bool pass, string failure)
    {
        if (!pass) throw new InvalidDataException(failure);
    }

    static int Field(byte[] data, int at) { return BitConverter.ToInt32(data, at); }
    static void Edit(Actor actor, ActorBonus kind, int amount)
    {
        actor.Creature = new ActorBonuses(actor.Creature).Set(kind, amount);
    }

    static ItemInfo TestItem()
    {
        byte[] itm = new byte[114];
        Encoding.ASCII.GetBytes("ITM V1  ").CopyTo(itm, 0);
        itm[0x18] = 4;
        return new ItemInfo("QABONUS", itm, "", true, null, "Test");
    }

    static void VerifyFile(string path)
    {
        byte[] original = File.ReadAllBytes(path);
        SaveData save = SaveData.Parse(original);
        Actor hero = save.Actors[0];
        byte[] before = hero.Creature;
        int oldStart = Field(before, 0x2C4), oldCount = Field(before, 0x2C8);
        ActorBonus[] kinds = (ActorBonus[])Enum.GetValues(typeof(ActorBonus));
        int[] opcodes = { 44, 15, 10, 19, 49, 6, 22, 73 };
        for (int i = 0; i < kinds.Length; i++) Edit(hero, kinds[i], i + 1);
        byte[] grown = hero.Creature;
        Assert(grown.Length == before.Length + 8 * 264 && Field(grown, 0x2C8) == oldCount + 8, "effect count");
        Assert(before.Skip(oldStart).Take(oldCount * 264).SequenceEqual(grown.Skip(Field(grown, 0x2C4)).Take(oldCount * 264)),
            "all original effects and their relative order must be byte-identical");
        for (int i = 0; i < 8; i++)
        {
            int offset = Field(grown, 0x2C4) + (oldCount + i) * 264;
            Assert(Field(grown, offset + 8) == opcodes[i] && Field(grown, offset + 12) == 1 &&
                Field(grown, offset + 0x14) == i + 1 && Field(grown, offset + 0x18) == 0 &&
                BitConverter.ToUInt16(grown, offset + 0x1C) == 9 && BitConverter.ToUInt16(grown, offset + 0x24) == 100 &&
                Encoding.ASCII.GetString(grown, offset + 0x8C, 8) == "TR3BONUS", "encoded EFF");
        }
        var reopened = SaveData.Parse(save.Bytes);
        hero = reopened.Actors[0];
        var values = new ActorBonuses(hero.Creature);
        for (int i = 0; i < kinds.Length; i++) Assert(values.Get(kinds[i]) == i + 1, "readback");
        Edit(hero, ActorBonus.Strength, 12);
        Assert(Field(hero.Creature, 0x2C8) == oldCount + 8, "update must replace existing bonus");
        foreach (var kind in kinds) Edit(hero, kind, 0);
        Assert(reopened.Bytes.SequenceEqual(original), "removing added effects must restore entire GAM byte-for-byte");

        Actor bag = reopened.Actors.FirstOrDefault(a => new Inventory(a.Creature).FreeSpaces > 0);
        if (bag != null)
        {
            ItemInfo item = TestItem();
            Edit(bag, ActorBonus.Damage, 11);
            bag.Creature = new Inventory(bag.Creature).Add(item, 1);
            Assert(new ActorBonuses(bag.Creature).Get(ActorBonus.Damage) == 11, "bag resize preserved bonus");
            Edit(bag, ActorBonus.Wisdom, 9);
            var inv = new Inventory(bag.Creature);
            var entry = inv.Entries.Single(e => e.Code == item.Code);
            bag.Creature = inv.Remove(entry.Index, item, 1);
            Edit(bag, ActorBonus.Damage, 0);
            Edit(bag, ActorBonus.Wisdom, 0);
            Assert(reopened.Bytes.SequenceEqual(original), "inventory with bonus operations must fully restore GAM");
        }
        Console.WriteLine("{0}: all eight effects and roundtrip verified; inventory integration {1}",
            Path.GetFileName(path), bag == null ? "skipped (all slots full)" : "verified");
    }

    public static int Main(string[] files)
    {
        if (files.Length == 0) return 2;
        foreach (string file in files) VerifyFile(file);
        return 0;
    }
}
