using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

namespace ThreeRealms
{
    internal static class Bg2StoryChecks
    {
        internal static int Main(string[] args)
        {
            try
            {
                Run();
                Console.WriteLine("BG2 story checks passed.");
                if (args.Length == 2 && args[0] == "--installed") CheckInstalled(args[1]);
                else Expect(args.Length == 0, "Use --installed with the BG2EE game directory.");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                return 1;
            }
        }

        internal static void Run()
        {
            var type = typeof(Bg2StoryChecks).Assembly.GetType("ThreeRealms.Bg2Story");
            Expect(type != null, "BG2 story rules are missing.");
            var rules = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            foreach (object rule in (IEnumerable)Read(type, null, "Rules"))
            {
                string key = Get<string>(rule, "Key");
                Expect(Regex.IsMatch(key, @"\A[A-Z0-9_]{1,32}\z") && !rules.ContainsKey(key), "Invalid or duplicate BG2 story key: " + key);
                rules.Add(key, rule);
                Expect(!String.IsNullOrWhiteSpace(Get<string>(rule, "Title")) &&
                    !String.IsNullOrWhiteSpace(Get<string>(rule, "Description")), "Missing BG2 story explanation: " + key);

                int[] values = Choices(rule).Select(choice => Get<int>(choice, "Value")).ToArray();
                Expect(values.Length > 1 && values.Distinct().Count() == values.Length, "Duplicate or missing choices: " + key);
                Expect(Choices(rule).All(choice => !String.IsNullOrWhiteSpace(Get<string>(choice, "Label"))),
                    "Missing choice label: " + key);
                foreach (string related in Get<string[]>(rule, "Related"))
                    Expect(related != key && Regex.IsMatch(related, @"\A[A-Z0-9_]{1,32}\z"), "Invalid related key: " + key);
            }

            AssertRule(rules, "AERIEROMANCEACTIVE", "戀愛與感情", "BAERIE.DLG", 0, 1, 2, 3);
            AssertRule(rules, "AERIEMATCH", "戀愛與感情", "BALDUR.BCS", 0, 1);
            AssertRule(rules, "HEXXATROMANCEACTIVE", "戀愛與感情", "HEXXATJ.DLG", 0, 1, 2, 3);
            AssertRule(rules, "NEERA_ROMANCE", "跨代相關", "NEERA.BCS", 0, 3);
            AssertRule(rules, "DORN_ROMANCE_2", "跨代相關", "DORN.BCS", 0, 2);
            AssertRule(rules, "RASAAD_ROMANCE", "跨代相關", "RASAAD.DLG", 0, 3);
            AssertRule(rules, "BD_HAVE_SOD", "跨代相關", "AR0808.BCS", 0, 1);
            AssertRule(rules, "BODHIJOB", "勢力與陣營", "BODHI.DLG", 0, 1, 2, 3, 4, 5);
            AssertRule(rules, "WORKINGFORARAN", "勢力與陣營", "GAELAN.DLG", 0, 1);
            AssertRule(rules, "JAHEIRACURSED", "任務進度", "JAHEIRAJ.DLG", 0, 1, 2, 3, 4, 5, 6, 7, 8, 10);
            AssertRule(rules, "OHH_CABRINA", "任務進度", "OHHCABRI.DLG", 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11);
            AssertRule(rules, "OHH_HEXXATMORTAL", "同伴與關係", "OHHMORTL.BCS", 0, 1, 2, 3);
            AssertRule(rules, "IMOENGIVESOUL", "同伴與關係", "SAREV25A.DLG", 0, 1, 2);
            AssertRule(rules, "SAREVOKALIVE", "同伴與關係", "SAREV25A.DLG", 0, 1, 2, 3, 4);
            AssertRule(rules, "JANLISSAPLOT", "任務進度", "JANJ.DLG", 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 20, 21);
            AssertRule(rules, "EDWINJOB", "任務進度", "EDWIN.DLG", 1, 3, 4, 5, 7, 8);
            AssertRule(rules, "KEEPPLOT", "勢力與陣營", "KPDOMO01.DLG", 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 20);
            AssertRule(rules, "PALADINORDER", "勢力與陣營", "HPRELATE.DLG", 0, 1, 2, 3);
            AssertRule(rules, "PALADINPLOT", "勢力與陣營", "DEMSON.DLG", 1, 8, 9, 10, 11, 12, 20, 21, 22, 30, 60, 99);
            AssertRule(rules, "RANGERPROTECTOR", "勢力與陣營", "UHMAY01.DLG", 0, 1, 2, 3, 4, 6);
            AssertRule(rules, "DRUIDQUEST2", "任務進度", "DRSHSP01.DLG", 0, 1, 2);
            AssertRule(rules, "PLAYINVESTMENT", "勢力與陣營", "BDHIGG01.DLG", 0, 1, 2, 3, 4, 5);
            AssertRule(rules, "TANNERPLOT2", "任務進度", "TRSKIN01.DLG", 1, 2, 3, 4, 5, 6);
            AssertRule(rules, "OHH_CABRINA25", "任務進度", "OHHCAB25.DLG", -1, 0, 1, 2, 3);
            AssertRule(rules, "OHN_TELANA_PLOT", "任務進度", "OHNTELAN.DLG", 0, 1, 2, 3, 4, 5);
            AssertRule(rules, "PLAYERLOOKSLIKEDROW", "地區與事件", "UDSILVER.DLG", 0, 1);
            Expect(Get<string[]>(rules["KEEPPLOT"], "Related").Contains("KPREVOLT"),
                "The castle events must expose unrest separately from stage.");
            Expect(Get<string[]>(rules["DROWCITYHOSTILE"], "Related").Contains("PLAYERLOOKSLIKEDROW"),
                "The drow city's hostility must expose disguise as a separate condition.");
            foreach (string key in new[] { "JANLISSAPLOT", "KEEPPLOT", "PALADINORDER", "TANNERPLOT2", "OHH_CABRINA25" })
                Expect(StoryCatalog.Story("BG2EE").Any(rule => rule.Key == key) &&
                    !StoryCatalog.Story("BGEE").Any(rule => rule.Key == key),
                    "Expanded story rule must appear only in the BG2 catalog: " + key);
            Expect(Get<string[]>(rules["WORKINGFORARAN"], "Related").Contains("WORKINGFORBODHI"),
                "Aran's faction choice must show Bodhi's flag as a related condition.");
            Expect(Get<string[]>(rules["AERIEROMANCEACTIVE"], "Related").Contains("AERIEMATCH"),
                "Aerie's eligibility must be shown separately from the active romance flag.");
        }

        private static void CheckInstalled(string root)
        {
            WorldReferences references = WorldReferences.Load(root, "zh_CN");
            Expect(references.Readable && !references.Incomplete, "Could not read full BG2EE script index.");
            var names = new HashSet<string>(references.Names, StringComparer.OrdinalIgnoreCase);
            foreach (StoryRule rule in Bg2Story.Rules)
            {
                string[] sources = references.Sources(rule.Key);
                foreach (string name in rule.Sources.Split('、'))
                    Expect(sources.Contains(name, StringComparer.OrdinalIgnoreCase), "Missing direct BG2EE reference: " + rule.Key + " " + name);
                foreach (string key in rule.Related)
                {
                    // Dead("name") is indexed as a derived death record, outside the direct GLOBAL name list.
                    if (key.StartsWith("SPRITE_IS_DEAD", StringComparison.Ordinal))
                    {
                        string script = rule.Key == "MAZZYWONFIGHT" ? "MAZZY.BCS" :
                            rule.Key == "GORFWONFIGHT" ? "GORF.BCS" : null;
                        Expect(script != null && references.Details(key).Any(reference =>
                            reference.Source.Equals(script, StringComparison.OrdinalIgnoreCase) &&
                            reference.Kind == "判斷" && reference.Expression.Contains("死亡紀錄")),
                            "Missing BG2EE opponent death check: " + rule.Key + " " + key);
                    }
                    else Expect(names.Contains(key), "Missing related BG2EE condition: " + rule.Key + " " + key);
                }
                var numeric = references.Details(rule.Key).Where(reference =>
                    reference.Kind == "寫入" && reference.Expression.StartsWith("將本值設為 ", StringComparison.Ordinal) ||
                    reference.Kind == "判斷" && (reference.Expression.StartsWith("判斷本值 = ", StringComparison.Ordinal) ||
                        reference.Expression.StartsWith("判斷本值 ≠ ", StringComparison.Ordinal)));
                foreach (StoryChoice choice in rule.Choices.Where(choice => choice.Value != 0))
                    Expect(numeric.Any(reference => reference.Value == choice.Value),
                        "Missing exact BG2EE choice operand: " + rule.Key + " " + choice.Value);
            }
            Console.WriteLine("BG2 story references and exact nonzero choice operands verified for {0} rules.", Bg2Story.Rules.Length);
        }

        private static IEnumerable<object> Choices(object rule)
        {
            return ((IEnumerable)Read(rule.GetType(), rule, "Choices")).Cast<object>();
        }

        private static void AssertRule(Dictionary<string, object> rules, string key, string category, string source, params int[] values)
        {
            object rule;
            Expect(rules.TryGetValue(key, out rule), "Missing BG2 story rule: " + key);
            Expect(Get<string>(rule, "Category") == category, "Unexpected classification: " + key);
            Expect(Get<string>(rule, "Sources").Contains(source), "Missing verified resource: " + key);
            Expect(Choices(rule).Select(choice => Get<int>(choice, "Value")).OrderBy(value => value).SequenceEqual(values),
                "Unexpected supported values: " + key);
        }

        private static T Get<T>(object target, string field)
        {
            return (T)Read(target.GetType(), target, field);
        }

        private static object Read(Type type, object target, string field)
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
            var member = type.GetField(field, flags);
            if (member != null) return member.GetValue(target);
            var property = type.GetProperty(field, flags);
            if (property != null) return property.GetValue(target, null);
            throw new Exception("Missing story metadata member: " + field);
        }

        private static void Expect(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }
    }
}
