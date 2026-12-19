using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace ThreeRealms
{
    internal static class SwordCoastStoryChecks
    {
        private const string ExpectedKeys =
            "NASHKELLADVENTURES REVEALBANDITS ENTEREDBANDITCAMP TAZOKSAYS ENTEREDBALDURSGATE " +
            "ENTEREDBEREGOST LOTHANDERMOVE DORNPLOT DORNPARTY DORNCDEV " +
            "NEERAPARTY NEERA_PLOT NEERA_ROMANCE RASAAD_PLOT RASAAD_ROMANCE " +
            "ALDETHMOVE HELPALDETH HELPBRANDILAR ELDOTHMOVE FINDELDOTH " +
            "RESCUEDSKIE EMERSONPERMISSION GUARDMINEPERMISSION TALKEDTOMAYOR TALKEDTOALATOS " +
            "ATTACKEDTHIEVES SAREVOKBEHAVIOR DUKETHANKS DOPPLEGANGER NOBLEDOPPLE " +
            "DORN_AMBUSH TALKEDTOMULAHEY MINSC_WITH_DYNAHEIR BD_ACCEPTED_EDWIN_QUEST ARRESTED " +
            "CRIMINAL TETH TALKEDTOGORION ENDOFBG1 SPOKENTOSCAR " +
            "METSCAR BD_SCAR_PAPERWORK SPOKETOKHALID SPOKETOXZAR TALKTOBRANDILAR " +
            "TALKEDTOSCAR BROUGHTELTAN ELTANMOVE TAMOKOMOVE NEERA_START " +
            "ADOY_MET_PARTY EKANDO_DEAD BURY_RILSA DORNTARIS KRYLLDEAD " +
            "KRYLL_CONV FINDBANDITS FOUGHTTAZOK BEATTAZOK BD_KIVANS_REVENGE " +
            "JOINEDBANDITS BD_TRANZIG_DEAD BD_TRANZIG_LET_GO HASTRANZIGSCROLL ESTATEATTACKED " +
            "SILVERSHIELDESTATE SKIEGONE HELPLOTHANDER DIVINERASKED MAREKMOVE " +
            "PARTYCURED HELPALATOS TALKEDTONARLEN NARLENMOVE RESARATTACK " +
            "ATTACKED_SORREM GAMAZ_DEFEATED RASSAD_GAMAZ TALKEDTOALDETH STARTALDETHCUTSCENE " +
            "BRANDILARDENIED LIEDBRANDILAR FLAMALENEMY EDWINFIGHT EDWINFIGHT2 " +
            "HANDLE_IT_YOURSELVES EDWINABANDONED BEENINPARTYTOGETHER KIVANFIGHT TIAXFIGHT " +
            "YESLICKFIGHT MINEFLOOD YESLIKENOTDORN GOBLINS_KILLED HUSAMMOVE " +
            "KILLASSASINS IRONTHRONEMURDER KILLEDDRUIDS BD_BRIEL_CORAN VISITNASHKELL " +
            "SORREM_SEVEN_SUNS APPLICANTS_CHARGE APPLICANTS_ESCAPE DELTHYRMOVE RESCUEDELTAN " +
            "SENIYADXP DEFUSEDDRUIDS";

        private static int Main(string[] args)
        {
            if (args.Length != 1)
            {
                Console.Error.WriteLine("Usage: SwordCoastStoryChecks <BGEE installation>");
                return 1;
            }
            try
            {
                Type catalog = typeof(SwordCoastStoryChecks).Assembly.GetType("ThreeRealms.SwordCoastStory");
                Need(catalog != null, "WV-114: Missing Sword Coast story flows.");
                var field = catalog.GetField("All", BindingFlags.NonPublic | BindingFlags.Static);
                Need(field != null, "WV-114: Missing Sword Coast flow entries.");
                var flows = (QuestFlow[])field.GetValue(null);
                VerifyFlows(flows, WorldReferences.Load(args[0], "zh_CN"));
                VerifyBranches(flows);
                Console.WriteLine("WV-114 PASS: {0} main game flows, {1} steps, {2} assigned keys.",
                    flows.Length, flows.Sum(flow => flow.Steps.Length), ExpectedKeys.Split(' ').Length);
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error.Message);
                return 1;
            }
        }

        private static void VerifyFlows(QuestFlow[] flows, WorldReferences index)
        {
            Need(index.Readable && !index.Incomplete, index.Warning);
            var expected = new HashSet<string>(ExpectedKeys.Split(' '), StringComparer.Ordinal);
            var rules = StoryCatalog.Story("BGEE").ToDictionary(rule => rule.Key);
            var titles = new HashSet<string>(BgeeQuestFlows.All.Concat(BgeeAdventureFlows.All)
                .Concat(CampaignAdventureFlows.Siege).Select(flow => flow.Title), StringComparer.Ordinal);
            var covered = new HashSet<string>(StringComparer.Ordinal);
            foreach (var flow in flows)
            {
                Need(flow.Book == QuestBook.Main && !flow.Title.StartsWith("龍矛｜", StringComparison.Ordinal) &&
                    titles.Add(flow.Title) && flow.Steps.Length >= 2 &&
                    !String.IsNullOrWhiteSpace(flow.Summary), flow.Title + " has invalid metadata.");
                for (int i = 0; i < flow.Steps.Length; i++)
                {
                    var step = flow.Steps[i];
                    string id = flow.Title + " / " + step.Title + " / " + step.Key;
                    Need(!String.IsNullOrWhiteSpace(step.Title) && !String.IsNullOrWhiteSpace(step.Kind) &&
                        !String.IsNullOrWhiteSpace(step.Note) && step.Parent >= 0 && step.Parent <= i,
                        id + " is malformed.");
                    int ancestor = i;
                    while (ancestor > 0 && ancestor != step.Parent)
                        ancestor = flow.Steps[ancestor - 1].Parent;
                    Need(ancestor == step.Parent, id + " crosses an unrelated subtree.");

                    Need(expected.Contains(step.Key) && rules.ContainsKey(step.Key), id + " is outside WV-114.");
                    StoryRule rule = rules[step.Key];
                    Need(step.Value.HasValue && rule.Choices.Any(choice => choice.Value == step.Value),
                        id + " has no catalog value.");
                    Need(rule.Sources.Split('、').Contains(step.Source), id + " is missing its catalog source.");
                    Need(index.Details(step.Key).Any(reference =>
                        String.Equals(reference.Source, step.Source, StringComparison.OrdinalIgnoreCase) &&
                        ((reference.Kind == "寫入" && reference.Value == step.Value) ||
                            reference.Evaluate(step.Value) == true)), id + " lacks installed evidence for " + step.Value);
                    covered.Add(step.Key);
                }
            }
            Need(expected.SetEquals(covered), "WV-114 keys missing: " + String.Join(", ", expected.Except(covered)));
        }

        private static void VerifyBranches(QuestFlow[] flows)
        {
            var recruitment = FindRoute(flows, "JOINEDBANDITS", 1);
            var teven = FindStep(recruitment, "JOINEDBANDITS", 1);
            var raiken = FindStep(recruitment, "JOINEDBANDITS", 2);
            Need(teven.Parent == 0 && raiken.Parent == 0 && teven.Source != raiken.Source,
                "The two Bandit Camp introductions must have independent roots.");

            var applicants = FindRoute(flows, "APPLICANTS_CHARGE", 1);
            Need(FindStep(applicants, "APPLICANTS_CHARGE", 1).Parent == 0 &&
                FindStep(applicants, "APPLICANTS_ESCAPE", 1).Parent == 0,
                "The Dark Moon applicants' charge and escape replies must be alternatives.");

            var body = FindRoute(flows, "BURY_RILSA", 1);
            CheckParent(body, "BURY_RILSA", 3, "BURY_RILSA", 1);
            CheckParent(body, "BURY_RILSA", 4, "BURY_RILSA", 2);

            var trial = FindRoute(flows, "SAREVOKBEHAVIOR", 10);
            Need(FindStep(trial, "SAREVOKBEHAVIOR", 10).Parent == 0,
                "The execution alternative must not follow a successful palace battle.");

            var erasure = FindRoute(flows, "DEFUSEDDRUIDS", 1);
            CheckParent(erasure, "KILLEDDRUIDS", 4, "DEFUSEDDRUIDS", 1);
        }

        private static QuestFlow FindRoute(QuestFlow[] flows, string key, int value)
        {
            return flows.Single(flow => flow.Steps.Any(step => step.Key == key && step.Value == value));
        }

        private static QuestStep FindStep(QuestFlow flow, string key, int value)
        {
            return flow.Steps.Single(step => step.Key == key && step.Value == value);
        }

        private static void CheckParent(QuestFlow flow, string key, int value, string parentKey, int parentValue)
        {
            var step = FindStep(flow, key, value);
            var parent = FindStep(flow, parentKey, parentValue);
            Need(step.Parent == Array.IndexOf(flow.Steps, parent) + 1,
                flow.Title + " has an incorrect branch for " + key + "=" + value);
        }

        private static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidDataException(message);
        }
    }
}
