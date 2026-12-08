using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace ThreeRealms
{
    internal static class ItemBytes
    {
        internal static int U16(byte[] data,int i) { return BitConverter.ToUInt16(data,i); }
        internal static uint U32(byte[] data,int i) { return BitConverter.ToUInt32(data,i); }
        internal static void PutU16(byte[] data,int i,int v) { Buffer.BlockCopy(BitConverter.GetBytes(unchecked((ushort)v)),0,data,i,2); }
        internal static void PutU32(byte[] data,int i,uint v) { Buffer.BlockCopy(BitConverter.GetBytes(v),0,data,i,4); }
    }

    internal struct EquipmentEffectCounts
    {
        internal readonly int Equipped, WeaponHit, Activated, Distinct, EquippedCapacity;

        internal EquipmentEffectCounts(int equipped, int weaponHit, int activated, int distinct, int equippedCapacity)
        {
            Equipped = equipped;
            WeaponHit = weaponHit;
            Activated = activated;
            Distinct = distinct;
            EquippedCapacity = equippedCapacity;
        }
    }

    internal static class EquipmentEffects
    {
        internal const int RecordSize = 48;
        internal const int MaxPerRange = UInt16.MaxValue;
        // Use a conservative limit for newly created per-ability effect lists.
        internal const int MaxAbilityEffects = Byte.MaxValue;
        private const int HeaderSize = 114, AbilitySize = 56, EffectsOffsetField = 0x6A;

        internal static byte[][] Read(byte[] item, int abilityOffset = -1)
        {
            var layout = new Layout(item, abilityOffset);
            var effects = new byte[layout.Selected.Count][];
            for (int i = 0; i < effects.Length; i++)
            {
                effects[i] = new byte[RecordSize];
                Buffer.BlockCopy(item, layout.Address(layout.Selected.First + i), effects[i], 0, RecordSize);
            }
            return effects;
        }

        internal static EquipmentEffectCounts Count(byte[] item)
        {
            var layout = new Layout(item, -1);
            return new EquipmentEffectCounts(layout.Selected.Count,
                CountRecords(layout.OtherRanges.Where(range => range.IsWeaponHit)),
                CountRecords(layout.OtherRanges.Where(range => !range.IsWeaponHit)),
                CountRecords(layout.OtherRanges.Concat(new[] { layout.Selected })), layout.Capacity);
        }

        internal static int GetRangeCapacity(byte[] item, int abilityOffset = -1)
        {
            return new Layout(item, abilityOffset).Capacity;
        }

        internal static byte[] NormalizeWearing(byte[] item)
        {
            if (item != null && item.Length >= HeaderSize && ItemBytes.U16(item, 0x6E) != 0
                && ItemBytes.U16(item, 0x70) != 0)
                return Write(item, Read(item));
            return item;
        }

        internal static byte[] Write(byte[] item, IEnumerable<byte[]> effects, int abilityOffset = -1)
        {
            if (effects == null) throw new ArgumentNullException("effects");
            if (abilityOffset != -1) item = NormalizeWearing(item);
            var layout = new Layout(item, abilityOffset);
            var selected = layout.Selected;
            byte[][] changed = effects.Take(Math.Max(layout.Capacity, selected.Count) + 1).ToArray();
            if (changed.Any(record => record == null || record.Length != RecordSize))
                throw new InvalidDataException("每筆 ITM 特效必須是 48 位元組。");
            bool repairWearing = abilityOffset == -1 && selected.Count != 0 && selected.First != 0;
            if (!repairWearing && changed.Length == selected.Count && changed.Select((record, i) => SameRecord(record,
                item, layout.Address(selected.First + i))).All(equal => equal))
                return item;
            if (abilityOffset != -1 && changed.Length > Math.Max(selected.Count, MaxAbilityEffects))
                throw new InvalidDataException("每個攻擊或使用能力最多可新增到 255 條特效。");
            if (changed.Length > layout.Capacity)
                throw new InvalidDataException("特效數量或索引超出 ITM 格式可儲存的範圍。");

            // Preserve any feature shared with another ability. A changed range can
            // point to its own records without rewriting the ranges that still share it.
            if (layout.Shared && changed.Length == 0)
            {
                var result = (byte[])item.Clone();
                ItemBytes.PutU16(result, selected.FirstField, 0);
                ItemBytes.PutU16(result, selected.CountField, 0);
                return result;
            }

            int first = layout.CanReplace && changed.Length <= layout.ReplacementCapacity
                ? selected.First : layout.AppendIndex;
            bool replace = layout.CanReplace && first == selected.First && changed.Length <= layout.ReplacementCapacity;
            int removed = replace ? selected.Count : 0;
            int shifted = changed.Length - removed;
            int offset = layout.Address(first);
            var output = new byte[checked(item.Length + shifted * RecordSize)];
            Buffer.BlockCopy(item, 0, output, 0, offset);
            for (int i = 0; i < changed.Length; i++)
                Buffer.BlockCopy(changed[i], 0, output, offset + i * RecordSize, RecordSize);
            int suffix = offset + removed * RecordSize;
            Buffer.BlockCopy(item, suffix, output, offset + changed.Length * RecordSize, item.Length - suffix);

            foreach (FeatureRange range in layout.OtherRanges)
                if (range.Count != 0 && range.First >= first)
                    ItemBytes.PutU16(output, range.FirstField, range.First + shifted);

            ItemBytes.PutU32(output, EffectsOffsetField, (uint)layout.EffectsStart);
            ItemBytes.PutU16(output, selected.FirstField, changed.Length != 0 ? first : 0);
            ItemBytes.PutU16(output, selected.CountField, changed.Length);
            return output;
        }

        private static bool SameRecord(byte[] record, byte[] item, int offset)
        {
            for (int i = 0; i < RecordSize; i++)
                if (record[i] != item[offset + i]) return false;
            return true;
        }

        private static int CountRecords(IEnumerable<FeatureRange> ranges)
        {
            int count = 0, end = 0;
            foreach (FeatureRange range in ranges.Where(r => r.Count != 0).OrderBy(r => r.First))
            {
                count += Math.Max(0, range.End - Math.Max(range.First, end));
                end = Math.Max(end, range.End);
            }
            return count;
        }

        private sealed class FeatureRange
        {
            internal readonly int FirstField, CountField, First, Count;
            internal readonly bool IsWeaponHit;
            internal int End { get { return First + Count; } }

            internal FeatureRange(byte[] item, int firstField, int countField, bool isWeaponHit = false)
            {
                FirstField = firstField;
                CountField = countField;
                First = ItemBytes.U16(item, firstField);
                Count = ItemBytes.U16(item, countField);
                IsWeaponHit = isWeaponHit;
            }
        }

        private sealed class Layout
        {
            internal readonly FeatureRange Selected;
            internal readonly FeatureRange[] OtherRanges;
            internal readonly int EffectsStart, AppendIndex, ReplacementCapacity, Capacity;
            internal readonly bool Shared, CanReplace;

            internal Layout(byte[] item, int abilityOffset)
            {
                if (item == null || item.Length < HeaderSize || Encoding.ASCII.GetString(item, 0, 8) != "ITM V1  ")
                    throw new InvalidDataException("物品的 ITM 標頭無效。");

                int abilities = ItemBytes.U16(item, 0x68);
                long abilitiesStart = ItemBytes.U32(item, 0x64);
                long abilitiesEnd = abilities == 0 ? HeaderSize : abilitiesStart + abilities * (long)AbilitySize;
                if (abilities != 0 && (abilitiesStart < HeaderSize || abilitiesEnd > item.Length))
                    throw new InvalidDataException("物品的攻擊或使用能力表超出 ITM 資料範圍。");
                if (abilityOffset != -1 && (abilities == 0 || abilityOffset < abilitiesStart || abilityOffset >= abilitiesEnd
                    || (abilityOffset - abilitiesStart) % AbilitySize != 0))
                    throw new InvalidDataException("找不到物品的指定攻擊或使用能力。");

                var ranges = new List<FeatureRange> { new FeatureRange(item, 0x6E, 0x70) };
                for (int i = 0; i < abilities; i++)
                {
                    int offset = (int)abilitiesStart + i * AbilitySize;
                    int type = item[offset];
                    bool weaponHit = item[offset + 2] == 1 && (type == 1 || type == 2 || type == 4);
                    ranges.Add(new FeatureRange(item, offset + 0x20, offset + 0x1E, weaponHit));
                }

                Selected = ranges[abilityOffset < 0 ? 0 : 1 + (abilityOffset - (int)abilitiesStart) / AbilitySize];
                OtherRanges = ranges.Where(range => range != Selected).ToArray();
                FeatureRange[] occupied = OtherRanges.Where(range => range.Count != 0).ToArray();
                int lastUsed = ranges.Where(range => range.Count != 0).Select(range => range.End).DefaultIfEmpty(0).Max();
                long start = ItemBytes.U32(item, EffectsOffsetField);
                bool validStart = start >= abilitiesEnd && start <= item.Length;
                if (lastUsed != 0 && (!validStart || start + lastUsed * (long)RecordSize > item.Length))
                    throw new InvalidDataException("物品的效果表超出 ITM 資料範圍。");
                EffectsStart = validStart ? (int)start : item.Length;

                bool wearing = abilityOffset < 0;
                Shared = Selected.Count != 0 && occupied.Any(range => range.First < Selected.End && range.End > Selected.First);
                CanReplace = Selected.Count != 0 && !Shared && (!wearing || Selected.First == 0);
                int lastShiftedStart = occupied.Where(range => range.First >= Selected.End)
                    .Select(range => range.First).DefaultIfEmpty(0).Max();
                ReplacementCapacity = CanReplace ? Math.Min(MaxPerRange, MaxPerRange - lastShiftedStart + Selected.Count) : 0;

                // The stock layout always places wearing effects first. Keep that prefix
                // stable even when adding the first equipped effect or editing an attack.
                AppendIndex = wearing ? 0 : lastUsed <= MaxPerRange ? lastUsed : FindInsertionAfterWearing(ranges[0], occupied);
                int lastShiftedOnInsert = occupied.Where(range => range.First >= AppendIndex)
                    .Select(range => range.First).DefaultIfEmpty(0).Max();
                int appendCapacity = AppendIndex <= MaxPerRange ? MaxPerRange - lastShiftedOnInsert : 0;
                Capacity = Math.Max(ReplacementCapacity, appendCapacity);
            }

            private static int FindInsertionAfterWearing(FeatureRange wearing, IEnumerable<FeatureRange> occupied)
            {
                int index = wearing.Count == 0 ? 0 : wearing.End;
                foreach (FeatureRange range in occupied.OrderBy(range => range.First))
                    if (range.First < index && range.End > index) index = range.End;
                return index;
            }

            internal int Address(int index) { return EffectsStart + index * RecordSize; }
        }
    }
}
