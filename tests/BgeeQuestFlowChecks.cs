using System;
using System.IO;
using System.Linq;
using System.Reflection;

namespace ThreeRealms
{
    internal static class BgeeQuestFlowChecks
    {
        private static int Main(string[] args)
        {
            if (args.Length != 1)
            {
                Console.Error.WriteLine("Usage: BgeeQuestFlowChecks <BGEE installation>");
                return 1;
            }
            try
            {
                // The same assertions run against the pre-feature and post-feature builds.
                Type catalog = typeof(BgeeQuestFlowChecks).Assembly.GetType("ThreeRealms.BgeeQuestFlows");
                Need(catalog != null, "Missing BGEE quest flows.");
                var field = catalog.GetField("All", BindingFlags.NonPublic | BindingFlags.Static);
                Need(field != null, "Missing BGEE quest flow entries.");
                object[] flows = ((Array)field.GetValue(null)).Cast<object>().ToArray();

                object[] drizzt = Steps(flows, "DRIZZTGNOLLS", 12);
                int threshold = Position(drizzt, "DRIZZTGNOLLS", 12);
                object aided = drizzt[Position(drizzt, "HELPDRIZZT", 1) - 1];
                object abstained = drizzt[Position(drizzt, "HELPDRIZZT", 0) - 1];
                Need(Field<int>(aided, "Parent") == threshold && Field<int>(abstained, "Parent") == threshold,
                    "The assisted and unassisted replies must be separate branches of the count of 12.");

                object[] hurgan = Steps(flows, "HURGANQUEST", 1);
                Need(Field<string>(hurgan[Position(hurgan, "HURGANGOLD", 1) - 1], "Note").Contains("2000") &&
                    Field<string>(hurgan[Position(hurgan, "HURGANHAMM", 1) - 1], "Note").Contains("HAMM04"),
                    "Hurgan's reward offers need distinct payout clues.");

                object[] armor = Steps(flows, "MAKEARMOR", 0);
                object[] sharedValue = armor.Where(step => Match(step, "MAKEARMOR", 2)).ToArray();
                Need(sharedValue.Length == 2 && sharedValue.Select(step => Field<int>(step, "Parent")).Distinct().Count() == 2 &&
                    sharedValue.Any(step => Field<string>(step, "Note").Contains("PLAT06")),
                    "Delivery and the expired shell offer must both be shown, separately, at MakeArmor 2.");

                object[] menhirs = Steps(flows, "BD_MENHIR_PLOT", 6);
                Need(Field<int>(menhirs[Position(menhirs, "BD_MENHIR_PLOT", 7) - 1], "Parent") ==
                    Position(menhirs, "BD_MENHIR_PLOT", 6), "The poet's whistle must be distinct from the six-stone threshold.");
                object[] sick = Steps(flows, "BD_SDD302_INFECTED_DEATHS", 1);
                Need(Position(sick, "BD_SDD302_DEATH_COUNT", 5) < Position(sick, "BD_SDD302_INFECTED_DEATHS", 1),
                    "The patient impact index must be distinct from completed processing.");

                WorldReferences index = WorldReferences.Load(args[0], "zh_CN");
                Need(index.Readable && !index.Incomplete, index.Warning);
                CheckDrizztReply(index, 5, 0);
                CheckDrizztReply(index, 6, 1);
                DialogueRoute[] pay = index.DialogueState("HURGAN.DLG", 19);
                Need(pay.Any(route => route.NextState == 20 && HasCondition(route.ReplyConditions, "Hurgangold", 1)) &&
                    pay.Any(route => route.NextState == 22 && HasCondition(route.ReplyConditions, "Hurganhamm", 1)),
                    "Installed Hurgan dialogue lacks separate cash and hammer responses.");
                CheckArmorReply(index, 5, 0);
                CheckArmorReply(index, 9, 1);
                Need(index.Details("BD_MENHIR_PLOT").Any(reference => reference.Source.Equals("BD1000.BCS", StringComparison.OrdinalIgnoreCase) &&
                    reference.Value == 6 && reference.Evaluate(6) == true && reference.Evaluate(5) == false),
                    "Installed Coast Way Crossing script lacks the six-stone threshold.");
                Need(HasWrite(index.DialogueState("BDPRIN.DLG", 15).Single(), "BD_MENHIR_PLOT", 7),
                    "Installed poet dialogue lacks the whistle handoff state change.");
                Need(index.DialogueState("BDDOSIA.DLG", 8).Any(route => HasWrite(route, "BD_SDD302_UNCOMMON_COLD", 1) &&
                    HasWrite(route, "BD_SDD302_DEATH_COUNT", 5)), "Installed assignment does not initialize the impact index.");
                Need(index.Details("BD_SDD302_INFECTED_DEATHS").Any(reference => reference.Source.Equals("BDDOSIA.BCS", StringComparison.OrdinalIgnoreCase) &&
                    reference.Kind == "寫入" && reference.Value == 1), "Installed patient follow-up lacks its processing flag.");
                Console.WriteLine("BGEE and SoD quest flows: {0} routes, {1} nodes. Representative branch and installation checks passed.",
                    flows.Length, flows.Sum(flow => ((Array)Field<object>(flow, "Steps")).Length));
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error.Message);
                return 1;
            }
        }

        private static void CheckDrizztReply(WorldReferences index, int state, int aided)
        {
            var replies = index.DialogueState("DRIZZT.DLG", state);
            Need(replies.Length > 0 && replies.All(route => HasCondition(route.StateConditions, "DrizztGnolls", 12) &&
                HasCondition(route.StateConditions, "HelpDrizzt", aided) && route.Actions.Any(action =>
                    action.Name.Equals("DrizztGnolls", StringComparison.OrdinalIgnoreCase) &&
                    action.Instruction.Kind == "增減" && action.Instruction.Value == 1)),
                "Installed Drizzt dialogue does not match the threshold, aid branch and count increment.");
        }

        private static void CheckArmorReply(WorldReferences index, int state, int before)
        {
            Need(index.DialogueState("TAEROM.DLG", state).Any(route => HasCondition(route.StateConditions, "MakeArmor", before) &&
                HasWrite(route, "MakeArmor", 2)), "Installed Taerom dialogue lacks transition to 2 from " + before);
        }

        private static bool HasCondition(SectionCondition[] conditions, string name, int value)
        {
            return conditions.Any(condition => condition.Name.Equals(name, StringComparison.OrdinalIgnoreCase) &&
                condition.Instruction.Value == value && condition.Instruction.Evaluate(value) == true &&
                condition.Instruction.Evaluate(value - 1) == false && condition.Instruction.Evaluate(value + 1) == false);
        }

        private static bool HasWrite(DialogueRoute route, string name, int value)
        {
            return route.Actions.Any(action => action.Name.Equals(name, StringComparison.OrdinalIgnoreCase) &&
                action.Instruction.Kind == "寫入" && action.Instruction.Value == value);
        }

        private static object[] Steps(object[] flows, string key, int value)
        {
            return flows.Select(flow => ((Array)Field<object>(flow, "Steps")).Cast<object>().ToArray())
                .Single(steps => steps.Any(step => Match(step, key, value)));
        }

        private static int Position(object[] steps, string key, int value)
        {
            return steps.Select((step, index) => Match(step, key, value) ? index + 1 : 0).Single(index => index != 0);
        }

        private static bool Match(object step, string key, int value)
        {
            return Field<string>(step, "Key") == key && Field<int?>(step, "Value") == value;
        }

        private static T Field<T>(object value, string name)
        {
            return (T)value.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(value);
        }

        private static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidDataException(message);
        }
    }
}
