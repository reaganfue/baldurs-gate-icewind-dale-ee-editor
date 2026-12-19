using System;
using System.IO;
using System.Linq;
using System.Reflection;

namespace ThreeRealms
{
    internal static class Bg2QuestFlowChecks
    {
        static int Main(string[] args)
        {
            try
            {
                Need(args.Length == 1, "Supply the BG2EE installation directory.");
                var index = WorldReferences.Load(args[0], "en_US");
                Need(index.Readable && !index.Incomplete, index.Warning ?? "BG2EE resources could not be read");
                CheckOriginalDialogue(index);

                // Reflection lets the same acceptance check run against the archived baseline.
                var type = typeof(StoryCatalog).Assembly.GetType("ThreeRealms.Bg2QuestFlows");
                Need(type != null, "BG2EE does not provide quest flows for Bedlen, Drizzt or ToB.");
                var flows = (QuestFlow[])type.GetField("All", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
                CheckBedlen(flows);
                CheckDrizzt(flows);
                CheckOtherBranches(flows);
                Console.WriteLine("PASS BG2EE and ToB representative quest flows and original dialogue evidence");
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error.Message);
                return 1;
            }
        }

        static void CheckOriginalDialogue(WorldReferences index)
        {
            var reward = index.DialogueState("UDSVIR05.DLG", 7).Single();
            var deathNews = index.DialogueState("UDSVIR05.DLG", 24).Single();
            Need(reward.ActorText == 51191 && reward.Ends && Writes(reward, "RESCUEDSVIRFCHILD", 2),
                "Therndle's gift transition did not record the expected value");
            Need(deathNews.ActorText == 51260 && deathNews.NextState == 25 && Writes(deathNews, "RESCUEDSVIRFCHILD", 2),
                "Therndle's death report transition did not record the expected value");
            Need(reward.Transition != deathNews.Transition &&
                index.DialogueParents("UDSVIR05.DLG", 7).Select(route => route.State).OrderBy(state => state)
                    .SequenceEqual(new[] { 6, 8 }) &&
                index.DialogueParents("UDSVIR05.DLG", 24).Any(route => route.State == 16 && route.ReplyText == 51228),
                "Therndle's gift and death report must have different predecessors");

            Need(Reads(index, "C6DRIZZ1.DLG", 0, "BG1DRIZZTITEM", 1) &&
                Reads(index, "C6DRIZZ1.DLG", 39, "BG1DRIZZTITEM", 0),
                "Drizzt's two original meeting routes did not check opposite import values");
            var name = index.DialogueState("C6DRIZZ1.DLG",57).Single();
            var hostile = index.DialogueState("C6DRIZZ1.DLG",58).Single();
            Need(name.ActorText==58657 && name.Transition==142 && name.NextDialog=="C6DRIZZ1" && name.NextState==58 &&
                name.HasStateTrigger && name.StateConditions.Length==0 && !name.HasAction &&
                hostile.Transition==143 && hostile.ActorText==58658 && hostile.Ends && hostile.HasAction &&
                hostile.Actions.Length==0,"Namesake confrontation is separate from the item and death records");
            Need(index.DialogueState("UDPHAE01.DLG", 151).Any(route => Writes(route, "PHAEREHASFAKEEGGS", 1)) &&
                index.Details("MATRONHASFAKEEGGS").Any(row => row.Source == "UDARDUL.DLG" &&
                    row.Kind == "寫入" && row.Value == 1), "The two fake egg recipients need distinct flags");
            Need(index.DialogueState("HPRELATE.DLG", 5).Any(route => Writes(route, "ANOMENISKNIGHT", 1)) &&
                index.Details("ANOMENISNOTKNIGHT").Any(row => row.Source == "ANOMENJ.DLG" &&
                    row.Kind == "寫入" && row.Value == 1), "Anomen's two verdicts need distinct flags");
            var tiris = index.DialogueState("TRSKIN02.DLG", 32).Single();
            Need(tiris.ActorText == 44751 && Writes(tiris, "TANNERPLOT2", 6) &&
                index.DialogueParents("TRSKIN02.DLG", 32).Any(route => route.State == 28 && route.ReplyText == 44744),
                "Tiris's decision to help her himself follows news that she cannot be cured");
            Need(index.DialogueState("SAREV25A.DLG", 30).Any(route => Writes(route, "SAREVOKALIVE", 1) &&
                    Writes(route, "IMOENGIVESOUL", 2)) &&
                index.DialogueState("SAREV25A.DLG", 33).Any(route => Writes(route, "SAREVOKALIVE", 1) &&
                    !Writes(route, "IMOENGIVESOUL", 2)), "The resurrection alternatives must share only Sarevok's value");
        }

        static void CheckBedlen(QuestFlow[] flows)
        {
            var steps = Route(flows, "RESCUEDSVIRFCHILD");
            var saved = Step(steps, "RESCUEDSVIRFCHILD", 1, "UDTRAP06.DLG");
            var endings = steps.Where(step => step.Key == "RESCUEDSVIRFCHILD" && step.Value == 2).ToArray();
            Need(endings.Length == 2 && endings.All(step => step.Source == "UDSVIR05.DLG"),
                "Bedlen's same-value endings were lost or merged");
            var reward = endings.Single(step => step.Kind == "獎勵");
            var deathNews = endings.Single(step => step.Kind == "結果");
            Need(reward.Title != deathNews.Title && reward.Note.Contains("謝禮") &&
                reward.Note.Contains("10000") && reward.Note.Contains("BRAC14") &&
                deathNews.Note.Contains("死訊") && !deathNews.Note.Contains("BRAC14"),
                "A death report and a gift must explain different outcomes");
            Need(reward.Parent == deathNews.Parent && steps[reward.Parent - 1] == saved,
                "Show both outcomes as alternatives from the rescue conversation");
            Step(steps, "PLAYERRESCUEDASDROW", 1, "UDTRAP06.DLG");
        }

        static void CheckDrizzt(QuestFlow[] flows)
        {
            var steps = Route(flows, "DRIZZTENCOUNTER");
            var note = steps.Single(s=>s.Key=="DRIZZTENCOUNTER").Note;
            Need(new[]{"C6DRIZZ1.DLG","57","58","Drizzt Do'Urden","精靈","低於 12","敵對","復仇"}.All(note.Contains),
                "Missing separate namesake encounter evidence");
            var equipped = Step(steps, "BG1DRIZZTITEM", 1, "C6DRIZZ1.DLG");
            var noImport = Step(steps, "BG1DRIZZTITEM", 0, "C6DRIZZ1.DLG");
            Need(equipped.Parent == noImport.Parent && equipped.Title != noImport.Title,
                "Both import routes must be visible after meeting Drizzt");
            Step(steps, "DRIZZTFIGHTBODHI", 1, "C6DRIZZ1.DLG");
            Step(steps, "ATTACKEDDRIZZT", 1, "C6BRUEN2.BCS");
        }

        static void CheckOtherBranches(QuestFlow[] flows)
        {
            var eggs = Route(flows, "EGGSREPLACED");
            Step(eggs, "MATRONHASFAKEEGGS", 1, "UDARDUL.DLG");
            Step(eggs, "PHAEREHASFAKEEGGS", 1, "UDPHAE01.DLG");
            Step(eggs, "EGGSDIE", 1, "UDDEMON.DLG");

            var trial = Route(flows, "ANOMENGOESTRIAL");
            var knight = Step(trial, "ANOMENISKNIGHT", 1, "HPRELATE.DLG");
            var failure = Step(trial, "ANOMENISNOTKNIGHT", 1, "ANOMENJ.DLG");
            Need(knight.Parent == failure.Parent, "Anomen's verdicts must be separate alternatives");

            var malla = Route(flows, "MARLOWEJOB");
            Step(malla, "LICHJOB", 2, "MARLOWE.DLG");
            Step(malla, "LICHJOB", 3, "MARLOWE.DLG");
            Step(malla, "MALLADEAD", 1, "AR5507.BCS");

            var tiris = Route(flows, "TIRISJOB");
            var cannotHelp = Step(tiris, "TANNERPLOT2", 4, "TRSKIN01.DLG");
            var helpHimself = Step(tiris, "TANNERPLOT2", 6, "TRSKIN02.DLG");
            Need(tiris[helpHimself.Parent - 1] == cannotHelp,
                "Raissa's failed rescue must lead to Tiris's decision to help her himself");

            var sarevok = Route(flows, "SAREVOKTOLDPROPOSAL");
            var resurrection = sarevok.Where(step => step.Key == "SAREVOKALIVE" && step.Value == 1).ToArray();
            Need(resurrection.Length == 2 && resurrection.Any(step => step.Note.Contains("Cut206b")) &&
                resurrection.Any(step => step.Note.Contains("Cut206a")),
                "Show both resurrection choices even though Sarevok's saved value is the same");
        }

        static bool Writes(DialogueRoute route, string key, int value)
        {
            return route.Actions.Any(action => Same(action.Name, key) &&
                action.Instruction.Kind == "寫入" && action.Instruction.Value == value);
        }

        static bool Reads(WorldReferences index, string source, int state, string key, int value)
        {
            return index.DialogueState(source, state).Any(route => route.StateConditions.Any(condition =>
                Same(condition.Name, key) && condition.Instruction.Evaluate(value) == true &&
                condition.Instruction.Evaluate(1 - value) == false));
        }

        static bool Same(string actual, string expected)
        {
            return String.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);
        }

        static QuestStep[] Route(QuestFlow[] flows, string key)
        {
            return flows.Single(flow => flow.Steps.Any(step => step.Key == key)).Steps;
        }

        static QuestStep Step(QuestStep[] steps, string key, int value, string source)
        {
            return steps.Single(step => step.Key == key && step.Value == value && step.Source == source);
        }

        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidDataException(message);
        }
    }
}
