using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace ThreeRealms
{
    internal static class Bg2NpcProfileChecks
    {
        private static int Main(string[] args)
        {
            try
            {
                Expect(args.Length == 1, "Pass the BG2EE installation directory.");
                CheckProfiles(args[0]);
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error.Message);
                return 1;
            }
        }

        private static void CheckProfiles(string root)
        {
            var profileType = typeof(Bg2NpcProfileChecks).Assembly.GetType("ThreeRealms.Bg2NpcProfiles");
            Expect(profileType != null, "Missing BG2EE NPC profiles.");
            var profiles = ((IEnumerable)Read(profileType, null, "All")).Cast<object>()
                .ToDictionary(profile => (string)Read(profile.GetType(), profile, "Script"), StringComparer.OrdinalIgnoreCase);
            var rules = StoryCatalog.Story("BG2EE").ToDictionary(rule => rule.Key, StringComparer.OrdinalIgnoreCase);
            var creatures = ResourceCatalog.Open(root, "zh_CN");
            var creatureScripts = new HashSet<string>(creatures.CreatureScripts, StringComparer.OrdinalIgnoreCase);
            var deathLinks = new HashSet<string>(rules.Values.SelectMany(rule => rule.Related)
                .Where(key => key.StartsWith(StoryCatalog.Death, StringComparison.OrdinalIgnoreCase)),
                StringComparer.OrdinalIgnoreCase);
            foreach (var pair in profiles)
            {
                Expect(creatureScripts.Contains(pair.Key) || deathLinks.Contains(StoryCatalog.Death + pair.Key),
                    "No installed creature or death link for " + pair.Key);
                string[] keys = Keys(pair.Value);
                Expect(keys.Length > 0 && keys.All(rules.ContainsKey), "Unknown or missing profile story entry for " + pair.Key);
                Expect(keys.Distinct(StringComparer.OrdinalIgnoreCase).Count() == keys.Length,
                    "Duplicate story key for " + pair.Key);
            }

            var references = WorldReferences.Load(root, "zh_CN");
            Expect(references.Readable && !references.Incomplete, "Could not read the installed BG2EE script index.");
            AssertLink(profiles, references, "DRIZZT", "BG1DRIZZTITEM", "AR0602.BCS");
            AssertLink(profiles, references, "C6DRIZZ", "DRIZZTENCOUNTER", "AR2601.BCS");
            AssertLink(profiles, references, "C6DRIZZ", "DRIZZTFIGHTBODHI", "C6DRIZZ1.DLG");
            AssertLink(profiles, references, "C6DRIZZ2", "DRIZZTFIGHTBODHI", "AR0809.BCS");
            AssertLink(profiles, references, "C6DRIZZ2", "ATTACKEDDRIZZT", "C6DRIZZ2.BCS");
            Expect(creatures.CreatureNames("DRIZZT").Contains("崔斯特") &&
                creatures.CreatureNames("C6DRIZZ2").Contains("崔斯特"), "Drizzt's distinct codes must resolve to the same name.");
            Expect(!Keys(profiles["DRIZZT"]).Contains("ATTACKEDDRIZZT") &&
                !Keys(profiles["C6DRIZZ2"]).Contains("BG1DRIZZTITEM") &&
                rules["BG1DRIZZTITEM"].Category == "跨代相關" && rules["BG1DRIZZTITEM"].Description.Contains("無法證明一代的擊殺者"),
                "The curated chapter-six combat and imported equipment clues must remain separate.");
            var caveDeaths = references.Details(StoryCatalog.Death + "C6DRIZZ2");
            Expect(caveDeaths.Any(entry => entry.Source == "AR0809.BCS" && entry.Kind == "判斷" &&
                entry.Expression.Contains("死亡紀錄")) &&
                !references.Details(StoryCatalog.Death + "DRIZZT").Any(entry => entry.Source == "AR0809.BCS" &&
                    entry.Kind == "判斷" && entry.Expression.Contains("死亡紀錄")),
                "The vampire lair checks C6DRIZZ2's death record independently of DRIZZT.");

            AssertLink(profiles, references, "AERIE", "AERIETRANSFORM", "AERIE.DLG");
            AssertLink(profiles, references, "JAHEIRA", "JAHEIRAHARPERPLOT", "JAHEIRA.BCS");
            AssertLink(profiles, references, "NEERA", "NEERA_ROMANCE", "NEERA.BCS");
            AssertLink(profiles, references, "C6BODHI", "BODHIDEAD", "BCOFFIN.BCS");
            AssertLink(profiles, references, "IMOEN2", "IMOENSUMMONED", "FATESP.DLG");
            AssertLink(profiles, references, "SENDAI4", "SENDAIFINALBATTLE", "AR6108.BCS");
            AssertLink(profiles, references, "MEL01", "TALKEDSARMEL01", "SARMEL01.DLG");
            AssertLink(profiles, references, "BALTH", "HADBHAAL25DREAM5", "AR5505.BCS");
            AssertLink(profiles, references, "AMELM01", "AMRETURNOFELMINSTER", "AR6000.BCS");
            AssertLink(profiles, references, "AMELM01", "AMRETURNOFELMINSTER", "AR6100.BCS");
            var guide = profiles["AMELM01"];
            var summary = (string)Read(guide.GetType(), guide, "Summary");
            Expect(((string)Read(guide.GetType(), guide, "Title")).Contains("巢穴外") &&
                summary.Contains("巢穴外") && summary.Contains("修道院") &&
                !references.Sources("AMRETURNOFELMINSTER").Contains("AR5500.BCS", StringComparer.OrdinalIgnoreCase),
                "Elminster appears outside either lair, not at the destination monastery.");
            Expect(!Keys(profiles["BODHI"]).Contains("BODHIDEAD") &&
                !Keys(profiles["SENDAI"]).Contains("SENDAIFINALBATTLE"),
                "Curated events must respect the scenario-specific same-name NPC code.");
            Console.WriteLine("Verified {0} BG2EE NPC profiles and {1} curated story links.",
                profiles.Count, profiles.Values.Sum(profile => Keys(profile).Length));
        }

        private static void AssertLink(Dictionary<string, object> profiles, WorldReferences references,
            string script, string key, string source)
        {
            object profile;
            Expect(profiles.TryGetValue(script, out profile) && Keys(profile).Contains(key),
                "Missing curated BG2EE link: " + script + " " + key);
            Expect(references.Sources(key).Contains(source, StringComparer.OrdinalIgnoreCase),
                "Missing cited BG2EE script detail: " + key + " " + source);
        }

        private static string[] Keys(object profile)
        {
            return (string[])Read(profile.GetType(), profile, "Keys");
        }

        private static object Read(Type type, object target, string name)
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
            var field = type.GetField(name, flags);
            if (field != null) return field.GetValue(target);
            var property = type.GetProperty(name, flags);
            if (property != null) return property.GetValue(target, null);
            throw new Exception("Missing NPC profile member: " + name);
        }

        private static void Expect(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }
    }
}
