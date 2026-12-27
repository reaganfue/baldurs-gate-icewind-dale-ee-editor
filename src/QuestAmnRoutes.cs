namespace ThreeRealms
{
    internal sealed partial class QuestProgress
    {
        static QuestFact AmnRoute(RouteEvidence e)
        {
            switch (e.Key)
            {
                case "DRIZZTENCOUNTER":
                    if (e.Has("ATTACKEDDRIZZT")) return e.FailedAt("ATTACKEDDRIZZT","墓園有攻擊紀錄，崔斯特的支援受阻。", "The graveyard attack jeopardizes Drizzt's aid.");
                    if (e.Has("DRIZZTFIGHTBODHI")) return e.DoneAt("DRIZZTFIGHTBODHI","崔斯特答應合作。到墓園地下確認援軍。", "Drizzt agreed to help. Check for allies below the graveyard.");
                    if (e.Has("DRIZZTENCOUNTER")) return e.Active("與崔斯特談討伐芭荻的計畫。", "Discuss the attack on Bodhi with Drizzt.");
                    return e.Active("裝備可能引出質問，先確認返程遭遇。", "The gear may prompt questions. Check the return encounter.", "DRIZZTENCOUNTER");
                case "PLAYERLOOKSLIKEDROW":
                    if (e.Has("SOLAUFEINJOB", 9)) return e.DoneAt("SOLAUFEINJOB","已選擇放走索勞紛。", "You chose to spare Solaufein.");
                    if (e.Has("SOLAUFEINJOB", 8)) return e.Active("菲里要斗篷，與索勞紛商量去留。", "Phaere wants the cloak. Discuss escape with Solaufein.", "SOLAUFEINJOB", 9);
                    if (e.Has("PHAEREJOB", 3)) return e.Active("按菲里的指示到平台找眼魔。", "Follow Phaere's orders at the beholder platform.");
                    if (e.Has("SOLAUFEINJOB", 2)) return e.Active("趕赴營救菲里的集合處。", "Meet the rescue party for Phaere.");
                    if (e.Has("UDPHATIMERON")) return e.Active("菲里的期限已啟用，核對當前差事。", "Check which of Phaere's orders is timed.");
                    return e.Active("以卓爾偽裝入城找索勞紛。", "Enter in disguise and meet Solaufein.", "SOLAUFEINJOB", 2);
                case "NALIAWENTTOFUNERAL":
                    if (e.Has("NALIAISAEAPLOTDONE")) return e.DoneAt("NALIAISAEAPLOTDONE","案件已結，娜里亞獲准離開。", "The case is closed and Nalia can leave.");
                    if (e.Has("ROENALCONVICT")) return e.Active("已交證據，向柯格伊格確認放人決定。", "Evidence submitted. Ask Corgeig about Nalia's release.", "NALIAISAEAPLOTDONE");
                    if (e.Has("NALIAARRESTED")) return e.Active("娜里亞被捕，蒐集伊賽亞的罪證交給柯格伊格。", "Gather evidence against Isaea for Corgeig.", "ROENALCONVICT");
                    if (e.Has("ISAEANALIA")) return e.Active("伊賽亞已出面，留意拘捕事件。", "Isaea has appeared. Watch for the arrest.", "NALIAARRESTED");
                    return e.Active("娜里亞赴葬禮，留意伊賽亞出面。", "Watch for Isaea at the funeral.", "ISAEANALIA");
                case "TIRISJOB":
                    if (e.Has("TIRISJOB", 2)) return e.FailedAt("TIRISJOB","提瑞斯已告知萊莎死訊。", "Tiris reported Raissa's death.");
                    if (e.Has("TANNERPLOT2", 5)) return e.DoneAt("TANNERPLOT2","萊莎已恢復原狀。", "Raissa has been restored.");
                    if (e.Has("TANNERPLOT2", 4)) return e.Active("萊莎逃走，向提瑞斯打聽結果。", "Raissa fled. Ask Tiris what happened.");
                    if (e.Has("TANNERPLOT2", 6)) return e.Active("提瑞斯自行幫忙，向他查問萊莎近況。", "Tiris went to help. Ask him about Raissa.");
                    if (e.Has("TIRISJOB", 1)) return e.Active("循皮匠線索尋找萊莎，準備復原術。", "Follow the tanner's trail and prepare Restoration for Raissa.");
                    return e.Active("曾拒絕協助，可再問提瑞斯尋人一事。", "Revisit the request you declined with Tiris.", "TIRISJOB");
                case "HAERDALISPLOTSTARTED":
                    if (e.Has("PLANARPRISON", 2)) return e.DoneAt("PLANARPRISON","劇團救援後的會談已記錄。", "The post-rescue meeting is recorded.");
                    if (e.Has("PLANARPRISON", 1)) return e.Active("前往位面監獄救回劇團。", "Rescue the troupe from the Planar Prison.", "PLANARPRISON", 2);
                    if (e.Has("HAERDALISGEMQUEST", 5)) return e.Active("海爾達利已離隊，到劇院查劇團去向。", "Haer'Dalis left. Check the troupe at the theater.");
                    if (e.Has("HAERDALISGEMQUEST", 2)) return e.Active("已找到寶石，返回劇院。", "Return to the theater with the gem.");
                    if (e.Has("HAERDALISFREE")) return e.Active("海爾達利已自由，找回寶石。", "Haer'Dalis is free. Recover the gem.", "HAERDALISGEMQUEST", 2);
                    return e.Active("劇團求助，找梅克拉斯解除控制。", "Find Mekrath to free Haer'Dalis.", "HAERDALISFREE");
                case "JAHEIRABANDITPLOT":
                    if (e.Has("ELMINSTERFORGIVES")) return e.DoneAt("ELMINSTERFORGIVES","特明斯艾爾已完成交付。", "Terminsel completed the handover.");
                    if (e.Has("TERMINSELSPAWN", 5)) return e.Active("等待特明斯艾爾第二次來訪。", "Await Terminsel's second visit.", "ELMINSTERFORGIVES");
                    if (e.Has("TERMINSELSPAWN", 3)) return e.Active("基地再談後留意特明斯艾爾回訪。", "Watch for Terminsel after the Harper meeting.", "TERMINSELSPAWN", 5);
                    if (e.Has("TERMINSELSPAWN", 1)) return e.Active("首次來訪已安排，查看特明斯艾爾的談話。", "Look for Terminsel's first visit.");
                    if (e.Has("HARPERFIGHT")) return e.Active("基地發生衝突，留意特明斯艾爾來訪。", "Watch for Terminsel after the Harper clash.");
                    if (e.Has("JAHEIRAHARPERPLOT", 3)) return e.Active("與賈希拉去豎琴手基地。", "Go to the Harper Hold with Jaheira.");
                    if (e.Has("JAHEIRARETURNS")) return e.Active("在隊伍附近等賈希拉說明召見。", "Wait nearby for Jaheira's summons.", "JAHEIRAHARPERPLOT", 3);
                    if (e.Has("JAHEIRAHARPERPLOT")) return e.Active("休息後查看賈希拉是否返回。", "Rest and check for Jaheira's return.", "JAHEIRARETURNS");
                    if (e.Has("JAHEIRABANDITPLOT", 2)) return e.Active("處理強盜挾持，召見另查。", "Resolve the bandit ambush. Check the summons separately.", "JAHEIRABANDITPLOT", 9);
                    return e.Active("強盜事件已收尾，另查豎琴手傳令。", "The ambush ended. Check separately for a Harper messenger.");
                case "CERNDIGAROL":
                    if (e.Has("CERNDSPAWNAFTERBABYDELIVERED", 2)) return e.DoneAt("CERNDSPAWNAFTERBABYDELIVERED","聖林重聚已就緒。", "The reunion at the grove is ready.");
                    if (e.Has("CERNDSPAWNAFTERBABYDELIVERED", 1)) return e.Active("到德魯伊聖林等瑟恩重聚。", "Await Cernd at the grove.", "CERNDSPAWNAFTERBABYDELIVERED", 2);
                    if (e.Has("CERNDBABY")) return e.Active("瑟恩帶孩子去聖林，稍後回訪。", "Cernd took the child to the grove. Return later.", "CERNDSPAWNAFTERBABYDELIVERED");
                    if (e.Has("TALKEDTOCERNDNANNY")) return e.Active("依保姆線索找回孩子。", "Follow the nanny's lead to recover the child.", "CERNDBABY");
                    if (e.Has("CERNDNANNY")) return e.Active("聽保姆解釋孩子的處境。", "Hear the nanny's account.", "TALKEDTOCERNDNANNY");
                    if (e.Has("CERNDIGAROL", 3)) return e.Active("到舊居追查保姆。", "Look for the nanny at the old home.");
                    if (e.Has("CERNDPLOT")) return e.Active("與瑟恩追查家人下落。", "Trace Cernd's family with him.");
                    return e.Active("找依葛洛談瑟恩的舊居。", "Ask Igarol about Cernd's old home.", "CERNDIGAROL", 3);
                case "YOSHIMOSHADOWTROUBLE":
                    if (e.Has("YOSHIMOS_HEART")) return e.DoneAt("YOSHIMOS_HEART","已將心臟交還伊爾瑪特教會。", "The church of Ilmater received the heart.");
                    if (e.Has("YOSHIMOTELEPORT")) return e.Active("轉場條件啟用，返城後核對心臟去向。", "The transition is enabled. Check the heart upon return.");
                    if (e.Has("YOSHIMOANDHISBETRAYAL")) return e.Active("善最的背叛對話已啟動，留意要塞轉場。", "Watch for the asylum transition after Yoshimo's betrayal.");
                    return e.Active("雷諾爾認出善最，另查法術要塞的會面。", "Renal recognized Yoshimo. Check the Spellhold meeting separately.");
                case "JANMOVE":
                    if (e.Has("JANLISSAPLOT", 21)) return e.DoneAt("JANLISSAPLOT","姚恩的家事已進入收尾。", "Jan's family story reached its closing scene.");
                    if (e.Has("JANLISSAPLOT", 10)) return e.Active("回姚恩家確認女孩的近況。", "Return to Jan's home to check on the girl.", "JANLISSAPLOT", 21);
                    if (e.Has("SCLJYSS")) return e.Active("赴約找潛藏者。", "Attend the meeting with the Hidden.", "JANLISSAPLOT", 10);
                    if (e.Has("JANLISSAPLOT", 8)) return e.Active("循傑哈特線索請潔斯堤安排會面。", "Follow Gerhardt's lead and ask Jysstev for a meeting.", "SCLJYSS");
                    if (e.Has("JANLISSAPLOT", 7)) return e.Active("姚恩陪莉薩，去找傑哈特。", "Find Gerhardt while Jan stays with Lissa.", "JANLISSAPLOT", 8);
                    if (e.Has("JANALONE")) return e.Active("姚恩自行處理，回家問他結果。", "Jan went alone. Check on him at home.");
                    if (e.Has("JANLISSAPLOT", 2)) return e.Active("與姚恩商量如何幫莉薩。", "Discuss helping Lissa with Jan.");
                    if (e.Has("JANFREE")) return e.Active("已記錄獲釋，帶姚恩同行留意比洛來信。", "Release recorded. Travel with Jan and watch for Beeloo.");
                    return e.Active("逮捕分支已開，去監獄找姚恩。", "Check on Jan in prison.", "JANFREE");
                case "EDWINWANTSSCROLL":
                    if (e.Has("DEGARDANREWARDS")) return e.Active("迪加丹可以談報酬，向他核對交付。", "Discuss payment with Degardan.");
                    if (e.Has("TURNEDINEDWIN")) return e.FailedAt("TURNEDINEDWIN","艾德溫已指責隊伍出賣他。", "Edwin accused the party of betrayal.");
                    if (e.Has("TALKEDDEGARDAN", 3)) return e.Active("艾德溫宣戰，處理迪加丹的反擊。", "Edwin declared war. Face Degardan.");
                    if (e.Has("TALKEDDEGARDAN", 2)) return e.Active("核對解除變身後的交涉。", "Check the confrontation after the reversal.");
                    if (e.Has("TALKEDDEGARDAN", 1)) return e.Active("留意迪加丹再訪。", "Watch for Degardan's return.");
                    if (e.Has("EDWINTALKEDABOUTSCROLL")) return e.Active("搜索貴族墓穴裡的卷軸。", "Search the noble tombs for the scroll.");
                    return e.Active("問艾德溫耐色之卷藏在哪裡。", "Ask Edwin where the Nether Scroll lies.", "EDWINTALKEDABOUTSCROLL", 2);
                case "BEHOLDERPLOT":
                    if (e.Has("BEHOLDERPLOT", 2)) return e.DoneAt("BEHOLDERPLOT","已向神殿回報教派覆滅。", "The cult's destruction was reported to the temple.");
                    if (e.Has("UNSEEINGEYE", 2)) return e.Active("盲目之眼已死，回神殿報告。", "Report the Unseeing Eye's death to the temple.", "BEHOLDERPLOT", 2);
                    if (e.Has("UNSEEINGEYE", 1)) return e.Active("教派交戰，確認盲目之眼生死。", "Check the Eye's fate amid the fighting.", "UNSEEINGEYE", 2);
                    if (e.Has("GAALJOB")) return e.Active("依加爾的委託尋找權杖。", "Search for the rod requested by Gaal.");
                    return e.Active("到下水道調查教派，找加爾談話。", "Investigate the sewer cult and speak to Gaal.");
                case "OHN_TELANA_PLOT":
                    if (e.Has("OHN_DAXUS_EXIT_INN", 2)) return e.DoneAt("OHN_DAXUS_EXIT_INN","帶達克薩斯離店的過場已開始。", "The inn departure scene started.");
                    if (e.Has("OHN_DAXUS_EXIT_INN", 1)) return e.Active("戰後與達克薩斯商量離店。", "Discuss leaving the inn with Daxus.", "OHN_DAXUS_EXIT_INN", 2);
                    if (e.Has("OHN_DAXUS_ESCAPES")) return e.DoneAt("OHN_DAXUS_ESCAPES","達克薩斯已用護符傳送。", "Daxus teleported via the amulet.");
                    if (e.Has("OHN_TELANA_PLOT", 4)) return e.Active("已要求離場，確認護符或戰後退路。", "Check the amulet or the exit after battle.");
                    if (e.Has("OHN_TELANA_PLOT", 3)) return e.Active("演出開始，請達克薩斯離場。", "Ask Daxus to leave the performance.", "OHN_TELANA_PLOT", 4);
                    if (e.Has("OHN_TELANA_PLOT", 2)) return e.Active("到旅店等達克薩斯演出。", "Await Daxus's show at the inn.", "OHN_TELANA_PLOT", 3);
                    return e.Active("暫拒差事，可再找特拉娜接應達克薩斯。", "Revisit Telana to accept the rescue.", "OHN_TELANA_PLOT", 2);
                case "OHR_PLOT":
                    if (e.Has("OHR_TFT_OUTCOME", 1)) return e.DoneAt("OHR_TFT_OUTCOME","已支持拉薩德相信蘇倫，威爾遜另查。", "You backed Rasaad's faith in Selune. Check Wilson separately.");
                    if (e.Has("OHR_TFT_OUTCOME", 2)) return e.DoneAt("OHR_TFT_OUTCOME","已談及疑慮或暫擱信仰話題。", "Doubts were raised or faith set aside.");
                    if (e.Has("OHR_PLOT", 6)) return e.Active("教派衝突已收束，詢問拉薩德的信仰。", "Discuss faith with Rasaad after the conflict.");
                    if (e.Has("OHR_PLOT", 5)) return e.Active("達拉松被揭穿，處理神廟衝突。", "Resolve the temple clash after exposing the deception.", "OHR_PLOT", 6);
                    if (e.Has("OHR_PLOT", 4)) return e.Active("在神廟內查明教派真相。", "Investigate the cult inside the temple.");
                    if (e.Has("OHR_PLOT", 3)) return e.Active("進入雙聖教派神廟。", "Enter the Twofold Truth temple.", "OHR_PLOT", 4);
                    if (e.Has("OHR_PLOT", 2)) return e.Active("循線找到神廟入口。", "Trace the route to the temple.", "OHR_PLOT", 3);
                    if (e.Has("OHR_PLOT", 1)) return e.Active("向教派成員追查阿羅戈斯。", "Question cultists about Alorgoth.", "OHR_PLOT", 2);
                    if (e.Has("OHR_WILSON_PLOT", 3)) return e.DoneAt("OHR_WILSON_PLOT","已與威爾遜重逢，教派結果另查。", "Wilson reunion recorded. Check the cult separately.");
                    return e.Active("到神廟區域找威爾遜會合。", "Meet Wilson in the temple area.");
                case "PALA":
                    if (e.Has("PALACUREFOUND", 4)) return e.DoneAt("PALACUREFOUND","已與瑪茲談帕拉好轉。", "Mazzy discussed Pala's recovery.");
                    if (e.Has("PALACURED")) return e.Active("醒來計時已結算，問瑪茲病情。", "Ask Mazzy about Pala after the waking timer.", "PALACUREFOUND", 4);
                    if (e.Has("PALACUREFOUND", 3)) return e.Active("解毒後等帕拉醒來。", "Wait for Pala to wake after treatment.", "PALACURED");
                    if (e.Has("PALACUREFOUND", 2)) return e.Active("已帶藥回家，確認解毒後續。", "Check the treatment at home.", "PALACUREFOUND", 3);
                    if (e.Has("PALACUREFOUND", 1)) return e.Active("帶疑似解藥回帕拉家。", "Take the suspected antidote home.", "PALACUREFOUND", 2);
                    if (e.Has("MAZZYDEADALLFAILED")) return e.Active("已啟用備援，回家確認帕拉病情。", "Check Pala at home after the fallback.");
                    if (e.Has("MAZZYNOCURE")) return e.Active("解毒受阻，回家查看備援處理。", "Check the fallback at home after the delay.");
                    if (e.Has("PALA", 3)) return e.Active("在渥金神殿找藥瓶。", "Search Waukeen's temple for the vial.", "PALACUREFOUND");
                    if (e.Has("PALA", 2)) return e.Active("查問中毒與渥金神殿的關聯。", "Trace the poisoning to Waukeen's temple.", "PALA", 3);
                    return e.Active("隨丹諾回家確認帕拉病情。", "Follow Danno home to check on Pala.", "PALA", 2);
                case "GORFBYSTANDER":
                    if (e.Has("MAZZYWONFIGHT") && e.Has("GORFWONFIGHT")) return e.Conflict("雙方都有勝出紀錄，請核對決鬥結果。", "Both duelists have victory flags. Check the result.");
                    if (e.Has("MAZZYWONFIGHT")) return e.DoneAt("MAZZYWONFIGHT","瑪茲贏得決鬥。", "Mazzy won the duel.");
                    if (e.Has("GORFWONFIGHT")) return e.DoneAt("GORFWONFIGHT","戈爾夫贏得決鬥。", "Gorf won the duel.");
                    if (e.Has("GORFPLOTON")) return e.Active("決鬥已啟動，等雙方勝負揭曉。", "The duel is live. Await the winner.");
                    if (e.Has("GORFBYSTANDER", 6)) return e.Active("雙方已確認，等待決鬥開始。", "Both confirmed. Await the duel.", "GORFPLOTON");
                    if (e.Has("GORFHURRYUP")) return e.Active("班金已催促，等戈爾夫出面。", "Wait for Gorf after Bunkin's call.");
                    if (e.Has("GORFDRUGGED")) return e.Active("已交藥水，向班金詢問戈爾夫。", "Ask Bunkin about Gorf after handing over the potion.");
                    if (e.Has("GORFBYSTANDER", 4)) return e.Active("到銅冠旅店找班金和決鬥雙方。", "Find Bunkin and the duelists at the Copper Coronet.");
                    return e.Active("已約戰，赴銅冠旅店。", "Head to the Copper Coronet for the duel.", "GORFBYSTANDER", 4);
                case "VALYGARHOME":
                    if (e.Has("LAVOKDEAD")) return e.DoneAt("LAVOKDEAD","瓦里格已談及拉沃克之死。", "Valygar discussed Lavok's death.");
                    if (e.Has("LAVOKOUTSIDE")) return e.Active("帶拉沃克到球體外看天空。", "Take Lavok outside to see the sky.");
                    if (e.Has("TOLDDEMONSHEART")) return e.Active("用惡魔心臟啟動球體返航。", "Power the return trip with a demon heart.");
                    if (e.Has("TALKEDLAVOK", 2)) return e.Active("問拉沃克如何讓球體回鄉。", "Ask Lavok how to return the sphere.", "TOLDDEMONSHEART");
                    if (e.Has("TALKEDLAVOK", 1)) return e.Active("解除附身後再與拉沃克交談。", "Speak to Lavok again after possession ends.", "TALKEDLAVOK", 2);
                    if (e.Has("VALYGARSEESORB")) return e.Active("進入球體找拉沃克。", "Find Lavok inside the sphere.", "TALKEDLAVOK");
                    if (e.Has("BETRAYEDVALYGAR")) return e.Active("已向托格里亞斯出賣瓦里格，另查球體入口。", "Valygar was betrayed to Tolgerias. Check sphere access.");
                    return e.Active("回城找瓦里格，再查球體入口。", "Locate Valygar in town and check the sphere entrance.");
                case "KORGANTOMB":
                    if (e.Has("KORGANNOKILLSHAG", 1)) return e.DoneAt("KORGANNOKILLSHAG","已進入夏格貝格死後的談話。", "The conversation after Shagbag's death began.");
                    if (e.Has("PIMLICODEAD", 1)) return e.Active("核對平利可的遭遇，追查夏格貝格。", "Check Pimlico's fate and track Shagbag.");
                    return e.Active("墓穴遭洗劫，去平利可家查書卷。", "Check Pimlico's home for the stolen book.");
                case "HENDAKTOLD":
                    if (e.Has("SLAVINGJERK", 2)) return e.DoneAt("SLAVINGJERK","已向老闆回報韓達克死亡。", "Hendak's death was reported to the owner.");
                    if (e.Has("FREESLAVES", 1)) return e.DoneAt("FREESLAVES","據點囚奴已獲釋，回旅店查看韓達克。", "Captives freed. Check on Hendak at the inn.");
                    if (e.Has("SLAVINGJERK", 1)) return e.Active("決定是否履行老闆對付韓達克的條件。", "Decide whether to carry out the owner's terms.");
                    return e.Active("找監牢鑰匙，查問旅店老闆。", "Find the cell key and question the owner.");
                case "UMARPLOT":
                    if (e.Has("VILLAGESAVED", 1)) return e.DoneAt("VILLAGESAVED","已向洛伊德確認村莊脫險。", "Lloyd confirmed the village is safe.");
                    if (e.Has("UMARPLOT", 2)) return e.Active("查影之王戰果後向洛伊德回報。", "Check the Shade Lord's fate before reporting to Lloyd.", "VILLAGESAVED", 1);
                    if (e.Has("ANATHTEMPLE", 1)) return e.Active("依阿娜絲指示調查神殿。", "Investigate the temple Anath indicated.");
                    if (e.Has("TALKEDTOLLOYD", 1)) return e.Active("從村長線索追查狼群。", "Trace the wolves using the mayor's clues.");
                    if (e.Has("TALKEDTODELON", 1)) return e.Active("到村裡詢問洛伊德。", "Question Lloyd in the village.", "TALKEDTOLLOYD", 1);
                    return e.Active("聽戴倫說明失蹤事件。", "Hear Delon's report.", "TALKEDTODELON", 1);
                case "TALKEDTOMADULF":
                    if (e.Has("OGREALLIANCE", 1)) return e.DoneAt("OGREALLIANCE","村莊與馬道夫的聯盟已有紀錄。", "The village alliance with Madulf is recorded.");
                    if (e.Has("MADULFLEFT", 1)) return e.DoneAt("MADULFLEFT","馬道夫已離去，聯盟需另查。", "Madulf left. Alliance status is separate.");
                    if (e.Has("MADULFJOB", 1)) return e.Active("向村長轉述保護及交易提議。", "Relay the protection and trade proposal to the mayor.");
                    return e.Active("詢問馬道夫是否需要傳話。", "Ask Madulf about carrying his message.", "MADULFJOB", 1);
                case "DOMAINPALADINBATTLE":
                    if (e.Has("FIRKRAAGDEAL", 1)) return e.DoneAt("FIRKRAAGDEAL","地契交割對話已開始。", "The deed exchange dialogue began.");
                    if (e.Has("KIDNAP", 4)) return e.DoneAt("KIDNAP","蓋倫已推薦隊伍拜會騎士團。", "Garren recommended the party to the Order.");
                    if (e.Has("HELPEDGARREN", 1)) return e.Active("依交易帶地契見費爾克拉格。", "Take the deed to Firkraag.", "FIRKRAAGDEAL", 1);
                    if (e.Has("FIRMAG01MOVE", 1)) return e.Active("已見獲釋的孩子，回報蓋倫。", "Report the child's release to Garren.", "KIDNAP", 4);
                    if (e.Has("KIDNAP", 3)) return e.Active("追查被派走的法師與牢房鑰匙。", "Track the mage and the cell key.");
                    if (e.Has("KIDNAP", 2)) return e.Active("進入洞穴救孩子。", "Search the caverns for the child.");
                    if (e.Has("KIDNAP", 1)) return e.Active("向蓋倫詢問救援。", "Discuss the kidnapping with Garren.", "KIDNAP", 2);
                    if (e.Has("FIRBANFIGHT", 1)) return e.Active("處理小屋交戰後查看孩子。", "Check the child after the cottage battle.");
                    if (e.Has("FOLLOWEDGARREN", 1)) return e.Active("跟著蓋倫進小屋。", "Follow Garren into the cottage.");
                    if (e.Has("FOLLOWGARREN", 1)) return e.Active("依約前往蓋倫小屋。", "Visit Garren's cottage as agreed.");
                    return e.Active("騎士一戰後等蓋倫前來。", "Await Garren after the knight battle.");
                case "SAHKNGJOB":
                    if (e.Has("SAHKNGJOB", 2)) return e.DoneAt("SAHKNGJOB","已向國王交代平叛差事。", "Reported to the king about the rebellion.");
                    if (e.Has("VILLYNATYJOB", 2)) return e.DoneAt("VILLYNATYJOB","王子的魔法繩索交付已有紀錄。", "The prince's rope handover is recorded.");
                    if (e.Has("HOSTILECITY", 1)) return e.Active("城市敵對，先確認王子與國王能否交談。", "Check access to the prince and king in the hostile city.");
                    if (e.Has("VILLYNATYJOB", 1)) return e.Active("依王子計畫準備魔法繩索。", "Prepare the magical rope for the prince.", "VILLYNATYJOB", 2);
                    if (e.Has("SENITYILIJOB", 1)) return e.Active("循女祭司引介會見王子。", "Meet the prince through the priestess.");
                    if (e.Has("SAHKNGJOB", 1)) return e.Active("依國王所託調查叛軍。", "Investigate the rebels for the king.");
                    return e.Active("曾拒絕引介，重訪女祭司。", "Revisit the priestess after refusing.", "SENITYILIJOB", 1);
                case "ELHANFINISHEDSPEAKING":
                    int guards=e.Count(2,"PARASITE1","PARASITE2","PARASITE3");
                    if (guards==3) return e.Done("三處寄生體均已引出守衛 3/3，另查清除結果。", "All three guards triggered 3/3. Check parasite removal separately.");
                    if (guards==2) return e.Active("兩處守衛已出現 2/3，查看生命之樹剩下的寄生體。", "Two guards appeared 2/3. Check the remaining parasite.");
                    if (e.Has("PARASITE1", 2)) return e.Active("土守衛已觸發，核對風與火的守衛。", "Earth triggered. Check air and fire.");
                    if (e.Has("PARASITE2", 2)) return e.Active("風守衛已觸發，核對土與火的守衛。", "Air triggered. Check earth and fire.");
                    if (e.Has("PARASITE3", 2)) return e.Active("火守衛已觸發，核對土與風的守衛。", "Fire triggered. Check earth and air.");
                    if (e.Has("ELVENSPIRITS", 1)) return e.Active("查看英靈過場後通往生命之樹的路。", "Find the Tree of Life after the spirit scene.");
                    if (e.Has("ELVENAVATAR", 1)) return e.Active("與大橡樹聖者確認援軍。", "Check spirit reinforcements with the avatar.", "ELVENSPIRITS", 1);
                    if (e.Has("ELVENCITYTREE", 2)) return e.Active("穿過入口尋找大橡樹聖者。", "Seek the avatar beyond the entrance.", "ELVENAVATAR", 1);
                    if (e.Has("ELVENCITYTREE", 1)) return e.Active("跟隨神燈到精靈城入口。", "Follow the lantern to the city entrance.", "ELVENCITYTREE", 2);
                    if (e.Has("LANTHORNEXP", 1)) return e.Active("經驗已結算，帶神燈找艾爾漢。", "Experience recorded. Bring the lantern to Elhan.", "ELVENCITYTREE", 1);
                    return e.Active("到芭荻墓室尋回精靈神燈。", "Recover the lantern from Bodhi's tomb.", "LANTHORNEXP", 1);
                case "TALKEDTOSETHLE":
                    if (e.Has("ELGEAGONE", 1)) return e.DoneAt("ELGEAGONE","已與威瑟完成贖金交涉。", "Ransom negotiations with Welther ended.");
                    if (e.Has("ELGEAFREE", 1)) return e.DoneAt("ELGEAFREE","艾吉亞女士已獲釋。", "Lady Elgea was released.");
                    if (e.Has("SPAWNWELTHER", 1)) return e.Active("找威瑟談贖金。", "Meet Welther about the ransom.", "ELGEAGONE", 1);
                    if (e.Has("CAMRETIRUN", 1)) return e.Active("循街上的追逃查看人質。", "Follow the street chase and check the hostage.");
                    if (e.Has("CAMRETIESCAPE", 1)) return e.Active("追查逃出屋的同夥。", "Follow the fleeing accomplices.");
                    if (e.Has("AMSIHOUSE", 4)) return e.Active("進屋查找艾吉亞。", "Search the house for Elgea.");
                    if (e.Has("AMSIHOUSE", 2)) return e.Active("房門解鎖，跟進屋內。", "Follow through the unlocked door.", "AMSIHOUSE", 4);
                    if (e.Has("AMSIHOUSE", 1)) return e.Active("等阿姆西的同夥開門。", "Wait for Amsi's accomplices to open up.", "AMSIHOUSE", 2);
                    return e.Active("追查賽斯勒留下的藏屋線索。", "Trace Sethle's lead to the hideout.", "AMSIHOUSE", 1);
                case "USEDCRYPT0331":
                    if (e.Has("USEDCRYPT0331", 2)) return e.DoneAt("USEDCRYPT0331","身體已交還，準備迎戰巫妖。", "Body returned. Prepare for the lich.");
                    if (e.Has("KANGAXXQUEST", 1)) return e.Active("集齊四肢與軀幹回石棺。", "Bring the limbs and torso to the sarcophagus.", "USEDCRYPT0331", 2);
                    return e.Active("石棺已開，決定是否協助康葛斯。", "Decide whether to help Kangaxx.", "KANGAXXQUEST", 1);
                case "NALIAMOVE":
                    if (e.Has("NALIAKEEPPLOT", 1)) return e.DoneAt("NALIAKEEPPLOT","隊長已完成戰後收尾。", "The captain finished the debrief.");
                    if (e.Has("NALIAKEEPPLOT", 2)) return e.DoneAt("NALIAKEEPPLOT","娜里亞決定留下料理家務。", "Nalia decided to stay for family matters.");
                    if (e.Has("NALIAINLIBRARY", 2)) return e.DoneAt("NALIAINLIBRARY","已向娜里亞回報托蓋爾戰果。", "Reported the TorGal battle to Nalia.");
                    if (e.Has("NALIAINLIBRARY", 1)) return e.Active("到圖書館聽娜里亞說明。", "Hear Nalia in the library.");
                    if (e.Has("TALKEDDALESON", 1)) return e.Active("沿僕人區前往圖書館。", "Go from the servants' quarters to the library.", "NALIAINLIBRARY", 1);
                    if (e.Has("ENTEREDAR1300", 2)) return e.Active("在堡前確認敵情後進堡。", "Enter after the briefing outside.");
                    if (e.Has("NALIAMOVE", 1)) return e.Active("到城堡外與娜里亞會合。", "Meet Nalia outside the keep.", "ENTEREDAR1300", 2);
                    return e.Active("已記預付款，確認堡前會合地點。", "Advance recorded. Check the rendezvous outside.");
                case "RENALJOB":
                    if (e.Has("RENALJOB", 4)) return e.DoneAt("RENALJOB","雷諾爾已交出公會。", "Renal handed over the guild.");
                    if (e.Has("RENALJOB", 3)) return e.DoneAt("RENALJOB","雷諾爾已結束委託。", "Renal closed the assignment.");
                    if (e.Has("MAEVAREXPOSED", 1)) return e.Active("處理麥瓦後回報雷諾爾。", "Deal with Mae'Var and report to Renal.", "RENALJOB", 3);
                    if (e.Has("MAEVARDOCUMENTS", 1)) return e.Active("與雷諾爾確認如何對付麥瓦。", "Discuss action against Mae'Var with Renal.");
                    if (e.Has("MARCUSSPAWN", 2)) return e.Active("將文件交雷諾爾揭發麥瓦。", "Show Renal the incriminating documents.", "MAEVARDOCUMENTS", 1);
                    if (e.Has("EDWINJOB", 3)) return e.Active("在旅店找馬庫斯。", "Find Marcus at the inn.");
                    if (e.Has("MAEVARWORK", 4)) return e.Active("到旅店追查馬庫斯。", "Track Marcus to the inn.", "EDWINJOB", 3);
                    if (e.Has("MAEVARWORK", 3)) return e.Active("交回贓物後去見艾德溫。", "See Edwin after returning the loot.");
                    if (e.Has("GORCHOPEN", 2)) return e.Active("用後門進公會找麥瓦。", "Use the back door to meet Mae'Var.");
                    return e.Active("確認麥瓦要求的神殿贓物。", "Check which temple item Mae'Var demands.");
                case "METTEOS":
                    if (e.Has("MAGEAMBUSH", 3)) return e.Active("偵測到禁錮術，確認阿格里姆去向。", "Check Argrim after the Imprisonment signal.");
                    if (e.Has("MAGEAMBUSH", 2)) return e.Active("面對阿格里姆及護衛。", "Confront Argrim and his guards.");
                    if (e.Has("MAGEAMBUSH", 1)) return e.Active("赴約迎戰阿格里姆。", "Meet Argrim at the confrontation.", "MAGEAMBUSH", 2);
                    if (e.Has("APPRENTIGRAD", 3)) return e.Active("問泰奧斯如何追查伏擊者。", "Ask Teos about the ambushers.", "MAGEAMBUSH", 1);
                    if (e.Has("APPRENTIGRAD", 2)) return e.Active("處理伏擊後與泰奧斯談話。", "Discuss the ambush with Teos.", "APPRENTIGRAD", 3);
                    if (e.Has("APPRENTIOVER", 2)) return e.Active("急召已到，返回位面球。", "Return to the sphere urgently.", "APPRENTIGRAD", 2);
                    if (e.Has("APPRENTIOVER", 1)) return e.Active("核對學徒訓練結果及典禮安排。", "Check training results and graduation plans.");
                    if (e.Has("GETTINGAPPRENTICES", 3)) return e.Active("向泰奧斯確認學徒職責。", "Confirm apprentice duties with Teos.");
                    if (e.Has("GETTINGAPPRENTICES", 2)) return e.Active("在位面球見三名學徒。", "Meet the three apprentices in the sphere.", "GETTINGAPPRENTICES", 3);
                    if (e.Has("GETTINGAPPRENTICES", 1)) return e.Active("隔日返回位面球。", "Return to the sphere tomorrow.", "GETTINGAPPRENTICES", 2);
                    return e.Active("與泰奧斯約定學徒到訪。", "Arrange the apprentices' visit with Teos.", "GETTINGAPPRENTICES", 1);
                case "SAERKPLOT":
                    if (e.Has("SAERKPLOT", 2)) return e.DoneAt("SAERKPLOT","家事談到寇爾將離家。", "The family discussion reached Cor's departure.");
                    if (e.Has("TALKEDCOR", 1)) return e.Active("與寇爾談完家事。", "Finish discussing family matters with Cor.", "SAERKPLOT", 2);
                    return e.Active("帶阿諾門回家見寇爾。", "Take Anomen home to Cor.", "TALKEDCOR", 1);
                case "PALADINORDER":
                    if (e.Has("PALADINPLOT", 60)) return e.FailedAt("PALADINPLOT","騎士團記錄差事失敗。", "The Order recorded mission failure.");
                    if (e.Has("PALADINORDER", 2)) return e.FailedAt("PALADINORDER","迪蒙森已判定失格。", "Demson judged the knight ineligible.");
                    if (e.Has("PALADINPLOT", 1)) return e.DoneAt("PALADINPLOT","已拒絕騎士團邀請。", "The Order's invitation was declined.");
                    if (e.Has("PALADINPLOT", 30)) return e.Active("依令前往風矛之丘對付費爾克拉格。", "Face Firkraag in the Windspear Hills.");
                    if (e.Has("PALADINORDER", 3)) return e.Active("向騎士團核對交辦收尾。", "Check the assignment debrief with the Order.");
                    if (e.Has("PALADINORDER", 1)) return e.Active("趕赴救援受困騎士。", "Rescue the stranded knights.");
                    return e.Active("已接受職務，向迪蒙森領取任務。", "Ask the Order for the rescue assignment.", "PALADINORDER", 1);
                case "DRUIDSTRONGHOLD":
                    if (e.Has("DRUIDQUEST2", 2)) return e.DoneAt("DRUIDQUEST2","已向精魂交代羅倫事件結果。", "Reported Loren's fate to the spirit.");
                    if (e.Has("DRUIDQUEST2", 1)) return e.Active("營救羅倫後回報精魂。", "Report to the spirit after seeking Loren.", "DRUIDQUEST2", 2);
                    if (e.Has("DRUIDQUEST1", 2)) return e.Active("首項已回報，等精魂交辦援救。", "Await the spirit's rescue request.", "DRUIDQUEST2", 1);
                    if (e.Has("DRUIDQUEST1", 1)) return e.Active("處理平衡委託後回報精魂。", "Report the balance mission to the spirit.", "DRUIDQUEST1", 2);
                    return e.Active("到聖林向精魂領取首項委託。", "Seek the first duty from the grove spirit.", "DRUIDQUEST1", 1);
                case "ALIBAKKARREFUSED":
                    if (e.Has("ALIBAKKARREFUSED", 1) && e.Has("LURRAXOLREFUSED", 1)) return e.Done("兩家都曾遭拒 2/2。", "Both families were refused 2/2.");
                    if (e.Has("ALIBAKKARREFUSED", 1)) return e.Active("已拒絕阿里巴卡 1/2，另查魯拉佐爾。", "Alibakkar refused 1/2. Check Lurraxol.");
                    return e.Active("已拒絕魯拉佐爾 1/2，另查阿里巴卡。", "Lurraxol refused 1/2. Check Alibakkar.");
                case "DENNISHASGONG":
                    if (e.Has("WISHQUEST", 2)) return e.DoneAt("WISHQUEST","丹尼斯已取回鑼，準備回家。", "Dennis recovered his gong and can go home.");
                    if (e.Has("WISHQUEST", 1)) return e.Active("到橋區找丹尼斯追查鑼。", "Find Dennis in the Bridge District and trace the gong.", "WISHQUEST", 2);
                    return e.Active("已許願冒險，前往橋區。", "Visit the Bridge District after the wish.", "WISHQUEST", 1);
                case "NALIAMESSAGE":
                    if (e.Has("NALIAGRAVECOMPLAIN", 2)) return e.DoneAt("NALIAGRAVECOMPLAIN","娜里亞已自行前往葬禮。", "Nalia left for the funeral alone.");
                    if (e.Has("NALIAMESSAGE", 3)) return e.DoneAt("NALIAMESSAGE","信使已開門並指出樓上位置。", "The messenger opened the door and indicated the upstairs location.");
                    if (e.Has("NALIAMESSAGE", 2)) return e.Active("跟信使到門口。", "Follow the messenger to the door.", "NALIAMESSAGE", 3);
                    if (e.Has("NALIAGRAVECOMPLAIN", 1)) return e.Active("娜里亞已催促，儘快赴葬禮。", "Heed Nalia's reminder and attend the funeral.");
                    return e.Active("問信使如何前往葬禮。", "Ask the messenger for funeral directions.", "NALIAMESSAGE", 2);
                case "UDSOLTIMERON":
                    if (e.Has("SOLNOTALK1", 1)) return e.DoneAt("SOLNOTALK1","索勞紛開始施法營救，期限另查。", "Solaufein began the rescue spell. Check the deadline separately.");
                    return e.Active("任務期限已啟用，趕到營救地點。", "The deadline is active. Reach the rescue site.", "SOLNOTALK1", 1);
                case "UDMOVETOBEHOLDER":
                    if (e.Has("PHAERESPEAKBEHOLD", 1)) return e.DoneAt("PHAERESPEAKBEHOLD","菲里已提醒眼魔即將出現。", "Phaere warned of the approaching beholder.");
                    if (e.Has("UDMOVETOBEHOLDER", 2)) return e.Active("在平台等菲里提醒。", "Await Phaere's warning on the platform.", "PHAERESPEAKBEHOLD", 1);
                    return e.Active("依菲里指示前往眼魔平台。", "Proceed to the beholder platform.", "UDMOVETOBEHOLDER", 2);
                case "SOLAUFEINLIKES":
                    if (e.Has("DEMONHATESALL", 1)) return e.FailedAt("DEMONHATESALL","菲里發現計畫敗露，準備儀式衝突。", "Phaere discovered the deception. Prepare for conflict.");
                    if (e.Has("SOLAUFEINLIKES", 3)) return e.Active("龍蛋來意已說明，核對儀式安排。", "The egg mission was disclosed. Check the ritual.");
                    if (e.Has("SOLAUFEINLIKES", 2)) return e.Active("已表明地表身分，決定是否透露龍蛋。", "Decide whether to reveal the egg mission.", "SOLAUFEINLIKES", 3);
                    return e.Active("與索勞紛商量是否表明身分。", "Decide how much to tell Solaufein.");
                case "ASKEDFORBOOK":
                    if (e.Has("SVIRHOSTILE", 1)) return e.FailedAt("SVIRHOSTILE","已決定攻擊村民，通行需另查。", "Attack chosen. Check passage separately.");
                    if (e.Has("SVIRHOSTILE", 10)) return e.Active("銀龍指出村莊危機，回村查問。", "Return to the village after the dragon's warning.");
                    if (e.Has("PERMISSIONTOOPENDOOR", 1)) return e.DoneAt("PERMISSIONTOOPENDOOR","高丹德已准許通行，法典另查。", "Goldander granted passage. Check the book separately.");
                    if (e.Has("ASKEDFORBOOK", 2)) return e.Active("帶儀式法典與高丹德交涉。", "Discuss passage with Goldander after securing the book.");
                    return e.Active("老闆暫停談判，另向高丹德求通行。", "Book talks stalled. Seek passage from Goldander.");
                case "DROWSLAVESFREE":
                    if (e.Has("SLAVERESULT", 10)) return e.DoneAt("SLAVERESULT","區域已處理囚奴離場。", "The area processed the captives' departure.");
                    if (e.Has("SLAVERESULT", 4)) return e.Active("囚奴仍怕逃亡，再與領袖商量。", "Discuss the captives' fears with their leader.");
                    if (e.Has("SLAVERESULT", 2)) return e.Active("囚奴願帶裝備逃走，查看離場。", "Check departure with equipment.", "SLAVERESULT", 10);
                    if (e.Has("SLAVERESULT", 3)) return e.Active("囚奴願徒手逃離，查看離場。", "Check departure without equipment.", "SLAVERESULT", 10);
                    if (e.Has("SLAVERESULT", 1)) return e.Active("已威脅囚奴逃走，查看離場。", "Check departure after the threat.", "SLAVERESULT", 10);
                    if (e.Has("DROWSLAVESFREE", 2)) return e.Active("未武裝囚奴將被帶出，與領袖交談。", "Discuss escape with the unarmed captives.");
                    return e.Active("看守同意帶出武裝囚奴，詢問去向。", "Ask the armed captives about escape.");
                case "OHN_AMANIS_PLOT":
                    if (e.Has("OHN_KIRIK_PLOT", 11)) return e.DoneAt("OHN_KIRIK_PLOT","已回答基里克關於母親的提問。", "You answered Kirik about his mother.");
                    if (e.Has("OHN_KIRIK_PLOT", 10)) return e.Active("在被焚避難所找基里克談母親。", "Discuss Kirik's mother at the burned refuge.", "OHN_KIRIK_PLOT", 11);
                    if (e.Has("OHN_KIRIK_WM", 1)) return e.DoneAt("OHN_KIRIK_WM","已鼓勵孩子繼續學魔法。", "You encouraged continued magic lessons.");
                    if (e.Has("OHN_KIRIK_PLOT", 7)) return e.DoneAt("OHN_KIRIK_PLOT","母親反對魔法並談到盾牌。", "His mother objected to magic and discussed the shield.");
                    if (e.Has("OHN_AMANIS_PLOT", 5)) return e.Active("母子重逢，與阿瑪尼斯談魔法。", "Discuss magic with Amanis after the reunion.");
                    if (e.Has("OHN_KIRIK_PLOT", 6)) return e.Active("帶基里克回避難所。", "Escort Kirik home.", "OHN_AMANIS_PLOT", 5);
                    if (e.Has("OHN_KIRIK_PLOT", 5)) return e.Active("在森林與基里克談回家。", "Discuss returning home with Kirik.", "OHN_KIRIK_PLOT", 6);
                    if (e.Has("OHN_AMANIS_PLOT", 4)) return e.Active("到森林尋找基里克。", "Search the forest for Kirik.", "OHN_KIRIK_PLOT", 5);
                    if (e.Has("OHN_AMANIS_PLOT", 3)) return e.Active("向阿瑪尼斯詢問搜救。", "Discuss the search with Amanis.", "OHN_AMANIS_PLOT", 4);
                    if (e.Has("OHN_AMANIS_PLOT", 2)) return e.Active("回避難所詢問失蹤消息。", "Return to the refuge for news.", "OHN_AMANIS_PLOT", 3);
                    return e.Active("初談後前往森林查找基里克線索。", "Check the forest after meeting Amanis.", "OHN_AMANIS_PLOT", 2);
                case "MELISSANJOB":
                    if (e.Has("SARADUSHSACKED", 1)) return e.DoneAt("SARADUSHSACKED","城陷後已約再會。", "A meeting was arranged after the fall.");
                    if (e.Has("YAGASHURAHEART", 4)) return e.Active("雅加重返戰場，確認戰後會面。", "Face Yaga-Shura again and check the meeting afterward.");
                    if (e.Has("YAGASHURAHEART", 3)) return e.Active("雅加撤退，準備迎擊增援。", "Prepare for reinforcements after the retreat.", "YAGASHURAHEART", 4);
                    if (e.Has("YAGASHURAHEART", 1)) return e.Active("冷卻儀式完成，赴戰場對付雅加。", "Confront Yaga-Shura after the cooling ritual.");
                    if (e.Has("NYALEEHEART", 1)) return e.Active("兩心已交，確認冷卻儀式。", "Check the ritual after delivering both hearts.", "YAGASHURAHEART", 1);
                    if (e.Has("YAGASHURAHEART1", 2)) return e.Active("從火盆取出一心，核對另一顆再交付。", "Check the other heart before delivery.", "NYALEEHEART", 1);
                    if (e.Has("NYALEEJOB", 1)) return e.Active("搜索神殿兩顆心臟。", "Search the temple for both hearts.");
                    if (e.Has("MELISSANYAGAKILLJOB", 1)) return e.Active("到沼澤問妮亞莉弱點。", "Ask Nyalee about the weakness.", "NYALEEJOB", 1);
                    if (e.Has("DEATHOFGROMNIR", 1)) return e.Active("格羅姆尼爾死後找梅麗珊。", "See Melissan after Gromnir's death.", "MELISSANYAGAKILLJOB", 1);
                    return e.Active("調查圍城及格羅姆尼爾。", "Investigate the siege and Gromnir.", "DEATHOFGROMNIR", 1);
                case "MARLOWEJOB":
                    if (e.Has("MALLADEAD", 1) && e.Has("MALLACURED", 1)) return e.Conflict("瑪拉遇害與還魂並存，核對結果。", "Both death and restoration recorded. Check Malla's fate.");
                    if (e.Has("MALLACURED", 1)) return e.DoneAt("MALLACURED","已用靈魂救回瑪拉。", "Malla was restored.");
                    if (e.Has("MALLADEAD", 1)) return e.FailedAt("MALLADEAD","瑪拉遇害。", "Malla was killed.");
                    if (e.Has("LICHJOB", 4)) return e.Active("核對交易後瑪拉生死。", "Check Malla after the exchange.");
                    if (e.Has("LICHJOB", 3)) return e.Active("已告知條件，陪馬洛赴約。", "Escort Marlowe after disclosure.", "LICHJOB", 4);
                    if (e.Has("LICHJOB", 2)) return e.Active("隱瞞條件，陪馬洛赴約。", "Escort Marlowe without disclosure.", "LICHJOB", 4);
                    if (e.Has("LICHJOB", 1)) return e.Active("決定是否告訴馬洛交換代價。", "Decide whether to disclose the price.");
                    return e.Active("赴墓穴詢問巫妖條件。", "Ask the lich about terms in the tomb.", "LICHJOB", 1);
                case "SENDAICUTSCENE1":
                    if (e.Has("SENDAIFINALBATTLE", 1)) return e.DoneAt("SENDAIFINALBATTLE","雕像戰後仙黛本體已登場，勝負另查。", "Sendai appeared after the statues. Check victory separately.");
                    if (e.Has("SENDAICUTSCENE3", 3)) return e.Active("突破米賽基爾前往雕像戰。", "Get past Mithykyl to the statues.");
                    if (e.Has("SENDAICUTSCENE3", 2)) return e.Active("查看第三次回報派誰迎戰。", "Watch the third report for the next defender.", "SENDAICUTSCENE3", 3);
                    if (e.Has("SENDAICUTSCENE3", 1)) return e.Active("眼魔離場，等第三次回報。", "Await the third report after the beholder leaves.", "SENDAICUTSCENE3", 2);
                    if (e.Has("SENDAICUTSCENE2", 3)) return e.Active("迎戰黛伊莎。", "Face Diaytha.");
                    if (e.Has("SENDAICUTSCENE2", 1)) return e.Active("查看仙黛第二次命令。", "Watch Sendai's second orders.", "SENDAICUTSCENE2", 3);
                    if (e.Has("SENDAISLAVEFIGHT", 5)) return e.Active("督戰者死亡，追查歐達馬隆。", "Trace Odamaron after the overseer's death.");
                    if (e.Has("SENDAISLAVEFIGHT", 4)) return e.Active("迎戰督戰者。", "Face the overseer.", "SENDAISLAVEFIGHT", 5);
                    if (e.Has("SENDAISLAVEFIGHT", 1)) return e.Active("處理奴隸戰鬥，留意督戰者。", "Watch the overseer during the slave battle.", "SENDAISLAVEFIGHT", 4);
                    if (e.Has("SENDAICUTSCENE1", 2)) return e.Active("深入巢穴查看奴隸守衛。", "Check the slave defenders deeper inside.");
                    return e.Active("聽守衛隊長回報入侵。", "Watch the captain's intrusion report.", "SENDAICUTSCENE1", 2);
                case "IYCANTHQUEST":
                    if (e.Has("ABAZIGALLAIROPEN", 1)) return e.DoneAt("ABAZIGALLAIROPEN","內部通路已有紀錄，交換另查。", "Interior passage recorded. Check exchange separately.");
                    if (e.Has("IYCANTHQUEST", 2)) return e.Active("已換得逆轉卷軸，查看內部通道。", "Check the inner passage after obtaining the reversal scroll.", "ABAZIGALLAIROPEN", 1);
                    if (e.Has("PATSYJOB", 3)) return e.Active("帶眼梗回埃肯司交換。", "Trade the recovered stalk with Iycanth.", "IYCANTHQUEST", 2);
                    if (e.Has("PATSYJOB", 2)) return e.Active("防範代取隊反擊。", "Prepare for the errand party's counterattack.");
                    if (e.Has("PATSYJOB", 1)) return e.Active("等邦大力一行返回。", "Await Bondari's return.");
                    if (e.Has("PROMISEDBONDARIGOLD", 1)) return e.Active("向邦大力確認代取安排。", "Confirm the errand with Bondari.", "PATSYJOB", 1);
                    return e.Active("取得高斯眼梗交埃肯司。", "Obtain the gauth stalk for Iycanth.", "IYCANTHQUEST", 2);
                case "GUARDBROUGHTBALTHAZAR":
                    if (e.Has("SAEMONDISGUISE", 2)) return e.Active("制服已被識破，查法希德的鑰匙。", "Disguise exposed. Trace Faheed's key.");
                    if (e.Has("SAEMONDISGUISE", 1)) return e.Active("跟哈瓦里安混入修道院。", "Infiltrate with Havarian.");
                    if (e.Has("AMMONKENEMY", 1)) return e.Active("決定是否採用制服。", "Decide whether to use uniforms.", "SAEMONDISGUISE", 1);
                    if (e.Has("SAEMONDISGUISE", 3)) return e.Active("循哈瓦里安線索找法希德。", "Follow Havarian's lead to Faheed.");
                    if (e.Has("SAEMONFAHEED", 1)) return e.Active("循札吉線索問法希德拿鑰匙。", "Follow Zakee's lead for Faheed's key.");
                    if (e.Has("METBAL", 1)) return e.Active("兩處巢穴結算後另查修道院入口。", "Check monastery access after both lairs.");
                    return e.Active("隨守衛會見巴爾薩札。", "Meet Balthazar with the guard.", "METBAL", 1);
                case "MONKSPAWNEDSMUGGLERPLOT":
                    if (e.Has("SMUGGLERPLOT", 1)) return e.DoneAt("SMUGGLERPLOT","卡拉斯已談及離城。", "Calahan discussed leaving town.");
                    if (e.Has("THFARREST", 0)) return e.Active("僧侶察覺攻擊，確認走私者安危。", "Check the smugglers after the monks noticed the attack.");
                    if (e.Has("THFARREST", 1)) return e.Active("同意逮捕，確認查封後續。", "Check the seizure after consenting to arrest.");
                    if (e.Has("SMUGGLERPLOT", 2)) return e.Active("到城內查問走私商店去向。", "Trace the smuggling shop in town.");
                    return e.Active("在洞穴決定是否接受逮捕。", "Decide whether to permit arrests in the cave.");
                case "INFORMERPLOT":
                    if (e.Has("ARDICSAVED", 1)) return e.DoneAt("ARDICSAVED","阿迪克因艾拉德死訊離場。", "Ardic left after news of Errard's death.");
                    if (e.Has("ERRARDJOB", 2)) return e.Active("阿迪克已聽到凱瑟死訊，回報伯爵夫人。", "Report to the countess after Ardic heard of Kiser's death.");
                    if (e.Has("ERRARDCASTDIVINATIONSPELL", 1)) return e.Active("搜索凱瑟宅邸救人。", "Search Kiser's home for Ardic.");
                    if (e.Has("KISERJOB", 3)) return e.Active("查閱占卜指向的地點。", "Check the divination result.", "ERRARDCASTDIVINATIONSPELL", 1);
                    if (e.Has("KISERJOB", 2)) return e.Active("伯爵夫人死訊已傳，核對人質去向。", "Check the hostage after the countess's death.");
                    if (e.Has("KISERJOB", 1)) return e.Active("用凱瑟交出的鑰匙找阿迪克。", "Use Kiser's key to locate Ardic.");
                    if (e.Has("COUNTESSJOB", 1)) return e.Active("向艾拉德詢問占卜或考慮交換。", "Ask Errard about divination or consider the deal.");
                    if (e.Has("MATEOJOB", 1)) return e.Active("找伯爵夫人談阿迪克。", "Ask the countess about Ardic.", "COUNTESSJOB", 1);
                    return e.Active("到牢裡聽馬提歐說明。", "Hear Mateo in prison.", "MATEOJOB", 1);
                case "OHH_CABRINA25":
                    if (e.Has("OHH_HEXXATMORTAL", 3)) return e.DoneAt("OHH_HEXXATMORTAL","卡賓娜已談過恢復凡人的後果。", "Cabrina discussed the consequences of mortality.");
                    if (e.Has("OHH_HEXXATMORTAL", 2)) return e.Active("過場後詢問卡賓娜。", "Question Cabrina after the scene.", "OHH_HEXXATMORTAL", 3);
                    if (e.Has("OHH_HEXXATMORTAL", 1)) return e.Active("巫妖已回應，查看恢復過場。", "Watch the mortality scene after the lich's reply.", "OHH_HEXXATMORTAL", 2);
                    if (e.Has("OHH_KORK_OFFERED_MORTALITY", 1)) return e.Active("與赫克塞特討論恢復凡人的提議。", "Discuss the offer of mortality with Hexxat.");
                    if (e.Has("OHH_FINAL", 4)) return e.Active("聽巫妖說明交換條件。", "Hear the lich's terms.", "OHH_KORK_OFFERED_MORTALITY", 1);
                    if (e.Has("OHH_FINAL", 3)) return e.Active("等卡賓娜介紹巫妖。", "Await Cabrina's introduction.", "OHH_FINAL", 4);
                    if (e.Has("OHH_FINAL", 2)) return e.Active("等巫妖現身。", "Await the lich.", "OHH_FINAL", 3);
                    if (e.Has("OHH_CABRINA25", -1)) return e.FailedAt("OHH_CABRINA25","卡賓娜已敵對。", "Cabrina became hostile.");
                    if (e.Has("OHH_CABRINA25", 3)) return e.Active("抵達後找卡賓娜。", "Find Cabrina on arrival.");
                    if (e.Has("OHH_CABRINA25", 2)) return e.Active("用頭盔前往巫妖所在地。", "Use the helm to reach the lich.", "OHH_CABRINA25", 3);
                    return e.Active("聽赫克塞特解釋頭盔用途。", "Hear Hexxat explain the helm.", "OHH_CABRINA25", 2);
                case "OHN_SZASS_PLOT":
                    if (e.Has("OH_ARENA_HOSTILE", 1)) return e.FailedAt("OH_ARENA_HOSTILE","薩札斯命令攻擊，交涉中斷。", "Szass ordered an attack.");
                    if (e.Has("OHN_SZASS_PLOT", 3)) return e.DoneAt("OHN_SZASS_PLOT","已回應薩札斯的答謝。", "You answered Szass's thanks.");
                    if (e.Has("OHN_SZASS_PLOT", 2)) return e.Active("辦完差事敲鈴回報。", "Ring the bell after the task and report back.", "OHN_SZASS_PLOT", 3);
                    return e.Active("詢問薩札斯如何回報。", "Ask Szass how to report back.", "OHN_SZASS_PLOT", 2);
                case "TALKEDSARMEL01":
                    if (e.Has("TALKEDSARMEL01", 1) && e.Has("FIVETALK", 1) && e.Has("MEL01GROMNIRDEATH", 1)) return e.Done("三項話題均有紀錄 3/3。", "All three topics recorded 3/3.");
                    if (e.Has("MEL01GROMNIRDEATH", 1)) return e.Active("死訊已談，另查是否打聽雅加。", "Death discussed. Check the Yaga-Shura inquiry separately.");
                    if (e.Has("FIVETALK", 1)) return e.Active("已打聽雅加，待格羅姆尼爾死後再談。", "Return after Gromnir's death.", "MEL01GROMNIRDEATH", 1);
                    if (e.Has("TALKEDSARMEL01", 1)) return e.Active("問梅麗珊關於雅加的消息。", "Ask Melissan about Yaga-Shura.", "FIVETALK", 1);
                    return e.Active("已詢問守衛，另找梅麗珊確認身分。", "Seek Melissan after questioning the guards.");
                case "INFORMPLOTCUTACTIVE":
                    if (e.Has("SARKIS01FIGHT", 1)) return e.Active("宅邸已交戰，核對凱瑟是否招認。", "Check for a confession after the mansion fight.");
                    if (e.Has("KISEREVIL", 1)) return e.DoneAt("KISEREVIL","凱瑟已承認挾持阿迪克。", "Kiser admitted holding Ardic.");
                    if (e.Has("KISERSPAWN5014", 1)) return e.Active("在地下室質問凱瑟。", "Question Kiser in the basement.", "KISEREVIL", 1);
                    if (e.Has("INFORMPLOTCUTACTIVE", 2)) return e.Active("凱瑟已離開監獄，前往宅邸地下室。", "Seek Kiser in the basement after prison.", "KISERSPAWN5014", 1);
                    return e.Active("觀看凱瑟與隊長的指認談話。", "Watch Kiser's identification scene with the captain.", "INFORMPLOTCUTACTIVE", 2);
                case "ARCHERTALK":
                    if (e.Has("AMARCHENEMY", 1) && e.Has("AMMERCENEMY", 1)) return e.Done("弓箭手與傭兵均已敵對。", "Both archers and mercenaries turned hostile.");
                    if (e.Has("AMARCHENEMY", 1)) return e.Active("弓箭手敵對，另查傭兵反應。", "Archers hostile. Check mercenaries separately.");
                    if (e.Has("AMMERCENEMY", 1)) return e.Active("傭兵敵對，另查弓箭手反應。", "Mercenaries hostile. Check archers separately.");
                    if (e.Has("ARCHERTALK", 3)) return e.DoneAt("ARCHERTALK","弓箭手下次會要求別再打擾。", "Archers will ask to be left alone.");
                    if (e.Has("ARCHERTALK", 2)) return e.Active("再談可聽到隊長的稱讚。", "Ask about the captain's praise.", "ARCHERTALK", 3);
                    return e.Active("再談可聽射擊本領。", "Ask about archery skills.", "ARCHERTALK", 2);
            }
            return null;
        }
    }
}
