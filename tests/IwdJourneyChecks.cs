using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace ThreeRealms
{
    internal static class IwdJourneyChecks
    {
        const string Game = "IWDEE";
        static readonly UiLanguage English = new UiLanguage("en");
        static WorldReferences references;
        static ResourceCatalog resources;
        static int failures;

        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidDataException(message);
        }

        static QuestFlow Guide(QuestBook book, string key)
        {
            var flows = QuestFlow.For(Game).Where(flow => flow.Steps.Any(step => step.Key == key)).ToArray();
            Need(flows.Length == 1 && flows[0].Book == book, "Missing guide in " + book + ": " + key);
            var rule = StoryCatalog.Story(Game).Single(item => item.Key == key);
            Need(rule.GuideOnly && StoryCatalog.MissingSources(rule, references).Length == 0,
                "Guide must be read-only with installed sources: " + key);
            return flows[0];
        }

        static QuestStep Written(QuestFlow flow, string key, int value, string source, string zh, string en)
        {
            var step = flow.Steps.SingleOrDefault(node => node.Key == key && node.Value == value &&
                node.Source == source && node.Note.Contains(zh));
            Need(step != null && Regex.IsMatch(step.Note, @"[\u3400-\u9fff]") &&
                English.Text(step.Note).IndexOf(en, StringComparison.OrdinalIgnoreCase) >= 0,
                "Missing bilingual action " + key + "=" + value + " at " + source + " (" + en + ")");
            Need(references.Details(key).Any(detail => detail.Source == source &&
                detail.Value == value && detail.Kind == "寫入"), "Installed resource does not write " + key + "=" + value);
            return step;
        }

        static DialogueRoute Reply(string source, int state, int transition)
        {
            var replies = references.DialogueState(source, state).Where(reply => reply.Transition == transition).ToArray();
            Need(replies.Length == 1, "Missing installed reply " + source + " S" + state + "/R" + transition);
            return replies[0];
        }

        static void Sets(DialogueRoute reply, string key, int value)
        {
            Need(reply.Actions.Any(action => String.Equals(action.Name, key, StringComparison.OrdinalIgnoreCase) &&
                action.Instruction.Kind == "寫入" && action.Instruction.Value == value),
                reply.Source + " does not write " + key + "=" + value + " at S" + reply.State + "/R" + reply.Transition);
        }

        static void Pair(string first, string second, string key)
        {
            var relation = NpcRelation.For(Game).SingleOrDefault(link => link.Other(first) == second);
            Need(relation != null && relation.Other(second) == first && relation.Keys.Contains(key),
                "Missing two-way relationship between " + first + " and " + second + " for " + key);
            var people = NpcPortrait.For(Game);
            var byEvent = NpcHistory.PeopleByEvent(IwdStory.Npcs().ToArray(), people);
            Need(people.Any(person => person.Script == first) && people.Any(person => person.Script == second) &&
                byEvent[key].Contains(first) && byEvent[key].Contains(second), "Relationship cannot find both portraits");
        }

        static void Damien()
        {
            const string key = "DAMIEN_QUEST", source = "DDAMIEN.DLG";
            var flow = Guide(QuestBook.Main, key);
            var keep = Written(flow, key, 1, source, "留下", "keep");
            var give = Written(flow, key, 2, source, "還", "return");
            Need(keep.Parent == give.Parent && keep.Parent > 0, "Returning and keeping the fish are alternative branches");
            Sets(Reply(source, 8, 20), key, 1);
            Sets(Reply(source, 5, 13), key, 2);
            Need(Reply(source, 6, 14).ReplyTest.Contains("PartyHasItem") &&
                Reply(source, 6, 14).ActionText.Contains("TakePartyItem"), "The return must check then take the fish");
            Need(resources.GetText(Reply("DGASPAR.DLG", 12, 31).ActorText).Contains("My son, Damien"),
                "Gaspar should recognize his son and react to keeping the fish");
        }

        static void Jed()
        {
            const string key = "Drunk_Quest", source = "DOLDJED.DLG";
            var flow = Guide(QuestBook.Main, key);
            Written(flow, key, 1, source, "波馬", "Pomab");
            Written(flow, key, 2, source, "改口", "change your mind");
            var wine = Written(flow, key, 3, source, "交酒", "hand over the wine");
            var advice = Written(flow, key, 3, source, "智力至少 16、魅力至少 15",
                "at least 16 Intelligence and 15 Charisma");
            Need(wine.Parent > 0 && advice.Parent > 0 && wine.Parent != advice.Parent,
                "Advice must not require agreeing to fetch the wine");
            var drink = Reply(source, 7, 26);
            var noDrink = Reply(source, 11, 37);
            Sets(drink, key, 3);
            Sets(noDrink, key, 3);
            var counsel = Reply(source, 2, 11);
            Need((drink.ActionText ?? "").Contains("TakePartyItem") && noDrink.ActionText != null &&
                !noDrink.ActionText.Contains("TakePartyItem") && counsel.HasReplyTrigger && counsel.NextState == 11,
                "The two completions share a value but differ in wine and advice checks");
        }

        static void Purvis()
        {
            const string clue = "Know_Purvis", murder = "THURLOW_MURDER";
            var flow = Guide(QuestBook.Expansion, clue);
            Need(Guide(QuestBook.Expansion, murder) == flow, "Follow the gravedigger clue into the Thurlow case");
            Written(flow, clue, 1, "DHAILEE.DLG", "松果", "briarcones");
            Written(flow, murder, 1, "LWPRVFND.BCS", "瑟羅", "Thurlow");
            Written(flow, murder, 2, "LWPRVESC.BCS", "逃走", "escape");
            var ambush = Written(flow, murder, 3, "LWPURV6.BCS", "瑟羅家下層", "downstairs at the Thurlow home");
            Need(ambush.Note.Contains("勝負") && English.Text(ambush.Note).Contains("victory") &&
                references.Details(murder).Any(detail => detail.Source == "AR9106.BCS" &&
                    detail.Kind == "判斷" && detail.Value == 2),
                "AR9106 checks whether the upstairs escape happened before setting up the ambush");
            Sets(Reply("DHAILEE.DLG", 39, 82), clue, 1);
            var known = Reply("DPURVIS.DLG", 10, 19);
            var unknown = Reply("DPURVIS.DLG", 10, 20);
            Need(known.NextState == unknown.NextState && known.ReplyConditions.Any(condition =>
                String.Equals(condition.Name, clue, StringComparison.OrdinalIgnoreCase) &&
                condition.Instruction.Value == 1), "Hailee opens a recognition reply, without requiring it for the confrontation");
            Need(references.Details(murder).Any(detail => detail.Source == "LWPURV6.BCS" &&
                detail.Kind == "寫入" && detail.Value == 0), "The encounter can reset to zero");
        }

        static void Murdaugh()
        {
            var flow = Guide(QuestBook.Expansion, "Know_Quinn");
            Need(Guide(QuestBook.Expansion, "Know_Kieran") == flow, "Keep both Lonelywood referrals in the same guide");
            Written(flow, "Know_Quinn", 1, "DMURDAUG.DLG", "金色會所", "Golden Lodge");
            Written(flow, "Know_Kieran", 1, "DMURDAUG.DLG", "自我介紹", "introduce");
            var priest = Reply("DMURDAUG.DLG", 23, 79);
            Sets(priest, "Know_Quinn", 1);
            Need(resources.GetText(references.DialogueState("DMURDAUG.DLG", priest.NextState)[0].ActorText)
                .Contains("Quinn Silverfinger"), "The priest reply should identify Quinn");
            Sets(Reply("DKIERAN2.DLG", 0, 0), "Know_Kieran", 1);
        }

        static void Courtyard()
        {
            var flow = Guide(QuestBook.Trials, "AR9700_HANGING_MAN");
            var scene = Written(flow, "AR9700_HANGING_MAN", 1, "CYHANGT.BCS", "重設", "reset");
            Need(scene.Parent > 0 && flow.Steps[scene.Parent - 1].Key == "AR9700_visited",
                "Arrival and the optional courtyard scene need separate records");
            Need(references.Details("AR9700_HANGING_MAN").Any(detail => detail.Source == "AR9709.BCS" &&
                detail.Kind == "寫入" && detail.Value == 0), "The courtyard scene flag can reset");
        }

        static void Sarcophagi()
        {
            var flow = Guide(QuestBook.Trials, "SPAWN_ERRIS");
            foreach (var entry in new[] {
                new[] { "SPAWN_ERRIS", "CPERRIST.BCS", "西北", "northwest" },
                new[] { "SPAWN_GEDDIAN", "CPGEDDIT.BCS", "東北", "northeast" },
                new[] { "SPAWN_GILES", "CPGILEST.BCS", "西南", "southwest" },
                new[] { "SPAWN_ZIERKKI", "CPZIERKT.BCS", "東南", "southeast" } })
            {
                Need(Guide(QuestBook.Trials, entry[0]) == flow, "The four matching coffins need a common guide");
                var step = Written(flow, entry[0], 1, entry[1], entry[2], entry[3]);
                Need(step.Note.Contains("放入") && English.Text(step.Note).Contains("Place"),
                    "Each tale must be placed in its matching sarcophagus");
                Need(step.Parent == 0 && references.Details(entry[0]).Any(detail =>
                    detail.Source == "AR9714.BCS" && detail.Kind == "判斷" && detail.Value == 1),
                    "The four trigger checks are independent");
            }
        }

        static void MainRelations()
        {
            Pair("DAMIEN", "GASPAR", "DAMIEN_QUEST");
            Pair("EHOLDJED", "POMAB", "Drunk_Quest");
        }

        static void WinterRelations()
        {
            Pair("HAILEE", "PURVIS", "Know_Purvis");
            Pair("PURVIS", "BALDEMAR", "THURLOW_MURDER");
            Pair("MURDAUGH", "KIERAN", "Know_Kieran");
            Pair("MURDAUGH", "QUINN", "Know_Quinn");
        }

        static void TrialsRelations()
        {
            Pair("CRIEK", "ADRAN", "SPAWN_DJINNI");
            Pair("CRIEK", "SHELHAI", "AR9708_visited");
            var line = Reply("DCRIECK.DLG", 3, 9);
            Need(resources.GetText(line.ActorText).Contains("Adran, Shelhai, kill them"),
                "The tower dialogue must identify both associates directly");
        }

        static void Run(string name, Action test)
        {
            try { test(); Console.WriteLine("PASS " + name); }
            catch (InvalidDataException ex)
            {
                failures++;
                Console.Error.WriteLine("FAIL " + name + " | " + ex.Message);
            }
        }

        static int Main(string[] args)
        {
            if (args.Length != 1) { Console.Error.WriteLine("Pass the installed IWDEE directory."); return 2; }
            references = WorldReferences.Load(args[0], "en_US");
            if (!references.Readable || references.Incomplete)
            {
                Console.Error.WriteLine(references.ReadFailures);
                return 2;
            }
            resources = ResourceCatalog.Open(args[0], "en_US");
            Run("Icewind Dale: Damien's fish", Damien);
            Run("Icewind Dale: Old Jed's wine and advice", Jed);
            Run("Heart of Winter: Purvis and the Thurlows", Purvis);
            Run("Heart of Winter: Murdaugh's referrals", Murdaugh);
            Run("Trials of the Luremaster: courtyard scene", Courtyard);
            Run("Trials of the Luremaster: individual sarcophagi", Sarcophagi);
            Run("Icewind Dale: two-way relations", MainRelations);
            Run("Heart of Winter: two-way relations", WinterRelations);
            Run("Trials of the Luremaster: two-way relations", TrialsRelations);
            return failures == 0 ? 0 : 1;
        }
    }
}
