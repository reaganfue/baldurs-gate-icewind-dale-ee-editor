using System;
using System.IO;
using System.Linq;
using System.Reflection;

namespace ThreeRealms
{
    internal static class CampaignAdventureChecks
    {
        static int Main(string[] args)
        {
            try
            {
                Need(args.Length == 2, "Supply the BGEE + Siege of Dragonspear and BG2EE installation directories.");
                var type = typeof(QuestFlow).Assembly.GetType("ThreeRealms.CampaignAdventureFlows");
                Need(type != null, "Missing the Siege of Dragonspear and Throne of Bhaal adventure flows.");
                var siege = CheckFlows(type, "Siege", "龍矛｜", "BGEE", args[0]);
                var throne = CheckFlows(type, "Throne", "巴爾王座｜", "BG2EE", args[1]);
                CheckDeposit(siege.Item1, siege.Item2);
                CheckSendai(throne.Item1, throne.Item2);
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error.Message);
                return 1;
            }
        }

        private static Tuple<QuestFlow[], WorldReferences> CheckFlows(Type type, string fieldName, string prefix, string game, string directory)
        {
            var field = type.GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Static);
            Need(field != null, "Missing " + fieldName + " adventures.");
            var flows = (QuestFlow[])field.GetValue(null);
            var rules = StoryCatalog.Story(game).ToDictionary(rule => rule.Key);
            var index = WorldReferences.Load(directory, "en_US");
            Need(index.Readable && !index.Incomplete, index.Warning ?? "Cannot read " + game + " installation resources.");
            Need(flows.Length >= 8 && flows.Select(flow => flow.Title).Distinct().Count() == flows.Length,
                fieldName + " must have at least eight distinct adventures.");
            foreach (QuestFlow flow in flows)
            {
                Need(flow.Title.StartsWith(prefix, StringComparison.Ordinal) && flow.Steps.Length >= 3,
                    "Missing campaign title or progression: " + flow.Title);
                for (int i = 0; i < flow.Steps.Length; i++)
                {
                    QuestStep step = flow.Steps[i];
                    string location = flow.Title + " / " + step.Title;
                    Need(step.Parent >= 0 && step.Parent <= i, "Invalid predecessor: " + location);
                    StoryRule rule;
                    Need(rules.TryGetValue(step.Key, out rule) && rule.Sources.Split('、').Contains(step.Source),
                        "Missing same-campaign rule or source: " + location);
                    Need(step.Value.HasValue && rule.Choices.Any(choice => choice.Value == step.Value),
                        "Value is absent from the story rule: " + location);
                    Need(index.Details(step.Key).Any(reference => reference.Source == step.Source && reference.Value == step.Value &&
                        (reference.Kind == "寫入" || IsEqual(reference, step.Value.Value))),
                        "Installed source lacks the step's exact value: " + location);
                }
            }
            Console.WriteLine("{0}: {1} adventures, {2} linked steps checked against the installed resources.",
                fieldName, flows.Length, flows.Sum(flow => flow.Steps.Length));
            return Tuple.Create(flows, index);
        }

        private static void CheckDeposit(QuestFlow[] flows, WorldReferences index)
        {
            var report = index.DialogueState("BDTEERA.DLG", 7);
            var regular = report.Single(route => route.NextState == 8 && Writes(route, "BD_TO_THE_BANK", 2));
            var replaced = report.Single(route => route.NextState == 11 && Writes(route, "BD_TO_THE_BANK", 2));
            var lost = report.Single(route => route.NextState == 12 && Writes(route, "BD_TO_THE_BANK", 3));
            Need(HasCondition(regular.ReplyConditions, "BD_TEERA_DEPOSITED", 1) &&
                HasCondition(replaced.ReplyConditions, "BD_TEERA_DEPOSITED", 1) &&
                HasCondition(lost.ReplyConditions, "BD_TEERA_DEPOSITED", 0) &&
                replaced.ReplyConditions.Any(c => TheftRequired(c)) && lost.ReplyConditions.Any(c => TheftRequired(c)),
                "The three deposit reports must separate paid, paid after theft, and unpaid after theft.");

            var flow = Flow(flows, "BD_TO_THE_BANK");
            var successes = flow.Steps.Where(step => step.Key == "BD_TO_THE_BANK" && step.Value == 2).ToArray();
            Need(!regular.ReplyConditions.Any(c => TheftRequired(c)) &&
                successes.Any(step => step.Title.Contains("帳目") && step.Note.Contains("補繳")),
                "The generic acknowledgement also applies after replacing stolen money.");
            Need(successes.Length == 2 && successes.All(flow.Shared) && successes.Select(step => step.Title).Distinct().Count() == 2,
                "The two successful reports share a value and both must be visible.");
            Need(successes.All(step => flow.Steps[step.Parent - 1].Key == "BD_TEERA_DEPOSITED") &&
                flow.Steps[flow.Steps.Single(step => step.Key == "BD_TO_THE_BANK" && step.Value == 3).Parent - 1].Key == "BD_ZELMA_PICKPOCKETED",
                "Deposit and theft need to lead to the appropriate report steps.");
        }

        private static void CheckSendai(QuestFlow[] flows, WorldReferences index)
        {
            Need(index.Details("SENDAICUTSCENE1").Where(reference => reference.Source == "TP6109.BCS" &&
                reference.Kind == "寫入" && reference.Value == 1).SelectMany(index.WritingSections).Any(section =>
                    section.Conditions.Any(c => Same(c.Name, "SPRITE_IS_DEADSENKEN01")) &&
                    HasCondition(section.Conditions, "SENDAICUTSCENE1", 0)),
                "Sendai's first cutscene requires a dead sentry and an unstarted flag.");
            Need(index.DialogueState("SENGUA02.DLG", 0).Any(route => HasCondition(route.StateConditions, "SENDAICUTSCENE1", 1) &&
                Writes(route, "SENDAICUTSCENE1", 2)), "The captain's report must advance the first cutscene flag.");
            var steps = Flow(flows, "SENDAICUTSCENE1").Steps;
            var report = steps.Single(step => step.Key == "SENDAICUTSCENE1" && step.Value == 2);
            Need(report.Source == "SENGUA02.DLG" && report.Parent > 0 &&
                steps[report.Parent - 1].Source == "TP6109.BCS" && steps[report.Parent - 1].Key == "SENDAICUTSCENE1",
                "The flow must link the captain's first report to its trigger.");
        }

        private static QuestFlow Flow(QuestFlow[] flows, string key)
        {
            return flows.Single(flow => flow.Steps.Any(step => step.Key == key));
        }

        private static bool TheftRequired(SectionCondition condition)
        {
            return Same(condition.Name, "BD_ZELMA_PICKPOCKETED") &&
                condition.Instruction.Evaluate(0) == false && condition.Instruction.Evaluate(1) == true;
        }

        private static bool HasCondition(SectionCondition[] conditions, string name, int value)
        {
            return conditions.Any(condition => Same(condition.Name, name) && IsEqual(condition.Instruction, value));
        }

        private static bool IsEqual(WorldReference reference, int value)
        {
            return reference.Evaluate(value) == true &&
                reference.Evaluate(value - 1) == false && reference.Evaluate(value + 1) == false;
        }

        private static bool Writes(DialogueRoute route, string name, int value)
        {
            return route.Actions.Any(action => Same(action.Name, name) && action.Instruction.Kind == "寫入" &&
                action.Instruction.Value == value);
        }

        private static bool Same(string first, string second)
        {
            return String.Equals(first, second, StringComparison.OrdinalIgnoreCase);
        }

        private static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidDataException(message);
        }
    }
}
