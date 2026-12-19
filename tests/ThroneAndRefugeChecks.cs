using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace ThreeRealms
{
    internal static class ThroneAndRefugeChecks
    {
        private const string ExpectedKeys =
            "TALKEDTOMARLOWE PCKILLEDMALLA INFORMPLOTCUTACTIVE KISEREVIL KISERSPAWN5014 SARKIS01FIGHT " +
            "SAEMONLEAVE SAEMONPLOT TALKEDTOLICH MALLAGONE OHD_INSCRIBED_SAEMON AMGUARDLEAVE " +
            "TALKEDTOAMBAR01 TALKEDONCESENPRI OHN_HAYES_DROP OHN_KNOCKTOR_PLOT OHN_KING_PLOT OHN_BARAD_PLOT " +
            "OHN_MIRONDA_PLOT SOLAUFEINLIKES DEMONHATESALL UDSOLTIMERON UDMOVETOBEHOLDER PHAERESPEAKBEHOLD " +
            "SOLNOTALK1 ASKEDFORBOOK PERMISSIONTOOPENDOOR SVIRHOSTILE DROWSLAVESFREE SLAVERESULT ARCHERTALK " +
            "FIVETALK KNOWMARLOWE MEL01GROMNIRDEATH MELISSANJAIL AMARCHENEMY AMMERCENEMY TETHYRBATTLESTART " +
            "TALKEDSARMEL01 OHN_AMANIS_PLOT OHN_KIRIK_PLOT OHN_KIRIK_WM OHN_MERETH_PLOT " +
            "OHN_REFUGE_HOSTILE OHN_REFUGE_INACTIVE OHN_REGI_PLOT";

        static int Main(string[] args)
        {
            try
            {
                Need(args.Length == 1, "Supply the BG2EE installation directory.");
                var index = WorldReferences.Load(args[0], "zh_CN");
                Need(index.Readable && !index.Incomplete, index.Warning ?? "BG2EE resources could not be read");

                var type = typeof(QuestFlow).Assembly.GetType("ThreeRealms.ThroneAndRefuge");
                Need(type != null, "WV-122 is missing the Underdark, refuge, and Throne of Bhaal flows.");
                var field = type.GetField("All", BindingFlags.Static | BindingFlags.NonPublic);
                Need(field != null, "WV-122 needs a shared catalogue of its quest flows.");
                var flows = (QuestFlow[])field.GetValue(null);

                CheckCoverage(flows, index);
                CheckBranches(flows, index);
                Console.WriteLine("PASS WV-122: {0} flows, {1} nodes, {2} distinct keys, {3} sources",
                    flows.Length, flows.Sum(flow => flow.Steps.Length), ExpectedKeys.Split(' ').Length,
                    flows.SelectMany(flow => flow.Steps).Select(step => step.Source).Distinct().Count());
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error.Message);
                return 1;
            }
        }

        static void CheckCoverage(QuestFlow[] flows, WorldReferences index)
        {
            var keys = new HashSet<string>(ExpectedKeys.Split(' '));
            var steps = flows.SelectMany(flow => flow.Steps).ToArray();
            Need(keys.SetEquals(steps.Select(step => step.Key)), "WV-122 keys differ. Missing: " +
                string.Join(", ", keys.Except(steps.Select(step => step.Key))) + ". Unexpected: " +
                string.Join(", ", steps.Select(step => step.Key).Distinct().Except(keys)));
            var existingTitles = Bg2QuestFlows.All.Concat(Bg2AdventureFlows.All)
                .Concat(CampaignAdventureFlows.Throne).Select(flow => flow.Title);
            var titles = new HashSet<string>(existingTitles);
            var rules = StoryCatalog.Story("BG2EE").ToDictionary(rule => rule.Key);

            foreach (var flow in flows)
            {
                Need(flow.Steps.Length >= 2 && !string.IsNullOrWhiteSpace(flow.Summary) && titles.Add(flow.Title),
                    "Incomplete flow or duplicate title: " + flow.Title);
                Need(flow.Title.StartsWith("巴爾王座｜", StringComparison.Ordinal) == (flow.Book == QuestBook.Expansion),
                    "The route title and book disagree: " + flow.Title);
                for (int i = 0; i < flow.Steps.Length; i++)
                {
                    var step = flow.Steps[i];
                    string id = flow.Title + " / " + step.Title + " / " + step.Key;
                    Need(step.Parent >= 0 && step.Parent <= i, "Invalid parent: " + id);
                    int ancestor = i;
                    while (ancestor > 0 && ancestor != step.Parent) ancestor = flow.Steps[ancestor - 1].Parent;
                    Need(ancestor == step.Parent, "Non-contiguous branch: " + id);
                    StoryRule rule;
                    Need(!string.IsNullOrWhiteSpace(step.Kind) && !string.IsNullOrWhiteSpace(step.Note) &&
                        step.Value.HasValue && rules.TryGetValue(step.Key, out rule) &&
                        rule.Choices.Any(choice => choice.Value == step.Value) && rule.Sources.Split('、').Contains(step.Source),
                        "Missing story key, source, or value: " + id);
                    Need(index.Details(step.Key).Any(reference => Same(reference.Source, step.Source) &&
                        (reference.Kind == "寫入" && reference.Value == step.Value || reference.Evaluate(step.Value) == true)),
                        "Missing installed resource evidence: " + id + " = " + step.Value + " / " + step.Source);
                }
            }
        }

        static void CheckBranches(QuestFlow[] flows, WorldReferences index)
        {
            var slaves = Route(flows, "DROWSLAVESFREE");
            Need(slaves.Book == QuestBook.Main, "Ust Natha belongs to Shadows of Amn");
            var armed = Node(slaves, "DROWSLAVESFREE", 1, "DADROW03.DLG");
            var unarmed = Node(slaves, "DROWSLAVESFREE", 2, "DADROW03.DLG");
            Need(armed.Parent == unarmed.Parent, "Armed and unarmed departures must be alternatives.");
            var settlement = index.Details("SLAVERESULT").Single(row =>
                Same(row.Source, "AR2200.BCS") && row.Kind == "寫入" && row.Value == 10);
            for (int state = 1; state <= 4; state++)
            {
                Node(slaves, "SLAVERESULT", state, "DASLAVE1.DLG");
                Need(index.WritingSections(settlement).Any(section => Tests(section, "SLAVERESULT", state)),
                    "The shared slave-departure settlement must accept disposition " + state);
            }
            Node(slaves, "SLAVERESULT", 10, "AR2200.BCS");

            var cave = Route(flows, "SAEMONLEAVE");
            var town = Node(cave, "SAEMONLEAVE", 1, "AR5500.BCS");
            var departure = Node(cave, "SAEMONLEAVE", 2, "AMSAEMON.BCS");
            Need(cave.Book == QuestBook.Expansion && Parent(cave, departure) == town,
                "The cave departure consumes the city condition in Throne of Bhaal.");
            var departureWrite = index.Details(departure.Key).Single(row =>
                Same(row.Source, departure.Source) && row.Kind == "寫入" && row.Value == departure.Value);
            Need(index.WritingSections(departureWrite).Any(section => Tests(section, town.Key, 1)),
                "The departure script no longer checks the city flag.");
            Need(Route(flows, "OHD_INSCRIBED_SAEMON") != cave, "Dorn's ritual uses a distinct Saemon route.");

            var refuge = Route(flows, "OHN_REFUGE_INACTIVE");
            var deactivate = Node(refuge, "OHN_REFUGE_INACTIVE", 1, "OH6200.BCS");
            var reactivate = Node(refuge, "OHN_REFUGE_INACTIVE", 0, "OH6200.BCS");
            Need(deactivate.Parent == reactivate.Parent && Route(flows, "OHN_REFUGE_HOSTILE") != refuge,
                "Resident availability is reversible and separate from hostility.");
        }

        static QuestFlow Route(QuestFlow[] flows, string key)
        {
            return flows.Single(flow => flow.Steps.Any(step => step.Key == key));
        }

        static QuestStep Node(QuestFlow flow, string key, int value, string source)
        {
            return flow.Steps.Single(step => step.Key == key && step.Value == value && step.Source == source);
        }

        static QuestStep Parent(QuestFlow flow, QuestStep step)
        {
            return step.Parent == 0 ? null : flow.Steps[step.Parent - 1];
        }

        static bool Tests(ReferenceSection section, string key, int value)
        {
            return section.Conditions.Any(condition => Same(condition.Name, key) &&
                condition.Instruction.Evaluate(value) == true);
        }

        static bool Same(string actual, string expected)
        {
            return string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);
        }

        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidDataException(message);
        }
    }
}
