namespace ThreeRealms
{
    internal static partial class IwdStory
    {
        static void AddTrials()
        {
            Rule("MASTER_QUEST", T("誘惑大師的試煉進度", "Trials of the Luremaster progress"),
                T("從霍巴的邀約一路記到返回獨林鎮。傳送、解除主堡封鎖、宣戰和返程各有自己的階段。", "Tracks Hobart's invitation through the return to Lonelywood. Transport, opening the keep, the final challenge, and the return each have their own stage."),
                "DHOBART.DLG、DWKNGHT.DLG、DLURE.DLG、KERTRNLW.BCS",
                C(0, "霍巴可在旅店提出邀約", "Hobart can offer the expedition at the inn"),
                C(1, "同意同行，霍巴啟動傳送", "Accepted the expedition and Hobart begins transport"),
                C(2, "庭院初次會面結束", "The first courtyard conversation has ended"),
                C(3, "四名守望騎士安息，主堡入口開放", "Four Watchknights laid to rest and the keep entrance opened"),
                C(4, "主堡內聽見地下城的謎語", "Heard the dungeon riddle inside the keep"),
                C(5, "地下城聽見幽魂決鬥的預告", "Heard the promise of a battle with the shades in the dungeon"),
                C(6, "王座廳的最終決戰已開始", "The final throne room battle has begun"),
                C(7, "使用返程戒指回獨林鎮", "Used the ring to return to Lonelywood"));
            Rule("Hobart_Told", T("霍巴的城堡邀約", "Hobart's castle invitation"),
                T("霍巴提到城堡廢墟的財寶、怪物和陷阱。聽完邀約後可以稍後回來答應。", "Hobart describes the treasure, beasts, and traps in the ruined castle. You can come back later to accept once you have heard the offer."),
                "DHOBART.DLG", C(1, "已聽完霍巴的城堡故事", "Heard Hobart's story about the ruined castle"));
            Rule("Know_Luremaster", T("誘惑大師的身分線索", "Clues about the Luremaster"),
                T("庭院的幽魂自稱對手。遇見他後，霍巴可以談北側大門的幽魂。", "The courtyard ghost introduces himself as your adversary. After meeting him, ask Hobart about the ghost at the north gate."),
                "DLURE.DLG、DHOBART.DLG",
                C(1, "已與北門幽魂交談", "Spoke with the ghost by the north gate"),
                C(2, "已向霍巴追問北門幽魂", "Asked Hobart about the ghost by the north gate"));
            Rule("AR9715_visited", T("霍巴在城堡的藏身處", "Hobart's castle hideout"),
                T("霍巴在庭院遭遇戰前退入附近房舍，進門會留下一筆地區造訪紀錄。", "Hobart retreats inside a nearby building before the courtyard ambush. Entering records a visit to the hideout."),
                "AR9715.BCS", C(1, "進入過霍巴的藏身處", "Visited Hobart's hideout"));
            Rule("Know_Hobart_Store", T("霍巴的易貨選項", "Trading with Hobart"),
                T("在城堡裡詢問霍巴這是哪裡或他如何來到此地，可以開啟之後的交易選項。", "Ask Hobart about the castle or how he got there to open the trade option in later conversation."),
                "DHOBART.DLG", C(1, "霍巴的交易選項可用", "Hobart's trade option is available"));
            Rule("AR9702_HIDDEN_DOOR_STATE", T("西南塔的暗梯", "Southwest tower hidden stairs"),
                T("東北塔的拉桿控制通往西南塔謎題房的樓梯。", "The northeast tower lever controls the stairs to the southwest tower riddle room."),
                "NETRIG1.BCS、AR9702.BCS", C(1, "東北塔腳本已設定西南塔暗梯", "The northeast tower script has set the southwest stairs flag"));
            Rule("AR9704_HIDDEN_DOOR_STATE", T("西北塔的暗梯", "Northwest tower hidden stairs"),
                T("東南塔的拉桿控制通往西北塔力量試煉的樓梯。", "The southeast tower lever controls the stairs to the northwest tower test of strength."),
                "SETRIG1.BCS、AR9704.BCS", C(1, "東南塔腳本已設定西北塔暗梯", "The southeast tower script has set the northwest stairs flag"));
            Rule("AR9706_HIDDEN_DOOR_STATE", T("東北塔的暗梯", "Northeast tower hidden stairs"),
                T("西南塔的拉桿控制通往東北塔勇氣試煉的樓梯。", "The southwest tower lever controls the stairs to the northeast tower test of courage."),
                "SWTRIG1.BCS、AR9706.BCS", C(1, "西南塔腳本已設定東北塔暗梯", "The southwest tower script has set the northeast stairs flag"));
            Rule("AR9708_HIDDEN_DOOR_STATE", T("東南塔的暗梯", "Southeast tower hidden stairs"),
                T("西北塔的拉桿控制通往東南塔毅力試煉的樓梯。", "The northwest tower lever controls the stairs to the southeast tower test of perseverance."),
                "NWTRIG1.BCS、AR9708.BCS", C(1, "西北塔腳本已設定東南塔暗梯", "The northwest tower script has set the southeast stairs flag"));
            Rule("SPIRITS_FREED", T("守望騎士安息人數", "Watchknights laid to rest"),
                T("將四卷事蹟各放回同名騎士的石棺。此值依離去對話累計人數，故事卷持有與各騎士身分須另外核對。", "Place each tale into the sarcophagus of the knight it names. This counts farewell dialogues. Check the inventory and the individual knights separately."),
                "DWKNGHT.DLG、CYKEPDOR.BCS",
                C(1, "一名守望騎士安息", "One Watchknight laid to rest"),
                C(2, "兩名守望騎士安息", "Two Watchknights laid to rest"),
                C(3, "三名守望騎士安息", "Three Watchknights laid to rest"),
                C(4, "四名騎士均已告別", "All four knights have said farewell"));
            Rule("AR9714_visited", T("守望騎士墓穴造訪", "Watchknight Crypt visit"),
                T("記錄隊伍進入海姆神殿祭壇下方的墓穴。四位騎士的石棺位於內部。", "Records entry into the crypt beneath Helm's altar. The four knights' sarcophagi are inside."),
                "AR9714.BCS", C(1, "抵達過守望騎士墓穴", "Visited the Watchknight Crypt"));
            Rule("Harald_Story", T("哈洛失去信仰的往事", "Harald's story of losing his faith"),
                T("西北塔的哈洛自稱曾是提爾的聖武士。對話紀錄標示他是否已說起過去。", "Harald in the northwest tower identifies himself as a former paladin of Tyr. This dialogue flag tracks whether he has told his story."),
                "DHARALD.DLG", C(1, "聽過哈洛的往事", "Heard Harald's story"));
            Rule("AR9708_visited", T("東南塔冒險者所在地", "Southeast tower adventurers"),
                T("記錄造訪艾德蘭、喀力克及剎海所在的東南塔上層。", "Records a visit to the southeast tower chamber occupied by Adran, Criek, and Shelhai."),
                "AR9708.BCS", C(1, "進入過東南塔上層", "Visited the upper southeast tower"));
            Rule("SPAWN_DJINNI", T("艾德蘭的風巨靈召喚", "Adran's djinni summon"),
                T("艾德蘭的腳本記錄風巨靈召喚，東南塔腳本會讀取此值。", "Adran's script records the djinni summon and the southeast tower reads this value."),
                "SEADRAN.BCS、AR9708.BCS", C(1, "艾德蘭腳本已標記召喚", "Adran's script has flagged the summon"));
            Rule("AR9712_visited", T("瑪路拉德主堡上層", "Maluradek keep upper floor"),
                T("造訪紀錄只證明進入過上層。領主的日誌和地牢鑰匙要在遊戲內另外取得。", "This records entry to the upper floor. Pick up the lord's journal and the Dungeon Key separately in the game."),
                "AR9712.BCS", C(1, "進入過主堡上層", "Visited the upper floor of the keep"));
            Rule("AR9717_visited", T("魔嘴所在的地牢第二層", "Magic Mouth on dungeon level two"),
                T("地牢第二層的魔嘴把守下行通道，隊伍得從兩側囚室找出頭骨。", "The Magic Mouth guards the way down on dungeon level two. The party must locate the skulls in the cells on both sides."),
                "AR9717.BCS", C(1, "進入過地牢第二層", "Visited the second dungeon level"));
            Rule("AR9800_visited", T("豺狗人洞窟與古傳送門", "Jackalwere caves and old portal"),
                T("造訪紀錄標記隊伍進入豺狗人洞窟，這一層可找到瑞凱沙和失效的傳送門。", "Records entry into the Jackalwere caves, where the party can find Rikasha and the dormant portal."),
                "AR9800.BCS", C(1, "進入過豺狗人洞窟", "Visited the Jackalwere caves"));
            Rule("AR9801_visited", T("五座祭壇與四季之箱", "Five altars and the Chest of Seasons"),
                T("更深的洞窟有打磨瑕疵寶石的四季之箱。造訪紀錄不反映持有的寶石或傳送門狀態。", "The deeper caves house the Chest of Seasons, which refines flawed gems. The visit flag alone cannot establish which gems you hold or whether the portal works."),
                "AR9801.BCS", C(1, "進入過五座祭壇所在的洞窟", "Visited the caverns containing the five altars"));
            Rule("Know_Game", T("瑞凱沙解釋城堡試煉", "Rikasha explains the castle trials"),
                T("瑞凱沙知道誘惑大師把訪客帶入城堡，要求他們深入領地逐項完成試煉。", "Rikasha knows that the Luremaster brings visitors to the castle and sends them deeper into his domain to complete trials."),
                "DRIKASHA.DLG", C(1, "瑞凱沙已解釋幽魂的試煉", "Rikasha explained the ghost's trials"));
            Rule("Know_Hobart_lackey", T("霍巴受誰差遣的線索", "Clue to whom Hobart serves"),
                T("在瑞凱沙說明城堡的試煉後，可以請他說明霍巴的角色。", "After Rikasha explains the castle's trials, ask him about Hobart's role."),
                "DRIKASHA.DLG", C(1, "已向瑞凱沙追問霍巴的身分", "Asked Rikasha about Hobart's role"));
            Rule("Know_Portal", T("瑞凱沙的舊傳送門線索", "Rikasha's clue to the old portal"),
                T("瑞凱沙知道族人曾經使用傳送門往來地面，薩滿可能知道更多。", "Rikasha knows his people once used a portal to the surface and thinks a shaman may know more."),
                "DRIKASHA.DLG", C(1, "已向瑞凱沙詢問能去哪裡找薩滿", "Asked Rikasha where to find a shaman"));
            Rule("SPRITE_IS_DEADLUREMASTER", T("誘惑大師落敗紀錄", "Luremaster defeat record"),
                T("最後交戰的腳本記下誘惑大師落敗，返程要另行取得並使用戒指。", "The last encounter records the Luremaster's defeat. To travel back, recover and use the ring separately."),
                "DULURTLK.BCS、KECHAIR.BCS", C(1, "已記錄誘惑大師落敗", "The Luremaster's defeat has been recorded"));

            Flow(QuestBook.Trials, T("從獨林鎮到瑪路拉德城堡", "From Lonelywood to Castle Maluradek"),
                T("追蹤霍巴的邀約、庭院初遇和藏身處的可選交易。", "Follow Hobart's invitation, the first courtyard meeting, and the optional trade at his hideout."),
                S(0, "MASTER_QUEST", 0, "DHOBART.DLG", "旅店初會霍巴", "Meet Hobart at the inn", "到獨林鎮的哨音絞架旅店，找霍巴·斷趾詢問他的挑戰。", "Speak to Hobart Stubbletoes at the Whistling Gallows Inn in Lonelywood and ask about his challenge."),
                S(1, "Hobart_Told", 1, "DHOBART.DLG", "聽霍巴講城堡傳聞", "Hear Hobart's story about the castle", "想補給時可先結束對話。準備妥當後再回答願意同行。", "End the conversation if you need supplies. Return and agree to accompany him when ready."),
                S(2, "MASTER_QUEST", 1, "DHOBART.DLG", "接受邀約並傳送", "Accept and travel to the castle", "抵達安洛克沙漠後與霍巴談完，準備應付庭院的鷹身女妖和翼龍。", "Finish speaking with Hobart in the Anauroch desert and prepare for the harpies and wyverns in the courtyard."),
                S(3, "MASTER_QUEST", 2, "DHOBART.DLG", "結束庭院的初次對話", "Finish the first courtyard conversation", "確認庭院戰鬥已結束，再到北側主堡大門和幽魂說話。也可先到霍巴退入的房舍補給。", "Check that the courtyard fight is over, then speak to the ghost by the north gate. For supplies, visit the building where Hobart retreated."),
                S(4, "Know_Luremaster", 1, "DLURE.DLG", "聽北門幽魂出題", "Hear the ghost's challenge at the north gate", "循城牆找四座塔，每座塔的試煉各有一卷守望騎士事蹟。", "Follow the battlements to the four towers. Each tower trial yields a Watchknight's tale."),
                S(5, "Know_Luremaster", 2, "DHOBART.DLG", "向霍巴追問誘惑大師", "Ask Hobart about the Luremaster", "回霍巴的藏身處，追問他認不認識北側大門的幽魂。", "Return to Hobart's hideout and ask what he knows about the ghost by the north gate."),
                S(4, "AR9715_visited", 1, "AR9715.BCS", "抵達霍巴的藏身處", "Arrival at Hobart's hideout", "問霍巴這是什麼地方，或他怎麼找到這座城堡。", "Ask Hobart what this place is or how he found the castle."),
                S(7, "Know_Hobart_Store", 1, "DHOBART.DLG", "查看霍巴的貨物", "Browse Hobart's stock", "和霍巴交談時，選擇看他收集的物品並交易。", "When speaking with Hobart, ask to see what he has collected and trade with him."));

            Flow(QuestBook.Trials, T("四座高塔與守望騎士墓穴", "Four Towers and the Watchknight Crypt"),
                T("四座塔各藏一卷事蹟。來回操作相對塔的機關，再用海姆聖徽進墓穴，讓四名騎士各自安息。", "Each tower holds a tale. Operate the levers in the opposite towers, open the crypt with Helm's holy symbol, and lay each knight to rest."),
                S(0, "Know_Luremaster", 1, "DLURE.DLG", "辨認四塔試煉的提示", "Understand the clues to the four towers", "從庭院上城牆。東北與西南互開暗梯，西北與東南互開暗梯。", "Climb to the battlements. The northeast and southwest stairs open each other, as do the northwest and southeast stairs."),
                S(1, "AR9702_HIDDEN_DOOR_STATE", 1, "NETRIG1.BCS", "西南塔的心智試煉", "Southwest tower test of mind", "拉下東北塔拉桿，再下西南塔暗梯。回答「風」取得蓋爾爵士的事蹟。", "Pull the northeast tower lever, then descend in the southwest tower. Answer Wind to obtain the Tale of Sir Giles."),
                S(1, "AR9704_HIDDEN_DOOR_STATE", 1, "SETRIG1.BCS", "西北塔的力量試煉", "Northwest tower test of strength", "拉下東南塔拉桿，再到西北塔地下室擊敗活化盔甲，取得伊里斯爵士的事蹟。", "Pull the southeast tower lever, then defeat the animated plate in the northwest basement to obtain the Tale of Sir Erris."),
                S(1, "AR9706_HIDDEN_DOOR_STATE", 1, "SWTRIG1.BCS", "東北塔的勇氣試煉", "Northeast tower test of courage", "用西南塔拉桿打開東北塔暗梯。下樓先檢查陷阱，再搜尋六個箱子。蓋迪恩爵士的事蹟會放入其中一箱，位置會變。", "Open the northeast stairs with the southwest lever. In the basement, check for traps and search the six chests. The Tale of Sir Geddian can be placed in any of them."),
                S(1, "AR9708_HIDDEN_DOOR_STATE", 1, "NWTRIG1.BCS", "東南塔的毅力試煉", "Southeast tower test of perseverance", "拉下西北塔拉桿，進東南塔地下室迎戰怪物，取回基爾其爵士的事蹟。", "Pull the northwest tower lever, then defeat the creatures in the southeast basement to obtain the Tale of Sir Zierkki."),
                S(1, "AR9714_visited", 1, "AR9714.BCS", "抵達守望騎士墓穴", "Arrival at the Watchknight Crypt", "在西北塔上層哈洛身旁找聖徽，放入庭院海姆神殿祭壇的奉獻碗。進墓穴後搜尋六把開門用的鑰匙。", "Find the holy symbol near Harald in the northwest tower and place it in the offering bowl in Helm's temple off the courtyard. Inside the crypt, search for the six keys."),
                S(6, "SPIRITS_FREED", 1, "DWKNGHT.DLG", "讓第一位騎士安息", "Lay the first knight to rest", "把一卷事蹟放進同名騎士的石棺。等幽魂道別後再放下一卷。", "Put a tale into the sarcophagus of the knight it names. Wait for the ghost's farewell before placing the next tale."),
                S(7, "SPIRITS_FREED", 2, "DWKNGHT.DLG", "核對仍未安息的騎士", "Identify the knights still awaiting rest", "若仍找不到配對，按石棺順序核對：西北伊里斯、東北蓋迪恩、東南基爾其、西南蓋爾。", "If the tales still need matching, check the tombs in order: northwest Erris, northeast Geddian, southeast Zierkki, southwest Giles."),
                S(8, "SPIRITS_FREED", 3, "DWKNGHT.DLG", "送回最後一卷事蹟", "Return the last tale", "檢查缺少的那卷是否仍在塔下。放入對應石棺並等幽魂道別。", "Check whether the missing tale is still in its tower basement. Place it in the matching sarcophagus and wait for the farewell."),
                S(9, "SPIRITS_FREED", 4, "DWKNGHT.DLG", "離開墓穴返回庭院", "Leave the crypt and return to the courtyard", "最後一位騎士告別後，回庭院北側的主堡大門。", "After the last knight says farewell, return to the north gate of the keep in the courtyard."),
                S(10, "MASTER_QUEST", 3, "DWKNGHT.DLG", "踏入開放的主堡", "Enter the opened keep", "進門後再與誘惑大師交談，聽他解釋為何還得查清城堡的往事。", "Speak to the Luremaster inside. He will explain why you still need to learn what happened at the castle."));

            Flow(QuestBook.Trials, T("塔中的兩批舊訪客", "Earlier Visitors in the Towers"),
                T("哈洛與東南塔一行人都是困在城堡的前來者。這些遭遇各有自己的紀錄。", "Harald and the southeast tower group are earlier visitors trapped at the castle. These encounters have separate records."),
                S(0, "Harald_Story", 1, "DHARALD.DLG", "聽哈洛講述失去同伴的經過", "Hear how Harald lost his companions", "在西北塔問他發生了什麼事。先聽他說完，再決定如何回應他求死。", "Ask what happened to him in the northwest tower. Hear him out before deciding how to respond to his request for death."),
                S(0, "AR9708_visited", 1, "AR9708.BCS", "抵達東南塔上層", "Arrival on the upper floor of the southeast tower", "和喀力克的隊伍交談，留意他們想利用你找路離開。", "Speak to Criek's group and watch for their attempt to use you to find a way out."),
                S(2, "SPAWN_DJINNI", 1, "SEADRAN.BCS", "應付艾德蘭召出的風巨靈", "Deal with Adran's summoned djinni", "若東南塔談判轉為戰鬥，留意艾德蘭召來的增援。清查拉桿與地下試煉入口。", "If the southeast tower confrontation turns violent, watch for Adran's reinforcement. Check the lever and the entrance to the trial below."));

            Flow(QuestBook.Trials, T("領主的往事、洞窟傳送門與王座廳", "The Lord's Past, the Caves, and the Throne Room"),
                T("主堡的謎語把隊伍引入舊地牢。修好洞窟傳送門才能回到王座廳，贏得真正的返程手段。", "The keep's riddle leads into the old dungeon. Repair the cave portal to reach the throne room and earn a way home."),
                S(0, "MASTER_QUEST", 4, "DLURE.DLG", "主堡內接到新的謎語", "Hear the new riddle inside the keep", "跟著守衛旁的階梯上樓，找領主的房間、日誌和暗室。", "Take the stairs past the guards and look for the lord's quarters, journal, and secret room."),
                S(1, "AR9712_visited", 1, "AR9712.BCS", "抵達主堡上層", "Arrival on the upper floor of the keep", "查領主房內的櫃子取日誌，在相鄰房間找暗門和地牢鑰匙，再回樓下開地牢門。", "Read the journal in the lord's cabinet, find the Dungeon Key behind the nearby secret door, and take it back downstairs to unlock the dungeon."),
                S(2, "AR9717_visited", 1, "AR9717.BCS", "抵達地牢第二層的魔嘴區域", "Arrival on dungeon level two near the Magic Mouth", "從東西兩側盡頭囚室的遺體各取得一顆頭骨。魔嘴（DMOUTH）要求隊伍同時持有兩顆不同頭骨（SKULL1、SKULL2）。進入這層只留下造訪紀錄，帶齊頭骨後回去與它交談才會交出頭骨並開路。", "Search the bodies in the cells at the far ends of the east and west passages. The Magic Mouth (DMOUTH) requires both distinct skulls (SKULL1 and SKULL2) in the party's inventory at once. Arrival only records the visit. Return with both and speak to the mouth to hand them over and open the passage."),
                S(3, "MASTER_QUEST", 5, "DLURE.DLG", "地牢深處聽見最後的挑戰", "Hear the final challenge in the lower dungeon", "清除攔路的軟泥怪，找地牢第三層的祕密通道進豺狗人洞窟。", "Clear the slimes and find the secret passage on dungeon level three to the Jackalwere caves."),
                S(4, "AR9800_visited", 1, "AR9800.BCS", "抵達傳送門所在的洞窟", "Arrival in the portal caves", "可先與瑞凱沙交談，另到召喚陣旁搜尋記載寶石用途的卷軸。", "Speak to Rikasha and search near the summoning circle for the scroll describing the gems."),
                S(5, "AR9801_visited", 1, "AR9801.BCS", "抵達四季之箱與五座祭壇的洞窟", "Arrival in the cavern with the five altars and the Chest of Seasons", "把五顆瑕疵寶石放進四季之箱，再去五座祭壇收無瑕寶石。回上一層依序將星光藍寶石、日長石、鑽石、水星石、月長石放入天空、白晝、大地、海洋、夜晚的位置。", "Put the five flawed gems in the Chest of Seasons, then collect their flawless counterparts from the altars. Upstairs, place Star Sapphire, Sunstone, Diamond, Waterstar, and Moonstone into the Heaven, Day, Earth, Sea, and Night slots in that order."),
                S(6, "MASTER_QUEST", 6, "DLURE.DLG", "與王座廳的幽魂決戰", "Fight the shades in the throne room", "傳送門開通後進王座廳，應付數波幽靈英雄，最後擊敗誘惑大師。", "Enter the throne room through the restored portal, survive the waves of Spectral Heroes, and defeat the Luremaster."),
                S(7, "SPRITE_IS_DEADLUREMASTER", 1, "DULURTLK.BCS", "誘惑大師落敗的標記", "Luremaster defeat flag", "等誘惑大師道別，搜尋王座座椅的暗格。裝備失色戒指後，在快捷物品欄啟用戒指。", "After the Luremaster's farewell, search the hidden compartment in the throne seat. Equip the Tarnished Ring and activate it from the quick-item controls."),
                S(8, "MASTER_QUEST", 7, "KERTRNLW.BCS", "回到獨林鎮的旅店", "Return to the inn in Lonelywood", "確認全隊回到哨音絞架旅店，再從獨林鎮繼續寒冬之心的行程。", "Verify that the party is back at the Whistling Gallows Inn, then resume Heart of Winter from Lonelywood."));

            Flow(QuestBook.Trials, T("瑞凱沙所知的城堡與出路", "Rikasha's Account and the Way Out"),
                T("洞窟裡的瑞凱沙可解釋霍巴的任務，也知道族人曾用傳送門往返地面。", "Rikasha can explain Hobart's role and knows his people once used a portal to reach the surface."),
                S(0, "AR9800_visited", 1, "AR9800.BCS", "抵達瑞凱沙所在的洞窟", "Arrival in Rikasha's cave", "在豺狗人洞窟找巡行的瑞凱沙，向他打聽城堡裡的試煉和離開方法。", "Find Rikasha in the Jackalwere caves and ask about the castle's trials and possible ways out."),
                S(1, "Know_Game", 1, "DRIKASHA.DLG", "請瑞凱沙說明這場遊戲", "Ask Rikasha to explain the game", "請他解釋誘惑大師為何逼訪客一次比一次深入城堡。", "Ask him to explain why the Luremaster pushes each visitor deeper into the castle."),
                S(2, "Know_Hobart_lackey", 1, "DRIKASHA.DLG", "問清霍巴的差事", "Find out what Hobart does", "談到試煉時追問霍巴的任務，再詢問洞窟中有沒有一條出路。", "When discussing the trials, ask about Hobart's role, then inquire about a way out of the caves."),
                S(1, "Know_Portal", 1, "DRIKASHA.DLG", "問傳送門及豺狗人薩滿", "Ask about the portal and the Jackalwere shamans", "向瑞凱沙打聽能在哪裡找到薩滿，再用召喚陣附近的提示卷軸查明傳送門需要什麼。", "Ask Rikasha where to find a shaman, then consult the scroll near the summoning circle to learn what the portal requires."));

            AddTrialsSidePaths();

            Person("HOBART", "霍巴·斷趾", "Hobart Stubbletoes",
                "以半身人的模樣在獨林鎮哨音絞架旅店招募冒險者。幽靈英雄也共用 HOBART。另有同名的 HOGGLE、RAKSHASA，請分開查代號。他用財寶傳聞引隊伍同意同行，再把人傳送到安洛克沙漠的城堡。到庭院後他藏進屋裡交易。瑞凱沙知道他受誘惑大師差遣。",
                "Appearing as a halfling, he recruits adventurers at Lonelywood's Whistling Gallows Inn. A spectral hero shares HOBART. HOGGLE and RAKSHASA can display the same name. Check their IDs separately. He offers a lead on treasure and transports those who accept to the castle in Anauroch. After arriving, he retreats to a house off the courtyard and trades there. Rikasha knows he serves the Luremaster.",
                "Hobart_Told MASTER_QUEST Know_Hobart_Store Know_Hobart_lackey Hobart_Keep", "DHOBART.DLG、DRIKASHA.DLG");
            Person("GBARD", "誘惑大師", "Luremaster",
                "瑪路拉德領主生前的吟遊詩人。死後在城堡徘徊，請霍巴帶新訪客見他，測試他們是否能還四位騎士清白、查出領主的往事，最後讓幽魂不再受困。",
                "Former bard to Lord Maluradek. His ghost lingers at the castle, using Hobart to bring new visitors. He tests whether they can restore the four knights' honor, uncover the lord's past, and finally release the shades.",
                "Know_Luremaster MASTER_QUEST SPRITE_IS_DEADLUREMASTER", "DLURE.DLG、DULURTLK.BCS");
            Person("LORDM", "瑪路拉德領主", "Lord Maluradek",
                "主堡舊主，在上層自己的房間以幽靈現身。吟遊詩人生前為他服務，後遭囚於地牢。領主日誌與暗室藏著追查這段往事所需的線索和地牢鑰匙。",
                "The castle's former lord appears as a ghost in his upstairs quarters. The bard once served him and later died imprisoned below. The journal and the adjacent secret room provide clues to their past and the Dungeon Key.",
                "AR9712_visited MASTER_QUEST", "LORDM.CRE、AR9712.BCS、DLURE.DLG");
            Person("ERRIS", "伊里斯爵士陰魂", "Shade of Sir Erris",
                "瑪路拉德城堡的四位守望騎士之一。西北塔力量試煉保留他的事蹟，墓穴西北方的石棺是他的歸宿。",
                "One of Castle Maluradek's four Watchknights. His tale is the prize for the northwest tower's test of strength. His sarcophagus is in the northwest of the crypt chamber.",
                "AR9704_HIDDEN_DOOR_STATE SPAWN_ERRIS SPIRITS_FREED", "ERRIS.CRE、CPERRIST.BCS、DWKNGHT.DLG");
            Person("GEDDIAN", "蓋迪恩爵士陰魂", "Shade of Sir Geddian",
                "瑪路拉德城堡的守望騎士。他的事蹟藏在東北塔勇氣試煉的箱子之一，需送到墓穴東北方的石棺。",
                "A Watchknight of Castle Maluradek. His tale lies in one of the test-of-courage chests in the northeast tower and belongs in the northeast sarcophagus.",
                "AR9706_HIDDEN_DOOR_STATE SPAWN_GEDDIAN SPIRITS_FREED CHALLENGE_COURAGE", "GEDDIAN.CRE、CPGEDDIT.BCS、DWKNGHT.DLG");
            Person("GILES", "蓋爾爵士陰魂", "Shade of Sir Giles",
                "瑪路拉德城堡的守望騎士。答對西南塔的謎語可取回他的事蹟，將其放回墓室西南方的石棺。",
                "A Watchknight of Castle Maluradek. Solve the southwest tower riddle for his tale, then return it to the southwest sarcophagus.",
                "AR9702_HIDDEN_DOOR_STATE SPAWN_GILES SPIRITS_FREED", "GILES.CRE、CPGILEST.BCS、DWKNGHT.DLG");
            Person("ZIERKKI", "基爾其爵士陰魂", "Shade of Sir Zierkki",
                "瑪路拉德城堡的守望騎士。東南塔的毅力試煉完成後可取回他的事蹟，他的石棺在墓室東南方。",
                "A Watchknight of Castle Maluradek. Complete the southeast tower's test of perseverance to recover his tale and return it to the southeast sarcophagus.",
                "AR9708_HIDDEN_DOOR_STATE SPAWN_ZIERKKI SPIRITS_FREED", "ZIERKKI.CRE、CPZIERKT.BCS、DWKNGHT.DLG");
            Person("HARALD", "哈洛", "Harald",
                "在西北塔徘徊的提爾前聖武士。他昔日到城堡尋寶，卻失去了同伴和信仰，如今向訪客求死。海姆聖徽在他的前同伴身旁。",
                "A former paladin of Tyr wandering the northwest tower. He came for treasure, lost his companions and his faith, and asks visitors to end his life. Helm's holy symbol lies near a former companion.",
                "Harald_Story AR9714_visited", "DHARALD.DLG、HARALD.CRE");
            Person("HRPMAT", "鷹身女妖女王瑪格", "Mag, Harpy Queen",
                "東北塔的鷹身女妖首領。她自稱掌管城堡上空，承認幽魂和其手下控制著城堡廳室，並與其他鷹身女妖一同襲擊訪客。",
                "The harpy leader in the northeast tower. Mag claims the castle's skies while acknowledging the ghost and his creatures hold the halls. She attacks visitors with her fellow harpies.",
                "Know_Luremaster AR9706_HIDDEN_DOOR_STATE", "HRPMAT.CRE、DHARPY.DLG");
            Person("RIKASHA", "瑞凱沙", "Rikasha",
                "願在城堡下方洞窟與隊伍交談的豺狗人。他認出隊伍正在進行誘惑大師的試煉，知道霍巴在其中的角色，也記得族人曾藉傳送門抵達地面。",
                "A Jackalwere willing to speak with the party in the caverns beneath the castle. He recognizes the Luremaster's trials, knows Hobart's role, and remembers that his people once reached the surface through a portal.",
                "Know_Game Know_Hobart_lackey Know_Portal", "RIKASHA.CRE、DRIKASHA.DLG");
            Person("ADRAN", "艾德蘭·符影", "Adran Runeshadow",
                "在東南塔與喀力克、剎海結伴的施法者。他們也被困在城堡。交涉轉為戰鬥時，艾德蘭會召來風巨靈。",
                "A spellcaster stranded in the southeast tower with Criek and Shelhai. When the encounter turns to combat, Adran calls in a djinni.",
                "AR9708_visited SPAWN_DJINNI", "ADRAN.CRE、SEADRAN.BCS");
            Person("CRIEK", "班恩信徒喀力克", "Criek of Bane",
                "藏身東南塔的班恩信徒，與艾德蘭及剎海一起尋找逃離城堡的辦法。他的一個幽靈化身也會在王座廳的最後試煉出現。",
                "A servant of Bane in the southeast tower, looking for a way out with Adran and Shelhai. A spectral incarnation of him can also appear in the final throne room trial.",
                "AR9708_visited MASTER_QUEST", "CRIEK.CRE、TRCRIEK.CRE、DULURCRI.BCS");
            Person("SHELHAI", "剎海", "Shelhai",
                "困在東南塔的冒險者，與喀力克和艾德蘭共同行動。她在塔內的遭遇與王座廳的幽靈化身對應不同的生物資源。",
                "An adventurer stranded in the southeast tower who acts alongside Criek and Adran. Her tower encounter and her spectral counterpart in the throne room have separate creature resources.",
                "AR9708_visited MASTER_QUEST", "SHELHAI.CRE、TRSHELH.CRE、DULURSHE.BCS");
            Person("MOUTH", "魔嘴", "Magic Mouth",
                "守在瑪路拉德城堡地牢第二層的會說話的魔法入口。它的謎語要求帶來兩顆頭骨。線索指向東西兩邊最深處的囚室。",
                "A speaking magical doorway on the second dungeon level of Castle Maluradek. Its riddle calls for two skulls. Search the deepest cells on the east and west sides.",
                "AR9717_visited MASTER_QUEST", "MOUTH.CRE、AR9717.BCS");
        }

        static void AddTrialsSidePaths()
        {
            Rule("Hobart_Keep", T("霍巴在主堡開門後吐露往事", "Hobart opens up after the keep opens"),
                T("主堡開放後，在藏身處可聽到霍巴說溜嘴。紀錄在第一次追問時設定，想得知戒指與招募的來龍去脈，要在同一段對話繼續追問。", "Once the keep is open, Hobart lets something slip at his hideout. The first question sets the flag. To learn about the ring and his recruitment, keep asking in that conversation."),
                "DHOBART.DLG", C(1, "追問霍巴知道的內情", "Questioned Hobart about what he knows"));
            Flow(QuestBook.Trials, T("霍巴為何替誘惑大師帶路", "Why Hobart recruits for the Luremaster"),
                T("安息四名守望騎士、開啟主堡後，可以折返庭院房舍追問霍巴。追問與收尾交易都是可選對話。", "After laying the four Watchknights to rest and opening the keep, you can return to the courtyard hideout to question Hobart. The conversation and any trade afterward are optional."),
                S(0, "MASTER_QUEST", 3, "DWKNGHT.DLG", "主堡開啟後折返找霍巴", "Return to Hobart after the keep opens",
                    "四位守望騎士安息後，回到霍巴躲藏的庭院房舍。聽到他說只有你們打開了主堡，再問誘惑大師對他說過什麼。", "Once all four Watchknights are at rest, return to Hobart's courtyard hideout. When he says you are the first to open the keep, ask what the Luremaster told him about you."),
                S(1, "Hobart_Keep", 1, "DHOBART.DLG", "追問霍巴受困的經過", "Press Hobart about how he became trapped",
                    "想聽完整往事，就在霍巴表示害怕時繼續追問。收手可以結束對話或交易。若一路問下去，他會說明受困後如何獲得戒指，以及為什麼得招募冒險者。", "If you want the full account, keep pressing when Hobart says he is afraid. You can also back off and leave or trade. If you keep asking, he explains how he acquired the ring and why he has to recruit adventurers."));

            Rule("AR9705_visited", T("東北塔勇氣試煉的地窖", "Northeast tower courage trial basement"),
                T("踏入東北塔地下室時留下造訪紀錄。六個箱子中會有一個放著蓋迪恩爵士的事蹟。", "Entering the northeast tower basement records a visit. One of the six chests holds the Tale of Sir Geddian."),
                "AR9705.BCS", C(1, "進入過東北塔試煉地窖", "Visited the northeast tower trial basement"));
            Rule("CHALLENGE_COURAGE", T("蓋迪恩事蹟的取得紀錄", "Record of recovering Geddian's tale"),
                T("東北塔地窖腳本確認隊伍持有事蹟（TALE1）後才標記完成。若要確認事蹟去了哪裡，再查看背包和墓穴石棺。", "The northeast basement script records completion after the party gets the tale (TALE1). Check the inventory and the sarcophagus to see where the tale is now."),
                "AR9705.BCS、NELURMST.BCS", C(2, "地窖腳本已確認隊伍取得事蹟", "The basement script confirmed the party took the tale"));
            Flow(QuestBook.Trials, T("勇氣試煉的六個箱子", "The six chests of the test of courage"),
                T("在東北塔地窖尋找蓋迪恩爵士的事蹟。地窖的造訪和拿到事蹟分別留下紀錄。", "Find the Tale of Sir Geddian in the northeast tower basement. Entering the room and taking the tale are recorded separately."),
                S(0, "AR9705_visited", 1, "AR9705.BCS", "抵達東北塔試煉地窖", "Arrival in the northeast tower trial basement",
                    "經西南塔拉桿打開東北塔暗梯後下樓。檢查陷阱並搜尋六個箱子，事蹟可能放在任何一箱。", "Open the northeast stairs with the southwest tower lever and descend. Check for traps and search all six chests as needed. Any one of them can contain the tale."),
                S(1, "CHALLENGE_COURAGE", 2, "AR9705.BCS", "取走蓋迪恩爵士的事蹟", "Recover the Tale of Sir Geddian",
                    "將蓋迪恩爵士的事蹟放進隊伍背包，等地窖腳本記錄後可帶去守望騎士墓穴，放回東北方的石棺。", "Take the Tale of Sir Geddian into the party's inventory. Once the basement records it, take the tale to the northeast sarcophagus in the Watchknight Crypt."));
        }
    }
}
