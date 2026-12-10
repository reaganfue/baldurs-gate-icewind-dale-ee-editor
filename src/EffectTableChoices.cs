using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace ThreeRealms
{
    internal static class EffectTableChoices
    {
        private static readonly EffectValueChoice[] Empty = new EffectValueChoice[0];
        private static readonly string[] Names = { "MSCHOOL", "MSECTYPE", "WEAPPROF" };
        private static readonly ConditionalWeakTable<ResourceCatalog, Dictionary<string, EffectValueChoice[]>> Tables =
            new ConditionalWeakTable<ResourceCatalog, Dictionary<string, EffectValueChoice[]>>();
        private static readonly Dictionary<string, string> SchoolNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "None", "無" }, { "ABJURER", "防護" }, { "CONJURER", "咒法" }, { "DIVINER", "預言" },
            { "ENCHANTER", "附魔" }, { "ILLUSIONIST", "幻術" }, { "INVOKER", "塑能" },
            { "NECROMANCER", "死靈" }, { "TRANSMUTER", "變化" }, { "GENERALIST", "通才" },
            { "WILDMAGE", "狂野魔法" }
        };
        private static readonly Dictionary<string, string> TypeNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "None", "無" }, { "SpellProtections", "法術防護" }, { "SpecificProtections", "特定防護" },
            { "IllusionaryProtections", "幻術防護" }, { "MagicAttack", "魔法攻擊" }, { "DivinationAttack", "預言攻擊" },
            { "Conjuration", "咒法" }, { "CombatProtections", "戰鬥防護" }, { "Contingency", "意外術" },
            { "Battleground", "戰場" }, { "OffensiveDamage", "傷害" }, { "Disabling", "妨礙" },
            { "Combination", "組合" }, { "Non-combat", "非戰鬥" }
        };
        // Match row symbols, so translating a known weapon doesn't assume its code in an override.
        private static readonly Dictionary<string, int> WeaponSymbols = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "BASTARDSWORD", 89 }, { "LONGSWORD", 90 }, { "SHORTSWORD", 91 }, { "AXE", 92 },
            { "TWOHANDEDSWORD", 93 }, { "KATANA", 94 }, { "SCIMITARWAKISASHININJATO", 95 }, { "DAGGER", 96 },
            { "WARHAMMER", 97 }, { "SPEAR", 98 }, { "HALBERD", 99 }, { "FLAILMORNINGSTAR", 100 }, { "MACE", 101 },
            { "QUARTERSTAFF", 102 }, { "CROSSBOW", 103 }, { "LONGBOW", 104 }, { "SHORTBOW", 105 }, { "DART", 106 },
            { "SLING", 107 }, { "2HANDED", 111 }, { "SWORDANDSHIELD", 112 }, { "SINGLEWEAPON", 113 },
            { "2WEAPON", 114 }, { "CLUB", 115 }
        };

        internal static EffectValueChoice[] Read(ResourceCatalog catalog, string table)
        {
            if (catalog == null || table == null) return Empty;
            var tables = Tables.GetValue(catalog, data => Names.ToDictionary(
                name => name, name => Parse(data, name), StringComparer.OrdinalIgnoreCase));
            EffectValueChoice[] result;
            return tables.TryGetValue(table, out result) ? result : Empty;
        }

        private static EffectValueChoice[] Parse(ResourceCatalog catalog, string name)
        {
            bool weapon = name == "WEAPPROF";
            using (var reader = new StringReader(catalog.GetRuleTable(name)))
            using (var rows = Fields(reader).GetEnumerator())
            {
                if (!rows.MoveNext() || !rows.Current.SequenceEqual(new[] { "2DA", "V1.0" }, StringComparer.OrdinalIgnoreCase))
                    return Empty;
                if (!rows.MoveNext() || !rows.MoveNext()) return Empty;

                var columns = rows.Current;
                int textColumn = Column(columns, weapon ? "NAME_REF" : "RES_REF");
                int idColumn = weapon ? Column(columns, "ID") : 0;
                if (textColumn < 0 || idColumn < 0) return Empty;

                var choices = new Dictionary<uint, EffectValueChoice>();
                for (uint ordinal = 0; rows.MoveNext(); ordinal++)
                {
                    string[] row = rows.Current;
                    uint id = ordinal;
                    if (weapon && (row.Length <= idColumn || !UInt32.TryParse(row[idColumn],
                        NumberStyles.Integer, CultureInfo.InvariantCulture, out id))) continue;
                    if (choices.ContainsKey(id)) continue;
                    string symbol = row[0];
                    string label = KnownName(name, symbol);
                    if (String.IsNullOrEmpty(label) && row.Length > textColumn)
                        label = ReadLabel(catalog, row[textColumn]);
                    if (String.IsNullOrWhiteSpace(label))
                        label = weapon ? "未命名專擅" : symbol.Replace('_', ' ');
                    choices.Add(id, new EffectValueChoice(id, label, name + ".2DA  ·  " + symbol, showValue: true));
                }
                return choices.Values.OrderBy(choice => choice.Value).ToArray();
            }
        }

        private static int Column(string[] columns, string name)
        {
            int index = Array.FindIndex(columns, value => String.Equals(value, name, StringComparison.OrdinalIgnoreCase));
            return index < 0 ? -1 : index + 1;
        }

        private static string KnownName(string table, string symbol)
        {
            if (table == "WEAPPROF")
            {
                int canonicalCode;
                if (!WeaponSymbols.TryGetValue(symbol, out canonicalCode)) return null;
                var known = CharacterSkills.WeaponProficiencies.FirstOrDefault(skill => skill.Code == canonicalCode);
                return known == null ? null : known.Label;
            }
            string label;
            return (table == "MSCHOOL" ? SchoolNames : TypeNames).TryGetValue(symbol, out label) ? label : null;
        }

        private static string ReadLabel(ResourceCatalog catalog, string token)
        {
            int reference;
            if (!Int32.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out reference) || reference < 0)
                return null;
            try
            {
                return String.Join(" ", catalog.GetText(reference).Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
            }
            catch (DecoderFallbackException)
            {
                return null;
            }
        }

        private static IEnumerable<string[]> Fields(StringReader reader)
        {
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                int comment = line.IndexOf("//", StringComparison.Ordinal);
                if (comment >= 0) line = line.Substring(0, comment);
                string[] tokens = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                if (tokens.Length > 0) yield return tokens;
            }
        }
    }
}
