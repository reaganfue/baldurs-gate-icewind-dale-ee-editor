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
                    Field(prefix+"kind",key,step.Kind);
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
        // Follow the same rule links as the quest map, including read-only stages.
        static bool QuestText(string game)
        {
            var titles=game=="BGEE" ? new[]{
                "披風森林｜撤離與淹沒礦坑",
                "伊爾坦｜查鐵王座及前往燭堡",
                "燭堡序章｜葛立安的出發話題",
                "那西凱礦坑｜從鎮長、入口到木拉",
                "公爵宮殿到地下神殿｜沙洛佛克的對決",
                "涅拉｜初遇解圍與隊中請求",
                "涅拉｜阿多伊與洞穴中的紅袍法師",
                "涅拉｜旅途中的戀愛對話",
                "拉薩德｜那西凱初遇與暗月線索",
                "拉薩德與加麥茲｜對質與山地收尾",
                "拉薩德｜月影、索雷姆與兄弟的私人話題",
                "龍矛｜離開一代主線後的龍矛開場",
                "龍矛｜凱拉與拜萊菲特的最後抉擇",
                "龍矛｜明斯克和戴娜黑的再會",
                "龍矛｜科溫的同行與戀愛對話",
                "龍矛｜格林特的戀愛資格與回答",
                "龍矛｜涅拉的戀愛資格與回答",
                "龍矛｜拉薩德的戀愛資格與回答",
                "龍矛｜莎法娜的戀愛資格與回答",
                "龍矛｜沃格林的戀愛資格與回答",
                "龍矛｜維康妮亞的戀愛對話與抉擇"
            } : new[]{
                "觀察者堡壘｜深淵魔王與奧德倫",
                "救援愛蒙｜影賊或芭荻",
                "阿諾門｜騎士團審判",
                "艾黎｜馬戲團與奎里的回訪",
                "賈希拉｜普羅耶的詛咒",
                "賈希拉｜豎琴手召見與特明斯艾爾",
                "艾德溫｜耐色之卷與迪加丹",
                "布林羅島｜見海盜首領與法術要塞",
                "艾黎｜戀愛資格與關係",
                "賈希拉｜戀愛資格與豎琴手事件",
                "維康妮亞｜暫別、名聲與戀愛",
                "阿諾門｜受審前後的戀愛對話",
                "海爾達利與艾黎｜兩位同伴的感情",
                "明斯克與艾黎｜守護的約定",
                "涅拉｜一代回憶與二代重逢",
                "涅拉｜安姆關係與避難所話題",
                "拉薩德｜一代戀愛的重逢",
                "拉薩德｜感情進展與傾訴",
                "多恩｜一代的熟識與安姆的感情",
                "多恩｜騎士團、特普芬與庇護者",
                "赫克塞特｜安姆的戀愛對話",
                "芭荻｜被擄戀人的墓室救援",
                "地獄終局｜五滴巴爾之淚與艾瑞尼卡斯決戰",
                "巴爾王座｜沙洛佛克的復活提案",
                "巴爾王座｜熾天神侍會談與最終選擇",
                "巴爾王座｜從開場到最終過場"
            };
            var flows=QuestFlow.For(game);
            var rules=StoryCatalog.Story(game).ToDictionary(r=>r.Key,StringComparer.OrdinalIgnoreCase);
            // Keep the earlier landmark checks and cover every other path, including shared rules.
            foreach(string title in titles) flows.Single(f=>f.Title==title);
            var gaps=new List<string>();
            foreach(var flow in flows)
            {
                string title=flow.Title;
                var fields=new List<string>{flow.Title,flow.Summary};
                foreach(var step in flow.Steps)
                {
                    var rule=rules[step.Key];
                    fields.AddRange(new[]{step.Title,step.Note,step.Kind,rule.Title,rule.Description});
                    fields.AddRange(rule.Choices.Select(c=>c.Label));
                }
                foreach(string source in fields)
                    if(String.IsNullOrWhiteSpace(English.Text(source)) || HasHan(English.Text(source)))
                        gaps.Add(title+" / "+source);
            }
            if(gaps.Count!=0) Console.WriteLine("FAIL {0} incomplete quest fields {1}, first {2}",game,gaps.Count,gaps.First());
            else Console.WriteLine("PASS {0} complete English quest paths {1}",game,flows.Length);
            return gaps.Count==0;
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
            bool complete=QuestText("BGEE") & QuestText("BG2EE");
            if(!complete) return 1;
            var first=StoryCatalog.Story("BGEE").ToDictionary(r=>r.Key);
            var second=StoryCatalog.Story("BG2EE").ToDictionary(r=>r.Key);
            if(!English.Text(first["NEERA_ROMANCE"].Description).Contains("deferred") ||
                !English.Text(first["NEERA_ROMANCE"].Label(-1)).Contains("stopped") ||
                !English.Text(first["SAREVOKBEHAVIOR"].Label(10)).ToLowerInvariant().Contains("execution") ||
                !English.Text(second["DORN_ROMANCE_2"].Description).Contains("GLOBAL"))
            {
                Console.WriteLine("FAIL Neera delay vs termination, palace outcome or Dorn scope");
                return 1;
            }
            foreach(string companion in new[]{"AERIE","JAHEIRA","VICONIA","ANOMEN"})
            {
                var romance=second[companion+"ROMANCEACTIVE"];
                if(!English.Text(second[companion+"MATCH"].Title).Contains("eligibility") ||
                    !English.Text(romance.Label(2)).Contains("Commitment") ||
                    !English.Text(romance.Label(3)).Contains("ended"))
                {
                    Console.WriteLine("FAIL romance eligibility or relationship status "+companion);
                    return 1;
                }
            }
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
            foreach(string game in new[]{"BGEE","BG2EE"})
            {
                var profiles=NpcPortrait.For(game);
                foreach(var p in profiles)
                {
                    string bio=English.Text(p.Summary);
                    if(String.IsNullOrWhiteSpace(bio) || HasHan(bio))
                    {
                        Console.WriteLine("FAIL incomplete profile "+game+"/"+p.Script);
                        return 1;
                    }
                }
                var sarevok=profiles.Single(p=>p.Script=="SAREVOK");
                if(!English.Text(sarevok.Summary).Contains(game=="BGEE" ? "Ducal Palace" : "Pocket Plane"))
                {
                    Console.WriteLine("FAIL cross-game profile "+game);
                    return 1;
                }
            }
            if(args.Contains("--strict") && Missing.Count!=0) return 1;
            var brage=first["BRAGERIDDLE"];
            if(!UiLanguage.Matches(brage.Title,"Brage") || !UiLanguage.Matches(brage.Title,"布雷吉") ||
                !English.Text(brage.Description).Contains("death") || !English.Text(brage.Label(1)).Contains("Correct") ||
                !English.Text(brage.Label(3)).Contains("hostile") ||
                !English.Text(second["BD_SOD_IMPORT_10"].Title).Contains("Buckler of the Fist +2"))
            {
                Console.WriteLine("FAIL bilingual search, Brage outcomes or imported item name");
                return 1;
            }
            // Enforce zero missing fields even without --strict.
            // IWDEE checks its own catalog in IwdStoryChecks.
            if(total!=13467 || Missing.Count!=0 || English.Text("死亡計數為零")!="Death count is zero" ||
                fingerprint!="E3B0C44298FC1C149AFBF4C8996FB92427AE41E4649B934CA495991B7852B855")
            {
                Console.WriteLine("FAIL source field count or translation gaps changed. Review --list against the previous revision.");
                return 1;
            }
            Console.WriteLine("PASS English search and translation baseline");
            return 0;
        }
    }
}
