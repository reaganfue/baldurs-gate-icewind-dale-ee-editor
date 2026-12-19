using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

namespace ThreeRealms
{
    internal static class Bg2StoryChecks
    {
        internal static int Main()
        {
            try
            {
                Run();
                Console.WriteLine("BG2 story checks passed.");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                return 1;
            }
        }

        internal static void Run()
        {
            var type = typeof(Bg2StoryChecks).Assembly.GetType("ThreeRealms.Bg2Story");
            Expect(type != null, "BG2 story rules are missing.");
            var rules = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            foreach (object rule in (IEnumerable)Read(type, null, "Rules"))
            {
                string key = Get<string>(rule, "Key");
                Expect(Regex.IsMatch(key, @"\A[A-Z0-9_]{1,32}\z") && !rules.ContainsKey(key), "Invalid or duplicate BG2 story key: " + key);
                rules.Add(key, rule);
                Expect(!String.IsNullOrWhiteSpace(Get<string>(rule, "Title")) &&
                    !String.IsNullOrWhiteSpace(Get<string>(rule, "Description")), "Missing BG2 story explanation: " + key);

                int[] values = Choices(rule).Select(choice => Get<int>(choice, "Value")).ToArray();
                Expect(values.Length > 1 && values.Distinct().Count() == values.Length, "Duplicate or missing choices: " + key);
                Expect(Choices(rule).All(choice => !String.IsNullOrWhiteSpace(Get<string>(choice, "Label"))),
                    "Missing choice label: " + key);
                foreach (string related in Get<string[]>(rule, "Related"))
                    Expect(related != key && Regex.IsMatch(related, @"\A[A-Z0-9_]{1,32}\z"), "Invalid related key: " + key);
            }

            AssertRule(rules, "AERIEROMANCEACTIVE", "戀愛與感情", "BAERIE.DLG", 0, 1, 2, 3);
            AssertRule(rules, "AERIEMATCH", "戀愛與感情", "BALDUR.BCS", 0, 1);
            AssertRule(rules, "HEXXATROMANCEACTIVE", "戀愛與感情", "HEXXATJ.DLG", 0, 1, 2, 3);
            AssertRule(rules, "NEERA_ROMANCE", "跨代相關", "NEERA.BCS", 0, 3);
            AssertRule(rules, "DORN_ROMANCE_2", "跨代相關", "DORN.BCS", 0, 2);
            AssertRule(rules, "RASAAD_ROMANCE", "跨代相關", "RASAAD.DLG", 0, 3);
            AssertRule(rules, "BD_HAVE_SOD", "跨代相關", "AR0808.BCS", 0, 1);
            AssertRule(rules, "BODHIJOB", "勢力與陣營", "BODHI.DLG", 0, 1, 2, 3, 4, 5);
            AssertRule(rules, "WORKINGFORARAN", "勢力與陣營", "GAELAN.DLG", 0, 1);
            AssertRule(rules, "JAHEIRACURSED", "任務進度", "JAHEIRAJ.DLG", 0, 1, 2, 3, 4, 5, 6, 7, 8, 10);
            AssertRule(rules, "OHH_CABRINA", "任務進度", "OHHCABRI.DLG", 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11);
            AssertRule(rules, "OHH_HEXXATMORTAL", "同伴與關係", "OHHMORTL.BCS", 0, 1, 2, 3);
            AssertRule(rules, "IMOENGIVESOUL", "同伴與關係", "SAREV25A.DLG", 0, 1, 2);
            AssertRule(rules, "SAREVOKALIVE", "同伴與關係", "SAREV25A.DLG", 0, 1, 2, 3, 4);
            Expect(Get<string[]>(rules["WORKINGFORARAN"], "Related").Contains("WORKINGFORBODHI"),
                "Aran's faction choice must show Bodhi's flag as a related condition.");
            Expect(Get<string[]>(rules["AERIEROMANCEACTIVE"], "Related").Contains("AERIEMATCH"),
                "Aerie's eligibility must be shown separately from the active romance flag.");
        }

        private static IEnumerable<object> Choices(object rule)
        {
            return ((IEnumerable)Read(rule.GetType(), rule, "Choices")).Cast<object>();
        }

        private static void AssertRule(Dictionary<string, object> rules, string key, string category, string source, params int[] values)
        {
            object rule;
            Expect(rules.TryGetValue(key, out rule), "Missing BG2 story rule: " + key);
            Expect(Get<string>(rule, "Category") == category, "Unexpected classification: " + key);
            Expect(Get<string>(rule, "Sources").Contains(source), "Missing verified resource: " + key);
            Expect(Choices(rule).Select(choice => Get<int>(choice, "Value")).OrderBy(value => value).SequenceEqual(values),
                "Unexpected supported values: " + key);
        }

        private static T Get<T>(object target, string field)
        {
            return (T)Read(target.GetType(), target, field);
        }

        private static object Read(Type type, object target, string field)
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
            var member = type.GetField(field, flags);
            if (member != null) return member.GetValue(target);
            var property = type.GetProperty(field, flags);
            if (property != null) return property.GetValue(target, null);
            throw new Exception("Missing story metadata member: " + field);
        }

        private static void Expect(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }
    }
}
