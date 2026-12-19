using System;
using System.Collections.Generic;
using System.Linq;

namespace ThreeRealms
{
    internal static class QuestCoverageChecks
    {
        static void Need(bool ok,string message)
        {
            if(!ok) throw new InvalidOperationException(message);
        }

        static void Coverage(string game,int minimumRules,int minimumProfiles)
        {
            var stories=StoryCatalog.Story(game).ToArray();
            var flows=QuestFlow.For(game);
            var keys=new HashSet<string>(flows.SelectMany(f=>f.Steps).Select(s=>s.Key));
            var missing=stories.Select(r=>r.Key).Except(keys).ToArray();
            Need(stories.Length>=minimumRules && keys.Count==stories.Length && missing.Length==0,
                game+" missing "+missing.Length+" conditions: "+String.Join(", ",missing.Take(8)));
            var people=NpcPortrait.For(game);
            Need(people.Length>=minimumProfiles && people.All(p=>p.Keys.Length>0 && p.Keys.All(keys.Contains)),
                "Profile event does not have a route for "+game);
            Need(stories.Where(r=>r.Related.Any(s=>s.StartsWith(StoryCatalog.Death))).All(r=>keys.Contains(r.Key)),
                "An automatic association has no chart");
            Console.WriteLine("PASS {0}: {1} conditions, {2} profiles, {3} routes, {4} nodes",
                game,keys.Count,people.Length,flows.Length,flows.Sum(f=>f.Steps.Length));
        }

        static int Main()
        {
            try
            {
                Coverage("BGEE",542,228);
                var flows=QuestFlow.For("BGEE");
                var main=flows.Where(f=>f.Book==QuestBook.Main).SelectMany(f=>f.Steps).ToArray();
                var siege=flows.Where(f=>f.Book==QuestBook.Expansion).SelectMany(f=>f.Steps).ToArray();
                Need(main.Any(s=>s.Key=="BD_MENDAS_QUEST_FINISHED") && !siege.Any(s=>s.Key=="BD_MENDAS_QUEST_FINISHED"),
                    "Prefixed base-game condition put into Siege");
                Need(main.Any(s=>s.Key=="CHAPTER" && s.Value==7) && siege.Any(s=>s.Key=="CHAPTER" && s.Value==7) &&
                    !main.Any(s=>s.Key=="CHAPTER" && s.Value>7) && siege.Any(s=>s.Key=="DREAM" && s.Value==7),
                    "Lost the overlapping chapter or confused chapter with dream");
                var rewards=main.Where(s=>s.Key=="HELPGERDE" && s.Value==2 && s.Source=="GERDE.DLG").ToArray();
                Need(rewards.Any(s=>s.Title.Contains("未達五隻") && s.Note.Contains("75")) &&
                    rewards.Any(s=>s.Title.Contains("至少五隻") && s.Title.Contains("不付酬")),
                    "Gerde only pays 75 gold below five kills");
                var shoal=flows.Single(f=>f.Steps.Any(s=>s.Key=="SHOALKIS")).Steps;
                var answers=shoal.Where(s=>s.Key=="SHOALHIT" && s.Value==2 && s.Parent>0).ToArray();
                Need(answers.Length==3 && answers.Any(s=>s.Title.Contains("救援") && shoal[s.Parent-1].Key=="SHOALKIS" && shoal[s.Parent-1].Value==1) &&
                    answers.Any(s=>s.Title.Contains("解釋") && shoal[s.Parent-1].Key=="SHOALKIS" && shoal[s.Parent-1].Value==0) &&
                    answers.Any(s=>s.Title.Contains("敵對") && shoal[s.Parent-1].Key=="SHOALHIT"),"Shoal reply gates");
                var battle=siege.Where(s=>s.Key=="BD_ASHA_DUEL").ToArray();
                Need(battle.Any(s=>s.Source=="BDASHATI.BCS" && s.Value==-1) &&
                    battle.Any(s=>s.Source=="BDASHATI.DLG" && s.Value==3) &&
                    battle.Where(s=>s.Value==1).Select(s=>s.Source).Distinct().Count()>=2,
                    "Lost duel interruption, alternative causes or accepted fight");
                Need(siege.Any(s=>s.Key=="BD_BRIDGEFORT_PLOT" && s.Value==30 && s.Source=="BDBFORT2.DLG" && s.Parent==0) &&
                    siege.Any(s=>s.Key=="BD_BF_ATTACK" && s.Value==9 && s.Parent==0),"Bridgefort without Khalid");
                Need(siege.Any(s=>s.Key=="BD_123_TSOLAK_DEAD" && s.Source=="BD0115.BCS" && s.Note.Contains("檢查")) &&
                    StoryCatalog.Story("BGEE").Single(r=>r.Key=="BD_123_TSOLAK_DEAD").Description.Contains("墓穴腳本檢查"),
                    "BD0115 only reads the coffin result");
                foreach(var outcome in new[]{"BD_BRIDGEFORT_SAVED","BD_BRIDGEFORT_SURRENDERED","BD_BRIDGEFORT_SABOTAGED"})
                    Need(siege.Any(s=>s.Key==outcome && s.Value==1 && s.Source=="BD2000.BCS"),outcome);
                Need(siege.Any(s=>s.Key=="BD_SABOTAGED_DRAWBRIDGE" && s.Source=="BDBARGHE.DLG"),
                    "Missing separate drawbridge outcome");
                Need(siege.Any(s=>s.Key=="BD_205_FORGE_VOIDSTONES_ITEM" && s.Value==3 && s.Title.Contains("彈丸")) &&
                    siege.Any(s=>s.Key=="BD_205_FORGE_VOIDSTONES" && s.Value==2),"Product confused with delivery");
                var safana=flows.Single(f=>f.Steps.Any(s=>s.Key=="BD_SAFANA_ROMANCECHECK")).Steps;
                var port=safana.Single(s=>s.Source=="BDPORT01.BCS" && s.Value==3);
                Need(port.Parent>0 && safana[port.Parent-1].Key=="BD_SAFANA_ROMANCEACTIVE" &&
                    safana[port.Parent-1].Value==2 && port.Note.Contains("沃格林") &&
                    port.Note.Contains("死亡"),"Safana port gate requires Dead(voghiln)");
                Need(siege.Any(s=>s.Key=="BD_BRIDGEFORT_PLOT" && s.Value==31 &&
                    s.Note.Contains("請戰") && s.Note.Contains("撤退")),"Alternative bridge timer and retreat paths");
                Need(main.Any(s=>s.Key=="HELPRAMAZITH" && s.Value==5 && s.Parent==0 &&
                    s.Title.Contains("死亡或離場")),"Ramazith hostility also accepts death");
                Console.WriteLine("PASS BGEE independent chapter, duel, bridge, forge and alternate branches");
                return 0;
            }
            catch(Exception error) { Console.Error.WriteLine(error.Message); return 1; }
        }
    }
}
