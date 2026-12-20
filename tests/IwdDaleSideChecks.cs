using System;
using System.IO;
using System.Linq;

namespace ThreeRealms
{
    internal static class IwdDaleSideChecks
    {
        static readonly UiLanguage English = new UiLanguage("en");

        static void Need(bool ok, string message)
        {
            if (!ok) throw new InvalidDataException(message);
        }

        static QuestFlow Path(string key)
        {
            var flow = QuestFlow.For("IWDEE").SingleOrDefault(f => f.Steps.Any(s => s.Key == key));
            Need(flow != null, "Missing main-campaign side route: " + key);
            Need(flow.Book == QuestBook.Main, key + " is in the wrong campaign");
            return flow;
        }

        static QuestStep Step(QuestFlow flow, string key, int value, string source, int parent)
        {
            var step = flow.Steps.SingleOrDefault(s => s.Key == key && s.Value == value && s.Source == source);
            Need(step != null && step.Parent == parent, "Missing or mislinked step: " + key + " = " + value);
            var rule = StoryCatalog.Story("IWDEE").Single(r => r.Key == key);
            Need(rule.GuideOnly && rule.Choices.Any(c => c.Value == value), "Invalid guide stage: " + key);
            return step;
        }

        static void Hint(QuestStep step, string zh, string en)
        {
            Need(step.Note.Contains(zh) && English.Text(step.Note).Contains(en),
                "Missing bilingual action for " + step.Key + " = " + step.Value);
        }

        static void Person(string script, string dialogue, string key)
        {
            Need(NpcPortrait.For("IWDEE").Any(p => p.Script == script && p.Dialogue == dialogue && p.Keys.Contains(key)),
                "Missing portrait or connection: " + script + " / " + dialogue + " / " + key);
        }

        static void Writer(WorldReferences index, string key, int value, string source, int reply)
        {
            Need(BranchEvidence.ForValue(index, key, value, true).Any(e => e.Source == source &&
                (reply < 0 ? !e.Dialogue : e.Dialogue && e.Route.Transition == reply)),
                "Missing installation writer: " + key + " = " + value + " / " + source + " / " + reply);
        }

        static void Eidan(WorldReferences index)
        {
            var flow = Path("Aldwin_Eidan");
            Hint(Step(flow, "Aldwin_Story", 1, "DAMELIA.DLG", 0), "樓上", "upstairs");
            Hint(Step(flow, "Aldwin_Eidan", 1, "DALDWIN.DLG", 1), "免費", "free");
            Hint(Step(flow, "Aldwin_Eidan", 2, "DALDWIN.DLG", 1), "長老", "elders");
            Person("ALDWIN", "DALDWIN.DLG", "Aldwin_Eidan");
            Writer(index, "Aldwin_Eidan", 1, "DALDWIN.DLG", 97);
            Writer(index, "Aldwin_Eidan", 2, "DALDWIN.DLG", 96);
        }

        static void Kaylessa(WorldReferences index)
        {
            var flow = Path("KaylessaQuest");
            Hint(Step(flow, "KaylessaQuest", 1, "DKAYLESS.DLG", 0), "上層", "upper");
            Hint(Step(flow, "K_Done", 1, "DKAYLESS.DLG", 1), "零件", "piece");
            Person("KAYLESSA", "DKAYLESS.DLG", "K_Done");
            Writer(index, "K_Done", 1, "DKAYLESS.DLG", 24);
            Writer(index, "K_Done", 1, "DKAYLESS.DLG", 30);
        }

        static void Voice(WorldReferences index)
        {
            var flow = Path("Voice_Quest");
            Hint(Step(flow, "Voice_Quest", 1, "DNYM.DLG", 0), "哈肯", "Harken");
            Hint(Step(flow, "Harken_Quest", 1, "DHARKEN.DLG", 0), "尼姆", "Nym");
            Hint(Step(flow, "Voice_Quest", 2, "DVOICEDA.DLG", 3), "遺骨", "bones");
            Hint(Step(flow, "Voice_Quest", 3, "DCALLIAN.DLG", 5), "安葬", "burial");
            Hint(Step(flow, "Voice_Quest", 100, "lddurd01.BCS", 0), "神像", "idol");
            Person("VOICE", "DVOICEDA.DLG", "Voice_Quest");
            Person("CALLIANA", "DCALLIAN.DLG", "Voice_Quest");
            Writer(index, "Voice_Quest", 2, "DVOICEDA.DLG", 4);
            Writer(index, "Voice_Quest", 3, "DCALLIAN.DLG", 37);
            Writer(index, "Voice_Quest", 3, "DCALLIAN.DLG", 40);
            Writer(index, "Voice_Quest", 100, "lddurd01.BCS", -1);
            var route = index.DialogueState("DVOICEDA.DLG", 1).Single(r => r.Transition == 4);
            Need(route.ReplyConditions.Any(c => c.Name == "Voice_Quest" && c.Instruction.RequiresValue &&
                    c.Instruction.Value == 1) &&
                route.ReplyConditions.Any(c => c.Name == "Harken_Quest" && c.Instruction.RequiresValue &&
                    c.Instruction.Value == 1), "The Voice's reply needs both prerequisites");
        }

        static void Shield(WorldReferences index)
        {
            var flow = Path("Nym_Shield");
            Hint(Step(flow, "Llew_Shield", 1, "DDIRTYLL.DLG", 0), "三天", "three days");
            Hint(Step(flow, "Llew_Shield", 2, "DDIRTYLL.DLG", 1), "尼姆", "Nym");
            Hint(Step(flow, "Nym_Shield", 1, "DNYM.DLG", 2), "三天", "three days");
            Hint(Step(flow, "Nym_Shield", 2, "DNYM.DLG", 3), "+2", "+2");
            Person("DIRTLLEW", "DDIRTYLL.DLG", "Llew_Shield");
            Person("NYM", "DNYM.DLG", "Nym_Shield");
            foreach (int reply in new[] {46, 52, 58})
                Writer(index, "Nym_Shield", 1, "DNYM.DLG", reply);
            foreach (int reply in new[] {67, 68, 69})
                Writer(index, "Nym_Shield", 2, "DNYM.DLG", reply);
        }

        static int Main(string[] args)
        {
            var index = WorldReferences.Load(args[0], "en_US");
            Need(!index.Incomplete, "Incomplete IWDEE index");
            int failures = 0;
            foreach (Action<WorldReferences> check in new Action<WorldReferences>[] { Eidan, Kaylessa, Voice, Shield })
            {
                try
                {
                    check(index);
                    Console.WriteLine("PASS " + check.Method.Name);
                }
                catch (Exception error)
                {
                    Console.Error.WriteLine("FAIL " + check.Method.Name + " " + error.Message);
                    failures++;
                }
            }
            return failures == 0 ? 0 : 1;
        }
    }
}
