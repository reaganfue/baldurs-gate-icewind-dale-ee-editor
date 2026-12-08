using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace ThreeRealms
{
    internal struct WeaponDamageSettings
    {
        internal ushort BaseType { get; set; }
        internal ushort ExtraType { get; set; }
        internal int ExtraAmount { get; set; }
    }

    internal static class WeaponDamage
    {
        internal const int MaxExtraAmount = Int16.MaxValue;
        private const int BaseTypeField = 0x1C;
        private const int DamageOpcode = 12;
        private const int ResourceField = 0x14;
        // Normal opcode 12 damage uses its two parameters. Its otherwise unused
        // resource identifies the quick editor's own effect on older custom weapons.
        private static readonly byte[] Marker = Encoding.ASCII.GetBytes("TR3ONHIT");

        internal static WeaponDamageSettings Read(byte[] item, int abilityOffset)
        {
            byte[][] effects = ReadAttack(item, abilityOffset);
            int index = FindFixedDamage(effects);
            return Read(item, abilityOffset, index < 0 ? null : effects[index]);
        }

        internal static byte[] Write(byte[] item, int abilityOffset, ushort baseType, ushort extraType, int extraAmount)
        {
            if (extraAmount < 0 || extraAmount > MaxExtraAmount)
                throw new ArgumentOutOfRangeException("extraAmount", "附魔特效傷害須介於 0 到 32767。");
            if (extraAmount != 0 && !IsExtraType(extraType))
                throw new ArgumentOutOfRangeException("extraType", "這個附魔特效不支援指定的傷害類型。");

            byte[][] effects = ReadAttack(item, abilityOffset);
            int index = FindFixedDamage(effects);
            WeaponDamageSettings current = Read(item, abilityOffset, index < 0 ? null : effects[index]);
            if (baseType != current.BaseType && (baseType > 9))
                throw new ArgumentOutOfRangeException("baseType", "無法將武器改成這個基本傷害類型。");
            bool changeEffect = current.ExtraAmount != extraAmount || (extraAmount != 0 && current.ExtraType != extraType);
            if (!changeEffect && baseType == current.BaseType)
                return item;

            byte[] result = EquipmentEffects.NormalizeWearing(item);
            if (changeEffect)
            {
                var updated = new List<byte[]>(effects);
                if (extraAmount == 0)
                    updated.RemoveAt(index);
                else if (index < 0)
                    updated.Add(MakeEffect(extraType, extraAmount));
                else
                {
                    // ReadAttack already returned private copies of the 48-byte records.
                    ItemBytes.PutU32(updated[index], 4, (uint)extraAmount);
                    ItemBytes.PutU16(updated[index], 10, extraType);
                }
                result = EquipmentEffects.Write(result, updated, abilityOffset);
            }
            if (Object.ReferenceEquals(result, item))
                result = (byte[])item.Clone();
            ItemBytes.PutU16(result, abilityOffset + BaseTypeField, baseType);
            return result;
        }

        private static byte[][] ReadAttack(byte[] item, int abilityOffset)
        {
            if (abilityOffset < 0) throw new InvalidDataException("找不到有效的武器攻擊方式。");
            byte[][] effects = EquipmentEffects.Read(item, abilityOffset);
            int attackType = item[abilityOffset];
            if (item[abilityOffset + 2] != 1 || (attackType != 1 && attackType != 2 && attackType != 4))
                throw new InvalidDataException("這個物品能力不是武器攻擊。");
            return effects;
        }

        private static WeaponDamageSettings Read(byte[] item, int abilityOffset, byte[] effect)
        {
            return new WeaponDamageSettings
            {
                BaseType = (ushort)ItemBytes.U16(item, abilityOffset + BaseTypeField),
                ExtraAmount = effect == null ? 0 : (int)ItemBytes.U32(effect, 4),
                ExtraType = effect == null ? (ushort)0 : (ushort)ItemBytes.U16(effect, 10)
            };
        }

        private static int FindFixedDamage(byte[][] effects)
        {
            int match = -1;
            int rawDamageCount = 0, inherited = -1;
            for (int index = 0; index < effects.Length; index++)
            {
                byte[] effect = effects[index];
                if (ItemBytes.U16(effect, 0) != DamageOpcode) continue;
                uint amount = ItemBytes.U32(effect, 4);
                ushort type = (ushort)ItemBytes.U16(effect, 10);
                if (!Marker.SequenceEqual(new ArraySegment<byte>(effect, ResourceField, Marker.Length)))
                {
                    rawDamageCount++;
                    if (effect[2] == 2 && effect[0x0C] == 1 && ItemBytes.U16(effect, 8) == 0
                        && amount >= 1 && amount <= MaxExtraAmount && IsExtraType(type)
                        && (ItemBytes.U32(effect, 0x1C) == 0 || ItemBytes.U32(effect, 0x20) == 0))
                        inherited = index;
                    continue;
                }
                if (match >= 0 || amount < 1 || amount > MaxExtraAmount || !IsExtraType(type)
                    || !MakeEffect(type, (int)amount).SequenceEqual(effect))
                    throw new InvalidDataException("這個攻擊方式的自訂附魔特效格式不正確。");
                match = index;
            }
            return match >= 0 ? match : rawDamageCount == 1 ? inherited : -1;
        }

        internal static void UpdateMarkerAfterFieldEdit(byte[] original, byte[] edited)
        {
            if (!Marker.SequenceEqual(new ArraySegment<byte>(edited, ResourceField, Marker.Length))) return;
            if (ItemBytes.U16(original, 0) != DamageOpcode
                || !Marker.SequenceEqual(new ArraySegment<byte>(original, ResourceField, Marker.Length)))
            {
                if (ItemBytes.U16(edited, 0) == DamageOpcode)
                    throw new InvalidDataException("TR3ONHIT 是簡易附魔傷害欄位使用的識別碼。");
                return;
            }
            int amount = unchecked((int)ItemBytes.U32(edited, 4));
            ushort type = (ushort)ItemBytes.U16(edited, 10);
            if (amount >= 1 && amount <= MaxExtraAmount && IsExtraType(type)
                && edited.SequenceEqual(MakeEffect(type, amount))) return;
            // After changing its shape the effect belongs to the regular list.
            // Opcode 12 never uses this editor-only resource identifier.
            Array.Clear(edited, ResourceField, Marker.Length);
        }

        private static bool IsExtraType(ushort type)
        {
            return type <= 2048 && (type & (type - 1)) == 0;
        }

        private static byte[] MakeEffect(ushort type, int amount)
        {
            var effect = new byte[EquipmentEffects.RecordSize];
            ItemBytes.PutU16(effect, 0, DamageOpcode);
            effect[2] = 2; // 預設目標，即這次攻擊命中的角色。
            ItemBytes.PutU32(effect, 4, (uint)amount);
            ItemBytes.PutU32(effect, 8, (uint)type << 16); // Normal damage mode.
            effect[0x0C] = 1; // 立即生效。
            effect[0x0D] = 1; // 受魔法抗性影響。
            effect[0x12] = 100;
            Buffer.BlockCopy(Marker, 0, effect, ResourceField, Marker.Length);
            return effect;
        }
    }
}
