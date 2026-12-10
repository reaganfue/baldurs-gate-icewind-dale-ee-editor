using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace ThreeRealms
{
    internal static class ItemStoryText
    {
        internal const string NotesHeading = "【範本補充】";
        private static readonly HashSet<string> StatisticsHeadings = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Statistics", "數據資料", "数据资料", "屬性", "属性", "狀態", "状态", "物品資料", "物品资料",
            "統計數據", "统计数据", "數據", "数据"
        };
        private static readonly HashSet<string> CommonFields = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Weight", "重量", "Enchantment", "Enchantment Level", "附魔等級", "附魔等级", "強化等級", "强化等级",
            "Price", "Value", "價格", "价格", "價格（金幣）", "Max Stack", "Maximum Stack", "最大堆疊量", "最大堆叠量"
        };
        private static readonly HashSet<string> WeaponFields = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Proficiency", "Proficiency Type", "Weapon Proficiency", "Weapon Proficiency Type", "專擅", "专擅",
            "武器特長類別", "武器特长类别", "專精類型", "专精类型", "精通類型", "精通类型", "熟練類型", "熟练类型",
            "使用類別", "使用类别", "THAC0", "To Hit", "To-Hit Bonus", "命中", "命中加值", "命中加成",
            "命中機率修正", "命中机率修正", "零級命中值", "零级命中值", "零級命中率", "零级命中率",
            "Damage", "Damage Type", "傷害", "伤害", "傷害力", "伤害力", "傷害類型", "伤害类型",
            "固定傷害加值", "固定伤害加值", "傷害骰", "伤害骰",
            "Speed Factor", "Speed", "武器速度", "使用速度", "速度值", "速度", "Range", "射程"
        };
        private static readonly HashSet<string> RequirementHeadings = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Requires", "Requirements", "需求", "要求", "使用條件", "使用条件"
        };
        private const string Stat = @"(?:等[級级]|力量|卓越力量|敏捷|體[質质]|体[質质]|智力|智慧|魅力|Level|Exceptional Strength|Strength|Dexterity|Constitution|Intelligence|Wisdom|Charisma)";
        private static readonly Regex Minimum = new Regex(
            @"\A(?:" + Stat + @"\s*[:：]?\s*\d+(?:\s*/\s*\d+)?|\d+(?:\s*/\s*\d+)?\s+" + Stat +
            @"|(?:需要|需求|最低)(?:至少)?\s*\d+\s*[點点]?\s*" + Stat + @")\z",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex Handed = new Regex(@"\A(?:one[- ]handed|two[- ]handed|[單单双雙]手)\z",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex AttackSuffix = new Regex(
            @"\s*[（(](?:近身|近[戰战]|遠程|远程|投[擲掷]|melee|ranged|thrown)[）)]\z",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex ConditionalRule = new Regex(
            @"(?:[對对](?![應应])|豁免|[視视]情[況况]|\bagainst\b|\bversus\b|\bvs\.|\bif\b|\bper level\b|saving throw)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex TrailingBowMinimum = new Regex(
            @"(?:\A|(?<=[。！？\n]))\s*(?:要使用[這这][麼么][強强]力的弓[，,]\s*需要\s*\d+\s*[點点]的力量值|"
            + @"[這这]把魔法[長长]弓需要力量值\s*\d+\s*才能使用)[。.]?\z",
            RegexOptions.CultureInvariant);

        internal static void Split(string description, out string story, out string notes, bool weapon = true)
        {
            story = (description ?? "").Replace("\r\n", "\n").Replace('\r', '\n');
            notes = "";
            string[] lines = story.Split('\n');
            if (story.TrimEnd().EndsWith("\n" + ItemDescriptionEffects.End, StringComparison.Ordinal))
            {
                int start = Array.FindLastIndex(lines, line => line == ItemDescriptionEffects.Start);
                if (start >= 0)
                {
                    int noteStart = Array.FindIndex(lines, start + 1, line => line == NotesHeading);
                    if (noteStart >= 0)
                        notes = String.Join("\n", lines.Skip(noteStart + 1).TakeWhile(line => line != ItemDescriptionEffects.End)).Trim();
                    story = String.Join("\n", lines.Take(start)).TrimEnd('\n');
                    return;
                }
            }

            int heading = Array.FindIndex(lines, line => StatisticsHeadings.Contains(line.Trim().TrimEnd(':', '：').TrimEnd()));
            if (heading < 0 || !lines.Skip(heading + 1).Any(line => IsGeneratedField(line, weapon))) return;

            story = String.Join("\n", lines.Take(heading)).TrimEnd();
            if (weapon) story = TrailingBowMinimum.Replace(story, "").TrimEnd();
            var remaining = new List<string>();
            foreach (string line in lines.Skip(heading + 1))
            {
                string text = line.Trim().TrimEnd('\\').TrimEnd();
                if (IsGeneratedField(line, weapon) || Minimum.IsMatch(text)) continue;
                string value;
                string field = ReadField(text, out value);
                if (value.Length > 0 || !RequirementHeadings.Contains(field)) remaining.Add(line);
            }
            notes = String.Join("\n", remaining).Trim();
        }

        private static string ReadField(string text, out string value)
        {
            int colon = text.IndexOfAny(new[] { ':', '：' });
            value = colon < 0 ? "" : text.Substring(colon + 1).Trim();
            string label = colon < 0 ? text : text.Substring(0, colon).TrimEnd();
            return AttackSuffix.Replace(label, "");
        }

        private static bool IsGeneratedField(string line, bool weapon)
        {
            string text = line.Trim().TrimEnd('\\').TrimEnd();
            int colon = text.IndexOfAny(new[] { ':', '：' });
            if (colon < 0) return false;
            string value;
            string label = ReadField(text, out value);
            return ((CommonFields.Contains(label) || (weapon && WeaponFields.Contains(label))) && !ConditionalRule.IsMatch(value))
                || (weapon && (label == "類型" || label == "类型" || label.Equals("Type", StringComparison.OrdinalIgnoreCase)) && Handed.IsMatch(value))
                || (RequirementHeadings.Contains(label) && Minimum.IsMatch(value));
        }
    }
}
