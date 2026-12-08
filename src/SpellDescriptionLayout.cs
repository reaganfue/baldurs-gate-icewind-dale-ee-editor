using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace ThreeRealms
{
    internal static class SpellDescriptionLayout
    {
        private static readonly string[] FieldOrder = { "距離", "速度", "範圍", "豁免", "持續時間" };
        private static readonly Dictionary<string, string> FieldNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "距離", "距離" }, { "距离", "距離" }, { "射程", "距離" }, { "Range", "距離" },
            { "速度", "速度" }, { "施法速度", "速度" }, { "Speed", "速度" }, { "Casting Speed", "速度" },
            { "影響範圍", "範圍" }, { "影响范围", "範圍" }, { "作用範圍", "範圍" }, { "作用范围", "範圍" },
            { "範圍", "範圍" }, { "范围", "範圍" }, { "Area of Effect", "範圍" },
            { "豁免", "豁免" }, { "豁免率檢定", "豁免" }, { "豁免率检定", "豁免" },
            { "豁免檢定", "豁免" }, { "豁免检定", "豁免" }, { "Saving Throw", "豁免" }, { "Saving Throws", "豁免" },
            { "作用時間", "持續時間" }, { "作用时间", "持續時間" }, { "持續時間", "持續時間" },
            { "持续时间", "持續時間" }, { "Duration", "持續時間" },
        };
        private static readonly HashSet<string> InstantDurations = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "立即", "即時", "即时", "瞬間", "瞬间", "瞬發", "瞬发", "Instant", "Instantaneous", "Immediate"
        };
        private static readonly Regex Spaces = new Regex(@"\s+", RegexOptions.CultureInvariant);
        private static readonly Regex Numbers = new Regex(@"[0-9０-９]", RegexOptions.CultureInvariant);
        private static readonly Regex Mechanics = new Regex(
            @"傷害|伤害|生命|豁免|等級|等级|回合|輪|轮|秒|分鐘|分钟|damage|hit points?|saving throws?|levels?|rounds?|turns?|seconds?|minutes?",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        internal static string[] Format(string spellName, string description)
        {
            if (String.IsNullOrWhiteSpace(description)) return new string[0];

            var fields = new Dictionary<string, string>(StringComparer.Ordinal);
            var paragraphs = new List<string>();
            var pending = new List<string>();
            bool firstLine = true;
            foreach (string raw in description.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
            {
                string line = Spaces.Replace(raw.Trim(), " ");
                if (line.Length == 0)
                {
                    FlushParagraph(pending, paragraphs);
                    continue;
                }
                if (firstLine && String.Equals(line, (spellName ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    firstLine = false;
                    continue;
                }
                firstLine = false;

                string field;
                int colon = line.IndexOfAny(new[] { ':', '：' });
                if (paragraphs.Count == 0 && pending.Count == 0 && colon > 0
                    && FieldNames.TryGetValue(line.Substring(0, colon).Trim(), out field))
                {
                    string value = line.Substring(colon + 1).Trim();
                    if (value.Length > 0 && (field != "持續時間" || !InstantDurations.Contains(value)))
                        fields[field] = value;
                    continue;
                }
                pending.Add(line);
            }
            FlushParagraph(pending, paragraphs);

            var rows = new List<string>(2);
            if (fields.Count != 0)
                rows.Add(String.Join("｜", FieldOrder.Where(fields.ContainsKey).Select(field => field + "：" + fields[field])));
            if (paragraphs.Count != 0)
            {
                // Native spell text often opens with flavor and puts the quantitative rules in the next paragraph.
                int first = 0;
                if (fields.Count != 0 && paragraphs.Count > 1 && !Numbers.IsMatch(paragraphs[0])
                    && Numbers.IsMatch(paragraphs[1]) && Mechanics.IsMatch(paragraphs[1]))
                    first = 1;
                rows.Add(Shorten(String.Join(" ", paragraphs.Skip(first))));
            }
            return rows.ToArray();
        }

        private static void FlushParagraph(List<string> pending, List<string> paragraphs)
        {
            if (pending.Count == 0) return;
            paragraphs.Add(String.Join(" ", pending));
            pending.Clear();
        }

        private static string Shorten(string text)
        {
            // Latin text needs fewer display columns per character than the CJK description.
            int limit = text.Any(ch => ch >= '\u2E80' && ch <= '\u9FFF') ? 180 : 240;
            if (text.Length <= limit) return text;
            for (int i = limit - 1; i >= limit - 40; i--)
            {
                char ch = text[i];
                if (ch == '。' || ch == '！' || ch == '？' || ch == '!' || ch == '?'
                    || (ch == '.' && Char.IsWhiteSpace(text[i + 1]) && i + 2 < text.Length && Char.IsUpper(text[i + 2])))
                    return text.Substring(0, i + 1) + "…";
            }
            int end = Char.IsHighSurrogate(text[limit - 1]) ? limit - 1 : limit;
            return text.Substring(0, end).TrimEnd() + "…";
        }
    }
}
