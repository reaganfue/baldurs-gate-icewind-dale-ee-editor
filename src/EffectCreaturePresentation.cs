using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ThreeRealms
{
    internal static class EffectCreaturePresentation
    {
        internal static bool Applies(ushort opcode)
        {
            return EffectParameterCatalog.CreatureUsesSelector(opcode) ||
                EffectParameterCatalog.CreatureTable(opcode, 0) != 0 || EffectCreatureConditions.Applies(opcode);
        }

        internal static IEnumerable<EffectValueChoice> Choices(ResourceCatalog resources, ushort opcode, uint selector)
        {
            uint table = EffectParameterCatalog.CreatureTable(opcode, selector);
            return resources == null || table == 0 ? null : resources.EffectCreatureChoices(table);
        }

        private static string Creature(ResourceCatalog resources, ushort opcode, uint selector, uint value)
        {
            var field = EffectParameterCatalog.Find(null, opcode, 1, selector, Choices(resources, opcode, selector));
            var choice = field == null ? null : field.Choices.FirstOrDefault(entry => unchecked((uint)entry.Value) == value);
            return choice == null ? EffectParameterCatalog.CreatureLabel(opcode, selector, value) : choice.Label;
        }

        internal static string WeaponTarget(ResourceCatalog resources, byte[] effect)
        {
            string creature = Creature(resources, (ushort)ItemBytes.U16(effect, 0), ItemBytes.U32(effect, 8), ItemBytes.U32(effect, 4));
            switch (creature)
            {
                case "獸化人類": return "獸化人";
                case "巨魔（食人魔類）": return "食人魔類";
                default: return creature ?? "指定生物";
            }
        }

        internal static string Selection(ResourceCatalog resources, ushort opcode, byte[] effect)
        {
            uint selector = ItemBytes.U32(effect, 8);
            uint value = ItemBytes.U32(effect, 4);
            string table = EffectParameterCatalog.CreatureIdsFile(opcode, selector);
            if (table == null)
            {
                if (!EffectParameterCatalog.CreatureUsesSelector(opcode) || opcode == 319 && (selector == 10 || selector == 11))
                    return null;
                return "分類代碼　" + Number(selector) + "　｜　分類值 " + Number(value) + "（未對照）";
            }
            string name = Creature(resources, opcode, selector, value) ?? "未列出的分類值";
            string title = opcode == 72 ? "寫入分類" : "比對條件";
            var category = EffectParameterCatalog.CreatureTableLabel(opcode, selector);
            return title + "　" + category + "（" + table + "）　｜　" + name + "（" + Number(value) + "）";
        }

        internal static string Describe(ResourceCatalog resources, ushort opcode, string name, byte[] effect)
        {
            if (!Applies(opcode)) return null;
            uint value = ItemBytes.U32(effect, 4), selector = ItemBytes.U32(effect, 8);
            uint special = ItemBytes.U32(effect, 0x2c);
            if (EffectCreatureConditions.Applies(opcode))
            {
                string condition = EffectCreatureConditions.Describe(resources, opcode, value, selector);
                if (opcode == 326) return "目標符合「" + condition + "」時套用引用法術的效果";
                string source = EffectSemantics.Resource(effect);
                return "目標符合「" + condition + "」時免疫" + (source.Length == 0 ? "引用來源" : "來源「" + source + "」")
                    + (opcode == 324 ? "，抵禦時顯示訊息" : "");
            }

            string creature = EffectParameterCatalog.CreatureTable(opcode, selector) == 0 ? null
                : Creature(resources, opcode, selector, value);
            if (opcode == 319)
            {
                if (selector == 10)
                    creature = value == UInt32.MaxValue ? "玩家建立的角色" :
                        (value <= Int32.MaxValue && resources != null ? resources.GetText((int)value) : null)
                        ?? "姓名文字 #" + Number(value);
                if (selector == 11)
                {
                    string script = EffectSemantics.Resource(effect);
                    creature = script.Length == 0 ? "玩家建立的角色" : "腳本名稱「" + script + "」的角色";
                }
                if (creature == null) return name;
                if (effect[3] == 0) return "符合「" + creature + "」的角色無法使用此物品";
                if (effect[3] == 1) return "只有符合「" + creature + "」的角色可使用此物品";
                return "依「" + creature + "」限制物品使用，效果威力 " + Number(effect[3]) + " 未對照";
            }

            if (creature == null) creature = "符合指定分類的生物";
            switch (opcode)
            {
                case 5: case 241:
                    var charm = EffectParameterCatalog.Find(null, opcode, 2, selector).Choices
                        .FirstOrDefault(choice => choice.Value == selector);
                    return (charm == null ? name : charm.Label) + "作用於" + creature;
                case 55: case 238:
                    return "符合「" + creature + "」及生命骰門檻時，目標" + (opcode == 55 ? "立即死亡" : "解離死亡");
                case 72:
                    return "將目標的" + (EffectParameterCatalog.CreatureTableLabel(opcode, selector) ?? "指定分類") + "設為「" + creature + "」";
                case 100:
                    string bearer = effect[2] == 1 && effect[0x0c] == 2 ? "穿戴者" : "受護者";
                    return creature + "無法以" + bearer + "為目標";
                case 109:
                    return "使" + creature + "麻痺" + (special == 0 ? "" : "，非隊伍成員會呈現假石化");
                case 175: case 185:
                    return "使" + creature + "受束縛，無法移動並停止執行 AI";
                case 177: case 283:
                    return "對" + creature + "附帶外部 EFF 效果" + (opcode == 283 ? "（可解除詛咒）" : "");
                case 178:
                    return "攻擊" + creature + "時，命中 " + Signed(special);
                case 179:
                    string damageTarget = creature == "巨魔（食人魔類）" ? "食人魔類" : creature;
                    return damageTarget + "傷害 " + Signed(special);
                case 219:
                    return "對抗" + creature + "時，防禦等級與豁免各獲得 +2 加值";
                case 344:
                    return "攻擊" + creature + "時，以附魔等級 " + unchecked((int)special).ToString(CultureInfo.InvariantCulture)
                        + " 判斷武器能否傷及目標";
                default: return name;
            }
        }

        private static string Signed(uint value)
        {
            return unchecked((int)value).ToString("+0;-0;0", CultureInfo.InvariantCulture);
        }

        private static string Number(uint value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
