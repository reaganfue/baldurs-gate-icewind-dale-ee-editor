namespace ThreeRealms
{
    internal static partial class IwdStory
    {
        static void AddDeep()
        {
            string parts="ASTRO1 ASTRO2 ASTRO3 ASTRO4";
            foreach(string key in parts.Split(' '))
                Rule(key,T("星盤零件 "+key,"Astrolabe part "+key),
                    T("對話交件與房間腳本接手分開記錄。交出一件後仍要找其餘三件。",
                        "The handoff and the room script are separate. Check the other three parts as well."),
                    "DGELARIT.DLG、AR5103.BCS",C(1,"交出零件","Part handed over"),C(2,"房間腳本已處理零件","Part processed by the room script"));
            Rule("HearstoneGiven",T("交出心之石","Handing over the Heartstone Gem"),
                T("拉瑞要求以心之石尋找邪惡的來源。","Larrel needs the Heartstone Gem to seek the source of the evil."),
                "DLARREL.DLG",C(1,"拉瑞收下心之石","Larrel received the gem"));
            Rule("OpenDornsDeep",T("拉瑞指出多恩地窟","Larrel identifies Dorn's Deep"),
                T("拉瑞認出矮人的故鄉。揭露目的地和隊伍實際抵達分開核對。",
                    "Larrel recognizes the dwarven homeland. Check the destination and the party's arrival separately."),
                "DLARREL.DLG、AR5101.BCS",C(1,"多恩地窟的線索","Lead to Dorn's Deep"));
            Flow(QuestBook.Main,T("斷手之塔的星盤與心之石","The Severed Hand · Astrolabe and Heartstone"),
                T("四件零件可分頭尋找。逐件交給葛拉瑞斯，待星盤修復再找拉瑞。","Collect the four pieces in any order. Give them to Gelarith and speak to Larrel after repairs."),
                S(0,"ASTRO1",1,"DGELARIT.DLG","凱勒莎的零件","Kaylessa's piece","詢問凱勒莎的請託，再把她給的零件帶回星盤。","Ask Kaylessa what she needs and take her piece to the astrolabe."),
                S(1,"ASTRO1",2,"AR5103.BCS","核對第一件安裝","Check the first fitting","留在星盤房觀察修復，再找葛拉瑞斯。","Watch the repair in the astrolabe chamber and speak to Gelarith again."),
                S(0,"ASTRO2",1,"DGELARIT.DLG","索羅諾塔的零件","Solonor Tower piece","搜查索羅諾塔，帶零件回報。","Search Solonor Tower and bring the part back."),
                S(3,"ASTRO2",2,"AR5103.BCS","核對塔中零件","Check the tower piece","等星盤房處理完交件，再核對另外三件。","Wait for the chamber to process the part and check the other three."),
                S(0,"ASTRO3",1,"DGELARIT.DLG","作戰室的零件","War room piece","回頭搜查作戰室，再向葛拉瑞斯出示零件。","Search the war rooms and show the piece to Gelarith."),
                S(5,"ASTRO3",2,"AR5103.BCS","核對作戰室零件","Check the war room piece","在星盤旁等候，再查看還欠哪件。","Wait beside the astrolabe and check which pieces are missing."),
                S(0,"ASTRO4",1,"DGELARIT.DLG","陰影身上的零件","Shadow's piece","檢查斷手之塔內不死陰影掉落的物品。","Check the loot from undead shadows in the Hand."),
                S(7,"ASTRO4",2,"AR5103.BCS","核對陰影零件","Check the shadow piece","回星盤房比對四件的處理紀錄。","Compare all four records in the astrolabe chamber."),
                S(0,"HearstoneGiven",1,"DLARREL.DLG","請拉瑞使用心之石","Ask Larrel to use the gem","確認星盤恢復運作，帶著心之石與拉瑞交談。","Confirm the astrolabe works, then take the Heartstone Gem to Larrel."),
                S(9,"OpenDornsDeep",1,"DLARREL.DLG","辨認異象中的洞穴","Identify the cave in the vision","聽完異象的解釋，詢問拉瑞能否送隊伍前往多恩地窟。","Hear Larrel out and ask him for passage to Dorn's Deep."));
            Person("LARREL","拉瑞","Larrel","斷手之塔的精靈法師。星盤修復後，他藉心之石辨認矮人的故鄉。投影也可能沿用他的代號。",
                "The elven mage of the Severed Hand uses the gem to recognize the dwarves' home once the astrolabe works. His sending can share this script.",
                "HearstoneGiven OpenDornsDeep","DLARREL.DLG");
            Person("LEHLAND","葛拉瑞斯","Gelarith","負責修復星盤，會逐件接收隊伍找回的零件。雷蘭也使用此代號，請以對話檔辨認。",
                "He fits the recovered pieces into the astrolabe. Lehland shares this script, so check the dialogue file.",parts,"DGELARIT.DLG");

            AddKaylessa();

            Rule("ArborQuestGiveN",T("植物園的請託","The arboretum request"),T("維爾斯蒂盼望廳室重現生機。","Valestis hopes to see life in the halls again."),
                "DVALESTI.DLG",C(1,"詢問如何協助植物園","Offered help with the arboretum"));
            string[] gifts={"SEEDS","WATER","BIRDS","SQUIRRELS"};
            string[] names={"種子","淨水","鳥兒","松鼠"}, aliases={"Seeds","Pure water","Birds","Squirrels"};
            var garden=new QuestStep[5];
            garden[0]=S(0,"ArborQuestGiveN",1,"DVALESTI.DLG","聆聽植物園往事","Hear the arboretum's story","聽完維爾斯蒂的故事，詢問他需要哪些東西。","Ask Valestis what he needs after hearing his story.");
            for(int i=0;i<gifts.Length;i++)
            {
                string key="ARBOR_"+gifts[i];
                string title=T("植物園的"+names[i],aliases[i]+" for the arboretum");
                Rule(key,title,T("四種物資分別記錄。回報其中一種仍需核對其他項目。","Each delivery has its own record. Check the remaining supplies separately."),
                    "DVALESTI.DLG",C(1,"已交付這項物資","This supply was delivered"));
                garden[i+1]=S(1,key,1,"DVALESTI.DLG",title,aliases[i]+" for the arboretum","在旅途中找到"+names[i]+"後，帶回斷手之塔交給維爾斯蒂。","Take the "+aliases[i].ToLowerInvariant()+" to Valestis in the Severed Hand.");
            }
            Flow(QuestBook.Main,T("重建斷手之塔植物園","Restoring the arboretum"),T("分開核對四項捐贈，不限順序。","Check the four donations in any order."),garden);
            Person("VALESTIS","維爾斯蒂","Valestis","守望斷手之塔荒廢的植物園，希望旅人帶回水、種子和小動物。",
                "The guardian of the ruined arboretum asks travelers to bring water, seeds and small animals.","ArborQuestGiveN ARBOR_SEEDS ARBOR_WATER ARBOR_BIRDS ARBOR_SQUIRRELS","DVALESTI.DLG");

            Rule("BANDOTH_QUEST",T("班多斯失蹤的學徒","Bandoth's missing apprentice"),
                T("法師在意學徒奉命尋找的銳藤抽取液。","The wizard is concerned about the razorvine extract his apprentice went to fetch."),
                "DBANDOTH.DLG",C(1,"受託尋找學徒","Asked to find the apprentice"),C(2,"回報抽取液容器","Reported the extract container"));
            Rule("Dorn_Door",T("班多斯與門的情報","Bandoth and the hidden door"),
                T("追問情報和惹怒班多斯的答覆都能設立此值。","Asking for information and provoking Bandoth can set the same flag."),
                "DBANDOTH.DLG",C(1,"門的對話標記","Door dialogue flag"));
            Rule("FORGE_ON",T("矮人熔爐","The dwarven forge"),T("熔爐與巫妖的再現需分開查驗。","Check the forge and the lich's return separately."),
                "UDTRAP3.BCS、UDLICH1.BCS",C(1,"熔爐啟動標記","Forge activation flag"));
            Flow(QuestBook.Main,T("多恩地窟上層的學徒與熔爐","Upper Dorn's Deep · Apprentice and forge"),
                T("先找學徒的下落，再查通道和矮人陵墓。","Trace the apprentice, then investigate the passage and the dwarven tombs."),
                S(0,"BANDOTH_QUEST",1,"DBANDOTH.DLG","詢問學徒的去向","Ask where the apprentice went","前往南方雙頭巨人巢穴，搜尋遺體。","Search the body in the ettin lair to the south."),
                S(1,"BANDOTH_QUEST",2,"DBANDOTH.DLG","帶回銳藤抽取液","Bring back the extract","帶容器回班多斯住處，追問通道的情報。","Take the container to Bandoth and ask about the passage."),
                S(2,"Dorn_Door",1,"DBANDOTH.DLG","查明門的線索","Check the door clue","核對班多斯答話，再搜尋隱藏通道。若只激怒他，別假定已得知開門方法。","Check Bandoth's reply and search for the hidden passage. A hostile exchange may leave you without directions."),
                S(0,"FORGE_ON",1,"UDTRAP3.BCS","調查熔爐與巫妖","Investigate the forge and lich","在陵墓向諾里那詢問巫妖，再檢查熔爐和相關物品。","Ask Norlinor about the lich in the tombs, then check the forge and the items you carry."));
            Person("BANDOTH","班多斯","Bandoth","住在地窟上層的法師。學徒未歸，他更在乎失蹤的抽取液，談判結果影響情報。",
                "This wizard in Upper Dorn's Deep values the missing extract more than the apprentice. His response depends on how you approach him.","BANDOTH_QUEST Dorn_Door","DBANDOTH.DLG");
            Person("NORLINOR","諾里那","Norlinor","在矮人陵墓守望的亡魂，可向他打聽巫妖及熔爐。","A spirit in the dwarven tombs who can explain the lich and the forge.","FORGE_ON","DNORLINO.DLG");
            AddGlacier();
            AddVoice();
            AddBeetleShield();
            AddFinale();
        }

        static void AddKaylessa()
        {
            Rule("KaylessaQuest", T("凱勒莎談起受詛咒的士兵", "Kaylessa describes her cursed soldiers"),
                T("凱勒莎握有星盤零件，希望隊伍先讓留在塔上的精靈士兵安息。這個值在她提出最後請求前就會設立。", "Kaylessa holds an astrolabe piece and wants the party to put her elven soldiers to rest. This record is set before she finishes making the request."),
                "DKAYLESS.DLG", C(1, "聽到凱勒莎提及塔上的士兵", "Heard Kaylessa describe the soldiers in her tower"));
            Rule("K_Done", T("回報凱勒莎的士兵已安息", "Reporting that Kaylessa's soldiers are at rest"),
                T("可以在她提出請託時當場回報，也可以事後回來交代。兩者都要求足夠的精靈士兵戰敗紀錄。", "Report back either during her request or on a later visit. Both replies require enough elven soldier defeats."),
                "DKAYLESS.DLG", C(1, "向凱勒莎回報士兵已安息", "Told Kaylessa her soldiers are at rest"));
            Flow(QuestBook.Main, T("凱勒莎的士兵與星盤零件", "Kaylessa's soldiers and the astrolabe piece"),
                T("凱勒莎守著星盤零件。可在登塔前詢問她，也可清完上層後再與她談。", "Kaylessa guards an astrolabe piece. Speak to her before climbing the tower or after clearing the upper floors."),
                S(0, "KaylessaQuest", 1, "DKAYLESS.DLG", "詢問凱勒莎如何取得星盤零件", "Ask Kaylessa about the astrolabe piece",
                    "登上凱勒莎之塔，處理上層受詛咒的精靈士兵。若他們已安息，可在她提出請託時直接回報。",
                    "Climb Kaylessa's Tower and put the cursed elven soldiers on the upper floors to rest. If you already did so, report that as soon as she asks."),
                S(1, "K_Done", 1, "DKAYLESS.DLG", "回報士兵已安息", "Report the soldiers are at rest",
                    "聽完凱勒莎要求最後一戰。戰後查看她留下的星盤零件，再帶去交給葛拉瑞斯。",
                    "Hear Kaylessa's request for one last fight. Afterwards, look for her astrolabe piece and take it to Gelarith."));
            Person("KAYLESSA", "凱勒莎", "Kaylessa",
                "斷手之塔的武器大師。她請隊伍讓昔日部下安息，也保管了一件拉瑞的星盤零件。",
                "The Severed Hand's weapon master asks the party to put her former soldiers to rest. She guards a piece of Larrel's astrolabe.",
                "KaylessaQuest K_Done ASTRO1", "DKAYLESS.DLG");
        }

        static void AddVoice()
        {
            Rule("CDVoiceSpoken", T("督鐸之聲說起身世", "The Voice tells his story"),
                T("初遇這具有聲音的盔甲時，可以聽它回憶自己曾是托姆的聖武士。", "On meeting the speaking armor, hear how it was once a paladin of Torm."),
                "DVOICEDA.DLG", C(1, "聽督鐸之聲談起身世", "Heard the Voice's account of his past"));
            Rule("Harken_Quest", T("哈肯的祈禱與波奎林的命令", "Harken's prayers and Poquelin's commands"),
                T("隊伍質疑哈肯奉行的是波奎林的命令，而伊爾瑪特的信條另有要求。各職業有相應的問法。", "Question Harken's obedience to Poquelin in the name of Ilmater. The available reply depends on the speaker's class."),
                "DHARKEN.DLG", C(1, "以伊爾瑪特的教義質疑哈肯", "Challenged Harken over Ilmater's teachings"));
            Rule("Voice_Quest", T("督鐸·阿那沙之聲的安息", "Laying the Voice of Durdel Anatha to rest"),
                T("尼姆談到精靈與矮人爭端的來由。質疑哈肯後可把真相告知督鐸之聲，再交遺骨安葬。摧毀神像則另有結局。",
                    "Nym explains the rift between the elves and dwarves. Challenge Harken, tell the Voice what happened, then deliver his bones for burial. Destroying the idol has a separate outcome."),
                "DNYM.DLG、DVOICEDA.DLG、DCALLIAN.DLG、lddurd01.BCS",
                C(1, "向尼姆追問多恩地窟失竊的文物", "Asked Nym about the stolen Dorn's Deep artifacts"),
                C(2, "開始向督鐸之聲解釋爭端的真相", "Began explaining the rift to the Voice"),
                C(3, "卡麗安娜已收取遺骨安葬", "Calliana took the bones for burial"),
                C(100, "摧毀神像後結束督鐸之聲的威脅", "The Voice's threat ended after the idol was destroyed"));
            Rule("Voice_No_Spawn", T("把尼姆的供詞告訴督鐸之聲", "Telling the Voice what Nym admitted"),
                T("將文物落入地精手中的始末告訴督鐸之聲，接著聽他請求安葬。", "Tell the Voice how the artifacts reached the goblins and hear his request for burial."),
                "DVOICEDA.DLG", C(1, "已向督鐸之聲說明尼姆的交易", "Told the Voice about Nym's sale"));
            Flow(QuestBook.Main, T("多恩地窟的督鐸·阿那沙之聲", "The Voice of Durdel Anatha in Dorn's Deep"),
                T("追查盔甲受命的原因。尼姆的供詞與哈肯的答話要各自取得，遊戲才會開放說明真相的回應。",
                    "Find out why the armor obeys its masters. Learn what Nym did and question Harken before the reply about the rift becomes available."),
                S(0, "Voice_Quest", 1, "DNYM.DLG", "追問尼姆偷賣文物的經過", "Ask Nym about selling the artifacts",
                    "在地底侏儒的避難所向尼姆打聽他去過的地方。聽到多恩地窟寶庫後追問，再找哈肯教士。",
                    "Ask Nym at the deep gnome refuge where he has traveled. Follow up when he mentions the treasury of Dorn's Deep, then seek Brother Harken."),
                S(0, "Harken_Quest", 1, "DHARKEN.DLG", "質問哈肯宣讀的教義", "Question Harken about his litany",
                    "找占據神殿的哈肯，詢問他儀式的目的，再以伊爾瑪特的教義質疑他的命令。若還沒聽尼姆談過文物，先去找尼姆。",
                    "Find Harken in the occupied temple and ask about the ritual. Challenge him on Ilmater's teachings. If you still need the story of the artifacts, talk to Nym."),
                S(0, "CDVoiceSpoken", 1, "DVOICEDA.DLG", "聆聽督鐸之聲的身世", "Hear the Voice's story",
                    "聽他說明調停失敗和受命的往事。再遇時，確認已取得尼姆的供詞並質疑過哈肯，才選擇提起精靈與矮人的爭端。",
                    "Hear how he failed to stop the war and was bound to obey. On the next encounter, check that you questioned both Nym and Harken before bringing up the rift."),
                S(3, "Voice_Quest", 2, "DVOICEDA.DLG", "指出精靈與矮人爭端的真相", "Explain what caused the rift",
                    "告訴督鐸之聲，尼姆偷走文物並賣給地精。談完確認是否取得遺骨，再返回庫達哈。",
                    "Tell the Voice that Nym stole the artifacts and sold them to the goblins. Finish the conversation and check for his bones before returning to Kuldahar."),
                S(4, "Voice_No_Spawn", 1, "DVOICEDA.DLG", "聽督鐸之聲請求安葬", "Hear the Voice ask for burial",
                    "等盔甲消失後查看原地是否有遺骨，再帶去庫達哈的淌血玫瑰之家。",
                    "Once the armor vanishes, check the spot for the Voice's bones and take them to the House of the Bleeding Rose in Kuldahar."),
                S(5, "Voice_Quest", 3, "DCALLIAN.DLG", "將督鐸之聲的遺骨交給卡麗安娜", "Give the Voice's bones to Calliana",
                    "向淌血玫瑰之家的卡麗安娜出示遺骨並提出安葬請求。交付後查看日誌的安葬紀錄。",
                    "Present the bones to Sister Calliana at the House of the Bleeding Rose and ask for burial. Check the journal after she takes them."),
                S(0, "Voice_Quest", 100, "lddurd01.BCS", "摧毀神像使督鐸之聲停止追擊", "End the Voice's pursuit by destroying the idol",
                    "查看摧毀神像後的日誌。這個結果會結束他的威脅，卡麗安娜的安葬回應另需遺骨及告知真相的階段。",
                    "Check the journal after destroying the idol. This ends the threat. Calliana's burial reply separately needs the bones and the stage reached by telling the Voice the truth."));
            Person("VOICE", "督鐸·阿那沙之聲", "The Voice of Durdel Anatha",
                "受困在盔甲中的托姆聖武士，受哈肯和波奎林差遣。得知尼姆的交易與哈肯的真面目後，希望隊伍帶遺骨到神殿安葬。",
                "A paladin of Torm bound to armor and commanded by Harken and Poquelin. Once told the truth about Nym and Harken, he asks for burial at a temple.",
                "CDVoiceSpoken Harken_Quest Voice_Quest Voice_No_Spawn", "DVOICEDA.DLG");
            Person("CALLIANA", "卡麗安娜女教士", "Sister Calliana",
                "在庫達哈的淌血玫瑰之家服侍伊爾瑪特。隊伍解除盔甲的束縛後，她可以收取督鐸之聲的遺骨安葬。",
                "She serves Ilmater at the House of the Bleeding Rose in Kuldahar. After the Voice is freed, she can receive his remains for burial.",
                "Voice_Quest", "DCALLIAN.DLG");
        }

        static void AddBeetleShield()
        {
            Rule("Llew_Shield", T("下流盧製作犀甲蟲盾", "Dirty Llew's rhino beetle shield"),
                T("下流盧收取甲蟲殼與費用，三天後可以向他取盾。報價隨對話分支改變。", "Dirty Llew takes a beetle shell and payment. Pick up the shield after three days. The price depends on the conversation."),
                "DDIRTYLL.DLG", C(1, "已付費並交出甲蟲殼", "Paid and handed over the beetle shell"),
                C(2, "已取回完成的犀甲蟲盾", "Picked up the finished rhino beetle shield"));
            Rule("Nym_Shield", T("尼姆替犀甲蟲盾附魔", "Nym enchants the rhino beetle shield"),
                T("尼姆收下盾與費用後會啟動三天的等待。三種付款方式共用階段，只有含匕首的報價會立即交出匕首。",
                    "Nym starts a three-day wait once he takes the shield and payment. The three prices share a stage. Only the offer that includes a dagger gives you the dagger immediately."),
                "DNYM.DLG", C(1, "尼姆已收下原盾並開始附魔", "Nym took the shield and started the enchantment"),
                C(2, "已領回尼姆附魔的犀甲蟲盾", "Collected Nym's enchanted shield"));
            Flow(QuestBook.Main, T("多恩地窟的犀甲蟲盾", "The rhino beetle shield in Dorn's Deep"),
                T("把甲蟲殼加工成盾，再決定是否請尼姆附魔。製盾與附魔各要等三天。",
                    "Turn a beetle shell into a shield and decide whether to have Nym enchant it. Crafting and enchantment each take three days."),
                S(0, "Llew_Shield", 1, "DDIRTYLL.DLG", "請下流盧以甲蟲殼製盾", "Commission a shield from Dirty Llew",
                    "帶犀甲蟲殼（HIDEBEE）詢價。男性 10000，女性魅力低於 16 要 9000，達 16 要 5000。交殼付款後等三天，另有甲蟲殼也不必重訂。",
                    "Bring a rhino beetle shell (HIDEBEE). Dirty Llew quotes 10000 to men and 9000 to women, or 5000 with Charisma 16 or higher for women. Pay once and wait three days even if you have a spare shell."),
                S(1, "Llew_Shield", 2, "DDIRTYLL.DLG", "領取犀甲蟲盾", "Collect the rhino beetle shield",
                    "確認背包有原盾。若要附魔，先和侏儒避難所的尼姆見面，再帶盾重訪他。",
                    "Check your inventory for the base shield. To have it enchanted, meet Nym in the gnome refuge, then visit him again with the shield."),
                S(2, "Nym_Shield", 1, "DNYM.DLG", "委託尼姆附魔", "Pay Nym to enchant the shield",
                    "重訪時帶上原盾（BEETSHLD）。可付 30000，議價後可付 33000 立刻拿匕首，或繼續談到 28000。三種都會收走原盾，三天後再領附魔盾。",
                    "Revisit with BEETSHLD. Pay 30000, negotiate for 33000 with an immediate dagger, or keep bargaining for 28000. All three take the base shield. Wait three days for the enchanted one."),
                S(3, "Nym_Shield", 2, "DNYM.DLG", "取回尼姆附魔的盾", "Collect Nym's enchanted shield",
                    "等附魔完成後找尼姆，選擇答覆領回盾，再核對背包中的尼姆的犀甲蟲盾 +2。",
                    "Return to Nym when the enchantment is done and answer him to take the shield. Check for Nym's Rhino Beetle Shield +2 in your inventory."));
            Person("DIRTLLEW", "下流盧", "Dirty Llew",
                "多恩地窟的工匠，以甲蟲殼製作犀甲蟲盾。隊伍可把完成的盾交給尼姆附魔。",
                "A Dorn's Deep craftsman who turns a beetle shell into a shield. You can bring the finished shield to Nym for enchantment.",
                "Llew_Shield Nym_Shield", "DDIRTYLL.DLG");
            Person("NYM", "尼姆", "Nym",
                "在地底侏儒避難所交易的卓爾商人，可替犀甲蟲盾附魔，也是督鐸之聲追查的關鍵證人。吉娜菲共用此識別代號，請用對話檔辨認。",
                "The drow trader in the deep gnome refuge can enchant the rhino beetle shield and provide evidence for the Voice's story. Ginafae shares his script identifier, so check the dialogue file.",
                "Nym_Shield Voice_Quest", "DNYM.DLG");
        }

        static void AddGlacier()
        {
            Rule("Get_Key",T("逃亡者的鑰匙","The escapees' key"),T("迦瑞思請隊伍取得出口鑰匙。猶豫、拒絕與答應各有答覆。","Gareth asks for the exit key. Hesitation, refusal and acceptance have distinct replies."),
                "DGARETH.DLG",C(1,"暫緩答覆","Decision deferred"),C(2,"拒絕取鑰匙","Declined the request"),C(3,"答應取鑰匙","Agreed to get the key"),C(4,"告知找到鑰匙","Reported finding the key"));
            Rule("Got_KeyDug",T("向克瑞希索取鑰匙","Requesting the key from Kerish"),
                T("交涉取得的線索與之後交給逃亡者的紀錄分開。","The negotiation and the later handoff to the escapees are recorded separately."),
                "DKERISH.DLG",C(1,"克瑞希交出鑰匙的答覆","Kerish's handoff reply"));
            Rule("SLAVES_FREE_1",T("逃亡者的出路","An escape route"),T("交鑰匙的同一段答覆可一併設立此值。","The same reply about the key can also set this flag."),
                "DGARETH.DLG、WTSLVRUN.BCS",C(1,"逃亡行動標記","Escape flag"));
            Flow(QuestBook.Main,T("龍牙冰川的逃亡者","Wyrm's Tooth Glacier · The escapees"),
                T("迦瑞思和克瑞希對鑰匙各有打算。交涉只是取鑰匙的一條路。","Gareth and Kerish have different plans for the key. Negotiation is one way to get it."),
                S(0,"Get_Key",1,"DGARETH.DLG","考慮迦瑞思的請求","Consider Gareth's request","回逃亡者藏身處找迦瑞思，決定是否幫忙。","Return to Gareth in the hideout and decide whether to help."),
                S(0,"Get_Key",2,"DGARETH.DLG","拒絕協助逃亡者","Turn down the escapees","若改變心意，回去確認迦瑞思是否仍願意談鑰匙。","If you change your mind, see if Gareth will discuss the key again."),
                S(0,"Get_Key",3,"DGARETH.DLG","答應協助逃亡者","Offer to help the escapees","往霜蜥蜴的據點尋找首領克瑞希。","Find Kerish, leader of the frost salamanders, in their stronghold."),
                S(3,"Got_KeyDug",1,"DKERISH.DLG","向首領交涉","Negotiate with the leader","向克瑞希索取地表出口鑰匙，再確認背包。","Ask Kerish for the key to the surface exit and check your inventory."),
                S(3,"Get_Key",4,"DGARETH.DLG","把鑰匙交給迦瑞思","Take the key to Gareth","帶鑰匙回藏身處，告訴迦瑞思已找到它。","Take the key back to the hideout and tell Gareth you have it."),
                S(5,"SLAVES_FREE_1",1,"DGARETH.DLG","核對逃亡路線","Check the escape route","回到出口查看撤離情形，交付標記無法保證所有人平安。","Check the evacuation at the exit. The handoff alone cannot confirm everyone's safety."));
            Person("GARETH","迦瑞思","Gareth","逃亡者的代表。他相信霜蜥蜴首領持有出口鑰匙，請隊伍協助同伴脫身。",
                "He speaks for the escapees and believes the frost salamander leader holds the exit key.","Get_Key SLAVES_FREE_1","DGARETH.DLG");
            Person("KERISH","克瑞希","Kerish","控制出入口的霜蜥蜴首領。即使願意給鑰匙，也會追究放跑奴隸的責任。",
                "The frost salamander leader controls access to the surface. Even if he hands over the key, he holds you responsible for escapes.","Got_KeyDug Get_Key","DKERISH.DLG");

            Rule("BEORN_QUEST",T("地底侏儒的避難所","The deep gnome refuge"),
                T("求援、救出桂洛、守村與答謝各有階段。不同地區都可能更新第三階段。",
                    "The appeal, Guello's rescue, defense and thanks have separate stages. Several areas can set stage three."),
                "DBEORN.DLG、AR8001.BCS、AR8005.BCS、DGUELLO.DLG、AR8004.BCS",
                C(1,"與貝翁商議","Discussed the situation with Beorn"),C(2,"同意幫助村民","Agreed to help the villagers"),
                C(3,"地區事件推進","Area event advanced"),C(4,"桂洛談及獲救","Guello spoke of his rescue"),
                C(5,"避難所事件更新","Refuge event updated"),C(6,"桂洛提出謝禮","Guello offered a gift"));
            Flow(QuestBook.Main,T("多恩地窟下層｜礦坑與避難所","Lower Dorn's Deep · Mines and refuge"),
                T("追查桂洛的下落，再核對村落遭襲的進度。","Track Guello through the mines and check the attack on the village."),
                S(0,"BEORN_QUEST",1,"DBEORN.DLG","聽取貝翁的請託","Hear Beorn's appeal","再問貝翁礦坑和土巨怪的威脅，確認對話選擇。","Ask Beorn about the mines and umber hulks. Check which answer you gave."),
                S(1,"BEORN_QUEST",2,"DBEORN.DLG","前往礦坑救人","Search the mines","進入礦坑尋找桂洛，調查希卡塔的威脅。","Find Guello in the mines and investigate Shikata."),
                S(2,"BEORN_QUEST",3,"AR8001.BCS","從下層入口追查","Check the lower entrance","核對入口腳本，再回避難所查看桂洛是否抵達。","Check the entrance script and look for Guello at the refuge."),
                S(2,"BEORN_QUEST",3,"AR8005.BCS","比對下層另一處觸發","Compare another area trigger","比對 AR8005 與 AR8001 的條件，單看階段無法還原行走路線。","Compare AR8005 and AR8001. The stage alone cannot identify your route."),
                S(2,"BEORN_QUEST",4,"DGUELLO.DLG","與獲救的桂洛交談","Talk to the rescued Guello","在村內向桂洛確認礦坑救援，再留意土巨怪。","Check the rescue with Guello in the village and watch for umber hulks."),
                S(5,"BEORN_QUEST",5,"AR8004.BCS","防守村落","Defend the village","搜尋避難所剩餘的敵人，戰鬥結束後再找桂洛。","Check the refuge for remaining enemies and speak to Guello after the fight."),
                S(6,"BEORN_QUEST",6,"DGUELLO.DLG","查核答謝的選擇","Check the reward decision","接受和婉拒都能到這一步。從背包或當時的對話核對選擇。","Both accepting and declining reach this stage. Check your inventory or the original conversation."));
            Person("BEORN","貝翁","Beorn","地底侏儒難民的代言人，盼隊伍從礦坑救出桂洛，保住村落。","He speaks for the deep gnome refugees and asks you to rescue Guello and defend their village.","BEORN_QUEST","DBEORN.DLG");
            Person("GUELLO","桂洛","Guello","受困礦坑的地底侏儒，獲救後能提供治療。守村後他會代表族人致謝。","Trapped in the mines, this deep gnome can offer healing after his rescue and thank you for protecting his people.","BEORN_QUEST","DGUELLO.DLG");
        }

        static void AddFinale()
        {
            Rule("Got_Joril_Badge",T("裘瑞交出的徽章","Joril's negotiated surrender"),T("當面索取與地區記錄分開查驗。","Check the conversation and the area record separately."),
                "DJORIL.DLG",C(1,"交涉取得徽章","Badge obtained through negotiation"));
            Rule("MARKETH_GONE",T("馬凱斯的離去","Marketh's departure"),
                T("放走馬凱斯的多個答覆共用此值。無法判定戒指最後的歸屬。","Several replies let Marketh leave. This value cannot identify who kept the ring."),
                "DMARKETH.DLG",C(1,"馬凱斯離場的對話","Marketh's exit dialogue"));
            string[] ids={"KRILAG","JORIL","MARKETH","MAIDEN","MALAVON","PERDIEM"};
            string[] zones={"6003","7004","8007","8011","8010","8012"};
            string[] names={"克里拉格","裘瑞","馬凱斯","依瑪蒂雅","馬拉馮","帕丁教士"};
            string[] en={"Krilag","Joril","Marketh","Ilmadia","Malavon","Brother Perdiem"};
            string[] sites={"上層獸人據點","冰巨人營地","舊皇宮","火巨人熔爐","馬拉馮的實驗室","被占據的神殿"};
            string[] places={"the orog stronghold","the frost giant camp","the old palace","the fire giant forge","Malavon's laboratory","the occupied temple"};
            var badges=new QuestStep[8];
            for(int i=0;i<ids.Length;i++)
            {
                string k=ids[i]+"_BADGE",source="AR"+zones[i]+".BCS";
                string title=T(names[i]+"的徽章",en[i]+"'s badge");
                Rule(k,title,T("此為地區腳本標記。另查背包及封印，確認徽章是否仍在或已使用。","This is an area flag. Check the inventory and seals to see whether you still carry the badge."),
                    source,C(1,"徽章地區標記已設立","Area badge flag set"));
                badges[i]=S(0,k,1,source,title,en[i]+"'s badge","回"+sites[i]+"查找徽章，再核對封印旁對應的位置。","Look for the badge in "+places[i]+", then check the corresponding seal.");
            }
            badges[6]=S(2,"Got_Joril_Badge",1,"DJORIL.DLG","核對裘瑞的談判","Check Joril's negotiation","向裘瑞提及拒交的後果，查看他是否願意交出徽章。","Discuss the consequences of refusing with Joril and see whether he yields his badge.");
            badges[7]=S(3,"MARKETH_GONE",1,"DMARKETH.DLG","核對馬凱斯的交易","Review Marketh's bargain","談妥放行前確認交出哪些物品，再核對吉娜菲的請求。","Check what he offers before letting him go and review Ginafae's request.");
            Flow(QuestBook.Main,T("六枚徽章與封印","Six badges and the seals"),T("六處可分開查找。另列兩種交涉方式，地區標記不能代替持有物。","Check six locations independently and review two negotiations. Verify the actual items as well."),badges);
            Person("JORIL","裘瑞","Joril","掌握徽章的霜巨人首領。隊伍可以向他施壓，另查徽章是否到手。","The frost giant leader can be pressured into handing over his badge. Check your inventory as well.","JORIL_BADGE Got_Joril_Badge","DJORIL.DLG");
            Person("MARKETH","馬凱斯","Marketh","盤踞舊皇宮的盜賊，會拿徽章交換自由。與吉娜菲的約定和戒指的去向仍要分開確認。","A thief in the old palace who bargains for freedom with his badge. Check the promise to Ginafae and the fate of the ring separately.","MARKETH_BADGE MARKETH_GONE","DMARKETH.DLG");
            Person("MALAVON","馬拉馮","Malavon","威脅侏儒村落的法師，實驗室內有替身。核對徽章時要分清本尊與替身。","The wizard threatening the gnome village has a double in the laboratory. Distinguish them when checking the badge.","MALAVON_BADGE BEORN_QUEST","DMALAVON.DLG");
            Person("ILMADIA","依瑪蒂雅","Maiden Ilmadia","與火巨人同守熔爐的徽章持有人。她的區域和矮人陵墓的熔爐分開查閱。","This badge holder guards the forge with the fire giants. Her area is separate from the forge at the dwarven tombs.","MAIDEN_BADGE","DILMADIA.DLG");

            Rule("POQUELIN_HOSTILE",T("波奎林的敵對階段","Poquelin's hostility"),T("教士腳本分段更新，尚須核對隊伍是否返回東避風港。","The priest's script advances in stages. Check separately whether the party returned to Easthaven."),
                "LDPOQUE1.BCS",C(1,"教士敵對開端","Hostility begins"),C(3,"教士敵對後段","Later hostility stage"));
            Rule("FREED_EVERARD",T("艾弗若與傑羅德之石","Everard and Jerrod's Stone"),T("從破除入口符印到犧牲的談話，留意塔中與神殿的場景。","Follow the conversations about the glyphs and sacrifice in the tower and temple."),
                "DEVERARD.DLG",C(1,"取得進塔指示","Received tower directions"),C(2,"尋找通往聖石的路","Seeking a route to the stone"),C(3,"聽見犧牲的決定","Heard the decision to sacrifice"));
            Rule("KILL_FAKE_POMAB",T("波馬的幻影","Pomab's doubles"),T("塔內腳本可反覆設定和清除此值。","The tower script can set and reset this flag."),
                "AR1103.BCS",C(1,"幻影處理中","Double being processed"));
            Rule("END_PORTAL",T("最終傳送門","The final portal"),T("過場和戰鬥腳本共用此值。仍須核對戰鬥結果。","Cutscenes and combat share this record. Check the outcome of the battle separately."),
                "EEPOQCT1.BCS、EEENDCT4.BCS、DBELHIFE.DLG",C(1,"傳送門過場","Portal scene"),C(2,"傳送門後續","Portal aftermath"));
            Flow(QuestBook.Main,T("重返東避風港與最終傳送門","Return to Easthaven and the final portal"),
                T("從地窟追查教士，到塔中阻止拜萊菲特。各階段仍需在遊戲中觸發。","Pursue the priest from the depths and confront Belhifet in the tower. Trigger each scene in game."),
                S(0,"POQUELIN_HOSTILE",1,"LDPOQUE1.BCS","對峙波奎林","Confront Poquelin","核對六枚徽章與封印，再進入教士所在的房間。","Check the six badges and seals and enter the priest's chamber."),
                S(1,"POQUELIN_HOSTILE",3,"LDPOQUE1.BCS","追查教士去向","Follow the priest","等地窟遭遇結束後，確認隊伍所在地，再回東避風港尋找倖存者。","After the encounter, check your location and look for survivors in Easthaven."),
                S(2,"FREED_EVERARD",1,"DEVERARD.DLG","取得塔門符號","Learn the glyph at the door","與艾弗若交談，查看冰封入口的符號。","Speak with Everard and inspect the glyph at the frozen entrance."),
                S(2,"FREED_EVERARD",2,"DEVERARD.DLG","另尋通路","Seek another way in","往塔上層尋找通往傑羅德之石的路，再向艾弗若報告。","Search the upper floors for a way to Jerrod's Stone and report to Everard."),
                S(2,"KILL_FAKE_POMAB",1,"AR1103.BCS","辨認波馬的幻影","Distinguish Pomab's doubles","在塔內辨認真正的對手。這個旗標會重設，請查看現場。","Identify the real opponent in the tower. Check the scene as this flag can reset."),
                S(5,"END_PORTAL",1,"EEPOQCT1.BCS","目擊傳送門","Witness the portal","留意塔頂的對話和艾弗若是否出現。","Watch the dialogue at the top and check for Everard."),
                S(6,"FREED_EVERARD",3,"DEVERARD.DLG","見證艾弗若的決定","Witness Everard's decision","聽完他談傑羅德的犧牲，等待過場結束。","Hear his account of Jerrod's sacrifice and wait for the scene to end."),
                S(7,"END_PORTAL",2,"EEENDCT4.BCS","迎戰拜萊菲特","Face Belhifet","核對拜萊菲特的後續對話，完成戰鬥後以結局過場確認結果。","Check Belhifet's next speech. Confirm the outcome from the ending after the battle."));
            Person("POQUELIN","波奎林教士","Revered Brother Poquelin","失蹤教士的線索一路引向地窟深處。與他的衝突延續到東避風港。","The missing priest's trail leads into the depths. The confrontation continues in Easthaven.","POQUELIN_HOSTILE","LDPOQUE1.BCS");
            Person("EVERARD","艾弗若","Everard","東避風港的坦帕斯祭司。重返故鄉後，他協助隊伍進塔，重新思量傑羅德的犧牲。","This priest of Tempus helps the returning party enter the tower and reconsiders the meaning of Jerrod's sacrifice.","Know_Everard Jered_Stone FREED_EVERARD END_PORTAL","DEVERARD.DLG");
            Person("EEBELHI1","拜萊菲特","Belhifet","在塔頂揭示陰謀的敵手。傳送門階段與他的戰敗分開記錄。","He reveals his plot atop the tower. Portal stages and his defeat are recorded separately.","END_PORTAL","DBELHIFE.DLG");
        }
    }
}
