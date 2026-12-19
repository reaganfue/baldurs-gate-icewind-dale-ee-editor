using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace ThreeRealms
{
    internal static class BgeeStoryPeopleChecks
    {
        private static readonly StringComparer CodeComparer = StringComparer.OrdinalIgnoreCase;

        private static void Expect(bool condition, string message)
        {
            if (!condition) throw new InvalidDataException(message);
        }

        private static int Main(string[] args)
        {
            try
            {
                Expect(args.Length == 1, "Usage: BgeeStoryPeopleChecks <BGEE installation>");
                var catalog = ResourceCatalog.Open(args[0], "zh_CN");
                var installed = new HashSet<string>(catalog.CreatureScripts, CodeComparer);
                var previous = new HashSet<string>(BgeeNpcProfiles.All.Select(portrait => portrait.Script), CodeComparer);
                var expected = StoryCatalog.Story("BGEE").SelectMany(rule => rule.Related
                    .Where(link => link.StartsWith(StoryCatalog.Death, StringComparison.OrdinalIgnoreCase))
                    .Select(link => new { Script = link.Substring(StoryCatalog.Death.Length), rule.Key }))
                    .Where(link => !link.Script.StartsWith("BD", StringComparison.OrdinalIgnoreCase) &&
                        !previous.Contains(link.Script))
                    .ToLookup(link => link.Script, link => link.Key, CodeComparer);
                string[] installedTargets = expected.Select(group => group.Key).Where(installed.Contains).ToArray();
                Expect(installedTargets.Contains("REVRAT", CodeComparer), "The installation lacks the Candlekeep fixture.");

                // The same assertions run against the baseline with no new portrait type.
                var type = typeof(BgeeStoryPeopleChecks).Assembly.GetType("ThreeRealms.BgeeStoryPeople");
                Expect(type != null, "The BGEE story portrait catalog is missing.");
                var all = (NpcPortrait[])type.GetField("All", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
                var actual = all.ToDictionary(portrait => portrait.Script, CodeComparer);
                string[] missing = installedTargets.Except(actual.Keys, CodeComparer).ToArray();
                Expect(missing.Length == 0, "Installed story portraits are missing: " + String.Join(", ", missing));

                foreach (var portrait in all)
                {
                    Expect(expected.Contains(portrait.Script), "Unexpected portrait: " + portrait.Script);
                    Expect(!String.IsNullOrWhiteSpace(portrait.Title) && !String.IsNullOrWhiteSpace(portrait.Summary),
                        "Empty introduction: " + portrait.Script);
                    var keys = new HashSet<string>(portrait.Keys, CodeComparer);
                    Expect(keys.Count == portrait.Keys.Length && keys.SetEquals(expected[portrait.Script]),
                        "Story links changed for " + portrait.Script + ": " + String.Join(", ", portrait.Keys));
                }

                Expect(actual["REVRAT"].Title.Contains("老鼠") && actual["REVRAT"].Summary.Contains("6") &&
                    actual["REVRAT"].Keys.Contains("HELPFULLER") && actual["REVRAT"].Keys.Contains("HELPHULL"),
                    "The shared Candlekeep rat code lost the errands achievement context.");
                Expect(catalog.CreatureNames("HUSAM").Intersect(catalog.CreatureNames("HUSAM2")).Any() &&
                    actual["HUSAM"].Title != actual["HUSAM2"].Title && actual["HUSAM2"].Summary.Contains("55"),
                    "Husam's two CRE phases are not distinguishable.");
                Expect(actual["JEBADOH"].Summary != actual["JALANTHA"].Summary,
                    "The fisherman and the temple official were described as one person.");

                var references = WorldReferences.Load(args[0], "zh_CN");
                Expect(references.Readable && !references.Incomplete, references.Warning);
                foreach (var evidence in new[] {
                    new[] { "HELPFULLER", "ACHIEVEM.BCS" },
                    new[] { "HUSAMMOVE", "AR0300.BCS" },
                    new[] { "BOYBODY", "AR0609.BCS" },
                    new[] { "APPLICANTS_CHARGE", "OH3000.BCS" },
                    new[] { "PRISM_WORK_IS_COMPLETE", "PRISM.DLG" }
                })
                    Expect(references.Sources(evidence[0]).Contains(evidence[1], CodeComparer),
                        "Missing installed reference: " + String.Join(" / ", evidence));

                Console.WriteLine("PASS {0} BGEE story portraits, {1} installed death codes, {2} original story links.",
                    actual.Count, installedTargets.Length, all.Sum(portrait => portrait.Keys.Length));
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
