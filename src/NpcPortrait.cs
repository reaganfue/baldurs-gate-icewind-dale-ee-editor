using System;

namespace ThreeRealms
{
    // An editorial association by campaign and script, never a conclusion about a saved event.
    internal sealed class NpcPortrait
    {
        internal readonly string Script,Title,Summary;
        internal readonly string[] Keys;

        internal static NpcPortrait[] For(string game)
        {
            return game=="BGEE" ? BgeeNpcProfiles.All : game=="BG2EE" ? Bg2NpcProfiles.All : new NpcPortrait[0];
        }

        internal NpcPortrait(string script,string title,string summary,string keys)
        {
            Script=script;
            Title=title;
            Summary=summary;
            Keys=keys.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
        }
    }
}
