using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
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

            var roundEight = new Dictionary<string, int[]> {
                { "FINDBANDITS", new[] { 0, 1, 2 } },
                { "FOUGHTTAZOK", new[] { 0, 1 } },
                { "BEATTAZOK", new[] { 0, 1 } },
                { "BD_KIVANS_REVENGE", new[] { 0, 1 } },
                { "JOINEDBANDITS", new[] { 0, 1, 2, 4, 5 } },
                { "BD_TRANZIG_DEAD", new[] { 0, 1 } },
                { "BD_TRANZIG_LET_GO", new[] { 0, 1 } },
                { "HASTRANZIGSCROLL", new[] { 0, 1 } },
                { "ESTATEATTACKED", new[] { 0, 1, 2 } },
                { "SILVERSHIELDESTATE", new[] { 0, 1, 2 } },
                { "SKIEGONE", new[] { 0, 1 } },
                { "HELPLOTHANDER", new[] { 0, 1 } },
                { "DIVINERASKED", new[] { 0, 1, 2 } },
                { "MAREKMOVE", new[] { 0, 1 } },
                { "PARTYCURED", new[] { 0, 1 } },
                { "HELPALATOS", new[] { 0, 1, 2 } },
                { "TALKEDTONARLEN", new[] { 0, 1 } },
                { "NARLENMOVE", new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 } },
                { "RESARATTACK", new[] { 0, 1 } },
                { "ATTACKED_SORREM", new[] { 0, 1, 2, 3 } },
                { "GAMAZ_DEFEATED", new[] { 0, 1, 2 } },
                { "RASSAD_GAMAZ", new[] { 0, 1, 2 } },
                { "BD_MDD018", new[] { 0, 1, 2, 3, 4 } },
                { "BD_MDD206", new[] { 0, 1, 2 } },
                { "BD_SDD223", new[] { 0, 1, 2, 3, 4, 5, 6, 7 } },
                { "BD_SDD215", new[] { 0, 1, 5, 10 } },
                { "BD_SDD221", new[] { 0, 1, 2, 3, 4, 5, 6 } },
                { "BD_SDD221E", new[] { 0, 1, 2, 3 } },
                { "BD_SDD221_KRUNTUR", new[] { 0, 1, 2 } },
                { "BD_SDD221_LOOT", new[] { 0, 2 } },
                { "BD_SDD251", new[] { 0, 1, 2, 3, 4, 5, 10, 11 } },
                { "BDSDD251_TALK", new[] { 0, 1, 2, 3 } },
                { "BD_ASHA_DUEL", new[] { -1, 0, 1, 2, 3 } },
                { "BD_THRIX_RIDDLE_LOST", new[] { 0, 1 } },
                { "BD_THRIX_RIDDLE_WON", new[] { 0, 1 } },
                { "BD_THRIX_WON", new[] { 0, 1 } },
                { "BD_THRIX_SACRIFICE_COMPANION", new[] { 0, 1 } },
                { "BD_THRIX_SACRIFICE_SELF", new[] { 0, 1 } },
                { "BD_SDD201_MISSING_PATROL", new[] { 0, 1, 2, 3, 4, 5 } },
                { "BD_SDD201_MISSING_KEHERRAM", new[] { 0, 1, 2, 3, 4 } },
            };
            string[] missingRoundEight = roundEight.Keys.Where(key => !rules.ContainsKey(key)).ToArray();
            if (missingRoundEight.Length != 0)
            {
                Console.Error.WriteLine("Missing round eight BGEE and SoD conditions ({0}): {1}",
                    missingRoundEight.Length, String.Join(", ", missingRoundEight));
                return 1;
            }
            foreach (var entry in roundEight) ExpectStages(rules, entry.Key, entry.Value);
            Expect(roundEight.Keys.All(key => firstGame.Contains(key) && !secondGame.Contains(key) && !icewindDale.Contains(key)),
                "A round eight story condition is missing from BGEE or leaked into another game.");
            Expect(rules["BD_TRANZIG_LET_GO"].Related.Contains("BD_TRANZIG_DEAD") &&
                rules["BD_TRANZIG_DEAD"].Related.Contains("SPRITE_IS_DEADTRANZIG") &&
                !rules["BD_TRANZIG_DEAD"].Describe(1).Contains("未對照"),
                "Tranzig's departure, death journal entry, and actual death counter must remain distinct.");
            Expect(rules["GAMAZ_DEFEATED"].Describe(1).Contains("倒地") &&
                rules["GAMAZ_DEFEATED"].Related.Contains("SPRITE_IS_DEADRSGAMAZ"),
                "Gamaz's downed phase must stay distinct from the actual death count.");
            Expect(rules["BD_THRIX_RIDDLE_WON"].Related.Contains("BD_THRIX_RIDDLE_LOST") &&
                rules["BD_THRIX_RIDDLE_LOST"].Related.Contains("BD_THRIX_WON") &&
                rules["BD_THRIX_WON"].Describe(1).Contains("靈魂"),
                "Thrix's riddle results must be separate from taking a companion's soul.");
            Expect(rules["BD_SDD201_MISSING_PATROL"].Related.Contains("BD_SDD201_MISSING_KEHERRAM") &&
                rules["BD_SDD201_MISSING_KEHERRAM"].Related.Contains("SPRITE_IS_DEADBDKHARMY"),
                "The patrol and Keherram's whereabouts must remain independent of actual death.");
            Expect(rules["BD_SDD221_LOOT"].Describe(1).Contains("未對照"),
                "The legacy SDD221_LOOT flag must not supply a stage for BD_SDD221_LOOT.");
            Expect(rules["BD_SDD223"].Describe(6).Contains("製作") && rules["BD_SDD223"].Describe(7).Contains("禮物"),
                "Khalid starting to make the necklace and Jaheira's gift dialogue must have different stages.");

            var roundNine = new Dictionary<string, int[]> {
                { "TALKEDTOALDETH", new[] { 0, 1 } },
                { "STARTALDETHCUTSCENE", new[] { 0, 1, 2 } },
                { "BRANDILARDENIED", new[] { 0, 1 } },
                { "LIEDBRANDILAR", new[] { 0, 1, 2 } },
                { "FLAMALENEMY", new[] { 0, 1 } },
                { "GAVEANKHEG", new[] { 0, 1 } },
                { "KAGAIN_HEARDOFFER", new[] { 0, 1 } },
                { "EDWINFIGHT", new[] { 0, 1 } },
                { "EDWINFIGHT2", new[] { 0, 1, 2 } },
                { "HANDLE_IT_YOURSELVES", new[] { 0, 1, 2 } },
                { "EDWINABANDONED", new[] { 0, 1 } },
                { "BEENINPARTYTOGETHER", new[] { 0, 1 } },
                { "KIVANFIGHT", new[] { 0, 1 } },
                { "TIAXFIGHT", new[] { 0, 1 } },
                { "YESLICKFIGHT", new[] { 0, 1 } },
                { "MINEFLOOD", new[] { 0, 1, 2 } },
                { "YESLIKENOTDORN", new[] { 0, 1, 2 } },
                { "BD_208_STATUS", new[] { 0, 1, 2, 3, 4, 5 } },
                { "BD_WYNAN_PLOT", new[] { 0, 1, 2 } },
                { "BD_MUNSCH_PLOT", new[] { 0, 1, 2, 3, 4, 5, 6 } },
                { "BD_SDD222", new[] { 0, 1, 2, 3, 4, 5, 6 } },
                { "BD_SDD222_PERP", new[] { 0, 1, 2 } },
                { "BD_SDD222_THARAN", new[] { 0, 1, 2, 4, 5 } },
                { "BD_SDD225", new[] { 0, 1, 2, 3, 4, 5, 6, 10, 99 } },
                { "BD_SDD302_UNCOMMON_COLD", new[] { 0, 1, 2, 3, 4 } },
                { "BD_SDD302_RAT_HUNT", new[] { 0, 1, 2, 3, 4 } },
                { "BD_SDD302_BLACKTHORN", new[] { 0, 1, 2 } },
                { "SDD303", new[] { 0, 1, 2 } },
                { "SDD303_BOTTLE", new[] { 0, 1, 2, 3 } },
                { "SDD303_CANDLE", new[] { 0, 1, 2 } },
                { "SDD303_PAPER", new[] { 0, 1, 2, 3 } },
                { "SDD303_GLINT_COL", new[] { 0, 1 } },
                { "SDD303_TWOEDGED_COL", new[] { 0, 1 } },
                { "SDD303_ACCUSED_COL", new[] { 0, 1 } },
                { "KNOW_VELSHAROON", new[] { 0, 1 } },
                { "BD_MENHIR_RIDDLE_WON", new[] { 0, 1 } },
                { "BD_CORWIN_SAFANA_COMMENTS", new[] { 0, 1 } }
            };
            string[] missingRoundNine = roundNine.Keys.Where(key => !rules.ContainsKey(key)).ToArray();
            if (missingRoundNine.Length != 0)
            {
                Console.Error.WriteLine("Missing round nine BGEE and SoD conditions ({0}): {1}",
                    missingRoundNine.Length, String.Join(", ", missingRoundNine));
                return 1;
            }
            foreach (var entry in roundNine) ExpectStages(rules, entry.Key, entry.Value);
            Expect(roundNine.Keys.All(key => firstGame.Contains(key) && !secondGame.Contains(key) && !icewindDale.Contains(key)),
                "A round nine story condition is missing from BGEE or leaked into another game.");
            Expect(rules["EDWINFIGHT2"].Describe(2).Contains("戴娜黑") &&
                rules["HANDLE_IT_YOURSELVES"].Describe(2).Contains("艾德溫") &&
                rules["EDWINFIGHT2"].Related.Contains("HANDLE_IT_YOURSELVES") &&
                rules["HANDLE_IT_YOURSELVES"].Related.Contains("EDWINFIGHT2"),
                "Dynaheir's follow-up and Edwin's return dialogue must remain distinct and linked.");
            Expect(rules["MINEFLOOD"].Describe(2).Contains("離隊") && rules["FLOODED"].Related.Contains("MINEFLOOD"),
                "Yeslick's timeout must stay distinct from the actual flooding stage.");
            Expect(rules["BD_SDD222_PERP"].Describe(1).Contains("耶莫里") &&
                rules["BD_SDD222_PERP"].Describe(2).Contains("朱妮婭") &&
                rules["BD_SDD222"].Related.Contains("BD_SDD222_PERP"),
                "The two suspects must remain independent of the quest stage.");
            Expect(rules["SDD303"].Related.Contains("SDD303_BOTTLE") &&
                rules["SDD303_BOTTLE"].Related.Contains("SDD303") && rules["SDD303_BOTTLE"].Describe(3).Contains("紙牌"),
                "An individual clue must link to the spy investigation in both directions.");

            var roundNineDeathSources = new Dictionary<string, string> {
                { "EDWINFIGHT:EDWIN", "DYNAHEIR.BCS" }, { "EDWINFIGHT:DYNAHEIR", "EDWIN.BCS" },
                { "EDWINFIGHT:MINSC", "EDWIN.BCS" }, { "EDWINFIGHT2:EDWIN", "DYNAHEIR.BCS" },
                { "EDWINFIGHT2:DYNAHEIR", "MINSC.BCS" }, { "HANDLE_IT_YOURSELVES:DYNAHEIR", "EDWIN.DLG" },
                { "BEENINPARTYTOGETHER:DYNAHEIR", "EDWINJ.DLG" },
                { "KIVANFIGHT:KIVAN", "VICONIA.BCS" }, { "KIVANFIGHT:VICONIA", "KIVAN.BCS" },
                { "TIAXFIGHT:TIAX", "QUAYLE.BCS" }, { "TIAXFIGHT:QUAYLE", "TIAX.BCS" },
                { "YESLICKFIGHT:KAGAIN", "YESLICK.BCS" }, { "YESLICKFIGHT:YESLICK", "KAGAIN.BCS" },
                { "BD_208_STATUS:BDELANDR", "BD2000.BCS" }, { "BD_208_STATUS:BDTHIRRI", "BD2000.BCS" },
                { "BD_SDD222:BDJUNIA", "BDTHARAN.DLG" }, { "BD_SDD222_PERP:BDJUNIA", "BDTHARAN.DLG" },
                { "BD_SDD225:BDKAVA", "BD7100.BCS" }, { "BD_SDD225:BDREND", "BD7100.BCS" },
                { "SDD303_BOTTLE:BDHELVDA", "BDNEDERL.DLG" }, { "SDD303_PAPER:BDSIMONE", "BDNEDERL.DLG" },
                { "SDD303_ACCUSED_COL:BDMALDEN", "BD3000.BCS" }
            };
            CheckReverseLinks(rules, roundNine.Keys, roundNineDeathSources);

            var roundTen = new Dictionary<string, int[]> {
                { "BOYBODY", new[] { 0, 1 } },
                { "TALKEDTOTENYA", new[] { 0, 1 } },
                { "TENAPPEAR", new[] { 0, 1 } },
                { "TENYASTORY", new[] { 0, 1 } },
                { "TENYAHIT", new[] { 0, 1, 2 } },
                { "KILLFISHERMEN", new[] { 0, 1 } },
                { "RETURNEDTOTELMAN", new[] { 0, 1 } },
                { "HELPJALANTHA", new[] { 0, 1 } },
                { "RETURNEDBOOK", new[] { 0, 1 } },
                { "ASKEDDRYAD", new[] { 0, 1, 2 } },
                { "HELPGALLOR", new[] { 0, 1, 2 } },
                { "BETRAYGALLOR", new[] { 0, 1 } },
                { "CHARLESTONPAY", new[] { 50, 100 } },
                { "HELPCORDYR", new[] { 0, 1, 2 } },
                { "HELPLAERTA", new[] { 0, 1, 2 } },
                { "TALKEDTOLAERTA", new[] { 0, 1 } },
                { "HELPVOLTINE", new[] { 0, 1 } },
                { "FARTALK", new[] { 0, 1, 2 } },
                { "SCLAHLQUEST", new[] { 0, 1, 2 } },
                { "FARDOLL", new[] { 0, 1 } },
                { "GOTDOLL", new[] { 0, 1 } },
                { "TALDONE", new[] { 0, 1 } },
                { "JORTALK", new[] { 0, 1 } },
                { "EVALTQUEST", new[] { 0, 1, 2 } },
                { "ACCEPTEDJOB", new[] { 0, 1, 2 } },
                { "CHARMEDCYRDEMAC", new[] { 0, 1 } },
                { "AREANAAMOUNT", new[] { 500, 2000, 4000 } },
                { "BLACKMAILEDNOBLEWOMAN", new[] { 0, 1 } },
                { "SHOALHIT", new[] { 0, 1, 2 } },
                { "SHOALKIS", new[] { 0, 1 } },
                { "SHOALLEAVING", new[] { 0, 1 } },
                { "GOBLINS_KILLED", new[] { 0, 9 } },
                { "NEROGDOK_MAGREB", new[] { 0, 1, 2 } },
                { "MAGREB_PC", new[] { 0, 1, 2 } },
                { "BD_123_STATUS", new[] { 0, 1, 2, 3, 4 } },
                { "BD_123_TSOLAK_DEAD", new[] { 0, 1 } },
                { "BD_123_TAKOS", new[] { 0, 1 } },
                { "BD_123_SHIELD_PROMISE", new[] { 0, 1 } },
                { "BD_123_SIDED_WITH_TSOLAK", new[] { 0, 1 } },
                { "BD_122_ACCEPTED", new[] { 0, 1, 2 } },
                { "BD_ACH_HALFLING_TREASURES", new[] { 0, 1 } },
                { "BD_TO_THE_BANK", new[] { 0, 1, 2, 3 } },
                { "BD_TEERA_DEPOSITED", new[] { 0, 1 } },
                { "BD_ZELMA_PICKPOCKETED", new[] { 0, 1 } },
                { "BD_SDD700_GF", new[] { 0, 1, 2, 3, 4, 5, 6 } },
                { "SDD705_PANIC", new[] { 0, 1, 2 } },
                { "BD_SDD705_TURIN", new[] { 0, 1, 2 } },
                { "SDD705_PERMISSION", new[] { 0, 1 } },
                { "BD_DOD_HELPED_SEMAHL_FIGHT", new[] { 0, 1 } },
                { "BD_DOD_KNOW_DEEPVEIN", new[] { 0, 1 } },
                { "BD_DOD_SAW_LICH", new[] { 0, 1 } },
                { "BD_KNOW_DARAN", new[] { 0, 1 } },
                { "BD_KNOW_DIG", new[] { 0, 1, 2 } },
                { "BD_DOD_COLDH_DEFEATED", new[] { 0, 1 } },
                { "BD_DOD_DARAN_REUNITED", new[] { 0, 1 } },
                { "BD_DOD_DSC_SUPPORT", new[] { 0, 1, 2 } },
                { "BD_DOD_KNOW_DARAN", new[] { 0, 1 } },
                { "BD_SDD271_KHARMS_ORDERS", new[] { 0, 1, 2 } },
                { "BD_MARI_PLOT", new[] { 0, 1, 2 } },
                { "BD_PC_KNOWS_KHARM", new[] { 0, 1 } },
                { "BD_PC_MET_STRUNK", new[] { 0, 1 } },
            };
            string[] missingRoundTen = roundTen.Keys.Where(key => !rules.ContainsKey(key)).ToArray();
            if (missingRoundTen.Length != 0)
            {
                Console.Error.WriteLine("Missing round ten BGEE and SoD conditions ({0}): {1}",
                    missingRoundTen.Length, String.Join(", ", missingRoundTen));
                return 1;
            }
            foreach (var entry in roundTen) ExpectStages(rules, entry.Key, entry.Value);
            Expect(roundTen.Keys.All(key => firstGame.Contains(key) && !secondGame.Contains(key) && !icewindDale.Contains(key)),
                "A round ten story condition is missing from BGEE or leaked into another game.");
            Expect(rules["AREANAAMOUNT"].Describe(2000).Contains("開價") &&
                rules["ACCEPTEDJOB"].Describe(2).Contains("擱下") &&
                rules["CHARMEDCYRDEMAC"].Related.Contains("ACCEPTEDJOB") &&
                rules["ACCEPTEDJOB"].Related.Contains("CHARMEDCYRDEMAC"),
                "The job, quoted pay and charm branch must remain distinct.");
            Expect(rules["BD_TO_THE_BANK"].Describe(3).Contains("未存入") &&
                rules["BD_TEERA_DEPOSITED"].Describe(1).Contains("存入") &&
                rules["BD_ZELMA_PICKPOCKETED"].Describe(1).Contains("失竊"),
                "A deposit, theft and the subsequent report must remain distinct.");
            Expect(rules["GOBLINS_KILLED"].Describe(7).Contains("未對照") &&
                rules["BD_123_STATUS"].Describe(null) == "未記錄" &&
                rules["BD_123_STATUS"].Describe(3).Contains("墓穴"),
                "An unknown value or absent entry was named, or the vampire hunt stages were conflated.");
            var roundTenDeathSources = new Dictionary<string, string> {
                { "BOYBODY:JALANTHA", "AR0609.BCS" },
                { "BOYBODY:JEBADOH", "TENYA2.DLG" },
                { "TALKEDTOTENYA:TENYA", "PUMBERL.DLG" },
                { "TENAPPEAR:TENYA", "PUMBERL.DLG" },
                { "ASKEDDRYAD:CALDO", "DRYAD.DLG" },
                { "ASKEDDRYAD:KRUMM", "DRYAD.DLG" },
                { "HELPGALLOR:CHARLESTON", "GALLOR.DLG" },
                { "HELPCORDYR:SIL", "CORDYR.DLG" },
                { "HELPLAERTA:VOLTINE", "GERVIS.DLG" },
                { "HELPLAERTA:GERVISSE", "AR0162.BCS" },
                { "TALKEDTOLAERTA:LAERTA", "LOUISE.DLG" },
                { "HELPVOLTINE:GERVISSE", "VOLTIN.DLG" },
                { "FARTALK:KAROUG", "FARTHI.DLG" },
                { "SCLAHLQUEST:KAROUG", "LAHL.DLG" },
                { "FARDOLL:KAROUG", "FARTHI.DLG" },
                { "GOTDOLL:KAROUG", "FARTHI.DLG" },
                { "TALDONE:KAROUG", "TALOUN.DLG" },
                { "JORTALK:KAROUG", "JORIN.DLG" },
                { "ACCEPTEDJOB:CYRDEMAC", "NOBW8.DLG" },
                { "CHARMEDCYRDEMAC:CYRDEMAC", "NOBW8.DLG" },
                { "AREANAAMOUNT:CYRDEMAC", "NOBW8.DLG" },
                { "SHOALLEAVING:DROTH", "SHOAL.DLG" },
                { "GOBLINS_KILLED:NEROGDOK", "NEMAGREB.DLG" },
                { "BD_123_STATUS:BDIKROS", "BDISABEL.DLG" },
                { "BD_123_STATUS:BDISABEL", "BDIKROS.DLG" },
                { "BD_123_TSOLAK_DEAD:BDIKROS", "BDCOF01.BCS" },
                { "BD_123_TSOLAK_DEAD:BDISABEL", "BDCOF01.BCS" },
                { "BD_123_SIDED_WITH_TSOLAK:BDIKROS", "ACHIEVEM.BCS" },
                { "BD_123_SIDED_WITH_TSOLAK:BDISABEL", "ACHIEVEM.BCS" },
                { "BD_122_ACCEPTED:BDTAKOS", "BD1000.BCS" },
                { "BD_TO_THE_BANK:BDZELMA", "BDSENNA.DLG" },
                { "BD_TEERA_DEPOSITED:BDZELMA", "BDSENNA.DLG" },
                { "BD_ZELMA_PICKPOCKETED:BDZELMA", "BDSENNA.DLG" },
                { "BD_SDD700_GF:BDGURGLE", "BDGURFLO.BCS" },
                { "BD_SDD700_GF:BDFLOSS", "BDGURFLO.BCS" },
                { "SDD705_PANIC:BDANJI", "BDCOOK.BCS" },
                { "SDD705_PANIC:BDBARDYL", "BDCOOK.BCS" },
                { "SDD705_PANIC:BDSPENSS", "BDCOOK.BCS" },
                { "BD_SDD705_TURIN:BDTURIN", "BDCORWIN.BCS" },
                { "SDD705_PERMISSION:BDTURIN", "BDSPENSS.DLG" },
                { "BD_DOD_HELPED_SEMAHL_FIGHT:BDDCLER1", "BDSEMAHL.DLG" },
                { "BD_DOD_HELPED_SEMAHL_FIGHT:BDDCLER2", "BDSEMAHL.DLG" },
                { "BD_DOD_HELPED_SEMAHL_FIGHT:BDDCLER3", "BDSEMAHL.DLG" },
                { "BD_DOD_HELPED_SEMAHL_FIGHT:BDDEEP", "BDSEMAHL.DLG" },
                { "BD_DOD_KNOW_DEEPVEIN:BDDEEP", "BDDARAN.DLG" },
                { "BD_DOD_SAW_LICH:BDDEEP", "BDDARAN.DLG" },
                { "BD_DOD_COLDH_DEFEATED:BDCOLDH", "BD1200.BCS" },
                { "BD_DOD_COLDH_DEFEATED:BDSEMAHL", "BDDEEP.DLG" },
                { "BD_DOD_DARAN_REUNITED:BDDEEP", "BDDARAN.DLG" },
                { "BD_DOD_DSC_SUPPORT:BDCOLDH", "BD3000.BCS" },
                { "BD_SDD271_KHARMS_ORDERS:BDKHARM", "BDBARGHE.DLG" },
                { "BD_PC_MET_STRUNK:BDSTRUNK", "BDPWATER.DLG" },
                { "BD_PC_MET_STRUNK:BDPWATER", "BDSTRUNK.DLG" },
            };
            CheckReverseLinks(rules, roundTen.Keys, roundTenDeathSources);

            var roundEleven = new Dictionary<string, int[]> {
                { "HUSAMMOVE", new[] { 0, 1, 2, 4, 5, 6, 7, 10, 55, 99, 100 } },
                { "KILLASSASINS", new[] { 0, 1, 2 } },
                { "IRONTHRONEMURDER", new[] { 0, 1 } },
                { "HELPEURIC", new[] { 0, 1, 2 } },
                { "GIVENEURICQUEST", new[] { 0, 1 } },
                { "TRANION", new[] { 0, 1, 2 } },
                { "HELPPETRINE", new[] { 0, 2, 99 } },
                { "HELPBHEREN", new[] { 0, 1 } },
                { "NADARIN", new[] { 0, 1, 2 } },
                { "HELPJARED", new[] { 0, 1 } },
                { "HELPLUSSELYN", new[] { 0, 1 } },
                { "LUSSELYNGAVEGOLD", new[] { 0, 1 } },
                { "TALKEDTOCHICKEN", new[] { 0, 1 } },
                { "RUMORTALKTHALAN", new[] { 0, 1 } },
                { "HELPAGNASIA", new[] { 0, 1 } },
                { "HELPGHORAK", new[] { 0, 1 } },
                { "HELPNASHKELLWOMAN", new[] { 0, 1, 2, 3 } },
                { "GOLDENPANTALOONS", new[] { 0, 1, 2 } },
                { "HELPNEMPHRE", new[] { 0, 1, 2 } },
                { "HELPQUINN", new[] { 0, 1, 2 } },
                { "HELPSHAELLA", new[] { 0, 1, 2 } },
                { "HELPPHEIRKAS", new[] { 0, 1 } },
                { "HELPFULLER", new[] { 0, 1, 2 } },
                { "HELPHULL", new[] { 0, 1 } },
                { "OHHULLINPROGRESS", new[] { 0, 1 } },
                { "BD_KNIGHT_QUEST", new[] { 0, 1 } },
                { "XVARTSDEAD", new[] { 0, 8, 9 } },
                { "GREYWOLF", new[] { 0, 1 } },
                { "KILLEDDRUIDS", new[] { 0, 4 } },
                { "BD_205_STAKEOUT", new[] { 0, 1, 2, 3, 4, 5, 6 } },
                { "BD_205_STATUS", new[] { 0, 1, 2, 3, 4 } },
                { "BD_205_FRAIR_HEALS_ROARK", new[] { 0, 1 } },
                { "BD_JEGG_PLOT", new[] { 0, 1 } },
                { "BD_SORALIS_TALK", new[] { 0, 1, 2 } },
                { "BD_125_BOUGHT_GOLEM", new[] { 0, 1 } },
                { "BD_SDD124_DONE", new[] { 0, 1, 2, 3, 4 } },
                { "BD_SDD208A_SPOKE_ABOUT_ELANDRO", new[] { 0, 1 } },
                { "BD_SDD208A_STORE", new[] { 0, 1 } },
                { "BD_SDD222_TEN060B", new[] { 0, 1 } },
                { "BD_123_TSOLAK_DEFEATED", new[] { 0, 1 } },
                { "BD_PHOSSEY_PLOT", new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 } },
                { "BD_EXPLOSIVES_PLOT", new[] { 0, 1, 2, 3, 4, 5, 6 } },
                { "BD_POISONED_FOOD", new[] { 0, 1 } },
                { "BD_POISONED_WATER", new[] { 0, 1 } },
                { "BD_SET_EXPLOSIVES", new[] { 0, 1 } },
                { "BD_SDD1248_PLOT", new[] { 0, 1, 2, 3 } },
                { "BD_SDD315", new[] { 0, 1, 2, 3, 4, 5, 99 } },
                { "BD_315_DEPOT_REWARD", new[] { 0, 1, 2 } },
                { "BD_SDD307", new[] { 0, 1, 2, 3, 4, 5, 6 } },
                { "BD_SDD305_DEN_OF_THIEVES", new[] { 0, 1, 2, 3, 4, 5, 6 } },
                { "BD_SDD305_RHYNWIS_AIDING", new[] { 0, 1, 2 } },
                { "BD_SYMBOL_FENCE", new[] { 0, 1, 2, 3, 5 } },
                { "BD_RING_FENCE", new[] { 0, 1, 2, 5 } },
                { "BD_SDD328_LUCKYCHARM", new[] { 0, 1, 2, 3, 4, 5, 6 } },
                { "BD_210_STATUS", new[] { 0, 1, 2, 3, 4, 5 } },
                { "BD_210_TAJIK_HELP", new[] { 0, 1, 2 } },
            };
            string[] missingRoundEleven = roundEleven.Keys.Where(key => !rules.ContainsKey(key)).ToArray();
            if (missingRoundEleven.Length != 0)
            {
                Console.Error.WriteLine("Missing round eleven BGEE and SoD conditions ({0}): {1}",
                    missingRoundEleven.Length, String.Join(", ", missingRoundEleven));
                return 1;
            }
            foreach (var entry in roundEleven) ExpectStages(rules, entry.Key, entry.Value);
            Expect(roundEleven.Keys.All(key => firstGame.Contains(key) && !secondGame.Contains(key) && !icewindDale.Contains(key)),
                "A round eleven story condition is missing from BGEE or leaked into another game.");
            Expect(rules["XVARTSDEAD"].Describe(7).Contains("未對照") &&
                rules["XVARTSDEAD"].Describe(8).Contains("計數") && rules["XVARTSDEAD"].Describe(9).Contains("回報") &&
                rules["XVARTSDEAD"].Describe(null) == "未記錄",
                "A death count, reward boundary or absent value was misidentified.");
            Expect(rules["KILLASSASINS"].Describe(2).Contains("回報") &&
                rules["HELPEURIC"].Describe(1).Contains("交付") && rules["HELPEURIC"].Describe(2).Contains("回報") &&
                rules["HELPPETRINE"].Describe(1).Contains("未對照"),
                "An NPC's underlying state, delivery and report were conflated.");
            Expect(!rules["KILLASSASINS"].Describe(1).Contains("接受委託") &&
                rules["KILLASSASINS"].Description.Contains("已死亡"),
                "Husam can set 1 when both assassins are already dead.");
            Expect(rules["BD_123_TSOLAK_DEFEATED"].Describe(1).Contains("擊退") &&
                rules["BD_123_TSOLAK_DEAD"].Describe(1).Contains("消滅") &&
                rules["BD_205_STAKEOUT"].Describe(5).Contains("羅阿克") &&
                rules["BD_205_STATUS"].Describe(5).Contains("未對照") &&
                rules["BD_POISONED_FOOD"].Related.Contains("BD_POISONED_WATER") &&
                rules["BD_POISONED_WATER"].Related.Contains("BD_POISONED_FOOD"),
                "A separate SoD plot stage or consequence was merged into another variable.");
            var roundElevenDeathSources = new Dictionary<string, string> {
                { "HUSAMMOVE:HUSAM", "AR0800.BCS" },
                { "HUSAMMOVE:HUSAM2", "AR0300.BCS" },
                { "HUSAMMOVE:SLYTHE", "HUSAM2.DLG" },
                { "HUSAMMOVE:KRYSTIN", "HUSAM2.DLG" },
                { "KILLASSASINS:SLYTHE", "HUSAM2.DLG" },
                { "KILLASSASINS:KRYSTIN", "HUSAM2.DLG" },
                { "IRONTHRONEMURDER:RIELTAR", "GATEWA.DLG" },
                { "HELPEURIC:EURIC", "NADIN.DLG" },
                { "TRANION:DETRANION", "KIERES.DLG" },
                { "HELPPETRINE:PETRINESCAT", "PETRIN.DLG" },
                { "HELPBHEREN:PETRINESCAT", "BHEREN.DLG" },
                { "NADARIN:BASILNAD", "NADARI.DLG" },
                { "HELPJARED:JAREDPBEAR", "JARED.DLG" },
                { "HELPLUSSELYN:JELLMUL", "LUSSEL.DLG" },
                { "LUSSELYNGAVEGOLD:JELLMUL", "LUSSEL.DLG" },
                { "TALKEDTOCHICKEN:CHICKENWOLF", "MELICA.DLG" },
                { "RUMORTALKTHALAN:MELICAMP", "THALAN.DLG" },
                { "BD_KNIGHT_QUEST:DOOMSAYER", "ULCAST.DLG" },
                { "XVARTSDEAD:HULRIKSCOW", "HULRIK.DLG" },
                { "HELPFULLER:REVRAT", "ACHIEVEM.BCS" },
                { "HELPHULL:REVRAT", "ACHIEVEM.BCS" },
                { "BD_205_STAKEOUT:BDWYNAN", "BD2100.BCS" },
                { "BD_205_STAKEOUT:BDROARK", "BDJEGG.DLG" },
                { "BD_205_STATUS:BDROARK", "BDJEGG.DLG" },
                { "BD_JEGG_PLOT:JAHEIRA", "BDKHALID.DLG" },
                { "BD_SORALIS_TALK:BDPETSG", "BDSORALI.DLG" },
                { "BD_SORALIS_TALK:BDPETSG2", "BDSORALI.DLG" },
                { "BD_125_BOUGHT_GOLEM:BDPETSG", "BDSORALI.DLG" },
                { "BD_125_BOUGHT_GOLEM:BDPETSG2", "BDSORALI.DLG" },
                { "BD_125_BOUGHT_GOLEM:BDSORALI", "BD3000.BCS" },
                { "BD_SDD124_DONE:BDCROMMU", "BDCROMMU.BCS" },
                { "BD_SDD124_DONE:BDCARLIN", "BDCROMMU.DLG" },
                { "BD_SDD208A_SPOKE_ABOUT_ELANDRO:BDFEYR", "BDTHIRRI.DLG" },
                { "BD_SDD208A_STORE:BDFEYR", "BDTHIRRI.DLG" },
                { "BD_SDD222_TEN060B:BDJUNIA", "BDTHARAN.DLG" },
                { "BD_123_TSOLAK_DEFEATED:BDIKROS", "BDCOF01.BCS" },
                { "BD_123_TSOLAK_DEFEATED:BDISABEL", "BDCOF01.BCS" },
                { "BD_SDD307:BDJAMVEN", "ACHIEVEM.BCS" },
                { "BD_SDD307:BDCHORST", "ACHIEVEM.BCS" },
            };
            CheckReverseLinks(rules, roundEleven.Keys, roundElevenDeathSources);

            var roundTwelve = new Dictionary<string, int[]> {
                { "AVARICE", new[] { 0, 1, 2 } },
                { "FEAR", new[] { 0, 1, 2 } },
                { "PRIDE", new[] { 0, 1, 2 } },
                { "AWAKE", new[] { 0, 1 } },
                { "HONOR", new[] { 0, 1 } },
                { "IKE", new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 } },
                { "BD_SPOKE_TO_IKE", new[] { 0, 1 } },
                { "HURGANGOLD", new[] { 0, 1 } },
                { "HURGANHAMM", new[] { 0, 1 } },
                { "BRIELBARAMOVE", new[] { 0, 1, 2 } },
                { "HELPBRIELBARA", new[] { 0, 1 } },
                { "BD_BRIEL_CORAN", new[] { 0, 1 } },
                { "VISITNASHKELL", new[] { 0, 1, 2, 3, 4 } },
                { "SORREM_SEVEN_SUNS", new[] { 0, 3, 4, 5, 6, 7, 8 } },
                { "APPLICANTS_CHARGE", new[] { 0, 1, 2 } },
                { "APPLICANTS_ESCAPE", new[] { 0, 1 } },
                { "DELAINYTALK", new[] { 0, 1 } },
                { "WILLHELPESCAPE", new[] { 0, 1 } },
                { "NOTHELP", new[] { 0, 1 } },
                { "GOTTAGETFLOWERS", new[] { 0, 1 } },
                { "DURL", new[] { 0, 1 } },
                { "SWEETY", new[] { 0, 1 } },
                { "BIGJERK", new[] { 0, 1 } },
                { "DEALWITHBITCH", new[] { 0, 1 } },
                { "FREEDTHEBITCH", new[] { 0, 1 } },
                { "SCREWEDRIGGILO", new[] { 0, 1 } },
                { "STARTEDPHEIRKASQUEST", new[] { 0, 1 } },
                { "HELPDREPPIN", new[] { 0, 1 } },
                { "TALKEDTODREPPIN", new[] { 0, 1 } },
                { "HELPHENTOLD", new[] { 0, 1 } },
                { "TALKEDTOREVENANT", new[] { 0, 1, 2 } },
                { "DRAUNQUEST", new[] { 0, 1 } },
                { "DRATALK", new[] { 0, 1 } },
                { "DELTHYRMOVE", new[] { 0, 1, 2 } },
                { "RESCUEDELTAN", new[] { 0, 1 } },
                { "SENIYADXP", new[] { 0, 1 } },
                { "DEFUSEDDRUIDS", new[] { 0, 1 } },
                { "BD_PCFORCHIEF", new[] { 0, 1 } },
                { "BD_NEWOGRECHIEF", new[] { 0, 1 } },
                { "BD_CHARNAME_REVEALED", new[] { 0, 1 } },
                { "BD_SDD302_RECLUSE", new[] { 0, 1, 2, 3 } },
                { "BD_PATIENT_XERRA", new[] { 0, 1, 2 } },
                { "BD_PATIENT_YESTIMELL", new[] { 0, 1, 2 } },
                { "BD_PATIENT_ZIDRAND", new[] { 0, 1, 2 } },
                { "BD_SDD302_DEATH_COUNT", new[] { 0, 1, 2, 3, 4, 5, 10 } },
                { "BD_SDD302_INFECTED_DEATHS", new[] { 0, 1 } },
                { "BD_ROUSERS", new[] { 0, 1, 2 } },
                { "BD_ROUSERS_REINFORCEMENTS", new[] { 0, 1 } },
                { "BD_ROUSERS_LENIENCY", new[] { 0, 1 } },
                { "BD_ROUSERS_PUNISHMENT", new[] { 0, 1 } },
                { "BD_MENHIR_PLOT", new[] { 0, 1, 2, 3, 4, 5, 6, 7 } },
                { "BDMENHI1_RUNE", new[] { 0, 1, 2 } },
                { "BDMENHI2_RUNE", new[] { 0, 1 } },
                { "BDMENHI3_RUNE", new[] { 0, 1 } },
                { "BDMENHI4_RUNE", new[] { 0, 1, 2 } },
                { "BDMENHI5_RUNE", new[] { 0, 1 } },
                { "BDMENHI6_RUNE", new[] { 0, 1 } },
                { "BD_124_STATUS", new[] { 0, 1 } },
                { "BD_DRY_CRIER", new[] { 0, 1, 2 } },
                { "BD_GOTDRINK_QUICKLY", new[] { 0, 1 } },
                { "BD_GOTDRINK_SLOWLY", new[] { 0, 1 } },
                { "BD_URE7", new[] { 0, 2, 3, 4 } },
                { "BD_URE10", new[] { 0, 1, 2, 3 } },
                { "BD_SDD225_STASH", new[] { 0, 1, 2 } },
                { "BD_FOEHAMMER_BLESSING", new[] { 0, 1, 2 } },
                { "BD_SDD119_PLAY", new[] { 0, 1, 2, 3, 4, 5 } },
                { "BD_IRINA_50_GOLD", new[] { 0, 1 } },
                { "BD_MET_OPHYLLIS", new[] { 0, 1 } },
                { "BD_OPHYLLIS_KEGS", new[] { 0, 1 } },
                { "BD_DARIOS", new[] { 0, 1, 2 } },
                { "BD_DAEROS_FREED", new[] { 0, 1 } },
                { "BD_PC_HEARD_OF_BELBEN", new[] { 0, 1 } },
                { "BD_BELBEN_ABUSES_OGRES", new[] { 0, 1 } },
                { "BD_SDD311_MOVING_CRATES", new[] { 0, 1, 2, 3, 4, 5 } },
                { "BD_SDD307_REWARD", new[] { 0, 1 } },
            };
            string[] missingRoundTwelve = roundTwelve.Keys.Where(key => !rules.ContainsKey(key)).ToArray();
            if (missingRoundTwelve.Length != 0)
            {
                Console.Error.WriteLine("Missing round twelve BGEE and SoD conditions ({0}): {1}",
                    missingRoundTwelve.Length, String.Join(", ", missingRoundTwelve));
                return 1;
            }
            foreach (var entry in roundTwelve) ExpectStages(rules, entry.Key, entry.Value);
            Expect(roundTwelve.Keys.All(key => firstGame.Contains(key) && !secondGame.Contains(key) && !icewindDale.Contains(key)),
                "A round twelve story condition is missing from BGEE or leaked into another game.");
            Expect(rules["IKE"].Describe(8).Contains("接受或拒絕") && rules["IKE"].Describe(9).Contains("購買") &&
                rules["AVARICE"].Describe(2).Contains("解謎") && rules["FEAR"].Related.Contains("AWAKE"),
                "A tour offer or riddle condition was conflated with a purchase or defeat.");
            Expect(rules["BD_SDD302_DEATH_COUNT"].Describe(6).Contains("未對照") &&
                rules["BD_SDD302_DEATH_COUNT"].Describe(null) == "未記錄" &&
                rules["BD_SDD302_DEATH_COUNT"].Describe(10).Contains("特殊") &&
                rules["BD_SDD302_INFECTED_DEATHS"].Describe(1).Contains("已處理"),
                "An unverified patient count or the separate aftermath flag was mislabeled.");
            Expect(rules["BD_MENHIR_PLOT"].Describe(6).Contains("六座") &&
                rules["BD_MENHIR_PLOT"].Describe(7).Contains("交付") &&
                rules["BDMENHI2_RUNE"].Describe(2).Contains("未對照"),
                "The menhir count, reward and individual rune options were conflated.");
            var roundTwelveDeathSources = new Dictionary<string, string> {
                { "IKE:DEATHK", "AR0502.BCS" },
                { "IKE:TOURIST1", "IKE2.DLG" },
                { "BD_SPOKE_TO_IKE:IKE", "FTOWUB.DLG" },
                { "BD_SPOKE_TO_IKE:DEATHK", "MTOWUB.DLG" },
                { "HURGANGOLD:TANAR", "HURGAN.DLG" },
                { "HURGANGOLD:TANAR2", "HURGAN.DLG" },
                { "HURGANHAMM:TANAR", "HURGAN.DLG" },
                { "HURGANHAMM:TANAR2", "HURGAN.DLG" },
                { "BRIELBARAMOVE:BRIELBARA", "AR0103.BCS" },
                { "VISITNASHKELL:MONTARON", "XZARJ.DLG" },
                { "SORREM_SEVEN_SUNS:RSSORREM", "AR1102.BCS" },
                { "APPLICANTS_CHARGE:RSDAPP", "OH3000.BCS" },
                { "APPLICANTS_CHARGE:RSDAPP01", "OH3000.BCS" },
                { "APPLICANTS_CHARGE:RSDAPP02", "OH3000.BCS" },
                { "APPLICANTS_CHARGE:RSDAPP03", "OH3000.BCS" },
                { "APPLICANTS_CHARGE:RSDAPP04", "OH3000.BCS" },
                { "DEALWITHBITCH:RIGGILO", "KIRINHAL.DLG" },
                { "DELTHYRMOVE:DELTHYR", "AR0119.BCS" },
                { "SENIYADXP:ALDETH", "SENIYA.DLG" },
                { "SENIYADXP:HUNTER1", "SENIYA.DLG" },
                { "SENIYADXP:HUNTER2", "SENIYA.DLG" },
                { "BD_PCFORCHIEF:BDARBING", "BDMURS.DLG" },
                { "BD_PCFORCHIEF:BDCHESKI", "BDMURS.DLG" },
                { "BD_NEWOGRECHIEF:BDARBING", "BDCHESKI.BCS" },
                { "BD_NEWOGRECHIEF:BDCHESKI", "BDARBING.BCS" },
                { "BD_CHARNAME_REVEALED:BDOLONEI", "BDBARGHE.DLG" },
                { "BD_PATIENT_YESTIMELL:BDYESTIM", "BD3000.BCS" },
                { "BD_SDD302_DEATH_COUNT:BDZIDRAN", "BD3000.BCS" },
                { "BD_ROUSERS:BDTANORM", "BDFFVIDA.BCS" },
                { "BD_MENHIR_PLOT:BDWRAI01", "BDMENHI4.BCS" },
                { "BD_FOEHAMMER_BLESSING:BDSENTRY", "BD4000.BCS" },
                { "BD_OPHYLLIS_KEGS:BDBERAHL", "BD0107.BCS" },
                { "BD_OPHYLLIS_KEGS:BDOZIL", "BD0107.BCS" },
                { "BD_OPHYLLIS_KEGS:BDOPHYLL", "BD0107.BCS" },
            };
            CheckReverseLinks(rules, roundTwelve.Keys, roundTwelveDeathSources);

            if (args.Length != 0)
            {
                try
                {
                    CheckInstalled(args[1], rules, roundEight.Keys, roundNine.Keys, roundNineDeathSources,
                        roundTen.Keys, roundTenDeathSources, roundEleven.Keys, roundElevenDeathSources,
                        roundTwelve.Keys, roundTwelveDeathSources);
                }
                catch (Exception error)
                {
                    Console.Error.WriteLine(error.Message);
                    return 1;
                }
            }

            Console.WriteLine("BGEE and SoD story rules passed ({0} rules).", rules.Count);
            return 0;
        }

        private static void CheckReverseLinks(IDictionary<string, StoryRule> rules, IEnumerable<string> keys,
            IDictionary<string, string> sources)
        {
            const int party = 0xB4, hero = party + 0x160;
            var bytes = new byte[hero + 0x2D4];
            Encoding.ASCII.GetBytes("GAMEV2.0").CopyTo(bytes, 0);
            BitConverter.GetBytes(party).CopyTo(bytes, 0x20);
            BitConverter.GetBytes(1).CopyTo(bytes, 0x24);
            BitConverter.GetBytes(hero).CopyTo(bytes, party + 4);
            BitConverter.GetBytes(0x2D4).CopyTo(bytes, party + 8);
            Encoding.ASCII.GetBytes("CRE V1.0").CopyTo(bytes, hero);
            var npcs = StoryCatalog.Npcs("BGEE", SaveData.Parse(bytes), null, null).ToDictionary(rule => rule.Key);
            var links = keys.SelectMany(key => rules[key].Related
                .Where(related => related.StartsWith(StoryCatalog.Death, StringComparison.Ordinal))
                .Select(related => new { Rule = key, Death = related })).ToArray();
            Expect(links.Length == sources.Count, "Wrong number of expected death links.");
            foreach (var link in links)
                Expect(sources.ContainsKey(link.Rule + ":" + link.Death.Substring(StoryCatalog.Death.Length)) &&
                    npcs.ContainsKey(link.Death) && npcs[link.Death].Related.Contains(link.Rule),
                    "Missing reverse link from NPC: " + link.Death + " / " + link.Rule);
        }

        private static void CheckInstalled(string root, IDictionary<string, StoryRule> rules, IEnumerable<string> roundEight,
            IEnumerable<string> roundNine, IDictionary<string, string> roundNineDeathSources,
            IEnumerable<string> roundTen, IDictionary<string, string> roundTenDeathSources,
            IEnumerable<string> roundEleven, IDictionary<string, string> roundElevenDeathSources,
            IEnumerable<string> roundTwelve, IDictionary<string, string> roundTwelveDeathSources)
        {
            var index = WorldReferences.Load(root, "zh_CN");
            Expect(index.Readable && !index.Incomplete, index.Warning);
            int references = 0;
            int checkedStages = 0;
            foreach (StoryRule rule in rules.Values)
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
                Expect(rules.Values.Any(rule => rule.Related.Contains(key)), "No story link for installed death code " + death);
                Expect(catalog.CreatureNames(death).Length != 0 && index.Details(key).Length != 0,
                    "Missing installed creature or death reference for " + death);
            }
            var newDeathSources = new Dictionary<string, string> {
                { "BD_TRANZIG_DEAD:TRANZIG", "BALDUR.BCS" },
                { "BD_TRANZIG_LET_GO:TRANZIG", "BALDUR.BCS" },
                { "PARTYCURED:MAREK", "BALDUR.BCS" },
                { "NARLENMOVE:RESAR", "ALATOS.DLG" },
                { "RESARATTACK:RESAR", "ALATOS.DLG" },
                { "ATTACKED_SORREM:RSSORREM", "RASAADJ.DLG" },
                { "GAMAZ_DEFEATED:RSGAMAZ", "OH3100.BCS" },
                { "GAMAZ_DEFEATED:RASAAD", "OH3100.BCS" },
                { "BD_MDD206:JAHEIRA", "BDKHALID.BCS" },
                { "BD_SDD223:JAHEIRA", "BDKHALID.DLG" },
                { "BD_SDD251:BDBATTUK", "BD5000.BCS" },
                { "BD_SDD251:BDRAGGEM", "BD5000.BCS" },
                { "BD_SDD251:BDSICKLY", "BD5000.BCS" },
                { "BD_ASHA_DUEL:BDASHATI", "BD4000.BCS" },
                { "BD_SDD201_MISSING_KEHERRAM:BDKHARMY", "BD7230.BCS" }
            };
            CheckDeathSources(rules, index, catalog, roundEight, newDeathSources);
            CheckDeathSources(rules, index, catalog, roundNine, roundNineDeathSources);
            CheckDeathSources(rules, index, catalog, roundTen, roundTenDeathSources);
            CheckDeathSources(rules, index, catalog, roundEleven, roundElevenDeathSources);
            CheckDeathSources(rules, index, catalog, roundTwelve, roundTwelveDeathSources);
            CheckSameName(catalog, rules["APPLICANTS_CHARGE"], "RSDAPP01", "RSDEAD01");
            CheckSameName(catalog, rules["TALKEDTOTENYA"], "TENYA", "TENYA2");
            CheckSameName(catalog, rules["BD_DOD_DARAN_REUNITED"], "BDDEEP", "BDDEEP2");
            CheckSameName(catalog, rules["BD_PC_MET_STRUNK"], "BDPWATER", "BDNEREID");
            var husam=index.Details("KILLASSASINS").Single(r=>r.Source=="HUSAM2.DLG" && r.Kind=="寫入" && r.Value==1);
            var afterDeaths=index.DialogueRoutes(husam).Single(r=>r.State==13 && r.Transition==25);
            Expect(new[]{"KRYSTIN","SLYTHE"}.All(id=>afterDeaths.ReplyConditions.Any(c=>
                String.Equals(c.Name,StoryCatalog.Death+id,StringComparison.OrdinalIgnoreCase))),
                "Missing the alternate path to the first assassin marker.");
            Expect(catalog.CreatureNames("HUSAM").Intersect(catalog.CreatureNames("HUSAM2")).Any() &&
                index.Details(StoryCatalog.Death + "HUSAM2").Any(reference =>
                    reference.Source.Equals("AR0300.BCS", StringComparison.OrdinalIgnoreCase)) &&
                !index.Details(StoryCatalog.Death + "HUSAM").Any(reference =>
                    reference.Source.Equals("AR0300.BCS", StringComparison.OrdinalIgnoreCase)),
                "The dockside appearance condition does not identify the returning Husam separately.");
            Expect(catalog.CreatureNames("DRIZZT").Length != 0, "Missing installed creature for Drizzt's death code.");
            Console.WriteLine("Verified {0} installed dialogue and script references, {1} nonzero choices and {2} death codes with direct references, plus Drizzt's creature code.",
                references, checkedStages, deaths.Length);
        }

        private static void CheckSameName(ResourceCatalog catalog, StoryRule rule, string expected, string other)
        {
            Expect(catalog.CreatureNames(expected).Intersect(catalog.CreatureNames(other)).Any(),
                "No installed same-name pair for " + expected + " and " + other);
            Expect(rule.Related.Contains(StoryCatalog.Death + expected) &&
                !rule.Related.Contains(StoryCatalog.Death + other),
                rule.Key + " confused two death codes for the same displayed name.");
        }

        private static void CheckDeathSources(IDictionary<string, StoryRule> rules, WorldReferences index,
            ResourceCatalog catalog, IEnumerable<string> keys, IDictionary<string, string> deathSources)
        {
            var newDeaths = keys.SelectMany(key => rules[key].Related
                .Where(related => related.StartsWith(StoryCatalog.Death, StringComparison.Ordinal))
                .Select(related => new { Rule = key, Key = related, Script = related.Substring(StoryCatalog.Death.Length) }))
                .ToArray();
            Expect(newDeaths.Length == deathSources.Count, "Missing evidence for a new death link.");
            foreach (var link in newDeaths)
            {
                string source = deathSources[link.Rule + ":" + link.Script];
                ExpectSource(rules[link.Rule], source);
                // The Candlekeep achievement checks the counter for six rats, rather than calling Dead().
                bool ratCount = link.Script == "REVRAT" && (link.Rule == "HELPFULLER" || link.Rule == "HELPHULL");
                Expect(catalog.CreatureNames(link.Script).Length != 0 &&
                    index.Details(link.Key).Any(reference => reference.Source.Equals(source, StringComparison.OrdinalIgnoreCase) &&
                        reference.Kind == "判斷" &&
                        (ratCount ? reference.Value == 6 && reference.Expression.StartsWith("判斷本值 = ", StringComparison.Ordinal) :
                            reference.Expression.Contains("死亡紀錄"))),
                    link.Rule + " lacks the creature or death check for " + link.Script + " in " + source);
            }
            Console.WriteLine("Verified {0} new death links for {1} distinct creature script names.",
                newDeaths.Length, newDeaths.Select(link => link.Script).Distinct().Count());
        }

        private static bool HasStageEvidence(string key, int value, WorldReference[] details)
        {
            if (key == "DRIZZTGNOLLS" && value == 13)
                return details.Any(reference => reference.Value == 12 &&
                    reference.Expression.StartsWith("判斷本值 = ", StringComparison.Ordinal)) &&
                    details.Any(reference => reference.Value == 1 && reference.Kind == "增減" &&
                        reference.Source.Equals("DRIZZT.DLG", StringComparison.OrdinalIgnoreCase));
            if (key == "XVARTSDEAD" && value == 9)
                return details.Any(reference => reference.Value == 8 &&
                    reference.Expression.StartsWith("判斷本值 = ", StringComparison.Ordinal) &&
                    reference.Source.Equals("HULRIK.DLG", StringComparison.OrdinalIgnoreCase)) &&
                    details.Any(reference => reference.Value == 1 && reference.Kind == "增減" &&
                        reference.Source.Equals("HULRIK.DLG", StringComparison.OrdinalIgnoreCase));
            if (key == "BD_NEERA_ITEMS" && value == 5)
                return details.Any(reference => reference.Value == 4 &&
                    reference.Expression.StartsWith("判斷本值 > ", StringComparison.Ordinal)) &&
                    details.Any(reference => reference.Value == 5 && reference.Kind == "增減");
            return details.Any(reference => reference.Value == value &&
                (reference.Kind == "寫入" || reference.Expression.StartsWith("判斷本值 = ", StringComparison.Ordinal)));
        }
    }
}
