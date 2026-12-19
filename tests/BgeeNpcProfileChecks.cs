using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace ThreeRealms
{
    internal static class BgeeNpcProfileChecks
    {
        private static void Expect(bool condition, string message)
        {
            if (!condition) throw new InvalidDataException(message);
        }

        private static T ReadField<T>(object portrait, string name)
        {
            return (T)portrait.GetType().GetField(name, BindingFlags.Public | BindingFlags.NonPublic |
                BindingFlags.Instance).GetValue(portrait);
        }

        private static Dictionary<string, string[]> ReadProfiles()
        {
            // The same test runs on the baseline where the portrait catalog is absent.
            var type = typeof(BgeeNpcProfileChecks).Assembly.GetType("ThreeRealms.BgeeNpcProfiles");
            Expect(type != null, "The BGEE NPC profile catalog is missing.");
            var all = (Array)type.GetField("All", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            var profiles = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            foreach (object portrait in all)
            {
                string script = ReadField<string>(portrait, "Script");
                string title = ReadField<string>(portrait, "Title");
                string summary = ReadField<string>(portrait, "Summary");
                Expect(!String.IsNullOrWhiteSpace(title) && !String.IsNullOrWhiteSpace(summary),
                    "Missing introduction: " + script);
                profiles.Add(script, ReadField<string[]>(portrait, "Keys"));
            }
            return profiles;
        }

        private static void ExpectKeys(IDictionary<string, string[]> profiles, string script, params string[] keys)
        {
            string[] listed;
            Expect(profiles.TryGetValue(script, out listed), "Missing portrait: " + script);
            Expect(keys.All(key => listed.Contains(key)), "Missing event for " + script + ": " +
                String.Join(", ", keys.Except(listed)));
        }

        private static int Main(string[] args)
        {
            try
            {
                Expect(args.Length == 1, "Usage: BgeeNpcProfileChecks <BGEE installation with Siege of Dragonspear>");
                var profiles = ReadProfiles();
                var story = StoryCatalog.Story("BGEE").ToDictionary(rule => rule.Key, StringComparer.OrdinalIgnoreCase);
                var catalog = ResourceCatalog.Open(args[0], "zh_CN");
                var scripts = new HashSet<string>(catalog.CreatureScripts, StringComparer.OrdinalIgnoreCase);
                var deathLinks = new HashSet<string>(story.Values.SelectMany(rule => rule.Related),
                    StringComparer.OrdinalIgnoreCase);
                foreach (var profile in profiles)
                {
                    Expect(scripts.Contains(profile.Key) || deathLinks.Contains(StoryCatalog.Death + profile.Key),
                        "No installed death code or existing death link for " + profile.Key);
                    Expect(profile.Value.Length > 0 &&
                        profile.Value.Distinct(StringComparer.OrdinalIgnoreCase).Count() == profile.Value.Length &&
                        profile.Value.All(key => story.ContainsKey(key) &&
                            !key.StartsWith(StoryCatalog.Death, StringComparison.OrdinalIgnoreCase)),
                        "Unexpected, duplicated or uncataloged event for " + profile.Key);
                }

                ExpectKeys(profiles, "DRIZZT", "HELPDRIZZT", "DRIZZTFIGHT", "DRIZZTGNOLLS", "HELPEDDRIZZT");
                Expect(catalog.CreatureNames("DRIZZT").SequenceEqual(new[] { "崔斯特" }) &&
                    !profiles.ContainsKey("C6DRIZZ2"), "The sequel's cemetery code leaked into BGEE.");
                ExpectKeys(profiles, "MINSC", "HELPMINSC", "BD_MINSC_FOLLOWUP", "BD_MINSC_JOIN");
                ExpectKeys(profiles, "DYNAHEIR", "HELPMINSC", "BD_MDD018");
                ExpectKeys(profiles, "EDWIN", "BD_ACCEPTED_EDWIN_QUEST", "DYNAHEIRDEATH", "BD_EDWIN_JOIN");
                Expect(!profiles["MINSC"].Contains("EDWINREWARD"),
                    "Minsc's rescue was mixed with Edwin's payment condition.");
                ExpectKeys(profiles, "NEERA", "NEERA_ROMANCE", "BD_NEERA_ROMANCECHECK", "BD_NEERA_ROMANCEACTIVE");
                ExpectKeys(profiles, "BDKORLAS", "BD_KORLASZ_SURRENDER");
                ExpectKeys(profiles, "BDPORIOS", "BD_PORIOS_SURRENDER", "BD_SAREVOK_SWORD");
                Expect(!profiles["BDKORLAS"].Contains("BD_PORIOS_SURRENDER") &&
                    !profiles["BDPORIOS"].Contains("BD_KORLASZ_SURRENDER"),
                    "The two tomb surrender flags were merged.");
                ExpectKeys(profiles, "FIREB1", "HELPFIREBEAD");
                ExpectKeys(profiles, "FIREBE", "TALKEDTOFIREBEAD", "FIREBEADDONE");
                Expect(catalog.CreatureNames("FIREB1").Intersect(catalog.CreatureNames("FIREBE")).Any() &&
                    !profiles["FIREB1"].Intersect(profiles["FIREBE"]).Any(),
                    "Two Firebead death codes were merged.");
                ExpectKeys(profiles, "BDSCHAEL", "BD_DRINKS_CORWIN", "BD_ALERTED_CORWIN");
                ExpectKeys(profiles, "CORWIN", "BD_CORWIN_ROMANCEACTIVE");
                Expect(!profiles["CORWIN"].Contains("BD_DRINKS_CORWIN"),
                    "Corwin's palace and companion codes were merged.");

                var references = WorldReferences.Load(args[0], "zh_CN");
                Expect(references.Readable && !references.Incomplete, references.Warning);
                foreach (var evidence in new[] {
                    new[] { "HELPEDDRIZZT", "DRIZZT.DLG" },
                    new[] { "BD_NEERA_ROMANCECHECK", "BDNEERA.BCS" },
                    new[] { "BD_KORLASZ_SURRENDER", "BDKORLAS.DLG" },
                    new[] { "HELPFIREBEAD", "FIREB1.DLG" },
                    new[] { "FIREBEADDONE", "FIREBE.DLG" },
                    new[] { "BD_DRINKS_CORWIN", "BDSCHAEL.DLG" },
                    new[] { "BD_CORWIN_ROMANCEACTIVE", "BDCORWIJ.DLG" }
                })
                    Expect(references.Sources(evidence[0]).Contains(evidence[1], StringComparer.OrdinalIgnoreCase),
                        "Missing installed reference: " + String.Join(" / ", evidence));
                Console.WriteLine("PASS {0} BGEE and SoD profiles, same-name codes, and installed references.", profiles.Count);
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
