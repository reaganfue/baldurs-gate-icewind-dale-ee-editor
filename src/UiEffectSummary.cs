using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ThreeRealms
{
    internal sealed partial class UiLanguage
    {
        private static readonly string[] ArmorModes =
            { "Armor Class bonus", "Armor Class vs. crushing", "Armor Class vs. missiles",
              "Armor Class vs. piercing", "Armor Class vs. slashing", "Base Armor Class" };
        private static readonly uint[] ArmorModeCodes = { 0, 1, 2, 4, 8, 16 };
        private static readonly string[] DamageTypes =
            { "Crushing", "Acid", "Cold", "Electricity", "Fire", "Piercing", "Poison", "Magic",
              "Missile", "Slashing", "Magical fire", "Magical cold", "Nonlethal" };
        private static readonly uint[] DamageTypeCodes = { 0, 1, 2, 4, 8, 16, 32, 64, 128, 256, 512, 1024, 2048 };
        private static readonly string[] EffectParameterNames = { "Parameter 1", "Parameter 2", "Special" };
        private static readonly int[] EffectParameterOffsets = { 4, 8, 0x2c };

        internal string EffectSummary(string gameId, ResourceCatalog resources, byte[] record)
        {
            if (record == null || record.Length != EquipmentEffects.RecordSize) return "Unreadable effect";
            ushort opcode = (ushort)ItemBytes.U16(record, 0);
            return JoinEffectParts(" | ", EffectOutcome(gameId, resources, record, opcode) ?? EffectTitle(gameId, opcode),
                EffectSelection(gameId, resources, record, opcode),
                EffectSettings(gameId, resources, record, opcode, false),
                EffectReferences(gameId, resources, record, opcode, true));
        }

        internal string EffectPreview(string gameId, ResourceCatalog resources, byte[] record, bool advanced)
        {
            if (record == null || record.Length != EquipmentEffects.RecordSize) return "Unreadable effect";
            ushort opcode = (ushort)ItemBytes.U16(record, 0);
            string outcome = EffectOutcome(gameId, resources, record, opcode) ?? EffectTitle(gameId, opcode);
            var info = EffectOpcodeCatalog.Find(gameId, opcode);
            if (advanced && info != null) outcome += " [#" + EffectNumber(opcode) + "]";
            string settings = EffectSettings(gameId, resources, record, opcode, advanced);
            string current = JoinEffectParts(Environment.NewLine, "Current setting: " + outcome,
                EffectSelection(gameId, resources, record, opcode),
                settings == null ? null : "Current fields: " + settings);
            return JoinEffectParts(Environment.NewLine + Environment.NewLine, current,
                EffectReferences(gameId, resources, record, opcode, false), EffectParameterGuide.Format(opcode, this)
                    ?? "The behavior of this opcode is unverified. Keep the original values when editing an existing effect.");
        }

        private string EffectOutcome(string gameId, ResourceCatalog resources, byte[] record, ushort opcode)
        {
            int amount = BitConverter.ToInt32(record, 4);
            uint mode = ItemBytes.U32(record, 8);
            int special = BitConverter.ToInt32(record, 0x2c);
            string resource = EffectSemantics.Resource(record);
            switch (opcode)
            {
                case 0:
                    int armor = Array.IndexOf(ArmorModeCodes, mode);
                    return armor < 0 ? null : ArmorModes[armor] + ": " + (mode == 16 ? EffectNumber(amount) : EffectSigned(amount));
                case 1:
                    if (mode == 2) return "Attacks per round: scale the original encoding to " + EffectNumber(amount) + "%";
                    if (mode > 3 || amount < -10 || amount > 10) return null;
                    decimal attacks = EffectParameterCatalog.Attacks(amount);
                    return "Attacks per round: " + (mode == 0 ? attacks.ToString("+0.##;-0.##;0", CultureInfo.InvariantCulture)
                        : (mode == 3 ? "final value " : "set to ") + attacks.ToString(CultureInfo.InvariantCulture));
                case 12:
                    return EffectDamage(record, mode, amount);
                case 25:
                    if (amount <= 0 || mode > 3) return null;
                    if (mode <= 1) return "Poison: 1 damage per second" + (mode == 1 ? " (limited by remaining HP)" : "");
                    return mode == 2 ? "Poison: " + EffectNumber(amount) + " damage per second"
                        : "Poison: 1 damage every " + EffectNumber(amount) + " seconds";
                case 101:
                    return "Immune to " + (mode <= UInt16.MaxValue ? EffectTitle(gameId, mode, true)
                        : "unknown effect #" + EffectNumber(mode));
                case 126: case 176:
                    if (mode == 0) return "Movement speed: " + EffectSigned(amount);
                    if (mode == 1) return "Movement speed: set to " + EffectNumber(amount);
                    if (mode == 2 || mode == 5) return "Movement speed: " + EffectNumber(amount) + "% of original speed"
                        + (mode == 2 ? " (does not stack)" : " (stacks multiplicatively)");
                    break;
                case 130:
                    int bless = amount & 0xff;
                    if (bless == 0) return "Bless: morale +5";
                    if (bless <= SByte.MaxValue)
                        return "Bless: attack rolls " + EffectSigned(bless) + ", weapon damage " + EffectSigned(bless) + ", morale +5";
                    break;
                case 142: case 169: case 240:
                    var icon = EffectOpcodeCatalog.PortraitIcons(gameId).FirstOrDefault(choice => choice.Value == mode);
                    string iconAction = opcode == 142 ? "Show" : opcode == 169 ? "Block" : "Remove";
                    return iconAction + " portrait icon " + (icon == null ? "" : EffectChoiceCaption(icon) + " ") + "#" + EffectNumber(mode);
                case 173:
                    return "Poison resistance: " + EffectSigned(amount) + "%";
                case 178: case 179: case 344:
                    string target = EffectCreatureCaption(gameId, resources, record, opcode);
                    if (opcode == 344) return "Against " + target + ": use enchantment " + EffectNumber(special) +
                        " to determine whether the weapon can hit";
                    return (opcode == 178 ? "Attack rolls " : "Damage ") + EffectSigned(special) + " against " + target;
                case 206:
                    if (resource.Length == 0) return "Spell immunity: no spell selected";
                    var spell = resources == null ? null : resources.FindSpell(resource);
                    return "Spell immunity: " + (SpellPicker.HasTitle(spell) ? EffectSingleLine(spell.Name)
                        : IsInternalDisease(spell) ? "Disease (Strength and Constitution each -2)" :
                          spell != null ? "Unnamed spell" : resources == null ? "Spell catalog unavailable" : "Spell resource not found")
                        + " (" + EffectSafeResource(resource) + ")";
                case 309:
                    string variable = resource.Length == 0 ? "unnamed" : EffectSafeResource(resource);
                    if (mode == 0) return "Actor local variable " + variable + ": set to " + EffectNumber(amount);
                    if (mode == 1) return "Actor local variable " + variable + ": " + EffectSigned(amount);
                    return "Actor local variable " + variable + ": unknown operation " + EffectNumber(mode);
                case 310:
                    if (mode == 0) return "Disable immunity to Time Stop";
                    if (mode == 1) return "Immune to Time Stop";
                    break;
            }
            var preset = EquipmentEffectOptions.Read(record);
            if (preset == null) return null;
            string label = Text(preset.Label);
            return EffectHasHan(label) ? null : label + ": " + preset.FormatAmount(preset.ReadAmount(record));
        }

        private static string EffectDamage(byte[] record, uint mode, int amount)
        {
            uint operation = mode & 0xffffu;
            int type = Array.IndexOf(DamageTypeCodes, mode >> 16);
            if (type < 0) return null;
            switch (operation)
            {
                case 0:
                    uint dice = ItemBytes.U32(record, 0x1c), sides = ItemBytes.U32(record, 0x20);
                    string value = dice == 0 || sides == 0 ? EffectNumber(amount) : EffectNumber(dice) + "d" + EffectNumber(sides)
                        + (amount == 0 ? "" : EffectSigned(amount));
                    return DamageTypes[type] + " damage: " + value;
                case 1: return "Set current HP to " + EffectNumber(amount);
                case 2: return "Set current HP to " + EffectNumber(amount) + "%";
                case 3: return "Remove " + EffectNumber(amount) + "% of HP";
                default: return null;
            }
        }

        internal string EffectTitle(string gameId, uint opcode, bool includeId = false)
        {
            var info = opcode <= UInt16.MaxValue ? EffectOpcodeCatalog.Find(gameId, (int)opcode) : null;
            if (info == null) return "Unknown effect #" + EffectNumber(opcode);
            string label = Text(info.Name);
            if (EffectHasHan(label)) label = info.ReferenceName;
            if (EffectHasHan(label)) return "Effect #" + EffectNumber(opcode);
            return label + (includeId ? " #" + EffectNumber(opcode) : "");
        }

        private string EffectCreatureCaption(string gameId, ResourceCatalog resources, byte[] record, ushort opcode)
        {
            uint value = ItemBytes.U32(record, 4), mode = ItemBytes.U32(record, 8);
            var field = EffectEditorFields.Find(gameId, resources, opcode, 1, mode, ItemBytes.U32(record, 0x2c));
            var choice = field == null ? null : field.Choices.FirstOrDefault(c => c.Value == value);
            string label = choice == null ? EffectParameterCatalog.CreatureLabel(opcode, mode, value) : choice.Label;
            switch (label)
            {
                case "食人魔": return "Ogre";
                case "獸化人類": return "Lycanthrope";
                case "巨魔（食人魔類）": return opcode == 179 ? "Ogre-like creatures" : "Troll (ogre-like creatures)";
                case "所有生物": return "all creatures";
            }
            string english = choice == null ? Text(label) : EffectChoiceCaption(choice);
            return string.IsNullOrEmpty(english) || EffectHasHan(english) ? "creature value " + EffectNumber(value) : english;
        }

        private string EffectSelection(string gameId, ResourceCatalog resources, byte[] record, ushort opcode)
        {
            uint value = ItemBytes.U32(record, 4), mode = ItemBytes.U32(record, 8);
            if (EffectCreatureConditions.Applies(opcode))
                return "SPLPROT.2DA condition #" + EffectNumber(mode) + " (match value " + EffectNumber(value) + ")";
            if (!EffectParameterCatalog.CreatureUsesSelector(opcode) &&
                EffectParameterCatalog.CreatureTable(opcode, 0) == 0) return null;
            if (opcode == 319 && (mode == 10 || mode == 11)) return null;
            string table = EffectParameterCatalog.CreatureIdsFile(opcode, mode);
            return table == null ? "Creature selector " + EffectNumber(mode) + ", value " + EffectNumber(value) + " (unmapped)"
                : (opcode == 72 ? "Set " : "Match ") + table + " (selector " + EffectNumber(mode) + "): "
                    + EffectCreatureCaption(gameId, resources, record, opcode) + " [" + EffectNumber(value) + "]";
        }

        private string EffectSettings(string gameId, ResourceCatalog resources, byte[] record, ushort opcode, bool showRaw)
        {
            uint mode = ItemBytes.U32(record, 8), special = ItemBytes.U32(record, 0x2c);
            var fields = new List<string>();
            for (int index = 0; index < EffectParameterNames.Length; index++)
            {
                uint value = ItemBytes.U32(record, EffectParameterOffsets[index]);
                var field = EffectEditorFields.Find(gameId, resources, opcode, index + 1, mode, special);
                if ((field == null || field.IsUnused) && !showRaw && value == 0) continue;
                if (field != null && field.IsStringReference) continue;
                string label = EffectFieldCaption(field, index);
                var choice = field == null ? null : field.Choices.FirstOrDefault(c => unchecked((uint)c.Value) == value);
                string caption = choice == null ? null : EffectChoiceCaption(choice);
                bool unsigned = field == null ? index == 1 : field.DisplayUnsigned || field.Choices.Any(c => c.Value > Int32.MaxValue);
                string number = EffectNumber(unsigned ? (long)value : unchecked((int)value));
                if (opcode == 206 && index == 0 && value == UInt32.MaxValue) number = "-1 / " + number;
                fields.Add(label + ": " + (caption != null ? caption + " [" + number + "]"
                    : choice == null && field != null && field.Choices.Length != 0 ? "custom value " + number : number));
            }
            return fields.Count == 0 ? null : String.Join(" | ", fields);
        }

        private string EffectFieldCaption(EffectParameterInfo field, int index)
        {
            string label = field == null || field.IsUnused ? null : EffectFieldName(field.Label);
            return String.IsNullOrEmpty(label) || EffectHasHan(label) ? EffectParameterNames[index] : label;
        }

        private string EffectChoiceCaption(EffectValueChoice choice)
        {
            string label = EffectOption(choice);
            if (!EffectHasHan(label)) return label;
            return SpellPicker.HasText(choice.Help) && !EffectHasHan(choice.Help) ? choice.Help : null;
        }

        private string EffectReferences(string gameId, ResourceCatalog resources, byte[] record, ushort opcode, bool compact)
        {
            var references = new List<string>();
            uint mode = ItemBytes.U32(record, 8), special = ItemBytes.U32(record, 0x2c);
            for (int index = 0; index < EffectParameterNames.Length; index++)
            {
                var field = EffectEditorFields.Find(gameId, resources, opcode, index + 1, mode, special);
                if (field == null || !field.IsStringReference) continue;
                uint value = ItemBytes.U32(record, EffectParameterOffsets[index]);
                string label = EffectFieldCaption(field, index);
                string gameText = resources == null || value > Int32.MaxValue ? null : resources.GetSearchableText((int)value);
                var choice = field.Choices.FirstOrDefault(c => unchecked((uint)c.Value) == value);
                string display = choice == null ? null : EffectChoiceCaption(choice);
                string id = value == UInt32.MaxValue ? "-1" : "#" + EffectNumber(value);
                if (SpellPicker.HasText(gameText)) display = EffectSingleLine(gameText);
                if (display == null && resources != null) display = "Text not found";
                references.Add(label + ": " +
                    (display == null ? id : display + " (" + id + ")"));
            }
            string key = EffectSemantics.Resource(record);
            if (key.Length != 0 && opcode != 309)
            {
                string kind = EffectEditorReferences.Kind(opcode);
                if (opcode == 206)
                {
                    if (!compact) references.Add(EffectSpellDetails(gameId, resources, key));
                }
                else references.Add(EffectResourceReference(gameId, resources, kind, key));
            }
            return JoinEffectParts(compact ? " | " : Environment.NewLine, references.ToArray());
        }

        private string EffectResourceReference(string gameId, ResourceCatalog resources, string kind, string key)
        {
            if (kind == "SOURCE")
            {
                var possible = new[] { "SPL", "ITM", "EFF" }.Select(type => EffectReferenceTitle(gameId, resources, type, key))
                    .Where(title => title != null).ToArray();
                if (possible.Length != 0) return "Source " + EffectSafeResource(key) + ": " + String.Join(" / ", possible);
            }
            string titleText = EffectReferenceTitle(gameId, resources, kind, key);
            return (kind ?? "Resource") + " " + EffectSafeResource(key) + (titleText == null ?
                (resources != null && EffectEditorReferences.HasPicker(kind) ? ": resource not found" : "")
                : ": " + titleText);
        }

        private string EffectReferenceTitle(string gameId, ResourceCatalog resources, string kind, string key)
        {
            if (resources == null || key.Any(Char.IsControl)) return null;
            switch (kind)
            {
                case "SPL":
                    var spell = resources.FindSpell(key);
                    return spell == null ? null : SpellPicker.HasTitle(spell) ? EffectSingleLine(spell.Name) : "Unnamed spell";
                case "ITM":
                    var item = resources.Find(key);
                    return item == null ? null : item.HasDisplayName ? EffectSingleLine(item.Name) : "Unnamed item";
                case "CRE":
                    string creature;
                    return resources.EffectCreatures.TryGetValue(key, out creature) ?
                        (SpellPicker.HasText(creature) ? EffectSingleLine(creature) : "Unnamed creature") : null;
                case "EFF":
                    uint effect;
                    return resources.ExternalEffects.TryGetValue(key, out effect) ? EffectTitle(gameId, effect, true) : null;
                default:
                    return null;
            }
        }

        private string EffectSpellDetails(string gameId, ResourceCatalog resources, string key)
        {
            if (resources == null) return null;
            var spell = resources.FindSpell(key);
            if (spell == null) return "Keep the stored SPL code or use Choose to select a spell from the current game.";
            if (SpellPicker.HasText(spell.Description)) return spell.Description;
            if (IsInternalDisease(spell))
                return "Internal disease effect: Strength and Constitution each decrease by 2 for 60 seconds.";
            string list = String.Join(", ", spell.Effects.Select(effect => EffectOpcodeCatalog.Find(gameId, effect.Opcode))
                .Where(info => info != null && info.IsSelectable).Select(info => EffectTitle(gameId, (uint)info.Code)).Distinct().Take(6));
            return list.Length == 0 ? "The game supplies no spell description." : "Effects in this spell: " + list;
        }

        private static bool IsInternalDisease(SpellInfo spell)
        {
            return spell != null && !SpellPicker.HasTitle(spell) && SpellImmunityReference.IsBelhifetDisease(spell);
        }

        private static string JoinEffectParts(string separator, params string[] parts)
        {
            string result = String.Join(separator, parts.Where(part => !String.IsNullOrWhiteSpace(part)));
            return result.Length == 0 ? null : result;
        }

        private static string EffectSafeResource(string resource)
        {
            return String.Concat(resource.Select(ch => Char.IsControl(ch) ? "\\x" + ((int)ch).ToString("X2", CultureInfo.InvariantCulture) : ch.ToString()));
        }

        private static string EffectSingleLine(string text)
        {
            return String.Join(" ", text.Split(new[] { '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries)).Trim();
        }

        private static bool EffectHasHan(string value)
        {
            return value != null && value.Any(ch => ch >= '\u3400' && ch <= '\u9fff');
        }

        private static string EffectNumber(long value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string EffectSigned(int value) { return value.ToString("+0;-0;0", CultureInfo.InvariantCulture); }
    }
}
