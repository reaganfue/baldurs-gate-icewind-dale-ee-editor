using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace ThreeRealms
{
    internal sealed class InventoryEntry
    {
        internal int Index, Expiration, Charge1, Charge2, Charge3;
        internal uint Flags;
        internal string Code;
        internal readonly List<int> Slots = new List<int>();

        internal bool InSingleBackpackSlot
        {
            get { return Slots.Count == 1 && Inventory.IsBackpack(Slots[0]); }
        }

        internal ulong ScriptSlotMask
        {
            get { return Slots.Aggregate(0UL, (mask, slot) => mask | (1UL << Inventory.ScriptSlot(slot))); }
        }
    }

    // CRE V1.0: 38 item references followed by the selected weapon and its ability.
    // The last two words are selectors, not indices into the item table.
    internal sealed class Inventory
    {
        const int Header = 0x2d4, SlotField = 0x2b8, ItemsField = 0x2bc, CountField = 0x2c0;
        const int SlotCount = 38, Empty = 65535, EntrySize = 20, FistSelector = 1000;
        const int FirstSectionField = 0x2a0;
        static readonly int[] ScriptSlotIds = {
            6, 1, 9, 5, 7, 8, 0, 2, 3,
            35, 36, 37, 38, 11, 12, 13, 14, 4,
            15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34
        };
        static readonly int[] Pointers = { 0x2a0, 0x2a8, 0x2b0, SlotField, 0x2c4 };
        static readonly string[] Worn = { "頭部", "盔甲", "盾牌／副手", "手套", "左戒", "右戒", "項鍊", "腰帶", "靴子" };
        readonly byte[] data;
        readonly int itemsOffset, slotsOffset, selected;
        readonly List<Tuple<int, int>> ranges = new List<Tuple<int, int>>();
        internal readonly List<InventoryEntry> Entries = new List<InventoryEntry>();
        internal readonly int[] Slots = new int[SlotCount];

        internal Inventory(byte[] creature)
        {
            if (creature == null || creature.Length < Header || Encoding.ASCII.GetString(creature, 0, 8) != "CRE V1.0")
                throw new InvalidDataException("此角色的物品欄格式無法辨識。");
            data = creature;
            if (data[0x33] > 1) throw new InvalidDataException("此角色的效果資料格式無法辨識。");
            Table(0x2a0, U32(0x2a4), 12);
            Table(0x2a8, U32(0x2ac), 16);
            Table(0x2b0, U32(0x2b4), 12);
            Table(0x2c4, U32(0x2c8), data[0x33] == 0 ? 48 : 264);
            slotsOffset = Table(SlotField, SlotCount + 2, 2);
            uint count = U32(CountField);
            if (count > Empty) throw new InvalidDataException("角色的物品筆數超出索引範圍。");
            itemsOffset = Table(ItemsField, count, EntrySize);
            for (int i = 0; i < count; i++)
            {
                int o = itemsOffset + i * EntrySize;
                Entries.Add(new InventoryEntry { Index = i,
                    Code = Encoding.ASCII.GetString(data, o, 8).TrimEnd('\0'),
                    Expiration = Word(o + 8), Charge1 = Word(o + 10), Charge2 = Word(o + 12),
                    Charge3 = Word(o + 14), Flags = U32(o + 16) });
            }
            for (int slot = 0; slot < SlotCount; slot++)
            {
                int index = Word(slotsOffset + 2 * slot);
                if (index != Empty && index >= Entries.Count)
                    throw new InvalidDataException("角色物品欄指向不存在的物品。");
                Slots[slot] = index;
                if (index != Empty) Entries[index].Slots.Add(slot);
            }
            int selector = BitConverter.ToInt16(data, slotsOffset + SlotCount * 2);
            selected = PhysicalSlot(selector + 35);
        }

        int Table(int field, uint count, int stride)
        {
            uint pointer = U32(field);
            if (!HasPointer(pointer) && count == 0) return 0;
            long end = (long)pointer + (long)count * stride;
            if (pointer < Header || end > data.Length)
                throw new InvalidDataException("角色資料的區段超出檔案範圍。");
            if (count == 0) return (int)pointer;
            if (ranges.Any(r => pointer < r.Item2 && end > r.Item1))
                throw new InvalidDataException("角色的物品、法術或效果區段重疊。");
            ranges.Add(Tuple.Create((int)pointer, (int)end));
            return (int)pointer;
        }

        static bool HasPointer(uint p) { return p != 0 && p != uint.MaxValue; }
        int Word(int p) { return BitConverter.ToUInt16(data, p); }
        uint U32(int p) { return BitConverter.ToUInt32(data, p); }
        static void PutWord(byte[] b, int p, int v) { b[p] = (byte)v; b[p + 1] = (byte)(v >> 8); }
        static void PutInt(byte[] b, int p, int v) { Buffer.BlockCopy(BitConverter.GetBytes(v), 0, b, p, 4); }
        internal static bool IsBackpack(int slot) { return slot >= 21 && slot <= 36; }
        internal static int ScriptSlot(int physicalSlot) { return ScriptSlotIds[physicalSlot]; }
        private static int PhysicalSlot(int scriptSlot) { return Array.IndexOf(ScriptSlotIds, scriptSlot); }
        internal string SlotName(int slot)
        {
            if (slot < 0) return "未指派";
            if (slot < 9) return Worn[slot];
            if (slot <= 12) return "武器 " + (slot - 8) + (slot == selected ? "（已選用）" : "");
            if (slot <= 16) return "彈藥 " + (slot - 12) + (slot == selected ? "（已選用）" : "");
            if (slot == 17) return "披風";
            if (slot <= 20) return "快捷 " + (slot - 17);
            if (IsBackpack(slot)) return "背包 " + (slot - 20);
            return "魔法武器";
        }

        internal int FreeSpaces { get { return Enumerable.Range(21, 16).Count(s => Slots[s] == Empty); } }
        internal bool IsCurrent(byte[] creature) { return ReferenceEquals(creature, data); }
        static bool IsContainer(ItemInfo item)
        {
            return item.ItemType == 0x24 || item.ItemType == 0x3a;
        }

        internal const uint MovableFlag = 0x04;

        internal static bool CanAdd(ItemInfo item)
        {
            if (item == null || !item.HasDisplayName || (item.Flags & MovableFlag) == 0 || item.ItemType == 0x21 || IsContainer(item))
                return false;
            return !string.IsNullOrEmpty(item.Code) && item.Code.Length <= 8 &&
                item.Code.All(c => c > 32 && c < 127 && c != '/' && c != '\\');
        }

        internal static int RemovalQuantity(InventoryEntry entry, ItemInfo definition)
        {
            // For unfamiliar items, the first usage field might hold charges.
            return definition != null && definition.StackLimit > 1 &&
                string.Equals(definition.Code, entry.Code, StringComparison.OrdinalIgnoreCase)
                ? Math.Max(1, entry.Charge1) : 1;
        }

        static int Charges(ItemInfo item, int field)
        {
            int[] values = item.Charges;
            return values == null || values.Length <= field ? 0 : Math.Min(65535, Math.Max(0, values[field]));
        }

        internal byte[] Add(ItemInfo item, int quantity)
        {
            if (!CanAdd(item)) throw new InvalidOperationException("此項目無法加入一般背包。");
            if (quantity < 1) throw new ArgumentOutOfRangeException("quantity");
            int limit = Math.Max(1, Math.Min(65535, item.StackLimit)), remaining = quantity;
            byte[] candidate = (byte[])data.Clone();
            // Merge only newly identified, permanent stacks with identical charge data.
            if (limit > 1)
            {
                foreach (InventoryEntry e in Entries)
                {
                    if (!e.InSingleBackpackSlot || !string.Equals(e.Code, item.Code, StringComparison.OrdinalIgnoreCase) ||
                        e.Expiration != 0 || e.Flags != 1 || e.Charge1 < 1 || e.Charge1 >= limit ||
                        e.Charge2 != Charges(item, 1) || e.Charge3 != Charges(item, 2)) continue;
                    int added = Math.Min(remaining, limit - e.Charge1);
                    PutWord(candidate, itemsOffset + e.Index * EntrySize + 10, e.Charge1 + added);
                    remaining -= added;
                    if (remaining == 0) return candidate;
                }
            }
            int needed = 1 + (remaining - 1) / limit;
            if (needed > FreeSpaces || Entries.Count + (long)needed > Empty)
                throw new InvalidOperationException("一般背包空間不足，這次加入的物品未寫入。");
            // An empty table may point into another section or have no offset at all.
            int start = itemsOffset;
            if (Entries.Count == 0 && (start == 0 || ranges.Any(r => start > r.Item1 && start < r.Item2)))
                start = data.Length;
            int insert = start + Entries.Count * EntrySize;
            byte[] result = Splice(candidate, insert, 0, needed * EntrySize, start, Entries.Count + needed);
            int slotBase = BitConverter.ToInt32(result, SlotField);
            int index = Entries.Count;
            foreach (int slot in Enumerable.Range(21, 16).Where(s => Slots[s] == Empty).Take(needed))
            {
                int n = Math.Min(remaining, limit), p = start + index * EntrySize;
                byte[] code = Encoding.ASCII.GetBytes(item.Code);
                Buffer.BlockCopy(code, 0, result, p, code.Length);
                PutWord(result, p + 10, limit > 1 ? n : Charges(item, 0));
                PutWord(result, p + 12, Charges(item, 1));
                PutWord(result, p + 14, Charges(item, 2));
                PutInt(result, p + 16, 1);
                PutWord(result, slotBase + 2 * slot, index++);
                remaining -= n;
            }
            new Inventory(result);
            return result;
        }

        internal byte[] Remove(int index, ItemInfo item, int quantity)
        {
            if (index < 0 || index >= Entries.Count) throw new InvalidOperationException("請重新選取物品。");
            InventoryEntry e = Entries[index];
            int available = RemovalQuantity(e, item);
            if (quantity < 1 || quantity > available) throw new ArgumentOutOfRangeException("quantity");
            int at = itemsOffset + index * EntrySize;
            if (quantity < available)
            {
                byte[] partial = (byte[])data.Clone();
                PutWord(partial, at + 10, available - quantity);
                return partial;
            }
            byte[] result = Splice(data, at, EntrySize, 0, itemsOffset, Entries.Count - 1);
            int slotBase = BitConverter.ToInt32(result, SlotField);
            for (int slot = 0; slot < SlotCount; slot++)
            {
                int previous = Slots[slot];
                if (previous != Empty && previous >= index)
                    PutWord(result, slotBase + 2 * slot, previous == index ? Empty : previous - 1);
            }
            bool selectedAmmo = selected >= 13 && selected <= 16;
            bool removedLauncher = selectedAmmo && e.Slots.Any(slot => slot >= 9 && slot <= 12);
            if (e.Slots.Contains(selected) || removedLauncher)
            {
                int selector = slotBase + SlotCount * 2;
                PutWord(result, selector, FistSelector);
                PutWord(result, selector + 2, 0);
            }
            new Inventory(result);
            return result;
        }

        internal static bool CanUndoRemoval(byte[] current, byte[] after)
        {
            if (current.Length != after.Length) return false;
            if (ReferenceEquals(current, after)) return true;
            for (int i = FirstSectionField; i < current.Length; i++)
                if (current[i] != after[i]) return false;
            return true;
        }

        internal static byte[] UndoRemoval(byte[] current, byte[] before, byte[] after)
        {
            if (!CanUndoRemoval(current, after))
                throw new InvalidOperationException("背包已有其他變更。");
            var restored = (byte[])before.Clone();
            // Base scores and identity fields can change while the deletion is pending.
            Buffer.BlockCopy(current, 0, restored, 0, FirstSectionField);
            return restored;
        }

        byte[] Splice(byte[] source, int at, int remove, int insert, int start, int count)
        {
            int oldEnd = at + remove, delta = insert - remove;
            byte[] result = new byte[checked(source.Length + delta)];
            Buffer.BlockCopy(source, 0, result, 0, at);
            Buffer.BlockCopy(source, oldEnd, result, at + insert, source.Length - oldEnd);
            PutInt(result, ItemsField, start);
            PutInt(result, CountField, count);
            foreach (int field in Pointers)
            {
                uint offset = U32(field);
                if (!HasPointer(offset)) continue;
                if (offset >= oldEnd) PutInt(result, field, checked((int)offset + delta));
                else if (offset > at) throw new InvalidDataException("其他資料指向待移除的物品，無法安全寫入。");
            }
            return result;
        }
    }
}
