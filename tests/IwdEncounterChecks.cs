using System;
using System.IO;
using System.Linq;

namespace ThreeRealms
{
    internal static class IwdEncounterChecks
    {
        const string Game = "IWDEE";
        static readonly UiLanguage English = new UiLanguage("en");
        static WorldReferences index;
        static ResourceCatalog catalog;

        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidDataException(message);
        }

        static void Bilingual(string text, string zh, string en)
        {
            Need(text.Contains(zh) && English.Text(text).IndexOf(en, StringComparison.OrdinalIgnoreCase) >= 0,
                "Missing bilingual detail: " + zh + " / " + en);
        }

        static QuestFlow Flow(QuestBook book, string key)
        {
            var route = QuestFlow.For(Game).SingleOrDefault(f => f.Book == book && f.Steps.Any(s => s.Key == key));
            Need(route != null, "Missing " + book + " side route: " + key);
            foreach (var step in route.Steps)
            {
                var guide = StoryCatalog.Story(Game).SingleOrDefault(r => r.Key == step.Key);
                Need(guide != null && guide.GuideOnly && StoryCatalog.MissingSources(guide, index).Length == 0,
                    "Missing read-only rule or installed source: " + step.Key);
                Need(index.Details(step.Key).Any(d => d.Source == step.Source &&
                    (d.Kind == "寫入" && d.Value == step.Value || d.Evaluate(step.Value) == true)),
                    "Missing installed step evidence: " + step.Key + " / " + step.Source);
                if (step.Reply >= 0)
                    Need(BranchEvidence.Locate(index, step.Key, step.Source, step.Value).Any(place =>
                        place.Exact && place.Route != null && place.Route.Transition == step.Reply),
                        "Guide cannot open the selected reply: " + step.Source + " / " + step.Reply);
                Need(step.Parent >= 0 && step.Parent <= Array.IndexOf(route.Steps, step), "Invalid graph parent");
            }
            return route;
        }

        static NpcRelation Pair(string a, string b, string key)
        {
            var edge = NpcRelation.For(Game).SingleOrDefault(link => link.Other(a) == b && link.Keys.Contains(key));
            Need(edge != null && edge.Other(b) == a, "Missing bidirectional relationship: " + a + " / " + b);
            var people = NpcPortrait.For(Game);
            var actors = NpcHistory.PeopleByEvent(IwdStory.Npcs().ToArray(), people);
            Need(people.Any(p => p.Script == a) && people.Any(p => p.Script == b) &&
                actors[key].Contains(a) && actors[key].Contains(b), "Missing reverse event lookup: " + key);
            return edge;
        }

        static DialogueRoute Reply(string source, int state, int reply)
        {
            return index.DialogueState(source, state).Single(item => item.Transition == reply);
        }

        static void Pelts()
        {
            const string key = "CDPelts";
            var referral = Reply("DMIREK.DLG", 6, 10);
            Need(referral.Actions.Any(a => a.Name == key && a.Instruction.Value == 1), "Mirek's referral writer");
            Need(catalog.GetText(Reply("DORRICK.DLG", 32, 117).ActorText).Contains("five pelts and 3500 gold") &&
                catalog.GetText(Reply("DORRICK.DLG", 35, 122).ActorText).Contains("10 pelts") &&
                catalog.GetText(Reply("DORRICK.DLG", 37, 126).ActorText).Contains("Conlan"), "Orrick's two commissions");
            var route = Flow(QuestBook.Main, key);
            Need(Reply("DMIREK.DLG",3,5).NextState==9 && Reply("DMIREK.DLG",3,5).ReplyTest.Contains("MirekQI") &&
                !Reply("DMIREK.DLG",9,14).Actions.Any(a=>a.Name==key),"returning the heirloom can skip the referral");
            Bilingual(route.Steps[0].Note,"跳過引薦","skip the referral");
            Need(route.Steps.Count(s => s.Parent == 1 && s.Source == "DORRICK.DLG") == 2,
                "The two commissions must be sibling steps");
            var wolf = route.Steps.Single(s => s.Note.Contains("3,500"));
            var yeti = route.Steps.Single(s => s.Note.Contains("2,500"));
            Bilingual(wolf.Note, "一天", "one day");
            Bilingual(yeti.Note, "三天", "three days");
            Need(Pair("ORRICK", "CONLAN", key).EnglishNote.Contains("armor"), "Missing armor collaboration");
        }

        static void Weenog()
        {
            const string key = "Know_Orrick";
            Need(catalog.GetText(Reply("DORRICK.DLG", 1, 7).ActorText).Contains("my servant, Weenog"), "Orrick identifies Weenog");
            var route = Flow(QuestBook.Main, key);
            Need(route.Steps.Any(s => s.Source == "DGUS.DLG" && s.Parent == 0) &&
                route.Steps.Any(s => s.Source == "DWEENOG.DLG" && s.Parent == 0), "Both directions to Orrick are available");
            Bilingual(route.Steps.Single(s => s.Key == "Orrick_Help").Note, "騷動", "disturbances");
            Pair("KUWEENOG", "ORRICK", key);
        }

        static void Edion()
        {
            const string key = "Know_Edion";
            Need(Reply("DSKALD.DLG", 0, 2).ReplyConditions.Any(c => c.Name == key && c.Instruction.Value == 1),
                "Skaldar only asks about Edion when the flag is present");
            Need(catalog.GetText(Reply("DSKALD.DLG", 3, 10).ActorText).Contains("powerful wizard"), "Skaldar identifies Edion");
            var route = Flow(QuestBook.Expansion, key);
            Bilingual(route.Steps.Single(s => s.Source == "DSKALD.DLG").Note, "首次", "first conversation");
            Bilingual(route.Steps.Single(s => s.Key == "Know_Edion_Wizard").Note, "病情", "illness");
            Pair("SHAMGHO", "EDION", key);
        }

        static void Trappers()
        {
            const string key = "Know_Emmerich";
            Need(Reply("DDIGBY.DLG", 1, 3).Actions.Any(a => a.Name == key && a.Instruction.Value == 1) &&
                Reply("DEMMRCH.DLG", 0, 1).Actions.Any(a => a.Name == key && a.Instruction.Value == 1),
                "The trapper and the ranger can both set the clue");
            var route = Flow(QuestBook.Expansion, key);
            Bilingual(route.Steps.Single(s => s.Source == "DDIGBY.DLG").Note, "陷阱", "traps");
            Bilingual(route.Steps.Single(s => s.Source == "DEMMRCH.DLG").Note, "狼人詛咒", "werewolf curse");
            Pair("DIGBY", "EMMERICH", key);
        }

        static void Wits()
        {
            const string key = "AR9701_visited";
            var wind = Reply("DCHALW.DLG", 2, 5);
            Need(catalog.GetText(wind.ReplyText) == "Wind." && wind.NextState == 8 &&
                catalog.GetText(Reply("DCHALW.DLG", 8, 13).ActorText).Contains("answered correctly") &&
                Reply("DCHALW.DLG", 8, 13).Actions.Length == 0, "The correct answer awards the tale without a global writer");
            Need(Reply("DCHALW.DLG", 2, 2).Actions.Any(a => a.Name == "Answer_Fire" && a.Instruction.Value == 1),
                "A wrong answer writes its own flag");
            var route = Flow(QuestBook.Trials, key);
            var arrival = route.Steps.Single(s => s.Key == key);
            Bilingual(arrival.Note, "風", "Wind");
            Bilingual(arrival.Note, "東北塔拉桿", "northeast tower lever");
            Bilingual(route.Steps.Single(s => s.Key == "Answer_Fire").Note, "蓋爾", "Giles");
        }

        static void Spectral()
        {
            const string key = "AR9711_visited";
            Need(catalog.GetText(Reply("DCRIECK.DLG", 3, 9).ActorText).Contains("Adran, Shelhai"),
                "Criek addresses both southeast tower companions");
            foreach (string id in new[] { "ADRAN", "SHELHAI" })
                Need(index.Details("SPRITE_IS_DEAD" + id).Any(d => d.Source == "AR9711.BCS" &&
                    d.Evaluate(0) == false && d.Evaluate(1) == true), "Each spectral return has its own check: " + id);
            var route = Flow(QuestBook.Trials, key);
            Bilingual(route.Steps.Single(s => s.Key == key).Note, "各自", "separately");
            Pair("ADRAN", "SHELHAI", key);
        }

        static int Main(string[] args)
        {
            if (args.Length != 1) { Console.Error.WriteLine("Pass the installed IWDEE directory."); return 2; }
            index = WorldReferences.Load(args[0], "en_US");
            catalog = ResourceCatalog.Open(args[0], "en_US");
            if (!index.Readable || index.Incomplete) { Console.Error.WriteLine(index.ReadFailures); return 2; }
            int failed = 0;
            foreach (Action check in new Action[] { Pelts, Weenog, Edion, Trappers, Wits, Spectral })
            {
                try { check(); Console.WriteLine("PASS " + check.Method.Name); }
                catch (InvalidDataException ex) { failed++; Console.Error.WriteLine("FAIL " + check.Method.Name + " | " + ex.Message); }
            }
            return failed == 0 ? 0 : 1;
        }
    }
}
