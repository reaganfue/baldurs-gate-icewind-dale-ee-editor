using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace ThreeRealms
{
    internal static class SiegeStoriesChecks
    {
        private static readonly string[] ExpectedKeys =
        {
            "BD_PORIOS_SURRENDER", "BD_KORLASZ_SURRENDER", "BD_MUMMY_PLOT",
            "BD_SDD016", "BD_LEFT_THE_PALACE", "BD_HEARD_SEDITIOUS_TALK",
            "BD_SKIE_ENTAR_CAELAR", "BD_CAELAR_FATE", "BD_MINSC_FOLLOWUP",
            "BD_SPOKEN_SAFANA", "BD_SAFANA_JOIN", "BD_RASAAD_JOIN",
            "BD_VOGHILN_JOIN", "BD_GLINT_PLOT", "BD_DRINKS_CORWIN",
            "BD_CORWIN_ROMANCEACTIVE", "BD_DORN_ROMANCEACTIVE", "BD_GLINT_ROMANCEACTIVE",
            "BD_NEERA_ROMANCEACTIVE", "BD_RASAAD_ROMANCEACTIVE", "BD_SAFANA_ROMANCEACTIVE",
            "BD_VOGHILN_ROMANCEACTIVE", "BD_PAMPHLET_RESPONSE", "BD_IMOEN_ITEMS",
            "BD_SAREVOK_SWORD", "BD_DORN_JOIN", "BD_SDD221_SPIDER",
            "BD_SPOKEN_TIAX", "BD_MIZHENA_AMULET_QUEST", "BD_MIZHENAS_FATHER_QUEST",
            "BD_SPOKE_TO_MIZHENAS_FATHER", "BD_MURSCHAMPION", "BD_MURSALLY",
            "BD_325RETURNEDTOMURS", "BD_SKIE_PLOT", "SOD_FROMIMPORT",
            "BD_DUNGEONSLUG", "BD_SLUGTRUSTSPC", "BD_SLUGOGRECACHE",
            "BD_SDDSKIE_DISCIPLINE", "BD_SPOKEN_RASAAD", "BD_FOUND_SPIDER_CAVE",
            "BD_PC_SAW_SPIDER", "BD_REVEAL_SPIDER_LAIR", "BD_MIZHENA_IS_FRIEND",
            "BD_GLINT_ROMANCECHECK", "BD_NEERA_ROMANCECHECK", "BD_SAFANA_ROMANCECHECK",
            "BD_RASAAD_ROMANCECHECK", "BD_VOGHILN_ROMANCECHECK", "BD_GLINT_PRITCHARD",
            "BD_OPHYLIS_HAD_GOLD", "BD_RESTORE_GOLD", "BD_PLAYERCHEST",
            "BD_FINAL_SPEECH", "BD_TRIAL_INNOCENT", "BD_PLAYER_EXILED",
            "BD_SDD350_JAR", "BD_HALATA_RELEASED", "BD_HALATA_FREED",
            "BD_SDD350_DISCOVERED_CABAL", "BD_HEPHERNANN_TALK_BELHIFET", "BD_NEERA_ITEMS",
            "BD_ALERTED_CORWIN", "BD_OPHYLLIS_LEAVES", "BD_ATTACKED_OPHYLLIS",
            "BD_VICONIA_JOIN", "BD_VICONIA_ROMANCEACTIVE", "BD_MINSC_JOIN",
            "BD_EDWIN_JOIN", "BD_EDWIN_TALK", "BD_JAHEIRA_JOIN",
            "BD_TALKED_TO_MIZHENA", "BD_IMOEN_TRAPS", "BD_LIIA_TRAINS_IMMY",
            "BD_PC_WILLING_SURRENDER", "BD_UGR_HOSTILE", "BD_WARRENS_HOSTILE",
            "BD_THRIX_PLOT", "BD_MDD018", "BD_MDD206",
            "BD_SDD223", "BD_SDD215", "BD_SDD221",
            "BD_SDD221E", "BD_SDD221_KRUNTUR", "BD_SDD221_LOOT",
            "BD_SDD251", "BDSDD251_TALK", "BD_THRIX_RIDDLE_LOST",
            "BD_THRIX_RIDDLE_WON", "BD_THRIX_WON", "BD_THRIX_SACRIFICE_COMPANION",
            "BD_THRIX_SACRIFICE_SELF", "BD_CORWIN_SAFANA_COMMENTS", "BD_MET_OPHYLLIS",
            "BD_OPHYLLIS_KEGS",
        };

        private static int Main(string[] args)
        {
            if (args.Length != 1)
            {
                Console.Error.WriteLine("Usage: SiegeStoriesChecks <BGEE installation>");
                return 1;
            }
            try
            {
                // Reflection keeps the assertions runnable against the build before the catalog is added.
                var catalog = typeof(QuestFlow).Assembly.GetType("ThreeRealms.SiegeStories");
                Need(catalog != null, "Missing Dragon Spear story routes for WV-116.");
                var field = catalog.GetField("All", BindingFlags.NonPublic | BindingFlags.Static);
                Need(field != null, "Missing the SiegeStories catalog entries.");
                var flows = (QuestFlow[])field.GetValue(null);
                Need(flows.Length > 0 && flows.Select(flow => flow.Title).Distinct().Count() == flows.Length,
                    "Missing or duplicate Dragon Spear story routes.");

                var index = WorldReferences.Load(args[0], "zh_CN");
                Need(index.Readable && !index.Incomplete, index.Warning);
                var rules = StoryCatalog.Story("BGEE").ToDictionary(rule => rule.Key);
                var seen = new HashSet<string>(StringComparer.Ordinal);
                var existing = QuestFlow.For("BGEE");
                foreach (var flow in flows)
                {
                    Need(flow.Book == QuestBook.Expansion && flow.Title.StartsWith("龍矛｜", StringComparison.Ordinal) &&
                        !String.IsNullOrWhiteSpace(flow.Summary) && flow.Steps.Length >= 2 &&
                        !existing.Any(other => other != flow && other.Title == flow.Title), "Invalid route " + flow.Title);
                    for (int i = 0; i < flow.Steps.Length; i++)
                    {
                        var step = flow.Steps[i];
                        string id = flow.Title + " / " + step.Title + " / " + step.Key;
                        Need(step.Value.HasValue && !String.IsNullOrWhiteSpace(step.Title) &&
                            !String.IsNullOrWhiteSpace(step.Kind) && !String.IsNullOrWhiteSpace(step.Note), id + " missing details.");
                        Need(step.Parent >= 0 && step.Parent <= i, id + " invalid parent.");
                        int ancestor = i;
                        while (ancestor > 0 && ancestor != step.Parent) ancestor = flow.Steps[ancestor - 1].Parent;
                        Need(ancestor == step.Parent, id + " crosses unrelated branches.");
                        StoryRule rule;
                        Need(rules.TryGetValue(step.Key, out rule), id + " unknown condition.");
                        Need(rule.Choices.Any(choice => choice.Value == step.Value), id + " unmapped value.");
                        Need(rule.Sources.Split('、').Contains(step.Source) &&
                            index.Details(step.Key).Any(reference =>
                                String.Equals(reference.Source, step.Source, StringComparison.OrdinalIgnoreCase) &&
                                (reference.Kind == "寫入" && reference.Value == step.Value || reference.Evaluate(step.Value) == true)),
                            id + " lacks the listed value in " + step.Source + ".");
                        seen.Add(step.Key);
                    }
                }
                Need(seen.SetEquals(ExpectedKeys), "Coverage differs. Missing: " + String.Join(", ", ExpectedKeys.Except(seen)) +
                    ". Extra: " + String.Join(", ", seen.Except(ExpectedKeys)) + ".");

                var caelar = Route(flows, "BD_CAELAR_FATE");
                var obey = Step(caelar, "BD_CAELAR_FATE", 1);
                var fight = Step(caelar, "BD_CAELAR_FATE", 2);
                var killed = Step(caelar, "BD_CAELAR_FATE", 3);
                Need(obey.Source == "BDBELHIF.DLG" && fight.Source == "BDCAELAR.DLG" && killed.Source == "BDCAELAR.DLG" &&
                    obey.Parent == fight.Parent && fight.Parent == killed.Parent, "Caelar's three answers require parallel branches.");

                var rocks = Route(flows, "BD_SDD251");
                Need(Parent(rocks, Step(rocks, "BD_SDD251", 5)) == Step(rocks, "BD_SDD251", 4) &&
                    Parent(rocks, Step(rocks, "BD_SDD251", 11)) == Step(rocks, "BD_SDD251", 10),
                    "The two roadblock combat resolutions must follow their respective hostility paths.");
                CheckRoadblock(index, 4, 5);
                CheckRoadblock(index, 10, 11);

                var thrix = Route(flows, "BD_THRIX_RIDDLE_LOST");
                var wrong = Step(thrix, "BD_THRIX_RIDDLE_LOST", 1);
                var right = Step(thrix, "BD_THRIX_RIDDLE_WON", 1);
                Need(wrong != right && wrong.Parent != 0 && wrong.Parent == right.Parent &&
                    Parent(thrix, wrong) == Step(thrix, "BD_THRIX_PLOT", 10),
                    "The shared answered state must show the independent right and wrong outcomes.");
                var answers = index.DialogueState("BDTHRIX.DLG", 117)
                    .Where(reply => Writes(reply.Actions, "BD_THRIX_PLOT", 10)).ToArray();
                Need(answers.Any(reply => Writes(reply.Actions, "BD_THRIX_RIDDLE_LOST", 1) &&
                            !Writes(reply.Actions, "BD_THRIX_RIDDLE_WON", 1)) &&
                     answers.Any(reply => Writes(reply.Actions, "BD_THRIX_RIDDLE_WON", 1) &&
                            !Writes(reply.Actions, "BD_THRIX_RIDDLE_LOST", 1)),
                    "Installed Thrix replies must record the shared phase and their own answers together.");

                var glint = Route(flows, "BD_GLINT_ROMANCECHECK");
                var eligible = Step(glint, "BD_GLINT_ROMANCECHECK", 1);
                var ineligible = Step(glint, "BD_GLINT_ROMANCECHECK", 2);
                var opening = Step(glint, "BD_GLINT_ROMANCEACTIVE", 1);
                Need(Parent(glint, opening) == eligible && eligible.Parent == ineligible.Parent &&
                    Parent(glint, Step(glint, "BD_GLINT_ROMANCEACTIVE", 2)) == opening &&
                    Parent(glint, Step(glint, "BD_GLINT_ROMANCEACTIVE", 3)) == opening,
                    "Separate Glint's eligibility, opening, continuation and cancellation.");

                Console.WriteLine("PASS WV-116: {0} distinct conditions, {1} expansion routes, {2} installed source/value checks.",
                    seen.Count, flows.Length, flows.Sum(flow => flow.Steps.Length));
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error.Message);
                return 1;
            }
        }

        private static QuestFlow Route(QuestFlow[] flows, string key)
        {
            return flows.Single(flow => flow.Steps.Any(step => step.Key == key));
        }

        private static QuestStep Step(QuestFlow flow, string key, int value)
        {
            return flow.Steps.Single(step => step.Key == key && step.Value == value);
        }

        private static QuestStep Parent(QuestFlow flow, QuestStep step)
        {
            return step.Parent == 0 ? null : flow.Steps[step.Parent - 1];
        }

        private static void CheckRoadblock(WorldReferences index, int hostile, int settled)
        {
            const string key = "BD_SDD251";
            var results = index.Details(key).Where(reference =>
                String.Equals(reference.Source, "BD5000.BCS", StringComparison.OrdinalIgnoreCase) &&
                reference.Kind == "寫入" && reference.Value == settled);
            string[] deaths = { "SPRITE_IS_DEADBDBATTUK", "SPRITE_IS_DEADBDSICKLY", "SPRITE_IS_DEADBDRAGGEM" };
            Need(results.SelectMany(index.WritingSections).Any(section =>
                section.Conditions.Any(condition => String.Equals(condition.Name, key, StringComparison.OrdinalIgnoreCase) &&
                    condition.Instruction.Evaluate(hostile) == true &&
                    condition.Instruction.Evaluate(hostile == 4 ? 10 : 4) == false) &&
                deaths.All(death => section.Conditions.Any(condition =>
                    String.Equals(condition.Name, death, StringComparison.OrdinalIgnoreCase)))),
                "Installed roadblock script needs the corresponding hostile branch and all three deaths for value " + settled);
        }

        private static bool Writes(SectionAction[] actions, string key, int value)
        {
            return actions.Any(action => String.Equals(action.Name, key, StringComparison.OrdinalIgnoreCase) &&
                action.Instruction.Kind == "寫入" && action.Instruction.Value == value);
        }

        private static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidDataException(message);
        }
    }
}
