namespace ThreeRealms
{
    internal static partial class IwdStory
    {
        static void AddDaleJourneys()
        {
            Rule("DAMIEN_QUEST", T("達米恩的漁獲", "Damien's catch"),
                T("東避風港的達米恩在湖邊碰上怪物，放掉了漁獲。還魚與留下魚各有紀錄，加斯帕在再次交談時會作不同回應。",
                    "Damien drops his catch when monsters surprise him by the lake in Easthaven. Returning and keeping the fish set different records, which Gaspar reads on a later conversation."),
                "DDAMIEN.DLG、DGASPAR.DLG",
                C(0, "達米恩仍可詢問找魚的進度", "Damien can still ask about the missing fish"),
                C(1, "決定留下達米恩的魚", "Decided to keep Damien's fish"),
                C(2, "還魚並與達米恩道別", "Returned the fish and said goodbye to Damien"));
            Flow(QuestBook.Main, T("湖邊的怪物與達米恩的魚", "The Lakeside Monsters and Damien's Fish"),
                T("從東避風港過橋到湖岸找回漁獲，再決定如何答覆達米恩。看日誌可確認是否已聽到孩子的請求。",
                    "Cross the bridge in Easthaven to retrieve Damien's catch by the lakeshore, then choose how to answer him. Check the journal to see whether you heard his request."),
                S(0, "DAMIEN_QUEST", 0, "DDAMIEN.DLG", "問孩子怪物在哪裡", "Ask the boy where the monsters are",
                    "追問怪物的位置，到橋另一頭的湖岸搜尋魚（FISH）。這個階段也涵蓋初次碰面。",
                    "Ask where the monsters are, then look for the fish (FISH) on the far side of the bridge. This stage also covers the initial encounter."),
                S(1, "DAMIEN_QUEST", 2, "DDAMIEN.DLG", "把找回的魚交給達米恩", "Give Damien his fish back",
                    "帶著魚回去，選擇直接歸還或在要求報酬後改口歸還。道別後再找加斯帕，可聽他對你幫忙的反應。",
                    "Return with the fish and either give it back immediately or relent after asking for payment. After saying goodbye, revisit Gaspar for his reaction to your help."),
                S(1, "DAMIEN_QUEST", 1, "DDAMIEN.DLG", "把魚留給自己", "Keep the fish",
                    "若選擇留下他的魚，達米恩會說要告訴父親。再次到加斯帕家可聽到他的責備。商隊契約要另行處理。",
                    "If you decide to keep his fish, Damien says he will tell his father. Revisit Gaspar's home to hear his rebuke. Handle the caravan contract separately."));

            Rule("Drunk_Quest", T("老傑德的酒與勸說", "Old Jed's wine and advice"),
                T("交酒與成功勸說都能到達階段 3。請核對已存階段和日誌，交酒看完成紀錄，勸說看資訊紀錄。手上有酒也無法證明走了哪條路。",
                    "Both routes reach stage 3. Compare the saved stage with the completed quest entry for delivery or the information entry for advice. Carrying wine alone cannot identify the route."),
                "DOLDJED.DLG",
                C(0, "可以第一次與老傑德談酒", "Can ask Old Jed about wine for the first time"),
                C(1, "答應替老傑德拿酒", "Agreed to fetch wine for Old Jed"),
                C(2, "拒絕或撤回拿酒的承諾", "Refused to fetch wine or withdrew the promise"),
                C(3, "交酒或成功勸說", "Delivered the wine or gave advice successfully"));
            Flow(QuestBook.Main, T("東避風港的老傑德", "Old Jed in Easthaven"),
                T("可以買酒、拒絕後再談，或由符合條件的說話者提供勸告。查閱結果時比對同次答覆。",
                    "Buy wine, decline and reconsider later, or have a qualified speaker give advice. Check which reply produced the result."),
                S(0, "Drunk_Quest", 0, "DOLDJED.DLG", "詢問老傑德為什麼要喝酒", "Ask why Old Jed wants a drink",
                    "在東避風港聽他抱怨沒有酒就無法捕魚。答應跑腿前也可先看看說話者有沒有勸說選項。",
                    "Listen to him explain why he thinks he needs wine to fish. Before taking the errand, check whether your speaker has an advice option."),
                S(1, "Drunk_Quest", 1, "DOLDJED.DLG", "接下買酒的委託", "Accept the wine errand",
                    "到鎮東北角的波馬商店找一瓶酒（WINE），再回老傑德身邊。",
                    "Look for a bottle of wine (WINE) in Pomab's shop in the northeast of town, then return to Old Jed."),
                S(1, "Drunk_Quest", 2, "DOLDJED.DLG", "婉拒或者反悔", "Decline or reconsider",
                    "如果改口想幫忙，可再答應替他買酒。已有酒時可直接交給他。",
                    "If you change your mind after declining, agree to get the wine. If you already have it, you can hand it over."),
                S(2, "Drunk_Quest", 3, "DOLDJED.DLG", "把酒交給老傑德", "Give Old Jed the bottle",
                    "在身上有酒時回老傑德身邊，選擇交酒。他會收下瓶子，日誌另記完成。",
                    "Take a bottle back to Old Jed and hand over the wine. He takes the bottle and the journal records the delivery.",journal:34194),
                S(1, "Drunk_Quest", 3, "DOLDJED.DLG", "勸老傑德重新看待喝酒的習慣", "Advise Old Jed about his drinking",
                    "改由智力至少 16、魅力至少 15 的隊員說話。選擇酒只是他失去青春的象徵，聽完他的感謝再道別。這條路不用買酒。",
                    "Use a speaker with at least 16 Intelligence and 15 Charisma. Explain that wine symbolizes his lost youth and let him finish thanking you. This route needs no bottle.",journal:34189));

            Person("DAMIEN", "達米恩", "Damien",
                "加斯帕的兒子。東避風港湖岸出現怪物時丟下漁獲逃跑，後來會向父親說明旅人怎麼處理找回的魚。",
                "Gaspar's son fled the lakeshore when monsters appeared. He later tells his father how the party handled his recovered fish.",
                "DAMIEN_QUEST", "DDAMIEN.DLG、DAMIEN2.CRE");
            Person("EHOLDJED", "老傑德", "Old Jed",
                "住在東避風港的漁人，認為打魚少不了酒。他會指路到波馬的商店，也可能聽進善於勸說的旅人的建議。",
                "An Easthaven fisherman who insists he needs wine to fish. He points travelers to Pomab's shop and can respond to a persuasive speaker's advice.",
                "Drunk_Quest", "DOLDJED.DLG、OLDJED.CRE");
            Person("POMAB", "波馬", "Pomab",
                "經營東避風港東北方商店的商人。老傑德要找的酒可從這裡取得。",
                "The merchant in northeast Easthaven whose shop stocks the wine Old Jed asks for.",
                "Drunk_Quest", "DPOMAB.DLG、POMAB.CRE");
        }

        static void AddWinterJourneys()
        {
            Rule("Know_Purvis", T("海莉提起獨林鎮的挖墓人", "Hailee mentions Lonelywood's gravedigger"),
                T("海莉會提到波維士。先前聽過他的名字，後來見到他時可以選認出挖墓人的答覆。",
                    "Hailee can tell you about Purvis. Knowing his name can unlock a reply recognizing the gravedigger in a later encounter."),
                "DHAILEE.DLG、DPURVIS.DLG",
                C(1, "向海莉查問波維士是誰", "Asked Hailee who Purvis is"));
            Rule("THURLOW_MURDER", T("瑟羅家命案與波維士的去向", "The Thurlow murders and Purvis's whereabouts"),
                T("瑟羅家對質、逃離與後續襲擊各有腳本紀錄。襲擊腳本也能將值清回零。",
                    "Scripts track the confrontation at the Thurlow home, the escape, and the later attack. The attack script can also reset the value to zero."),
                "LWPRVFND.BCS、LWPRVESC.BCS、LWPURV6.BCS、AR9106.BCS、AR9107.BCS、DPURVIS.DLG",
                C(1, "觸發瑟羅家命案現場", "Triggered the scene at the Thurlow home"),
                C(2, "波維士離開瑟羅家", "Purvis has left the Thurlow home"),
                C(3, "後續襲擊已觸發", "The later ambush has started"));
            Flow(QuestBook.Expansion, T("從海莉的線索追查瑟羅家命案", "From Hailee's Clue to the Thurlow Murders"),
                T("可先聽海莉說起挖墓人。鎮上案情推進後，回瑟羅家詢問波維士。追查現場時比較認識和初次見面的答覆。",
                    "You can hear about the gravedigger from Hailee beforehand. Return to the Thurlows' house as events in town develop. Compare the replies for recognizing Purvis and meeting him for the first time."),
                S(0, "Know_Purvis", 1, "DHAILEE.DLG", "向海莉打聽挖墓人", "Ask Hailee about the gravedigger",
                    "海莉談到爬樹或用松果捉弄鎮民時，追問波維士是誰。只聽名字也能取得辨認線索。",
                    "When Hailee mentions climbing trees or throwing briarcones, ask who Purvis is. Hearing his name provides the later recognition clue."),
                S(0, "THURLOW_MURDER", 1, "LWPRVFND.BCS", "回到瑟羅家查看異狀", "Investigate the Thurlow home",
                    "若瑟羅家已觸發命案過場，上樓與波維士對質，追問他對瑟羅一家做了什麼。即使沒先向海莉打聽，也能直接提問。",
                    "If the murder scene at the Thurlow home has triggered, confront Purvis upstairs and ask what he did to the Thurlows. You can question him without first speaking to Hailee."),
                S(2, "THURLOW_MURDER", 2, "LWPRVESC.BCS", "波維士趁對話結束逃離", "Purvis escapes at the end of the exchange",
                    "聽完波維士的供詞後，他會從屋內逃走。往樓下走時留意他再度現身。",
                    "After giving his account, Purvis makes his escape. Watch for him again when you head downstairs."),
                S(3, "THURLOW_MURDER", 3, "LWPURV6.BCS", "在瑟羅家樓下應對波維士的襲擊", "Face Purvis's ambush on the lower floor",
                    "後續襲擊的旗標只記錄觸發。到瑟羅家下層確認波維士的實際狀態與勝負。若讀到零，還要確認進度是否曾經觸發再重設。",
                    "The ambush flag records its start. Check Purvis downstairs at the Thurlow home to verify victory. A zero can also mean the encounter flag was reset."));

            Rule("Know_Kieran", T("知道哨音絞架旅店由基藍經營", "Learn that Kieran runs the Whistling Gallows"),
                T("莫道夫可以在旅店介紹基藍。也可直接與基藍交談，兩條路共用同一紀錄。",
                    "Murdaugh can introduce Kieran at the inn. Speaking to Kieran directly can set the same record."),
                "DMURDAUG.DLG、DKIERAN2.DLG", C(1, "知道旅店主人基藍的名字", "Learned the name of Kieran the innkeeper"));
            Rule("Know_Quinn", T("莫道夫介紹沃金的祭司", "Murdaugh points out Waukeen's priest"),
                T("問莫道夫哪裡有祭司，他會提起打理沃金神殿的昆恩。",
                    "Ask Murdaugh where to find a priest and he will point out Quinn, who tends Waukeen's shrine."),
                "DMURDAUG.DLG", C(1, "從莫道夫那裡打聽到昆恩", "Learned about Quinn from Murdaugh"));
            Flow(QuestBook.Expansion, T("向莫道夫打聽獨林鎮的旅店與神殿", "Murdaugh's Lonelywood Referrals"),
                T("在哨音絞架旅店找莫道夫。接受他介紹酒保，或請他說明鎮上在哪裡能找到祭司。兩個線索各別記下。",
                    "Find Murdaugh at the Whistling Gallows Inn. Let him introduce the barkeep or ask him where to find a priest in town. The two leads are recorded separately."),
                S(0, "Know_Kieran", 1, "DMURDAUG.DLG", "讓莫道夫介紹旅店主人", "Let Murdaugh introduce the innkeeper",
                    "和莫道夫接著談喝酒，他會介紹基藍。也可直接找基藍，讓他自我介紹再詢問住宿和情報。",
                    "Talk to Murdaugh about getting a drink and let him introduce Kieran. You can also ask Kieran to introduce himself directly before asking about a room or local information."),
                S(0, "Know_Quinn", 1, "DMURDAUG.DLG", "問莫道夫哪裡可以找到祭司", "Ask Murdaugh where to find a priest",
                    "先問莫道夫獨林鎮的情況，再問何處有祭司。到旅店對街的金色會所找昆恩，向他詢問服務或生意方面的消息。",
                    "Ask Murdaugh about Lonelywood and where to find a priest. Find Quinn across the lane at the Golden Lodge, then ask about his services or business leads."));
        }

        static void AddTrialsJourneys()
        {
            Rule("AR9700_visited", T("瑪路拉德城堡庭院造訪", "Castle Maluradek courtyard visit"),
                T("庭院路線的地區腳本記下隊伍是否進入。庭院內的事件有各自的記錄。",
                    "The courtyard area script records a visit. Encounters in the courtyard have separate records."),
                "AR9700.BCS", C(1, "進入過瑪路拉德城堡庭院", "Visited the courtyard of Castle Maluradek"));
            Rule("AR9700_HANGING_MAN", T("城堡庭院的吊屍過場", "The hanging body in the castle courtyard"),
                T("靠近吊屍觸發的過場和入場各有紀錄。其他區域的腳本能將此值清為零。",
                    "The hanging body cutscene and area entry are tracked independently. Scripts in other castle areas can reset the cutscene flag to zero."),
                "CYHANGT.BCS、AR9700.BCS、AR9709.BCS",
                C(1, "庭院吊屍過場已觸發", "Triggered the hanging body cutscene"));
            Flow(QuestBook.Trials, T("探索瑪路拉德城堡庭院", "Exploring the Courtyard of Castle Maluradek"),
                T("從霍巴帶隊抵達處往庭院探索，可查看吊屍處的可選事件。這筆記錄和北門幽魂的試煉分開。",
                    "Explore the courtyard from Hobart's arrival point and watch for the optional hanging body encounter. This record is separate from the north gate ghost's trial."),
                S(0, "AR9700_visited", 1, "AR9700.BCS", "抵達瑪路拉德城堡庭院", "Arrival in Castle Maluradek's courtyard",
                    "探索庭院時留意吊屍的地點。若你要推進主堡試煉，去北門找幽魂交談。",
                    "Look for the hanging body while exploring the courtyard. To advance the keep's trials, speak to the ghost by the north gate."),
                S(1, "AR9700_HANGING_MAN", 1, "CYHANGT.BCS", "靠近吊屍觸發庭院過場", "Approach the hanging body to trigger the cutscene",
                    "到吊屍旁觸發過場後，留意附近的敵人。後續城堡腳本可重設旗標，因此零值無法判定從未觸發。",
                    "Approach the hanging body and watch for enemies after the cutscene. Later castle scripts can reset the flag, so zero alone cannot establish whether it ever fired."));

            Rule("SPAWN_ERRIS", T("伊里斯的石棺收下事蹟", "Erris's sarcophagus received his tale"),
                T("西北石棺的腳本檢查並取走伊里斯的事蹟（TALE3）。",
                    "The northwest sarcophagus script checks for and takes the Tale of Sir Erris (TALE3)."),
                "CPERRIST.BCS、AR9714.BCS", C(1, "已觸發伊里斯出現的條件", "Triggered the appearance of Erris"));
            Rule("SPAWN_GEDDIAN", T("蓋迪恩的石棺收下事蹟", "Geddian's sarcophagus received his tale"),
                T("東北石棺的腳本檢查並取走蓋迪恩的事蹟（TALE1）。",
                    "The northeast sarcophagus script checks for and takes the Tale of Sir Geddian (TALE1)."),
                "CPGEDDIT.BCS、AR9714.BCS", C(1, "已觸發蓋迪恩出現的條件", "Triggered the appearance of Geddian"));
            Rule("SPAWN_GILES", T("蓋爾的石棺收下事蹟", "Giles's sarcophagus received his tale"),
                T("西南石棺的腳本檢查並取走蓋爾的事蹟（TALE2）。",
                    "The southwest sarcophagus script checks for and takes the Tale of Sir Giles (TALE2)."),
                "CPGILEST.BCS、AR9714.BCS", C(1, "已觸發蓋爾出現的條件", "Triggered the appearance of Giles"));
            Rule("SPAWN_ZIERKKI", T("基爾其的石棺收下事蹟", "Zierkki's sarcophagus received his tale"),
                T("東南石棺的腳本檢查並取走基爾其的事蹟（TALE4）。",
                    "The southeast sarcophagus script checks for and takes the Tale of Sir Zierkki (TALE4)."),
                "CPZIERKT.BCS、AR9714.BCS", C(1, "已觸發基爾其出現的條件", "Triggered the appearance of Zierkki"));
            Flow(QuestBook.Trials, T("逐一核對四位守望騎士的石棺", "Checking the Four Watchknight Sarcophagi"),
                T("將每卷事蹟放入對應的石棺。每口石棺有自己的觸發紀錄，放入後留在墓室等該騎士現身道別，再到下一口石棺。",
                    "Place each tale in its matching sarcophagus. Each coffin has its own trigger. Stay for the knight to appear and say farewell before moving to another sarcophagus."),
                S(0, "SPAWN_ERRIS", 1, "CPERRIST.BCS", "交還伊里斯的事蹟", "Return Erris's tale",
                    "把西北塔力量試煉的事蹟（TALE3）放入墓室西北的石棺。等伊里斯現身，到安息人數查看道別進度。",
                    "Place the strength trial's tale (TALE3) in the northwest sarcophagus. Wait for Erris and check the separate farewell count."),
                S(0, "SPAWN_GEDDIAN", 1, "CPGEDDIT.BCS", "交還蓋迪恩的事蹟", "Return Geddian's tale",
                    "把東北塔勇氣試煉六箱中找到的事蹟（TALE1）放入墓室東北的石棺，等蓋迪恩現身。",
                    "Place the tale (TALE1) from one of the courage trial's six chests in the northeast sarcophagus and wait for Geddian."),
                S(0, "SPAWN_GILES", 1, "CPGILEST.BCS", "交還蓋爾的事蹟", "Return Giles's tale",
                    "把解開西南塔謎語後拿到的事蹟（TALE2）放入墓室西南的石棺，等蓋爾現身。",
                    "Place the tale (TALE2) from the southwest tower riddle in the southwest sarcophagus and wait for Giles."),
                S(0, "SPAWN_ZIERKKI", 1, "CPZIERKT.BCS", "交還基爾其的事蹟", "Return Zierkki's tale",
                    "把東南塔毅力試煉的事蹟（TALE4）放入墓室東南的石棺，等基爾其現身。",
                    "Place the perseverance trial's tale (TALE4) in the southeast sarcophagus and wait for Zierkki."));
        }
    }
}
