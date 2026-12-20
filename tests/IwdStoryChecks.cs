using System;
using System.Linq;
using System.IO;
using System.Text.RegularExpressions;

namespace ThreeRealms
{
    internal static class IwdStoryChecks
    {
        static void Need(bool ok,string message)
        {
            if(!ok) throw new InvalidDataException(message);
        }

        static readonly UiLanguage english=new UiLanguage("en"), chinese=new UiLanguage();
        static int translated;

        static bool Bilingual(string text,string translation)
        {
            return !String.IsNullOrWhiteSpace(text) && !String.IsNullOrWhiteSpace(translation) &&
                Regex.IsMatch(text,@"[\u3400-\u9fff]") && !Regex.IsMatch(translation,@"[\u3400-\u9fff]") &&
                Regex.IsMatch(translation,"[a-zA-Z]");
        }

        static void Check(params string[] fields)
        {
            foreach(string text in fields)
            {
                string translation=english.Text(text);
                Need(Bilingual(text,translation) && chinese.Text(text)==text,"Missing translation: "+text);
                translated++;
            }
        }

        static void Evidence(string text)
        {
            if(String.IsNullOrEmpty(text)) return;
            Need(!Regex.IsMatch(text,@"[\u3400-\u9fff]"),"Untranslated source hint: "+text);
        }

        static int Main(string[] args)
        {
            try
            {
                const string game="IWDEE";
                var stories=StoryCatalog.Story(game).ToDictionary(r=>r.Key,StringComparer.OrdinalIgnoreCase);
                var portraits=NpcPortrait.For(game);
                var flows=QuestFlow.For(game);
                var steps=flows.SelectMany(f=>f.Steps).ToArray();
                Need(stories.ContainsKey("Caravan_Quest") && stories.ContainsKey("OpenDornsDeep") &&
                    stories.ContainsKey("MASTER_QUEST"),"Missing Easthaven, Dorn's Deep or Trials");
                Need(flows.Select(f=>f.Book).Distinct().Count()==3 && flows.All(f=>f.Book!=QuestBook.Both),"Campaigns mixed");
                foreach(string actor in new[]{"LARREL","HJOLLDER","HOBART"})
                    Need(portraits.Any(p=>p.Script==actor),"Missing "+actor);
                var catalog=ResourceCatalog.Open(args[0],"en_US");
                var index=WorldReferences.Load(args[0],"en_US");
                Need(!index.Incomplete,"Incomplete index");
                foreach(var rule in stories.Values)
                {
                    Need(rule.GuideOnly && StoryCatalog.MissingSources(rule,index).Length==0,rule.Key+" write or missing source");
                    Check(rule.Title,rule.Description,rule.Category);
                    Need(UiLanguage.Matches(rule.Title,english.Text(rule.Title)) &&
                        UiLanguage.Matches(rule.Title,StoryCatalog.Query(rule.Title)),rule.Title+" search");
                    foreach(var c in rule.Choices)
                    {
                        Check(c.Label);
                        Need(steps.Any(s=>s.Key==rule.Key && s.Value==c.Value),"Unmapped "+rule.Key+"="+c.Value);
                    }
                }
                int locations=0;
                foreach(var flow in flows)
                {
                    Check(flow.Title,flow.Summary);
                    Need(UiLanguage.Matches(flow.Title,StoryCatalog.Query(flow.Title)),flow.Title+" search");
                    string category=flow.Book==QuestBook.Main ? IwdStory.Main :
                        flow.Book==QuestBook.Expansion ? IwdStory.Winter : IwdStory.Trials;
                    Check(category);
                    Need(flow.Steps.Length>=2,"Empty path "+flow.Title);
                    for(int i=0;i<flow.Steps.Length;i++)
                    {
                        var s=flow.Steps[i];
                        var rule=stories[s.Key];
                        Check(s.Title,s.Kind,s.Note);
                        if(s.Key.EndsWith("_visited",StringComparison.OrdinalIgnoreCase))
                            Need(s.Title.StartsWith("抵達") && english.Text(s.Title).StartsWith("Arrival"),
                                "Area visit cannot prove an action: "+s.Key);
                        Need(rule.Category==category && s.Parent>=0 && s.Parent<=i && rule.Choices.Any(c=>c.Value==s.Value) &&
                            rule.Sources.Split('、').Contains(s.Source),"Bad path "+s.Key);
                        Need(index.Details(s.Key).Any(r=>r.Source==s.Source &&
                            (r.Kind=="寫入" && r.Value==s.Value || r.Evaluate(s.Value)==true)),
                            "Unverified "+s.Key+"="+s.Value+" at "+s.Source);
                        var sources=BranchEvidence.Locate(index,s.Key,s.Source,s.Value);
                        Need(sources.Any(p=>p.Exact),"No matching diagnosis source for "+s.Key);
                        foreach(var p in sources.Concat(BranchEvidence.ForValue(index,s.Key,s.Value.Value,true))
                            .Concat(BranchEvidence.ForValue(index,s.Key,s.Value.Value,false)))
                        {
                            locations++;
                            Evidence(english.Evidence(p.Label));
                            Evidence(english.Evidence(p.Hint));
                            Evidence(p.Incoming(index,english.Evidence));
                            foreach(var c in p.Conditions) Evidence(english.Evidence(c.Instruction.Expression));
                            foreach(var a in p.Actions) Evidence(english.Evidence(a.Instruction.Expression));
                        }
                    }
                }
                Need(portraits.Select(p=>p.Script).Distinct(StringComparer.OrdinalIgnoreCase).Count()==portraits.Length,"Duplicate script");
                foreach(var p in portraits)
                {
                    Check(p.Title,p.Summary);
                    Need(UiLanguage.Matches(p.Title,StoryCatalog.Query(p.Title)) &&
                        UiLanguage.Matches(p.Title,StoryCatalog.Query(p.EnglishAlias)),p.Script+" name search");
                    Need(catalog.CreatureScripts.Contains(p.Script,StringComparer.OrdinalIgnoreCase) &&
                        p.Keys.Length>0 && p.Keys.All(k=>steps.Any(s=>s.Key==k)) &&
                        english.Text(p.Title)==p.EnglishAlias,"Invalid NPC "+p.Script);
                }
                foreach(var text in IwdStory.English)
                    Need(english.Text(text.Key)==text.Value,"Conflicting translation "+text.Key);
                Console.WriteLine("Checked {0} source displays, {1} distinct IWDEE translations",locations,IwdStory.English.Count);
                foreach(string other in new[]{"BGEE","BG2EE"})
                    Need(!StoryCatalog.Story(other).Any(r=>stories.ContainsKey(r.Key)),"Shared key "+other);
                Need(!Bilingual("原文","原文") && !Bilingual("名","Name 漏") && !Bilingual("名",""),"Coverage false negative");
                foreach(var group in flows.GroupBy(f=>f.Book))
                {
                    var nodes=group.SelectMany(f=>f.Steps).ToArray();
                    Console.WriteLine("{0}: {1} stories, {2} NPCs, {3} maps, {4} steps",group.Key,
                        nodes.Select(s=>s.Key).Distinct().Count(),portraits.Count(p=>nodes.Any(s=>p.Keys.Contains(s.Key))),
                        group.Count(),nodes.Length);
                }
                Console.WriteLine("PASS IWDEE {0} stories, {1} NPCs, {2} maps, {3} steps, {4} bilingual fields",
                    stories.Count,portraits.Length,flows.Length,steps.Length,translated);
                return 0;
            }
            catch(Exception ex) {Console.Error.WriteLine(ex); return 1;}
        }
    }
}
