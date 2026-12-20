using System;
using System.Collections.Generic;
using System.Linq;

namespace ThreeRealms
{
    internal static class SpellImmunityReference
    {
        private const string Unnamed = "未命名法術";

        internal static string PickerTitle(string gameId, SpellInfo spell, UiLanguage language = null)
        {
            if (language != null && language.English && !SpellPicker.HasTitle(spell))
            {
                if (IsBelhifetDisease(spell)) return "Disease (Strength and Constitution each -2)";
                string names = String.Join(", ", EffectNames(gameId, spell).Take(2).Select(language.Text));
                return names.Length == 0 ? "Unnamed spell" : "Unnamed spell (" + names + ")";
            }
            string title = Title(spell);
            if (title != null) return title;
            string effects = String.Join("、", EffectNames(gameId, spell).Take(2));
            return effects.Length == 0 ? Unnamed : Unnamed + "（含" + effects + "）";
        }

        internal static string Describe(ResourceCatalog catalog, string code, bool editor)
        {
            var spell = catalog == null ? null : catalog.FindSpell(code);
            string title = Title(spell);
            if (!editor) return title == null ? "免疫特定法術" : "免疫法術「" + title + "」";
            if (String.IsNullOrEmpty(code) || code.Any(Char.IsControl)) return "免疫法術：尚未選擇";
            string shownCode = code.ToUpperInvariant();
            if (spell == null) return "免疫法術：未找到法術資源（" + shownCode + "）";
            if (title == null) return "免疫法術：" + Unnamed + "（" + shownCode + "）";
            return "免疫法術「" + title + "」（" + shownCode + "）";
        }

        internal static string Details(string gameId, ResourceCatalog catalog, string code)
        {
            if (catalog == null || String.IsNullOrEmpty(code)) return null;
            var spell = catalog.FindSpell(code);
            if (spell == null) return "目前遊戲未讀到這筆法術。可保留原有代碼，也可按「選擇…」查看可用法術。";
            if (IsBelhifetDisease(spell))
                return "遊戲內部的致病效果。受影響的目標力量、體質各降低 2 點，持續 60 秒。";
            if (SpellPicker.HasText(spell.Description))
            {
                string[] description = SpellDescriptionLayout.Format(spell.Name, spell.Description);
                if (description.Length != 0) return String.Join("\n", description);
            }
            string effects = String.Join("、", EffectNames(gameId, spell).Take(6));
            return effects.Length == 0 ? "遊戲未提供這筆法術的文字說明。" : "資源內含效果　" + effects;
        }

        private static string Title(SpellInfo spell)
        {
            if (SpellPicker.HasTitle(spell))
                return String.Join(" ", spell.Name.Split(new[] { '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries)).Trim();
            return IsBelhifetDisease(spell) ? "疾病（力量、體質各 -2）" : null;
        }

        internal static bool IsBelhifetDisease(SpellInfo spell)
        {
            if (spell == null || !String.Equals(spell.Code, "BDBELDIS", StringComparison.OrdinalIgnoreCase)) return false;
            var disease = spell.Effects.Where(effect => effect.Opcode == 78 && effect.Target == 2 &&
                effect.Timing == 0 && effect.Amount == 2 && effect.Duration == 60).Select(effect => effect.Mode).ToArray();
            return disease.Contains(4u) && disease.Contains(6u);
        }

        private static IEnumerable<string> EffectNames(string gameId, SpellInfo spell)
        {
            return spell.Effects.Where(effect => !IsPresentationEffect(effect.Opcode))
                .Select(effect => EffectOpcodeCatalog.Find(gameId, effect.Opcode))
                .Where(effect => effect != null && effect.IsSelectable)
                .Select(effect => effect.Name).Distinct();
        }

        private static bool IsPresentationEffect(ushort opcode)
        {
            switch (opcode)
            {
                case 7: case 8: case 9: case 50: case 51: case 138: case 139: case 141:
                case 142: case 169: case 174: case 215: case 227: case 240: case 267: return true;
                default: return false;
            }
        }
    }
}
