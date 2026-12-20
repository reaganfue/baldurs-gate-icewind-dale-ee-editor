using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace ThreeRealms
{
    internal static class IwdRelationChecks
    {
        static void Need(bool ok,string message)
        {
            if(!ok) throw new InvalidDataException(message);
        }

        static void Pair(string a,string b,string key)
        {
            var links=NpcRelation.For("IWDEE");
            var link=links.SingleOrDefault(p=>p.Other(a)==b && p.Keys.Contains(key));
            Need(link!=null,"Missing relationship: "+a+" / "+b+" / "+key);
            Need(link.Other(b)==a,"Relationship cannot be followed in reverse: "+b);
            var actors=NpcHistory.PeopleByEvent(IwdStory.Npcs().ToArray(),NpcPortrait.For("IWDEE"));
            Need(actors[key].Contains(a) && actors[key].Contains(b),"Relationship-first initialization lost the reverse lookup");
        }

        static void Catalog(string installation)
        {
            const string game="IWDEE";
            var catalog=ResourceCatalog.Open(installation,"en_US");
            var index=WorldReferences.Load(installation,"en_US");
            var rules=StoryCatalog.Story(game).ToDictionary(r=>r.Key);
            var people=IwdStory.Npcs().ToArray();
            var registry=NpcHistory.PeopleByEvent(people,NpcPortrait.For(game));
            var maps=QuestFlow.For(game);
            var links=NpcRelation.For(game);
            Need(!index.Incomplete,"Incomplete installation index");
            Need(new[]{"AMBERE","TYBALD"}.All(parent=>links.Any(link=>
                link.Other("HAILEE")==parent && link.Keys.Contains("HAILEE_JOKE"))),
                "Hailee must link to both parent replies at the well");
            Need(links.Select(p=>String.CompareOrdinal(p.Left,p.Right)<0 ? p.Left+" "+p.Right : p.Right+" "+p.Left)
                .Distinct().Count()==links.Length,"Duplicate pair");
            foreach(var pair in links)
            {
                var scripts=new[]{pair.Left,pair.Right};
                Need(pair.Left!=pair.Right && scripts.All(s=>catalog.CreatureScripts.Contains(s,StringComparer.OrdinalIgnoreCase)),
                    "Unverified actor "+pair.Left+" / "+pair.Right);
                Need(Regex.IsMatch(pair.Note,@"[\u3400-\u9fff]") && !String.IsNullOrWhiteSpace(pair.EnglishNote) &&
                    !Regex.IsMatch(pair.EnglishNote,@"[\u3400-\u9fff]"),"Missing bilingual note "+pair.Left+" / "+pair.Right);
                foreach(string source in pair.Evidence.Split(new[]{", "},StringSplitOptions.RemoveEmptyEntries))
                    Need(source.EndsWith(".CRE") ? scripts.Any(s=>catalog.CreatureFiles[s].Contains(source)) :
                        source.EndsWith(".DLG") ? index.DialogueState(source,0).Any() : index.KeysForSource(source).Any(),
                        "Missing relationship evidence "+source);
                foreach(string key in pair.Keys)
                {
                    Need(rules[key].GuideOnly && scripts.All(s=>registry[key].Contains(s)),"Event or reverse link missing "+key);
                    var nodes=maps.SelectMany(f=>f.Steps.Where(s=>s.Key==key).Select(s=>new {f.Book,Step=s})).ToArray();
                    Need(nodes.Length>0 && nodes.Select(n=>n.Book).Distinct().Count()==1,"Missing node or mixed campaign "+key);
                    foreach(var node in nodes)
                        Need(index.Details(key).Any(r=>r.Source==node.Step.Source &&
                            (r.Kind=="寫入" && r.Value==node.Step.Value || r.Evaluate(node.Step.Value)==true)),
                            "Event node missing in installation: "+key+" @ "+node.Step.Source);
                }
            }
            foreach(string other in new[]{"HOGGLE","RAKSHASA"})
                Need(catalog.CreatureNames(other).Contains("Hobart Stubbletoes") && links.All(l=>l.Other(other)==null),
                    "Same displayed name mapped to the recruiter: "+other);
            Need(people.Any(p=>p.Key==StoryCatalog.Death+"HARALD") && links.All(l=>l.Other("HARALD")==null),
                "A character without evidence got a link");

            DialogueLine(index,catalog,"DARUNDEL.DLG",85,200,"Larrel","Severed Hand");
            DialogueLine(index,catalog,"DHJOLLDE.DLG",46,94,"banishment","Wylfdene");
            DialogueLine(index,catalog,"DWYLF.DLG",58,89,"mirror","Wylfdene");
            DialogueLine(index,catalog,"DRIKASHA.DLG",7,16,"his master's game","Explain yourself");
            DialogueLine(index,catalog,"DRIKASHA.DLG",9,19,"The master assigns you a task","Hobart");
            Need(NpcRelation.For("BGEE").Length==18 && NpcRelation.For("BG2EE").Length==17,"BG relationship roster changed");
            var counts=links.GroupBy(l=>SingleCampaign(maps,l.Keys[0])).ToArray();
            foreach(var group in counts)
                Console.WriteLine("{0}: {1} relationships, {2} actors",group.Key,group.Count(),
                    group.SelectMany(r=>new[]{r.Left,r.Right}).Distinct().Count());
            Console.WriteLine("{0} relationships, {1} distinct subjects, {2} related records",links.Length,
                links.SelectMany(r=>new[]{r.Left,r.Right}).Distinct().Count(),links.SelectMany(r=>r.Keys).Distinct().Count());
        }

        static QuestBook SingleCampaign(QuestFlow[] maps,string key)
        {
            return maps.Where(f=>f.Steps.Any(s=>s.Key==key)).Select(f=>f.Book).Distinct().Single();
        }

        static void DialogueLine(WorldReferences index,ResourceCatalog catalog,string source,int state,int reply,
            string spoken,string answer)
        {
            var line=index.DialogueState(source,state).Single(r=>r.Transition==reply);
            Need(catalog.GetText(line.ActorText).IndexOf(spoken,StringComparison.OrdinalIgnoreCase)>=0 &&
                catalog.GetText(line.ReplyText).IndexOf(answer,StringComparison.OrdinalIgnoreCase)>=0,
                "Relationship dialogue does not match: "+source+" state "+state+", reply "+reply);
        }

        [STAThread]
        static int Main(string[] args)
        {
            try
            {
                Need(args.Length==0 || args.Length==1 && new[]{"main","winter","trials"}.Contains(args[0]) ||
                    args.Length==2 && args[0]=="--installed","Use main, winter, trials, or --installed <IWDEE installation>.");
                if(args.Length==2 && args[0]=="--installed") Catalog(args[1]);
                if(args.Length==0 || args[0]=="main") Pair("KUARUND","LARREL","Severed_Hand_Reveal");
                if(args.Length==0 || args[0]=="winter") Pair("HJOLLDER","WYLFDENE","Looked_Mirror");
                if(args.Length==0 || args[0]=="trials") Pair("HOBART","GBARD","Know_Luremaster");
                Console.WriteLine("IWDEE relationship checks passed");
                return 0;
            }
            catch(Exception ex)
            {
                Console.Error.WriteLine(ex);
                return 1;
            }
        }
    }
}
