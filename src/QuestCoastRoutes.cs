namespace ThreeRealms
{
    internal sealed partial class QuestProgress
    {
        static QuestFact CoastRoute(RouteEvidence e)
        {
            switch (e.Key)
            {
                case "DRIZZTFIGHT":
                    if (e.Has("HELPEDDRIZZT")) return e.DoneAt("HELPEDDRIZZT","崔斯特饒過隊伍後離場。","Drizzt spared the party and left.");
                    if (e.Read("DRIZZTGNOLLS",12)) return e.Active("豺狼人計數達十二，找崔斯特談戰果。","At twelve gnolls, speak to Drizzt.");
                    if (e.Has("HELPDRIZZT")) return e.Active("已出手協助，戰後找崔斯特。","You helped. Speak to Drizzt after the fight.");
                    return e.Active("交戰開始，攻擊豺狼人可協助崔斯特。","Combat began. Attack the gnolls to help Drizzt.","HELPDRIZZT");
                case "HURGANQUEST":
                    if (e.Has("HURGANDEMON")) return e.Active("查明惡魔死訊後找霍根按約領賞。","Confirm the demon's death and claim the agreed reward from Hurgan.");
                    if (e.Has("CULT1")) return e.Active("匕首被奪，回報霍根。","Report the stolen dagger to Hurgan.","HURGANDEMON");
                    if (e.Has("DURLAGSCLEARED")) return e.Active("死亡騎士已死，查背包中的匕首。","The Death Knight is dead. Check your pack for the dagger.");
                    return e.Active("查杜拉格之塔的匕首，報價仍待結算。","Seek the dagger in Durlag's Tower. The offer records no payout.");
                case "BRUNQUEST":
                    if (e.Has("FOUNDNATHAN")) return e.DoneAt("FOUNDNATHAN","已回報死訊，再談可查贈金選項。","Nathan's death was reported. Speak again about a donation.");
                    return e.Active("沿農場西側足跡尋找南森，帶遺體回報。","Follow the tracks west of the farm and return Nathan's body.","FOUNDNATHAN");
                case "CHECKEDSEVENSUNS":
                    if (e.Has("SCARMISSION") && !e.Has("SCARMISSION",1,2,8)) return e.Active("史卡另有差事紀錄，查七太陽回報與商人生死。","Scar has a separate assignment record. Check the Seven Suns report and survivors.");
                    if (e.Has("SCARMISSION",8)) return e.Active("曾拒絕調查，向史卡詢問後續。","The investigation was declined. Consult Scar again.");
                    if (e.Has("SCARMISSION",2)) return e.Active("已進入回報階段，查變形怪死數及傑索生死。","Check the doppelganger toll and Jhasso's fate for the follow-up report.");
                    if (e.Has("CHECKEDSEVENSUNS",2)) return e.Active("調查已有進展，向史卡回報。","Report the Seven Suns findings to Scar.");
                    return e.Active("前往七太陽商盟詢問屋內人物。","Question the occupants of the Seven Suns.","CHECKEDSEVENSUNS",2);
                case "TALKEDTODREPPIN":
                    if (e.Has("HELPDREPPIN")) return e.DoneAt("HELPDREPPIN","已交出一瓶解毒藥。","One antidote was handed over.");
                    return e.Active("帶解毒藥 POTN20 給卓平。","Bring antidote POTN20 to Dreppin.","HELPDREPPIN");
                case "TALKEDTOGARRICK":
                    if (e.Has("SILKEPAY")) return e.DoneAt("SILKEPAY","喜兒可已付酬。","Silke paid the agreed fee.");
                    if (e.Has("SILKEFIGHTOVER")) return e.Active("衝突已結算，查喜兒可與商人生死再談報酬或招募。","Check Silke and the merchants' survival before discussing payment or recruitment.");
                    if (e.Has("ATTACKEDSILKE")) return e.Active("喜兒可已敵對，查看戰後加瑞克的答覆。","Silke is hostile. Consult Garrick after combat.");
                    if (e.Has("ATTACKEDMERCHANT")) return e.Active("商人遭攻擊，戰後找喜兒可談報酬。","The merchants were attacked. Ask Silke about payment after combat.");
                    if (e.Has("SILKEJOB")) return e.Active("商人出現，決定是否接受喜兒可的要求。","The merchants appeared. Decide whether to follow Silke's orders.");
                    return e.Active("隨加瑞克見喜兒可，確認委託條件。","Meet Silke with Garrick and confirm the terms.","SILKEJOB");
                case "SHARTEELFIGHT":
                    if (e.Has("BEATSHARTEEL",5)) return e.DoneAt("BEATSHARTEEL","勝後婉拒招募，她已離場。","Recruitment was declined after victory. She left.");
                    if (e.Has("BEATSHARTEEL",2)) return e.Active("單挑獲勝，和莎兒－蒂爾談招募。","Duel won. Discuss recruitment with Shar-Teel.");
                    if (e.Has("BEATSHARTEEL",3)) return e.Active("已支付敗金，詢問再戰條件。","The loss was paid for. Ask about a rematch.");
                    if (e.Has("BEATSHARTEEL",1)) return e.Active("單挑落敗，找她談賭金。","Duel lost. Speak to her about the wager.","BEATSHARTEEL",3);
                    return e.Active("已應戰，等地區腳本判定單挑勝負。","The challenge was accepted. Await the duel result.");
                case "CORANWYVERN":
                    if (e.Has("CORANWYVERN",2) && !e.Has("WYVERNP")) return e.Active("科朗逾期離隊，另查能否持頭顱領賞。","Coran left after the deadline. Check the head for a separate bounty.");
                    if (e.Has("WYVERNP")) return e.DoneAt("WYVERNP","凱達斯已收頭顱並發賞。","Keldath accepted the head and paid the bounty.");
                    if (e.Has("CORANREWARD")) return e.Active("已談戰果，帶翼龍頭顱回寺廟。","After the hunt discussion, take the wyvern head to the temple.","WYVERNP");
                    return e.Active("科朗已催促，八天內追獵指定翼龍。","Coran gave a reminder. Hunt the designated wyvern within eight days.");
                case "HELPLUSSELYN":
                    if (e.Has("LUSSELYNGAVEGOLD")) return e.DoneAt("LUSSELYNGAVEGOLD","賭約已付酬 160 金幣。","The wager paid out 160 gold.");
                    return e.Active("已付賭金，擊倒指定史萊姆後回報。","Stake paid. Report back after defeating Jellmul.","LUSSELYNGAVEGOLD");
                case "BD_ARKION_QUEST":
                    if (e.Has("HELPARKION")) return e.DoneAt("HELPARKION","阿肯恩已結算，金額依交付條件而異。","Arkion settled the job. Payment varies by delivery.");
                    return e.Active("到下水道找 MISC79 或 MISC80 交給阿肯恩。","Retrieve MISC79 or MISC80 from the sewers for Arkion.","HELPARKION");
                case "TALKEDTOMAYOR":
                    if (e.Has("TALKEDTOMULAHEY")) return e.DoneAt("TALKEDTOMULAHEY","已和木拉交談，戰果另查死亡紀錄。","Mulahey spoke. Check his death record separately.");
                    if (e.Has("GUARDMINEPERMISSION")) return e.Active("守衛放行，深入礦坑找木拉。","The guard granted entry. Find Mulahey inside.","TALKEDTOMULAHEY");
                    if (e.Has("EMERSONPERMISSION")) return e.Active("已獲許可，向入口守衛通報。","Show Emerson's permission to the mine guard.","GUARDMINEPERMISSION");
                    return e.Active("已談礦業危機，向艾默森申請入礦。","The crisis was discussed. Ask Emerson for entry.","EMERSONPERMISSION");
                case "ENTEREDBEREGOST":
                    int visits=e.Count(1,"ENTEREDBEREGOST","ENTEREDBANDITCAMP","ENTEREDBALDURSGATE");
                    if (visits==3) return e.Done("3/3 三地均已抵達。","3/3 destinations reached.");
                    string destination=!e.Has("ENTEREDBEREGOST") ? "貝爾苟斯特" : !e.Has("ENTEREDBANDITCAMP") ? "強盜營地" : "博德之門";
                    string place=!e.Has("ENTEREDBEREGOST") ? "Beregost" : !e.Has("ENTEREDBANDITCAMP") ? "the Bandit Camp" : "Baldur's Gate";
                    return e.Active(visits+"/3 尚可前往"+destination+"。",visits+"/3 Visit "+place+".");
                case "JOINEDBANDITS":
                    if (e.Has("BEATTAZOK")) return e.DoneAt("BEATTAZOK","考驗結果已核對，查看營地人物反應。","The trial result was checked. Inspect camp reactions.");
                    if (e.Has("FOUGHTTAZOK")) return e.Active("已與塔佐克交手，查考驗答覆。","Check Tazok's trial response after combat.");
                    if (e.Has("TAZOKSAYS")) return e.Active("引介條件成立，找塔佐克。","Meet Tazok under the introduction conditions.");
                    if (e.Has("JOINEDBANDITS",1,4)) return e.Active("泰文引介，避免攻擊強盜並跟隨他。","Follow Teven and avoid attacking the bandits.");
                    return e.Active("跟隨萊肯，避免攻擊強盜。","Follow Raiken without attacking bandits.");
                case "BD_KIVANS_REVENGE":
                    if (e.Has("FINDBANDITS",2)) return e.DoneAt("FINDBANDITS","營地調查後續已處理，另查塔佐克生死。","Camp follow-up recorded. Check Tazok's survival separately.");
                    if (e.Has("FOUGHTTAZOK")) return e.Active("已和塔佐克交手，向齊馮查營地調查。","Ask Kivan about camp findings after facing Tazok.");
                    if (e.Has("FINDBANDITS",1)) return e.Active("齊馮已催促，盡快調查強盜營地。","Kivan urged you to investigate the camp.","FINDBANDITS",2);
                    return e.Active("已問復仇動機，追查營地中的塔佐克。","Motive discussed. Track Tazok at the camp.");
                case "SPOKETOKHALID":
                    if (e.Has("VISITNASHKELL",4)) return e.FailedAt("VISITNASHKELL","逾期離隊答覆已記錄。","The overdue departure was recorded.");
                    if (e.Has("VISITNASHKELL",2,3)) return e.Active("已受催促，立即帶薩爾前往那西凱。","After the reminder, take Xzar to Nashkel promptly.");
                    if (e.Has("VISITNASHKELL",1)) return e.Active("已約定同行，帶兩人前往那西凱。","Travel to Nashkel with the pair as agreed.");
                    if (e.Has("SPOKETOXZAR")) return e.Active("已和薩爾打招呼，詢問同行意願。","Ask Xzar about travelling together.","VISITNASHKELL");
                    return e.Active("已招呼卡立德一行，另可在野外接觸薩爾。","Khalid's group was greeted. Xzar has a separate wilderness encounter.");
                case "MINEFLOOD":
                    if (e.Has("YESLICKFIGHT")) return e.Active("兩名矮人交戰，查凱根與亞斯力克生死。","Check Kagain and Yeslick after their clash.");
                    if (e.Has("MINEFLOOD",2)) return e.FailedAt("MINEFLOOD","淹礦再度逾期，亞斯力克已離隊。","Yeslick left after the second flooding deadline.");
                    if (e.Has("MINEFLOOD")) return e.Active("已催促淹礦，儘速處理礦坑水閘。","Act on Yeslick's reminder at the floodgate.");
                    if (e.Has("YESLIKENOTDORN",2)) return e.Active("已表明需要多恩，查亞斯力克是否同行。","Dorn was retained. Check Yeslick's party status.");
                    return e.Active("亞斯力克提出異議，決定多恩去留。","Yeslick objected. Decide whether Dorn stays.");
                case "SPOKENTOSCAR":
                    if (e.Has("BD_SCAR_PAPERWORK")) return e.DoneAt("BD_SCAR_PAPERWORK","軍營安排已記錄，獎勵依回報而定。","Barracks arrangements recorded. Rewards depend on the report.");
                    if (e.Has("DOPPLEGANGER")) return e.Active("變形怪已暴露，找史卡回報調查。","Report the exposed doppelganger to Scar.");
                    if (e.Has("TALKEDTOSCAR")) return e.Active("已獲引介，向賈索說明來意。","Explain Scar's referral to Jhasso.");
                    if (e.Has("METSCAR")) return e.Active("已見史卡，詢問七陽商盟位置。","Ask Scar where to find the Seven Suns.","TALKEDTOSCAR");
                    return e.Active("已答覆城門問話，接續與史卡會面。","Gate questions answered. Meet Scar.","METSCAR");
                case "TALKEDTOALDETH":
                    if (e.Has("ALDETHMOVE")) return e.DoneAt("ALDETHMOVE","森林談話已結束，查商人協會引介。","Forest discussion ended. Check for a League introduction.");
                    if (e.Has("SENIYADXP")) return e.DoneAt("SENIYADXP","德魯伊方面的回報已記錄。","The druids' report was recorded.");
                    if (e.Has("DEFUSEDDRUIDS")) return e.Active("獵人獲准離開，回覆艾德斯。","Hunters may leave. Speak to Aldeth.");
                    if (e.Has("KILLEDDRUIDS")) return e.Active("爭端計數含放行或戰鬥，查雙方生死。","Check survivors. The tally can include peaceful release or combat.");
                    return e.Active("已聽求援，向瑟尼雅詢問爭端。","Hear Seniyad's account of the dispute.");
                case "ALDETHMOVE":
                    if (e.Has("FLAMALENEMY")) return e.Active("艾德斯已敵對，另查隊長能否接報。","Aldeth is hostile. Check whether the captain accepts evidence.");
                    if (e.Has("HELPALDETH",2) && e.Has("HELPBRANDILAR",3)) return e.Done("兩位委託人都已談過善後。","Both patrons discussed the aftermath.");
                    if (e.Has("LIEDBRANDILAR",2)) return e.Active("協會已處理隱瞞，查看守衛反應。","The League processed the concealment. Check guard reactions.");
                    if (e.Has("LIEDBRANDILAR",1)) return e.Active("已隱瞞調查，留意協會內的守衛。","Investigation concealed. Watch the League guards.","LIEDBRANDILAR",2);
                    if (e.Has("HELPBRANDILAR",2)) return e.Active("已向隊長提交證據，再談事後處理。","Evidence presented. Ask the captain about the aftermath.","HELPBRANDILAR",3);
                    if (e.Has("HELPBRANDILAR",1)) return e.Active("搜查協會文件，向隊長出示變形怪證據。","Find documents proving infiltration for the captain.","HELPBRANDILAR",2);
                    if (e.Has("HELPALDETH",2)) return e.DoneAt("HELPALDETH","艾德斯已致謝，隊長回應另查。","Aldeth gave thanks. The captain's response is separate.");
                    if (e.Has("BRANDILARDENIED")) return e.Active("拒絕隊長，回找艾德斯交代調查。","After declining the captain, report to Aldeth.");
                    if (e.Has("TALKTOBRANDILAR",1)) return e.Active("已獲引介，找守衛隊長說明來意。","Explain the referral to the guard captain.","TALKTOBRANDILAR",2);
                    if (e.Has("STARTALDETHCUTSCENE",2)) return e.Active("已出示文件，查協會中的變形怪。","Documents shown. Investigate the League doppelgangers.");
                    return e.Active("在協會詢問艾德斯與隊長的調查需求。","Discuss the inquiry with Aldeth and Brandilar at the League.");
                case "LOTHANDERMOVE":
                    if (e.Has("PARTYCURED")) return e.DoneAt("PARTYCURED","中毒倒數已解除。","The poison countdown ended.");
                    if (e.Has("MAREKMOVE")) return e.Active("已取得半份解藥，追查馬雷克的另一半。","One half obtained. Seek Marek for the rest.");
                    if (e.Has("DIVINERASKED",2)) return e.Active("前往水后神殿詢問解除方法。","Ask at the Water Queen's temple about lifting the geas.");
                    if (e.Has("DIVINERASKED",1)) return e.Active("已問到女祭司，向羅山達確認神殿。","Confirm the priestess's temple with Lothander.","DIVINERASKED",2);
                    if (e.Has("LOTHANDERMOVE",9)) return e.Active("曾問其他話題，查解除誓約的線索。","Another topic was chosen. Look for leads on the geas.");
                    if (e.Has("LOTHANDERMOVE",1)) return e.Active("向預言師詢問解除誓約。","Ask the diviner about the geas.","DIVINERASKED");
                    if (e.Has("HELPLOTHANDER")) return e.Active("跟隨羅山達去見預言師。","Follow Lothander to the diviner.","LOTHANDERMOVE",1);
                    return e.Active("已收到警告，找羅山達問解毒方法。","Warning received. Ask Lothander for a cure.");
                case "TALKEDTOALATOS":
                    if (e.Has("ATTACKEDTHIEVES")) return e.Active("公會敵對，查看那倫是否仍願協助。","Guild hostile. Check Narlen's willingness to help.");
                    if (e.Has("NARLENMOVE",9)) return e.DoneAt("NARLENMOVE","已談公會衝突後續。","The guild confrontation was discussed.");
                    if (e.Has("NARLENMOVE",10,11)) return e.Active("合作中斷，確認那倫是否敵對。","Cooperation broke down. Check Narlen's hostility.");
                    if (e.Has("RESARATTACK")) return e.Active("利沙爾翻臉，查能否請那倫介入。","Resar turned hostile. Check if Narlen can intervene.");
                    if (e.Has("NARLENMOVE",7,8)) return e.Active("已交寶石或請求協助，查看公會衝突後續。","Check the guild fallout after delivery or intervention.");
                    if (e.Has("NARLENMOVE",6)) return e.Active("交物不足，向那倫確認後果。","Ask Narlen about the incomplete haul.");
                    if (e.Has("NARLENMOVE",4,5)) return e.Active("第二場偷竊已安排，帶寶石回報。","Second job arranged. Return with the gem.");
                    if (e.Has("NARLENMOVE",1,2,3)) return e.Active("黃昏赴約，在第一處把風。","Meet at dusk and stand watch for the first job.");
                    if (e.Has("HELPALATOS")) return e.Active("查宅邸的指定物品，再找阿拉托斯。","Check the estate for the requested items and return to Alatos.");
                    if (e.Has("TALKEDTONARLEN")) return e.Active("和那倫約定黃昏接頭。","Arrange a dusk meeting with Narlen.","NARLENMOVE");
                    return e.Active("向阿拉托斯詢問宅邸差事。","Ask Alatos about the estate job.","HELPALATOS");
                case "DELTHYRMOVE":
                    if (e.Has("ELTANMOVE",2)) return e.DoneAt("ELTANMOVE","已和安置後的伊爾坦談過。","You spoke to Eltan after resettlement.");
                    if (e.Has("ELTANMOVE",1)) return e.Active("到港務官處和伊爾坦交談。","Speak to Eltan at the harbormaster's.","ELTANMOVE",2);
                    if (e.Has("BROUGHTELTAN")) return e.Active("港務官已接收公爵，查安置情況。","The harbormaster received the duke. Check his placement.","ELTANMOVE");
                    if (e.Has("DELTHYRMOVE",2)) return e.Active("旅店已再談，救出公爵後送至港務官處。","Inn meeting recorded. Bring the rescued duke to the harbormaster.","BROUGHTELTAN");
                    return e.Active("赴三個老酒桶旅店談救援。","Discuss the rescue at the Three Old Kegs.","DELTHYRMOVE",2);
                case "HUSAMMOVE":
                    if (e.Has("HUSAMMOVE",7)) return e.DoneAt("HUSAMMOVE","回報後霍山前往官邸。","Husam headed to the palace after the report.");
                    if (e.Has("KILLASSASINS",2)) return e.DoneAt("KILLASSASINS","已回報兩名刺客死亡。","Both assassins were reported dead.");
                    if (e.Has("HUSAMMOVE",100,10)) return e.Active("合作受阻，自行調查刺客。","Cooperation broke down. Investigate the assassins independently.");
                    if (e.Has("KILLASSASINS",1)) return e.Active("確認兩名刺客死訊後回報霍山。","Confirm both deaths and report to Husam.","KILLASSASINS",2);
                    if (e.Has("HUSAMMOVE",6)) return e.Active("查伊爾瑪特神殿地窖的刺客。","Investigate the assassins in Ilmater's cellar.");
                    if (e.Has("HUSAMMOVE",55,99)) return e.Active("在港區和霍山談合作條件。","Discuss terms with Husam at the docks.");
                    if (e.Has("HUSAMMOVE",5)) return e.Active("依約赴港區。","Go to the docks as agreed.","HUSAMMOVE",55);
                    return e.Active("初次接洽後再找霍山談史卡。","Ask Husam about Scar after first contact.");
                case "DORNCDEV":
                    if (e.Has("DORNTARIS",4)) return e.DoneAt("DORNTARIS","塔里斯線索談話已結束。","Taris's lead discussion ended.");
                    if (e.Has("DORNTARIS")) return e.Active("繼續問塔里斯關於克瑞爾與哈加爾。","Ask Taris about Kryll and Hagar.");
                    if (e.Has("DORNCDEV",3)) return e.Active("已答應留意塔里斯，前往港區。","Seek Taris at the docks as agreed.");
                    if (e.Has("DORNCDEV",2)) return e.Active("和多恩談塔里斯。","Discuss Taris with Dorn.","DORNCDEV",3);
                    return e.Active("讓多恩留隊等候旅途對話。","Keep Dorn along until his travel conversation.","DORNCDEV",2);
                case "NEERA_START":
                    if (e.Has("NEERA_PLOT",2)) return e.DoneAt("NEERA_PLOT","已答應聽請求，追查阿多伊。","Request heard. Follow the lead to Adoy.");
                    if (e.Has("NEERA_PLOT",1)) return e.Active("已談同行，等涅拉提出請求。","Wait for Neera's request after the travel talk.","NEERA_PLOT",2);
                    if (e.Has("NEERAPARTY")) return e.Active("已招募，讓涅拉在隊旅行。","Travel with Neera after recruitment.","NEERA_PLOT");
                    return e.Active("已回應解圍，和涅拉談入隊。","Discuss recruitment with Neera after the rescue.","NEERAPARTY");
                case "GOBLINS_KILLED":
                    if (e.Has("EKANDO_DEAD")) return e.DoneAt("EKANDO_DEAD","洞穴戰後已處理，向馬格瑞布核對地精。","Cave aftermath processed. Check the goblin tally with Magreb.");
                    if (e.Has("ADOY_MET_PARTY")) return e.Active("已見阿多伊，查艾坎多爾戰況。","Adoy met. Check the battle with Ekandor.","EKANDO_DEAD");
                    return e.Active("已記地精計數，往洞穴找阿多伊。","Goblin tally recorded. Find Adoy in the cave.","ADOY_MET_PARTY");
                case "SORREM_SEVEN_SUNS":
                    if (e.Has("ATTACKED_SORREM",3)) return e.DoneAt("ATTACKED_SORREM","已和拉薩德談戰後線索，字條持有另查。","Rasaad discussed the lead. Check the note in inventory.");
                    if (e.Has("ATTACKED_SORREM",2)) return e.Active("拉薩德已知死訊，和他談線索。","Rasaad recognized the death. Discuss the clue.","ATTACKED_SORREM",3);
                    if (e.Has("SORREM_SEVEN_SUNS",8)) return e.Active("字條已安排，搜尋現場並找拉薩德。","Search for the scripted note and consult Rasaad.");
                    if (e.Has("ATTACKED_SORREM",1)) return e.Active("索雷姆敵對，戰後讓拉薩德在隊。","Sorrem is hostile. Keep Rasaad for the aftermath.");
                    if (e.Has("SORREM_SEVEN_SUNS",6,7)) return e.Active("伏襲已啟動，查索雷姆生死。","Ambush triggered. Check Sorrem's survival.");
                    if (e.Has("SORREM_SEVEN_SUNS",5)) return e.Active("暗月人物就位，向索雷姆接話。","Dark Moon agents in place. Speak to Sorrem.","SORREM_SEVEN_SUNS",6);
                    if (e.Has("SORREM_SEVEN_SUNS",4)) return e.Active("鑰匙已交，進入市場等候伏兵。","Key handed over. Enter the market for the ambush.","SORREM_SEVEN_SUNS",5);
                    return e.Active("索雷姆答應帶路，接談鑰匙。","Sorrem agreed to guide you. Discuss the key.","SORREM_SEVEN_SUNS",4);
                case "APPLICANTS_CHARGE":
                    if (e.Has("APPLICANTS_ESCAPE") && e.Has("APPLICANTS_CHARGE")) return e.Conflict("同時記有勸離與衝鋒，查看各人去向。","Both escape and charge recorded. Check individual outcomes.");
                    if (e.Has("APPLICANTS_ESCAPE")) return e.DoneAt("APPLICANTS_ESCAPE","已勸祈求者離開暗月。","Applicants were urged to leave the Dark Moon.");
                    if (e.Has("APPLICANTS_CHARGE",2)) return e.DoneAt("APPLICANTS_CHARGE","武僧已敵對，參戰者生死另查。","The monks turned hostile. Check individual survival separately.");
                    if (e.Has("APPLICANTS_CHARGE")) return e.Active("已鼓動衝鋒，查看暗月武僧回應。","Charge urged. Check the Dark Moon response.","APPLICANTS_CHARGE",2);
                    return e.Active("詢問祈求者是否離開暗月。","Ask applicants about leaving the Dark Moon.");
                case "ELDOTHMOVE":
                    if (e.Has("ESTATEATTACKED",2)) return e.DoneAt("ESTATEATTACKED","質問後史姬離隊。","Skie left the party after the confrontation.");
                    if (e.Has("ESTATEATTACKED",1)) return e.Active("回答史姬對宅邸死訊的質問。","Answer Skie's questions about the estate deaths.","ESTATEATTACKED",2);
                    if (e.Has("SKIEGONE")) return e.DoneAt("SKIEGONE","史姬離場，守衛已安排。","Skie left and guards were arranged.");
                    if (e.Has("RESCUEDSKIE")) return e.DoneAt("RESCUEDSKIE","亞多士已見史姬，離場另查。","Eldoth met Skie. Departure is separate.");
                    if (e.Has("FINDELDOTH")) return e.Active("已告知來意，讓亞多士與史姬會面。","Bring Eldoth to Skie after explaining his purpose.","RESCUEDSKIE");
                    if (e.Has("ELDOTHMOVE",2,3)) return e.Active("已進宅邸，向史姬說明來意。","Inside the estate, explain the plan to Skie.","FINDELDOTH");
                    if (e.Has("SILVERSHIELDESTATE",2)) return e.Active("走北側密門進宅。","Enter through the northern secret door.","ELDOTHMOVE",2);
                    return e.Active("隨亞多士前往銀盾宅邸，確認入口。","Follow Eldoth to the estate and locate the entrance.");
                case "MINSC_WITH_DYNAHEIR":
                    if (e.Has("HANDLE_IT_YOURSELVES",2)) return e.DoneAt("HANDLE_IT_YOURSELVES","已答覆回隊請求，查目前名單確認去留。","Return request answered. Check the roster for the decision.");
                    if (e.Has("EDWINFIGHT2",2)) return e.Active("戰後對話已啟動，聽戴娜黑說明。","Hear Dynaheir's post-combat dialogue.");
                    if (e.Has("EDWINABANDONED")) return e.Active("艾德溫自行離開，留意後續計時。","Edwin left alone. Watch for his timed follow-up.");
                    if (e.Has("EDWINFIGHT2",1)) return e.Active("已交戰，停戰後讓戴娜黑接話。","Let Dynaheir speak once fighting stops.","EDWINFIGHT2",2);
                    if (e.Has("EDWINFIGHT")) return e.Active("戴娜黑提出威脅，決定如何處理兩人爭執。","Dynaheir issued a threat. Decide how to handle the dispute.");
                    if (e.Has("HANDLE_IT_YOURSELVES")) return e.Active("已交兩人自行處理，查戰鬥結果。","The pair were left to resolve matters. Check the fight.");
                    if (e.Has("BEENINPARTYTOGETHER")) return e.Active("曾同意同行，查兩人是否仍在隊。","Joint travel was accepted. Check the current roster.");
                    if (e.Has("BD_ACCEPTED_EDWIN_QUEST")) return e.Active("已受託，限期內尋找戴娜黑並決定立場。","Find Dynaheir before Edwin's deadline and choose a side.");
                    return e.Active("明斯克與戴娜黑可聯動，分隊前核對兩人位置。","Check Minsc and Dynaheir's locations before separating the pair.");
                case "METMENDAS":
                    if (e.Has("BD_MENDAS_QUEST_FINISHED")) return e.DoneAt("BD_MENDAS_QUEST_FINISHED","返航後已對質。","The return confrontation was recorded.");
                    if (e.Has("TALKEDTOMENDAS",4)) return e.Active("碼頭已談，返島之旅結束後回找曼達斯。","Dock meeting recorded. Confront Mendas after returning from the island.","BD_MENDAS_QUEST_FINISHED");
                    if (e.Has("READYTOSAIL")) return e.Active("船程已談妥，到碼頭找曼達斯。","Passage arranged. Meet Mendas at the dock.","TALKEDTOMENDAS",4);
                    if (e.Has("TALKEDTOMENDAS",3)) return e.Active("海圖已交，談妥登船時間。","Charts delivered. Agree on departure.","READYTOSAIL");
                    if (e.Has("TRANION",1)) return e.Active("先找巴洛酒處理欠款。","Find the ale to settle the debt.","TRANION",2);
                    if (e.Has("TRANION",2)) return e.Active("已還債，取得海圖後交回曼達斯。","Debt settled. Return the charts to Mendas.","TALKEDTOMENDAS",3);
                    if (e.Has("CHARTQUEST")) return e.Active("港區已得知委託，尋找海圖保管人。","Find the charts' keeper at the docks.");
                    if (e.Has("TALKEDTOMENDAS",2)) return e.Active("已接尋圖委託，前往港區。","Chart job accepted. Visit the docks.","CHARTQUEST");
                    return e.Active("在烏葛斯胡渣向曼達斯詢問海圖。","Ask Mendas about the charts in Ulgoth's Beard.","TALKEDTOMENDAS",2);
                case "KAISHAS1":
                    if (e.Has("INFECTED")) return e.DoneAt("INFECTED","凱莎已揭露感染，村民反應另查。","Kaishas revealed the infection. Villager reactions are separate.");
                    if (e.Has("SCLAHLQUEST",2)) return e.Active("拉爾已道謝，回報凱莎討伐結果。","Lahl gave thanks. Report the hunt to Kaishas.");
                    if (e.Has("SCLAHLQUEST",1)) return e.Active("已談討伐，擊倒卡羅葛後找拉爾。","Return to Lahl after defeating Karoug.","SCLAHLQUEST",2);
                    if (e.Has("KAISHAS1")) return e.Active("已接調查，前往船骸查怪物。","Investigate the creatures at the wreck for Kaishas.");
                    return e.Active("已和村民談話，向凱莎詢問船骸威脅。","After the village talk, ask Kaishas about the wreck.");
                case "DRATALK":
                    if (e.Has("DRADEELHELP")) return e.DoneAt("DRADEELHELP","已將魔法書交回德拉迪爾。","Dradeel received the spellbook.");
                    if (e.Has("DRAQUEST")) return e.Active("到船骸尋回魔法書交給德拉迪爾。","Bring the spellbook from the wreck to Dradeel.","DRADEELHELP");
                    if (e.Has("OHDRADEELINFO")) return e.Active("得到船難線索，向凱莎追問。","Ask Kaishas about the shipwreck lead.");
                    return e.Active("向德拉迪爾詢問船難與失書。","Ask Dradeel about the wreck and his lost book.");
                case "MARAQUEST":
                    if (e.Has("MARADONE")) return e.DoneAt("MARADONE","孩子已回到瑪拉立身邊。","The child returned to Maralee.");
                    return e.Active("前往船骸尋找皮拉丹並帶回。","Find Peladan at the wreck and bring him back.","MARADONE");
                case "FARTALK":
                    if (e.Has("GOTDOLL")) return e.DoneAt("GOTDOLL","娃娃已交還法欣。","Farthing received the doll.");
                    if (e.Has("FARDOLL")) return e.Active("尋回娃娃，交給法欣。","Find the doll and return it to Farthing.","GOTDOLL");
                    if (e.Has("FARTALK",2)) return e.Active("狩獵話題未談攏，確認法欣能否再談。","The hunt discussion stalled. Check whether Farthing will talk again.");
                    return e.Active("法欣提及娃娃，詢問失物下落。","Ask Farthing about the lost doll.","FARDOLL");
                case "ENTEREDDURLAG":
                    if (e.Has("IKE",9)) return e.DoneAt("IKE","已選購買結界石的答覆。","The purchase response was chosen.");
                    if (e.Has("IKE",8)) return e.DoneAt("IKE","交易答覆結束，查看背包確認結界石。","Exchange ended. Check inventory for the wardstone.");
                    if (e.Has("IKE",7)) return e.Active("旅客已受警告，決定是否交易。","Tourists warned. Decide whether to trade.");
                    if (e.Has("IKE",5,6)) return e.Active("已談內殿或陷阱，留意旅客警告。","After the ward or trap briefing, watch for the warning.");
                    if (e.Has("IKE",2,3,4)) return e.Active("跟隨伊克聽入侵與內殿說明。","Follow Ike for the invasion and sanctuary stories.");
                    if (e.Has("IKE",1)) return e.Active("已報名，到塔外再見伊克。","Tour booked. Meet Ike outside the tower.","IKE",2);
                    if (e.Has("BD_SPOKE_TO_IKE")) return e.Active("已聽介紹，詢問伊克報名條件。","Ask Ike about booking the tour.","IKE");
                    return e.Active("塔外影片已觸發，在塔外查看旅行團。","Exterior movie triggered. Look for the tour at the tower.");
                case "DURTOMB":
                    if (e.Has("BD_DURTOMBX")) return e.DoneAt("BD_DURTOMBX","返回過場已移動隊伍。","The return scene moved the party.");
                    if (e.Has("DURTOMBX")) return e.Active("問答已完成，等返回過場。","Answers complete. Await the return scene.","BD_DURTOMBX");
                    if (e.Has("BD_DURTOMBTELE")) return e.Active("傳入完成，回答石像問題。","Transport complete. Answer the statue.","DURTOMBX");
                    if (e.Has("DURTOMBTELE")) return e.Active("傳入啟動，等隊伍移動。","Transport started. Await movement.","BD_DURTOMBTELE");
                    return e.Active("已觸碰石棺，查傳送過場。","Sarcophagus touched. Check the transport scene.","DURTOMBTELE");
                case "HELPRAMAZITH":
                    if (e.Has("HELPRAMAZITH",6)) return e.FailedAt("HELPRAMAZITH","交付期限已過。","The delivery deadline expired.");
                    if (e.Has("HELPRAMAZITH",5)) return e.FailedAt("HELPRAMAZITH","阿貝拉死亡或離場後出現敵對答覆。","Hostile response after Abela's death or departure.");
                    if (e.Has("HELPRAMAZITH",3)) return e.DoneAt("HELPRAMAZITH","已談轉交後酬謝。","Post-transfer reward discussed.");
                    if (e.Has("HELPRAMAZITH",2)) return e.Active("已交阿貝拉，詢問酬謝。","Abela delivered. Ask about payment.","HELPRAMAZITH",3);
                    if (e.Has("ABELANOTEXISTS")) return e.Active("阿貝拉已離場，另查釋放或死亡。","Abela departed. Check release or death separately.");
                    if (e.Has("HELPRAMAZITH",4)) return e.Active("暫拒委託，可再和拉瑪西斯交涉。","Offer declined for now. Revisit Ramazith.");
                    return e.Active("前往瑞奇法斯特住處，決定阿貝拉去留。","At Ragefast's home, decide Abela's fate.");
                case "TENYAHIT":
                    if (e.Has("TENAPPEAR")) return e.DoneAt("TENAPPEAR","守衛已去請坦雅，等候會談。","The guard fetched Tenya. Await the audience.");
                    if (e.Has("TALKEDTOTENYA")) return e.Active("再訪神殿，請守衛找坦雅。","Revisit the temple and ask for Tenya.","TENAPPEAR");
                    if (e.Has("HOSTILEFISHERMEN")) return e.Active("漁民已敵對，查背包中的祭器。","Fishermen hostile. Check inventory for the bowl.");
                    if (e.Has("RETURNEDTOTELMAN")) return e.Active("已再談泰爾曼，查祭器與漁民反應。","Telmen consulted again. Check the bowl and fishermen.");
                    if (e.Has("TENYAHIT",2)) return e.Active("已聽辯解，回漁民處追問祭器。","Question the fishermen about the bowl after hearing Tenya.");
                    return e.Active("坦雅受襲，聽她辯解。","Hear Tenya's defense after the attack.","TENYAHIT",2);
                case "HELPJALANTHA":
                    if (e.Has("RETURNEDBOOK")) return e.DoneAt("RETURNEDBOOK","已用經文換卷軸，對受制隊友使用。","Book exchanged. Use the scroll on the affected companion.");
                    return e.Active("取回經文交給賈藍沙換卷軸。","Bring the tome to Jalantha for the scroll.","RETURNEDBOOK");
                case "CHARLESTONMOVED":
                    if (e.Has("HELPGALLOR",2)) return e.DoneAt("HELPGALLOR","已向加勒交付神器。","The artifact was delivered to Gallor.");
                    if (e.Has("BETRAYGALLOR")) return e.DoneAt("BETRAYGALLOR","已向查爾斯頓揭發加勒。","Gallor was exposed to Charleston.");
                    if (e.Has("HELPGALLOR",1)) return e.Active("已聽交易，決定揭發加勒或交付神器。","Decide whether to expose Gallor or deliver the artifact.");
                    if (e.Has("TALKEDTOCHARLESTON",2)) return e.DoneAt("TALKEDTOCHARLESTON","已聽完挖掘事故解釋。","The dig accident was explained.");
                    if (e.Has("TALKEDTOCHARLESTON",1)) return e.Active("請查爾斯頓解釋事故。","Ask Charleston to explain the accident.","TALKEDTOCHARLESTON",2);
                    if (e.Has("CHARLESTONMOVED",2)) return e.Active("挖掘後已交談，查事故過場。","Post-dig meeting recorded. Check the accident scene.");
                    if (e.Has("HELPCHARLESTON")) return e.Active("已接護衛，前往挖掘場保護隊伍。","Escort accepted. Protect the dig team.");
                    return e.Active("查挖掘場的護衛約定，移動或開價都可另行發生。","Check escort terms at the dig. Travel and quotes are separate.");
                case "AREANAAMOUNT":
                    if (e.Has("BLACKMAILEDNOBLEWOMAN")) return e.Active("已約再見，赴約談勒索款。","Meet again to discuss the blackmail payment.");
                    if (e.Has("ACCEPTEDJOB",2)) return e.DoneAt("ACCEPTEDJOB","委託已結案，付款與否另查。","Job closed. Check payment separately.");
                    if (e.Has("CHARMEDCYRDEMAC")) return e.Active("已知勒索手法，決定是否反向勒索。","Decide whether to use Cyrdemac's own blackmail scheme.");
                    if (e.Has("ACCEPTEDJOB",1)) return e.Active("已接案，找賽狄麥克調查勒索。","Investigate Cyrdemac's blackmail after accepting.");
                    return e.Active("已記金額，向亞麗安娜確認差事。","Amount recorded. Confirm the job with Areana.");
                case "BASSILUSDEAD":
                    if (e.Has("BASSILUSDEAD",2) && e.Has("WYVERNP")) return e.Done("2/2 聖徽與翼龍頭賞金均已結算。","2/2 Both symbol and wyvern bounties settled.");
                    if (e.Has("BASSILUSDEAD",2)) return e.Active("1/2 聖徽已交，翼龍頭另交凱達斯。","1/2 Symbol delivered. Bring the wyvern head to Keldath.","WYVERNP");
                    return e.Active("1/2 翼龍已領賞，另交巴西勒斯聖徽。","1/2 Wyvern paid. Deliver Bassilus's holy symbol.","BASSILUSDEAD",2);
                case "STARTEDPHEIRKASQUEST":
                    if (e.Has("HELPPHEIRKAS")) return e.DoneAt("HELPPHEIRKAS","已交回艾吉儂的斗篷。","Algernon's cloak was handed over.");
                    return e.Active("取得艾吉儂的斗篷後回報菲爾卡斯。","Bring Algernon's cloak to Pheirkas.","HELPPHEIRKAS");
                case "HELPHENTOLD":
                    if (e.Has("TALKEDTOREVENANT",2)) return e.DoneAt("TALKEDTOREVENANT","亡者已再度索要，歸還與否另查背包。","Second demand recorded. Check inventory for actual return.");
                    if (e.Has("TALKEDTOREVENANT",1)) return e.Active("亡者初次索要並敵對，留意再次討還。","The revenant turned hostile on first demand. Watch for another.","TALKEDTOREVENANT",2);
                    return e.Active("已接手匕首，帶回墓穴見亡者。","Take the dagger to the revenant in the tomb.","TALKEDTOREVENANT");
            }
            return null;
        }
    }
}
