using System;

namespace ThreeRealms
{
    internal sealed partial class UiLanguage
    {
        static void AddEquipmentText()
        {
            captions.Add("防禦等級（AC）加值", "Armor Class (AC) bonus");
            captions.Add("基礎防禦等級（AC）", "Base Armor Class (AC)");
            captions.Add("穿戴命中加值（THAC0）", "THAC0 bonus while equipped");
            captions.Add("穿戴傷害加值", "Damage bonus while equipped");
            captions.Add("對鈍擊的防禦加值", "Armor Class bonus vs. crushing");
            captions.Add("對投射的防禦加值", "Armor Class bonus vs. missiles");
            captions.Add("對穿刺的防禦加值", "Armor Class bonus vs. piercing");
            captions.Add("對揮砍的防禦加值", "Armor Class bonus vs. slashing");
            captions.Add("揮砍抗性", "Slashing resistance");
            captions.Add("鈍擊抗性", "Crushing resistance");
            captions.Add("穿刺抗性", "Piercing resistance");
            captions.Add("投射抗性", "Missile resistance");
            captions.Add("火焰抗性", "Fire resistance");
            captions.Add("冰冷抗性", "Cold resistance");
            captions.Add("電擊抗性", "Electricity resistance");
            captions.Add("酸蝕抗性", "Acid resistance");
            captions.Add("法術抗力", "Magic resistance");
            captions.Add("魔法傷害抗性", "Magic damage resistance");
            captions.Add("死亡豁免加值", "Save vs. death bonus");
            captions.Add("魔杖豁免加值", "Save vs. wands bonus");
            captions.Add("石化／變形豁免加值", "Save vs. petrification or polymorph bonus");
            captions.Add("吐息豁免加值", "Save vs. breath bonus");
            captions.Add("法術豁免加值", "Save vs. spells bonus");
            captions.Add("力量加值", "Strength bonus");
            captions.Add("敏捷加值", "Dexterity bonus");
            captions.Add("體質加值", "Constitution bonus");
            captions.Add("智力加值", "Intelligence bonus");
            captions.Add("智慧加值", "Wisdom bonus");
            captions.Add("魅力加值", "Charisma bonus");
            captions.Add("知識加值", "Lore bonus");
            captions.Add("幸運加值", "Luck bonus");
            captions.Add("潛行加值", "Stealth bonus");
            captions.Add("最大生命值加值", "Maximum HP bonus");
            captions.Add("外觀透明度（純視覺）", "Transparency (appearance only)");
            captions.Add("火焰傷害", "Fire damage");
            captions.Add("冰冷傷害", "Cold damage");
            captions.Add("電擊傷害", "Electricity damage");
            captions.Add("酸蝕傷害", "Acid damage");
            captions.Add("毒素傷害", "Poison damage");
            captions.Add("魔法傷害", "Magic damage");
            captions.Add("鈍擊傷害", "Crushing damage");
            captions.Add("穿刺傷害", "Piercing damage");
            captions.Add("揮砍傷害", "Slashing damage");
            captions.Add("投射傷害", "Missile damage");
            captions.Add("魔法火焰傷害", "Magical fire damage");
            captions.Add("魔法冰冷傷害", "Magical cold damage");
            captions.Add("非致命傷害", "Nonlethal damage");
        }

        internal string EquipmentHelp(EquipmentEffectOption option)
        {
            if (!English) return option.Help;
            string formatted = option.FormatAmount(1);
            string unit = formatted.EndsWith("%", StringComparison.Ordinal) ? "%" : "";
            string range = " Enter " + option.Minimum + " to " + option.Maximum + unit + ".";
            if (option.Opcode == 12) return "Deals the specified extra damage when this attack hits." + range;
            if (option.Opcode == 66) return "Changes the character's visual transparency while equipped." + range;
            if (formatted == "1") return "While equipped, sets " + Text(option.Label) + " to this value." + range;
            return "While equipped, applies " + Text(option.Label) + ". Positive values increase it and negative values decrease it." + range;
        }
    }
}
