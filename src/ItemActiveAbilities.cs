using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ThreeRealms
{
    internal sealed class ItemActiveAbility
    {
        internal readonly int Index, Offset;
        internal readonly string Icon;
        internal readonly byte Target;
        internal readonly ushort Charges, Depletion;
        internal readonly byte[][] Effects;

        internal ItemActiveAbility(byte[] item, int index, int offset)
        {
            Index = index;
            Offset = offset;
            Icon = Encoding.ASCII.GetString(item, offset + 4, 8).Split('\0')[0].TrimEnd();
            Target = item[offset + 0x0c];
            Charges = (ushort)ItemBytes.U16(item, offset + 0x22);
            Depletion = (ushort)ItemBytes.U16(item, offset + 0x24);
            Effects = EquipmentEffects.Read(item, offset);
        }

        internal bool IsDonor
        {
            get
            {
                return (Target == 1 || Target == 3 || Target == 4 || Target == 5 || Target == 7)
                    && Icon.Length != 0 && Effects.Length > 0 && Effects.Length <= EquipmentEffects.MaxAbilityEffects;
            }
        }
    }

    internal static class ItemActiveAbilities
    {
        internal const int ChargeSlots = 3;
        internal const int MaxCharges = Int16.MaxValue;
        private const int HeaderSize = 114, AbilitySize = 56;
        private const int AbilityOffsetField = 0x64, CountField = 0x68, EffectsOffsetField = 0x6a;

        internal static ItemActiveAbility[] Read(byte[] item)
        {
            var layout = new Layout(item);
            var abilities = new List<ItemActiveAbility>();
            for (int i = 0; i < layout.Count; i++)
            {
                int offset = layout.Offset(i);
                if (IsActive(item, offset))
                    abilities.Add(new ItemActiveAbility(item, i, offset));
            }
            return abilities.ToArray();
        }

        internal static bool CanAdd(byte[] item)
        {
            var layout = new Layout(item);
            return IsNonStackable(item) && FindOpenIndex(item, layout) >= 0;
        }

        internal static bool CanEdit(byte[] item, int index)
        {
            return CanEdit(item, new Layout(item), index);
        }

        internal static bool CanRemove(byte[] item, int index)
        {
            var layout = new Layout(item);
            return CanEdit(item, layout, index) && index == layout.Count - 1;
        }

        internal static byte[] Add(byte[] item, byte[] donor, int donorIndex)
        {
            ItemRequirements.ValidateHeader(item);
            if (!IsNonStackable(item)) throw new InvalidDataException("可堆疊物品共用數量與使用次數欄位。");
            item = EquipmentEffects.NormalizeWearing(item);
            var layout = new Layout(item);
            int index = FindOpenIndex(item, layout);
            if (index < 0) throw new InvalidDataException("這件物品的前三個能力欄位已滿。");
            ItemActiveAbility ability = ReadDonor(donor, donorIndex);

            int offset = layout.Offset(index);
            if (index == layout.Count)
            {
                var result = new byte[checked(item.Length + AbilitySize)];
                Buffer.BlockCopy(item, 0, result, 0, offset);
                Buffer.BlockCopy(item, offset, result, offset + AbilitySize, item.Length - offset);
                ItemBytes.PutU32(result, AbilityOffsetField, (uint)layout.Start);
                ItemBytes.PutU16(result, CountField, layout.Count + 1);
                uint effects = ItemBytes.U32(item, EffectsOffsetField);
                if (effects >= offset && effects <= item.Length)
                    ItemBytes.PutU32(result, EffectsOffsetField, effects + AbilitySize);
                item = result;
            }

            return Install(item, offset, donor, ability);
        }

        internal static byte[] Replace(byte[] item, int index, byte[] donor, int donorIndex)
        {
            var layout = new Layout(item);
            if (!CanEdit(item, layout, index)) throw new InvalidDataException("這個能力欄位不能替換。");
            return Install(item, layout.Offset(index), donor, ReadDonor(donor, donorIndex));
        }

        private static ItemActiveAbility ReadDonor(byte[] donor, int index)
        {
            var layout = new Layout(donor);
            if (index < 0 || index >= layout.Count || !IsActive(donor, layout.Offset(index)))
                throw new InvalidDataException("範本沒有指定的主動技能。");
            var ability = new ItemActiveAbility(donor, index, layout.Offset(index));
            if (!ability.IsDonor) throw new InvalidDataException("此範本技能的目標、圖示或效果不適合移植。");
            return ability;
        }

        private static byte[] Install(byte[] item, int offset, byte[] donor, ItemActiveAbility ability)
        {
            byte[] result = EquipmentEffects.Write(item, ability.Effects, offset);
            if (ReferenceEquals(result, item)) result = (byte[])result.Clone();
            int first = ItemBytes.U16(result, offset + 0x20);
            Buffer.BlockCopy(donor, ability.Offset, result, offset, AbilitySize);
            ItemBytes.PutU16(result, offset + 0x1e, ability.Effects.Length);
            ItemBytes.PutU16(result, offset + 0x20, first);
            // Existing saves can have zero charges in the slot. A new spell
            // is unlimited by default and does not consume the wearable host.
            ItemBytes.PutU16(result, offset + 0x22, 0);
            ItemBytes.PutU16(result, offset + 0x24, 0);
            return result;
        }

        internal static byte[] SetActivation(byte[] item, int index, int charges, int depletion)
        {
            var layout = new Layout(item);
            if (!CanEdit(item, layout, index)) throw new InvalidDataException("這個能力的使用次數不能獨立編輯。");
            int offset = layout.Offset(index);
            int originalCharges = ItemBytes.U16(item, offset + 0x22);
            int originalDepletion = ItemBytes.U16(item, offset + 0x24);
            if (charges == originalCharges && depletion == originalDepletion) return item;
            if (charges != originalCharges && (charges < 0 || charges > MaxCharges))
                throw new ArgumentOutOfRangeException("charges", "使用次數須介於 0 到 32767。");
            if (depletion != 0 && depletion != 1 && depletion != 3 && depletion != originalDepletion)
                throw new ArgumentOutOfRangeException("depletion", "只可設定用完後保留或消耗裝備。");
            var result = (byte[])item.Clone();
            ItemBytes.PutU16(result, offset + 0x22, charges);
            ItemBytes.PutU16(result, offset + 0x24, depletion);
            return result;
        }

        internal static byte[] Remove(byte[] item, int index)
        {
            var layout = new Layout(item);
            if (!CanEdit(item, layout, index) || index != layout.Count - 1)
                throw new InvalidDataException("只能移除最後一個主動技能，以保留其他能力的存檔欄位。");

            int offset = layout.Offset(index);
            byte[] cleared = EquipmentEffects.Write(item, new byte[0][], offset);
            var result = new byte[cleared.Length - AbilitySize];
            Buffer.BlockCopy(cleared, 0, result, 0, offset);
            Buffer.BlockCopy(cleared, offset + AbilitySize, result, offset, result.Length - offset);
            ItemBytes.PutU16(result, CountField, layout.Count - 1);
            ItemBytes.PutU32(result, EffectsOffsetField, ItemBytes.U32(cleared, EffectsOffsetField) - AbilitySize);
            return result;
        }

        private static bool IsNonStackable(byte[] item)
        {
            return ItemBytes.U16(item, 0x38) <= 1;
        }

        private static bool CanEdit(byte[] item, Layout layout, int index)
        {
            return IsNonStackable(item) && index >= 0 && index < layout.Count && index < ChargeSlots
                && IsActive(item, layout.Offset(index));
        }

        private static bool IsActive(byte[] item, int offset)
        {
            return item[offset] == 3 && item[offset + 2] == 3 && ItemBytes.U16(item, offset + 0x1e) != 0;
        }

        private static int FindOpenIndex(byte[] item, Layout layout)
        {
            for (int i = 0; i < Math.Min(layout.Count, ChargeSlots); i++)
            {
                int offset = layout.Offset(i);
                // Uncharged, effect-free self-use headers are present in stock passive equipment.
                if (item[offset] == 3 && item[offset + 2] == 3 && item[offset + 0x0c] == 5
                    && ItemBytes.U16(item, offset + 0x1e) == 0 && ItemBytes.U16(item, offset + 0x22) == 0)
                    return i;
            }
            return layout.Count < ChargeSlots ? layout.Count : -1;
        }

        private sealed class Layout
        {
            internal readonly int Count, Start;

            internal Layout(byte[] item)
            {
                ItemRequirements.ValidateHeader(item);
                Count = ItemBytes.U16(item, CountField);
                uint offset = ItemBytes.U32(item, AbilityOffsetField);
                if (Count != 0 && (offset < HeaderSize || offset + (long)Count * AbilitySize > item.Length))
                    throw new InvalidDataException("物品的能力表超出 ITM 資料範圍。");
                Start = Count == 0 ? HeaderSize : (int)offset;
            }

            internal int Offset(int index) { return Start + index * AbilitySize; }
        }
    }
}
