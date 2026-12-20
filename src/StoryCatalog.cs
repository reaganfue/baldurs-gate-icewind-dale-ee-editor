using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace ThreeRealms
{
    internal static class StoryCatalog
    {
        internal const string Death = "SPRITE_IS_DEAD";
        internal const string GraveyardDrizzt = Death + "C6DRIZZ2";
        static readonly StoryChoice[] DeathChoices = {
            new StoryChoice(0,"死亡計數為零"), new StoryChoice(1,"記錄一次死亡")
        };
        static readonly StoryChoice[] ItemChoices = {
            new StoryChoice(0,"開場標記為零"), new StoryChoice(1,"開場標記已設立")
        };

        [DllImport("kernel32.dll",CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern int LCMapStringEx(string locale,uint flags,string source,int length,StringBuilder result,
            int capacity,IntPtr version,IntPtr reserved,IntPtr sortHandle);

        // Search/display conversion only. Never map a script name or the code written to GAM.
        internal static string Traditional(string source)
        {
            if (String.IsNullOrEmpty(source) || source.All(c => c < 128)) return source;
            var buffer = new StringBuilder(source.Length + 1);
            int result = LCMapStringEx("zh-CN",0x04000000,source,-1,buffer,buffer.Capacity,
                IntPtr.Zero,IntPtr.Zero,IntPtr.Zero);
            return result > 0 ? buffer.ToString() : source;
        }
        internal static string Query(string value)
        {
            return Traditional(value.Trim()).Replace("崔斯特瑞姆","崔斯特").Replace("妮拉","涅拉");
        }
        internal static string[] MissingSources(StoryRule rule,WorldReferences index)
        {
            if (index == null) return null;
            var listed = rule.Sources.Split('、').Where(file => file.EndsWith(".BCS",StringComparison.OrdinalIgnoreCase) ||
                file.EndsWith(".DLG",StringComparison.OrdinalIgnoreCase)).ToArray();
            if (listed.Length == 0) return null;
            return listed.Except(index.Sources(rule.Key),StringComparer.OrdinalIgnoreCase).ToArray();
        }

        // These flags can coexist in saves. Report their actual values without resolving branches for the player.
        internal sealed class Branches
        {
            internal readonly int Value;
            internal readonly string Title, Note;
            internal readonly string[] Keys;
            internal Branches(int value,string title,string note,string keys)
            {
                Value = value;
                Title = title;
                Note = note;
                Keys = keys.Split(' ');
            }
        }
        static readonly Branches[] Checks = {
            new Branches(1,"效力對象｜艾朗與芭荻","兩方的效力標記都會是 1","WORKINGFORARAN WORKINGFORBODHI"),
            new Branches(1,"阿諾門｜騎士團受封結果","受封與落選標記都會是 1","ANOMENISKNIGHT ANOMENISNOTKNIGHT"),
            new Branches(1,"瑪茲與戈爾夫｜決鬥勝方","瑪茲與戈爾夫都標記為決鬥勝方","MAZZYWONFIGHT GORFWONFIGHT"),
            new Branches(1,"橋頭堡｜守住與投降","守住與投降標記都會是 1","BD_BRIDGEFORT_SAVED BD_BRIDGEFORT_SURRENDERED"),
            new Branches(1,"斯瑞克斯｜謎題結果","答對及錯答或拒答的標記都會是 1","BD_THRIX_RIDDLE_WON BD_THRIX_RIDDLE_LOST"),
            new Branches(1,"斯瑞克斯｜靈魂賭注","主角和同伴的靈魂都標記為賭注","BD_THRIX_SACRIFICE_SELF BD_THRIX_SACRIFICE_COMPANION"),
            new Branches(2,"二代｜已確認的感情關係","有多段確認關係的標記","AERIEROMANCEACTIVE JAHEIRAROMANCEACTIVE VICONIAROMANCEACTIVE ANOMENROMANCEACTIVE NEERAROMANCEACTIVE DORNROMANCEACTIVE RASAADROMANCEACTIVE HEXXATROMANCEACTIVE"),
            new Branches(2,"龍矛圍城｜繼續的感情關係","有多段繼續關係的標記","BD_CORWIN_ROMANCEACTIVE BD_DORN_ROMANCEACTIVE BD_GLINT_ROMANCEACTIVE BD_NEERA_ROMANCEACTIVE BD_RASAAD_ROMANCEACTIVE BD_SAFANA_ROMANCEACTIVE BD_VOGHILN_ROMANCEACTIVE")
        };
        internal static IEnumerable<Branches> BranchGroups(StoryRule[] rules)
        {
            var keys=new HashSet<string>(rules.Select(r=>r.Key),StringComparer.OrdinalIgnoreCase);
            return Checks.Where(g=>g.Keys.All(keys.Contains));
        }
        internal static IEnumerable<string> RelatedKeys(StoryRule rule)
        {
            var group = Checks.FirstOrDefault(g => g.Keys.Contains(rule.Key));
            if (group == null) return rule.Related;
            return rule.Related.Union(group.Keys.Where(k => k != rule.Key),StringComparer.OrdinalIgnoreCase);
        }
        internal static string Overlap(string name,int? next,GlobalVariables variables,
            IDictionary<string,int> proposed = null)
        {
            var group = Checks.FirstOrDefault(g => g.Value == next && g.Keys.Contains(name,StringComparer.OrdinalIgnoreCase));
            if (group == null) return null;
            foreach (string key in group.Keys)
            {
                if (String.Equals(key,name,StringComparison.OrdinalIgnoreCase)) continue;
                int value;
                if (proposed != null && proposed.TryGetValue(key,out value))
                {
                    if (value == next) return group.Note;
                    continue;
                }
                var row = variables.Find(key);
                if (row != null && row.ReadOnlyReason == null && row.Value == next) return group.Note;
            }
            return null;
        }
        static StoryRule Chapter(bool first)
        {
            var chapters = new List<StoryChoice>();
            if (first) chapters.Add(new StoryChoice(0,"序章"));
            for (int n = 1; n <= (first ? 13 : 10); n++)
                chapters.Add(new StoryChoice(n,(n <= 7 ? "主篇" : first ? "龍矛圍城" : "巴爾王座") + "  ·  第 " + n + " 章"));
            return new StoryRule("CHAPTER","世界與章節","目前章節",
                "只設定章節條件。地圖、主線、日誌及陣營不會自動推進。跨篇章改值可能令事件停住。" +
                (first ? "龍矛序幕也可能沿用第 7 章。黑坑存檔另有特殊值。" : "第 8 至 10 章屬於巴爾王座。"),
                first ? "FAMIL1.DLG、BD1000.BCS、BD0104.BCS" : "FAMIL1.DLG、FAMIL125.DLG、AR4000.BCS、AR5500.BCS、CUT248A.BCS",
                "BD_CHAPTER_SAVE DREAM",chapters.ToArray());
        }
        internal static IEnumerable<StoryRule> Story(string id)
        {
            if (id == "IWDEE")
            {
                foreach(var rule in IwdStory.Rules) yield return rule;
                yield break;
            }
            if (id != "BGEE" && id != "BG2EE") yield break;
            bool first = id == "BGEE";
            yield return Chapter(first);
            foreach (var rule in first ? BgeeStory.Rules : Bg2Story.Rules) yield return rule;
            if (first)
            {
                yield return new StoryRule("DREAM","世界與章節","主角的夢境紀錄",
                    "列出一代自然存檔與龍矛開場可見的值。改值不會播放夢境或調整已獲得的能力。",
                    "一代序章與通關存檔、BDINTRO.BCS","CHAPTER",
                    new StoryChoice(-1,"序章存檔的初值"),new StoryChoice(5,"通關樣本紀錄"),new StoryChoice(7,"龍矛開場指定值"));
                yield return new StoryRule("BD_HAVE_SOD","跨代相關","龍矛圍城・來源紀錄",
                    "龍矛世界腳本會在條件符合時把 0 設為 1。二代有獨立的開場物品檢查。",
                    "BDBALDUR.BCS、VARIMPRT.2DA","CHAPTER",new StoryChoice(0,"來源標記為零"),new StoryChoice(1,"有龍矛來源標記"));
            }
            else
            {
                yield return new StoryRule("BG1DRIZZTITEM","跨代相關","崔斯特・二代重逢條件",
                    "二代開場依隊伍持有的冰亡、閃光或秘銀鎖子甲，可能將 0 重新設成 1。相關死亡計數只查目前二代存檔，無法證明一代的擊殺者。改值不會重播已結束的對話。",
                    "AR0602.BCS、C6DRIZZ1.DLG",
                    "DRIZZTENCOUNTER DRIZZTFIGHTBODHI ATTACKEDDRIZZT SPRITE_IS_DEADDRIZZT SPRITE_IS_DEADC6DRIZZ2",
                    new StoryChoice(0,"未標記持有裝備"),new StoryChoice(1,"標記持有裝備"));
                foreach (var item in ImportItem.Rules.Skip(3))
                {
                    bool pantaloons = item.Code == "MISC47";
                    yield return new StoryRule(item.Variable,"跨代相關",item.Name + "・" + item.Code,
                        pantaloons ? "二代開場另檢查物品 " + item.Code + "。設定標記不會移入物品，也無法證明已領取獎勵。" :
                            item.Route,
                        pantaloons ? "AR0602.BCS" : "BDSODIMP.BCS、" + item.Followup,pantaloons ? "" : "BD_HAVE_SOD",ItemChoices);
                }
            }
        }

        internal static IEnumerable<StoryRule> Npcs(string game, SaveData data,ResourceCatalog catalog,GlobalVariables comparison)
        {
            if(game=="IWDEE")
            {
                foreach(var person in IwdStory.Npcs()) yield return person;
                yield break;
            }
            var related = Story(game).SelectMany(rule=>rule.Related
                .Where(key=>key.StartsWith(Death,StringComparison.OrdinalIgnoreCase) && key.Length>Death.Length)
                .Select(key=>new { Script=key.Substring(Death.Length),rule.Key }))
                .ToLookup(link=>link.Script,link=>link.Key,StringComparer.OrdinalIgnoreCase);
            var scripts = new HashSet<string>(related.Select(g=>g.Key),StringComparer.OrdinalIgnoreCase);
            var portraits=NpcPortrait.For(game).ToDictionary(p=>p.Script,StringComparer.OrdinalIgnoreCase);
            scripts.UnionWith(portraits.Keys);
            var entries = data.Globals.Entries;
            if (comparison != null) entries = entries.Concat(comparison.Entries);
            foreach (var row in entries)
                if (row.Name.StartsWith(Death,StringComparison.OrdinalIgnoreCase) && row.Name.Length > Death.Length)
                    scripts.Add(row.Name.Substring(Death.Length));
            if (catalog != null) scripts.UnionWith(catalog.CreatureScripts);

            foreach (string script in scripts.OrderBy(s => s,StringComparer.OrdinalIgnoreCase))
            {
                string id = script.ToUpperInvariant();
                var names = catalog == null ? new string[0] : catalog.CreatureNames(script);
                NpcPortrait portrait;
                portraits.TryGetValue(id,out portrait);
                string title = names.Length != 0 ? Traditional(String.Join("／",names)) :
                    id == "DRIZZT" ? "崔斯特" : portrait!=null ? portrait.Title : script;
                string note = names.Length > 1 ? "多個名稱共用此代號，改動會影響同一筆計數。" :
                    "同代號可能有多個個體。";
                if (id == "DRIZZT") note += "二代重逢另查裝備標記，請見「跨代繼承」。";
                if (game == "BG2EE" && id == "C6DRIZZ2")
                {
                    title = (names.Length == 0 ? "崔斯特" : title) + "・墓園";
                    note = "原版 C6DRIZZ2.CRE 和 C6DRIZZ3.CRE 共用此計數。芭荻巢穴的 AR0809.BCS 查的是 C6DRIZZ2，與 DRIZZT 分開記錄。";
                }
                yield return new StoryRule(Death + id,"NPC 與生死",title,
                    "只調整死亡計數，無法據此確定擊殺者或目前是否存活。設為 0 不會復活角色。" + note,
                    names.Length > 0 ? "圖鑑 CRE 的死亡代號 " + id : related.Contains(id) ?
                        "相關劇情的死亡代號 " + id : portrait!=null ? "人物專題的死亡代號 " + id : "存檔中的腳本代號 " + id,
                    String.Join(" ",related[id]),
                    DeathChoices);
            }
        }
    }
}
