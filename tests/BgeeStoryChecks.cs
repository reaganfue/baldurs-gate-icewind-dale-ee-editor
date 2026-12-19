using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

namespace ThreeRealms
{
    internal static class BgeeStoryChecks
    {
        private static void Expect(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        private static void ExpectStages(IDictionary<string, StoryRule> rules, string key, params int[] values)
        {
            StoryRule rule;
            Expect(rules.TryGetValue(key, out rule), "Missing BGEE story rule: " + key);
            Expect(rule.Choices.Select(choice => choice.Value).SequenceEqual(values), "Wrong stages: " + key);
        }

        private static void ExpectSource(StoryRule rule, string source)
        {
            Expect(rule.Sources.Split('、').Contains(source), rule.Key + " misses " + source);
        }

        private static int Main()
        {
            // Reflection keeps the same checks runnable with and without the catalog.
            Type catalog = typeof(BgeeStoryChecks).Assembly.GetType("ThreeRealms.BgeeStory");
            if (catalog == null)
            {
                Console.Error.WriteLine("The BGEE story catalog is missing.");
                return 1;
            }
            var field = catalog.GetField("Rules", BindingFlags.NonPublic | BindingFlags.Static);
            Expect(field != null, "The BGEE story catalog has no Rules field.");
            var rules = ((StoryRule[])field.GetValue(null)).ToDictionary(rule => rule.Key, StringComparer.OrdinalIgnoreCase);
            var categories = new HashSet<string> {
                "世界與章節", "NPC 與生死", "任務進度", "同伴與關係", "戀愛與感情", "地區與事件", "勢力與陣營", "跨代相關"
            };
            foreach (StoryRule rule in rules.Values)
            {
                Expect(Regex.IsMatch(rule.Key, @"\A[A-Z0-9_]{1,32}\z"), "Invalid save variable name: " + rule.Key);
                Expect(categories.Contains(rule.Category), "Invalid category: " + rule.Category);
                Expect(!String.IsNullOrWhiteSpace(rule.Title) && !String.IsNullOrWhiteSpace(rule.Description),
                    "Missing explanation: " + rule.Key);
                Expect(rule.Sources.Split('、').All(source => Regex.IsMatch(source, @"\A[A-Z0-9_]{1,8}\.(BCS|DLG)\z")),
                    "Missing or invalid source name: " + rule.Key);
                Expect(rule.Related.All(name => name != rule.Key && Regex.IsMatch(name, @"\A[A-Z0-9_]{1,32}\z")),
                    "Invalid related name: " + rule.Key);
                Expect(rule.Choices.Length > 0 && rule.Choices.Select(choice => choice.Value).Distinct().Count() == rule.Choices.Length,
                    "Missing or ambiguous choice: " + rule.Key);
                Expect(rule.Choices.All(choice => !String.IsNullOrWhiteSpace(choice.Label)), "Missing choice label: " + rule.Key);
            }

            // GNOLLDR.BCS advances the encounter. DRIZZT.DLG branches at 12 and advances to 13.
            ExpectStages(rules, "HELPDRIZZT", 0, 1);
            ExpectStages(rules, "DRIZZTFIGHT", 0, 1);
            ExpectStages(rules, "DRIZZTGNOLLS", 0, 12, 13);
            ExpectSource(rules["HELPDRIZZT"], "GNOLLDR.BCS");
            ExpectSource(rules["DRIZZTFIGHT"], "DRIZZT.BCS");
            ExpectSource(rules["DRIZZTGNOLLS"], "DRIZZT.DLG");
            Expect(rules["DRIZZTGNOLLS"].Related.Contains("HELPDRIZZT"), "Missing Drizzt dialogue condition.");
            Expect(rules["DRIZZTGNOLLS"].Describe(5).Contains("未對照"), "An intermediate count got an invented stage.");
            Expect(rules["HELPDRIZZT"].Describe(null) == "未記錄", "A missing entry was treated as zero.");

            ExpectStages(rules, "BRAGERIDDLE", 0, 1, 2, 3);
            ExpectStages(rules, "HELPELTAN", 0, 1, 2);
            ExpectStages(rules, "DORNPLOT", 0, 1, 2, 3, 4, 5);
            ExpectStages(rules, "RASAAD_PLOT", 0, 1, 2, 3, 4, 5);
            ExpectStages(rules, "NEERA_ROMANCE", -1, 0, 1, 2, 3);
            ExpectStages(rules, "BD_MUMMY_PLOT", 0, 1, 3, 4, 5);
            ExpectStages(rules, "BD_HEARD_SEDITIOUS_TALK", 0, 1, 2, 3);
            ExpectStages(rules, "BD_DRINKS_CORWIN", 0, 1, 2, 3);
            ExpectStages(rules, "BD_NEERA_ROMANCEACTIVE", 0, 1, 2, 3);
            Expect(rules["NEERA_ROMANCE"].Describe(-1).Contains("中止"), "The BGEE romance stop value was lost.");
            Expect(rules["BD_NEERA_ROMANCEACTIVE"].Describe(-1).Contains("未對照"), "A BGEE value leaked into the SoD rule.");
            Expect(!rules.ContainsKey("BG1DRIZZTITEM") && !rules.ContainsKey("DORN_ROMANCE_2"),
                "A BG2 import variable leaked into the BGEE catalog.");

            string[] additions = { "FOUNDNATHAN", "MAKEARMOR", "CHECKEDSEVENSUNS", "BRANWEN_FREED", "BD_PAMPHLET_RESPONSE" };
            string[] missing = additions.Where(key => !rules.ContainsKey(key)).ToArray();
            if (missing.Length != 0)
            {
                Console.Error.WriteLine("Missing BGEE story rules: " + String.Join(", ", missing));
                return 1;
            }
            ExpectStages(rules, "FOUNDNATHAN", 0, 1);
            ExpectSource(rules["FOUNDNATHAN"], "FARMBR.DLG");
            Expect(rules["FOUNDNATHAN"].Related.Contains("BRUNQUEST"), "The report must link to the missing child request.");
            ExpectStages(rules, "MAKEARMOR", 0, 1, 2);
            ExpectSource(rules["MAKEARMOR"], "TAEROM.DLG");
            Expect(rules["MAKEARMOR"].Describe(2).Contains("交付分支"), "Taerom's shared value must not be shown as proof of receipt.");
            ExpectStages(rules, "CHECKEDSEVENSUNS", 0, 1, 2);
            ExpectSource(rules["CHECKEDSEVENSUNS"], "SCAR.DLG");
            ExpectSource(rules["CHECKEDSEVENSUNS"], "DOPMER.DLG");
            ExpectStages(rules, "BRANWEN_FREED", 0, 1, 2);
            ExpectSource(rules["BRANWEN_FREED"], "AR4900.BCS");
            ExpectStages(rules, "BD_PAMPHLET_RESPONSE", 0, 1, 2);
            ExpectSource(rules["BD_PAMPHLET_RESPONSE"], "BD0130.BCS");
            ExpectSource(rules["BD_PAMPHLET_RESPONSE"], "BDFF1001.DLG");
            ExpectStages(rules, "SAREVOKBEHAVIOR", 0, 1, 2, 3, 4, 10);
            Expect(rules["SAREVOKBEHAVIOR"].Describe(9).Contains("未對照"), "An unverified palace stage was named.");
            ExpectStages(rules, "BD_IMOEN_ITEMS", 0, 1, 2);
            Expect(rules["BD_IMOEN_ITEMS"].Related.Contains("SOD_FROMIMPORT"), "The item handoff must link to the import condition.");

            var firstGame = StoryCatalog.Story("BGEE").Select(rule => rule.Key).ToArray();
            var secondGame = StoryCatalog.Story("BG2EE").Select(rule => rule.Key).ToArray();
            Expect(firstGame.Distinct(StringComparer.OrdinalIgnoreCase).Count() == firstGame.Length,
                "Duplicate name in the integrated BGEE story catalog.");
            Expect(additions.All(key => firstGame.Contains(key) && !secondGame.Contains(key)),
                "A new story rule is missing from BGEE or leaked into BG2EE.");

            string[] linked = { "KAGAINPAID", "SILKEPAYMENT", "DOPPLEGANGER", "BD_DUNGEONSLUG", "BD_NEERA_ROMANCECHECK" };
            string[] missingLinks = linked.Where(key => !rules.ContainsKey(key)).ToArray();
            if (missingLinks.Length != 0)
            {
                Console.Error.WriteLine("Missing related BGEE conditions: " + String.Join(", ", missingLinks));
                return 1;
            }
            ExpectStages(rules, "KAGAINPAID", 0, 1, 15, 30);
            ExpectStages(rules, "SILKEPAYMENT", 200, 300, 400);
            ExpectStages(rules, "DOPPLEGANGER", 0, 1);
            ExpectStages(rules, "BD_DUNGEONSLUG", 0, 1, 2, 3);
            ExpectStages(rules, "BD_NEERA_ROMANCECHECK", 0, 1, 2);
            ExpectSource(rules["KAGAINPAID"], "KAGAIN.DLG");
            ExpectSource(rules["SILKEPAYMENT"], "GARRIC.DLG");
            ExpectSource(rules["BD_DUNGEONSLUG"], "BDSLUG.DLG");
            Expect(rules["KAGAINPAID"].Related.Contains("KAGAINCARAVAN"), "Kagain's offered terms must link back to the caravan stage.");
            Expect(rules["KAGAINPAID"].Describe(1).Contains("戰利品"), "Kagain's loot-sharing offer must remain distinct from a cash quote.");
            ExpectStages(rules, "SILKEPAY", 0, 1);
            Expect(rules["SILKEPAY"].Related.Contains("SILKEPAYMENT") &&
                rules["SILKEPAYMENT"].Related.Contains("SILKEPAY"), "Silke's payment and quote must link to each other.");
            Expect(rules["BD_NEERA_ROMANCECHECK"].Related.Contains("BD_NEERA_ROMANCEACTIVE"), "Neera's opening check must link back to the SoD romance stage.");
            Expect(rules["DURLAGSCLEARED"].Related.Contains("SPRITE_IS_DEADDEATHK"), "Durlag's tower clearance lacks the Death Knight's verified death record.");
            Expect(rules["BD_KORLASZ_SURRENDER"].Related.Contains("SPRITE_IS_DEADBDKORLAS"), "Korlasz's surrender lacks the creature's verified death record.");
            Expect(linked.All(key => firstGame.Contains(key) && !secondGame.Contains(key)),
                "A related rule is missing from BGEE or leaked into BG2EE.");

            Console.WriteLine("BGEE and SoD story rules passed ({0} rules).", rules.Count);
            return 0;
        }
    }
}
