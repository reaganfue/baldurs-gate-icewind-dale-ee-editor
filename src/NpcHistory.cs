using System;
using System.Collections.Generic;
using System.Linq;

namespace ThreeRealms
{
    // One page per exact death code. Never combine similarly named creatures.
    internal sealed class NpcHistory
    {
        internal readonly StoryRule Person;
        internal readonly NpcPortrait Portrait;
        internal readonly StoryRule[] Records;
        internal readonly string Script,Name;
        internal readonly bool Recorded,Pending,Different;

        static IEnumerable<string> Events(StoryRule person,NpcPortrait portrait)
        {
            var keys=portrait==null ? person.Related : portrait.Keys.Concat(person.Related);
            return keys.Distinct(StringComparer.OrdinalIgnoreCase);
        }

        internal static Dictionary<string,List<string>> PeopleByEvent(StoryRule[] people,NpcPortrait[] portraits)
        {
            var bios=portraits.ToDictionary(p=>StoryCatalog.Death+p.Script,StringComparer.OrdinalIgnoreCase);
            var links=new Dictionary<string,List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach(var person in people)
            {
                NpcPortrait bio;
                bios.TryGetValue(person.Key,out bio);
                foreach(string key in Events(person,bio))
                {
                    List<string> scripts;
                    if(!links.TryGetValue(key,out scripts)) links[key]=scripts=new List<string>();
                    scripts.Add(person.Key.Substring(StoryCatalog.Death.Length));
                }
            }
            return links;
        }

        internal static NpcHistory[] For(StoryRule[] people,StoryRule[] rules,NpcPortrait[] portraits,
            GlobalVariables local,GlobalVariables other)
        {
            var byKey=rules.ToDictionary(r=>r.Key,StringComparer.OrdinalIgnoreCase);
            var byScript=portraits.ToDictionary(p=>p.Script,StringComparer.OrdinalIgnoreCase);
            return people.Select(person=>{
                NpcPortrait bio;
                byScript.TryGetValue(person.Key.Substring(StoryCatalog.Death.Length),out bio);
                return new NpcHistory(person,bio,byKey,local,other);
            }).OrderByDescending(p=>p.Portrait!=null).ThenByDescending(p=>p.Records.Length>1)
                .ThenByDescending(p=>p.Recorded).ThenBy(p=>p.Script,StringComparer.OrdinalIgnoreCase).ToArray();
        }

        NpcHistory(StoryRule person,NpcPortrait portrait,Dictionary<string,StoryRule> rules,
            GlobalVariables local,GlobalVariables other)
        {
            Person=person;
            Portrait=portrait;
            Script=person.Key.Substring(StoryCatalog.Death.Length);
            Name=portrait==null ? person.Title : portrait.Title;
            Records=new[]{person}.Concat(Events(person,portrait)
                .Where(rules.ContainsKey).Select(k=>rules[k])).ToArray();
            foreach(var rule in Records)
            {
                var entry=local.Find(rule.Key);
                Recorded|=entry!=null && entry.Value.HasValue;
                Pending|=entry!=null && entry.Changed;
                Different|=other!=null && WorldEntry.Different(entry,other.Find(rule.Key));
            }
        }

        internal string Association(StoryRule rule,Func<string,string> text)
        {
            if(rule==Person) return text("死亡計數")+"　"+Script;
            bool selected=Portrait!=null && Portrait.Keys.Contains(rule.Key,StringComparer.OrdinalIgnoreCase);
            bool linked=Person.Related.Contains(rule.Key,StringComparer.OrdinalIgnoreCase);
            string origin=selected ? text("人物專題") : "";
            if(selected && Portrait.Dialogue!=null) origin+="　·　"+text("角色對話")+" "+Portrait.Dialogue;
            return origin+(selected && linked ? text("、") : "")+
                (linked ? text("劇情頁相關紀錄") : "")+"　·　"+text(rule.Category);
        }

        internal int MatchIndex(string text,Func<string,string> translation)
        {
            Func<string,bool> contains=s=>s.IndexOf(text,StringComparison.OrdinalIgnoreCase)>=0 ||
                translation(s).IndexOf(text,StringComparison.OrdinalIgnoreCase)>=0;
            if(text.Length==0 || contains(Name) || contains(Person.Title) ||
                (Portrait!=null && Portrait.EnglishAlias!=null && contains(Portrait.EnglishAlias)) ||
                Person.Key.IndexOf(text,StringComparison.OrdinalIgnoreCase)>=0) return 0;
            int exact=Array.FindIndex(Records,r=>String.Equals(r.Key,text,StringComparison.OrdinalIgnoreCase) ||
                String.Equals(r.Title,text,StringComparison.OrdinalIgnoreCase) ||
                String.Equals(translation(r.Title),text,StringComparison.OrdinalIgnoreCase));
            if(exact>=0) return exact;
            return Array.FindIndex(Records,r=>r.Key.IndexOf(text,StringComparison.OrdinalIgnoreCase)>=0 ||
                contains(r.Title));
        }

        public override string ToString()
        {
            return Name+"　"+Script;
        }
    }
}
