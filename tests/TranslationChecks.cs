using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace ThreeRealms
{
    // Count occurrences in shipped, authored fields. Resource text, IDs and save data are not translations.
    internal static class TranslationChecks
    {
        static readonly UiLanguage English=new UiLanguage("en");
        static readonly List<string> Missing=new List<string>();
        static readonly SortedDictionary<string,int> Totals=new SortedDictionary<string,int>(StringComparer.Ordinal);
        static bool HasHan(string text)
        {
            return !String.IsNullOrEmpty(text) && text.Any(c=>c>='\u3400' && c<='\u9fff');
        }
        static void Field(string group,string id,string source)
        {
            if(!HasHan(source)) return;
            int count;
            Totals.TryGetValue(group,out count);
            Totals[group]=count+1;
            string result=English.Text(source);
            if(String.IsNullOrWhiteSpace(result) || HasHan(result))
                Missing.Add(group+"\t"+id+"\t"+source.Replace("\t"," ").Replace("\r","").Replace("\n","\\n"));
        }
        static void Scan(string game)
        {
            string prefix=game+"/";
            foreach(var rule in StoryCatalog.Story(game))
            {
                Field(prefix+"rule",rule.Key,rule.Title);
                Field(prefix+"description",rule.Key,rule.Description);
                foreach(var choice in rule.Choices)
                    Field(prefix+"choice",rule.Key+"="+choice.Value.ToString(CultureInfo.InvariantCulture),choice.Label);
            }
            foreach(var person in NpcPortrait.For(game))
            {
                Field(prefix+"npc",person.Script,person.Title);
                Field(prefix+"bio",person.Script,person.Summary);
            }
            int index=0;
            foreach(var flow in QuestFlow.For(game))
            {
                string id=(++index).ToString(CultureInfo.InvariantCulture);
                Field(prefix+"quest",id,flow.Title);
                Field(prefix+"summary",id,flow.Summary);
                int row=0;
                foreach(var step in flow.Steps)
                {
                    string key=id+"."+(++row).ToString(CultureInfo.InvariantCulture)+"/"+step.Key;
                    Field(prefix+"step",key,step.Title);
                    Field(prefix+"note",key,step.Note);
                }
            }
        }

        // Pin the actual missing fields so that translating another row cannot conceal a regression.
        static string Fingerprint(IEnumerable<string> lines)
        {
            using(var hash=SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(
                    String.Join("\n",lines.OrderBy(s=>s,StringComparer.Ordinal))))).Replace("-","");
        }
        static int Main(string[] args)
        {
            if(args.Any(s=>s!="--list" && s!="--strict")) return 2;
            Scan("BGEE");
            Scan("BG2EE");
            if(args.Contains("--list")) foreach(string line in Missing) Console.WriteLine(line);
            foreach(var pair in Totals)
            {
                int missing=Missing.Count(s=>s.StartsWith(pair.Key+"\t",StringComparison.Ordinal));
                Console.WriteLine(String.Format(CultureInfo.InvariantCulture,"{0} {1}/{2} ({3:P1}) missing {4}",
                    pair.Key,pair.Value-missing,pair.Value,1.0-(double)missing/pair.Value,missing));
            }
            int total=Totals.Values.Sum();
            string fingerprint=Fingerprint(Missing);
            Console.WriteLine("Translated {0}/{1}, missing {2}. SHA256 {3}",total-Missing.Count,total,Missing.Count,fingerprint);
            foreach(var target in new[]{"BGEE/HELPMINSC/Minsc","BGEE/FINDDYNAHEIR/Dynaheir",
                "BG2EE/DRIZZTFIGHTBODHI/Drizzt","BG2EE/OHN_PLOT/Neera"})
            {
                var parts=target.Split('/');
                var rule=StoryCatalog.Story(parts[0]).Single(r=>r.Key==parts[1]);
                if(!UiLanguage.Matches(rule.Title,parts[2]) || HasHan(English.Text(rule.Description)) ||
                    rule.Choices.Any(c=>HasHan(English.Text(c.Label))))
                {
                    Console.WriteLine("FAIL English search or incomplete rule "+target);
                    return 1;
                }
            }
            if(args.Contains("--strict") && Missing.Count!=0) return 1;
            if(total!=11224 || fingerprint!="D8BE316C5F1E06D76D8A64E4AE377A8960A2391E4F517447DA3BEB5CA8206119")
            {
                Console.WriteLine("FAIL source field count or translation gaps changed. Review --list against the previous revision.");
                return 1;
            }
            Console.WriteLine("PASS English search and translation baseline");
            return 0;
        }
    }
}
