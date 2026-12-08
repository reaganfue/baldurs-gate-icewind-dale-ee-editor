using System;
using System.Collections.Generic;
using System.Linq;

namespace ThreeRealms
{
    internal sealed class WeaponStrikeTemplate
    {
        internal readonly string Label, Source, Help;
        internal readonly int DefaultChance, Duration;

        private readonly byte[] record;

        internal WeaponStrikeTemplate(string label, string source, string help, int defaultChance, int duration,
            int opcode, int power, int resistance, int parameter1 = 0, int parameter2 = 0,
            int diceThrown = 0, int diceSides = 0, uint saveMask = 0, int timing = -1)
        {
            Label = label;
            Source = source;
            Help = help;
            DefaultChance = defaultChance;
            Duration = duration;
            record = new byte[EquipmentEffects.RecordSize];
            ItemBytes.PutU16(record, 0, opcode);
            record[2] = 2;
            record[3] = (byte)power;
            ItemBytes.PutU32(record, 4, unchecked((uint)parameter1));
            ItemBytes.PutU32(record, 8, unchecked((uint)parameter2));
            record[0x0C] = (byte)(timing >= 0 ? timing : duration == 0 ? 1 : 0);
            record[0x0D] = (byte)resistance;
            ItemBytes.PutU32(record, 0x1C, (uint)diceThrown);
            ItemBytes.PutU32(record, 0x20, (uint)diceSides);
            ItemBytes.PutU32(record, 0x24, saveMask);
        }

        internal byte[] CreateEffect(int chance, int duration)
        {
            byte[] result = (byte[])record.Clone();
            WriteChanceAndDuration(result, chance, duration);
            return result;
        }

        internal void WriteChanceAndDuration(byte[] effect, int chance, int duration)
        {
            if (chance < 1 || chance > WeaponStrikeEffects.MaximumChance)
                throw new ArgumentOutOfRangeException("chance", "觸發機率須介於 1% 至 100%。");
            if (Duration == 0 ? duration != 0 : duration < 1 || duration > WeaponStrikeEffects.MaximumDuration)
                throw new ArgumentOutOfRangeException("duration", "持續時間須符合所選的打擊觸發效果。");
            // EE rolls 0..99, and both bounds are inclusive. 100/0 in stock is
            // equivalent to 99/0, while 0/0 still triggers on a roll of zero.
            effect[0x12] = (byte)(chance - 1);
            effect[0x13] = 0;
            ItemBytes.PutU32(effect, 0x0E, (uint)duration);
        }

        internal bool Matches(byte[] effect)
        {
            uint duration = ItemBytes.U32(effect, 0x0E);
            if (Duration == 0 ? duration != 0 : duration == 0 || duration > WeaponStrikeEffects.MaximumDuration)
                return false;
            // Stock records sometimes contain unused data after a NUL resref.
            // Compare the actual resref and preserve the raw bytes on existing items.
            for (int i = 0; i < record.Length; i++)
            {
                if ((i >= 0x0E && i <= 0x13) || (i >= 0x15 && i < 0x1C))
                    continue;
                if (effect[i] != record[i])
                    return false;
            }
            return true;
        }

        public override string ToString() { return Label; }
    }

    internal sealed class WeaponStrikeEffect
    {
        internal readonly int Chance, Duration;
        internal readonly string Label, Target;
        internal readonly WeaponStrikeTemplate Template;
        internal readonly bool CanEdit;

        internal WeaponStrikeEffect(int chance, int duration, string label,
            string target, WeaponStrikeTemplate template, bool canEdit)
        {
            Chance = chance;
            Duration = duration;
            Label = label;
            Target = target;
            Template = template;
            CanEdit = canEdit;
        }
    }

    internal static class WeaponStrikeEffects
    {
        internal const int MaximumChance = 100, MaximumDuration = UInt16.MaxValue;

        // EE opcodes for the timed on-hit status presets. Resource names are not shared across games.
        internal static readonly IReadOnlyList<WeaponStrikeTemplate> Templates = Array.AsReadOnly(new[]
        {
            new WeaponStrikeTemplate("恐懼", "Opcode 24", "暫時使目標陷入恐懼。", 25, 6, 24, 0, 1),
            new WeaponStrikeTemplate("暈眩", "Opcode 45", "暫時使目標無法行動。", 25, 6, 45, 0, 1),
            new WeaponStrikeTemplate("失明", "Opcode 74", "暫時使目標失明。", 25, 6, 74, 0, 1),
            new WeaponStrikeTemplate("中毒（每秒 1 點）", "Opcode 25", "每秒 1 點毒素傷害，可透過死亡豁免抵抗。", 25, 6, 25, 0, 1, 1, 2, saveMask: 4),
            new WeaponStrikeTemplate("降低力量（−1）", "Opcode 44", "暫時降低目標 1 點力量。", 25, 6, 44, 0, 1, -1),
            new WeaponStrikeTemplate("睡眠", "Opcode 39", "使目標暫時入睡。", 25, 6, 39, 0, 1)
        });
        internal static WeaponStrikeEffect ReadEffect(byte[] effect)
        {
            if (effect == null || effect.Length != EquipmentEffects.RecordSize) return null;
            int opcode = ItemBytes.U16(effect, 0);
            if (opcode == 12)
                return null; // WeaponDamage owns the fixed-damage editor.
            WeaponStrikeTemplate template = Templates.FirstOrDefault(candidate => candidate.Matches(effect));
            int chance = Math.Max(0, Math.Min(99, (int)effect[0x12]) - effect[0x13] + 1);
            uint duration = effect[0x0C] == 0 ? ItemBytes.U32(effect, 0x0E) : 0;
            return new WeaponStrikeEffect(chance, duration <= Int32.MaxValue ? (int)duration : 0,
                template != null ? template.Label : OriginalLabel(opcode),
                DescribeTarget(effect[2]), template, template != null && effect[0x12] <= MaximumChance && effect[0x13] == 0);
        }

        private static string DescribeTarget(byte target)
        {
            switch (target)
            {
                case 1: return "攻擊者";
                case 2: return "命中目標";
                case 9: return "命中後的攻擊者";
                default: return "原有目標（代碼 " + target + "）";
            }
        }

        private static string OriginalLabel(int opcode)
        {
            switch (opcode)
            {
                case 9: return "顏色閃光";
                case 13: return "即死";
                case 24: return "恐懼";
                case 25: return "中毒";
                case 39: return "睡眠";
                case 44: return "力量變化";
                case 45: return "暈眩";
                case 74: return "失明";
                case 109: return "麻痺";
                case 128: return "混亂";
                case 146:
                case 148: return "施放法術";
                case 383: return "吸取生命";
                default: return "原有特效（代碼 " + opcode + "）";
            }
        }
    }
}
