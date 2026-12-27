using System;
using System.Collections.Generic;
using System.Linq;

namespace ThreeRealms
{
    internal sealed partial class QuestProgress
    {
        // QuestFlow.For returns the same authored objects in both languages. Scope
        // the catalog once. Never infer identity from a translated label or list order.
        static class GuideMaps
        {
            internal static readonly Dictionary<QuestFlow,SingleStage[]> Singles=new Dictionary<QuestFlow,SingleStage[]>();
            internal static readonly Dictionary<QuestFlow,ImportItem> Imports=new Dictionary<QuestFlow,ImportItem>();
            internal static readonly Dictionary<QuestFlow,Func<RouteEvidence,QuestFact>> Routes=new Dictionary<QuestFlow,Func<RouteEvidence,QuestFact>>();
            internal static readonly Dictionary<QuestFlow,string> Owners=Build();
            static Dictionary<QuestFlow,string> Build()
            {
                var result=new Dictionary<QuestFlow,string>();
                foreach(string id in new[]{"BGEE","BG2EE","IWDEE"})
                foreach(var flow in QuestFlow.For(id))
                {
                    var first=flow.Steps[0];
                    string key=first.Key.ToUpperInvariant();
                    bool pilot=id=="BGEE" ?
                        (flow.Book==QuestBook.Main && key=="HELPFIREBEAD" ||
                         flow.Book==QuestBook.Expansion && key=="BD_TO_THE_BANK") :
                        id=="BG2EE" ?
                        (flow.Book==QuestBook.Main && (key=="VICONIAKELDORNFIGHT" ||
                            key=="PALADINPLOT" && (first.Value==8 || first.Value==20)) ||
                         flow.Book==QuestBook.Expansion && key=="AERIESUMMONED") :
                        (flow.Book==QuestBook.Main && key=="ARBORQUESTGIVEN" ||
                         flow.Book==QuestBook.Expansion && key=="HAILEE_JOKE" ||
                         flow.Book==QuestBook.Trials && key=="MASTER_QUEST" &&
                            (first.Value==0 && Same(first.Source,"DHOBART.DLG") ||
                             first.Value==3 && Same(first.Source,"DWKNGHT.DLG")));
                    if(!pilot)
                    {
                        if(flow.Steps.Any(s=>!Same(s.Key,key)))
                        {
                            var rule=RouteRule(id,flow);
                            if(rule==null) continue;
                            Routes.Add(flow,rule);
                            result.Add(flow,id);
                            continue;
                        }
                        var values=flow.Steps.Where(s=>s.Value.HasValue).Select(s=>s.Value.Value).ToArray();
                        var distinct=values.Distinct().OrderBy(v=>v).ToArray();
                        bool repeated=distinct.Length!=values.Length;
                        if(repeated && id=="BG2EE" && flow.Book==QuestBook.Main)
                        {
                            var item=ImportItem.Rules.SingleOrDefault(r=>r.Followup!=null && Same(r.Variable,key));
                            if(item!=null && flow.Steps.Any(s=>Same(s.Source,item.Followup) && s.Value==1) &&
                                flow.Steps.Any(s=>Same(s.Source,"BDSODIMP.BCS") && s.Value==1))
                            {
                                Imports.Add(flow,item);
                                result.Add(flow,id);
                                continue;
                            }
                        }
                        var stages=repeated ? SharedStages(id,flow.Book,key) :
                            id=="BGEE" ? CoastStages(flow.Book,key) :
                            id=="BG2EE" ? AmnStages(flow.Book,key) : DaleStages(flow.Book,key);
                        if(stages==null || !distinct.SequenceEqual(stages.Select(s=>s.Value).OrderBy(v=>v))) continue;
                        Singles.Add(flow,stages);
                    }
                    result.Add(flow,id);
                }
                return result;
            }
        }

        internal bool GuideTask(QuestFlow flow)
        {
            string owner;
            return GuideMaps.Owners.TryGetValue(flow,out owner) && owner==game;
        }

        // A shared value can establish the common outcome without identifying
        // a particular writer. Do not place a checkmark on an arbitrary reply.
        QuestFact Stage(QuestFlow flow,string key,QuestResult state,string zh,string en,bool shared=false)
        {
            int? n=Value(key);
            if(!n.HasValue) return Pending();
            var matches=flow.Steps.Where(s=>Same(s.Key,key) && s.Value==n).ToArray();
            if(matches.Length==0 || (matches.Length>1 && !shared)) return Pending();
            if(matches.Length>1) return CommonRecord(flow,key,state,zh,en);
            var f=Recorded(matches[0],state,zh,en,shared,key);
            if(shared) f.EvidenceStep=null;
            return f;
        }

        QuestFact GuideSummary(QuestFlow flow)
        {
            if(index==null || !index.Readable || index.Incomplete) return Unverified(new QuestFact());
            if(flow.Steps.Any(s=>index.IsOverride(s.Source) ||
                (globals.Find(s.Key)!=null && globals.Find(s.Key).ReadOnlyReason!=null)))
                return new QuestFact().Explain("來源已被覆寫，或存檔有無法辨識的欄位。","An override or unreadable field prevents verification.");

            Func<RouteEvidence,QuestFact> route;
            if(GuideMaps.Routes.TryGetValue(flow,out route)) return new RouteEvidence(this,flow).Resolve(route);
            var first=flow.Steps[0];
            string key=first.Key.ToUpperInvariant();
            int? n=Value(key);
            ImportItem item;
            if(GuideMaps.Imports.TryGetValue(flow,out item)) return ImportSummary(item,n);
            SingleStage[] stages;
            if(GuideMaps.Singles.TryGetValue(flow,out stages)) return SingleSummary(flow,key,n,stages);
            switch(key)
            {
                case "HELPFIREBEAD":
                    if(n==2) return Stage(flow,key,QuestResult.Completed,"已交還卷軸。","Scroll returned.");
                    if(n!=1) return Pending();
                    bool? held=data==null ? (bool?)null : Carrying("SCRL75");
                    var scroll=Stage(flow,key,QuestResult.Active,
                        held==true ? "已直接攜帶 SCRL75，回燭堡找法爾比交卷軸。" :
                        held==false ? "隊員未直接攜帶 SCRL75，先查容器或向泰斯拖立爾取卷軸。" : "請核對 SCRL75，再回見法爾比。",
                        held==true ? "SCRL75 is carried. Return the scroll to Firebead." :
                        held==false ? "SCRL75 is not carried directly. Check bags or ask Tethtoril." : "Check SCRL75 before returning to Firebead.");
                    if(scroll.Triggered==true) {scroll.Eligible=held;scroll.NextBlocked=held==false;}
                    return scroll;
                case "BD_TO_THE_BANK": return BankProgress(flow,n);
                case "PALADINPLOT":
                    if(first.Value==20) return EscortProgress(flow,n);
                    if(n==8) return Stage(flow,key,QuestResult.Active,"受託調停，先與男爵談判。","Mediation assigned. Speak to the baron.");
                    if(n==9) return Stage(flow,key,QuestResult.Active,"男爵打算派人，查農民的回應。","The baron plans to send men. Check with the farmers.");
                    if(n==10) return Stage(flow,key,QuestResult.Active,"已記錄支持男爵的裁決，向迪蒙森回報。","Decision for the baron recorded. Report to Demson.",true);
                    if(n==11) return Stage(flow,key,QuestResult.Active,"已談妥武力驅逐，核對現場及回報。","Force agreed. Check the farmers and report back.");
                    if(n==12) return Stage(flow,key,QuestResult.Active,"談判破裂，回報迪蒙森。","Negotiations failed. Report to Demson.");
                    return Pending();
                case "VICONIAKELDORNFIGHT": return Disputes(flow);
                case "AERIESUMMONED":
                    if(n==1) return Recorded(flow.Steps.Single(s=>s.Value==1 && Same(s.Source,"FATESP.DLG")),
                        QuestResult.Active,"已請求召喚艾黎，核對袖珍位面與隊伍。","Aerie requested. Check the Pocket Plane and party.");
                    if(n==2) return Stage(flow,key,QuestResult.Completed,
                        "召喚紀錄已結算，開場在隊也會留下此值。重逢及目前隊伍另查。",
                        "Summon record resolved. Starting in the party also sets this flag. Verify reunion and party separately.",true);
                    return Pending();
                case "ARBORQUESTGIVEN": return Garden(flow);
                case "HAILEE_JOKE":
                    if(n==4) return Stage(flow,key,QuestResult.Completed,"已識破惡作劇，無法判定向誰查證。",
                        "Prank exposed. The route is unconfirmed.",true);
                    if(n==1) return Stage(flow,key,QuestResult.Active,"詢問泰柏或安貝里，也可當場查問海莉。","Check with Tybald or Ambere, or question Hailee.");
                    if(n==2 || n==3) return Stage(flow,key,QuestResult.Active,"已查證，回井邊與海莉談。","Parent consulted. Return to Hailee at the well.");
                    return Pending();
                case "MASTER_QUEST":
                    if(first.Value==3)
                    {
                        if(Value("HOBART_KEEP")==1)
                            return Stage(flow,"HOBART_KEEP",QuestResult.Completed,"已追問霍巴，交易與後續另查。","Hobart questioned. Check trade separately.");
                        if(n==3) return Stage(flow,key,QuestResult.Active,"主堡已開，回庭院找霍巴。尚未確認追問。","Keep open. Return to Hobart in the courtyard. Conversation unconfirmed.");
                    }
                    else
                    {
                        if(n==1) return Stage(flow,key,QuestResult.Active,"已接受邀約，抵達庭院後找霍巴。","Invitation accepted. Meet Hobart in the courtyard.");
                        if(n==2) return Stage(flow,key,QuestResult.Completed,"已結束庭院初談，接著查北門謎題。","Arrival conversation complete. Check the northern gate riddle.");
                        if((!n.HasValue || n==0) && Value("HOBART_TOLD")==1)
                            return Stage(flow,"HOBART_TOLD",QuestResult.Active,"已聽到傳聞，向霍巴確認邀約。","Rumour heard. Ask Hobart about his offer.");
                    }
                    return Pending();
            }
            return Pending();
        }

        QuestFact BankProgress(QuestFlow flow,int? stage)
        {
            const string bank="BD_TO_THE_BANK",payment="BD_TEERA_DEPOSITED",theft="BD_ZELMA_PICKPOCKETED";
            int? paid=Value(payment), stolen=Value(theft);
            if(paid<0 || paid>1 || stolen<0 || stolen>1) return Pending();
            if((stage==3 && (paid==1 || stolen==0)) || (stage==2 && paid==0))
                return Conflict(bank+" / "+payment+" / "+theft);
            if(stage==2) return Stage(flow,bank,QuestResult.Completed,"已回報帳目更新，原款與補繳共用此值。",
                "Accounts reported. Original and replacement deposits share this value.",true);
            if(stage==3) return Stage(flow,bank,QuestResult.Completed,"已回報押金失竊未存入。","The undeposited theft was reported.");
            if(stage!=1) return Pending();
            var start=Stage(flow,bank,QuestResult.Active,"帶押金給塞納，再回報蒂拉。","Take the deposit to Senna, then report to Teera.");
            if(start.Triggered!=true) return start;
            var loss=stolen==1 ? Stage(flow,theft,QuestResult.Active,"已遇竊，核對補繳或回報失竊的選項。",
                "Theft recorded. Check replacement and theft report options.") : null;
            if(loss!=null && loss.Triggered!=true) return loss;
            if(paid!=1) return loss ?? start;
            return Stage(flow,payment,QuestResult.Active,loss==null ?
                "塞納已收款，未能確認是否遇竊。回報蒂拉。" : "BD_ZELMA_PICKPOCKETED=1，已記錄遇竊及收款。回報蒂拉。",
                loss==null ? "Deposit received. Theft unconfirmed. Report to Teera." :
                "BD_ZELMA_PICKPOCKETED=1, theft and receipt recorded. Report to Teera.",true);
        }

        QuestFact EscortProgress(QuestFlow flow,int? stage)
        {
            const string escort="PALADINPLOT",death="PALADINGIRLDEAD",scene="PALADINGIRLSPAWN";
            int? dead=Value(death);
            if(dead<0 || dead>2) return Pending();
            if(dead>0 && stage==21) return Conflict(escort+" / "+death);
            if(dead>0) return Stage(flow,death,QuestResult.Failed,"已記錄女孩死亡，回報騎士團。","Death recorded. Report to the Order.");
            if(stage==22) return Stage(flow,escort,QuestResult.Active,"假教父與異常結算共用此值，請核對日誌再回報。",
                "Guardian route unconfirmed. A scene exception also sets this value. Check the journal.",true);
            if(stage==21) return Stage(flow,escort,QuestResult.Completed,"已交接給真教父，另查騎士團回報。","True guardian handoff recorded. Verify the Order report separately.");
            if(stage!=20) return Pending();
            if(Value(scene)>0) return Stage(flow,scene,QuestResult.Active,"碼頭護送場景進行中，核對女孩與教父。","Dock escort underway. Check the girl and guardian.");
            return Stage(flow,escort,QuestResult.Active,"已接護送任務，前往碼頭。","Escort assigned. Visit the docks.");
        }

        QuestFact Disputes(QuestFlow flow)
        {
            var evidence=new List<string>();
            bool fighting=false;
            foreach(string key in flow.Steps.Select(s=>s.Key).Distinct())
            {
                int? n=Value(key);
                if(!n.HasValue || n==0) continue;
                if(n!=1 && n!=2) return Pending();
                var result=Stage(flow,key,QuestResult.Active,"","",n==2);
                if(result.Triggered!=true) return result;
                evidence.Add(key+"="+n);
                fighting|=n==1;
            }
            if(evidence.Count==0) return Pending();
            string tag=String.Join(" · ",evidence)+"\r\n";
            return new QuestFact().Occurred(fighting ? QuestResult.Active : QuestResult.Completed).Explain(
                tag+(fighting ? "仍有衝突，請查隊伍現況。" : "已記錄的衝突均結算。")+"1 為交戰，2 為結算，無法推定勝方或死亡。",
                tag+(fighting ? "Check ongoing disputes. " : "Recorded disputes resolved. ")+"1 fighting, 2 resolved. No proof of victory or death.");
        }

        QuestFact Garden(QuestFlow flow)
        {
            string[] names={"種子","淨水","鳥兒","松鼠"};
            var missing=new List<QuestStep>();
            foreach(var step in flow.Steps.Skip(1))
            {
                int? n=Value(step.Key);
                if(!n.HasValue || n==0) {missing.Add(step);continue;}
                if(n!=1) return Pending();
                var fact=Recorded(step,QuestResult.Active,"","");
                if(fact.Triggered!=true) return fact;
            }
            int count=4-missing.Count;
            if(count==0)
            {
                if(Value(flow.Steps[0].Key)!=1) return Pending();
                var request=Recorded(flow.Steps[0],QuestResult.Active,"","");
                if(request.Triggered!=true) return request;
            }
            string tag=count+"/4 ";
            if(count==4) return new QuestFact().Occurred(QuestResult.Completed).Explain(tag+"四項捐贈均有紀錄。",tag+"All four donations recorded.");
            return new QuestFact().Occurred(QuestResult.Active).Explain(
                tag+"請核對尚無交付紀錄的"+String.Join("、",missing.Select(s=>names[Array.IndexOf(flow.Steps,s)-1]))+"。",
                tag+"Check outstanding deliveries: "+String.Join(", ",missing.Select(s=>s.Key))+".");
        }

        int[] GuideTargets(QuestFlow flow,QuestFact task)
        {
            if(task.Triggered!=true || task.Blocked || task.Conflict || task.Terminal) return new int[0];
            if(GuideMaps.Routes.ContainsKey(flow))
            {
                int i=Array.IndexOf(flow.Steps,task.SuggestedStep);
                if(i<0) return new int[0];
                var step=Read(flow,i,0);
                return step.Triggered==true || step.Terminal || step.Blocked ? new int[0] : new[]{i};
            }
            string key=flow.Steps[0].Key.ToUpperInvariant();
            SingleStage[] stages;
            if(GuideMaps.Singles.TryGetValue(flow,out stages))
            {
                int? n=Value(key);
                var stage=stages.SingleOrDefault(s=>s.Value==n);
                if(stage==null || !stage.Next.HasValue || flow.Steps.Count(s=>s.Value==stage.Next)!=1) return new int[0];
                return Enumerable.Range(0,flow.Steps.Length).Where(i=>flow.Steps[i].Value==stage.Next &&
                    VerifiedTarget(flow.Steps[i])).ToArray();
            }
            if(key=="ARBORQUESTGIVEN")
                return Enumerable.Range(1,flow.Steps.Length-1).Where(i=>Value(flow.Steps[i].Key)!=1 && VerifiedTarget(flow.Steps[i])).ToArray();
            if(key=="HELPFIREBEAD" && task.Eligible==true)
                return Enumerable.Range(0,flow.Steps.Length).Where(i=>flow.Steps[i].Value==2 && VerifiedTarget(flow.Steps[i])).ToArray();
            return new int[0];
        }
    }
}
