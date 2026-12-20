using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ThreeRealms
{
    // Optional local installations are only read. The catalog tests do not need any saves.
    internal static class StoryEvidenceChecks
    {
        static void Need(bool ok,string message)
        {
            if (!ok) throw new InvalidDataException(message);
        }

        // A pristine save is a better oracle than replaying the same mutations through the UI.
        static void RoundTrip(string id,StoryRule[] rules,string path)
        {
            byte[] source = Slot.ReadGam(path);
            var game = SaveData.Parse(source);
            var baseline = game.Globals.Entries.ToDictionary(g => g.Name,g => g.Value,StringComparer.OrdinalIgnoreCase);
            var deaths = StoryCatalog.Npcs(id=="SoD" ? "BGEE" : id,game,null,null)
                .ToDictionary(r=>r.Key,StringComparer.OrdinalIgnoreCase);
            var linked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int links=0;
            int tested = 0, existing = 0;
            foreach (var rule in rules)
            {
                foreach(var key in rule.Related.Where(k=>k.StartsWith("SPRITE_IS_DEAD",StringComparison.OrdinalIgnoreCase)))
                {
                    StoryRule npc;
                    Need(deaths.TryGetValue(key,out npc) && npc.Related.Contains(rule.Key) &&
                        npc.Choices.Select(option=>option.Value).SequenceEqual(new[]{0,1}),
                        "Missing death record or reverse link: "+rule.Key+" / "+key);
                    linked.Add(key);
                    links++;
                }
                if (baseline.ContainsKey(rule.Key)) existing++;
                foreach (var option in rule.Choices)
                {
                    game.Globals.Set(rule.Key,option.Value);
                    var saved = SaveData.Parse(game.Bytes);
                    Need(saved.Globals.Find(rule.Key).Value == option.Value &&
                        saved.Globals.Entries.Count() == baseline.Count + (baseline.ContainsKey(rule.Key) ? 0 : 1),
                        rule.Key + " not committed exactly once");
                    Need(baseline.All(p => String.Equals(p.Key,rule.Key,StringComparison.OrdinalIgnoreCase) ||
                        saved.Globals.Find(p.Key).Value == p.Value),"Another GLOBAL changed for " + rule.Key);
                    Need(saved.Gold == game.Gold && saved.Actors.Count == game.Actors.Count &&
                        saved.Actors.Select((a,i)=>a.Creature.SequenceEqual(game.Actors[i].Creature)).All(ok=>ok),
                        "Changed party for " + rule.Key);
                    game.Globals.Revert(rule.Key);
                    Need(!game.Globals.HasChanges && source.SequenceEqual(game.Bytes),"Undo mismatch " + rule.Key);
                    tested++;
                }
            }
            Need(source.SequenceEqual(Slot.ReadGam(path)),"Fixture changed");
            Console.WriteLine("{0}: {1} two-way links for {2} different death records",id,links,linked.Count);
            Console.WriteLine("{0}: {1} choice round trips, {2} saved rule keys, {3} total globals",
                id,tested,existing,baseline.Count);
        }
        static void Branches(StoryRule[] rules,int value,params string[] keys)
        {
            var variables = new GlobalVariables(new byte[0],0,0);
            foreach (string other in keys)
            {
                variables.Set(other,value);
                foreach (string name in keys)
                {
                    var rule = rules.Single(r=>r.Key==name);
                    Need(rule.Choices.Any(c=>c.Value==value),"No overlapping choice for "+name);
                    Need(StoryCatalog.Overlap(name,0,variables)==null,"Warning on zero: "+name);
                    if (name==other)
                        Need(StoryCatalog.Overlap(name,value,variables)==null,"Warned against own value: "+name);
                    else
                        Need(StoryCatalog.RelatedKeys(rule).Contains(other) &&
                            StoryCatalog.Overlap(name,value,variables)!=null && variables.Find(name)==null,
                            "Branch preview missed or changed "+name+" next to "+other);
                }
                variables.Revert(other);
                Need(!variables.HasChanges,"Branch preview changed other values");
            }
        }
        static void CheckImportScripts(StoryRule[] rows,WorldReferences index)
        {
            string[] scripts={"AR0808","AR0808","EDWIN","AR2200","AR2402","AR0701",
                "AR0516","AR0700","AR0500","AR0400","AR1202"};
            for(int n=0;n<scripts.Length;n++)
            {
                string key="BD_SOD_IMPORT_"+(n+1).ToString("00"), source=scripts[n]+".BCS";
                var rule=rows.Single(r=>r.Key==key);
                Need(rule.Sources.Split('、').Contains(source) && rule.Description.Contains("設為 2") &&
                    rule.Choices.Select(c=>c.Value).SequenceEqual(new[]{0,1}),"Missing later item stage for "+key);
                if(index==null) continue;
                var actions=index.Details(key);
                foreach(string script in new[]{"BDSODIMP.BCS",source})
                {
                    int stage=script==source ? 1 : 0;
                    Need(actions.Any(r=>r.Source==script && r.Kind=="寫入" && r.Value==stage+1) &&
                        actions.Where(r=>r.Source==script && r.Value==stage && r.Evaluate(stage)==true)
                            .SelectMany(index.Sections).Any(section=>section.Conditions.Any(c=>
                                c.Name.Equals("BD_HAVE_SOD",StringComparison.OrdinalIgnoreCase) &&
                                c.Instruction.Evaluate(1)==true && c.Instruction.Evaluate(0)==false)),
                        "Unexpected prerequisite or stage in "+script+" for "+key);
                    var writes=actions.Where(r=>r.Source==script && r.Kind=="寫入" && r.Value==stage+1);
                    Need(writes.SelectMany(index.WritingSections).Any(section=>
                        section.Conditions.Any(c=>c.Name.Equals("BD_HAVE_SOD",StringComparison.OrdinalIgnoreCase) &&
                            c.Instruction.Evaluate(1)==true && c.Instruction.Evaluate(0)==false) &&
                        section.Conditions.Any(c=>c.Name.Equals(key,StringComparison.OrdinalIgnoreCase) &&
                            c.Instruction.Value==stage && c.Instruction.Evaluate(stage)==true &&
                            index.Sections(c.Instruction).Contains(section)) &&
                        section.Actions.Any(a=>a.Name.Equals(key,StringComparison.OrdinalIgnoreCase) &&
                            a.Response>0 && writes.Contains(a.Instruction)) &&
                        !section.Actions.Any(a=>a.Name.StartsWith("BD_SOD_IMPORT_",StringComparison.OrdinalIgnoreCase) &&
                            !a.Name.Equals(key,StringComparison.OrdinalIgnoreCase))),
                        "Item write is not tied to its own condition block in "+script+" for "+key);
                }
            }
            Console.WriteLine("PASS 11 item stages and two manual choices per marker");
            if(index!=null) Console.WriteLine("PASS 22 same-rule condition and response links across 11 items");
        }
        static int Main(string[] args)
        {
            try
            {
                for (int i = 0; i < 2; i++)
                {
                    string game = GameProfile.All[i].Id;
                    var rows = StoryCatalog.Story(game).ToArray();
                    if (i==0)
                    {
                        Branches(rows,1,"BD_BRIDGEFORT_SAVED","BD_BRIDGEFORT_SURRENDERED");
                        Branches(rows,1,"BD_THRIX_RIDDLE_WON","BD_THRIX_RIDDLE_LOST");
                        Branches(rows,1,"BD_THRIX_SACRIFICE_SELF","BD_THRIX_SACRIFICE_COMPANION");
                        Branches(rows,2,"BD_CORWIN_ROMANCEACTIVE","BD_DORN_ROMANCEACTIVE","BD_GLINT_ROMANCEACTIVE",
                            "BD_NEERA_ROMANCEACTIVE","BD_RASAAD_ROMANCEACTIVE","BD_SAFANA_ROMANCEACTIVE","BD_VOGHILN_ROMANCEACTIVE");
                    }
                    else
                    {
                        Need(rows.Single(r=>r.Key=="MAZZYWONFIGHT").Related.Contains("SPRITE_IS_DEADGORF") &&
                            rows.Single(r=>r.Key=="GORFWONFIGHT").Related.Contains("SPRITE_IS_DEADMAZZY"),
                            "Duel outcome must link to the opponent's death record");
                        Branches(rows,1,"WORKINGFORBODHI","WORKINGFORARAN");
                        Branches(rows,1,"ANOMENISNOTKNIGHT","ANOMENISKNIGHT");
                        Branches(rows,1,"MAZZYWONFIGHT","GORFWONFIGHT");
                        Branches(rows,2,"AERIEROMANCEACTIVE","ANOMENROMANCEACTIVE","JAHEIRAROMANCEACTIVE",
                            "VICONIAROMANCEACTIVE","HEXXATROMANCEACTIVE","NEERAROMANCEACTIVE","DORNROMANCEACTIVE","RASAADROMANCEACTIVE");
                    }
                    var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    var index = args.Length > i ? WorldReferences.Load(args[i],"zh_CN") : null;
                    if(i==1) CheckImportScripts(rows,index);
                    var unavailable = WorldReferences.Load(null,null);
                    int checkedSources = 0;
                    var missing = new List<string>();
                    foreach (var row in rows)
                    {
                        Need(names.Add(row.Key) && GlobalVariables.NameError(row.Key)==null && row.Key==row.Key.ToUpperInvariant(),
                            "Duplicate or invalid " + row.Key);
                        Need(WorldEntry.Categories.Contains(row.Category) && row.Choices.Length >= 1 &&
                            row.Choices.Select(c=>c.Value).Distinct().Count()==row.Choices.Length, "Invalid choices for "+row.Key);
                        Need(row.Related.All(key => !key.Equals(row.Key,StringComparison.OrdinalIgnoreCase) &&
                            GlobalVariables.NameError(key)==null), "Invalid link in "+row.Key);
                        if (row.Key.Contains("DRIZZT"))
                            Need(StoryCatalog.RelatedKeys(row).Contains("SPRITE_IS_DEADDRIZZT"),
                                "No current-game death link for "+row.Key);
                        if (row.Key=="BG1DRIZZTITEM")
                            Need(new[] { "DRIZZTENCOUNTER","DRIZZTFIGHTBODHI","ATTACKEDDRIZZT","SPRITE_IS_DEADC6DRIZZ2" }
                                .All(k=>StoryCatalog.RelatedKeys(row).Contains(k)), "Missing separate BG2 reunion evidence");
                        string[] expected = row.Sources.Split('、').Where(s => s.EndsWith(".DLG") || s.EndsWith(".BCS")).ToArray();
                        Need(StoryCatalog.MissingSources(row,null)==null,"Claimed source check before scanning");
                        if (expected.Length!=0)
                            Need(StoryCatalog.MissingSources(row,unavailable).SequenceEqual(expected),
                                "Missing sources suppressed for "+row.Key);
                        if (index == null) continue;
                        if (expected.Length!=0)
                            Need(StoryCatalog.MissingSources(row,index).Length==0,"Unable to verify "+row.Key);
                        var details = index.Details(row.Key);
                        foreach (var file in expected)
                        {
                            checkedSources++;
                            if (!details.Any(d => d.Source.Equals(file,StringComparison.OrdinalIgnoreCase)))
                                missing.Add(row.Key + " @ " + file);
                        }
                    }
                    Console.WriteLine("{0}: {1} rules, {2} choices, {3} links, {4} matched references of {5}",
                        game, rows.Length, rows.Sum(r=>r.Choices.Length),rows.Sum(r=>r.Related.Length),checkedSources-missing.Count,checkedSources);
                    Need(missing.Count==0, "Missing direct references: "+String.Join(", ",missing));
                    if (args.Length == 6)
                    {
                        if (i==0)
                        {
                            RoundTrip(game,rows,args[2]);
                            RoundTrip(game,rows,args[3]);
                            RoundTrip("SoD",rows,args[4]);
                        }
                        else RoundTrip(game,rows,args[5]);
                    }
                }
                var ice=StoryCatalog.Story("IWDEE").ToArray();
                Need(ice.Length>0 && ice.All(r=>r.GuideOnly) &&
                    !StoryCatalog.Story("BGEE").Concat(StoryCatalog.Story("BG2EE")).Any(b=>ice.Any(r=>r.Key==b.Key)) &&
                    !StoryCatalog.Story("unknown").Any(),"Leaked campaign");
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }
        }
    }
}
