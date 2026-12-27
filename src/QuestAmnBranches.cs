namespace ThreeRealms
{
    internal sealed partial class QuestProgress
    {
        static QuestFact AmnBranches(RouteEvidence e)
        {
            switch (e.Key)
            {
                case "TALKEDTOSVIRFDAD":
                    if (e.Has("RESCUEDSVIRFCHILD", 2)) return e.DoneAt("RESCUEDSVIRFCHILD","父親的回報階段已結束，謝禮與死訊共用此值。查護腕或回報對話。", "The father's report ended. Check the bracers or dialogue to distinguish a reward from a death report.");
                    if (e.Has("RESCUEDSVIRFCHILD", 1)) return e.Active("貝德蘭已交代歸處，回報前確認他的生死和救援時外貌。", "Check Bedlen's fate and your rescue appearance before reporting.");
                    if (e.Has("PLAYERRESCUEDASDROW", 1)) return e.Active("救援時是卓爾外貌，向父親報信前比對目前外貌。", "Compare your current appearance with the drow disguise used during rescue.");
                    return e.Active("已與父親交談，核對水晶旁的貝德蘭及其生死。", "Check Bedlen at the crystal and confirm his fate after speaking with his father.");
                case "PHAEREJOB":
                    if (e.Has("UDDROWPLOT", 100)) return e.DoneAt("UDDROWPLOT","銀龍已指引回地表，交蛋獎賞另查。", "The silver dragon gave surface directions. Check egg rewards separately.");
                    if (e.Has("DEMONWALKS", 1)) return e.Active("惡魔答應帶路，前去會合並確認出口是否暢通。", "Meet the demon for the promised escort and check the exit.");
                    if (e.Has("EGGSDIE", 1)) return e.Active("真蛋已被使用，核對交蛋者與交易內容。", "Check who used the real eggs and on what terms.");
                    if (e.Has("UDDEMONHASDONETHEKILL", 1)) return e.Active("惡魔已殺人，核對主母與菲里各自的死亡紀錄。", "Check the Matron and Phaere separately to identify the demon's victim.");
                    if (e.Has("DROWCITYHOSTILE", 1)) return e.Active("城市敵對，核對龍蛋去向及撤退路線。", "Check the eggs and escape route in the hostile city.");
                    if (e.Has("UDDROWPLOT", 31)) return e.Active("儀式已下令開始，分別查看主母與菲里的蛋。", "Check each recipient's eggs as the ritual begins.");
                    if (e.Has("MATRONHASFAKEEGGS", 1) && e.Has("PHAEREHASFAKEEGGS", 1)) return e.Active("兩方都收下假蛋，確認真蛋位置和儀式安排。", "Both received fakes. Check the real eggs and ritual arrangements.");
                    if (e.Has("MATRONHASFAKEEGGS", 1)) return e.Active("主母收到假蛋，另查菲里持有哪種蛋。", "The Matron has fakes. Check Phaere's eggs separately.");
                    if (e.Has("PHAEREHASFAKEEGGS", 1)) return e.Active("菲里收到假蛋，另查主母持有哪種蛋。", "Phaere has fakes. Check the Matron's eggs separately.");
                    if (e.Has("EGGSREPLACED", 1)) return e.Active("寶庫曾檢出假蛋，核對背包裡的真蛋。", "The vault detected fakes. Check your pack for the real eggs.");
                    return e.Active("菲里要求換蛋，先查寶庫守衛和期限。", "Check vault guards and the deadline before swapping eggs.", "EGGSREPLACED", 1);
                case "LYROSJOB":
                    if (e.Has("LYROSJOB", 3)) return e.DoneAt("LYROSJOB","露賽特說明內情，另查鳥的去向。", "Lusette explained the deception. Check the bird separately.");
                    if (e.Has("LYROSJOB", 2)) return e.DoneAt("LYROSJOB","薩爾的交涉已收尾，核對鳥是否交出或薩爾自行離場。", "Xzar's negotiation ended. Check whether he took the bird or stopped waiting.");
                    if (e.Has("HARPERJOB", 3)) return e.Active("已獲准入內，在豎琴手基地追查蒙塔羅和鳥。", "Entry granted. Search the Harper Hold for Montaron and the bird.");
                    if (e.Has("HARPERJOB", 2)) return e.Active("曾表示放棄，找萊拉克重談入內條件。", "Revisit Rylock about access after declining.", "HARPERJOB", 1);
                    if (e.Has("HARPERJOB", 1)) return e.Active("處理法師屋兩名學徒後回報萊拉克。", "Report to Rylock after dealing with both apprentices.", "HARPERJOB", 3);
                    return e.Active("薩爾委託尋人，向萊拉克詢問基地入口。", "Ask Rylock for access to investigate Montaron's disappearance.", "HARPERJOB", 1);
                case "AERIETRANSFORM":
                    if (e.Has("QUAYLEJOB", 1)) return e.DoneAt("QUAYLEJOB","已獲知蕾莉絲需要幫忙，赴劇院確認委託。", "Raelis needs help. Confirm the request at the theater.");
                    if (e.Has("QUAYLERAELIS", 2)) return e.Active("回訪已有紀錄，聽奎里說明劇團的事。", "Ask Quayle about the troupe after the visit.", "QUAYLEJOB", 1);
                    if (e.Has("QUAYLERAELIS", 1)) return e.Active("艾黎提出回訪，帶她回馬戲團見奎里。", "Take Aerie back to Quayle at the circus.", "QUAYLERAELIS", 2);
                    if (e.Has("AERIEJOINED", 1)) return e.Active("艾黎曾同意加入，查現有隊伍與奎里來訊。", "Aerie agreed to join. Check the roster and Quayle's message.");
                    if (e.Has("AERIEMOVE", 1)) return e.Active("初遇後暫別，回馬戲團找艾黎。", "Return to the circus to find Aerie after parting.");
                    if (e.Has("AERIETRANSFORM", 2)) return e.Active("幻象階段已推進，核對艾黎原形和同行意願。", "Check Aerie's form and travel plans after the illusion stage.");
                    return e.Active("已交出鑰匙劍，繼續與艾黎談變形。", "Discuss Aerie's transformation after handing over the sword.");
                case "LOGANJOB1":
                    if (e.Has("LOGANJOB1", 2) && e.Has("LOGANJOB2", 2)) return e.Done("兩件委託都已向洛根回報，撤離原因另查。", "Both jobs reported to Logan. Check the cause of departure separately.");
                    if (e.Has("LOGANJOB2", 2)) return e.Active("燈神事件已回報，另查聖林調查是否回報。", "Genie report recorded. Check the grove report separately.");
                    if (e.Has("GENIESGONE", 1)) return e.Active("已記錄燈神撤離或死亡，核對洛根的回報對話。", "Departure or death recorded. Check Logan's debrief.", "LOGANJOB2", 2);
                    if (e.Has("ZAHRAAJOB", 2)) return e.Active("首級已交，向查拉確認燈神去向。", "Confirm the genies' departure with Khan Zahraa after delivery.");
                    if (e.Has("ZAHRAAJOB", 1)) return e.Active("查拉索取首級，查問伊塔費爾的處境。", "Investigate Ihtafeer's situation before acting on Zahraa's request.");
                    if (e.Has("ZAHRAAREFUSED", 1)) return e.Active("曾拒絕查拉，可再問遣返條件。", "Revisit Zahraa's terms after refusing.", "ZAHRAAJOB", 1);
                    if (e.Has("LOGANJOB2", 1)) return e.Active("已受託處理燈神，向查拉談撤離。", "Discuss departure with Zahraa for Logan.");
                    if (e.Has("LOGANJOB1", 2)) return e.Active("已回報聖林事件，向洛根詢問燈神差事。", "Ask Logan about the genies after the grove report.", "LOGANJOB2", 1);
                    if (e.Has("GROVEPOISONED", 1)) return e.Active("聖林已採投毒路線，向洛根回報。", "Report the poisoning route to Logan.", "LOGANJOB1", 2);
                    if (e.Has("CERNDGONE", 2)) return e.Active("拘留處已處理瑟恩離開，另查聖林現況。", "Check the grove after Cernd's departure from custody.");
                    if (e.Has("CERNDGONE", 1)) return e.Active("洛根已安排釋放，去拘留處查看瑟恩。", "Check Cernd in custody after Logan ordered release.", "CERNDGONE", 2);
                    return e.Active("洛根准許調查，去找瑟恩了解襲擊。", "Question Cernd about the attacks with Logan's permission.");
                case "ALIBAKKARJOB":
                    if (e.Has("FEUDPLOT", 3) && e.Has("LOGANMANTLE", 2)) return e.Conflict("家族獎賞與羅根交付同時存在，核對斗篷交付對話。", "Both family reward and Logan handover recorded. Verify the handover dialogue.");
                    if (e.Has("LOGANMANTLE", 2)) return e.DoneAt("LOGANMANTLE","已把斗篷交給羅根。", "The mantle was delivered to Logan.");
                    if (e.Has("FEUDPLOT", 3)) return e.DoneAt("FEUDPLOT","已進入家族獎賞對話，核對實際接洽的家族。", "Family reward dialogue reached. Check which family handled it.");
                    if (e.Has("LOGANMANTLE", 1)) return e.Active("羅根提出交付方案，決定斗篷歸屬。", "Consider Logan's offer before choosing a recipient.");
                    if (e.Has("OPENEDAR2000TOMB", 1)) return e.Active("陵墓已開，在外面找羅根談第三個方案。", "Meet Logan outside the tomb about another option.", "LOGANMANTLE", 1);
                    if (e.Has("ALIBAKKARJOB", 1) && e.Has("LURRAXOLJOB", 1)) return e.Active("兩家委託均有紀錄，先確認斗篷交付對象。", "Both requests recorded. Confirm the intended mantle recipient.");
                    if (e.Has("LURRAXOLJOB", 1)) return e.Active("魯拉佐爾索取斗篷，前往陵墓。", "Seek the mantle in the tomb for Lurraxol.", "OPENEDAR2000TOMB", 1);
                    return e.Active("阿里巴卡索取斗篷，前往陵墓。", "Seek the mantle in the tomb for Alibakkar.", "OPENEDAR2000TOMB", 1);
                case "ORDERFIGHTBODHI":
                    if (e.Has("ATTACKEDORDER", 2) && e.Has("ATTACKEDSHADOW", 2)) return e.Active("兩路援軍都進入撤離或死亡處理，查墓園現場。", "Both contingents reached withdrawal or death handling. Check the graveyard.");
                    if (e.Has("ATTACKEDSHADOW", 2)) return e.Active("影賊退場與阿卡尼斯死亡可共用此值，核對墓室。", "Check the tomb for a withdrawal or Arkanis's death.");
                    if (e.Has("ATTACKEDORDER", 2)) return e.Active("騎士撤退與艾瑞克死亡可共用此值，核對墓園。", "Check the graveyard for withdrawal or Eric's death.");
                    if (e.Has("ATTACKEDORDER", 1) && e.Has("ATTACKEDSHADOW", 1)) return e.Active("兩路援軍皆遭攻擊，核對雙方去留。", "Both contingents were attacked. Check who remains.");
                    if (e.Has("ATTACKEDORDER", 1)) return e.Active("騎士團受攻擊，查看撤退情形。", "Check Order withdrawal after the attack.", "ATTACKEDORDER", 2);
                    if (e.Has("ATTACKEDSHADOW", 1)) return e.Active("影賊受攻擊，核對阿卡尼斯生死。", "Check Arkanis after the Shadow Thieves were attacked.");
                    if (e.Has("ORDERFIGHTBODHI", 2) && e.Has("SHADOWFIGHTBODHI", 2)) return e.Done("兩方均拒絕出援。", "Both factions declined aid.");
                    if (e.Has("ORDERFIGHTBODHI", 1) && e.Has("SHADOWFIGHTBODHI", 1)) return e.Done("兩方承諾出援，實際到場另查。", "Both promised aid. Check actual attendance separately.");
                    if (e.Has("ORDERFIGHTBODHI", 1) && e.Has("SHADOWFIGHTBODHI", 2)) return e.Done("騎士團同意，影賊拒絕。", "The Order agreed and the Shadow Thieves declined.");
                    if (e.Has("ORDERFIGHTBODHI", 2) && e.Has("SHADOWFIGHTBODHI", 1)) return e.Done("騎士團拒絕，影賊同意。", "The Order declined and the Shadow Thieves agreed.");
                    if (e.Has("ORDERFIGHTBODHI", 1)) return e.Active("騎士團答應，另向影賊詢問援助。", "The Order agreed. Ask the Shadow Thieves separately.");
                    if (e.Has("ORDERFIGHTBODHI", 2)) return e.Active("騎士團拒絕，另詢影賊。", "The Order declined. Ask the Shadow Thieves.");
                    if (e.Has("SHADOWFIGHTBODHI", 1)) return e.Active("影賊答應，另詢騎士團。", "The Shadow Thieves agreed. Ask the Order.");
                    return e.Active("影賊拒絕，另向騎士團求援。", "The Shadow Thieves declined. Ask the Order.");
                case "MAZZYFREED":
                    if (e.Has("MAZZYALTAR", 3)) return e.DoneAt("MAZZYALTAR","悼念階段已結束，可能由區域略過，悼詞另查。", "The memorial stage closed. Check for a speech or an area skip.");
                    if (e.Has("MAZZYALTAR", 2)) return e.Active("已說完悼詞，等後續對話或區域收尾。", "Eulogy spoken. Await dialogue or area closure.");
                    if (e.Has("MAZZYALTAR", 1)) return e.Active("帶瑪茲去暗影神殿祭壇悼念。", "Take Mazzy to the altar in the ruined temple.", "MAZZYALTAR", 2);
                    if (e.Has("MAZZYTOLD", 1)) return e.Active("同伴遭遇已有線索，與瑪茲談祭壇悼念。", "Discuss the memorial with Mazzy after learning of her companions.", "MAZZYALTAR", 1);
                    return e.Active("獲釋時有插話，確認瑪茲能否談同伴遭遇。", "An interjection was recorded. Ask Mazzy about her companions.", "MAZZYTOLD", 1);
                case "ANOMENSAERK":
                    if (e.Has("ANOMENSAERK", 3)) return e.DoneAt("ANOMENSAERK","尋仇階段結束，核對逾時或對峙雙方生死。", "The pursuit ended. Check for timeout or deaths on either side.");
                    if (e.Has("ANOMENSAERK", 2) && e.Has("ANOMENFINALFIGHT", 1)) return e.Active("對峙與決意交戰均有紀錄，核對雙方生死。", "Confrontation and intent to fight recorded. Check both lives.");
                    if (e.Has("ANOMENSAERK", 2)) return e.Active("已進入塞爾克對峙，核對衝突結果。", "Check the outcome of the Saerk confrontation.", "ANOMENSAERK", 3);
                    if (e.Has("ANOMENSAERK", 1)) return e.Active("阿諾門已離隊，限時趕往塞爾克宅邸。", "Reach Saerk's home before the deadline after Anomen leaves.");
                    return e.Active("家族交戰意圖已記錄，查寇爾或塞爾克現場。", "Check Cor or Saerk for the family fight decision.");
                case "NALIAKEEPCONTROL":
                    if (e.Has("KEEPPLOT", 1)) return e.DoneAt("KEEPPLOT","管家已交代領務與葬禮，另查出席。", "The steward explained duties and the funeral. Check attendance separately.");
                    if (e.Has("NALIAKEEPCONTROL", 1)) return e.Active("接管已有紀錄，找管家談初任領務。", "Meet the steward for initial duties after takeover.", "KEEPPLOT", 1);
                    return e.Active("領務階段也見於圍城，核對接管過場與管家。", "This stage also occurs during a siege. Check takeover and the steward.");
                case "SHADOWLORDDEAD":
                    if (e.Has("RANGERPROTECTOR", 6)) return e.FailedAt("RANGERPROTECTOR","守護職責已失敗，核對小屋持有狀態。", "Protection duties failed. Check cabin ownership.");
                    if (e.Has("RANGERPROTECTOR", 4)) return e.DoneAt("RANGERPROTECTOR","已向麥琳回報女巫事件。", "The witch incident was reported to Mairyn.");
                    if (e.Has("RANGERPROTECTOR", 3)) return e.Active("村莊遇襲已回報，追查女巫後向麥琳交代。", "Investigate the witch after the attack report and return to Mairyn.", "RANGERPROTECTOR", 4);
                    if (e.Has("RANGERPROTECTOR", 2)) return e.Active("已回報伊根事件，留意村莊後續遇襲。", "Watch for the village attack after the Igen report.", "RANGERPROTECTOR", 3);
                    if (e.Has("IGENPLOT", 2)) return e.Active("領主離去或死亡都可推進，向麥琳回報。", "Departure or death can advance this stage. Report to Mairyn.", "RANGERPROTECTOR", 2);
                    if (e.Has("IGENPLOT", 1)) return e.Active("麥琳的求助已安排，去見伊根領主。", "Meet Lord Igen about Mairyn's request.");
                    if (e.Has("RANGERPROTECTOR", 1)) return e.Active("已接下守護職責，到丘陵等麥琳求助。", "Await Mairyn's appeal in the hills after accepting duties.", "IGENPLOT", 1);
                    return e.Active("暗影之王已倒下，找洛伊德回報並確認小屋資格。", "Report the Shade Lord's defeat to Lloyd and check cabin eligibility.");
                case "PLAYHOUSE":
                    if (e.Has("PLAYINVESTMENT"))
                    {
                        string budget=e.Has("PLAYINVESTMENT", 1) ? "2,000" :
                            e.Has("PLAYINVESTMENT", 2) ? "3,000" :
                            e.Has("PLAYINVESTMENT", 3) ? "4,000" :
                            e.Has("PLAYINVESTMENT", 4) ? "5,000" : "10,000";
                        if (e.Has("PLAYLEAD", 1))
                            return e.Done("依西雅擔綱方案，出資 "+budget+" 金幣，演出結果另查。",
                                "First lead option with "+budget+" gold pledged. Check the performance separately.");
                        if (e.Has("PLAYLEAD", 2))
                            return e.Done("珍娜擔綱方案，出資 "+budget+" 金幣，演出結果另查。",
                                "Second lead option with "+budget+" gold pledged. Check the performance separately.");
                        return e.Active("出資方案為 "+budget+" 金幣，找劇團確認選角。",
                            "Confirm casting with the troupe for the "+budget+" gold plan.");
                    }
                    if (e.Has("PLAYLEAD", 1)) return e.Active("已選依西雅，與劇團商定投資。", "Discuss funding after casting the first lead.");
                    if (e.Has("PLAYLEAD", 2)) return e.Active("已選珍娜，與劇團商定投資。", "Discuss funding after casting the second lead.");
                    return e.Active("已接手劇院，找希果德商量選角與投資。", "Discuss casting and funding with Higgold after taking the theater.");
                case "TANNEREXPOSED":
                    if (e.Has("TANNERMOVE", 1)) return e.Active("皮匠已進入逃走分支，搜索地下室並向檢查官舉證。", "Search the basement for evidence after the escape branch and report to the inspector.");
                    return e.Active("揭發已有紀錄，查看地下室的逃走線索。", "Exposure recorded. Look for escape clues in the basement.", "TANNERMOVE", 1);
                case "ARKANISFIGHTBODHI":
                    if (e.Has("BODHIDEAD", 1)) return e.DoneAt("BODHIDEAD","芭荻棺木已結算，核對愛蒙在隊時的後續談話。", "Bodhi's coffin resolved. Check Imoen's follow-up if present.");
                    return e.Active("入口已安排戰鬥，查看下層伏擊與芭荻棺木。", "Check the lower ambush and Bodhi's coffin after the entrance battle.", "BODHIDEAD", 1);
                case "JOYEMOVE":
                    if (e.Has("ASYLUMDACEGONE", 1)) return e.DoneAt("ASYLUMDACEGONE","戴斯已完成安息告別，通往下層的路另查。", "Dace said farewell. Check access to the next floor separately.");
                    if (e.Has("JOYEMOVE", 3)) return e.Active("棺木已處理，找再現的戴斯告別。", "Find Dace for the farewell after handling the coffin.", "ASYLUMDACEGONE", 1);
                    if (e.Has("JOYEMOVE", 2)) return e.Active("再次談話已進入自焚分支，查看戴斯及棺木現況。", "Check Dace and the coffin after the self-immolation dialogue.");
                    return e.Active("戴斯請求協助，去處理他的棺木。", "Tend to Dace's coffin after his plea.", "JOYEMOVE", 3);
                case "PLAYER1FEAR":
                    if (e.Has("HELLFEARTEAR", 1) && e.Has("PLAYER1FEAR", 2)) return e.Done("斗篷路線已記錄並生成淚滴，查背包和門。", "Cloak path recorded and tear generated. Check pack and door.");
                    if (e.Has("HELLFEARTEAR", 1) && e.Has("PLAYER1FEAR", 1)) return e.Done("勇氣路線已記錄並生成淚滴，查背包和門。", "Courage path recorded and tear generated. Check pack and door.");
                    if (e.Has("HELLFEARTEAR", 1)) return e.DoneAt("HELLFEARTEAR","恐懼之淚已生成，核對背包及交門狀態。", "Fear tear generated. Check inventory and door delivery.");
                    if (e.Has("PLAYER1FEAR", 2)) return e.Active("已選斗篷，查看背包並追查恐懼之淚。", "Check the cloak in your pack and locate the fear tear.", "HELLFEARTEAR", 1);
                    return e.Active("勇氣分支已有紀錄，查看淚滴生成位置。", "Courage path recorded. Check the tear's spawn point.", "HELLFEARTEAR", 1);
                case "RAELISOPENPORTAL":
                    if (e.Has("THRALLORB", 2)) return e.DoneAt("THRALLORB","已用火盆摧毀控制球，另查典獄長與放人結果。", "Orb destroyed in the brazier. Check the Warden and release separately.");
                    if (e.Has("THRALLORB", 1)) return e.Active("火盆已查看，帶控制球回來操作。", "Return with the Mastery Orb to use the brazier.", "THRALLORB", 2);
                    if (e.Has("TAGGET", 1)) return e.Active("塔格特求助，找控制球與火盆。", "Seek the Mastery Orb and brazier for Tagget.", "THRALLORB", 1);
                    return e.Active("劇團開始開門，確認被擄情況後找塔格特。", "Check the abduction after portal opening and seek Tagget.");
                case "SARLESSPAWN":
                    if (e.Has("TALKEDTOSCDUR", 2)) return e.Active("高傑準備離去，核對背包是否有正確的銀。", "The contact is preparing to leave. Verify the correct silver in your pack.");
                    if (e.Has("TALKEDTOSCDUR", 1)) return e.Active("已和昂格初談，追問高傑關於銀的去向。", "Question the next contact about the silver after meeting Unger.", "TALKEDTOSCDUR", 2);
                    if (e.Has("SARLESSPAWN", 2)) return e.Active("已安排雕刻家登場，向沙雷斯詢問材料。", "Ask the sculptor about materials after his appearance.");
                    return e.Active("管家已指路，前往宅邸確認沙雷斯現身。", "Follow the butler's directions and check for Sarles.", "SARLESSPAWN", 2);
                case "NALIATORGALDIES":
                    if (e.Has("DELCIALEAVE", 2)) return e.DoneAt("DELCIALEAVE","離場評論階段結束，娜里亞可能發言或由腳本略過。", "Departure response stage closed by Nalia's comment or a script skip.");
                    if (e.Has("DELCEAMOVE", 1)) return e.Active("已安排迪爾西婭與士兵轉場，查看娜里亞反應。", "Check Nalia's response to the scheduled departure with soldiers.");
                    if (e.Has("DELCIALEAVE", 1)) return e.Active("迪爾西婭開始告別，查看士兵去向與娜里亞反應。", "Check the soldiers and Nalia's reaction as Delcia says goodbye.");
                    return e.Active("主腳本可依兩人死亡推進，先核對娜里亞與托蓋爾的狀態。", "Check Nalia and TorGal. The main script can advance on both deaths.");
                case "TALKEDTOSAREVOK":
                    if (e.Has("SAREVOKOATH", 1)) return e.DoneAt("SAREVOKOATH","招募交涉中要求效忠，另查實際隊伍。", "An oath was requested during recruitment. Check the roster.");
                    if (e.Has("SAREVOKALIVE", 4)) return e.DoneAt("SAREVOKALIVE","沙洛佛克已說明位面試煉，招募另查。", "Sarevok explained the trials. Check recruitment separately.");
                    if (e.Has("SAREVOKALIVE", 1)) return e.Active("復活過場已啟動，供魂者需核對過場。向沙洛佛克問試煉。", "Check the scene for the soul donor and ask Sarevok about the trials.", "SAREVOKALIVE", 4);
                    if (e.Has("IMOENGIVESOUL", 1)) return e.Active("愛蒙提出替代方案，確認是否啟動復活。", "Consider Imoen's alternative and check the revival scene.");
                    if (e.Has("SAREVOKTOLDPROPOSAL", 1)) return e.Active("已聽完提案，決定是否提供靈魂。", "Decide whether to offer a soul after hearing the proposal.");
                    return e.Active("已與沙洛佛克初談，聽完復活條件。", "Hear Sarevok's revival terms after the first exchange.", "SAREVOKTOLDPROPOSAL", 1);
                case "TALKEDTOFATESP":
                    if (e.Has("IMOENSUMMONED", 2)) return e.DoneAt("IMOENSUMMONED","愛蒙的召喚階段已結束，重逢與開場在隊共用此值。現況查隊伍名單。", "Imoen's stage closed by reunion dialogue or starting in the party. Check the roster.");
                    if (e.Has("IMOENSPAWNPLANE", 1)) return e.Active("位面已安排愛蒙登場，前去交談。", "Find Imoen in the pocket plane and speak with her.");
                    if (e.Has("IMOENSUMMONED", 1)) return e.Active("已請求召喚愛蒙，查看位面是否建立角色。", "Check Imoen's appearance in the plane after the request.", "IMOENSPAWNPLANE", 1);
                    return e.Active("已回答命運之靈，確認愛蒙生死及是否要召喚她。", "Check Imoen's fate before asking the Fate Spirit to summon her.");
                case "OHH_HEXXATSUMMONED":
                    if (e.Has("OHH_HEXXATSUMMONED", 2)) return e.DoneAt("OHH_HEXXATSUMMONED","赫克塞特的重逢或開場在隊共用此值，核對現有隊伍。", "Hexxat's reunion response and initial presence share this value. Check the roster.");
                    if (e.Has("OHH_HEXXATSPAWNPLANE", 1)) return e.Active("位面已處理赫克塞特登場和物品，找她談話。", "Find Hexxat after the plane handled her appearance and items.");
                    return e.Active("召喚請求已有紀錄，查看赫克塞特登場。", "Check for Hexxat in the plane after the summoning request.", "OHH_HEXXATSPAWNPLANE", 1);
                case "KNOWMARLOWE":
                    if (e.Has("TALKEDTOMARLOWE", 2) && e.Has("TALKEDTOAMBAR01", 1) && e.Has("KNOWMARLOWE", 1)) return e.Done("居民、馬洛與酒保的線索都有紀錄，救援委託另查。", "Resident, Marlowe and bartender leads recorded. Check the rescue job separately.");
                    if (e.Has("TALKEDTOMARLOWE", 2) && e.Has("TALKEDTOAMBAR01", 1)) return e.Active("已問巫妖並與酒保交談，另查居民傳聞。", "Lich inquiry and tavern exchange recorded. Check local rumors.");
                    if (e.Has("TALKEDTOMARLOWE", 2)) return e.Active("已追問馮格瑟身分，向酒保確認傭兵消息。", "Check the bartender's soldier lead after asking about Vongoethe.");
                    if (e.Has("TALKEDTOMARLOWE", 1)) return e.Active("街頭已初談，追問馬洛巫妖身分。", "Ask Marlowe about the lich after the street greeting.", "TALKEDTOMARLOWE", 2);
                    if (e.Has("KNOWMARLOWE", 1)) return e.Active("已聽居民談馬洛，到街上找他。", "Seek Marlowe in the street after hearing local rumors.", "TALKEDTOMARLOWE", 1);
                    return e.Active("酒保初談已有紀錄，另向居民打聽馬洛。", "Ask residents about Marlowe after the tavern exchange.", "KNOWMARLOWE", 1);
                case "TALKEDTOLICH":
                    if (e.Has("MALLAGONE", 1) && e.Has("PCKILLEDMALLA", 1)) return e.Done("洞穴已處理離場，另有馬洛指責。核對瑪拉死因。", "Cave departure and Marlowe's accusation recorded. Check Malla's death.");
                    if (e.Has("MALLAGONE", 1)) return e.DoneAt("MALLAGONE","洞穴已處理離場，還魂結果另查。", "Cave departure processed. Check restoration separately.");
                    if (e.Has("MALLAGONE", 1)) return e.Active("離場已有標記，核對洞穴現場與靈魂去向。", "Check the cave and soul after the departure marker.", "MALLAGONE", 1);
                    if (e.Has("PCKILLEDMALLA", 1)) return e.Active("馬洛因瑪拉死亡指責主角，核對死因及巫妖反應。", "Verify the cause of death and lich reaction after Marlowe's accusation.");
                    return e.Active("已與馮格瑟交涉，另查交易或交戰結果。", "Check the bargain or battle after contacting Vongoethe.");
                case "SAEMONLEAVE":
                    if (e.Has("SAEMONLEAVE", 2) && e.Has("SAEMONPLOT", 1)) return e.Done("洞穴離場和傭兵衝突均有紀錄，發難者另查。", "Cave departure and mercenary conflict recorded. Check the instigator separately.");
                    if (e.Has("SAEMONLEAVE", 2)) return e.DoneAt("SAEMONLEAVE","哈瓦里安的離場已處理，另查城區傭兵反應。", "Saemon's departure was processed. Check city mercenaries separately.");
                    if (e.Has("SAEMONPLOT", 1) && e.Has("SAEMONLEAVE", 1)) return e.Active("傭兵衝突及離場安排均有紀錄，回洞穴確認去留。", "Check the cave after conflict and departure arrangements.", "SAEMONLEAVE", 2);
                    if (e.Has("SAEMONPLOT", 1)) return e.Active("衝突已有紀錄，問卡拉斯並核對離場情形。", "Ask the smuggler about the conflict and check departure separately.");
                    return e.Active("城區已准許離開，回走私洞穴查看哈瓦里安。", "Check Saemon in the cave after town clearance.", "SAEMONLEAVE", 2);
            }
            return null;
        }
    }
}
