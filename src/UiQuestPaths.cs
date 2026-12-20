namespace ThreeRealms
{
    internal sealed partial class UiLanguage
    {
        static void AddQuestPaths()
        {
            // BGEE 7
            story.Add("披風森林｜撤離與淹沒礦坑","Cloakwood | Evacuating and Flooding the Mine");
            story.Add("撤離安排、水淹礦坑和地區腳本的後續分開查閱。","Track the evacuation arrangements, flooding and subsequent area scripts separately.");
            story.Add("交出礦坑鑰匙","Hand Over the Mine Key");
            story.Add("持有 MISC83 時可和礦工談打開水閘。此時可先確認是否已安排撤離。","With MISC83, talk to the miner about opening the floodgate. Check whether evacuation has been arranged before handing it over.");
            story.Add("已安排撤離","Evacuation Arranged");
            story.Add("安排撤離的分支另由礦奴領袖受款後寫入。交鑰匙時礦工依這個值選擇日誌。","Paying the leader of the enslaved miners sets this flag separately. When you hand over the key, the miner checks it to select the journal entry.");
            story.Add("未安排撤離","Evacuation Still Pending");
            story.Add("未完成撤離安排時仍可淹礦。對話檢查的是撤離旗標不等於 1，零是其中一種。","You can flood the mine without arranging an evacuation. The dialogue checks that the evacuation flag is anything other than 1, including 0.");
            story.Add("播放淹礦過場","Play the Flooding Cutscene");
            story.Add("兩個撤離條件都能啟動淹礦影片並開始地區後續。","Either evacuation state can start the flooding cutscene and the area's follow-up.");
            story.Add("礦坑外安排礦工","Place the Miner Outside the Mine");
            story.Add("外部腳本也檢查指定礦工尚未出現且未死亡，建立角色後推至 2。","The exterior script also checks that the specified miner has yet to appear and is alive. It creates the miner and advances the flag to 2.");
            story.Add("礦坑內處理入口","Process the Entrance Inside the Mine");
            story.Add("礦坑區腳本處理指定入口並安排礦工，將狀態推至 3。","The mine script processes the specified entrance, places the miner and advances the flag to 3.");

            // BGEE 28
            story.Add("伊爾坦｜查鐵王座及前往燭堡","Duke Eltan | Investigating the Iron Throne and Heading to Candlekeep");
            story.Add("入場紀錄、探索訊息和入堡贈書分開查。公爵有兩種回報答覆。","Entry, investigation and the book needed for Candlekeep each have separate records. The duke has two ways to hear your report.");
            story.Add("接受公爵的調查委託","Accept the Duke's Investigation");
            story.Add("這段對話登記調查並新增日誌。","This dialogue registers the investigation and adds a journal entry.");
            story.Add("持書信向公爵回報","Report Back to the Duke with the Letter");
            story.Add("持有 SCRL3C 時可選書信回報。原對話給 2000 金幣與 BOOK68，並啟動前往燭堡的過場。","With SCRL3C, you can present the letter. The original dialogue gives 2,000 gold and BOOK68 and starts the Candlekeep cutscene.");
            story.Add("向公爵談瑞塔","Tell the Duke About Rieltar");
            story.Add("探索旗標成立且仍在調查階段時可選此回報，同樣給 2000 金幣、BOOK68 並啟動過場。","This report requires the investigation flag and an ongoing investigation. It also gives 2,000 gold and BOOK68 and starts the cutscene.");
            story.Add("鐵王座的探索旗標","Iron Throne Investigation Flag");
            story.Add("地區腳本另有一段登記探索的條件。公爵談瑞塔會讀取此值。","The area script has a separate condition that records the investigation. The duke checks it during the conversation about Rieltar.");
            story.Add("鐵王座初次入場影片","Iron Throne First Entry Cutscene");
            story.Add("地區腳本初次進場寫入獨立的影片紀錄。","The area script records a separate cutscene flag on first entry.");

            // BGEE 39
            story.Add("燭堡序章｜葛立安的出發話題","Candlekeep Prologue | Discussing Departure with Gorion");
            story.Add("請葛立安稍等與真正啟程都可記上同一旗標。另查序章各人物如何讀取它。","Asking Gorion to wait and actually leaving can set the same flag. Check how the prologue characters use it.");
            story.Add("先請葛立安等一等","Ask Gorion to Wait");
            story.Add("答覆暫緩出發也會記下談話。此時可繼續處理燭堡差事。","Asking to delay the journey also records the conversation. You can still finish your errands in Candlekeep.");
            story.Add("啟程過場記下已談出發","Departure Cutscene Records the Conversation");
            story.Add("正式出發的過場也可寫 1。值相同時，要以是否已播放過場來分辨。","The departure cutscene can also set 1. Check whether the cutscene has played to distinguish the two paths.");

            // BGEE 40
            story.Add("那西凱礦坑｜從鎮長、入口到木拉","Nashkel Mines | From the Mayor to Mulahey");
            story.Add("把鎮長談話、許可與入口放行分開查。木拉接話也有獨立旗標。","The mayor's conversation, permission and access at the entrance are recorded separately. Mulahey's first response has its own flag.");
            story.Add("聽鎮長談礦業危機","Hear the Mayor Describe the Mining Crisis");
            story.Add("鎮長交代調查或談礦業危機的對話留下初談紀錄。礦區腳本據此配合當時的條件更新日誌。","The mayor's assignment or discussion of the crisis records the first conversation. The mine script uses this record with the current area conditions to update the journal.");
            story.Add("向艾默森取得入礦許可","Get Emerson's Permission to Enter");
            story.Add("艾默森答應後記下許可，供入口守衛選擇接下來的答覆。","Emerson's agreement records permission for the entrance guard to check in later dialogue.");
            story.Add("由入口守衛實際讓路","The Entrance Guard Lets the Party Through");
            story.Add("守衛放行時記下自己的旗標，並移動相關人物。","When the guard grants access, the guard sets a separate flag and moves the relevant characters.");
            story.Add("與坑底的木拉開始交涉","Start Talking to Mulahey at the Bottom of the Mine");
            story.Add("木拉的開場答覆寫下交談紀錄。礦坑腳本仍以獨立的死亡紀錄辨認戰鬥結果。","Mulahey's first reply records the conversation. The mine script checks a separate death record to determine the outcome of the fight.");

            // BGEE 59
            story.Add("公爵宮殿到地下神殿｜沙洛佛克的對決","Ducal Palace to the Undercity Temple | The Rise of Sarevok");
            story.Add("在宮殿先分清揭發、戰鬥、逃離及指控的另一路。地下對決與轉篇結尾各有條件。","The palace has separate stages for the exposure, battle and escape, plus an alternate accusation branch. The Undercity showdown and campaign transition have their own requirements.");
            story.Add("宮殿揭發偽裝的貴族","Expose the Disguised Nobles at the Palace");
            story.Add("宮殿對話設下變形怪暴露條件，六名偽裝貴族的腳本另查場上情況決定是否變形。","Palace dialogue sets the exposure flag. The six disguised nobles' scripts check the situation before revealing their doppelganger forms.");
            story.Add("進入宮殿戰鬥階段","Start the Palace Battle");
            story.Add("相應的宮殿對話把沙洛佛克的階段設 4。是否已擊退變形怪看場上結果。","The relevant palace dialogue sets Sarevok's stage to 4. Check the fight itself to see whether the doppelgangers were defeated.");
            story.Add("沙洛佛克從宮殿逃離","Sarevok Escapes the Palace");
            story.Add("宮殿對話檢查戰鬥階段為 4 且逃離計時到期，才啟動逃離並寫 1，供地下神殿接辦。","Palace dialogue requires battle stage 4 and an expired escape timer. It starts the escape and sets 1 for the Undercity temple.");
            story.Add("與宮殿風波後的大公爵交談","Speak to the Grand Dukes After the Palace Battle");
            story.Add("貝爾特或莉亞的事後答覆會寫此值。城內民眾和焰拳另查人物生死及過場。","Belt's or Liia's reply sets this value. City residents and the Flaming Fist separately check who survived and which cutscenes played.");
            story.Add("地下神殿準備對決","Prepare for the Showdown in the Undercity Temple");
            story.Add("地區腳本接收宮殿逃離狀態，推進到地下神殿的對決條件。","The area script picks up the palace escape state and advances the Undercity temple toward the showdown.");
            story.Add("地下神殿交談轉敵","The Undercity Temple Conversation Turns Hostile");
            story.Add("沙洛佛克的地下答覆可寫 3，另有其他人物的敵對腳本也寫同值。此值無法證明沙洛佛克已死。","Sarevok's reply in the Undercity can set 3. Other characters' hostility scripts can set it too. Check Sarevok's death record separately.");
            story.Add("神殿等候最後對決的結束條件","The Temple Waits for the Final Showdown to End");
            story.Add("腳本要求沙洛佛克已死且結尾標記小於 2，才可啟動轉篇過場。","The script requires Sarevok's death and an ending flag below 2 before starting the campaign transition cutscene.");
            story.Add("過場登記轉入龍矛","The Cutscene Records the Transition to Siege of Dragonspear");
            story.Add("轉篇過場寫 2，原過場另處理隊伍與篇章移轉。","The transition cutscene sets 2 and separately handles the party and campaign transfer.");
            story.Add("指控引發處決過場","An Accusation Leads to the Execution Cutscene");
            story.Add("宮殿指控有直接導向處決的對話答覆。用 10 辨認這條分支。","One palace accusation reply leads directly to execution. Value 10 identifies this branch.");

            // BGEE 62
            story.Add("涅拉｜初遇解圍與隊中請求","Neera | The First Rescue and Her Request");
            story.Add("貝爾苟斯特解圍後可交談或招募。旅途兩段話另受在隊與計時條件約束。","After helping Neera in Beregost, you can talk to her or recruit her. Two conversations on the road also require her presence and the right timing.");
            story.Add("初次解圍後回應涅拉","Answer Neera After the First Rescue");
            story.Add("先走解圍後的談話，寫下初次應答旗標。","Talk after the rescue to set the initial response flag.");
            story.Add("同意涅拉加入隊伍","Agree to Recruit Neera");
            story.Add("招募答覆可記 1。拒絕或離去可記 0，實際在隊應查隊伍名單。","Recruitment can set 1. Declining or leaving can set 0. Check the party roster to see whether she actually joined.");
            story.Add("談過同行方面的旅途話題","Discuss Traveling Together");
            story.Add("在隊且旅途對話條件成立後，談話把進度改為等待請求。","If Neera is in the party and the travel dialogue conditions are met, the conversation advances to waiting for her request.");
            story.Add("應允聽取涅拉的請求","Agree to Hear Neera's Request");
            story.Add("下一次適合交談時，同意聽她的請求會留下第二段紀錄。","At the next suitable opportunity, agreeing to hear her request records the second conversation.");

            // BGEE 63
            story.Add("涅拉｜阿多伊與洞穴中的紅袍法師","Neera | Adoy and the Red Wizards in the Cave");
            story.Add("阿多伊的答覆會看地精計數。與他接觸、艾坎多爾戰後處理以及馬格瑞布的回報各有紀錄。","Adoy checks the goblin count. Meeting him, the aftermath of Ekandor's fight and Magreb's report each have their own records.");
            story.Add("地精計數為零時和阿多伊交談","Talk to Adoy with a Goblin Count of Zero");
            story.Add("阿多伊用零或非零選初次回話。馬格瑞布的交差條件另查計數是否到九。","Adoy chooses his first reply based on whether the goblin count is zero. Magreb checks separately for a count of nine.");
            story.Add("與阿多伊正式接觸","Meet Adoy");
            story.Add("阿多伊對話留下會面旗標，供涅拉及馬格瑞布的後續答覆檢查。","Adoy's dialogue sets the meeting flag that Neera and Magreb check in later replies.");
            story.Add("洞穴腳本處理艾坎多爾戰後","The Cave Script Processes Ekandor's Defeat");
            story.Add("地區確認艾坎多爾死亡而且戰鬥已停，處理門鎖並寫 1。","After confirming Ekandor is dead and combat has ended, the area script processes the door lock and sets 1.");
            story.Add("馬格瑞布檢查九名地精的計數","Magreb Checks for Nine Goblins");
            story.Add("計數到 9 時開放對應回報，答覆另查羅格多克的死亡紀錄。","A count of 9 unlocks the corresponding report. The reply also checks Rogdok's death record.");

            // BGEE 65
            story.Add("涅拉｜旅途中的戀愛對話","Neera | Romance Conversations on the Road");
            story.Add("一代本篇使用自己的戀愛欄位，取決於休息、計時、局部條件和涅拉在隊。","The first campaign uses its own romance variable. Rest, timers, local conditions and Neera's presence all matter.");
            story.Add("符合第一段戀愛話題的條件","Qualify for the First Romance Talk");
            story.Add("涅拉的旅途腳本推到第一段，另由對話處理本次答覆。","Neera's travel script advances to the first topic. Dialogue handles the reply separately.");
            story.Add("下一次相處時談第二段話題","Discuss the Second Topic at the Next Opportunity");
            story.Add("腳本看計時及話題條件是否符合，再推進到第二段。","The script checks the timer and topic conditions before advancing to the second talk.");
            story.Add("進入第三段戀愛話題","Start the Third Romance Talk");
            story.Add("第三段也要符合旅途條件，繼續或中止由相應對話決定。","The third talk also requires the travel conditions. Its dialogue determines whether the relationship continues.");
            story.Add("在涅拉答覆中結束戀愛話題","End the Romance Through Neera's Dialogue");
            story.Add("會中止後續戀愛對話的答覆寫入負值，與旅途的個人委託各自記錄。","A reply that stops future romance talks sets a negative value. Neera's personal request on the road is tracked separately.");

            // BGEE 66
            story.Add("拉薩德｜那西凱初遇與暗月線索","Rasaad | Meeting in Nashkel and the Dark Moon Trail");
            story.Add("拉薩德的人物劇情與區域腳本交替運作。索雷姆的對質和七日市場的埋伏有自己的路線可再查。","Rasaad's personal quest alternates between character and area scripts. The confrontation with Sorrem and the Seven Suns ambush have separate paths.");
            story.Add("在那西凱與拉薩德初談","First Talk to Rasaad in Nashkel");
            story.Add("初次會面記下交談階段。","The first meeting records the conversation stage.");
            story.Add("暗月伏擊進入準備階段","Prepare the Dark Moon Ambush");
            story.Add("拉薩德在適用的場景及計時條件下準備暗月伏擊。","Rasaad prepares the Dark Moon ambush when the location and timing conditions are met.");
            story.Add("拉薩德可接談伏擊後的話題","Rasaad Can Talk About the Ambush");
            story.Add("拉薩德腳本安排戰後交談。遇到的伏擊人物與日誌另由遊戲處理。","Rasaad's script schedules the conversation after the fight. The game handles the ambushers and journal separately.");
            story.Add("開始與索雷姆對質","Start the Confrontation with Sorrem");
            story.Add("索雷姆的相應答覆設主線階段 4。","Sorrem's relevant reply sets quest stage 4.");
            story.Add("腳本已處理山地線索","The Script Has Processed the Mountain Clue");
            story.Add("山地線索有多個結尾可寫 5，地圖是否揭露還要看相應腳本及地圖資料。","Several endings to the mountain clue can set 5. Check the relevant script and map data to see whether the location was revealed.");

            // BGEE 69
            story.Add("拉薩德與加麥茲｜對質與山地收尾","Rasaad and Gamaz | Confrontation and the Mountain Aftermath");
            story.Add("加麥茲倒地、指控撤離、拉薩德回應和區域結算各有條件。要確認兩人的生死仍查各自的人物紀錄。","Gamaz's collapse, accusation and departure, Rasaad's response and the area resolution have separate conditions. Check each character's record to see whether they survived.");
            story.Add("加麥茲低血量倒地","Gamaz Collapses at Low Health");
            story.Add("腳本判定低血量後進入倒地階段，倒地與死亡各有自己的紀錄。","The script advances to the collapse stage when Gamaz is low on health. Collapse and death are tracked separately.");
            story.Add("加麥茲指控隊伍並撤離","Gamaz Accuses the Party and Leaves");
            story.Add("加麥茲的答覆寫 1，供拉薩德的接續腳本辨認。","Gamaz's reply sets 1 for Rasaad's follow-up script.");
            story.Add("拉薩德接辦加麥茲的指控","Rasaad Responds to Gamaz's Accusation");
            story.Add("拉薩德腳本讀到加麥茲的撤離旗標後改成 2，並設自己的接續旗標。","Rasaad's script reads the departure flag, changes it to 2 and sets its own follow-up flag.");
            story.Add("由拉薩德談山地後續","Talk to Rasaad About the Mountain Aftermath");
            story.Add("拉薩德的回話可寫 2。兩兄弟死亡等條件成立時，地區也可寫同一結算值。","Rasaad's reply can set 2. The area script can also set 2 if conditions such as both brothers' deaths are met.");
            story.Add("地區腳本結算兄弟遭遇","The Area Script Resolves the Brothers' Encounter");
            story.Add("這條路徑另查兩兄弟死亡及原值 1。不能從 2 反推兩人死亡。","This path also checks that both brothers have died and the previous value was 1. A value of 2 alone leaves their fate unknown.");

            // BGEE 70
            story.Add("拉薩德｜月影、索雷姆與兄弟的私人話題","Rasaad | Moonlight, Sorrem and a Talk About His Brother");
            story.Add("本篇的戀愛初次開啟受主角性別與陣營影響，後續也要看拉薩德在隊與個人劇情。","The protagonist's gender and alignment affect the opening romance in this campaign. Later talks also depend on Rasaad's presence and personal quest.");
            story.Add("等待拉薩德開口談月影","Wait for Rasaad to Talk About Moonlight");
            story.Add("拉薩德腳本開啟戀愛話題等待，談話後的答覆會另外決定是否前進。","Rasaad's script queues the romance talk. Your reply in the conversation determines whether it advances.");
            story.Add("月影後接續等候索雷姆話題","Wait for the Sorrem Talk After Discussing Moonlight");
            story.Add("相應答覆把私人的談話進度推到等候索雷姆。","The relevant reply advances the personal conversation to waiting for the Sorrem topic.");
            story.Add("期待兄弟事件後的談話","Wait for the Conversation After the Encounter with His Brother");
            story.Add("談過索雷姆的答覆可開啟對應的兄弟後續等待。","A reply in the Sorrem talk can queue the follow-up about Rasaad's brother.");
            story.Add("走過第三段私人交談","Finish the Third Personal Conversation");
            story.Add("在個人劇情合適的時候，第三段答覆可把欄位改為 4。","At the right point in Rasaad's personal quest, a reply in the third talk can set 4.");
            story.Add("答覆中止拉薩德的戀愛路線","End Rasaad's Romance Through Dialogue");
            story.Add("私人對話可直接寫負值，維康妮亞的相關對話也是一種中止來源。","Personal dialogue can set a negative value directly. Related dialogue with Viconia can also end the romance.");

            // BGEE 142
            story.Add("龍矛｜離開一代主線後的龍矛開場","Siege of Dragonspear | Opening After the First Campaign");
            story.Add("一代通關過場與龍矛獨立開場使用同一個匯入條件。愛蒙的物品轉移、陷阱建議及公爵宮殿的訓練話題各有紀錄。","The first campaign's closing cutscene and the standalone opening use the same import flag. Imoen's item transfer, trap advice and training discussion at the Ducal Palace have separate records.");
            story.Add("一代通關過場交接","The First Campaign's Closing Cutscene Hands Over Progress");
            story.Add("通關過場寫下從既有進度繼續。龍矛墓穴與開場腳本分別用這筆值選擇流程。","The closing cutscene records that the campaign continues from existing progress. The crypt and opening scripts in Siege of Dragonspear use this value to select their paths.");
            story.Add("墓穴收起愛蒙的物品","Store Imoen's Items in the Crypt");
            story.Add("以帶入的進度開始時，墓穴可將愛蒙身上的物品收進容器。","When the campaign starts from imported progress, the crypt can store the items Imoen is carrying in a container.");
            story.Add("愛蒙的物品改放到後續容器","Move Imoen's Items to a Later Container");
            story.Add("地區還會檢查主線條件後才搬移，容器所持物品須另查。","The area checks the main story before moving the items. Check the container's contents separately.");
            story.Add("龍矛獨立開場","Start Siege of Dragonspear as a Standalone Campaign");
            story.Add("開場腳本以 0 走自己的初始化路線。龍矛的墓穴與後續對話也能從此開場進入。","The opening script uses 0 for its own initialization path. The crypt and later dialogue are also available through this opening.");
            story.Add("愛蒙提醒陷阱與不死生物","Imoen Warns About Traps and Undead");
            story.Add("墓穴對話留下她給的建議，陷阱仍由各個場景處理。","The crypt dialogue records her advice. Each scene handles its own traps.");
            story.Add("莉拉說起愛蒙的訓練","Liia Mentions Imoen's Training");
            story.Add("日後愛蒙解釋無法同行時，已知訓練的隊伍可提起莉拉。","When Imoen later explains why she cannot join, the party can mention Liia if it knows about the training.");

            // BGEE 153
            story.Add("龍矛｜凱拉與拜萊菲特的最後抉擇","Siege of Dragonspear | Caelar and Belhifet's Final Choice");
            story.Add("終戰前的對話分成三個結果。區域腳本按所選分支再檢查敵人生死與終戰進度。","The prebattle dialogue has three outcomes. The area script then checks enemy deaths and final battle progress for the chosen branch.");
            story.Add("凱拉繼續聽命","Caelar Continues to Obey");
            story.Add("拜萊菲特的對話記入凱拉留在他一方的結果。","Belhifet's dialogue records that Caelar stayed on his side.");
            story.Add("凱拉同意並肩作戰","Caelar Agrees to Fight Alongside You");
            story.Add("凱拉應允幫助主角。這筆值可供凱拉與終戰區域腳本讀取，實際隊伍成員另看當局。","Caelar agrees to help the protagonist. Her script and the final battle area can read this value. Check the current party roster for actual membership.");
            story.Add("進入凱拉反抗的過場","Start the scene where Caelar defies Belhifet");
            story.Add("凱拉對話選中反抗遇害的過場，敵人死亡及終戰結算還有獨立條件。","Caelar's dialogue selects the cutscene in which she defies Belhifet and dies. Enemy deaths and the final battle resolution have separate checks.");

            // BGEE 154
            story.Add("龍矛｜明斯克和戴娜黑的再會","Siege of Dragonspear | Minsc Reunites with Dynaheir");
            story.Add("明斯克介紹戴娜黑的話題和招募之後的隊伍狀態分開。戴娜黑對凱拉血統的看法取決於她有沒有同行。","Minsc's introduction of Dynaheir and party membership after recruitment are tracked separately. Dynaheir's view of Caelar's heritage depends on whether she joined.");
            story.Add("明斯克先打招呼","Minsc Greets the Party");
            story.Add("初次招呼可先寫 1，給引見戴娜黑保留後續談話。","The first greeting can set 1 and leave a follow-up open for the introduction to Dynaheir.");
            story.Add("請明斯克帶去見戴娜黑","Ask Minsc to Take You to Dynaheir");
            story.Add("明斯克答應引見時寫 2，戴娜黑的腳本可接手等待會面。","Minsc sets 2 when he agrees to introduce her. Dynaheir's script can then wait for the meeting.");
            story.Add("走完引見談話","Finish the Introduction");
            story.Add("未招募的路線也可能寫同一數值。兩人是否在隊要另看隊伍。","Declining recruitment can also set the same value. Check the roster to see whether either character joined.");
            story.Add("與明斯克談同行","Talk to Minsc About Joining");
            story.Add("招募對話可邀兩人同行，或只邀明斯克。部分招呼也會使用同值。","Recruitment dialogue lets you invite both companions or Minsc alone. Some greetings can also set the same value.");
            story.Add("追問凱拉的巴爾血統","Ask About Caelar's Bhaal Heritage");
            story.Add("向凱拉提問先留話題，之後戴娜黑的腳本核對隊伍。","Questioning Caelar records the topic. Dynaheir's script later checks the party roster.");
            story.Add("戴娜黑同行，等待談話","Dynaheir Is in the Party and Waiting to Talk");
            story.Add("戴娜黑在隊時等待適合的交談時機，還會查戰鬥和場景。","With Dynaheir in the party, the script waits for a suitable time to talk and also checks combat and location.");
            story.Add("回應戴娜黑對凱拉的看法","Respond to Dynaheir's Opinion of Caelar");
            story.Add("走完同伴談話後留下已回應的紀錄。","Completing the companion conversation records that you answered.");
            story.Add("戴娜黑當時未同行","Dynaheir Was Absent");
            story.Add("沒有戴娜黑在隊時，不會留下等待她接續交談的階段。","If Dynaheir is outside the party, the script skips the stage that waits for her follow-up.");

            // BGEE 171
            story.Add("龍矛｜科溫的同行與戀愛對話","Siege of Dragonspear | Traveling and Romancing Corwin");
            story.Add("酒館聊天可在營地相處的流程另查。這組旗標追蹤科溫的戀愛開場及之後的回答。","The tavern chat is covered in the camp conversations. These flags track Corwin's romance opening and later replies.");
            story.Add("科溫的戀愛談話開始","Corwin Starts Her Romance Talk");
            story.Add("戀愛開場腳本檢查自身條件後開始記錄。酒館邀飲屬另一條談話。","The opening script checks its own conditions before recording the start. The tavern invitation is a separate conversation.");
            story.Add("答覆願意延續關係","Agree to Continue the Relationship");
            story.Add("隊內談話確認玩家願意繼續後，後續腳本也可讀取此值。","Once party dialogue records your agreement to continue, later scripts can read this value.");
            story.Add("科溫的戀愛話題收束","Corwin's Romance Ends");
            story.Add("拒絕或轉向別人的答覆可走到收束值，科溫是否同行另看隊伍。","Turning Corwin down or choosing someone else can set the ending value. Check the roster to see whether she stays with the party.");

            // BGEE 173
            story.Add("龍矛｜格林特的戀愛資格與回答","Siege of Dragonspear | Glint's Romance Eligibility and Replies");
            story.Add("同行時先判斷開場資格，對話是否展開及後續是否繼續各有獨立旗標。","Eligibility is checked while Glint is in the party. The start and continuation of the romance use separate flags.");
            story.Add("格林特的資格檢查通過","Glint's Eligibility Check Passes");
            story.Add("主角為男性時，格林特在隊的腳本可寫 1；開場腳本還會查場景及其他對話條件。","With a male protagonist and Glint in the party, his script can set 1. The opening script still checks the location and other dialogue conditions.");
            story.Add("格林特展開戀愛話題","Glint Starts His Romance Talk");
            story.Add("其中一組開場由本腳本處理，另一組亦可按同一資格開場。","This script handles one opening. Another opening can use the same eligibility result.");
            story.Add("表示想和格林特繼續","Choose to Continue with Glint");
            story.Add("玩家在隊內談話的回答讓關係進入可接續的階段。","Your reply in party dialogue advances the relationship so later talks can follow.");
            story.Add("結束格林特的戀愛話題","End Glint's Romance");
            story.Add("格林特的隊內對話也有收束分支，親族及修靴劇情另有紀錄。","Glint's party dialogue also has an ending branch. His relatives and boot repair are tracked separately.");
            story.Add("格林特的資格檢查未通過","Glint's Eligibility Check Fails");
            story.Add("格林特在隊而主角不符開場的性別條件時會寫 2。","If Glint is in the party and the protagonist fails the opening gender requirement, his script sets 2.");

            // BGEE 174
            story.Add("龍矛｜涅拉的戀愛資格與回答","Siege of Dragonspear | Neera's Romance Eligibility and Replies");
            story.Add("涅拉在隊時由人物腳本判斷開場資格。藥水、材料及蛛巢另有劇情紀錄。","Neera's character script checks eligibility while she is in the party. The potion, ingredients and spider lair are tracked separately.");
            story.Add("涅拉的資格檢查通過","Neera's Eligibility Check Passes");
            story.Add("主角為男性時可在涅拉同行期間寫入資格，後續仍要找到對話時機。","With a male protagonist, the script can record eligibility while Neera is in the party. The dialogue still needs a suitable opportunity.");
            story.Add("涅拉展開戀愛話題","Neera Starts Her Romance Talk");
            story.Add("開場腳本會檢查資格，再記下交談進展。","The opening script checks eligibility before recording that the conversation has started.");
            story.Add("表示願意和涅拉繼續","Agree to Continue with Neera");
            story.Add("隊內答覆將關係記成已選擇繼續。","Your reply in party dialogue records the decision to continue.");
            story.Add("涅拉的戀愛話題收束","Neera's Romance Ends");
            story.Add("不繼續的答覆轉入另一值，涅拉的材料交付照各自的條件處理。","Declining sets a different value. Neera's ingredient hand-ins follow their own requirements.");
            story.Add("涅拉的資格檢查未通過","Neera's Eligibility Check Fails");
            story.Add("主角不符這段開場所需性別時，人物腳本可寫另一個資格值。","If the protagonist fails the opening gender requirement, Neera's script can set a different eligibility value.");

            // BGEE 175
            story.Add("龍矛｜拉薩德的戀愛資格與回答","Siege of Dragonspear | Rasaad's Romance Eligibility and Replies");
            story.Add("拉薩德的早期會面與戀愛談話使用不同旗標。戀愛開場另看他當時能否交談。","Rasaad's early meetings and romance talks use separate flags. The romance opening also depends on whether he can talk at the time.");
            story.Add("拉薩德的資格檢查通過","Rasaad's Eligibility Check Passes");
            story.Add("拉薩德在隊且主角為女性時，人物腳本可寫符合資格。","With a female protagonist and Rasaad in the party, his script can record eligibility.");
            story.Add("拉薩德展開戀愛話題","Rasaad Starts His Romance Talk");
            story.Add("開場腳本按資格和情境推進戀愛談話。","The opening script checks eligibility and the current situation before advancing the romance dialogue.");
            story.Add("回應拉薩德並繼續關係","Answer Rasaad and Continue the Relationship");
            story.Add("拉薩德隊內的繼續答覆可供後續場景核對。","Later scenes can check Rasaad's party dialogue reply to see whether you chose to continue.");
            story.Add("收束拉薩德的戀愛談話","End Rasaad's Romance");
            story.Add("拒絕或改選時可記錄收束，招募答覆另有自己的旗標。","Turning Rasaad down or choosing someone else can record the ending. His recruitment reply has its own flag.");
            story.Add("拉薩德的資格檢查未通過","Rasaad's Eligibility Check Fails");
            story.Add("主角不符開場的性別條件時記 2，實際是否同行由隊伍確認。","The script sets 2 if the protagonist fails the opening gender requirement. Check the party roster for Rasaad's presence.");

            // BGEE 176
            story.Add("龍矛｜莎法娜的戀愛資格與回答","Siege of Dragonspear | Safana's Romance Eligibility and Replies");
            story.Add("開場資格、招募與營地插話各自有紀錄。莎法娜的戀愛收束也可能由後續場景處理。","Opening eligibility, recruitment and camp interjections have separate records. A later scene can also end Safana's romance.");
            story.Add("莎法娜的資格檢查通過","Safana's Eligibility Check Passes");
            story.Add("莎法娜在隊且主角為男性時可寫此值。","The script can set this value when Safana is in the party and the protagonist is male.");
            story.Add("莎法娜展開戀愛話題","Safana Starts Her Romance Talk");
            story.Add("開場腳本檢查她的資格，再記下戀愛進展。","The opening script checks Safana's eligibility before recording the start of the romance.");
            story.Add("在談話中選擇莎法娜","Choose Safana in the Conversation");
            story.Add("選擇繼續的答覆寫到 2，後續過場腳本也會讀取。","The reply to continue sets 2, which a later cutscene script can also read.");
            story.Add("在船港結束莎法娜的戀愛","Safana's Romance Ends at the Docks");
            story.Add("船港過場要求戀愛值為 2、第九段進度為 1，且沃格林已有死亡紀錄。","The dock cutscene requires romance value 2, stage nine progress at 1 and a death record for Voghiln.");
            story.Add("隊內談話結束戀愛","End the Romance in Party Dialogue");
            story.Add("談話也有直接結束關係的答覆，不能只憑數字 3 推斷發生過船港過場。","A dialogue reply can also end the relationship directly. A value of 3 alone leaves the dock cutscene unconfirmed.");
            story.Add("莎法娜的資格檢查未通過","Safana's Eligibility Check Fails");
            story.Add("不符開場所需性別時寫另一值。初見及招募仍按各自條件判定。","Failing the opening gender requirement sets a different value. The first meeting and recruitment have their own conditions.");

            // BGEE 177
            story.Add("龍矛｜沃格林的戀愛資格與回答","Siege of Dragonspear | Voghiln's Romance Eligibility and Replies");
            story.Add("早期相識與後期邀請另有紀錄。戀愛開場需通過資格並滿足對話情境。","Early introductions and later invitations are tracked separately. The romance opening requires eligibility and the right circumstances for dialogue.");
            story.Add("沃格林的資格檢查通過","Voghiln's Eligibility Check Passes");
            story.Add("沃格林在隊且主角為女性時，人物腳本可寫符合開場資格。","With a female protagonist and Voghiln in the party, his script can record eligibility for the opening.");
            story.Add("沃格林展開戀愛話題","Voghiln Starts His Romance Talk");
            story.Add("場景中的開場腳本讀取資格，再記錄交談進行中。","The scene's opening script reads eligibility before recording the conversation as active.");
            story.Add("表示想繼續和沃格林相處","Choose to Continue with Voghiln");
            story.Add("選擇繼續的談話寫 2，船港腳本可讀這個結果。","Choosing to continue sets 2, which the dock script can read.");
            story.Add("收束沃格林的戀愛談話","End Voghiln's Romance");
            story.Add("對話亦有收束結果。橋頭堡的賈希拉引介另查相關變數。","Dialogue also has an ending branch. Check the relevant variables for Jaheira's introduction at Bridgefort.");
            story.Add("沃格林的資格檢查未通過","Voghiln's Eligibility Check Fails");
            story.Add("在隊時若主角不符合性別條件，人物腳本可寫 2。","With Voghiln in the party, his script can set 2 if the protagonist fails the gender requirement.");

            // BGEE 178
            story.Add("龍矛｜維康妮亞的戀愛對話與抉擇","Siege of Dragonspear | Viconia's Romance Talks and Choices");
            story.Add("龍矛開場、維康妮亞的答覆及莎法娜的競爭談話可各自核對。","Check the campaign opening, Viconia's replies and the rivalry conversation with Safana separately.");
            story.Add("維康妮亞的戀愛話題開始","Viconia Starts Her Romance Talk");
            story.Add("對應的戀愛開場符合條件時標記正在交談，招募另查。","The opening records the talk as active when the conditions are met. Recruitment is tracked separately.");
            story.Add("表示要與維康妮亞繼續","Choose to Continue with Viconia");
            story.Add("隊內的繼續答覆留下一筆供船港場景讀取的結果。","The reply to continue in party dialogue records an outcome the dock scene can read.");
            story.Add("維康妮亞的戀愛話題收束","Viconia's Romance Ends");
            story.Add("終止可由她自己的隊內答覆或與莎法娜的競爭談話觸發。","The romance can end in her own party dialogue or in the rivalry conversation with Safana.");

            // BG2EE 5
            story.Add("救援愛蒙｜影賊或芭荻","Rescuing Imoen | Shadow Thieves or Bodhi");
            story.Add("從蓋蘭的籌款線索查兩方陣營。芭荻的第二項差事會分歧，出海另有場景判斷。","Start with Gaelan's fundraising lead to compare the two factions. Bodhi's second job branches. Sailing to the island has its own scene checks.");
            story.Add("蓋蘭談救人資金","Ask Gaelan About the Money for the Rescue");
            story.Add("談話把救援與籌款安排記入欄位。查實際付款請看金幣、對話與陣營旗標。","The dialogue records the rescue and fundraising plan. Check gold, dialogue and faction flags to verify payment.");
            story.Add("付費接受影賊合作","Pay to Work with the Shadow Thieves");
            story.Add("蓋蘭可在合作付款對話寫入此值，後續要去見艾朗。","Gaelan can set this value during the payment dialogue. The next step is to meet Aran.");
            story.Add("艾朗交代碼頭差事","Aran Assigns the Docks Job");
            story.Add("艾朗安排見幕克並調查碼頭，對話可發戒指 RING07 和護符 AMUL21。","Aran sends you to meet Mook and investigate the Docks. His dialogue can award ring RING07 and amulet AMUL21.");
            story.Add("艾朗派你追查背叛者","Aran Sends You After the Defectors");
            story.Add("去尋找賈洛士與凱漢，回報後再向艾朗確認墓園任務。","Find Jaylos and Caehan. Report to Aran and ask about the Graveyard.");
            story.Add("芭荻交代碼頭差事","Bodhi Assigns the Docks Job");
            story.Add("到碼頭區取回走私貨物，交給芭荻後再選第二項差事。","Retrieve the smuggled goods in the Docks and return them to Bodhi before choosing a second job.");
            story.Add("芭荻要你對付艾朗","Bodhi Sends You After Aran");
            story.Add("向芭荻核對影賊據點的任務。單憑此階段無法分辨第二項差事的選擇。","Ask Bodhi about the Shadow Thieves' guildhall. This stage alone does not identify your second job.");
            story.Add("艾朗交代墓園差事","Aran Assigns the Graveyard Job");
            story.Add("追查背叛者的任務後，艾朗指示到墓園清除吸血鬼。","After the job investigating the defectors, Aran sends you to clear out the vampires in the Graveyard.");
            story.Add("答應與芭荻合作","Agree to Work with Bodhi");
            story.Add("芭荻的合作對話亦安排首項碼頭走私貨物差事。","Bodhi's alliance dialogue also assigns the first job, recovering a smuggled shipment from the Docks.");
            story.Add("刺殺目標並栽贓影賊","Assassinate the Target and Frame the Shadow Thieves");
            story.Add("交回走私貨物之後，第二項差事可走刺殺阿馬佳藍並栽贓影賊的分支。","After delivering the smuggled goods, you can take the branch to kill Armagaran Vulova and frame the Shadow Thieves.");
            story.Add("營救帕藍","Rescue Palern");
            story.Add("第二項差事另一條路是到碼頭區的影賊據點救出帕藍。","The other path for the second job is to rescue Palern from the Shadow Thieves' base in the Docks District.");
            story.Add("進入出海過場","Start the Voyage Cutscene");
            story.Add("芭荻線的出海過場會寫入此值，到島後另有法術要塞進度。","The voyage cutscene on Bodhi's path sets this value. Spellhold has separate progress after you reach the island.");

            // BG2EE 6
            story.Add("阿諾門｜騎士團審判","Anomen | The Order's Trial");
            story.Add("看受審邀約、過場、受封與落選兩個結果，以及落選後和寇爾的衝突。","Check the summons, cutscene, knighting or rejection, and the conflict with Cor after rejection.");
            story.Add("接獲審判邀約","Receive the Summons to the Trial");
            story.Add("阿諾門回應特勞爵士時設旗標並起算期限，下一步是前往騎士團。","Anomen's reply to Sir Ryan Trawl sets a flag and starts the deadline. The next step is to visit the Order.");
            story.Add("開始審判過場","Start the Trial Cutscene");
            story.Add("騎士團的區域腳本安排過場，實際結果再由審判會談寫入。","The Order's area script schedules the cutscene. The hearing dialogue records the actual verdict.");
            story.Add("獲騎士團受封","Be Knighted by the Order");
            story.Add("受封對話寫 1，人物的角色資料和後續任務另查。","The knighting dialogue sets 1. Check Anomen's character record and later quests separately.");
            story.Add("未獲騎士團受封","The Order Rejects Anomen");
            story.Add("落選的收尾對話另寫這個欄位。日後關係、陣營及其他衝突依各自狀態處理。","The final rejection dialogue sets this separate flag. Later relationships, alignment and conflicts follow their own states.");
            story.Add("阿諾門離隊找寇爾","Anomen Leaves to Find Cor");
            story.Add("落選後與阿諾門談起家事時，他可以離隊找父親。對峙有期限和場景條件。","After the rejection, discussing family can lead Anomen to leave and find his father. The confrontation has a deadline and location requirements.");

            // BG2EE 12
            story.Add("艾黎｜馬戲團與奎里的回訪","Aerie | The Circus and Returning to Quayle");
            story.Add("從破解幻象查到招募或暫別，再看奎里請隊伍轉見劇團的線索。","Follow the illusion through to recruitment or parting ways, then look for Quayle's lead to the troupe.");
            story.Add("交給艾黎作為鑰匙的劍","Give Aerie the Sword That Serves as a Key");
            story.Add("交出鑰匙後，艾黎可以進入恢復原形的對話。","Handing over the key opens the dialogue that restores Aerie's true form.");
            story.Add("越過恢復原形的對話","Finish the Dialogue That Restores Aerie's Form");
            story.Add("接續對話寫入這一步，多種回覆可到達同值。","The follow-up dialogue records this stage. Several replies can set the same value.");
            story.Add("馬戲團區域直接推進幻象狀態","The Circus Area Advances the Illusion Stage Directly");
            story.Add("區域可在艾黎未死且幻象階段仍為零時直接推進，未必經過交劍對話。","The area can advance the stage while Aerie is alive and the illusion stage is still 0, even if you skipped the sword handover.");
            story.Add("艾黎曾同意加入","Aerie Agreed to Join at Some Point");
            story.Add("招募也可能在恢復原形對話中完成。查目前是否同隊請看隊伍名單。","Recruitment can also happen in the dialogue that restores her form. Check the roster for current membership.");
            story.Add("艾黎提出回訪奎里","Aerie Asks to Visit Quayle Again");
            story.Add("收到傳訊後安排回訪，對話啟動兩天計時。","After receiving the message, the dialogue arranges the visit and starts a two-day timer.");
            story.Add("與仍在世的奎里重逢","Reunite with Quayle While He Is Alive");
            story.Add("同伴對話確認回訪請求和奎里仍在世，再轉入奎里的對話。","Party dialogue checks the visit request and Quayle's survival, then switches to his dialogue.");
            story.Add("經初遇後暫不同行","Part Ways After the First Meeting");
            story.Add("重訪對話依此值與奎里的生死分支。","The return dialogue branches on this value and whether Quayle is alive.");
            story.Add("獲知蕾莉絲需要人手","Hear That Raelis Needs Help");
            story.Add("奎里的說明是劇團線索。劇團正式發案、傳送門及救援另有紀錄。","Quayle's explanation provides the lead to the troupe. The formal request, portal and rescue have their own records.");

            // BG2EE 13
            story.Add("賈希拉｜普羅耶的詛咒","Jaheira | Baron Ployer's Curse");
            story.Add("將施咒後的病況、休息觸發和解除核對放在一起，保留受咒期間死亡的旁支。","Follow the symptoms, rest triggers and checks before lifting the curse, including the branch in which Jaheira dies while cursed.");
            story.Add("賈希拉當面質問普羅耶","Jaheira Confronts Ployer");
            story.Add("對話確認已經歷施咒，接著讓普羅耶回話。","The dialogue confirms the curse has occurred and prompts Ployer's reply.");
            story.Add("談起最早的身體不適","Discuss the First Symptoms");
            story.Add("這一步由受咒後的病況交談推進。","The conversation about the symptoms after the curse advances this stage.");
            story.Add("休息後安排病況對話","Schedule a Conversation About Symptoms After Rest");
            story.Add("同伴腳本從值 3 推進，後續不適由對話處理。","The companion script advances from 3. The subsequent dialogue handles the symptoms.");
            story.Add("談到病況惡化","Discuss Worsening Symptoms");
            story.Add("實際吐露不適的對話檢查值 4。","The dialogue in which Jaheira actually describes her symptoms checks for 4.");
            story.Add("再次休息後準備談病況","Prepare Another Conversation About Symptoms After Rest");
            story.Add("同伴腳本可從值 5 推進這一段。","The companion script can advance this stage from 5.");
            story.Add("受咒期間記錄賈希拉死亡","Record Jaheira's Death While Cursed");
            story.Add("詛咒階段大於 0 且小於 8 時，世界腳本會另查死亡紀錄。","The world script checks her death record separately while the curse stage is above 0 and below 8.");
            story.Add("進入解除前的核對","Check the Conditions Before Lifting the Curse");
            story.Add("普羅耶對話有數條路徑寫入同值，信物與人物生死仍需查驗。","Several paths through Ployer's dialogue set the same value. Check the token and the characters' survival separately.");
            story.Add("談過解除詛咒","Discuss the Lifting of the Curse");
            story.Add("賈希拉的後續談話寫入收尾狀態。","Jaheira's follow-up conversation records the closing stage.");

            // BG2EE 14
            story.Add("賈希拉｜豎琴手召見與特明斯艾爾","Jaheira | The Harper Summons and Terminsel");
            story.Add("查短暫離隊、豎琴手基地的會面和兩次來訪。強盜挾持在此另列為可能的戀愛路線前置。","Check the temporary departure, meeting at the Harper Hold and two visits. The bandit hostage incident is a possible prerequisite on the romance path.");
            story.Add("休息時安排強盜登場","Schedule the Bandit Appearance During Rest");
            story.Add("強盜登場及如何脫困是獨立事件。","The bandit appearance and the escape are separate events.");
            story.Add("強盜事件收尾","Resolve the Bandit Incident");
            story.Add("腳本須查五名強盜死亡。此值也供一條豎琴手召見分支判斷。","The script checks that five bandits have died. One Harper summons branch also reads this value.");
            story.Add("安排傳令與短暫離隊","Arrange the Messenger and Temporary Departure");
            story.Add("同伴腳本結合名聲、劇情、感情狀態等條件安排召見。","The companion script uses reputation, quest and romance conditions to schedule the summons.");
            story.Add("等待賈希拉返回","Wait for Jaheira to Return");
            story.Add("召見進到等候交代的階段。","The summons advances to waiting for Jaheira to return and explain.");
            story.Add("休息後安排返回隊伍附近","Schedule Jaheira's Return Near the Party After Rest");
            story.Add("世界腳本另查返回計時。此值本身不能證明實際歸隊。","The world script also checks the return timer. Check the party roster separately to confirm she rejoined.");
            story.Add("通知去豎琴手基地","Learn Where to Go at the Harper Hold");
            story.Add("返回交談會說明召見地點。","On her return, Jaheira tells the party where she was summoned.");
            story.Add("基地內走向交戰","Start the Fight Inside the Harper Hold");
            story.Add("蓋佛瑞的對話可引發交戰，守衛的敵對行為由腳本繼續處理。","Galvarey's dialogue can start the fight. The guards' scripts handle their hostility.");
            story.Add("第一次來訪開始安排","Start Arranging Terminsel's First Visit");
            story.Add("這一段牽涉賈希拉另一次離隊與字條。","This stage involves another departure by Jaheira and a note.");
            story.Add("在豎琴手基地再談","Talk Again at the Harper Hold");
            story.Add("賈希拉在基地的重新會面推進來訪欄位。","Meeting Jaheira again at the Harper Hold advances the visit flag.");
            story.Add("第二次來訪已安排","Terminsel's Second Visit Is Scheduled");
            story.Add("後段來訪仍取決於事件分支與計時。","This later visit still depends on the event branch and timing.");
            story.Add("特明斯艾爾完成交付","Terminsel Completes the Handover");
            story.Add("此處確認送出物品的談話。柏納德也參考紀錄選擇後續話題。","This dialogue confirms that the item was given. Bernard also checks this record when choosing later topics.");

            // BG2EE 19
            story.Add("艾德溫｜耐色之卷與迪加丹","Edwin | The Nether Scroll and Degardan");
            story.Add("從尋卷的對話進度查到迪加丹再訪、解除變身或出賣艾德溫的分歧。","Track the search from the first conversation to Degardan's return, when the transformation may be reversed or Edwin may be turned in.");
            story.Add("艾德溫決定尋找耐色之卷","Edwin Decides to Find the Nether Scroll");
            story.Add("和墓地線索及後續遇敵分開記錄。","The graveyard lead and later encounter with enemies have separate records.");
            story.Add("說明卷軸埋在貴族之中","Learn That the Scroll Is Buried Among Nobles");
            story.Add("艾德溫補充尋找方向，這筆不代表持有卷軸。","Edwin gives a clue about where to look. Check inventory separately to confirm possession.");
            story.Add("回應迪加丹的初次交涉","Answer Degardan's First Approach");
            story.Add("談話開始下次到訪的計時。","The conversation starts the timer for the next visit.");
            story.Add("進入解除變身的對話","Start the Dialogue That Reverses the Transformation");
            story.Add("迪加丹在這一支施法。角色當前樣貌仍查人物資料。","Degardan casts the spell in this branch. Check Edwin's character record for his current appearance.");
            story.Add("艾德溫向迪加丹宣戰","Edwin Declares Hostilities Against Degardan");
            story.Add("戰鬥的結算與是否還能談話是另外的條件。","The fight outcome and further dialogue have separate checks.");
            story.Add("艾德溫指責隊伍出賣自己","Edwin Accuses the Party of Betraying Him");
            story.Add("迪加丹會讀取此旗標，再依死亡紀錄及能否交談判斷後續。","Degardan checks this flag, as well as the death record and whether dialogue can occur, before proceeding.");
            story.Add("迪加丹可開始談報酬","Degardan Can Discuss the Reward");
            story.Add("確認出賣和艾德溫的死亡才安排對話。真正給付仍在對話內執行。","The script schedules the dialogue after confirming the betrayal and Edwin's death. The actual reward is issued in dialogue.");

            // BG2EE 35
            story.Add("布林羅島｜見海盜首領與法術要塞","Brynnlaw | Meeting the Pirate Leader and Entering Spellhold");
            story.Add("辨別三種進門方式與要塞的劇情階段，逃出後再查哈瓦里安的奪船提案。","Compare three ways past the guard and the stages inside Spellhold. After escaping, check Saemon Havarian's plan to steal a ship.");
            story.Add("哈瓦里安宣告抵達海島","Saemon Announces Arrival on the Island");
            story.Add("登陸後仍須自己找到認識監禁所的聯絡人。","After landing, you still need to find a contact who knows the asylum.");
            story.Add("付費請守衛放行","Pay the Guard for Entry");
            story.Add("付款是其中一個找首領的入口。","Payment is one way to reach the leader.");
            story.Add("以哈瓦里安的名字取得放行","Use Saemon Havarian's Name to Get In");
            story.Add("守衛也可依此引介放行。","The guard can also admit the party on Saemon's recommendation.");
            story.Add("以高林引介取得放行","Use Golin's Introduction to Get In");
            story.Add("守衛從高林的線索認可來意。","The guard accepts Golin's lead as a reason to admit the party.");
            story.Add("首領拒絕協助救人","The Pirate Leader Refuses to Help Rescue Imoen");
            story.Add("是否能繼續接近要塞依另一路線判定。","An alternate route determines whether you can still approach Spellhold.");
            story.Add("開始監禁所的導覽","Start the Tour of the Asylum");
            story.Add("法術要塞已進入內部情節。","The story has moved inside Spellhold.");
            story.Add("甦醒後與艾瑞尼卡斯交談","Speak to Irenicus After Waking Up");
            story.Add("導覽和昏迷過場後開啟新談話。","A new conversation opens after the tour and blackout cutscene.");
            story.Add("艾瑞尼卡斯開始儀式","Irenicus Starts the Ritual");
            story.Add("善最的參與、轉場或背叛另有旗標。","Yoshimo's involvement, the transition and betrayal have separate flags.");
            story.Add("艾瑞尼卡斯離場，改由芭荻追獵","Irenicus Leaves and Bodhi Starts the Hunt");
            story.Add("進入追獵場景，化身另有階段。","The hunt begins here. The transformation has separate stages.");
            story.Add("工作人員同意協助","The Asylum Staff Agree to Help");
            story.Add("通過迷宮後的求援有獨立談話狀態。","The appeal for help after the maze has its own dialogue state.");
            story.Add("接受哈瓦里安的奪船提案","Accept Saemon Havarian's Plan to Steal a Ship");
            story.Add("需另去找號角。船上遭遇和轉入其他地方由後續腳本處理。","Find the horn separately. Later scripts handle the shipboard encounter and transition to another area.");

            story.Add("觀察者堡壘｜深淵魔王與奧德倫","Watcher's Keep | Demogorgon and Odren");
            story.Add("從最後封印查交易、反悔或交戰，以及地區封閉與對話結算。","Trace the final seal, the bargain, a change of heart or combat, and the closing scenes.");
            story.Add("奧德倫開啟圓頂大門","Odren opens the dome");
            story.Add("警戒騎士團的委託進到堡壘大門開啟過場。","The Knights of the Vigil quest reaches the gate scene.");
            story.Add("轉輪開啟最後封印","Turn the wheel to open the final seal");
            story.Add("底層輪盤可開往監牢的入口，之前要完成輪盤前置。","Meet the conditions for the wheel on the lowest level to open the prison entrance.");
            story.Add("同意誘使奧德倫進入監牢","Agree to lure Odren into the prison");
            story.Add("被囚者提出交易，要求隊伍對奧德倫說它已被消滅，引他進入監牢。","The prisoner proposes a deal. Tell Odren the prisoner is dead to lure him inside.");
            story.Add("反悔或拒絕交易","Back out or refuse the bargain");
            story.Add("反悔可選讀卷軸、要求對方現形，或試著自行離去，這些選擇各有結果。","Read the scroll, demand that the prisoner appear or try to leave. Each choice has different consequences.");
            story.Add("交由地區封閉監牢","Leave the sealing to the area script");
            story.Add("奧德倫告別後寫入，接著由區域邏輯處理封閉。","Odren's farewell sets this flag. The area script then handles the seal.");
            story.Add("赫姆封印已處理","Helm's seal processed");
            story.Add("指定儀式和奧德倫的封閉路線皆可寫入。若要確認深淵魔王生死，另查人物記錄。","Both a ritual and Odren's route can set this flag. Check Demogorgon's death record separately.");
            story.Add("奧德倫告別並結算經驗","Odren's farewell and experience award");
            story.Add("另一條告別分支同時執行 PLOT01D 經驗結算與寫入值 2。","An alternate farewell awards PLOT01D experience and sets this value to 2.");
            story.Add("監牢記下奧德倫的儀式","Prison registers Odren's ritual");
            story.Add("和囚禁者交談後，監牢偵測指定儀式才會留下這個記號。另查赫姆封印與出口。","After the conversation, the prison must detect the ritual. Check Helm's seal and the exit separately.");
            story.Add("深淵魔王首次警告","Demogorgon's first warning");
            story.Add("查到儀式已執行且尚未警告，魔王首次發出封路警告。同伴是否插話還看人物與章節。","After the ritual, Demogorgon warns about closing the way. Companion interjections depend on the speaker and chapter.");
            story.Add("首次警告後再談封路與提議","Discuss the way out and the offer again");
            story.Add("已聽警告再交談，答覆還可能保留或撤銷交易。數值 2 不能證明答應了條件。","After the warning, the reply may keep or cancel the deal. A value of 2 alone does not confirm acceptance.");
            story.Add("要求深淵魔王現形","Demand that Demogorgon appear");
            story.Add("對話呼叫現形法術並留下記號，尚未判定戰鬥結果。","The dialogue casts the revelation spell. Combat has yet to be resolved.");
            story.Add("監牢處理現形後的戰鬥","Prison handles combat after the revelation");
            story.Add("腳本檢查死亡旗標為 0 和現形旗標為 1，再處理戰場上的爪牙。不能由此推斷當前生死。","The script checks for death flag 0 and revelation flag 1 before handling the minions. This does not establish whether Demogorgon is still alive.");
            story.Add("監牢記下深淵魔王死亡","Prison records Demogorgon's death");
            story.Add("地區腳本確認死亡後寫入。交易、儀式和死亡各有記錄。","The area script records the death separately from the deal and the ritual.");
            story.Add("堡壘外區也能登記死亡","The exterior can also record a death");
            story.Add("另一個地區也會更新同一個死亡記號。只看數字不能判定在哪裡交戰。","A second area updates the same flag. The number alone cannot identify the battle site.");
            story.Add("守望者堡壘｜被禁錮者的死亡紀錄","Watcher's Keep | Death of the Imprisoned One");
            story.Add("地區腳本在確認戰鬥中的被禁錮者死亡後設為 1，再依該值安排出口和其他結算。死亡、與守護者交易和重新封印各有條件。","After the area confirms the prisoner's death, this flag controls the exit and other outcomes. The bargain and the seal have separate requirements.");
            story.Add("未標記被禁錮者死亡","No death recorded for the prisoner");
            story.Add("已標記被禁錮者死亡","Death recorded for the prisoner");
            story.Add("守望者堡壘｜被禁錮者的警告與提議","Watcher's Keep | The prisoner's warning and offer");
            story.Add("被禁錮者在通路遭封鎖後可再次對話提出交易。警告和交易對話各有旗標，其結果、出口及死亡由其他腳本判斷。","After the passage closes, talk to the prisoner again about a deal. Check the agreement, exit and death separately.");
            story.Add("未談過被禁錮者的警告","No warning discussed");
            story.Add("已聽第一次警告","First warning heard");
            story.Add("已聽封路後的提議","Offer heard after the passage closed");
            story.Add("守望者堡壘｜被禁錮者現形的旗標","Watcher's Keep | The prisoner appears");
            story.Add("被禁錮者的對話在呼叫現形法術時寫入 1。地區腳本檢查此值，決定召喚爪牙等後續行動。封印、警告和死亡另有條件。","The dialogue sets 1 when casting the revelation spell. The area uses this flag to summon minions. Check the seal, warnings and death separately.");
            story.Add("未標記被禁錮者現形","Appearance not recorded");
            story.Add("已標記被禁錮者現形","Appearance recorded");
            story.Add("觀察者堡壘｜奧德倫與警戒騎士團的委託","Watcher's Keep | Odren and the Knights of the Vigil");
            story.Add("接受委託後，奧德倫先安排登頂的過場，再在入口對話中開啟圓頂大門。最底層的封印、放逐儀式和深淵魔王的行動各查對應欄位。","After you accept, Odren arranges the ascent, then opens the dome during the entrance conversation. Check the final seal, banishment and Demogorgon's actions separately.");
            story.Add("未接受警戒騎士團的委託","Commission not accepted");
            story.Add("已安排登上堡壘頂部","Ascent to the roof arranged");
            story.Add("進入奧德倫開啟圓頂大門的過場","Dome opening scene started");
            story.Add("觀察者堡壘｜轉動輪盤開啟最後封印","Watcher's Keep | Open the final seal with the wheel");
            story.Add("底層區域完成前置後設為 1，轉動輪盤後推進為 2，並處理通往監牢的入口。赫姆儀式與戰鬥結算各有條件。","The lowest level sets 1 once the prerequisites are met. Turning the wheel sets 2 and opens the prison route. Helm's ritual and combat have separate checks.");
            story.Add("輪盤尚未獲准打開最後封印","Wheel not ready to open the final seal");
            story.Add("輪盤可開啟最後封印","Wheel ready to open the final seal");
            story.Add("已進入轉動輪盤開啟封印的分支","Wheel turning sequence started");
            story.Add("觀察者堡壘｜深淵魔王提出的交易","Watcher's Keep | Demogorgon's bargain");
            story.Add("答應囚禁奧德倫的交易時設為 1，拒絕或改變主意時可清回 0。奧德倫對話也用此值。是否完成被囚者要求的儀式、是否發生戰鬥均有獨立條件。","Accepting the deal to imprison Odren sets 1. Refusal or a change of heart can clear it to 0. Odren also checks this flag. Check the ritual and combat separately.");
            story.Add("未保留深淵魔王的交易","No active bargain with Demogorgon");
            story.Add("接受將奧德倫引入監牢的交易","Agreed to lure Odren into the prison");
            story.Add("觀察者堡壘｜替囚禁者執行的儀式","Watcher's Keep | Ritual for the prisoner");
            story.Add("監牢腳本在與深淵魔王交談且偵測指定儀式後設為 1，奧德倫和深淵魔王的後續對話會引用。赫姆的封印儀式和魔王死亡各自判斷。","The prison sets 1 after the conversation and detection of the ritual. Later dialogue with Odren and Demogorgon checks this value. Helm's seal and death are separate.");
            story.Add("未記錄囚禁者的儀式","Prisoner's ritual not recorded");
            story.Add("已記錄囚禁者的儀式","Prisoner's ritual recorded");
            story.Add("觀察者堡壘｜奧德倫告別與封閉監牢","Watcher's Keep | Odren's farewell and closing the prison");
            story.Add("奧德倫的離場對話有兩條結算路徑。值 1 可讓堡壘區域接手封閉監牢，值 2 由直接結算經驗的對話分支設定。","One farewell sets 1 to let the area close the prison. The other sets 2 and grants experience during the conversation.");
            story.Add("未記錄奧德倫的離場結算","No departure recorded for Odren");
            story.Add("已進入交由地區封閉監牢的分支","Area to close the prison");
            story.Add("已進入在告別對話直接結算的分支","Settlement during the farewell");
            story.Add("觀察者堡壘｜赫姆封印已由地區腳本處理","Watcher's Keep | Area processed Helm's seal");
            story.Add("堡壘區域在指定儀式或奧德倫的封閉路徑下設為 1，後續地區據此停用部分通道和遭遇。用死亡紀錄另查封印前後的深淵魔王。","The ritual or Odren's closure can set 1. Later areas disable some passages and encounters. Check Demogorgon's death record separately.");
            story.Add("未標記赫姆封印已處理","Helm's seal not recorded");
            story.Add("已記錄赫姆封印的場景結算","Helm's sealing scene recorded");
            story.Add("村長依行刑或死亡旗標轉入善後","Mayor responds to the execution or death flag");
            story.Add("查 AMASANADEAD，另核對亞珊娜的死亡計數。","Check AMASANADEAD and verify Asana's death count separately.");
            story.Add("村長求援後得知死訊","Mayor learns of the death after asking for help");
            story.Add("村長在求援後查亞珊娜死亡，向他核對哀悼對話。","The mayor checks Asana's death after requesting help. Check his response.");
            story.Add("奧德倫安排登頂","Odren Arranges the Ascent");
            story.Add("已接下委託。登頂後與奧德倫交談，核對圓頂入口。","The job is accepted. Speak to Odren on the roof about the dome entrance.");
            story.Add("最後封印的輪盤已可操作","The Wheel of the Final Seal Is Ready");
            story.Add("到堡壘底層找輪盤，轉動後才會開啟封印。","Find the wheel on the lowest level of the keep and turn it to open the seal.");
            story.Add("與哈瓦里安談妥奪船","Arrange the Theft with Saemon");
            story.Add("奪船安排已記錄，核對號角和碼頭的後續。","The plan is recorded. Check the horn and the docks.");
            story.Add("進入海上過場","The Voyage Begins");
            story.Add("船員與過場腳本均可登記此階段，無法推定實際入口。","The sailor and cutscene scripts can both set this stage. The route is unknown.");
            story.Add("船員準備離場","The Sailors Prepare to Leave");
            story.Add("核對船員離場及海上遭遇後的轉場。","Check for the sailors leaving and the transition after the encounter at sea.");
            story.Add("海上遭遇後開始轉場","Transition After the Encounter at Sea");
            story.Add("已進入轉場，抵達下一區需另查隊伍位置。","The transition has started. Check the party location to verify arrival.");

            // BG2EE 59
            story.Add("艾黎｜戀愛資格與關係","Aerie | Romance Eligibility and Relationship");
            story.Add("先查艾黎是否通過資格判定，再比對招募及同伴對話如何改變這段關係。","Check Aerie's eligibility first, then compare how recruitment and party dialogue change the relationship.");
            story.Add("資格尚未標記","Eligibility Still Unmarked");
            story.Add("招募對話會區分資格尚未標記的情況。值 0 也可能只是還沒判定。","Recruitment dialogue distinguishes cases where eligibility is unmarked. A value of 0 can mean the check has yet to occur.");
            story.Add("艾黎通過戀愛資格判定","Aerie's Romance Eligibility Check Passes");
            story.Add("世界腳本在主角符合條件時設值，實際是否進入戀愛線要查招募及後續對話。","The world script sets this when the protagonist qualifies. Check recruitment and later dialogue to see whether the romance actually starts.");
            story.Add("招募對話啟動艾黎的戀愛線","Aerie's Recruitment Dialogue Starts the Romance");
            story.Add("招募的一支會寫入關係發展值。後續仍取決於是否同行、個人對話進度及其他戀愛線。","One recruitment branch sets the relationship to developing. Later talks still depend on party presence, personal dialogue and other romances.");
            story.Add("確認與艾黎的關係","Confirm the Relationship with Aerie");
            story.Add("艾黎的同伴對話可將關係標為已確認。","Aerie's party dialogue can mark the relationship as confirmed.");
            story.Add("與艾黎的戀愛線中止","Aerie's Romance Ends");
            story.Add("部分談話會中止這段關係。海爾達利與艾黎的感情事件有自己的紀錄。","Some conversations end the relationship. The romance between Haer'Dalis and Aerie has its own records.");

            // BG2EE 60
            story.Add("賈希拉｜戀愛資格與豎琴手事件","Jaheira | Romance Eligibility and Harper Events");
            story.Add("查看賈希拉的戀愛資格與關係變化。召見、劫持與離隊另見豎琴手流程。","Check Jaheira's eligibility and changes in the relationship. The Harper path covers the summons, hostage incident and departures separately.");
            story.Add("資格未標記時的對話","Dialogue While Eligibility Is Unmarked");
            story.Add("同伴對話讀取未標記的情況，不能單憑此值認定主角已被判定不符。","Party dialogue checks for the unmarked state. This value alone leaves the protagonist's eligibility undecided.");
            story.Add("賈希拉通過戀愛資格判定","Jaheira's Romance Eligibility Check Passes");
            story.Add("世界腳本記下資格；人物腳本另比對合適的對話時機。","The world script records eligibility. Jaheira's own script checks for an opportunity to talk.");
            story.Add("安排賈希拉的感情發展","Arrange the Start of Jaheira's Romance");
            story.Add("人物腳本可啟動戀愛線。豎琴手事件與個人對話可能影響後續。","Jaheira's character script can start the romance. Harper events and personal dialogue can affect what happens next.");
            story.Add("與賈希拉確認關係","Confirm the Relationship with Jaheira");
            story.Add("同伴談話可寫入明確關係。相關場景進度仍由各自的事件欄位記錄。","Party dialogue can confirm the relationship. The related scenes track progress in their own event variables.");
            story.Add("與賈希拉的戀愛線中止","Jaheira's Romance Ends");
            story.Add("同伴對話可以關閉這條感情線。","Party dialogue can end the relationship.");

            // BG2EE 61
            story.Add("維康妮亞｜暫別、名聲與戀愛","Viconia | Parting Ways, Reputation and Romance");
            story.Add("查墓園再會、隊伍名聲的在隊紀錄，以及各自獨立的戀愛資格與關係。","Check the reunion in the Graveyard, the joining record that affects party reputation, and the separate romance eligibility and relationship flags.");
            story.Add("初遇後暫別，轉往墓園","Part Ways After the First Meeting and Go to the Graveyard");
            story.Add("初次見面選擇暫不同行的一支會安排維康妮亞去墓園，重逢時仍會檢查隊伍狀態。","One first-meeting branch sends Viconia to the Graveyard after declining recruitment. The reunion still checks party status.");
            story.Add("加入時更新名聲相關紀錄","Update the Reputation Record on Joining");
            story.Add("世界腳本識別實際加入後設值，並處理隊伍名聲。","The world script detects that Viconia joined, sets the flag and handles party reputation.");
            story.Add("離隊時清除在隊紀錄","Clear the Party Record on Leaving");
            story.Add("符合離隊分支的條件時，世界腳本清除此旗標並調整名聲。當前是否同行應查隊伍。","When the departure conditions are met, the world script clears this flag and adjusts reputation. Check whether Viconia is still in the roster.");
            story.Add("維康妮亞通過戀愛資格判定","Viconia's Romance Eligibility Check Passes");
            story.Add("世界腳本記下主角符合的結果。初遇與墓園的招募對話會讀取資格。","The world script records that the protagonist qualifies. The first encounter and Graveyard recruitment dialogue read this flag.");
            story.Add("招募對話啟動維康妮亞的戀愛線","Viconia's Recruitment Dialogue Starts the Romance");
            story.Add("符合條件的招募回應會寫入這一階段，對話與計時仍有自己的欄位。","A qualifying recruitment reply sets this stage. Dialogue and timers use their own variables.");
            story.Add("與維康妮亞確認關係","Confirm the Relationship with Viconia");
            story.Add("同伴談話可把戀愛線推進到已確認關係。","Party dialogue can advance the romance to confirmed.");
            story.Add("與維康妮亞的戀愛線中止","Viconia's Romance Ends");
            story.Add("可在談話中中止，與凱東交戰另有自己的事件紀錄。","Dialogue can end the romance. Her fight with Keldorn has its own event record.");

            // BG2EE 62
            story.Add("阿諾門｜受審前後的戀愛對話","Anomen | Romance Before and After the Trial");
            story.Add("查主角資格及戀愛關係，談話還會依騎士團的受封與落選結果分歧。","Check the protagonist's eligibility and the romance status. Conversations also branch according to whether the Order knighted or rejected Anomen.");
            story.Add("招募時資格未標記","Eligibility Unmarked at Recruitment");
            story.Add("招募有資格未標記的分支；世界腳本也可能尚未作過判定。","Recruitment has a branch for unmarked eligibility. The world script may still have to make the check.");
            story.Add("阿諾門通過戀愛資格判定","Anomen's Romance Eligibility Check Passes");
            story.Add("世界腳本可先標記資格，騎士團的審判仍是另一件事。","The world script can mark eligibility in advance. The Order's trial is a separate event.");
            story.Add("招募對話啟動阿諾門的戀愛線","Anomen's Recruitment Dialogue Starts the Romance");
            story.Add("招募的其中一支寫入關係發展值。","One recruitment branch sets the relationship to developing.");
            story.Add("與阿諾門確認關係","Confirm the Relationship with Anomen");
            story.Add("這筆是感情紀錄。查個人對話可另比對受封或落選的條件。","This records the relationship. Check personal dialogue separately for the knighting or rejection conditions.");
            story.Add("與阿諾門的戀愛線中止","Anomen's Romance Ends");
            story.Add("同伴對話有中止這段關係的路徑。受封後尋仇逾時也有自己的中止分支。","Party dialogue can end the relationship. Missing the revenge deadline after knighting has its own ending branch.");

            // BG2EE 63
            story.Add("海爾達利與艾黎｜兩位同伴的感情","Haer'Dalis and Aerie | A Romance Between Companions");
            story.Add("從海爾達利的對話安排查兩人的表態、分開及艾黎態度變化。","Follow Haer'Dalis's dialogue to see how they express their feelings, part ways and how Aerie's attitude changes.");
            story.Add("開始安排兩位同伴的感情對話","Schedule the Companions' First Romance Talk");
            story.Add("兩人是否同行仍要符合條件。腳本也會確認艾黎與主角尚未確認關係，並檢查感情衝突。","Both companions must meet the party requirements. The script also checks that Aerie and the protagonist have yet to confirm their relationship and checks for conflicts.");
            story.Add("兩人的對話走向確認心意","The Two Companions Confirm Their Feelings");
            story.Add("海爾達利的談話在這一路徑更新兩人關係。","Haer'Dalis's dialogue updates their relationship on this path.");
            story.Add("兩人的感情線被中止","The Companions' Romance Ends");
            story.Add("艾黎的同伴對話也可停止這段關係。","Aerie's party dialogue can also end the relationship.");
            story.Add("艾黎在感情事件後改變態度","Aerie's Attitude Changes After the Romance Event");
            story.Add("艾黎在其中一支另寫態度旗標，請與兩人感情進度分開判讀。","One branch sets a separate flag for Aerie's attitude. Check the romance progress independently.");

            // BG2EE 64
            story.Add("明斯克與艾黎｜守護的約定","Minsc and Aerie | A Promise of Protection");
            story.Add("查明斯克是否已認艾黎為守護對象，以及艾黎後續如何回應。","Check whether Minsc has taken Aerie under his protection and how she responds afterward.");
            story.Add("尚未記下新守護對象","No New Witch Recorded");
            story.Add("明斯克的同伴對話會檢查決定是否已記錄。","Minsc's party dialogue checks whether the decision has been recorded.");
            story.Add("明斯克認艾黎為要守護的女巫","Minsc Names Aerie as the Witch He Will Protect");
            story.Add("明斯克的談話確立這份守護約定。後續還會檢查隊伍和人物狀態。","Minsc's dialogue establishes the promise. Later dialogue also checks the party and character conditions.");
            story.Add("艾黎接續守護約定的對話","Aerie Responds to the Promise");
            story.Add("艾黎的對話按約定是否存在分支。她是否仍在隊請另查名單。","Aerie's dialogue branches based on whether the promise exists. Check the party roster for her current membership.");

            // BG2EE 65
            story.Add("涅拉｜一代回憶與二代重逢","Neera | Memories of the First Game and Reunion in the Sequel");
            story.Add("把一代戀愛條件與二代重逢的安排、可談及已回應分開查閱。","Check the first game's romance conditions separately from scheduling, unlocking and answering the reunion dialogue in the sequel.");
            story.Add("一代戀愛紀錄符合延續條件","The First Game's Romance Qualifies for Continuation");
            story.Add("涅拉在二代戀愛未啟動且人物條件符合時查一代值 3。","Neera checks for 3 from the first game if her sequel romance has yet to start and the character conditions are met.");
            story.Add("安排沿用一代戀愛的開場對話","Schedule the Opening Talk That Continues the First Romance");
            story.Add("符合時，腳本同步啟動二代戀愛和計時，另外標記這段重逢對話。","When the requirements are met, the script starts the sequel romance and its timer and marks the reunion conversation separately.");
            story.Add("重逢交談條件已就緒","The Reunion Dialogue Is Ready");
            story.Add("人物腳本在計時和場景條件符合後推進。值 2 由同伴對話讀取。","Neera's script advances when its timing and location requirements are met. Party dialogue checks for 2.");
            story.Add("已回應涅拉的重逢談話","Neera's Reunion Dialogue Has Been Answered");
            story.Add("回應後寫入完成值。二代關係是否確認，仍須看戀愛狀態。","The reply sets the completion value. Check the sequel's romance state to see whether the relationship is confirmed.");

            // BG2EE 66
            story.Add("涅拉｜安姆關係與避難所話題","Neera | Romance in Amn and the Hidden Refuge");
            story.Add("二代戀愛的整體狀態和談話進度分開查。這裡列出幾個與旅途和避難所有關的對話入口。","Check the sequel's overall romance state separately from individual talks. These are several dialogue paths about traveling together and the Hidden Refuge.");
            story.Add("在安姆開始發展關係","Start Developing the Relationship in Amn");
            story.Add("初始化有前作回憶與二代開始的路徑。","The opening can draw on memories from the first game or begin in the sequel.");
            story.Add("與涅拉確認關係","Confirm the Relationship with Neera");
            story.Add("確認關係由二代對話寫入。","The sequel's dialogue records a confirmed relationship.");
            story.Add("與涅拉的戀愛線中止","Neera's Romance Ends");
            story.Add("對話可以中止感情線。","Dialogue can end the romance.");
            story.Add("涅拉問主角如何來到安姆","Neera Asks How the Protagonist Came to Amn");
            story.Add("涅拉問起主角被艾瑞尼卡斯綁架的經過。三個答覆都會增加對話計數，並再次開始計時。","Neera asks about Irenicus abducting the protagonist. All three replies increase the talk counter and restart the timer.");
            story.Add("談涅拉與特拉娜的友情","Discuss Neera's Friendship with Telana");
            story.Add("這次談話著眼於友人，玩家對避難所的任務進度另查。","This conversation focuses on her friend. Check the Hidden Refuge quest for the party's progress there.");
            story.Add("談避難所事件","Discuss the Events at the Hidden Refuge");
            story.Add("對話欄位是這個話題的條件之一，是否可聊還需比對角色及場景。","The talk variable is one requirement for this topic. Also check the character and location conditions.");

            // BG2EE 67
            story.Add("拉薩德｜一代戀愛的重逢","Rasaad | Reunion After the First Game's Romance");
            story.Add("先比對一代戀愛的重逢措辭，再查二代開場談話的安排和回應。","Compare how the first game's romance changes the reunion, then check how the sequel schedules and records the opening conversation.");
            story.Add("重逢時查一代的戀愛紀錄","Check the First Game's Romance Record at the Reunion");
            story.Add("拉薩德的招募對話可依前作紀錄選擇重逢措辭。","Rasaad's recruitment dialogue can select reunion lines based on the first game's record.");
            story.Add("安排一代戀愛後的開場對話","Schedule the Opening Talk After the First Game's Romance");
            story.Add("人物腳本也會讀取前作值 3。二代戀愛尚未開始且人物條件符合時，安排對話與計時。","Rasaad's script also checks for 3 from the first game. If the sequel romance has yet to start and character requirements are met, it schedules the dialogue and starts the timer.");
            story.Add("開場對話可檢查的階段","The Opening Talk Is Ready for Dialogue");
            story.Add("等腳本依計時推進後，這個值才會符合重逢交談的對話條件。","After the script advances according to the timer, this value meets the reunion dialogue condition.");
            story.Add("已回應拉薩德的開場談話","Rasaad's Opening Conversation Has Been Answered");
            story.Add("對話記下已回答。二代戀愛進展另有紀錄。","The dialogue records your reply. The sequel tracks further romance progress separately.");

            // BG2EE 68
            story.Add("拉薩德｜感情進展與傾訴","Rasaad | Romance Progress and Personal Talks");
            story.Add("查看安姆的戀愛階段，並用談話計數找主角的改變、加姆茲與表露感情的話題。","Check the romance status in Amn, then use the talk counter to find conversations about the protagonist's changes, Gamaz and Rasaad's feelings.");
            story.Add("啟動拉薩德的二代戀愛","Start Rasaad's Romance in the Sequel");
            story.Add("人物腳本依前作紀錄等條件安排起始對話。","The character script checks conditions including the first game's record when scheduling the opening talk.");
            story.Add("與拉薩德確認關係","Confirm the Relationship with Rasaad");
            story.Add("確認關係在二代同伴對話內寫入。","The sequel's party dialogue records the confirmed relationship.");
            story.Add("與拉薩德的戀愛線中止","Rasaad's Romance Ends");
            story.Add("部分談話可停止戀愛進展。","Some conversations can end the romance.");
            story.Add("談主角來到安姆後的改變","Discuss How the Protagonist Has Changed Since Coming to Amn");
            story.Add("安姆的首段代表話題之一。實際觸發還受計時及在隊狀態影響。","This is one of the first topics in Amn. It still depends on the timer and Rasaad's presence in the party.");
            story.Add("談加姆茲與重返阿斯卡特拉","Discuss Gamaz and Returning to Athkatla");
            story.Add("同伴談話在這個計數可提到加姆茲。雙聖真理的任務進度另查。","Party dialogue can bring up Gamaz at this counter value. Check the Twofold Truth quest separately.");
            story.Add("拉薩德表達感情的話題","Hear Rasaad Express His Feelings");
            story.Add("對話計數能幫忙定位表露感情的談話，關係結果另查。","The talk counter helps locate the conversation in which Rasaad expresses his feelings. Check the relationship outcome separately.");

            // BG2EE 69
            story.Add("多恩｜一代的熟識與安姆的感情","Dorn | A Familiar Face from the First Game and Romance in Amn");
            story.Add("從前作已熟識的判定，對照安姆的戀愛旗標與庇護者話題。","Compare the first game's recognition check with the romance flags in Amn and the conversation about Dorn's patron.");
            story.Add("多恩辨認一代的熟識紀錄","Dorn Recognizes the Protagonist from the First Game");
            story.Add("二代在尚未完成匯入判定時可以用前作值記下熟識。","While the import check is pending, the sequel can use the first game's value to record that Dorn already knows the protagonist.");
            story.Add("開始多恩的二代戀愛","Start Dorn's Romance in the Sequel");
            story.Add("多恩的腳本依自己的角色條件啟動關係。熟識和戀愛各有判斷。","Dorn's script starts the relationship when his character requirements are met. Recognition and romance have separate checks.");
            story.Add("與多恩確認關係","Confirm the Relationship with Dorn");
            story.Add("確認之後，人物腳本可能在條件符合時中止與其他同伴的戀愛線。","Once confirmed, his script can end romances with other companions when the relevant conditions are met.");
            story.Add("與多恩的戀愛線中止","Dorn's Romance Ends");
            story.Add("多恩的談話可停止目前的感情線。","Dorn's dialogue can end the current relationship.");
            story.Add("談在安姆重逢","Talk About Reuniting in Amn");
            story.Add("多恩的重逢話題有自己的計數。","Dorn's reunion topic has its own talk counter.");
            story.Add("詢問彼此感受","Ask About Each Other's Feelings");
            story.Add("感受話題可以查這個數值，仍須比對在隊、時間與對話條件。","This value helps find the conversation about feelings. Party presence, timing and dialogue conditions still apply.");
            story.Add("談擺脫庇護者的束縛","Talk About Breaking Free from Dorn's Patron");
            story.Add("感情談話可提到庇護者；受託、追蹤目標及遭遇進度另有欄位。","The romance dialogue can mention the patron. Accepting jobs, tracking targets and encounters use separate variables.");

            // BG2EE 70
            story.Add("多恩｜騎士團、特普芬與庇護者","Dorn | The Order, Terpfen and the Patrons");
            story.Add("查初遇拒絕或受託，及商貿集會、庇護者和後續遭遇的進展。","Check the refusal or acceptance at the first meeting, then follow progress at the merchant gathering, with the patrons and in later encounters.");
            story.Add("初遇尚未接受委託","The First Meeting Before Accepting the Job");
            story.Add("多恩首次提出庇護者差事時會檢查尚未接受。","Dorn checks that the job is still pending when he first offers the patron's assignment.");
            story.Add("初次交談走向敵對","The First Conversation Turns Hostile");
            story.Add("初遇對話可寫入敵對值。稍後的談話也可能寫入同值。","The first conversation can set the hostility value. A later conversation can also set it.");
            story.Add("接下對付博拉德的差事","Accept the Job Against Bollard");
            story.Add("同意合作後，庇護者的首件差事有了紀錄。","Agreeing to work with Dorn records the patron's first assignment.");
            story.Add("接到涉及特普芬的新任務","Receive the New Assignment Involving Terpfen");
            story.Add("多恩的隊內談話會寫入這一階段，之後可向特爾溫尋線索。","Dorn's party dialogue sets this stage. You can then ask Telwyn for a lead.");
            story.Add("取得前往商貿集會的線索","Get the Lead to the Merchant Gathering");
            story.Add("特爾溫的對話可從尋找特普芬階段推進，另有多恩腳本寫入同值的路徑。","Telwyn's dialogue can advance the quest from searching for Terpfen. Dorn's script has another path to the same value.");
            story.Add("商貿集會後的下一階段","Advance After the Merchant Gathering");
            story.Add("區域腳本檢查值 3 與特普芬的死亡紀錄等條件，再推進庇護者差事。","The area script checks for 3, Terpfen's death record and other conditions before advancing the patron's assignment.");
            story.Add("後續遭遇進入地區安排","The Area Schedules the Follow-up Encounter");
            story.Add("區域自上一階段安排遭遇時亦清除隨機遭遇欄位。後續談判仍須在場景觸發。","The area clears the random encounter variable while scheduling this encounter from the previous stage. Later negotiations still have to occur in the scene.");

            // BG2EE 71
            story.Add("赫克塞特｜安姆的戀愛對話","Hexxat | Romance Talks in Amn");
            story.Add("比對關係狀態和安姆的談話計數，以便查找伴侶話題。","Compare the relationship state with the talk counter in Amn to locate romance topics.");
            story.Add("開始發展安姆的戀愛關係","Start Developing the Romance in Amn");
            story.Add("角色腳本可安排初次戀愛對話。","The character script can schedule the first romance talk.");
            story.Add("與赫克塞特確認關係","Confirm the Relationship with Hexxat");
            story.Add("安姆的同伴對話寫入確認關係的結果。","Party dialogue in Amn records the confirmed relationship.");
            story.Add("與赫克塞特的戀愛線中止","Hexxat's Romance Ends");
            story.Add("同伴談話可以中止這段關係，單看談話次數無法判定結果。","Party dialogue can end the relationship. The talk count alone leaves the outcome unknown.");
            story.Add("問為何來到阿斯卡特拉","Ask Why the Protagonist Came to Athkatla");
            story.Add("赫克塞特依對話計數等條件詢問主角來城裡的原因。","Hexxat checks the talk counter and other conditions before asking why the protagonist came to the city.");
            story.Add("談主角心中的陰暗","Discuss the Darkness Within the Protagonist");
            story.Add("安姆的對話計數可導向這個話題。","The talk counter in Amn can lead to this topic.");
            story.Add("談如何確認這段關係","Discuss Confirming the Relationship");
            story.Add("這是帶出關係問題的對話入口，回應才決定談話結果。","This opens the conversation about the relationship. The reply determines the outcome.");

            // BG2EE 73
            story.Add("芭荻｜被擄戀人的墓室救援","Bodhi | Rescuing the Abducted Lover from the Crypt");
            story.Add("從個別擄人過場跟到墓室、祭壇及重逢。四名同伴各有獨立階段，並共享芭荻擄人的事件紀錄。","Follow each abduction cutscene through the crypt, altar and reunion. Each of the four companions has separate stages and shares Bodhi's abduction record.");
            story.Add("芭荻擄走戀人的共同紀錄","Shared Record of Bodhi Abducting a Lover");
            story.Add("吸血鬼事件腳本遇到任一戀人進入被擄階段時，另寫同一個紀錄。請用下列個人分支辨認被擄者。","When any lover enters the abducted stage, the vampire event script sets the same shared flag. Check the companion branches below to identify who was taken.");
            story.Add("芭荻在過場擄走艾黎","Bodhi Abducts Aerie in the Cutscene");
            story.Add("個人的擄人過場記入這一階段，共用紀錄另外更新。","The companion's abduction cutscene records this stage. The shared flag is updated separately.");
            story.Add("墓室安排艾黎的吸血鬼版本","The Crypt Spawns Vampire Aerie");
            story.Add("墓室腳本讀取相符的擄人旗標，並安排該名戀人的吸血鬼版本。","The crypt script reads the corresponding abduction flag and spawns the lover's vampire form.");
            story.Add("吸血鬼版本的艾黎死亡","Vampire Aerie Dies");
            story.Add("死亡由吸血鬼版本的角色腳本記錄，遺體仍須查遊戲物件。","The character script for the vampire form records the death. Check the game object for the body separately.");
            story.Add("祭壇淨化艾黎","Cleanse Aerie at the Altar");
            story.Add("祭壇腳本查個別吸血鬼的死亡階段，並在符合淨化條件時推進。","The altar script checks the death stage for that vampire and advances it when the cleansing conditions are met.");
            story.Add("艾黎準備重逢談話","Aerie Prepares for the Reunion Talk");
            story.Add("原本的角色腳本接手淨化階段，安排重逢對話。","The original character script takes over after the cleansing stage and schedules the reunion dialogue.");
            story.Add("回應艾黎的重逢談話","Answer Aerie's Reunion Talk");
            story.Add("交談後寫下救援收尾。是否真的歸隊仍查隊伍名單。","The conversation records the end of the rescue. Check the party roster to confirm the companion rejoined.");
            story.Add("芭荻在過場擄走阿諾門","Bodhi Abducts Anomen in the Cutscene");
            story.Add("墓室安排阿諾門的吸血鬼版本","The Crypt Spawns Vampire Anomen");
            story.Add("吸血鬼版本的阿諾門死亡","Vampire Anomen Dies");
            story.Add("祭壇淨化阿諾門","Cleanse Anomen at the Altar");
            story.Add("阿諾門準備重逢談話","Anomen Prepares for the Reunion Talk");
            story.Add("回應阿諾門的重逢談話","Answer Anomen's Reunion Talk");
            story.Add("芭荻在過場擄走賈希拉","Bodhi Abducts Jaheira in the Cutscene");
            story.Add("墓室安排賈希拉的吸血鬼版本","The Crypt Spawns Vampire Jaheira");
            story.Add("吸血鬼版本的賈希拉死亡","Vampire Jaheira Dies");
            story.Add("祭壇淨化賈希拉","Cleanse Jaheira at the Altar");
            story.Add("賈希拉準備重逢談話","Jaheira Prepares for the Reunion Talk");
            story.Add("回應賈希拉的重逢談話","Answer Jaheira's Reunion Talk");
            story.Add("芭荻在過場擄走維康妮亞","Bodhi Abducts Viconia in the Cutscene");
            story.Add("墓室安排維康妮亞的吸血鬼版本","The Crypt Spawns Vampire Viconia");
            story.Add("吸血鬼版本的維康妮亞死亡","Vampire Viconia Dies");
            story.Add("祭壇淨化維康妮亞","Cleanse Viconia at the Altar");
            story.Add("維康妮亞準備重逢談話","Viconia Prepares for the Reunion Talk");
            story.Add("回應維康妮亞的重逢談話","Answer Viconia's Reunion Talk");

            // BG2EE 101
            story.Add("地獄終局｜五滴巴爾之淚與艾瑞尼卡斯決戰","Finding Irenicus in Hell | The Five Tears of Bhaal and the Final Battle");
            story.Add("先查交門的共用計數與開戰過場，再查終戰生命值門檻與結束過場。","Check the shared submission count and opening cutscene, then check the health threshold and closing cutscene.");
            story.Add("地獄區域查交付計數達五","The Hell Area Checks for Five Tears Submitted");
            story.Add("值 5 是區域讀取的開場門檻。每一淚滴的使用須回看實際提交紀錄。","The area reads 5 as the opening threshold. Check the actual submissions to see which Tears were used.");
            story.Add("召來艾瑞尼卡斯的過場","The Cutscene Summons Irenicus");
            story.Add("過場把共用計數推進至 6，和戰鬥結束階段不同。","The cutscene advances the shared count to 6. The end of the fight has its own stage.");
            story.Add("艾瑞尼卡斯符合終戰的生命值門檻","Irenicus Reaches the Final Battle's Health Threshold");
            story.Add("終局敵人的腳本寫入 1，還須等待區域安排片尾。","The final enemy's script sets 1. The area still has to schedule the ending.");
            story.Add("地獄區域安排結束過場","The Hell Area Starts the Closing Cutscene");
            story.Add("地獄主區查到值 1 後進入收尾過場。人物死亡計數另外保存。","The main area in Hell starts the closing cutscene after detecting 1. Character death counts are stored separately.");

            // BG2EE 129
            story.Add("巴爾王座｜沙洛佛克的復活提案","Throne of Bhaal | Sarevok's Proposal for Resurrection");
            story.Add("初到袖珍位面，可由主角或愛蒙提供靈魂，兩條過場共用復活旗標。","On arriving in the Pocket Plane, the protagonist or Imoen can offer part of their soul. Both cutscenes share the resurrection flag.");
            story.Add("初次回答沙洛佛克","Answer Sarevok for the First Time");
            story.Add("主角初次回覆後記錄會面。聽完提案與啟動過場仍各有條件。","The protagonist's first reply records the meeting. Hearing the proposal and starting a cutscene each have separate conditions.");
            story.Add("聽完復活提案","Hear the Proposal for Resurrection");
            story.Add("沙洛佛克說明要藉巴爾之子的靈魂復活，隊伍可延後決定。","Sarevok explains that he needs part of a Bhaalspawn's soul to return to life. The party can put off the decision.");
            story.Add("愛蒙提出替代方案","Imoen Offers an Alternative");
            story.Add("可用愛蒙替代時，對話會確認她在隊且未死亡，再讓她表態。","When Imoen can take the protagonist's place, the dialogue checks that she is in the party and alive before she offers.");
            story.Add("愛蒙啟動復活過場","Imoen Starts the Resurrection Cutscene");
            story.Add("狀態 30 寫入復活旗標和愛蒙的分支值 2，啟動 Cut206b。","State 30 sets the resurrection flag and Imoen's branch value 2, then starts Cut206b.");
            story.Add("主角啟動復活過場","The Protagonist Starts the Resurrection Cutscene");
            story.Add("狀態 33 也寫入復活旗標 1，啟動的過場是 Cut206a。","State 33 also sets the resurrection flag to 1 and starts Cut206a.");
            story.Add("沙洛佛克交代位面試煉","Sarevok Explains the Trials of the Pocket Plane");
            story.Add("復活後的試煉談話進入下一階段，向哪裡走還要查袖珍位面。","The trial dialogue after resurrection advances to the next stage. Check the Pocket Plane to find where to go.");
            story.Add("招募時要求效忠誓言","Request an Oath of Loyalty During Recruitment");
            story.Add("同意同行時可以要求誓言，也可以直接邀請，實際在隊另查隊伍。","When asking Sarevok to join, you can require an oath or simply invite him. Check the roster for actual party membership.");

            // BG2EE 144
            story.Add("巴爾王座｜熾天神侍會談與最終選擇","Throne of Bhaal | The Solar's Conversations and the Final Choice");
            story.Add("會談階段、戰後回返過場與接受巴爾精華分別記錄。","The conversation stages, postbattle return cutscenes and decision to accept Bhaal's essence are tracked separately.");
            story.Add("初次回應熾天神侍","Respond to the Solar for the First Time");
            story.Add("第一次相遇的回應在會談尚未開始時設 1。","The initial reply sets 1 if the conversation has yet to begin.");
            story.Add("回應關於生母和葛立安的揭示","Respond to the Revelation About Your Mother and Gorion");
            story.Add("會談過程從 2 推到 3。具體答覆還可調整後續試煉所查的選擇值。","The conversation advances from 2 to 3. Specific replies can also change the choice value later trials check.");
            story.Add("進入第二次揭示","Begin the Second Revelation");
            story.Add("第二次揭示的入口談話讀取前值 3。","The opening dialogue for the second revelation checks the previous value of 3.");
            story.Add("聽到五人敗亡後的會談","Hear the Solar After the Five Have Fallen");
            story.Add("最後一次位面交談讀取會談前值 5。選擇精華要等另一段終局對話。","The last conversation in the Pocket Plane checks the previous value of 5. The choice about the essence happens in separate ending dialogue.");
            story.Add("雅加－蘇拉死後的過場","Cutscene After Yaga-Shura's Death");
            story.Add("戰場腳本確認雅加－蘇拉死亡，且過場未啟動後才寫 1。","The battlefield script sets 1 after confirming Yaga-Shura is dead and the cutscene has yet to start.");
            story.Add("巴爾薩札死後的回返過場","Return Cutscene After Balthazar's Death");
            story.Add("修道院內區確認巴爾薩札死亡後才啟動回返。","The monastery interior starts the return after confirming Balthazar is dead.");
            story.Add("選擇保留巴爾精華","Choose to Keep Bhaal's Essence");
            story.Add("終局的這個保留選項檢查袖珍位面的選擇計數，再記錄主角的答覆。","The ending option checks the choice count in the Pocket Plane before recording the protagonist's answer.");

            // BG2EE 145
            story.Add("巴爾王座｜從開場到最終過場","Throne of Bhaal | From the Opening to the Final Cutscene");
            story.Add("每一章分開查看地區或過場的寫入，以及使魔對章節的判斷。","For each chapter, check which area or cutscene sets the value and how the familiar identifies the chapter.");
            story.Add("開場地區設定篇章","The Opening Area Sets the Chapter");
            story.Add("開場腳本寫入 8。同伴是否隨主角進入本篇，另查各人的紀錄。","The opening script sets 8. Check each companion's own record to see who follows the protagonist into this campaign.");
            story.Add("使魔識別第八章","The Familiar Recognizes Chapter Eight");
            story.Add("巴爾王座的使魔對話讀取 8，和安姆版的對話檔分開。","Throne of Bhaal familiar dialogue checks for 8 and uses a different file from the Amn dialogue.");
            story.Add("阿姆凱薩的章節切換","Chapter Transition at Amkethran");
            story.Add("地區腳本可寫入 9，其他過場仍按各自的條件執行。","The area script can set 9. Other cutscenes still follow their own requirements.");
            story.Add("使魔識別第九章","The Familiar Recognizes Chapter Nine");
            story.Add("這個答覆檢查 9，不能據此判斷兩處巢穴是否已結算。","This reply checks for 9. Check each of the two lairs separately for its outcome.");
            story.Add("過場寫入終章","The Cutscene Sets the Final Chapter");
            story.Add("過場腳本寫入 10，單改章節不會重演這段過場。","The cutscene script sets 10. Changing the chapter alone leaves the cutscene unplayed.");
            story.Add("使魔識別第十章","The Familiar Recognizes Chapter Ten");
            story.Add("終章答覆會檢查 10。戰鬥和結局仍以遊戲事件為準。","The final chapter reply checks for 10. The battle and ending follow the actual game events.");
        }
    }
}
