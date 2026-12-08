using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;

namespace ThreeRealms
{
    internal enum CharacterIdentityField { Gender, Race, Class, Alignment, Kit, RacialEnemy }

    internal sealed class CharacterIdentityChoice
    {
        internal readonly uint Value;
        internal readonly string Label, Help;

        internal CharacterIdentityChoice(uint value, string label, string help)
        {
            Value = value;
            Label = label;
            Help = help;
        }

        public override string ToString() { return Label; }
    }

    // CRE V1.0 rules are shared by the supported Enhanced Editions. A creation/
    // level-up rebuild is separate from editing a saved identity.
    internal sealed class CharacterIdentity
    {
        private const int SexOffset = 0x237, AnimationOffset = 0x28, FlagOffset = 0x10;
        private const uint OriginalClassFlags = 0x1F8, BaseKit = 0x40000000;
        private const string KitHelp = "變更專精代碼會影響遊戲採用的職業規則。已取得的能力、法術及專擅會保留。";
        private const string ClassHelp = "修改現有的單一職業時，職業專精會回到基礎職業。存檔的等級、已學法術和能力會保留。";
        private static readonly ConditionalWeakTable<ResourceCatalog, CharacterRules> GameRules =
            new ConditionalWeakTable<ResourceCatalog, CharacterRules>();
        private static readonly CharacterRules NoGameRules = new CharacterRules(null);
        private readonly Actor actor;
        private readonly CharacterRules rules;

        internal CharacterIdentity(Actor actor, ResourceCatalog catalog)
        {
            if (actor == null) throw new ArgumentNullException("actor");
            this.actor = actor;
            rules = catalog == null ? NoGameRules : GameRules.GetValue(catalog, game => new CharacterRules(game));
        }

        internal uint Get(CharacterIdentityField field)
        {
            int offset = Offset(field);
            return field == CharacterIdentityField.Kit ? BitConverter.ToUInt32(actor.Creature, offset) : actor.Creature[offset];
        }

        internal CharacterIdentityChoice[] Choices(CharacterIdentityField field)
        {
            uint value = Get(field);
            switch (field)
            {
                case CharacterIdentityField.Gender:
                    return KeepCurrent(Genders, value, OriginalGender(value));
                case CharacterIdentityField.Race:
                    return KeepCurrent(PlayableRaces, value, OtherRaces.FirstOrDefault(choice => choice.Value == value));
                case CharacterIdentityField.Class:
                    string restriction = ClassRestriction();
                    if (restriction == null) return SingleClasses.ToArray();
                    var known = AllClasses.FirstOrDefault(choice => choice.Value == value);
                    return new[] { Choice(value, known == null ? Raw(value) : known.Label, restriction) };
                case CharacterIdentityField.Alignment:
                    return KeepCurrent(Alignments, value, null);
                case CharacterIdentityField.Kit:
                    var all = rules.Kits.Where(kit => kit.ClassId == Get(CharacterIdentityField.Class));
                    var originalKit = DescribeKit(value, all);
                    if (ClassRestriction() != null)
                        return new[] { Choice(value, originalKit.Label, "沿用此角色的原有專精。" + ClassRestriction()) };
                    return KeepCurrent(new[] { Choice(BaseKit, "基礎職業", KitHelp) }
                        .Concat(all.Where(kit => kit.Selectable).Select(kit => kit.Choice)).ToArray(), value, originalKit);
                case CharacterIdentityField.RacialEnemy:
                    return KeepCurrent(rules.Enemies, value, null);
                default: throw new ArgumentOutOfRangeException("field");
            }
        }

        internal bool Set(CharacterIdentityField field, uint value)
        {
            if (Get(field) == value) return false;
            if (!Choices(field).Any(choice => choice.Value == value))
                throw new InvalidDataException("這項設定不適用於目前角色。");

            byte[] changed = (byte[])actor.Creature.Clone();
            int offset = Offset(field);
            if (field == CharacterIdentityField.Kit)
                SaveData.PutUInt32(changed, offset, value);
            else
                changed[offset] = checked((byte)value);

            if (field == CharacterIdentityField.Gender)
            {
                // The second copy controls the character's casting voice.
                changed[SexOffset] = (byte)value;
                rules.AdjustAnimation(changed, field, value);
            }
            else if (field == CharacterIdentityField.Race)
                rules.AdjustAnimation(changed, field, value);
            else if (field == CharacterIdentityField.Class && Get(CharacterIdentityField.Kit) != 0)
                SaveData.PutUInt32(changed, Offset(CharacterIdentityField.Kit), BaseKit);

            actor.Creature = changed;
            return true;
        }

        private CharacterIdentityChoice DescribeKit(uint value, IEnumerable<KitOption> matching)
        {
            if (value == 0) return Choice(0, "基礎職業（原始格式）", KitHelp);
            if (value == BaseKit) return Choice(BaseKit, "基礎職業", KitHelp);
            var kit = matching.FirstOrDefault(option => option.Choice.Value == value) ??
                rules.Kits.FirstOrDefault(option => option.Choice.Value == value);
            return kit == null ? Choice(value, Raw(value), "沿用存檔中的專精代碼。載入遊戲資料後可辨識該作品的專精。") : kit.Choice;
        }

        private string ClassRestriction()
        {
            uint value = Get(CharacterIdentityField.Class);
            if ((BitConverter.ToUInt32(actor.Creature, FlagOffset) & OriginalClassFlags) != 0)
                return "這是已轉職角色。舊職業、等級及解鎖狀態需要一起重建，此處保留現有職業。";
            if (AllClasses.Any(choice => choice.Value == value) && !SingleClasses.Any(choice => choice.Value == value))
                return "這是兼職角色。各職業各有等級及技能進度，此處保留現有職業。";
            if (!SingleClasses.Any(choice => choice.Value == value))
                return "這是特殊職業代碼，此處保留角色原有的職業設定。";
            return null;
        }

        private static CharacterIdentityChoice[] KeepCurrent(CharacterIdentityChoice[] choices, uint value, CharacterIdentityChoice original)
        {
            if (choices.Any(choice => choice.Value == value)) return choices.ToArray();
            var fallback = original ?? Choice(value, Raw(value), "保留存檔原值；可選擇清單中的一般值。");
            return (new[] { fallback }).Concat(choices).ToArray();
        }

        private static string Raw(uint value) { return "原始代碼 0x" + value.ToString("X", CultureInfo.InvariantCulture); }

        private static CharacterIdentityChoice Choice(uint value, string label, string help)
        { return new CharacterIdentityChoice(value, label, help); }

        private static CharacterIdentityChoice OriginalGender(uint value)
        {
            switch (value)
            {
                case 3: return Choice(value, "其他（原始設定）", "此為角色特殊的遊戲性別代碼。");
                case 4: return Choice(value, "無性別（原始設定）", "此為角色特殊的遊戲性別代碼。");
                default: return null;
            }
        }

        private static int Offset(CharacterIdentityField field)
        {
            switch (field)
            {
                case CharacterIdentityField.Gender: return 0x275;
                case CharacterIdentityField.Race: return 0x272;
                case CharacterIdentityField.Class: return 0x273;
                case CharacterIdentityField.Alignment: return 0x27B;
                case CharacterIdentityField.Kit: return 0x244;
                case CharacterIdentityField.RacialEnemy: return 0x241;
                default: throw new ArgumentOutOfRangeException("field");
            }
        }

        private static readonly CharacterIdentityChoice[] Genders = {
            Choice(1, "男性", "設定角色性別與施法語音；可辨識的標準角色動畫會同步，頭像與自訂語音保留。"),
            Choice(2, "女性", "設定角色性別與施法語音；可辨識的標準角色動畫會同步，頭像與自訂語音保留。")
        };

        private static readonly CharacterIdentityChoice[] PlayableRaces = {
            Choice(1, "人類", "種族會影響遊戲對職業、裝備和種族能力的判定。人類可依遊戲規則轉職。"),
            Choice(2, "精靈", "遊戲會依精靈種族計算武器擅長與種族能力。"),
            Choice(3, "半精靈", "標準動畫沿用精靈外觀。遊戲以半精靈種族判斷可用規則。"),
            Choice(4, "矮人", "遊戲會依矮人種族及體質計算相關豁免加值。"),
            Choice(5, "半身人", "遊戲會依半身人種族判斷相關豁免與武器加值。"),
            Choice(6, "地侏", "遊戲會依地侏種族及體質計算相關豁免加值。"),
            Choice(7, "半獸人", "修改種族代碼與適用的標準動畫。已儲存的基本屬性不會重新分配。")
        };

        private static readonly CharacterIdentityChoice[] OtherRaces = {
            Choice(125, "吸血鬼（原始設定）", "這是劇情角色或模組來源的特殊種族。"),
            Choice(153, "提夫林（原始設定）", "這是劇情角色或模組來源的特殊種族。"),
            Choice(185, "阿斯莫（原始設定）", "這是劇情角色或模組來源的特殊種族。")
        };

        private static CharacterIdentityChoice Class(uint value, string label, string role)
        { return Choice(value, label, role + " " + ClassHelp); }

        private static readonly CharacterIdentityChoice[] SingleClasses = {
            Class(1, "法師", "使用奧術魔法，可選擇學派專精。"),
            Class(2, "戰士", "以武器與護甲戰鬥，可投入較多武器專擅點。"),
            Class(3, "牧師", "使用神聖魔法及驅散不死生物。"),
            Class(4, "盜賊", "能潛行、扒竊、開鎖及發現或解除陷阱。"),
            Class(5, "吟遊詩人", "可使用吟遊詩歌、奧術與辨識能力。"),
            Class(6, "聖武士", "具武器訓練與遊戲依陣營和專精判定的特殊能力。"),
            Class(11, "德魯伊", "使用自然神術，並依職業專精取得相應能力。"),
            Class(12, "遊俠", "結合武器、自然能力與對種族宿敵的加成。"),
            Class(19, "術士", "自發施放已知的奧術。"),
            Class(20, "武僧", "使用徒手作戰及武僧職業能力。"),
            Class(21, "薩滿", "以神術和薩滿舞蹈發揮職業能力。")
        };

        private static readonly CharacterIdentityChoice[] AllClasses = SingleClasses.Concat(new[] {
            Choice(7, "戰士／法師", ""), Choice(8, "戰士／牧師", ""), Choice(9, "戰士／盜賊", ""),
            Choice(10, "戰士／法師／盜賊", ""), Choice(13, "法師／盜賊", ""), Choice(14, "牧師／法師", ""),
            Choice(15, "牧師／盜賊", ""), Choice(16, "戰士／德魯伊", ""), Choice(17, "戰士／法師／牧師", ""),
            Choice(18, "牧師／遊俠", "")
        }).ToArray();

        private static readonly CharacterIdentityChoice[] Alignments = {
            Choice(0x11, "守序善良", "服膺秩序與正義，並重視他人福祉。"),
            Choice(0x12, "守序中立", "重視規範、責任及秩序。"),
            Choice(0x13, "守序邪惡", "運用規則與階級取得或維護權力。"),
            Choice(0x21, "中立善良", "以他人福祉為重，依情境採用規則或自由行動。"),
            Choice(0x22, "絕對中立", "在秩序、混亂、善良與邪惡之間保持中立。"),
            Choice(0x23, "中立邪惡", "優先考慮自身利益，依情境選擇手段。"),
            Choice(0x31, "混亂善良", "重視自由，也願意幫助他人。"),
            Choice(0x32, "混亂中立", "偏好個人自由，行動常由自身判斷決定。"),
            Choice(0x33, "混亂邪惡", "為達到自身目的，通常無視規則及他人的福祉。")
        };

        private sealed class KitOption
        {
            internal readonly uint ClassId;
            internal readonly CharacterIdentityChoice Choice;
            internal readonly bool Selectable;
            internal KitOption(uint classId, CharacterIdentityChoice choice, bool selectable)
            { ClassId = classId; Choice = choice; Selectable = selectable; }
        }

        private sealed class CharacterRules
        {
            internal readonly KitOption[] Kits;
            internal readonly CharacterIdentityChoice[] Enemies;
            private readonly Dictionary<uint, string> animationNames = new Dictionary<uint, string>();
            private readonly Dictionary<string, uint> animationCodes = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
            private static readonly string[] RaceAvatars = { null, "HUMAN", "ELF", "ELF", "DWARF", "HALFLING", "GNOME", "HALFORC" };
            private static readonly HashSet<string> AvatarClasses = new HashSet<string>(
                new[] { "CLERIC", "FIGHTER", "MAGE", "THIEF", "MONK" }, StringComparer.OrdinalIgnoreCase);

            internal CharacterRules(ResourceCatalog catalog)
            {
                Kits = catalog == null ? new KitOption[0] : ParseKits(catalog).ToArray();
                var enemies = new List<CharacterIdentityChoice> {
                    Choice(0, "無", "只在具有種族宿敵能力的角色上生效。")
                };
                if (catalog != null)
                {
                    enemies.AddRange(ParseEnemies(catalog));
                    foreach (var row in Words(catalog.GetRuleTable("ANIMATE")))
                    {
                        uint code;
                        if (row.Length < 2 || !TryNumber(row[0], out code)) continue;
                        string avatar = row[1].ToUpperInvariant();
                        string[] parts = avatar.Split('_');
                        if (parts.Length != 3 || !AvatarClasses.Contains(parts[0]) ||
                            !new[] { "MALE", "FEMALE" }.Contains(parts[1]) || !RaceAvatars.Contains(parts[2]))
                            continue;
                        animationNames[code] = avatar;
                        animationCodes[avatar] = code;
                    }
                }
                Enemies = enemies.ToArray();
            }

            internal void AdjustAnimation(byte[] changed, CharacterIdentityField field, uint value)
            {
                uint current = BitConverter.ToUInt32(changed, AnimationOffset);
                string name;
                if (!animationNames.TryGetValue(current, out name)) return;
                string[] parts = name.Split('_');
                if (field == CharacterIdentityField.Gender)
                    parts[1] = value == 1 ? "MALE" : "FEMALE";
                else
                    parts[2] = RaceAvatars[value];
                uint target;
                if (animationCodes.TryGetValue(String.Join("_", parts), out target))
                    SaveData.PutUInt32(changed, AnimationOffset, target);
            }

            private static IEnumerable<KitOption> ParseKits(ResourceCatalog catalog)
            {
                var table = new RuleTable(catalog.GetRuleTable("KITLIST"));
                var seen = new HashSet<uint>();
                foreach (var row in table.Rows)
                {
                    uint index, classId, scriptId;
                    string symbol = table.Get(row, "ROWNAME");
                    if (String.IsNullOrEmpty(symbol) || !TryNumber(row[0], out index) || index == 0 || index > 0x3FFF ||
                        !TryNumber(table.Get(row, "CLASS"), out classId)) continue;
                    if (!TryNumber(table.Get(row, "KITIDS"), out scriptId)) scriptId = 0x4000 | index;

                    // KIT.IDS represents the two 16-bit words in reverse order to
                    // the saved dword. This also handles legacy Wild Mage and Barbarian.
                    uint value = (scriptId << 16) | (scriptId >> 16);
                    if (value == 0 || value == BaseKit || !seen.Add(value)) continue;
                    string label;
                    if (!KitLabels.TryGetValue(symbol, out label))
                        label = LocalText(catalog, table.Get(row, "MIXED"));
                    if (String.IsNullOrWhiteSpace(label)) label = symbol.Replace('_', ' ');
                    string description = ShortHelp(LocalText(catalog, table.Get(row, "HELP")), label);
                    bool selectable = !symbol.EndsWith("_OLD", StringComparison.OrdinalIgnoreCase) &&
                        !symbol.Equals("GRIZZLY_BEAR",StringComparison.OrdinalIgnoreCase);
                    yield return new KitOption(classId, Choice(value, label,
                        description.Length == 0 ? KitHelp : description + " " + KitHelp), selectable);
                }
            }

            private static IEnumerable<CharacterIdentityChoice> ParseEnemies(ResourceCatalog catalog)
            {
                var table = new RuleTable(catalog.GetRuleTable("HATERACE"));
                var seen = new HashSet<uint>();
                foreach (var row in table.Rows)
                {
                    uint id;
                    if (!TryNumber(table.Get(row, "IDS"), out id) || id == 0 || id > 255 || !seen.Add(id)) continue;
                    string label = LocalText(catalog, table.Get(row, "STRREF"));
                    if (String.IsNullOrWhiteSpace(label)) label = row[0].Replace('_', ' ');
                    string help = ShortHelp(LocalText(catalog, table.Get(row, "STRREF_HELP")), label);
                    yield return Choice(id, label, help.Length > 0 ? help : "對這類生物適用種族宿敵加值。");
                }
            }

            private static string LocalText(ResourceCatalog catalog, string textRef)
            {
                int strRef;
                return Int32.TryParse(textRef, NumberStyles.Integer, CultureInfo.InvariantCulture, out strRef) && strRef >= 0
                    ? catalog.GetText(strRef).Trim() : "";
            }

            private static string ShortHelp(string text, string label)
            {
                var line = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(value => value.Trim()).FirstOrDefault(value => value.Length >= 12 &&
                        !value.TrimEnd(':','：').Equals(label,StringComparison.OrdinalIgnoreCase));
                if (line == null) return "";
                return line.Length <= 120 ? line : line.Substring(0,120) + "…";
            }
        }

        private sealed class RuleTable
        {
            private readonly string[] columns;
            internal readonly IEnumerable<string[]> Rows;

            internal RuleTable(string text)
            {
                string[][] fields = Words(text).ToArray();
                bool valid = fields.Length >= 3 && fields[0][0].Equals("2DA", StringComparison.OrdinalIgnoreCase);
                columns = valid ? fields[2] : new string[0];
                Rows = valid ? fields.Skip(3) : Enumerable.Empty<string[]>();
            }

            internal string Get(string[] row, string column)
            {
                int i = Array.FindIndex(columns, key => key.Equals(column, StringComparison.OrdinalIgnoreCase)) + 1;
                return i > 0 && i < row.Length ? row[i] : "";
            }
        }

        private static IEnumerable<string[]> Words(string text)
        {
            using (var input = new StringReader(text))
            {
                string line;
                while ((line = input.ReadLine()) != null)
                {
                    int comment = line.IndexOf("//",StringComparison.Ordinal);
                    if (comment >= 0) line = line.Substring(0,comment);
                    string[] fields = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                    if (fields.Length > 0) yield return fields;
                }
            }
        }

        private static bool TryNumber(string text, out uint value)
        {
            if (text.StartsWith("0x",StringComparison.OrdinalIgnoreCase))
                return UInt32.TryParse(text.Substring(2),NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out value);
            return UInt32.TryParse(text,NumberStyles.Integer,CultureInfo.InvariantCulture,out value);
        }

        private static readonly Dictionary<string, string> KitLabels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
            { "BERSERKER", "狂戰士" }, { "WIZARD_SLAYER", "法師殺手" }, { "KENSAI", "劍聖" },
            { "CAVALIER", "騎士" }, { "INQUISITOR", "審判者" }, { "UNDEAD_HUNTER", "不死生物獵人" },
            { "FERALAN", "弓箭手" }, { "STALKER", "追蹤者" }, { "BEASTMASTER", "馴獸師" },
            { "ASSASIN", "刺客" }, { "ASSASSIN", "刺客" }, { "BOUNTY_HUNTER", "賞金獵人" }, { "SWASHBUCKLER", "豪俠" },
            { "BLADE", "劍舞者" }, { "JESTER", "弄臣" }, { "SKALD", "戰歌詩人" },
            { "TOTEMIC_DRUID", "圖騰德魯伊" }, { "SHAPESHIFTER", "變形者" }, { "BEAST_FRIEND", "復仇者" },
            { "TALOS", "塔洛斯祭司" }, { "HELM", "海姆祭司" }, { "LATHANDER", "洛山達祭司" },
            { "ABJURER", "防護師" }, { "CONJURER", "咒法師" }, { "DIVINER", "預言師" },
            { "ENCHANTER", "惑控師" }, { "ILLUSIONIST", "幻術師" }, { "INVOKER", "塑能師" },
            { "NECROMANCER", "死靈師" }, { "TRANSMUTER", "變化師" }, { "WILDMAGE", "狂野法師" },
            { "BARBARIAN", "野蠻人" }, { "BLACKGUARD", "黑衛" }, { "SHADOWDANCER", "影舞者" },
            { "DWARVEN_DEFENDER", "矮人防禦者" }, { "DRAGON_DISCIPLE", "龍脈術士" },
            { "DARK_MOON", "暗月武僧" }, { "SUN_SOUL", "日魂武僧" },
            { "OHTYR", "提爾祭司" }, { "OHTYR_OLD", "提爾祭司（舊版）" }, { "OHTEMPUS", "坦帕斯祭司" }
        };
    }
}
