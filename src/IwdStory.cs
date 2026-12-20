using System;
using System.Collections.Generic;
using System.Linq;

namespace ThreeRealms
{
    // The three campaigns share a GAM format. Keep their reading lists separate from BG edits.
    internal static partial class IwdStory
    {
        internal const string Main="冰風之谷本篇", Winter="寒冬之心", Trials="誘惑大師的試煉";
        internal static readonly Dictionary<string,string> English=new Dictionary<string,string>();
        static readonly List<StoryRule> rules=new List<StoryRule>();
        static readonly List<NpcPortrait> people=new List<NpcPortrait>();
        static readonly List<QuestFlow> maps=new List<QuestFlow>();
        static string campaign;

        static IwdStory()
        {
            campaign=T(Main,"Icewind Dale");
            AddDale();
            AddDeep();
            AddDaleJourneys();
            AddDaleEncounters();
            campaign=T(Winter,"Heart of Winter");
            AddWinter();
            AddWinterJourneys();
            AddWinterEncounters();
            campaign=T(Trials,"Trials of the Luremaster");
            AddTrials();
            AddTrialsJourneys();
            AddTrialsEncounters();
        }

        internal static StoryRule[] Rules { get { return rules.ToArray(); } }
        internal static NpcPortrait[] People { get { return people.ToArray(); } }
        internal static QuestFlow[] Maps { get { return maps.ToArray(); } }

        static string T(string zh,string en)
        {
            string previous;
            if(English.TryGetValue(zh,out previous) && previous!=en)
                throw new InvalidOperationException("Ambiguous IWDEE text: "+zh);
            English[zh]=en;
            return zh;
        }

        static StoryChoice C(int value,string zh,string en) { return new StoryChoice(value,T(zh,en)); }
        static void Rule(string key,string title,string description,string sources,params StoryChoice[] choices)
        {
            rules.Add(StoryRule.Guide(key,campaign,title,description,sources,choices));
        }
        static void Flow(QuestBook book,string title,string summary,params QuestStep[] steps)
        {
            maps.Add(new QuestFlow(book,title,summary,steps));
        }
        static QuestStep S(int parent,string key,int value,string source,string zh,string en,string note,string hint,int reply=-1,int journal=-1)
        {
            return new QuestStep(parent,parent==0 ? T("線索起點","Starting clue") : T("後續線索","Follow-up clue"),
                T(zh,en),key,value,source,T(note,hint),reply,journal);
        }
        static void Person(string script,string name,string alias,string zh,string en,string keys,string dialogue)
        {
            people.Add(new NpcPortrait(script,T(name,alias),T(zh,en),keys,dialogue,alias));
        }

        internal static IEnumerable<StoryRule> Npcs()
        {
            // Show an exact counter only if present. Never create a missing one or infer who died.
            foreach(var p in people)
            {
                var related=IwdRelations.All.Where(link=>link.Other(p.Script)!=null).SelectMany(link=>link.Keys)
                    .Except(p.Keys,StringComparer.OrdinalIgnoreCase);
                yield return StoryRule.Guide(StoryCatalog.Death+p.Script,"NPC 與生死",p.Title,p.Summary,
                    p.Script+" · "+p.Dialogue+" (NPC)",String.Join(" ",related),
                    new StoryChoice(0,"死亡計數為零"),new StoryChoice(1,"記錄一次死亡"));
            }
        }
    }
}
