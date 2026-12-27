namespace ThreeRealms
{
    internal sealed partial class QuestProgress
    {
        static QuestFact SiegeRoute(RouteEvidence e)
        {
            switch (e.Key)
            {
                case "BD_124_STATUS":
                    if (e.Has("BD_SDD124_DONE", 1)) return e.DoneAt("BD_SDD124_DONE","兩位幽靈已團聚。", "The ghosts reunited.");
                    if (e.Has("BD_SDD124_DONE", 2)) return e.DoneAt("BD_SDD124_DONE","卡琳死後，科洛姆斯已告別。", "Crommus said farewell after Carlin died.");
                    if (e.Has("BD_SDD124_DONE", 4)) return e.DoneAt("BD_SDD124_DONE","科洛姆斯死亡後的結算已觸發。", "The script resolved Crommus's death.");
                    if (e.Has("BD_SDD124_DONE", 3)) return e.Active("科洛姆斯已敵對，留意戰後的幽靈日誌。", "Crommus turned hostile. Check the journal after battle.", "BD_SDD124_DONE", 4);
                    if (e.Has("BD_MENHIR_PLOT", 7)) return e.Active("詩人已送哨子，到十字路口找科洛姆斯。", "The bard gave the whistle. Look for Crommus at the crossroads.");
                    if (e.Has("BDMENHI1_RUNE", 2)) return e.Active("第一座石碑喚出敵人，戰後再查共用計數。", "The first menhir summoned an enemy. Check the count after combat.");
                    if (e.Has("BDMENHI4_RUNE", 2)) return e.Active("第四座石碑喚出死靈，戰後再查計數。", "The fourth menhir summoned undead. Check the count after combat.");
                    if (e.Has("BD_MENHIR_RIDDLE_WON")) return e.Active("第二座謎題已解，查其餘石碑的回應。", "The second riddle was solved. Check the remaining stones.");
                    return e.Active("在十字路口向尚未回應的石碑哼唱。", "Hum to the silent menhirs at the crossroads.");
                case "BD_SDD302_UNCOMMON_COLD":
                    if (e.Has("BD_SDD302_INFECTED_DEATHS")) return e.DoneAt("BD_SDD302_INFECTED_DEATHS","病患後續已處理，生死須逐人確認。", "Patient follow-up ran. Check each survivor individually.");
                    if (e.Has("BD_SDD302_UNCOMMON_COLD", 4)) return e.DoneAt("BD_SDD302_UNCOMMON_COLD","診察委託已在未交藥下結束。", "The assignment ended without delivery of medicine.");
                    if (e.Has("BD_SDD302_UNCOMMON_COLD", 3)) return e.DoneAt("BD_SDD302_UNCOMMON_COLD","已向多西婭交藥，離開附近後查病患情況。", "Medicine delivered to Dosia. Check patients after leaving the area.");
                    if (e.Has("BD_SDD302_BLACKTHORN", 2)) return e.Active("已採樹皮，帶藥回多西婭處。", "Bark gathered. Take the cure to Dosia.", "BD_SDD302_UNCOMMON_COLD", 3);
                    if (e.Has("BD_SDD302_RECLUSE", 3)) return e.Active("已用爪換藥，回報多西婭。", "Claw exchanged for medicine. Return to Dosia.", "BD_SDD302_UNCOMMON_COLD", 3);
                    if (e.Has("BD_SDD302_RECLUSE", 1)) return e.Active("到樹林找隱士，詢問換藥條件。", "Find the recluse in the woods and ask about a trade.");
                    if (e.Has("BD_SDD302_BLACKTHORN", 1)) return e.Active("尋找黑刺李樹皮的採集點。", "Find the blackthorn bark gathering site.", "BD_SDD302_BLACKTHORN", 2);
                    if (e.Has("BD_SDD302_RAT_HUNT", 3)) return e.Active("變形追查時向老鼠打聽解藥。", "Question the rats about the cure while transformed.");
                    if (e.Has("BD_SDD302_RAT_HUNT", 1)) return e.Active("向多西婭提出病鼠推論。", "Discuss the infected rat theory with Dosia.");
                    return e.Active("逐一診察三名病患，向多西婭詢問藥材。", "Examine all three patients and ask Dosia about remedies.");
                case "BD_ROUSERS":
                    if (e.Has("BD_ROUSERS_LENIENCY") && e.Has("BD_ROUSERS_PUNISHMENT")) return e.Conflict("從輕與嚴懲建議並存，核對詹克斯答覆。", "Both sentences are recorded. Check Jenks's reply.");
                    if (e.Has("BD_ROUSERS", 2)) return e.DoneAt("BD_ROUSERS","薇達的回報已結束，獎勵依答覆而定。", "The report to Vida ended. Rewards depend on the reply.");
                    if (e.Has("BD_ROUSERS_PUNISHMENT")) return e.Active("向薇達回報嚴懲建議。", "Report the harsher sentence to Vida.", "BD_ROUSERS", 2);
                    if (e.Has("BD_ROUSERS_LENIENCY")) return e.Active("向薇達回報從輕建議。", "Report the lenient sentence to Vida.", "BD_ROUSERS", 2);
                    if (e.Has("BD_ROUSERS_REINFORCEMENTS")) return e.Active("詹克斯答應增援，回報薇達。", "Jenks promised reinforcements. Tell Vida.", "BD_ROUSERS", 2);
                    return e.Active("到焰拳指揮中心找詹克斯求援。", "Ask Jenks at Flaming Fist headquarters for help.", "BD_ROUSERS_REINFORCEMENTS");
                case "BD_123_STATUS":
                    if (e.Has("BD_123_STATUS", 4) && e.Has("BD_ACH_HALFLING_TREASURES")) return e.Done("狩獵回報和傳家寶收尾均有紀錄。", "Both the hunt report and heirloom resolution are recorded.");
                    if (e.Has("BD_123_STATUS", 4)) return e.Active("狩獵已回報，另向塔科斯核對傳家寶。", "Hunt reported. Check the heirlooms with Takos.");
                    if (e.Has("BD_123_STATUS", 3)) return e.Active("帶木樁追往索拉克的墓穴。", "Follow Tsolak to the tomb with the stake.");
                    if (e.Has("BD_123_SIDED_WITH_TSOLAK")) return e.Active("已答應放行，向獵人核對後果。", "You agreed to let Tsolak go. Check with the hunters.");
                    if (e.Has("BD_123_STATUS", 2)) return e.Active("已遇到索拉克，查看獵人和吸血鬼的交涉。", "Tsolak appeared. Check the exchange with the hunters.");
                    if (e.Has("BD_123_STATUS", 1)) return e.Active("入夜後回去找伊莎貝拉會合。", "Meet Isabella after nightfall.", "BD_123_STATUS", 2);
                    if (e.Has("BD_ACH_HALFLING_TREASURES")) return e.Active("傳家寶已收尾，另查夜獵的回報。", "Heirloom business ended. Check the hunt report separately.");
                    if (e.Has("BD_123_SHIELD_PROMISE")) return e.Active("已有交盾承諾，戰後向獵人確認交付。", "The shield was promised. Check delivery after the hunt.");
                    return e.Active("向獵人詢問塔科斯的盾牌。", "Ask the hunters about Takos's shield.");
                case "BD_SDD705_TURIN":
                    if (e.Has("SDD705_PERMISSION")) return e.DoneAt("SDD705_PERMISSION","圖林正式許可通行。", "Turin granted passage.");
                    if (e.Has("SDD705_PANIC", 2)) return e.DoneAt("SDD705_PANIC","已引開圖林，確認門的位置和開關。", "Turin was distracted. Check the door.");
                    if (e.Has("SDD705_PANIC", 1)) return e.Active("廚房已慌亂，告知圖林。", "Tell Turin about the kitchen panic.", "SDD705_PANIC", 2);
                    if (e.Has("BD_SDD705_TURIN", 2)) return e.Active("圖林拒絕協助，另查廚房動靜。", "Turin refused. Check the kitchen for a distraction.");
                    return e.Active("找圖林信任的人擔保通行。", "Find someone Turin trusts to vouch for you.", "SDD705_PERMISSION");
                case "BD_SDD315":
                    if (e.Has("BD_315_DEPOT_REWARD", 2)) return e.DoneAt("BD_315_DEPOT_REWARD","補給站已談完謝禮。", "Reward negotiations at the depot ended.");
                    if (e.Has("BD_315_DEPOT_REWARD", 1)) return e.Active("已約好謝禮，到補給站議價。", "A reward was promised. Negotiate at the depot.", "BD_315_DEPOT_REWARD", 2);
                    if (e.Has("BD_SDD315", 5)) return e.DoneAt("BD_SDD315","傷兵飲藥後好轉。", "The soldier improved after drinking the cure.");
                    if (e.Has("BD_SDD315", 4)) return e.Active("已取得藥水，送給傷兵。", "Take the potion to the wounded soldier.", "BD_SDD315", 5);
                    if (e.Has("BD_SDD315", 3)) return e.Active("向費魯斯克談妥付款條件。", "Settle payment terms with Ferrusk.", "BD_SDD315", 4);
                    if (e.Has("BD_SDD315", 2)) return e.Active("備妥兩千金幣再找費魯斯克。", "Bring 2,000 gold to Ferrusk.", "BD_SDD315", 3);
                    return e.Active("向費魯斯克打聽黏液病的藥。", "Ask Ferrusk about a cure for slime sickness.");
                case "BD_SDD307":
                    if (e.Has("BD_SDD307", 5)) return e.DoneAt("BD_SDD307","已回報詹姆文，物品另查交涉。", "Reported to Jamven. Check the exchange for items.");
                    if (e.Has("BD_SDD307", 6)) return e.Active("地表德魯伊已敵對，確認種子去向。", "The surface druids turned hostile. Check the seed.");
                    if (e.Has("BD_SDD307", 4)) return e.Active("費魯斯克提出委託，查地表兩名德魯伊。", "Ferrusk made an offer. Check the two surface druids.");
                    if (e.Has("BD_SDD307", 3)) return e.Active("根部已接受種子，回報詹姆文。", "The roots accepted the seed. Report to Jamven.", "BD_SDD307", 5);
                    if (e.Has("BD_SDD307", 2)) return e.Active("將附魔種子帶到地底根部。", "Take the enchanted seed to the underground roots.", "BD_SDD307", 3);
                    return e.Active("與詹姆文核對報酬承諾及種植條件。", "Check Jamven's offer and planting conditions.");
                case "BD_SDD305_DEN_OF_THIEVES":
                    if (e.Has("BD_SDD305_DEN_OF_THIEVES", 5) && e.Has("BD_SDD305_RHYNWIS_AIDING", 2)) return e.Done("已回報石手，營地也已安排密探。", "Stonehand received the report and spies were deployed.");
                    if (e.Has("BD_SDD305_RHYNWIS_AIDING", 1)) return e.Active("已承諾支援，戰鬥時查密探部署。", "Aid promised. Check spy deployment during battle.", "BD_SDD305_RHYNWIS_AIDING", 2);
                    if (e.Has("BD_SDD305_DEN_OF_THIEVES", 5)) return e.DoneAt("BD_SDD305_DEN_OF_THIEVES","已向石手回報，援軍另查部署。", "Reported to Stonehand. Check reinforcements separately.");
                    if (e.Has("BD_SDD305_DEN_OF_THIEVES", 4)) return e.Active("已談妥處置，回報石手。", "Terms agreed. Report to Stonehand.", "BD_SDD305_DEN_OF_THIEVES", 5);
                    if (e.Has("BD_SDD305_DEN_OF_THIEVES", 3)) return e.Active("瓦扎布拒談，向石手說明。", "Wazhab refused talks. Inform Stonehand.");
                    if (e.Has("BD_SYMBOL_FENCE", 5) && e.Has("BD_RING_FENCE", 5)) return e.Active("聖徽與戒指均已交付，到北側接洽。", "Both items delivered. Check the northern meeting.");
                    if (e.Has("BD_SYMBOL_FENCE", 2)) return e.Active("挑戰已勝，將聖徽帶回瓦扎布處。", "Challenge won. Bring the symbol to Wazhab.", "BD_SYMBOL_FENCE", 5);
                    if (e.Has("BD_RING_FENCE", 2)) return e.Active("戒指限當日出借，找瓦扎布交涉。", "The ring is on loan for one day. Speak to Wazhab.", "BD_RING_FENCE", 5);
                    if (e.Has("BD_SDD305_DEN_OF_THIEVES", 2)) return e.Active("前往營地北側赴約。", "Meet the contact in northern camp.");
                    return e.Active("向瓦扎布查探盜賊，分別確認聖徽和戒指。", "Ask Wazhab about the thieves and check both errands.");
                case "BD_BAELOTH_INTRO":
                    if (e.Has("BD_BAELOTH_JOIN") && e.Has("BD_MKHIIN_JOIN")) return e.Done("兩位同伴均有交談紀錄，同行查隊伍名單。", "Both conversations are recorded. Check the party roster.");
                    if (e.Has("BD_MKHIIN_JOIN")) return e.Active("米金已回應邀請，另找貝洛斯談表演。", "M'Khiin answered the invitation. Ask Baeloth about the show.");
                    if (e.Has("BD_BAELOTH_JOIN")) return e.Active("已談表演失敗，向米金提出邀請。", "The failed show was discussed. Invite M'Khiin.", "BD_MKHIIN_JOIN");
                    if (e.Has("BD_BAELOTH_INTRO", 6)) return e.Active("米金已投降，分別和兩人交談。", "M'Khiin surrendered. Talk to both performers.");
                    if (e.Has("BD_BAELOTH_INTRO", 5)) return e.Active("聽米金如何回應表演。", "Wait for M'Khiin's response.", "BD_BAELOTH_INTRO", 6);
                    if (e.Has("BD_BAELOTH_INTRO", 4)) return e.Active("已宣布開戰，留意米金登場。", "Battle announced. Watch for M'Khiin.", "BD_BAELOTH_INTRO", 5);
                    return e.Active("表演已啟動，觀看對手介紹與開戰。", "Watch the introductions and battle announcement.", "BD_BAELOTH_INTRO", 4);
                case "BD_SDD215_PRITCHARD":
                    if (e.Has("SDD215_KILL_PRITCHARD", 11)) return e.DoneAt("SDD215_KILL_PRITCHARD","已聽民兵談石手的處分。", "The militia discussed Stonehand's punishment.");
                    if (e.Has("SDD215_KILL_PRITCHARD", 10)) return e.Active("石手已介入，再找民兵。", "Stonehand intervened. Visit the militia again.", "SDD215_KILL_PRITCHARD", 11);
                    if (e.Has("SDD215_KILL_PRITCHARD", 5)) return e.DoneAt("SDD215_KILL_PRITCHARD","已回報民兵，普里查德生死另查。", "Militia report filed. Check Pritchard's fate separately.");
                    if (e.Has("SDD215_KILL_PRITCHARD", 3)) return e.Active("等普里查德落單再交涉。", "Wait for Pritchard to be alone.");
                    if (e.Has("SDD215_KILL_PRITCHARD", 1)) return e.Active("向民兵打聽普里查德的位置。", "Ask the militia where Pritchard is.");
                    if (e.Has("BD_SDD215_PRITCHARD", 4)) return e.DoneAt("BD_SDD215_PRITCHARD","格林特已道謝，民兵另有委託。", "Glint expressed thanks. The militia have a separate request.");
                    if (e.Has("BD_SDD215_PRITCHARD", 3)) return e.Active("已暫緩追究，聽格林特的回應。", "The matter was deferred. Hear Glint's response.", "BD_SDD215_PRITCHARD", 4);
                    return e.Active("讓格林特與普里查德談舊事。", "Let Glint discuss the past with Pritchard.");
                case "BD_PORIOS_SURRENDER":
                    if (e.Has("BD_SAREVOK_SWORD", 2)) return e.DoneAt("BD_SAREVOK_SWORD","已向愛蒙追問劍的消息。", "Imoen was questioned about the sword.");
                    if (e.Has("BD_SAREVOK_SWORD", 1)) return e.Active("劍已轉移，向愛蒙追問。", "The sword was moved. Ask Imoen.", "BD_SAREVOK_SWORD", 2);
                    return e.Active("已接受投降條件，向波利歐斯問劍。", "Terms accepted. Ask Porios about the sword.", "BD_SAREVOK_SWORD");
                case "BD_MUMMY_PLOT":
                    if (e.Has("BD_MUMMY_PLOT", 5) && e.Has("BD_SDD016", 2)) return e.Done("已回覆木乃伊並放回權杖。", "The mummy received an answer and the staff was returned.");
                    if (e.Has("BD_SDD016", 1)) return e.Active("尋回權杖並放回石棺。", "Recover the staff and return it to the sarcophagus.", "BD_SDD016", 2);
                    if (e.Has("BD_MUMMY_PLOT", 5)) return e.Active("木乃伊已獲答覆，另查幽靈的權杖。", "Mummy answered. Check the ghost's staff separately.");
                    if (e.Has("BD_MUMMY_PLOT", 4)) return e.Active("核對克拉茲處置後回覆木乃伊。", "Check Korlasz's fate and answer the mummy.", "BD_MUMMY_PLOT", 5);
                    if (e.Has("BD_MUMMY_PLOT", 3)) return e.Active("聽木乃伊的請託。", "Hear the mummy's request.", "BD_MUMMY_PLOT", 4);
                    if (e.Has("BD_MUMMY_PLOT", 1)) return e.Active("石棺已開，等木乃伊出現。", "Sarcophagus open. Wait for the mummy.", "BD_MUMMY_PLOT", 3);
                    return e.Active("回查兩座石棺的請託與回報。", "Check requests at both sarcophagi.");
                case "BD_HEARD_SEDITIOUS_TALK":
                    if (e.Has("BD_ALERTED_CORWIN", 2)) return e.DoneAt("BD_ALERTED_CORWIN","已返回詢問塞頓勳爵。", "Lord Serton was questioned again.");
                    if (e.Has("BD_ALERTED_CORWIN", 1)) return e.Active("回去詢問塞頓勳爵的去向。", "Return and ask about Lord Serton.", "BD_ALERTED_CORWIN", 2);
                    if (e.Has("BD_HEARD_SEDITIOUS_TALK", 3)) return e.DoneAt("BD_HEARD_SEDITIOUS_TALK","已直接呈上信件。", "The letter was presented directly.");
                    if (e.Has("BD_HEARD_SEDITIOUS_TALK", 2)) return e.DoneAt("BD_HEARD_SEDITIOUS_TALK","已向科溫回報密謀。", "The conspiracy was reported to Corwin.");
                    return e.Active("搜集密謀的信件交給科溫。", "Collect the conspirators' letter for Corwin.", "BD_HEARD_SEDITIOUS_TALK", 2);
                case "BD_MET_OPHYLLIS":
                    if (e.Has("BD_RESTORE_GOLD", 1)) return e.DoneAt("BD_RESTORE_GOLD","金幣依原記帳金額結算。", "Gold settled at the recorded amount.");
                    if (e.Has("BD_RESTORE_GOLD", 2)) return e.DoneAt("BD_RESTORE_GOLD","金幣按固定數額結算。", "Gold settled at a fixed amount.");
                    if (e.Has("BD_OPHYLIS_HAD_GOLD")) return e.Active("歐菲利斯說已取款，確認返還金額。", "Ophyllis reported recovering the gold. Check the payout.");
                    if (e.Has("BD_OPHYLLIS_LEAVES", 4)) return e.Active("到海岸大橋核對交付線索。", "Check the handoff at Coast Way Crossing.");
                    if (e.Has("BD_OPHYLLIS_LEAVES", 3)) return e.Active("到巨魔之爪森林核對交付線索。", "Check the handoff in Troll Claw Woods.");
                    if (e.Has("BD_OPHYLLIS_LEAVES", 5)) return e.Active("地區已安排重逢，找歐菲利斯交談。", "A reunion was arranged. Speak with Ophyllis.");
                    if (e.Has("BD_OPHYLLIS_LEAVES", 1)) return e.Active("在城中繼續對質存款下落。", "Continue questioning him in town about the deposit.", "BD_OPHYLLIS_LEAVES", 2);
                    if (e.Has("BD_OPHYLLIS_LEAVES", 2)) return e.Active("城中後續談話已記，沿途留意重逢。", "City follow-up recorded. Watch for him on the road.");
                    if (e.Has("BD_OPHYLLIS_KEGS")) return e.Active("到三個老酒桶找歐菲利斯。", "Seek Ophyllis at the Three Old Kegs.");
                    return e.Active("從金庫追查歐菲利斯的酒館去向。", "Trace Ophyllis from the vault to the tavern.", "BD_OPHYLLIS_KEGS");
                case "BD_SKIE_ENTAR_CAELAR":
                    if (e.Has("BD_PLAYER_EXILED")) return e.DoneAt("BD_PLAYER_EXILED","審訊已進入流放分支。", "The trial reached exile.");
                    if (e.Has("BD_TRIAL_INNOCENT")) return e.DoneAt("BD_TRIAL_INNOCENT","貝爾特已裁定辯護結果。", "Belt ruled on the defense.");
                    if (e.Has("BD_SKIE_PLOT", 15)) return e.DoneAt("BD_SKIE_PLOT","已回應史姬的後續談話。", "Skie's follow-up was answered.");
                    if (e.Has("BD_SKIE_PLOT", 10)) return e.Active("與重逢的史姬交談。", "Speak to Skie at the reunion.", "BD_SKIE_PLOT", 15);
                    if (e.Has("BD_SKIE_PLOT", 6)) return e.Active("遇險已回報，留意史姬再訪。", "Incident reported. Watch for Skie's return.");
                    if (e.Has("BD_SKIE_PLOT", 5)) return e.Active("已遇見史姬，回報遇險事件。", "Skie located. Report the incident.", "BD_SKIE_PLOT", 6);
                    if (e.Has("BD_SKIE_PLOT", 2)) return e.Active("依科溫建議前往事發地。", "Follow Corwin's advice to the scene.", "BD_SKIE_PLOT", 5);
                    if (e.Has("BD_SKIE_PLOT", 1)) return e.Active("史姬離營，與科溫商量搜尋。", "Skie left camp. Discuss the search with Corwin.", "BD_SKIE_PLOT", 2);
                    if (e.Has("BD_SKIE_ENTAR_CAELAR", 1)) return e.Active("向安塔追問凱拉身世。", "Ask Entar about Caelar's origins.", "BD_SKIE_ENTAR_CAELAR", 2);
                    return e.Active("核對史姬在焰拳的說詞和安塔的消息。", "Check Skie's account at the Fist and Entar's information.");
                case "BD_PC_WILLING_SURRENDER":
                    if (e.Has("BD_UGR_HOSTILE") && e.Has("BD_WARRENS_HOSTILE")) return e.Done("地下聖戰軍與坑道都已敵對。", "Both underground forces and warrens turned hostile.");
                    if (e.Has("BD_UGR_HOSTILE")) return e.Active("地下聖戰軍已警戒，另查艾納所在的坑道。", "Underground crusaders alerted. Check the warrens by Aina.");
                    if (e.Has("BD_WARRENS_HOSTILE")) return e.Active("坑道已敵對，另查地下聖戰軍警戒。", "Warrens hostile. Check underground crusader alert.");
                    return e.Active("已表示願投降，向德・蘭斯確認談判條件。", "Willingness to surrender recorded. Check terms with de Lancie.");
                case "BD_SDD350_DISCOVERED_CABAL":
                    if (e.Has("BD_SDD350_DISCOVERED_CABAL") && e.Has("BD_HEPHERNANN_TALK_BELHIFET")) return e.Done("兩項情報齊備，可供聯軍簡報核對。", "Both discoveries are available for the coalition briefing.");
                    if (e.Has("BD_SDD350_DISCOVERED_CABAL")) return e.Active("已聽克魯因計畫，留意海夫南與主人的談話。", "Kherriun's plan heard. Listen for Hephernaan's appeal.", "BD_HEPHERNANN_TALK_BELHIFET");
                    return e.Active("已偷聽海夫南，另查克魯因的計畫。", "Hephernaan overheard. Investigate Kherriun's plan.", "BD_SDD350_DISCOVERED_CABAL");
                case "BD_HALATA_RELEASED":
                    if (e.Has("BD_HALATA_FREED")) return e.DoneAt("BD_HALATA_FREED","巨龍已談妥離去。", "The dragon agreed to leave.");
                    if (e.Has("BD_HALATA_RELEASED", 2)) return e.Active("巨龍從碎罐現身，與牠商量離去。", "The dragon emerged from the broken jar. Discuss departure.", "BD_HALATA_FREED");
                    if (e.Has("BD_HALATA_RELEASED", 1)) return e.Active("克魯因召出巨龍，向巨龍交涉。", "Kherriun summoned the dragon. Negotiate its release.", "BD_HALATA_FREED");
                    return e.Active("幽魂罐已碎，留意巨龍現身。", "The jar shattered. Watch for the dragon.", "BD_HALATA_RELEASED", 2);
                case "BD_MINSC_FOLLOWUP":
                    if (e.Has("BD_MDD018", 3)) return e.DoneAt("BD_MDD018","已回應戴娜黑對凱拉的看法。", "Dynaheir's views on Caelar were answered.");
                    if (e.Has("BD_MDD018", 4)) return e.Active("當時戴娜黑未同行，核對現在的名單。", "Dynaheir was absent then. Check the current roster.");
                    if (e.Has("BD_MDD018", 2)) return e.Active("等待戴娜黑談凱拉的血統。", "Wait for Dynaheir to discuss Caelar's bloodline.", "BD_MDD018", 3);
                    if (e.Has("BD_MDD018", 1)) return e.Active("確認戴娜黑是否同行以追問血統。", "Check Dynaheir's presence for the bloodline discussion.");
                    if (e.Has("BD_MINSC_FOLLOWUP", 3)) return e.Active("引見已結束，另查同行名單。", "Introduction finished. Check the party roster.");
                    if (e.Has("BD_MINSC_FOLLOWUP", 2)) return e.Active("跟明斯克去見戴娜黑。", "Follow Minsc to Dynaheir.", "BD_MINSC_FOLLOWUP", 3);
                    return e.Active("請明斯克引見戴娜黑。", "Ask Minsc to introduce Dynaheir.", "BD_MINSC_FOLLOWUP", 2);
                case "BD_EDWIN_JOIN":
                    if (e.Has("BD_EDWIN_TALK", 3)) return e.DoneAt("BD_EDWIN_TALK","已追問艾德溫所說的背叛。", "Edwin was questioned about betrayal.");
                    if (e.Has("BD_EDWIN_TALK", 2)) return e.Active("追問艾德溫所說的背叛。", "Ask Edwin about betrayal.", "BD_EDWIN_TALK", 3);
                    if (e.Has("BD_EDWIN_TALK", 1)) return e.Active("問艾德溫凱拉和海夫南的消息。", "Ask Edwin about Caelar and Hephernaan.", "BD_EDWIN_TALK", 2);
                    if (e.Has("BD_EDWIN_JOIN", 2)) return e.Active("三人交涉條件已記，聽各方答覆。", "Conditions for three-way talks recorded. Hear their replies.");
                    return e.Active("與艾德溫談明斯克、戴娜黑同行的條件。", "Discuss traveling with Minsc and Dynaheir with Edwin.");
                case "BD_VOGHILN_JOIN":
                    if (e.Has("BD_MDD206", 2)) return e.DoneAt("BD_MDD206","已走到橋頭堡團聚對話。", "The Bridgefort reunion greeting occurred.");
                    if (e.Has("BD_MDD206", 1)) return e.Active("卡立德已準備好，帶賈希拉會面。", "Khalid is ready. Bring Jaheira to him.", "BD_MDD206", 2);
                    if (e.Has("BD_JAHEIRA_JOIN", -1)) return e.Active("引介已談崩，確認沃格林的態度。", "Introduction broke down. Check Voghiln's reaction.");
                    if (e.Has("BD_JAHEIRA_JOIN", 1)) return e.Active("已談引介，去橋頭堡找卡立德。", "Introduction discussed. Find Khalid at Bridgefort.");
                    if (e.Has("BD_VOGHILN_JOIN", 2)) return e.Active("已回答邀請，請沃格林引介賈希拉。", "Invitation answered. Ask Voghiln to introduce Jaheira.");
                    return e.Active("聽沃格林的邀請並答覆。", "Hear Voghiln's invitation and respond.", "BD_VOGHILN_JOIN", 2);
                case "BD_SPOKEN_SAFANA":
                    if (e.Has("BD_CORWIN_SAFANA_COMMENTS") && e.Has("BD_DRINKS_CORWIN", 3)) return e.Done("營地評論和續杯話題均已記錄。", "Camp comments and the refill discussion are recorded.");
                    if (e.Has("BD_DRINKS_CORWIN", 2)) return e.Active("與科溫談是否續杯。", "Discuss another drink with Corwin.", "BD_DRINKS_CORWIN", 3);
                    if (e.Has("BD_DRINKS_CORWIN", 1)) return e.Active("繼續與科溫聊酒館話題。", "Continue the tavern conversation with Corwin.", "BD_DRINKS_CORWIN", 2);
                    if (e.Has("BD_CORWIN_SAFANA_COMMENTS")) return e.Active("已有營地評論，另可邀科溫喝酒。", "Camp remarks recorded. Invite Corwin for drinks separately.");
                    if (e.Has("BD_SAFANA_JOIN")) return e.Active("已答應招募，留意莎法娜和科溫在營地的評論。", "Recruitment agreed. Listen for Safana and Corwin in camp.");
                    if (e.Has("BD_SPOKEN_SAFANA", 2)) return e.Active("初見已談完，到營地聽兩人評論。", "First meeting ended. Listen for camp comments.");
                    return e.Active("再與莎法娜談同行。", "Discuss traveling together with Safana.", "BD_SPOKEN_SAFANA", 2);
                case "BD_SPOKEN_RASAAD":
                    if (e.Has("BD_RASAAD_JOIN", 3)) return e.DoneAt("BD_RASAAD_JOIN","已回答野外邀請，同行查隊伍。", "Invitation answered. Check the roster for membership.");
                    if (e.Has("BD_SPOKEN_RASAAD")) return e.Active("已和拉薩德重逢，在野外回應邀請。", "Rasaad met again. Respond to the wilderness invitation.", "BD_RASAAD_JOIN", 3);
                    return e.Active("早期區域已安排拉薩德，找他交談。", "Rasaad was placed in an early area. Speak to him.", "BD_SPOKEN_RASAAD");
                case "BD_GLINT_PLOT":
                    if (e.Has("BD_SDD215", 10)) return e.DoneAt("BD_SDD215","霍奇的告別或退款談話已結束。", "Hodg's farewell or refund conversation ended.");
                    if (e.Has("BD_SDD215", 5)) return e.Active("已拿修好的靴子，向霍奇告別。", "Boots collected. Say farewell to Hodg.", "BD_SDD215", 10);
                    if (e.Has("BD_SDD215", 1)) return e.Active("已委託修靴，回找霍奇取件。", "Boot repair requested. Return to Hodg.", "BD_SDD215", 5);
                    if (e.Has("BD_GLINT_PRITCHARD")) return e.Active("普里查德遭遇已記，向格林特問其他親族。", "Pritchard encounter recorded. Ask Glint about other relatives.");
                    if (e.Has("BD_GLINT_PLOT", 2)) return e.Active("親族日誌已記，到營地找霍奇修靴。", "Family journal updated. Find Hodg in camp for repairs.");
                    return e.Active("在聯軍營地和格林特談親族。", "Discuss relatives with Glint at camp.", "BD_GLINT_PLOT", 2);
                case "BD_TALKED_TO_MIZHENA":
                    if (e.Has("BD_MIZHENA_AMULET_QUEST", 2) && e.Has("BD_SPOKE_TO_MIZHENAS_FATHER", 1)) return e.Done("護身符已還，也與烏羅德確認口信。", "Amulet returned and message confirmed with Urod.");
                    if (e.Has("BD_SPOKE_TO_MIZHENAS_FATHER", 1)) return e.Active("口信已確認，帶回米澤娜處。", "Take Urod's message to Mizhena.");
                    if (e.Has("BD_MIZHENAS_FATHER_QUEST")) return e.Active("已受託尋親，向烏羅德核對口信。", "Family search accepted. Confirm the message with Urod.", "BD_SPOKE_TO_MIZHENAS_FATHER");
                    if (e.Has("BD_MIZHENA_AMULET_QUEST", 2)) return e.Active("已還護身符，另問米澤娜父親的消息。", "Amulet returned. Ask about Mizhena's father.");
                    if (e.Has("BD_MIZHENA_AMULET_QUEST", 1)) return e.Active("找回護身符交給米澤娜。", "Return the amulet to Mizhena.", "BD_MIZHENA_AMULET_QUEST", 2);
                    if (e.Has("BD_SPOKE_TO_MIZHENAS_FATHER", 3)) return e.Active("曾表示不認識米澤娜，先找她談身世。", "You denied knowing Mizhena. Ask her about her family.");
                    return e.Active("向米澤娜分別詢問護身符與尋親。", "Ask Mizhena about her amulet and her father separately.");
                case "BD_FOUND_SPIDER_CAVE":
                    if (e.Has("BD_REVEAL_SPIDER_LAIR", 2) && e.Has("BD_PC_SAW_SPIDER")) return e.Done("蛛巢場景及蜘蛛遭遇均有紀錄，材料另查。", "Lair scene and spider encounter recorded. Check ingredients separately.");
                    if (e.Has("BD_REVEAL_SPIDER_LAIR", 2)) return e.Active("蛛巢場景已處理，向涅拉查材料清單。", "Lair scene processed. Check Neera's ingredients.");
                    if (e.Has("BD_PC_SAW_SPIDER")) return e.Active("已遇蜘蛛，向涅拉確認蜘蛛腿。", "Spider encountered. Ask Neera about the leg.");
                    if (e.Has("BD_REVEAL_SPIDER_LAIR", 1)) return e.Active("循涅拉線索前往蛛巢。", "Follow Neera's lead to the lair.", "BD_REVEAL_SPIDER_LAIR", 2);
                    return e.Active("進洞尋找蜘蛛，再向涅拉確認材料。", "Look for spiders inside and check materials with Neera.", "BD_PC_SAW_SPIDER");
                case "BD_MURSCHAMPION":
                    if (e.Has("BD_325RETURNEDTOMURS")) return e.DoneAt("BD_325RETURNEDTOMURS","已向穆爾斯交代斯勒格下落。", "Slug's fate was reported to Murs.");
                    if (e.Has("BD_SLUGOGRECACHE", 4)) return e.Active("已查藏物，向穆爾斯交代斯勒格下落。", "Cache checked. Tell Murs about Slug.", "BD_325RETURNEDTOMURS");
                    if (e.Has("BD_SLUGOGRECACHE", 3)) return e.Active("已接近藏物，查看容器。", "Near the cache. Inspect the container.", "BD_SLUGOGRECACHE", 4);
                    if (e.Has("BD_SLUGOGRECACHE", 1, 2)) return e.Active("循斯勒格的線索找藏物。", "Follow Slug's lead to the cache.", "BD_SLUGOGRECACHE", 3);
                    if (e.Has("BD_DUNGEONSLUG", 3)) return e.Active("斯勒格已敵對，告知穆爾斯。", "Slug turned hostile. Tell Murs.", "BD_325RETURNEDTOMURS");
                    if (e.Has("BD_DUNGEONSLUG", 2)) return e.Active("已讓斯勒格離去，回報穆爾斯。", "Slug allowed to leave. Report to Murs.", "BD_325RETURNEDTOMURS");
                    if (e.Has("BD_DUNGEONSLUG", 1)) return e.Active("已談妥交換，問斯勒格藏物位置。", "Trade agreed. Ask Slug about the cache.");
                    if (e.Has("BD_MURSALLY")) return e.Active("已談求援，找斯勒格商量自由。", "Aid discussed. Ask Slug about freedom.");
                    return e.Active("已替穆爾斯出戰，另問瓦普拉克能否支援。", "Champion role recorded. Ask Vaprak for support.", "BD_MURSALLY");
                case "BD_SDD221":
                    if (e.Has("BD_SDD221", 6) && e.Has("BD_SDD221_LOOT", 2) && e.Has("BD_SDD221_SPIDER", 2)) return e.Done("幽魂後續、遺物及蛛巢談話均已記錄。", "Spirit follow-up, relic and nest discussions recorded.");
                    if (e.Has("BD_SDD221_SPIDER", 1)) return e.Active("回應米金的蛛巢觀察。", "Answer M'Khiin about the nest.", "BD_SDD221_SPIDER", 2);
                    if (e.Has("BD_SDD221", 6)) return e.Active("已談交涉後續，另查遺物和蛛巢。", "Debrief heard. Check relic and nest separately.");
                    if (e.Has("BD_SDD221", 5)) return e.Active("交涉已結束，找米金或科溫談後續。", "Negotiations ended. Debrief with M'Khiin or Corwin.", "BD_SDD221", 6);
                    if (e.Has("BD_SDD221", 4)) return e.Active("幽魂停戰，完成交涉。", "Spirits paused fighting. Finish negotiations.", "BD_SDD221", 5);
                    if (e.Has("BD_SDD221", 3)) return e.Active("米金開始召喚，留意幽魂是否停戰。", "Summoning started. Watch for a truce.", "BD_SDD221", 4);
                    if (e.Has("BD_SDD221", 1, 2)) return e.Active("場景交談已觸發，聽米金召喚幽魂。", "Scene started. Listen for M'Khiin's summoning.", "BD_SDD221", 3);
                    return e.Active("分別核對米金的遺物和蛛巢話題。", "Check M'Khiin's relic and nest discussions separately.");
                case "BD_SDD221_KRUNTUR":
                    if (e.Has("BD_SDD221E", 3)) return e.DoneAt("BD_SDD221E","克朗圖已答覆，裝備另查背包。", "Kruntur answered. Verify gear in inventory.");
                    if (e.Has("BD_SDD221_KRUNTUR", 2)) return e.Active("米金已說完決定，聽克朗圖答覆。", "M'Khiin stated her decision. Hear Kruntur's reply.", "BD_SDD221E", 3);
                    if (e.Has("BD_SDD221E", 1)) return e.Active("已選法袍和杖，聽米金說明。", "Robe and staff chosen. Hear M'Khiin's explanation.");
                    if (e.Has("BD_SDD221E", 2)) return e.Active("已選護甲，聽米金說明。", "Armor chosen. Hear M'Khiin's explanation.");
                    return e.Active("克朗圖已現身，讓米金選擇裝備。", "Kruntur appeared. Let M'Khiin choose gear.");
                case "BD_SDD251":
                    if (e.Has("BD_SDD251", 11)) return e.DoneAt("BD_SDD251","直接敵對的戰鬥已結算。", "Direct confrontation resolved.");
                    if (e.Has("BD_SDD251", 5)) return e.DoneAt("BD_SDD251","交涉引起的戰鬥已結算。", "Combat after negotiations resolved.");
                    if (e.Has("BD_SDD251", 10)) return e.Active("已直接敵對，戰後核對路障。", "Direct hostility. Check the roadblock after combat.", "BD_SDD251", 11);
                    if (e.Has("BD_SDD251", 4)) return e.Active("交涉已引發戰鬥，戰後核對路障。", "Negotiations led to combat. Check the roadblock afterward.", "BD_SDD251", 5);
                    if (e.Has("BDSDD251_TALK", 3)) return e.DoneAt("BDSDD251_TALK","已與米金談過關經過。", "The crossing was discussed with M'Khiin.");
                    if (e.Has("BDSDD251_TALK", 2)) return e.Active("米金已談付款，另查放行及金額。", "M'Khiin discussed payment. Check passage and cost.");
                    if (e.Has("BD_SDD251", 3)) return e.Active("已談過通行條件，向米金問經過。", "Passage discussed. Ask M'Khiin about it.", "BDSDD251_TALK", 3);
                    if (e.Has("BD_SDD251", 2)) return e.Active("已嘗試召喚，確認巴圖克斯的反應。", "Summoning attempted. Check Bhatuks's response.");
                    return e.Active("與巴圖克斯談放行條件。", "Discuss passage terms with Bhatuks.");
                case "BD_THRIX_PLOT":
                    if (e.Has("BD_THRIX_RIDDLE_WON") && e.Has("BD_THRIX_RIDDLE_LOST")) return e.Conflict("答對與答錯紀錄並存，需核對謎題對話。", "Both riddle results recorded. Check the exchange.");
                    if (e.Has("BD_THRIX_PLOT", 20)) return e.DoneAt("BD_THRIX_PLOT","已符合地區通行條件。", "Area passage conditions met.");
                    if (e.Has("BD_THRIX_PLOT", 15)) return e.Active("索魂已暫緩，確認通路。", "Soul collection deferred. Check passage.", "BD_THRIX_PLOT", 20);
                    if (e.Has("BD_THRIX_RIDDLE_WON")) return e.Active("答對謀殺，確認通行條件。", "Murder was correct. Check passage.", "BD_THRIX_PLOT", 20);
                    if (e.Has("BD_THRIX_RIDDLE_LOST")) return e.Active("答錯或拒答，確認誰押上靈魂。", "Wrong answer or refusal. Check whose soul was pledged.");
                    if (e.Has("BD_THRIX_PLOT", 10)) return e.Active("已答題，另查輸贏及靈魂賭注。", "Riddle answered. Check outcome and stakes.");
                    if (e.Has("BD_THRIX_PLOT", 4)) return e.Active("援軍已出現，戰後確認通路。", "Reinforcements arrived. Check passage after combat.");
                    if (e.Has("BD_THRIX_SACRIFICE_SELF")) return e.Active("已押自己的靈魂，回答謎題。", "Your soul is at stake. Answer the riddle.", "BD_THRIX_PLOT", 10);
                    if (e.Has("BD_THRIX_SACRIFICE_COMPANION")) return e.Active("已押同伴靈魂，核對是否改押自己。", "A companion's soul was pledged. Check for substitution.");
                    if (e.Has("BD_THRIX_PLOT", 5)) return e.Active("已進入猜謎，確認賭注。", "Riddle offered. Verify the stakes.");
                    return e.Active("與斯瑞克斯談判，確認通行代價。", "Negotiate the price of passage with Thrix.");
                case "CHAPTER":
                    if (e.Read("CHAPTER", 13)) return e.Active("第十三章條件相符，另查審訊結果。", "Chapter 13 condition met. Check trial results separately.");
                    if (e.Read("CHAPTER", 8)) return e.Active("第八章條件相符，另查公爵宮離場標記。", "Chapter 8 condition met. Check palace departure separately.");
                    if (e.Read("CHAPTER", 9) || e.Read("CHAPTER", 10) || e.Read("CHAPTER", 11) || e.Read("CHAPTER", 12)) return e.Active("可對照魔寵的章節話題，戰況另查。", "Compare familiar dialogue with the chapter. Check battle results separately.");
                    if (e.Has("BD_HAVE_SOD")) return e.Active("已有資料片來源紀錄，核對章節與序幕。", "Expansion origin recorded. Check chapter and prologue.");
                    if (e.Has("DREAM", 7)) return e.Active("開場夢境已指定，另查來源與章節。", "Opening dream set. Check origin and chapter separately.");
                    return e.Active("第七章可沿用，查資料片來源及夢境。", "Chapter 7 can carry over. Check origin and dream.");
                case "BD_BRIDGEFORT_PLOT":
                    if (e.Has("BD_FISTS_ATTACK", 4)) return e.DoneAt("BD_FISTS_ATTACK","地區已接手部隊，出戰結果另查。", "Area script took control of troops. Check combat separately.");
                    if (e.Has("BD_FISTS_ATTACK", 3)) return e.Active("已接令，留意部隊移交。", "Orders received. Watch for troop transfer.", "BD_FISTS_ATTACK", 4);
                    if (e.Has("BD_FISTS_ATTACK", 2)) return e.Active("已轉達卡立德消息，等接令。", "Khalid's message passed. Await orders.", "BD_FISTS_ATTACK", 3);
                    if (e.Has("BD_FISTS_ATTACK", 1)) return e.Active("焰拳準備接洽，轉達卡立德消息。", "Fist ready. Relay Khalid's message.", "BD_FISTS_ATTACK", 2);
                    if (e.Has("BD_BF_ACTION_PLAN", 2)) return e.Active("目前偏向談判或暫緩進攻，再問卡立德。", "Talks favored or attack delayed. Recheck with Khalid.");
                    if (e.Has("BD_BF_ACTION_PLAN", 3)) return e.Active("目前偏向進攻或暫緩談判，再問卡立德。", "Attack favored or talks delayed. Recheck with Khalid.");
                    if (e.Has("BD_BRIDGEFORT_PLOT", 6)) return e.Active("已獲備戰答覆，聯絡焰拳。", "Readiness discussed. Contact the Fist.");
                    return e.Active("向卡立德確認目前計畫並通知焰拳。", "Check Khalid's current plan and inform the Fist.");
                case "BD_BARGHEST_PLOT":
                    if (e.Has("BD_SABOTAGED_DRAWBRIDGE")) return e.DoneAt("BD_SABOTAGED_DRAWBRIDGE","吊橋已破壞，橋頭堡結果另查。", "Drawbridge sabotaged. Check Bridgefort separately.");
                    if (e.Has("BD_MARI_PLOT", 2)) return e.Active("操作吊橋引起瑪麗質問，回應她。", "Answer Mari's challenge about the drawbridge.");
                    if (e.Has("BD_BRIDGEFORT_PLOT", 24)) return e.Active("犬魔轉入戰鬥，查吊橋狀況。", "Barghest entered combat. Check the drawbridge.");
                    if (e.Has("BD_BRIDGEFORT_PLOT", 21, 22)) return e.Active("吊橋過場已啟動，留意破壞結果。", "Drawbridge scene underway. Check for sabotage.", "BD_SABOTAGED_DRAWBRIDGE");
                    if (e.Has("BD_CHARNAME_REVEALED")) return e.Active("身分已公開，留意瑪麗對守城的看法。", "Identity revealed. Hear Mari on the defense.");
                    return e.Active("與犬魔談身分，再查吊橋。", "Discuss identity with the Barghest and check the bridge.");
                case "BD_SDD201_MISSING_PATROL":
                    if (e.Has("BD_SDD201_MISSING_PATROL", 4)) return e.DoneAt("BD_SDD201_MISSING_PATROL","已向卡姆提起侄子，生死另查。", "Nephew discussed with Kharm. Check survival separately.");
                    if (e.Has("BD_SDD201_MISSING_PATROL", 5)) return e.Active("找指揮官到場與哨衛交涉。", "Bring the commander to the sentry.");
                    if (e.Has("BD_SDD201_MISSING_PATROL", 3)) return e.Active("巡邏結果已交代，另向卡姆談侄子。", "Patrol reported. Ask Kharm about his nephew.", "BD_SDD201_MISSING_PATROL", 4);
                    if (e.Has("BD_SDD201_MISSING_KEHERRAM", 4)) return e.Active("將徽章帶給哨衛核對。", "Bring the insignia to the sentry.");
                    if (e.Has("BD_SDD201_MISSING_KEHERRAM", 3)) return e.Active("已有傷亡，向哨衛交代巡邏結果。", "Casualties recorded. Report the patrol's fate.", "BD_SDD201_MISSING_PATROL", 3);
                    if (e.Has("BD_SDD201_MISSING_KEHERRAM", 2)) return e.Active("已放人，向哨衛回報。", "Prisoner released. Report to the sentry.", "BD_SDD201_MISSING_PATROL", 3);
                    if (e.Has("BD_SDD201_MISSING_KEHERRAM", 1)) return e.Active("循呼救聲救出凱赫雷姆。", "Follow the cries and free Keherram.", "BD_SDD201_MISSING_KEHERRAM", 2);
                    return e.Active("向哨衛說明身分並尋找巡邏隊。", "Identify yourself and search for the patrol.");
                case "BD_KNOW_DARAN":
                    if (e.Has("BD_DOD_DARAN_REUNITED")) return e.DoneAt("BD_DOD_DARAN_REUNITED","已在深處重逢達朗，回報前查巫妖及深脈。", "Daran found below. Check the lich and Deepvein before reporting.");
                    if (e.Has("BD_DOD_SAW_LICH")) return e.Active("已見巫妖，向深處尋找達朗。", "Lich seen. Search deeper for Daran.", "BD_DOD_DARAN_REUNITED");
                    if (e.Has("BD_DOD_KNOW_DEEPVEIN")) return e.Active("向深脈兄弟問地下倖存者。", "Ask the Deepvein brothers about survivors.");
                    if (e.Has("BD_KNOW_DIG", 2)) return e.Active("已入挖掘場，在深處尋找倖存者。", "Inside the dig. Search below for survivors.");
                    if (e.Has("BD_KNOW_DIG", 1)) return e.Active("已答應查探，進入挖掘場。", "Investigation accepted. Enter the dig.", "BD_KNOW_DIG", 2);
                    return e.Active("向達朗詢問地下倖存者的委託。", "Ask Daran about the search for survivors.");
                case "BD_DEEPVEIN_TROOPS":
                    if (e.Has("BD_DEEPVEIN_TROOPS", 2) && e.Has("BD_DOD_DSC_SUPPORT", 2)) return e.Done("兩支援軍都已部署。", "Both forces deployed.");
                    if (e.Has("BD_DEEPVEIN_TROOPS", 2)) return e.Active("深脈士兵已調來，查冷爐攻城接應。", "Deepvein troops arrived. Check Coldhearth's siege support.");
                    if (e.Has("BD_DOD_DSC_SUPPORT", 2)) return e.Active("冷爐已接應，查深脈的營地士兵。", "Coldhearth provided support. Check Deepvein's camp troops.");
                    if (e.Has("BD_DEEPVEIN_TROOPS", 1) && e.Has("BD_DOD_DSC_SUPPORT", 1)) return e.Active("兩方已承諾，分查營地與攻城部署。", "Both pledged support. Check camp and siege deployments.");
                    if (e.Has("BD_DEEPVEIN_TROOPS", 1)) return e.Active("深脈已答應，查營地士兵。", "Deepvein pledged aid. Check camp troops.", "BD_DEEPVEIN_TROOPS", 2);
                    return e.Active("冷爐已答應，攻城時查接應。", "Coldhearth pledged aid. Check at the siege.", "BD_DOD_DSC_SUPPORT", 2);
                case "BD_GREEN_DRAGON_AWAKE":
                    if (e.Has("BD_205_FORGE_DRAGONSCALE", 2)) return e.DoneAt("BD_205_FORGE_DRAGONSCALE","龍鱗成品已領，品項查委託。", "Scale gear collected. Check the order for type.");
                    if (e.Has("BD_205_FORGE_DRAGONSCALE_ITEM", 1)) return e.Active("已選龍鱗盾，等候後向傑格領取。", "Scale shield selected. Return to Jegg after the wait.", "BD_205_FORGE_DRAGONSCALE", 2);
                    if (e.Has("BD_205_FORGE_DRAGONSCALE_ITEM", 2)) return e.Active("已選龍鱗甲，等候後向傑格領取。", "Scale armor selected. Return to Jegg after the wait.", "BD_205_FORGE_DRAGONSCALE", 2);
                    if (e.Has("BD_205_FORGE_DRAGONSCALE", 1)) return e.Active("已交龍鱗，向傑格核對品項及工時。", "Scales submitted. Check order and timing with Jegg.");
                    if (e.Has("BD_GREEN_DRAGON_AWAKE", 2)) return e.Active("地區已處理甦醒，另查龍鱗庫存。", "Area handled awakening. Check scales in inventory.");
                    return e.Active("龍蛋引起甦醒，留意綠龍動靜。", "Awakening triggered. Watch the green dragon.", "BD_GREEN_DRAGON_AWAKE", 2);
                case "BD_205_FORGE_VOIDSTONES":
                    if (e.Has("BD_205_FORGE_VOIDSTONES", 2)) return e.DoneAt("BD_205_FORGE_VOIDSTONES","虛空之石成品已領，查品項及背包。", "Voidstone order collected. Check item selection and inventory.");
                    if (e.Has("BD_205_FORGE_VOIDSTONES_ITEM", 1)) return e.Active("選了劍，向傑格領取。", "Sword selected. Collect from Jegg.", "BD_205_FORGE_VOIDSTONES", 2);
                    if (e.Has("BD_205_FORGE_VOIDSTONES_ITEM", 2)) return e.Active("選了箭，向傑格領取。", "Arrows selected. Collect from Jegg.", "BD_205_FORGE_VOIDSTONES", 2);
                    if (e.Has("BD_205_FORGE_VOIDSTONES_ITEM", 3)) return e.Active("選了投石彈丸，向傑格領取。", "Sling bullets selected. Collect from Jegg.", "BD_205_FORGE_VOIDSTONES", 2);
                    if (e.Has("BD_205_FORGE_VOIDSTONES_ITEM", 4)) return e.Active("選了戰錘，向傑格領取。", "War hammer selected. Collect from Jegg.", "BD_205_FORGE_VOIDSTONES", 2);
                    return e.Active("石頭已交，向傑格選擇四種成品之一。", "Stones submitted. Choose one of Jegg's four products.");
                case "BD_205_FORGE_CARAPACE":
                    if (e.Has("BD_205_FORGE_CARAPACE", 2) && e.Has("BD_205_MKHIIN_ARMOR", 2)) return e.Done("外殼成品與米金護甲均已交付。", "Both shell gear and M'Khiin's armor delivered.");
                    if (e.Has("BD_205_MKHIIN_ARMOR", 1)) return e.Active("米金的護甲需八小時，再找傑格。", "Return to Jegg after eight hours for M'Khiin's armor.", "BD_205_MKHIIN_ARMOR", 2);
                    if (e.Has("BD_205_FORGE_CARAPACE", 2)) return e.Active("已領外殼成品，另查米金的護甲。", "Shell gear collected. Check M'Khiin's armor separately.");
                    if (e.Has("BD_205_FORGE_CARAPACE_ITEM", 1)) return e.Active("已選外殼盾，找傑格領取。", "Shell shield selected. Collect from Jegg.", "BD_205_FORGE_CARAPACE", 2);
                    if (e.Has("BD_205_FORGE_CARAPACE_ITEM", 2)) return e.Active("已選外殼鎧甲，找傑格領取。", "Shell armor selected. Collect from Jegg.", "BD_205_FORGE_CARAPACE", 2);
                    if (e.Has("BD_205_MKHIIN_ARMOR", 2)) return e.Active("已交付米金護甲，外殼另查。", "M'Khiin's armor delivered. Check shell order separately.");
                    return e.Active("外殼已交，向傑格選盾或鎧甲。", "Shell submitted. Choose shield or armor with Jegg.");
                case "BD_JEGG_PLOT":
                    if (e.Has("BD_205_STAKEOUT", 6)) return e.DoneAt("BD_205_STAKEOUT","羅阿克已開始破壞。", "Roak began sabotage.");
                    if (e.Has("BD_205_STAKEOUT", 5)) return e.Active("羅阿克到場，聽他的說詞。", "Roak arrived. Hear his account.");
                    if (e.Has("BD_205_STAKEOUT", 4)) return e.Active("卡立德已離開，繼續觀察店內來客。", "Khalid left. Watch shop visitors.");
                    if (e.Has("BD_205_STAKEOUT", 3)) return e.Active("守衛已離開，留意店門。", "Guards left. Watch the shop entrance.");
                    if (e.Has("BD_205_STAKEOUT", 2)) return e.Active("已有人等鐵匠，觀察來客。", "Someone awaits the smith. Watch for visitors.");
                    if (e.Has("BD_WYNAN_PLOT", 2)) return e.Active("已問介紹人，核對隱形及同行條件。", "Referral discussed. Check invisibility and companions.");
                    if (e.Has("BD_WYNAN_PLOT", 1)) return e.Active("再向威南追問介紹人。", "Ask Wynan about the contact.", "BD_WYNAN_PLOT", 2);
                    return e.Active("已與傑格交涉，查看鐵匠鋪的埋伏條件。", "Jegg consulted. Check stakeout conditions at the smithy.");
                case "BD_208_STATUS":
                    if (e.Has("BD_208_STATUS", 5)) return e.DoneAt("BD_208_STATUS","已與塔蘭迪斯談過戰鬥，朋友和藥劑另查。", "Battle discussed with Tharandis. Check friend and potions separately.");
                    if (e.Has("BD_208_STATUS", 4)) return e.Active("已答覆應戰方式，戰後找塔蘭迪斯。", "Tactics discussed. Visit Tharandis after battle.", "BD_208_STATUS", 5);
                    if (e.Has("BD_208_STATUS", 3)) return e.Active("驚怖魔現身，決定如何應戰。", "Fright creature appeared. Choose tactics.", "BD_208_STATUS", 4);
                    if (e.Has("BD_208_STATUS", 2)) return e.Active("已聽旅人處境，留意驚怖魔。", "Traveler heard. Watch for the creature.", "BD_208_STATUS", 3);
                    if (e.Has("BD_208_STATUS", 1)) return e.Active("詢問旅人為何求助。", "Ask why the traveler needs help.", "BD_208_STATUS", 2);
                    return e.Active("向特里姆分別問朋友和藥劑。", "Ask Trimm separately about friend and potions.");
                case "BD_SDD222":
                    if (e.Source == "BDTHARAN.DLG")
                    {
                        if (e.Has("BD_SDD222_THARAN", 5)) return e.DoneAt("BD_SDD222_THARAN","翻臉後日誌已更新。", "Journal updated after hostility.");
                        if (e.Has("BD_SDD222_THARAN", 4)) return e.Active("塔蘭迪斯已翻臉，留意日誌。", "Tharandis turned hostile. Check the journal.", "BD_SDD222_THARAN", 5);
                        if (e.Has("BD_SDD222_THARAN", 2)) return e.DoneAt("BD_SDD222_THARAN","塔蘭迪斯已道謝，另查項鍊去向。", "Tharandis gave thanks. Check necklace ownership.");
                        if (e.Has("BD_SDD222_THARAN", 1)) return e.DoneAt("BD_SDD222_THARAN","塔蘭迪斯已驅離隊伍，實得報酬另查。", "Tharandis dismissed the party. Check actual payment.");
                        if (e.Has("BD_SDD222_TEN060B")) return e.Active("已出示項鍊，核對持有人和答覆。", "Necklace shown. Verify owner and reply.");
                        if (e.Has("BD_SDD222", 4)) return e.Active("死訊已告知，向塔蘭迪斯出示項鍊。", "Death reported. Show Tharandis the necklace.", "BD_SDD222_TEN060B");
                        return e.Active("共用收尾，需查塔蘭迪斯反應與項鍊持有人。", "Shared ending. Check Tharandis's reaction and necklace holder.");
                    }
                    if (e.Has("BD_SDD222_PERP", 2)) return e.Active("已揭穿朱妮婭，另查家屬回應。", "Junia exposed. Check the family's response.");
                    if (e.Has("BD_SDD222_PERP", 1)) return e.Active("已聽指控，核對耶莫里的證詞。", "Accusation heard. Check Yemori's account.");
                    if (e.Has("BD_SDD222", 6)) return e.Active("共用收尾，核對指認和項鍊回報。", "Shared ending. Check accusation and necklace report.");
                    if (e.Has("BD_SDD222", 5)) return e.Active("朱妮婭指向耶莫里，查證她的說法。", "Junia named Yemori. Verify her claim.");
                    if (e.Has("BD_SDD222", 3)) return e.Active("比對朱妮婭的線索與死者印記。", "Compare Junia's clue with the marks.");
                    if (e.Has("KNOW_VELSHAROON")) return e.Active("已認出儀式，向朱妮婭對質。", "Rite recognized. Confront Junia.");
                    if (e.Has("BD_SDD222", 2)) return e.Active("搬運後請法師辨認儀式。", "Ask a mage to identify the rite.");
                    return e.Active("依朱妮婭委託搬運死者。", "Move the deceased for Junia.", "BD_SDD222", 2);
                case "BD_SDD225":
                    if (e.Has("BD_SDD225", 99)) return e.DoneAt("BD_SDD225","焰拳已處理完畢。", "The Fist resolved the matter.");
                    if (e.Has("BD_SDD225", 10)) return e.Active("尚未驅離便已回報，追問焰拳處置。", "Reported before removal. Check the Fist's response.", "BD_SDD225", 99);
                    if (e.Has("BD_SDD225", 6)) return e.Active("已有敗退或傷亡，回報焰拳。", "Retreat or casualties recorded. Report to the Fist.");
                    if (e.Has("BD_SDD225", 4)) return e.Active("強行驅離受阻，確認小隊傷亡。", "Forced removal failed. Check casualties.");
                    if (e.Has("BD_SDD225", 3)) return e.Active("已勸離，回報焰拳。", "Persuasion succeeded. Report to the Fist.", "BD_SDD225", 99);
                    if (e.Has("BD_SDD225_STASH", 2)) return e.Active("橋頭堡已重逢卡瓦，另查小隊去向。", "Kava met at Bridgefort. Check the squad separately.");
                    if (e.Has("BD_SDD225", 2)) return e.Active("已談找酒，向小隊確認條件。", "Wine discussed. Verify terms with the squad.");
                    if (e.Has("BD_SDD225", 5)) return e.Active("已聽半獸人解釋，與卡瓦商量離開。", "Half-orcs heard. Discuss departure with Kava.");
                    return e.Active("先聽半獸人說明處境。", "Hear the half-orcs' account.", "BD_SDD225", 5);
                case "BD_PATIENT_XERRA":
                    int patients = e.Count(2, "BD_PATIENT_XERRA", "BD_PATIENT_YESTIMELL", "BD_PATIENT_ZIDRAND");
                    if (patients == 3) return e.Done("進一步診察 3/3，三人皆已獲協助。", "Further examinations 3/3. All three received help.");
                    return e.Active("進一步診察 " + patients + "/3，繼續協助尚未深入診察的病患。", "Further examinations " + patients + "/3. Follow up with the remaining patients.");
                case "BD_SORALIS_TALK":
                    if (e.Has("BD_SORALIS_TALK", 2)) return e.DoneAt("BD_SORALIS_TALK","已追問魔像，兩具魔像的死亡另查。", "Golem follow-up recorded. Check both deaths separately.");
                    if (e.Has("BD_125_BOUGHT_GOLEM")) return e.Active("已安排交付，向索拉利斯問魔像。", "Delivery arranged. Ask Soralis about the golem.", "BD_SORALIS_TALK", 2);
                    return e.Active("已詢問貨物，向商店確認魔像交易。", "Goods discussed. Confirm the golem purchase at the shop.", "BD_125_BOUGHT_GOLEM");
                case "BDMENHI2_RUNE":
                    int runes = e.Count(1, "BDMENHI2_RUNE", "BDMENHI3_RUNE", "BDMENHI5_RUNE", "BDMENHI6_RUNE");
                    if (runes == 4) return e.Done("這四座石碑已鳴響 4/4，謎題另查。", "These four menhirs rang 4/4. Check the riddle separately.");
                    return e.Active("已鳴響 " + runes + "/4，核對第二、三、五、六座尚缺的符文。", "Ringing stones " + runes + "/4. Check missing runes among stones 2, 3, 5 and 6.");
                case "BD_EXPLOSIVES_PLOT":
                    if (e.Has("BD_POISONED_FOOD") && e.Has("BD_POISONED_WATER") && e.Has("BD_SET_EXPLOSIVES")) return e.Done("食物、水源和地底目標均有結果。", "Food, water and underground outcomes recorded.");
                    if (e.Has("BD_POISONED_FOOD") && e.Has("BD_POISONED_WATER")) return e.Active("兩項補給已有結果，查地底爆破。", "Supply outcomes recorded. Check explosives below.", "BD_SET_EXPLOSIVES");
                    if (e.Has("BD_SET_EXPLOSIVES") && e.Has("BD_POISONED_FOOD")) return e.Active("地底與食物已有結果，查水源。", "Underground and food outcomes recorded. Check water.", "BD_POISONED_WATER");
                    if (e.Has("BD_SET_EXPLOSIVES") && e.Has("BD_POISONED_WATER")) return e.Active("地底與水源已有結果，查食物。", "Underground and water outcomes recorded. Check food.", "BD_POISONED_FOOD");
                    if (e.Has("BD_SET_EXPLOSIVES")) return e.Active("已放置炸藥，另查食物及水源。", "Explosives set. Check food and water.");
                    if (e.Has("BD_POISONED_FOOD")) return e.Active("食物已有結果，查水源和地底。", "Food outcome recorded. Check water and underground.");
                    if (e.Has("BD_POISONED_WATER")) return e.Active("水源已有結果，查食物和地底。", "Water outcome recorded. Check food and underground.");
                    if (e.Has("BD_EXPLOSIVES_PLOT", 6)) return e.Active("已談補給，分查食物、水源和地底。", "Supplies discussed. Check food, water and underground.");
                    if (e.Has("BD_EXPLOSIVES_PLOT", 5)) return e.Active("已當面介紹，追問聖戰軍補給。", "Introductions made. Ask about crusader supplies.", "BD_EXPLOSIVES_PLOT", 6);
                    if (e.Has("BD_EXPLOSIVES_PLOT", 4)) return e.Active("已聽佛西第二次答話，等德・蘭斯介紹。", "Second reply heard. Await the introduction.", "BD_EXPLOSIVES_PLOT", 5);
                    if (e.Has("BD_EXPLOSIVES_PLOT", 3)) return e.Active("接續聽佛西第二次回話。", "Hear the second reply from Phossey.", "BD_EXPLOSIVES_PLOT", 4);
                    if (e.Has("BD_EXPLOSIVES_PLOT", 2)) return e.Active("聽佛西回答德・蘭斯的疑問。", "Hear Phossey answer de Lancie.", "BD_EXPLOSIVES_PLOT", 3);
                    return e.Active("前往會見佛西與德・蘭斯。", "Meet Phossey and de Lancie.");
            }
            return null;
        }
    }
}
