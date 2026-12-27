namespace ThreeRealms
{
    internal sealed partial class QuestProgress
    {
        static QuestFact CoastBranches(RouteEvidence e)
        {
            switch (e.Key)
            {
                case "METBRAGE":
                    if (e.Has("OUBLEKBOUNTY1")) return e.DoneAt("OUBLEKBOUNTY1","賞金已結案，活人與遺體共用紀錄，金額另查。","Bounty closed. Living and dead handovers share this record. Check payment separately.");
                    if (e.Has("BRAGERIDDLE",3)) return e.Active("答錯後敵對，若已死亡可攜遺體向那林回報。","Wrong answer triggered hostility. If dead, bring the body to Nalin.");
                    if (e.Has("BRAGERIDDLE",2)) return e.Active("已在神殿接談，向那林詢問處置。","Temple conversation recorded. Ask Nalin about judgment.");
                    if (e.Has("BRAGERIDDLE",1)) return e.Active("謎底答對，確認布雷吉仍友善且那林在世再送神殿。","Riddle solved. Check Brage's attitude and Nalin's survival before the temple.");
                    return e.Active("曾與布雷吉交談，查謎語答覆與是否敵對。","Brage spoke. Check the riddle response and hostility.");
                case "TALKEDTOFIREBEAD":
                    if (e.Has("FIREBEADDONE")) return e.DoneAt("FIREBEADDONE","已交書，贈書依主角或愛蒙交付而異。","Book handed over. The gift depends on whether Imoen or the protagonist delivered it.");
                    return e.Active("在貝爾苟斯特把 BOOK40 帶給法爾比。","Bring BOOK40 to Firebead in Beregost.","FIREBEADDONE");
                case "OHHULLINPROGRESS":
                    if (e.Has("HELPHULL")) return e.DoneAt("HELPHULL","佩劍已歸還，金額依反應而異。","Sword returned. Payment depends on reaction.");
                    return e.Active("從兵營取回 SW1H12，交給霍爾。","Fetch SW1H12 from the barracks for Hull.","HELPHULL");
                case "HELPPERDUE":
                    if (e.Has("HELPPERDUE",2)) return e.DoneAt("HELPPERDUE","已走結算答覆，查背包確認是否交出原劍。","Settlement recorded. Check inventory for actual sword transfer.");
                    if (e.Has("HELPPERDUE",1)) return e.Active("已接案，尋回 SW1H17 再找帕度。","Job accepted. Return SW1H17 to Perdue.");
                    return e.Active("只有議價紀錄，向帕度核對尋劍委託。","Price recorded. Confirm the sword job with Perdue.");
                case "TALKEDTOCHICKEN":
                    if (e.Has("TRANSFORMEDCHICKEN",2)) return e.DoneAt("TRANSFORMEDCHICKEN","變形事件已收尾，生還與死亡共用此值。","Transformation closed. Survival and death share this value.");
                    if (e.Has("TRANSFORMEDCHICKEN",1)) return e.Active("已施法，查看梅立坎生死後找他或泰藍提爾。","Spell attempted. Check Melicamp's survival and speak to him or Thalantyr.");
                    if (e.Has("HELPTHALANTYR")) return e.Active("已談施法，備妥 MISC50 並讓法師看見活著的梅立坎。","Bring MISC50 and keep living Melicamp in Thalantyr's sight.");
                    if (e.Has("LEFTCHICKEN")) return e.Active("梅立坎已在場，和泰藍提爾談解咒。","Melicamp is present. Discuss the cure with Thalantyr.","HELPTHALANTYR");
                    return e.Active("已和雞交談，帶 MISC49 找泰藍提爾。","Chicken consulted. Bring MISC49 to Thalantyr.","LEFTCHICKEN");
                case "KAGAIN_HEARDOFFER":
                    if (e.Has("KAGAINCARAVAN",4)) return e.DoneAt("KAGAINCARAVAN","商隊事件已收尾，逾期和談妥都可結案，另查報酬及去留。","Caravan closed by timeout or conversation. Check payment and party status.");
                    if (e.Has("KAGAINCARAVAN",3)) return e.Active("已到談話階段，立即找凱根商議去留。","Speak to Kagain now about staying.");
                    if (e.Has("KAGAINCARAVAN",2)) return e.Active("路段計時開始，讓凱根留隊接話。","Road timer started. Keep Kagain along for his talk.","KAGAINCARAVAN",3);
                    if (e.Has("KAGAINCARAVAN",1)) return e.Active("已受催促，七天內帶凱根趕往商隊路段。","Reminder received. Take Kagain to the caravan road within seven days.");
                    if (e.Has("KAGAINPAID")) return e.Active("已談每人報價，帶凱根尋找商隊，實付另查。","Per-person quote recorded. Seek the caravan with Kagain. Payment is separate.");
                    return e.Active("已聽委託，和凱根談酬勞與同行。","Discuss pay and travel with Kagain after hearing his offer.");
                case "HELPMINSC":
                    if (e.Has("DYNAHEIRGONE")) return e.Active("曾請戴娜黑離開，核對明斯克是否同時離場。","Dynaheir was dismissed. Check whether Minsc also left.");
                    if (e.Has("HELPMINSC",2)) return e.Active("救援談話與逾期共用此值，查戴娜黑去向及明斯克敵意。","Rescue dialogue and timeout share this value. Check Dynaheir's location and Minsc's hostility.");
                    return e.Active("初次逾期已寬限六天，趕往豺狼人要塞找戴娜黑。","Six-day extension granted. Find Dynaheir at the gnoll stronghold.");
                case "FINDDYNAHEIR":
                    if (e.Has("DYNAHEIRDEATH")) return e.Active("已談死訊，查艾德溫去留與實收報酬。","Death discussed. Check Edwin's presence and actual payment.");
                    if (e.Has("FINDDYNAHEIR",2)) return e.Active("逾期、會面和結算共用此值，查艾德溫是否在隊。","Timeout, meeting and settlement share this value. Check Edwin's party status.");
                    if (e.Has("FINDDYNAHEIR",1)) return e.Active("艾德溫已催促，六天內追查戴娜黑。","Edwin gave a reminder. Locate Dynaheir within six days.");
                    return e.Active("已記酬勞條件，核對委託與戴娜黑生死後找艾德溫。","Check the commission and Dynaheir's survival before discussing payment with Edwin.");
                case "HELPJEBADOH":
                    if (e.Has("HELPTENYA",2) && e.Has("KILLFISHERMEN")) return e.Conflict("同見交付與自行處置，核對祭器和原日誌。","Both handover and independent resolution recorded. Check the bowl and journal.");
                    if (e.Has("HELPTENYA",2)) return e.DoneAt("HELPTENYA","已向坦雅回報，經驗依漁民生死而異。","Tenya received the report. Experience varies with fisherman deaths.");
                    if (e.Has("KILLFISHERMEN")) return e.DoneAt("KILLFISHERMEN","坦雅決定自行處理並離場。","Tenya left to handle the fishermen herself.");
                    if (e.Has("HELPTENYA",1)) return e.Active("已答應協助坦雅，取回祭器並核對漁民生死。","Recover the bowl for Tenya and check which fishermen survived.");
                    if (e.Has("TENYASTORY")) return e.Active("已聽坦雅說法，決定是否替她取回祭器。","After hearing Tenya, decide whether to retrieve the bowl.");
                    return e.Active("已受漁民委託，到河邊聽坦雅的說法。","Hear Tenya's account by the river after accepting the fishermen's job.");
                case "REFUSEBREVLIK":
                    if (e.Has("HELPBREVLIK",2)) return e.DoneAt("HELPBREVLIK","已結案，交物得酬與召來守衛共用此值。","Job closed. Payment and summoning guards share this value.");
                    if (e.Has("HELPBREVLIK",1)) return e.Active("帶 MISC64 找貝佛力克，先查焰拳傷亡。","Check Flaming Fist casualties before taking MISC64 to Brevlik.");
                    return e.Active("曾拒絕，向貝佛力克確認是否仍可接案。","Offer declined. Check whether Brevlik still offers the job.");
                case "HELPELTAN":
                    if (e.Has("HELPELTAN",2)) return e.DoneAt("HELPELTAN","已向公爵回報，書信和探索都可啟動燭堡行程。","Report delivered. Both letter and exploration can start the Candlekeep trip.");
                    if (e.Has("HELPELTAN",1) && e.Has("SEARCHIRONTHRONE")) return e.Active("已接案並登記探索，向公爵回報。","Assignment and search recorded. Report to the duke.","HELPELTAN",2);
                    if (e.Has("HELPELTAN",1)) return e.Active("調查鐵王座，帶 SCRL3C 或探索所得回報。","Investigate the Iron Throne. Report with SCRL3C or search findings.");
                    if (e.Has("SEARCHIRONTHRONE")) return e.Active("探索已登記，向公爵確認委託。","Search recorded. Confirm the assignment with the duke.");
                    return e.Active("首次入場影片已登記，深入鐵王座搜查。","Entry movie recorded. Search the Iron Throne.");
                case "PRISM_WORK_IS_COMPLETE":
                    if (e.Has("OUBLEKBOUNTY2")) return e.DoneAt("OUBLEKBOUNTY2","懸賞已結案，另查翡翠與實收金額。","Bounty closed. Check emeralds and actual payment separately.");
                    return e.Active("雕像已完成，查雙眼的翡翠和歐布雷克的懸賞答覆。","Sculpture finished. Check its emerald eyes and Oublek's bounty dialogue.");
                case "BRIELBARAMOVE":
                    if (e.Has("HELPBRIELBARA")) return e.DoneAt("HELPBRIELBARA","解咒書已交，孩子的委託結案。","Curse book delivered. The child's commission is closed.");
                    return e.Active("已約旅店會面，向亞戈取 BOOK70 帶回。","Inn meeting arranged. Retrieve BOOK70 from Yago for Brielbara.","HELPBRIELBARA");
                case "GIVENEURICQUEST":
                    if (e.Has("HELPEURIC",2)) return e.DoneAt("HELPEURIC","已向娜汀回報，經驗依反應而異。","Nadine received the report. Experience varies with reaction.");
                    if (e.Has("HELPEURIC",1)) return e.Active("護符已交，確認尤瑞克仍活著再找娜汀。","Amulet delivered. Check Euric is alive before returning to Nadine.");
                    return e.Active("已受託，把 AMUL14 帶給尤瑞克。","Entrusted with the amulet. Bring AMUL14 to Euric.","HELPEURIC");
                case "HELPGHORAK":
                    if (e.Has("HELPAGNASIA")) return e.Active("頭骨已交安娜西亞，回看裘拉克外形與日誌。","Agnasia received the skull. Revisit Ghorak and check his appearance and journal.");
                    return e.Active("替裘拉克找 MISC81 交給安娜西亞。","Find MISC81 for Ghorak and deliver it to Agnasia.","HELPAGNASIA");
                case "HELPPETRINE":
                    if (e.Has("HELPPETRINE",2)) return e.DoneAt("HELPPETRINE","已趁貓活著時交回戒指，拜倫的回報另查。","Ring returned while the cat lived. Bheren's report is separate.");
                    if (e.Has("HELPPETRINE",99) && e.Has("HELPBHEREN")) return e.Done("佩德林與拜倫的死訊答覆都已記錄。","Both Petrine and Bheren received the death report.");
                    if (e.Has("HELPPETRINE",99)) return e.Active("佩德林已聽死訊離開，可找拜倫談貓的下場。","Petrine left after hearing the news. Discuss the cat with Bheren.","HELPBHEREN");
                    return e.Active("拜倫已結算，另向佩德林交代貓的死訊。","Bheren settled his part. Tell Petrine about the cat.","HELPPETRINE",99);
                case "BD_TRANZIG_LET_GO":
                    if (e.Has("REVEALBANDITS")) return e.DoneAt("REVEALBANDITS","強盜營地已揭露，放行與死亡均可觸發，另查是否到訪。","Camp revealed. Release or death can trigger this. Check arrival separately.");
                    if (e.Has("BD_TRANZIG_DEAD")) return e.Active("主腳本已處理死訊，查看地圖是否揭露營地。","Death processed. Check the camp on the map.","REVEALBANDITS");
                    if (e.Has("BD_TRANZIG_LET_GO")) return e.Active("傳茲克已獲放行，等待主腳本更新營地地圖。","Tranzig was released. Await the camp map update.","REVEALBANDITS");
                    return e.Active("書信已登記，核對 SCRL2X 與營地位置。","Letter logged. Check SCRL2X and the camp location.");
                case "GAMAZ_DEFEATED":
                    if (e.Has("GAMAZ_DEFEATED",2)) return e.DoneAt("GAMAZ_DEFEATED","山地遭遇已結算，對話或地區都能結算，兄弟生死另查。","Mountain encounter closed by talk or area script. Check both brothers separately.");
                    if (e.Has("RASSAD_GAMAZ",2)) return e.Active("拉薩德已接手指控，等候他談山地後續。","Rasaad took up the accusation. Await his mountain follow-up.");
                    if (e.Has("RASSAD_GAMAZ",1)) return e.Active("加麥茲撤離，讓拉薩德回應指控。","Gamaz withdrew. Let Rasaad respond.","RASSAD_GAMAZ",2);
                    return e.Active("加麥茲倒地，確認生死後接續對話。","Gamaz fell. Check survival before continuing the conversation.");
                case "DELAINYTALK":
                    if (e.Has("DURL")) return e.DoneAt("DURL","已答應引路，跟隨嚮導走出村落。","Guide agreed. Follow the guide out of the village.");
                    if (e.Has("NOTHELP")) return e.Active("曾拒絕或決裂，查迪藍尼或杜立里是否仍願交談。","Refusal or estrangement recorded. Check whether Delainy or Durlyle will speak.");
                    if (e.Has("GOTTAGETFLOWERS")) return e.Active("已答應採花，帶花交給當初委託的村民。","Flower promise recorded. Bring flowers to the villager who asked.");
                    if (e.Has("WILLHELPESCAPE")) return e.Active("已有協助條件，確認感染和離村會面。","Escape assistance flagged. Check infection and the departure meeting.");
                    if (e.Has("SWEETY")) return e.Active("已友善接案，向委託人確認差事。","Friendly acceptance recorded. Confirm the errand with the giver.");
                    if (e.Has("BIGJERK")) return e.Active("已接案但印象欠佳，再向村民確認差事。","Poor impression despite acceptance. Confirm the errand with the villager.");
                    return e.Active("已互報姓名，向遇見的迪藍尼或杜立里詢問差事。","Introductions recorded. Ask Delainy or Durlyle about the errand.");
                case "AVARICE":
                    int solved=e.Count(2,"AVARICE","FEAR","PRIDE");
                    if (solved==3) return e.Done("3/3 三題已解，可找「愛」核對。","3/3 solved. Speak to Love for the check.");
                    string tally=solved+"/3 ";
                    if (!e.Has("AVARICE",2)) return e.Active(tally+"向貪婪出示亮物。",tally+"Show the bright object to Avarice.");
                    if (!e.Has("FEAR",2))
                    {
                        if (e.Has("AWAKE")) return e.Active(tally+"鑼已敲，回見恐懼。",tally+"Gong struck. Return to Fear.");
                        return e.Active(tally+"帶鑼槌敲鑼，再見恐懼。",tally+"Strike the gong with the mallet and return to Fear.");
                    }
                    if (e.Has("HONOR")) return e.Active(tally+"劍已展出，回見驕傲。",tally+"Sword displayed. Return to Pride.");
                    return e.Active(tally+"讀完四本書並展劍，再見驕傲。",tally+"Read four books and display the sword for Pride.");
                case "DEALWITHBITCH":
                    if (e.Has("FREEDTHEBITCH")) return e.DoneAt("FREEDTHEBITCH","受困者已宣布獲釋，瑞吉羅生死另查。","The prisoner declared her release. Check Riggilo's survival separately.");
                    if (e.Has("SCREWEDRIGGILO")) return e.Active("瑞吉羅已收物，回找受困者確認解咒。","Riggilo took the item. Ask the prisoner about release.","FREEDTHEBITCH");
                    return e.Active("已答應解咒，確認瑞吉羅在世再商談替代。","Check that Riggilo lives before arranging the substitute.");
                case "TALKEDTOLAERTA":
                    if (e.Has("HELPLAERTA",2)) return e.DoneAt("HELPLAERTA","蕾塔已交卷軸。","Laerta handed over the scroll.");
                    if (e.Has("HELPVOLTINE")) return e.DoneAt("HELPVOLTINE","維汀已處理葛維希死後的獎勵。","Voltine handled the reward after Gervisse died.");
                    if (e.Has("HELPLAERTA",1)) return e.Active("可向蕾塔回報，另查葛維希與維汀生死。","Return to Laerta. Check Gervisse and Voltine separately.","HELPLAERTA",2);
                    return e.Active("已聽雙胞胎介紹，調查窗外的葛維希與維汀。","After introductions, investigate Gervisse and Voltine outside.");
                case "SHOALHIT":
                    if (e.Has("SHOALLEAVING")) return e.DoneAt("SHOALLEAVING","杜洛司死後離場答覆已記錄，隊友生死另查。","Farewell after Droth's death recorded. Check companion survival separately.");
                    if (e.Has("SHOALHIT",2)) return e.Active("求饒答覆已記錄，查隊友是否復活及杜洛司狀態。","Plea answered. Check actual revival and Droth's status.");
                    if (e.Has("SHOALHIT",1) && e.Read("SHOALKIS",1)) return e.Active("求饒時符合救援選項條件，可請秀兒救隊友。","Rescue option available during the plea. Ask Shoal to revive the companion.");
                    if (e.Read("SHOALKIS",0)) return e.Active("求饒時可追問攻擊原因。","Ask why Shoal attacked during her plea.");
                    return e.Active("秀兒受擊，聽她求饒並核對隊友狀況。","Shoal was struck. Hear her plea and check your companions.");
                case "MAGREB_PC":
                    if (e.Has("MAGREB_PC",2)) return e.DoneAt("MAGREB_PC","兩線已向馬格里布回報，安葬與地精生還另查。","Both leads reported to Magreb. Check burial and goblin survival separately.");
                    if (e.Has("NEROGDOK_MAGREB",2)) return e.Active("已回報地精處置，另查里爾薩安葬後找馬格里布。","Goblin outcome reported. Check Rilsa's burial and return to Magreb.");
                    if (e.Has("NEROGDOK_MAGREB",1)) return e.Active("已與羅格多克對質，決定如何處置地精再回報。","Rogdok confronted. Decide the goblins' fate and report back.","NEROGDOK_MAGREB",2);
                    return e.Active("已聽馬格里布說明，分頭追查羅格多克與里爾薩。","Follow Magreb's leads on Rogdok and Rilsa.","NEROGDOK_MAGREB");
            }
            return null;
        }
    }
}
