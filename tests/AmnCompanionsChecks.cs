using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace ThreeRealms
{
    internal static class AmnCompanionsChecks
    {
        private static readonly string[] ExpectedKeys =
        {
            "AERIEROMANCEACTIVE", "JAHEIRAROMANCEACTIVE", "VICONIAROMANCEACTIVE", "ANOMENROMANCEACTIVE",
            "NEERAROMANCEACTIVE", "DORNROMANCEACTIVE", "RASAADROMANCEACTIVE", "HEXXATROMANCEACTIVE",
            "HAERDALISROMANCEACTIVE", "AERIEMATCH", "JAHEIRAMATCH", "VICONIAMATCH", "ANOMENMATCH",
            "NEERA_ROMANCE", "DORN_ROMANCE_2", "RASAAD_ROMANCE", "AERIEHARDENED", "VICONIAJOINEDPARTY",
            "MAZZYALTAR", "OHD_PLOT", "OHH_CABRINA", "MINSCWITCH", "SAERKPLOT", "EDWINSEESNEVAZIAH",
            "OHN_BGEEROMANCE", "OHR_BGEEROMANCE", "DORNLOVETALKS", "NEERALOVETALKS", "RASAADLOVETALKS",
            "HEXXATLOVETALKS", "HEXXATTOBLOVETALKS", "AERIEVAMPIRE", "ANOMENVAMPIRE", "JAHEIRAVAMPIRE",
            "VICONIAVAMPIRE", "ROMANCEVAMPIRE", "VICONIAMOVE", "MAZZYFREED", "MAZZYTOLD",
            "VICONIAKELDORNFIGHT", "EDWINKELDORNFIGHT", "TALKEDCOR", "ANOMENSAERK", "ANOMENFINALFIGHT",
            "ANOMENKELDORNFIGHT", "ANOMENTRIALONOWN", "GORFMAZZYTALK1"
        };

        private static int Main(string[] args)
        {
            if (args.Length != 1)
            {
                Console.Error.WriteLine("Usage: AmnCompanionsChecks <BG2EE installation>");
                return 1;
            }

            try
            {
                // Resolve the catalog dynamically so this check also runs on the pre-change build.
                var catalog = typeof(QuestFlow).Assembly.GetType("ThreeRealms.AmnCompanions");
                Need(catalog != null, "Missing BG2EE companion routes for WV-120.");
                var field = catalog.GetField("All", BindingFlags.NonPublic | BindingFlags.Static);
                Need(field != null, "Missing the AmnCompanions catalog entries.");
                var flows = (QuestFlow[])field.GetValue(null);
                var index = WorldReferences.Load(args[0], "zh_CN");
                Need(index.Readable && !index.Incomplete, index.Warning);
                var rules = StoryCatalog.Story("BG2EE").ToDictionary(rule => rule.Key);
                var existing = QuestFlow.For("BG2EE");

                var seen = new HashSet<string>(StringComparer.Ordinal);
                Need(flows.Length > 0 && flows.Select(flow => flow.Title).Distinct().Count() == flows.Length,
                    "Missing or duplicate companion routes.");
                foreach (var flow in flows)
                {
                    bool throne = flow.Title.StartsWith("巴爾王座｜", StringComparison.Ordinal);
                    Need(flow.Book == (throne ? QuestBook.Expansion : QuestBook.Main) &&
                        flow.Steps.Length >= 2 && !String.IsNullOrWhiteSpace(flow.Summary) &&
                        !existing.Any(other => other != flow && other.Title == flow.Title),
                        "Invalid route " + flow.Title);

                    for (int i = 0; i < flow.Steps.Length; i++)
                    {
                        var step = flow.Steps[i];
                        string id = flow.Title + " / " + step.Title + " / " + step.Key;
                        Need(step.Value.HasValue && !String.IsNullOrWhiteSpace(step.Title) &&
                            !String.IsNullOrWhiteSpace(step.Kind) && !String.IsNullOrWhiteSpace(step.Note),
                            id + " missing details.");
                        Need(step.Parent >= 0 && step.Parent <= i, id + " invalid parent.");
                        int ancestor = i;
                        while (ancestor > 0 && ancestor != step.Parent)
                            ancestor = flow.Steps[ancestor - 1].Parent;
                        Need(ancestor == step.Parent, id + " crosses unrelated branches.");

                        StoryRule rule;
                        Need(rules.TryGetValue(step.Key, out rule), id + " unknown condition.");
                        Need(rule.Choices.Any(choice => choice.Value == step.Value), id + " unmapped value.");
                        Need(rule.Sources.Split('、').Contains(step.Source) &&
                            index.Details(step.Key).Any(reference => From(reference, step.Source) &&
                                (reference.Kind == "寫入" && reference.Value == step.Value ||
                                 reference.Evaluate(step.Value) == true)),
                            id + " lacks evidence for the value in " + step.Source + ".");
                        seen.Add(step.Key);
                    }
                }

                Need(seen.SetEquals(ExpectedKeys), "Coverage differs. Missing: " +
                    String.Join(", ", ExpectedKeys.Except(seen)) + ". Extra: " +
                    String.Join(", ", seen.Except(ExpectedKeys)) + ".");
                CheckBranches(index, flows);

                Console.WriteLine("PASS WV-120: {0} conditions, {1} base routes, {2} expansion routes, {3} installed source/value checks.",
                    seen.Count, flows.Count(flow => flow.Book == QuestBook.Main),
                    flows.Count(flow => flow.Book == QuestBook.Expansion), flows.Sum(flow => flow.Steps.Length));
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error.Message);
                return 1;
            }
        }

        private static void CheckBranches(WorldReferences index, QuestFlow[] flows)
        {
            var aerie = Route(flows, "AERIEMATCH");
            var pursuing = Step(aerie, "AERIEROMANCEACTIVE", 1);
            var confirmed = Step(aerie, "AERIEROMANCEACTIVE", 2);
            var ended = Step(aerie, "AERIEROMANCEACTIVE", 3);
            Need(Parent(aerie, pursuing) == Step(aerie, "AERIEMATCH", 1) &&
                Parent(aerie, confirmed) == pursuing && Parent(aerie, ended) == pursuing,
                "Aerie needs an eligibility check and separate relationship outcomes.");

            var dorn = Route(flows, "OHD_PLOT");
            var refusal = Step(dorn, "OHD_PLOT", -1);
            var accepted = Step(dorn, "OHD_PLOT", 1);
            Need(refusal.Parent == accepted.Parent && refusal.Parent != 0,
                "Dorn's first encounter must distinguish acceptance from hostility.");

            var neera = Route(flows, "NEERA_ROMANCE");
            var imported = Step(neera, "NEERA_ROMANCE", 3);
            var queued = Step(neera, "OHN_BGEEROMANCE", 1);
            var available = Step(neera, "OHN_BGEEROMANCE", 2);
            var answered = Step(neera, "OHN_BGEEROMANCE", 3);
            Need(Parent(neera, queued) == imported && Parent(neera, available) == queued &&
                Parent(neera, answered) == available &&
                index.Details(queued.Key).Where(reference => From(reference, queued.Source) &&
                    reference.Kind == "寫入" && reference.Value == queued.Value).SelectMany(index.WritingSections)
                    .Any(section => section.Conditions.Any(condition =>
                        String.Equals(condition.Name, imported.Key, StringComparison.OrdinalIgnoreCase) &&
                        condition.Instruction.Evaluate(imported.Value) == true &&
                        condition.Instruction.Evaluate(0) == false)),
                "Neera's imported condition should lead to a separately queued and answered reunion conversation.");

            var rescue = Route(flows, "ROMANCEVAMPIRE");
            string[] victims = { "AERIEVAMPIRE", "ANOMENVAMPIRE", "JAHEIRAVAMPIRE", "VICONIAVAMPIRE" };
            var shared = Step(rescue, "ROMANCEVAMPIRE", 1);
            foreach (string key in victims)
            {
                var seized = Step(rescue, key, 1);
                var appeared = Step(rescue, key, 2);
                var defeated = Step(rescue, key, 3);
                var restored = Step(rescue, key, 4);
                var reunion = Step(rescue, key, 5);
                var replied = Step(rescue, key, 6);
                Need(seized.Parent == shared.Parent && Parent(rescue, appeared) == seized &&
                    Parent(rescue, defeated) == appeared && Parent(rescue, restored) == defeated &&
                    Parent(rescue, reunion) == restored && Parent(rescue, replied) == reunion,
                    "Vampire rescue needs a distinct victim branch for " + key + ".");
                Need(index.Details(key).Where(reference => From(reference, restored.Source) &&
                    reference.Kind == "寫入" && reference.Value == restored.Value).SelectMany(index.WritingSections)
                    .Any(section => section.Conditions.Any(condition =>
                        String.Equals(condition.Name, key, StringComparison.OrdinalIgnoreCase) &&
                        condition.Instruction.Evaluate(3) == true && condition.Instruction.Evaluate(1) == false)),
                    "The altar must check the defeated vampire for " + key + ".");
            }

            var hexxat = Route(flows, "HEXXATTOBLOVETALKS");
            Need(hexxat.Book == QuestBook.Expansion &&
                hexxat.Steps.All(step => step.Key == "HEXXATTOBLOVETALKS") &&
                Route(flows, "HEXXATLOVETALKS").Book == QuestBook.Main,
                "Hexxat's Throne of Bhaal conversation counter must remain separate from Amn.");

            var altar = Route(flows, "MAZZYALTAR");
            var spoken = Step(altar, "MAZZYALTAR", 2);
            var endings = altar.Steps.Where(step => step.Key == spoken.Key && step.Value == 3).ToArray();
            Need(endings.Length == 2 && endings.Any(step => Parent(altar, step) == spoken &&
                step.Source == "MAZZYJ.DLG") && endings.Any(step => step.Parent == 0 && step.Source == "AR1400.BCS"),
                "Mazzy's region-driven closure must be separate from the memorial dialogue.");
        }

        private static bool From(WorldReference reference, string source)
        {
            return String.Equals(reference.Source, source, StringComparison.OrdinalIgnoreCase);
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

        private static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidDataException(message);
        }
    }
}
