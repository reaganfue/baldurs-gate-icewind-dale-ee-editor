using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;

namespace ThreeRealms
{
    // BG(2)EE and IWDEE opcodes #318, #324 and #326 read SPLPROT.2DA, not an IDS table selector.
    internal static class EffectCreatureConditions
    {
        private static readonly string[] Relations =
        {
            " ≤ ", "等於", " < ", " > ", " ≥ ", "不等於", "沒有超出遮罩的位元 ", "包含遮罩的所有位元 ",
            "包含遮罩的任一位元 ", "沒有與遮罩相同的位元 ", "包含遮罩以外的位元 ", "缺少遮罩中的至少一個位元 "
        };
        private static readonly string[] CreatureCategories =
        {
            "敵我關係", "生物分類", "種族", "職業", "特定分類", "性別與特殊身分", "陣營"
        };
        private static readonly Dictionary<uint, string> StatNames = new Dictionary<uint, string>
        {
            { 0, "目前生命值" }, { 14, "火焰抗性" }, { 15, "冰冷抗性" }, { 16, "電擊抗性" }, { 17, "酸蝕抗性" },
            { 36, "力量" }, { 38, "智力" }, { 39, "智慧" }, { 40, "敏捷" }, { 41, "體質" }, { 42, "魅力" },
            { 73, "魔法傷害抗性" }, { 74, "毒素抗性" }, { 152, "職業專精" },
            { 0x102, "角色圓圈大小" }, { 0x106, "區域類型" }, { 0x111, "角色狀態" }, { 0x112, "法術狀態" },
            { 0x115, "召喚生物數量" }, { 0x116, "章節" }
        };
        private static readonly Dictionary<uint, EffectValueChoice> StateNames =
            new[]
            {
                StateChoice(4, "恐慌", "STATE_PANIC"), StateChoice(16, "隱形", "STATE_INVISIBLE"),
                StateChoice(0x40000, "目盲", "STATE_BLIND"), StateChoice(0x400000, "高等隱形", "STATE_IMPROVEDINVISIBILITY")
            }.ToDictionary(choice => (uint)choice.Value);
        private static readonly Dictionary<uint, EffectValueChoice> SpellStateNames =
            new[]
            {
                StateChoice(38, "耳聾", "DEAFENED"), StateChoice(46, "霉菌之觸", "MOLD_TOUCH"),
                StateChoice(47, "烈焰裹身", "SHROUD_OF_FLAME"),
                StateChoice(101, "防護不死生物卷軸", "SCROLL_OF_PROTECTION_FROM_UNDEAD"),
                StateChoice(102, "狂野魔法區域", "WILD_MAGIC_AREA"), StateChoice(116, "靜電充能", "STATIC_CHARGE")
            }.ToDictionary(choice => (uint)choice.Value);
        private static readonly ConditionalWeakTable<ResourceCatalog, ConditionTable> Tables =
            new ConditionalWeakTable<ResourceCatalog, ConditionTable>();

        internal static bool Applies(ushort opcode)
        {
            return opcode == 318 || opcode == 324 || opcode == 326;
        }

        internal static EffectParameterInfo Find(ResourceCatalog resources, ushort opcode, int parameter, uint conditionRow)
        {
            if (!Applies(opcode) || parameter < 1 || parameter > 2) return null;
            var table = resources == null ? null : Tables.GetValue(resources, catalog => new ConditionTable(catalog));
            if (parameter == 2)
                return new EffectParameterInfo("生物條件", "從目前遊戲的 SPLPROT.2DA 選擇比對條件，或直接輸入條件編號。",
                    table == null ? null : table.Choices, displayUnsigned: true);

            ConditionRow row;
            if (table == null || !table.Rows.TryGetValue(conditionRow, out row))
                return new EffectParameterInfo("條件比對值", "條件表沒有可解讀的指定列。自訂條件的數值可以直接輸入。", displayUnsigned: true);
            if (!row.UsesParameter)
                return new EffectParameterInfo("條件比對值（未使用）", "此條件已由 SPLPROT.2DA 定義完整，不讀取參數一。",
                    isUnused: true, displayUnsigned: true);

            uint selector = CreatureSelector(row.Stat);
            var choices = selector != 0 ? table.CreatureChoices[selector] :
                row.Stat == 0x112 && (row.Relation == 1 || row.Relation == 5) ? table.SpellStates : null;
            string label = selector != 0 || row.Stat == 0x112 ? "比對" + Subject(row.Stat) :
                row.Stat == 0x111 ? "角色狀態遮罩" : "條件比對值";
            return new EffectParameterInfo(label, "此條件使用參數一。" + Describe(row, table, null) + "。", choices,
                displayUnsigned: selector != 0 || row.Relation >= 6 || row.Stat >= 0x100);
        }

        internal static string Describe(ResourceCatalog resources, ushort opcode, uint value, uint conditionRow)
        {
            if (!Applies(opcode)) return null;
            var table = resources == null ? null : Tables.GetValue(resources, catalog => new ConditionTable(catalog));
            ConditionRow row;
            if (table == null || !table.Rows.TryGetValue(conditionRow, out row))
                return "SPLPROT 條件 #" + Number(conditionRow) + "（比對值 " + Number(value) + "）";
            return Describe(row, table, value);
        }

        internal static string DescribeForGame(ResourceCatalog resources, ushort opcode, uint value, uint conditionRow)
        {
            if (!Applies(opcode) || resources == null) return null;
            var table = Tables.GetValue(resources, catalog => new ConditionTable(catalog));
            ConditionRow row;
            if (!table.Rows.TryGetValue(conditionRow, out row)) return null;

            uint effectiveValue = row.UsesParameter ? value : row.Value;
            if (row.Stat == 0x10a && row.Relation == 4 && effectiveValue == 0) return "";
            if (row.Relation != 1 && row.Relation != 5) return null;

            string name = ValueName(row, table, effectiveValue);
            if (name == null || !name.Any(character => character >= 0x3400 && character <= 0x9fff)) return null;
            if (row.Stat == 0x112) return (row.Relation == 1 ? "帶有" : "未帶有") + "「" + name + "」效果";
            if (row.Stat == 0x111) return null;
            return (row.Relation == 1 ? "對象為" : "對象並非") + name;
        }

        private static string Describe(ConditionRow row, ConditionTable table, uint? parameter)
        {
            uint? value = row.UsesParameter ? parameter : row.Value;
            string number = value.HasValue ? Number(value.Value) : "指定值";
            switch (row.Stat)
            {
                case 0x100: return "目標就是效果來源";
                case 0x101: return "目標與效果來源是不同角色";
                case 0x103: return "符合條件 #" + number + " 或 #" + Number(row.Relation);
                case 0x104: return "條件 #" + number + " 與 #" + Number(row.Relation) + " 均不符合";
                case 0x105: return row.Relation == 1 ? "善惡傾向與來源相同" : row.Relation == 5 ? "善惡傾向與來源不同" : row.Name;
                case 0x107: return "遊戲時間 " + number + " 時至 " + Number(row.Relation) + " 時";
                case 0x108: return row.Relation == 1 ? "秩序傾向與來源相同" : row.Relation == 5 ? "秩序傾向與來源不同" : row.Name;
                case 0x109: return "檢查目標是否成功閃避";
                case 0x10a:
                    if (value == 0 && row.Relation == 4) return "任何生物（敵我關係 ≥ 0）";
                    break;
                case 0x113: return row.Relation == 1 && value == 1 ? "目標與來源為盟友" : row.Relation == 5 && value == 1 ? "目標與來源並非盟友" : row.Name;
                case 0x114: return row.Relation == 1 && value == 1 ? "目標與來源為敵人" : row.Relation == 5 && value == 1 ? "目標與來源並非敵人" : row.Name;
                case 0x112:
                    if (row.Relation == 1 || row.Relation == 5)
                        return (row.Relation == 1 ? "具有法術狀態" : "沒有法術狀態") + DisplayValue(row, table, value);
                    break;
            }
            if (row.Relation >= Relations.Length)
                return row.Name + "（STAT " + Number(row.Stat) + "，VALUE " + number + "，RELATION " + Number(row.Relation) + "）";
            return Subject(row.Stat) + Relations[row.Relation] + DisplayValue(row, table, value);
        }

        private static string DisplayValue(ConditionRow row, ConditionTable table, uint? value)
        {
            if (!value.HasValue) return "指定值";
            uint selector = CreatureSelector(row.Stat);
            string name = ValueName(row, table, value.Value);
            string number = Number(value.Value);
            if (row.Relation >= 6) number = "0x" + value.Value.ToString("X", CultureInfo.InvariantCulture);
            else if (row.Stat < 0x100 && selector == 0) number = unchecked((int)value.Value).ToString(CultureInfo.InvariantCulture);
            return name == null ? number : "「" + name + "」（" + number + "）";
        }

        private static string ValueName(ConditionRow row, ConditionTable table, uint value)
        {
            uint selector = CreatureSelector(row.Stat);
            var choices = selector != 0 ? table.CreatureChoices[selector] :
                row.Stat == 0x111 ? table.States : row.Stat == 0x112 ? table.SpellStates : null;
            var choice = choices == null ? null : choices.FirstOrDefault(item => item.Value == value);
            return choice == null ? null : choice.Label;
        }

        private static string Subject(uint stat)
        {
            if (stat >= 0x10a && stat <= 0x110) return CreatureCategories[stat - 0x10a];
            string name;
            return StatNames.TryGetValue(stat, out name) ? name : "角色數值 #" + Number(stat);
        }

        private static uint CreatureSelector(uint stat)
        {
            if (stat >= 0x10a && stat <= 0x110) return stat - 0x10a + 2;
            return stat == 152 ? 9u : 0u;
        }

        private static string Number(uint value) { return value.ToString(CultureInfo.InvariantCulture); }

        private static EffectValueChoice StateChoice(uint value, string label, string symbol)
        {
            return new EffectValueChoice(value, label, symbol, showValue: true);
        }

        private sealed class ConditionRow
        {
            internal readonly string Name;
            internal readonly uint Stat, Value, Relation;
            internal bool UsesParameter { get { return Value == UInt32.MaxValue && Stat != 0x100 && Stat != 0x101 && Stat != 0x109; } }

            internal ConditionRow(string name, uint stat, uint value, uint relation)
            {
                Name = name;
                Stat = stat;
                Value = value;
                Relation = relation;
            }
        }

        private sealed class ConditionTable
        {
            internal readonly Dictionary<uint, ConditionRow> Rows = new Dictionary<uint, ConditionRow>();
            internal readonly Dictionary<uint, EffectValueChoice[]> CreatureChoices = new Dictionary<uint, EffectValueChoice[]>();
            internal readonly EffectValueChoice[] Choices, States, SpellStates;

            internal ConditionTable(ResourceCatalog resources)
            {
                for (uint selector = 2; selector <= 9; selector++)
                    CreatureChoices.Add(selector, resources.EffectCreatureChoices(selector).ToArray());
                States = LoadStateChoices(resources, "STATE", StateNames);
                SpellStates = LoadStateChoices(resources, "SPLSTATE", SpellStateNames);
                Load(resources.GetRuleTable("SPLPROT"));
                Choices = Rows.OrderBy(pair => pair.Key).Select(pair => new EffectValueChoice(pair.Key,
                    Describe(pair.Value, this, null), "SPLPROT.2DA  ·  " + pair.Value.Name, showValue: true)).ToArray();
            }

            private static EffectValueChoice[] LoadStateChoices(ResourceCatalog resources, string table,
                Dictionary<uint, EffectValueChoice> fallback)
            {
                var installed = resources.EffectIdentifierChoices(table);
                if (installed.Length == 0) return fallback.Values.OrderBy(choice => choice.Value).ToArray();
                return installed.Select(choice =>
                {
                    EffectValueChoice known;
                    if (fallback.TryGetValue((uint)choice.Value, out known) &&
                        String.Equals(choice.Label, known.Help.Replace('_', ' '), StringComparison.OrdinalIgnoreCase))
                        return new EffectValueChoice(choice.Value, known.Label, choice.Help, showValue: true);
                    return choice;
                }).ToArray();
            }

            private void Load(string data)
            {
                using (var reader = new StringReader(data))
                using (var lines = Fields(reader).GetEnumerator())
                {
                    if (!lines.MoveNext()) return;
                    string[] signature = lines.Current;
                    if (signature.Length != 2 || !Is(signature[0], "2DA") || !Is(signature[1], "V1.0")) return;
                    if (!lines.MoveNext()) return;
                    uint missing = ReadNumber(lines.Current[0], 0xffff);
                    if (!lines.MoveNext()) return;
                    string[] columns = lines.Current;
                    int statColumn = Array.FindIndex(columns, name => Is(name, "STAT"));
                    int valueColumn = Array.FindIndex(columns, name => Is(name, "VALUE"));
                    int relationColumn = Array.FindIndex(columns, name => Is(name, "RELATION"));
                    if (statColumn < 0 || valueColumn < 0 || relationColumn < 0) return;

                    // Row names are informational. Parameter two uses the zero-based position, including unused rows.
                    for (uint index = 0; lines.MoveNext(); index++)
                    {
                        string[] fields = lines.Current;
                        uint stat = ReadColumn(fields, statColumn, missing);
                        if (stat == 0xffff || stat == UInt32.MaxValue) continue;
                        uint value = ReadColumn(fields, valueColumn, missing);
                        uint relation = ReadColumn(fields, relationColumn, missing);
                        Rows.Add(index, new ConditionRow(fields[0], stat, value, relation));
                    }
                }
            }

            private static IEnumerable<string[]> Fields(StringReader reader)
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    int comment = line.IndexOf("//", StringComparison.Ordinal);
                    if (comment >= 0) line = line.Substring(0, comment);
                    string[] fields = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                    if (fields.Length > 0) yield return fields;
                }
            }

            private static uint ReadColumn(string[] fields, int column, uint missing)
            {
                return column + 1 < fields.Length ? ReadNumber(fields[column + 1], missing) : missing;
            }

            private static uint ReadNumber(string text, uint missing)
            {
                uint value;
                int signed;
                if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                    return UInt32.TryParse(text.Substring(2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out value) ? value : missing;
                if (UInt32.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value)) return value;
                return Int32.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out signed) ? unchecked((uint)signed) : missing;
            }

            private static bool Is(string left, string right) { return String.Equals(left, right, StringComparison.OrdinalIgnoreCase); }
        }
    }
}
