namespace ThreeRealms
{
    internal sealed partial class QuestProgress
    {
        static SingleStage[] CoastShared(QuestBook book,string key)
        {
            if(book==QuestBook.Main)
            {
                switch(key)
                {
                    case "MAKEARMOR":
                        return new[] {
                            ConditionStage(0,"持掘地蟲殼（MISC12）找泰龍，確認他是否仍收殼。",
                                "Bring an ankheg shell (MISC12) to Taerom and check whether he still accepts it."),
                            ActiveStage(1,"護甲已訂製，普通件等三天，加急件等一天，再找泰龍取件。",
                                "Armor ordered. Return to Taerom after three days for a regular order or one day for a rush order."),
                            UncertainStage(2,"交件與殼逾期共用此值，請核對護甲（PLAT06）和訂製紀錄。",
                                "Delivery and shell expiry share this value. Check for the armor (PLAT06) and review the order.")
                        };
                    case "HELPFULLER":
                        return new[] {
                            ActiveStage(2,"已接差事，帶弩矢（BOLT01）回去找富勒。",
                                "Bring crossbow bolts (BOLT01) back to Fuller."),
                            DoneStage(1,"弩矢已交給富勒，查看背包與金幣核對回禮。",
                                "Bolts delivered to Fuller. Check your inventory and gold to identify the reward.",shared:true)
                        };
                    case "HELPPHLYDIA":
                        return new[] {
                            ConditionStage(0,"向卓平打聽遺失的書（BOOK16），找到後交給菲莉蒂雅。",
                                "Ask Dreppin about the missing book (BOOK16) and take it to Phlydia."),
                            DoneStage(1,"書已歸還菲莉蒂雅，另查背包有無回禮（MISC17）。",
                                "Book returned to Phlydia. Check your inventory for her gift (MISC17).",shared:true)
                        };
                    case "HELPGURKE":
                        return new[] {
                            ActiveStage(1,"已談過失落的斗篷，帶斗篷（CLCK06）回去找葛克。",
                                "Gurke mentioned his missing cloak. Bring it (CLCK06) back to him."),
                            DoneStage(2,"斗篷委託已結束，查看背包確認是否還留著斗篷（CLCK06）。",
                                "Gurke's request has ended. Check whether you still have the cloak (CLCK06).",shared:true)
                        };
                    case "PIRATETREASURE":
                        return new[] {
                            ActiveStage(1,"莎法娜已催促，再等五天可能離隊。盡快帶書冊（BOOK03）找她。",
                                "Safana has given you five more days. Bring her the tome (BOOK03) before she leaves."),
                            DoneStage(2,"寶藏搜尋已收尾，核對書冊（BOOK03）是否在背包及莎法娜是否同行。",
                                "The treasure search has ended. Check your pack for the tome (BOOK03) and your party for Safana.",shared:true)
                        };
                    case "NADARIN":
                        return new[] {
                            ActiveStage(1,"倉庫事件已有紀錄，確認指定石化蜥蜴（BASILNAD）的生死，再找納達林。",
                                "Check the warehouse basilisk (BASILNAD) before speaking with Nadarin about the incident.",shared:true),
                            DoneStage(2,"倉庫事件已回報，另查背包是否有靴子（BOOT02）。",
                                "The warehouse incident has been reported. Check your pack for the boots (BOOT02).",shared:true)
                        };
                    case "ELDOTHFIGHT":
                        return new[] {
                            ActiveStage(1,"隊內衝突已開始，查看莎兒－蒂爾與亞多士的狀況。",
                                "The party fight has started. Check on Shar-Teel and Eldoth."),
                            UncertainStage(0,"可能尚未交戰，也可能已清除交戰標記。請查看兩人的狀況。",
                                "The fight may be pending or the flag may have cleared. Check both companions.")
                        };
                    case "DORN_SHARTEEL_FIGHT":
                        return new[] {
                            ActiveStage(1,"決鬥已安排，讓多恩與莎兒－蒂爾同行，等她開口。",
                                "The duel is set up. Keep Dorn and Shar-Teel together and wait for her to speak.",2),
                            ActiveStage(2,"莎兒－蒂爾已回應，留意兩人的戰況。",
                                "Shar-Teel has responded. Watch both duelists."),
                            ConditionStage(3,"查看多恩的狀況與後續答話，交談尚待確認。",
                                "Check Dorn's condition and look for his reply. His dialogue is unconfirmed."),
                            ConditionStage(4,"查看莎兒－蒂爾的狀況，確認能否接續認輸對話。",
                                "Check Shar-Teel's condition and whether the concession dialogue is available."),
                            DoneStage(5,"決鬥已收尾，從戰鬥紀錄核對勝負。",
                                "The duel has ended. Check the combat log for the outcome.",shared:true)
                        };
                    case "TALKEDTOGORION":
                        return new[] {
                            ActiveStage(1,"已和葛立安談過出發。若仍在燭堡，辦完差事後再找他。",
                                "Departure has come up with Gorion. If still in Candlekeep, finish your errands and return to him.",shared:true)
                        };
                    case "BD_BRIEL_CORAN":
                        return new[] {
                            DoneStage(1,"身世話題已記錄，另查貝蕾芭拿的交書進度。",
                                "The parentage discussion is recorded. Check Brielbara's book request separately.",shared:true)
                        };
                    case "HELPGERDE":
                        return new[] {
                            ActiveStage(1,"已記下狩獵進度，核對獵殺數後找潔蒂回報，限額為四隻。",
                                "Hunt recorded. Check the count before reporting to Gerde. The limit is four."),
                            DoneStage(2,"狩獵已結案，核對獵殺數與金幣才能分辨是否領酬。",
                                "The hunt has ended. Check the kill count and gold to verify payment.",shared:true)
                        };
                    case "RUFIE":
                        return new[] {
                            ActiveStage(1,"已聽艾伯特說明，帶上引誘物去找來福。",
                                "Albert explained how to lure Rufie. Take the lure and look for the dog.",2),
                            ActiveStage(2,"已觸發來福的反應，確認牠是否跟隨，再回去找艾伯特。",
                                "Check whether Rufie is following you before returning to Albert."),
                            DoneStage(3,"尋狗事件已結束，從艾伯特的答覆核對來福的下落。",
                                "The search has ended. Check Albert's reply to learn Rufie's fate.",shared:true)
                        };
                    case "GAVEANKHEG":
                        return new[] {
                            DoneStage(1,"捐贈已有紀錄，可找威爾頓談。另查遺物是否交出。",
                                "Donation recorded. Speak with Wylton and check separately whether the heirloom was handed over.",shared:true)
                        };
                    case "HELPJARED":
                        return new[] {
                            DoneStage(1,"北極熊事件已有紀錄，找傑瑞德確認是否還有後續答覆。",
                                "The bear encounter is recorded. Check with Jared for any remaining dialogue.",shared:true)
                        };
                    case "RUMORTALKTHALAN":
                        return new[] {
                            ActiveStage(1,"傳聞話題已記錄，若梅立坎仍在等施法，帶頭骨（MISC50）找泰藍提爾。",
                                "Rumor topic recorded. If Melicamp still awaits the spell, bring a skull (MISC50) to Thalantyr.",shared:true)
                        };
                    case "BD_KNIGHT_QUEST":
                        return new[] {
                            ConditionStage(0,"向詩人打聽古代盔甲，再核對背包。",
                                "Ask the bard about the ancient armor and check your pack."),
                            DoneStage(1,"盔甲交付已結案，從對話紀錄核對收件者是騎士或烏卡斯特。",
                                "Armor handover recorded. Check the dialogue log to identify the knight or Ulcaster as the recipient.",shared:true)
                        };
                    case "GREYWOLF":
                        return new[] {
                            UncertainStage(0,"沒有冒領賞金的紀錄，無法確認是否已向奧波雷克澄清。請查看雕刻家的委託。",
                                "No false claim recorded. A correction with Oublek is unconfirmed. Check the sculptor's request."),
                            ActiveStage(1,"已冒領賞金，遇見灰狼時留意對質，另查翡翠懸賞。",
                                "The bounty was claimed under false pretenses. Watch for a confrontation with Greywolf and check the emerald bounty separately.",shared:true)
                        };
                }
            }
            if(book==QuestBook.Expansion)
            {
                switch(key)
                {
                    case "BD_URE7":
                        return new[] {
                            ActiveStage(2,"旅人準備問路，與他交談決定是否指路。",
                                "Speak to the traveler and decide whether to give directions."),
                            ActiveStage(3,"已請旅人離開，留意同行者的回應。",
                                "The traveler was dismissed. Watch for the companion's response."),
                            DoneStage(4,"問路事件已結束，從對話紀錄核對是否指路。",
                                "The encounter has ended. Check the dialogue log to see whether directions were given.",shared:true)
                        };
                    case "BD_SDD700_GF":
                        return new[] {
                            ActiveStage(2,"已要求讓路，向汩汩與線線談通行條件。",
                                "Negotiate passage with Gurgle and Floss."),
                            DoneStage(3,"已獲准通過，另查背包確認謝禮。",
                                "Passage granted. Check your pack for a gift.",shared:true),
                            DoneStage(4,"線線已回應退離安排，查看通道是否暢通。",
                                "Floss has responded to the withdrawal plan. Check the passage."),
                            FailedStage(5,"交涉轉為敵對，查看通道及魚人的狀況。",
                                "Negotiations turned hostile. Check the passage and the fishfolk.",shared:true),
                            DoneStage(6,"交涉進入逃離分支，查看魚人的位置與通路。",
                                "The encounter took the flight branch. Check the fishfolk's positions and the route.",shared:true)
                        };
                    case "BD_210_STATUS":
                        return new[] {
                            ActiveStage(1,"母子的求助已有紀錄，查看兩匹馬的體質，再找森德林。",
                                "The family's request is recorded. Check both horses' Constitution and report back to the boy.",shared:true),
                            ActiveStage(3,"已向森德林回報馬匹的情況，可再與母子交談。",
                                "The horses' condition has been reported. Speak with the mother and son again."),
                            DoneStage(5,"母子後續談話已記錄，分別查看兩匹馬的狀況。",
                                "Follow-up conversation recorded. Check each horse separately.",shared:true)
                        };
                    case "BD_DORN_JOIN":
                        return new[] {
                            ActiveStage(1,"已談過同行安排，先查隊伍名單，若多恩未同行再到聯軍營地找他。",
                                "Travel discussed. Check your roster and look for Dorn at the coalition camp if he is absent.",shared:true)
                        };
                    case "BD_SPOKEN_TIAX":
                        return new[] {
                            DoneStage(1,"已與提亞斯交談，可找科溫確認後續話題。",
                                "Tiax conversation recorded. Speak with Corwin about him.",shared:true)
                        };
                    case "BD_ASHA_DUEL":
                        return new[] {
                            ActiveStage(2,"戰場已安排，找阿莎蒂爾談是否開始單挑。",
                                "The field is ready. Speak with Ashatiel about starting the duel."),
                            ActiveStage(3,"已接受單挑，留意戰場上是否有人介入。",
                                "Duel accepted. Watch for interference on the battlefield."),
                            ActiveStage(1,"單挑已轉為一般交戰，查看戰場上的敵對單位。",
                                "The duel has shifted to open combat. Check for hostile units.",shared:true),
                            FailedStage(-1,"單挑已中斷，查看戰鬥紀錄核對雙方狀況。",
                                "Duel interrupted. Check the combat log for both participants.")
                        };
                    case "BD_PC_MET_STRUNK":
                        return new[] {
                            ActiveStage(1,"已談過儀式，查看召喚現場並找海仙女交談。",
                                "Ritual discussed. Inspect the summoning site and speak to the nereid.",shared:true),
                            ConditionStage(0,"海仙女另查斯特倫克的生死，請先查看召喚現場。",
                                "Inspect the summoning site. The nereid also checks whether Strunk has died.")
                        };
                    case "BD_SDD1248_PLOT":
                        return new[] {
                            ActiveStage(1,"已開始交涉，決定要喝止搜刮財物的士兵或離開。",
                                "Decide whether to stop the looting soldiers or walk away.",shared:true),
                            DoneStage(2,"已選擇離開，查看城堡內士兵的動向。",
                                "You chose to walk away. Check the soldiers' movements in the castle."),
                            DoneStage(3,"已記錄介入劫掠的處置，另查財物是否歸還。",
                                "Intervention recorded. Check whether the goods were returned.",shared:true)
                        };
                }
            }
            return null;
        }
    }
}
