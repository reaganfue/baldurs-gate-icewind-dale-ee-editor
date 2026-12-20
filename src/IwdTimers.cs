using System;
using System.Globalization;
using System.Linq;

namespace ThreeRealms
{
    internal static class IwdTimers
    {
        private const string Llew = "DDIRTYLL", Nym = "DNYM";
        private const string LlewStage = "LLEW_SHIELD", LlewTimer = "LLEW_TIMER";
        private const string NymStage = "NYM_SHIELD", NymTimer = "NYM_TIMER";
        private const long TicksPerSavedTimeUnit = 15;

        internal static string Review(SaveData save, WorldReferences index, string key, bool en)
        {
            bool verified;
            return Review(save,index,key,en,out verified);
        }

        internal static string Review(SaveData save, WorldReferences index, string key, bool en, out bool verified)
        {
            verified = false;
            bool nym = key == NymStage || key == NymTimer;
            if (!nym && key != LlewStage && key != LlewTimer) return "";

            string stageKey = nym ? NymStage : LlewStage;
            string timerKey = nym ? NymTimer : LlewTimer;
            int? stage = Value(save, stageKey), deadline = Value(save, timerKey);
            // GemRB expands the GAM header's game time to game-clock ticks.
            // IWDEE save copies 4.cloud and 8.cloud corroborate this scale for Llew_Timer.
            long clock = save.SavedGameTime * TicksPerSavedTimeUnit;
            string actor = nym ? (en ? "Nym" : "尼姆") : (en ? "Dirty Llew" : "下流盧");
            string title = actor + (nym ? (en ? " · shield enchantment" : "　盾牌附魔") :
                (en ? " · rhino beetle shield" : "　犀甲蟲盾")) + "　" + (nym ? Nym : Llew) + ".DLG\r\n";
            string values = stageKey + "=" + Display(stage, en) + "　" + timerKey +
                (en ? " (ticks) = " : "（刻度）= ") + Display(deadline, en) +
                (en ? "　Saved game time (ticks) = " : "　存檔遊戲時間（刻度）= ") + clock.ToString(CultureInfo.InvariantCulture) + "\r\n";

            if (index == null || !(nym ? NymRoutes(index) : LlewRoutes(index)))
                return title + values + (en ?
                    "Unknown. The local dialogue does not confirm the original timer route. Check the installed dialogue before following the standard guide." :
                    "無法判定。本機對話未能確認原版的計時路線。請先查安裝版本的對話，再參考原版攻略。");
            verified = true;
            if (stage == 2 && save.Globals.Find(stageKey).Original != 2)
                return title + values + (en ?
                    "Draft stage 2 previews the collection step. The save does not confirm receipt." :
                    "草稿階段 2 預覽領盾步驟。存檔尚未證實領取。");
            if (stage == 2)
                return title + values + (en ?
                    "Shield collection is recorded. Check the party's inventory and containers." :
                    "已記錄領取盾牌。可查隊伍的背包與容器。");
            if (!stage.HasValue)
                return title + values + (en ?
                    "Unknown. A missing or unreadable commission stage prevents confirmation. Check the current save." :
                    "無法判定。委託階段缺失或無法讀取，請核對目前的存檔。");
            if (stage == 0)
                return title + values + (nym ? (en ?
                    "At this stage no commission is recorded. The offer requires the original shield on a repeat visit." :
                    "此階段未記錄委託。須持原盾並且曾與尼姆交談，才有附魔報價。") : (en ?
                    "At this stage no commission is recorded. Bring a rhino beetle shell and ask Dirty Llew for a quote." :
                    "此階段未記錄委託。帶著犀甲蟲殼向下流盧詢價。"));
            if (stage != 1)
                return title + values + (en ?
                    "Unknown. An unrecognized commission stage prevents confirmation. Check this commission in game." :
                    "無法判定。委託階段無法辨識。請在遊戲中查核這筆委託。");
            if (!deadline.HasValue)
                return title + values + (en ?
                    "Unknown. A missing or unreadable timer prevents a deadline check. Check the commission in game." :
                    "無法判定。計時器缺失或無法讀取，請在遊戲中查核委託。");
            if (deadline <= 0)
                return title + values + (en ?
                    "Unknown. This stage has an invalid timer. Check this commission in game." :
                    "無法判定。這個階段的計時器數值無效。請在遊戲中查核這筆委託。");

            if (clock == 0 || clock > Int32.MaxValue)
                return title + values + (en ?
                    "Unknown. The saved game clock cannot be compared with this timer. Check this commission in game." :
                    "無法判定。存檔的遊戲時間無法比較。請在遊戲中查核這筆委託。");
            if (clock < deadline)
                return title + values + (en ?
                    "The commission is still waiting. " + (deadline.Value-clock) + " ticks remain. Let game time advance past the boundary." :
                    "這筆委託仍在等待，距離到期還有 " + (deadline.Value-clock) + " 刻度。請讓遊戲時間推進到期限之後。");
            if (clock == deadline)
                return title + values + (en ?
                    "The saved time is at the timer boundary. Let a little game time pass, then check the dialogue with " + actor + "." :
                    "存檔時間正好在到期界線。讓遊戲內時間再推進一些，然後查看" + actor + "的對話。");

            return title + values + (nym ? (en ?
                "The saved time has passed the timer threshold. Only the replies at S19/R67–69 give the enchanted shield. Opening the shop at S18/R64 does not." :
                "存檔時間已超過計時門檻。須選擇 S19/R67–69 的回應才會領回附魔盾。S18/R64 只會開啟商店。") : (en ?
                "The saved time has passed the timer threshold. Ask Dirty Llew whether the shield is ready (S0/R1, S1/R8, S2/R15 or S29–31/R87,92,97)." :
                "存檔時間已超過計時門檻。向下流盧詢問盾牌是否完成（S0/R1、S1/R8、S2/R15 或 S29–31/R87、92、97）。"));
        }

        private static int? Value(SaveData save, string key)
        {
            var slot = save.Globals.Find(key);
            return slot == null || slot.ReadOnlyReason != null ? null : slot.Value;
        }

        private static string Display(int? value, bool en)
        {
            return value.HasValue ? value.Value.ToString(CultureInfo.InvariantCulture) : (en ? "Unknown" : "無法判定");
        }

        private static bool DlgText(string actual, string expected, bool present)
        {
            return expected.Length == 0 ? !present : present && SameScript(actual, expected);
        }

        private static bool SameScript(string actual, string expected)
        {
            return actual != null && String.Equals(actual.Replace("\r\n", "\n").Trim(), expected, StringComparison.OrdinalIgnoreCase);
        }

        private static bool Route(WorldReferences index, string file, int state, int reply, int next,
            string opening, string response, string action)
        {
            return index.DialogueState(file + ".DLG", state).Any(r => r.Transition == reply && r.HasReply &&
                r.NextState == next && (next < 0 ? r.Ends : String.Equals(r.NextDialog, file, StringComparison.OrdinalIgnoreCase)) &&
                DlgText(r.StateTest, opening, r.HasStateTrigger) && DlgText(r.ReplyTest, response, r.HasReplyTrigger) &&
                DlgText(r.ActionText, action, r.HasAction));
        }

        internal static bool LlewRoutes(WorldReferences index)
        {
            const string collect = "!GlobalTimerNotExpired(\"Llew_Timer\",\"GLOBAL\")\nGlobal(\"Llew_Shield\",\"GLOBAL\",1)";
            const string grant = "SetGlobal(\"Llew_Shield\",\"GLOBAL\",2)\nGiveItemCreate(\"BeetShld\",LastTalkedToBy,1,1,1)";
            const string commission = ")\nTakePartyItem(\"HideBee\")\nSetGlobalTimer(\"Llew_Timer\",\"GLOBAL\",THREE_DAYS)\nSetGlobal(\"Llew_Shield\",\"GLOBAL\",1)";
            const string female = "Gender(LastTalkedToBy,FEMALE)\n";
            const string male = "Gender(LastTalkedToBy,MALE)";
            const string low = female + "CheckStatLT(LastTalkedToBy,16,CHR)";
            const string high = female + "CheckStatGT(LastTalkedToBy,15,CHR)";
            const string offer = "GlobalLT(\"Llew_Shield\",\"GLOBAL\",1)\nPartyHasItem(\"HideBee\")";
            return Route(index, Llew, 0, 0, 9, male, offer, "") &&
                Route(index, Llew, 1, 7, 10, low, offer, "") &&
                Route(index, Llew, 2, 14, 11, high, offer, "") &&
                Route(index, Llew, 29, 86, 9, "", offer, "") &&
                Route(index, Llew, 30, 91, 10, "", offer, "") &&
                Route(index, Llew, 31, 96, 11, "", offer, "") &&
                Route(index, Llew, 0, 1, 18, male, collect, grant) &&
                Route(index, Llew, 1, 8, 19, low, collect, grant) &&
                Route(index, Llew, 2, 15, 20, high, collect, grant) &&
                Route(index, Llew, 29, 87, 18, "", collect, grant) &&
                Route(index, Llew, 30, 92, 19, "", collect, grant) &&
                Route(index, Llew, 31, 97, 20, "", collect, grant) &&
                Route(index, Llew, 9, 30, 12, "", "PartyGoldGT(9999)", "TakePartyGold(10000" + commission) &&
                Route(index, Llew, 10, 35, 13, "", "PartyGoldGT(8999)", "TakePartyGold(9000" + commission) &&
                Route(index, Llew, 11, 40, 14, "", "PartyGoldGT(4999)", "TakePartyGold(5000" + commission);
        }

        internal static bool NymRoutes(WorldReferences index)
        {
            const string active = "NumTimesTalkedToGT(0)\nGlobal(\"Nym_Shield\",\"GLOBAL\",1)\n";
            const string wait = active + "!GlobalTimerExpired(\"Nym_Timer\",\"GLOBAL\")";
            const string collect = active + "!GlobalTimerNotExpired(\"Nym_Timer\",\"GLOBAL\")";
            const string grant = "GiveItemCreate(\"NymShld\",LastTalkedToBy,1,1,1)\nSetGlobal(\"Nym_Shield\",\"GLOBAL\",2)";
            const string store = "StartStore(\"LDD_Nym\",LastTalkedToBy)";
            const string start = "SetGlobal(\"Nym_Shield\",\"GLOBAL\",1)\nSetGlobalTimer(\"Nym_Timer\",\"GLOBAL\",THREE_DAYS)";
            const string take = ")\nTakePartyItem(\"BeetShld\")\n";
            return Route(index, Nym, 11, 42, 12,
                "NumTimesTalkedToGT(0)\nPartyHasItem(\"BeetShld\")\nGlobalLT(\"Nym_Shield\",\"GLOBAL\",1)", "", "") &&
                Route(index, Nym, 12, 46, 13, "", "PartyGoldGT(29999)", "TakePartyGold(30000" + take + start) &&
                Route(index, Nym, 12, 48, 14, "", "", "") &&
                Route(index, Nym, 14, 52, 15, "", "PartyGoldGT(32999)", "TakePartyGold(33000" + take +
                    "GiveItemCreate(\"NymDagg\",LastTalkedToBy,1,1,1)\n" + start) &&
                Route(index, Nym, 14, 54, 16, "", "", "") &&
                Route(index, Nym, 16, 58, 13, "", "PartyGoldGT(27999)", "TakePartyGold(28000" + take + start) &&
                Route(index, Nym, 18, 64, -1, wait, "", store) &&
                Route(index, Nym, 18, 65, 9, wait, "", "") &&
                Route(index, Nym, 18, 66, 5, wait, "", "") &&
                Route(index, Nym, 19, 67, -1, collect, "", grant + "\n" + store) &&
                Route(index, Nym, 19, 68, 9, collect, "", grant) &&
                Route(index, Nym, 19, 69, 5, collect, "", grant);
        }
    }
}
