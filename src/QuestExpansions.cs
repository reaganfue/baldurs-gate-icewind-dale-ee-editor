using System;
using System.Linq;

namespace ThreeRealms
{
    internal sealed partial class QuestProgress
    {
        static readonly int[] TrialEnds={12,3,3,6,4};
        static readonly string[] FortOutcomes={"BD_BRIDGEFORT_SAVED","BD_BRIDGEFORT_SURRENDERED","BD_BRIDGEFORT_SABOTAGED"};

        QuestFact SiegeMilestone(QuestFlow flow,QuestStep s,string key,int n)
        {
            if(key=="BD_CAELAR_FATE")
                return Recorded(s,QuestResult.Completed,"凱拉的決定已記錄，參戰情況與終戰結果另查。",
                    "Caelar's decision is recorded. Check participation and the final battle separately.");
            if(key.StartsWith("BD_",StringComparison.Ordinal) && key.EndsWith("_ROMANCEACTIVE",StringComparison.Ordinal))
            {
                if(flow.Steps.Count(t=>Same(t.Key,key) && t.Value==n)>1)
                    return new QuestFact().Explain("同一感情狀態有不同場景，請核對對話。","Several scenes share this relationship state. Check the dialogue.");
                return Relationship(s,n);
            }
            if(FortOutcomes.Contains(key))
            {
                if(FortOutcomes.Count(k=>Value(k)==1)>1) return Conflict("BD_BRIDGEFORT");
                return Recorded(s,QuestResult.Completed,"已記錄橋頭堡的結果，請核對卡立德和營地後續。",
                    "Bridgefort outcome recorded. Check Khalid and the camp.");
            }
            switch(key)
            {
                case "BD_BF_ATTACK": case "BD_BF_ACTION_PLAN": case "BD_BRIDGEFORT_PLOT": case "BD_FISTS_ATTACK":
                    return Recorded(s,QuestResult.Active,"核對卡立德的計畫及橋頭堡結局。","Check Khalid's plan and the outcome at Bridgefort.");
                case "BD_PORIOS_SURRENDER": case "BD_SAREVOK_SWORD":
                    return Recorded(s,QuestResult.Active,"追查寶劍去向，另向愛蒙核對。","Follow the sword's trail and check with Imoen.");
                case "BD_PAMPHLET_RESPONSE": case "BD_FINAL_SPEECH": case "BD_LEFT_THE_PALACE":
                    return Recorded(s,QuestResult.Active,"核對宮殿外的科溫及行軍隊伍。","Check Corwin and the expedition outside the palace.");
                case "BD_SDD350_DISCOVERED_CABAL": case "BD_HEPHERNANN_TALK_BELHIFET":
                    return Recorded(s,QuestResult.Active,"已取得密謀線索，請查海夫南後續。","Plot clue recorded. Follow up on Hephernaan.");
                case "BD_NEERA_PLOT":
                    if(n==15) return new QuestFact().Explain("收齊材料和服藥後的對話共用階段 15。","Collecting ingredients and a later talk both set stage 15.");
                    if(n==13 && !(Value("BD_NEERA_ITEMS")>=0))
                        return Recorded(s,QuestResult.Completed,"藥水已調製。請先核對 BD_NEERA_ITEMS，無法判定服藥反應。",
                            "Potion brewed. Check BD_NEERA_ITEMS before choosing the follow-up.");
                    return Recorded(s,n==13 ? QuestResult.Completed : QuestResult.Active,
                        n==13 ? "藥水已調製完成。另問服藥結果。" : "向涅拉核對材料和服藥反應。",
                        n==13 ? "Potion brewed. Ask about its effects separately." : "Check ingredients and effects with Neera.");
            }
            return null;
        }

        QuestFact PendingTrials(QuestFlow flow)
        {
            foreach(var step in flow.Steps.Where(s=>s.Key.StartsWith("BEGINCHALLENGE",StringComparison.OrdinalIgnoreCase)))
            {
                if(Value(step.Key)!=step.Value) continue;
                var f=Milestone(flow,step);
                if(f!=null && f.Triggered==true)
                    return new QuestFact().Occurred(QuestResult.Active).Explain("已有試煉紀錄。仍需逐場核對及總結算旗標。",
                        "Trial progress recorded. Verify each trial and the final flag.");
            }
            return new QuestFact().Explain("未確認五場試煉的進度。","No confirmed trial progress.");
        }
        QuestFact ThroneMilestone(QuestStep s,string key,int n)
        {
            if(key=="CHALLENGESDONE")
            {
                for(int i=0;i<TrialEnds.Length;i++)
                {
                    string name="BEGINCHALLENGE"+(i+1);
                    int? value=Value(name);
                    if(value!=TrialEnds[i]) return value.HasValue ? Conflict(name+" / CHALLENGESDONE") :
                        new QuestFact().Explain("缺少可讀紀錄 "+name,"Missing readable record "+name);
                }
                // The summary cannot outrank the evidence for an individual trial.
                var trials=QuestFlow.For(game).Where(t=>t.Book==QuestBook.Expansion).SelectMany(t=>t.Steps);
                for(int i=0;i<TrialEnds.Length;i++)
                {
                    string name="BEGINCHALLENGE"+(i+1);
                    var ending=trials.FirstOrDefault(t=>Same(t.Key,name) && t.Value==TrialEnds[i]);
                    if(ending==null || Recorded(ending,QuestResult.Completed,"","").Triggered!=true)
                        return new QuestFact().Explain("缺少可核對的試煉來源 "+name,"Unverified trial source "+name);
                }
                return Recorded(s,QuestResult.Completed,"五場試煉及總結算均已記錄，另查巴爾薩札。",
                    "All five trials and the final flag agree. Check Balthazar next.");
            }
            for(int i=0;i<TrialEnds.Length;i++)
                if(key=="BEGINCHALLENGE"+(i+1))
                {
                    bool done=n==TrialEnds[i];
                    return Recorded(s,done ? QuestResult.Completed : QuestResult.Active,
                        done ? "這一場已結算，其他試煉分開核對。" : "仍在本場試煉中，結算值為 "+TrialEnds[i]+"。",
                        done ? "This trial is resolved. Verify the others individually." : "Trial in progress. Its finish value is "+TrialEnds[i]+".");
                }
            if(key.EndsWith("SUMMONED",StringComparison.Ordinal))
            {
                if(key=="YOSHIMOSUMMONED" && n==2)
                    return new QuestFact().Explain("可能跳過詢問或開場已在隊，不能確認善最現身。",
                        "The question may have been skipped or Yoshimo was already in the party. His appearance is unconfirmed.");
                if(n==2) return new QuestFact().Explain("開場已在隊或重逢都可能寫入 2。請查看隊伍。",
                    "An initial party member and a reunion can both set 2. Check the party.");
                if(n==1 && Same(s.Source,"FATESP.DLG"))
                    return Recorded(s,QuestResult.Active,"命運之靈收到召喚請求。隊員是否加入需另查。",
                        "Summoning requested from the Fate Spirit. Check party membership separately.");
            }
            switch(key)
            {
                case "TALKEDTOFATESP": case "IMOENSPAWNPLANE": case "OHH_HEXXATSPAWNPLANE":
                    return Recorded(s,QuestResult.Active,"回袖珍位面核對同伴是否現身。","Check the Pocket Plane for the companion.");
                case "HEXXATTOBLOVETALKS":
                    if(n==1) return Recorded(s,QuestResult.Active,"計時開始，未確認已交談。","Timer started. The conversation is unconfirmed.");
                    break;
                case "MELISSANJOB": case "DEATHOFGROMNIR": case "MELISSANYAGAKILLJOB":
                case "NYALEEJOB": case "YAGASHURAHEART1": case "NYALEEHEART": case "YAGASHURAHEART": case "SARADUSHSACKED":
                    return Recorded(s,QuestResult.Active,"核對梅麗珊的委託及雅加的動向。","Check Melissan's request and Yaga-Shura's movements.");
                case "SENDAICUTSCENE1": case "SENDAICUTSCENE2": case "SENDAICUTSCENE3": case "SENDAISLAVEFIGHT": case "SENDAIFINALBATTLE":
                    return Recorded(s,QuestResult.Active,"核對仙黛據點的戰鬥與過場，尚未證明勝利。","Check the battles and scenes in Sendai's enclave. Victory is unconfirmed.");
                case "TALKEDTOSAREVOK": case "SAREVOKTOLDPROPOSAL": case "IMOENGIVESOUL": case "SAREVOKOATH":
                    return Recorded(s,QuestResult.Active,"向沙洛佛克核對交易與誓言。","Check Sarevok's deal and oath.");
            }
            return null;
        }

        QuestFact WinterMilestone(QuestStep s,string key,int n)
        {
            switch(key)
            {
                case "HOW_COMPLETED":
                    return Recorded(s,QuestResult.Completed,"靈魂寶石終局已記錄。核對終局演出與日誌。",
                        "Soul gem finale recorded. Check the ending sequence and journal.",true);
                case "GEM_ACTIVE":
                    return Recorded(s,QuestResult.Active,"寶石階段已啟動。另查 HOW_COMPLETED。",
                        "Soul gem phase started. Check HOW_COMPLETED separately.",true);
                case "HJOLLDER_QUEST":
                    if(n==11 && Value("LOOKED_MIRROR")==0) return Conflict("LOOKED_MIRROR / HJOLLDER_QUEST");
                    return Recorded(s,QuestResult.Active,
                        n==13 ? "已記錄出航對話。請確認船隻與隊伍所在，另查終局。" : n>=11 ? "找約勒戴爾核對追擊與出航。" :
                        n>=8 ? "核對暗霜先知、冰鏡和蜜酒之廳的對話。" : "向約勒戴爾核對邀請和埋骨島的線索。",
                        n==13 ? "Departure talk recorded. Check the boat and party location before the finale." : n>=11 ? "Ask Hjollder about pursuit and departure." :
                        n>=8 ? "Check the Gloomfrost Seer, the mirror and the mead hall." : "Check Hjollder's invitation and the Burial Isle clues.");
                case "LOOKED_MIRROR":
                    return Recorded(s,QuestResult.Active,"已出示冰鏡。對質須另查 HJOLLDER_QUEST。","Mirror presented. Check HJOLLDER_QUEST for the confrontation.");
                case "FOUND_SEER": case "HJOLLDER_BANISHED": case "TIERNON_CUT_SCENE":
                    return Recorded(s,QuestResult.Active,"確認薩滿與先知的下一次會面。","Check the next meeting with the shaman or Seer.");
                case "KNOW_ASSASSIN": case "SPOKE_TO_PURVIS":
                    return Recorded(s,QuestResult.Active,"查十鎮使者及波維士的證詞。","Check the envoy's story and Purvis's testimony.");
            }
            return null;
        }

        QuestFact CastleMilestone(QuestFlow flow,QuestStep s,string key,int n)
        {
            switch(key)
            {
                case "MASTER_QUEST":
                    if(n==3 && Same(flow.Steps[0].Key,"MASTER_QUEST"))
                        return new QuestFact().Explain("主堡已開啟。是否折返找霍巴須另查 HOBART_KEEP。",
                            "The keep opened. Check HOBART_KEEP for the conversation with Hobart.");
                    if(n==0) return null;
                    if(n==7) return Recorded(s,QuestResult.Completed,"已記錄返回獨林鎮旅店。核對隊伍位置。",
                        "Return to the inn in Lonelywood recorded. Check the party's location.");
                    return Recorded(s,QuestResult.Active,n==6 ? "已到決戰，確認擊敗幽魂及返程。" : "核對霍巴的線索與主堡通道。",
                        n==6 ? "Final encounter reached. Check the shades and the return trip." : "Check Hobart's clues and the way into the keep.");
                case "HOBART_TOLD": case "KNOW_LUREMASTER": case "HOBART_KEEP":
                    return Recorded(s,QuestResult.Active,"核對幽魂的謎題及霍巴的說法。","Check the riddle and Hobart's account.");
                case "SPIRITS_FREED":
                    return Recorded(s,n==4 ? QuestResult.Completed : QuestResult.Active,
                        "核對已釋放的幽魂與主堡入口。","Check the freed spirits and the keep entrance.");
            }
            return null;
        }
    }
}
