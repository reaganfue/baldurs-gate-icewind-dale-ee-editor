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
            bool first=game=="BGEE";
            string job=first ? "HELPARKION" : "JERMIENJOB";
            string[] events=first ? new[]{"BD_ARKION_QUEST",job} : new[]{job};
            var conflicts=first ? new[]{"ELDOTHFIGHT","DORN_SHARTEEL_FIGHT"} : new[]{"EDWINMINSCFIGHT"};
            var guides=events.Concat(conflicts).ToArray();
            Need(conflicts.All(key=>stories.Any(s=>s.Key==key && s.GuideOnly && s.Category=="同伴與關係")) &&
                !stories.Any(s=>(first ? s.Key=="EDWINMINSCFIGHT" : s.Key=="ELDOTHFIGHT" || s.Key=="DORN_SHARTEEL_FIGHT")),
                "Missing read-only conflict or wrong game "+game);
            var route=flows.SingleOrDefault(f=>f.Steps.Any(s=>s.Key==job));
            Need(route!=null && route.Steps.Select(s=>s.Key).Distinct().SequenceEqual(events) &&
                route.Steps.Select(s=>s.Value.Value).SequenceEqual(first ? new[]{1,0,1} : new[]{1,2,0}) &&
                route.Steps.Select(s=>s.Parent).SequenceEqual(first ? new[]{0,1,2} : new[]{0,1,1}) &&
                route.Steps.All(s=>s.Source==(first ? "ARKION.DLG" : "JUGJER01.DLG")),"Missing guide for "+job);
            Need(!stories.Any(r=>r.Key=="BD_CUTSCENE_BREAKABLE" || r.Key=="ACH_GRANDMASTER" ||
                (first ? r.Key=="JERMIENJOB" : r.Key=="HELPARKION" || r.Key=="BD_ARKION_QUEST")),"Unverified or wrong game");
            var draft=new GlobalVariables(new byte[0],0,0);
            foreach(var rule in stories)
            {
                var entry=new WorldEntry(rule.Key,null,null,true,null);
                if(guides.Contains(rule.Key))
                {
                    var other=new GlobalVariables(new byte[0],0,0);
                    other.Set(rule.Key,1);
                    var comparison=new ComparisonChange(new WorldEntry(rule.Key,null,other.Find(rule.Key),true,null),rule,draft);
                    Need(comparison.Group=="其他變數" && comparison.Blocked==null && comparison.After==1,
                        "Guide changed raw comparison group or permission "+rule.Key);
                }
                foreach(var stage in rule.Choices)
                    Need((new ComparisonChange(entry,rule,draft,stage.Value).Blocked!=null)==guides.Contains(rule.Key),
                        "Manual stage permission changed for "+rule.Key);
            }
            Console.WriteLine("PASS "+job+" guide only, manual stage controls preserved");
            var keys=new HashSet<string>(flows.SelectMany(f=>f.Steps).Select(s=>s.Key));
            var missing=stories.Select(r=>r.Key).Except(keys).ToArray();
            Need(stories.Length>=minimumRules && keys.Count==stories.Length && missing.Length==0,
                game+" missing "+missing.Length+" conditions: "+String.Join(", ",missing.Take(8)));
            var people=NpcPortrait.For(game);
            var pairs=first ? new[]{"SHARTEEL ELDOTH ELDOTHFIGHT","DORN SHARTEEL DORN_SHARTEEL_FIGHT",
                "RASAAD RSGAMAZ GAMAZ_DEFEATED","DORN KRYLL KRYLL_CONV KRYLLDEAD"} :
                new[]{"MINSC EDWIN EDWINMINSCFIGHT"};
            foreach(string pair in pairs)
            {
                var ids=pair.Split(' ');
                var link=NpcRelation.For(game).SingleOrDefault(l=>l.Other(ids[0])==ids[1]);
                Need(link!=null && link.Other(ids[1])==ids[0] && link.Kind==NpcRelation.Conflict &&
                    link.Keys.SequenceEqual(ids.Skip(2)) && ids.Take(2).All(id=>link.Keys.All(
                        people.Single(p=>p.Script==id).Keys.Contains)), "Missing shared conflict "+pair);
            }
            foreach(var key in conflicts)
            {
                var routeSteps=flows.Single(f=>f.Steps.Any(s=>s.Key==key)).Steps;
                if(key=="DORN_SHARTEEL_FIGHT")
                    foreach(int value in new[]{3,4})
                        Need(stories.Single(r=>r.Key==key).Label(value).Contains("死亡") &&
                            routeSteps.Single(s=>s.Value==value).Note.Contains("死亡"),"Duel implies a guaranteed reply "+value);
                Need(routeSteps.All(s=>s.Key==key) && routeSteps.Select(s=>s.Source).SequenceEqual(
                    key=="ELDOTHFIGHT" ? new[]{"BSHART.DLG","ELDOTH.BCS","SHARTEEL.BCS"} :
                    first ? new[]{"DORN.BCS","SHARTJ.DLG","SHARTJ.DLG","DORNJ.DLG","SHARTJ.DLG","SHARTJ.DLG"} :
                    new[]{"BMINSC.DLG","EDVSMIN.BCS","MINVSED.BCS"}),"Wrong conflict sources "+key);
            }
            Need(people.Length>=minimumProfiles && people.All(p=>p.Keys.Length>0 && p.Keys.All(keys.Contains)),
                "Profile event does not have a route for "+game);
            Need(stories.Where(r=>r.Related.Any(s=>s.StartsWith(StoryCatalog.Death))).All(r=>keys.Contains(r.Key)),
                "An automatic association has no chart");
            Console.WriteLine("PASS {0}: {1} conditions, {2} profiles, {3} routes, {4} nodes",
                game,keys.Count,people.Length,flows.Length,flows.Sum(f=>f.Steps.Length));
        }

        static void Transitions()
        {
            var flows=QuestFlow.For("BG2EE");
            var amn=flows.Where(f=>f.Book==QuestBook.Main).SelectMany(f=>f.Steps).ToArray();
            var throne=flows.Where(f=>f.Book==QuestBook.Expansion).SelectMany(f=>f.Steps).ToArray();
            var dialogueErrors=new List<string>();
            if(!amn.Any(s=>s.Key=="NEERALOVETALKS" && s.Value==2 && s.Title.Contains("主角")))
                dialogueErrors.Add("Neera asks about the player");
            if(!amn.Any(s=>s.Key=="KEEPPLOT" && s.Value==16 && s.Source=="KPROEN01.DLG" && s.Title.Contains("拒絕交城")) ||
               !amn.Any(s=>s.Key=="KEEPPLOT" && s.Value==16 && s.Source=="KPROEN02.DLG" && s.Parent==0))
                dialogueErrors.Add("Refusal and messenger both give 16");
            if(!amn.Any(s=>s.Key=="OHN_BARAD_PLOT" && s.Value==2 && s.Note.Contains("考慮") && !s.Title.Contains("接受")))
                dialogueErrors.Add("Considering the cats is not acceptance");
            Need(dialogueErrors.Count==0,String.Join(" / ",dialogueErrors));
            foreach(string key in new[]{"VICONIAKELDORNFIGHT","EDWINKELDORNFIGHT","ANOMENKELDORNFIGHT","EDWINMINSCFIGHT"})
            {
                var results=amn.Where(s=>s.Key==key && s.Value==2).ToArray();
                Need(results.Select(s=>s.Source).Distinct().Count()==2 &&
                    results.All(s=>s.Note.Contains("死亡") && s.Note.Contains("偵測")) &&
                    results[0].Parent>0 && results[0].Parent==results[1].Parent,
                    "Do not infer a death or a winner from "+key);
            }
            Need(amn.Where(s=>s.Key=="CHAPTER").Select(s=>s.Value.Value).Distinct().OrderBy(x=>x).SequenceEqual(Enumerable.Range(1,7)) &&
                throne.Where(s=>s.Key=="CHAPTER").Select(s=>s.Value.Value).Distinct().OrderBy(x=>x).SequenceEqual(Enumerable.Range(8,3)),
                "BG2 chapter boundaries");
            var keep=flows.Single(f=>f.Book==QuestBook.Both && f.Steps.Any(s=>s.Key=="ODRENRITUALDONE")).Steps;
            var warning=keep.Single(s=>s.Key=="DEMOGORGONWARNED" && s.Value==1);
            Need(!warning.Note.Contains("首次開口") && warning.Note.Contains("封路警告"),
                "First warning follows an earlier conversation");
            Need(warning.Parent>0 && keep[warning.Parent-1].Key=="ODRENRITUALDONE" &&
                keep.Any(s=>s.Key=="DEMOGORGONCHANGE" && s.Source=="GORDEMO.DLG") &&
                keep.Any(s=>s.Key=="DEMOGORGONISDEAD" && s.Source=="AR3020.BCS"),"Watcher's Keep alternatives");
            string[] destinations={"AR0808","AR0808","EDWIN","AR2200","AR2402","AR0701","AR0516","AR0700","AR0500","AR0400","AR1202"};
            string[] targets={"Container 6","Container 6","艾德溫","UDDROW24","UDDOOR02","TARNOR",
                "PBHUNT01","JAYES","BSHOP02","SLSHOP01","TAZOK"};
            for(int i=0;i<destinations.Length;i++)
            {
                string key="BD_SOD_IMPORT_"+(i+1).ToString("00");
                Need(amn.Any(s=>s.Key==key && s.Value==0 && s.Source=="BDSODIMP.BCS") &&
                    amn.Any(s=>s.Key==key && s.Value==1 && s.Source=="BDSODIMP.BCS") &&
                    amn.Any(s=>s.Key==key && s.Value==1 && s.Source==destinations[i]+".BCS" && s.Note.Contains("2")),
                    "Missing individual import or destination check "+key);
                Need(amn.Any(s=>s.Key==key && s.Source==destinations[i]+".BCS" && s.Note.Contains(targets[i])),
                    "Missing recipient "+targets[i]+" for "+key);
            }
            Need(keep.Any(s=>s.Key=="DEMOGORGONCHANGE" && s.Source=="AR3020.BCS" && s.Note.Contains("死亡旗標")),
                "Keep checks the recorded flag");
            Need(amn.Any(s=>s.Key=="BG1PANTALOONS" && s.Value==1 && s.Source=="AR0602.BCS") &&
                throne.Any(s=>s.Key=="PANTARMORDONE" && s.Value==1 && s.Source=="CUTPANTA.BCS"),
                "Pantaloon import and forging");
            var summons=throne.Where(s=>s.Key.EndsWith("SUMMONED",StringComparison.Ordinal) &&
                s.Source=="FATESP.DLG" && s.Value==1 && s.Key!="IMOENSUMMONED").Select(s=>s.Key).Distinct().ToArray();
            Need(summons.Length>=19 && summons.All(k=>throne.Any(s=>s.Key==k && s.Source=="AR4500.BCS" && s.Value==1)
                && throne.Any(s=>s.Key==k && s.Source=="AR4000.BCS" && s.Value==2 && s.Parent==0) &&
                throne.Any(s=>s.Key==k && s.Source.EndsWith(".DLG") && s.Value==2)),"Summons vs reunion or opening party");
            Need(throne.Any(s=>s.Key=="OHH_HEXXATSPAWNPLANE" && s.Value==1 && s.Source=="AR4500.BCS") &&
                throne.Any(s=>s.Key=="YOSHIMOSUMMONED" && s.Value==2 && s.Source=="FATESP.DLG") &&
                !throne.Any(s=>s.Key=="YOSHIMOSUMMONED" && s.Value==1),"Yoshimo is an inquiry, not a summon");
            Console.WriteLine("PASS BG2 chapter limits, shared keep, eleven item flags, forging and spirit requests");
        }

        static int Main()
        {
            try
            {
                Coverage("BGEE",542,228);
                Transitions();
                Coverage("BG2EE",455,234);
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
