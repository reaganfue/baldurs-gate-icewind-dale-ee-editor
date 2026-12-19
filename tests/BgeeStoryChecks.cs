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

        private static int Main(string[] args)
        {
            if (args.Length != 0 && (args.Length != 2 || args[0] != "--installed"))
            {
                Console.Error.WriteLine("Usage: BgeeStoryChecks [--installed <BGEE installation>]");
                return 1;
            }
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

            string[] stages = { "METSCAR", "HELPRAMAZITH", "BD_BF_ATTACK", "BD_SDD215_PRITCHARD",
                "BD_NEERA_HAS_FEATHER", "BD_RESTORE_GOLD" };
            string[] missingStages = stages.Where(key => !rules.ContainsKey(key)).ToArray();
            if (missingStages.Length != 0)
            {
                Console.Error.WriteLine("Missing BGEE follow-up stages: " + String.Join(", ", missingStages));
                return 1;
            }
            ExpectStages(rules, "METSCAR", 0, 1, 2);
            ExpectStages(rules, "HELPRAMAZITH", 0, 1, 2, 3, 4, 5, 6);
            ExpectStages(rules, "BD_BF_ATTACK", 0, 1, 3, 9, 10);
            ExpectStages(rules, "BD_SDD215_PRITCHARD", 0, 1, 2, 3, 4, 5, 6, 7, 10);
            ExpectStages(rules, "BD_NEERA_HAS_FEATHER", 0, 1);
            ExpectStages(rules, "BD_RESTORE_GOLD", 0, 1, 2);
            Expect(rules["BD_SDD215_PRITCHARD"].Related.Contains("BD_GLINT_PRITCHARD"), "Pritchard's dialogue path must link his separate achievement check.");
            Expect(rules["BD_NEERA_PLOT"].Related.Contains("BD_NEERA_HAS_FEATHER"), "Neera's potion must link to her feather delivery.");
            Expect(stages.All(key => firstGame.Contains(key) && !secondGame.Contains(key)),
                "A follow-up stage is missing from BGEE or leaked into BG2EE.");

            var roundSeven = new Dictionary<string, int[]> {
                { "HELPEDDRIZZT", new[] { 0, 3 } },
                { "HELPPHLYDIA", new[] { 0, 1 } },
                { "FERGUS1", new[] { 0, 1, 2 } },
                { "HELPBJORNIN", new[] { 0, 2, 1 } },
                { "RUFIE", new[] { 0, 1, 2, 3 } },
                { "HELPGAXIR", new[] { 0, 1, 2 } },
                { "HELPORDULINIAN", new[] { 0, 1, 2 } },
                { "HELPDRIENNE", new[] { 0, 1 } },
                { "THERELLA", new[] { 0, 1, 2, 9 } },
                { "LEFTCHICKEN", new[] { 0, 1, 2 } },
                { "HELPTHALANTYR", new[] { 0, 1 } },
                { "TRANSFORMEDCHICKEN", new[] { 0, 1, 2 } },
                { "SPOKETOKHALID", new[] { 0, 1 } },
                { "SPOKETOXZAR", new[] { 0, 1 } },
                { "PIRATETREASURE", new[] { 0, 1, 2 } },
                { "TALKTOBRANDILAR", new[] { 0, 1, 2 } },
                { "TALKEDTOSCAR", new[] { 0, 1 } },
                { "BROUGHTELTAN", new[] { 0, 1 } },
                { "ELTANMOVE", new[] { 0, 1, 2 } },
                { "TAMOKOMOVE", new[] { 0, 1, 2, 3, 4 } },
                { "CULT1", new[] { 0, 1 } },
                { "ADOY_MET_PARTY", new[] { 0, 1 } },
                { "EKANDO_DEAD", new[] { 0, 1 } },
                { "BURY_RILSA", new[] { 0, 1, 2, 3, 4 } },
                { "NEERA_START", new[] { 0, 1 } },
                { "DORNTARIS", new[] { 0, 1, 2, 3, 4 } },
                { "KRYLLDEAD", new[] { 0, 1 } },
                { "KRYLL_CONV", new[] { 0, 1, 2 } },
                { "BD_AILEENS_HUSBAND", new[] { 0, 1, 2, 3, 4 } },
                { "BD_REFUGEES", new[] { 0, 1, 2, 3 } },
                { "BD_ALERTED_CORWIN", new[] { 0, 1, 2 } },
                { "BD_BF_ACTION_PLAN", new[] { 0, 1, 2, 3 } },
                { "BD_FISTS_ATTACK", new[] { 0, 1, 2, 3, 4 } },
                { "BD_DEEPVEIN_TROOPS", new[] { 0, 1, 2 } },
                { "BD_DOD_FIND_GURN", new[] { 0, 1, 2, 3 } },
                { "BD_DOD_KILL_CLERICS", new[] { 0, 1 } },
                { "BD_DOD_QUEST_DONE", new[] { 0, 1 } },
                { "BD_DOD_SAVED_SEMAHL", new[] { 0, 1 } },
                { "BD_OPHYLLIS_LEAVES", new[] { 0, 1, 2, 3, 4, 5 } },
                { "BD_ATTACKED_OPHYLLIS", new[] { 0, 1 } },
                { "BD_205_FORGE_CARAPACE", new[] { 0, 1, 2 } },
                { "BD_205_FORGE_CARAPACE_ITEM", new[] { 0, 1, 2 } },
                { "BD_205_MKHIIN_ARMOR", new[] { 0, 1, 2 } },
                { "BD_VICONIA_JOIN", new[] { 0, 1, 2, 3 } },
                { "BD_VICONIA_ROMANCEACTIVE", new[] { 0, 1, 2, 3 } },
                { "BD_MINSC_JOIN", new[] { 0, 1 } },
                { "BD_EDWIN_JOIN", new[] { 0, 1, 2 } },
                { "BD_EDWIN_TALK", new[] { 0, 1, 2, 3 } },
                { "BD_BAELOTH_INTRO", new[] { 0, 1, 2, 3, 4, 5, 6 } },
                { "BD_BAELOTH_JOIN", new[] { 0, 1 } },
                { "BD_JAHEIRA_JOIN", new[] { -1, 0, 1 } },
                { "BD_TALKED_TO_MIZHENA", new[] { 0, 1 } },
                { "BD_OGREREINFORCEMENTS", new[] { 0, 1, 2 } },
                { "BD_IMOEN_TRAPS", new[] { 0, 1 } },
                { "BD_LIIA_TRAINS_IMMY", new[] { 0, 1 } },
                { "BD_PC_WILLING_SURRENDER", new[] { 0, 1 } },
                { "BD_WARRENS_HOSTILE", new[] { 0, 1 } },
                { "BD_UGR_HOSTILE", new[] { 0, 1 } },
                { "BD_THRIX_PLOT", new[] { 0, 1, 4, 5, 10, 15, 20 } }
            };
            string[] missingRoundSeven = roundSeven.Keys.Where(key => !rules.ContainsKey(key)).ToArray();
            if (missingRoundSeven.Length != 0)
            {
                Console.Error.WriteLine("Missing additional BGEE and SoD story rules ({0}): {1}",
                    missingRoundSeven.Length, String.Join(", ", missingRoundSeven));
                return 1;
            }
            foreach (var entry in roundSeven) ExpectStages(rules, entry.Key, entry.Value);
            var icewindDale = StoryCatalog.Story("IWDEE").Select(rule => rule.Key).ToArray();
            Expect(roundSeven.Keys.All(key => firstGame.Contains(key) && !secondGame.Contains(key) && !icewindDale.Contains(key)),
                "An added story rule is missing from BGEE or leaked into another game.");
            StoryRule spared = rules["HELPEDDRIZZT"];
            ExpectSource(spared, "DRIZZT.DLG");
            Expect(spared.Describe(3).Contains("饒命") && spared.Describe(1).Contains("未對照"),
                "Drizzt's departure after sparing the party must remain distinct from his assistance flag.");
            Expect(spared.Related.Contains("SPRITE_IS_DEADDRIZZT") &&
                new[] { "HELPDRIZZT", "DRIZZTFIGHT", "DRIZZTGNOLLS" }.All(key =>
                    spared.Related.Contains(key) && rules[key].Related.Contains(spared.Key)),
                "Drizzt's departure rule must link to the encounter and his own death counter.");
            Expect(rules["HELPBJORNIN"].Describe(2).Contains("已接") && rules["HELPBJORNIN"].Describe(1).Contains("回報"),
                "Bjornin's assignment and turn-in values were swapped.");
            Expect(rules["TRANSFORMEDCHICKEN"].Describe(2).Contains("收尾") &&
                rules["TRANSFORMEDCHICKEN"].Related.Contains("SPRITE_IS_DEADMELICAMP"),
                "Melicamp's outcome must distinguish the shared ending value from his actual death.");
            Expect(rules["EKANDO_DEAD"].Related.Contains("SPRITE_IS_DEADNEEKANDO"),
                "The quest latch must link to Ekandor's actual death code.");
            Expect(rules["BD_BF_ACTION_PLAN"].Describe(2).Contains("談判") && rules["BD_BF_ACTION_PLAN"].Describe(3).Contains("進攻") &&
                rules["BD_BF_ATTACK"].Related.Contains("BD_BF_ACTION_PLAN"),
                "The Bridgefort plan must distinguish the player's choices from the actual battle route.");
            Expect(rules["BD_DOD_QUEST_DONE"].Related.Contains("BD_DEEPVEIN_TROOPS") &&
                rules["BD_DOD_QUEST_DONE"].Describe(1).Contains("結案"),
                "The Dwarves of Dumathoin ending must distinguish quest resolution from allies arriving.");

            if (args.Length != 0)
            {
                try { CheckInstalled(args[1], rules.Values); }
                catch (Exception error)
                {
                    Console.Error.WriteLine(error.Message);
                    return 1;
                }
            }

            Console.WriteLine("BGEE and SoD story rules passed ({0} rules).", rules.Count);
            return 0;
        }

        private static void CheckInstalled(string root, IEnumerable<StoryRule> rules)
        {
            var index = WorldReferences.Load(root, "zh_CN");
            Expect(index.Readable && !index.Incomplete, index.Warning);
            int references = 0;
            int checkedStages = 0;
            foreach (StoryRule rule in rules)
            {
                string[] sources = rule.Sources.Split('、');
                string[] missing = sources.Except(index.Sources(rule.Key), StringComparer.OrdinalIgnoreCase).ToArray();
                Expect(missing.Length == 0, rule.Key + " missing installed sources: " + String.Join(", ", missing));
                references += sources.Length;
                var details = index.Details(rule.Key)
                    .Where(reference => sources.Contains(reference.Source, StringComparer.OrdinalIgnoreCase)).ToArray();
                // Zero also represents an explicit reset to the engine's initial count.
                foreach (StoryChoice choice in rule.Choices.Where(choice => choice.Value != 0))
                {
                    Expect(HasStageEvidence(rule.Key, choice.Value, details),
                        rule.Key + " stage has no matching installed assignment or equality: " + choice.Value);
                    checkedStages++;
                }
            }

            var catalog = ResourceCatalog.Open(root, "zh_CN");
            string[] deaths = { "SCAR", "SAREVOK", "ABELA", "RAMAZITH", "RAGEFAST", "VARCI",
                "BDBARGHE", "BDPRITCH", "BDHALATA", "BDKHERR", "BDHEPHER",
                "RUFIE", "DALTON", "MELICAMP", "JHASSO", "TAMOKO", "NEEKANDO", "KRYLL",
                "BDAILEEN", "BDCOLDH", "BDDEEP", "BDSEMAHL", "BAELOTH", "BDMIZHEN", "BDTHRIX" };
            foreach (string death in deaths)
            {
                string key = StoryCatalog.Death + death;
                Expect(rules.Any(rule => rule.Related.Contains(key)), "No story link for installed death code " + death);
                Expect(catalog.CreatureNames(death).Length != 0 && index.Details(key).Length != 0,
                    "Missing installed creature or death reference for " + death);
            }
            Expect(catalog.CreatureNames("DRIZZT").Length != 0, "Missing installed creature for Drizzt's death code.");
            Console.WriteLine("Verified {0} installed dialogue and script references, {1} nonzero choices and {2} death codes with direct references, plus Drizzt's creature code.",
                references, checkedStages, deaths.Length);
        }

        private static bool HasStageEvidence(string key, int value, WorldReference[] details)
        {
            if (key == "DRIZZTGNOLLS" && value == 13)
                return details.Any(reference => reference.Value == 12 &&
                    reference.Expression.StartsWith("判斷本值 = ", StringComparison.Ordinal)) &&
                    details.Any(reference => reference.Value == 1 && reference.Kind == "增減" &&
                        reference.Source.Equals("DRIZZT.DLG", StringComparison.OrdinalIgnoreCase));
            if (key == "BD_NEERA_ITEMS" && value == 5)
                return details.Any(reference => reference.Value == 4 &&
                    reference.Expression.StartsWith("判斷本值 > ", StringComparison.Ordinal)) &&
                    details.Any(reference => reference.Value == 5 && reference.Kind == "增減");
            return details.Any(reference => reference.Value == value &&
                (reference.Kind == "寫入" || reference.Expression.StartsWith("判斷本值 = ", StringComparison.Ordinal)));
        }
    }
}
