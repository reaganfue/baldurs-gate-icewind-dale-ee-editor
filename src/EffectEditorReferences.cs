using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ThreeRealms
{
    internal static class EffectEditorReferences
    {
        internal static string Kind(ushort opcode)
        {
            switch (opcode)
            {
                case 67: case 135: case 151: return "CRE";
                case 143: case 180: case 255: return "ITM";
                case 183: return "EFF";
                case 232: case 251: case 252: case 313: case 333: case 335: case 340: case 341: case 361: case 366: return "SPL";
                case 318: case 321: case 324: return "SOURCE";
                default: return EffectParameterCatalog.ResourceKind(opcode);
            }
        }

        internal static string KindLabel(string kind)
        {
            switch (kind)
            {
                case "CRE": return "生物";
                case "ITM": return "物品";
                case "SPL": return "法術";
                case "EFF": return "外部效果";
                case "SOURCE": return "效果來源";
                case "WAV": return "音效";
                default: return "資源";
            }
        }

        internal static bool HasPicker(string kind)
        {
            return kind == "SPL" || kind == "ITM" || kind == "CRE" || kind == "EFF" || kind == "SOURCE";
        }

        internal static IEnumerable<KeyValuePair<string, string>> Choices(string gameId, ResourceCatalog catalog, string kind,
            bool spellImmunity, UiLanguage ui = null)
        {
            bool english = ui != null && ui.English;
            if (kind == "SPL")
                return catalog.Spells.Select(spell => Pair(spell.Code, spellImmunity ? SpellImmunityReference.PickerTitle(gameId, spell, ui) :
                    SpellPicker.HasTitle(spell) ? OneLine(spell.Name) : english ? "Unnamed spell" : "未命名法術"));
            if (kind == "ITM")
                return catalog.Items.Select(item => Pair(item.Code, item.HasDisplayName ? OneLine(item.Name) : english ? "Unnamed item" : "未命名物品"));
            if (kind == "CRE")
                return catalog.EffectCreatures.Select(row => Pair(row.Key, row.Value.Length != 0 ? OneLine(row.Value) : english ? "Unnamed creature" : "未命名生物"));
            if (kind == "EFF")
                return catalog.ExternalEffects.Select(row => Pair(row.Key, english ? ui.EffectTitle(gameId, row.Value, true)
                    : ExternalEffectName(gameId, row.Value)));
            if (kind == "SOURCE")
                return new[] { "SPL", "ITM", "EFF" }.SelectMany(type => Choices(gameId, catalog, type, false, ui)
                    .Select(row => Pair(row.Key, english ? type + " " + row.Value : KindLabel(type) + "「" + row.Value + "」")))
                    .GroupBy(row => row.Key, StringComparer.OrdinalIgnoreCase)
                    .Select(group => Pair(group.Key, String.Join(english ? " / " : "／", group.Select(row => row.Value).Distinct())));
            return Enumerable.Empty<KeyValuePair<string, string>>();
        }

        internal static string ResolvedTitle(string gameId, ResourceCatalog catalog, string kind, string key)
        {
            if (catalog == null || String.IsNullOrEmpty(key) || key.Any(Char.IsControl)) return null;
            switch (kind)
            {
                case "SPL":
                    var spell = catalog.FindSpell(key);
                    return spell == null ? null : SpellImmunityReference.PickerTitle(gameId, spell);
                case "ITM":
                    var item = catalog.Find(key);
                    return item == null ? null : item.HasDisplayName ? OneLine(item.Name) : "未命名物品";
                case "CRE":
                    string title;
                    return catalog.EffectCreatures.TryGetValue(key, out title) ?
                        title.Length == 0 ? "未命名生物" : OneLine(title) : null;
                case "EFF":
                    uint opcode;
                    return catalog.ExternalEffects.TryGetValue(key, out opcode) ? ExternalEffectName(gameId, opcode) : null;
                case "SOURCE":
                    var matches = new[] { "SPL", "ITM", "EFF" }.Select(type =>
                    {
                        var value = ResolvedTitle(gameId, catalog, type, key);
                        return value == null ? null : KindLabel(type) + "「" + value + "」";
                    }).Where(value => value != null);
                    var joined = String.Join("／", matches);
                    return joined.Length == 0 ? null : joined;
                default: return null;
            }
        }

        internal static string Details(string gameId, ResourceCatalog catalog, ushort opcode, byte[] effect, bool compact)
        {
            if (catalog == null) return null;
            var references = new List<string>();
            uint mode = ItemBytes.U32(effect, 8), special = ItemBytes.U32(effect, 0x2c);
            var values = new[] { ItemBytes.U32(effect, 4), mode, special };
            for (int i = 0; i < values.Length; i++)
            {
                var field = EffectEditorFields.Find(gameId, catalog, opcode, i + 1, mode, special);
                if (field == null || !field.IsStringReference || values[i] == UInt32.MaxValue) continue;
                uint value = values[i];
                string text = value <= Int32.MaxValue ? OneLine(catalog.GetSearchableText((int)value)) : "";
                if (!SpellPicker.HasText(text))
                {
                    if (value != 0) references.Add(field.Label + "　找不到文字（#" + Number(value) + "）");
                    continue;
                }
                references.Add(field.Label + "　「" + Shorten(text, compact ? 34 : 185) + "」");
            }
            var kind = Kind(opcode);
            var key = EffectSemantics.Resource(effect);
            if (kind != null && key.Length > 0 && !key.Any(Char.IsControl))
            {
                string title = ResolvedTitle(gameId, catalog, kind, key);
                string meaning = title == null ? (HasPicker(kind) ? "目前遊戲未列出名稱" : "使用此代碼") : Shorten(title, compact ? 40 : 100);
                references.Add(KindLabel(kind) + "　" + meaning + "（" + key.ToUpperInvariant() + "）");
            }
            return references.Count == 0 ? null : String.Join(compact ? "　｜　" : "\n", references);
        }

        private static string ExternalEffectName(string gameId, uint code)
        {
            var info = code <= UInt16.MaxValue ? EffectOpcodeCatalog.Find(gameId, (int)code) : null;
            return info == null ? "未辨識的外部效果（#" + Number(code) + "）" : info.Name;
        }

        private static string OneLine(string text)
        {
            return String.Join(" ", (text ?? "").Split(new[] { '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries)).Trim();
        }

        private static string Shorten(string text, int length)
        {
            if (text.Length <= length) return text;
            return text.Substring(0, Char.IsHighSurrogate(text[length - 1]) ? length - 1 : length).TrimEnd() + "…";
        }

        private static KeyValuePair<string, string> Pair(string key, string title)
        {
            return new KeyValuePair<string, string>(key, title);
        }

        private static string Number(uint value) { return value.ToString(CultureInfo.InvariantCulture); }
    }
}
