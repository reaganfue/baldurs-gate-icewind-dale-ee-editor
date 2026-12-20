namespace ThreeRealms
{
    internal static partial class IwdStory
    {
        static void AddWinter()
        {
            Rule("HJOLLDER_QUEST", T("約勒戴爾的戰爭預言", "Hjollder's warning of war"),
                T("熊族薩滿從庫達哈邀隊伍前往獨林鎮，追查威福丹復生與十鎮戰爭的真正起因。", "The Bear Tribe shaman brings the party from Kuldahar to Lonelywood to investigate Wylfdene's return and the threat to Ten Towns."),
                "DHJOLLDE.DLG、DWYLF.DLG",
                C(1, "暫緩接受薩滿邀請", "Deferred the shaman's invitation"),
                C(2, "同意隨約勒戴爾啟程", "Agreed to travel with Hjollder"),
                C(3, "確認前往獨林鎮", "Confirmed departure for Lonelywood"),
                C(4, "薩滿約在蜜酒之廳再會", "Arranged to meet the shaman in the mead hall"),
                C(5, "在埋骨島遇見遭放逐的薩滿", "Met the exiled shaman on Burial Isle"),
                C(6, "受託搜索埋骨島古墓", "Asked to search the barrows on Burial Isle"),
                C(7, "向薩滿出示被毀損的護符", "Showed the defaced amulet to the shaman"),
                C(8, "得知暗霜先知的身分", "Learned the Gloomfrost Seer's identity"),
                C(9, "與薩滿約定返回營地揭穿威福丹", "Made plans to expose Wylfdene at the camp"),
                C(10, "向約勒戴爾取回部落勳章", "Recovered the tribal insignia from Hjollder"),
                C(11, "冰鏡揭露威福丹的真相", "The ice mirror exposed Wylfdene"),
                C(12, "接下追擊逃逸古靈的請託", "Agreed to pursue the fugitive spirit"),
                C(13, "已記錄前往太古巨龍島的出航對話", "Departure conversation recorded for the Isle of the Great Wyrm"));
            Rule("ar9200_revealed", T("蠻族營地的位置", "Location of the barbarian camp"),
                T("獨林鎮居民能指出蠻族營地，供隊伍前往求見威福丹。", "Lonelywood residents can point out the barbarian camp so the party can seek an audience with Wylfdene."),
                "DROALD.DLG、DEMMRCH.DLG、DRAWL.DLG",
                C(1, "打聽到亨格洛營地", "Learned where to find the Hengorot camp"));
            Rule("HJOLLDER_BANISHED", T("約勒戴爾遭放逐", "Hjollder's banishment"),
                T("威福丹容許隊伍活著離開。薩滿遭放逐後，追查移往埋骨島。", "Wylfdene allows the party to leave alive. After the shaman's exile, the investigation moves to Burial Isle."),
                "DWYLF.DLG",
                C(1, "威福丹令隊伍離開並放逐薩滿", "Wylfdene dismissed the party and banished the shaman"));
            Rule("In_9300", T("小奈德的埋骨島渡船", "Young Ned's Burial Isle ferry"),
                T("在碼頭可請小奈德擺渡。往返選項分別記錄去程與返程。", "Young Ned offers passage at the docks. His dialogue records the outward and return crossings separately."),
                "DYOUNGNE.DLG",
                C(1, "確認搭船前往埋骨島", "Confirmed the crossing to Burial Isle"),
                C(0, "確認搭船返回獨林鎮", "Confirmed the crossing back to Lonelywood"));
            Rule("Know_Soul", T("埋骨島的異靈線索", "Clues to the foreign spirit"),
                T("埋骨島的亡靈記得威福丹由古墓復起，並留下陌生靈魂的痕跡。", "Spirits on Burial Isle remember Wylfdene rising from his tomb and the mark left by a foreign soul."),
                "DSKALD.DLG、DMEBD.DLG",
                C(1, "亡靈證實古墓復生的異狀", "A burial spirit described the unnatural rising"));
            Rule("Tiernon_Cut_Scene", T("提爾農的冰製鑰匙", "Tiernon's key of ice"),
                T("失明的矮人鐵匠以暗霜之冰製成鏡子，供隊伍開啟先知藏身處。", "The blind dwarf smith fashions a mirror from Gloomfrost ice to open the Seer's hiding place."),
                "DTIERNON.DLG",
                C(2, "提爾農交付打開先知洞門的冰鏡", "Tiernon supplied the ice mirror for the Seer's door"));
            Rule("FOUND_SEER", T("找到暗霜先知", "Finding the Gloomfrost Seer"),
                T("在洞穴遇見先知後，仍須核對冰鏡及她交代的用途。", "After reaching the Seer, check for the ice mirror and her instructions for using it."),
                "DSEER.DLG、DHJOLLDE.DLG",
                C(1, "與洞穴中的暗霜先知接觸", "Spoke to the Seer in her cave"));
            Rule("Looked_Mirror", T("威福丹照看冰鏡", "Wylfdene looks into the ice mirror"),
                T("在第二次晉見時，隊伍可要求威福丹以冰鏡證明自己的說法。", "At the second audience the party can challenge Wylfdene to prove his claim by looking into the ice mirror."),
                "DWYLF.DLG",
                C(1, "在蜜酒之廳當面出示冰鏡", "Presented the ice mirror in the mead hall"));
            Rule("GEM_ACTIVE", T("依卡莎拉契的靈魂寶石現身", "Icasaracht's soul gem awakens"),
                T("太古巨龍島的最後戰鬥分成龍身與靈魂寶石兩個階段。", "The final encounter on the Isle of the Great Wyrm has separate dragon and soul gem phases."),
                "AR9604.BCS、ILDRGDIE.BCS",
                C(1, "龍身倒下後靈魂寶石啟動", "The soul gem activated after the dragon fell"));
            Rule("HOW_COMPLETED", T("寒冬之心終局判定", "Heart of Winter finale"),
                T("終局區域及靈魂寶石腳本共同記錄資料片的完結。", "The finale area and soul gem scripts record completion of the expansion."),
                "AR9604.BCS、ILGEMDED.BCS",
                C(1, "終局腳本記錄資料片已完結", "The finale script recorded expansion completion"));

            Flow(QuestBook.Expansion, T("寒冬之心｜從庫達哈到太古巨龍島", "Heart of Winter | From Kuldahar to the Isle of the Great Wyrm"),
                T("跟隨熊族薩滿的調查，從獨林鎮、埋骨島與暗霜之地一路追到巨龍巢穴。", "Follow the Bear Tribe shaman's investigation through Lonelywood, Burial Isle and Gloomfrost to the dragon's lair."),
                S(0, "HJOLLDER_QUEST", 1, "DHJOLLDE.DLG", "暫緩薩滿的邀請", "Postpone the shaman's invitation",
                    "在庫達哈安排好隊伍後，重新找約勒戴爾談前往獨林鎮。", "Prepare the party in Kuldahar, then speak with Hjollder again about traveling to Lonelywood."),
                S(0, "HJOLLDER_QUEST", 2, "DHJOLLDE.DLG", "接受防止戰爭的邀請", "Accept the invitation to avert war",
                    "答允約勒戴爾的請求，確認隊伍是否已準備出發。", "Agree to Hjollder's request and confirm whether the party is ready to depart."),
                S(2, "HJOLLDER_QUEST", 3, "DHJOLLDE.DLG", "啟程前往獨林鎮", "Set out for Lonelywood",
                    "在出發對話選擇已準備好，抵達後聽取薩滿說明鎮上形勢。", "Choose the ready-to-depart reply, then listen to the shaman's briefing on arrival."),
                S(3, "HJOLLDER_QUEST", 4, "DHJOLLDE.DLG", "與薩滿約在蜜酒之廳會合", "Arrange to meet at the mead hall",
                    "到鎮上打聽蠻族營地。可向旅店裡的羅德或鎮上的埃瑪奇問路。", "Ask in town about the barbarian camp. Roald at the inn or Emmerich in town can give directions."),
                S(4, "ar9200_revealed", 1, "DROALD.DLG", "取得亨格洛方向", "Get directions to Hengorot",
                    "從世界地圖往東前往營地，在入口找因加，進蜜酒之廳與威福丹交涉。", "Use the world map to head east to the camp, speak with Angaar at the entrance and see Wylfdene in the mead hall."),
                S(5, "HJOLLDER_BANISHED", 1, "DWYLF.DLG", "首次晉見後薩滿遭放逐", "The shaman is exiled after the first audience",
                    "回獨林鎮碼頭找小奈德，詢問前往埋骨島的渡船。", "Return to the Lonelywood docks and ask Young Ned for passage to Burial Isle."),
                S(6, "In_9300", 1, "DYOUNGNE.DLG", "搭船前往埋骨島", "Take the ferry to Burial Isle",
                    "向小奈德確認出發，到島上找約勒戴爾。途中可向鬼薩滿打聽古墓。", "Confirm departure with Young Ned and look for Hjollder on the island. Ask the ghost shaman about the barrows on the way."),
                S(7, "HJOLLDER_QUEST", 5, "DHJOLLDE.DLG", "與埋骨島上的薩滿重逢", "Find the shaman on Burial Isle",
                    "向約勒戴爾表明身分，追問他懷疑威福丹復生的緣由。", "Identify yourself to Hjollder and ask why he doubts Wylfdene's return."),
                S(8, "HJOLLDER_QUEST", 6, "DHJOLLDE.DLG", "受託搜尋威福丹的古墓", "Search Wylfdene's barrow",
                    "進入埋骨島的古墓，從威福丹墓中找被毀損的護符。", "Enter the Burial Isle barrows and look in Wylfdene's tomb for a defaced amulet."),
                S(9, "Know_Soul", 1, "DSKALD.DLG", "查問埋骨島亡靈的證詞", "Hear the burial spirit's testimony",
                    "詢問斯卡達關於復生酋長的見聞，再帶著墓中取得的證物回見薩滿。", "Ask Skaldar what he saw of the risen chieftain, then take the evidence from the tomb to the shaman."),
                S(9, "HJOLLDER_QUEST", 7, "DHJOLLDE.DLG", "把毀損護符交給約勒戴爾", "Show the defaced amulet to Hjollder",
                    "告訴約勒戴爾護符是在威福丹墓中找到的，繼續問有誰能辨識寄居的靈魂。", "Tell Hjollder where you found the amulet and ask who can identify the spirit inhabiting Wylfdene."),
                S(11, "HJOLLDER_QUEST", 8, "DHJOLLDE.DLG", "問明暗霜先知的來歷", "Learn who the Gloomfrost Seer is",
                    "聽約勒戴爾說出先知與麋鹿部落的關係，再向他確認下一站。", "Hear how the Seer was connected to the Elk Tribe, then confirm the next destination with Hjollder."),
                S(12, "HJOLLDER_QUEST", 9, "DHJOLLDE.DLG", "約定在蠻族營地重會", "Plan to reunite at the barbarian camp",
                    "請小奈德送隊伍回獨林鎮，再由世界地圖前往暗霜之地。", "Ask Young Ned to return you to Lonelywood, then use the world map to reach Gloomfrost."),
                S(13, "In_9300", 0, "DYOUNGNE.DLG", "從埋骨島搭船返回獨林鎮", "Take the ferry back from Burial Isle",
                    "回到獨林鎮後前往暗霜之地，在洞穴中找提爾農。", "Head to Gloomfrost from Lonelywood and find Tiernon in the caverns."),
                S(14, "Tiernon_Cut_Scene", 2, "DTIERNON.DLG", "請提爾農製作先知洞門的鑰匙", "Have Tiernon make the key to the Seer's door",
                    "帶著冰鏡深入洞穴，按提爾農的提示讓洞門映在鏡中。", "Carry the ice mirror deeper into the caverns and follow Tiernon's instruction to reflect the door in it."),
                S(15, "FOUND_SEER", 1, "DSEER.DLG", "在洞穴找到暗霜先知", "Find the Seer in her cave",
                    "聽她說明如何以冰鏡識破威福丹，確認隊伍取得她要你帶去的鏡子。", "Hear how the ice mirror exposes Wylfdene and check that the party has the mirror she wants you to take."),
                S(16, "HJOLLDER_QUEST", 10, "DHJOLLDE.DLG", "帶鏡向約勒戴爾報告並取回勳章", "Report with the mirror and recover the insignia",
                    "回營地找因加。見過先知（FOUND_SEER > 0）且隊伍持有冰鏡（MIRROR 或 MIRROR2）時，可以要求晉見。再選擇說明已通過試煉（Passed_Test = 1），或交出部落勳章（WYLFINS），然後帶冰鏡進蜜酒之廳。", "Return to Angaar at the camp. To request an audience, meet the Seer (FOUND_SEER > 0) and carry either ice mirror (MIRROR or MIRROR2). Cite the passed trial (Passed_Test = 1) or hand over the tribal insignia (WYLFINS), then take the ice mirror into the mead hall."),
                S(17, "Looked_Mirror", 1, "DWYLF.DLG", "請威福丹照看鏡中的自己", "Ask Wylfdene to look at his reflection",
                    "選擇讓威福丹直視冰鏡，等待對質演出揭露寄居的靈魂。", "Choose the reply asking Wylfdene to look into the mirror and let the confrontation reveal the spirit."),
                S(18, "HJOLLDER_QUEST", 11, "DWYLF.DLG", "揭穿威福丹身上的古靈", "Expose the ancient spirit in Wylfdene",
                    "對質後找約勒戴爾談靈魂逃往何處，以及如何追上它。", "After the confrontation, ask Hjollder where the spirit fled and how to pursue it."),
                S(19, "HJOLLDER_QUEST", 12, "DHJOLLDE.DLG", "答應追擊逃亡靈魂", "Agree to pursue the fleeing spirit",
                    "在向約勒戴爾確認登船前完成補給與想處理的獨林鎮支線。", "Resupply and finish any Lonelywood business you wish to settle before confirming the voyage with Hjollder."),
                S(20, "HJOLLDER_QUEST", 13, "DHJOLLDE.DLG", "核對出航前的對話", "Check the departure conversation",
                    "先確認船隻和隊伍所在地。抵達太古巨龍島後再探索要塞，深入最終區域尋找依卡莎拉契。", "Check the boat and your party's location. Once on the Isle of the Great Wyrm, explore the stronghold and descend to find Icasaracht."),
                S(21, "GEM_ACTIVE", 1, "AR9604.BCS", "龍身倒下進入寶石戰鬥", "The dragon falls and the gem phase begins",
                    "轉向依卡莎拉契的靈魂寶石，打破她留存靈魂的容器。", "Turn to Icasaracht's soul gem and destroy the vessel holding her spirit."),
                S(22, "HOW_COMPLETED", 1, "ILGEMDED.BCS", "靈魂寶石終局已記錄", "Soul gem finale registered",
                    "讓終局演出播完，再核對遊戲目前的位置與《寒冬之心》的日誌。", "Let the final sequence finish, then check the current location and the Heart of Winter journal."));

            AddWinterLonelywood();
            AddWinterCaverns();
            AddWinterWell();
            AddWinterRepairs();
            AddWinterPeople();
        }

        static void AddWinterLonelywood()
        {
            Rule("Know_Assassin", T("十鎮刺客事件", "The Ten Towns assassin"),
                T("鎮民、威福丹及博德瑪對十鎮派遣的使者各有說法。", "Townsfolk, Wylfdene and Baldemar give different accounts of the delegate sent by Ten Towns."),
                "DARDEN.DLG、DWYLF.DLG、DBALDEMR.DLG",
                C(1, "查問曾到鎮上的外地客", "Asked about a stranger who visited town"),
                C(2, "威福丹將來客指為刺客", "Wylfdene named the delegate as an assassin"),
                C(3, "博德瑪承認刺殺計畫", "Baldemar admitted the assassination plot"));
            Rule("Spoke_To_Purvis", T("波維士出現在獨林鎮", "Purvis in Lonelywood"),
                T("挖墓人波維士平日以挖洞為業。後來可在瑟羅家一帶追問他與刺客的關係。", "Purvis presents himself as a gravedigger. Later, near the Thurlows' home, he can be questioned about his connection to the assassin."),
                "DPURVIS.DLG",
                C(1, "曾與挖墓人波維士談話", "Spoke with Purvis the gravedigger"));
            Flow(QuestBook.Expansion, T("十鎮使者與刺殺計畫", "The Ten Towns delegate and assassination plot"),
                T("沿著瑟羅家、蠻族營地與獨林鎮挖墓人的不同證詞追查。", "Trace conflicting accounts from the Thurlows, the barbarian camp and the Lonelywood gravedigger."),
                S(0, "Know_Assassin", 1, "DARDEN.DLG", "向亞登問起瑟羅家的訪客", "Ask Arden about the Thurlows' visitor",
                    "在博德瑪家向亞登追問那名古怪住客，再前往營地聽威福丹的說法。", "Ask Arden at Baldemar's house about the peculiar guest, then hear Wylfdene's account at the camp."),
                S(1, "Know_Assassin", 2, "DWYLF.DLG", "威福丹提起十鎮派來的上一位使者", "Wylfdene describes the previous delegate",
                    "向威福丹追問刺客的事。離開營地後，向博德瑪提起十鎮密謀。", "Ask Wylfdene about the assassin. After leaving the camp, confront Baldemar about the Ten Towns plot."),
                S(2, "Know_Assassin", 3, "DBALDEMR.DLG", "博德瑪對刺殺計畫作出解釋", "Baldemar accounts for the assassination plot",
                    "聽完博德瑪自辯。主線對質結束後若回到瑟羅家，可查看波維士是否出現。", "Hear Baldemar's defense. If you return to the Thurlows' home after the main confrontation, see whether Purvis is there."),
                S(3, "Spoke_To_Purvis", 1, "DPURVIS.DLG", "查問波維士與刺客的關係", "Question Purvis about his connection to the assassin",
                    "若在瑟羅家遇到波維士，問他瑟羅一家及所謂的契約。這個紀錄也可來自較早的普通對話。", "If you find Purvis at the Thurlows' home, ask what happened to the family and what he means by his contract. Earlier ordinary conversation can also set this record."));

            Rule("Know_Doogal_Story", T("迪格目擊湖邊襲擊", "Doogal witnessed the lakeside attack"),
                T("迪格見到多蘭在湖邊被狼殺死，普通匕首對那頭獸無效。", "Doogal saw Dolan killed by a wolf by the lake and found his ordinary dagger ineffective against it."),
                "DDOOGAL.DLG、DEMMRCH.DLG",
                C(1, "迪格說出多蘭遇害的經過", "Doogal recounted Dolan's death"),
                C(2, "把迪格的證詞轉告埃瑪奇", "Passed Doogal's account on to Emmerich"));
            Rule("WEREWOLF_ENCOUNTER", T("獨林鎮的夜間狼人遭遇", "Lonelywood werewolf encounter"),
                T("夜間在獨林鎮遇到狼人後，可把所見告訴埃瑪奇以對照鎮上命案。", "After encountering a werewolf in Lonelywood at night, tell Emmerich what you saw to compare it with the killings."),
                "LWWAREW.BCS、DEMMRCH.DLG",
                C(1, "夜間遭遇腳本已觸發", "The nighttime encounter script fired"),
                C(2, "向埃瑪奇提起夜間遇到的狼人", "Told Emmerich about the werewolf encounter"));
            Rule("EMMERICH_QUEST", T("埃瑪奇·鷹鳴的狼人詛咒", "Emmerich Hawk's werewolf curse"),
                T("從獨林鎮的命案與埃瑪奇的夢魘追查到變身詛咒，並可用基藍的護符抑制變身。", "The killings and Emmerich's nightmares lead to his curse. Kieran's amulet can prevent him from transforming."),
                "DEMMRCH.DLG",
                C(1, "與埃瑪奇追查狼襲線索", "Investigated the wolf attacks with Emmerich"),
                C(2, "讓埃瑪奇明白自己的變身", "Made Emmerich aware of his transformations"),
                C(3, "埃瑪奇收下抑制變身的護符", "Emmerich accepted the amulet"));
            Rule("Kieran_Cure", T("向基藍查詢抑制變身的方法", "Asking Kieran how to prevent transformation"),
                T("認出遭詛咒的人後，可請哨音絞架旅店主人基藍提供協助。", "Once you identify the cursed man, ask Kieran at the Whistling Gallows for help."),
                "DKIERAN2.DLG",
                C(1, "已向基藍詢問狼人詛咒", "Asked Kieran about the werewolf curse"));
            Flow(QuestBook.Expansion, T("獨林鎮命案與埃瑪奇的夢魘", "The Lonelywood killings and Emmerich's nightmares"),
                T("由人證與夜間遭遇追查狼人，再尋求能抑制變身的護符。", "Follow the witness account and nighttime encounter to the werewolf, then seek an amulet that can stop the transformations."),
                S(0, "Know_Doogal_Story", 1, "DDOOGAL.DLG", "向迪格打聽多蘭遇害", "Ask Doogal about Dolan's death",
                    "在鎮上找到迪格，請他說明湖邊的襲擊與匕首失效的經過。", "Find Doogal in town and ask about the lakeside attack and why his dagger failed."),
                S(1, "Know_Doogal_Story", 2, "DEMMRCH.DLG", "把目擊證詞交給埃瑪奇", "Give Emmerich the witness account",
                    "選擇提到迪格試著救弟兄的回覆，追問這與其他命案是否有關。", "Mention Doogal's attempt to save his brother and ask whether it connects to the other killings."),
                S(2, "EMMERICH_QUEST", 1, "DEMMRCH.DLG", "追查埃瑪奇遇襲的來龍去脈", "Investigate the attack on Emmerich",
                    "請埃瑪奇說出他被狼咬的經歷，入夜後留意獨林鎮街上的動靜。", "Ask Emmerich about the wolf that bit him and watch the streets of Lonelywood after dark."),
                S(3, "WEREWOLF_ENCOUNTER", 1, "LWWAREW.BCS", "在夜間遇見獨林鎮的狼人", "Encounter Lonelywood's werewolf at night",
                    "擊退夜間現身的野獸後，再回去找埃瑪奇談這次遭遇。", "After driving off the beast in the night, return to Emmerich and describe the encounter."),
                S(4, "WEREWOLF_ENCOUNTER", 2, "DEMMRCH.DLG", "向埃瑪奇核對狼人的行蹤", "Compare the werewolf sighting with Emmerich",
                    "繼續追問他受傷後反覆出現的夢魘與記憶。", "Ask further about the recurring nightmares and memories he has had since the attack."),
                S(5, "EMMERICH_QUEST", 2, "DEMMRCH.DLG", "埃瑪奇察覺自己的狼人詛咒", "Emmerich realizes he is cursed",
                    "到哨音絞架旅店找基藍，詢問能否抑制埃瑪奇變身。", "Go to the Whistling Gallows and ask whether Kieran can prevent Emmerich's transformations."),
                S(6, "Kieran_Cure", 1, "DKIERAN2.DLG", "向旅店主人詢問狼人護符", "Ask the innkeeper about a werewolf amulet",
                    "確認基藍交給隊伍護符，再帶回埃瑪奇面前選擇交付。", "Check that Kieran gave the party an amulet, then return to Emmerich and choose to hand it over."),
                S(7, "EMMERICH_QUEST", 3, "DEMMRCH.DLG", "交付抑制狼人變身的護符", "Hand over the transformation-preventing amulet",
                    "可再找埃瑪奇確認他已談及護符，或查看他的商店。", "Speak with Emmerich again to hear him acknowledge the amulet or browse his wares."));

            Rule("AMBERE_FAMILY", T("安貝里與杜恩一家", "Ambere and the Dunn family"),
                T("安貝里在旅店考慮離開獨林鎮，隊伍可以勸她自行離開或回到家人身邊。", "Ambere considers leaving Lonelywood. At the inn the party can urge her to leave of her own accord or return to her family."),
                "DAMBERE.DLG",
                C(1, "勸安貝里自行離開", "Urged Ambere to leave on her own"),
                C(2, "勸安貝里回到家人身邊", "Urged Ambere to return to her family"));
            Rule("HAILEE_HOME", T("海莉是否願意回家", "Convincing Hailee to go home"),
                T("海莉因母親常待在旅店而拒絕回家。此處收錄家庭和解後可用的回覆。", "Hailee refuses to go home while her mother spends her time at the inn. This entry covers the reply available after a family reconciliation."),
                "DHAILEE.DLG",
                C(4, "告訴海莉母親已返家等她", "Told Hailee that her mother is waiting at home"));
            Rule("Quinn_Tybald", T("金色會所與泰柏的生計", "The Golden Lodge and Tybald's livelihood"),
                T("可為在鎮上靠製桶維生的泰柏向商業女神的祭司昆恩詢問商機。", "The party can ask Quinn, priest of the merchant goddess, about work for Tybald the cooper."),
                "DQUINN.DLG、DTYBALD.DLG",
                C(1, "向昆恩介紹泰柏的製桶生意", "Brought Tybald's cooperage to Quinn's attention"),
                C(2, "把塔爾歌斯商機轉告泰柏", "Passed the Targos business lead to Tybald"));
            Flow(QuestBook.Expansion, T("杜恩一家與製桶生計", "The Dunn family and the cooperage"),
                T("家庭和解及製桶商機各有自己的對話紀錄，可分開處理。", "Family reconciliation and finding work for the cooper use separate dialogue records and can be pursued separately."),
                S(0, "AMBERE_FAMILY", 1, "DAMBERE.DLG", "勸安貝里自己決定離開", "Encourage Ambere to leave by her own choice",
                    "在旅店和安貝里談她想離開的原因。選擇勸她自行離開會走這條對話。", "Discuss Ambere's reasons at the inn. Choose the reply encouraging her to leave on her own to take this branch."),
                S(0, "AMBERE_FAMILY", 2, "DAMBERE.DLG", "勸安貝里回家團聚", "Encourage Ambere to reunite with her family",
                    "用對話勸安貝里回去見家人，再到鎮上找海莉。", "Urge Ambere to return to her family, then find Hailee in town."),
                S(2, "HAILEE_HOME", 4, "DHAILEE.DLG", "告訴海莉安貝里回家了", "Tell Hailee that Ambere has gone home",
                    "能選擇母親正在家等她的回覆時就選該句，再到杜恩家確認團聚對話。", "If the reply about her mother waiting at home is available, select it and visit the Dunn home to check the family's dialogue."),
                S(0, "Quinn_Tybald", 1, "DQUINN.DLG", "請昆恩為泰柏留意訂單", "Ask Quinn to look for work for Tybald",
                    "先與泰柏了解他製桶的生意，再到金色會所找昆恩談泰柏需要的商機。", "Learn about the cooperage from Tybald, then speak to Quinn at the Golden Lodge about finding him work."),
                S(4, "Quinn_Tybald", 2, "DTYBALD.DLG", "向泰柏轉達塔爾歌斯的商機", "Tell Tybald about the opportunity in Targos",
                    "回泰柏的作坊提起昆恩提供的塔爾歌斯消息，聽完泰柏的回覆。", "Return to Tybald's workshop, relay Quinn's news about Targos and hear Tybald's reply."));

            Rule("KNOW_MIRROR_DOOR", T("哨音絞架旅店的鏡門", "The Whistling Gallows mirror door"),
                T("海莉看見旅店主人穿過臥室的鏡子。與基藍本人對質能查明他的藏身理由。", "Hailee saw the innkeeper pass through the bedroom mirror. Asking Kieran directly can reveal why he is in hiding."),
                "DHAILEE.DLG、DEMMRCH.DLG、DKIERAN2.DLG",
                C(1, "已取得旅店鏡門的線索", "Learned about the inn's mirror door"),
                C(2, "基藍透露來歷並請求保密", "Kieran revealed his past and asked for secrecy"));
            Rule("KIERAN_PROTECTED", T("向高塔巫師隱瞞基藍身分", "Keeping Kieran's identity from the Hosttower wizards"),
                T("瓦格蘭在鎮上尋找阿拉坎德，隊伍可選擇保護基藍的化名。", "Vaarglan seeks Alacander in town. The party can protect Kieran's assumed identity."),
                "DVAARGLN.DLG、DKIERAN2.DLG",
                C(1, "向瓦格蘭否認鎮上有巫師", "Denied to Vaarglan that there were mages in town"),
                C(2, "基藍為隊伍的保護道謝", "Kieran thanked the party for protecting him"));
            Rule("KIERAN_BETRAYED", T("向高塔巫師透露基藍身分", "Revealing Kieran's identity to the Hosttower wizards"),
                T("也可以把基藍交代給追蹤他的瓦格蘭，並在衝突後面對基藍。", "The party can give Kieran away to Vaarglan and face him after the confrontation."),
                "DVAARGLN.DLG、DKIERAN2.DLG",
                C(1, "向瓦格蘭指出基藍可能是阿拉坎德", "Suggested Kieran might be Alacander"),
                C(2, "在衝突後與被出賣的基藍交談", "Spoke to Kieran after giving him away"));
            Flow(QuestBook.Expansion, T("基藍·奈伊與失蹤的阿拉坎德", "Kieran Nye and the missing Alacander"),
                T("從旅店鏡門查出基藍的秘密，再決定要如何回答來找人的巫師。", "Discover Kieran's secret through the inn's mirror door, then decide how to answer the wizards looking for him."),
                S(0, "KNOW_MIRROR_DOOR", 1, "DHAILEE.DLG", "向海莉打聽旅店鏡門", "Ask Hailee about the inn's mirror door",
                    "聽海莉講完她看到的魔法鏡子，再到哨音絞架旅店找基藍當面詢問。", "Hear Hailee's story about the magic mirror, then ask Kieran about it in the Whistling Gallows."),
                S(1, "KNOW_MIRROR_DOOR", 2, "DKIERAN2.DLG", "基藍承認自己在躲避追蹤", "Kieran admits that he is in hiding",
                    "聽他說明藏身的原因。瓦格蘭來問阿拉坎德的下落時，決定是否透露身分。", "Hear why he is hiding. When Vaarglan asks for Alacander, decide whether to reveal his identity."),
                S(2, "KIERAN_PROTECTED", 1, "DVAARGLN.DLG", "為基藍保守化名", "Keep Kieran's assumed identity secret",
                    "選擇否認鎮上有他在找的巫師。處理屋外的交涉後再回旅店。", "Tell Vaarglan that the mage he seeks is absent. After resolving the confrontation outside, return to the inn."),
                S(3, "KIERAN_PROTECTED", 2, "DKIERAN2.DLG", "聽取基藍對守密的致謝", "Hear Kieran's thanks for keeping his secret",
                    "回旅店找基藍交談；若出現特別商品選項，可順道查看。", "Speak with Kieran at the inn and browse his special wares if that option is available."),
                S(2, "KIERAN_BETRAYED", 1, "DVAARGLN.DLG", "告知瓦格蘭他要找的可能是基藍", "Tell Vaarglan that Kieran may be his quarry",
                    "選擇把追蹤者指向旅店，等交涉演出結束再查基藍的處境。", "Direct the pursuers to the inn and let the confrontation play out before checking on Kieran."),
                S(5, "KIERAN_BETRAYED", 2, "DKIERAN2.DLG", "回應基藍遭出賣後的質問", "Answer Kieran after revealing his identity",
                    "若基藍仍可交談，向他解釋把行蹤告訴瓦格蘭的理由。", "If Kieran can still be spoken to, explain why you gave Vaarglan his whereabouts."));
        }

        static void AddWinterCaverns()
        {
            Rule("MURDAUGH_QUEST", T("莫道夫尋找冰川玫瑰", "Murdaugh's search for a Glacier Rose"),
                T("獨林鎮旅店的莫道夫想帶冰川玫瑰回奧克尼，迎娶心愛的公主。", "Murdaugh at the Lonelywood inn seeks a Glacier Rose so he can return to Auckney and marry his beloved princess."),
                "DMURDAUG.DLG",
                C(2, "聽莫道夫講述冰川玫瑰的故事", "Listened to Murdaugh's story about the Glacier Rose"),
                C(3, "莫道夫收下冰川玫瑰", "Murdaugh received the Glacier Rose"));
            Rule("TIERNON_MAKES_ROSE", T("提爾農雕出冰川玫瑰", "Tiernon carves a Glacier Rose"),
                T("聽過莫道夫的故事後，能找暗霜之地的鐵匠提爾農詢問用冰雕成玫瑰。", "After hearing Murdaugh's story, ask Tiernon in Gloomfrost whether he can carve a rose from ice."),
                "DTIERNON.DLG、SCTIEROS.BCS",
                C(1, "已談及提爾農雕出的冰川玫瑰", "Spoke with Tiernon about the rose he carved"));
            Flow(QuestBook.Expansion, T("獻給奧克尼公主的冰川玫瑰", "A Glacier Rose for the princess of Auckney"),
                T("聽旅人講述誓約，請矮人鐵匠雕花，再把花帶回獨林鎮。", "Hear the traveler's oath, ask the dwarf smith to carve the rose and bring it back to Lonelywood."),
                S(0, "MURDAUGH_QUEST", 2, "DMURDAUG.DLG", "聽莫道夫交代他的願望", "Hear what Murdaugh hopes to do",
                    "在獨林鎮旅店請莫道夫說完故事，到暗霜之地找到提爾農。", "Let Murdaugh finish his story at the Lonelywood inn, then find Tiernon in Gloomfrost."),
                S(1, "TIERNON_MAKES_ROSE", 1, "DTIERNON.DLG", "請提爾農用冰雕一朵玫瑰", "Ask Tiernon to carve a rose from ice",
                    "見識他的冰雕手藝後詢問玫瑰，確認隊伍拿到冰川玫瑰再回獨林鎮。", "After seeing what he can make from ice, ask for a rose and check that the party has it before returning to Lonelywood."),
                S(2, "MURDAUGH_QUEST", 3, "DMURDAUG.DLG", "把冰川玫瑰交給莫道夫", "Deliver the Glacier Rose to Murdaugh",
                    "回旅店交付玫瑰並聽莫道夫道謝。再次交談可聽到他準備回奧克尼。", "Deliver the rose at the inn and hear Murdaugh's thanks. Speak again to hear his plans to return to Auckney."));

            Rule("Made_Tiernon_Weapon", T("提爾農鍛造暗霜武器", "Tiernon forges a Gloomfrost weapon"),
                T("提爾農以洞穴黑冰打造一件武器，隊伍對黑冰的想像決定委託的樣式。", "Tiernon forges a weapon from the cavern's black ice. The party's vision of the ice determines which weapon it commissions."),
                "DTIERNON.DLG",
                C(1, "選出想讓黑冰成為的武器", "Chose a form for the black ice"),
                C(2, "完成提爾農的暗霜武器委託", "Concluded the Gloomfrost weapon commission"));
            Flow(QuestBook.Expansion, T("暗霜之地的黑冰鍛造", "Forging black ice in Gloomfrost"),
                T("在暗霜之地與提爾農談洞穴中的黑冰，以及它能成為什麼樣的武器。", "Speak to Tiernon in Gloomfrost about the cavern's black ice and what kind of weapon it could become."),
                S(0, "Made_Tiernon_Weapon", 1, "DTIERNON.DLG", "描述黑冰在心中呈現的形狀", "Describe the weapon you envision in the ice",
                    "與提爾農談黑冰並選擇想要的武器樣式。選定後依他的話準備工具。", "Discuss the black ice with Tiernon and choose the desired weapon form. Follow his instructions about the tools after choosing."),
                S(1, "Made_Tiernon_Weapon", 2, "DTIERNON.DLG", "接過以黑冰鍛造的武器", "Collect the weapon forged from black ice",
                    "聽完鐵匠的交付對話，再核對背包中武器的名稱和類型。", "Finish the delivery dialogue and check your inventory for the weapon's name and type."));

            Rule("cdyoung", T("解除青年的憤怒之斧的怨靈", "Laying the spirits of Young Rage to rest"),
                T("提爾農認出戰斧困住的怨靈，隊伍可求助埋骨島死靈法師伊迪恩，或讓隊伍中的死靈法師參與。", "Tiernon recognizes the trapped spirits in the axe. Seek help from Edion on Burial Isle or enlist a necromancer in the party."),
                "DTIERNON.DLG、DEDION.DLG",
                C(1, "向提爾農詢問青年的憤怒之斧", "Asked Tiernon about Young Rage"),
                C(4, "取得給伊迪恩的儀式說明", "Obtained the ritual instructions for Edion"),
                C(5, "向伊迪恩出示提爾農的說明", "Presented Tiernon's instructions to Edion"),
                C(6, "提出讓隊伍中的死靈法師協助", "Offered the assistance of a party necromancer"),
                C(8, "死靈儀式處理戰斧中的怨靈", "The necromantic rite addressed the spirits in the axe"));
            Flow(QuestBook.Expansion, T("青年的憤怒之斧｜替戰斧安息亡靈", "Young Rage | Laying the axe's spirits to rest"),
                T("同一把戰斧有伊迪恩與隊伍死靈法師兩種可見分支。", "The axe has separate routes through Edion and a party necromancer."),
                S(0, "cdyoung", 1, "DTIERNON.DLG", "把青年的憤怒之斧帶給提爾農辨認", "Bring Young Rage to Tiernon",
                    "取得青年的憤怒之斧後，到暗霜之地找提爾農辨認並詢問解法。", "Once you have the Young Rage axe, ask Tiernon in Gloomfrost to identify it and explain what can be done."),
                S(1, "cdyoung", 4, "DTIERNON.DLG", "請提爾農寫下給伊迪恩的辦法", "Have Tiernon write instructions for Edion",
                    "指出伊迪恩懂死靈法術，收下提爾農給的說明，搭小奈德的船回埋骨島。", "Mention Edion's necromancy, collect Tiernon's instructions and take Young Ned's ferry back to Burial Isle."),
                S(2, "cdyoung", 5, "DEDION.DLG", "在埋骨島請伊迪恩讀儀式說明", "Have Edion read the instructions on Burial Isle",
                    "出示戰斧與說明。伊迪恩開價三百金幣，願意委託時選擇支付。", "Show him the axe and the instructions. Edion asks for 300 gold. Choose to pay if you want his services."),
                S(3, "cdyoung", 8, "DEDION.DLG", "委請伊迪恩平息斧中怨靈", "Commission Edion to lay the spirits to rest",
                    "支付費用並讓儀式結束，再核對背包中的戰斧。", "Pay the fee, let the ritual finish and check the axe in your inventory."),
                S(1, "cdyoung", 6, "DTIERNON.DLG", "提議讓隊伍死靈法師參與", "Offer the help of a party necromancer",
                    "若隊伍組成允許這項回覆，向提爾農提出由你們的死靈法師協助。", "If party composition makes the reply available, offer to have your necromancer assist Tiernon."),
                S(5, "cdyoung", 8, "DTIERNON.DLG", "與提爾農完成隊伍施法分支", "Complete the party caster route with Tiernon",
                    "按對話進行儀式，聽提爾農對斧中亡靈的結語，再核對戰斧。", "Follow the ritual dialogue, hear what Tiernon says about the spirits and check the axe afterward."));

            Rule("Know_Vexing", T("埋骨島的煩惱思想", "Vexing Thoughts on Burial Isle"),
                T("古墓中會說話的盔甲自稱煩惱思想，是一隻迷誘魔。", "A talking suit of armor in the barrows identifies itself as Vexing Thoughts, a glabrezu."),
                "DVEXING.DLG",
                C(1, "和自稱煩惱思想的迷誘魔談話", "Spoke with the glabrezu calling itself Vexing Thoughts"));
            Rule("Vexed_Quest", T("煩惱思想提出交易", "Vexing Thoughts offers a bargain"),
                T("盔甲中的迷誘魔以幫忙戰勝未來的強敵為由提出條件。", "The glabrezu in the armor proposes terms in exchange for help against a future foe."),
                "DVEXING.DLG",
                C(1, "追問迷誘魔提出的交易條件", "Asked what the glabrezu's bargain requires"));
            Rule("Know_Truename", T("查里曼敦的真名", "Chalimandren's true name"),
                T("異界接觸對話能查到煩惱思想的真名，回到盔甲前可用這個名字對質。", "A planar contact can reveal Vexing Thoughts' true name, which can be used to confront it again at the armor."),
                "DPLANAR.DLG、DVEXING.DLG",
                C(1, "透過異界接觸詢問迷誘魔的真名", "Asked a planar contact for the glabrezu's true name"));
            Flow(QuestBook.Expansion, T("煩惱思想｜古墓盔甲的交易與真名", "Vexing Thoughts | The armor's bargain and true name"),
                T("遇見寄居盔甲的迷誘魔後，可查問交易或透過異界接觸追查真名。", "After meeting the glabrezu in the armor, inquire about its bargain or seek its true name through planar contact."),
                S(0, "Know_Vexing", 1, "DVEXING.DLG", "和埋骨島古墓內的盔甲談話", "Speak to the armor in a Burial Isle barrow",
                    "找到會說話的盔甲後詢問寄居者的身分，再決定是否繼續談交易。", "Find the talking armor and ask who inhabits it, then decide whether to discuss its bargain."),
                S(1, "Vexed_Quest", 1, "DVEXING.DLG", "問清迷誘魔開出的條件", "Ask what the glabrezu demands",
                    "若選擇繼續談交易，先讀清楚條件，並保留用異界接觸追查真名的選擇。", "If you discuss the bargain, read its terms before acting. You can also seek its true name through planar contact."),
                S(1, "Know_Truename", 1, "DPLANAR.DLG", "向異界接觸對象詢問真名", "Ask a planar contact for the true name",
                    "若能啟動異界接觸對話，選擇詢問煩惱思想的真名。得到查里曼敦的名字後，回去找盔甲並檢查真名回覆是否出現。", "If planar contact is available, ask for Vexing Thoughts' true name. After learning Chalimandren, return to the armor and look for the true-name reply."));
        }

        static void AddWinterWell()
        {
            Rule("HAILEE_JOKE", T("海莉的井邊惡作劇", "Hailee's prank at the well"),
                T("海莉聲稱有弟弟掉進井裡。邪惡陣營的說話者可當場揭穿她。任何陣營都可向父母其中一人查證，再回來揭穿惡作劇。", "Hailee claims her brother fell down a well. An evil speaker can expose the prank on the spot. A speaker of any alignment can check with either parent and then return to Hailee."),
                "DHAILEE.DLG、DTYBALD.DLG、DAMBERE.DLG",
                C(1, "聽見海莉求救", "Heard Hailee's plea for help"),
                C(2, "向泰柏核實海莉的說法", "Checked Hailee's story with Tybald"),
                C(3, "向安貝里核實海莉的說法", "Checked Hailee's story with Ambere"),
                C(4, "海莉的惡作劇已被揭穿", "Hailee's prank was exposed"));

            Flow(QuestBook.Expansion, T("井裡有人嗎？", "Is anyone in the well?"),
                T("在獨林鎮的井邊聽海莉求救。邪惡陣營的角色可以當場揭穿她。也可去作坊找泰柏或去旅店找安貝里，請其中一人查證。", "Hear Hailee's plea by the Lonelywood well. An evil speaker can expose the prank on the spot. You can also check with Tybald at his workshop or Ambere at the inn."),
                S(0, "HAILEE_JOKE", 1, "DHAILEE.DLG", "聽海莉說起落井的弟弟", "Hear Hailee's story about her brother",
                    "在井邊詢問海莉發生了什麼事。任何陣營都可追問井裡為何沒聲音。由邪惡陣營的角色開口才可當場揭穿她，也可以先說要找繩子，再去向父母其中一人查證。", "Ask Hailee what happened at the well. Any speaker can question why there are no cries. An evil speaker can expose the prank there. You can also offer to find rope, then check her story with either parent."),
                S(1, "HAILEE_JOKE", 2, "DTYBALD.DLG", "請泰柏查證", "Verify the story with Tybald",
                    "到作坊找泰柏，說他的兒子掉進井裡，並追問海莉是否說謊。得到答覆後回井邊轉述。", "Tell Tybald at his workshop that his son fell into the well and ask if Hailee was lying. Take his answer back to her."),
                S(1, "HAILEE_JOKE", 3, "DAMBERE.DLG", "請安貝里查證", "Verify the story with Ambere",
                    "到哨音絞架旅店告訴安貝里有個孩子困在井裡。她說自己沒有兒子。回去告訴海莉你問過她母親。", "Tell Ambere at the Whistling Gallows Inn that a child is trapped in the well. She has no son. Return to Hailee and tell her you spoke to her mother."),
                S(1, "HAILEE_JOKE", 4, "DHAILEE.DLG", "當場識破惡作劇", "Expose the prank on the spot",
                    "初次對話中，邪惡陣營的說話者有兩種方式當場識破惡作劇。可以先說攀爬是蜘蛛的事，再指出她裝哭，或提議放她下井，追問井裡為何沒有呼救聲，再回覆她很會編故事。其他說話者可向父母其中一人查證後再回來。", "An evil speaker can expose the prank on the spot in two ways. Say climbing is for spiders and then accuse her of pretending to cry, or offer to lower her into the well, ask why there are no cries, and tell her she's good at making up stories. Other speakers can check with either parent and return."),
                S(2, "HAILEE_JOKE", 4, "DHAILEE.DLG", "拿泰柏的答覆揭穿惡作劇", "Expose the prank with Tybald's answer",
                    "回井邊告訴海莉，泰柏說她沒有弟弟，也要她早點回家。", "Return to the well and tell Hailee that Tybald says she has no brother and wants her home."),
                S(3, "HAILEE_JOKE", 4, "DHAILEE.DLG", "拿安貝里的答覆揭穿惡作劇", "Expose the prank with Ambere's answer",
                    "回井邊告訴海莉，安貝里說她沒有弟弟，也要她回家找父親。", "Return to the well and tell Hailee that Ambere says she has no brother and wants her to go home to her father."));
        }

        static void AddWinterRepairs()
        {
            Rule("TIERNON_MAKES_SHIELD", T("提爾農修復凹陷的盾牌", "Tiernon restores the dented shield"),
                T("向暗霜之地的提爾農出示凹陷的盾牌（DNTSHD1），可喚醒原本沉寂的附魔。演出換件和事後確認各有紀錄。", "Show Tiernon in Gloomfrost the dented shield (DNTSHD1) to revive its enchantment. The cutscene exchange and the follow-up reply use separate stages."),
                "SCTIESHL.BCS、DTIERNON.DLG",
                C(2, "修盾演出已交換裝備", "The shield cutscene exchanged the item"),
                C(1, "已回覆提爾農的修盾結果", "Acknowledged Tiernon's shield repair"));
            Rule("TIERNON_MAKES_SWORD", T("提爾農修復艾霍能之劍", "Tiernon restores the Blade of Aihonen"),
                T("提爾農會認出已修復的艾霍能之劍（JHOSWD2），並能調整這把舊劍。演出換件和事後確認各有紀錄。", "Tiernon recognizes the Restored Blade of Aihonen (JHOSWD2) and can retune it. The cutscene exchange and the follow-up reply use separate stages."),
                "SCTIESWD.BCS、DTIERNON.DLG",
                C(2, "修劍演出已交換裝備", "The sword cutscene exchanged the item"),
                C(1, "已回覆提爾農的修劍結果", "Acknowledged Tiernon's sword repair"));

            Flow(QuestBook.Expansion, T("提爾農的兩件舊裝備", "Tiernon's two old pieces of equipment"),
                T("把手上的舊盾或舊劍拿給暗霜之地的提爾農。他會各自處理，帶了兩件也可以連續修復。", "Bring the old shield or blade to Tiernon in Gloomfrost. He handles each item separately and can repair both in succession if you bring both."),
                S(0, "TIERNON_MAKES_SHIELD", 2, "SCTIESHL.BCS", "請提爾農喚醒盾牌的附魔", "Have Tiernon revive the shield's enchantment",
                    "帶凹陷的盾牌（DNTSHD1）問提爾農是否認得。答應讓他動手，等修理演出換成 DNTSHD2。", "Ask Tiernon whether he recognizes the dented shield (DNTSHD1). Agree to the repair and let the cutscene exchange it for DNTSHD2."),
                S(1, "TIERNON_MAKES_SHIELD", 1, "DTIERNON.DLG", "確認修好的盾牌", "Acknowledge the restored shield",
                    "聽提爾農說完並回覆，查看背包的提爾農分裂盾牌 +2。若同時帶著艾霍能之劍，他會接著問起舊劍。", "Reply to Tiernon and look for his Sundered Shield +2 in your inventory. If you have also brought the Blade of Aihonen, he will ask about it next."),
                S(0, "TIERNON_MAKES_SWORD", 2, "SCTIESWD.BCS", "把艾霍能之劍交給提爾農調整", "Let Tiernon retune the Blade of Aihonen",
                    "帶已修復的艾霍能之劍（JHOSWD2）找提爾農。當他問劍從哪裡來時，提到東避風港的漁夫，再答應交劍讓他修理。", "Bring the Restored Blade of Aihonen (JHOSWD2) to Tiernon. When he asks where it came from, mention the fisherman in Easthaven and hand it over for repair."),
                S(3, "TIERNON_MAKES_SWORD", 1, "DTIERNON.DLG", "確認艾霍能的歌唱之劍", "Acknowledge the Singing Blade of Aihonen",
                    "等修劍演出結束，回覆提爾農並查看背包的艾霍能歌唱之劍（JHOSWD3）。", "Let the sword repair finish, then reply to Tiernon and check your inventory for the Singing Blade of Aihonen (JHOSWD3)."));
        }

        static void AddWinterPeople()
        {
            Person("HJOLLDER", "約勒戴爾", "Hjollder",
                "雷斯里克之子，熊族長老兼薩滿。他依預兆到庫達哈求援，因在亨格洛反對威福丹而遭放逐到埋骨島。查出冰鏡線索後，他再協助隊伍重返營地，並安排追擊依卡莎拉契的船。",
                "Son of Hrethric, elder and shaman of the Bear Tribe. His visions lead him to seek help in Kuldahar. Banished to Burial Isle after opposing Wylfdene at Hengorot, he helps the party return with the ice mirror and later arranges the voyage after Icasaracht.",
                "HJOLLDER_QUEST HJOLLDER_BANISHED", "DHJOLLDE.DLG");
            Person("WYLFDENE", "威福丹", "Wylfdene",
                "自埋骨島古墓復起的蠻族領袖，在亨格洛的蜜酒之廳號召部落對十鎮出兵。他的追隨者稱他受到英雄傑洛德的靈魂引導。暗霜先知的冰鏡可當眾查驗他的真實身分。",
                "A barbarian leader risen from his grave on Burial Isle. He rallies the tribes against Ten Towns at Hengorot's mead hall. His followers claim that the hero Jerrod guides him. The Seer's ice mirror exposes the spirit publicly.",
                "HJOLLDER_QUEST HJOLLDER_BANISHED Know_Assassin Looked_Mirror", "DWYLF.DLG");
            Person("ANGAAR", "因加", "Angaar",
                "駐守亨格洛蠻族營地入口，負責把關前來晉見威福丹的外來者。約勒戴爾指示隊伍在第二次入營時向他出示從墓中取回的部落勳章。",
                "Gatekeeper at the Hengorot barbarian camp who screens outsiders seeking Wylfdene. For the second audience, Hjollder tells the party to show Angaar the tribal insignia recovered from the tomb.",
                "HJOLLDER_QUEST Know_Assassin", "DANGAAR.DLG");
            Person("NED", "小奈德", "Young Ned",
                "獨林鎮的船夫，在碼頭用索姆·法羅的船來回埋骨島。遭放逐的約勒戴爾及死靈法師伊迪恩都在島上，兩條委託都可能用到這班船。",
                "Lonelywood ferryman who uses Thom Farold's boat to cross to Burial Isle and back. The island is home to both the exiled Hjollder and the necromancer Edion, so either quest may require passage.",
                "In_9300 HJOLLDER_QUEST cdyoung", "DYOUNGNE.DLG");
            Person("SHAMGHO", "斯卡達", "Skaldar",
                "狼族薩滿的亡魂，生前死於和麋鹿部落的戰鬥，因此葬在埋骨島。他察覺有異靈附身於復起的酋長，也知道長住島上的伊迪恩。",
                "The ghost of a Wolf Tribe shaman interred on Burial Isle after dying in battle with the Elk Tribe. He senses the foreign spirit in the risen chief and knows Edion, the island's resident wizard.",
                "Know_Soul HJOLLDER_QUEST", "DSKALD.DLG");
            Person("WVIRGIN", "梅伯丁加", "Mebdinga",
                "守在威福丹古墓中的哭泣亡靈，自稱服侍威福丹。她能向闖入古墓的隊伍說明主人復起，以及亡靈為何回到埋骨島。",
                "A wailing spirit in Wylfdene's barrow who identifies him as her lord. She can tell the intruders about his awakening and why the spirits returned to Burial Isle.",
                "Know_Soul HJOLLDER_QUEST", "DMEBD.DLG");
            Person("EDION", "伊迪恩·卡拉多克", "Edion Caradoc",
                "住在埋骨島的死靈法師，年輕時曾與南方王國的騎士和君王並肩冒險。提爾農可寫下儀式說明，讓隊伍拿給伊迪恩處理青年的憤怒之斧中的怨靈。",
                "The necromancer living on Burial Isle once adventured with knights and kings from a southern kingdom. Tiernon can send the party to him with instructions for laying the spirits of Young Rage to rest.",
                "In_9300 cdyoung", "DEDION.DLG");
            Person("SEER", "暗霜先知", "Gloomfrost Seer",
                "曾在麋鹿部落中通靈，後隱居於暗霜之地。提爾農找到她後失明。她能向抵達藏身處的隊伍說明如何用冰鏡照出威福丹體內的靈魂。",
                "A former spirit medium of the Elk Tribe who withdrew to Gloomfrost. Tiernon lost his sight after finding her. She explains to those who reach her refuge how the ice mirror can expose the spirit possessing Wylfdene.",
                "FOUND_SEER Looked_Mirror HJOLLDER_QUEST", "DSEER.DLG");
            Person("TIERNON", "提爾農", "Tiernon",
                "隱居於暗霜之地洞穴的失明矮人鐵匠。他製作打開先知洞門的冰鏡，也能雕出莫道夫要的玫瑰、打造黑冰武器和協助解除戰斧的怨靈。",
                "A blind dwarf smith living in the Gloomfrost caverns. He makes the ice mirror that opens the Seer's door, can carve Murdaugh's rose and forge a black ice weapon, and can help with the haunted axe.",
                "Tiernon_Cut_Scene TIERNON_MAKES_ROSE Made_Tiernon_Weapon cdyoung TIERNON_MAKES_SHIELD TIERNON_MAKES_SWORD", "DTIERNON.DLG");
            Person("ICASA", "依卡莎拉契", "Icasaracht",
                "挑動蠻族進攻十鎮的古老白龍。她藏在威福丹體內的身分暴露後，隊伍循線追到太古巨龍島。她的龍身倒下後，靈魂寶石仍會繼續戰鬥。",
                "An ancient white dragon who stirs the barbarians against Ten Towns. Once exposed inside Wylfdene, she is pursued to the Isle of the Great Wyrm. Her soul gem continues to fight after the dragon falls.",
                "HJOLLDER_QUEST GEM_ACTIVE HOW_COMPLETED", "AR9604.BCS");
            Person("GEM", "依卡莎拉契的靈魂寶石", "Icasaracht's Soul Gem",
                "太古巨龍島終局中盛載古龍靈魂的容器。龍身倒下會啟動寶石階段。寶石毀壞另有腳本記錄，供核對寒冬之心是否完結。",
                "The vessel holding the dragon's soul in the Isle of the Great Wyrm finale. The fall of the dragon triggers the gem phase. Its destruction has a separate script that records completion of Heart of Winter.",
                "GEM_ACTIVE HOW_COMPLETED", "ILGEMDED.BCS");
            Person("BALDEMAR", "博德瑪·瑟羅", "Baldemar Thurlow",
                "獨林鎮民選的十鎮議會代表。威福丹聲稱先前的十鎮使者是刺客後，隊伍能找博德瑪追問議會的決定和他本人參與的程度。",
                "Lonelywood's elected representative to the Ten Towns council. After Wylfdene claims the previous delegate was an assassin, the party can ask Baldemar about the council's decision and his own involvement.",
                "Know_Assassin Spoke_To_Purvis", "DBALDEMR.DLG");
            Person("ARDEN", "亞登·瑟羅", "Arden Thurlow",
                "博德瑪的妻子，與他同住獨林鎮。隊伍可向她打聽數晚前曾住在瑟羅家的陌生訪客，再和威福丹與博德瑪的說法對照。",
                "Baldemar's wife lives with him in Lonelywood. Ask her about the unusual visitor who stayed with them several nights earlier, then compare the account with Wylfdene's and Baldemar's.",
                "Know_Assassin Spoke_To_Purvis", "DARDEN.DLG");
            Person("PURVIS", "波維士", "Purvis",
                "在獨林鎮以挖墓人身分出入，平日住在小屋。後段在瑟羅家對質時，可追問他承接的刺殺契約與瑟羅夫婦的下落。",
                "A Lonelywood gravedigger who ordinarily keeps to his shack. When confronted at the Thurlow home later, he can be questioned about his assassination contract and what happened to the Thurlows.",
                "Spoke_To_Purvis Know_Assassin", "DPURVIS.DLG");
            Person("ROALD", "羅德·坑道之拳", "Roald Tunnelfist",
                "戰錘氏族的矮人，在獨林鎮旅店喝酒。向他問起最近的戰鬥，可以打聽到位於鎮東的蠻族營地。",
                "A dwarf of Clan Battlehammer found drinking at the Lonelywood inn. Asking about his recent fighting can reveal the barbarian camp east of town.",
                "ar9200_revealed", "DROALD.DLG");
            Person("RAWLEIGH", "羅雷·加拉威", "Rawleigh Gallaway",
                "加拉威商隊的領隊，因蠻族聚集與嚴冬封路而滯留獨林鎮。可向他問鎮上的封鎖及蠻族營地。",
                "The Gallaway Trading Coster's caravan master is stranded in Lonelywood by the barbarian gathering and winter conditions. Ask him about the blockade and the barbarian camp.",
                "ar9200_revealed", "DRAWL.DLG");
            Person("EMMERICH", "埃瑪奇·鷹鳴", "Emmerich Hawk",
                "獨林鎮的遊俠，關心林地和居民。他曾被狼咬傷，之後飽受夢魘折磨。循迪格的證詞與夜間遭遇查證後，可請基藍提供護符來抑制變身。",
                "A Lonelywood ranger concerned with the woods and townsfolk. Bitten by a wolf, he has suffered nightmares since. After investigating Doogal's testimony and the nighttime encounter, the party can ask Kieran for an amulet to prevent his transformations.",
                "ar9200_revealed Know_Doogal_Story WEREWOLF_ENCOUNTER EMMERICH_QUEST Kieran_Cure", "DEMMRCH.DLG");
            Person("DOLAN", "多蘭／迪格", "Dolan/Doogal",
                "與迪格比同是獨林鎮的捕獸人。迪格目擊兄弟多蘭在湖邊遭狼殺害，普通匕首無法傷到野獸。兩人共用同一筆腳本代號，答話依當前人物判讀。",
                "Two Lonelywood trappers related to Digby. Doogal saw his brother Dolan killed by a wolf by the lake and found his ordinary dagger useless against it. Both share a script identifier, so check which person is speaking in game.",
                "Know_Doogal_Story EMMERICH_QUEST", "DDOOGAL.DLG");
            Person("DIGBY", "迪格比", "Digby",
                "和弟兄一起捕獸、出售毛皮的獨林鎮居民，對遊俠埃瑪奇干涉捕獵感到不滿。他和多蘭的死亡成為追查鎮上狼襲的線索。",
                "A Lonelywood trapper who sells pelts with his brothers and resents the ranger Emmerich's interference with trapping. His death and Dolan's are clues in the investigation of the attacks.",
                "Know_Doogal_Story EMMERICH_QUEST", "DDIGBY.DLG");
            Person("KIERAN", "基藍·奈伊", "Kieran Nye",
                "哨音絞架旅店的主人，實為躲避高塔來人的法師阿拉坎德。海莉看到的鏡門可引出他的過去。他也能幫埃瑪奇處理不能控制的狼人變身。",
                "Owner of the Whistling Gallows and the mage Alacander in hiding from the Hosttower. Hailee's sighting of the mirror door can lead to his story. He can also help Emmerich with his involuntary transformations.",
                "KNOW_MIRROR_DOOR KIERAN_PROTECTED KIERAN_BETRAYED Kieran_Cure", "DKIERAN2.DLG");
            Person("VAARGLAN", "瓦格蘭", "Vaarglan",
                "帶人到獨林鎮尋找阿拉坎德的巫師。他描述追查對象的外貌與本領，隊伍可以隱瞞或透露旅店主人基藍與阿拉坎德的關係。",
                "A wizard who comes to Lonelywood looking for Alacander. He describes the missing mage and his abilities. The party can protect Kieran's identity or tell Vaarglan that the innkeeper may be his quarry.",
                "KIERAN_PROTECTED KIERAN_BETRAYED", "DVAARGLN.DLG");
            Person("AMBERE", "安貝里·杜恩", "Ambere Dunn",
                "泰柏的妻子、海莉的母親，在獨林鎮旅店久留，想離開原來的生活。隊伍可以聽她談自己的處境，並勸她回家找家人。",
                "Tybald's wife and Hailee's mother spends much of her time at the Lonelywood inn, thinking about leaving her old life. The party can listen to her concerns and urge her to return to her family.",
                "AMBERE_FAMILY HAILEE_HOME HAILEE_JOKE", "DAMBERE.DLG");
            Person("HAILEE", "海莉·杜恩", "Hailee Dunn",
                "安貝里和泰柏的女兒，常在獨林鎮玩耍，曾看到基藍穿過旅店鏡門。母親回家後，隊伍可向她傳話，讓她也願意回去見家人。",
                "Ambere and Tybald's daughter plays around Lonelywood and saw Kieran pass through the inn's mirror door. Once her mother returns home, the party can pass on the news and persuade Hailee to join her family.",
                "HAILEE_HOME AMBERE_FAMILY KNOW_MIRROR_DOOR HAILEE_JOKE", "DHAILEE.DLG");
            Person("TYBALD", "泰柏·杜恩", "Tybald Dunn",
                "獨林鎮的製桶匠、海莉的父親。他為維持生計忙於作坊，也知道地方商人和博德瑪的往來。金色會所的昆恩能為他提供商機。",
                "Lonelywood's cooper and Hailee's father. Busy making ends meet in his workshop, he knows how local traders deal with Baldemar. Quinn of the Golden Lodge can help him find a new customer.",
                "Quinn_Tybald AMBERE_FAMILY Know_Assassin HAILEE_JOKE", "DTYBALD.DLG");
            Person("QUINN", "昆恩·銀指", "Quinn Silverfinger",
                "金色會所的渥金祭司，在獨林鎮與工匠維持關係並協助商業發展。向他介紹泰柏的製桶生意後，可將塔爾歌斯的消息轉給泰柏。",
                "Priest of Waukeen at the Golden Lodge who keeps in contact with craftsmen and encourages trade in Lonelywood. After discussing Tybald's cooperage with him, pass the Targos lead on to Tybald.",
                "Quinn_Tybald", "DQUINN.DLG");
            Person("MURDAUGH", "莫道夫", "Murdaugh",
                "可在獨林鎮旅店遇見的旅人。他追尋冰川玫瑰多年，想帶著這朵花回到奧克尼迎娶公主。聽完他的故事後可以帶玫瑰回旅店交給他。",
                "A traveler at the Lonelywood inn who has sought a Glacier Rose for years. He hopes to bring it back to Auckney and marry the princess. After hearing his story, the party can return to the inn and deliver the rose.",
                "MURDAUGH_QUEST TIERNON_MAKES_ROSE", "DMURDAUG.DLG");
            Person("VEXING", "煩惱思想", "Vexing Thoughts",
                "埋骨島會說話的盔甲自稱煩惱思想。寄居其中的迷誘魔聲稱能助隊伍對付未來的強敵，並開出交易條件。異界接觸可查他的真名。",
                "The talking armor on Burial Isle calls itself Vexing Thoughts. Its glabrezu inhabitant offers aid against a future foe in exchange for a bargain. Planar contact can uncover its true name.",
                "Know_Vexing Vexed_Quest Know_Truename", "DVEXING.DLG");
            Person("CHALIMA", "查里曼敦", "Chalimandren",
                "煩惱思想在異界的真名。得知名字後，可回埋骨島盔甲前以真名召喚迷誘魔，並看他如何回應命令。",
                "The true name of Vexing Thoughts. Once it is known, the party can return to the armor on Burial Isle, invoke Chalimandren by name and see how the glabrezu answers a command.",
                "Know_Truename Know_Vexing Vexed_Quest", "DVEXING.DLG");
        }
    }
}
