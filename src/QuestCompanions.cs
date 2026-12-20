using System;
using System.Linq;

namespace ThreeRealms
{
    internal sealed partial class QuestProgress
    {
        static readonly string[] SiegePartners={"BD_CORWIN_ROMANCEACTIVE","BD_DORN_ROMANCEACTIVE","BD_GLINT_ROMANCEACTIVE",
            "BD_NEERA_ROMANCEACTIVE","BD_RASAAD_ROMANCEACTIVE","BD_SAFANA_ROMANCEACTIVE","BD_VOGHILN_ROMANCEACTIVE","BD_VICONIA_ROMANCEACTIVE"};
        static readonly string[] AmnPartners={"AERIEROMANCEACTIVE","ANOMENROMANCEACTIVE","JAHEIRAROMANCEACTIVE","VICONIAROMANCEACTIVE",
            "DORNROMANCEACTIVE","HEXXATROMANCEACTIVE","NEERAROMANCEACTIVE","RASAADROMANCEACTIVE"};
        static readonly string[] Captives={"AERIEVAMPIRE","ANOMENVAMPIRE","JAHEIRAVAMPIRE","VICONIAVAMPIRE"};

        bool CompanionArc(QuestFlow flow,string start)
        {
            if(game=="BGEE")
            {
                if(flow.Book==QuestBook.Main) return start=="HELPVARCI";
                return flow.Book==QuestBook.Expansion && (start=="BD_SDD223" ||
                    SiegePartners.Contains(start.Replace("_ROMANCECHECK","_ROMANCEACTIVE")));
            }
            if(game!="BG2EE") return false;
            if(flow.Book==QuestBook.Expansion) return start=="ASANAPLOT";
            return flow.Book==QuestBook.Main && OneOf(start,"KELDORNPASSESHOUSE","OHN_PLOT","OHN_MIRONDA_PLOT",
                "AERIEMATCH","ANOMENMATCH","JAHEIRAMATCH","VICONIAMOVE","DORN_ROMANCE_2","HEXXATROMANCEACTIVE",
                "NEERAROMANCEACTIVE","RASAADROMANCEACTIVE","HAERDALISROMANCEACTIVE","NEERA_ROMANCE","RASAAD_ROMANCE","ROMANCEVAMPIRE");
        }

        QuestFact CompanionState(QuestFlow flow,string key)
        {
            switch(key)
            {
                case "HELPVARCI":
                    if(Value("HELPTREMAIN")==3)
                        return Value("TREMAINMOVE")==4 ? Conflict("HELPTREMAIN / TREMAINMOVE") : FirstRecord(flow,"HELPTREMAIN");
                    return FirstRecord(flow,"TREMAINMOVE","HELPTREMAIN","TREMAINQUEST",key);
                case "ASANAPLOT": return Asana(flow,key);
                case "KELDORNPASSESHOUSE":
                    return FirstRecord(flow,"KELDORNLEAVE","KELDORNFAMILYGONE","KELDORNESTATE",key);
                case "BD_SDD223": case "OHN_MIRONDA_PLOT": case "HAERDALISROMANCEACTIVE": return FirstRecord(flow,key);
                case "OHN_PLOT":
                    if(Value(key)>=4) return FirstRecord(flow,key);
                    return FirstRecord(flow,"OHN_REFUGE_BURNED","OHN_ENTER_REFUGE",key);
                case "NEERA_ROMANCE": return FirstRecord(flow,"OHN_BGEEROMANCE");
                case "RASAAD_ROMANCE": return FirstRecord(flow,"OHR_BGEEROMANCE");
                case "ROMANCEVAMPIRE":
                    var names=Captives.Where(k=>Value(k)>0).ToArray();
                    if(names.Length>1) return Conflict(String.Join(" / ",names));
                    return FirstRecord(flow,names.Length==1 ? names[0] : key);
            }
            var partners=game=="BGEE" ? SiegePartners : AmnPartners;
            var partner=flow.Steps.FirstOrDefault(s=>OneOf(s.Key,partners));
            if(partner==null) return Pending();
            string active=partner.Key;
            int? stage=Value(active);
            var check=flow.Steps.FirstOrDefault(s=>s.Key.EndsWith("MATCH",StringComparison.OrdinalIgnoreCase) ||
                s.Key.EndsWith("_ROMANCECHECK",StringComparison.OrdinalIgnoreCase));
            if(stage==2)
            {
                var rivals=partners.Where(k=>Value(k)==2).ToArray();
                if(rivals.Length>1) return Conflict(String.Join(" / ",rivals));
                if(check!=null && game=="BGEE" && Value(check.Key)==2) return Conflict(check.Key+" / "+active);
            }
            if(stage==3 && flow.Steps.Count(s=>Same(s.Key,active) && s.Value==3)>1)
                return CommonRecord(flow,active,QuestResult.Missed,"此戀愛線已中止，原因及場景需另查。",
                    "The romance ended. Check the scene and cause separately.");
            if(stage>0 || check==null) return FirstRecord(flow,active);
            return FirstRecord(flow,check.Key);
        }

        QuestFact Asana(QuestFlow flow,string key)
        {
            int? plot=Value(key);
            if(plot==2) return CommonRecord(flow,key,QuestResult.Missed,"已錯過這次介入。另查行刑結果，不能據此推定曾拒絕。",
                "Intervention missed. Check the execution separately. This does not establish a refusal.");
            if(plot==3) return CommonRecord(flow,key,QuestResult.Active,"救援有進展，向村長核對回報。",
                "Rescue in progress. Check the report to the mayor.");
            if(plot==4 || plot==6) return FirstRecord(flow,key);
            if(plot!=10)
            {
                if(Value("AMASANADEAD")==1)
                    return CommonRecord(flow,"AMASANADEAD",QuestResult.Active,
                        "行刑或死亡旗標已設，請另查死亡計數及村長的回報。",
                        "Execution or death flag set. Verify the death count and the mayor's report.");
                return FirstRecord(flow,key);
            }
            var record=CommonRecord(flow,key,QuestResult.Active,"","");
            if(record.Triggered!=true) return record;
            int? deaths=Value("SPRITE_IS_DEADAMASANA");
            if(deaths>0)
            {
                string proof="ASANAPLOT=10 / SPRITE_IS_DEADAMASANA="+deaths+" ";
                return new QuestFact().Occurred(QuestResult.Missed).Explain(proof+"有死亡紀錄，另查村長的反應。",
                    proof+"Death recorded. Check the mayor's response.");
            }
            return new QuestFact().Explain("ASANAPLOT=10 有不同結局。核對亞珊娜死亡紀錄與村長的回報。",
                "ASANAPLOT=10 covers several endings. Check Asana's death record and the mayor's report.");
        }

        QuestFact CompanionEvent(QuestFlow flow,QuestStep s,string key,int n)
        {
            if(!CompanionArc(flow,flow.Steps[0].Key.ToUpperInvariant())) return null;
            if(OneOf(key,Captives) && n>=1 && n<=6)
                return Recorded(s,n==6 ? QuestResult.Completed : QuestResult.Active,
                    n==6 ? "已重逢交談。" : n>=4 ? "淨化後請核對重逢對話。" : "到墓室核對吸血鬼、遺體與祭壇。",
                    n==6 ? "Reunion conversation recorded." : n>=4 ? "Check the reunion after purification." :
                        "Check the vampire, body and altar in the tomb.");
            if((key.EndsWith("MATCH",StringComparison.Ordinal) && n==1) ||
               (key.EndsWith("_ROMANCECHECK",StringComparison.Ordinal) && (n==1 || n==2)))
            {
                var verified=Recorded(s,QuestResult.Active,"","",true);
                if(verified.Triggered!=true) return verified;
                string tag=key+"="+n+" ";
                return new QuestFact {Eligible=n==1}.Explain(
                    tag+(n==1 ? "資格通過，另查是否展開戀愛。" : "資格未通過，不能視為分手。"),
                    tag+(n==1 ? "Eligibility passed. Check for a romance separately." : "Eligibility failed. This does not establish a breakup."));
            }
            switch(key)
            {
                case "BD_SDD223":
                    return Recorded(s,n==7 ? QuestResult.Completed : QuestResult.Active,
                        n==7 ? "已談過禮物。" : n==6 ? "項鏈製作中，核對計時及賈希拉。" : n==5 ? "卡立德失望，另查製作進度。" :
                        n<=2 ? "向卡立德核對絲線與第二次請託。" : "核對寶石及卡立德的回應。",
                        n==7 ? "Gift discussed." : n==6 ? "Making the necklace. Check the timer and Jaheira." :
                        n==5 ? "Khalid was disappointed. Check crafting separately." : n<=2 ? "Ask Khalid about the thread and second request." :
                        "Check the gem and Khalid's reply.",true);
                case "KELDORNLEAVE":
                    return Recorded(s,n==99 ? QuestResult.Completed : QuestResult.Active,
                        n==99 ? "已談過歸隊。" : n==4 ? "凱東留家，核對等待時間。" : "核對馬戲團及歸隊談話。",
                        n==99 ? "Return discussed." : n==4 ? "Keldorn stayed home. Check the wait." : "Check the circus and return conversation.",true);
                case "KELDORNPASSESHOUSE": case "KELDORNFAMILYGONE": case "KELDORNESTATE":
                    return Recorded(s,QuestResult.Active,"核對凱東家事。家人退場未證實歸隊。","Check Keldorn's family. Their departure does not confirm his return.",true);
                case "OHN_ENTER_REFUGE": case "OHN_REFUGE_BURNED": case "OHN_PLOT":
                    return Recorded(s,key=="OHN_PLOT" && n==6 ? QuestResult.Completed : QuestResult.Active,
                        key=="OHN_PLOT" && n==6 ? "已回報租界事件。" : "回避難所核對特拉娜及租界救援。",
                        key=="OHN_PLOT" && n==6 ? "Enclave rescue reported." : "Check Telana at the refuge and the enclave rescue.",true);
                case "OHN_MIRONDA_PLOT":
                    return Recorded(s,n>=4 ? QuestResult.Completed : QuestResult.Active,
                        n>=4 ? "道別階段已過。再遇另查。" : n==1 ? "先查是否已帶麥酒，再決定是否去旅店。" : "回避難所找米倫達，交酒與道別分開核對。",
                        n>=4 ? "Farewell reached. Check reappearance separately." : n==1 ? "Check for ale before visiting the inn." :
                        "Find Mironda at the refuge. Check delivery and farewell separately.");
                case "HAERDALISROMANCEACTIVE":
                    return Recorded(s,n==3 ? QuestResult.Missed : QuestResult.Active,
                        "這是艾黎與海爾達利的感情。玩家關係另查。","Aerie and Haer'Dalis only. Check the player's romance separately.",true);
                case "ROMANCEVAMPIRE":
                    return Recorded(s,QuestResult.Active,"被擄者身分未明，查四位戀人的 VAMPIRE 紀錄。",
                        "Abduction recorded. Check the four VAMPIRE fields for identity.");
                case "HELPVARCI": case "TREMAINQUEST": case "HELPTREMAIN": case "TREMAINMOVE":
                    if(key=="HELPTREMAIN" && n==2) return Recorded(s,QuestResult.Active,
                        "曾婉拒，可再找崔門核對。","Declined earlier. Check with Tremain again.");
                    if((key=="HELPTREMAIN" && n==3) || (key=="TREMAINMOVE" && n==6)) return Recorded(s,QuestResult.Missed,
                        "已記錄逾期回報。","Late return recorded.");
                    if(key=="TREMAINMOVE" && n==4) return Recorded(s,QuestResult.Completed,"法希已致謝。","Varci's reward recorded.");
                    return Recorded(s,QuestResult.Active,"查崔門、卡森及法希的後續談話。","Check the conversations with Tremain, Casson and Varci.",true);
                case "ASANAPLOT":
                    if(n==4 || n==6) return Recorded(s,QuestResult.Missed,"已轉入善後。核對村長的哀悼對話及死亡計數。",
                        "Rescue missed. Check the mayor's response and the death count.");
                    if(n==1) return Recorded(s,QuestResult.Active,"查村長及行刑地點。","Check the mayor and execution site.");
                    return new QuestFact().Explain("同值有不同來源，請查任務層。","Several sources. Check the quest summary.");
                case "AMASANADEAD":
                    return new QuestFact().Explain("行刑或死亡共用同值，無法確認宣判對話。請查任務層。",
                        "Execution or death can set this value. Sentencing is unconfirmed. Check the quest summary.");
            }
            return null;
        }
    }
}
