using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace ThreeRealms
{
    internal static class AmnJourneysChecks
    {
        static readonly string[] ExpectedKeys =
        {
            "NALIAKEEPCONTROL", "PLAYERHASSTRONGHOLD", "LINVAIL", "KEEPPLOT", "PALADINORDER",
            "PALADINPLOT", "RANGERPROTECTOR", "DRUIDSTRONGHOLD", "DRUIDQUEST1", "DRUIDQUEST2",
            "PLAYHOUSE", "PLAYLEAD", "PLAYINVESTMENT", "SHADOWLORDDEAD", "TANNEREXPOSED",
            "TANNERMOVE", "DROWGUEST", "PALADINGIRLDEAD", "PALADINGIRLSPAWN", "BODHIDEAD",
            "YOSHIMO_KILLED_SPELLHOLD", "JOYEMOVE", "ASYLUMDACEGONE", "PLAYER1FEAR", "PLAYER1GREED",
            "PLAYER1PRIDE", "PLAYER1SELFISH", "PLAYER1WRATH", "HELLFEARTEAR", "TEARDOOR", "DEFEATEDJON",
            "HELPGINIA", "KRUINTALKED", "IGENPLOT", "ALIBAKKARREFUSED", "LURRAXOLREFUSED", "TAGGET",
            "THRALLORB", "RAELISOPENPORTAL", "SAMIAPREEMPTED", "WELLYNPEACE", "ARKANISFIGHTBODHI",
            "GARTRIG", "MADULFMISTAKE", "WISHQUEST", "DENNISHASGONG", "SARLESSPAWN", "TALKEDTOSCDUR",
            "NALIAMESSAGE", "DELCIALEAVE", "DELCEAMOVE", "NALIAGRAVECOMPLAIN", "NALIATORGALDIES"
        };

        static void Need(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }

        static QuestFlow[] ReadRoutes()
        {
            // Also compiles against the baseline before the new chart data exists.
            var type = typeof(QuestFlow).Assembly.GetType("ThreeRealms.AmnJourneys");
            Need(type != null, "WV-121: Amn strongholds and local journeys are missing");
            var field = type.GetField("All", BindingFlags.NonPublic | BindingFlags.Static);
            Need(field != null, "WV-121: Amn journey chart data is missing");
            return (QuestFlow[])field.GetValue(null);
        }

        static void VerifyRoutes(QuestFlow[] flows, WorldReferences index)
        {
            var rules = StoryCatalog.Story("BG2EE").ToDictionary(r => r.Key);
            var keys = new HashSet<string>(flows.SelectMany(f => f.Steps).Select(s => s.Key));
            Need(keys.SetEquals(ExpectedKeys), "WV-121 coverage differs from the 53 assigned conditions");
            Need(flows.Select(f => f.Title).Distinct().Count() == flows.Length, "Duplicate Amn journey");
            Need(!flows.Select(f => f.Title).Intersect(Bg2QuestFlows.All.Concat(Bg2AdventureFlows.All)
                .Concat(CampaignAdventureFlows.Throne).Select(f => f.Title)).Any(), "Amn journey duplicates an existing title");

            foreach (var flow in flows)
            {
                Need(flow.Book == QuestBook.Main && flow.Steps.Length >= 2 &&
                    !String.IsNullOrWhiteSpace(flow.Summary), "Incomplete Shadows of Amn route: " + flow.Title);
                for (int i = 0; i < flow.Steps.Length; i++)
                {
                    var step = flow.Steps[i];
                    string node = flow.Title + " / " + step.Title;
                    Need(step.Parent >= 0 && step.Parent <= i, "Invalid parent: " + node);
                    int ancestor = i;
                    while (ancestor > 0 && ancestor != step.Parent)
                        ancestor = flow.Steps[ancestor - 1].Parent;
                    Need(ancestor == step.Parent, "Crossed branch: " + node);
                    Need(!String.IsNullOrWhiteSpace(step.Note), "Missing note: " + node);
                    var rule = rules[step.Key];
                    Need(step.Value.HasValue && rule.Choices.Any(c => c.Value == step.Value), "Unmapped value: " + node);
                    Need(rule.Sources.Split('、').Contains(step.Source), "Uncatalogued source: " + node);
                    Need(index.Details(step.Key).Any(r => r.Source == step.Source &&
                        (step.Kind == "條件" ? r.Evaluate(step.Value) == true : r.Kind == "寫入" && r.Value == step.Value)),
                        "Installed game does not support " + step.Key + "=" + step.Value + " in " + step.Source);
                }
            }
        }

        static QuestStep Step(QuestStep[] steps, string key, int value, string source)
        {
            return steps.Single(s => s.Key == key && s.Value == value && s.Source == source);
        }

        static void VerifyBranches(QuestFlow[] flows)
        {
            var escort = flows.Single(f => f.Steps.Any(s => s.Key == "PALADINGIRLSPAWN")).Steps;
            var meeting = Step(escort, "PALADINGIRLSPAWN", 3, "AR0415.BCS");
            var guardian = Step(escort, "PALADINPLOT", 21, "HURGISR.DLG");
            var impostor = Step(escort, "PALADINPLOT", 22, "HURGISF.DLG");
            var death = Step(escort, "PALADINGIRLDEAD", 1, "AR0415.BCS");
            var cleared = Step(escort, "PALADINGIRLDEAD", 2, "PLGIRL01.BCS");
            Need(guardian.Parent > 0 && guardian.Parent == impostor.Parent &&
                escort[guardian.Parent - 1] == meeting && death.Parent == 0 &&
                cleared.Parent > 0 && escort[cleared.Parent - 1] == death, "Escort outcomes and death are separate branches");

            var greed = flows.Single(f => f.Steps.Any(s => s.Key == "PLAYER1GREED")).Steps;
            var returned = Step(greed, "PLAYER1GREED", 1, "HELLGEN.DLG");
            var challenged = Step(greed, "PLAYER1GREED", 2, "HELLGEN.DLG");
            var forced = Step(greed, "PLAYER1GREED", 2, "AR2903.BCS");
            Need(returned.Parent > 0 && returned.Parent == challenged.Parent && forced.Parent == 0,
                "Greed dialogue alternatives and area fallback must remain distinguishable");

            var theatre = flows.Single(f => f.Steps.Any(s => s.Key == "PLAYINVESTMENT")).Steps;
            var prices = theatre.Where(s => s.Key == "PLAYINVESTMENT" && s.Source == "BDHIGG01.DLG").ToArray();
            Need(prices.Select(s => s.Value).OrderBy(v => v).SequenceEqual(new int?[] {1, 2, 3, 4, 5}) &&
                prices.Select(s => s.Parent).Distinct().Count() == 1, "Theatre investments are alternatives");

            var bodhi = flows.Single(f => f.Steps.Any(s => s.Key == "BODHIDEAD")).Steps;
            var closed = Step(bodhi, "BODHIDEAD", 1, "BCOFFIN.BCS");
            var reply = Step(bodhi, "BODHIDEAD", 1, "IMOEN2.BCS");
            Need(closed.Kind == "結果" && reply.Kind == "條件" && reply.Parent > 0 &&
                bodhi[reply.Parent - 1] == closed, "Imoen's script reads the coffin outcome");
        }

        internal static int Main(string[] args)
        {
            try
            {
                Need(args.Length == 1, "Usage: AmnJourneysChecks <BG2EE installation>");
                var flows = ReadRoutes();
                var index = WorldReferences.Load(args[0], "zh_CN");
                VerifyRoutes(flows, index);
                VerifyBranches(flows);
                Console.WriteLine("PASS WV-121: {0} keys, {1} routes, {2} sourced nodes, 4 branch cases",
                    ExpectedKeys.Length, flows.Length, flows.Sum(f => f.Steps.Length));
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error.Message);
                return 1;
            }
        }
    }
}
