namespace ThreeRealms
{
    internal sealed partial class QuestProgress
    {
        static QuestFact SiegeBranches(RouteEvidence e)
        {
            switch (e.Key)
            {
                case "BD_DRY_CRIER":
                    bool quick=e.Has("BD_GOTDRINK_QUICKLY");
                    bool slow=e.Has("BD_GOTDRINK_SLOWLY");
                    if (quick && slow)
                        return e.Conflict("立即和稍後送達的承諾並存，請核對凱瑟拉的答覆。", "Both delivery promises are recorded. Check Kathee's reply.");
                    if (e.Has("BD_DRY_CRIER",2))
                    {
                        if (quick) return e.Done("已回報羅貝爾，有立即送達的承諾。實得金幣另查。", "Robel received a report. Immediate delivery was promised. Check actual gold separately.");
                        if (slow) return e.Done("已回報羅貝爾，有稍後送達的承諾。", "Robel received a report. Delayed delivery was promised.");
                        return e.Done("已回報羅貝爾，兩種回報共用進度，需另查金幣。", "Robel received a report. Both replies share this stage. Check gold separately.");
                    }
                    if (quick) return e.Active("廚房答應立即送，回報羅貝爾。", "Report the kitchen's promise of immediate delivery to Robel.",e.Key,2);
                    if (slow) return e.Active("廚房答應稍後送，告訴羅貝爾要等候。", "Tell Robel the kitchen promised delivery after a wait.",e.Key,2);
                    return e.Active("到廚房請凱瑟拉安排飲料。", "Ask Kathee in the kitchen to arrange a drink.");

                case "BD_SDD119_PLAY":
                    if (e.Has(e.Key,5)) return e.DoneAt(e.Key,"已與復原的伊琳娜談完，具體答覆另查。", "The conversation with restored Irina ended. Check the reply separately.");
                    if (e.Has(e.Key,4)) return e.Active("伊琳娜已恢復原形，與她交談。", "Irina regained her form. Speak to her.",e.Key,5);
                    if (e.Has(e.Key,3)) return e.DoneAt(e.Key,"對話已收尾，交酒和敵對共用此值。另查伊琳娜的態度和物品。", "The exchange ended. Wine delivery and hostility share this value. Check Irina's attitude and inventory.");
                    if (e.Has(e.Key,2)) return e.Active("伊琳娜變成松鼠，留在視線內等法術偏轉結束。", "Irina became a squirrel. Stay in view until spell turning expires.",e.Key,4);
                    if (e.Has("BD_IRINA_50_GOLD")) return e.Active("已記預付金，取酒時把錢袋留在桶旁。", "Advance recorded. Leave the purse by the barrel when taking the wine.");
                    return e.Active("已談取酒，核對魅惑狀態和預付金再去酒桶。", "Wine discussed. Check charm and advance payment before visiting the barrel.");

                case "BD_DARIOS":
                    if (e.Has("BD_DAEROS_FREED")) return e.DoneAt("BD_DAEROS_FREED","達洛斯已獲釋，另查地面鑲嵌下的石板是否開啟。", "Daeros was freed. Check whether the slab under the mosaic opened.");
                    if (e.Has(e.Key,2)) return e.Active("傳話對話或地區腳本均可更新日誌，找達洛斯談解除束縛。", "Dialogue or the area script can update the journal. Discuss release with Daeros.","BD_DAEROS_FREED");
                    return e.Active("已聽龍的託話，向達洛斯提起龍的幽靈。", "Relay the dragon's message to Daeros and mention the ghost.");

                case "SDD303":
                    if (e.Has(e.Key,2)) return e.DoneAt(e.Key,"已向統領回報，報酬依當時答覆另查。", "Report filed with the marshal. Check the reply for rewards.");
                    if (e.Has("SDD303_ACCUSED_COL")) return e.Active("已聽莫爾登供認，帶證物向統領回報。", "Malden confessed. Take the evidence to the marshal.",e.Key,2);
                    if (e.Has("SDD303_TWOEDGED_COL")) return e.Active("已查出莫爾登借走密碼本，帶證物找他對質。", "Malden borrowed the codebook. Confront him with the evidence.","SDD303_ACCUSED_COL");
                    if (e.Has("SDD303_BOTTLE",3)) return e.Active("循牌局線索追問莫爾登。", "Question Malden about the card game.");
                    if (e.Has("SDD303_PAPER",2)) return e.Active("已問紙條，向西蒙內塔追查密碼本。", "Paper discussed. Ask Simonetta about the codebook.","SDD303_TWOEDGED_COL");
                    if (e.Has("SDD303_CANDLE",2)) return e.Active("米澤娜認出蠟燭，向哈拉莎查問紙條。", "Mizhena recognized the candle. Ask Halasa about the paper.");
                    if (e.Has("SDD303_GLINT_COL")) return e.Active("格林特指出祈禱用途，向米澤娜核對蠟燭來歷。", "Glint identified its ritual use. Ask Mizhena about the candle.","SDD303_CANDLE",2);
                    if (e.Has("SDD303_BOTTLE",2)) return e.Active("藥瓶有進展，也可能已引起敵對。查赫夫達爾能否談牌局。", "Bottle stage changed, possibly through hostility. Check whether Helvdar can discuss cards.");
                    return e.Active("薩法娜交談與直接對質共用開案值。核對徽章、藥瓶、紙條和蠟燭。", "Safana's opening and direct confrontation share a marker. Check badge, bottle, paper and candle.");

                case "BD_NEERA_PLOT":
                    int ingredients=e.Count(1,"BD_NEERA_HAS_FEATHER","BD_NEERA_HAS_SPIDER","BD_NEERA_HAS_POTION",
                        "BD_NEERA_HAS_JUICE","BD_NEERA_HAS_BELLADONNA");
                    string zh="材料標記 "+ingredients+"/5。";
                    string en="Ingredient flags "+ingredients+"/5. ";
                    if (e.Has(e.Key,15)) return e.Active(zh+"收齊材料與服藥後安靜共用階段，核對涅拉最後的談話。",en+"Collection and later relief share this stage. Check Neera's last conversation.");
                    if (e.Has(e.Key,14)) return e.Active(zh+"已談服藥異狀，向涅拉核對缺少的材料。",en+"Unusual effects discussed. Check missing ingredients with Neera.");
                    if (e.Has(e.Key,13)) return e.Active(zh+"已調製完成，先核對 BD_NEERA_ITEMS 再看服藥反應。",en+"Potion brewed. Check BD_NEERA_ITEMS for the follow-up.");
                    if (e.Has(e.Key,12)) return e.Active(zh+"涅拉開始調製，等她說明結果。",en+"Neera started brewing. Await her report.");
                    if (e.Has(e.Key,11)) return e.Active(zh+"與在隊涅拉核對材料計數是否超過四份。",en+"Check with Neera in the party that the item counter exceeds four.");
                    if (ingredients==5) return e.Active(zh+"逐項旗標齊全，仍須查實際交付、材料計數和涅拉是否在隊。",en+"All flags set. Verify actual handover, item counter and Neera's presence.");
                    return e.Active(zh+"對照羽毛、蜘蛛腿、感知藥水、蕪菁汁和顛茄花，向涅拉核對交付。",en+"Check feather, spider leg, perception potion, turnip juice and belladonna with Neera.");

                case "BD_BF_WARDSTONE_PLOT":
                    if (e.Has("BD_SDD271_KHARMS_ORDERS",2)) return e.DoneAt("BD_SDD271_KHARMS_ORDERS","已向卡姆出示護石，另查新命令和守軍情況。", "Wardstone shown to Kharm. Check subsequent orders and defenders separately.");
                    if (e.Has("BD_SDD271_KHARMS_ORDERS",1)) return e.Active("卡姆已下令尋找護石，查隊伍持有物後出示。", "Kharm ordered the search. Check inventory and show the wardstone.","BD_SDD271_KHARMS_ORDERS",2);
                    if (e.Has("BD_PC_KNOWS_KHARM")) return e.Active("已知卡姆負責訓練，找他確認護石命令。", "Kharm identified as trainer. Ask him for wardstone orders.","BD_SDD271_KHARMS_ORDERS");
                    return e.Active("已有護石消息，消息來源及持有狀況另查。向卡姆問守軍命令。", "Wardstone lead recorded. Check source and possession separately. Ask Kharm for orders.","BD_SDD271_KHARMS_ORDERS");

                case "BD_DOD_FIND_GURN":
                    if (e.Has("BD_DOD_QUEST_DONE")) return e.DoneAt("BD_DOD_QUEST_DONE","洞窟事件已收尾。雙方答覆與地區處置共用結案值，另查援軍和酬勞。", "Cavern case closed. Either side or the area script can close it. Verify aid and payment separately.");
                    if (e.Has(e.Key,3)) return e.Active("已回報冷爐下落，核對深脈是否接受證詞和援軍安排。", "Colhearth's whereabouts reported. Check Deepvein's response to testimony and aid.");
                    if (e.Has("BD_DOD_COLDH_DEFEATED")) return e.Active("冷爐敗亡後的腳本已處理，向深脈說明命匣去向。", "Defeat script processed. Tell Deepvein about the phylactery.",e.Key,3);
                    if (e.Has("BD_DOD_SAVED_SEMAHL")) return e.Active("塞馬爾已安排撤退，回報前確認他仍能作證。", "Semahl's retreat arranged. Verify he can testify before reporting.");
                    if (e.Has("BD_DOD_HELPED_SEMAHL_FIGHT")) return e.Active("曾協助塞馬爾作戰，找他談撤離。", "Helped Semahl fight. Discuss retreat with him.","BD_DOD_SAVED_SEMAHL");
                    if (e.Has("BD_DOD_KILL_CLERICS")) return e.Active("冷爐要求五枚護符，先查背包及向深脈表態的後果。", "Colhearth requested five amulets. Check inventory and consider Deepvein's reaction.");
                    if (e.Has(e.Key,2)) return e.Active("已得深脈託付，到洞窟向冷爐轉達。", "Take Deepvein's message to Colhearth in the caves.");
                    return e.Active("再問深脈要轉達給冷爐的話。", "Ask Deepvein what to tell Colhearth.",e.Key,2);

                case "BD_205_STATUS":
                    if (e.Has(e.Key,4)) return e.DoneAt(e.Key,"已向杰格對質，羅阿克的生死另查。", "Jegg confronted. Verify Roark's survival separately.");
                    if (e.Has(e.Key,3)) return e.Active("生命值曾回滿，埋伏後確認羅阿克生死再找杰格。", "Health reached full. Check Roark after the ambush before confronting Jegg.",e.Key,4);
                    if (e.Has("BD_205_FRAIR_HEALS_ROARK")) return e.Active("已有救治承諾，查看羅阿克的生命值是否回滿。", "Healing promised. Check whether Roark reaches full health.",e.Key,3);
                    if (e.Has(e.Key,2)) return e.Active("守衛致謝與治療答覆共用階段，查承諾及羅阿克生命值。", "Guard thanks and a healing reply share this stage. Check the promise and Roark's health.");
                    return e.Active("守衛已通報，向塔吉克請求救治羅阿克。", "Guard report recorded. Ask for Roark's treatment.","BD_205_FRAIR_HEALS_ROARK");

                case "BD_123_TSOLAK_DEFEATED":
                    if (e.Has("BD_123_TSOLAK_DEAD")) return e.DoneAt("BD_123_TSOLAK_DEAD","石棺已記錄索拉克被消滅，另確認獵人能否回話。", "The coffin recorded Tsolak's destruction. Check whether the hunters can respond.");
                    return null;

                case "BD_PCFORCHIEF":
                    if (e.Has("BD_OGREREINFORCEMENTS",2)) return e.DoneAt("BD_OGREREINFORCEMENTS","已有戰前答覆，穆爾斯與斯勒格共用此值。另查實際出戰者。", "Prebattle response recorded. Murs and Slug share this value. Verify deployment separately.");
                    if (e.Has("BD_OGREREINFORCEMENTS",1)) return e.Active("穆爾斯已承諾支援，在橋頭堡核對戰前答覆。", "Murs pledged aid. Check the prebattle response at Bridgefort.","BD_OGREREINFORCEMENTS",2);
                    if (e.Has("BD_NEWOGRECHIEF")) return e.Active("有競爭者自立，需另查身分。向穆爾斯確認援軍。", "A rival claimed leadership. Verify identity separately. Ask Murs about support.","BD_OGREREINFORCEMENTS");
                    return e.Active("已提出單挑，核對兩名競爭者生死及穆爾斯的承認。", "Challenge issued. Check both rivals' survival and recognition by Murs.");

                case "BD_PC_HEARD_OF_BELBEN":
                    if (e.Has("BD_BELBEN_ABUSES_OGRES")) return e.Active("虐待線索可能來自轉述或目擊，可質問貝爾本並另查平台許可。", "Abuse was reported or witnessed. Question Belben and check lift permission separately.");
                    return e.Active("已知許可要找貝爾本，向食人魔打聽遭遇。", "Belben identified as the contact for permission. Ask the ogres what happened.","BD_BELBEN_ABUSES_OGRES");
            }
            return null;
        }
    }
}
