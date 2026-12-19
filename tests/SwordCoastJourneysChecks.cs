using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace ThreeRealms
{
    internal static class SwordCoastJourneysChecks
    {
        private static readonly string[] ExpectedKeys = {
            "ENTEREDDURLAG", "CHARTQUEST", "BD_MENDAS_QUEST_FINISHED", "DRAQUEST", "HELPGERDE",
            "TAMAH_FREED", "BASSILUSDEAD", "BREVLIKROBBED", "CHARLESTONMOVED", "HELPCHARLESTON",
            "TALKEDTOCHARLESTON", "READYTOSAIL", "DRADEELHELP", "MARAQUEST", "MARADONE",
            "SILKEPAYMENT", "METMENDAS", "TALKEDTOMENDAS", "HOSTILEFISHERMEN", "OHDRADEELINFO",
            "KAISHAS1", "INFECTED", "HELPRAMAZITH", "ABELANOTEXISTS", "RAGEFASTDEAD",
            "HELPVARCI", "TREMAINQUEST", "HELPTREMAIN", "TREMAINMOVE", "DURTOMB",
            "DURTOMBTELE", "DURTOMBX", "BD_DURTOMBTELE", "BD_DURTOMBX", "FERGUS1",
            "HELPBJORNIN", "RUFIE", "HELPGAXIR", "HELPORDULINIAN", "HELPDRIENNE",
            "THERELLA", "GAVEANKHEG", "BOYBODY", "TALKEDTOTENYA", "TENAPPEAR",
            "TENYAHIT", "RETURNEDTOTELMAN", "HELPJALANTHA", "RETURNEDBOOK", "ASKEDDRYAD",
            "HELPGALLOR", "BETRAYGALLOR", "CHARLESTONPAY", "HELPCORDYR", "HELPLAERTA",
            "TALKEDTOLAERTA", "HELPVOLTINE", "FARTALK", "SCLAHLQUEST", "FARDOLL",
            "GOTDOLL", "TALDONE", "JORTALK", "EVALTQUEST", "ACCEPTEDJOB",
            "CHARMEDCYRDEMAC", "AREANAAMOUNT", "BLACKMAILEDNOBLEWOMAN", "SHOALHIT", "SHOALKIS",
            "SHOALLEAVING", "NEROGDOK_MAGREB", "MAGREB_PC", "TRANION", "HELPJARED",
            "RUMORTALKTHALAN", "GOLDENPANTALOONS", "HELPNEMPHRE", "HELPQUINN", "HELPSHAELLA",
            "HELPPHEIRKAS", "BD_KNIGHT_QUEST", "XVARTSDEAD", "GREYWOLF", "AVARICE",
            "FEAR", "PRIDE", "AWAKE", "HONOR", "IKE",
            "BD_SPOKE_TO_IKE", "DELAINYTALK", "WILLHELPESCAPE", "NOTHELP", "GOTTAGETFLOWERS",
            "DURL", "SWEETY", "BIGJERK", "DEALWITHBITCH", "FREEDTHEBITCH",
            "SCREWEDRIGGILO", "STARTEDPHEIRKASQUEST", "HELPHENTOLD", "TALKEDTOREVENANT", "DRAUNQUEST",
            "DRATALK",
        };

        private static int Main(string[] args)
        {
            if (args.Length != 1)
            {
                Console.Error.WriteLine("Usage: SwordCoastJourneysChecks <BGEE installation>");
                return 1;
            }

            try
            {
                Type catalog = typeof(SwordCoastJourneysChecks).Assembly.GetType("ThreeRealms.SwordCoastJourneys");
                Need(catalog != null, "Missing WV-115 Sword Coast journeys.");
                FieldInfo entries = catalog.GetField("All", BindingFlags.Static | BindingFlags.NonPublic);
                Need(entries != null, "Missing WV-115 journey entries.");
                QuestFlow[] flows = (QuestFlow[])entries.GetValue(null);
                Need(flows.Length > 0 && flows.Select(flow => flow.Title).Distinct().Count() == flows.Length,
                    "Expected different journey titles.");

                QuestStep[] steps = flows.SelectMany(flow => flow.Steps).ToArray();
                var found = new HashSet<string>(steps.Select(step => step.Key), StringComparer.Ordinal);
                Need(steps.Count(step => step.Key == "WYVERNP" && step.Value == 1 && step.Source == "KELDDA.DLG" &&
                    step.Parent == 0) == 1 && steps.Count(step => step.Key == "WYVERNP") == 1,
                    "The parallel wyvern bounty must retain the existing Keldath reference.");
                found.Remove("WYVERNP");
                Need(found.SetEquals(ExpectedKeys), "Missing conditions: " + String.Join(", ", ExpectedKeys.Except(found)) +
                    " / unexpected: " + String.Join(", ", found.Except(ExpectedKeys)));

                var rules = StoryCatalog.Story("BGEE").ToDictionary(rule => rule.Key);
                WorldReferences index = WorldReferences.Load(args[0], "zh_CN");
                Need(index.Readable && !index.Incomplete, index.Warning);
                foreach (QuestFlow flow in flows)
                {
                    Need(flow.Book == QuestBook.Main && !flow.Title.StartsWith("龍矛｜", StringComparison.Ordinal) &&
                        !String.IsNullOrWhiteSpace(flow.Title) && !String.IsNullOrWhiteSpace(flow.Summary) &&
                        flow.Steps.Length >= 2, "Invalid base-game journey: " + flow.Title);
                    for (int i = 0; i < flow.Steps.Length; i++)
                    {
                        QuestStep step = flow.Steps[i];
                        string id = flow.Title + " / " + step.Title + " / " + step.Key;
                        Need(step.Parent >= 0 && step.Parent <= i && !String.IsNullOrWhiteSpace(step.Title) &&
                            !String.IsNullOrWhiteSpace(step.Kind) && !String.IsNullOrWhiteSpace(step.Note),
                            "Malformed journey step: " + id);
                        int parent = i;
                        while (parent > 0 && parent != step.Parent) parent = flow.Steps[parent - 1].Parent;
                        Need(parent == step.Parent, "The parent is outside the current branch: " + id);

                        StoryRule rule = rules[step.Key];
                        Need(step.Value.HasValue && rule.Choices.Any(choice => choice.Value == step.Value) &&
                            rule.Sources.Split('、').Contains(step.Source), "Unlisted value or source: " + id);
                        Need(index.Details(step.Key).Any(reference =>
                            String.Equals(reference.Source, step.Source, StringComparison.OrdinalIgnoreCase) &&
                            (reference.Kind == "寫入" && reference.Value == step.Value ||
                                reference.Evaluate(step.Value) == true)),
                            "No installed reference for " + id + "=" + step.Value + " in " + step.Source);
                    }
                }

                QuestFlow bounties = Find(flows, "BASSILUSDEAD");
                Need(bounties.Steps.Length == 2 && bounties.Steps.All(step => step.Parent == 0) &&
                    bounties.Steps.Any(step => step.Key == "WYVERNP"), "Keep Keldath's two bounties independent.");
                QuestFlow coffin = Find(flows, "DURTOMB");
                Need(Child(coffin, "DURTOMB", 1, "DURTOMBTELE", 1) &&
                    Child(coffin, "DURTOMBTELE", 1, "BD_DURTOMBTELE", 1) &&
                    Child(coffin, "DURTOMBX", 1, "BD_DURTOMBX", 1),
                    "Keep the coffin, start flags and actual transfer records distinct.");
                QuestFlow tour = Find(flows, "IKE");
                Need(Child(tour, "IKE", 7, "IKE", 8) && Child(tour, "IKE", 7, "IKE", 9) &&
                    Writes(index, "IKE", 8, "IKE2.DLG") && Writes(index, "IKE", 9, "IKE2.DLG"),
                    "Ike's trade outcomes must be sibling branches with distinct installed writes.");
                QuestFlow wizard = Find(flows, "HELPRAMAZITH");
                Need(Child(wizard, "HELPRAMAZITH", 1, "HELPRAMAZITH", 2) &&
                    Child(wizard, "HELPRAMAZITH", 2, "HELPRAMAZITH", 3) &&
                    wizard.Steps.Any(step => step.Key == "HELPRAMAZITH" && step.Value == 6 && step.Parent == 0) &&
                    Writes(index, "HELPRAMAZITH", 6, "RAMAZITH.BCS"),
                    "Keep the reward after delivery and the separate timeout script.");

                Console.WriteLine("WV-115: {0} base-game flows, {1} nodes, {2} conditions, {3} sources.",
                    flows.Length, steps.Length, found.Count, steps.Select(step => step.Source).Distinct().Count());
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

        private static bool Child(QuestFlow flow, string parentKey, int parentValue, string childKey, int childValue)
        {
            return flow.Steps.Any(step => step.Key == childKey && step.Value == childValue && step.Parent > 0 &&
                flow.Steps[step.Parent - 1].Key == parentKey && flow.Steps[step.Parent - 1].Value == parentValue);
        }

        private static bool Writes(WorldReferences index, string key, int value, string source)
        {
            return index.Details(key).Any(reference => reference.Source == source &&
                reference.Kind == "寫入" && reference.Value == value);
        }

        private static void Need(bool condition, string error)
        {
            if (!condition) throw new InvalidDataException(error);
        }
    }
}
