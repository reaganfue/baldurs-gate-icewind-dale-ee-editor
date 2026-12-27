namespace ThreeRealms
{
    internal sealed partial class QuestProgress
    {
        static SingleStage[] AmnStages(QuestBook book, string key)
        {
            if (book == QuestBook.Expansion)
            {
                switch (key)
                {
                    case "RASAADROMANCEACTIVE":
                        return new[] {
                            ConditionStage(1, "拉薩德的關係仍在發展，可留意他的同行對話。", "Watch for Rasaad's conversations while the romance develops."),
                            ConditionStage(2, "關係已確認，仍需符合拉薩德各段談話的條件。", "The romance is confirmed. Each conversation with Rasaad has its own requirements."),
                            ConditionStage(3, "拉薩德的關係已中止，這是後續對話核對的條件。", "Later dialogue checks this value for an ended romance with Rasaad.")
                        };
                    case "HEXXATTOBLOVETALKS":
                        return new[] {
                            ConditionStage(0, "資料片談話尚未計時，先確認與赫克塞特的戀愛關係。", "The first expansion talk has no timer yet. Check the romance with Hexxat."),
                            ActiveStage(1, "首段談話已開始計時，等赫克塞特談起梅麗珊。", "The first talk is on a timer. Wait for Hexxat to bring up Melissan."),
                            ConditionStage(2, "這是赫克塞特談梅麗珊動機的條件，可留意隊內談話。", "Watch for Hexxat's conversation about Melissan's motives."),
                            ConditionStage(6, "這個進度對應赫克塞特談主角屢次涉險的話題。", "This count allows a conversation about the risks you keep taking."),
                            ConditionStage(8, "赫克塞特有話想說，請確認她在隊且場景適合交談。", "Hexxat has news to share. Check that she is in the party and able to talk here.")
                        };
                    case "OHD_INSCRIBED_SAEMON":
                        return new[] {
                            ActiveStage(1, "神罰錄已寫下哈瓦里安。回阿姆凱薩時核對兩座巢穴與巴爾薩札的結局。", "Saemon's name is in the scroll. Check both enclaves and Balthazar's fate on returning to Amkethran.", 2),
                            DoneStage(2, "阿姆凱薩已安排後續事件，留意哈瓦里安的登場。", "Amkethran has scheduled the follow-up. Watch for Saemon's appearance.")
                        };
                    case "TALKEDONCESENPRI":
                        return new[] {
                            ConditionStage(0, "初次交涉尚無紀錄，祭司仍可用威脅開場。", "The priest can still open with the initial threat."),
                            DoneStage(1, "已回應祭司的威脅，交戰情況請另查巢穴現場。", "You answered the priest's threat. Check the enclave for signs of combat.")
                        };
                }
            }
            if (book == QuestBook.Main)
            {
                switch (key)
                {
                    case "OHD_PLOT":
                        return new[] {
                            ConditionStage(0, "尚無接受委託的紀錄，與多恩談庇護者的差事。", "No agreement is recorded. Ask Dorn about his patron's errand."),
                            FailedStage(-1, "與多恩的合作轉為敵對，初遇或後續談話都可能造成這個結果。", "Relations with Dorn turned hostile during an initial or later conversation.", true),
                            ActiveStage(1, "已接下對付博拉德的差事，處理後再與多恩交談。", "Deal with Bollard and speak to Dorn again.", 2),
                            ActiveStage(2, "多恩提到特普芬，向特爾溫打聽去向。", "Dorn has mentioned Terpfen. Ask Telwyn where to look.", 3),
                            ActiveStage(3, "下一站是商貿集會。當地還會核對特普芬的死亡紀錄。", "Visit the trading gathering. The area also checks for a record of Terpfen's death.", 4, true),
                            ActiveStage(4, "商貿集會的進度已更新，留意旅途中的後續遭遇。", "The gathering stage has advanced. Watch for an encounter as you travel.", 5),
                            ActiveStage(5, "後續遭遇已安排，到現場繼續談判。", "The encounter is scheduled. Continue negotiations on site.")
                        };
                    case "OHH_CABRINA":
                        return new[] {
                            ActiveStage(1, "首次會面已開始計時，等赫克塞特安排卡賓娜現身。", "The first meeting timer has started. Wait for Hexxat to arrange Cabrina's appearance.", 2),
                            ActiveStage(2, "已安排首次會面，見到卡賓娜時詢問委託。", "The first meeting is arranged. Ask Cabrina about the job when she appears.", 3),
                            ActiveStage(3, "已接下受龍的委託，處理後找赫克塞特談。", "Take care of the Shou Lung assignment and speak with Hexxat.", 4),
                            ActiveStage(4, "已談過受龍的後續，等赫克塞特安排第二次會面。", "You discussed Shou Lung. Wait for Hexxat to arrange another meeting.", 5),
                            ActiveStage(5, "第二次會面正在計時，等卡賓娜再度出現。", "The second meeting timer is running. Wait for Cabrina to return.", 6),
                            ActiveStage(6, "卡賓娜已安排再度現身，向她詢問下一件差事。", "Cabrina's return is scheduled. Ask her about the next assignment.", 7),
                            ActiveStage(7, "已接下未驗者之墓的委託，找赫克塞特談動身。", "You accepted the tomb assignment. Discuss departure with Hexxat.", 8),
                            ActiveStage(8, "已答應前往墓穴，確認傳送後探索墓穴並返回。", "You agreed to go. Check that the transfer took place, explore the tomb and return.", 9),
                            ActiveStage(9, "返回過場已記錄，向卡賓娜回報裹屍布的結果。", "The return scene is recorded. Report the shroud's fate to Cabrina.", 10),
                            ActiveStage(10, "已回報裹屍布的結果，再與赫克塞特談自由。", "You reported the shroud's fate. Speak with Hexxat about her freedom.", 11),
                            DoneStage(11, "已談完赫克塞特恢復自由的事，裹屍布去向可查背包。", "The conversation about Hexxat's freedom is complete. Check your inventory for the shroud.")
                        };
                    case "GORFMAZZYTALK1":
                        return new[] {
                            ActiveStage(1, "已回應瑪茲，陪她向競技場主持人問戈爾夫的去向。", "You answered Mazzy. Go with her to ask the arena host about Gorf.", 2),
                            DoneStage(2, "瑪茲已向主持人問過戈爾夫的去向，勝負另查決鬥現場。", "Mazzy asked the host about Gorf. Check the arena for the duel's outcome.")
                        };
                    case "ANOMENTRIALONOWN":
                        return new[] {
                            ActiveStage(1, "阿諾門自行赴審，等騎士團作出裁決。", "Anomen went alone. Wait for the Order's decision.", 2, true),
                            ActiveStage(2, "受審已結算，重逢時問阿諾門是否受封並回應歸隊請求。", "The trial is over. Ask Anomen about knighthood and respond to his request to rejoin.", 3),
                            DoneStage(3, "重逢時已回應歸隊請求，請核對隊伍名單。", "You answered Anomen's request to rejoin. Check the party roster.")
                        };
                    case "DROWGUEST":
                        return new[] {
                            ConditionStage(0, "商人還沒收到請託，交談前先確認卓爾偽裝。", "The request is still open. Check your drow disguise before approaching the merchant."),
                            DoneStage(1, "已請商人招待來客，進城前另查守衛態度。", "You asked the merchant to receive the guests. Check the guards' disposition before entering.")
                        };
                    case "HELPGINIA":
                        return new[] {
                            ActiveStage(1, "已答應找走私販，向吉妮亞追問克雷米的線索。", "You agreed to find a smuggler. Ask Ginia about Chremy.", 2),
                            ActiveStage(2, "吉妮亞要你對付克雷米，處理後確認船位再回報。", "Deal with Chremy, check passage with the smuggler and report to Ginia.", 3),
                            DoneStage(3, "吉妮亞已道謝告別，走私船的安排可找卡拉漢確認。", "Ginia said her goodbyes. Check the passage arrangements with Calahan.")
                        };
                    case "KRUINTALKED":
                        return new[] {
                            ConditionStage(0, "尚無交談紀錄，先查看隊伍是否帶著銀劍劍刃。", "No reply is recorded. Check whether the party carries the silver blade."),
                            DoneStage(1, "已首次回覆庫魯因，劍刃去向請查背包。", "You gave Kruin your first reply. Check your inventory for the blade.")
                        };
                    case "SAMIAPREEMPTED":
                        return new[] {
                            ConditionStage(0, "尚無揭破計畫的紀錄，留意墓穴中的伏擊條件。", "The plot is still unexposed. Check the tomb for signs of an ambush."),
                            DoneStage(1, "已當面拆穿莎米亞，進墓穴後留意她一行人的動向。", "You confronted Samia about her plot. Watch her group in the tomb.")
                        };
                    case "MADULFMISTAKE":
                        return new[] {
                            ActiveStage(1, "小屋已安排會面，找洛伊德問清馬道夫的誤會。", "A meeting is arranged at the cabin. Ask Lloyd about the misunderstanding over Madulf.", 2),
                            DoneStage(2, "已請洛伊德解釋誤會，同盟進度請另查馬道夫的委託。", "You asked Lloyd for an explanation. Check Madulf's quest for the alliance.")
                        };
                    case "BG1PANTALOONS":
                        return new[] {
                            ConditionStage(0, "開場尚未登記黃金泡褲，確認隊伍持有 MISC47。", "The opening check is pending. Look for the Golden Pantaloons (MISC47) in party inventory."),
                            DoneStage(1, "開場已登記黃金泡褲，鍛造前再核對實物。", "The opening scene registered the Golden Pantaloons. Check for the item before forging.")
                        };
                    case "JERMIENJOB":
                        return new[] {
                            UncertainStage(0, "尚未接案與放棄尋找都可能是零，請向傑米恩確認。", "Zero can mean the job was never accepted or was abandoned. Check with Jermien."),
                            ActiveStage(1, "已答應尋血。帶著擬形怪之血回報，或告訴傑米恩要放棄。", "Bring mimic blood to Jermien or tell him you are giving up the search."),
                            DoneStage(2, "已交付擬形怪之血，繼續對話並核對贈劍與經驗。", "You handed over the blood. Finish the conversation and check for the sword and experience.")
                        };
                    case "OHN_HAYES_DROP":
                        return new[] {
                            ConditionStage(0, "海耶斯的遺物尚無處理紀錄，還需核對地區與人物狀態。", "No relic event is recorded. Check Hayes's status and location."),
                            DoneStage(1, "已處理海耶斯的遺物，查看地上與背包確認去向。", "The relic event ran. Check the ground and inventory for Hayes's belongings.")
                        };
                    case "OHN_KNOCKTOR_PLOT":
                        return new[] {
                            ActiveStage(1, "已見過諾克托，再向他問製作費與材料。", "You met Knocktor. Ask about his fee and materials.", 2),
                            ActiveStage(2, "已聽過報價，帶銀項鍊、兩顆鑽石和三千金幣給諾克托。", "Bring Knocktor a silver necklace, two diamonds and 3,000 gold.", 3),
                            ActiveStage(3, "已談妥交付材料與費用，等製作過場結束再領取護身符。", "The crafting agreement is recorded. Wait for the scene to end and collect the talisman.", 4),
                            DoneStage(4, "已談到交件，核對背包中的護身符，再向諾克托道謝。", "The handover dialogue is recorded. Check your pack for the talisman and thank Knocktor."),
                            DoneStage(5, "交件後已道謝，可在背包確認護身符去向。", "You thanked Knocktor after delivery. Check your pack for the talisman.")
                        };
                    case "OHN_KING_PLOT":
                        return new[] {
                            ConditionStage(0, "國王還在猜測隊伍的來意，與他交談並回應。", "The king is guessing why you came. Speak with him and reply."),
                            DoneStage(1, "已回答國王的猜測，再找他談後續委託。", "You answered the king's guess. Ask him about further work.")
                        };
                    case "OHN_BARAD_PLOT":
                        return new[] {
                            ActiveStage(1, "已問起失蹤的貓，再向巴拉打聽要找的八隻貓。", "You asked about the missing cats. Ask Barad about all eight.", 2),
                            ActiveStage(2, "已談到八隻貓，若要幫忙就到森林找齊後回報。", "You discussed the eight cats. To help, find all eight in the forest and return to Barad.", 3),
                            ActiveStage(3, "巴拉已確認八隻貓，再與他談第九隻丁斯。", "Barad accounted for all eight cats. Ask him about the ninth, Dings.", 4),
                            ActiveStage(4, "已談到接手丁斯，帶牠回去再與巴拉談一次。", "The handover of Dings is recorded. Take the cat back to Barad for another conversation.", 5),
                            DoneStage(5, "巴拉已在後續談話中收回丁斯。", "Barad took Dings back in a later conversation.")
                        };
                    case "OHN_MERETH_PLOT":
                        return new[] {
                            ActiveStage(1, "梅勒斯在橋區拒談，到避難所再見她。", "Mereth refused to talk in the Bridge District. Meet her again at the refuge.", 2),
                            ActiveStage(2, "已在避難所相認，問梅勒斯遺失了什麼。", "You met again at the refuge. Ask Mereth what she lost.", 3),
                            ActiveStage(3, "梅勒斯提起母親的髮箍，回橋區尋找。", "Mereth mentioned her mother's headband. Return to the Bridge District.", 4),
                            ActiveStage(4, "橋區已安排髮箍出現，拾取後帶回給梅勒斯。", "The Bridge District has arranged for the headband to appear. Pick it up and return it to Mereth.", 5),
                            DoneStage(5, "已歸還髮箍並談到木馬項鍊。確認背包後可留意被焚避難所的重逢。", "You returned the headband and discussed the rocking horse necklace. Check your pack and look for Mereth at the burned refuge."),
                            DoneStage(6, "被焚避難所已安排梅勒斯再登場，進入現場找她。", "Mereth's return is scheduled at the burned refuge. Look for her there.")
                        };
                    case "OHN_REFUGE_HOSTILE":
                        return new[] {
                            ConditionStage(0, "尚無共用敵對紀錄，交談前確認個別居民的態度。", "No shared hostility is recorded. Check each resident's disposition."),
                            DoneStage(1, "避難所已記錄敵對，逐一確認哪些居民仍可交談。", "The refuge recorded hostility. Check which residents will still speak to you.")
                        };
                    case "OHN_REFUGE_INACTIVE":
                        return new[] {
                            DoneStage(1, "部分居民暫停活動，確認涅拉是否在隊並核對她的狀態。", "Some residents are inactive. Check Neera's condition and party membership."),
                            DoneStage(0, "部分居民可恢復活動，先確認現場態度再交談。", "Some residents can resume activity. Check their disposition before speaking.")
                        };
                    case "OHN_REGI_PLOT":
                        return new[] {
                            ActiveStage(1, "已見過瑞金那，再找他談較量。", "You met Reginald. Ask him about a contest.", 2),
                            ActiveStage(2, "瑞金那已接受較量，等約戰時間到。", "Reginald accepted the challenge. Wait for the bout to start.", 3),
                            ActiveStage(3, "約戰計時已推進，留意瑞金那認輸或時間到退場。", "The bout timer advanced. Watch for a surrender or a retreat when time runs out."),
                            ActiveStage(4, "瑞金那已認輸，等候他開口再決定如何處置。", "Reginald conceded. Wait for him to speak before deciding his fate.", 5),
                            ActiveStage(5, "認輸後的等待已結束，與瑞金那談是否饒命。", "The wait after surrender is over. Discuss sparing Reginald."),
                            DoneStage(6, "較量時間已到，瑞金那準備回原位。是否認輸請另查對話。", "The bout timed out and Reginald is due to return. Check the dialogue for a concession."),
                            DoneStage(7, "已決定饒過瑞金那。本人或多恩的談話都能留下這個結果。", "Reginald was spared. Either his dialogue or Dorn's can record this decision.", true)
                        };
                }
            }
            return null;
        }
    }
}
