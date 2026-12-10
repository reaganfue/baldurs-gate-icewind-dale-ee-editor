using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ThreeRealms
{
    internal static class EffectEditorFields
    {
        internal static EffectParameterInfo Find(string gameId, ResourceCatalog resources, ushort opcode, int parameter,
            uint mode, uint special)
        {
            var current = EffectCreatureConditions.Find(resources, opcode, parameter, mode) ??
                EffectParameterCatalog.Find(gameId, opcode, parameter, mode,
                    parameter == 1 ? EffectCreaturePresentation.Choices(resources, opcode, mode) : null);
            if (current != null) return current;

            var choices = parameter <= 2 ? EffectSemantics.ParameterChoices(gameId, opcode, parameter) : null;
            if (choices != null && choices.Length != 0)
                return new EffectParameterInfo(EffectSemantics.ParameterLabel(opcode, parameter),
                    EffectParameterGuide.FieldHelp(opcode, parameter) ?? EffectSemantics.ParameterHelp(opcode, parameter), choices);

            var field = opcode < 180 ? EffectFieldOptions.Find000To179(gameId, opcode, parameter, mode) :
                EffectFieldOptions.Find180To367(gameId, opcode, parameter, mode);
            if (opcode == 328 && parameter == 2 && special != 1)
                return EffectFieldOptions.ExtendedStatesHigh();
            var identifier = IdentifierTable(opcode, parameter, mode, special);
            if (resources != null && identifier != null)
            {
                var values = IdentifierChoices(resources, identifier, opcode).ToArray();
                if (values.Length > 0)
                {
                    bool unrestrictedModal = opcode == 363 && parameter == 3;
                    if (unrestrictedModal)
                        values = new[] { new EffectValueChoice(0, "任一啟用的姿態", showValue: true) }
                            .Concat(values.Where(choice => choice.Value != 0)).ToArray();
                    return new EffectParameterInfo(field == null ? IdentifierFieldLabel(identifier) : field.Label,
                        "選擇目前遊戲 " + identifier + ".IDS 的項目，或輸入模組的原始代碼。", values,
                        suggestedValue: field == null ? (long?)null : field.SuggestedValue, displayUnsigned: true);
                }
            }

            string rules = RuleTable(opcode, parameter);
            if (resources != null && rules != null)
            {
                var tableValues = EffectTableChoices.Read(resources, rules);
                if (opcode == 233)
                {
                    var proficiencies = tableValues.Where(value => value.Value >= 89 && value.Value <= 134).ToArray();
                    tableValues = proficiencies.SelectMany(value => value.Value == 99 ? new[] { value } :
                        new[] { value, new EffectValueChoice(value.Value + 65536, value.Label + "（加減點數）", value.Help, true) }).ToArray();
                }
                if (opcode == 346) tableValues = tableValues.Where(value => value.Value <= 11).ToArray();
                if (tableValues.Length > 0 && field != null)
                    return new EffectParameterInfo(field.Label, field.Help, tableValues, suggestedValue: field.SuggestedValue,
                        displayUnsigned: true);
            }

            if (field != null) return field;
            if (parameter > 2) return null;
            string help = EffectParameterGuide.FieldHelp(opcode, parameter);
            return help == null ? null : new EffectParameterInfo(EffectSemantics.ParameterLabel(opcode, parameter),
                help, isUnused: help.StartsWith("未使用", StringComparison.Ordinal));
        }

        private static string RuleTable(ushort opcode, int parameter)
        {
            if (parameter == 3 && opcode == 346) return "MSCHOOL";
            if (parameter != 2) return null;
            switch (opcode)
            {
                case 202: case 204: case 220: case 223: case 227: case 229: return "MSCHOOL";
                case 203: case 205: case 221: case 226: case 228: case 230: return "MSECTYPE";
                case 233: return "WEAPPROF";
                default: return null;
            }
        }

        internal static string IdentifierTable(ushort opcode, int parameter, uint mode, uint special)
        {
            if (parameter == 1)
            {
                if (opcode == 53 && mode != 1) return "ANIMATE";
                if (opcode == 71 && mode == 1) return "GENDER";
                if (opcode == 140 && mode == 0) return "PROJECTL";
                if (opcode == 143) return "SLOTS";
                if (opcode == 181) return "ITEMCAT";
                if (opcode == 335) return "SPLSTATE";
            }
            if (parameter == 2)
            {
                if (opcode == 83 || opcode == 197 || opcode == 327) return "PROJECTL";
                if (opcode == 138) return "SEQ";
                if (opcode == 183) return "ITEMCAT";
                if (opcode == 328 && special == 1) return "SPLSTATE";
            }
            if (parameter == 3)
            {
                if (opcode == 290) return "CLASS";
                if (opcode == 363) return "MODAL";
            }
            return null;
        }

        private static IEnumerable<EffectValueChoice> IdentifierChoices(ResourceCatalog catalog, string table, ushort opcode)
        {
            var values = catalog.EffectIdentifierChoices(table);
            if (opcode == 140)
                return values.Where(choice => choice.Value < UInt32.MaxValue)
                    .Select(choice => new EffectValueChoice(choice.Value + 1, choice.Label, choice.Help, showValue: true));
            if (opcode == 327)
                return values.Where(choice => choice.Value >= 4096)
                    .Select(choice => new EffectValueChoice(choice.Value - 4096, choice.Label, choice.Help, showValue: true));
            if (opcode == 197)
                return new[] { new EffectValueChoice(0, "無投射物（含近戰）", showValue: true) }
                    .Concat(values.Where(choice => choice.Value != 0));
            return values;
        }

        private static string IdentifierFieldLabel(string table)
        {
            switch (table)
            {
                case "ANIMATE": return "角色外觀";
                case "PROJECTL": return "投射物";
                case "SLOTS": return "裝備欄位";
                case "SEQ": return "動畫動作";
                case "ITEMCAT": return "物品類別";
                case "GENDER": return "性別";
                case "CLASS": return "職業";
                case "SPLSTATE": return "法術狀態";
                case "MODAL": return "戰鬥姿態";
                default: return "遊戲代碼";
            }
        }

        internal static string Settings(string gameId, ResourceCatalog catalog, byte[] record, bool includeUnmapped)
        {
            ushort code = (ushort)ItemBytes.U16(record, 0);
            uint mode = ItemBytes.U32(record, 8);
            uint special = ItemBytes.U32(record, 0x2c);
            var values = new[] { ItemBytes.U32(record, 4), mode, special };
            var fields = new List<string>();
            for (int i = 0; i < values.Length; i++)
            {
                var field = Find(gameId, catalog, code, i + 1, mode, special);
                if (field == null || field.IsUnused || field.IsStringReference) continue;
                uint value = values[i];
                var choice = field.Choices.FirstOrDefault(option => unchecked((uint)option.Value) == value);
                string number = field.DisplayUnsigned ? value.ToString(CultureInfo.InvariantCulture) :
                    unchecked((int)value).ToString(CultureInfo.InvariantCulture);
                if (choice != null) fields.Add(field.Label + " " + choice.Label);
                else if (includeUnmapped || value != 0 && field.Choices.Length != 0)
                    fields.Add(field.Label + (field.Choices.Length != 0 ? " 自訂值 " : " ") + number);
            }
            return String.Join("　｜　", fields);
        }
    }

    internal static class EffectIdentifierLabels
    {
        private static readonly Dictionary<string, string> Symbols = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "ARROW", "箭矢" }, { "BOLT", "弩矢" }, { "BULLET", "投石彈" }, { "DAGGER", "匕首" },
            { "DART", "飛鏢" }, { "AXE", "斧頭" }, { "FIREBALL", "火球" }, { "LIGHTCHA", "閃電鏈" },
            { "LIGHTNING", "閃電" }, { "CLOUD", "雲霧" }, { "WEBTRAV", "蛛網投射物" }, { "MAGICMIS", "魔法飛彈" },
            { "SUPPRESS_HP_INFO", "隱藏生命值資訊" }, { "SHROUD_OF_FLAME", "火焰裹身" },
            { "CANNOT_TURN_INVISIBLE", "無法隱形" }, { "WIZARD_SHIELD", "法師護盾" },
            { "WOLF", "狼" }, { "SKELETON", "骷髏" }, { "OGRE", "食人魔" }, { "TROLL", "巨魔" },
            { "HUMAN", "人類" }, { "ELF", "精靈" }, { "DWARF", "矮人" }, { "HALFLING", "半身人" },
            { "GNOME", "地侏" }, { "HALFORC", "半獸人" }, { "MALE", "男性" }, { "FEMALE", "女性" },
            { "FIGHTER", "戰士" }, { "MAGE", "法師" }, { "THIEF", "盜賊" }, { "CLERIC", "牧師" },
            { "MONK", "武僧" }, { "PALADIN", "聖騎士" }, { "RANGER", "遊俠" }, { "BARD", "吟遊詩人" },
            { "BARDSONG", "吟遊詩人之歌" }, { "TURNUNDEAD", "驅散不死生物" }, { "STEALTH", "潛行" },
            { "DETECTTRAPS", "偵測陷阱" }, { "NONE", "無" }, { "DEFAULT", "預設" }
        };

        internal static string Display(string table, uint value, string symbol)
        {
            if (table == "ITEMCAT")
            {
                string category = ItemInfo.ItemTypeName(value);
                return category.StartsWith("類別 ", StringComparison.Ordinal) ? symbol.Replace('_', ' ') : category;
            }
            if (table == "SEQ" && value < Sequences.Length) return Sequences[value];

            string text;
            if (Symbols.TryGetValue(symbol, out text)) return text;
            if (table == "ANIMATE")
            {
                var tokens = symbol.Split('_');
                if (tokens.All(Symbols.ContainsKey)) return String.Join(" ", tokens.Select(part => Symbols[part]));
            }

            return symbol.Replace('_', ' ');
        }

        // SEQ.IDS codes in the enhanced editions.
        private static readonly string[] Sequences =
        {
            "攻擊", "甦醒", "施法", "召喚", "受傷", "死亡", "轉頭", "備戰",
            "射擊", "抽搐", "行走", "揮砍", "回砍", "突刺", "出現", "隱藏", "睡眠"
        };
    }
}
