namespace ThreeRealms
{
    internal sealed partial class QuestProgress
    {
        static SingleStage[] AmnShared(QuestBook book,string key)
        {
            if(book==QuestBook.Main)
            {
                switch(key)
                {
                    case "EDWINMINSCFIGHT":
                        return new[]{
                            ActiveStage(1,"明斯克已宣戰。查看兩人的交戰腳本與所在位置。","Minsc has declared a fight. Check both companions' combat scripts and locations."),
                            DoneStage(2,"衝突已結算。核對兩人的狀態，失去偵測也可能結算。","The conflict has resolved. Check both companions, as losing sight of either can also end the fight.",shared:true)};
                    case "CHAPTER":
                        return new[]{
                            ConditionStage(1,"第 1 章。查看隊伍是否在地城，這會影響使魔的建議。","Chapter 1. Check whether the party is in a dungeon to identify the familiar's advice."),
                            ConditionStage(2,"第 2 章。核對籌款進度與交款紀錄。","Chapter 2. Check funds raised and payments made."),
                            ConditionStage(3,"第 3 章。查日誌確認接受了哪一方的委託。","Chapter 3. Check the journal for the faction you agreed to help."),
                            ConditionStage(4,"第 4 章。查看法術要塞的救援進度。","Chapter 4. Check the rescue at Spellhold."),
                            ConditionStage(5,"第 5 章。查看幽暗地域的逃離路線。","Chapter 5. Check escape routes in the Underdark."),
                            ConditionStage(6,"第 6 章。核對進入精靈之都的條件。","Chapter 6. Check the requirements for entering the elven city."),
                            ConditionStage(7,"第 7 章。核對地獄試煉與開門進度。","Chapter 7. Check the trials in Hell and the seal on the door.")};
                    case "BD_HAVE_SOD":
                        return new[]{
                            ConditionStage(1,"符合龍矛物品共用條件。再查各件物品的 BD_SOD_IMPORT 標記與所在地。","The common Siege of Dragonspear condition matches. Check each item's BD_SOD_IMPORT flag and location.")};
                    case "MINSCWITCH":
                        return new[]{
                            ConditionStage(0,"尚無守護約定紀錄。查看明斯克的同伴對話條件。","No pledge recorded. Check the conditions for Minsc's party dialogue."),
                            ActiveStage(1,"守護約定已有紀錄。核對艾黎是否在隊，再看她的回應。","The pledge is recorded. Check whether Aerie is in the party and review her response.",shared:true)};
                    case "EDWINSEESNEVAZIAH":
                        return new[]{
                            ConditionStage(0,"尚無遭遇結算紀錄。查看艾德溫的尋卷意圖。","The encounter has no resolution recorded. Check Edwin's interest in the scroll."),
                            DoneStage(1,"墓穴巫妖的遭遇已結算。查看隊伍物品與艾德溫的尋卷反應。","The tomb lich encounter is resolved. Check the party inventory and Edwin's reaction to the scroll hunt.",shared:true)};
                    case "PLAYERHASSTRONGHOLD":
                        return new[]{
                            ConditionStage(0,"符合娜里亞邀請中的無據點條件。另查她的委託進度。","The no-stronghold condition for Nalia's invitation matches. Check her quest progress."),
                            DoneStage(1,"已有據點持有紀錄。查各地接管事件辨認據點。","Stronghold ownership is recorded. Check local takeover events to identify the holding.",shared:true)};
                    case "KEEPPLOT":
                        return new[]{
                            ActiveStage(2,"領務進入商人事件。向管家查詢陳情。","The merchant matter is pending. Ask the steward about the petition.",shared:true),
                            ActiveStage(3,"領務進入士兵事件。向管家確認處置。","The soldier's case is pending. Check the decision with the steward.",shared:true),
                            ActiveStage(4,"神職人員來訪階段。查看接見對話。","The clergy visit is scheduled. Check the audience dialogue.",shared:true),
                            ConditionStage(5,"符合索地對話的階段條件。查看羅諾爾的要求。","The land claim dialogue checks this stage. Review Roenall's demands."),
                            ActiveStage(7,"地方債務待處理。向管家核對欠款。","Local debt is pending. Check the amount with the steward.",shared:true),
                            ActiveStage(8,"已安排農民來訪。核對陳情與羅諾爾的反應。","The farmers' visit is scheduled. Check the petition and Roenall's response."),
                            ActiveStage(9,"守軍準備通報。向隊長詢問羅諾爾軍的動向。","The garrison report is due. Ask the captain about Roenall's forces.",next:11),
                            ActiveStage(11,"已接下守軍差事。查看羅諾爾軍的部署。","The defense assignment is recorded. Check the position of Roenall's forces."),
                            ActiveStage(12,"要塞過場已有紀錄。核對接管與圍城進度。","A keep transition is recorded. Check both the takeover and the siege.",shared:true),
                            ActiveStage(13,"圍城進入後續階段。向隊長回報。","The siege has reached the follow-up stage. Report to the captain.",next:15),
                            DoneStage(14,"領務已有收尾紀錄。核對據點持有與要塞地區狀態。","Estate business has a closing record. Check ownership and the keep area.",shared:true),
                            DoneStage(15,"隊長的圍城回報已記錄。向管家核對領務結局。","The captain's siege report is recorded. Check the estate outcome with the steward."),
                            ActiveStage(16,"羅諾爾的威脅已有紀錄。向管家詢問守軍安排。","Roenall's threat is recorded. Ask the steward about the defenses.",shared:true),
                            ActiveStage(20,"已安排香奈兒的請求。另查管家對值 6 的判斷。","Chanelle's request is scheduled. Check the steward's separate condition for value 6.")};
                    case "LINVAIL":
                        return new[]{
                            ConditionStage(0,"尚無交接紀錄。查看蓋蘭的交接條件。","No handoff recorded. Check Gaelan's handoff conditions."),
                            ActiveStage(1,"碼頭區交接已有紀錄。前往聯絡處查艾朗的會面進度。","The Docks referral is recorded. Visit the contact point to check the meeting with Aran.",shared:true)};
                    case "YOSHIMO_KILLED_SPELLHOLD":
                        return new[]{
                            DoneStage(1,"法術要塞的善最事件已有成就判斷所需的標記。另查心臟交還進度。","The Spellhold flag checked by the achievement script is set. Check the return of Yoshimo's heart separately.",shared:true)};
                    case "PLAYER1GREED":
                        return new[]{
                            ConditionStage(0,"尚無貪婪試煉選擇。查看背包中的劍。","No greed choice recorded. Check the inventory for the sword."),
                            DoneStage(1,"已記錄交劍釋放精靈的選擇。核對巴爾之淚的數量。","The choice to return the sword and free the genie is recorded. Count the Tears of Bhaal."),
                            ActiveStage(2,"貪婪試煉已有分支紀錄。核對精靈的狀態與試煉區域事件。","A greed branch is recorded. Check the genie and the trial area events.",shared:true)};
                    case "PLAYER1WRATH":
                        return new[]{
                            ActiveStage(1,"已選擇抵抗殺戮者化身。查看與沙洛佛克的戰鬥進度。","Resistance to the Slayer is recorded. Check the fight with Sarevok."),
                            ActiveStage(2,"已選擇接受殺戮者化身。查看變身狀態與地獄之門的條件。","Acceptance of the Slayer is recorded. Check the transformation and the door conditions.",shared:true)};
                    case "GARTRIG":
                        return new[]{
                            ActiveStage(1,"小屋會面已安排。向蓋倫詢問孩子被擄的情況。","The cabin meeting is arranged. Ask Garren about the abduction.",shared:true)};
                    case "WELLYNPEACE":
                        return new[]{
                            DoneStage(1,"玩具交還已有紀錄。查看悼念者的後續談話。","The toy's return is recorded. Check the mourner's follow-up dialogue.",shared:true)};
                }
            }
            if(book!=QuestBook.Expansion) return null;
            switch(key)
            {
                case "CHAPTER":
                    return new[]{
                        ActiveStage(8,"第 8 章。核對開場地區與同伴名單。","Chapter 8. Check the opening area and party roster.",shared:true),
                        ActiveStage(9,"第 9 章。查看阿姆凱薩與兩處巢穴的進度。","Chapter 9. Check Amkethran and both lairs.",shared:true),
                        ActiveStage(10,"第 10 章。核對終章過場與決戰進度。","Chapter 10. Check the final cutscene and battle progress.",shared:true)};
                case "PANTARMORDONE":
                    return new[]{
                        DoneStage(1,"三件長褲的鍛造已有紀錄。向鐵匠核對並查看隊伍物品。","Forging with the three pairs of trousers is recorded. Check with the smith and inspect the party inventory.",shared:true)};
                case "YOSHIMOSUMMONED":
                    return new[]{
                        ConditionStage(0,"符合向命運之靈詢問善最的紀錄條件。查看詢問選項。","The condition for asking the Fate Spirit about Yoshimo matches. Check the dialogue options."),
                        DoneStage(2,"善最的詢問階段已關閉。查看隊伍名單確認他是否在隊。","The inquiry about Yoshimo is closed. Check the roster for his presence.",shared:true)};
                case "AERIEHARDENED":
                    return new[]{
                        ConditionStage(0,"尚無態度轉變紀錄。核對薩拉都什事件條件。","No attitude change recorded. Check the Saradush event conditions."),
                        ActiveStage(1,"艾黎的態度已轉變。查看她離隊時的對話分支。","Aerie's attitude has changed. Check her departure dialogue.",shared:true)};
                case "TETHYRBATTLESTART":
                    return new[]{
                        ActiveStage(1,"宣判後的開戰標記已設定。核對士兵與隊伍的距離和視線。","The battle flag is set. Check the soldiers' distance and line of sight to the party.",shared:true)};
                case "AMGUARDLEAVE":
                    return new[]{
                        ActiveStage(1,"墓穴守衛已安排退場。查看過場與仍在場的守衛。","The tomb guards are due to leave. Check the cutscene and which guards remain.",shared:true)};
            }
            return null;
        }
    }
}
