using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace ThreeRealms
{
    internal static class IwdExpansionSideChecks
    {
        const string Game = "IWDEE";
        static readonly UiLanguage English = new UiLanguage("en");
        static WorldReferences index;
        static int failed;

        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidDataException(message);
        }

        static QuestFlow Find(QuestBook book, string key)
        {
            var matches = QuestFlow.For(Game)
                .Where(flow => flow.Steps.Any(step => step.Key == key)).ToArray();
            Need(matches.Length == 1 && matches[0].Book == book, "Missing or mixed expansion guide for " + key);
            var rule = StoryCatalog.Story(Game).Single(item => item.Key == key);
            string category = book == QuestBook.Trials ? IwdStory.Trials : IwdStory.Winter;
            Need(rule.GuideOnly && rule.Category == category &&
                StoryCatalog.MissingSources(rule, index).Length == 0, "Missing read-only evidence for " + key);
            return matches[0];
        }

        static void Write(QuestFlow flow, string key, int value, string source, string zh, string en)
        {
            var step = flow.Steps.FirstOrDefault(item => item.Key == key && item.Value == value &&
                item.Source == source && item.Note.Contains(zh));
            Need(step != null && English.Text(step.Note).IndexOf(en, StringComparison.OrdinalIgnoreCase) >= 0,
                "Missing bilingual action for " + key + "=" + value + " at " + source);
            Need(index.Details(key).Any(item => item.Source == source && item.Value == value && item.Kind == "寫入"),
                "Installed source does not write " + key + "=" + value + " at " + source);
        }

        static void Linked(string key, params string[] scripts)
        {
            var people = NpcPortrait.For(Game);
            foreach (string script in scripts)
                Need(people.Any(person => person.Script == script && person.Keys.Contains(key)),
                    script + " cannot look up " + key);
        }

        static void Hailee()
        {
            const string key = "HAILEE_JOKE";
            var flow = Find(QuestBook.Expansion, key);
            Write(flow, key, 1, "DHAILEE.DLG", "井", "well");
            Write(flow, key, 2, "DTYBALD.DLG", "泰柏", "Tybald");
            Write(flow, key, 3, "DAMBERE.DLG", "安貝里", "Ambere");
            Write(flow, key, 4, "DHAILEE.DLG", "識破", "prank");
            var father = flow.Steps.Single(step => step.Key == key && step.Value == 2);
            var mother = flow.Steps.Single(step => step.Key == key && step.Value == 3);
            Need(father.Parent > 0 && father.Parent == mother.Parent &&
                flow.Steps[father.Parent - 1].Value == 1, "The parents are alternative witnesses");
            Linked(key, "HAILEE", "AMBERE", "TYBALD");
        }

        static void HaileeAlignment()
        {
            const string key = "HAILEE_JOKE", source = "DHAILEE.DLG";
            var entrance = index.DialogueParents(source, 5);
            Need(entrance.Length == 1 && entrance[0].State == 1 && entrance[0].Transition == 5 &&
                entrance[0].HasReplyTrigger,
                "S5/R12 is reached only through the gated S1/R5");
            Need(index.DialogueState(source, 4).Any(route => route.Transition == 9 && route.NextState == 6 &&
                !route.HasReplyTrigger) &&
                index.DialogueState(source, 6).Any(route => route.Transition == 13 &&
                    route.HasReplyTrigger && route.Actions.Any(action =>
                        action.Name.Equals(key, StringComparison.OrdinalIgnoreCase) && action.Instruction.Value == 4)) &&
                index.DialogueState(source, 6).Any(route => route.Transition == 14 && route.NextState == 2 &&
                    !route.HasReplyTrigger),
                "Asking about the silence is open to all; the direct finish has its own trigger");
            var witnesses = index.DialogueState(source, 8);
            Need(witnesses.Any(route => route.Transition == 19 && route.PlainReply &&
                route.ReplyConditions.Length == 1 && route.ReplyConditions[0].Instruction.Value == 2) &&
                witnesses.Any(route => route.Transition == 20 && route.PlainReply &&
                    route.ReplyConditions.Length == 1 && route.ReplyConditions[0].Instruction.Value == 3),
                "A parent's answer is the condition for each return reply");

            var flow = Find(QuestBook.Expansion, key);
            var start = flow.Steps.Single(step => step.Key == key && step.Value == 1);
            var direct = flow.Steps.Single(step => step.Key == key && step.Value == 4 &&
                step.Parent == Array.IndexOf(flow.Steps, start) + 1);
            var rule = StoryCatalog.Story(Game).Single(item => item.Key == key);
            foreach (string text in new[] { rule.Description, flow.Summary, start.Note, direct.Note })
                Need(text.Contains("邪惡陣營") && English.Text(text).Contains("evil") &&
                    (text.Contains("父母") || text.Contains("泰柏")) &&
                    (English.Text(text).Contains("parent") || English.Text(text).Contains("Tybald")),
                    "The bilingual guide must state the evil speaker requirement and the route through either parent");
        }

        static void Tiernon()
        {
            const string shield = "TIERNON_MAKES_SHIELD", sword = "TIERNON_MAKES_SWORD";
            var flow = Find(QuestBook.Expansion, shield);
            Need(Find(QuestBook.Expansion, sword) == flow, "The two repairs belong in the same guide");
            Write(flow, shield, 2, "SCTIESHL.BCS", "凹陷", "dented");
            Write(flow, shield, 1, "DTIERNON.DLG", "盾", "shield");
            Write(flow, sword, 2, "SCTIESWD.BCS", "艾霍能", "Aihonen");
            Write(flow, sword, 1, "DTIERNON.DLG", "劍", "blade");
            Need(flow.Steps.Single(step => step.Key == sword && step.Value == 2).Parent == 0,
                "Sword repair must also allow a separate starting point");
            Linked(shield, "TIERNON");
            Linked(sword, "TIERNON");
        }

        static void Hobart()
        {
            const string key = "Hobart_Keep";
            var flow = Find(QuestBook.Trials, key);
            Write(flow, key, 1, "DHOBART.DLG", "戒指", "ring");
            var step = flow.Steps.Single(item => item.Key == key);
            Need(step.Parent > 0 && flow.Steps[step.Parent - 1].Key == "MASTER_QUEST" &&
                flow.Steps[step.Parent - 1].Value == 3, "Hobart's later account follows the keep opening");
            Need(index.DialogueState("DHOBART.DLG", 26).Any(route => route.Transition == 69 && route.NextState == 27 &&
                route.StateConditions.Any(condition => String.Equals(condition.Name, "MASTER_QUEST", StringComparison.OrdinalIgnoreCase) &&
                    condition.Instruction.Evaluate(2) == false && condition.Instruction.Evaluate(3) == true)),
                "Missing post-opening dialogue condition");
            Linked(key, "HOBART");
        }

        static void Courage()
        {
            const string key = "CHALLENGE_COURAGE";
            var flow = Find(QuestBook.Trials, key);
            Write(flow, "AR9705_visited", 1, "AR9705.BCS", "六個", "six chests");
            Write(flow, key, 2, "AR9705.BCS", "事蹟", "Tale of Sir Geddian");
            Need(index.Details(key).Any(item => item.Source == "NELURMST.BCS" &&
                item.Evaluate(1) == false && item.Evaluate(2) == true), "The local encounter must read the completed challenge");
            Linked(key, "GEDDIAN");
        }

        static void ExistingCourageGuide()
        {
            var original = QuestFlow.For(Game).SelectMany(flow => flow.Steps).Single(step =>
                step.Key == "AR9706_HIDDEN_DOOR_STATE" && step.Title == "東北塔的勇氣試煉");
            Need(original.Note.Contains("六個") && English.Text(original.Note).Contains("six chests") &&
                !original.Note.Contains("左上") && !Regex.IsMatch(English.Text(original.Note), @"upper.left", RegexOptions.IgnoreCase),
                "The four-tower guide still sends players to an invariant upper-left chest");
        }

        static void Run(string name, Action test)
        {
            try { test(); Console.WriteLine("PASS " + name); }
            catch (InvalidDataException ex) { failed++; Console.Error.WriteLine("FAIL " + name + " | " + ex.Message); }
        }

        static int Main(string[] args)
        {
            if (args.Length != 1) { Console.Error.WriteLine("Pass the installed IWDEE directory."); return 2; }
            index = WorldReferences.Load(args[0], "en_US");
            if (!index.Readable || index.Incomplete) { Console.Error.WriteLine(index.ReadFailures); return 2; }
            Run("Heart of Winter: Hailee's prank", Hailee);
            Run("Heart of Winter: Hailee's evil speaker and parent routes", HaileeAlignment);
            Run("Heart of Winter: Tiernon's repairs", Tiernon);
            Run("Trials of the Luremaster: Hobart's account", Hobart);
            Run("Trials of the Luremaster: test of courage", Courage);
            Run("Trials of the Luremaster: chest placement in the existing guide", ExistingCourageGuide);
            return failed == 0 ? 0 : 1;
        }
    }
}
