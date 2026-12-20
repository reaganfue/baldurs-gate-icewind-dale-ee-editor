using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace ThreeRealms
{
    internal static class EffectSummaryChecks
    {
        const string Game = "BG2EE";
        const string SpellName = "火球術（測試）";
        const string SpellDescription = "遊戲文字表提供的法術描述。";
        static readonly UiLanguage English = new UiLanguage("en");
        static readonly List<string> Failures = new List<string>();

        static void Check(string label, string value, params string[] required)
        {
            if (required.Any(part => value.IndexOf(part, StringComparison.OrdinalIgnoreCase) < 0))
                Failures.Add(label + ": " + value);
        }

        static string Present(string method, ResourceCatalog catalog, byte[] effect, bool advanced = false)
        {
            var formatter = typeof(UiLanguage).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic);
            if (formatter == null)
                return EffectSemantics.Describe(Game, effect, true, catalog);
            var args = method == "EffectPreview"
                ? new object[] { Game, catalog, effect, advanced } : new object[] { Game, catalog, effect };
            return (string)formatter.Invoke(English, args);
        }

        static byte[] Effect(ushort opcode, int amount = 0, uint mode = 0, int special = 0, string resource = "")
        {
            var record = new byte[48];
            BitConverter.GetBytes(opcode).CopyTo(record, 0);
            BitConverter.GetBytes(amount).CopyTo(record, 4);
            BitConverter.GetBytes(mode).CopyTo(record, 8);
            BitConverter.GetBytes(special).CopyTo(record, 44);
            Encoding.ASCII.GetBytes(resource).CopyTo(record, 20);
            return record;
        }

        static ResourceCatalog Catalog(string workspace, bool includeSpell)
        {
            string root = Path.Combine(workspace, includeSpell ? "with-spell" : "without-spell");
            string locale = Path.Combine(root, "lang", "zh_TW");
            Directory.CreateDirectory(locale);
            using (var key = new BinaryWriter(File.Create(Path.Combine(root, "chitin.key"))))
            {
                key.Write(Encoding.ASCII.GetBytes("KEY V1  "));
                key.Write(new byte[8]);
                key.Write(24);
                key.Write(24);
            }
            byte[][] entries = new[] { SpellName, SpellDescription }.Select(Encoding.UTF8.GetBytes).ToArray();
            using (var dialog = new BinaryWriter(File.Create(Path.Combine(locale, "dialog.tlk"))))
            {
                dialog.Write(Encoding.ASCII.GetBytes("TLK V1  "));
                dialog.Write((ushort)0);
                dialog.Write(entries.Length);
                dialog.Write(18 + entries.Length * 26);
                int offset = 0;
                foreach (byte[] entry in entries)
                {
                    dialog.Write((ushort)1);
                    dialog.Write(new byte[16]);
                    dialog.Write(offset);
                    dialog.Write(entry.Length);
                    offset += entry.Length;
                }
                foreach (byte[] entry in entries) dialog.Write(entry);
            }
            if (includeSpell)
            {
                string overrides = Path.Combine(root, "override");
                Directory.CreateDirectory(overrides);
                var spell = new byte[114];
                Encoding.ASCII.GetBytes("SPL V1  ").CopyTo(spell, 0);
                BitConverter.GetBytes(1).CopyTo(spell, 0x50);
                File.WriteAllBytes(Path.Combine(overrides, "SPWI304.spl"), spell);
            }
            return ResourceCatalog.Open(root, "zh_TW");
        }

        static int Main()
        {
            string workspace = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "summary-fixtures");
            var withSpell = Catalog(workspace, true);
            var withoutSpell = Catalog(workspace, false);
            if (withSpell.FindSpell("SPWI304").Name != SpellName || withoutSpell.FindSpell("SPWI304") != null)
                throw new InvalidDataException("Unexpected spell fixture");

            byte[] spell = Effect(206, -1, resource: "SPWI304");
            Check("spell name and ID", Present("EffectSummary", withSpell, spell), "Spell immunity", "SPWI304", SpellName);
            Check("spell TLK description", Present("EffectPreview", withSpell, spell, true), "SPWI304", SpellDescription, "#206", "-1");
            Check("missing spell", Present("EffectPreview", withoutSpell, spell), "Spell immunity", "SPWI304", "not found");
            string defaultNotice = Present("EffectPreview", withSpell, Effect(206, 0, resource: "SPWI304"));
            Check("default message wins over TLK zero", defaultNotice, "Default message (hidden in EE 2.6)");
            if (defaultNotice.Contains(SpellName + " (#0)")) Failures.Add("Default notice overwritten by TLK zero");
            Check("attack timing", Present("EffectPreview", null, Effect(1, 3, 3)), "2, 5, 8");
            foreach (ushort color in new ushort[]{7,8})
                Check("unsafe palette", Present("EffectPreview", null, Effect(color)), "crash");
            Check("unsafe poison", Present("EffectPreview", null, Effect(25, 3, 5)), "crash");
            for (ushort code=0; code<=367; code++)
            {
                string guide=EffectParameterGuide.Format(code);
                if (guide==null) throw new InvalidDataException("Missing source guide #"+code);
                string preview=Present("EffectPreview", null, Effect(code));
                // A translated heading alone must not mask an empty outcome, parameter or note.
                string[] prefixes={"Effect: ", "Parameter 1: ", "Parameter 2: ", "Note: "};
                string[] lines=preview.Replace("\r\n","\n").Split('\n');
                int expected=guide.Contains("補充　") ? 4 : 3;
                for(int part=0;part<expected;part++)
                {
                    string prefix=prefixes[part];
                    string line=lines.LastOrDefault(s=>s.StartsWith(prefix,StringComparison.Ordinal));
                    if(line==null || String.IsNullOrWhiteSpace(line.Substring(prefix.Length)))
                        Failures.Add("Empty "+prefix+"in preview #"+code);
                }
                if (preview.Any(c=>c>='\u3400' && c<='\u9fff') || !preview.Contains("Parameter 1:") ||
                    !preview.Contains("Parameter 2:") || (guide.Contains("補充　") && !preview.Contains("Note:")))
                    Failures.Add("Missing or untranslated guidance for #"+code);
            }
            Check("armor class mode", Present("EffectSummary", null, Effect(0, -2, 4)), "Armor Class", "piercing", "-2");
            byte[] damage = Effect(12, -2, 8u << 16);
            BitConverter.GetBytes(2).CopyTo(damage, 28);
            BitConverter.GetBytes(6).CopyTo(damage, 32);
            Check("damage dice", Present("EffectSummary", null, damage), "Fire", "2d6-2");
            Check("poison rate", Present("EffectSummary", null, Effect(25, 3, 2)), "Poison", "3 damage per second");
            Check("poison mode guide", Present("EffectPreview", null, Effect(25, 3, 2)), "modes 0", "external EFF");
            Check("blocked opcode", Present("EffectSummary", null, Effect(101, mode: 25)), "Immune", "Poison", "#25");
            Check("unknown opcode", Present("EffectSummary", null, Effect(65000, -42, 4294967294u, resource: "MODREF")),
                "#65000", "-42", "4294967294", "MODREF");
            Check("creature damage", Present("EffectSummary", null, Effect(179, 129, 4, 4)), "damage", "Ogre", "+4", "129");
            Check("creature enchantment", Present("EffectPreview", null, Effect(344, 113, 4, 3), true),
                "Ogre", "113", "RACE.IDS", "enchantment", "3", "#344");
            Check("unknown creature", Present("EffectSummary", null, Effect(344, 87654, 140, 3)), "87654", "140", "3");
            Check("local variable", Present("EffectSummary", null, Effect(309, -3, 1, resource: "TestVar")), "local variable", "-3", "TestVar");

            foreach (string failure in Failures) Console.WriteLine(failure);
            if (Failures.Count > 0) return 1;
            Console.WriteLine("English effect summaries, previews and 368 guides passed.");
            return 0;
        }
    }
}
