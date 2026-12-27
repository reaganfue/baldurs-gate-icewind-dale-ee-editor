namespace ThreeRealms
{
    internal sealed partial class QuestProgress
    {
        static SingleStage[] CoastStages(QuestBook book, string key)
        {
            if(book==QuestBook.Expansion)
            {
                switch(key)
                {
                    case "BD_SDD311_MOVING_CRATES":
                        return new[]
                        {
                            ActiveStage(1, "已接搬箱差事，把二十件糧食放進河岸箱。", "Move twenty supplies to the riverside crate.", 2),
                            ActiveStage(2, "河岸箱已裝滿二十件，回去向雷德報告。", "The riverside crate has enough supplies. Report to the quartermaster.", 3),
                            ActiveStage(3, "雷德要求搬回去，把二十件糧食放回原箱。", "The quartermaster wants twenty supplies back in the original crate.", 4),
                            ActiveStage(4, "原箱數量已足，找雷德領謝禮。", "The original crate has enough supplies. Return to the quartermaster.", 5),
                            DoneStage(5, "雷德已結清搬箱差事，可查藥水與經驗紀錄。", "The quartermaster settled the job. Check the potions and experience log.")
                        };
                    case "BD_SDD328_LUCKYCHARM":
                        return new[]
                        {
                            ActiveStage(1, "已答應找幸運靴，找工匠訂製合腳的靴子。", "You promised to find lucky boots. Ask the craftsman for a custom pair."),
                            ActiveStage(2, "靴子已訂製，等一天再向工匠取貨。", "The boots are on order. Return to the craftsman in a day.", 3),
                            ActiveStage(3, "已取得訂製靴，帶去給赫夫達爾試穿。", "Take the new boots to Helvdar to try on."),
                            DoneStage(4, "赫夫達爾收下了合腳的靴子。", "Helvdar accepted the boots."),
                            FailedStage(5, "赫夫達爾識破了用別的靴子蒙混的企圖。", "Helvdar saw through the attempted substitution."),
                            FailedStage(6, "赫夫達爾已指責隊伍失約，這條委託失敗。", "Helvdar accused the party of breaking its promise.")
                        };
                    case "BD_MUNSCH_PLOT":
                        return new[]
                        {
                            ActiveStage(1, "蒙施已打招呼，繼續跟他談。", "Munsch has greeted you. Finish the conversation.", 2),
                            ActiveStage(2, "初談已結束，向哨衛提出找蒙施的要求。", "After the introduction, ask the sentry for Munsch.", 3),
                            ActiveStage(3, "哨衛已找來蒙施，等他走近再交談。", "The sentry has summoned Munsch. Wait for him to approach.", 4),
                            ActiveStage(4, "已說明來意，繼續談放行。", "You explained your business. Finish discussing passage.", 5),
                            ActiveStage(5, "蒙施準備放行，等哨衛處理並查看門口。", "Munsch has arranged passage. Wait and check the gate.", 6),
                            DoneStage(6, "哨衛已放行，從橋頭堡入口通過。", "The guards granted passage. Use the bridgehead entrance.")
                        };
                    case "BD_AILEENS_HUSBAND":
                        return new[]
                        {
                            ActiveStage(1, "艾琳在尋夫，找到弗瑞茲並轉告她的消息。", "Aileen is looking for her husband. Speak to Fritz.", 2),
                            ActiveStage(2, "弗瑞茲已知情，回到艾琳所在區域。", "Fritz has been told. Return to Aileen's area.", 3),
                            ActiveStage(3, "兩人準備對質，留在現場等交談結束。", "The confrontation is set. Stay until the exchange ends.", 4),
                            DoneStage(4, "艾琳在對質後離開，可查日誌確認收尾。", "Aileen left after the confrontation. Check the journal for details.")
                        };
                    case "BD_REFUGEES":
                        return new[]
                        {
                            ActiveStage(1, "已接受加拉森的委託，找帕倫商量難民去向。", "You took Garachen's request. Discuss the refugees with Perren.", 2),
                            ActiveStage(2, "帕倫已致謝，回去向加拉森交代。", "Perren has thanked you. Report back to Garachen.", 3),
                            DoneStage(3, "加拉森已結束交涉並離場。", "Garachen ended the negotiations and left.")
                        };
                    case "BD_210_TAJIK_HELP":
                        return new[]
                        {
                            ConditionStage(1, "森德林有未能說服塔吉克的回報選項，另查馬匹體質。", "Sender can hear that Tajik declined. Check the horse's constitution separately."),
                            ConditionStage(2, "森德林有仍在奔走的答覆，向他核對馬匹近況。", "Sender has a reply for work in progress. Ask about the horse's condition.")
                        };
                    case "BD_FOEHAMMER_BLESSING":
                        return new[]
                        {
                            ActiveStage(1, "已談妥拼合神像，核對殘片後聽神像的回應。", "Check the statue fragments after discussing repairs, then listen for a response.", 2),
                            DoneStage(2, "神像已回應，查日誌確認衛士生死對結果的影響。", "The statue responded. Check the journal for the outcome involving the guards.")
                        };
                    case "BD_URE10":
                        return new[]
                        {
                            ActiveStage(1, "攔路者已注意到隊伍，跟列巴斯談沙洛佛克。", "The highwaymen spotted you. Discuss Sarevok with their spokesman.", 2),
                            ActiveStage(2, "列巴斯決定離開，留意同夥的喊話。", "The spokesman decided to leave. Listen for his companion.", 3),
                            DoneStage(3, "同夥已喊他回來，查看道路是否暢通。", "His companion called after him. Check the road for passage.")
                        };
                    case "BD_PHOSSEY_PLOT":
                        return new[]
                        {
                            ActiveStage(1, "石手指了路，到牆東找佛西。", "Follow Stonehand's directions east of the wall to Phossey.", 2),
                            ActiveStage(2, "工班已現身，與佛西或工人交談。", "The crew has arrived. Speak to Phossey or the workers.", 3),
                            ActiveStage(3, "已與工班接觸，向佛西確認弓箭手的位置。", "Contact made with the crew. Ask Phossey where the archers are.", shared:true),
                            ActiveStage(4, "弓箭手仍威脅工班，清除附近的弓箭手。", "Archers still threaten the crew. Clear them out.", 5),
                            ActiveStage(5, "地區已核對弓箭手，回牆邊查看工班動作。", "The area checked the archers. Check the crew at the wall.", 6),
                            ActiveStage(6, "工班已部署引信，退開等候。", "The crew set the fuse. Stand clear and wait.", 7),
                            ActiveStage(7, "引信計時已到，等破牆演出結束。", "The fuse timer expired. Wait for the breach.", 8),
                            DoneStage(8, "地道障礙已清除，可找佛西談後續。", "The tunnel is clear. Speak to Phossey for follow-up."),
                            DoneStage(9, "工班事件已有後續對話，查看日誌核對內容。", "A follow-up conversation was recorded. Check the journal for details.", shared:true)
                        };
                    case "BD_PLAYERCHEST":
                        return new[]
                        {
                            ConditionStage(0, "尚沿用出發前的箱子，轉移前先查原箱。", "Check the original chest before the first transfer."),
                            ActiveStage(1, "儲物箱已移到海岸大橋，在當地營地取物。", "Your chest is at Coast Way Crossing. Retrieve items there.", 2),
                            ActiveStage(2, "儲物箱已移到巨魔之爪森林，到森林營地取物。", "Your chest is at the Troll Claw Woods camp. Retrieve items there.", 3),
                            DoneStage(3, "儲物箱已移到聯軍營地，到營中查找。", "The chest has moved to the Coalition Camp. Look for it there.")
                        };
                    case "BD_VICONIA_JOIN":
                        return new[]
                        {
                            ConditionStage(1, "符合維康妮亞的初談條件，找她交談。", "Viconia's opening dialogue condition is met. Talk to her."),
                            ActiveStage(2, "已談過開場話題，再找維康妮亞談招募。", "The introduction is recorded. Ask Viconia about joining.", 3),
                            DoneStage(3, "已回應維康妮亞的後續對話，查隊伍名單確認是否加入。", "A follow-up with Viconia was recorded. Check the roster for membership.", shared:true)
                        };
                }
            }
            if(book==QuestBook.Main)
            {
                switch(key)
                {
                    case "BRANWEN_FREED":
                        return new[]
                        {
                            ActiveStage(1, "市集的布朗溫仍是石像，用解除石化卷軸救她。", "Branwen is petrified at the carnival. Use a Stone to Flesh scroll.", 2),
                            DoneStage(2, "布朗溫已解除石化，想招募就跟她交談。", "Branwen is free of petrification. Speak to her about joining.")
                        };
                    case "HELPNASHKELLWOMAN":
                        return new[]
                        {
                            ActiveStage(1, "已答應找喬瑟夫，到礦坑尋找綠岩戒指並帶回給妻子。", "Search the mines for Joseph's greenstone ring and take it to his wife."),
                            DoneStage(2, "喬瑟夫妻子的委託已收尾，查日誌核對結局。", "The request from Joseph's wife has closed. Check the journal for the outcome.", shared:true),
                            DoneStage(3, "已交戒指向妻子證實喬瑟夫的死訊。", "You returned the ring and reported Joseph's death.")
                        };
                    case "CHAPTER":
                        return new[]
                        {
                            ConditionStage(0, "燭堡序章，找葛立安確認出發安排。", "Prologue in Candlekeep. Ask Gorion about leaving."),
                            ConditionStage(1, "第一章，與魔寵交談並另查入城紀錄。", "Chapter one. Talk to your familiar and check town visits separately."),
                            ConditionStage(2, "第二章，前往那西凱礦坑前先確認通行許可。", "Chapter two. Check access to the Nashkel mines."),
                            ConditionStage(3, "第三章，查日誌確認強盜營地的位置。", "Chapter three. Check your journal for the bandit camp."),
                            ConditionStage(4, "第四章，到披風森林確認礦坑水閘進度。", "Chapter four. Check the floodgate in Cloakwood."),
                            ConditionStage(5, "第五章，向魔寵問話並核對柏德之門入城紀錄。", "Chapter five. Talk to your familiar and check access to Baldur's Gate."),
                            ConditionStage(6, "第六章，查燭堡日誌確認指控與逮捕進度。", "Chapter six. Check the Candlekeep journal for accusations and arrest."),
                            ConditionStage(7, "第七章，先看所在地分辨本篇尾聲與龍矛序幕。", "Chapter seven. Check your location to distinguish the finale from the Siege prologue.")
                        };
                    case "EVALTQUEST":
                        return new[]
                        {
                            ActiveStage(1, "已答應找伊凡，追查藍女巫的線索並將遺體帶回。", "Follow the blue witch lead and bring back the remains of the missing boy.", 2),
                            DoneStage(2, "已把伊凡的遺體帶回伊佛特處。", "You returned the remains to Evalt.")
                        };
                    case "THERELLA":
                        return new[]
                        {
                            ActiveStage(1, "到塔內找到道爾頓，跟他提起母親瑟瑞拉。", "Find Dalton in the tower and mention his mother Therella."),
                            ActiveStage(2, "道爾頓已離塔，回瑟瑞拉處確認他的安危。", "Dalton left the tower. Ask Therella about his safety."),
                            DoneStage(9, "瑟瑞拉憂心地結束話題，道爾頓的安危仍需另查。", "Therella closed the discussion in distress. Check Dalton's safety separately.")
                        };
                    case "TAMAH_FREED":
                        return new[]
                        {
                            ActiveStage(1, "塔瑪仍被石化，對石像施放解除石化。", "Tamah is petrified. Cast Stone to Flesh on the statue.", 2),
                            DoneStage(2, "塔瑪已恢復原貌，可找她交談。", "Tamah is restored. Speak to her.")
                        };
                    case "BREVLIKROBBED":
                        return new[]
                        {
                            ActiveStage(1, "與貝佛力克的交涉暫停，再找他談條件。", "Negotiations stalled. Speak to Brevlik again.", shared:true),
                            ActiveStage(2, "貝佛力克已重啟交涉，決定索取補償或拒絕。", "Brevlik reopened negotiations. Discuss compensation or decline.")
                        };
                    case "SILKEPAYMENT":
                        return new[]
                        {
                            ActiveStage(300, "加瑞克開價三百，向喜兒可核對條件。", "Garrick offered 300 gold. Confirm the terms with Silke."),
                            ActiveStage(200, "喜兒可開價兩百，接差事前可先議價。", "Silke offered 200 gold. Negotiate before accepting."),
                            ActiveStage(400, "喜兒可提高到四百，完成差事後再找她談領款。", "Silke raised the offer to 400 gold. Discuss payment after the job.")
                        };
                    case "FERGUS1":
                        return new[]
                        {
                            ActiveStage(1, "費加斯在等天使石戒指，找到後帶去交給他。", "Find an angel skin ring and bring it to Fergus.", 2),
                            DoneStage(2, "費加斯已收下戒指。", "Fergus accepted the ring.")
                        };
                    case "HELPBJORNIN":
                        return new[]
                        {
                            ActiveStage(2, "已受布寧委託，清剿半食人魔後回去報告。", "Hunt the half-ogres and report back to Bjornin.", 1),
                            DoneStage(1, "布寧已結算清剿委託，可查看盾牌與聲望。", "Bjornin settled the bounty. Check your shield and reputation.")
                        };
                    case "HELPGAXIR":
                        return new[]
                        {
                            ActiveStage(1, "已談好預言的代價，帶榍石去見蓋瑟。", "Bring a sphene gem to Gaxir for the promised prophecy.", 2),
                            DoneStage(2, "蓋瑟已收下榍石並給出預言。", "Gaxir accepted the sphene and gave his prophecy.")
                        };
                    case "HELPORDULINIAN":
                        return new[]
                        {
                            ActiveStage(1, "已接下尋物委託，找回失物護符交還奧都林南。", "Recover the lost amulet and return it to Ordulinian.", 2),
                            DoneStage(2, "奧都林南已收回失物護符。", "Ordulinian has his amulet back.")
                        };
                    case "HELPDRIENNE":
                        return new[]
                        {
                            ConditionStage(0, "小貓尚待交還，到瀑布下找牠再回德莉恩處。", "Look below the falls and return the kitten to Drienne."),
                            DoneStage(1, "小貓已交還德莉恩，查日誌確認回禮。", "The kitten was returned to Drienne. Check the journal for her response.", shared:true)
                        };
                    case "ASKEDDRYAD":
                        return new[]
                        {
                            ActiveStage(1, "已問過救樹的回報，決定是否堅持要樹靈承諾。", "You asked about payment. Decide whether to insist on a promise."),
                            ActiveStage(2, "已堅持索取報酬，處理卡多和克姆後找樹靈。", "You insisted on payment. Deal with Caldo and Krumm, then see the dryad.")
                        };
                    case "HELPCORDYR":
                        return new[]
                        {
                            ActiveStage(1, "柯達已說明漁場困境，若西爾已死就向他回報。", "Cordyr explained the fishing dispute. Report back if Sil is dead.", 2),
                            DoneStage(2, "柯達已聽完西爾死後的回報。", "Cordyr received your report after Sil's death.")
                        };
                    case "GOLDENPANTALOONS":
                        return new[]
                        {
                            ActiveStage(1, "已接洗衣差事，帶金色泡褲回友善之臂找貴族。", "Return the Golden Pantaloons to the noble at the Friendly Arm.", 2),
                            DoneStage(2, "已將金色泡褲還給貴族。", "The noble has the Golden Pantaloons back.")
                        };
                    case "HELPNEMPHRE":
                        return new[]
                        {
                            ActiveStage(1, "奈菲兒在等阿肯恩的血玉髓護身符，找到後交給她。", "Find Arkion's bloodstone amulet and take it to Nemphre.", 2),
                            DoneStage(2, "已交付護身符，可查看卷軸。", "The amulet was handed over. Check your scrolls.")
                        };
                    case "HELPQUINN":
                        return new[]
                        {
                            ActiveStage(1, "奎恩想找朋友的遺物，帶回涅斯特的匕首。", "Recover Nester's dagger for Quinn.", 2),
                            DoneStage(2, "奎恩已收下涅斯特的匕首。", "Quinn accepted Nester's dagger.")
                        };
                    case "HELPSHAELLA":
                        return new[]
                        {
                            ActiveStage(1, "已談過蕾拉的委託，找到未知巨典後回報雪拉。", "Find the unknown tome sought for Leira and report to Shaella.", 2),
                            DoneStage(2, "已向雪拉回報找到巨典。", "You reported finding the tome to Shaella.")
                        };
                    case "XVARTSDEAD":
                        return new[]
                        {
                            ConditionStage(0, "法特怪死亡數未達八，保護乳牛並清除法特怪。", "Fewer than eight xvarts are down. Protect the cow and clear the attackers."),
                            ConditionStage(8, "法特怪死亡數達八，先確認乳牛活著再找胡瑞可。", "Eight xvarts counted. Check that the cow lives before speaking to Hulrik.")
                        };
                    case "NASHKELLADVENTURES":
                        return new[]
                        {
                            ActiveStage(1, "木拉死後已聽過瓦羅的消息，追查披風森林礦坑。", "You heard Volo's news after Mulahey died. Investigate the Cloakwood mine."),
                            ActiveStage(2, "披風森林的後續話題已準備好，再去找瓦羅。", "The Cloakwood follow-up is ready. Speak to Volo again.", 3, shared:true),
                            DoneStage(3, "已聽完瓦羅的後續消息。", "Volo finished his follow-up account.")
                        };
                    case "KIVANFIGHT":
                        return new[]
                        {
                            UncertainStage(0, "齊馮與維康妮亞的衝突可能尚未發生或已重設，查雙方近況。", "Kivan and Viconia's conflict may be untouched or reset. Check both companions."),
                            ActiveStage(1, "齊馮已威脅維康妮亞，留意兩人相見時的行動。", "Kivan threatened Viconia. Watch their next encounter.")
                        };
                    case "TIAXFIGHT":
                        return new[]
                        {
                            UncertainStage(0, "提亞斯和奎里的衝突可能尚未發生或已重設，查隊伍紀錄。", "Tiax and Quayle's conflict may be untouched or reset. Check the roster."),
                            ActiveStage(1, "提亞斯已威脅奎里，留意兩人是否離隊或動手。", "Tiax threatened Quayle. Watch for departure or combat.")
                        };
                    case "TAMOKOMOVE":
                        return new[]
                        {
                            ActiveStage(1, "初談後多茂子已離開，再會前核對伊爾坦的救援進度。", "Tamoko left after the first meeting. Check Eltan's rescue before meeting again.", 3),
                            ActiveStage(2, "多茂子已離開前次交涉，到末次會面地點確認她能否出場。", "Tamoko left the earlier talks. Check for her at the final meeting site.", shared:true),
                            ActiveStage(3, "再會已談及伊爾坦，另查公爵的救援結果。", "Eltan came up at the second meeting. Check the duke's rescue separately.", shared:true),
                            DoneStage(4, "末次會面已放走多茂子，成就另查。", "Tamoko was allowed to leave at the final meeting. Check achievements separately.")
                        };
                    case "BURY_RILSA":
                        return new[]
                        {
                            ActiveStage(1, "里爾薩的遺體留在原地，向馬格瑞布說明。", "Rilsa's body was left in place. Tell Magreb.", 3),
                            ActiveStage(2, "已下葬里爾薩，向馬格瑞布回報安葬。", "Rilsa was buried. Report the burial to Magreb.", 4),
                            DoneStage(3, "已向馬格瑞布回報遺體留在原地。", "You told Magreb the body was left in place."),
                            DoneStage(4, "已向馬格瑞布回報下葬，可查看日誌。", "You reported the burial to Magreb. Check the journal.")
                        };
                    case "RASAAD_PLOT":
                        return new[]
                        {
                            ActiveStage(1, "已在那西凱初談，帶拉薩德同行並留意暗月動向。", "After the Nashkel introduction, travel with Rasaad and watch for the Dark Moon.", 2),
                            ActiveStage(2, "暗月伏擊正在準備，留意遭遇並在戰後交談。", "A Dark Moon ambush is being prepared. Speak after the encounter.", 3),
                            ActiveStage(3, "可與拉薩德談伏擊，循線找索雷姆。", "Discuss the ambush with Rasaad and look for Sorrem.", 4),
                            ActiveStage(4, "已與索雷姆對質，繼續追問山地線索。", "You confronted Sorrem. Follow up on the mountain lead.", 5),
                            ActiveStage(5, "山地線索已有紀錄，查看世界地圖確認地點。", "The mountain lead is recorded. Check the world map for the location.", shared:true)
                        };
                }
            }
            return null;
        }
    }
}
