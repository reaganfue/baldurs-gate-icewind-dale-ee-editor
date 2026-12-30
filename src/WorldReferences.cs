using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace ThreeRealms
{
    internal enum GlobalComparison
    {
        None,
        Equal,
        GreaterThan,
        LessThan
    }

    internal sealed class WorldReference
    {
        private readonly GlobalComparison comparison;
        private readonly bool negated;

        internal WorldReference(string source, string kind, string expression, int? value,
            GlobalComparison comparison = GlobalComparison.None, bool negated = false, string leftKey = null,
            string rightKey = null, bool increment = false)
        {
            Source = source;
            Kind = kind;
            Expression = expression;
            Value = value;
            LeftKey = leftKey;
            RightKey = rightKey;
            IsIncrement = increment;
            this.comparison = comparison;
            this.negated = negated;
        }

        internal string Source { get; private set; }
        internal string Kind { get; private set; }
        internal string Expression { get; private set; }
        internal int? Value { get; private set; }
        internal string LeftKey { get; private set; }
        internal string RightKey { get; private set; }
        internal bool IsPair { get { return LeftKey != null && RightKey != null; } }
        internal bool IsIncrement { get; private set; }
        internal bool RequiresValue { get { return CanEvaluate && comparison == GlobalComparison.Equal && !negated; } }
        internal bool CanEvaluate { get { return comparison != GlobalComparison.None && Value.HasValue; } }

        internal bool? Evaluate(int? value)
        {
            if (!CanEvaluate || !value.HasValue) return null;
            return Compare(value.Value, Value.Value);
        }

        internal bool? EvaluatePair(int? left, int? right)
        {
            if (!IsPair || !left.HasValue || !right.HasValue) return null;
            return Compare(left.Value, right.Value);
        }

        private bool? Compare(int left, int right)
        {
            bool matches;
            switch (comparison)
            {
                case GlobalComparison.Equal: matches = left == right; break;
                case GlobalComparison.GreaterThan: matches = left > right; break;
                case GlobalComparison.LessThan: matches = left < right; break;
                default: return null;
            }
            return negated ? !matches : matches;
        }
    }

    internal sealed class SectionCondition
    {
        internal readonly string Name;
        internal readonly WorldReference Instruction;

        internal SectionCondition(string name, WorldReference instruction)
        {
            Name = name;
            Instruction = instruction;
        }
    }

    internal sealed class SectionAction
    {
        internal readonly string Name;
        internal readonly WorldReference Instruction;
        internal readonly int Response;

        internal SectionAction(string name, WorldReference instruction, int response)
        {
            Name = name;
            Instruction = instruction;
            Response = response;
        }
    }

    internal sealed class ReferenceSection
    {
        private static readonly SectionAction[] NoActions = new SectionAction[0];
        private readonly string category;
        private readonly int number;
        internal readonly SectionCondition[] Conditions;
        // The index omits unsupported triggers and de-duplicates identical checks.
        // Only a complete one-to-one list of integer tests permits an AND summary.
        internal bool SimpleConjunction { get; private set; }

        internal string Unverified { get; private set; }
        internal void CheckCoverage(int triggerCount, string hints)
        {
            SimpleConjunction = triggerCount == Conditions.Length && Conditions.Length != 0 &&
                Conditions.All(c => c.Instruction.CanEvaluate || c.Instruction.IsPair);
            Unverified = hints;
        }

        internal ReferenceSection(string category, int number, SectionCondition[] conditions)
        {
            this.category = category;
            this.number = number;
            Conditions = conditions;
            Actions = NoActions;
        }

        internal string Label { get { return category + " " + number.ToString(CultureInfo.InvariantCulture); } }
        internal SectionAction[] Actions { get; private set; }

        internal void AttachActions(List<SectionAction> actions)
        {
            if (actions.Count > 0) Actions = actions.ToArray();
        }
    }

    internal sealed class DialogueRoute
    {
        internal readonly int State, Transition, ActorText, ReplyText, NextState;
        internal readonly bool HasReply, HasStateTrigger, HasReplyTrigger, HasAction, Ends;
        internal readonly string Source, NextDialog;
        internal readonly SectionCondition[] StateConditions, ReplyConditions;
        internal readonly bool PlainState, PlainReply, PlainIncrement, PlainSet;
        internal readonly string StateHint, ReplyHint;
        internal readonly string StateTest, ReplyTest, ActionText;
        internal readonly SectionAction[] Actions;

        internal DialogueRoute(string source, int state, int transition, int actorText, int replyText, bool hasStateTrigger, uint flags,
            string nextDialog, int nextState, SectionCondition[] stateConditions, SectionCondition[] replyConditions,
            SectionAction[] actions, bool plainState=false, bool plainReply=false, bool plainIncrement=false,
            string stateHint="", string replyHint="", bool plainSet=false, string stateTest=null, string replyTest=null,
            string actionText=null)
        {
            Source = source;
            State = state;
            Transition = transition;
            ActorText = actorText;
            HasReply = (flags & 1) != 0;
            ReplyText = HasReply ? replyText : -1;
            HasStateTrigger = hasStateTrigger;
            HasReplyTrigger = (flags & 2) != 0;
            HasAction = (flags & 4) != 0;
            Ends = (flags & 8) != 0;
            NextDialog = Ends ? "" : nextDialog;
            NextState = Ends ? -1 : nextState;
            StateConditions = stateConditions;
            ReplyConditions = replyConditions;
            PlainState = plainState;
            PlainReply = plainReply;
            PlainIncrement = plainIncrement;
            PlainSet = plainSet;
            StateHint = stateHint;
            ReplyHint = replyHint;
            StateTest = hasStateTrigger ? stateTest : "";
            ReplyTest = HasReplyTrigger ? replyTest : "";
            ActionText = HasAction ? actionText : "";
            Actions = actions;
        }
    }

    internal sealed class WorldReferences
    {
        private const ushort Script = 1007, Dialogue = 1011;
        private const uint IndexMask = 0x3fff;
        private const int ResourceLimit = 8 * 1024 * 1024;
        private const string Global = "GLOBAL";
        private const string DeathPrefix = "SPRITE_IS_DEAD";
        private const string Pair = "\"(?<first>[^\"\r\n]*)\"[ \t]*\"(?<second>[^\"\r\n]*)\"";
        private const string DialogueSpace = @"\s*(?:(?>//[^\r\n]*|/\*[\s\S]*?\*/)\s*)*";
        private static readonly Encoding ScriptEncoding = Encoding.GetEncoding(28591);
        private static readonly Regex TriggerRecord = new Regex(
            @"^(?:(?<boundary>CR|CO|RS|RE)\r?$|TR\r?\n(?=[0-9])(?:(?<opcode>[0-9]+)[ \t]+(?<value>-?[0-9]+)[ \t]+(?<flags>-?[0-9]+)(?:[ \t]+-?[0-9]+){2}[ \t]*" + Pair +
            @"[ \t]*OB\r?\n[^\r\n]*OB\r?\nTR\b|(?<invalid>)))",
            RegexOptions.Multiline | RegexOptions.CultureInvariant);
        private static readonly Regex ActionRecord = new Regex(
            @"^(?:(?:(?<boundary>CR|CO|RS|TR)|(?<emptyResponse>[0-9]+)?(?<boundary>RE))\r?$|" +
            @"(?<weight>[0-9]+)?AC\r?\n(?=[0-9])(?:(?<opcode>[0-9]+)OB\r?\n[^\r\n]*OB\r?\nOB\r?\n[^\r\n]*OB\r?\nOB\r?\n[^\r\n]*OB\r?\n" +
            @"(?<value>-?[0-9]+)(?:[ \t]+-?[0-9]+){2}[ \t]+(?<secondInt>-?[0-9]+)[ \t]+(?<thirdInt>-?[0-9]+)[ \t]*" +
            Pair + @"[ \t]*AC[ \t]*\r?$|(?<invalid>)))",
            RegexOptions.Multiline | RegexOptions.CultureInvariant);
        private static readonly Regex DialogueToken = new Regex(
            @"(?<comment>//[^\r\n]*|/\*[\s\S]*?(?:\*/|\z))|""(?:\\[\s\S]|[^""\\])*(?:""|\\?\z)|[a-zA-Z_][a-zA-Z_0-9]*|[0-9]+|\S",
            RegexOptions.CultureInvariant);
        private static readonly Regex DialoguePair = new Regex(
            @"\G\s*\(\s*""(?<first>[^""\r\n\\]*)""\s*,\s*""(?<second>[^""\r\n\\]*)""\s*[,)]",
            RegexOptions.CultureInvariant);
        private static readonly Regex DialogueComparisonArguments = new Regex(
            @"\G" + DialogueSpace + @"\(" + DialogueSpace + @"""(?<first>[^""\r\n\\]*)""" + DialogueSpace +
            "," + DialogueSpace + @"""(?<second>[^""\r\n\\]*)""" + DialogueSpace + @"\)", RegexOptions.CultureInvariant);
        private static readonly Regex DialogueSecondPair = new Regex(
            @"\G\s*""(?<first>[^""\r\n\\]*)""\s*,\s*""(?<second>[^""\r\n\\]*)""\s*[,)]",
            RegexOptions.CultureInvariant);
        private static readonly Regex DialogueValue = new Regex(
            @"\G\s*(?<value>[+-]?[0-9]+|[a-zA-Z_][a-zA-Z_0-9]*)\s*\)", RegexOptions.CultureInvariant);
        private static readonly Regex DialogueObject = new Regex(
            @"\G\s*(?:""[^""\r\n]+""|\[[a-zA-Z_0-9.]+\]|[a-zA-Z_][a-zA-Z_0-9]*(?:\s*\(\s*[a-zA-Z_][a-zA-Z_0-9]*\s*\))?)\s*\)",
            RegexOptions.CultureInvariant);
        private static readonly Regex RandomArguments = new Regex(
            @"\G\s*(?<one>[+-]?[0-9]+|[a-zA-Z_][a-zA-Z_0-9]*)\s*,\s*(?<two>[+-]?[0-9]+|[a-zA-Z_][a-zA-Z_0-9]*)(?:\s*,\s*(?<extra>[+-]?[0-9]+))?\s*\)",
            RegexOptions.CultureInvariant);
        private static readonly Regex DialogueDead = new Regex(
            @"\G\s*\(\s*""(?<name>[^""\r\n\\]+)""\s*\)", RegexOptions.CultureInvariant);

        // BCS stores the six-character namespace before the name. IDs match the EE ACTION/TRIGGER tables.
        private static readonly Dictionary<int, string> TriggerCalls = new Dictionary<int, string> {
            { 0x400f, "Global" }, { 0x4034, "GlobalGT" }, { 0x4035, "GlobalLT" }, { 0x403f, "GlobalTimerExact" },
            { 0x4040, "GlobalTimerExpired" }, { 0x4041, "GlobalTimerNotExpired" }, { 0x4051, "Dead" },
            { 0x4098, "GlobalsEqual" }, { 0x4099, "GlobalsGT" }, { 0x409a, "GlobalsLT" },
            { 0x40b5, "RealGlobalTimerExact" }, { 0x40b6, "RealGlobalTimerExpired" },
            { 0x40b7, "RealGlobalTimerNotExpired" }, { 0x40e5, "Switch" }
        };
        private static readonly Dictionary<int, string> ActionCalls = new Dictionary<int, string> {
            { 30, "SetGlobal" }, { 109, "IncrementGlobal" }, { 115, "SetGlobalTimer" }, { 141, "GivePartyGoldGlobal" },
            { 165, "AddexperiencePartyGlobal" }, { 255, "AddGlobals" }, { 268, "RealSetGlobalTimer" },
            { 335, "SetTokenGlobal" }, { 364, "SetGlobalRandom" }, { 377, "SetGlobalTimerRandom" },
            { 380, "TakeObjectGoldGlobal" }, { 381, "GiveObjectGoldGlobal" }, { 446, "IncrementGlobalOnce" }
        };
        private static readonly Dictionary<string, string> DialogueCalls = TriggerCalls.Values.Concat(ActionCalls.Values)
            .Concat(new[] { "SetGlobalRandomPlus", "IncrementGlobalOnceEx" })
            .ToDictionary(call => call, StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, HashSet<string>> index =
            new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, List<WorldReference>> details =
            new Dictionary<string, List<WorldReference>>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, List<ReferenceSection>> sections =
            new Dictionary<string, List<ReferenceSection>>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, List<DialogueRoute>> dialogueRoutes =
            new Dictionary<string, List<DialogueRoute>>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> ambiguousDialogues = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> knownDialogues = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string,string> containerTransfers =
            new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);

        // Identify a single container checking and consuming its own item. A party check
        // or an unrelated DestroyItem in another rule cannot supply the same evidence.
        internal bool ContainerTransfer(string source,string key,string item)
        {
            string value;
            return containerTransfers.TryGetValue(source,out value) &&
                String.Equals(value,key+"/"+item,StringComparison.OrdinalIgnoreCase);
        }

        void IndexTransfer(string name,string script)
        {
            if(script.Length>2048 || !script.Contains("\n16501 ")) return;
            var tests=TriggerRecord.Matches(script).Cast<Match>().Where(m=>m.Groups["opcode"].Success).ToArray();
            if(tests.Length!=2) return;
            string global=tests[0].Groups["first"].Value, item=tests[1].Groups["first"].Value;
            if(!global.StartsWith("GLOBAL",StringComparison.OrdinalIgnoreCase)) return;

            // Require one IF/THEN, Contains(item,Myself), and one unconditional response
            // setting the flag and consuming that item. All three action targets must be empty.
            const string empty="0 0 0 0 0 0 0 0 0 0 0 0 \"\"OB\n";
            const string targets="OB\n"+empty+"OB\n"+empty+"OB\n"+empty;
            string expected="SC\nCR\nCO\nTR\n16399 0 0 0 0 \""+global+"\" \"\" OB\n"+empty+
                "TR\nTR\n16501 0 0 0 0 \""+item+"\" \"\" OB\n0 0 0 0 0 0 0 1 0 0 0 0 \"\"OB\n"+
                "TR\nCO\nRS\nRE\n100AC\n30"+targets+"1 0 0 0 0\""+global+"\" \"\" AC\nAC\n"+
                "169"+targets+"0 0 0 0 0\""+item+"\" \"\" AC\nRE\nRS\nCR\nSC";
            if(script.Replace("\r\n","\n")==expected) containerTransfers[name]=global.Substring(6)+"/"+item;
        }
        private readonly Dictionary<string, Dictionary<int, List<DialogueRoute>>> dialogueParents =
            new Dictionary<string, Dictionary<int, List<DialogueRoute>>>(StringComparer.OrdinalIgnoreCase);
        private static readonly DialogueRoute[] NoRoutes = new DialogueRoute[0];
        private string[] dialogueSources = new string[0];
        private readonly List<string> failures = new List<string>();
        private int failureCount, resourcesRead;
        private bool emptyArchiveIndex;
        private readonly HashSet<string> overrides=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        internal bool IsOverride(string source) {return overrides.Contains(source);}

        internal IEnumerable<string> Names { get { return index.Keys; } }
        // Dead("script") is evidence for discovery but is not a direct global variable reference.
        internal IEnumerable<string> DeathKeys { get { return details.Keys.Where(k=>
            k.Length>DeathPrefix.Length && k.StartsWith(DeathPrefix,StringComparison.OrdinalIgnoreCase)); } }
        internal bool Readable { get { return resourcesRead > 0 || (emptyArchiveIndex && !Incomplete); } }
        internal bool Incomplete { get { return failureCount > 0; } }
        internal string ReadFailures
        {
            get
            {
                return Incomplete ? "有 " + failureCount.ToString(CultureInfo.InvariantCulture) + " 項資源無法讀取（" +
                    String.Join("、", failures) + "）。" : "";
            }
        }
        internal string LocalizedFailures(UiLanguage ui)
        {
            if(!ui.English || !Incomplete) return ReadFailures;
            return "Unreadable resources: "+failureCount+" ("+String.Join(", ",failures.Select(ui.Text))+"). ";
        }
        internal string LocalizedWarning(UiLanguage ui)
        {
            return ui.English ? LocalizedFailures(ui)+ui.Text("僅查安裝內主封存及覆寫資料夾中的 BCS、DLG 已辨識直接引用。未涵蓋獨立 DLC 封包、使用者資料夾及動態產生的名稱。") : Warning;
        }
        internal string Warning
        {
            get
            {
                const string scope = "僅查安裝內主封存及覆寫資料夾中的 BCS、DLG 已辨識直接引用。未涵蓋獨立 DLC 封包、使用者資料夾及動態產生的名稱。";
                return ReadFailures + scope;
            }
        }

        internal string GameId { get; private set; }
        internal static WorldReferences Load(string root, string language)
        {
            var result = new WorldReferences();
            if (String.IsNullOrWhiteSpace(root))
            {
                result.Fail("遊戲安裝位置");
                return result;
            }

            var loose = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                root = Path.GetFullPath(root);
                var profile=GameProfile.All.FirstOrDefault(g=>g.IsValidInstall(root));
                if(profile!=null) result.GameId=profile.Id;
                result.FindLoose(root, "override", loose);
                if (!String.IsNullOrEmpty(language))
                {
                    if (!Regex.IsMatch(language, @"\A[A-Za-z0-9_-]+\z")) result.Fail("語系覆寫");
                    else result.FindLoose(root, Path.Combine("lang", language, "override"), loose);
                }
                result.ScanKey(root, loose);
            }
            catch (Exception ex)
            {
                if (!IsReadError(ex)) throw;
                result.Fail("chitin.key");
            }

            foreach (var file in loose)
            {
                result.overrides.Add(file.Key);
                if(file.Key.EndsWith(".DLG",StringComparison.OrdinalIgnoreCase)) result.knownDialogues.Add(file.Key);
                try
                {
                    using (var reader = Open(CheckedPath(root, file.Value)))
                        result.ScanResource(reader, 0, reader.BaseStream.Length, file.Key);
                }
                catch (Exception ex)
                {
                    if (!IsReadError(ex)) throw;
                    result.Fail(file.Key);
                }
            }
            result.IndexDialogueParents();
            return result;
        }

        internal string[] Sources(string name)
        {
            HashSet<string> sources;
            return name != null && index.TryGetValue(name, out sources)
                ? sources.OrderBy(source => source, StringComparer.OrdinalIgnoreCase).ToArray() : new string[0];
        }

        internal WorldReference[] Details(string name)
        {
            List<WorldReference> entries;
            return name != null && details.TryGetValue(name, out entries) ? entries.ToArray() : new WorldReference[0];
        }

        internal ReferenceSection[] Sections(WorldReference instruction)
        {
            List<ReferenceSection> source;
            if (instruction == null || !sections.TryGetValue(instruction.Source, out source)) return new ReferenceSection[0];

            var matches = new List<ReferenceSection>();
            var matchingText = new Dictionary<SectionCondition[], bool>();
            foreach (ReferenceSection section in source)
            {
                // Multiple DLG rows can share the same condition text.
                bool contains;
                if (!matchingText.TryGetValue(section.Conditions, out contains))
                {
                    contains = section.Conditions.Any(condition => condition.Instruction == instruction);
                    matchingText.Add(section.Conditions, contains);
                }
                if (contains) matches.Add(section);
            }
            return matches.ToArray();
        }

        internal ReferenceSection[] WritingSections(WorldReference instruction)
        {
            // The existing same-section editor requires at least one variable condition.
            return ActionLocations(instruction).Where(s=>s.Conditions.Length>0).ToArray();
        }

        internal ReferenceSection[] ActionLocations(WorldReference instruction)
        {
            List<ReferenceSection> source;
            return instruction != null && sections.TryGetValue(instruction.Source, out source)
                ? source.Where(section => section.Actions.Any(action => action.Instruction == instruction)).ToArray()
                : new ReferenceSection[0];
        }

        internal DialogueRoute[] DialogueRoutes(WorldReference instruction)
        {
            return DialogueRoutes(instruction,false);
        }

        internal DialogueRoute[] DialogueRoutes(WorldReference instruction,bool includeLines)
        {
            List<DialogueRoute> source;
            return instruction != null && dialogueRoutes.TryGetValue(instruction.Source, out source)
                ? source.Where(route => (includeLines || route.Transition >= 0) && (route.StateConditions.Any(condition => condition.Instruction == instruction) ||
                    route.ReplyConditions.Any(condition => condition.Instruction == instruction) ||
                    route.Actions.Any(action => action.Instruction == instruction))).ToArray()
                : NoRoutes;
        }

        internal DialogueRoute[] DialogueState(string source, int state)
        {
            List<DialogueRoute> routes;
            int first = FindDialogueState(source, state, out routes);
            if (first < 0) return NoRoutes;
            int end = first + 1;
            while (end < routes.Count && routes[end].State == state) end++;
            var result = new DialogueRoute[end - first];
            routes.CopyTo(first, result, 0, result.Length);
            return result;
        }

        internal string MissingDestination(string source)
        {
            if (ambiguousDialogues.Contains(source)) return "對話檔有重名";
            if (!knownDialogues.Contains(source)) return "索引無此對話檔";
            return dialogueRoutes.ContainsKey(source) ? "找不到目標狀態" : "無可讀的狀態";
        }

        internal DialogueRoute[] DialogueParents(string source, int state)
        {
            Dictionary<int, List<DialogueRoute>> states;
            List<DialogueRoute> parents;
            return source != null && dialogueParents.TryGetValue(source, out states) && states.TryGetValue(state, out parents)
                ? parents.ToArray() : NoRoutes;
        }

        internal IEnumerable<DialogueRoute> AllDialogueRoutes()
        {
            foreach (string source in dialogueSources)
                foreach (DialogueRoute route in dialogueRoutes[source]) yield return route;
        }

        private int FindDialogueState(string source, int state, out List<DialogueRoute> routes)
        {
            routes = null;
            if (source == null || state < 0 || ambiguousDialogues.Contains(source) ||
                !dialogueRoutes.TryGetValue(source, out routes)) return -1;
            int low = 0, high = routes.Count;
            while (low < high)
            {
                int middle = low + (high - low) / 2;
                if (routes[middle].State < state) low = middle + 1;
                else high = middle;
            }
            return low < routes.Count && routes[low].State == state ? low : -1;
        }

        private void IndexDialogueParents()
        {
            dialogueSources = dialogueRoutes.Keys.Where(source => !ambiguousDialogues.Contains(source))
                .OrderBy(source => source, StringComparer.OrdinalIgnoreCase).ToArray();
            foreach (DialogueRoute route in AllDialogueRoutes())
            {
                if (route.Ends || route.NextState < 0 || route.NextDialog.Length == 0) continue;
                string target = route.NextDialog + ".DLG";
                List<DialogueRoute> destination;
                if (FindDialogueState(target, route.NextState, out destination) < 0) continue;
                Dictionary<int, List<DialogueRoute>> states;
                if (!dialogueParents.TryGetValue(target, out states))
                {
                    states = new Dictionary<int, List<DialogueRoute>>();
                    dialogueParents.Add(target, states);
                }
                List<DialogueRoute> parents;
                if (!states.TryGetValue(route.NextState, out parents))
                {
                    parents = new List<DialogueRoute>();
                    states.Add(route.NextState, parents);
                }
                parents.Add(route);
            }
        }

        internal string[] KeysForSource(string source)
        {
            if (String.IsNullOrEmpty(source)) return new string[0];
            return details.Where(entry => entry.Value.Any(reference => reference.Source.Equals(source, StringComparison.OrdinalIgnoreCase)))
                .Select(entry => entry.Key).OrderBy(key => key, StringComparer.OrdinalIgnoreCase).ToArray();
        }

        private void FindLoose(string root, string folder, Dictionary<string, string> files)
        {
            try
            {
                string path = CheckedPath(root, folder);
                if ((File.GetAttributes(path) & FileAttributes.Directory) == 0)
                    throw new InvalidDataException();
                foreach (string entry in Directory.EnumerateFiles(path))
                {
                    string name = Path.GetFileName(entry);
                    string extension = Path.GetExtension(name);
                    if (extension.Equals(".BCS", StringComparison.OrdinalIgnoreCase) ||
                        extension.Equals(".DLG", StringComparison.OrdinalIgnoreCase)) files[name] = Path.Combine(folder, name);
                }
            }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
            catch (Exception ex)
            {
                if (!IsReadError(ex)) throw;
                Fail(folder);
            }
        }

        private void ScanKey(string root, Dictionary<string, string> loose)
        {
            using (var key = Open(CheckedPath(root, "chitin.key")))
            {
                RequireHeader(key, "KEY V1  ");
                uint archives = key.ReadUInt32(), count = key.ReadUInt32();
                uint archiveTable = key.ReadUInt32(), resources = key.ReadUInt32();
                CheckRange(key.BaseStream.Length, archiveTable, archives * 12L);
                CheckRange(key.BaseStream.Length, resources, count * 14L);
                key.BaseStream.Position = resources;
                bool foundResource = false;
                var groups = new Dictionary<uint, List<KeyEntry>>();
                for (uint row = 0; row < count; row++)
                {
                    string code = ReadIdentifier(key, 8);
                    ushort type = key.ReadUInt16();
                    uint locator = key.ReadUInt32();
                    if (type != Script && type != Dialogue) continue;
                    foundResource = true;
                    if (code.Length == 0) { Fail("chitin.key"); continue; }
                    string name = code + (type == Script ? ".BCS" : ".DLG");
                    if (loose.ContainsKey(name)) continue;
                    if (type == Dialogue && !knownDialogues.Add(name)) ambiguousDialogues.Add(name);
                    uint archive = locator >> 20;
                    if (archive >= archives) { Fail(name); continue; }
                    List<KeyEntry> group;
                    if (!groups.TryGetValue(archive, out group))
                    {
                        group = new List<KeyEntry>();
                        groups.Add(archive, group);
                    }
                    group.Add(new KeyEntry { Name = name, Locator = ResourceKey(type, locator) });
                }
                emptyArchiveIndex = !foundResource;

                foreach (var group in groups.OrderBy(entry => entry.Key))
                {
                    string archiveName = "BIF " + group.Key.ToString(CultureInfo.InvariantCulture);
                    try
                    {
                        key.BaseStream.Position = archiveTable + group.Key * 12L + 4;
                        uint offset = key.ReadUInt32();
                        ushort size = key.ReadUInt16();
                        CheckRange(key.BaseStream.Length, offset, size);
                        key.BaseStream.Position = offset;
                        string relative = ReadIdentifier(key, size);
                        string archivePath = CheckedPath(root, relative);
                        archiveName = Path.GetFileName(archivePath);
                        using (var bif = Open(archivePath)) ScanArchive(bif, group.Value);
                    }
                    catch (Exception ex)
                    {
                        if (!IsReadError(ex)) throw;
                        Fail(archiveName);
                    }
                }
            }
        }

        private void ScanArchive(BinaryReader bif, List<KeyEntry> wanted)
        {
            RequireHeader(bif, "BIFFV1  ");
            uint count = bif.ReadUInt32();
            bif.ReadUInt32(); // Tiled entries use a different table and resource type.
            uint table = bif.ReadUInt32();
            CheckRange(bif.BaseStream.Length, table, count * 16L);
            bif.BaseStream.Position = table;
            var entries = new Dictionary<uint, ArchiveEntry>();
            for (uint row = 0; row < count; row++)
            {
                uint locator = bif.ReadUInt32(), offset = bif.ReadUInt32(), size = bif.ReadUInt32();
                ushort type = bif.ReadUInt16();
                bif.ReadUInt16();
                if (type == Script || type == Dialogue)
                    entries[ResourceKey(type, locator)] = new ArchiveEntry { Offset = offset, Size = size };
            }

            foreach (KeyEntry resource in wanted)
            {
                try
                {
                    ArchiveEntry entry;
                    if (!entries.TryGetValue(resource.Locator, out entry)) throw new InvalidDataException();
                    ScanResource(bif, entry.Offset, entry.Size, resource.Name);
                }
                catch (Exception ex)
                {
                    if (!IsReadError(ex)) throw;
                    Fail(resource.Name);
                }
            }
        }

        private void ScanResource(BinaryReader reader, long offset, long length, string name)
        {
            CheckRange(reader.BaseStream.Length, offset, length);
            if (length > ResourceLimit) throw new InvalidDataException();
            var found = new ResourceReferences(name);
            reader.BaseStream.Position = offset;
            if (name.EndsWith(".BCS", StringComparison.OrdinalIgnoreCase))
            {
                string script = ReadText(reader, (int)length).TrimEnd('\r', '\n', '\0');
                if ((!script.StartsWith("SC\n", StringComparison.Ordinal) && !script.StartsWith("SC\r\n", StringComparison.Ordinal)) ||
                    !script.EndsWith("\nSC", StringComparison.Ordinal)) throw new InvalidDataException();
                var conditionEnds = ScanScriptConditions(script, found);
                ScanScriptActions(script, found, conditionEnds);
                IndexTransfer(name,script);
            }
            else ScanDialogueResource(reader, offset, length, name, found);

            foreach (string variable in found.DirectNames)
            {
                HashSet<string> sources;
                if (!index.TryGetValue(variable, out sources))
                {
                    sources = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    index.Add(variable, sources);
                }
                sources.Add(name);
            }
            foreach (var entry in found.Entries)
            {
                List<WorldReference> references;
                if (!details.TryGetValue(entry.Key, out references))
                {
                    references = new List<WorldReference>();
                    details.Add(entry.Key, references);
                }
                references.AddRange(entry.Value.Values);
            }
            if (found.Sections.Count > 0)
            {
                List<ReferenceSection> source;
                if (sections.TryGetValue(name, out source)) source.AddRange(found.Sections);
                else sections.Add(name, found.Sections);
            }
            if (found.Routes.Count > 0)
            {
                List<DialogueRoute> source;
                if (dialogueRoutes.TryGetValue(name, out source)) source.AddRange(found.Routes);
                else dialogueRoutes.Add(name, found.Routes);
            }
            resourcesRead++;
        }

        private static void ScanDialogueResource(BinaryReader reader, long offset, long length, string source,
            ResourceReferences found)
        {
            CheckRange(length, 0, 48);
            RequireHeader(reader, "DLG V1.0");
            uint stateCount = reader.ReadUInt32(), stateOffset = reader.ReadUInt32();
            uint transitionCount = reader.ReadUInt32(), transitionOffset = reader.ReadUInt32();
            var states = new DialogueTable(stateOffset, stateCount, 16);
            var transitions = new DialogueTable(transitionOffset, transitionCount, 32);
            var tables = new DialogueTable[3];
            for (int table = 0; table < tables.Length; table++)
                tables[table] = new DialogueTable(reader.ReadUInt32(), reader.ReadUInt32(), 8);

            // Damage in the route metadata must leave the existing table-level reference lookup available.
            bool routeLayout = states.Fits(length) && transitions.Fits(length) && !states.Overlaps(transitions) &&
                !tables[0].Overlaps(tables[1]) && !tables[0].Overlaps(tables[2]) && !tables[1].Overlaps(tables[2]) &&
                tables.All(table => table.Fits(length) && !states.Overlaps(table) && !transitions.Overlaps(table));
            long bytesScanned = 0;
            var seenText = new Dictionary<ulong, DialogueText>();
            var rows = new[] { new Dictionary<int, DialogueText>(), new Dictionary<int, DialogueText>(), new Dictionary<int, DialogueText>() };
            for (int table = 0; table < tables.Length; table++)
            {
                DialogueTable layout = tables[table];
                if (layout.Count > 0) CheckRange(length, layout.Offset, layout.Size);
                bool triggerTable = table < 2;
                for (int row = 0; row < layout.Count; row++)
                {
                    reader.BaseStream.Position = offset + layout.Position(row);
                    uint textPosition = reader.ReadUInt32(), textLength = reader.ReadUInt32();
                    CheckRange(length, textPosition, textLength);
                    if (textLength == 0) continue;
                    ulong location = ((ulong)textPosition << 32) | textLength;
                    DialogueText text;
                    if (!seenText.TryGetValue(location, out text))
                    {
                        bytesScanned += textLength;
                        if (bytesScanned > ResourceLimit) throw new InvalidDataException();
                        reader.BaseStream.Position = offset + textPosition;
                        var actions = new List<SectionAction>();
                        var script = ReadText(reader, (int)textLength);
                        ScanDialogue(script, found, triggerTable, actions);
                        text = new DialogueText(found.TakeConditions(), actions.ToArray(), script);
                        seenText.Add(location, text);
                    }
                    if (triggerTable)
                        found.AddSection(table == 0 ? "對話狀態條件" : "對話回應條件", row + 1, text.Conditions);
                    // A short block without a GLOBAL can still gate a reply (alignment, price)
                    // or change its outcome. Keep it for route matching, not as a global reference.
                    bool hasReferences = text.Script!=null || (triggerTable ?
                        text.Conditions.Length>0 || text.Hint.Length>0 : text.Actions.Length>0);
                    if (routeLayout && hasReferences && textPosition >= 48 &&
                        !states.Overlaps(textPosition, textLength) && !transitions.Overlaps(textPosition, textLength) &&
                        !tables.Any(metadata => metadata.Overlaps(textPosition, textLength))) rows[table].Add(row, text);
                }
            }

            if (routeLayout) ReadDialogueRoutes(reader, offset, source, states, transitions, rows, found.Routes);
        }

        private static void ReadDialogueRoutes(BinaryReader reader, long offset, string source, DialogueTable states,
            DialogueTable transitions, Dictionary<int, DialogueText>[] rows, List<DialogueRoute> routes)
        {
            // Overlapping response spans can make a short resource expand into an unbounded number of routes.
            int pending = ResourceLimit / 32;
            for (int state = 0; state < states.Count; state++)
            {
                reader.BaseStream.Position = offset + states.Position(state);
                int actorText = reader.ReadInt32(), first = reader.ReadInt32(), count = reader.ReadInt32();
                int stateTrigger = reader.ReadInt32();
                var stateText = FindDialogueText(rows[0], stateTrigger);
                if (count == 0)
                {
                    routes.Add(new DialogueRoute(source, state, -1, actorText, -1, stateTrigger != -1, 0, "", -1,
                        stateText.Conditions, DialogueText.Empty.Conditions, DialogueText.Empty.Actions, stateHint:stateText.Hint));
                    continue;
                }
                if (first < 0 || count < 0 || first + (long)count > transitions.Count) continue;
                if (count > pending) { routes.Clear(); return; }
                pending -= count;
                for (int transition = first; transition < first + count; transition++)
                {
                    reader.BaseStream.Position = offset + transitions.Position(transition);
                    uint flags = reader.ReadUInt32();
                    int reply = reader.ReadInt32();
                    reader.ReadInt32(); // Journal string reference.
                    int trigger = reader.ReadInt32(), action = reader.ReadInt32();
                    var replyText = FindDialogueText(rows[1], (flags & 2) != 0 ? trigger : -1);
                    var actionText = FindDialogueText(rows[2], (flags & 4) != 0 ? action : -1);
                    bool ends = (flags & 8) != 0;
                    string nextDialog = ends ? "" : ReadIdentifier(reader, 8);
                    int nextState = ends ? -1 : reader.ReadInt32();
                    routes.Add(new DialogueRoute(source, state, transition, actorText, reply, stateTrigger != -1, flags,
                        nextDialog, nextState, stateText.Conditions, replyText.Conditions, actionText.Actions,
                        stateText.PlainChecks, replyText.PlainChecks, actionText.PlainIncrement,
                        stateText.Hint, replyText.Hint, actionText.PlainSet, stateText.Script, replyText.Script, actionText.Script));
                }
            }
        }

        private static DialogueText FindDialogueText(Dictionary<int, DialogueText> table, int row)
        {
            DialogueText text;
            return table.TryGetValue(row, out text) ? text : DialogueText.Empty;
        }

        private static Dictionary<int, ReferenceSection> ScanScriptConditions(string script, ResourceReferences found)
        {
            bool inRule = false, awaitingCondition = false, inCondition = false;
            int conditionNumber = 0, triggerCount = 0, lastEnd = 0;
            var hints = new TriggerHints();
            var conditionEnds = new Dictionary<int, ReferenceSection>();
            for (Match record = TriggerRecord.Match(script); record.Success; record = record.NextMatch())
            {
                // A damaged TR may not match at all. Never fill its place with a later operand.
                if(inCondition)
                    for(int i=lastEnd;i<record.Index;i++)
                        if(!Char.IsWhiteSpace(script[i])) { triggerCount++; hints.Unknown(); break; }
                lastEnd=record.Index+record.Length;
                string boundary = record.Groups["boundary"].Value;
                if (boundary.Length != 0)
                {
                    if (inCondition)
                    {
                        if (boundary != "CO") throw new InvalidDataException();
                        var conditions = found.TakeConditions();
                        var section = found.AddSection("腳本條件", conditionNumber, conditions) ??
                            new ReferenceSection("腳本條件", conditionNumber, conditions);
                        section.CheckCoverage(triggerCount,hints.Describe());
                        conditionEnds.Add(record.Index, section);
                    }
                    inCondition = boundary == "CO" && awaitingCondition;
                    if (inCondition) { conditionNumber++; triggerCount = 0; hints = new TriggerHints(); }
                    awaitingCondition = false;
                    if (boundary == "CR")
                    {
                        inRule = !inRule;
                        awaitingCondition = inRule;
                    }
                    continue;
                }
                if (record.Groups["invalid"].Success) throw new InvalidDataException();
                if (inCondition) triggerCount++;
                int opcode;
                string call;
                if (!Int32.TryParse(record.Groups["opcode"].Value, out opcode))
                {
                    if(inCondition) hints.Unknown();
                    continue;
                }
                string first = record.Groups["first"].Value;
                string second = record.Groups["second"].Value;
                string value = record.Groups["value"].Value;
                int? flags = IntegerValue(record.Groups["flags"].Value);
                bool negated = (flags.GetValueOrDefault() & 1) != 0;
                bool completeCondition = inCondition && flags.HasValue;
                // EE TRIGGER.IDS. Preserve alternatives and inventory checks as evidence, never as GLOBAL values.
                if (inCondition)
                {
                    if(!flags.HasValue) hints.Unknown();
                    else if(opcode==0x4089) hints.Or(negated ? null : IntegerValue(value));
                    else if(opcode==0x4042) hints.Item(first,negated);
                    else if(hints.InGroup)
                    {
                        string name;
                        hints.Term((negated ? "!" : "")+(TriggerCalls.TryGetValue(opcode,out name)
                            ? name+"("+first+", "+second+", "+value+")" : "未判明指令 #"+opcode));
                    }
                }
                if (!TriggerCalls.TryGetValue(opcode, out call)) continue;
                if (call == "Dead")
                    AddDeath(found, first, negated, completeCondition);
                else if (IsVariableComparison(call))
                {
                    if (completeCondition) AddComparisonPair(found, call, first, second, negated);
                }
                else
                {
                    Variable variable = PackedVariable(first);
                    if (variable.IsGlobal) AddOperation(found, call, variable.Name, value, negated, flags.HasValue,
                        record.Groups["secondInt"].Value, record.Groups["thirdInt"].Value, completeCondition);
                }
            }
            if (inCondition || inRule) throw new InvalidDataException();
            return conditionEnds;
        }

        private enum ScriptPart
        {
            Outside, BeforeConditions, Conditions, BeforeResponses, Responses, ResponseStart, ResponseActions, RuleEnd, Invalid
        }

        private static void ScanScriptActions(string script, ResourceReferences found,
            Dictionary<int, ReferenceSection> conditionEnds)
        {
            ScriptPart part = ScriptPart.Outside;
            ReferenceSection section = null;
            int response = 0, recordEnd = 0;
            var actions = new List<SectionAction>();
            for (Match record = ActionRecord.Match(script); record.Success; record = record.NextMatch())
            {
                // A missing or unrecognized record inside a response must not link otherwise valid writes.
                if (record.Index != recordEnd + 1 &&
                    (part == ScriptPart.ResponseStart || part == ScriptPart.ResponseActions || part == ScriptPart.Responses))
                    part = ScriptPart.Invalid;
                recordEnd = record.Index + record.Length;
                string boundary = record.Groups["boundary"].Value;
                if (part == ScriptPart.Outside && boundary.Length > 0 && boundary != "CR") continue;
                switch (boundary)
                {
                    case "CR":
                        if (part == ScriptPart.RuleEnd && section != null && actions.Count > 0)
                        {
                            section.AttachActions(actions);
                            if (section.Conditions.Length == 0) found.Sections.Add(section);
                        }
                        part = part == ScriptPart.Outside ? ScriptPart.BeforeConditions : ScriptPart.Outside;
                        actions.Clear();
                        section = null;
                        response = 0;
                        continue;
                    case "CO":
                        if (part == ScriptPart.BeforeConditions) part = ScriptPart.Conditions;
                        else if (part == ScriptPart.Conditions)
                        {
                            part = ScriptPart.BeforeResponses;
                            conditionEnds.TryGetValue(record.Index, out section);
                        }
                        else part = ScriptPart.Invalid;
                        continue;
                    case "TR":
                        if (part != ScriptPart.Conditions) part = ScriptPart.Invalid;
                        continue;
                    case "RS":
                        if (part == ScriptPart.BeforeResponses) part = ScriptPart.Responses;
                        else if (part == ScriptPart.Responses) part = ScriptPart.RuleEnd;
                        else part = ScriptPart.Invalid;
                        continue;
                    case "RE":
                        if (part == ScriptPart.Responses && !record.Groups["emptyResponse"].Success)
                        {
                            part = ScriptPart.ResponseStart;
                            response++;
                        }
                        else if ((part == ScriptPart.ResponseStart && record.Groups["emptyResponse"].Success) ||
                            (part == ScriptPart.ResponseActions && !record.Groups["emptyResponse"].Success))
                            part = ScriptPart.Responses;
                        else part = ScriptPart.Invalid;
                        continue;
                }

                if (record.Groups["invalid"].Success) throw new InvalidDataException();
                bool weighted = record.Groups["weight"].Success;
                if ((part == ScriptPart.ResponseStart && weighted) || (part == ScriptPart.ResponseActions && !weighted))
                    part = ScriptPart.ResponseActions;
                else if (part != ScriptPart.Outside) part = ScriptPart.Invalid;

                int opcode;
                string call;
                if (!Int32.TryParse(record.Groups["opcode"].Value, out opcode) || !ActionCalls.TryGetValue(opcode, out call)) continue;
                string first = record.Groups["first"].Value, second = record.Groups["second"].Value;
                string value = record.Groups["value"].Value;
                string secondInt = record.Groups["secondInt"].Value, thirdInt = record.Groups["thirdInt"].Value;
                var location = section != null && part == ScriptPart.ResponseActions &&
                    HasScriptActionArguments(call, first, second, value, secondInt, thirdInt)
                    ? new ActionLocation(actions, response) : default(ActionLocation);
                if (call == "AddGlobals")
                    AddGlobals(found, call, first, second, location);
                else if (call == "IncrementGlobalOnce")
                    AddIncrementOnce(found, call, PackedVariable(first), PackedVariable(second), value, location);
                else
                {
                    Variable variable = PackedVariable(first);
                    if (variable.IsGlobal) AddOperation(found, call, variable.Name, value, false, false,
                        secondInt, thirdInt, action: location);
                }
            }
        }

        private static bool HasScriptActionArguments(string call, string first, string second, string value,
            string secondInt, string thirdInt)
        {
            switch (call)
            {
                case "AddGlobals": return GlobalVariables.NameError(second) == null;
                case "TakeObjectGoldGlobal": return true;
                case "IncrementGlobalOnce":
                    return GlobalVariables.NameError(PackedVariable(first).Name) == null &&
                        GlobalVariables.NameError(PackedVariable(second).Name) == null && IntegerValue(value).HasValue;
                case "SetGlobalRandom":
                    return IntegerValue(value).HasValue && IntegerValue(secondInt).HasValue && IntegerValue(thirdInt).HasValue;
                case "SetGlobalTimerRandom":
                    return IntegerValue(value).HasValue && IntegerValue(secondInt).HasValue;
                default: return IntegerValue(value).HasValue;
            }
        }

        private static void ScanDialogue(string script, ResourceReferences found, bool triggerTable, List<SectionAction> actions)
        {
            bool pendingNegation = false, pendingOverride = false, inOverride = false, hasActor = false;
            int depth = 0, overrideArgument = 0;
            for (Match token = DialogueToken.Match(script); token.Success; token = token.NextMatch())
            {
                if (token.Groups["comment"].Success) continue;
                string text = token.Value;
                bool negated = pendingNegation;
                pendingNegation = text == "!";
                if (text == "(")
                {
                    if (depth == 0)
                    {
                        inOverride = pendingOverride;
                        hasActor = false;
                        overrideArgument = 0;
                    }
                    depth++;
                }
                else if (text == ")" && depth > 0) depth--;
                else if (text == "," && depth == 1 && inOverride) overrideArgument++;
                else if (inOverride && depth == 1 && overrideArgument == 0 && text != "\"\"") hasActor = true;
                pendingOverride = depth == 0 && !negated && text.Equals("ActionOverride", StringComparison.OrdinalIgnoreCase);
                string call;
                if (!DialogueCalls.TryGetValue(text, out call)) continue;
                int start = token.Index + token.Length;
                bool condition = triggerTable && depth == 0;
                if (IsVariableComparison(call))
                {
                    if (condition)
                    {
                        Match pair = DialogueComparisonArguments.Match(script, start);
                        if (pair.Success) AddComparisonPair(found, call, pair.Groups["first"].Value, pair.Groups["second"].Value, negated);
                    }
                    continue;
                }
                if (call == "Dead")
                {
                    Match dead = DialogueDead.Match(script, start);
                    if (dead.Success) AddDeath(found, dead.Groups["name"].Value, negated, condition);
                    continue;
                }

                Match args = DialoguePair.Match(script, start);
                if (!args.Success) continue;
                string first = args.Groups["first"].Value;
                string second = args.Groups["second"].Value;
                bool actionPosition = !negated && (depth == 0 ||
                    (depth == 1 && inOverride && hasActor && overrideArgument == 1 && EndsOverride(token)));
                var action = actionPosition ? new ActionLocation(actions, 0) : default(ActionLocation);
                if (call == "AddGlobals")
                {
                    AddGlobals(found, call, first, second, args.Value.EndsWith(")", StringComparison.Ordinal) ? action : default(ActionLocation));
                    continue;
                }
                if (call == "IncrementGlobalOnceEx")
                {
                    string operand = ReadDialogueValue(script, args);
                    AddIncrementOnce(found, call, PackedVariable(first), PackedVariable(second), operand,
                        HasDialogueValue(operand) ? action : default(ActionLocation));
                    continue;
                }
                if (call == "IncrementGlobalOnce")
                {
                    int end = args.Index + args.Length;
                    Match next = script[end - 1] == ',' ? DialogueSecondPair.Match(script, end) : Match.Empty;
                    if (next.Success)
                    {
                        var target = new Variable(next.Groups["first"].Value, next.Groups["second"].Value);
                        string operand = ReadDialogueValue(script, next);
                        AddIncrementOnce(found, call, new Variable(first, second), target, operand,
                            HasDialogueValue(operand) ? action : default(ActionLocation));
                    }
                    continue;
                }
                if (!second.Equals(Global, StringComparison.OrdinalIgnoreCase)) continue;
                if (call == "SetGlobalRandom" || call == "SetGlobalRandomPlus" || call == "SetGlobalTimerRandom")
                {
                    int end = args.Index + args.Length;
                    var numbers = script[end-1] == ',' ? RandomArguments.Match(script,end) : Match.Empty;
                    string one = numbers.Groups["one"].Value, two = numbers.Groups["two"].Value, extra = numbers.Groups["extra"].Value;
                    bool complete = (call == "SetGlobalTimerRandom"
                        ? HasDialogueValue(one) && HasDialogueValue(two)
                        : IntegerValue(one).HasValue && IntegerValue(two).HasValue) &&
                        (call == "SetGlobalRandomPlus" ? IntegerValue(extra).HasValue : extra.Length == 0);
                    AddOperation(found, call, first, one, negated, triggerTable, two, extra,
                        action: complete ? action : default(ActionLocation));
                }
                else
                {
                    string value = ReadDialogueValue(script, args);
                    bool complete = call == "Global" || call == "GlobalGT" || call == "GlobalLT"
                        ? HasDialogueValue(value) : script[args.Index + args.Length - 1] == ')';
                    bool writeArguments = call == "TakeObjectGoldGlobal"
                        ? script[args.Index + args.Length - 1] == ',' && DialogueObject.IsMatch(script, args.Index + args.Length)
                        : HasDialogueValue(value);
                    AddOperation(found, call, first, value, negated, triggerTable, includeCondition: condition && complete,
                        action: writeArguments ? action : default(ActionLocation));
                }
            }
        }

        // Only an intact wrapper can attach an inner write to a transition. Quoted parentheses are one token.
        private static bool EndsOverride(Match call)
        {
            int depth = 0;
            bool closed = false;
            for (Match next = call.NextMatch(); next.Success; next = next.NextMatch())
            {
                if (next.Groups["comment"].Success) continue;
                if (closed) return next.Value == ")";
                if (next.Value == "(") depth++;
                else if (depth == 0) return false;
                else if (next.Value == ")" && --depth == 0) closed = true;
            }
            return false;
        }

        private static bool HasDialogueValue(string operand)
        {
            return operand.Length > 0 && (Char.IsLetter(operand[0]) || operand[0] == '_' || IntegerValue(operand).HasValue);
        }

        private static string ReadDialogueValue(string script, Match args)
        {
            int end = args.Index + args.Length;
            return script[end - 1] == ',' ? DialogueValue.Match(script, end).Groups["value"].Value : "";
        }

        private static bool IsVariableComparison(string call)
        {
            return call == "GlobalsEqual" || call == "GlobalsGT" || call == "GlobalsLT";
        }

        private static void AddGlobals(ResourceReferences found, string call, string first, string second,
            ActionLocation action = default(ActionLocation))
        {
            if (!IsVariableName(first) || !IsVariableName(second)) return;
            found.Add(first, call, "增減", first + " 加上 " + second + " 的當前值", action: action);
            found.Add(second, call, "其他", "讀取 " + second + " 的當前值並加到 " + first);
        }

        private static void AddComparisonPair(ResourceReferences found, string call, string first, string second, bool negated)
        {
            if (GlobalVariables.NameError(first) != null || GlobalVariables.NameError(second) != null) return;
            GlobalComparison comparison = CompareOperator(call);
            string expression = "判斷 " + Operand(first) + " " + Comparison(comparison, negated) + " " + Operand(second);
            var instruction = found.Add(first, call, "判斷", expression, comparison: comparison, negated: negated,
                leftKey: first, rightKey: second, includeCondition: true);
            found.Add(second, call, "判斷", expression, comparison: comparison, negated: negated, leftKey: first, rightKey: second,
                existingInstruction: instruction);
        }

        private static string Operand(string key)
        {
            return key.All(c=>Char.IsLetterOrDigit(c) || c=='_') ? key : "「" + key + "」";
        }

        private static void AddDeath(ResourceReferences found, string name, bool negated, bool includeCondition)
        {
            if (!IsVariableName(name)) return;
            found.Add(DeathPrefix + name, "Dead", "判斷", "檢查「" + name + "」的死亡紀錄" +
                (negated ? "，對結果取否定" : ""), direct: false, includeCondition: includeCondition);
        }

        private static void AddIncrementOnce(ResourceReferences found, string call, Variable guard, Variable target, string operand,
            ActionLocation action = default(ActionLocation))
        {
            if (!IsVariableName(guard.Name) || !IsVariableName(target.Name)) return;
            string condition = "當 " + guard.Label + " = 0 時，";
            if (guard.IsGlobal)
                found.Add(guard.Name, call, "寫入", condition + "增減 " + target.Label + " 並將本值設為 1", action: action);
            if (target.IsGlobal)
            {
                int? amount = IntegerValue(operand);
                found.Add(target.Name, call, "增減", condition + Delta(operand, amount), amount, action: action);
            }
        }

        private static void AddOperation(ResourceReferences found, string call, string name, string operand, bool negated,
            bool canEvaluateComparison, string second = "", string third = "", bool includeCondition = false,
            ActionLocation action = default(ActionLocation))
        {
            int? value = IntegerValue(operand);
            string argument = String.IsNullOrEmpty(operand) ? "未辨識的參數" : operand;
            switch (call)
            {
                case "Global": case "GlobalGT": case "GlobalLT":
                    GlobalComparison comparison = CompareOperator(call);
                    found.Add(name, call, "判斷", "判斷本值 " + Comparison(comparison, negated) + " " + argument, value,
                        comparison: canEvaluateComparison ? comparison : GlobalComparison.None, negated: negated,
                        includeCondition: includeCondition);
                    break;
                case "SetGlobal":
                    found.Add(name, call, "寫入", "將本值設為 " + argument, value, action: action);
                    break;
                case "IncrementGlobal":
                    found.Add(name, call, "增減", Delta(operand, value), value, action: action);
                    break;
                case "SetGlobalTimer": case "RealSetGlobalTimer":
                    string clock = call == "SetGlobalTimer" ? "遊戲時間" : "實際時間";
                    found.Add(name, call, "計時", "設定" + clock + "計時器，時間參數 " + argument, value, action: action);
                    break;
                case "GlobalTimerExpired": case "RealGlobalTimerExpired":
                    found.Add(name, call, "計時", "檢查計時器已到期" + (negated ? "，對結果取否定" : ""),
                        includeCondition: includeCondition);
                    break;
                case "GlobalTimerNotExpired": case "RealGlobalTimerNotExpired":
                    found.Add(name, call, "計時", "檢查計時器尚未到期" + (negated ? "，對結果取否定" : ""),
                        includeCondition: includeCondition);
                    break;
                case "GlobalTimerExact": case "RealGlobalTimerExact":
                    found.Add(name, call, "計時", "檢查計時器的到期時點" + (negated ? "，對結果取否定" : ""),
                        includeCondition: includeCondition);
                    break;
                case "SetGlobalTimerRandom":
                    found.Add(name, call, "計時", "設定隨機長度的計時器" +
                        (second.Length == 0 ? "" : "，時間參數 " + argument + " 至 " + second), action: action);
                    break;
                case "SetGlobalRandom": case "SetGlobalRandomPlus":
                    int? plus = IntegerValue(third);
                    string dice = second.Length == 0 ? "" : " " + argument + "d" + second;
                    if (plus.HasValue && plus.Value != 0)
                        dice += (plus.Value > 0 ? "+" : "") + plus.Value.ToString(CultureInfo.InvariantCulture);
                    found.Add(name, call, "寫入", "隨機擲骰" + dice + "，將結果寫入本值", action: action);
                    break;
                case "TakeObjectGoldGlobal":
                    found.Add(name, call, "寫入", "寫入目標實際被取走的金幣數量", action: action);
                    break;
                default:
                    found.Add(name, call, "其他", "讀取當前值作為指令參數");
                    break;
            }
        }

        private static GlobalComparison CompareOperator(string call)
        {
            if (call.EndsWith("GT", StringComparison.Ordinal)) return GlobalComparison.GreaterThan;
            if (call.EndsWith("LT", StringComparison.Ordinal)) return GlobalComparison.LessThan;
            return GlobalComparison.Equal;
        }

        private static string Comparison(GlobalComparison comparison, bool negated)
        {
            if (comparison == GlobalComparison.GreaterThan) return negated ? "≤" : ">";
            if (comparison == GlobalComparison.LessThan) return negated ? "≥" : "<";
            return negated ? "≠" : "=";
        }

        private static int? IntegerValue(string value)
        {
            int number;
            return Int32.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out number) ? (int?)number : null;
        }

        private static string Delta(string operand, int? value)
        {
            if (value.HasValue)
            {
                long amount = value.Value;
                return (amount < 0 ? "將本值減少 " : "將本值增加 ") + Math.Abs(amount).ToString(CultureInfo.InvariantCulture);
            }
            return "調整本值，增量參數 " + (String.IsNullOrEmpty(operand) ? "未辨識" : operand);
        }

        private static bool IsVariableName(string name)
        {
            return !String.IsNullOrWhiteSpace(name) && !name.Any(Char.IsControl);
        }

        private static Variable PackedVariable(string value)
        {
            return value.Length > Global.Length ? new Variable(value.Substring(Global.Length), value.Substring(0, Global.Length)) : default(Variable);
        }

        private struct Variable
        {
            internal readonly string Name, Scope;
            internal Variable(string name, string scope) { Name = name; Scope = scope; }
            internal bool IsGlobal { get { return String.Equals(Scope, Global, StringComparison.OrdinalIgnoreCase); } }
            internal string Label { get { return Scope + " " + Name; } }
        }

        private struct ActionLocation
        {
            private readonly List<SectionAction> actions;
            private readonly int response;

            internal ActionLocation(List<SectionAction> actions, int response)
            {
                this.actions = actions;
                this.response = response;
            }

            internal void Add(string name, WorldReference instruction)
            {
                if (actions != null && GlobalVariables.NameError(name) == null)
                    actions.Add(new SectionAction(name, instruction, response));
            }
        }

        private sealed class ResourceReferences
        {
            private static readonly SectionCondition[] NoConditions = new SectionCondition[0];
            private readonly string source;
            private readonly List<SectionCondition> conditions = new List<SectionCondition>();
            private readonly HashSet<WorldReference> conditionInstructions = new HashSet<WorldReference>();
            internal readonly HashSet<string> DirectNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            internal readonly Dictionary<string, Dictionary<string, WorldReference>> Entries =
                new Dictionary<string, Dictionary<string, WorldReference>>(StringComparer.OrdinalIgnoreCase);
            internal readonly List<ReferenceSection> Sections = new List<ReferenceSection>();
            internal readonly List<DialogueRoute> Routes = new List<DialogueRoute>();

            internal ResourceReferences(string source) { this.source = source; }

            internal SectionCondition[] TakeConditions()
            {
                if (conditions.Count == 0) return NoConditions;
                var result = conditions.ToArray();
                conditions.Clear();
                conditionInstructions.Clear();
                return result;
            }

            internal ReferenceSection AddSection(string category, int number, SectionCondition[] conditions)
            {
                if (conditions.Length == 0) return null;
                var section = new ReferenceSection(category, number, conditions);
                Sections.Add(section);
                return section;
            }

            internal WorldReference Add(string name, string call, string kind, string description, int? value = null, bool direct = true,
                GlobalComparison comparison = GlobalComparison.None, bool negated = false, string leftKey = null,
                string rightKey = null, bool includeCondition = false, WorldReference existingInstruction = null,
                ActionLocation action = default(ActionLocation))
            {
                if (!IsVariableName(name)) return null;
                if (direct) DirectNames.Add(name);
                Dictionary<string, WorldReference> entries;
                if (!Entries.TryGetValue(name, out entries))
                {
                    entries = new Dictionary<string, WorldReference>(StringComparer.OrdinalIgnoreCase);
                    Entries.Add(name, entries);
                }
                string expression = description + "（" + call + "）";
                // Printable variable names may themselves contain spaces and comparison signs.
                string identity = leftKey == null ? expression :
                    call + (negated ? "!\0" : "\0") + leftKey + "\0" + rightKey;
                WorldReference previous;
                if (!entries.TryGetValue(identity, out previous) ||
                    (!previous.CanEvaluate && comparison != GlobalComparison.None && value.HasValue))
                {
                    previous = existingInstruction ??
                        new WorldReference(source, kind, expression, value, comparison, negated, leftKey, rightKey,
                            call == "IncrementGlobal");
                    entries[identity] = previous;
                }
                if (includeCondition && conditionInstructions.Add(previous)) conditions.Add(new SectionCondition(name, previous));
                action.Add(name, previous);
                return previous;
            }
        }

        private void Fail(string source)
        {
            failureCount++;
            if (failures.Count < 3 && !failures.Contains(source)) failures.Add(source);
        }

        private static bool IsReadError(Exception ex)
        {
            return ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException ||
                ex is ArgumentException || ex is NotSupportedException || ex is System.Security.SecurityException;
        }

        private static BinaryReader Open(string path)
        {
            return new BinaryReader(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read), ScriptEncoding);
        }

        private static string CheckedPath(string root, string relative)
        {
            string[] parts = relative.Split(new[] { '\\', '/' });
            string path = root;
            foreach (string part in parts)
            {
                if (part.Length == 0 || part.EndsWith(".", StringComparison.Ordinal) || part.EndsWith(" ", StringComparison.Ordinal) ||
                    part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) throw new InvalidDataException();
                path = Path.Combine(path, part);
                if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException();
            }
            return path;
        }

        private static string ReadText(BinaryReader reader, int size)
        {
            byte[] bytes = reader.ReadBytes(size);
            if (bytes.Length != size) throw new EndOfStreamException();
            return ScriptEncoding.GetString(bytes);
        }

        private static string ReadIdentifier(BinaryReader reader, int size)
        {
            string text = ReadText(reader, size);
            int end = text.IndexOf('\0');
            return (end < 0 ? text : text.Substring(0, end)).TrimEnd(' ');
        }

        private static void RequireHeader(BinaryReader reader, string expected)
        {
            if (ReadText(reader, 8) != expected) throw new InvalidDataException();
        }

        private static void CheckRange(long length, long offset, long size)
        {
            if (offset < 0 || size < 0 || offset > length - size) throw new InvalidDataException();
        }

        private static uint ResourceKey(ushort type, uint locator) { return ((uint)type << 16) | (locator & IndexMask); }

        private struct DialogueTable
        {
            internal readonly uint Offset, Count;
            private readonly int rowSize;

            internal DialogueTable(uint offset, uint count, int rowSize)
            {
                Offset = offset;
                Count = count;
                this.rowSize = rowSize;
            }

            internal long Size { get { return Count * (long)rowSize; } }
            internal long Position(int index) { return Offset + index * (long)rowSize; }
            internal bool Fits(long length) { return Count == 0 || (Offset >= 48 && Offset <= length - Size); }
            internal bool Overlaps(DialogueTable other)
            {
                return Overlaps(other.Offset, other.Size);
            }

            internal bool Overlaps(long offset, long size)
            {
                return Count > 0 && size > 0 && Offset < offset + size && offset < Offset + Size;
            }
        }

        private sealed class DialogueText
        {
            // Only a literal conjunction can establish a required counter value. OR, overrides,
            // unrecognised syntax or other writes still allow inspection, never an inferred result.
            private const string Literal = @"\s*\(\s*""[a-z0-9_]{1,32}""\s*,\s*""GLOBAL""\s*,\s*[+-]?[0-9]+\s*\)\s*";
            private static readonly Regex Checks = new Regex(@"\A\s*(?>Global" + Literal + @")+\z",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            private static readonly Regex Increment = new Regex(@"\A\s*IncrementGlobal" + Literal +
                @"(?:EscapeArea\s*\(\s*\)\s*)?\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            private static readonly Regex Set = new Regex(@"\A\s*SetGlobal" + Literal + @"\z",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            internal readonly bool PlainChecks, PlainIncrement, PlainSet;
            internal readonly string Script;
            internal readonly string Hint;
            internal static readonly DialogueText Empty = new DialogueText(new SectionCondition[0], new SectionAction[0]);
            internal readonly SectionCondition[] Conditions;
            internal readonly SectionAction[] Actions;

            internal DialogueText(SectionCondition[] conditions, SectionAction[] actions, string script="")
            {
                Conditions = conditions;
                Actions = actions;
                PlainChecks = conditions.Length>0 && Checks.IsMatch(script);
                PlainIncrement = actions.Length==1 && actions[0].Instruction.IsIncrement && Increment.IsMatch(script);
                PlainSet = actions.Length==1 && Set.IsMatch(script);
                // Long, unknown or unreadable blocks cannot confirm an exact dialogue path.
                // DWYLF S59/R91 includes the journal cleanup after the confrontation.
                if(script.Length>0 && script.Length<=384)
                    Script=script.Trim().Replace("\r\n","\n");
                Hint = actions.Length==0 ? DialogueHint(script) : "";
            }
        }

        // Count the original triggers, not the deduplicated GLOBAL rows. Evidence never
        // participates in comparisons, branch plans or inferred counter values.
        private sealed class TriggerHints
        {
            readonly List<string> notes = new List<string>();
            readonly List<string> alternatives = new List<string>();
            int expected;
            bool invalid, item;
            internal bool InGroup { get { return expected>0; } }

            internal void Or(int? size)
            {
                if(InGroup || !size.HasValue || size.Value<=0) invalid=true;
                else expected=size.Value;
            }
            internal void Unknown()
            {
                invalid=true;
            }
            internal void Item(string code,bool negated)
            {
                if(!Regex.IsMatch(code,@"\A[!-~]{1,8}\z") || code.IndexOf('"')>=0)
                {
                    invalid=true;
                    return;
                }
                item=true;
                Term((negated ? "隊伍未持有 " : "隊伍持有 ")+code);
            }
            internal void Term(string text)
            {
                if(invalid) return;
                if(!InGroup) notes.Add(text);
                else
                {
                    alternatives.Add(text);
                    if(alternatives.Count!=expected) return;
                    notes.Add("OR("+expected+") 擇一〔"+String.Join(" 或 ",alternatives)+"〕");
                    alternatives.Clear();
                    expected=0;
                }
            }
            internal string Describe()
            {
                string warning=invalid || InGroup ? "部分判斷、物品參數或擇一範圍未判明，請核對原始條件。" : "";
                if(notes.Count==0) return warning;
                return "另須在遊戲中核對"+(item ? "（PartyHasItem）" : "")+"　"+String.Join("；",notes)+"。"+warning;
            }
        }

        private static readonly Regex ExtraGate = new Regex(@"\b(?:PartyHasItem|OR)\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static string DialogueHint(string script)
        {
            if(!ExtraGate.IsMatch(script)) return "";
            var hints=new TriggerHints();
            bool relevant=false;
            // Quoted strings and comments are single tokens. Each top-level call is one
            // operand, even when it has nested object selectors or no GLOBAL reference.
            var token=DialogueToken.Match(script);
            while(token.Success)
            {
                if(token.Groups["comment"].Success) { token=token.NextMatch(); continue; }
                bool negated=token.Value=="!";
                if(negated) token=NextCode(token);
                if(!token.Success || !Char.IsLetter(token.Value[0])) { hints.Unknown(); break; }
                string name=token.Value;
                int start=token.Index;
                token=NextCode(token);
                if(!token.Success || token.Value!="(") { hints.Unknown(); break; }
                int depth=1, count=0;
                string arg="";
                while(depth>0)
                {
                    token=NextCode(token);
                    if(!token.Success) { hints.Unknown(); break; }
                    if(token.Value=="(") depth++;
                    if(token.Value==")") depth--;
                    if(depth>0) { count++; arg=token.Value; }
                }
                if(!token.Success) break;
                if(name.Equals("OR",StringComparison.OrdinalIgnoreCase))
                {
                    relevant=true;
                    hints.Or(!negated && count==1 ? IntegerValue(arg) : null);
                }
                else if(name.Equals("PartyHasItem",StringComparison.OrdinalIgnoreCase))
                {
                    relevant=true;
                    hints.Item(count==1 && arg.Length>=2 && arg[0]=='"' && arg[arg.Length-1]=='"'
                        ? arg.Substring(1,arg.Length-2) : "",negated);
                }
                else if(hints.InGroup || !DialogueCalls.ContainsKey(name))
                    hints.Term((negated ? "!" : "")+script.Substring(start,token.Index+1-start));
                token=token.NextMatch();
            }
            return relevant ? hints.Describe() : "";
        }

        private static Match NextCode(Match token)
        {
            do { token=token.NextMatch(); } while(token.Success && token.Groups["comment"].Success);
            return token;
        }

        private struct KeyEntry { internal string Name; internal uint Locator; }
        private struct ArchiveEntry { internal uint Offset, Size; }
    }
}
