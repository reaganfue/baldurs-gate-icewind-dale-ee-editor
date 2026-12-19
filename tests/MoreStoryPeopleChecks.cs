using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace ThreeRealms
{
    internal static class MoreStoryPeopleChecks
    {
        private static readonly StringComparer IgnoreCase = StringComparer.OrdinalIgnoreCase;

        private static void Expect(bool condition, string message)
        {
            if (!condition) throw new InvalidDataException(message);
        }

        private static void Check(string game, string field, string path, NpcPortrait[] previous,
            Func<string, bool> inScope)
        {
            var alreadyProfiled = new HashSet<string>(previous.Select(profile => profile.Script), IgnoreCase);
            var wanted = new Dictionary<string, HashSet<string>>(IgnoreCase);
            foreach (var rule in StoryCatalog.Story(game))
            {
                foreach (string related in rule.Related)
                {
                    if (!related.StartsWith(StoryCatalog.Death, StringComparison.OrdinalIgnoreCase)) continue;
                    string script = related.Substring(StoryCatalog.Death.Length).ToUpperInvariant();
                    if (!inScope(script) || alreadyProfiled.Contains(script)) continue;
                    HashSet<string> keys;
                    if (!wanted.TryGetValue(script, out keys))
                    {
                        keys = new HashSet<string>(IgnoreCase);
                        wanted.Add(script, keys);
                    }
                    keys.Add(rule.Key);
                }
            }
            Expect(wanted.Count > 0, game + " has no candidates in the selected scope.");

            var catalog = ResourceCatalog.Open(path, "zh_CN");
            var scripts = new HashSet<string>(catalog.CreatureScripts, IgnoreCase);
            int installed = wanted.Keys.Count(scripts.Contains);
            Expect(installed == wanted.Count, game + " is missing installed CRE names for " +
                String.Join(", ", wanted.Keys.Where(script => !scripts.Contains(script)).OrderBy(script => script)));

            // Reflection keeps the same coverage assertion executable before the catalog exists.
            var type = typeof(NpcPortrait).Assembly.GetType("ThreeRealms.MoreStoryPeople");
            var data = type == null ? null : type.GetField(field, BindingFlags.NonPublic | BindingFlags.Static);
            var profiles = data == null ? new NpcPortrait[0] : (NpcPortrait[])data.GetValue(null);
            var found = new HashSet<string>(profiles.Select(profile => profile.Script), IgnoreCase);
            Expect(wanted.Keys.All(found.Contains), game + " is missing profiles for " +
                String.Join(", ", wanted.Keys.Where(script => !found.Contains(script)).OrderBy(script => script)));
            Expect(profiles.Length == found.Count && wanted.Count == found.Count,
                game + " contains duplicate or out-of-scope profiles.");

            var uniqueSummaries = new HashSet<string>(StringComparer.Ordinal);
            foreach (var profile in profiles)
            {
                Expect(!String.IsNullOrWhiteSpace(profile.Title) && !String.IsNullOrWhiteSpace(profile.Summary) &&
                    uniqueSummaries.Add(profile.Summary), "Missing or repeated profile text for " + profile.Script);
                Expect(wanted[profile.Script].SetEquals(profile.Keys) &&
                    profile.Keys.Distinct(IgnoreCase).Count() == profile.Keys.Length,
                    "Missing, extra or repeated event keys for " + profile.Script);
            }

            var references = WorldReferences.Load(path, "zh_CN");
            Expect(references.Readable && !references.Incomplete, references.Warning);
            var events = wanted.Values.SelectMany(keys => keys).Distinct(IgnoreCase).ToArray();
            foreach (string key in events)
                Expect(references.Sources(key).Length > 0, game + " has no installed reference for " + key);

            Console.WriteLine("PASS {0} {1} profiles, {2} installed CRE names, {3} referenced events.",
                game, found.Count, installed, events.Length);
        }

        private static int Main(string[] args)
        {
            try
            {
                Expect(args.Length == 2, "Usage: MoreStoryPeopleChecks <BGEE with Siege of Dragonspear> <BG2EE>");
                Check("BGEE", "Siege", args[0], BgeeNpcProfiles.All,
                    script => script.StartsWith("BD", StringComparison.Ordinal));
                Check("BG2EE", "Amn", args[1], Bg2NpcProfiles.All,
                    script => script.Length > 0 && script[0] >= 'R' && script[0] <= 'Z');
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
