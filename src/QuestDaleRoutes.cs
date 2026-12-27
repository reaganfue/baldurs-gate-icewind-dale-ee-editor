namespace ThreeRealms
{
    internal sealed partial class QuestProgress
    {
        static QuestFact DaleBranches(RouteEvidence e)
        {
            switch(e.Key)
            {
                case "KNOW_ORRICK":
                    if(e.Has("ORRICK_HELP")) return e.DoneAt("ORRICK_HELP","已向歐瑞克問起山口騷動。","Orrick has been asked about the pass.");
                    return e.Active("已聽過歐瑞克的名字，去鎮西小塔向他詢問山口的事。","Orrick is known. Ask him about the pass in the west tower.","ORRICK_HELP");
                case "KNOW_EDION":
                    if(e.Has("KNOW_EDION_WIZARD")) return e.DoneAt("KNOW_EDION_WIZARD","已聽伊迪恩說明過去，可再問魔法物品交易。","Edion's past revealed. Ask about trading magic items.");
                    return e.Active("已認識伊迪恩，可追問病況。無法確認斯卡達是否評論過他。","Edion met. Ask about his illness. The shaman's comment is unconfirmed.","KNOW_EDION_WIZARD");
                default: return null;
            }
        }

        static QuestFact DaleRoute(RouteEvidence e)
        {
            int count;
            switch(e.Key)
            {
                case "JOIN_POSSE":
                    if(e.Has("CARAVAN_QUEST",4)) return e.DoneAt("CARAVAN_QUEST","商隊已回報，查日誌確認是否提到洞內補給。","Caravan reported. Check the journal for cave supplies.");
                    if(e.Has("CARAVAN_QUEST",3)) return e.Active("已查到洞內補給，回報赫洛瑟加。","Cave supplies located. Report to Hrothgar.","CARAVAN_QUEST",4);
                    if(e.Has("CARAVAN_QUEST",2)) return e.Active("已找到殘骸，可先查獸人洞穴或直接回報。","Wreck found. Investigate the orc cave or report now.");
                    if(e.Has("CARAVAN_QUEST",1)) return e.Active("沿東避風港外的道路找商隊。","Search the road outside Easthaven.","CARAVAN_QUEST",2);
                    if(e.Has(e.Key,2)) return e.Active("已拒絕遠征，可回找赫洛瑟加改口。","Expedition declined. Speak to Hrothgar to reconsider.",e.Key,3);
                    return e.Active("已接受遠征，向赫洛瑟加問起商隊。","Expedition accepted. Ask Hrothgar about the caravan.","CARAVAN_QUEST");
                case "KNOW_EVERARD":
                    if(e.Has("JERED_STONE",3)) return e.DoneAt("JERED_STONE","已談過傑羅德的抉擇，回去準備遠征。","Jerrod's decision discussed. Prepare for the expedition.");
                    return e.Active("在神殿聽艾弗若說明傑羅德的犧牲。","Ask Everard at the temple about Jerrod's sacrifice.","JERED_STONE",e.Has("JERED_STONE",2)?3:2);
                case "ALDWIN_STORY":
                    if(e.Has("ALDWIN_EXPLANATION")) return e.DoneAt("ALDWIN_EXPLANATION","住宿後續已談，查日誌分辨保密或公開。","Lodging discussed. Check the journal for the agreement.");
                    if(e.Has("ALDWIN_EIDAN")) return e.Active(e.Has("ALDWIN_EIDAN",1)?"已答應保密，向艾達溫詢問免費房間。":"已要求公開，向艾達溫問鎮民的決定。",
                        e.Has("ALDWIN_EIDAN",1)?"Secrecy agreed. Ask Aldwin for a free room.":"Disclosure requested. Ask Aldwin what the town decided.","ALDWIN_EXPLANATION");
                    return e.Active("在旅店樓上找遺戒，再問艾達溫。","Find Eidan's ring upstairs and question Aldwin.");
                case "VALE_QUEST":
                    if(e.Has(e.Key,2)) return e.DoneAt(e.Key,"山谷異變已回報，詢問心之石。麗珊的物品另查。","Vale reported. Ask about the Heartstone. Check Lysan's belongings separately.");
                    if(e.Has("KRESS_QUEST",4) || e.Has("LYSAN_STUFF")) return e.Active("核對麗珊與墓主的結果，回報阿倫多。","Verify Lysan and the tomb, then report to Arundel.");
                    if(e.Has("KRESS_QUEST",3)) return e.Active("到雪猿洞穴找麗珊，處理威脅後回墓室。","Find Lysan in the yeti cave and return to the tomb.");
                    return e.Active("到主墓室和墓主談追查歐呂爾祭司。","Discuss the priestess of Auril with the lord of the tomb.");
                case "TEMPLE_QUEST":
                    if(e.Has("DEYE_QUEST")) return e.DoneAt("DEYE_QUEST","已獲龍之眼的指引，前往追查心之石。","Directed to Dragon's Eye. Pursue the Heartstone there.");
                    if(e.Has(e.Key,2)) return e.Active("已回報神殿發現，追問嫌疑人去向。","Temple reported. Ask where the culprit went.","DEYE_QUEST");
                    if(e.Has("HEARTSTONE_STOLEN")) return e.Active("心之石已被取走，回報阿倫多。","Heartstone missing. Report to Arundel.",e.Key,2);
                    return e.Active("前往神殿深處找寶石線索。","Search deep inside the temple for the gem.","HEARTSTONE_STOLEN");
                case "EGENIA_TALKED":
                    if(e.Has("EGANIA_MOVE",2)) return e.DoneAt("EGANIA_MOVE","教母的移動已記錄，沿路核對俘虜的去向。","Egenia's movement recorded. Check the other captives along the way.");
                    return e.Active("從祭儀洞室往上層找教母，確認她的去向。","Check the ritual chamber and upper caves for Egenia.");
                case "CDTALKEDALBION":
                    if(e.Has("SEVERED_HAND_REVEAL")) return e.DoneAt("SEVERED_HAND_REVEAL","已取得斷手之塔線索，帶心之石去找拉瑞。","Severed Hand revealed. Bring the Heartstone to Larrel.");
                    if(e.Has("ARUNDEL_BELHIFET")) return e.Active("已遇冒牌德魯伊，找真正的阿倫多。","Impostor encountered. Find the real Arundel.","SEVERED_HAND_REVEAL");
                    if(e.Has("YXUNOMEI_SLAIN")) return e.Active("伊蘇諾麥已敗，確認帶著心之石再回庫達哈。","Yxunomei defeated. Check for the Heartstone before returning to Kuldahar.");
                    return e.Active(e.Has("YUANTI_INFERNO")?"教派已曝光，往洞窟深處找伊蘇諾麥。":"查問阿布恩，搜索教派房間。",
                        e.Has("YUANTI_INFERNO")?"Cult exposed. Look for Yxunomei deeper below.":"Question Albion and search the cult rooms.");
                case "ASTRO1":
                    if(e.Has("OPENDORNSDEEP")) return e.DoneAt("OPENDORNSDEEP","已辨認異象中的地窟，可向拉瑞問路。","Dorn's Deep identified. Ask Larrel for directions.");
                    if(e.Has("HEARSTONEGIVEN")) return e.Active("已交心之石，聽拉瑞解釋異象。","Heartstone given. Ask Larrel about the vision.","OPENDORNSDEEP");
                    count=e.Count(2,"ASTRO1","ASTRO2","ASTRO3","ASTRO4");
                    if(count==4) return e.Active("4/4 已安裝。帶心之石找拉瑞。","4/4 installed. Bring the Heartstone to Larrel.","HEARSTONEGIVEN");
                    return e.Active(count+"/4 已安裝。將剩餘零件帶回星盤房，等候安裝。",count+"/4 installed. Bring the remaining parts to the astrolabe and wait.");
                case "KAYLESSAQUEST":
                    if(e.Has("K_DONE")) return e.DoneAt("K_DONE","已向凱勒莎回報，最後一戰與零件另查。","Kaylessa has the report. Check the final fight and part separately.");
                    return e.Active("讓上層士兵安息後回報凱勒莎。","Lay the soldiers upstairs to rest and report to Kaylessa.","K_DONE");
                case "BANDOTH_QUEST":
                    if(e.Has("FORGE_ON")) return e.Active("熔爐有紀錄，向諾里那查巫妖和所需物品。","Forge recorded. Ask Norlinor about the lich and required items.");
                    if(e.Has("DORN_DOOR")) return e.Active("已談過門，核對答覆並找隱藏通道。","Door discussed. Verify the answer and search for the passage.");
                    if(e.Has(e.Key,2)) return e.Active("已帶回抽取液，問班多斯通道的事。","Extract returned. Ask Bandoth about the passage.","DORN_DOOR");
                    return e.Active("到南方雙頭巨人的巢穴找學徒。","Search the ettin lair to the south for the apprentice.",e.Key,2);
                case "GET_KEY":
                    if(e.Has("SLAVES_FREE_1") || e.Has(e.Key,4)) return e.Done("撤離或交鑰匙已有紀錄，到出口確認誰平安離開。","Escape or handover recorded. Check the exit for survivors.");
                    if(e.Has("GOT_KEYDUG")) return e.Active("已和首領交涉，確認鑰匙後找迦瑞思。","Chief approached. Verify the key and return to Gareth.");
                    if(e.Has(e.Key,3)) return e.Active("已答應協助，到霜蜥蜴據點找出口鑰匙。","Assistance promised. Seek the exit key in the frost salamander camp.");
                    return e.Active("回藏身處和迦瑞思確認是否協助。","Discuss helping Gareth at the hideout.");
                case "VOICE_QUEST":
                    if(e.Has(e.Key,100)) return e.DoneAt(e.Key,"神像已毀，不能據此確認安葬。","Idol destroyed. Burial unconfirmed.");
                    if(e.Has(e.Key,3)) return e.DoneAt(e.Key,"已將遺骨交給卡麗安娜，核對安葬日誌。","Remains given to Calliana. Check the burial journal.");
                    if(e.Has(e.Key,2) || e.Has("VOICE_NO_SPAWN")) return e.Active("檢查盔甲原處和背包，帶遺骨回庫達哈。","Check the armor site and inventory. Take the remains to Kuldahar.");
                    if(!e.Has(e.Key,1)) return e.Active("到侏儒避難所向尼姆查問文物。","Question Nym about the relics at the gnome refuge.",e.Key);
                    if(!e.Has("HARKEN_QUEST")) return e.Active("已有尼姆供詞，到神殿質問哈肯。","Nym questioned. Confront Harken in the temple.","HARKEN_QUEST");
                    return e.Active("雙方說法齊備，向督鐸之聲說明爭端。","Both accounts recorded. Tell the Voice the truth.",e.Key,2);
                case "LLEW_SHIELD":
                    if(e.Has("NYM_SHIELD",2)) return e.DoneAt("NYM_SHIELD","附魔盾已領回，核對背包。","Enchanted shield collected. Check inventory.");
                    if(e.Has("NYM_SHIELD",1)) return e.ShieldOrder("NYM_SHIELD","已委託尼姆附魔，工期三天。","Enchantment commissioned from Nym for three days.");
                    if(e.Has(e.Key,2)) return e.Active("原盾已領，可選擇帶給尼姆附魔。","Shield collected. Optionally bring it to Nym.");
                    return e.ShieldOrder(e.Key,"已委託下流盧製盾，工期三天。","Shield commissioned from Dirty Llew for three days.");
                case "KRILAG_BADGE":
                    count=e.Count(1,"KRILAG_BADGE","JORIL_BADGE","MARKETH_BADGE","MAIDEN_BADGE","MALAVON_BADGE","PERDIEM_BADGE");
                    return e.Active(count+"/6 處有徽章紀錄。逐一核對背包與封印位置，交涉紀錄不計入。",count+"/6 badge locations recorded. Check inventory and seal slots. Negotiations do not count.");
                case "POQUELIN_HOSTILE":
                    if(e.Has("END_PORTAL",2)) return e.Active("已到最終對決，勝負須看結局過場。","Final confrontation recorded. Verify victory in the ending.");
                    if(e.Has("END_PORTAL",1) || e.Has("FREED_EVERARD",3)) return e.Active("在塔頂等艾弗若的過場，準備迎戰。","Wait for Everard's scene at the top. Prepare for battle.","END_PORTAL",2);
                    if(e.Has("KILL_FAKE_POMAB") || e.Has("FREED_EVERARD")) return e.Active("查看塔內通路，辨認波馬的幻影後往上走。","Check tower access and Pomab's illusions on the way up.");
                    return e.Active("確認波奎林的去向，回東避風港找倖存者。","Trace Poquelin and check Easthaven for survivors.");
                case "KNOW_ASSASSIN":
                    if(e.Has(e.Key,3)) return e.Active("已聽博德瑪解釋，去瑟羅家查波維士的契約。","Baldemar heard. Check Purvis's contract at the Thurlow house.");
                    if(e.Has(e.Key,2)) return e.Active("已聽使者線索，向博德瑪追問密謀。","Envoy clue recorded. Ask Baldemar about the plot.",e.Key,3);
                    return e.Active("查問訪客與使者。波維士的交談紀錄無法證明已對質。","Ask about the guest and envoy. Talking to Purvis alone does not prove confrontation.");
                case "KNOW_DOOGAL_STORY":
                    if(e.Has("EMMERICH_QUEST",3)) return e.DoneAt("EMMERICH_QUEST","已將護符交給埃瑪奇。","Amulet delivered to Emmerich.");
                    if(e.Has("KIERAN_CURE")) return e.Active("已問過基藍，確認護符後交給埃瑪奇。","Kieran consulted. Verify and deliver the amulet.","EMMERICH_QUEST",3);
                    if(e.Has("EMMERICH_QUEST",2)) return e.Active("詛咒已揭露，到旅店問基藍。","Curse revealed. Ask Kieran at the inn.","KIERAN_CURE");
                    if(e.Has("WEREWOLF_ENCOUNTER")) return e.Active("與埃瑪奇核對夜間遭遇及夢魘。","Discuss the night encounter and nightmares with Emmerich.");
                    return e.Active("追查迪格的證詞，向埃瑪奇詢問狼襲並留意夜間街道。","Follow Doogal's lead. Ask Emmerich about the attack and watch the streets at night.");
                case "AMBERE_FAMILY":
                    bool family=e.Has(e.Key,1) || e.Has("HAILEE_HOME",4);
                    if(family && e.Has("QUINN_TYBALD",2)) return e.Done("家庭選擇和商機轉達都有紀錄，團聚另查。","Family decision and business referral recorded. Verify reunion separately.");
                    if(family) return e.Active("家庭選擇已有紀錄，核對昆恩的訂單並回報泰柏。","Family decision recorded. Check Quinn's lead and report to Tybald.");
                    return e.Active("向安貝里問起去留，若她回家就告訴海莉。製桶生意另查。","Ask Ambere about leaving. Tell Hailee if she returns. Check the cooper's business separately.");
                case "KNOW_MIRROR_DOOR":
                    if(e.Has("KIERAN_PROTECTED") && e.Has("KIERAN_BETRAYED")) return e.Conflict("保密與揭露紀錄並存，請核對日誌。","Both secrecy and betrayal recorded. Check the journal.");
                    if(e.Has("KIERAN_PROTECTED",2)) return e.DoneAt("KIERAN_PROTECTED","已聽基藍為保密道謝。","Kieran thanked you for keeping the secret.");
                    if(e.Has("KIERAN_BETRAYED",2)) return e.DoneAt("KIERAN_BETRAYED","已回應基藍對出賣一事的質問。","Kieran's accusation answered.");
                    if(e.Has("KIERAN_PROTECTED") || e.Has("KIERAN_BETRAYED")) return e.Active("交涉已有紀錄，回旅店查看基藍能否交談。","Response recorded. Check whether Kieran can speak at the inn.");
                    return e.Active("向基藍追問鏡門，決定如何回答追蹤者。","Ask Kieran about the mirror and decide how to answer his pursuer.");
                case "MURDAUGH_QUEST":
                    if(e.Has(e.Key,3)) return e.DoneAt(e.Key,"冰川玫瑰已交給莫道夫。","Glacier rose delivered to Murdaugh.");
                    if(e.Has("TIERNON_MAKES_ROSE")) return e.Active("已請提爾農雕花，確認帶著玫瑰再回旅店。","Rose requested. Check inventory and return to the inn.",e.Key,3);
                    return e.Active("已聽莫道夫的願望，請提爾農雕玫瑰。","Wish heard. Ask Tiernon for an ice rose.","TIERNON_MAKES_ROSE");
                case "KNOW_VEXING":
                    if(e.Has("KNOW_TRUENAME")) return e.Active("已問得真名，回盔甲處找真名答覆。","True name learned. Check the reply at the armor.");
                    return e.Active("核對交易條件，還可用異界接觸詢問真名。","Check the bargain. Contact Other Plane may reveal the true name.");
                case "TIERNON_MAKES_SHIELD":
                    count=e.Count(1,e.Key,"TIERNON_MAKES_SWORD");
                    if(count==2) return e.Done("2/2 盾牌和劍均有修復確認，查看背包。","2/2 repairs confirmed. Check inventory.");
                    return e.Active(count+"/2 已確認修復。值 2 代表委託，等提爾農完成後回話。",count+"/2 confirmed. Value 2 means commissioned. Speak to Tiernon after repairs.");
                case "KNOW_PURVIS":
                    if(e.Has("THURLOW_MURDER",3)) return e.Active("樓下襲擊已觸發，另查波維士的生死。","Downstairs ambush triggered. Check Purvis's fate separately.");
                    if(e.Has("THURLOW_MURDER",2)) return e.Active("波維士已逃開，留意樓下的襲擊。","Purvis fled. Watch for an ambush downstairs.","THURLOW_MURDER",3);
                    return e.Active("到瑟羅家樓上找波維士對質。","Confront Purvis upstairs in the Thurlow house.");
                case "KNOW_KIERAN":
                    if(e.Has("KNOW_QUINN") && e.Has(e.Key)) return e.Done("2/2 旅店與祭司線索已知。","2/2 inn and priest leads known.");
                    return e.Has(e.Key) ? e.Active("1/2 已知基藍，向莫道夫打聽祭司。","1/2 Kieran known. Ask Murdaugh about the priest.","KNOW_QUINN") :
                        e.Active("1/2 已知昆恩，到旅店找基藍。","1/2 Quinn known. Look for Kieran at the inn.",e.Key);
                case "KNOW_LUREMASTER":
                    if(e.Has("MASTER_QUEST",3)) return e.DoneAt("MASTER_QUEST","主堡已開，入內找誘惑大師。","Keep opened. Find the Luremaster inside.");
                    if(e.Has("SPIRITS_FREED",4)) return e.Active("4/4 騎士已安息，回庭院北門。","4/4 knights at rest. Return to the north gate.","MASTER_QUEST",3);
                    if(e.Has("AR9714_VISITED") || e.Has("SPIRITS_FREED")) return e.Active("墓穴已有進度，按同名石棺逐一還卷並等道別。","Crypt progress recorded. Match each tale to its tomb and wait for the farewell.");
                    count=e.Count(1,"AR9702_HIDDEN_DOOR_STATE","AR9704_HIDDEN_DOOR_STATE","AR9706_HIDDEN_DOOR_STATE","AR9708_HIDDEN_DOOR_STATE");
                    return e.Active(count+"/4 塔有暗梯紀錄。核對對塔拉桿和四卷事蹟。",count+"/4 tower passages recorded. Check opposite levers and all four tales.");
                case "HARALD_STORY":
                    if(!e.Has(e.Key)) return e.Active("東南塔有紀錄，另到西北塔聽哈洛說明。","Southeast tower recorded. Hear Harald's story in the northwest.",e.Key);
                    return e.Active("已聽哈洛的故事，另查東南塔訪客和風巨靈的下落。","Harald heard. Check the southeast visitors and the djinni separately.");
                case "AR9800_VISITED":
                    if(e.Has("KNOW_PORTAL")) return e.Active("已有傳送門線索，追問薩滿並查提示卷軸。","Portal clue known. Ask about the shaman and check the hint scroll.");
                    return e.Active("向洞窟裡的瑞凱沙打聽霍巴的任務和出路。","Ask Rikasha in the caves about Hobart's task and the exit.");
                case "AR9705_VISITED":
                    if(e.Has("CHALLENGE_COURAGE",2)) return e.DoneAt("CHALLENGE_COURAGE","取得事蹟已有紀錄，帶到墓室東北石棺。","Tale acquisition recorded. Take it to the northeast tomb.");
                    return e.Active("已到地窖，先查陷阱再找遍六箱。","Cellar visited. Check traps and search all six chests.","CHALLENGE_COURAGE",2);
                case "AR9700_VISITED":
                    if(e.Has("AR9700_HANGING_MAN")) return e.DoneAt("AR9700_HANGING_MAN","吊屍過場已觸發，北門試煉另查。","Hanging man scene triggered. Verify the north gate separately.");
                    return e.Active("已到庭院，可查看吊屍旁的可選事件。","Courtyard reached. Check the optional scene by the hanging man.","AR9700_HANGING_MAN");
                case "SPAWN_ERRIS":
                    count=e.Count(1,e.Key,"SPAWN_GEDDIAN","SPAWN_GILES","SPAWN_ZIERKKI");
                    if(count==4) return e.Done("4/4 石棺已觸發，另查騎士道別人數。","4/4 sarcophagi triggered. Check farewells separately.");
                    return e.Active(count+"/4 石棺已觸發。等騎士道別再還下一卷。",count+"/4 sarcophagi triggered. Wait for each farewell before the next tale.");
                case "AR9701_VISITED":
                    return e.Active(e.Has("ANSWER_FIRE")?"曾答火，查背包或石棺確認是否已取得事蹟。尚缺就重試答風。":"已到地窖，答風後核對蓋爾的事蹟。",
                        e.Has("ANSWER_FIRE")?"Fire was tried. Check inventory or tomb for the tale. If missing, retry with Wind.":"Cellar visited. Answer Wind and check for Giles's tale.");
                case "AR9708_VISITED":
                    if(e.Has("AR9711_VISITED")) return e.Active("已到王座廳，逐一核對兩名幽影是否現身。","Throne room reached. Check each apparition separately.");
                    return e.Active("東南塔已造訪，核對兩人下落後再到王座廳。","Southeast tower visited. Check both fates, then visit the throne room.");
                default: return null;
            }
        }
    }
}
