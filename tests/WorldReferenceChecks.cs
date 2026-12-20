using System;
using System.IO;
using System.Linq;
using System.Text;

namespace ThreeRealms
{
    internal static class WorldReferenceChecks
    {
        private static void Expect(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        private static byte[] Script(string name, int opcode = 16399, long value = 0, long flags = 0,
            string second = "", bool inCondition = true)
        {
            string trigger = Trigger(name, opcode, value, flags, second);
            return Encoding.ASCII.GetBytes("SC\nCR\nCO\n" + (inCondition ? trigger : "") + "CO\nRS\n" +
                (inCondition ? "" : trigger) + "RS\nCR\nSC\n");
        }

        private static string Trigger(string name, int opcode = 16399, long value = 0, long flags = 0, string second = "")
        {
            return "TR\n" + opcode + " " + value + " " + flags + " 0 0 \"" + name +
                "\" \"" + second + "\" OB\n0 0 0 0 0 0 0 0 0 0 0 0 \"\"OB\nTR\n";
        }

        private static byte[] ActionScript(string name, int action=30,string numbers="1 0 0 0 0")
        {
            return Encoding.ASCII.GetBytes("SC\r\nCR\nCO\nCO\nRS\nRE\n100" + Action(name, action, numbers) + "RE\nRS\nCR\nSC\n");
        }

        private static string Action(string name, int opcode = 30, string numbers = "1 0 0 0 0", string second = "")
        {
            const string obj = "0 0 0 0 0 0 0 0 0 0 0 0 \"\"OB\n";
            return "AC\n" + opcode + "OB\n" + obj + "OB\n" + obj + "OB\n" + obj +
                numbers + "\"" + name + "\" \"" + second + "\" AC\n";
        }

        private static string Rule(string triggers, string responses)
        {
            return "CR\nCO\n" + triggers + "CO\nRS\n" + responses + "RS\nCR\n";
        }

        private static string Response(string actions, int weight = 100)
        {
            return "RE\n" + weight + actions + "RE\n";
        }

        private static byte[] Dialogue(string script, bool invalidSize = false, int table = 0)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(script);
            using (var data = new MemoryStream())
            using (var writer = new BinaryWriter(data))
            {
                writer.Write(Encoding.ASCII.GetBytes("DLG V1.0"));
                foreach (uint field in new uint[] { 0, 52, 0, 52,
                    52, table == 0 ? 1u : 0u, 52, table == 1 ? 1u : 0u, 52, table == 2 ? 1u : 0u, 0, 60,
                    invalidSize ? (uint)bytes.Length + 1 : (uint)bytes.Length }) writer.Write(field);
                writer.Write(bytes);
                return data.ToArray();
            }
        }

        private static byte[] DialogueTables(params string[][] tables)
        {
            return DialogueTables(new int[0][], new int[0][], tables);
        }

        private static byte[] DialogueTables(int[][] states, int[][] transitions, params string[][] tables)
        {
            int transitionOffset = 52 + states.Length * 16;
            int tableOffset = transitionOffset + transitions.Length * 32;
            int textOffset = tableOffset + tables.Sum(table => table.Length) * 8;
            var offsets = new System.Collections.Generic.Dictionary<string, int>();
            using (var text = new MemoryStream())
            using (var data = new MemoryStream())
            using (var writer = new BinaryWriter(data))
            {
                writer.Write(Encoding.ASCII.GetBytes("DLG V1.0"));
                foreach (int field in new[] { states.Length, 52, transitions.Length, transitionOffset }) writer.Write(field);
                foreach (var table in tables)
                {
                    writer.Write(tableOffset);
                    writer.Write(table.Length);
                    tableOffset += table.Length * 8;
                }
                writer.Write(0);
                foreach (int field in states.SelectMany(state => state)) writer.Write(field);
                foreach (int field in transitions.SelectMany(transition => transition)) writer.Write(field);
                foreach (string row in tables.SelectMany(table => table))
                {
                    byte[] bytes = Encoding.ASCII.GetBytes(row);
                    int offset;
                    if (!offsets.TryGetValue(row, out offset))
                    {
                        offset = textOffset + (int)text.Length;
                        offsets.Add(row, offset);
                        text.Write(bytes, 0, bytes.Length);
                    }
                    writer.Write(offset);
                    writer.Write(bytes.Length);
                }
                writer.Write(text.ToArray());
                return data.ToArray();
            }
        }

        private static void Archives(string root, byte[] archivedDialogue = null,string dialogueName="Speech")
        {
            byte[] script = Script("GLOBALOldCopy");
            byte[] dialog = archivedDialogue ?? Dialogue("Global(\"CaseKey\",\"GLOBAL\",1)\n" +
                "Global(\"LocalKey\",\"LOCALS\",1)\n// Global(\"CommentKey\",\"GLOBAL\",1)\n" +
                "DisplayStringHead(Myself,\"Global(\\\"QuotedKey\\\",\\\"GLOBAL\\\",1)\")\n" +
                "SetGlobalTimer(\"TimerKey\", \"global\", 30)\n" +
                "SetGlobalTimer(\"SymbolicTimer\",\"GLOBAL\",ONE_DAY)\n" +
                "SetGlobalRandom(\"RandomKey\",\"GLOBAL\",2,6)\n" +
                "SetGlobalRandom(\"RandomKey\",\"GLOBAL\",5,20)\n" +
                "SetGlobalRandomPlus(\"RandomPlus\",\"GLOBAL\",1,12,-3)\n" +
                "SetGlobalTimerRandom(\"RandomTime\",\"GLOBAL\",ONE_DAY,TWO_DAYS)\n" +
                "TakeObjectGoldGlobal(\"GoldKey\",\"GLOBAL\",Myself)\n" +
                "IncrementGlobal(\"Counter\",\"GLOBAL\",-4)\n" +
                "!/* 判斷取反 */GlobalLT(\"NotLess\",\"GLOBAL\",-3)\n" +
                "GlobalsEqual(\"GlobalLeft\",\"Right\")\n" +
                "IncrementGlobalOnce(\"Guard\",\"LOCALS\",\"CountOnce\",\"GLOBAL\",7)\n" +
                "IncrementGlobalOnceEx(\"GLOBALOnceFlag\",\"LOCALSCount\",7)\n" +
                "!Dead(\"NPC_TEST\")\n" +
                "Global(\"123456789012345678901234567890123\",\"GLOBAL\",1)");
            byte[] path = Encoding.ASCII.GetBytes("data\\scripts.bif\0");
            Directory.CreateDirectory(Path.Combine(root, "data"));
            using (var writer = new BinaryWriter(File.Create(Path.Combine(root, "chitin.key"))))
            {
                writer.Write(Encoding.ASCII.GetBytes("KEY V1  "));
                foreach (uint value in new uint[] { 1, 2, 24, 36, 0, 64 }) writer.Write(value);
                writer.Write((ushort)path.Length);
                writer.Write((ushort)1);
                writer.Write(Encoding.ASCII.GetBytes("Example\0"));
                writer.Write((ushort)1007);
                writer.Write(0u);
                writer.Write(Encoding.ASCII.GetBytes(dialogueName.PadRight(8,'\0')));
                writer.Write((ushort)1011);
                writer.Write(1u);
                writer.Write(path);
            }
            using (var writer = new BinaryWriter(File.Create(Path.Combine(root, "data", "scripts.bif"))))
            {
                writer.Write(Encoding.ASCII.GetBytes("BIFFV1  "));
                foreach (uint value in new uint[] { 2, 0, 20, 0, 52, (uint)script.Length }) writer.Write(value);
                writer.Write((ushort)1007);
                writer.Write((ushort)0);
                foreach (uint value in new uint[] { 1, 52 + (uint)script.Length, (uint)dialog.Length }) writer.Write(value);
                writer.Write((ushort)1011);
                writer.Write((ushort)0);
                writer.Write(script);
                writer.Write(dialog);
            }
        }

        internal static int Main(string[] args)
        {
            try { Run(args); return 0; }
            catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }
        }

        private static void Run(string[] args)
        {
            if (args.Length == 2 && (args[0] == "--installed" || args[0] == "--summary"))
            {
                WorldReferences installed = WorldReferences.Load(args[1], "zh_CN");
                Console.WriteLine("Names={0}. {1}", installed.Names.Count(), installed.Warning);
                Expect(installed.Readable && installed.Names.Any(), "No installed resources could be indexed.");
                if (args[0] == "--summary") return;
                string[] found = installed.Sources("BG1DrizztItem");
                Console.WriteLine(String.Join(", ", found));
                Expect(found.Contains("AR0602.BCS") && found.Contains("C6DRIZZ1.DLG"), "Missing installed-game references.");
                CheckChangedResult(CheckDetail(installed, "BG1DrizztItem", "AR0602.BCS", "判斷", 0, "= 0"), 0, 1, true);
                CheckEvaluation(CheckDetail(installed, "BG1DrizztItem", "AR0602.BCS", "寫入", 1, "設為 1"), false, 1, null);
                CheckChangedResult(CheckDetail(installed, "BG1DrizztItem", "C6DRIZZ1.DLG", "判斷", 0, "= 0"), 0, 1, true);
                CheckChangedResult(CheckDetail(installed, "BG1DrizztItem", "C6DRIZZ1.DLG", "判斷", 1, "= 1"), 0, 1, false);
                Expect(installed.KeysForSource("c6drizz1.dlg").Contains("DrizztFightBodhi", StringComparer.OrdinalIgnoreCase) &&
                    installed.KeysForSource("ar0602.bcs").Contains("SPRITE_IS_DEADAataqahOgre", StringComparer.OrdinalIgnoreCase),
                    "Missing related Drizzt state or indirect death record in the installed sources.");
                CheckDetail(installed, "AerieRomanceActive", "AERIE.BCS", "判斷", 2, "= 2");
                CheckDetail(installed, "AerieRomanceActive", "AERIE.DLG", "寫入", 1, "設為 1");
                CheckDetail(installed, "ViconiaRomanceActive", "BAERIE.DLG", "判斷", 1, "≠ 1");
                CheckPair(installed, "MindTestBad", "ELEARB11.DLG", "MindTestGood = MindTestBad",
                    "MindTestGood", "MindTestBad", 5, 5, true);
                CheckPair(installed, "MindTestBad", "ELEARB11.DLG", "MindTestGood > MindTestBad",
                    "MindTestGood", "MindTestBad", 5, 2, true);
                CheckPair(installed, "MindTestBad", "ELEARB11.DLG", "MindTestGood < MindTestBad",
                    "MindTestGood", "MindTestBad", 5, 2, false);
                CheckPair(installed, "OHB_HERO", "OHBVIC01.BCS", "ohb_villain > ohb_hero",
                    "ohb_villain", "ohb_hero", 5, 2, true);
                CheckPair(installed, "OHB_VILLAIN", "OHBVIC01.BCS", "ohb_villain ≤ ohb_hero",
                    "ohb_villain", "ohb_hero", 5, 2, false);
                CheckInstalledSections(installed);
                CheckBg2DialogueRoutes(installed);
                return;
            }
            if (args.Length == 2 && args[0] == "--installed-bg1")
            {
                WorldReferences installed = WorldReferences.Load(args[1], "zh_CN");
                CheckDetail(installed, "HelpDrizzt", "GNOLLDR.BCS", "寫入", 1, "設為 1");
                CheckDetail(installed, "HelpDrizzt", "DRIZZT.DLG", "判斷", 0, "= 0");
                CheckDetail(installed, "SPRITE_IS_DEADMULAHEY", "AR5404.BCS", "判斷", null, "死亡紀錄");
                CheckDetail(installed, "SPRITE_IS_DEADNIMBUL", "RASAAD.DLG", "判斷", null, "死亡紀錄");
                CheckChangedResult(CheckDetail(installed, "DrizztGnolls", "DRIZZT.DLG", "判斷", 12, "= 12"), 11, 12, false);
                CheckEvaluation(CheckDetail(installed, "DrizztGnolls", "GNOLLDR.BCS", "增減", 1, "增加 1"), false, 12, null);
                Expect(installed.KeysForSource("drizzt.dlg").Contains("HelpedDrizzt", StringComparer.OrdinalIgnoreCase) &&
                    installed.KeysForSource("gnolldr.bcs").Contains("DrizztFight", StringComparer.OrdinalIgnoreCase),
                    "Missing related Drizzt state in the installed sources.");
                Expect(!installed.Sources("NashkelMinesQuest").Contains("AR5400.BCS"), "An area variable was mistaken for GLOBAL.");
                CheckSectionLabels(installed, CheckDetail(installed, "HelpDrizzt", "GNOLLDR.BCS", "寫入", 1, "設為 1"));
                CheckInstalledWriting(installed, "HelpDrizzt", "GNOLLDR.BCS", 1, 0, "腳本條件 3", "HelpDrizzt");
                Expect(installed.WritingSections(CheckDetail(installed, "DrizztGnolls", "GNOLLDR.BCS", "增減", 1, "增加 1")).Length == 0,
                    "GNOLLDR rule 1 does not contain a recognized GLOBAL condition.");
                Expect(installed.Sections(CheckDetail(installed, "DrizztGnolls", "DRIZZT.DLG", "判斷", 12, "= 12")).Length > 0,
                    "Missing BGEE dialogue sections.");
                CheckBg1DialogueRoutes(installed);
                var counter = BranchEvidence.Locate(installed,"DrizztGnolls","GNOLLDR.BCS",null);
                Expect(counter.Any(b=>!b.Simple && b.Conditions.Length==0 && b.Actions.Any(a=>a.Instruction.Kind=="增減")),
                    "A branch with only unparsed triggers lost its action location.");
                return;
            }

            string root = Path.Combine(args[0], Guid.NewGuid().ToString("N"));
            Archives(root);
            string loose = Path.Combine(root, "override");
            Directory.CreateDirectory(loose);
            File.WriteAllBytes(Path.Combine(loose, "Example.BCS"), Script("GLOBALcasekey"));
            File.WriteAllBytes(Path.Combine(loose, "Unrelated.BCS"), Script("GLOBALFakeKey", 16450));
            File.WriteAllBytes(Path.Combine(loose, "Action.BCS"), ActionScript("GLOBALActionOnly"));
            File.WriteAllBytes(Path.Combine(loose,"Dice.BCS"),ActionScript("GLOBALDice",364,"2 0 0 8 1"));
            File.WriteAllBytes(Path.Combine(loose,"Range.BCS"),ActionScript("GLOBALRange",377,"5 0 0 15 0"));
            File.WriteAllBytes(Path.Combine(loose, "Compare.BCS"), Script("GLOBALCmp", 0x4034, -2, 1));
            File.WriteAllBytes(Path.Combine(loose, "Equal.BCS"), Script("GLOBALNotEqual", 0x400f, Int32.MaxValue, 1));
            File.WriteAllBytes(Path.Combine(loose, "Greater.BCS"), Script("GLOBALGreater", 0x4034, -10, 2));
            File.WriteAllBytes(Path.Combine(loose, "Less.BCS"), Script("GLOBALLess", 0x4035, Int32.MaxValue));
            File.WriteAllBytes(Path.Combine(loose, "NotLess.BCS"), Script("GLOBALBcsNotLess", 0x4035, Int32.MinValue, 1));
            File.WriteAllBytes(Path.Combine(loose, "BadFlags.BCS"), Script("GLOBALBadFlags", 0x400f, 0, 4294967296L));
            File.WriteAllBytes(Path.Combine(loose, "BadOperand.BCS"), Script("GLOBALBadOperand", 0x400f, 2147483648L));
            File.WriteAllBytes(Path.Combine(loose, "Conditions.DLG"), Dialogue(
                "!Global(\"NotEq\",\"GLOBAL\",0)\n" +
                "GlobalGT(\"Greater\",\"GLOBAL\",-3)\n" +
                "!GlobalGT(\"NotGreater\",\"GLOBAL\",2147483647)\n" +
                "GlobalLT(\"Less\",\"GLOBAL\",-2147483648)\n" +
                "Global(\"Symbolic\",\"GLOBAL\",SOME_ID)\n" +
                "Global(\"BadOperand\",\"GLOBAL\",-2147483649)\n" +
                "Global(\"MissingOperand\",\"GLOBAL\")\n" +
                "Global(\"Eq\",\"GLOBAL\",+0)\n" +
                "Global(\"eq\",\"global\",+0)"));
            File.WriteAllBytes(Path.Combine(loose, "Transition.DLG"), Dialogue("Global(\"Transition\",\"GLOBAL\",0)", table: 1));
            File.WriteAllBytes(Path.Combine(loose, "Actions.DLG"), Dialogue("Global(\"ActionText\",\"GLOBAL\",0)", table: 2));
            File.WriteAllBytes(Path.Combine(loose, "PairGT.BCS"), Script("PairLeft", 0x4099, second: "PairRight"));
            File.WriteAllBytes(Path.Combine(loose, "PairLT.BCS"), Script("PairLeft", 0x409a, flags: 1, second: "PairRight"));
            File.WriteAllBytes(Path.Combine(loose, "PairEQ.BCS"), Script("Solo", 0x4098, flags: 1, second: "SOLO"));
            File.WriteAllBytes(Path.Combine(loose, "PairBadFlags.BCS"),
                Script("PairBadFlags", 0x4098, flags: 4294967296L, second: "PairRight"));
            File.WriteAllBytes(Path.Combine(loose, "PairOutside.BCS"),
                Script("PairOutside", 0x4099, second: "PairRight", inCondition: false));
            File.WriteAllBytes(Path.Combine(loose, "PairConditions.DLG"), Dialogue(
                "GlobalsGT(\"DlgLeft\",\"DlgRight\")\n" +
                "GlobalsGT(\"dlgleft\",\"dlgright\")\n" +
                "GlobalsLT(\"DlgRight\",\"DlgLeft\")\n" +
                "!/* negated */GlobalsEqual(\"DlgLeft\",\"DlgRight\")", table: 1));
            File.WriteAllBytes(Path.Combine(loose, "PairComments.DLG"),
                Dialogue("GlobalsEqual /* before arguments */(\"CommentLeft\", // right follows\n \"CommentRight\")"));
            File.WriteAllBytes(Path.Combine(loose, "PairNames.DLG"), Dialogue(
                "GlobalsGT(\"A > A\",\"A\")\nGlobalsGT(\"A\",\"A > A\")\nGlobalsGT(\"a\",\"a > a\")"));
            File.WriteAllBytes(Path.Combine(loose, "PairInvalid.DLG"), Dialogue(
                "GlobalsLT(\"ExtraOperand\",\"PairRight\",4)\n" +
                "GlobalsLT(\"DynamicOperand\",ResolvedName)\n" +
                "GlobalsLT(\"HiddenOperand\", /* first */ ResolvedName /* second */ \"PairRight\")\n" +
                "GlobalsLT(\"EmptyOperand\",\"\")\n" +
                "GlobalsLT(\"TooLongOperand\",\"123456789012345678901234567890123\")\n" +
                "GlobalsLT(\"LeadingSpace\",\" PairRight\")\n" +
                "OtherCall(GlobalsLT(\"NestedOperand\",\"PairRight\"))\n" +
                "AddGlobals(\"AddedValue\",\"PairRight\")\n" +
                "GlobalTimerExpired(\"TimedValue\",\"GLOBAL\")\n" +
                "GlobalsLT(\"CommentedOperand\", // \"PairRight\")"));
            File.WriteAllBytes(Path.Combine(loose, "PairActions.DLG"),
                Dialogue("GlobalsGT(\"PairAction\",\"PairRight\")", table: 2));
            string shared = "Global(\"Shared\",\"GLOBAL\",0)\n" +
                "GlobalsGT(\"Left\",\"Right\")\nGlobalsGT(\"left\",\"right\")\n" +
                "!Dead(\"ExampleNpc\")\nGlobalTimerExpired(\"Expired\",\"GLOBAL\")\n" +
                "SetGlobalTimer(\"Reset\",\"GLOBAL\",1)\nSetGlobal(\"Shared\",\"GLOBAL\",1)\n" +
                "Global(\"Missing\",\"GLOBAL\")\nGlobalTimerExpired(\"Extra\",\"GLOBAL\",1)\n" +
                "Outer(Global(\"Nested\",\"GLOBAL\",1))\n// Global(\"Comment\",\"GLOBAL\",1)";
            File.WriteAllBytes(Path.Combine(loose, "Sections.DLG"), DialogueTables(
                new[] { "", shared }, new[] { shared, "Global(\"shared\",\"GLOBAL\",0)\nGlobal(\"Sibling\",\"GLOBAL\",2)" },
                new[] { "Global(\"ActionGlobal\",\"GLOBAL\",0)", shared }));
            WriteDialogueRouteSamples(loose);
            WriteDialogueNavigationSamples(loose);
            string trigger = Trigger("GLOBALAnchor");
            string first = trigger + Trigger("Npc", 0x4051) + Trigger("GLOBALTimer", 0x4040);
            string last = trigger + Trigger("BCSLeft", 0x4099, second: "BCSRight");
            File.WriteAllBytes(Path.Combine(loose, "Sections.BCS"), Encoding.ASCII.GetBytes("SC\nCR\nCO\n" +
                first + "CO\nRS\nRS\nCR\nCR\nCO\nCO\nRS\n" + Trigger("GLOBALOutside") +
                "RS\nCR\nCR\nCO\n" + last + "CO\nRS\nRS\nCR\nSC\n"));
            string repeated = Action("GLOBALAdvance");
            File.WriteAllBytes(Path.Combine(loose, "RuleActions.BCS"), Encoding.ASCII.GetBytes("SC\n" +
                Rule(Trigger("GLOBALFirstGate") + Trigger("GLOBALReady", 0x4040),
                    Response(Action("", 36) + repeated + Action("GLOBALReadGold", 141) + repeated +
                        Action("GLOBALClock", 115, "30 0 0 0 0") + Action("LOCALSLocal") +
                        Action("GLOBAL Overflow Name") + Action("GLOBALOverflow", 30, "2147483648 0 0 0 0"), 40) +
                    Response(Action("", 36), 10) +
                    Response("", 10) +
                    Response(Action("GLOBALAdvance", 109, "-2 0 0 0 0") +
                        Action("AddTarget", 255, second: "ReadOperand") +
                        Action("GLOBALOnce", 446, "7 0 0 0 0", "GLOBALAccumulated") +
                        Action("GLOBALRandomClock", 377, "5 0 0 15 0"), 40)) +
                Rule("", Response(Action("GLOBALUnconditional"))) +
                Rule(Trigger("GLOBALSiblingGate"), Response(repeated)) + "SC\n"));
            File.WriteAllBytes(Path.Combine(loose, "InvalidRuleActions.BCS"), Encoding.ASCII.GetBytes("SC\n" +
                Rule(Trigger("GLOBALOutsideGate"), Action("GLOBALOutsideResponse")) +
                Rule(Trigger("GLOBALBadGate"),
                    Response(Action("GLOBALIncompleteResponse")).Replace(" AC\nRE\n", " AC\n")) +
                Rule(Trigger("GLOBALBrokenActionGate"),
                    Response(Action("GLOBALBeforeBrokenAction") + "AC\nnot-a-compiled-action\n" + Action("GLOBALAfterBrokenAction"))) +
                Rule(Trigger("GLOBALGoodGate"), Response(Action("GLOBALGoodAfterBad"))) + "SC\n"));
            WorldReferences index = WorldReferences.Load(root, "zh_CN");
            Expect(index.Sources("caseKEY").SequenceEqual(new[] { "Example.BCS", "Speech.DLG" }),
                "Expected case-insensitive lookup to find both the override script and archived dialogue.");
            Expect(index.Readable && !index.Incomplete && index.Warning.Length > 0, "Expected completed scan with scope notice.");
            Expect(index.Names.Any(name => name.Equals("CaseKey", StringComparison.OrdinalIgnoreCase)), "Missing indexed name.");
            foreach (string absent in new[] { "OldCopy", "LocalKey", "CommentKey", "QuotedKey", "FakeKey", "case" })
                Expect(index.Sources(absent).Length == 0, "False match for " + absent);
            Expect(index.Sources("TimerKey").SequenceEqual(new[] { "Speech.DLG" }), "Missing timer reference.");
            Expect(index.Sources("ActionOnly").SequenceEqual(new[] { "Action.BCS" }), "Missing compiled action reference.");
            Expect(index.Sources("12345678901234567890123456789012").Length == 0, "Name was truncated into an unrelated key.");
            CheckDetail(index, "ActionOnly", "Action.BCS", "寫入", 1, "設為 1");
            CheckDetail(index, "Cmp", "Compare.BCS", "判斷", -2, "≤ -2");
            CheckDetail(index, "CASEKEY", "Speech.DLG", "判斷", 1, "= 1");
            CheckDetail(index, "TimerKey", "Speech.DLG", "計時", 30, "30");
            CheckDetail(index, "SymbolicTimer", "Speech.DLG", "計時", null, "ONE_DAY");
            CheckDetail(index, "RandomKey", "Speech.DLG", "寫入", null, "隨機");
            Expect(index.Details("RandomKey").Length==2, "Distinct dice parameters merged");
            CheckDetail(index,"RandomKey","Speech.DLG","寫入",null,"2d6");
            CheckDetail(index,"RandomPlus","Speech.DLG","寫入",null,"1d12-3");
            CheckDetail(index,"RandomTime","Speech.DLG","計時",null,"ONE_DAY 至 TWO_DAYS");
            CheckDetail(index,"Dice","Dice.BCS","寫入",null,"2d8+1");
            CheckDetail(index,"Range","Range.BCS","計時",null,"5 至 15");
            CheckDetail(index, "GoldKey", "Speech.DLG", "寫入", null, "實際被取走的金幣數量");
            CheckDetail(index, "Counter", "Speech.DLG", "增減", -4, "減少 4");
            CheckDetail(index, "NotLess", "Speech.DLG", "判斷", -3, "≥ -3");
            CheckDetail(index, "GlobalLeft", "Speech.DLG", "判斷", null, "GlobalLeft = Right");
            CheckDetail(index, "Right", "Speech.DLG", "判斷", null, "GlobalLeft = Right");
            CheckDetail(index, "CountOnce", "Speech.DLG", "增減", 7, "LOCALS Guard");
            CheckDetail(index, "OnceFlag", "Speech.DLG", "寫入", null, "GLOBAL OnceFlag = 0");
            CheckDetail(index, "SPRITE_IS_DEADNPC_TEST", "Speech.DLG", "判斷", null, "否定");
            Expect(index.Details("Guard").Length == 0 && index.Details("QuotedKey").Length == 0 &&
                index.Details("LocalKey").Length == 0 && index.Details("CommentKey").Length == 0, "Unexpected detailed operation.");
            CheckEvaluation(index, "CaseKey", "Speech.DLG", true, null, null);
            CheckEvaluation(index, "CaseKey", "Speech.DLG", true, 0, false);
            CheckEvaluation(index, "CaseKey", "Speech.DLG", true, 1, true);
            CheckEvaluation(index, "CaseKey", "Example.BCS", true, 0, true);
            CheckEvaluation(index, "NotEqual", "Equal.BCS", true, Int32.MaxValue, false);
            CheckEvaluation(index, "NotEqual", "Equal.BCS", true, Int32.MinValue, true);
            CheckEvaluation(index, "Greater", "Greater.BCS", true, -10, false);
            CheckEvaluation(index, "Greater", "Greater.BCS", true, -9, true);
            CheckEvaluation(index, "Cmp", "Compare.BCS", true, -2, true);
            CheckEvaluation(index, "Cmp", "Compare.BCS", true, -1, false);
            CheckEvaluation(index, "Less", "Less.BCS", true, Int32.MaxValue, false);
            CheckEvaluation(index, "Less", "Less.BCS", true, Int32.MinValue, true);
            CheckEvaluation(index, "BcsNotLess", "NotLess.BCS", true, Int32.MinValue, true);
            CheckEvaluation(index, "NotEq", "Conditions.DLG", true, 0, false);
            CheckEvaluation(index, "NotEq", "Conditions.DLG", true, 1, true);
            CheckEvaluation(index, "Greater", "Conditions.DLG", true, -4, false);
            CheckEvaluation(index, "Greater", "Conditions.DLG", true, -2, true);
            CheckEvaluation(index, "NotGreater", "Conditions.DLG", true, Int32.MaxValue, true);
            CheckEvaluation(index, "Less", "Conditions.DLG", true, Int32.MinValue, false);
            CheckEvaluation(index, "NotLess", "Speech.DLG", true, -3, true);
            CheckEvaluation(index, "NotLess", "Speech.DLG", true, -4, false);
            CheckEvaluation(index, "Eq", "Conditions.DLG", true, 0, true);
            CheckEvaluation(index, "Transition", "Transition.DLG", true, 0, true);
            CheckEvaluation(index, "ActionText", "Actions.DLG", false, 0, null);
            CheckEvaluation(index, "BadFlags", "BadFlags.BCS", false, 0, null);
            CheckEvaluation(index, "BadOperand", "BadOperand.BCS", false, 0, null);
            foreach (string name in new[] { "Symbolic", "BadOperand", "MissingOperand" })
                CheckEvaluation(index, name, "Conditions.DLG", false, 0, null);
            foreach (string name in new[] { "TimerKey", "Counter", "GlobalLeft", "SPRITE_IS_DEADNPC_TEST" })
                CheckEvaluation(index, name, "Speech.DLG", false, 0, null);
            CheckEvaluation(index, "ActionOnly", "Action.BCS", false, 1, null);
            CheckPairs(index);
            CheckSections(index);
            CheckSectionActions(index);
            CheckDialogueRoutes(index);
            CheckDialogueNavigation(index);

            Expect(index.KeysForSource("cOnDiTiOnS.dLg").SequenceEqual(new[] {
                "BadOperand", "Eq", "Greater", "Less", "MissingOperand", "NotEq", "NotGreater", "Symbolic"
            }), "Expected distinct, sorted keys for the complete case-insensitive source name.");
            Expect(index.KeysForSource("SPEECH.DLG").Contains("SPRITE_IS_DEADNPC_TEST") &&
                index.Sources("SPRITE_IS_DEADNPC_TEST").Length == 0 && !index.Names.Contains("SPRITE_IS_DEADNPC_TEST"),
                "Indirect death references belong to the source but must stay out of the direct index.");
            Expect(index.KeysForSource("EXAMPLE.BCS").SequenceEqual(new[] { "casekey" }, StringComparer.OrdinalIgnoreCase),
                "Source lookup exposed the superseded archive member.");
            foreach (string absent in new[] { null, "", "Speech", "Speech.BCS", "data/Speech.DLG" })
                Expect(index.KeysForSource(absent).Length == 0, "Partial or absent source names must not match.");

            File.WriteAllBytes(Path.Combine(loose, "Speech.DLG"), Dialogue("Global(\"Bogus\",\"GLOBAL\",1)", true));
            index = WorldReferences.Load(root, "zh_CN");
            Expect(index.Readable && index.Incomplete && index.Warning.Contains("Speech.DLG"), "Malformed payload did not signal partial read.");
            Expect(index.Sources("caseKEY").SequenceEqual(new[] { "Example.BCS" }) && index.Sources("Bogus").Length == 0,
                "Unreadable loose resource should suppress the archive copy and never index truncated data.");
            Expect(index.Details("caseKEY").All(entry => entry.Source == "Example.BCS") && index.Details("Bogus").Length == 0,
                "Detailed references from a suppressed archive copy leaked into results.");
            Expect(index.KeysForSource("SPEECH.DLG").Length == 0, "Unreadable overrides must not expose any source keys.");

            string goodRecord = Encoding.ASCII.GetString(Script("GLOBALGoodBeforeBroken"));
            File.WriteAllBytes(Path.Combine(loose, "Broken.BCS"), Encoding.ASCII.GetBytes(goodRecord.Substring(0, goodRecord.Length - 3) +
                "TR\n16399 0 0 0 0 \"GLOBALBroken\nTR\nSC\n"));
            index = WorldReferences.Load(root, "zh_CN");
            Expect(index.Warning.Contains("Broken.BCS") && index.Sources("Broken").Length == 0,
                "An incomplete compiled record looked like a successful scan.");
            Expect(index.KeysForSource("Broken.BCS").Length == 0 && index.Details("GoodBeforeBroken").Length == 0,
                "Partially read compiled scripts must not expose valid records preceding damage.");

            string missingRuleEnd = Encoding.ASCII.GetString(Script("GLOBALUnclosedRule")).Replace("RS\nCR\nSC", "RS\nSC");
            File.WriteAllBytes(Path.Combine(loose, "NoRuleEnd.BCS"), Encoding.ASCII.GetBytes(missingRuleEnd));
            byte[] truncatedTable = DialogueTables(new[] { shared }, new[] { shared }, new[] { "FakeAction()" });
            Array.Resize(ref truncatedTable, truncatedTable.Length - 1);
            File.WriteAllBytes(Path.Combine(loose, "NoActionEnd.DLG"), truncatedTable);
            index = WorldReferences.Load(root, "zh_CN");
            Expect(index.KeysForSource("NoRuleEnd.BCS").Length == 0 && index.KeysForSource("NoActionEnd.DLG").Length == 0,
                "A resource with later structural damage exposed its earlier complete condition rows.");
            CheckSections(index);

            index = WorldReferences.Load(Path.Combine(root, "missing"), "zh_CN");
            Expect(!index.Readable && index.Incomplete && index.Warning.Length > 0, "Missing installation looked like an empty scan.");
            CheckAmbiguousDialogueNavigation(Path.Combine(root, "ambiguity"));
            CheckReportSource(Path.Combine(root, "report"));

            string escaped = Path.Combine(root, "escape");
            Archives(escaped);
            string keyPath = Path.Combine(escaped, "chitin.key");
            using (var writer = new BinaryWriter(File.OpenWrite(keyPath)))
            {
                byte[] redirect = Encoding.ASCII.GetBytes("..\\data\\scripts.bif\0");
                writer.BaseStream.Position = 32;
                writer.Write((ushort)redirect.Length);
                writer.BaseStream.Position = 64;
                writer.Write(redirect);
            }
            index = WorldReferences.Load(escaped, "zh_CN");
            Expect(!index.Readable && index.Incomplete && index.Sources("OldCopy").Length == 0,
                "An archive path escaped the installation root.");
            Console.WriteLine("World reference checks passed.");
        }

        private static ReferenceSection[] CheckSectionLabels(WorldReferences index, WorldReference instruction, params string[] labels)
        {
            var sections = index.Sections(instruction);
            Expect(sections.Select(section => section.Label).SequenceEqual(labels),
                "Unexpected sections for " + (instruction == null ? "<none>" : instruction.Expression));
            return sections;
        }

        private static void CheckConditionNames(ReferenceSection section, params string[] names)
        {
            Expect(section.Conditions.Select(condition => condition.Name).SequenceEqual(names, StringComparer.OrdinalIgnoreCase),
                "Incorrect conditions in " + section.Label);
        }

        private static void CheckSections(WorldReferences index)
        {
            Expect(BranchEvidence.Locate(index,"Greater","Conditions.DLG",-2).Single().Exact &&
                !BranchEvidence.Locate(index,"Greater","Conditions.DLG",-3).Single().Exact,
                "A threshold is not the value satisfying GlobalGT.");
            Expect(BranchEvidence.Locate(index,"NotEq","Conditions.DLG",1).Single().Exact &&
                !BranchEvidence.Locate(index,"NotEq","Conditions.DLG",0).Single().Exact,
                "A negated equality must reject its operand.");
            Expect(BranchEvidence.Locate(index,"NotEq","Actions.DLG",1).Length==0,
                "A variable from another source was offered as an explanation.");
            CheckSectionLabels(index, null);
            var shared = index.Details("Shared").Single(detail => detail.Kind == "判斷" && detail.Source == "Sections.DLG");
            var resolved = CheckSectionLabels(index, shared, "對話狀態條件 2", "對話回應條件 1", "對話回應條件 2");
            foreach (var section in resolved.Take(2))
                CheckConditionNames(section, "Shared", "Left", "SPRITE_IS_DEADExampleNpc", "Expired");
            CheckConditionNames(resolved[2], "Shared", "Sibling");
            foreach (string name in new[] { "Left", "Right" })
            {
                var pair = index.Details(name).Single(detail => detail.IsPair && detail.Source == "Sections.DLG");
                var sections = CheckSectionLabels(index, pair, "對話狀態條件 2", "對話回應條件 1");
                Expect(sections.All(section => section.Conditions[1].Instruction == pair &&
                    section.Conditions[1].Instruction.EvaluatePair(3, 2) == true &&
                    section.Conditions[2].Instruction.Expression.Contains("否定")), "Condition metadata changed.");
            }
            foreach (string name in new[] { "ActionGlobal", "Reset", "Nested", "Missing", "Extra", "Outside" })
                CheckSectionLabels(index, index.Details(name).Single());
            CheckSectionLabels(index, index.Details("Shared").Single(detail => detail.Kind == "寫入"));
            var bcs = CheckSectionLabels(index, index.Details("Anchor").Single(), "腳本條件 1", "腳本條件 3");
            CheckConditionNames(bcs[0], "Anchor", "SPRITE_IS_DEADNpc", "Timer");
            CheckConditionNames(bcs[1], "Anchor", "BCSLeft");
            foreach (string name in new[] { "BCSLeft", "BCSRight" })
                CheckSectionLabels(index, index.Details(name).Single(), "腳本條件 3");
        }

        private static void CheckSectionActions(WorldReferences index)
        {
            const string source = "RuleActions.BCS";
            var firstGate = index.Details("FirstGate").Single();
            var first = CheckSectionLabels(index, firstGate, "腳本條件 1").Single();
            CheckConditionNames(first, "FirstGate", "Ready");
            var actions = first.Actions;
            Expect(actions.Select(action => action.Name).SequenceEqual(new[] {
                "Advance", "Advance", "Clock", "Advance", "AddTarget", "Once", "Accumulated", "RandomClock"
            }), "Actions must retain the execution order of recognized GLOBAL writes, including repeat instructions.");
            Expect(actions.Select(action => action.Response).SequenceEqual(new[] { 1, 1, 1, 4, 4, 4, 4, 4 }),
                "Response indices must include responses without recognized writes.");
            foreach (var action in actions)
            {
                var instruction = action.Instruction;
                Expect(index.Details(action.Name).Contains(instruction) && index.Sections(instruction).Length == 0,
                    "Writing actions must share the Details instance and stay out of the condition lookup.");
            }

            var repeated = CheckDetail(index, "Advance", source, "寫入", 1, "設為 1");
            Expect(index.Details("Advance").Length == 2 &&
                actions[0].Instruction == repeated && actions[1].Instruction == repeated,
                "Duplicate executions must retain a single Details entry.");
            var linked = index.WritingSections(repeated);
            Expect(linked.SequenceEqual(new[] { first, index.Sections(index.Details("SiblingGate").Single()).Single() }) &&
                linked[1].Label == "腳本條件 3" && linked[1].Actions.Length == 1 && linked[1].Actions[0].Response == 1,
                "The same write should link to both rules and must not mix their responses.");
            Expect(index.WritingSections(CheckDetail(index, "Advance", source, "增減", -2, "減少 2")).SequenceEqual(new[] { first }),
                "The increment should only link to the first rule.");
            Expect(index.WritingSections(null).Length == 0, "Null instruction should return an empty array.");
            foreach (string key in new[] { "Ready", "ReadGold", "ReadOperand", " Overflow Name", "Overflow",
                "Unconditional", "OutsideResponse", "IncompleteResponse", "BeforeBrokenAction", "AfterBrokenAction", "BadGate" })
                Expect(index.WritingSections(index.Details(key).Single()).Length == 0, "Unexpected writing section for " + key);
            Expect(index.Details("Local").Length == 0, "A LOCALS action must not surface as a GLOBAL reference.");
            Expect(index.Sections(index.Details("BadGate").Single()).Single().Actions.Length == 0,
                "Incomplete response must not attach writes to earlier conditions.");
            Expect(index.WritingSections(index.Details("GoodAfterBad").Single()).SequenceEqual(
                index.Sections(index.Details("GoodGate").Single())), "An incomplete response crossed into the next rule.");

            var dlg = index.Details("Shared").Single(detail => detail.Kind == "判斷");
            Expect(index.Sections(dlg).All(section => section.Actions.Length == 0) &&
                index.WritingSections(index.Details("Shared").Single(detail => detail.Kind == "寫入")).Length == 0,
                "Dialogue condition and action tables do not identify script responses.");
        }

        private static int[] Transition(int flags, int reply, int trigger, int action, int state, string next = "NEXTDG")
        {
            byte[] name = Encoding.ASCII.GetBytes(next.PadRight(8, '\0'));
            return new[] { flags, reply, 99, trigger, action, BitConverter.ToInt32(name, 0), BitConverter.ToInt32(name, 4), state };
        }

        private static void WriteDialogueNavigationSamples(string loose)
        {
            File.WriteAllBytes(Path.Combine(loose, "GraphA.DLG"), DialogueTables(
                new[] { new[] { 400, 0, 3, -1 }, new[] { 401, -1, 0, 0 }, new[] { 402, 20, 1, -1 }, new[] { 403, 3, 2, -1 } },
                new[] { Transition(3, 600, 0, 0, 0, "graphb"), Transition(3, 600, 1, 0, 0, "GRAPHB"),
                    Transition(9, 602, 0, 0, 0, "GRAPHB"), Transition(0, 0, 0, 0, 0, "MISSING"),
                    Transition(0, 0, 0, 0, 900, "GRAPHB") },
                new[] { "Global(\"StateWithoutReply\",\"GLOBAL\",1)" },
                new[] { "Global(\"LocalToggle\",\"LOCALS\",1)", "!Global(\"LocalToggle\",\"LOCALS\",1)" }, new string[0]));
            File.WriteAllBytes(Path.Combine(loose, "GraphB.DLG"), DialogueTables(
                new[] { new[] { 700, 0, 2, -1 }, new[] { 701, 2, 0, -1 } },
                new[] { Transition(0, 0, 0, 0, 0, "GRAPHA"), Transition(0, 0, 0, 0, 1, "GRAPHA") },
                new string[0], new string[0], new string[0]));
        }

        private static void CheckDialogueNavigation(WorldReferences index)
        {
            var sameReply = index.DialogueState("grapha.dlg", 0);
            Expect(sameReply.Select(route => route.Transition).SequenceEqual(new[] { 0, 1, 2 }),
                "DLG state navigation lost replies without recognized GLOBAL references.");
            Expect(sameReply[0].ReplyText == 600 && sameReply[1].ReplyText == 600 && sameReply[0].HasReplyTrigger &&
                sameReply[1].HasReplyTrigger && sameReply.All(route => route.ReplyConditions.Length == 0) && sameReply[2].Ends,
                "Non-GLOBAL replies with the same text were merged or treated as unconditional.");
            var incoming = index.DialogueParents("GRAPHB.DLG", 0);
            Expect(incoming.SequenceEqual(sameReply.Take(2)), "Both direct cross-file parents were not retained.");
            var other = index.DialogueState("GraphB.DLG", 0);
            Expect(index.DialogueParents("GraphA.DLG", 0).SequenceEqual(other.Take(1)),
                "Cycle parents must contain only the direct edge.");
            var line = index.DialogueState("GraphA.DLG", 1).Single();
            var instruction = index.Details("StateWithoutReply").Single();
            Expect(line.Transition == -1 && line.ActorText == 401 && !line.HasReply && line.ReplyText == -1 &&
                line.NextState == -1 && line.NextDialog == "" && line.StateConditions.Single().Instruction == instruction &&
                index.DialogueRoutes(instruction).Length == 0 &&
                index.DialogueParents("GraphA.DLG", 1).SequenceEqual(other.Skip(1)),
                "A valid zero-response line must keep its condition and direct parent without inventing a reply.");
            var read=BranchEvidence.ForValue(index,"StateWithoutReply",1,false);
            Expect(read.Length==1 && read[0].Route==line && read[0].Label.Contains("無回應") &&
                BranchEvidence.ForValue(index,"StateWithoutReply",0,false).Length==0 &&
                BranchEvidence.ForValue(index,"StateWithoutReply",1,true).Length==0,
                "Missing a zero-response read, or mistook it for a write.");
            var dangling = index.DialogueState("GraphA.DLG", 3);
            Expect(dangling.Length == 2 && dangling[0].NextDialog == "MISSING" && dangling[1].NextState == 900 &&
                index.DialogueState("GraphA.DLG", 2).Length == 0 && index.DialogueParents("MISSING.DLG", 0).Length == 0 &&
                index.DialogueParents("GraphB.DLG", 900).Length == 0 && index.DialogueState("GraphB", 0).Length == 0,
                "Broken spans or missing destinations were accidentally resolved.");
            var all = index.AllDialogueRoutes().ToArray();
            var order = all.OrderBy(route => route.Source, StringComparer.OrdinalIgnoreCase)
                .ThenBy(route => route.State).ThenBy(route => route.Transition);
            Expect(all.SequenceEqual(order) && all.Contains(line) && all.Contains(sameReply[0]) &&
                all.Contains(index.DialogueRoutes(index.Details("OnlyWrite").Single()).Single()),
                "All routes must have stable ordering and retain object identity across access methods.");
        }

        private static void CheckReportSource(string root)
        {
            var path=Path.Combine(Directory.CreateDirectory(Path.Combine(root,"override")).FullName,"BDTEERA.DLG");
            var flow=QuestFlow.For("BGEE").Single(f=>f.Steps.Any(s=>s.Key=="BD_TO_THE_BANK"));
            var rules=StoryCatalog.Story("BGEE").ToDictionary(s=>s.Key);
            foreach(string sample in new[]{"valid","item","restored","or","action","dangling","wrong state"})
            {
                var states=Enumerable.Range(0,sample=="dangling" ? 8 : 9).Select(i=>new[]{100+i,0,0,-1}).ToArray();
                states[7]=new[]{59930,14,1,0};
                if(states.Length==9) states[8]=new[]{sample=="wrong state" ? 101 : 59936,15,1,-1};
                var transitions=Enumerable.Range(0,16).Select(i=>Transition(8,0,0,0,0)).ToArray();
                transitions[14]=Transition(7,59931,0,0,8,"BDTEERA");
                string state="Global(\"BD_TO_THE_BANK\",\"GLOBAL\",1)";
                string reply="Global(\"BD_TEERA_DEPOSITED\",\"GLOBAL\",1)";
                string action="SetGlobal(\"BD_TO_THE_BANK\",\"GLOBAL\",2)";
                if(sample=="item") state+=" PartyHasItem(\"MISC47\")";
                if(sample=="or") reply="OR(2) "+reply+" True()";
                if(sample=="action") action+=" GiveGoldForce(5)";
                var data=DialogueTables(states,transitions,new[]{state},new[]{reply},new[]{action});
                if(sample=="valid") Archives(root,data,"BDTEERA");
                else if(sample=="restored") File.Delete(path);
                else File.WriteAllBytes(path,data);
                var index=WorldReferences.Load(root,"zh_CN");
                var plans=BranchPlan.For(flow,index,new GlobalVariables(new byte[0],0,0),k=>rules[k]);
                bool available=sample=="valid" || sample=="restored";
                Expect(index.DialogueState("BDTEERA.DLG",7).Single().Transition==14 &&
                    plans.Count(p=>p.Available)==(available ? 1 : 0),"Teera source check failed: "+sample);
                var writes=BranchEvidence.ForValue(index,"BD_TO_THE_BANK",2,true);
                Expect(writes.Length==1 && writes[0].Label.Contains("回應 14") &&
                    writes[0].Hint.Contains("MISC47")==(sample=="item"),"Stale guide after override: "+sample);
            }
            Console.WriteLine("PASS Teera archived dialogue, item override and restored archive after reload");
            Console.WriteLine("PASS Teera exact, extra gates and action, missing and mismatched destination");
        }

        private static void CheckAmbiguousDialogueNavigation(string root)
        {
            var archived = DialogueTables(new[] { new[] { 120, 0, 1, 0 } },
                new[] { Transition(0, 0, 0, 0, 0, "Target") },
                new[] { "Global(\"AmbiguousGate\",\"GLOBAL\",1)" }, new string[0], new string[0]);
            Archives(root, archived);
            using (var writer = new BinaryWriter(File.OpenWrite(Path.Combine(root, "chitin.key"))))
            {
                // Claim an additional speech.DLG resource at a locator that has only a BCS entry.
                writer.BaseStream.Position = 36;
                writer.Write(Encoding.ASCII.GetBytes("speech\0\0"));
                writer.Write((ushort)1011);
            }
            string loose = Path.Combine(root, "override");
            Directory.CreateDirectory(loose);
            byte[] target = DialogueTables(new[] { new[] { 123, 0, 1, -1 } },
                new[] { Transition(0, 0, 0, 0, 0, "SPEECH") }, new string[0], new string[0], new string[0]);
            File.WriteAllBytes(Path.Combine(loose, "Target.DLG"), target);
            WorldReferences index = WorldReferences.Load(root, "zh_CN");
            var existing = index.Details("AmbiguousGate").Single();
            Expect(index.DialogueRoutes(existing).Single().ActorText == 120 && index.DialogueState("SPEECH.DLG", 0).Length == 0 &&
                index.DialogueParents("Speech.DLG", 0).Length == 0 && index.DialogueParents("Target.DLG", 0).Length == 0 &&
                index.AllDialogueRoutes().Single().Source == "Target.DLG", "An ambiguous archive name was imported as a navigable resource.");
            File.WriteAllBytes(Path.Combine(loose, "Speech.DLG"), archived);
            index = WorldReferences.Load(root, "zh_CN");
            Expect(index.DialogueState("SPEECH.DLG", 0).Single().ActorText == 120 &&
                index.DialogueParents("Speech.DLG", 0).Single().Source == "Target.DLG" &&
                index.DialogueParents("Target.DLG", 0).Single().Source.Equals("Speech.DLG", StringComparison.OrdinalIgnoreCase),
                "A loose override should resolve both sides of an archive-name ambiguity using normal precedence.");
        }

        private static void WriteDialogueRouteSamples(string loose)
        {
            File.WriteAllBytes(Path.Combine(loose,"Ten.DLG"),DialogueTables(
                new[]{new[]{101,0,1,0}},new[]{Transition(12,0,0,0,0)},
                new[]{"OR(10) "+String.Concat(Enumerable.Range(1,10).Select(i=>"PartyHasItem(\"IT"+i+"\") "))+
                    "!PartyHasItem(\"LAST\")"},new string[0],new[]{"SetGlobal(\"TenResult\",\"GLOBAL\",1)"}));
            File.WriteAllBytes(Path.Combine(loose,"Items.DLG"),DialogueTables(
                new[]{new[]{101,0,2,0},new[]{102,2,1,1},new[]{103,3,1,2}},
                new[]{Transition(14,0,0,0,0),Transition(12,0,0,0,0),Transition(12,0,0,1,0),Transition(12,0,0,2,0)},
                new[]{"!PartyHasItem(\"RING01\") // PartyHasItem(\"FAKE\")",
                    "PartyHasItem(\"KEEP\") OR(3) PartyHasItem(\"A\") False()","Check(\"PartyHasItem\") Outer(PartyHasItem(\"INNER\"))"},
                new[]{"OR(2) PartyHasItem(\"AXE01\") /* OR(9) */ !PartyHasItem(\"BOW01\") PartyHasItem(\"STAFF\")"},
                new[]{"SetGlobal(\"ItemsResult\",\"GLOBAL\",1)","SetGlobal(\"ItemsResult\",\"GLOBAL\",2)",
                    "SetGlobal(\"ItemsResult\",\"GLOBAL\",3)"}));
            File.WriteAllBytes(Path.Combine(loose,"Gap.BCS"),Encoding.ASCII.GetBytes("SC\n"+
                Rule(Trigger("KEEP",0x4042)+Trigger("",0x4089,2)+Trigger("AXE01",0x4042)+
                    "TR\nnot-a-compiled-trigger\nTR\n"+Trigger("BOW01",0x4042)+Trigger("STAFF",0x4042),
                    Response(Action("GLOBALGapResult")))+"SC\n"));
            File.WriteAllBytes(Path.Combine(loose,"Choices.BCS"),Encoding.ASCII.GetBytes("SC\n"+
                Rule(Trigger("",0x4089,2)+Trigger("AXE01",0x4042)+Trigger("BOW01",0x4042,0,1)+
                    Trigger("STAFF",0x4042),Response(Action("GLOBALItemsResult")))+"SC\n"));
            File.WriteAllBytes(Path.Combine(loose,"OrGate.DLG"), DialogueTables(
                new[] {new[] {202,0,1,0},new[] {203,1,1,-1}},
                new[] {Transition(12,0,0,0,0,""),Transition(14,0,0,0,0,"")},
                new[] {"OR(2) Global(\"AnyCounter\",\"GLOBAL\",12) True()"},
                new[] {"OR(2) Global(\"AnyCounter\",\"GLOBAL\",12) AreaCheck(\"AR0808\")"},
                new[] {"IncrementGlobal(\"AnyCounter\",\"GLOBAL\",1)"}));
            string shared = "Global(\"RouteGate\",\"GLOBAL\",1)\nSetGlobal(\"RouteStep\",\"GLOBAL\",3)\n" +
                "ActionOverride(Myself,IncrementGlobal(\"RouteCount\",\"GLOBAL\",2))\n" +
                "IncrementGlobal(\"RouteCount\",\"GLOBAL\",2)\n" +
                "ActionOverride(SetGlobal(\"WrongTargetArgument\",\"GLOBAL\",1),Nothing())\n" +
                "SetGlobal(\"TruncatedWrite\",\"GLOBAL\",2147483648)";
            var tables = new[] {
                new[] { "Global(\"OrphanState\",\"GLOBAL\",0)", shared },
                new[] { "Global(\"DisabledReply\",\"GLOBAL\",0)", shared, "Global(\"OnlyCondition\",\"GLOBAL\",2)" },
                new[] { "SetGlobal(\"OrphanAction\",\"GLOBAL\",1)", shared, "SetGlobal(\"OnlyWrite\",\"GLOBAL\",7)" }
            };
            var states = new[] { new[] { 200, 1, 2, 1 }, new[] { 201, 0, 1, -1 },
                new[] { 202, 3, 1, 0 }, new[] { 203, 4, 1, -1 }, new[] { 204, 5, 1, Int32.MaxValue } };
            var transitions = new[] {
                Transition(12, 500, 0, 2, 88), Transition(7, 501, 1, 1, 16),
                Transition(15, 502, 1, 1, 99), Transition(15, 503, 1, 0, 99),
                Transition(3, 504, 2, 0, 18), Transition(7, 505, 8, 8, 19)
            };
            byte[] data = DialogueTables(states, transitions, tables);
            // A state with a wrong response span keeps its flat references but cannot claim its response.
            Buffer.BlockCopy(BitConverter.GetBytes(Int32.MaxValue), 0, data, 52 + 2 * 16 + 8, 4);
            File.WriteAllBytes(Path.Combine(loose, "Routes.DLG"), data);
            string random = "SetGlobalRandom(\"TwoDice\",\"GLOBAL\",2,6)\n" +
                "SetGlobalRandomPlus(\"ThreeDice\",\"GLOBAL\",2,6,-1)\n" +
                "SetGlobalTimerRandom(\"RandClock\",\"GLOBAL\",ONE_DAY,TWO_DAYS)\n" +
                "TakeObjectGoldGlobal(\"Taken\",\"GLOBAL\",Player1)\n" +
                "!SetGlobal(\"NotWrite\",\"GLOBAL\",1)\n" +
                "SetGlobalRandomPlus(\"ShortDice\",\"GLOBAL\",2,6)\n" +
                "SetGlobalRandom(\"LongDice\",\"GLOBAL\",2,6,-1)\n" +
                "SetGlobalRandom(\"BigDice\",\"GLOBAL\",2147483648,6)\n" +
                "SetGlobalTimerRandom(\"BigClock\",\"GLOBAL\",0,2147483648)\n" +
                "TakeObjectGoldGlobal(\"MissingTarget\",\"GLOBAL\",)\n" +
                "!ActionOverride(Myself,SetGlobal(\"NegatedOverride\",\"GLOBAL\",1))\n" +
                "ActionOverride(,SetGlobal(\"MissingActor\",\"GLOBAL\",1))\n" +
                "ActionOverride(LastTalkedToBy(Myself),SetGlobal(\"NestedActor\",\"GLOBAL\",1))\n" +
                "ActionOverride(Player1,SetGlobal(\"TruncatedOverride\",\"GLOBAL\",3)";
            File.WriteAllBytes(Path.Combine(loose,"Operands.DLG"),DialogueTables(new[] {new[] {11,0,1,0}},
                new[] {Transition(12,0,0,0,0)},new[] { "Global(\"OverflowGate\",\"GLOBAL\",2147483648)" },
                new string[0],new[] {random}));
            byte[] oversized = DialogueTables(states, transitions,
                new[] { "Global(\"WrongLayout\",\"GLOBAL\",1)" }, new string[0], new string[0]);
            Buffer.BlockCopy(BitConverter.GetBytes(Int32.MaxValue), 0, oversized, 8, 4);
            File.WriteAllBytes(Path.Combine(loose, "WrongLayout.DLG"), oversized);
            // Sharing text bytes across tables is valid. Aliasing the metadata rows themselves is ambiguous.
            var overlap = DialogueTables(new[] { new[] {11,0,1,0} }, new[] { Transition(12,0,0,0,0) },
                new[] { "SetGlobal(\"TableAlias\",\"GLOBAL\",1)" }, new string[0], new[] { "NoAction()" });
            Buffer.BlockCopy(overlap,24,overlap,40,4);
            File.WriteAllBytes(Path.Combine(loose, "TableAlias.DLG"), overlap);

            var repeatSpan = Enumerable.Repeat(new[] { 100, 0, 300, 0 }, 1000).ToArray();
            var repeatTransition = Enumerable.Repeat(Transition(0, 0, 0, 0, 0), 300).ToArray();
            File.WriteAllBytes(Path.Combine(loose, "RepeatSpan.DLG"), DialogueTables(repeatSpan, repeatTransition,
                new[] { "Global(\"RepeatedSpan\",\"GLOBAL\",1)" }, new string[0], new string[0]));
        }

        private static void CheckDialogueRoutes(WorldReferences index)
        {
            var ten=BranchEvidence.Locate(index,"TenResult","Ten.DLG",1).Single();
            Expect(!ten.Simple && ten.Hint.Contains("OR(10) 擇一〔隊伍持有 IT1 或 ") &&
                ten.Hint.Contains("或 隊伍持有 IT10〕；隊伍未持有 LAST"),"Multi-digit OR lost its boundary: "+ten.Hint);
            var items=BranchEvidence.Locate(index,"ItemsResult","Items.DLG",1);
            Expect(items.Length==2 && items.All(p=>p.Conditions.Length==0 && !p.Simple && !p.PlainOpening &&
                p.Actions.Single().Name.Equals("ItemsResult",StringComparison.OrdinalIgnoreCase) &&
                p.Hint.Contains("狀態") && p.Hint.Contains("隊伍未持有 RING01") && !p.Hint.Contains("FAKE")),
                "Item-only DLG gate was lost or made editable");
            var first=items.Single(p=>p.Label.Contains("回應 0"));
            Expect(first.Hint.Contains("回應") && !items.Single(p=>p.Label.Contains("回應 1")).Hint.Contains("AXE01"),
                "Disabled response gate was used");
            foreach(var itemGate in new[]{first,BranchEvidence.Locate(index,"ItemsResult","Choices.BCS",1).Single()})
                Expect(itemGate.Hint.Contains("OR(2) 擇一〔隊伍持有 AXE01 或 隊伍未持有 BOW01〕") &&
                    itemGate.Hint.Contains("隊伍持有 STAFF") && !itemGate.Simple && itemGate.Conditions.Length==0,
                    "Alternative group swallowed the following item: "+itemGate.Hint);
            var broken=BranchEvidence.Locate(index,"ItemsResult","Items.DLG",2).Single();
            var gap=BranchEvidence.Locate(index,"GapResult","Gap.BCS",1).Single();
            Expect(new[]{broken,gap}.All(p=>!p.Simple && p.Hint.Contains("隊伍持有 KEEP") &&
                p.Hint.Contains("未判明") && !p.Hint.Contains("擇一〔")),"Damaged OR: "+broken.Hint+" / "+gap.Hint);
            Expect(!BranchEvidence.Locate(index,"ItemsResult","Items.DLG",3).Single().Hint.Contains("INNER"),
                "Nested invocation treated as an item gate");
            Console.WriteLine("PASS DLG and BCS item-only gates, negation, grouped OR, incomplete group and disabled reply");
            var alternatives=BranchEvidence.Locate(index,"AnyCounter","OrGate.DLG",13);
            Expect(alternatives.Length==2 && alternatives.All(b=>!b.Exact && !b.Derived),
                "An OR alternative cannot prove the counter's prior value.");
            var gate = index.Details("RouteGate").Single();
            var routes = index.DialogueRoutes(gate);
            Expect(routes.Length == 2, "Shared state/reply condition should resolve the two linked DLG branches.");
            var step = index.Details("RouteStep").Single();
            var count = index.Details("RouteCount").Single();
            Expect(index.DialogueRoutes(step).SequenceEqual(routes) && index.DialogueRoutes(count).SequenceEqual(routes),
                "Text reused across table types did not resolve the same branch objects by action and condition.");
            for (int i = 0; i < routes.Length; i++)
            {
                var branch = routes[i];
                Expect(branch.State == 0 && branch.Transition == i + 1 && branch.ActorText == 200 &&
                    branch.HasReply && branch.ReplyText == i + 501 && branch.HasStateTrigger && branch.HasReplyTrigger && branch.HasAction,
                    "Dialogue branch did not use the corresponding state range, trigger flags and string references.");
                Expect(branch.StateConditions.Single().Instruction == gate && branch.ReplyConditions.Single().Instruction == gate &&
                    branch.Actions.Select(action => action.Instruction).SequenceEqual(new[] { step, count, count }),
                    "Actions lost their order/instances or were treated as triggers despite sharing the source text.");
                Expect(branch.Ends == (i == 1) && branch.NextDialog == (i == 1 ? "" : "NEXTDG") &&
                    branch.NextState == (i == 1 ? -1 : 16), "Invalid next-state metadata or lingering end-branch fields.");
            }
            var writeOnly = index.DialogueRoutes(index.Details("OnlyWrite").Single()).Single();
            Expect(writeOnly.State == 1 && writeOnly.Transition == 0 && !writeOnly.HasReply && writeOnly.ReplyText == -1 &&
                !writeOnly.HasStateTrigger && !writeOnly.HasReplyTrigger && writeOnly.HasAction &&
                writeOnly.StateConditions.Length == 0 && writeOnly.ReplyConditions.Length == 0 && writeOnly.Actions.Length == 1,
                "A silent, unconditional action branch was dropped or read stale reply/trigger fields.");
            var conditionOnly = index.DialogueRoutes(index.Details("OnlyCondition").Single()).Single();
            Expect(conditionOnly.State == 3 && conditionOnly.Transition == 4 && conditionOnly.HasReplyTrigger &&
                !conditionOnly.HasAction && conditionOnly.Actions.Length == 0, "A condition-only branch picked up a disabled action.");
            foreach (string key in new[] { "OrphanState", "DisabledReply", "OrphanAction", "WrongLayout", "FirstGate",
                "WrongTargetArgument", "TruncatedWrite", "RepeatedSpan", "OverflowGate", "TableAlias" })
                Expect(index.DialogueRoutes(index.Details(key).Single()).Length == 0,
                    "Unlinked, malformed or non-dialogue reference acquired a branch: " + key);
            Expect(index.DialogueRoutes(null).Length == 0, "Null dialogue lookups should be empty.");
            foreach (string key in new[] { "TwoDice", "ThreeDice", "RandClock", "Taken", "NestedActor" })
                Expect(index.DialogueRoutes(index.Details(key).Single()).Length == 1, "Lost dialogue action: " + key);
            foreach (string key in new[] { "NotWrite", "ShortDice", "LongDice", "BigDice", "BigClock", "MissingTarget",
                "TruncatedOverride", "NegatedOverride", "MissingActor" })
                Expect(index.DialogueRoutes(index.Details(key).Single()).Length == 0, "Malformed action linked: " + key);
        }

        private static void CheckBg1DialogueRoutes(WorldReferences index)
        {
            var request=index.DialogueState("ARKION.DLG",1).Single();
            Expect(request.ActorText==15011 && request.Actions.Single().Instruction.Value==1 &&
                request.Actions.Single().Name.Equals("BD_ARKION_QUEST",StringComparison.OrdinalIgnoreCase),"Missing Arkion request");
            var turnedIn=BranchEvidence.Locate(index,"HELPARKION","ARKION.DLG",1).OrderBy(p=>p.State).ToArray();
            Expect(turnedIn.Select(p=>p.State).SequenceEqual(new[]{3,4}) &&
                turnedIn.All(p=>p.Conditions.Single().Instruction.Value==0 && p.Actions.Single().Instruction.Value==1) &&
                turnedIn[0].Hint.Contains("擇一〔隊伍持有 MISC80 或 隊伍持有 MISC79〕") &&
                turnedIn[1].Hint.Split(new[]{"OR(2)"},StringSplitOptions.None).Length==4 &&
                turnedIn[1].Hint.Contains("NumItemsPartyGT"),"Arkion handoffs merged or lost a quantity gate");
            Console.WriteLine("PASS ARKION S1 request, S3 and S4 distinct gates to 1");
            var scroll=BranchEvidence.Locate(index,"HELPFIREBEAD","FIREB1.DLG",2).Single();
            Expect(scroll.State==2 && scroll.Conditions.Length==0 && scroll.Hint.Contains("隊伍持有 SCRL75") &&
                scroll.Actions.Any(a=>a.Instruction.Value==2),"FIREB1 scroll was lost before the write to 2");
            var reply=BranchEvidence.Locate(index,"BD_PC_HEARD_OF_BELBEN","BDBETROR.DLG",1)
                .Single(p=>p.State==5 && p.Label.Contains("回應 15"));
            Expect(reply.Conditions.Length==0 && reply.Hint.Contains("回應") && reply.Hint.Contains("OR(2) 擇一") &&
                reply.Hint.Contains("CheckStatGT(Player1,16,CON)") && reply.Hint.Contains("CheckStatGT(Player1,16,STR)"),
                "BDBETROR response lost the ability alternatives");
            Console.WriteLine("PASS FIREB1 S2 SCRL75, BDBETROR S5 R15 CON or STR");
            var change = CheckDetail(index, "DrizztGnolls", "DRIZZT.DLG", "增減", 1, "增加 1");
            var branches = index.DialogueRoutes(change);
            var candidates = BranchEvidence.Locate(index,"DrizztGnolls","DRIZZT.DLG",1,change);
            var thirteen = BranchEvidence.Locate(index,"DRIZZTGNOLLS","DRIZZT.DLG",13);
            Expect(thirteen.Length==4 && thirteen.All(p=>p.Conditions.Any(c=>
                c.Name.Equals("DrizztGnolls",StringComparison.OrdinalIgnoreCase) && c.Instruction.Value==12) &&
                p.Actions.Any(a=>a.Instruction==change) && p.Hint.Contains("12 + 1 = 13")),
                "The post-battle counter must use the same reply's precondition and increment, not every use of the counter.");
            Expect(!BranchEvidence.Locate(index,"DRIZZTGNOLLS","DRIZZT.DLG",14).Any(p=>p.Hint.Contains("= 14")),
                "The counter result was extrapolated beyond its actual check.");
            Expect(candidates.Length==branches.Length && candidates.All(b=>b.Dialogue && !b.Simple) &&
                candidates.Count(b=>b.Label.Contains("狀態 6") && b.Label.Contains("台詞 #2459"))==1,
                "Dialogue branch diagnosis merged separate responses or inferred a conjunction.");
            foreach (var branch in branches)
                Expect(candidates.Any(b=>b.Label.StartsWith("狀態 "+branch.State+"　回應 "+branch.Transition) &&
                    b.Actions==branch.Actions && b.StateCount==branch.StateConditions.Length &&
                    b.Conditions.SequenceEqual(branch.StateConditions.Concat(branch.ReplyConditions))),
                    "Dialogue explanation crossed a state or response.");
            for (int i = 0; i < 3; i++)
            {
                var branch = branches.Single(candidate => candidate.State == 6 && candidate.Transition == 9 + i);
                Expect(branch.ActorText == 2450 && branch.HasReply && branch.ReplyText == 2459 + i &&
                    branch.NextDialog == "DRIZZT" && branch.NextState == 7 + i &&
                    branch.Actions.Count(action => action.Instruction == change) == 1,
                    "DRIZZT.DLG linked the wrong reply, actor text or action.");
            }
            var gate = CheckDetail(index, "HelpDrizzt", "DRIZZT.DLG", "判斷", 0, "= 0");
            var silent = index.DialogueRoutes(gate).Single(branch => branch.State == 5 && branch.Transition == 8);
            Expect(!silent.HasReply && silent.ReplyText == -1 && silent.ActorText == 2449 && silent.Ends &&
                branches.Contains(silent), "DRIZZT.DLG lost its silent S5 R8 path.");
            var first = branches.Single(branch => branch.State == 6 && branch.Transition == 9);
            var followed = index.DialogueState(first.NextDialog + ".DLG", first.NextState);
            Expect(followed.Select(route => route.Transition).SequenceEqual(new[] { 12, 13, 14, 15 }) &&
                followed.Select(route => route.ReplyText).SequenceEqual(new[] { 2462, 2462, 2463, 2464 }) &&
                followed.All(route => route.Source == "DRIZZT.DLG" && route.ActorText == 2451 && route.Actions.Length == 0) &&
                followed.Skip(2).All(route => !route.HasReplyTrigger && route.ReplyConditions.Length == 0),
                "DRIZZT.DLG S7 did not include its pure dialogue replies after S6 R9.");
            var older = followed[0].ReplyConditions.Single().Instruction;
            var earlier = followed[1].ReplyConditions.Single().Instruction;
            Expect(older.Evaluate(4) == true && older.Evaluate(3) == false && earlier.Evaluate(4) == false &&
                earlier.Evaluate(3) == true, "The same reply text incorrectly shared a chapter condition.");
            var parents = index.DialogueParents("drizzt.dlg", 10).Where(route => route.Source == "DRIZZT.DLG").ToArray();
            Expect(parents.Select(route => route.Transition).SequenceEqual(new[] { 12, 13, 16, 17, 20, 21 }) &&
                parents.Contains(followed[0]) && parents.Contains(followed[1]), "DRIZZT.DLG S10 lost one or more direct parents.");
        }

        private static void CheckBg2DialogueRoutes(WorldReferences index)
        {
            var change = CheckDetail(index, "DrizztFightBodhi", "C6DRIZZ1.DLG", "寫入", 1, "設為 1");
            var branches = index.DialogueRoutes(change).Where(candidate => candidate.State == 37).ToArray();
            Expect(branches.Select(branch => branch.Transition).SequenceEqual(Enumerable.Range(86, 5)) &&
                branches.All(branch => branch.ActorText == 53420 && !branch.HasReply && branch.ReplyText == -1 &&
                    branch.Actions.Count(action => action.Instruction == change) == 1),
                "C6DRIZZ1.DLG S37 R86–90 did not retain the specific DrizztFightBodhi writer.");
            Expect(branches.Select(branch => branch.NextDialog).SequenceEqual(new[] { "", "JANJ", "JAHEIRAJ", "KELDORJ", "VICONIJ" }) &&
                branches.Select(branch => branch.NextState).SequenceEqual(new[] { -1, 166, 475, 206, 150 }),
                "C6DRIZZ1.DLG S37 R86–90 did not preserve their distinct destinations.");
            var drizzt = index.DialogueState("C6DRIZZ1.DLG", 39).Single();
            var bruenor = index.DialogueState(drizzt.NextDialog + ".DLG", drizzt.NextState).Single();
            var wulfgar = index.DialogueState(bruenor.NextDialog + ".DLG", bruenor.NextState).Single();
            Expect(drizzt.ActorText == 53422 && drizzt.Transition == 92 && bruenor.Source == "C6BRUEN1.DLG" &&
                bruenor.State == 5 && bruenor.ActorText == 53423 && bruenor.Transition == 12 &&
                wulfgar.Source == "C6WULF1.DLG" && wulfgar.State == 2 && wulfgar.ActorText == 53424 && wulfgar.Transition == 2 &&
                index.DialogueParents(bruenor.Source, bruenor.State).Contains(drizzt) &&
                index.DialogueParents(wulfgar.Source, wulfgar.State).Contains(bruenor), "The three-actor dialogue lost a cross-file link.");
            var jan = index.DialogueState("JANJ.DLG", 166);
            Expect(jan.Select(route => route.Transition).SequenceEqual(new[] { 231, 232, 233, 234 }) &&
                jan.All(route => route.ActorText == 55993 && route.HasReplyTrigger && route.ReplyConditions.Length == 0) &&
                index.DialogueParents("JANJ.DLG", 166).Contains(branches[1]),
                "Missing Jan continuation or its non-GLOBAL party checks.");
        }

        private static void CheckInstalledSections(WorldReferences index)
        {
            var blood=index.DialogueState("JUGJER01.DLG",21).OrderBy(r=>r.Transition).ToArray();
            Expect(blood.Select(r=>r.Transition).SequenceEqual(new[]{56,57,58}) &&
                blood.All(r=>r.ActorText==33772 && r.StateConditions.Single().Instruction.Value==1) &&
                blood[0].ReplyText==33773 && blood[0].ReplyHint.Contains("MISC6Y") && blood[0].NextState==22 &&
                blood[0].Actions.Single().Instruction.Value==2 && blood.Skip(1).All(r=>r.Actions.Length==0 && r.ReplyHint=="") &&
                blood[2].NextState==26 && index.DialogueState("JUGJER01.DLG",26).Single().Actions.Single().Instruction.Value==0,
                "Jermien handoff, continue or withdraw");
            Console.WriteLine("PASS JUGJER01 S21 R56-58 and S26 withdrawal");
            var choice=BranchEvidence.Locate(index,"KIDNAP","FIRBAN02.DLG",2).Single(p=>p.State==4 && p.Label.Contains("回應 7"));
            Expect(choice.Hint.Contains("OR(2) 擇一") && choice.Hint.Contains("!Class(Player1,PALADIN)") &&
                choice.Hint.Contains("Kit(Player1,Blackguard)") && !choice.Simple,"FIRBAN02 response 7 missing alternatives");
            Expect(choice.Hint.Contains("Gender(Player1,MALE)") &&
                choice.Hint.Contains("擇一〔!Class(Player1,PALADIN) 或 Kit(Player1,Blackguard)〕"),
                "FIRBAN02 lost the separate Gender gate: "+choice.Hint);
            Console.WriteLine("PASS FIRBAN02 S4 R7 gender and class or kit");
            var ar0602 = CheckDetail(index, "BG1DrizztItem", "AR0602.BCS", "判斷", 0, "= 0");
            Expect(!BranchEvidence.Locate(index,"BG1DrizztItem","AR0602.BCS",0).Single().Simple,
                "OR and missing inventory tests cannot be treated as a full integer conjunction.");
            Expect(BranchEvidence.Locate(index,"BG1DrizztItem","AR0602.BCS",0).Single().Hint.Contains("SW1H15") &&
                BranchEvidence.Locate(index,"BG1DrizztItem","AR0602.BCS",0).Single().Hint.Contains("OR(3)"),
                "Missing the separate party inventory and alternative checks.");
            var locations=BranchEvidence.Locate(index,"BD_HAVE_SOD","AR0808.BCS",1);
            Expect(locations.Length==2 && locations.All(c=>c.Simple && c.Exact && c.Conditions.Length==2) &&
                locations.Select(b=>b.Label).SequenceEqual(new[]{"腳本條件 8","腳本條件 9"}),
                "AR0808 has two independent pairs of simple integer conditions.");
            Expect(BranchEvidence.Locate(index,"BD_SOD_IMPORT_01","AR0808.BCS",2).Single().Label=="腳本條件 8" &&
                BranchEvidence.Locate(index,"BD_SOD_IMPORT_02","AR0808.BCS",2).Single().Label=="腳本條件 9",
                "Reverse lookup of an output should preserve its writing block.");
            CheckConditionNames(CheckSectionLabels(index, ar0602, "腳本條件 3").Single(), "BG1DrizztItem");
            CheckSectionLabels(index, CheckDetail(index, "BG1DrizztItem", "AR0602.BCS", "寫入", 1, "設為 1"));
            var death = CheckDetail(index, "SPRITE_IS_DEADAataqahOgre", "AR0602.BCS", "判斷", null, "死亡紀錄");
            CheckConditionNames(CheckSectionLabels(index, death, "腳本條件 8").Single(), "SPRITE_IS_DEADAataqahOgre");
            var ar0808 = CheckDetail(index, "BD_SOD_IMPORT_01", "AR0808.BCS", "判斷", 1, "= 1");
            CheckConditionNames(CheckSectionLabels(index, ar0808, "腳本條件 8").Single(), "BD_HAVE_SOD", "BD_SOD_IMPORT_01");
            CheckInstalledWriting(index, "BD_SOD_IMPORT_01", "AR0808.BCS", 2, 1, "腳本條件 8", "BD_HAVE_SOD", "BD_SOD_IMPORT_01");
            CheckInstalledWriting(index, "EdwinTalkedAboutScroll", "EDWIN.BCS", 3, 2, "腳本條件 19", "EdwinTalkedAboutScroll");
            var importPrerequisite = CheckDetail(index, "BD_HAVE_SOD", "BDSODIMP.BCS", "判斷", 1, "= 1");
            var allImports = CheckSectionLabels(index, importPrerequisite,
                Enumerable.Range(1, 11).Select(number => "腳本條件 " + number).ToArray());
            Expect(BranchEvidence.Locate(index,"BD_HAVE_SOD","BDSODIMP.BCS",1).All(p=>!p.Simple &&
                p.Hint.Contains("PartyHasItem")),"An import route dropped the required party item.");
            for (int i = 0; i < allImports.Length; i++)
                CheckConditionNames(allImports[i], "BD_HAVE_SOD", "BD_SOD_IMPORT_" + (i + 1).ToString("00"));
            var reunion = CheckDetail(index, "BG1DrizztItem", "C6DRIZZ1.DLG", "判斷", 0, "= 0");
            CheckConditionNames(CheckSectionLabels(index, reunion, "對話狀態條件 3").Single(), "BG1DrizztItem");
            var bodhi = CheckDetail(index, "WorkingForBodhi", "C6DRIZZ1.DLG", "判斷", 1, "= 1");
            CheckSectionLabels(index, bodhi, "對話回應條件 47", "對話回應條件 81");
            Expect(index.Sections(bodhi).All(section => section.Actions.Length == 0), "Dialogue actions were assigned to conditions.");
        }

        private static void CheckInstalledWriting(WorldReferences index, string name, string source, int written, int checkedValue,
            string label, params string[] names)
        {
            var read = CheckDetail(index, name, source, "判斷", checkedValue, "");
            var write = CheckDetail(index, name, source, "寫入", written, "");
            var sections = index.WritingSections(write);
            Expect(sections.Length == 1 && sections[0].Label == label && index.Sections(read).Contains(sections[0]),
                "Missing installed writing section for " + name + " in " + source);
            CheckConditionNames(sections[0], names);
            Expect(sections[0].Actions.Count(action => action.Name.Equals(name, StringComparison.OrdinalIgnoreCase) &&
                action.Instruction == write && action.Response == 1) == 1, "Unexpected installed writing response for " + name);
        }

        private static void CheckEvaluation(WorldReferences index, string name, string source, bool known,
            int? current, bool? expected)
        {
            CheckEvaluation(index.Details(name).Single(item => item.Source == source), known, current, expected);
        }

        private static void CheckPairs(WorldReferences index)
        {
            foreach (string key in new[] { "A", "A > A" })
            {
                var comparisons=index.Details(key).Where(r=>r.Source=="PairNames.DLG").ToArray();
                Expect(comparisons.Length==2 && comparisons.Select(r=>r.Expression).Distinct().Count()==2 &&
                    comparisons.Single(r=>r.LeftKey=="A > A").EvaluatePair(1,0)==true &&
                    comparisons.Single(r=>r.LeftKey=="A").EvaluatePair(0,1)==false,
                    "Different operand pairs collapsed into the same displayed comparison");
            }
            foreach (string key in new[] { "PairLeft", "pAiRrIgHt" })
            {
                var greater = CheckPair(index, key, "PairGT.BCS", "PairLeft > PairRight",
                    "PairLeft", "PairRight", Int32.MaxValue, Int32.MinValue, true);
                Expect(greater.EvaluatePair(Int32.MinValue, Int32.MaxValue) == false &&
                    greater.EvaluatePair(null, 0) == null && greater.EvaluatePair(0, null) == null,
                    "BCS greater comparison should respect extrema and require both values.");
            }

            var notLess = CheckPair(index, "PairRight", "PairLT.BCS", "PairLeft ≥ PairRight",
                "PairLeft", "PairRight", 0, 0, true);
            Expect(notLess.EvaluatePair(-1, 0) == false, "BCS negation did not respect operand order.");
            CheckPair(index, "solo", "PairEQ.BCS", "Solo ≠ SOLO", "Solo", "SOLO", 0, 0, false);
            Expect(index.Details("solo").Count(detail => detail.Source == "PairEQ.BCS") == 1,
                "A comparison against the same key should be indexed once.");
            var compareLeft = index.Details("dlgleft").Where(detail => detail.Source == "PairConditions.DLG").ToArray();
            var compareRight = index.Details("DLGRIGHT").Where(detail => detail.Source == "PairConditions.DLG").ToArray();
            Expect(compareLeft.Length == 3 && compareLeft.Select(detail => detail.Expression).SequenceEqual(
                compareRight.Select(detail => detail.Expression)), "Pair lookup or case-insensitive deduplication failed.");
            CheckPair(index, "DLGRIGHT", "PairConditions.DLG", "DlgLeft > DlgRight", "DlgLeft", "DlgRight", 2, 1, true);
            var dlgLess = CheckPair(index, "DLGRIGHT", "PairConditions.DLG", "DlgRight < DlgLeft",
                "DlgRight", "DlgLeft", 1, 2, true);
            var dlgNotEqual = CheckPair(index, "DLGRIGHT", "PairConditions.DLG", "DlgLeft ≠ DlgRight",
                "DlgLeft", "DlgRight", 0, 0, false);
            Expect(dlgLess.EvaluatePair(2, 1) == false && dlgNotEqual.EvaluatePair(1, 2) == true,
                "Dialogue comparison lost operand order or negation.");
            CheckPair(index, "CommentRight", "PairComments.DLG", "CommentLeft = CommentRight",
                "CommentLeft", "CommentRight", 1, 1, true);

            foreach (string name in new[] { "PairBadFlags", "PairOutside", "ExtraOperand", "DynamicOperand",
                "HiddenOperand", "CommentedOperand", "EmptyOperand", "TooLongOperand", "LeadingSpace", "NestedOperand",
                "PairAction", "AddedValue", "TimedValue" })
                Expect(index.Details(name).All(detail => !detail.IsPair && detail.EvaluatePair(1, 1) == null),
                    "Invalid pair comparison for " + name);
            CheckDetail(index, "AddedValue", "PairInvalid.DLG", "增減", null, "加上 PairRight");
            CheckDetail(index, "TimedValue", "PairInvalid.DLG", "計時", null, "已到期");
        }

        private static WorldReference CheckPair(WorldReferences index, string name, string source, string expression,
            string leftKey, string rightKey, int left, int right, bool expected)
        {
            var detail = CheckDetail(index, name, source, "判斷", null, expression);
            Expect(detail.IsPair && detail.LeftKey == leftKey && detail.RightKey == rightKey,
                "Operand order or spelling changed for " + detail.Expression);
            Expect(detail.EvaluatePair(left, right) == expected, "Unexpected pair result for " + detail.Expression);
            CheckEvaluation(detail, false, left, null);
            return detail;
        }

        private static void CheckEvaluation(WorldReference detail, bool known, int? current, bool? expected)
        {
            Expect(detail.CanEvaluate == known && detail.Evaluate(current) == expected,
                "Unexpected condition result for " + detail.Expression + " in " + detail.Source + " at " + current);
        }

        private static void CheckChangedResult(WorldReference detail, int before, int after, bool beforeMatches)
        {
            CheckEvaluation(detail, true, before, beforeMatches);
            CheckEvaluation(detail, true, after, !beforeMatches);
        }

        private static WorldReference CheckDetail(WorldReferences index, string name, string source, string kind, int? value, string clue)
        {
            WorldReference detail = index.Details(name).FirstOrDefault(item => item.Source.Equals(source, StringComparison.OrdinalIgnoreCase) &&
                item.Kind == kind && item.Value == value && item.Expression.Contains(clue));
            Expect(detail != null,
                "Missing detail for " + name + " in " + source + " with " + kind + " " + clue);
            return detail;
        }
    }
}
