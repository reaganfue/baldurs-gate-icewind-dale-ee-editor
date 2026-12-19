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

        private static byte[] Script(string name, int opcode = 16399, int value = 0, int flags = 0)
        {
            return Encoding.ASCII.GetBytes("SC\nCR\nCO\nTR\n" + opcode + " " + value + " " + flags + " 0 0 \"" + name +
                "\" \"\" OB\n0 0 0 0 0 0 0 0 0 0 0 0 \"\"OB\nTR\nCO\nRS\nRS\nCR\nSC\n");
        }

        private static byte[] ActionScript(string name, int action=30,string numbers="1 0 0 0 0")
        {
            const string obj = "0 0 0 0 0 0 0 0 0 0 0 0 \"\"OB\n";
            return Encoding.ASCII.GetBytes("SC\r\nCR\nCO\nCO\nRS\nRE\n100AC\n"+action+"OB\n" + obj + "OB\n" + obj + "OB\n" + obj +
                numbers + "\"" + name + "\" \"\" AC\nRE\nRS\nCR\nSC\n");
        }

        private static byte[] Dialogue(string script, bool invalidSize = false)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(script);
            using (var data = new MemoryStream())
            using (var writer = new BinaryWriter(data))
            {
                writer.Write(Encoding.ASCII.GetBytes("DLG V1.0"));
                foreach (uint field in new uint[] { 0, 52, 0, 52, 52, 1, 60, 0, 60, 0, 0, 60,
                    invalidSize ? (uint)bytes.Length + 1 : (uint)bytes.Length }) writer.Write(field);
                writer.Write(bytes);
                return data.ToArray();
            }
        }

        private static void Archives(string root)
        {
            byte[] script = Script("GLOBALOldCopy");
            byte[] dialog = Dialogue("Global(\"CaseKey\",\"GLOBAL\",1)\n" +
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
                writer.Write(Encoding.ASCII.GetBytes("Speech\0\0"));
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
                CheckDetail(installed, "BG1DrizztItem", "AR0602.BCS", "判斷", 0, "= 0");
                CheckDetail(installed, "BG1DrizztItem", "AR0602.BCS", "寫入", 1, "設為 1");
                CheckDetail(installed, "BG1DrizztItem", "C6DRIZZ1.DLG", "判斷", 0, "= 0");
                CheckDetail(installed, "BG1DrizztItem", "C6DRIZZ1.DLG", "判斷", 1, "= 1");
                CheckDetail(installed, "AerieRomanceActive", "AERIE.BCS", "判斷", 2, "= 2");
                CheckDetail(installed, "AerieRomanceActive", "AERIE.DLG", "寫入", 1, "設為 1");
                CheckDetail(installed, "ViconiaRomanceActive", "BAERIE.DLG", "判斷", 1, "≠ 1");
                CheckDetail(installed, "MindTestGood", "ELEARB11.DLG", "判斷", null, "> MindTestBad");
                return;
            }
            if (args.Length == 2 && args[0] == "--installed-bg1")
            {
                WorldReferences installed = WorldReferences.Load(args[1], "zh_CN");
                CheckDetail(installed, "HelpDrizzt", "GNOLLDR.BCS", "寫入", 1, "設為 1");
                CheckDetail(installed, "HelpDrizzt", "DRIZZT.DLG", "判斷", 0, "= 0");
                CheckDetail(installed, "SPRITE_IS_DEADMULAHEY", "AR5404.BCS", "判斷", null, "死亡紀錄");
                CheckDetail(installed, "SPRITE_IS_DEADNIMBUL", "RASAAD.DLG", "判斷", null, "死亡紀錄");
                Expect(!installed.Sources("NashkelMinesQuest").Contains("AR5400.BCS"), "An area variable was mistaken for GLOBAL.");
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

            File.WriteAllBytes(Path.Combine(loose, "Speech.DLG"), Dialogue("Global(\"Bogus\",\"GLOBAL\",1)", true));
            index = WorldReferences.Load(root, "zh_CN");
            Expect(index.Readable && index.Incomplete && index.Warning.Contains("Speech.DLG"), "Malformed payload did not signal partial read.");
            Expect(index.Sources("caseKEY").SequenceEqual(new[] { "Example.BCS" }) && index.Sources("Bogus").Length == 0,
                "Unreadable loose resource should suppress the archive copy and never index truncated data.");
            Expect(index.Details("caseKEY").All(entry => entry.Source == "Example.BCS") && index.Details("Bogus").Length == 0,
                "Detailed references from a suppressed archive copy leaked into results.");

            File.WriteAllBytes(Path.Combine(loose, "Broken.BCS"), Encoding.ASCII.GetBytes("SC\nCR\nCO\nTR\n16399 0 0 0 0 \"GLOBALBroken\nTR\nSC\n"));
            index = WorldReferences.Load(root, "zh_CN");
            Expect(index.Warning.Contains("Broken.BCS") && index.Sources("Broken").Length == 0,
                "An incomplete compiled record looked like a successful scan.");

            index = WorldReferences.Load(Path.Combine(root, "missing"), "zh_CN");
            Expect(!index.Readable && index.Incomplete && index.Warning.Length > 0, "Missing installation looked like an empty scan.");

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

        private static void CheckDetail(WorldReferences index, string name, string source, string kind, int? value, string clue)
        {
            WorldReference[] details = index.Details(name);
            Expect(details.Any(item => item.Source.Equals(source, StringComparison.OrdinalIgnoreCase) &&
                item.Kind == kind && item.Value == value && item.Expression.Contains(clue)),
                "Missing detail for " + name + " in " + source + " with " + kind + " " + clue);
        }
    }
}
