using System;
using System.IO;
using System.Linq;
using System.Reflection;

namespace ThreeRealms
{
    internal static class BgeeAdventureChecks
    {
        private static int Main(string[] args)
        {
            if (args.Length != 1)
            {
                Console.Error.WriteLine("Usage: BgeeAdventureChecks <BGEE installation>");
                return 1;
            }

            try
            {
                Type catalog = typeof(BgeeAdventureChecks).Assembly.GetType("ThreeRealms.BgeeAdventureFlows");
                Need(catalog != null, "Missing BGEE adventure flows.");
                FieldInfo entries = catalog.GetField("All", BindingFlags.Static | BindingFlags.NonPublic);
                Need(entries != null, "Missing BGEE adventure flow entries.");
                QuestFlow[] flows = (QuestFlow[])entries.GetValue(null);
                Need(flows.Length >= 16 && flows.Select(flow => flow.Title).Distinct().Count() == flows.Length,
                    "Expected distinct BGEE adventure flows covering the prologue, side quests and companions.");

                QuestFlow candlekeep = Find(flows, "HELPFIREBEAD");
                QuestFlow beregost = Find(flows, "FIREBEADDONE");
                Need(candlekeep != beregost && candlekeep.Steps.All(step => step.Source == "FIREB1.DLG") &&
                    beregost.Steps.All(step => step.Source == "FIREBE.DLG"), "Keep the scroll and book errands separate.");
                Need(candlekeep.Steps.Any(step => Is(step, "HELPFIREBEAD", 1) && step.Parent == 0) &&
                    candlekeep.Steps.Any(step => Is(step, "HELPFIREBEAD", 2)), "Include Candlekeep's request and scroll handoff.");
                int introduction = Position(beregost, "TALKEDTOFIREBEAD", 1);
                Need(beregost.Steps.Count(step => Is(step, "FIREBEADDONE", 1) && step.Parent == introduction) == 2,
                    "Keep the two book rewards under the Beregost introduction.");

                QuestFlow blades = Find(flows, "HELPPERDUE");
                Need(blades.Steps.Count(step => Is(step, "HELPPERDUE", 2)) >= 2 &&
                    blades.Steps.Any(step => Is(step, "PERDUEPAYMENT", 50)) &&
                    blades.Steps.Any(step => Is(step, "PERDUEPAYMENT", 75)),
                    "Perdue's shared completion value must retain the alternate settlement and distinct offers.");
                QuestFlow minsc = Find(flows, "HELPMINSC");
                Need(minsc.Steps.Any(step => Is(step, "HELPMINSC", 2) && step.Source == "MINSCJ.DLG") &&
                    minsc.Steps.Any(step => Is(step, "HELPMINSC", 2) && step.Source == "DYNAHE.DLG"),
                    "Minsc's deadline and Dynaheir's rescue share a value but need separate evidence.");

                WorldReferences index = WorldReferences.Load(args[0], "zh_CN");
                Need(index.Readable && !index.Incomplete, index.Warning);
                foreach (QuestStep step in flows.SelectMany(flow => flow.Steps))
                {
                    Need(index.Details(step.Key).Any(reference => reference.Source.Equals(step.Source, StringComparison.OrdinalIgnoreCase) &&
                        (!step.Value.HasValue || reference.Value == step.Value)),
                        "No installed reference for " + step.Key + "=" + step.Value + " in " + step.Source);
                }

                Need(Writes(index, "FIREB1.DLG", 0, "HELPFIREBEAD", 1) &&
                    Writes(index, "FIREB1.DLG", 2, "HELPFIREBEAD", 2) &&
                    index.DialogueState("TETHTO.DLG", 8).Any(route =>
                        Checks(route, "TALKEDTOTETHTORIL", 1) && Writes(route, "TALKEDTOTETHTORIL", 2)) &&
                    !index.Sources("FIREBEADDONE").Contains("FIREB1.DLG", StringComparer.OrdinalIgnoreCase) &&
                    !index.Sources("HELPFIREBEAD").Contains("FIREBE.DLG", StringComparer.OrdinalIgnoreCase),
                    "Installed Candlekeep dialogue must contain its own stages, separate from Beregost.");
                for (int state = 0; state <= 1; state++)
                {
                    Need(index.DialogueState("FIREBE.DLG", state).Any(route =>
                        Checks(route, "TALKEDTOFIREBEAD", 1) && Checks(route, "FIREBEADDONE", 0) &&
                        Writes(route, "FIREBEADDONE", 1)), "Installed book handoff lacks the Beregost-specific gates.");
                }

                Need(Writes(index, "PERDUE.DLG", 7, "PERDUEPAYMENT", 50) &&
                    Writes(index, "PERDUE.DLG", 8, "PERDUEPAYMENT", 75) &&
                    Writes(index, "PERDUE.DLG", 12, "HELPPERDUE", 2) &&
                    Writes(index, "PERDUE.DLG", 14, "HELPPERDUE", 2),
                    "Installed Perdue dialogue lacks either the separate offers or the shared completion value.");
                Need(index.DialogueState("MINSCJ.DLG", 1).Any(route =>
                    Checks(route, "HELPMINSC", 1) && Writes(route, "HELPMINSC", 2)) &&
                    Writes(index, "DYNAHE.DLG", 0, "HELPMINSC", 2),
                    "Installed Minsc and Dynaheir dialogues must both support outcome value 2.");
                Need(index.DialogueState("THALAN.DLG", 27).Count(route =>
                    Checks(route, "TRANSFORMEDCHICKEN", 0) && Writes(route, "TRANSFORMEDCHICKEN", 1)) == 2 &&
                    Writes(index, "MELICA.DLG", 23, "TRANSFORMEDCHICKEN", 2) &&
                    Writes(index, "THALAN.DLG", 28, "TRANSFORMEDCHICKEN", 2),
                    "Installed Melicamp dialogue must retain both casting outcomes and both endings.");

                Console.WriteLine("BGEE adventures: {0} flows, {1} nodes. Catalog and installed-source checks passed.",
                    flows.Length, flows.Sum(flow => flow.Steps.Length));
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error.Message);
                return 1;
            }
        }

        private static QuestFlow Find(QuestFlow[] flows, string key)
        {
            return flows.Single(flow => flow.Steps.Any(step => step.Key == key));
        }

        private static int Position(QuestFlow flow, string key, int value)
        {
            return flow.Steps.Select((step, index) => Is(step, key, value) ? index + 1 : 0).Single(index => index != 0);
        }

        private static bool Is(QuestStep step, string key, int value)
        {
            return step.Key == key && step.Value == value;
        }

        private static bool Checks(DialogueRoute route, string key, int value)
        {
            return route.StateConditions.Concat(route.ReplyConditions).Any(condition =>
                condition.Name.Equals(key, StringComparison.OrdinalIgnoreCase) && condition.Instruction.Value == value &&
                condition.Instruction.Evaluate(value) == true && condition.Instruction.Evaluate(value - 1) == false &&
                condition.Instruction.Evaluate(value + 1) == false);
        }

        private static bool Writes(WorldReferences index, string source, int state, string key, int value)
        {
            return index.DialogueState(source, state).Any(route => Writes(route, key, value));
        }

        private static bool Writes(DialogueRoute route, string key, int value)
        {
            return route.Actions.Any(action => action.Name.Equals(key, StringComparison.OrdinalIgnoreCase) &&
                action.Instruction.Kind == "寫入" && action.Instruction.Value == value);
        }

        private static void Need(bool condition, string error)
        {
            if (!condition) throw new InvalidDataException(error);
        }
    }
}
