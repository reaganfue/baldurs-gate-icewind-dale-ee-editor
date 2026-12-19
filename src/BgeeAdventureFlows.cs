namespace ThreeRealms
{
    internal static class BgeeAdventureFlows
    {
        internal static readonly QuestFlow[] All = {
            new QuestFlow("燭堡的法爾比｜找回卷軸", "在燭堡向泰斯拖立爾取卷軸，再回到法爾比處交付。",
                new QuestStep(0, "起點", "法爾比請隊伍取卷軸", "HELPFIREBEAD", 1, "FIREB1.DLG", "初次談話留下委託日誌，另設泰斯拖立爾交付卷軸所檢查的旗標。"),
                new QuestStep(1, "前置", "向泰斯拖立爾取得卷軸", "HELPFIREBEAD", null, "FIREB1.DLG", "法爾比交付對話檢查隊伍持有 SCRL75。只接委託仍須找泰斯拖立爾拿卷軸。"),
                new QuestStep(2, "獎勵", "帶卷軸回見燭堡的法爾比", "HELPFIREBEAD", 2, "FIREB1.DLG", "法爾比收走 SCRL75，發放 50 隊伍經驗與 POTN08，並對主角施放防護邪惡。")),

            new QuestFlow("貝爾苟斯特的法爾比｜找書與回禮", "交 BOOK40 的兩段對話依交談者贈書。貝爾苟斯特有自己的相識與交書紀錄。",
                new QuestStep(0, "起點", "由主角或愛蒙打招呼", "TALKEDTOFIREBEAD", 1, "FIREBE.DLG", "可由主角或愛蒙完成初次交談。法爾比檢查貝爾苟斯特的相識和交書旗標，並登記相識。"),
                new QuestStep(1, "獎勵", "由主角交書", "FIREBEADDONE", 1, "FIREBE.DLG", "主角交 BOOK40 時獲 300 隊伍經驗、1 聲望、BOOK36 和 BAG03。"),
                new QuestStep(1, "獎勵", "由愛蒙交書", "FIREBEADDONE", 1, "FIREBE.DLG", "愛蒙交 BOOK40 時同樣獲 300 隊伍經驗、1 聲望和 BAG03，贈書則是 BOOK55。")),

            new QuestFlow("燭堡｜富勒的弩矢差事", "差事用 2 表示已接，交付才改為 1。富勒對交談者的反應會影響回禮。",
                new QuestStep(0, "起點", "向富勒詢問差事", "HELPFULLER", 2, "FULLER.DLG", "選擇詢問差事，富勒會請隊伍買弩矢，同時記下委託。"),
                new QuestStep(1, "前置", "準備弩矢", "HELPFULLER", null, "FULLER.DLG", "富勒有專門回應已接差事但隊伍尚無 BOLT01 的對話。"),
                new QuestStep(2, "獎勵", "交付弩矢並收匕首", "HELPFULLER", 1, "FULLER.DLG", "友善反應分支收走弩矢，發放 50 隊伍經驗和 DAGG02。"),
                new QuestStep(2, "獎勵", "交付弩矢並收金幣", "HELPFULLER", 1, "FULLER.DLG", "反應低於友善時，交付分支同樣給 50 隊伍經驗，另給 10 金幣。")),

            new QuestFlow("燭堡｜霍爾的佩劍", "霍爾交代佩劍留在兵營。富勒可提供線索，交還則由霍爾處理。",
                new QuestStep(0, "起點", "聽霍爾交代佩劍去處", "OHHULLINPROGRESS", 1, "HULL.DLG", "初次交談記下委託。"),
                new QuestStep(1, "另查", "向富勒查問佩劍", "OHHULLINPROGRESS", 1, "FULLER.DLG", "富勒的相關回應須已記霍爾的委託且尚未歸還。"),
                new QuestStep(1, "獎勵", "交劍後收二十金幣", "HELPHULL", 1, "HULL.DLG", "當隊伍持有 SW1H12 且反應友善時，霍爾取回佩劍並發放 50 隊伍經驗和 20 金幣。"),
                new QuestStep(1, "獎勵", "交劍後收十金幣", "HELPHULL", 1, "HULL.DLG", "反應低於友善的回報同樣取走 SW1H12 並給 50 隊伍經驗，另給 10 金幣。")),

            new QuestFlow("燭堡｜菲莉蒂雅的書", "與卓平核對書的線索。歸還時，交談者所獲的回禮隨菲莉蒂雅反應而異。",
                new QuestStep(0, "前置", "準備歸還遺失的書", "HELPPHLYDIA", 0, "PHLYDI.DLG", "隊伍沒有 BOOK16 且尚未完成時，菲莉蒂雅仍會請隊伍找書。卓平有對應 BOOK16 持有狀態的答覆。"),
                new QuestStep(1, "獎勵", "歸還書並收回禮", "HELPPHLYDIA", 1, "PHLYDI.DLG", "反應高於敵對時收下 BOOK16，給 50 隊伍經驗和 MISC17。"),
                new QuestStep(1, "獎勵", "歸還書並取得經驗", "HELPPHLYDIA", 1, "PHLYDI.DLG", "反應低於中立時收下 BOOK16，只給 50 隊伍經驗。")),

            new QuestFlow("燭堡｜卓平的病牛與解毒藥", "聽到乳牛生病、拿到解毒藥和完成交付各有條件。",
                new QuestStep(0, "起點", "卓平談乳牛生病", "TALKEDTODREPPIN", 1, "DREPPI.DLG", "若尚未記此話題，歸還菲莉蒂雅的書或已談過一次都可開啟病牛對話。"),
                new QuestStep(1, "前置", "隊伍仍缺解毒藥", "HELPDREPPIN", 0, "DREPPI.DLG", "隊伍沒有 POTN20 且尚未完成時，原對話會追問解毒藥。"),
                new QuestStep(1, "獎勵", "交給卓平一瓶解毒藥", "HELPDREPPIN", 1, "DREPPI.DLG", "持有 POTN20 時，交付收走一瓶、發放 50 隊伍經驗並清理日誌。")),

            new QuestFlow("帕度｜尋回失竊的劍", "報價與結案分開記。歸還原劍與對話中的其他結算各有不同經驗。",
                new QuestStep(0, "起點", "接受尋劍委託", "HELPPERDUE", 1, "PERDUE.DLG", "答應找劍時同步寫入談定的金額。沒帶回原劍前，帕度有專門的催問對話。"),
                new QuestStep(1, "分支", "談定五十金幣", "PERDUEPAYMENT", 50, "PERDUE.DLG", "其中一個開價的接受答覆把金額記成 50。"),
                new QuestStep(1, "分支", "談定七十五金幣", "PERDUEPAYMENT", 75, "PERDUE.DLG", "較高的開價分支把金額記成 75。"),
                new QuestStep(1, "獎勵", "交還失竊的劍", "HELPPERDUE", 2, "PERDUE.DLG", "持有 SW1H17 時的交物對話收走原劍，發放 500 隊伍經驗及談定的金幣。"),
                new QuestStep(0, "另查", "另查未收劍的結算", "HELPPERDUE", 2, "PERDUE.DLG", "對話資源另有兩個同值回應，各給 250 隊伍經驗和固定的 50 或 75 金幣，沒有收劍動作。")),

            new QuestFlow("葛克｜找回斗篷", "結案值 2 有兩種來源，可從是否交物及是否給金幣區分。",
                new QuestStep(0, "起點", "談起失落的斗篷", "HELPGURKE", 1, "GURKE.DLG", "葛克交代斗篷的事。已接委託但隊伍沒有 CLCK06 時，會走尚未帶回的回應。"),
                new QuestStep(1, "獎勵", "交還斗篷的結算", "HELPGURKE", 2, "GURKE.DLG", "收走 CLCK06 的回應同時給 300 隊伍經驗和 280 金幣。"),
                new QuestStep(1, "結果", "葛克放棄索回斗篷", "HELPGURKE", 2, "GURKE.DLG", "另一收尾給 300 隊伍經驗，也更新進度和日誌，無收走斗篷或給金幣的動作。")),

            new QuestFlow("梅立坎｜請泰藍提爾解除變形", "交接小雞、取得施法材料、施法後生死及結案皆要核對。",
                new QuestStep(0, "起點", "從狼口救下會說話的雞", "TALKEDTOCHICKEN", 1, "MELICA.DLG", "交談分支檢查追逐他的狼已死，第一次答話記下與梅立坎的交談。"),
                new QuestStep(1, "進展", "把小雞交給泰藍提爾", "LEFTCHICKEN", 1, "THALAN.DLG", "泰藍提爾將隊伍的 MISC49 換成場上的梅立坎，再由後續答話處理交接。"),
                new QuestStep(2, "前置", "聽泰藍提爾解釋頭骨條件", "HELPTHALANTYR", 1, "THALAN.DLG", "施法還要有 MISC50、泰藍提爾看得到活著的梅立坎，且此前沒有進行變形。"),
                new QuestStep(3, "分支", "變回人形並存活", "TRANSFORMEDCHICKEN", 1, "THALAN.DLG", "原對話從兩個隨機回應之一消耗頭骨並執行變形。存活分支會調整梅立坎的聲音。"),
                new QuestStep(4, "結果", "與存活的梅立坎談話", "TRANSFORMEDCHICKEN", 2, "MELICA.DLG", "施法後與還活著的梅立坎接續交談，才走到成功分支的收尾。"),
                new QuestStep(3, "分支", "施法失敗並死亡", "TRANSFORMEDCHICKEN", 1, "THALAN.DLG", "另一個隨機回應也消耗頭骨並寫 1，但會執行梅立坎死亡。"),
                new QuestStep(6, "結果", "泰藍提爾談失敗結果", "TRANSFORMEDCHICKEN", 2, "THALAN.DLG", "泰藍提爾以梅立坎死亡且已嘗試施法為條件清理日誌，也寫 2。")),

            new QuestFlow("加瑞克與喜兒可｜街頭委託", "先查引介和是否接案，再分別看喜兒可、商人及加瑞克的收尾。",
                new QuestStep(0, "起點", "加瑞克帶隊前去見喜兒可", "TALKEDTOGARRICK", 1, "GARRCUT.BCS", "帶路過場寫入引介狀態。"),
                new QuestStep(1, "進展", "喜兒可接續談價", "TALKEDTOGARRICK", 2, "SILKE.DLG", "談價分支按反應及答覆不同，原對話可寫 200、300 或 400。"),
                new QuestStep(2, "進展", "接下委託並遇見商人", "SILKEJOB", 1, "SILKE.DLG", "原對話建立三名商人並啟動衝突過場。"),
                new QuestStep(3, "分支", "拒絕對商人動手", "ATTACKEDSILKE", 1, "CUTSILK.DLG", "拒絕的分支轉為與喜兒可敵對。她真正死亡時另由人物腳本記下衝突收尾。"),
                new QuestStep(4, "結果", "喜兒可死亡後與加瑞克談招募", "ATTACKEDMERCHANT", 0, "GARRIC.DLG", "加瑞克的一組戰後答覆檢查已談過引介、喜兒可已死和未記攻擊商人。隊伍是否收下加瑞克要看相應答覆。"),
                new QuestStep(3, "分支", "商人受到攻擊", "ATTACKEDMERCHANT", 1, "MERSIL.BCS", "商人的腳本另記受攻擊。結算時加瑞克查看這一旗標並可離場。"),
                new QuestStep(6, "獎勵", "向喜兒可領取約定款項", "SILKEPAY", 1, "SILKE.DLG", "已記商人受攻擊、衝突已結算且未付款時，喜兒可給約定的金額並扣 2 聲望。"),
                new QuestStep(0, "另查", "喜兒可死亡後登記衝突結算", "SILKEFIGHTOVER", 1, "SILKE.BCS", "喜兒可的死亡腳本會寫 1。相關商人的死亡腳本也寫同一旗標，仍須查各自生死。")),

            new QuestFlow("布朗溫｜市集的石像", "用那西凱市集的地區紀錄核對解除石化，再查布朗溫本人。",
                new QuestStep(0, "起點", "地區記下石化狀態", "BRANWEN_FREED", 1, "AR4900.BCS", "地區腳本偵測到布朗溫石化時，寫入狀態及對應的死亡旗標。"),
                new QuestStep(1, "結果", "地區已處理解除石化", "BRANWEN_FREED", 2, "AR4900.BCS", "腳本確認她已脫離石化且死亡旗標符合初始解除條件，恢復她的名稱和種族。是否加入隊伍仍要另外交談。")),

            new QuestFlow("莎兒－蒂爾｜單挑及招募", "是否應戰、戰局結果和玩家是否招募分開查。",
                new QuestStep(0, "起點", "接受單挑", "SHARTEELFIGHT", 1, "SHARTE.DLG", "應戰答覆同時清掉前次的地區單挑死亡旗標。"),
                new QuestStep(1, "進展", "地區腳本開始比試", "SHARTEELFIGHT", 2, "AR3500.BCS", "地區腳本替換莎兒－蒂爾的戰鬥腳本後把階段改為 2。"),
                new QuestStep(2, "分支", "地區腳本判定挑戰失敗", "BEATSHARTEEL", 1, "AR3500.BCS", "地區可在單挑對象達到落敗條件時寫此值，再交由她與隊伍交談。"),
                new QuestStep(3, "結果", "付出二十金幣後可談重試", "BEATSHARTEEL", 3, "SHARTE.DLG", "落敗對話會收走 20 金幣，再開放含再戰條件的回應。"),
                new QuestStep(2, "分支", "莎兒－蒂爾血量達到認輸條件", "BEATSHARTEEL", 2, "AR3500.BCS", "地區寫勝利結果，停止比試並請她回來交談。"),
                new QuestStep(5, "結果", "戰勝後婉拒招募", "BEATSHARTEEL", 5, "SHARTE.DLG", "婉拒的勝利答覆給 300 隊伍經驗，莎兒－蒂爾離場。招募另選同一對話的另一答覆。")),

            new QuestFlow("凱根｜失蹤商隊與約定報酬", "起初的約定、抵達商隊路段、逾時及事後結案可分開核對。",
                new QuestStep(0, "起點", "聽凱根的商隊委託", "KAGAIN_HEARDOFFER", 1, "KAGAIN.DLG", "先問店鋪的答覆會留下聽過委託的旗標。討論報酬有不取酬及每人 15 或 30 的分支。"),
                new QuestStep(1, "分支", "約定每人十五金幣", "KAGAINPAID", 15, "KAGAIN.DLG", "開價階段寫 15，實際結算按凱根以外的存活隊員數決定。"),
                new QuestStep(1, "分支", "約定每人三十金幣", "KAGAINPAID", 30, "KAGAIN.DLG", "開價階段寫 30，尚未發放。"),
                new QuestStep(1, "分支", "久未抵達時催促一次", "KAGAINCARAVAN", 1, "KAGAIJ.DLG", "計時到期的初次催促重設七天計時。再次逾時可能在未到路段前離隊。"),
                new QuestStep(4, "結果", "催促後逾時離隊", "KAGAINCARAVAN", 4, "KAGAIJ.DLG", "同一數值也可由第一次催促後仍未到路段的逾時分支設定。該分支讓凱根離隊並清理日誌。"),
                new QuestStep(1, "進展", "到達商隊路段", "KAGAINCARAVAN", 2, "AR2800.BCS", "凱根在隊且符合進度時，地區腳本開始路段的短計時。"),
                new QuestStep(6, "進展", "可以談商隊後續", "KAGAINCARAVAN", 3, "KAGAIN.BCS", "凱根的腳本把已到路段推至後續談話階段。"),
                new QuestStep(7, "結果", "在計時內談商隊結果", "KAGAINCARAVAN", 4, "KAGAIJ.DLG", "與他談完可按先前約定支付金幣，也有不付金幣的約定。是否繼續同行取決於答覆。"),
                new QuestStep(7, "結果", "到達路段後逾時收尾", "KAGAINCARAVAN", 4, "KAGAIJ.DLG", "到達路段後逾時也清理日誌並寫 4，該答覆未發放金幣。")),

            new QuestFlow("科朗｜翼龍狩獵與凱達斯賞金", "科朗的期限、戰後交談和寺廟賞金可獨立查閱。",
                new QuestStep(0, "起點", "翼龍尚未死，科朗出聲催促", "CORANWYVERN", 1, "CORANJ.DLG", "第一次逾時的催促重設八天計時。"),
                new QuestStep(1, "結果", "再度逾時離隊", "CORANWYVERN", 2, "CORANJ.DLG", "指定翼龍還活著且新計時也到期時，科朗可離隊。"),
                new QuestStep(0, "另查", "在隊時談翼龍已死", "CORANREWARD", 1, "CORANJ.DLG", "指定翼龍死亡、科朗仍在隊且寺廟尚未發賞，會有戰後談話。"),
                new QuestStep(0, "獎勵", "把翼龍頭交給凱達斯", "WYVERNP", 1, "KELDDA.DLG", "凱達斯檢查指定翼龍已死且隊伍有頭顱 MISC52，收走頭顱並發放 2000 金幣。")),

            new QuestFlow("明斯克｜戴娜黑的救援與期限", "救援談話和逾時敵對同樣可把催促流程寫成 2。",
                new QuestStep(0, "起點", "明斯克提醒救人期限", "HELPMINSC", 1, "MINSCJ.DLG", "初次逾時對話把救援計時延長六天。"),
                new QuestStep(1, "分支", "再度逾時後敵對離隊", "HELPMINSC", 2, "MINSCJ.DLG", "再次逾時可使他離隊並成為敵人。"),
                new QuestStep(0, "結果", "明斯克在隊時與戴娜黑初談", "HELPMINSC", 2, "DYNAHE.DLG", "遇到戴娜黑並進入她的救援交談也寫 2，無須先聽到逾時催促。"),
                new QuestStep(3, "另查", "戴娜黑離開的答覆", "DYNAHEIRGONE", 1, "DYNAHE.DLG", "請她離開的回應另寫分別旗標。若明斯克與她有聯動且同在此地，其中一個答覆會安排他一起離場。")),

            new QuestFlow("艾德溫｜尋找戴娜黑與死訊", "尋找階段結束、談了死訊或是否領酬分開核對。",
                new QuestStep(0, "起點", "艾德溫催促尋找戴娜黑", "FINDDYNAHEIR", 1, "EDWINJ.DLG", "計時到期且戴娜黑還活著時，第一段催促延後六天。"),
                new QuestStep(1, "分支", "逾期仍未找到", "FINDDYNAHEIR", 2, "EDWINJ.DLG", "第二段逾時且戴娜黑仍活著，艾德溫離隊並清掉相關日誌。"),
                new QuestStep(0, "分支", "艾德溫在隊時找到戴娜黑", "FINDDYNAHEIR", 2, "DYNAHE.DLG", "戴娜黑初次與有艾德溫的隊伍交談，會當場轉入他的對話並停止催促。"),
                new QuestStep(0, "另查", "交談前核對酬勞條件", "EDWINREWARD", 1, "EDWINJ.DLG", "死訊對話會檢查此條件，還需戴娜黑已死、接過委託及兩人未曾同隊等條件。"),
                new QuestStep(4, "進展", "談過戴娜黑的死訊", "DYNAHEIRDEATH", 1, "EDWINJ.DLG", "談死訊的兩個答覆都留此值，照答覆再選後續。"),
                new QuestStep(5, "結果", "收下酬金並與艾德溫分開", "FINDDYNAHEIR", 2, "EDWINJ.DLG", "其中一個答覆的後續會給 500 金幣，清理日誌並讓艾德溫離隊。")),

            new QuestFlow("莎法娜｜海盜的寶藏與同行", "隊伍是否持有指定書冊、洞窟容器及莎法娜的期限會改變結果。",
                new QuestStep(0, "起點", "隨莎法娜找尋寶藏", "PIRATETREASURE", null, "SAFANA.DLG", "一段入隊答覆在進度未達 2 時啟動十天計時。"),
                new QuestStep(1, "分支", "未取得書冊而受到催促", "PIRATETREASURE", 1, "SAFANJ.DLG", "計時已到且隊伍未持有 BOOK03，在隊談話會另給五天。再逾期仍無書冊時有離隊與離場的對話。"),
                new QuestStep(1, "結果", "持有書冊時與莎法娜交談", "PIRATETREASURE", 2, "SAFANJ.DLG", "進度未達 2 時，可持 BOOK03 談完搜尋的後續，不須先走逾時催促。"),
                new QuestStep(0, "另查", "洞窟腳本記下容器變動", "PIRATETREASURE", 2, "AR3601.BCS", "進度低於 2、莎法娜當時不在隊，且指定寶箱沒有 BOOK03 時，洞窟腳本也會寫 2。要確認隊伍是否仍持有書冊，須查看背包。")),

            new QuestFlow("坦雅與漁民｜交還祭器或分道揚鑣", "漁民委託、坦雅的說法和歸還祭器可分開追查。收尾同值時另核對漁民生死。",
                new QuestStep(0, "起點", "答應漁民一方的請求", "HELPJEBADOH", 1, "SONNER.DLG", "答應後，坦雅的初次交涉可依漁民委託是否成立提供不同答覆。"),
                new QuestStep(0, "進展", "讓坦雅說明漁民與祭器", "TENYASTORY", 1, "TENYA.DLG", "攻擊她之後的數個答覆會記下坦雅的說法，有的也讓她轉為中立。"),
                new QuestStep(2, "分支", "答應替坦雅取回祭器", "HELPTENYA", 1, "TENYA.DLG", "答應後可按持有物品和漁民生死回報。"),
                new QuestStep(3, "獎勵", "三名漁民皆死亡時回報", "HELPTENYA", 2, "TENYA.DLG", "回報選項核對傑巴多、泰爾曼與桑納都死亡。後續寫 2，執行拿走 MISC53 並發放 1000 隊伍經驗。"),
                new QuestStep(3, "獎勵", "持祭器且未殺三名漁民時回報", "HELPTENYA", 2, "TENYA.DLG", "另一選項檢查隊伍持有 MISC53 及漁民死亡計數少於 3。收走祭器並按記錄給 2500、2000 或 1500 隊伍經驗。"),
                new QuestStep(2, "分支", "拒絕協助後坦雅自行處置", "KILLFISHERMEN", 1, "TENYA.DLG", "此收尾同樣結束漁民一方的話題並讓坦雅離場，但設定的是自行處置的旗標。")),

            new QuestFlow("貝佛力克｜玄奇大廳的委託", "初次拒絕後有重談機會。取得物品後，守衛狀態與答覆影響報酬或守衛出現。",
                new QuestStep(0, "分支", "曾拒絕委託", "REFUSEBREVLIK", 1, "BREVLI.DLG", "再談時會一併檢查委託與遭搶的旗標。"),
                new QuestStep(0, "起點", "答應從玄奇大廳取物", "HELPBREVLIK", 1, "BREVLI.DLG", "答應後可帶指定物品 MISC64 找貝佛力克。"),
                new QuestStep(2, "獎勵", "未記殺守衛時交物", "HELPBREVLIK", 2, "BREVLI.DLG", "未記指定焰拳死亡且持有 MISC64，交付時給 500 金幣、WAND07、5500 隊伍經驗。"),
                new QuestStep(2, "結果", "記有殺守衛並引出守衛", "HELPBREVLIK", 2, "BREVLI.DLG", "有指定焰拳死亡紀錄時可選到讓貝佛力克召來多名守衛的收尾，也寫 2。"),
                new QuestStep(2, "獎勵", "記有殺守衛仍取得報酬", "HELPBREVLIK", 2, "BREVLI.DLG", "同一死亡紀錄下的另一答覆仍給 500 金幣和 WAND07。這個回應沒有一般交付的 5500 隊伍經驗。")),

            new QuestFlow("納達林｜碼頭倉庫的石化蜥蜴", "委託看交談反應，回報查指定蜥蜴死亡，再依反應發放報酬。",
                new QuestStep(0, "起點", "接下倉庫清剿委託", "NADARIN", 1, "NADARI.DLG", "納達林的反應高於敵對時可交代倉庫的石化蜥蜴。"),
                new QuestStep(1, "獎勵", "回報清剿並取得鞋靴", "NADARIN", 2, "NADARI.DLG", "指定蜥蜴 BASILNAD 已死且反應低於友善時，回報給 1300 隊伍經驗、500 金幣及 BOOT02。"),
                new QuestStep(1, "獎勵", "回報清剿並取得金幣", "NADARIN", 2, "NADARI.DLG", "反應高於中立的回報同樣查指定蜥蜴死亡，給 1300 隊伍經驗和 500 金幣。")),

            new QuestFlow("伊爾坦｜查鐵王座及前往燭堡", "入場紀錄、探索訊息和入堡贈書分開查。公爵有兩種回報答覆。",
                new QuestStep(0, "起點", "接受公爵的調查委託", "HELPELTAN", 1, "DELTAN.DLG", "這段對話登記調查並新增日誌。"),
                new QuestStep(1, "獎勵", "持書信向公爵回報", "HELPELTAN", 2, "DELTAN.DLG", "持有 SCRL3C 時可選書信回報。原對話給 2000 金幣與 BOOK68，並啟動前往燭堡的過場。"),
                new QuestStep(1, "獎勵", "向公爵談瑞塔", "HELPELTAN", 2, "DELTAN.DLG", "探索旗標成立且仍在調查階段時可選此回報，同樣給 2000 金幣、BOOK68 並啟動過場。"),
                new QuestStep(0, "另查", "鐵王座的探索旗標", "SEARCHIRONTHRONE", 1, "AR0616.BCS", "地區腳本另有一段登記探索的條件。公爵談瑞塔會讀取此值。"),
                new QuestStep(0, "另查", "鐵王座初次入場影片", "ENTEREDIRONTHRONE", 1, "AR0616.BCS", "地區腳本初次進場寫入獨立的影片紀錄。")),

            new QuestFlow("布理森與歐布雷克｜翡翠雕像及懸賞", "完工作品和繳交翡翠各有紀錄。另有不發賞金的懸賞收尾。",
                new QuestStep(0, "結果", "布理森完成作品", "PRISM_WORK_IS_COMPLETE", 1, "PRISM.DLG", "雕刻家持有 MISC43 且灰狼已死或符合當地的魅惑旗標時，對話把翡翠放入雕像眼部容器，給 1000 隊伍經驗與 1 聲望。"),
                new QuestStep(0, "獎勵", "向歐布雷克交付兩顆翡翠", "OUBLEKBOUNTY2", 1, "OUBLEK.DLG", "交翡翠的答覆收走兩件 MISC43，給 200 隊伍經驗及 300 金幣。懸賞對話可獨立查閱隊伍是否持有翡翠。"),
                new QuestStep(0, "結果", "懸賞不發賞金的收尾", "OUBLEKBOUNTY2", 1, "OUBLEK.DLG", "另一收尾同樣登記任務已完成，無收走翡翠或發放賞金的動作。")),

            new QuestFlow("貝蕾芭拿｜替孩子解除詛咒", "相約在旅店會合後再找亞戈與解咒書。交付會同步更新兩個變數。",
                new QuestStep(0, "起點", "貝蕾芭拿改往旅店會合", "BRIELBARAMOVE", 1, "BRIELB.DLG", "她說完會面的安排後離開。若科朗的相關談話已發生，也可補記日誌。"),
                new QuestStep(1, "進展", "向亞戈查問", "BRIELBARAMOVE", 1, "YAGO.DLG", "亞戈在此階段有額外答覆，未敵對與交戰受創各有談話條件。"),
                new QuestStep(1, "獎勵", "在會合後交出解咒書", "HELPBRIELBARA", 1, "BRIELB.DLG", "隊伍持有 BOOK70 時可選交付，收走書並給 1000 隊伍經驗及 1 聲望，同時把會合進度推至 2。")),

            new QuestFlow("娜汀與尤瑞克｜送幸運護符", "收下護符、交給尤瑞克和向娜汀回報是三段對話。",
                new QuestStep(0, "起點", "娜汀託付護符", "GIVENEURICQUEST", 1, "NADIN.DLG", "第一次交談且反應高於敵對，可收到 AMUL14。"),
                new QuestStep(1, "進展", "把護符交給尤瑞克", "HELPEURIC", 1, "EURIC.DLG", "他查娜汀已託付且隊伍持有 AMUL14，收下一件並給 1100 隊伍經驗。"),
                new QuestStep(2, "獎勵", "以中立反應向娜汀回報", "HELPEURIC", 2, "NADIN.DLG", "已交付護符且尤瑞克還活著時，娜汀的中立回報給 300 隊伍經驗、1 聲望及 AMUL01。"),
                new QuestStep(2, "獎勵", "以友善反應向娜汀回報", "HELPEURIC", 2, "NADIN.DLG", "娜汀的友善回報給 400 隊伍經驗、1 聲望及 AMUL01。原條件同時檢查尤瑞克還活著及交付階段。")),

            new QuestFlow("裘拉克｜取頭骨解除詛咒", "接受裘拉克的委託後，先將頭骨交給安娜西亞，再回去看變化。",
                new QuestStep(0, "起點", "聽裘拉克交代頭骨藏處", "HELPGHORAK", 1, "GHORAK.DLG", "答應幫忙後記下尋找頭骨的委託。"),
                new QuestStep(1, "獎勵", "交頭骨給安娜西亞", "HELPAGNASIA", 1, "AGNASI.DLG", "已接委託且持有 MISC81 時，她會收走頭骨，給 1000 隊伍經驗及 1 聲望。"),
                new QuestStep(2, "結果", "回去見痊癒的裘拉克", "HELPAGNASIA", 1, "GHORAK.DLG", "裘拉克讀取安娜西亞的交付旗標。原交談會清理日誌並改變他的外形。")),

            new QuestFlow("那西凱｜喬瑟夫的綠岩戒指", "尋人、威脅或結束談話，以及帶回礦坑死訊有不同紀錄。",
                new QuestStep(0, "起點", "答應尋找喬瑟夫", "HELPNASHKELLWOMAN", 1, "FTOWN2.DLG", "喬瑟夫妻子會在接受委託後詢問下落。隊伍持有 RINGJOS 時有額外答覆。"),
                new QuestStep(1, "獎勵", "用戒指佐證礦坑死訊", "HELPNASHKELLWOMAN", 3, "FTOWN2.DLG", "回報礦坑死訊時交出 RINGJOS，收尾給 800 隊伍經驗並清理日誌。"),
                new QuestStep(0, "分支", "以威脅收尾", "HELPNASHKELLWOMAN", 2, "FTOWN2.DLG", "可在前段交涉以威脅收尾，該答覆扣 1 聲望。對話另有清理日誌而同樣寫 2 的分支。")),

            new QuestFlow("路雪琳｜對史萊姆的賭約", "先付賭金，打倒指定史萊姆後再回報。兩筆旗標可分辨入局與付酬。",
                new QuestStep(0, "起點", "付一百金幣接下賭約", "HELPLUSSELYN", 1, "LUSSEL.DLG", "對話須已談過兩次且隊伍持有至少 100 金幣，接受時實際扣除 100 金幣。"),
                new QuestStep(1, "獎勵", "打倒指定史萊姆後結算", "LUSSELYNGAVEGOLD", 1, "LUSSEL.DLG", "指定史萊姆 Jellmul 死亡、賭約成立且未付酬時，路雪琳會給 160 金幣並清理日誌。")),

            new QuestFlow("佩德林的貓｜帶回戒指或告知死訊", "依貓的生死分開查。拜倫的回報另看隊伍聲望。",
                new QuestStep(0, "獎勵", "貓仍活著時向佩德林交戒指", "HELPPETRINE", 2, "PETRIN.DLG", "交談檢查隊伍持有 OHRING16 且貓還活著。原對話收走戒指並給 500 隊伍經驗。"),
                new QuestStep(0, "分支", "向佩德林說明貓已死", "HELPPETRINE", 99, "PETRIN.DLG", "此收尾清理日誌、扣 1 聲望，佩德林離場。"),
                new QuestStep(0, "獎勵", "聲望低於八時向拜倫回報", "HELPBHEREN", 1, "BHEREN.DLG", "貓已死且拜倫尚未結算時，聲望低於 8 的分支給 400 隊伍經驗及 CLCK01。"),
                new QuestStep(0, "結果", "聲望八以上時向拜倫回報", "HELPBHEREN", 1, "BHEREN.DLG", "貓已死且拜倫尚未結算時，聲望至少 8 的分支給 400 隊伍經驗並扣 1 聲望。"))
        };
    }
}
