using System;
using System.Linq;

namespace ThreeRealms
{
    // An editorial association by campaign and script, never a conclusion about a saved event.
    internal sealed class NpcPortrait
    {
        internal readonly string Script,Title,Summary,Dialogue,EnglishAlias;
        internal readonly string[] Keys;

        internal static NpcPortrait[] For(string game)
        {
            if(game=="IWDEE") return IwdStory.People;
            if(game=="BGEE") return BgeeNpcProfiles.All.Concat(BgeeStoryPeople.All)
                .Concat(MoreStoryPeople.Siege).Concat(QuestSpeakers.Bgee).ToArray();
            if(game=="BG2EE") return Bg2NpcProfiles.All.Concat(Bg2StoryPeople.All)
                .Concat(MoreStoryPeople.Amn).Concat(QuestSpeakers.Bg2).ToArray();
            return new NpcPortrait[0];
        }

        internal NpcPortrait(string script,string title,string summary,string keys,string dialogue=null,string englishAlias=null)
        {
            Script=script;
            Title=title;
            Summary=summary;
            Dialogue=dialogue;
            EnglishAlias=englishAlias;
            Keys=keys.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
        }
    }
}
