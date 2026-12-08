using System;
using System.Globalization;
using System.Linq;

namespace ThreeRealms
{
    internal sealed class EquipmentEffectOption
    {
        internal const int RecordSize = 48;
        internal readonly int Opcode, Minimum, Maximum, SuggestedAmount;
        internal readonly string Label;
        private readonly uint parameter;
        private readonly bool isHit, percentage, absolute;

        internal EquipmentEffectOption(int opcode, uint parameter, string label, int minimum, int maximum,
            bool isHit = false, bool percentage = false, bool absolute = false, int suggestedAmount = 1)
        {
            Opcode = opcode;
            this.parameter = parameter;
            Label = label;
            Minimum = minimum;
            Maximum = maximum;
            this.isHit = isHit;
            this.percentage = percentage;
            this.absolute = absolute;
            SuggestedAmount = suggestedAmount;
        }

        internal bool Matches(byte[] effect)
        {
            if (!Identifies(effect)
                || effect[2] != (isHit ? 2 : 1) || effect[0x0C] != (isHit ? 1 : 2)
                || effect[0x12] != 100 || effect[0x13] != 0
                || (!isHit && ItemBytes.U32(effect, 0x24) != 0) || ItemBytes.U32(effect, 0x2C) != 0)
                return false;

            // Stock fixed damage and maximum HP can contain an unused die size (for example DAG3 and WRING).
            if ((isHit || Opcode == 18) && ItemBytes.U32(effect, 0x1C) != 0 && ItemBytes.U32(effect, 0x20) != 0)
                return false;
            int amount = ReadAmount(effect);
            return amount >= Minimum && amount <= Maximum;
        }

        internal bool Identifies(byte[] effect)
        {
            return effect != null && effect.Length == RecordSize && ItemBytes.U16(effect, 0) == Opcode
                && ItemBytes.U32(effect, 8) == parameter;
        }

        internal int ReadAmount(byte[] effect)
        {
            return unchecked((int)ItemBytes.U32(effect, 4));
        }

        internal byte[] WriteAmount(byte[] effect, int amount)
        {
            if (!Matches(effect)) throw new ArgumentException("這條效果的格式不支援編輯數值。", "effect");
            ValidateAmount(amount);
            var result = (byte[])effect.Clone();
            ItemBytes.PutU32(result, 4, unchecked((uint)amount));
            return result;
        }

        internal byte[] Create(int amount)
        {
            ValidateAmount(amount);
            var effect = new byte[RecordSize];
            ItemBytes.PutU16(effect, 0, Opcode);
            effect[2] = (byte)(isHit ? 2 : 1);
            ItemBytes.PutU32(effect, 4, unchecked((uint)amount));
            ItemBytes.PutU32(effect, 8, parameter);
            effect[0x0C] = (byte)(isHit ? 1 : 2);
            effect[0x0D] = (byte)(isHit ? 1 : 0);
            effect[0x12] = 100;
            return effect;
        }

        internal string FormatAmount(int amount)
        {
            return amount.ToString(absolute ? "0" : "+0;-0;0", CultureInfo.InvariantCulture)
                + (percentage ? "%" : "");
        }

        internal string Help
        {
            get
            {
                string range = "可輸入 " + Minimum + " 至 " + Maximum + (percentage ? "%" : "") + "。";
                if (isHit) return "這個攻擊方式命中時，額外造成指定點數的傷害。" + range;
                if (Opcode == 66) return "穿戴時改變角色外觀透明度。" + range;
                if (absolute) return "穿戴時直接設定「" + Label + "」。" + range;
                return "穿戴時套用「" + Label + "」。正數增加，負數減少。" + range;
            }
        }

        private void ValidateAmount(int amount)
        {
            if (amount < Minimum || amount > Maximum)
                throw new ArgumentOutOfRangeException("amount", Label + "須介於 " + Minimum + " 到 " + Maximum + "。");
        }

        public override string ToString() { return Label; }
    }

    internal static class EquipmentEffectOptions
    {
        private static readonly EquipmentEffectOption GeneralAc = Ac(0, "防禦等級（AC）加值");
        private static readonly EquipmentEffectOption BaseAc = new EquipmentEffectOption(0, 16,
            "基礎防禦等級（AC）", -20, 20, absolute: true, suggestedAmount: 8);
        private static readonly EquipmentEffectOption[] Attack =
        {
            Stat(54, "穿戴命中加值（THAC0）"), Stat(73, "穿戴傷害加值")
        };
        private static readonly EquipmentEffectOption[] ArmorClass =
        {
            GeneralAc, BaseAc, Ac(1, "對鈍擊的防禦加值"), Ac(2, "對投射的防禦加值"),
            Ac(4, "對穿刺的防禦加值"), Ac(8, "對揮砍的防禦加值")
        };
        private static readonly EquipmentEffectOption[] PhysicalResistance =
        {
            Resistance(86, "揮砍抗性"), Resistance(87, "鈍擊抗性"),
            Resistance(88, "穿刺抗性"), Resistance(89, "投射抗性")
        };
        private static readonly EquipmentEffectOption[] ElementalResistance =
        {
            Resistance(30, "火焰抗性"), Resistance(28, "冰冷抗性"),
            Resistance(29, "電擊抗性"), Resistance(27, "酸蝕抗性")
        };
        private static readonly EquipmentEffectOption[] MagicResistance =
        {
            Resistance(166, "法術抗力"), Resistance(31, "魔法傷害抗性")
        };
        private static readonly EquipmentEffectOption[] SavingThrows =
        {
            Stat(33, "死亡豁免加值"), Stat(34, "魔杖豁免加值"), Stat(35, "石化／變形豁免加值"),
            Stat(36, "吐息豁免加值"), Stat(37, "法術豁免加值")
        };
        private static readonly EquipmentEffectOption Strength = Stat(44, "力量加值");
        private static readonly EquipmentEffectOption Dexterity = Stat(15, "敏捷加值");
        private static readonly EquipmentEffectOption Constitution = Stat(10, "體質加值");
        private static readonly EquipmentEffectOption Intelligence = Stat(19, "智力加值");
        private static readonly EquipmentEffectOption Wisdom = Stat(49, "智慧加值");
        private static readonly EquipmentEffectOption Charisma = Stat(6, "魅力加值");
        private static readonly EquipmentEffectOption Lore = Stat(21, "知識加值");
        private static readonly EquipmentEffectOption Luck = Stat(22, "幸運加值");
        private static readonly EquipmentEffectOption Stealth = Stat(59, "潛行加值");
        // Mode 3 changes only maximum HP, as used by the original WRING.
        private static readonly EquipmentEffectOption MaxHp = new EquipmentEffectOption(18, 3,
            "最大生命值加值", -999, 999, suggestedAmount: 5);
        private static readonly EquipmentEffectOption Transparency = new EquipmentEffectOption(66, 0,
            "外觀透明度（純視覺）", 0, 255, absolute: true, suggestedAmount: 75);

        private static readonly EquipmentEffectOption[] Weapon = Attack.Concat(new[]
            { Strength, Dexterity, Luck, GeneralAc }).Concat(PhysicalResistance).Concat(ElementalResistance).ToArray();
        private static readonly EquipmentEffectOption[] Armor = ArmorClass.Concat(PhysicalResistance)
            .Concat(ElementalResistance).Concat(MagicResistance).Concat(SavingThrows)
            .Concat(new[] { Constitution, MaxHp }).ToArray();
        private static readonly EquipmentEffectOption[] Ring = new[]
            { GeneralAc, Strength, Dexterity, Constitution, Intelligence, Wisdom, Charisma, Luck, Stealth, Transparency, MaxHp }
            .Concat(SavingThrows).Concat(MagicResistance).ToArray();
        private static readonly EquipmentEffectOption[] Amulet = new[]
            { GeneralAc, Wisdom, Intelligence, Charisma, Constitution, Lore, MaxHp }
            .Concat(SavingThrows).Concat(MagicResistance).Concat(ElementalResistance).ToArray();
        private static readonly EquipmentEffectOption[] Hit =
        {
            Damage(8, "火焰"), Damage(2, "冰冷"), Damage(4, "電擊"), Damage(1, "酸蝕"),
            Damage(32, "毒素"), Damage(64, "魔法"), Damage(0, "鈍擊"), Damage(16, "穿刺"),
            Damage(256, "揮砍"), Damage(128, "投射"), Damage(512, "魔法火焰"),
            Damage(1024, "魔法冰冷"), Damage(2048, "非致命")
        };
        private static readonly EquipmentEffectOption[] All = Weapon.Concat(Armor).Concat(Ring).Concat(Amulet).Concat(Hit).Distinct().ToArray();
        internal static EquipmentEffectOption[] Equipped() { return All.Except(Hit).ToArray(); }
        internal static EquipmentEffectOption[] ForWeaponHit() { return Hit; }

        internal static EquipmentEffectOption Read(byte[] effect)
        {
            return All.FirstOrDefault(option => option.Matches(effect));
        }

        internal static string Describe(byte[] effect,string gameId=null)
        {
            string description=EffectSemantics.Describe(gameId,effect);
            if(effect==null || effect.Length!=EquipmentEffects.RecordSize)return description;
            int opcode=ItemBytes.U16(effect,0);
            return description+"  [#"+opcode+"]";
        }

        private static EquipmentEffectOption Ac(uint type, string label)
        {
            return new EquipmentEffectOption(0, type, label, -20, 20);
        }

        private static EquipmentEffectOption Stat(int opcode, string label)
        {
            return new EquipmentEffectOption(opcode, 0, label, -99, 99);
        }

        private static EquipmentEffectOption Resistance(int opcode, string label)
        {
            return new EquipmentEffectOption(opcode, 0, label, -100, 100, percentage: true, suggestedAmount: 10);
        }

        private static EquipmentEffectOption Damage(uint type, string label)
        {
            return new EquipmentEffectOption(12, type << 16, label + "傷害", 1, WeaponDamage.MaxExtraAmount, isHit: true);
        }
    }
}
