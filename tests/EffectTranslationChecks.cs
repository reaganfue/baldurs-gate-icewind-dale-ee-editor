using System;
using System.Collections.Generic;
using System.Linq;

namespace ThreeRealms
{
    // Use clean en_US game tables. Do not treat editable game text as a UI translation.
    internal static class EffectTranslationChecks
    {
        static readonly UiLanguage English = new UiLanguage("en");
        static readonly HashSet<string> Sources = new HashSet<string>();
        static int gaps;

        static void Check(string location, string kind, string source, string translated)
        {
            if (String.IsNullOrEmpty(source) || !Sources.Add(kind + "\t" + source)) return;
            if (!String.IsNullOrWhiteSpace(translated) && !translated.Any(c => c >= '\u3400' && c <= '\u9fff')) return;
            gaps++;
            Console.WriteLine("FAIL {0} {1}: {2}", location, kind, source);
        }

        static void Scan(string game, ResourceCatalog catalog)
        {
            foreach (var effect in EffectOpcodeCatalog.Choices(game))
            {
                ushort opcode = (ushort)effect.Code;
                string id = game + " #" + opcode;
                Check(id, "name", effect.Name, English.Text(effect.Name));
                Check(id, "help", effect.Description, English.Text(effect.Description));
                var modes = new HashSet<uint>(Enumerable.Range(0, 12).Select(i => (uint)i));
                var second = EffectEditorFields.Find(game, catalog, opcode, 2, 0, 0);
                // Include the full SPLPROT table. Large ID lists such as projectiles are data, not switches.
                if (second != null && (second.Choices.Length < 100 || EffectCreatureConditions.Applies(opcode)))
                    foreach (var choice in second.Choices) modes.Add(unchecked((uint)choice.Value));
                foreach (uint special in opcode == 328 ? new uint[]{0,1} : new uint[]{0})
                foreach (uint mode in modes)
                for (int slot = 1; slot <= 3; slot++)
                {
                    string part = id + " mode " + mode + " field " + slot + " special " + special;
                    var field = EffectEditorFields.Find(game, catalog, opcode, slot, mode, special);
                    if (field == null && slot == 3) continue;
                    string name = field == null ? EffectSemantics.ParameterLabel(opcode, slot) : field.Label;
                    string help = field == null ? EffectSemantics.ParameterHelp(opcode, slot) : field.Help;
                    Check(part, "label", name, English.EffectFieldName(name));
                    Check(part, "hint", help, English.EffectHint(help));
                    var choices = field == null ? EffectSemantics.ParameterChoices(game, opcode, slot) : field.Choices;
                    if (choices == null) continue;
                    foreach (var choice in choices)
                    {
                        var localized = choice.Localize(English);
                        if (localized.Value != choice.Value) throw new InvalidOperationException(part);
                        Check(part, "option", choice.Label, localized.Label);
                        Check(part, "option help", choice.Help, localized.Help);
                    }
                }
            }
        }

        static int Main(string[] args)
        {
            if (args.Length != 0 && args.Length != 3) return 2;
            int index = 0;
            foreach (string game in new[]{"BGEE","BG2EE","IWDEE"})
            {
                Scan(game, null);
                if (args.Length != 0) Scan(game, ResourceCatalog.Open(args[index++], "en_US"));
            }
            Console.WriteLine("Effect labels, hints and options: {0} distinct source strings by category, {1} gaps ({2}).",
                Sources.Count, gaps, args.Length == 0 ? "built-in" : "built-in and en_US");
            return gaps == 0 ? 0 : 1;
        }
    }
}
