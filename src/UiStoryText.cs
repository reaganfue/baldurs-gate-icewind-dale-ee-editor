using System;
using System.Collections.Generic;

namespace ThreeRealms
{
    internal sealed partial class UiLanguage
    {
        // Authored quest copy only. The original text remains searchable in either language.
        static readonly Dictionary<string,string> story=new Dictionary<string,string>(StringComparer.Ordinal)
        {
            {"多恩","Dorn"},
            {"兩種收場都會記 5。要分辨之前發生什麼事，請比對 3、4 兩段回話。","Both endings set 5. Compare the replies at 3 and 4 to distinguish them."},
            {"另查兩人同行及場景條件。","Check that both are in the party and that the location qualifies."},
            {"狀態 4 查 1 與多恩在隊，狀態 5 寫 2。","State 4 checks for 1 and Dorn in the party. State 5 sets 2."},
            {"狀態 7 查 3，可接多恩回話。DORN.BCS 在多恩死亡時也能寫 3，不能保證對話發生。","State 7 checks for 3 before Dorn replies. DORN.BCS can also set 3 on Dorn's death, so dialogue is not guaranteed."},
            {"多恩在狀態 76 回應 109 寫 5。","Dorn sets 5 in state 76, reply 109."},
            {"狀態 6 查 4，可接認輸對話。DORN.BCS 在莎兒－蒂爾死亡時也能寫 4，不能保證對話發生。","State 6 checks for 4 before the concession. DORN.BCS can also set 4 on Shar-Teel's death, so dialogue is not guaranteed."},
            {"莎兒－蒂爾在狀態 6 回應 6 也寫 5。","Shar-Teel also sets 5 in state 6, reply 6."},
            {"多恩獲釋時的招募談話獨立記錄。戀愛旗標供開場和隊內對話使用。","Recruitment after release is separate from the romance flag used by the opening script and party dialogue."},
            {"多恩的開場腳本在合適條件下留下進行中的紀錄。","Dorn's opening script can start the romance when its conditions are met."},
            {"隊內談話依玩家回答寫下繼續，後續場景可據此辨識。","The player's answer continues the romance. Later scenes can check this choice."},
            {"多恩的對話有終止分支，與獲釋時的招募答覆分開。","This ends the romance independently of the recruitment decision."},
            {"等級、在隊、休息、計時及多恩任務階段共同決定何時開啟話題。答應留意塔里斯時記為 3。","Level, party status, rest, timers and Dorn's quest affect when this topic opens. Agreeing to look for Taris sets 3."},
            {"是否有多恩在隊會改變問話路線。接受尋人或進入談話的收束可到 4，後續回報仍檢查克瑞爾的生死及多恩主線。","The questions depend on Dorn's presence. Agreeing to search or reaching the final exchange can set 4. Later dialogue checks Kryll's survival and Dorn's quest."},
            {"克瑞爾死亡腳本或地區補記可寫 1，多恩用它判斷談往事與戰後對話。實際死亡用 KRYLL 代號查閱。","Kryll's death script or an area script can set 1. Check the KRYLL ID separately for the death count."},
            {"見到克瑞爾並觸發不死生物遭遇後可談到 1。戰後談背叛可寫 2；持有字條且多恩主線合適才可再談西莫昂。","The undead encounter allows the first talk. Discussing betrayal can set 2. The conversation about Simmeon also needs the note and the right quest stage."},
            {"這場決鬥與主角初遇莎兒－蒂爾時的單挑分開記錄。兩人的不同回話都能寫 5。","This duel is separate from the first fight with Shar-Teel. Either reply can set 5."},
            {"龍矛的開場腳本在條件符合時設為 1。後續對話可設成 2，拒絕或選擇別人時可寫 3。場景、隊伍、戀愛話題及其他人的條件會影響是否接續。","The opening script can set 1. Later dialogue can set 2 to continue or 3 on refusal or choosing someone else. Party, location and other romance flags still matter."},
            {"礦坑催促、凱根衝突與對多恩同行的異議各有觸發條件。","The mine deadline, the dispute with Kagain and the objection to Dorn have separate triggers."},
            {"兩人在隊且地區條件合適，腳本先設提醒標記再發起談話。","The area and both companions must qualify. The script sets a flag before the conversation."},
            {"隊伍明確選擇留下多恩時，亞斯力克的答覆寫 2。","Yeslick's answer sets 2 when the party explicitly chooses to keep Dorn."},
            {"多恩的隊中計時開啟塔里斯話題，實際問到克瑞爾和哈加爾另看塔里斯的答覆。","A party timer opens the Taris discussion. Her answers provide the clues to Kryll and Hagar."},
            {"休息、等級與在隊等條件符合時，腳本可開始話題計時。","Rest, level and party conditions can start the timer."},
            {"計時及多恩的劇情階段符合後，接續談多恩在找的人。","The timer and Dorn's quest stage determine when he discusses the search."},
            {"答應留意塔里斯的答覆才把隊中話題記到 3。","Agreeing to look for Taris sets 3."},
            {"多恩是否在隊會改變塔里斯的答覆。由此可追查克瑞爾與哈加爾。","Taris responds differently with Dorn present. Follow her clues to Kryll and Hagar."},
            {"接受尋人或收束談話可進到 4。克瑞爾的生死及多恩主線仍影響之後的回報。","Accepting the search or finishing the exchange can set 4. Further reports depend on Kryll's survival and Dorn's quest."},
            {"兩人在隊且地區條件符合時，亞斯力克先寫 1 再發起交談。玩家表態要多恩留下時可寫 2。","When both are present in the right area, Yeslick sets 1 and starts a conversation. Choosing to keep Dorn can set 2."},
            {"亞斯力克｜淹礦期限與隊內異議","Yeslick – mine deadline and party disputes"},
            {"亞斯力克對多恩同行提出異議","Yeslick objects to Dorn"},
            {"答覆需要多恩繼續同行","Choose to keep Dorn"},
            {"多恩與塔里斯｜隊中約定和港區線索","Dorn and Taris – dockside clues"},
            {"啟動多恩的隊中話題等待","Start Dorn's party timer"},
            {"隊中可談塔里斯","Discuss Taris"},
            {"答應留意塔里斯","Agree to look for Taris"},
            {"塔里斯對多恩在場的問話","Question Taris with Dorn"},
            {"走過塔里斯線索談話的收束","Finish questioning Taris"},
            {"多恩的戀愛談話開始","Dorn's romance begins"},
            {"回應多恩並繼續關係","Continue the romance"},
            {"多恩的戀愛話題收束","End the romance"},
            {"龍矛｜多恩的戀愛標記","Dorn – romance flag"},
            {"尚未開始","Not started"},
            {"戀愛對話進行中","Romance in progress"},
            {"已選擇繼續關係","Continuing the romance"},
            {"已走中止或收束分支","Romance ended"},
            {"未標記入隊或已離隊","Not joined or has left"},
            {"已標記入隊","Joined"},
            {"尚未開始等待","Waiting period not started"},
            {"已開始等待","Waiting period started"},
            {"可接續談塔里斯","Ready to discuss Taris"},
            {"已答應留意塔里斯","Agreed to look for Taris"},
            {"未記塔里斯的線索談話","No clues from Taris recorded"},
            {"多恩在隊的問話階段","Questioning with Dorn"},
            {"繼續聽塔里斯說線索","Hearing more from Taris"},
            {"請多恩談克瑞爾","Ask Dorn about Kryll"},
            {"已走線索談話的收束","Conversation concluded"},
            {"未記克瑞爾戰後旗標","Kryll aftermath not recorded"},
            {"已記克瑞爾戰後旗標","Kryll aftermath recorded"},
            {"尚未記遭遇談話","Encounter conversation not recorded"},
            {"已談克瑞爾遭遇","Discussed meeting Kryll"},
            {"已談克瑞爾戰後話題","Discussed the aftermath"},
            {"準備挑戰","Preparing to duel"},
            {"挑戰後交戰","Fighting"},
            {"多恩分支，死亡時也可寫入","Dorn's branch or death"},
            {"莎兒－蒂爾分支，死亡時也可寫入","Shar-Teel's branch or death"},
            {"兩條回話共用的結算值","Shared outcome"},
            {"蒂拉","Teera"},
            {"莎兒－蒂爾","Shar-Teel"},
            {"龍矛｜蒂拉的押金","All the Way to the Bank"},
            {"龍矛｜幫蒂拉送押金與事後回報","All the Way to the Bank – Teera"},
            {"龍矛｜塞納收到蒂拉的押金","Senna receives Teera's deposit"},
            {"龍矛｜澤爾瑪扒走送交的押金","Zelma steals the deposit"},
            {"接受送押金的委託","Accept Teera's request"},
            {"交付原本的押金","Deliver the deposit"},
            {"回報帳目已更新","Report the updated account"},
            {"押金遭澤爾瑪扒走","Zelma steals the gold"},
            {"拿自己的錢補繳","Pay with your own gold"},
            {"回報遇竊後已補繳","Repaid after theft"},
            {"回報失竊而未存入","Report the unpaid deposit"},
            {"未接送押金委託","Not accepted"},
            {"已接委託，待回報","Accepted, awaiting report"},
            {"已回報押金存入","Reported the deposit"},
            {"已回報失竊而未存入","Reported the loss without paying"},
            {"未記塞納收款","No payment recorded"},
            {"已走押金存入分支","Payment recorded"},
            {"未記押金失竊","No theft recorded"},
            {"已記押金失竊","Theft recorded"},
            {"多恩｜結伴伏擊、克瑞爾與西莫昂","Dorn – Kryll and Simmeon"},
            {"龍矛｜多恩獲釋後的同行與營地安排","Dorn – freedom and recruitment"},
            {"龍矛｜多恩的同行與戀愛對話","Dorn – romance"},
            {"多恩與莎兒－蒂爾｜決鬥","Dorn vs. Shar-Teel"},
            {"旅邸談及同行","Meet Dorn at the inn"},
            {"伏擊地區建立對手並開始過場","Ambush begins"},
            {"伏擊後多恩開始追查往事","Dorn investigates"},
            {"多恩答應入隊","Dorn agrees to join"},
            {"見到克瑞爾並與多恩討論遭遇","Encounter with Kryll"},
            {"地區處理克瑞爾戰後旗標","After the battle"},
            {"多恩談克瑞爾的背叛","Kryll's betrayal"},
            {"讀字條後轉往找西莫昂","Find Simmeon"},
            {"西莫昂的戰後對話條件成立","After facing Simmeon"},
            {"與多恩談復仇結局","Discuss revenge"},
            {"多恩獲釋後談同行","Dorn's recruitment"},
            {"營地核對多恩曾經獲釋","Check at camp"},
            {"多恩的腳本準備決鬥","Dorn prepares to duel"},
            {"莎兒－蒂爾挑戰多恩","Shar-Teel challenges Dorn"},
            {"核對多恩分支的對話條件","Check Dorn's branch"},
            {"多恩不服","Dorn protests"},
            {"核對莎兒－蒂爾分支的對話條件","Check Shar-Teel's branch"},
            {"莎兒－蒂爾認輸","Shar-Teel concedes"},
            {"多恩｜昔日同夥與復仇","Dorn – revenge"},
            {"多恩｜路途伏擊觸發","Dorn – ambush"},
            {"多恩｜入隊對話旗標","Dorn – recruitment"},
            {"多恩｜塔里斯話題","Dorn – Taris"},
            {"多恩與塔里斯｜克瑞爾與哈加爾的線索","Dorn and Taris – Kryll and Hagar"},
            {"多恩｜克瑞爾戰後劇情旗標","Dorn – after fighting Kryll"},
            {"多恩｜克瑞爾遭遇前後的交談","Dorn – the encounter with Kryll"},
            {"亞斯力克與多恩｜同行異議","Yeslick and Dorn – party conflict"},
            {"龍矛｜多恩囚禁後的交談","Dorn – after captivity"},
            {"未記赴旅邸交涉","No meeting recorded"},
            {"已談共程，等待伏擊","Waiting for the ambush"},
            {"伏擊後，追查往事","Investigating the ambush"},
            {"讀過字條，追查西莫昂","Following the note to Simmeon"},
            {"西莫昂戰後對話條件","After fighting Simmeon"},
            {"已談復仇結局","Revenge discussed"},
            {"未記伏擊觸發","Ambush not recorded"},
            {"已記伏擊觸發","Ambush recorded"},
            {"未記囚禁後的結果","No outcome recorded"},
            {"已走獲釋或招募對話","Release or recruitment recorded"},
            {"由旅邸交談前進到路上伏擊、追蹤字條及西莫昂的結尾。多恩在隊、物品、人物生死、位置和實際戰鬥各有條件。","Follow the ambush, the note and the encounter with Simmeon. Party membership, items, location and combat are checked separately."},
            {"同意入隊時寫 1，推辭或離隊分支可寫 0，重遇時也會檢查聲望。隊伍成員由存檔的隊伍名單決定。","Accepting sets 1. Refusal or leaving may clear it. Check the actual party roster and reputation separately."},
            {"多恩自囚籠獲釋、同意同行或拒絕的不同後續都可寫 1。後續營地的安排還看他生死、所在位置及隊伍狀態。","Several responses after freeing Dorn set 1. Camp placement also depends on his survival, location and party membership."},
            {"前置階段符合時，伏擊地區腳本建立對手及過場並記為 1。接續對話另查兩名對手的死亡。","The area script starts the ambush and sets 1. The next conversation checks both enemies' deaths."},
            {"蒂拉委託送款時寫 1，回報已存款寫 2，遇竊且未補存的回報寫 3。遇竊後自行補足仍可走已存款分支。","Accepting sets 1. Reporting payment sets 2, even if you replaced the stolen gold. Reporting theft without paying sets 3."},
            {"塞納對話在收取 50 金幣時寫 1。隊伍可交原款或用自己的錢補上，向蒂拉回報另有旗標。","Senna records receipt of 50 gold. The payment can come from Teera or the party. Reporting back is separate."},
            {"澤爾瑪扒竊分支扣除 50 金幣並寫 1。向塞納交金還需檢查持有金額、澤爾瑪狀態及押金是否已補上。","Zelma takes 50 gold and sets 1. Check her status, the party's gold and any replacement payment."},
            {"先看塞納是否收款，再核對向蒂拉回報的是帳目已更新、遇竊後補繳，或遇竊未存。","Check Senna's receipt, then compare Teera's responses after payment or theft."},
            {"蒂拉交給隊伍錢袋，請把押金送給塞納，再回來回報。","Teera asks you to deliver her purse to Senna and report back."},
            {"狀態 1 的給付答覆記入收款。","The payment reply in state 1 records the deposit."},
            {"狀態 7 回應 14 查委託中與塞納收款兩項。遇竊後補繳也能這樣回報，無法由這句話判斷是否遇竊。","State 7, reply 14 checks the quest and receipt. It also works after replacing stolen gold, so it cannot establish whether theft occurred."},
            {"扒竊分支扣除 50 金幣。是否補繳再查塞納的紀錄。","The theft removes 50 gold. Check Senna's receipt to see if the payment was replaced."},
            {"狀態 2 可拿隊伍的 50 金幣補繳，收款值和交原款相同。","In state 2 the party can pay 50 gold. This records the same value as delivering the original purse."},
            {"同時檢查遇竊與收款紀錄，再給出補繳的回報選項。","This reply checks both theft and payment."},
            {"此回報檢查遇竊且塞納未記收款。","This reply checks for theft and no payment to Senna."},
            {"一代可查路途伏擊、招募、追查昔日同夥、與克瑞爾交涉及和莎兒－蒂爾決鬥。龍矛另有重遇與戀愛旗標。","Check the ambush, recruitment, Kryll and the duel with Shar-Teel. Siege of Dragonspear tracks Dorn's return and romance separately."},
            {"隊伍選擇、伏擊發生與復仇結尾分開核對。克瑞爾的戰鬥和字條是追查西莫昂的線索。","Check recruitment, the ambush and revenge separately. The note after Kryll points to Simmeon."},
            {"談妥共程後等路上的伏擊，隊伍名單另由招募對話處理。","Wait for the road ambush. The recruitment dialogue handles party membership."},
            {"地區腳本查前置階段後安排伏擊，後續談話另外檢查兩名對手的死亡。","The area starts the ambush. Later dialogue checks both enemies' deaths."},
            {"多恩的腳本處理伏擊後續，進到追蹤昔日同夥的階段。","After the ambush, Dorn's script starts the search for his former companions."},
            {"入隊答覆留下旗標。推辭或離隊可清回 0，重遇仍受聲望等條件影響。","Acceptance sets the flag. Refusal or leaving may clear it. Check reputation before meeting again."},
            {"克瑞爾的不死生物遭遇使多恩可以談及往事。","Kryll's undead encounter lets Dorn discuss his past."},
            {"克瑞爾戰後可由地區腳本補記。人物是否死過須查 KRYLL 的獨立死亡紀錄。","The area may record the aftermath. Check KRYLL's death count separately."},
            {"戰後的談話把遭遇對話推到 2。","The post-battle dialogue advances this conversation to 2."},
            {"隊伍持字條且多恩主線條件符合，對話可轉向西莫昂。","With the note and the right quest stage, Dorn can discuss Simmeon."},
            {"多恩腳本建立戰後對話條件。實際人物死亡和場面仍另查。","Dorn's script prepares the conversation. Check the deaths and scene separately."},
            {"對話把復仇進度記到結尾。","The conversation records the end of Dorn's revenge."},
            {"多恩獲釋後不同的邀請答覆可共用紀錄，聯軍營地會再按所在位置與隊伍安排他。","Several answers after freeing Dorn share one value. The camp also checks his location and party membership."},
            {"獲釋後同意或拒絕同行的數個答覆可寫同值。","Recruitment and refusal can both set this value."},
            {"聯軍營地讀取這筆交談紀錄，還查多恩生死、位置與隊伍。","The camp checks the conversation, Dorn's survival, his location and the party."},
        };

        internal static string StoryTitle(string original)
        {
            string translation;
            return story.TryGetValue(original,out translation) ? translation : original;
        }
        internal static bool Matches(string original,string query)
        {
            return original!=null && (original.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0 ||
                StoryTitle(original).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0);
        }
        // Only format the index's own labels and instructions. Leave identifiers, arguments and TLK text intact.
        internal string Evidence(string text)
        {
            if(!English || String.IsNullOrEmpty(text)) return text;
            string translated=Text(text);
            if(translated!=text) return translated;
            // Dialogue references can append the original function name to an instruction.
            int function=text.LastIndexOf('（');
            if(function>0 && function+1<text.Length && text[function+1]<128 && text.EndsWith("）",StringComparison.Ordinal))
                return Evidence(text.Substring(0,function))+" ("+text.Substring(function+1,text.Length-function-2)+")";
            if(text.StartsWith("左 ",StringComparison.Ordinal) && text.Contains(Environment.NewLine+"右 "))
            {
                var sides=text.Split(new[]{Environment.NewLine+"右 "},StringSplitOptions.None);
                return "Left "+Text(sides[0].Substring(2))+Environment.NewLine+"Right "+Text(sides[1]);
            }
            if(text.StartsWith("狀態 ",StringComparison.Ordinal))
                return text.Replace("狀態 ","State ").Replace("無回應","No reply").Replace("回應 ","Reply ").Replace("台詞 #","Line #");
            if(text.StartsWith("檢查「",StringComparison.Ordinal))
                return text.Replace("檢查「","Check death record for ").Replace("」的死亡紀錄","").Replace("，對結果取否定"," (negated)");
            if(text.Contains("另須在遊戲中核對") || text.Contains("未解析的判斷") || text.Contains("部分判斷、物品參數"))
                return text.Replace("狀態","State ").Replace("回應","Reply ")
                    .Replace("另有未解析的判斷。","also has unparsed checks. ")
                    .Replace("另須在遊戲中核對","Verify in game ").Replace("隊伍未持有 ","Party lacks ").Replace("隊伍持有 ","Party has ")
                    .Replace("擇一〔","any of [").Replace(" 或 "," or ").Replace("〕","]")
                    .Replace("未判明指令 #","Unknown instruction #")
                    .Replace("部分判斷、物品參數或擇一範圍未判明，請核對原始條件。","Some checks, items or alternatives are unclear. Verify the source.")
                    .Replace("；",", ").Replace("。",". ");
            if(text.StartsWith("當 ",StringComparison.Ordinal))
            {
                const string gate=" = 0 時，";
                int at=text.IndexOf(gate,StringComparison.Ordinal);
                if(at>0) return "If "+text.Substring(2,at-2)+" = 0, "+Evidence(text.Substring(at+gate.Length));
            }
            if(text.StartsWith("增減 ",StringComparison.Ordinal) && text.EndsWith(" 並將本值設為 1",StringComparison.Ordinal))
                return "Adjust "+text.Substring(3).Replace(" 並將本值設為 1"," and set this value to 1");
            if(text.StartsWith("讀取 ",StringComparison.Ordinal) && text.Contains(" 的當前值並加到 "))
                return "Read "+text.Substring(3).Replace(" 的當前值並加到 ","'s value and add it to ");
            if(text.Contains(" 加上 ") && text.EndsWith(" 的當前值",StringComparison.Ordinal))
                return text.Replace(" 加上 "," plus ").Replace(" 的當前值","'s value");
            if(text.StartsWith("隨機擲骰",StringComparison.Ordinal))
                return text.Replace("隨機擲骰","Roll ").Replace("，將結果寫入本值"," and store the result here");
            if(text.StartsWith("設定隨機長度的計時器，時間參數 ",StringComparison.Ordinal))
                return text.Replace("設定隨機長度的計時器，時間參數 ","Set a random timer, duration ").Replace(" 至 "," to ");
            if(text=="檢查計時器的到期時點，對結果取否定") return "Check timer expiration (negated)";
            text=text.Replace("未辨識的參數","unknown argument");
            if(text=="調整本值，增量參數 未辨識") return "Adjust value by an unknown amount";
            foreach(var pair in evidencePrefixes)
                if(text.StartsWith(pair.Key,StringComparison.Ordinal)) return pair.Value+text.Substring(pair.Key.Length);
            return text;
        }
        static readonly Dictionary<string,string> evidencePrefixes=new Dictionary<string,string> {
            {"設定實際時間計時器，時間參數 ","Set real-time timer, time argument "},
            {"調整本值，增量參數 ","Adjust value by "},
            {"設定遊戲時間計時器，時間參數 ","Set game timer, time argument "},
            {"檢查計時器已到期，對結果取否定","Check timer expired (negated)"},
            {"檢查計時器尚未到期，對結果取否定","Check timer not expired (negated)"},
            {"腳本條件 ","Script check "},{"對話狀態條件 ","State condition "},{"對話回應條件 ","Reply condition "},
            {"判斷本值 ","Value "},{"判斷 ","Compare "},{"將本值設為 ","Set value to "},{"將本值減少 ","Decrease value by "},
            {"將本值增加 ","Increase value by "},{"狀態　","State  "},{"回應　","Reply  "}
        };
        internal string Describe(StoryRule rule,int? value)
        {
            if(!English) return rule.Describe(value);
            return !value.HasValue ? "Absent" : value+"  ·  "+Text(rule.Label(value) ?? "未對照");
        }
        string Value(StoryRule rule,GlobalVariable row,bool saved=false)
        {
            if(row==null) return "Absent";
            if(row.ReadOnlyReason!=null) return "Unreadable: "+Message(row.ReadOnlyReason);
            if(!saved && !row.Value.HasValue && row.Changed) return "Pending deletion";
            return Describe(rule,saved ? row.Original : row.Value);
        }
        internal string Compare(StoryRule rule,GlobalVariables local,GlobalVariables other,GlobalVariables draft=null)
        {
            if(!English) return StoryValues.Compare(rule,local,other,draft);
            var row=local.Find(rule.Key);
            return "Saved: "+Value(rule,row,true)+"\r\nDraft: "+Value(rule,draft==null ? row : draft.Find(rule.Key))+
                "\r\nCompare: "+(other==null ? "None selected" : Value(rule,other.Find(rule.Key)));
        }
        internal string Draft(StoryRule rule,GlobalVariable row)
        {
            return English ? Value(rule,row) : StoryValues.Describe(rule,row);
        }
    }
}
