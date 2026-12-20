using System;
using System.IO;
using System.Linq;

namespace ThreeRealms
{
    internal static class IwdTimerChecks
    {
        private static int failures;

        private static void Check(bool ok, string message)
        {
            Console.WriteLine((ok ? "PASS " : "FAIL ") + message);
            if (!ok) failures++;
        }

        private static string Review(SaveData save, WorldReferences index, string key, bool en)
        {
            return IwdTimers.Review(save,index,key,en);
        }

        private static void Both(SaveData save, WorldReferences index, string key, string en, string zh, string message)
        {
            string english = Review(save, index, key, true);
            string chinese = Review(save, index, key, false);
            Check(english.Contains(en) && chinese.Contains(zh),
                message + (english.Contains(en) && chinese.Contains(zh) ? "" : "\n" + english + "\n" + chinese));
        }

        static int Main(string[] args)
        {
            if (args.Length < 2 || args.Length > 3)
            {
                Console.Error.WriteLine("IwdTimerChecks <IWDEE install> <R47slots directory> [changed-dialogue root]");
                return 2;
            }
            var index = WorldReferences.Load(args[0], "en_US");
            var baseline = Slot.ReadGam(Path.Combine(args[1], "4.cloud"));
            SaveData.PutUInt32(baseline, 0x08, 200000);
            foreach (var prefix in new[] { "LLEW", "NYM" })
            {
                var save = SaveData.Parse(baseline);
                string stage = prefix + "_SHIELD", timer = prefix + "_TIMER";
                save.Globals.Set(stage, 1);
                save.Globals.Set(timer, 3000001);
                var before = save.Bytes;
                Both(save, index, stage, "still waiting", "仍在等待", prefix + " before deadline, with raw timer one tick ahead");
                Check(before.SequenceEqual(save.Bytes), prefix + " review leaves draft bytes untouched");
                Check(Review(save, index, stage, true) == Review(save, index, timer, true), prefix + " aliases show identical text");
                save.Globals.Set(timer, 3000000);
                Both(save, index, stage, "at the timer boundary", "正好在到期界線", prefix + " exact boundary");
                Both(save, index, stage, "Saved game time (ticks) = 3000000", "存檔遊戲時間（刻度）= 3000000",
                    prefix + " displays the clock in the same ticks as the deadline");
                save.Globals.Set(timer, 2999999);
                Both(save, index, stage, "passed the timer threshold", "已超過計時門檻", prefix + " just past deadline");
                if (prefix == "NYM")
                    Both(save, index, stage, "S19/R67", "S19/R67", "Nym gives the shield only on a reply");
                else
                    Both(save, index, stage, "S0/R1", "S0/R1", "Dirty Llew collection includes the first dialogue branch");
                save.Globals.Remove(timer);
                Both(save, index, stage, "missing or unreadable timer", "計時器缺失或無法讀取", prefix + " missing timer");
                save.Globals.Set(timer, 0);
                Both(save, index, stage, "invalid timer", "計時器數值無效", prefix + " zero timer");
                save.Globals.Set(timer, -1);
                Both(save, index, stage, "invalid timer", "計時器數值無效", prefix + " negative timer");
                save.Globals.Set(stage, 2);
                Both(save, index, stage, "Draft stage 2", "草稿階段 2", prefix + " preview cannot confirm collection");
                Check(!Review(save,index,stage,true).Contains("collection is recorded") &&
                    !Review(save,index,stage,false).Contains("已記錄領取"),prefix+" no collection verdict in a draft");
                Both(SaveData.Parse(save.Bytes), index, stage, "collection is recorded", "已記錄領取", prefix + " collection takes priority over stale or invalid timer");
                save.Globals.Set(stage, -1);
                Both(save, index, stage, "unrecognized commission stage", "委託階段無法辨識", prefix + " negative stage");
                save.Globals.Remove(stage);
                Both(save, index, stage, "missing or unreadable commission stage", "委託階段缺失或無法讀取", prefix + " missing stage");
                save.Globals.Set(stage, 0);
                Both(save, index, stage, "no commission is recorded", "未記錄委託", prefix + " explicit zero commission stage");
                save.Globals.Set(stage, 1);
                save.Globals.Set(timer, 3000000);
                save.Globals.Find(timer).ReadOnlyReason = "ambiguous";
                Both(save, index, stage, "missing or unreadable timer", "計時器缺失或無法讀取", prefix + " ambiguous or unsupported GLOBAL");
                Both(save, null, stage, "local dialogue", "本機對話", prefix + " source index absent");

                if (args.Length == 3)
                {
                    var changed = WorldReferences.Load(args[2], "en_US");
                    string file = prefix == "LLEW" ? "DDIRTYLL.DLG" : "DNYM.DLG";
                    int state = prefix == "LLEW" ? 29 : 19;
                    Check(changed.DialogueState(file, state).Length > 0, prefix + " changed dialogue is still indexable");
                    save.Globals.Find(timer).ReadOnlyReason = null;
                    save.Globals.Set(timer, 2999999);
                    Both(save, changed, stage, "local dialogue", "本機對話", prefix + " changed source cannot confirm collection");
                    Check(!Review(save, changed, stage, true).Contains("passed the timer threshold"), prefix + " changed source gives no positive verdict");
                }
            }

            var invalidClock = (byte[])baseline.Clone();
            SaveData.PutUInt32(invalidClock, 0x08, UInt32.MaxValue);
            var damaged = SaveData.Parse(invalidClock);
            Both(damaged, index, "LLEW_SHIELD", "game clock cannot be compared", "遊戲時間無法比較", "clock value outside positive signed timer range");
            SaveData.PutUInt32(invalidClock, 0x08, 0);
            Both(SaveData.Parse(invalidClock), index, "LLEW_SHIELD", "game clock cannot be compared", "遊戲時間無法比較", "zero clock with active commission");

            foreach (var file in Directory.EnumerateFiles(args[1], "*.cloud").OrderBy(f => f))
            {
                var raw = Slot.ReadGam(file);
                var save = SaveData.Parse(raw);
                var existing = save.Globals.Find("LLEW_TIMER");
                if (Path.GetFileName(file) == "4.cloud" || Path.GetFileName(file) == "8.cloud")
                {
                    Check(existing != null && existing.Value == 3515758, Path.GetFileName(file) + " contains natural Llew timer");
                    Both(save, index, "LLEW_TIMER", "still waiting", "仍在等待", Path.GetFileName(file) + " natural active Llew commission");
                }
                else
                    Check(existing == null, Path.GetFileName(file) + " natural counterpart without Llew timer");
                Check(save.Globals.Find("NYM_TIMER") == null, Path.GetFileName(file) + " no natural Nym deadline");
                Check(raw.SequenceEqual(save.Bytes) && raw.SequenceEqual(Slot.ReadGam(file)), Path.GetFileName(file) + " unchanged GAM");
            }

            Check(Review(SaveData.Parse(baseline), index, "CARAVAN_QUEST", true) == "", "unrelated keys defer to existing rules");
            return failures == 0 ? 0 : 1;
        }
    }
}
