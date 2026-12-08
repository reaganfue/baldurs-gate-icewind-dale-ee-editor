using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ThreeRealms
{
    internal enum ActorBonus { Strength, Dexterity, Constitution, Intelligence, Wisdom, Charisma, Luck, Damage }

    // CRE V1.0 contains EFF V2 bodies (264 bytes) without the external 8-byte file header.
    internal sealed class ActorBonuses
    {
        private const int EffectStart = 0x2C4, EffectCount = 0x2C8, Stride = 264;
        private const int Opcode = 8, Target = 12, Amount = 0x14, ModifierType = 0x18;
        private const int Timing = 0x1C, Probability = 0x24, SourceResref = 0x8C;
        private static readonly byte[] Tag = Encoding.ASCII.GetBytes("TR3BONUS");
        private static readonly int[] Opcodes = {44, 15, 10, 19, 49, 6, 22, 73};
        private static readonly int[] Pointers = {0x2A0, 0x2A8, 0x2B0, 0x2B8, 0x2BC};
        private readonly byte[] data;
        private readonly int count, start;

        internal ActorBonuses(byte[] creature)
        {
            // Inventory validates bounds and overlap of every CRE section, including effects.
            new Inventory(creature);
            data = creature;
            count = BitConverter.ToInt32(data, EffectCount);
            if (data[0x33] == 0 && count > 0)
                throw new InvalidDataException("這名隊員已有舊格式效果，加成欄僅支援新版效果表。");
            start = count == 0 ? data.Length : BitConverter.ToInt32(data, EffectStart);
        }

        internal static int Maximum(ActorBonus kind) { return kind == ActorBonus.Damage ? 100 : 25; }

        private bool IsManaged(int offset, ActorBonus kind)
        {
            if (BitConverter.ToInt32(data, offset + Opcode) != Opcodes[(int)kind] ||
                BitConverter.ToInt32(data, offset + Target) != 1 ||
                BitConverter.ToUInt16(data, offset + Timing) != 9 ||
                BitConverter.ToInt32(data, offset + ModifierType) != 0) return false;
            for (int i = 0; i < Tag.Length; i++)
                if (data[offset + SourceResref + i] != Tag[i]) return false;
            return true;
        }

        internal int Get(ActorBonus kind)
        {
            long total = 0;
            for (int i = 0; i < count; i++)
            {
                int offset = start + i * Stride;
                if (IsManaged(offset, kind)) total += BitConverter.ToInt32(data, offset + Amount);
            }
            if (total < Int32.MinValue || total > Int32.MaxValue)
                throw new InvalidDataException("存檔內同一項加值的合計超出可編輯範圍。");
            return (int)total;
        }

        private static void SetInt(byte[] bytes, int at, int value)
        {
            Buffer.BlockCopy(BitConverter.GetBytes(value), 0, bytes, at, 4);
        }

        private static byte[] NewEffect(ActorBonus kind, int value)
        {
            var entry = new byte[Stride];
            SetInt(entry, Opcode, Opcodes[(int)kind]);
            SetInt(entry, Target, 1);
            SetInt(entry, Amount, value);
            // Timing 9 persists after death without folding the modifier into the base stat.
            entry[Timing] = 9;
            entry[Probability] = 100;
            Buffer.BlockCopy(Tag, 0, entry, SourceResref, Tag.Length);
            return entry;
        }

        // All changes are to a new byte array. Caller swaps it in after validation.
        internal byte[] Set(ActorBonus kind, int value)
        {
            if (value == Get(kind)) return data;
            if (value < 0 || value > Maximum(kind)) throw new ArgumentOutOfRangeException("value");
            var records = new List<byte[]>();
            bool seen = false;
            for (int i = 0; i < count; i++)
            {
                int offset = start + i * Stride;
                bool own = IsManaged(offset, kind);
                if (own && (seen || value == 0)) continue;
                var entry = new byte[Stride];
                Buffer.BlockCopy(data, offset, entry, 0, Stride);
                if (own)
                {
                    SetInt(entry, Amount, value);
                    seen = true;
                }
                records.Add(entry);
            }
            if (!seen && value != 0) records.Add(NewEffect(kind, value));

            int oldEnd = start + count * Stride;
            int delta = checked((records.Count - count) * Stride);
            var next = new byte[checked(data.Length + delta)];
            Buffer.BlockCopy(data, 0, next, 0, start);
            int dest = start;
            foreach (byte[] record in records)
            {
                Buffer.BlockCopy(record, 0, next, dest, Stride);
                dest += Stride;
            }
            Buffer.BlockCopy(data, oldEnd, next, dest, data.Length - oldEnd);
            next[0x33] = 1;
            SetInt(next, EffectCount, records.Count);
            SetInt(next, EffectStart, start);
            foreach (int field in Pointers)
            {
                int p = BitConverter.ToInt32(data, field);
                if (p == -1 || p == 0) continue;
                if (p >= oldEnd) SetInt(next, field, checked(p + delta));
                else if (delta != 0 && p > start) throw new InvalidDataException("效果資料內含其他區段的指標。");
            }
            new Inventory(next);
            return next;
        }
    }
}
