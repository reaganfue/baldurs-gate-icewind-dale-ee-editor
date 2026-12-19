using System;
using System.IO;
using System.Linq;
using System.Reflection;

namespace ThreeRealms
{
    internal static class Bg2AdventureChecks
    {
        static int Main(string[] args)
        {
            try
            {
                Need(args.Length == 1, "Supply the BG2EE installation directory.");
                var index = WorldReferences.Load(args[0], "en_US");
                Need(index.Readable && !index.Incomplete, index.Warning ?? "BG2EE resources could not be read");
                CheckOriginalAerie(index);
                CheckOriginalDuel(index);

                // Run the same acceptance checks against the archived baseline and the new catalogue.
                var type = typeof(StoryCatalog).Assembly.GetType("ThreeRealms.Bg2AdventureFlows");
                Need(type != null, "BG2EE has no additional Shadows of Amn adventure flows.");
                var flows = (QuestFlow[])type.GetField("All", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
                CheckCatalogue(flows, index);
                CheckAerie(flows);
                CheckDuel(flows);
                var cernd = Route(flows,"CERNDPLOT");
                Need(index.DialogueState("CERNDJ.DLG",18).Any(r=>Writes(r,"CERNDPLOT",1) && Writes(r,"CERNDIGAROL",2)) &&
                    index.DialogueState("CERNDJ.DLG",29).Any(r=>Writes(r,"CERNDIGAROL",3)) &&
                    Array.IndexOf(cernd.Steps,Step(cernd,"CERNDPLOT",1,"CERNDJ.DLG")) <
                    Array.IndexOf(cernd.Steps,Step(cernd,"CERNDIGAROL",3,"CERNDJ.DLG")),
                    "Cernd's personal quest starts before the later talk about the house.");
                Need(Step(Route(flows,"ATTACKEDSHADOW"),"ATTACKEDSHADOW",2,"C6THIEF.BCS").Parent==0 &&
                    Step(Route(flows,"OHN_PLOT"),"OHN_PLOT",5,"OH6300.BCS").Parent==0 &&
                    Step(Route(flows,"ELVENCITYTREE"),"ELVENCITYTREE",1,"C6ELHAN2.DLG").Parent==0,
                    "A separate script path should not require the preceding dialogue or experience award.");
                Console.WriteLine("PASS {0} BG2EE adventure flows, {1} steps, {2} distinct keys; original dialogue and script evidence verified",
                    flows.Length, flows.Sum(flow => flow.Steps.Length), flows.SelectMany(flow => flow.Steps).Select(step => step.Key).Distinct().Count());
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error.Message);
                return 1;
            }
        }

        static void CheckOriginalAerie(WorldReferences index)
        {
            Need(index.DialogueState("AERIE.DLG", 2).Any(route => Writes(route, "AERIETRANSFORM", 1)) &&
                index.DialogueState("AERIE.DLG", 5).Any(route => Writes(route, "AERIETRANSFORM", 2) &&
                    !Writes(route, "AERIEJOINED", 1)),
                "Handing over the key and ending the transformation exchange require different dialogue outcomes");
            var fallback = index.Details("AERIETRANSFORM").Single(row => row.Source == "AR0607.BCS" &&
                row.Kind == "寫入" && row.Value == 2);
            Need(index.WritingSections(fallback).Any(section => section.Conditions.Any(condition =>
                    Same(condition.Name, "AERIETRANSFORM") && condition.Instruction.Evaluate(0) == true &&
                    condition.Instruction.Evaluate(1) == false)),
                "The circus script must be able to skip the dialogue's intermediate value");
        }

        static void CheckOriginalDuel(WorldReferences index)
        {
            CheckWinScript(index, "MAZZY.BCS", "MAZZYWONFIGHT", "SPRITE_IS_DEADGORF");
            CheckWinScript(index, "GORF.BCS", "GORFWONFIGHT", "SPRITE_IS_DEADMAZZY");
        }

        static void CheckWinScript(WorldReferences index, string source, string win, string opponentDead)
        {
            var write = index.Details(win).Single(row => row.Source == source && row.Kind == "寫入" && row.Value == 1);
            Need(index.WritingSections(write).Any(section =>
                    section.Conditions.Any(condition => Same(condition.Name, opponentDead)) &&
                    section.Actions.Any(action => Same(action.Name, "GORFPLOTON") && action.Instruction.Value == 2)),
                source + " must distinguish the opponent's death from the shared duel settlement");
        }

        static void CheckCatalogue(QuestFlow[] flows, WorldReferences index)
        {
            Need(flows.Length >= 16 && flows.Select(flow => flow.Title).Distinct().Count() == flows.Length,
                "The additional SoA catalogue needs distinct, substantive routes");
            var rules = Bg2Story.Rules.ToDictionary(rule => rule.Key);
            foreach (var flow in flows)
            {
                Need(flow.Steps.Length >= 3, "A route needs multiple states or pieces of evidence: " + flow.Title);
                for (int i = 0; i < flow.Steps.Length; i++)
                {
                    var step = flow.Steps[i];
                    Need(step.Parent >= 0 && step.Parent <= i, "Invalid predecessor: " + flow.Title + " / " + step.Title);
                    StoryRule rule;
                    Need(rules.TryGetValue(step.Key, out rule) && rule.Sources.Split('、').Contains(step.Source) &&
                        rule.Choices.Any(choice => choice.Value == step.Value),
                        "Missing catalogue key, value or source: " + step.Key + " / " + step.Source + " / " + step.Value);
                    Need(index.Details(step.Key).Any(row => Same(row.Source, step.Source) && row.Value == step.Value),
                        "Missing original resource evidence: " + step.Key + " / " + step.Source + " / " + step.Value);
                }
            }
        }

        static void CheckAerie(QuestFlow[] flows)
        {
            var flow = Route(flows, "AERIETRANSFORM");
            var ordinary = Step(flow, "AERIETRANSFORM", 2, "AERIE.DLG");
            var fallback = Step(flow, "AERIETRANSFORM", 2, "AR0607.BCS");
            Need(flow.Shared(ordinary) && flow.Shared(fallback) && ordinary.Parent > 0 && fallback.Parent == 0 &&
                flow.Steps[ordinary.Parent - 1] == Step(flow, "AERIETRANSFORM", 1, "AERIE.DLG"),
                "The same value must retain both the conversation and the bypass without a false prerequisite");
            Step(flow, "AERIEJOINED", 1, "AERIE.DLG");
            Step(flow, "AERIEMOVE", 1, "AERIE.DLG");
            Step(flow, "QUAYLERAELIS", 2, "AERIEJ.DLG");
        }

        static void CheckDuel(QuestFlow[] flows)
        {
            var flow = Route(flows, "GORFPLOTON");
            var wins = Step(flow, "MAZZYWONFIGHT", 1, "MAZZY.BCS");
            var loses = Step(flow, "GORFWONFIGHT", 1, "GORF.BCS");
            Need(wins.Parent > 0 && wins.Parent == loses.Parent &&
                flow.Steps[wins.Parent - 1] == Step(flow, "GORFPLOTON", 1, "GORF1.DLG"),
                "The two duel outcomes must branch from the actual duel, not from each other");
        }

        static QuestFlow Route(QuestFlow[] flows, string key)
        {
            return flows.Single(flow => flow.Steps.Any(step => step.Key == key));
        }

        static QuestStep Step(QuestFlow flow, string key, int value, string source)
        {
            return flow.Steps.Single(step => step.Key == key && step.Value == value && step.Source == source);
        }

        static bool Writes(DialogueRoute route, string key, int value)
        {
            return route.Actions.Any(action => Same(action.Name, key) && action.Instruction.Kind == "寫入" &&
                action.Instruction.Value == value);
        }

        static bool Same(string actual, string expected)
        {
            return String.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);
        }

        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidDataException(message);
        }
    }
}
