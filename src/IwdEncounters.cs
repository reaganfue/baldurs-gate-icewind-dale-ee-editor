namespace ThreeRealms
{
    internal static partial class IwdStory
    {
        static void AddDaleEncounters()
        {
            Rule("CDPelts", T("米雷克提到毛皮可交給歐瑞克", "Mirek suggests bringing pelts to Orrick"),
                T("救下米雷克，在歸還遺物前問起陰影山谷的路，可聽到毛皮的用途。這筆只記引薦，兩件委託各自向歐瑞克核對。",
                    "After saving Mirek, ask for directions to the Vale of Shadows before returning the heirloom. This flag records the referral. Check the two commissions separately with Orrick."),
                "DMIREK.DLG、DORRICK.DLG", C(1, "已聽米雷克引薦歐瑞克", "Mirek referred the party to Orrick"));
            Flow(QuestBook.Main, T("庫達哈的冬狼皮披風與雪猿皮甲", "Kuldahar's winter wolf cloak and yeti hide armor"),
                T("順著米雷克的線索找灰袍歐瑞克。披風與皮甲各收一份費用，交付後各自計時。", "Follow Mirek's lead to Orrick the Gray. Each commission has its own payment and waiting period."),
                S(0, "CDPelts", 1, "DMIREK.DLG", "向米雷克打聽毛皮的用途", "Ask Mirek what to do with pelts",
                    "擊退雪猿後，若未帶遺物，問陰影山谷的路可聽到引薦（S6/R10）。若已帶遺物（MIREKQI），S3/R5 會直接歸還並跳過引薦。請另查 CDPelts，還了遺物不代表能委託歐瑞克。",
                    "After the yeti attack, ask for directions without the heirloom to hear the referral at S6/R10. If you already carry MIREKQI, S3/R5 will return it and skip the referral. Check CDPelts separately before visiting Orrick.", 10),
                S(1, "CDPelts", 1, "DORRICK.DLG", "委託製作冬狼皮披風", "Commission the winter wolf cloak",
                    "帶冬狼皮問歐瑞克能做什麼。提交 5 張冬狼皮（MISC01）和 3,500 金幣，等遊戲內一天，再回去領披風（CDWUFF）。",
                    "Ask Orrick what he can make with the winter wolf pelts. Hand over five pelts (MISC01) and 3,500 gold, wait one day in the game, and return for the cloak (CDWUFF).", 5),
                S(1, "CDPelts", 1, "DORRICK.DLG", "委託製作雪猿皮甲", "Commission the yeti hide armor",
                    "帶雪猿皮問歐瑞克。他會請康蘭一同製作。提交 10 張雪猿皮（YETI）和 2,500 金幣，等遊戲內三天，再回歐瑞克處領甲（CDHARMOR）。",
                    "Bring yeti pelts to Orrick, who works with Conlan on this commission. Hand over ten pelts (YETI) and 2,500 gold, wait three days in the game, and return to Orrick for the armor (CDHARMOR).", 6));

            Rule("Know_Orrick", T("問到灰袍歐瑞克的住處", "Learn where Orrick the Gray lives"),
                T("庫達哈的古斯修士能從神殿指路，塔裡的維諾也能介紹他的主人。兩段對話共用這筆線索。",
                    "Brother Gus can give directions from the Kuldahar temple, and Weenog can introduce his master at the tower. Both conversations set this flag."),
                "DGUS.DLG、DWEENOG.DLG", C(1, "已知道歐瑞克的身分或住處", "Learned about Orrick or where he lives"));
            Rule("Orrick_Help", T("向歐瑞克打聽山口的騷動", "Ask Orrick about trouble in the pass"),
                T("可直接問歐瑞克庫達哈山口的異狀。知道他住在哪裡與正式開啟話題，各有紀錄。",
                    "You can ask Orrick about the strange events in Kuldahar Pass. Knowing where he lives and raising the topic are recorded separately."),
                "DORRICK.DLG", C(1, "已向歐瑞克問起異狀", "Asked Orrick about the disturbances"));
            Flow(QuestBook.Main, T("灰袍歐瑞克與塔裡的維諾", "Orrick the Gray and Weenog in the tower"),
                T("在庫達哈神殿詢問藥劑短缺，或直接向塔裡的維諾打聽，再找歐瑞克。",
                    "Ask about the potion shortage at the Kuldahar temple, or speak directly to Weenog at the tower, then look for Orrick."),
                S(0, "Know_Orrick", 1, "DGUS.DLG", "向古斯修士問路", "Get directions from Brother Gus",
                    "在伊爾梅特神殿請古斯協助治療，追問還能去哪裡找短缺的藥劑，再聽他說到鎮上西側小塔的歐瑞克。",
                    "Ask Gus for healing at the temple of Ilmater, then ask where else to find the remedies in short supply. He will point you to Orrick's tower on the west side of town.", 10),
                S(0, "Know_Orrick", 1, "DWEENOG.DLG", "請維諾介紹他的主人", "Ask Weenog about his master",
                    "進塔後先問維諾替誰工作，再問去哪裡找這位法師。若已知道歐瑞克的名字，可以直接請維諾帶路。",
                    "Inside the tower, ask who Weenog works for and where to find the wizard. If you know Orrick by name, ask Weenog for directions directly."),
                S(0, "Orrick_Help", 1, "DORRICK.DLG", "向歐瑞克問起庫達哈山口", "Ask Orrick about Kuldahar Pass",
                    "在塔裡見到歐瑞克後，選擇詢問山口的騷動。即使已聽其他人提過他的名字，仍要親自和他開啟話題。",
                    "Meet Orrick in the tower and ask about the disturbances in the pass. Raise the subject with him even if someone else already gave you his name."));

            Person("ORRICK", "灰袍歐瑞克", "Orrick the Gray",
                "居於庫達哈西側塔樓的法師，僱用維諾打理塔樓。米雷克引薦後，歐瑞克可將冬狼皮做成披風，或和康蘭合作製作雪猿皮甲。",
                "The wizard in the tower on the west side of Kuldahar employs Weenog to tend the tower. After Mirek's referral, Orrick can make a winter wolf cloak or work with Conlan on yeti hide armor.",
                "Know_Orrick Orrick_Help CDPelts", "DORRICK.DLG");
            Person("KUWEENOG", "維諾", "Weenog",
                "替灰袍歐瑞克管理塔樓家務的哥布林。問起他的主人時，他能說出法師的名字並指路。",
                "A goblin who tends Orrick the Gray's tower. Ask about his master to learn the wizard's name and where to find him.",
                "Know_Orrick", "DWEENOG.DLG");
        }

        static void AddWinterEncounters()
        {
            Rule("Know_Edion", T("和埋骨島的漁人伊迪恩相識", "Meet Edion the fisherman on Burial Isle"),
                T("先問伊迪恩的身分，讓他自稱漁人，再回應他的自我介紹。這筆紀錄會讓你在初次遇到斯卡達時問起伊迪恩。",
                    "Ask Edion who he is and respond after he introduces himself as a fisherman. The flag allows you to ask Skaldar about Edion during your first conversation."),
                "DEDION.DLG、DSKALD.DLG", C(1, "已知道伊迪恩的身分", "Learned Edion's identity"));
            Rule("Know_Edion_Wizard", T("伊迪恩說起身為死靈法師的過去", "Edion talks about his past as a necromancer"),
                T("在伊迪恩坦承自己曾是死靈法師後，追問發生過什麼事。與提爾農談起青年的憤怒之斧時，這筆情報可用來指出伊迪恩能幫忙。",
                    "Ask what happened after Edion admits he was a necromancer. This clue lets you suggest Edion's help when speaking to Tiernon about Young Rage."),
                "DEDION.DLG、DTIERNON.DLG", C(1, "已知道伊迪恩曾是法師", "Learned that Edion was a wizard"));
            Flow(QuestBook.Expansion, T("埋骨島的漁人與狼族薩滿", "The fisherman and the Wolf Tribe shaman"),
                T("想聽斯卡達評論伊迪恩，先與漁人相識。伊迪恩的身世可留在原處追問，或稍後回訪。",
                    "Meet the fisherman first if you want Skaldar's account of him. You can ask Edion about his past immediately or on a return visit."),
                S(0, "Know_Edion", 1, "DEDION.DLG", "先見伊迪恩並問他的身分", "Meet Edion and ask who he is",
                    "等伊迪恩說自己是漁人後，可問他是否不舒服。開口者智力至少 13 時，也可直接指出他不像普通漁人。",
                    "Once Edion calls himself a fisherman, ask whether he is unwell. A speaker with at least 13 Intelligence can point out that he seems to be more than a fisherman."),
                S(1, "Know_Edion", 1, "DSKALD.DLG", "初見時問斯卡達為何容許伊迪恩留下", "Ask Skaldar why Edion is allowed to stay",
                    "首次和斯卡達交談時，直接問為何允許伊迪恩留在島上。這個選項需要已與伊迪恩相識，斯卡達的評語不會另外設定相識紀錄。",
                    "In Skaldar's first conversation, ask why he lets Edion stay on the island. You must already know Edion. Skaldar's reply does not set a new meeting flag.", 2),
                S(1, "Know_Edion_Wizard", 1, "DEDION.DLG", "繼續追問伊迪恩的病況與過去", "Ask about Edion's past and illness",
                    "由病情可繼續問何謂快結束了，等他承認曾是死靈法師再追問發生了什麼。聽完可以問他是否願意交易魔法物品。",
                    "When asking about his illness, ask what he means by it ending soon, then ask what happened once he admits he was a necromancer. You can later ask whether he will trade magic items.", 16));

            Rule("Know_Emmerich", T("打聽獨林鎮的遊俠埃瑪奇", "Learn about Emmerich the Lonelywood ranger"),
                T("迪格比說埃瑪奇反對他們在林中設陷阱。其他鎮民和埃瑪奇自我介紹也可能留下同一值。狼人調查另有紀錄。",
                    "Digby says Emmerich objects to their traps in the woods. Other locals and Emmerich's own introduction can set the same flag. The werewolf investigation has separate records."),
                "DDIGBY.DLG、DEMMRCH.DLG", C(1, "知道遊俠埃瑪奇的身分", "Learned about Emmerich the ranger"));
            Flow(QuestBook.Expansion, T("獨林鎮的陷阱獵人與守林人", "Lonelywood's trappers and the forest caretaker"),
                T("可先聽迪格比的說法，再去問守林人，也可直接請埃瑪奇自我介紹。", "Hear Digby's version before visiting the forest caretaker, or ask Emmerich to introduce himself directly."),
                S(0, "Know_Emmerich", 1, "DDIGBY.DLG", "問迪格比為何抱怨埃瑪奇", "Ask why Digby complains about Emmerich",
                    "在迪格比談到打獵生計時問起埃瑪奇。他會說遊俠反對他們在森林設陷阱。遊俠與德魯伊有額外回話，德魯伊選項排除薩滿。",
                    "Ask Digby about Emmerich while discussing his work. He says the ranger objects to their traps in the woods. Rangers and druids have extra replies, and the druid reply excludes shamans.", 3),
                S(0, "Know_Emmerich", 1, "DEMMRCH.DLG", "當面找埃瑪奇核對他的身分", "Visit Emmerich and confirm who he is",
                    "已聽過他的名字時，可在初見時提及耳聞，再請他回答問題。若直問他是誰，也會留下同樣的紀錄。接下來要另外追查夜襲或迪格的目擊，才能查出狼人詛咒。",
                    "If you know his name, mention that you have heard of him when you meet and ask him questions. Asking who he is can set the same flag. Investigate the night attack or Doogal's account separately to learn about the werewolf curse."));
        }

        static void AddTrialsEncounters()
        {
            Rule("AR9701_visited", T("進入西南塔的心智試煉地窖", "Enter the southwest tower's test of wits"),
                T("造訪地窖時留下紀錄。答對後對話才會發放蓋爾爵士的事蹟（TALE2）。核對背包，或查看墓穴的西南石棺是否收下事蹟。",
                    "Entering the basement sets the visit flag. The dialogue awards the Tale of Sir Giles (TALE2) after the correct answer. Check the inventory or whether the southwest sarcophagus received the tale."),
                "AR9701.BCS", C(1, "已進入西南塔地窖", "Visited the southwest tower basement"));
            Rule("Answer_Fire", T("在心智試煉選過錯誤答案火", "Chose the wrong answer Fire in the test of wits"),
                T("火只是其中一個錯答。錯答有各自的紀錄和後續遭遇，正解風會發給蓋爾爵士的事蹟。",
                    "Fire is one of several wrong answers. Each wrong answer has its own flag and follow-up encounter. The correct answer Wind awards the Tale of Sir Giles."),
                "DCHALW.DLG", C(1, "曾回答火", "Answered Fire"));
            Flow(QuestBook.Trials, T("西南塔的風之謎語", "The southwest tower's riddle of the wind"),
                T("解開西南塔地窖的謎語可取得蓋爾爵士的事蹟。造訪、錯答和取得事蹟分開核對。",
                    "Solve the riddle in the southwest basement for the Tale of Sir Giles. Check the visit, any wrong answers, and the tale separately."),
                S(0, "AR9701_visited", 1, "AR9701.BCS", "抵達西南塔心智試煉地窖", "Arrival in the southwest tower's test of wits",
                    "用東北塔拉桿打開西南塔暗梯。下樓聽完謎語，選「風」（Wind），等對話交出蓋爾爵士的事蹟，再帶到守望騎士墓穴的西南石棺。",
                    "Use the northeast tower lever to open the southwest stairs. Hear the riddle below and answer Wind. Wait for the Tale of Sir Giles, then take it to the southwest sarcophagus in the Watchknight Crypt."),
                S(1, "Answer_Fire", 1, "DCHALW.DLG", "錯答後再次挑戰", "Retry the riddle after a wrong answer",
                    "若回答「火」，先應付觸發的遭遇，再回去重試。先前的錯答紀錄可以保留。領到蓋爾爵士的事蹟後，以背包或石棺核對進度。",
                    "If you answer Fire, deal with the encounter it triggers before retrying. The earlier wrong-answer flag can remain. Once you have the Tale of Sir Giles, check the inventory or the sarcophagus.", 2));

            Rule("AR9711_visited", T("進入瑪路拉德城堡王座廳", "Visit the Maluradek throne room"),
                T("王座廳腳本在進場時留下造訪紀錄。幽靈英雄的出現取決於戰鬥腳本與各人的條件，入場無法證明打過哪一位。",
                    "The throne room records entry. Spectral Heroes depend on the battle script and their individual conditions. Entry alone cannot establish which ones you fought."),
                "AR9711.BCS", C(1, "已進入王座廳", "Visited the throne room"));
            Flow(QuestBook.Trials, T("東南塔同伴在王座廳的幽影", "Southeast tower companions in the throne room"),
                T("東南塔的艾德蘭和剎海跟喀力克同行。王座廳最後試煉會依各自的死亡紀錄決定是否出現他們的幽靈化身。",
                    "Adran and Shelhai accompany Criek in the southeast tower. The final throne room trial checks their individual death records to decide whether their Spectral Heroes can appear."),
                S(0, "AR9708_visited", 1, "AR9708.BCS", "抵達艾德蘭和剎海所在的東南塔", "Arrival in Adran and Shelhai's southeast tower",
                    "和喀力克交涉時可聽見他要求艾德蘭和剎海動手。先確認兩人在東南塔的命運，王座廳會分別讀取兩人的死亡紀錄。",
                    "During the confrontation, Criek calls Adran and Shelhai by name and orders them to attack. Check what happened to each in the tower. The throne room reads their death records individually."),
                S(1, "AR9711_visited", 1, "AR9711.BCS", "抵達王座廳的最終試煉場地", "Arrival in the throne room of the final trial",
                    "修好洞窟傳送門並抵達王座廳後，等誘惑大師發起最後試煉。最後一批幽靈出現時，再核對艾德蘭（TRADRAN）與剎海（TRSHELH）各自是否現身。",
                    "Repair the cave portal and let the Luremaster start the final trial in the throne room. In the final group, check separately whether Adran (TRADRAN) and Shelhai (TRSHELH) appear."));
        }
    }
}
