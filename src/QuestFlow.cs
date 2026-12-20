using System;
using System.Linq;

namespace ThreeRealms
{
    // Parent is a one-based position within this route (0 starts a new strand).
    // It groups evidence for reading, never implies automatic progression or a write.
    internal sealed class QuestStep
    {
        internal readonly int Parent, Reply, Journal;
        internal readonly int? Value;
        internal readonly string Kind,Title,Key,Source,Note;
        internal QuestStep(int parent,string kind,string title,string key,int? value,string source,string note,int reply=-1,int journal=-1)
        {
            Parent=parent;
            Reply=reply;Journal=journal;
            Kind=kind;
            Title=title;
            Key=key;
            Value=value;
            Source=source;
            Note=note;
        }
    }

    internal enum QuestBook { Main, Expansion, Both, Trials }

    internal sealed class QuestFlow
    {
        internal readonly string Title,Summary;
        internal readonly QuestStep[] Steps;
        internal readonly QuestBook Book;
        internal QuestFlow(string title,string summary,params QuestStep[] steps)
            : this(QuestBook.Main,title,summary,steps) {}
        internal QuestFlow(QuestBook book,string title,string summary,params QuestStep[] steps)
        {
            Book=book;
            Title=title;
            Summary=summary;
            Steps=steps;
        }
        internal static QuestFlow[] For(string game)
        {
            if(game=="IWDEE") return IwdStory.Maps;
            if(game=="BGEE") return BgeeQuestFlows.All.Concat(BgeeAdventureFlows.All)
                .Concat(CampaignAdventureFlows.Siege).Concat(SwordCoastStory.All).Concat(SwordCoastJourneys.All)
                .Concat(SiegeStories.All).Concat(SiegeFronts.All).OrderBy(f=>f.Book==QuestBook.Expansion).ToArray();
            if(game=="BG2EE") return Bg2QuestFlows.All.Concat(Bg2AdventureFlows.All)
                .Concat(CampaignAdventureFlows.Throne).Concat(AmnTransitions.All)
                .Concat(AmnCompanions.All).Concat(AmnJourneys.All).Concat(ThroneAndRefuge.All)
                .OrderBy(f=>f.Book==QuestBook.Expansion).ToArray();
            return new QuestFlow[0];
        }
        internal bool Shared(QuestStep step)
        {
            return step.Value.HasValue && Steps.Any(s=>s!=step && s.Key==step.Key && s.Value==step.Value);
        }
        public override string ToString() { return Title; }
    }

    internal static class StoryValues
    {
        internal static string Describe(StoryRule rule,GlobalVariable row,bool original=false)
        {
            if(row==null) return "未記錄";
            if(row.ReadOnlyReason!=null) return "無法判讀　"+row.ReadOnlyReason;
            if(!original && !row.Value.HasValue && row.Changed) return "待刪除";
            return rule.Describe(original ? row.Original : row.Value);
        }
        internal static string Compare(StoryRule rule,GlobalVariables current,GlobalVariables other,GlobalVariables draft=null)
        {
            var row=current.Find(rule.Key);
            return "已存　"+Describe(rule,row,true)+"\r\n草稿　"+Describe(rule,draft==null ? row : draft.Find(rule.Key))+
                "\r\n對照　"+(other==null ? "未選對照" : Describe(rule,other.Find(rule.Key)));
        }
    }
}
