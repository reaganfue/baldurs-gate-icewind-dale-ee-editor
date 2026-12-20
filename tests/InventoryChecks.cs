using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using ThreeRealms;

// Build with the application sources. Optional GAM arguments are read only.
internal static class InventoryChecks
{
    static void Need(bool test, string message) { if (!test) throw new Exception(message); }
    static void D(byte[] b, int p, int x) { Buffer.BlockCopy(BitConverter.GetBytes(x), 0, b, p, 4); }
    static void W(byte[] b, int p, int x) { Buffer.BlockCopy(BitConverter.GetBytes((ushort)x), 0, b, p, 2); }
    static void Txt(byte[] b, int p, string s) { Buffer.BlockCopy(Encoding.ASCII.GetBytes(s), 0, b, p, s.Length); }
    static ItemInfo Item(string code, int type, int flags, int stack)
    {
        byte[] b = new byte[114 + 3 * 56];
        Txt(b, 0, "ITM V1  "); D(b, 0x18, flags); W(b, 0x1c, type); W(b, 0x38, stack);
        Txt(b, 0x3a, "IITEM");
        D(b, 0x64, 114); W(b, 0x68, 3);
        W(b, 114 + 34, 4); W(b, 114 + 56 + 34, 7); W(b, 114 + 112 + 34, 9);
        return new ItemInfo(code, b, "", true, null, code);
    }

    static void CustomPickup()
    {
        var template = Item("BDTROLL2", 10, 32, 1);
        var draft = ItemDesign.FromItem("BGEE", template);
        var expected = template.CopyData();
        D(expected, 0x18, 36);
        Need(!Inventory.CanAdd(template) && draft.Data.SequenceEqual(expected) &&
            Inventory.CanAdd(draft.Inspect()) && !draft.EnableBackpackPickup(),
            "Cloning a ring must add only the movable flag on the design");
        Need(ItemDescriptionNumbers.InventoryFlags(template.Flags).Single() == "攜帶旗標：不可移動／丟棄" &&
            ItemDescriptionNumbers.InventoryFlags(draft.Inspect().Flags).Single() == "攜帶旗標：可移動／丟棄" &&
            ItemDescriptionNumbers.InventoryFlags(0x11).Count() == 3, "Equipment metadata must expose original and cloned flags");
        D(draft.Data, 0x18, 32);
        Need(draft.NeedsBackpackFlag && draft.EnableBackpackPickup() && Inventory.CanAdd(draft.Inspect()),
            "A design saved by an earlier editor must be repairable");
        foreach (var protectedItem in new[] { Item("KEY",8,32,1), Item("QUEST",10,33,1),
            Item("GOLD",33,32,0), Item("BAG",58,32,1) })
        {
            var protectedDraft = ItemDesign.FromItem("BGEE", protectedItem);
            Need(protectedDraft.Data.SequenceEqual(protectedItem.CopyData()) && !Inventory.CanAdd(protectedDraft.Inspect()),
                "A protected item must not become movable: " + protectedItem.Code);
        }
    }
    static void Blocked(Action fn)
    {
        try { fn(); }
        catch (InvalidOperationException) { return; }
        catch (InvalidDataException) { return; }
        throw new Exception("Unsafe operation was accepted");
    }

    static byte[] Fixture(bool itemsBeforeSlots)
    {
        const int h = 0x2d4;
        int slots = itemsBeforeSlots ? h + 60 : h, items = itemsBeforeSlots ? h : h + 80;
        byte[] b = new byte[h + 140 + 48];
        Txt(b, 0, "CRE V1.0"); D(b, 0x2b8, slots); D(b, 0x2bc, items); D(b, 0x2c0, 3);
        D(b, 0x2c4, h + 140); D(b, 0x2c8, 1); b[b.Length-1] = 123;
        for (int i = 0; i < 38; i++) W(b, slots + 2 * i, 65535);
        W(b, slots + 2 * 21, 0); W(b, slots + 2 * 9, 1); W(b, slots + 2 * 18, 2);
        W(b, slots + 2 * 38, 0); W(b, slots + 2 * 39, 3);
        Txt(b, items, "AR03"); W(b, items + 10, 7); W(b, items + 12, 7); W(b, items + 14, 9); D(b, items + 16, 1);
        Txt(b, items + 20, "SWORD"); Txt(b, items + 40, "QUICK"); return b;
    }

    static void Synthetic(bool before)
    {
        byte[] b = Fixture(before);
        var inv = new Inventory(b);
        var arrow = Item("AR03", 5, 12, 10); var wand = Item("WAND", 35, 12, 0);
        Need(inv.FreeSpaces == 15 && inv.SlotName(9).Contains("已選用"), "Slot ordering");
        var merged = new Inventory(inv.Add(arrow, 17));
        Need(merged.Entries.Where(e => e.Code == "AR03").Select(e => e.Charge1).SequenceEqual(new[] { 10,10,4 }), "Merge and split");
        var partial = new Inventory(merged.Remove(0, arrow, 3));
        var whole = new Inventory(partial.Remove(3, arrow, 10));
        Need(whole.Entries[3].Charge1 == 4 && whole.Entries[3].Slots.Single() == 23, "Index repair");
        Need(whole.Remove(3, arrow, 4).SequenceEqual(b), "All bytes recover");
        var charged = new Inventory(inv.Add(wand, 1));
        var e1 = charged.Entries.Last();
        Need(e1.Charge1 == 4 && e1.Charge2 == 7 && e1.Charge3 == 9, "All charge defaults");
        Need(charged.Remove(e1.Index, wand, 1).SequenceEqual(b), "Non-stack charged item");
        var critical = Item("AR03", 5, 13, 10);
        Need(new Inventory(inv.Remove(0, critical, 1)).Entries[0].Charge1 == 6, "Delete part of a flagged stack");
        byte[] withoutSword = inv.Remove(1, Item("SWORD", 20, 12, 1), 1);
        var removedSword = new Inventory(withoutSword);
        int selectorAt = BitConverter.ToInt32(withoutSword, 0x2b8) + 38 * 2;
        Need(removedSword.Slots[9] == 65535 && removedSword.Slots[18] == 1 &&
            BitConverter.ToInt16(withoutSword, selectorAt) == 1000 && BitConverter.ToInt16(withoutSword, selectorAt + 2) == 0,
            "Remove a selected weapon, reset its selector, and preserve the quick item");
        Need(Inventory.UndoRemoval(withoutSword, b, withoutSword).SequenceEqual(b), "Restore weapon and selector byte-for-byte");
        byte[] statChanged = (byte[])withoutSword.Clone();
        statChanged[0x238] = 19;
        var restoredWithStat = Inventory.UndoRemoval(statChanged, b, withoutSword);
        Need(restoredWithStat[0x238] == 19 && new Inventory(restoredWithStat).Slots[9] == 1,
            "Undo keeps the current base score");
        Need(!Inventory.CanUndoRemoval(inv.Add(wand, 1), withoutSword), "Undo can't roll back unrelated item edits");
        Need(new Inventory(inv.Remove(2, Item("QUICK", 8, 0, 1), 1)).Slots[18] == 65535,
            "Remove a quick-slot key without movable or droppable flags");
        Need(new Inventory(inv.Remove(0, null, 1)).Entries.All(e => e.Code != "AR03"), "Remove an uncatalogued row as a whole");
        Need(new Inventory(inv.Remove(0, Item("OTHER", 5, 12, 15), 1)).Entries.All(e => e.Code != "AR03"),
            "Ignore unrelated catalog charge interpretation");
        Blocked(delegate { inv.Add(arrow, 200); });
        Need(!Inventory.CanAdd(Item("BAG", 58, 12, 1)) && !Inventory.CanAdd(Item("GOLD", 33, 12, 1)), "Special item protection");
        Need(new Inventory(b).Entries[0].Charge1 == 7, "Failed batch leaves original intact");
        byte[] malformed = (byte[])b.Clone(); D(malformed, 0x2b8, BitConverter.ToInt32(malformed, 0x2bc));
        Blocked(delegate { new Inventory(malformed); });
        byte[] empty = new byte[0x2d4 + 80];
        Txt(empty, 0, "CRE V1.0"); D(empty, 0x2b8, 0x2d4); D(empty, 0x2bc, 0x2d4);
        for (int s = 0; s < 38; s++) W(empty, 0x2d4 + 2*s, 65535);
        var first = new Inventory(new Inventory(empty).Add(wand, 1));
        Need(first.Entries.Single().Slots.Single() == 21 && first.Remove(0, wand, 1).SequenceEqual(empty), "Empty inventory before slots");
        D(empty, 0x2bc, 0);
        Need(new Inventory(new Inventory(empty).Add(wand, 1)).Entries.Count == 1, "Zero offset and empty inventory");
        foreach (int offset in new[] {0, -1, empty.Length, 0x2d5})
        {
            // Preserve both null sentinels and the legal end-of-file offset.
            D(empty,0x2bc,offset);
            D(empty,0x2c4,offset);
            empty[0x33] = (byte)(offset==-1 || offset==empty.Length ? 1 : 0);
            const int party = 0xb4, at = party + 0x160;
            var gam = new byte[at + empty.Length];
            Txt(gam,0,"GAMEV2.0"); D(gam,0x20,party); D(gam,0x24,1);
            D(gam,party+4,at); D(gam,party+8,empty.Length);
            Buffer.BlockCopy(empty,0,gam,at,empty.Length);
            var save = SaveData.Parse(gam);
            var actor = save.Actors.Single();
            actor.Creature = new ActorBonuses(actor.Creature).Set(ActorBonus.Damage,9);
            Need(new ActorBonuses(SaveData.Parse(save.Bytes).Actors.Single().Creature).Get(ActorBonus.Damage)==9,
                "Active bonus lost its effect data");
            actor.Creature = new ActorBonuses(actor.Creature).Set(ActorBonus.Damage,0);
            Need(gam.SequenceEqual(save.Bytes),"Empty effect header changed after add/remove: "+offset);
            actor.Creature = new Inventory(actor.Creature).Add(wand,1);
            Need(new Inventory(SaveData.Parse(save.Bytes).Actors.Single().Creature).Entries.Single().Code==wand.Code,
                "Nonempty inventory must keep its item offset");
            actor.Creature = new Inventory(actor.Creature).Remove(0,wand,1);
            Need(gam.SequenceEqual(save.Bytes),"Empty inventory pointer changed after add/remove: "+offset);
        }
    }

    static void ClearanceAndReload()
    {
        const int partyStart = 0xb4, recordSize = 0x160;
        byte[] first = Fixture(true), second = Fixture(false);
        int itemTable = BitConverter.ToInt32(first, 0x2bc);
        int slots = BitConverter.ToInt32(first, 0x2b8);
        W(first, slots + 2 * 13, 0);
        W(first, slots + 2 * 38, -24);
        W(first, itemTable + 8, 27);
        D(first, itemTable + 16, 8);
        byte[] gam = new byte[partyStart + 2 * recordSize + first.Length + second.Length];
        Txt(gam,0,"GAMEV2.0"); D(gam,0x20,partyStart); D(gam,0x24,2);
        int creatureAt = partyStart + 2 * recordSize;
        for (int i = 0; i < 2; i++)
        {
            int entry=partyStart+i*recordSize;
            byte[] creature=i==0 ? first : second;
            W(gam,entry+2,i); D(gam,entry+4,creatureAt); D(gam,entry+8,creature.Length);
            W(gam,entry+0x8c,11); W(gam,entry+0x94,2);
            W(gam,entry+0x8e,36); W(gam,entry+0x96,1);
            W(gam,entry+0xb4,15); W(gam,entry+0xba,1);
            Buffer.BlockCopy(creature,0,gam,creatureAt,creature.Length);
            creatureAt+=creature.Length;
        }
        SaveData save=SaveData.Parse(gam);
        Actor hero=save.Actors[0];
        var before=new Inventory(hero.Creature);
        byte[] noLauncher=before.Remove(1,null,1);
        Need(BitConverter.ToInt16(noLauncher,BitConverter.ToInt32(noLauncher,0x2b8)+76)==1000
            && new Inventory(noLauncher).Slots[13]==0,"Removing the active ammo's launcher resets the selector");
        var protectedBag=Item("AR03",58,1,1);
        hero.Creature=before.Remove(0,protectedBag,1);
        hero.ClearedInventorySlots |= before.Entries[0].ScriptSlotMask;
        var noAmmo=new Inventory(hero.Creature);
        Need(noAmmo.Slots[13]==65535 && noAmmo.Slots[21]==65535,"Clear every reference to a protected, expiring multi-slot item");
        hero.Creature=noAmmo.Remove(1,null,1);
        hero.ClearedInventorySlots |= noAmmo.Entries[1].ScriptSlotMask;
        byte[] output=save.Bytes;
        var loaded=SaveData.Parse(output);
        Need(loaded.Actors[0].Creature.SequenceEqual(hero.Creature) && loaded.Actors[1].Creature.SequenceEqual(second),
            "Save and reopen after deleting two items; preserve other actor");
        Need(BitConverter.ToUInt16(output,partyStart+0x8c)==10 && BitConverter.ToUInt16(output,partyStart+0x94)==0,
            "Clear matching quick-weapon slot and ability");
        Need(BitConverter.ToUInt16(output,partyStart+0x8e)==36 && BitConverter.ToUInt16(output,partyStart+0x96)==1,
            "Preserve another quick-weapon assignment");
        Need(BitConverter.ToUInt16(output,partyStart+0xb4)==65535 && BitConverter.ToUInt16(output,partyStart+0xba)==65535,
            "Clear matching quick-item assignment and ability");
        Need(BitConverter.ToUInt16(output,partyStart+recordSize+0x8c)==11 &&
            BitConverter.ToUInt16(output,partyStart+recordSize+0xb4)==15,"Preserve other actor's quick assignments");
    }

    public static int Main(string[] args)
    {
        Synthetic(true); Synthetic(false);
        ClearanceAndReload();
        CustomPickup();
        var token = Item("TST!INV", 35, 12, 0);
        int members = 0, tested = 0, entries = 0;
        foreach (string path in args)
        {
            byte[] original = File.ReadAllBytes(path);
            SaveData save = SaveData.Parse(original);
            foreach (Actor actor in save.Actors)
            {
                int order = save.Actors.IndexOf(actor);
                var inv = new Inventory(actor.Creature); members++; entries += inv.Entries.Count;
                if (inv.FreeSpaces == 0) continue;
                int n = inv.Entries.Count; actor.Creature = inv.Add(token, 1);
                var again = SaveData.Parse(save.Bytes);
                var changed = new Inventory(again.Actors[order].Creature);
                Need(changed.Entries[n].Code == token.Code, "Real GAM reopened");
                actor.Creature = changed.Remove(n, token, 1);
                if (n > 0) Need(original.SequenceEqual(save.Bytes), "Real GAM insert/remove roundtrip");
                tested++;
            }
        }
        Console.WriteLine("PASS synthetic slot orders, unrestricted removal, undo, quick references, stacking and charge defaults; " +
            args.Length + " GAM, " + members + " characters, " + entries + " inventory records, " + tested + " insert/remove roundtrips");
        return 0;
    }
}
