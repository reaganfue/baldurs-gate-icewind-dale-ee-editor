using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace ThreeRealms
{
    internal static class Bg2StoryPeopleChecks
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
            var profileType = typeof(Bg2StoryPeopleChecks).Assembly.GetType("ThreeRealms.Bg2StoryPeople");
            Expect(profileType != null, "Missing BG2EE related story people profiles.");
            var field = profileType.GetField("All", BindingFlags.Static | BindingFlags.NonPublic);
            Expect(field != null, "Missing BG2EE related story people entries.");
            var profiles = (NpcPortrait[])field.GetValue(null);
            var existing = new HashSet<string>(Bg2NpcProfiles.All.Select(profile => profile.Script),
                StringComparer.OrdinalIgnoreCase);
            var creatures = ResourceCatalog.Open(root, "zh_CN");
            var expected = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var rule in StoryCatalog.Story("BG2EE"))
            {
                foreach (string link in rule.Related.Where(link => link.StartsWith(StoryCatalog.Death, StringComparison.OrdinalIgnoreCase)))
                {
                    string script = link.Substring(StoryCatalog.Death.Length).ToUpperInvariant();
                    if (script.Length == 0 || script[0] < 'A' || script[0] > 'Q' || existing.Contains(script)) continue;
                    if (!expected.ContainsKey(script))
                        expected.Add(script, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
                    expected[script].Add(rule.Key);
                }
            }
            Expect(expected.Count > 0, "BG2EE installed comparison has no eligible story links.");
            var byScript = profiles.Where(profile => profile.Script[0] >= 'A' && profile.Script[0] <= 'Q')
                .ToDictionary(profile => profile.Script, StringComparer.OrdinalIgnoreCase);
            Expect(byScript.Count == expected.Count, "Unexpected BG2EE story people count in A through Q.");
            foreach (var pair in expected)
            {
                NpcPortrait profile;
                Expect(byScript.TryGetValue(pair.Key, out profile), "Missing BG2EE story person " + pair.Key);
                Expect(creatures.CreatureNames(pair.Key).Length > 0, "No installed CRE matches " + pair.Key);
                Expect(!String.IsNullOrWhiteSpace(profile.Title) && !String.IsNullOrWhiteSpace(profile.Summary),
                    "Empty title or summary for " + pair.Key);
                Expect(pair.Value.SetEquals(profile.Keys) && pair.Value.Count == profile.Keys.Length,
                    "Changed, missing or duplicate story link for " + pair.Key);
            }
            Expect(byScript["CHTAZ01"].Summary.Contains("塔佐克") && byScript["CHTAZ01"].Summary.Contains("多茂子") &&
                creatures.CreatureNames("CHTAZ01").Length == 2, "The second trial's shared code must explain both creatures.");
            Expect(byScript["AMMERC03"].Summary.Contains("AMMERC04") && byScript["AMMERC04"].Summary.Contains("AMMERC03"),
                "Asana's same-name mercenaries must identify the other condition.");
            Expect(byScript["GARKID01"].Summary.Contains("女兒") && byScript["GARKID02"].Summary.Contains("兒子"),
                "Garren's children's profiles must distinguish the two cases.");

            var references = WorldReferences.Load(root, "zh_CN");
            Expect(references.Readable && !references.Incomplete, "Could not read the installed BG2EE script index.");
            AssertDeathSource(references, "CHTAZ01", "AR4500.BCS");
            AssertDeathSource(references, "AMMERC03", "AMMAYOR.BCS");
            AssertDeathSource(references, "AMMERC04", "AMMAYOR.BCS");
            AssertDeathSource(references, "GARKID01", "ANOMEN.BCS");
            AssertDeathSource(references, "GARKID02", "ANOMEN.BCS");
            AssertDeathSource(references, "QUAYLE", "RAELIS.DLG");
            AssertDeathSource(references, "QUAYLEM", "RAELIS.DLG");
            Console.WriteLine("BG2EE A-Q: {0} installed profiles and {1} preserved story links.",
                byScript.Count, byScript.Values.Sum(profile => profile.Keys.Length));
        }

        private static void AssertDeathSource(WorldReferences references, string script, string source)
        {
            Expect(references.Details(StoryCatalog.Death + script)
                .Any(entry => entry.Source == source && entry.Kind == "判斷"),
                script + " has no death check in " + source);
        }

        private static void Expect(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
