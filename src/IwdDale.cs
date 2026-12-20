namespace ThreeRealms
{
    internal static partial class IwdStory
    {
        static void AddDale()
        {
            Rule("Join_Posse", T("赫洛瑟加的遠征邀請", "Hrothgar's expedition invitation"),
                T("東避風港的領隊詢問隊伍是否願意前往庫達哈。接受邀請和真正出發各有條件。", "The Easthaven expedition leader asks the party to travel to Kuldahar. Accepting the invitation and departing have separate conditions."),
                "DHROTH.DLG", C(2, "拒絕了遠征邀請", "Declined the expedition invitation"), C(3, "同意加入遠征", "Agreed to join the expedition"));
            Rule("Caravan_Quest", T("凱爾迪內瓦的失蹤商隊", "Missing caravan from Caer-Dineval"),
                T("赫洛瑟加在出發前需要查明補給商隊的下落。路邊車隊與獸人洞穴各有區域觸發，確認後可向赫洛瑟加回報。", "Hrothgar needs to learn what happened to the supply caravan before setting out. The caravan and the orc cave have separate area triggers, and either lead can be reported."),
                "DHROTH.DLG、CARATRG1.BCS、CARATRG2.BCS",
                C(1, "領到尋找商隊的任務", "Received the missing caravan assignment"), C(2, "觸發路邊商隊的調查紀錄", "Triggered the roadside caravan record"),
                C(3, "觸發獸人洞穴的調查紀錄", "Triggered the orc cave investigation record"), C(4, "向赫洛瑟加回報商隊下落", "Reported the caravan's fate to Hrothgar"));
            Rule("#chapter_1_text", T("庫達哈第一章開場", "Kuldahar chapter one introduction"),
                T("隊伍抵達庫達哈時由區域腳本記錄第一章開場。", "The area script records the chapter one introduction on arrival in Kuldahar."),
                "AR2100.BCS", C(1, "已記錄庫達哈第一章開場", "The Kuldahar chapter one introduction was recorded"));
            Flow(QuestBook.Main, T("東避風港的遠征與失蹤商隊", "Easthaven expedition and the missing caravan"),
                T("赫洛瑟加徵召隊伍，並在越過庫達哈山口前調查一支未到的商隊。", "Hrothgar recruits the party and investigates an overdue caravan before crossing Kuldahar Pass."),
                S(0, "Join_Posse", 2, "DHROTH.DLG", "拒絕隨隊調查", "Decline to join the investigation", "改變主意時，回東避風港找赫洛瑟加重談遠征。", "If you change your mind, return to Hrothgar in Easthaven and discuss the expedition again."),
                S(0, "Join_Posse", 3, "DHROTH.DLG", "接受遠征邀請", "Accept the expedition invitation", "問赫洛瑟加出發前有什麼需要處理，接下調查商隊的差事。", "Ask Hrothgar what still needs doing before departure and take the caravan assignment."),
                S(2, "Caravan_Quest", 1, "DHROTH.DLG", "尋找補給商隊", "Look for the supply caravan", "循東避風港外的道路探查，留意遭襲的車隊。", "Follow the road out of Easthaven and look for the ambushed wagons."),
                S(3, "Caravan_Quest", 2, "CARATRG1.BCS", "查到商隊殘骸", "Locate the caravan wreck", "可直接向赫洛瑟加回報遭襲，或先到獸人洞穴（AR1201）追查補給。初次談遠征時可直接說明發現，已加入遠征再談時會檢查 Join_Posse = 3。", "Report the attack to Hrothgar or investigate the supplies in the orc cave (AR1201) first. You can report during the first expedition conversation. The returning dialogue checks Join_Posse = 3."),
                S(4, "Caravan_Quest", 3, "CARATRG2.BCS", "追到獸人洞穴", "Track the orcs to their cave", "進入洞內補給區會留下調查紀錄。回東避風港向赫洛瑟加（DHROTH）回報補給仍在。初次談遠征時可直接回報，已加入遠征再談時會檢查 Join_Posse = 3。", "Entering the supply area in the cave records the investigation. Return to Easthaven and tell Hrothgar (DHROTH) that the supplies can be recovered. You can report in the first expedition conversation. The returning dialogue checks Join_Posse = 3."),
                S(4, "Caravan_Quest", 4, "DHROTH.DLG", "回報商隊結果", "Report the caravan findings", "階段 2 只回報車隊遭襲，階段 3 可再交代洞裡有補給，兩者都能到階段 4。用日誌核對曾走哪條路，再按赫洛瑟加的指示帶清單去波馬的商店。", "Stage 2 reports the attack. Stage 3 also lets you report the supplies in the cave. Both reach stage 4. Check the journal for which report you gave, then follow Hrothgar's directions to take the list to Pomab's shop."),
                S(6, "#chapter_1_text", 1, "AR2100.BCS", "抵達庫達哈", "Reach Kuldahar", "經過山口後到大橡樹聚落找德魯伊阿倫多，詢問失蹤與寒冷的原因。", "After crossing the pass, find the druid Arundel in the Great Oak settlement and ask about the disappearances and the cold."));

            Rule("Know_Everard", T("拜訪坦帕斯的戰鬥牧師", "Visit to the battle-priest of Tempus"),
                T("東避風港神殿的艾弗若已聽赫洛瑟加提起有陌生人來訪，隊伍可以詢問他和神殿的來歷。", "Everard at the Easthaven temple has heard from Hrothgar that strangers are in town. The party can ask who he is and learn about the temple."),
                "DEVERARD.DLG", C(1, "初次向艾弗若自我介紹", "Introduced yourself to Everard at the temple"));
            Rule("Jered_Stone", T("坦帕斯神殿下的傑羅德", "Jerrod beneath the temple of Tempus"),
                T("艾弗若說明傑羅德為何長眠於神殿底下，並對他的犧牲提出自己的看法。", "Everard explains why Jerrod lies beneath the temple and gives his own view of Jerrod's sacrifice."),
                "DEVERARD.DLG", C(2, "已問起傑羅德長眠神殿的原因", "Asked why Jerrod lies beneath the temple"),
                C(3, "已和艾弗若談及傑羅德犧牲的意義", "Discussed the meaning of Jerrod's sacrifice with Everard"));
            Flow(QuestBook.Main, T("初訪東避風港的坦帕斯神殿", "First visit to the Easthaven temple of Tempus"),
                T("在出發去庫達哈前，可先向艾弗若了解鎮上神殿與傑羅德的舊事。", "Before leaving for Kuldahar, ask Everard about the town's temple and Jerrod's story."),
                S(0, "Know_Everard", 1, "DEVERARD.DLG", "拜訪艾弗若", "Speak with Everard", "向艾弗若詢問神殿奉祀的神明與神殿所在的戰場。", "Ask Everard about the temple's deity and the battlefield where the temple stands."),
                S(1, "Jered_Stone", 2, "DEVERARD.DLG", "探問神殿底下的往事", "Ask about the story beneath the temple", "繼續聽艾弗若說明傑羅德如何犧牲，可回應他的判斷。", "Listen to Everard explain what happened to Jerrod and respond to his judgment if you wish."),
                S(2, "Jered_Stone", 3, "DEVERARD.DLG", "談論傑羅德的選擇", "Discuss Jerrod's choice", "記住傑羅德與神殿的關係，離開神殿後向赫洛瑟加確認遠征準備。", "Remember Jerrod's connection to the temple and check the expedition's preparations with Hrothgar after leaving."));

            Rule("Gaspar_Quest", T("加斯帕的補給契約", "Gaspar's supply contract"),
                T("東避風港商人加斯帕另行關心同一支商隊，得知結果後會聯絡凱爾迪內瓦續訂契約。", "Easthaven merchant Gaspar separately asks about the same caravan and can contact Caer-Dineval to arrange a new contract."),
                "DGASPAR.DLG", C(1, "答應加斯帕調查", "Agreed to investigate for Gaspar"),
                C(2, "告知加斯帕曾見到空車", "Told Gaspar about the empty wagons"), C(3, "向加斯帕交代商隊遭遇", "Explained the caravan's fate to Gaspar"));
            Flow(QuestBook.Main, T("東避風港的商人委託", "The merchant's request in Easthaven"),
                T("加斯帕有自己的回報對話，與赫洛瑟加安排遠征的對話各自記錄。", "Gaspar records his own report separately from Hrothgar's expedition dialogue."),
                S(0, "Gaspar_Quest", 1, "DGASPAR.DLG", "接下加斯帕的請求", "Take Gaspar's request", "查看鎮外的商隊殘骸，再向加斯帕回報找到的線索。", "Inspect the caravan wreck outside town and bring Gaspar what you learn."),
                S(1, "Gaspar_Quest", 2, "DGASPAR.DLG", "只掌握空車的線索", "Report the empty wagons", "若還無法確認來歷，繼續查看獸人洞穴及商隊留下的線索。", "If the caravan's identity is uncertain, investigate the orc cave and the clues left by the caravan."),
                S(2, "Gaspar_Quest", 3, "DGASPAR.DLG", "交代商隊遭遇", "Give Gaspar the caravan's full report", "讓加斯帕安排新的補給契約。若還沒準備遠征，可另向赫洛瑟加報告。", "Let Gaspar arrange a new supply contract. Report separately to Hrothgar if the expedition has yet to depart."));

            Rule("Apsel_Quest", T("阿普塞爾工坊的狼", "Wolf in Apsel's workshop"),
                T("東避風港的雕刻匠請隊伍打開工坊，趕走闖進門內的狼。", "An Easthaven scrimshaw artist asks the party to open his workshop and deal with the wolf inside."),
                "DAPSEL.DLG", C(1, "同意進工坊處理狼患", "Agreed to deal with the workshop wolf"),
                C(2, "暫時拒絕工坊委託", "Declined the workshop request for now"), C(3, "阿普塞爾已答謝隊伍", "Apsel has thanked the party"));
            Flow(QuestBook.Main, T("東避風港的雕刻工坊", "The Easthaven scrimshaw workshop"),
                T("阿普塞爾被困在工坊外，隊伍可以幫他取回工作場所。", "Apsel is locked out of his workshop and the party can help him reclaim it."),
                S(0, "Apsel_Quest", 2, "DAPSEL.DLG", "暫不處理工坊的狼", "Put off the workshop request", "想接回委託時，回工坊門外和阿普塞爾再談。", "To take the request after all, speak to Apsel outside the workshop again."),
                S(0, "Apsel_Quest", 1, "DAPSEL.DLG", "答應清理工坊", "Agree to clear the workshop", "撬開或撞開工坊門，處理屋內的狼，再到門外找阿普塞爾。", "Pick or force the workshop door, deal with the wolf, and speak to Apsel outside."),
                S(2, "Apsel_Quest", 3, "DAPSEL.DLG", "向雕刻匠領取答謝", "Receive the scrimshaw artist's thanks", "這段答謝已觸發，可繼續處理商隊或與湖岸附近的居民交談。", "The thank-you dialogue has fired. Continue with the caravan or speak with the residents near the shore."));

            Rule("SIREN_QUEST", T("喬南的夢與湖中精靈", "Jhonen's dreams and the lake spirit"),
                T("喬南反覆夢見湖中女子。隊伍可查明艾莉西亞與他祖先的關係，轉交斷劍，或走不同回報分支。", "Jhonen repeatedly dreams of a woman in the lake. The party can learn about Elisia's link to his ancestor, deliver a broken sword, or take a different reporting branch."),
                "DJHONEN.DLG、DELISIA.DLG", C(1, "聽見喬南說起反覆出現的夢", "Heard Jhonen describe his recurring dreams"),
                C(2, "向艾莉西亞問起喬南", "Asked Elisia about Jhonen"), C(3, "向喬南轉述祖先與信物的往事", "Told Jhonen about his ancestor and the keepsake"),
                C(4, "走到其中一條湖中精靈回報分支", "Reached one of the lake spirit's reporting outcomes"));
            Flow(QuestBook.Main, T("東避風港湖畔的夢境", "Dreams on the Easthaven shore"),
                T("漁人喬南與湖中精靈艾莉西亞的故事，從夢境追到祖先留下的斷劍。", "The fisherman Jhonen and the lake spirit Elisia share a story that leads from strange dreams to an ancestor's broken sword."),
                S(0, "SIREN_QUEST", 1, "DJHONEN.DLG", "聽喬南說起怪夢", "Hear about Jhonen's strange dreams", "沿東避風港湖岸尋找艾莉西亞，向她提起喬南。", "Look along the Easthaven shore for Elisia and mention Jhonen."),
                S(1, "SIREN_QUEST", 2, "DELISIA.DLG", "打聽艾莉西亞的心願", "Learn what Elisia wants", "聽完祖先的往事並取得斷劍後，把信物和消息帶給喬南。", "Hear the ancestor's story, take the broken sword, and bring the keepsake and the news to Jhonen."),
                S(2, "SIREN_QUEST", 3, "DJHONEN.DLG", "把祖先的信物帶給喬南", "Bring Jhonen his ancestor's keepsake", "回湖邊告訴艾莉西亞喬南的回應。", "Go back to the shore and tell Elisia how Jhonen responded."),
                S(3, "SIREN_QUEST", 4, "DELISIA.DLG", "回覆湖中的艾莉西亞", "Report back to Elisia at the lake", "這個值也可能由喬南的另一條回報對話寫入。用遊戲日誌與背包確認實際交過哪件信物。", "An alternate reply to Jhonen can also write this value. Use the journal and inventory to confirm which keepsake actually changed hands."));

            Rule("Ghereg_Head", T("葛里克的頭痛", "Ghereg's headache"),
                T("山口一帶的食人魔葛里克需要治頭痛的配方。阿倫多知道霜莓和凍原草的做法。", "The ogre Ghereg in the pass needs a headache remedy. Arundel knows how to prepare it from frostberries and tundra grass."),
                "DOGRE.DLG、DARUNDEL.DLG", C(1, "葛里克提起頭痛", "Ghereg mentioned his headache"),
                C(2, "向阿倫多問到頭痛配方", "Learned the headache remedy from Arundel"), C(3, "已把配方告訴葛里克", "Told Ghereg the remedy"));
            Flow(QuestBook.Main, T("庫達哈山口的食人魔", "The ogre at Kuldahar Pass"),
                T("隊伍可以聽葛里克說明頭痛，並請庫達哈的德魯伊找出配方。", "The party can hear Ghereg's complaint and ask Kuldahar's druid for a remedy."),
                S(0, "Ghereg_Head", 1, "DOGRE.DLG", "與頭痛的葛里克交談", "Talk to Ghereg about his headache", "問清頭痛的情形，再進庫達哈向阿倫多說明葛里克的病況。", "Ask about his headache, then go into Kuldahar and describe Ghereg's symptoms to Arundel."),
                S(1, "Ghereg_Head", 2, "DARUNDEL.DLG", "向德魯伊取得配方", "Get the remedy from the druid", "返回山口找葛里克，選擇向他轉述霜莓與煮過的凍原草。", "Go back to Ghereg in the pass and choose the reply about frostberries and boiled tundra grass."),
                S(2, "Ghereg_Head", 3, "DOGRE.DLG", "把配方交代給食人魔", "Pass the remedy on to the ogre", "用葛里克的對話確認回報，再回庫達哈繼續主線。", "Confirm the report in Ghereg's dialogue, then return to Kuldahar and continue the main story."));

            AddEidan();

            Rule("Vale_Quest", T("阿倫多調查陰影山谷", "Arundel's Vale of Shadows investigation"),
                T("大橡樹的溫暖範圍縮小，德魯伊阿倫多請隊伍先查陰影山谷。", "The Great Oak's warmth is receding, and the druid Arundel asks the party to investigate the Vale of Shadows first."),
                "DARUNDEL.DLG", C(1, "接下陰影山谷調查", "Accepted the Vale of Shadows investigation"),
                C(2, "已回報陰影山谷不死生物與山口異變無關", "Reported that the Vale's undead were unrelated to the disturbances in the pass"));
            Rule("KRESS_QUEST", T("克瑞梭雷克與歐呂爾祭司", "Kresselack and the priestess of Auril"),
                T("克瑞梭雷克要隊伍先處理威脅其墓穴的女祭司。部分談話分支共用記錄值，仍需核對麗珊和日誌。", "Kresselack asks the party to deal with the priestess threatening his tomb. Some dialogue branches share the same value, so check Lysan and the journal as well."),
                "DKRESSEL.DLG", C(1, "在墓中聽說歐呂爾信徒的威脅", "Heard about the Aurilite threat in the tomb"),
                C(2, "暫緩接受克瑞梭雷克的請託", "Put off accepting Kresselack's errand"),
                C(3, "已答應處理麗珊的威脅", "Agreed to deal with the threat from Lysan"),
                C(4, "克瑞梭雷克對話寫入共用階段", "Kresselack's dialogue wrote a shared stage value"));
            Rule("Lysan_Stuff", T("麗珊留在酒館的物品", "Lysan's belongings at the tavern"),
                T("隊伍可告訴惠康，曾在庫達哈酒館工作的麗珊原來是歐呂爾的祭司。", "The party can tell Whitcomb that Lysan, who worked at the Kuldahar tavern, was a priestess of Auril."),
                "DWHITCOM.DLG", C(1, "向惠康說明麗珊的真實身分", "Told Whitcomb who Lysan really was"));
            Flow(QuestBook.Main, T("陰影山谷與克瑞梭雷克之墓", "Vale of Shadows and Kresselack's tomb"),
                T("在陰影山谷追查不死生物，並找出麗珊與阿倫多所調查異變之間的關係。", "Investigate the undead in the Vale and determine how Lysan relates to the disturbances Arundel is investigating."),
                S(0, "Vale_Quest", 1, "DARUNDEL.DLG", "同意調查陰影山谷", "Agree to investigate the Vale", "從世界地圖進陰影山谷，搜索墓室與鑰匙，前往克瑞梭雷克的主墓室。", "Enter the Vale on the world map, search the crypts for keys, and reach Kresselack's main burial chamber."),
                S(1, "KRESS_QUEST", 1, "DKRESSEL.DLG", "聽墓中亡靈說明威脅", "Hear the spirit describe the threat", "向克瑞梭雷克問明歐呂爾信徒的身分及她為何威脅墓穴。", "Ask Kresselack who the Aurilite is and why she poses a threat to his tomb."),
                S(2, "KRESS_QUEST", 2, "DKRESSEL.DLG", "暫緩墓主的請託", "Defer the spirit's request", "若決定追查祭司，返回墓室向亡靈改口接受。", "If you decide to confront the priestess, return to the spirit to accept the errand."),
                S(2, "KRESS_QUEST", 3, "DKRESSEL.DLG", "答應尋找歐呂爾祭司", "Agree to find the priestess of Auril", "回到陰影山谷地面，搜索雪猿洞穴。找出麗珊並在解決她的威脅後回墓室。", "Return to the surface of the Vale and search the yeti cave. Find Lysan and return to the tomb after dealing with her."),
                S(4, "KRESS_QUEST", 4, "DKRESSEL.DLG", "核對墓主談話的分支", "Identify the branch of Kresselack's dialogue", "查看日誌及麗珊在洞穴的狀態。她若還活著，繼續查祭司。已向亡靈取得答案時，回庫達哈向阿倫多回報。", "Check the journal and Lysan's state in the cave. If she is alive, continue the investigation. Once the spirit has answered your questions, report to Arundel in Kuldahar."),
                S(5, "Vale_Quest", 2, "DARUNDEL.DLG", "回報山口異變仍待調查", "Report that the disturbances still need investigating", "繼續聽阿倫多說明能找出邪惡力量的心之石，詢問神殿的位置。", "Keep talking to Arundel about the Heartstone Gem that can reveal the evil and ask where to find the temple."),
                S(4, "Lysan_Stuff", 1, "DWHITCOM.DLG", "到酒館說明麗珊的身分", "Explain Lysan's identity at the tavern", "遇到惠康時交代麗珊的下落與她留下的物品，再繼續向阿倫多回報。", "Discuss Lysan's fate and her belongings with Whitcomb, then continue with the report to Arundel."));

            Rule("Temple_Quest", T("被遺忘之神的神殿調查", "Investigation at the Temple of the Forgotten God"),
                T("阿倫多請隊伍在庫達哈以東的神殿尋找心之石。", "Arundel sends the party to find the Heartstone Gem at a temple east of Kuldahar."),
                "DARUNDEL.DLG", C(1, "接下神殿尋石的任務", "Accepted the search for the gem in the temple"),
                C(2, "已向阿倫多回報心之石被取走", "Reported the theft of the Heartstone to Arundel"));
            Rule("Heartstone_Stolen", T("神殿的心之石失竊線索", "Clue to the theft of the Heartstone"),
                T("神殿腳本記錄找到寶石已遭取走的線索，供阿倫多的對話判斷。", "A temple script records evidence that the gem has been taken. Arundel checks that evidence in dialogue."),
                "CARATRG3.BCS、DARUNDEL.DLG", C(1, "觸發心之石遭取走的線索", "Triggered the clue that the Heartstone had been taken"));
            Rule("Deye_Quest", T("龍之眼的心之石追查", "The Heartstone pursuit into Dragon's Eye"),
                T("神殿回報後，阿倫多把調查方向轉到龍之眼的洞窟。", "After the temple report, Arundel directs the party to the caverns of Dragon's Eye."),
                "DARUNDEL.DLG", C(1, "接到龍之眼調查", "Received the Dragon's Eye investigation"));
            Flow(QuestBook.Main, T("從被遺忘之神的神殿追往龍之眼", "From the Temple of the Forgotten God to Dragon's Eye"),
                T("隨阿倫多指出的地點尋找心之石，找到被捷足先登的線索後回報。", "Follow Arundel's directions to find the Heartstone Gem and report the evidence that someone reached it first."),
                S(0, "Temple_Quest", 1, "DARUNDEL.DLG", "接下神殿調查", "Take the temple investigation", "使用世界地圖前往庫達哈東方的神殿，穿過守衛所在的區域，查最深處的寶石線索。", "Use the world map to reach the temple east of Kuldahar, pass its guardians, and search for the gem in the inner chambers."),
                S(1, "Heartstone_Stolen", 1, "CARATRG3.BCS", "確認有人先取走心之石", "Discover that someone took the Heartstone first", "回庫達哈找阿倫多，選擇說明心之石確實曾在神殿。", "Return to Arundel in Kuldahar and explain that the Heartstone was indeed at the temple."),
                S(2, "Temple_Quest", 2, "DARUNDEL.DLG", "回報神殿的發現", "Report the discovery at the temple", "繼續詢問嫌疑人的去向，直到聽見阿倫多指示前往龍之眼。", "Ask where the thieves went until Arundel directs you to Dragon's Eye."),
                S(3, "Deye_Quest", 1, "DARUNDEL.DLG", "獲指引前往龍之眼", "Receive directions to Dragon's Eye", "先在庫達哈補給，再用世界地圖進入龍之眼，追查遭囚禁的鎮民和心之石。", "Resupply in Kuldahar, enter Dragon's Eye from the world map, and look for the abducted townspeople and the Heartstone."));

            Rule("SHEEMISH_ESCAPE", T("施密逃出龍之眼", "Sheemish's escape from Dragon's Eye"),
                T("鐵匠康蘭的兒子施密被困在龍之眼。開路後還要等區域腳本帶他離開，最後才能在店內領取鑰匙。", "Sheemish, the blacksmith Conlan's son, is trapped in Dragon's Eye. After clearing the route, let the area script move him to safety before collecting the key at the shop."),
                "DSHEEMIS.DLG、AR4001.BCS、AR4003.BCS", C(1, "已告訴施密可以離開洞穴", "Told Sheemish that he can leave the caves"),
                C(2, "區域腳本已推進施密的逃生", "The area script advanced Sheemish's escape"),
                C(3, "在庫達哈領到施密交出的鑰匙", "Received the key from Sheemish in Kuldahar"));
            Flow(QuestBook.Main, T("龍之眼營救鐵匠的兒子", "Rescue the blacksmith's son in Dragon's Eye"),
                T("替施密掃清離開蜥蜴人洞穴的路線，再回康蘭的鐵匠鋪。", "Clear a route for Sheemish out of the lizard man caves, then return to Conlan's smithy."),
                S(0, "SHEEMISH_ESCAPE", 1, "DSHEEMIS.DLG", "通知道路已清理", "Tell Sheemish the way is clear", "確保從施密所在位置到出口的怪物都已清除，讓他有時間從洞穴離開。", "Make sure the monsters between Sheemish and the exit are cleared and give him time to leave the caves."),
                S(1, "SHEEMISH_ESCAPE", 2, "AR4001.BCS", "確認施密的逃生已推進", "Check that Sheemish's escape advanced", "回庫達哈進康蘭的鐵匠鋪，找施密談獲救和箱子的鑰匙。", "Return to Conlan's smithy in Kuldahar and speak to Sheemish about his rescue and the chest key."),
                S(2, "SHEEMISH_ESCAPE", 3, "DSHEEMIS.DLG", "領取康蘭箱子的鑰匙", "Take the key to Conlan's chest", "使用施密交給隊伍的鑰匙開店內的箱子，查找康蘭所留的鐵鎚。", "Use the key Sheemish gave the party on the chest in the shop and look for Conlan's hammer."));

            Rule("EGENIA_TALKED", T("伊吉妮雅教母獲救後的談話", "Conversation after Mother Egenia's rescue"),
                T("龍之眼的塔洛娜信徒準備舉行祭儀。教母伊吉妮雅願承受儀式以保護其他俘虜。", "The Talonites in Dragon's Eye are preparing a ritual. Mother Egenia offers to endure it to protect the other captives."),
                "DEGENIA.DLG", C(1, "獲救後已和伊吉妮雅交談", "Spoke to Egenia after freeing her"));
            Rule("EGANIA_MOVE", T("伊吉妮雅的區域移動", "Mother Egenia's area movement"),
                T("區域和人物腳本各自記錄教母移動的不同階段，可配合營救後的對話查找她。", "Area and creature scripts record distinct stages of the priestess's movement. Use these records with her rescue dialogue to locate her."),
                "AR4001.BCS、AR4003.BCS、D2EGEN.BCS", C(1, "區域腳本安排教母移動", "An area script initiated Egenia's movement"),
                C(2, "教母腳本確認已推進移動", "Egenia's own script advanced her movement"));
            Flow(QuestBook.Main, T("龍之眼的塔洛娜俘虜", "Talonite captives in Dragon's Eye"),
                T("查找祭儀所在處，營救伊吉妮雅教母並核對她的去向。", "Find the ritual site, rescue Mother Egenia, and check where she moved."),
                S(0, "EGENIA_TALKED", 1, "DEGENIA.DLG", "救出並詢問伊吉妮雅", "Rescue and question Egenia", "與教母談塔洛娜信徒和其他受困的人，再確認她是否仍在祭儀所在的洞室。", "Ask Egenia about the Talonites and the other prisoners, then check whether she is still in the ritual chamber."),
                S(1, "EGANIA_MOVE", 1, "AR4003.BCS", "區域腳本安排移動", "Area script schedules her movement", "若原地已無教母，往洞窟較上層回查。", "If Egenia is no longer there, backtrack through the higher cavern levels."),
                S(2, "EGANIA_MOVE", 2, "D2EGEN.BCS", "教母的移動已推進", "Egenia's movement has advanced", "沿來路尋找教母與俘虜，再檢查還有哪些洞室未搜索。", "Look for Egenia and the captives along the way back, then check which chambers remain unexplored."));

            Rule("CDPresioDuel", T("普里西約戰橋上", "Presio's challenge at the bridge"),
                T("玩家可在龍之眼向普里西提出決鬥。對話可選兩種約戰，後續腳本各有移動和交戰判斷。", "The party can propose a duel to Presio in Dragon's Eye. Two dialogue branches can set up the duel, and scripts check movement and combat afterward."),
                "DUNDLT2.DLG、AR4003.BCS、cd4003tp.BCS、cdpres.BCS、cdpresio.BCS",
                C(1, "選擇以本領與普里西決鬥", "Accepted a test of skill against Presio"), C(2, "向普里西承諾公平決鬥", "Gave Presio your word for an honorable duel"),
                C(7, "普里西約戰已進入腳本末段", "Presio's duel entered a late script stage"));
            Flow(QuestBook.Main, T("龍之眼的橋上決鬥", "Duel on the bridge in Dragon's Eye"),
                T("與普里西約定單獨交手，並讓其他隊員遠離橋面。", "Arrange to face Presio in single combat and move the other party members away from the bridge."),
                S(0, "CDPresioDuel", 1, "DUNDLT2.DLG", "接受普里西的約戰", "Accept Presio's duel", "將支援隊員移離橋面，留下約戰角色等普里西到橋上。", "Move supporting party members away from the bridge and have the duelist wait for Presio there."),
                S(0, "CDPresioDuel", 2, "DUNDLT2.DLG", "承諾單獨交手", "Promise Presio single combat", "履行約定，讓其他隊員退開，再看普里西有沒有赴約。", "Keep your word by moving the rest of the party back, then see whether Presio comes to the bridge."),
                S(1, "CDPresioDuel", 7, "cd4003tp.BCS", "查看決鬥後續腳本結果", "Check the duel's follow-up result", "回看橋上場景及戰鬥日誌，確認是否真正交戰，再繼續搜查龍之眼。", "Check the bridge and the combat log to confirm whether the duel actually took place, then continue exploring Dragon's Eye."));

            Rule("CDTalkedAlbion", T("阿布恩在龍之眼的迎接", "Albion's greeting in Dragon's Eye"),
                T("身穿艾達絲教士袍的阿布恩主動和隊伍攀談，聲稱這裡有友善的接待。", "Albion greets the party in the robes of an Eldathyn priest and offers a seemingly friendly welcome."),
                "DALBION.DLG", C(1, "已聽見阿布恩的迎接", "Heard Albion's greeting"));
            Rule("Yuanti_Inferno", T("龍之眼蛇人教派現形", "Exposure of the yuan-ti cult in Dragon's Eye"),
                T("阿布恩與教派的對話或區域行動都可能讓敵對事件開始。", "Dialogue with Albion or the cult, as well as area actions, can start the hostile encounter."),
                "DALBION.DLG、DHIGHRIT.DLG、DHIGHSUM.DLG、DMARCH.DLG、D4YUNINF.BCS", C(1, "蛇人教派敵對事件已觸發", "The hostile yuan-ti cult encounter has triggered"));
            Rule("YXUNOMEI_SLAIN", T("伊蘇諾麥交戰結果", "Outcome of the fight with Yxunomei"),
                T("龍之眼最深處的場景腳本記錄伊蘇諾麥戰敗。隊伍仍需確認拾取心之石。", "The deepest Dragon's Eye area records Yxunomei's defeat. The party still needs to confirm that the Heartstone Gem was picked up."),
                "AR4005.BCS", C(1, "龍之眼腳本已記錄伊蘇諾麥戰敗", "Dragon's Eye recorded Yxunomei's defeat"));
            Rule("Arundel_Belhifet", T("回到庫達哈後的異樣質問", "A strange inquiry on returning to Kuldahar"),
                T("回庫達哈後，一名貌似阿倫多的人打聽隊伍在龍之眼發現了什麼。", "On returning to Kuldahar, someone who looks like Arundel asks what the party found in Dragon's Eye."),
                "DARUNDEL.DLG", C(1, "已向冒充阿倫多的人回報伊蘇諾麥的下場", "Reported Yxunomei's fate to Arundel's impostor"));
            Rule("Severed_Hand_Reveal", T("阿倫多指出斷手之塔", "Arundel reveals the Severed Hand"),
                T("真正的阿倫多重傷垂死，指出精靈大法師拉瑞或許仍能使用心之石。", "The real Arundel is mortally wounded and reveals that the elven archmage Larrel may still be able to use the Heartstone Gem."),
                "DARUNDEL.DLG", C(1, "已取得斷手之塔與拉瑞的線索", "Learned of Larrel and the Severed Hand"));
            Flow(QuestBook.Main, T("龍之眼的蛇人與心之石", "The yuan-ti and the Heartstone Gem in Dragon's Eye"),
                T("識破假冒的教徒，在洞窟深處迎戰伊蘇諾麥，帶心之石返回庫達哈。", "See through the false priests, face Yxunomei deep in the caverns, and take the Heartstone back to Kuldahar."),
                S(0, "CDTalkedAlbion", 1, "DALBION.DLG", "遇到自稱友善的阿布恩", "Meet the seemingly friendly Albion", "詢問神殿與心之石的細節，或探索教派房間查明這些教徒的身分。", "Question Albion about the temple and the Heartstone or explore the cult's rooms to learn who the priests are."),
                S(1, "Yuanti_Inferno", 1, "DALBION.DLG", "蛇人教派的身分曝光", "The yuan-ti cult is exposed", "通過教派區域繼續往下。遇見反覆勸你回頭的小女孩時，沿通道向內找伊蘇諾麥。", "Continue past the cult to the lower caverns. When a little girl repeatedly tells you to turn back, follow the passage deeper to find Yxunomei."),
                S(2, "YXUNOMEI_SLAIN", 1, "AR4005.BCS", "擊敗伊蘇諾麥", "Defeat Yxunomei", "從戰鬥現場取得心之石，檢查隊伍背包後返回庫達哈。", "Collect the Heartstone Gem at the battle site, check the party's inventory, and return to Kuldahar."),
                S(3, "Arundel_Belhifet", 1, "DARUNDEL.DLG", "遭遇冒充阿倫多的人", "Encounter the impostor Arundel", "進阿倫多的住處找真正的德魯伊，和重傷的他交談。", "Go into Arundel's house, find the real druid, and speak to him while he is still alive."),
                S(4, "Severed_Hand_Reveal", 1, "DARUNDEL.DLG", "取得拉瑞與斷手之塔的線索", "Learn of Larrel and the Severed Hand", "帶著心之石在世界地圖找斷手之塔，前往精靈遺跡尋找拉瑞。", "Take the Heartstone Gem to the Severed Hand on the world map and seek Larrel in the elven ruins."));

            Person("HROTH", "赫洛瑟加", "Hrothgar", "東避風港的遠征領隊。庫達哈傳來異變消息後，他招募隊伍前往山谷，同時想在冬雪封路前找回凱爾迪內瓦的補給。他會依玩家調查到商隊殘骸或補給而有不同回應。",
                "The leader of the Easthaven expedition. When troubling news arrives from Kuldahar, he recruits the party to investigate the valley and hopes to recover Caer-Dineval's supplies before snow closes the road. His report dialogue varies with whether the party found the wreck or the supplies.",
                "Join_Posse Caravan_Quest", "DHROTH.DLG");
            Person("GASPAR", "加斯帕", "Gaspar", "東避風港商人，負責和凱爾迪內瓦聯繫補給。他起初以為商隊只是誤點，確認遭襲後便要通知伊爾穆斯重談契約，趕在大雪前爭取新一批物資。",
                "An Easthaven merchant who arranges supplies from Caer-Dineval. He initially assumes the caravan is late. After learning of the attack, he plans to contact Ilmus and negotiate for another shipment before the snows.",
                "Gaspar_Quest", "DGASPAR.DLG");
            Person("JHONEN", "喬南", "Jhonen", "住在東避風港的漁人，反覆夢見湖中女子而無法專心過日子。湖中的艾莉西亞透過他的面容想起曾愛過的祖先，請隊伍替她轉交祖傳斷劍。",
                "An Easthaven fisherman whose dreams of a woman in the lake keep interrupting his waking life. His resemblance to an ancestor Elisia loved leads her to entrust the party with the ancestor's broken sword.",
                "SIREN_QUEST", "DJHONEN.DLG");
            Person("ELISIA", "艾莉西亞", "Elisia", "東避風港湖中的精靈，認得喬南的家族往事。她從湖底取出一把斷劍，委託隊伍轉交給喬南，也會詢問他收到信物後的反應。",
                "A spirit in the lake by Easthaven who knows Jhonen's family history. She retrieves a broken sword from the lakebed, asks the party to deliver it to Jhonen, and wants to know how he responded.",
                "SIREN_QUEST", "DELISIA.DLG");
            Person("GHEREG", "葛里克", "Ghereg", "遊蕩到庫達哈山口的食人魔。頭痛使他無法繼續回應一個呼喚。願意聽他說話的隊伍可向阿倫多打聽食人魔適用的配方，再回來告訴他。",
                "An ogre who wanders into Kuldahar Pass. A severe headache keeps him from answering a call. A party willing to hear him out can ask Arundel for a remedy suited to ogres and bring the recipe back.",
                "Ghereg_Head", "DOGRE.DLG");
            Person("KUARUND", "阿倫多", "Arundel", "守護庫達哈大橡樹與環境均衡的德魯伊。因橡樹的暖意退縮和鎮民失蹤，他請隊伍先查陰影山谷，後轉向心之石與龍之眼。庫達哈遭襲後，垂死的他請隊伍去斷手之塔尋找拉瑞。",
                "The druid who protects Kuldahar's Great Oak and the balance of its surroundings. As the oak's warmth recedes and people vanish, he sends the party to the Vale, then after the Heartstone Gem and into Dragon's Eye. Mortally wounded after the attack on Kuldahar, he directs the party to Larrel in the Severed Hand.",
                "Vale_Quest Temple_Quest Deye_Quest Severed_Hand_Reveal", "DARUNDEL.DLG");
            Person("KRESS", "克瑞梭雷克", "Kresselack", "長眠陰影山谷主墓室的亡靈，擔心信奉歐呂爾的祭司把陵墓變成寒冷無光的牢獄。他要隊伍處理麗珊的威脅，才願意回答關於陰影山谷的問題。",
                "The spirit in the main burial chamber of the Vale of Shadows. He fears the priestess of Auril will turn his resting place into a dark, frozen prison. He demands that the party deal with Lysan before he answers questions about the Vale.",
                "KRESS_QUEST Vale_Quest", "DKRESSEL.DLG");
            Person("LYSAN", "麗珊", "Lysan", "在庫達哈酒館工作的女子，也是秘密前往陰影山谷朝拜的歐呂爾祭司。她告訴惠康自己在探親，克瑞梭雷克則視她為對墓穴和庫達哈的威脅。",
                "A woman who works at the Kuldahar tavern and secretly visits the Vale as a priestess of Auril. She tells Whitcomb she is visiting family. Kresselack sees her as a threat to both his tomb and Kuldahar.",
                "KRESS_QUEST Lysan_Stuff", "DLYSANBA.DLG、DLYSANPR.DLG");
            Person("WHITCOMB", "惠康", "Whitcomb", "庫達哈酒館的店主，以為麗珊定期離開是去探親。若隊伍在陰影山谷識破她的身分，可回來和惠康交代下落，詢問她留在店內的物品。",
                "The Kuldahar tavern keeper believed Lysan's regular trips were family visits. After discovering who she is in the Vale, the party can tell him her fate and ask about the belongings she left at the inn.",
                "Lysan_Stuff", "DWHITCOM.DLG");
            Person("CONLAN", "康蘭", "Conlan", "庫達哈的鐵匠，兒子施密被抓到龍之眼。他在店內的箱子保管一把大鐵鎚。施密回到父親身邊後，會把開箱的鑰匙交給救他的人。",
                "Kuldahar's blacksmith and the father of Sheemish, who is taken to Dragon's Eye. He keeps a large hammer in a chest at the smithy. After Sheemish returns to his father, the boy gives his rescuers the chest key.",
                "SHEEMISH_ESCAPE", "DCONLAN.DLG、DSHEEMIS.DLG");
            Person("SHEEMISH", "施密", "Sheemish", "鐵匠康蘭的兒子，被困在龍之眼的蜥蜴人洞穴。他會模仿父親揮鎚打怪，也會等隊伍清出通往出口的路。回到庫達哈後，他親手把父親同意送出的鑰匙交給隊伍。",
                "The son of Conlan the blacksmith, trapped in the lizard man caves of Dragon's Eye. He imitates his father fighting monsters with a hammer and waits for the party to clear a route out. Back in Kuldahar he delivers the key his father offered the party.",
                "SHEEMISH_ESCAPE", "DSHEEMIS.DLG");
            Person("EGENIA", "伊吉妮雅教母", "Mother Egenia", "龍之眼中被塔洛娜信徒囚禁的教母。她希望替其他俘虜承受祭儀。隊伍救她後可以問起被囚禁的經過，之後須留意她是否已離開原處。",
                "A priestess held by the Talonites in Dragon's Eye. She is willing to undergo their ritual to protect the other captives. After rescuing her, the party can ask about her imprisonment and check where she moves from the ritual site.",
                "EGENIA_TALKED EGANIA_MOVE", "DEGENIA.DLG、D2EGEN.BCS");
            Person("PRESIO", "普里西", "Presio", "龍之眼第三層的對手，可以和要求單挑的玩家約定在橋上相見。她會要求將其他隊員移開。這個識別代號同時見於普里西與塔洛娜祭司的 CRE 資源，需配合人物和場景核對。",
                "An opponent on the third cavern level of Dragon's Eye who can agree to meet a challenger on the bridge in single combat. Presio asks the challenger to move the rest of the party away. Her script identifier also appears on a Talonite Priest CRE resource, so identify the actor and the scene together.",
                "CDPresioDuel", "DUNDLT2.DLG");
            Person("YUAN_CULTIST", "阿布恩", "Albion", "龍之眼中以艾達絲教士身分迎客的蛇人。向他追問神殿或教派的線索可揭露他對蛇神與伊蘇諾麥的效忠。這個識別代號同時由區域內其他教派生物共用。",
                "A yuan-ti who greets visitors to Dragon's Eye while posing as a priest of Eldath. Asking about the temple or cult can expose his allegiance to the serpent god and Yxunomei. Other members of the cult in this area share the same script identifier.",
                "CDTalkedAlbion Yuanti_Inferno", "DALBION.DLG");
            Person("YXUNOMEI", "伊蘇諾麥", "Yxunomei", "龍之眼深處的敵人，聚集了巨魔、蜥蜴人、蛇人及不死生物。隊伍沿神殿的失竊線索追到她的據點，戰後須取得心之石，才能帶往庫達哈繼續追查。",
                "The foe in the depths of Dragon's Eye gathered trolls, lizard men, yuan-ti, and undead. Evidence of the theft at the temple leads to her lair. After the fight, the party must claim the Heartstone Gem and take it to Kuldahar to continue the investigation.",
                "YXUNOMEI_SLAIN Arundel_Belhifet", "AR4005.BCS、DARUNDEL.DLG");
        }

        static void AddEidan()
        {
            Rule("Aldwin_Story", T("阿蔓莉雅提起旅店易主", "Amelia's story about the inn"),
                T("橡根酒窖的阿蔓莉雅知道伊丹失蹤前後，艾達溫接手了庫達哈的旅店。", "Amelia at the Root Cellar knows that Aldwin took over Kuldahar's inn around the time Eidan disappeared."),
                "DAMELIA.DLG", C(1, "聽到旅店易主的疑點", "Heard how the inn changed hands"));
            Rule("Aldwin_Eidan", T("艾達溫接手旅店的真相", "The truth about Aldwin's inn"),
                T("伊丹的遺戒刻著旅店歸屬。向艾達溫出示戒指並聽完他的解釋後，可以要求他向鎮上交代，或以保密換取住宿。", "Eidan's ring bears the inn's claim. Show it to Aldwin and hear him out, then ask him to answer to the town or bargain for lodging in exchange for silence."),
                "DALDWIN.DLG、DAMELIA.DLG",
                C(1, "以保密換取免費住宿", "Agreed to keep silent for free lodging"),
                C(2, "要求向鎮上的長老交代", "Asked Aldwin to answer to the town elders"));
            Rule("Aldwin_Explanation", T("艾達溫確認住宿安排", "Aldwin confirms the lodging arrangement"),
                T("兩種後續談話都會留下同一紀錄。以艾達溫對伊丹一事的答覆辨認實際結果。", "Both follow-up talks leave the same record. Read Aldwin's response about Eidan to identify the outcome."),
                "DALDWIN.DLG", C(1, "艾達溫談過住宿或鎮上的安排", "Aldwin discussed lodging or the town's arrangement"));
            Flow(QuestBook.Main, T("庫達哈旅店與伊丹的遺戒", "Kuldahar's inn and Eidan's ring"),
                T("在庫達哈找出旅店易主的來龍去脈。找到戒指後也可直接找艾達溫。", "Investigate how Kuldahar's inn changed hands. You can also go directly to Aldwin with the ring."),
                S(0, "Aldwin_Story", 1, "DAMELIA.DLG", "向阿蔓莉雅打聽旅店", "Ask Amelia about the inn",
                    "到暮影旅店樓上的房間找伊丹的遺戒，再回樓下問艾達溫戒指上的歸屬聲明。",
                    "Look for Eidan's Legacy Ring in an upstairs room of the Evening Shade Inn, then ask Aldwin downstairs about the inscription."),
                S(1, "Aldwin_Eidan", 1, "DALDWIN.DLG", "以保密換取住宿", "Trade silence for lodging",
                    "選擇替艾達溫保密後，可以向他要求免費房間。查看日誌確認這筆私下約定。",
                    "After agreeing to keep Aldwin's secret, ask him for a free room. Check the journal for the private bargain."),
                S(1, "Aldwin_Eidan", 2, "DALDWIN.DLG", "要求艾達溫向鎮民交代", "Ask Aldwin to come clean",
                    "要求他向長老承認偽造所有權。之後再向他問房間，可聽到鎮民要求他拿部分盈餘回饋庫達哈。",
                    "Tell him to confess the forgery to the elders. When you ask for a room again, he can explain that the town expects a share of his profits."),
                S(1, "Aldwin_Explanation", 1, "DALDWIN.DLG", "核對談妥的住宿方式", "Check the lodging arrangement",
                    "用日誌和對話核對是免費住宿的私下約定，或艾達溫已向鎮民交代。兩條後續對話會寫入同一值。",
                    "Check the journal and dialogue for either the free-room bargain or Aldwin's agreement with the town. Both follow-ups write the same value."));
            Person("ALDWIN", "艾達溫", "Aldwin",
                "庫達哈暮影旅店的現任店主。他埋葬伊丹並偽造所有權，直到隊伍帶著伊丹的遺戒問起這件事。",
                "The current owner of Kuldahar's Evening Shade Inn buried Eidan and forged the claim. The party can confront him with Eidan's ring.",
                "Aldwin_Story Aldwin_Eidan Aldwin_Explanation", "DALDWIN.DLG");
        }
    }
}
