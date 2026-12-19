using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace ThreeRealms
{
    public sealed class ResourceCatalog
    {
        private const ushort ItemResourceType = 0x03ed, SpellResourceType = 0x03ee;
        private const ushort IdsResourceType = 0x03f0, CreatureResourceType = 0x03f1,
            TableResourceType = 0x03f4, ExternalEffectResourceType = 0x03f8;
        private static readonly HashSet<string> CharacterRuleTables = new HashSet<string>(
            new[] { "KITLIST", "HATERACE", "SPLPROT", "MSCHOOL", "MSECTYPE", "WEAPPROF" }, StringComparer.OrdinalIgnoreCase);
        // These are the IDS table values used by creature-type effects such as #100 and #219.
        private static readonly string[] EffectCreatureTables =
            { "EA", "GENERAL", "RACE", "CLASS", "SPECIFIC", "GENDER", "ALIGN", "KIT" };
        private static readonly HashSet<string> IdentifierRuleTables = new HashSet<string>(
            EffectCreatureTables.Concat(new[] { "ANIMATE", "ALIGNMEN", "PROJECTL", "SLOTS", "SEQ", "ITEMCAT", "SPLSTATE", "STATE", "MODAL" }),
            StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string> CreatureLabels =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // IDS symbols are translated here. The ID is always read from the installed table.
            { "ANYONE", "任何對象" }, { "INANIMATE", "無生命物體" }, { "PC", "隊伍成員" },
            { "FAMILIAR", "魔寵" }, { "ALLY", "盟友" }, { "CONTROLLED", "已受控制" },
            { "CHARMED", "受魅惑" }, { "REALLYCHARMED", "完全受魅惑" },
            { "GOODBUTRED", "友善對象（紅圈）" }, { "GOODBUTBLUE", "友善對象（藍圈）" },
            { "EVILBUTGREEN", "敵對對象（綠圈）" }, { "EVILBUTBLUE", "敵對對象（藍圈）" }, { "CHARMED_PC", "遭敵方魅惑" },
            { "GOODCUTOFF", "所有友善對象" }, { "NOTGOOD", "所有非友善對象" },
            { "AREAOBJECT", "區域物件" }, { "ANYTHING", "任何類型" }, { "NOTNEUTRAL", "所有非中立對象" },
            { "NOTEVIL", "所有非敵對對象" }, { "EVILCUTOFF", "所有敵對對象" }, { "ENEMY", "敵人" },
            { "GENERAL_ITEM", "一般物品" }, { "HUMANOID", "類人生物" }, { "ANIMAL", "動物" },
            { "DEAD", "已死亡" }, { "UNDEAD", "不死生物" }, { "GIANTHUMANOID", "巨型類人生物" },
            { "FROZEN", "已凍結" }, { "PLANT", "植物" }, { "MONSTER", "怪物" },
            { "WEAPON", "武器" }, { "ARMOR", "護甲" }, { "AMULET", "護符" }, { "BELT", "腰帶" },
            { "BOOTS", "靴子" }, { "AMMO", "彈藥" }, { "HELMET", "頭盔" }, { "KEY", "鑰匙" },
            { "POTION", "藥水" }, { "RING", "戒指" }, { "SCROLL", "卷軸" }, { "SHIELD", "盾牌" }, { "GLOVES", "手套" },

            { "HUMAN", "人類" }, { "ELF", "精靈" }, { "HALF_ELF", "半精靈" },
            { "DWARF", "矮人" }, { "HALFLING", "半身人" }, { "GNOME", "地侏" }, { "HALFORC", "半獸人" },
            { "ANKHEG", "掘地蟲" }, { "BEAR", "熊" }, { "DOG", "狗" }, { "CAT", "貓" }, { "WOLF", "狼" },
            { "GHOUL", "食屍鬼" }, { "HOBGOBLIN", "大地精" }, { "OGRE", "食人魔" }, { "SPIDER", "蜘蛛" },
            { "SKELETON", "骷髏" }, { "DEMONIC", "惡魔類" }, { "BEHOLDER", "眼魔" },
            { "LYCANTHROPE", "獸化人類" }, { "TROLL", "巨魔" }, { "SNOW_TROLL", "雪地巨魔" },
            { "MIND_FLAYER", "奪心魔" }, { "VAMPIRE", "吸血鬼" }, { "ORC", "獸人" }, { "GOBLIN", "地精" },
            { "GOLEM", "魔像" }, { "ELEMENTAL", "元素生物" }, { "DRAGON", "龍" },
            { "ZOMBIE", "殭屍" }, { "LICH", "巫妖" }, { "DEMILICH", "半巫妖" },
            { "BASILISK", "石化蜥蜴" }, { "CARRIONCRAWLER", "腐屍爬蟲" }, { "DOPPLEGANGER", "變形怪" },
            { "ETTERCAP", "蛛人" }, { "GIBBERLING", "狂猿" }, { "GNOLL", "豺狼人" }, { "KOBOLD", "狗頭人" },
            { "WYVERN", "雙足飛龍" }, { "SLIME", "黏液怪" }, { "FAIRY", "妖精" }, { "VAMPYRE", "吸血怪" },
            { "OTYUGH", "腐食獸" }, { "RAKSHASA", "羅剎" }, { "UMBERHULK", "巨怪" }, { "SAHUAGIN", "沙華魚人" },
            { "SHADOW", "幽影" }, { "SPECTRE", "幽靈" }, { "WRAITH", "怨靈" }, { "KUO-TOA", "寇濤魚人" },
            { "MIST", "霧怪" }, { "DUERGAR", "灰矮人" }, { "MEPHIT", "魔蝠" }, { "MIMIC", "擬態怪" },
            { "IMP", "小魔鬼" }, { "GIANT", "巨人" }, { "GENIE", "巨靈" }, { "STATUE", "雕像" },
            { "RABBIT", "兔子" }, { "GITHYANKI", "吉斯洋基人" }, { "TIEFLING", "提夫林" }, { "YUANTI", "蛇人" },
            { "SOLAR", "熾天神使" }, { "ANTISOLAR", "墮落熾天神使" },
            { "PLANATAR", "異界神使" }, { "DARKPLANATAR", "黑暗異界神使" },
            { "BEETLE", "甲蟲" }, { "LIZARDMAN", "蜥蜴人" }, { "MYCONID", "蕈人" }, { "BUGBEAR", "熊地精" },
            { "FEYR", "驚怖魔" }, { "POMAB_IMAGE", "波馬的虛像" },
            { "HOOK_HORROR", "鉤爪恐獸" }, { "SHRIEKER", "尖嘯蕈" }, { "SALAMANDER", "蠑螈怪" },
            { "BIRD", "鳥類" }, { "MINOTAUR", "牛頭人" }, { "DRIDER", "蛛化卓爾" }, { "SIMULACRUM", "擬像" },
            { "HARPY", "鷹身女妖" }, { "SPECTRAL_UNDEAD", "虛體不死生物" }, { "SHAMBLING_MOUND", "蔓生怪" },
            { "CHIMERA", "奇美拉" }, { "HALF_DRAGON", "半龍" }, { "YETI", "雪怪" }, { "KEG", "木桶" },
            { "WILL-O-WISP", "鬼火" }, { "MAMMAL", "哺乳類" }, { "REPTILE", "爬蟲類" }, { "TREANT", "樹人" },
            { "AASIMAR", "阿斯莫" }, { "ETTIN", "雙頭巨人" }, { "MANTICORE", "獅蠍" },
            { "SVIRFNEBLIN", "深地地侏" }, { "CHICKEN", "雞" }, { "NO_RACE", "無種族" },
            { "SWORD", "劍" }, { "BOW", "弓" }, { "XBOW", "弩" }, { "STAFF", "法杖" }, { "SLING", "投石索" },
            { "MACE", "釘頭錘" }, { "DAGGER", "匕首" }, { "SPEAR", "長矛" }, { "FIST", "拳" },
            { "HAMMER", "錘" }, { "MORNINGSTAR", "晨星錘" }, { "ROBES", "長袍" },
            { "LEATHER", "皮甲" }, { "CHAIN", "鎖甲" }, { "PLATE", "板甲" },

            { "MAGE", "法師" }, { "FIGHTER", "戰士" }, { "CLERIC", "牧師" }, { "THIEF", "盜賊" },
            { "BARD", "吟遊詩人" }, { "PALADIN", "聖武士" }, { "DRUID", "德魯伊" }, { "RANGER", "遊俠" },
            { "SORCERER", "術士" }, { "MONK", "武僧" }, { "SHAMAN", "薩滿" },
            { "FIGHTER_MAGE", "戰士／法師" }, { "FIGHTER_CLERIC", "戰士／牧師" },
            { "FIGHTER_THIEF", "戰士／盜賊" }, { "FIGHTER_DRUID", "戰士／德魯伊" },
            { "FIGHTER_MAGE_THIEF", "戰士／法師／盜賊" }, { "FIGHTER_MAGE_CLERIC", "戰士／法師／牧師" },
            { "MAGE_THIEF", "法師／盜賊" }, { "CLERIC_MAGE", "牧師／法師" },
            { "CLERIC_THIEF", "牧師／盜賊" }, { "CLERIC_RANGER", "牧師／遊俠" },
            { "MAGE_ALL", "所有法師類" }, { "FIGHTER_ALL", "所有戰士類" }, { "CLERIC_ALL", "所有牧師類" },
            { "THIEF_ALL", "所有盜賊類" }, { "BARD_ALL", "所有吟遊詩人類" }, { "PALADIN_ALL", "所有聖武士類" },
            { "DRUID_ALL", "所有德魯伊類" }, { "RANGER_ALL", "所有遊俠類" }, { "NO_CLASS", "無職業" },
            { "BASILISK_GREATER", "高等石化蜥蜴" }, { "BEAR_BLACK", "黑熊" }, { "BEAR_BROWN", "棕熊" },
            { "BEAR_CAVE", "洞熊" }, { "BEAR_POLAR", "北極熊" }, { "BEETLE_RHINO", "獨角甲蟲" },
            { "DOG_WAR", "戰犬" }, { "DOG_WILD", "野犬" }, { "DOPPLEGANGER_GREATER", "高等變形怪" },
            { "ELEMENTAL_AIR", "氣元素" }, { "ELEMENTAL_EARTH", "土元素" },
            { "ELEMENTAL_FIRE", "火元素" }, { "ELEMENTAL_WATER", "水元素" },
            { "FAIRY_DRYAD", "樹精" }, { "FAIRY_NEREID", "海仙女" }, { "FAIRY_NYMPH", "寧芙" }, { "FAIRY_SIRINE", "海妖女" },
            { "DRIZZT", "崔斯特" }, { "ELMINSTER", "伊爾明斯特" }, { "SAREVOK", "沙洛佛克" }, { "VOLO", "瓦羅" },
            { "GHOUL_GHAST", "妖鬼" }, { "GHOUL_REVEANT", "亡魂" }, { "OGRE_OGRILLON", "魔獸人" },
            { "NEOTHELID", "奪心巨蟲" }, { "REMORHAZ", "冰蠕蟲" },
            { "GENIE_DJINNI", "風巨靈" }, { "GENIE_DAO", "土巨靈" }, { "GENIE_EFREETI", "火巨靈" },
            { "GENIE_NOBLE_DJINNI", "貴族風巨靈" }, { "GENIE_NOBLE_EFREETI", "貴族火巨靈" },
            { "GOLEM_CLAY", "黏土魔像" }, { "GOLEM_FLESH", "血肉魔像" }, { "GOLEM_ICE", "寒冰魔像" },
            { "GOLEM_IRON", "鋼鐵魔像" }, { "GOLEM_STONE", "石魔像" },
            { "GREEN_DRAGON", "綠龍" }, { "RED_DRAGON", "紅龍" }, { "SHADOW_DRAGON", "影龍" }, { "SILVER_DRAGON", "銀龍" },
            { "GREEN_SLIME", "綠色黏液怪" }, { "GREY_OOZE", "灰泥怪" }, { "MUSTARD_JELLY", "芥末膠怪" },
            { "OCRE_JELLY", "赭色膠怪" }, { "OLIVE_SLIME", "橄欖色黏液怪" },
            { "DEATHKNIGHT", "死亡騎士" }, { "TANARI", "塔那厘惡魔" }, { "SPECTRAL_TROLL", "幽靈巨魔" },
            { "SKELETON_WARRIOR", "骷髏戰士" }, { "WEREWOLF", "狼人" }, { "WOLFWERE", "人化狼" }, { "WIGHT", "屍妖" },
            { "OGRE_HALFOGRE", "半食人魔" }, { "OGRE_MAGE", "食人魔法師" },
            { "SPIDER_GIANT", "巨型蜘蛛" }, { "SPIDER_HUGE", "大型蜘蛛" },
            { "SPIDER_PHASE", "相位蜘蛛" }, { "SPIDER_SWORD", "劍蛛" }, { "SPIDER_WRAITH", "怨靈蛛" },
            { "SPIDER_CENTEOL", "珊蒂兒的蜘蛛" }, { "FOOD_CREATURE", "獵物" }, { "HUNTER_CREATURE", "獵手" },
            { "WOLF_WORG", "座狼" }, { "WOLF_DIRE", "凶暴狼" }, { "WOLF_WINTER", "冬狼" },
            { "WOLF_VAMPIRIC", "吸血狼" }, { "WOLF_DREAD", "恐狼" }, { "ZOMBIE_NORMAL", "一般殭屍" },
            { "SALAMANDER_FIRE", "火焰蠑螈" }, { "SALAMANDER_FROST", "冰霜蠑螈" },
            { "INNOCENT", "平民" }, { "FLAMING_FIST", "焰拳" }, { "TOWN_GUARD", "城鎮衛兵" },
            { "CANDLEKEEP_WATCHER", "燭堡守衛" }, { "AMNISH_SOLDIER", "安姆士兵" },
            { "WIZARD_EYE", "法師之眼" }, { "LONG_SWORD", "長劍" }, { "LONG_BOW", "長弓" },

            { "ALLIES", "友方群組" }, { "ALLIES2", "友方群組 2" }, { "ALLIES3", "友方群組 3" },
            { "ALLIES_NEUTRAL", "中立友方群組" }, { "ALLIES_NEUTRAL2", "中立友方群組 2" },
            { "HOSTILES", "敵方群組" }, { "HOSTILES2", "敵方群組 2" }, { "HOSTILES3", "敵方群組 3" },
            { "HOSTILES4", "敵方群組 4" }, { "NEUTRALS", "中立群組" }, { "NORMAL", "一般" },
            { "MAGIC", "魔法類" }, { "NO_MAGIC", "非魔法類" }, { "CULTIST", "教團信徒" },
            { "DARK_DRUID", "黑暗德魯伊" }, { "GOOD_DRUID", "善良德魯伊" }, { "DROW", "卓爾精靈" },
            { "FIEND", "邪魔" }, { "FIEND_SUMMONED", "召喚的邪魔" }, { "IRON_THRONE", "鐵王座" },
            { "PETRIFIED", "已石化" }, { "PRIEST", "祭司" }, { "SACRIFICE", "祭品" },
            { "SHARRAN", "莎爾信徒" }, { "SLAYER", "殺戮者" }, { "SPIRIT", "靈體" },
            { "UNDERDARK", "幽暗地域" }, { "WATER_DWELLING", "水棲" }, { "CRUSADERS", "遠征軍" },
            { "AUTINN_CREW", "奧廷的同夥" }, { "LUCILLA_CREW", "露西拉的同夥" }, { "CULAK_SPIDER", "庫拉克蜘蛛群組" },

            { "MALE", "男性" }, { "FEMALE", "女性" }, { "OTHER", "其他" }, { "NIETHER", "無性別" },
            { "BOTH", "兼具兩種性別" }, { "SUMMONED", "召喚生物" }, { "ILLUSIONARY", "幻象" },
            { "SUMMONED_DEMON", "召喚的惡魔" }, { "IMPRISONED_SUMMONED", "被禁錮的召喚生物" },
            { "EXTRA", "額外分類 1" }, { "EXTRA2", "額外分類 2" }, { "EXTRA3", "額外分類 3" },
            { "EXTRA4", "額外分類 4" }, { "EXTRA5", "額外分類 5" }, { "EXTRA6", "額外分類 6" },
            { "EXTRA7", "額外分類 7" }, { "EXTRA8", "額外分類 8" }, { "EXTRA9", "額外分類 9" },
            { "EXTRA10", "額外分類 10" },
            { "NONE", "無" }, { "LAWFUL_GOOD", "守序善良" }, { "LAWFUL_NEUTRAL", "守序中立" },
            { "LAWFUL_EVIL", "守序邪惡" }, { "NEUTRAL_GOOD", "中立善良" }, { "NEUTRAL", "中立" },
            { "NEUTRAL_EVIL", "中立邪惡" }, { "CHAOTIC_GOOD", "混亂善良" }, { "CHAOTIC_NEUTRAL", "混亂中立" },
            { "CHAOTIC_EVIL", "混亂邪惡" }, { "MASK_GOOD", "所有善良陣營" }, { "MASK_EVIL", "所有邪惡陣營" },
            { "MASK_GENEUTRAL", "所有善惡中立陣營" }, { "MASK_LCNEUTRAL", "所有秩序中立陣營" },
            { "MASK_LAWFUL", "所有守序陣營" }, { "MASK_CHAOTIC", "所有混亂陣營" },

            { "TRUECLASS", "基礎職業" }, { "BERSERKER", "狂戰士" }, { "WIZARDSLAYER", "法師殺手" },
            { "KENSAI", "劍聖" }, { "CAVALIER", "騎士" }, { "INQUISITOR", "審判者" },
            { "UNDEADHUNTER", "不死生物獵人" }, { "MAGESCHOOL_ABJURER", "防護師" }, { "MAGESCHOOL_CONJURER", "咒法師" },
            { "MAGESCHOOL_DIVINER", "預言師" }, { "MAGESCHOOL_ENCHANTER", "惑控師" }, { "MAGESCHOOL_GENERALIST", "通才法師" },
            { "MAGESCHOOL_ILLUSIONIST", "幻術師" }, { "MAGESCHOOL_INVOKER", "塑能師" },
            { "MAGESCHOOL_NECROMANCER", "死靈師" }, { "MAGESCHOOL_TRANSMUTER", "變化師" },
            { "FERALAN", "弓箭手" }, { "STALKER", "追蹤者" }, { "BEASTMASTER", "馴獸師" },
            { "ASSASIN", "刺客" }, { "ASSASSIN", "刺客" }, { "BOUNTYHUNTER", "賞金獵人" },
            { "SWASHBUCKLER", "豪俠" }, { "BLADE", "劍舞者" }, { "JESTER", "弄臣" }, { "SKALD", "戰歌詩人" },
            { "GODTALOS", "塔洛斯祭司" }, { "GODHELM", "海姆祭司" }, { "GODLATHANDER", "洛山達祭司" },
            { "TOTEMIC", "圖騰德魯伊" }, { "SHAPESHIFTER", "變形者" }, { "BEASTFRIEND", "復仇者" },
            { "BARBARIAN", "野蠻人" }, { "WILDMAGE", "狂野法師" }, { "BLACKGUARD", "黑衛" },
            { "SHADOWDANCER", "影舞者" }, { "DWARVEN_DEFENDER", "矮人防禦者" },
            { "DRAGON_DISCIPLE", "龍脈術士" }, { "DARK_MOON", "暗月武僧" }, { "SUN_SOUL", "日魂武僧" },
            { "GRIZZLY_BEAR", "灰熊" }, { "OHTYR", "提爾祭司" }, { "OHTEMPUS", "坦帕斯祭司" }
        };
        private static readonly Dictionary<string, string> RaceSearchAliases =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "OGRE", "歐格" },
            { "TROLL", "食人魔類／巨魔類" },
            { "LYCANTHROPE", "獸化人／獸化症生物" },
            { "GNOME", "侏儒" },
            { "DEMONIC", "惡魔" },
            { "YUANTI", "袁提" }
        };
        private const int MaxRuleBytes = 1024 * 1024;
        private const uint ResourceIndexMask = 0x3fff;
        private const int MaxItemBytes = 16 * 1024 * 1024;
        private const int DeathVariableOffset = 0x280, DeathVariableSize = 32;
        private readonly DialogTable dialog,gameDialog;
        private readonly Dictionary<string, ItemInfo> items = new Dictionary<string, ItemInfo>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, SpellInfo> spells = new Dictionary<string, SpellInfo>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> characterRules = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly EffectValueChoice[][] creatureChoices;
        private readonly Dictionary<string, EffectValueChoice[]> identifierChoices;
        internal readonly Dictionary<string, string> EffectCreatures = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> creatureScripts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly ILookup<string, string> namesByScript;
        internal readonly ILookup<string, string> CreatureFiles;
        internal readonly Dictionary<string, uint> ExternalEffects = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
        public List<SpellInfo> Spells { get; private set; }
        public string Root { get; private set; }
        public string Language { get; private set; }
        public string CustomDialogPath { get; private set; }
        public List<ItemInfo> Items { get; private set; }
        public List<string> Warnings { get; private set; }
        public static ResourceCatalog Open(string install) { return new ResourceCatalog(install, null); }
        public static ResourceCatalog Open(string install,string language) { return new ResourceCatalog(install,language); }
        public string GetText(int strRef) { return dialog.GetText(strRef); }

        internal string[] CreatureNames(string scriptName)
        {
            if (String.IsNullOrWhiteSpace(scriptName)) return new string[0];
            return namesByScript[scriptName].Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }

        internal IEnumerable<string> CreatureScripts { get { return namesByScript.Select(group => group.Key); } }

        internal IEnumerable<KeyValuePair<int, string>> FindEffectTexts(string query, int limit)
        {
            query = (query ?? "").Trim();
            if (limit <= 0 || query.Length == 0) yield break;
            int strRef;
            if (Int32.TryParse(query.TrimStart('#'), NumberStyles.None, CultureInfo.InvariantCulture, out strRef))
            {
                string exact = GetSearchableText(strRef);
                if (!String.IsNullOrWhiteSpace(exact)) yield return new KeyValuePair<int, string>(strRef, exact);
                yield break;
            }
            if (query.Length < 2) yield break;

            int count = Math.Max(dialog.Count, gameDialog.Count);
            for (strRef = 0; strRef < count; strRef++)
            {
                string value = GetSearchableText(strRef);
                if (value.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) < 0) continue;
                yield return new KeyValuePair<int, string>(strRef, value);
                if (--limit == 0) yield break;
            }
        }

        internal string GetSearchableText(int strRef)
        {
            try { return dialog.GetText(strRef); }
            catch (DecoderFallbackException)
            {
                // An unreadable row in a localization file should not break a full-table search.
                try { return gameDialog.GetText(strRef); }
                catch (DecoderFallbackException) { return ""; }
            }
        }

        internal string GetRuleTable(string code)
        {
            string value;
            return characterRules.TryGetValue(code, out value) ? value : "";
        }

        internal IEnumerable<EffectValueChoice> EffectCreatureChoices(uint table)
        {
            return table < 2 || table - 2 >= creatureChoices.Length
                ? Enumerable.Empty<EffectValueChoice>() : creatureChoices[table - 2];
        }

        internal EffectValueChoice[] EffectIdentifierChoices(string table)
        {
            EffectValueChoice[] values;
            return identifierChoices.TryGetValue(table, out values) ? values : new EffectValueChoice[0];
        }

        private EffectValueChoice[] LoadCreatureChoices(int index)
        {
            string source = EffectCreatureTables[index];
            string definitions = GetRuleTable(source);
            if (source == "ALIGN" && String.IsNullOrWhiteSpace(definitions))
            {
                source = "ALIGNMEN";
                definitions = GetRuleTable(source);
            }
            return ParseIdentifierChoices(definitions, source).ToArray();
        }

        private static IEnumerable<EffectValueChoice> ParseIdentifierChoices(string definitions, string source)
        {
            var names = new Dictionary<uint, List<string>>();
            using (var reader = new StringReader(definitions))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    int comment = line.IndexOf("//", StringComparison.Ordinal);
                    if (comment >= 0) line = line.Substring(0, comment);
                    string[] fields = line.Split((char[])null, 2, StringSplitOptions.RemoveEmptyEntries);
                    uint id;
                    if (fields.Length != 2 || !TryIdentifierNumber(fields[0], out id)) continue;

                    List<string> aliases;
                    if (!names.TryGetValue(id, out aliases))
                    {
                        aliases = new List<string>();
                        names.Add(id, aliases);
                    }
                    string name = fields[1].Trim();
                    if (!aliases.Contains(name, StringComparer.OrdinalIgnoreCase)) aliases.Add(name);
                }
            }

            foreach (var entry in names.OrderBy(pair => pair.Key))
            {
                IEnumerable<string> displaySymbols = entry.Value;
                if (source == "CLASS")
                    displaySymbols = displaySymbols.OrderByDescending(name => name.EndsWith("_ALL", StringComparison.OrdinalIgnoreCase));
                string label = displaySymbols.Where(CreatureLabels.ContainsKey)
                    .Select(name => CreatureLabels[name]).FirstOrDefault()
                    ?? EffectIdentifierLabels.Display(source, entry.Key, entry.Value[0]);
                string help = source + ".IDS  ·  " + String.Join("／", entry.Value);
                if (source == "RACE")
                {
                    if (label == "巨魔") label += "（食人魔類）";
                    string aliases = String.Join("／", entry.Value.Where(RaceSearchAliases.ContainsKey)
                        .Select(name => RaceSearchAliases[name]));
                    if (aliases.Length != 0) help += "　可搜尋 " + aliases;
                }
                yield return new EffectValueChoice(entry.Key, label, help, showValue: true);
            }
        }

        private static bool TryIdentifierNumber(string text, out uint id)
        {
            if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                return UInt32.TryParse(text.Substring(2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out id);
            if (UInt32.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out id)) return true;
            int signed;
            if (!Int32.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out signed)) return false;
            id = unchecked((uint)signed);
            return true;
        }
        public static string[] Languages(string root)
        {
            if(GameProfile.IsSteamDownload(root))return new string[0];
            string langs = Path.Combine(root,"lang");
            return !Directory.Exists(langs) ? new string[0] : Directory.GetDirectories(langs).Where(path =>
                File.Exists(Path.Combine(path,"dialog.tlk"))).Select(Path.GetFileName)
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToArray();
        }

        // Steam may service an installation during catalog discovery. Never deny it access.
        internal static FileStream OpenForRead(string path)
        {
            return new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
        }
        internal static byte[] ReadFile(string path,int limit)
        {
            using(var file=OpenForRead(path))
            using(var reader=new BinaryReader(file))
            {
                if(file.Length>limit)throw new InvalidDataException("資源檔案過大。");
                long expected=file.Length;
                byte[] data=reader.ReadBytes((int)expected);
                if(data.Length!=expected || file.Length!=expected)throw new IOException("遊戲資源正在更新。");
                return data;
            }
        }
        internal static string HomeRoot(string root)
        {
            var profile=GameProfile.All.FirstOrDefault(p=>p.IsValidInstall(root));
            if(profile==null)return null;
            string home=Path.GetDirectoryName(profile.DefaultLocalSaveRoot(root,null));
            return profile.IsKnownOtherRoot(home) ? null : home;
        }
        internal static bool HomeOverridesText(string root,string language)
        {
            string home=HomeRoot(root);
            return home!=null && File.Exists(Path.Combine(home,"lang",language,"dialog.tlk"));
        }
        public ResourceCatalog(string root,string requestedLanguage) : this(root,requestedLanguage,null) {}

        public ResourceCatalog(string root,string requestedLanguage,string customDialogPath)
        {
            Root = Path.GetFullPath(root);
            if(GameProfile.IsSteamDownload(Root))throw new InvalidDataException("Steam 下載暫存資料夾仍可能變動，請選擇遊戲正式安裝目錄。");
            if (!String.IsNullOrWhiteSpace(customDialogPath))
            {
                CustomDialogPath=Path.GetFullPath(customDialogPath);
                if(GameProfile.IsSteamDownload(CustomDialogPath))throw new InvalidDataException("請選擇已完成下載的遊戲文字表。");
            }
            var available = Languages(Root);
            Language = (requestedLanguage == null ? new[] {"zh_TW","zh_HK","zh_CN","en_US"}.Concat(available) :
                new[] {requestedLanguage}).FirstOrDefault(x => available.Contains(x, StringComparer.OrdinalIgnoreCase));
            if (Language == null) throw new InvalidDataException("找不到加強版的 lang 語系資料夾與 dialog.tlk。");
            Warnings = new List<string>();
            var containers = new List<PackedDlc>();
            try
            {
                string home=HomeRoot(Root);
                foreach (string file in PackedDlc.Find(Root,home))
                {
                    try
                    {
                        var dlc=new PackedDlc(file);
                        if(dlc.Contains("mod.key")) containers.Add(dlc);
                        else dlc.Dispose();
                    }
                    catch(Exception ex) { if(!IsResourceReadError(ex))throw;Warnings.Add(Path.GetFileName(file)+"："+ex.Message); }
                }
                string translation="lang/"+Language+"/dialog.tlk";
                var textPack=containers.LastOrDefault(c=>c.Contains(translation));
                gameDialog=home!=null && File.Exists(Path.Combine(home,translation)) ? new DialogTable(Path.Combine(home,translation)) :
                    textPack==null ? new DialogTable(Path.Combine(Root,translation)) :
                    new DialogTable(textPack.Read(translation,256*1024*1024));
                dialog=CustomDialogPath==null ? gameDialog : new DialogTable(CustomDialogPath,gameDialog);
                using (var key=OpenForRead(Path.Combine(Root,"chitin.key")))
                    LoadArchivedResources(key,OpenLocalBif,Root,Warnings);
                foreach(var dlc in containers)
                {
                    using(var key=new MemoryStream(dlc.Read("mod.key",64*1024*1024)))
                        LoadArchivedResources(key,dlc.OpenBif,dlc.FileName,Warnings);
                }
                LoadLoose(Path.Combine(Root,"override"));
                LoadLoose(Path.Combine(Root,"lang",Language,"override"));
                foreach(var dlc in containers)
                {
                    foreach(string folder in new[]{"override/","lang/"+Language+"/override/"})
                    foreach(string name in dlc.FilesUnder(folder))
                    {
                        string code=Path.GetFileNameWithoutExtension(name).ToUpperInvariant();
                        ushort type=LooseType(Path.GetExtension(name));
                        if (!IsCatalogResource(code,type)) continue;
                        int limit=IsRuleResource(code,type) ? MaxRuleBytes : MaxItemBytes;
                        LoadLooseEntry(code,type,dlc.FileName+"/"+name,()=>dlc.Read(name,limit));
                    }
                }
                if(home!=null)
                {
                    LoadLoose(Path.Combine(home,"override"));
                    LoadLoose(Path.Combine(home,"lang",Language,"override"));
                }
            }
            finally {foreach(var pack in containers)pack.Dispose();}
            // Index only the winning CRE for each resource code after all overrides have loaded.
            CreatureFiles = creatureScripts.ToLookup(pair => pair.Value, pair => pair.Key.ToUpperInvariant()+".CRE",
                StringComparer.OrdinalIgnoreCase);
            // Unnamed creatures are evidence for discovery only. Keep the existing editable roster.
            namesByScript = creatureScripts.Where(pair=>EffectCreatures[pair.Key].Length!=0)
                .ToLookup(pair => pair.Value, pair => EffectCreatures[pair.Key],
                StringComparer.OrdinalIgnoreCase);
            creatureScripts.Clear();
            creatureChoices = Enumerable.Range(0, EffectCreatureTables.Length).Select(LoadCreatureChoices).ToArray();
            identifierChoices = IdentifierRuleTables.Where(table => GetRuleTable(table).Length != 0)
                .ToDictionary(table => table, table => ParseIdentifierChoices(GetRuleTable(table), table).ToArray(),
                    StringComparer.OrdinalIgnoreCase);
            Spells = spells.Values.OrderBy(v => v.Code, StringComparer.OrdinalIgnoreCase).ToList();
            Items = items.Values.OrderBy(v => v.Code, StringComparer.OrdinalIgnoreCase).ToList();
        }
        // Generated ITMs reference strings allocated during installation in the actual
        // locale TLK. A display-only translation file may reuse that index or predate it.
        private DialogTable ItemDialog(string code)
        {
            if(CustomDialogPath==null || code.Length!=8 || !code.StartsWith("Z7",StringComparison.OrdinalIgnoreCase) ||
                !code.Skip(2).All(Uri.IsHexDigit))return dialog;
            bool generated=File.Exists(Path.Combine(Root,"TR"+code,"editor.owner")) ||
                File.Exists(Path.Combine(Root,"ThreeRealms-ItemBackups",code,"sha256.txt"));
            return generated ? gameDialog : dialog;
        }
        public ItemInfo Find(string code) { ItemInfo value; return code != null && items.TryGetValue(code,out value) ? value : null; }
        internal SpellInfo FindSpell(string code) { SpellInfo value; return code != null && spells.TryGetValue(code,out value) ? value : null; }
        private void LoadLoose(string folder)
        {
            if (!Directory.Exists(folder)) return;
            foreach (string path in Directory.EnumerateFiles(folder))
            {
                string code=Path.GetFileNameWithoutExtension(path).ToUpperInvariant();
                ushort type=LooseType(Path.GetExtension(path));
                if (!IsCatalogResource(code,type)) continue;
                int limit=IsRuleResource(code,type) ? MaxRuleBytes : MaxItemBytes;
                LoadLooseEntry(code,type,path,()=>ReadFile(path,limit));
            }
        }
        private static ushort LooseType(string extension)
        {
            switch (extension.ToLowerInvariant())
            {
                case ".itm": return ItemResourceType;
                case ".spl": return SpellResourceType;
                case ".cre": return CreatureResourceType;
                case ".eff": return ExternalEffectResourceType;
                case ".ids": return IdsResourceType;
                case ".2da": return TableResourceType;
                default: return 0;
            }
        }
        private static bool IsRuleResource(string code, ushort type)
        {
            return (type == TableResourceType && CharacterRuleTables.Contains(code)) ||
                (type == IdsResourceType && IdentifierRuleTables.Contains(code));
        }
        private static bool IsCatalogResource(string code, ushort type)
        {
            return code.Length > 0 && (type == ItemResourceType || type == SpellResourceType ||
                type == CreatureResourceType || type == ExternalEffectResourceType || IsRuleResource(code,type));
        }
        private void LoadLooseEntry(string code,ushort type,string path,Func<byte[]> read)
        {
            if (code.Length>8 || code.Any(c=>c>127)) return;
            try
            {
                AddResource(code,type,read(),path,true);
            }
            catch(Exception ex)
            {
                if (!IsResourceReadError(ex)) throw;
                RemoveUnreadableResource(code, type);
                Warnings.Add(code+"："+ex.Message);
            }
        }
        private void AddResource(string code, ushort type, byte[] data, string path, bool isLoose)
        {
            if (type == SpellResourceType) spells[code] = new SpellInfo(code,data,dialog);
            else if (type == ItemResourceType) items[code] = new ItemInfo(code,data,path,isLoose,ItemDialog(code));
            else if (type == CreatureResourceType)
            {
                if (data.Length < 16 || Encoding.ASCII.GetString(data, 0, 8) != "CRE V1.0")
                    throw new InvalidDataException("不支援的生物資源格式。");
                string title = GetSearchableText(BitConverter.ToInt32(data, 8)).Trim();
                if (!SpellPicker.HasText(title)) title = GetSearchableText(BitConverter.ToInt32(data, 12)).Trim();
                EffectCreatures[code] = SpellPicker.HasText(title) ? title : "";
                creatureScripts.Remove(code);
                if (data.Length >= DeathVariableOffset + DeathVariableSize)
                {
                    string script = ReadDeathCode(data);
                    if (script.Length != 0 && !script.Equals("None", StringComparison.OrdinalIgnoreCase))
                        creatureScripts[code] = script;
                }
            }
            else if (type == ExternalEffectResourceType)
            {
                if (data.Length < 20 || Encoding.ASCII.GetString(data, 0, 8) != "EFF V2.0")
                    throw new InvalidDataException("不支援的外部效果格式。");
                ExternalEffects[code] = BitConverter.ToUInt32(data, 0x10);
            }
            else characterRules[code] = Encoding.UTF8.GetString(data).TrimStart('\uFEFF');
        }

        private void RemoveUnreadableResource(string code, ushort type)
        {
            if (type == SpellResourceType) spells.Remove(code);
            else if (type == ItemResourceType) items.Remove(code);
            else if (type == CreatureResourceType)
            {
                EffectCreatures.Remove(code);
                creatureScripts.Remove(code);
            }
            else if (type == ExternalEffectResourceType) ExternalEffects.Remove(code);
            else characterRules.Remove(code);
        }
        private Stream OpenLocalBif(string name)
        {
            string path=Path.GetFullPath(Path.Combine(Root,name));
            string prefix=Root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)+Path.DirectorySeparatorChar;
            if(!path.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("封存檔路徑超出遊戲資料夾。");
            return OpenForRead(path);
        }
        private static uint ArchiveKey(ushort type, uint index) { return ((uint)type << 16) | index; }
        private void LoadArchivedResources(Stream keyStream,Func<string,Stream> openBif,string container,List<string> warnings)
        {
            using (var key = new BinaryReader(keyStream, Encoding.ASCII))
            {
                CheckHeader(key, "KEY V1  ");
                uint archiveCount = key.ReadUInt32();
                uint resourceCount = key.ReadUInt32();
                uint archiveTable = key.ReadUInt32();
                uint resourceTable = key.ReadUInt32();
                CheckRange(key.BaseStream, archiveTable, archiveCount * 12L);
                CheckRange(key.BaseStream, resourceTable, resourceCount * 14L);

                var groupedResources = new Dictionary<uint, List<KeyResource>>();
                key.BaseStream.Position = resourceTable;
                for (uint i = 0; i < resourceCount; i++)
                {
                    string resRef = ReadIdentifier(key.ReadBytes(8));
                    ushort type = key.ReadUInt16();
                    uint locator = key.ReadUInt32();
                    if (!IsCatalogResource(resRef,type)) continue;
                    uint archive = locator >> 20;
                    if (archive >= archiveCount)
                    {
                        warnings.Add(resRef + " 的 BIF 編號超出 chitin.key 範圍。");
                        continue;
                    }

                    List<KeyResource> refs;
                    if (!groupedResources.TryGetValue(archive, out refs))
                    {
                        refs = new List<KeyResource>();
                        groupedResources.Add(archive, refs);
                    }
                    refs.Add(new KeyResource { Name = resRef, Index = locator & ResourceIndexMask, Type = type });
                }

                foreach (var group in groupedResources.OrderBy(row => row.Key))
                {
                    string name = "BIF " + group.Key.ToString(CultureInfo.InvariantCulture);
                    try
                    {
                        key.BaseStream.Position = archiveTable + group.Key * 12L + 4;
                        uint namePosition = key.ReadUInt32();
                        ushort nameSize = key.ReadUInt16();
                        CheckRange(key.BaseStream, namePosition, nameSize);
                        key.BaseStream.Position = namePosition;
                        name = ReadIdentifier(key.ReadBytes(nameSize));
                        using (var source=openBif(name)) LoadArchive(source,Path.Combine(container,name),group.Value,warnings);
                    }
                    catch (Exception ex)
                    {
                        if (!IsResourceReadError(ex))
                            throw;
                        warnings.Add(name + "：" + ex.Message);
                    }
                }
            }
        }

        private void LoadArchive(Stream source,string archivePath, List<KeyResource> wanted, List<string> warnings)
        {
            using (var bif = new BinaryReader(source, Encoding.ASCII))
            {
                CheckHeader(bif, "BIFFV1  ");
                uint count = bif.ReadUInt32();
                bif.ReadUInt32(); // Tile resources are stored in a separate table.
                uint table = bif.ReadUInt32();
                CheckRange(bif.BaseStream, table, count * 16L);
                bif.BaseStream.Position = table;

                var entries = new Dictionary<uint, ArchiveResource>();
                for (uint i = 0; i < count; i++)
                {
                    uint index = bif.ReadUInt32() & ResourceIndexMask;
                    uint position = bif.ReadUInt32();
                    uint size = bif.ReadUInt32();
                    ushort type = bif.ReadUInt16();
                    bif.ReadUInt16();
                    if (type == ItemResourceType || type == SpellResourceType || type == TableResourceType ||
                        type == IdsResourceType || type == CreatureResourceType || type == ExternalEffectResourceType)
                        entries[ArchiveKey(type, index)] = new ArchiveResource { Position = position, Size = size };
                }

                foreach (var resource in wanted)
                {
                    try
                    {
                        ArchiveResource entry;
                        if (!entries.TryGetValue(ArchiveKey(resource.Type, resource.Index), out entry))
                            throw new InvalidDataException("找不到索引記錄。");
                        CheckRange(bif.BaseStream, entry.Position, entry.Size);
                        bif.BaseStream.Position = entry.Position;
                        int limit = IsRuleResource(resource.Name,resource.Type) ? MaxRuleBytes : MaxItemBytes;
                        if (entry.Size > limit) throw new InvalidDataException("資源定義檔案過大。");
                        int size = resource.Type == CreatureResourceType ? (int)Math.Min(entry.Size, DeathVariableOffset + DeathVariableSize) :
                            resource.Type == ExternalEffectResourceType ? (int)Math.Min(entry.Size, 20u) : (int)entry.Size;
                        byte[] data = bif.ReadBytes(size);
                        AddResource(resource.Name,resource.Type,data,archivePath,false);
                    }
                    catch (Exception ex)
                    {
                        if (!IsResourceReadError(ex))
                            throw;
                        RemoveUnreadableResource(resource.Name, resource.Type);
                        warnings.Add(resource.Name + "：" + ex.Message);
                    }
                }
            }
        }

        private static bool IsResourceReadError(Exception ex)
        {
            return ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException ||
                ex is ArgumentException || ex is NotSupportedException;
        }

        private static void CheckHeader(BinaryReader reader, string expected)
        {
            if (Encoding.ASCII.GetString(reader.ReadBytes(8)) != expected)
                throw new InvalidDataException("不支援的遊戲檔案格式，需要 " + expected.TrimEnd() + "。");
        }

        private static void CheckRange(Stream stream, long offset, long size)
        {
            if (offset < 0 || size < 0 || offset > stream.Length - size)
                throw new InvalidDataException("遊戲資料的偏移或長度超出檔案範圍。");
        }

        // Never substitute '?' for a high byte or trim significant bytes in a death variable.
        private static string ReadDeathCode(byte[] data)
        {
            int end = DeathVariableOffset;
            while (end < DeathVariableOffset + DeathVariableSize && data[end] != 0)
            {
                if (data[end] < 32 || data[end] > 126) return "";
                end++;
            }
            string name = Encoding.ASCII.GetString(data,DeathVariableOffset,end - DeathVariableOffset);
            return name.Trim() == name ? name : "";
        }

        private static string ReadIdentifier(byte[] data)
        {
            return ReadIdentifier(data, 0, data.Length);
        }

        private static string ReadIdentifier(byte[] data, int offset, int size)
        {
            int end = Array.IndexOf(data, (byte)0, offset, size);
            return Encoding.ASCII.GetString(data, offset, end < 0 ? size : end - offset).Trim();
        }

        private struct KeyResource
        {
            public string Name;
            public uint Index;
            public ushort Type;
        }

        private struct ArchiveResource { public uint Position, Size; }
    }
    internal sealed class DialogTable
    {
        private const int EntrySize = 26;
        private static readonly Encoding TextEncoding = new UTF8Encoding(false, true);
        private readonly byte[] data;
        private readonly uint stringCount;
        private readonly uint stringTable;

        readonly DialogTable fallback;
        public DialogTable(string path) : this(ResourceCatalog.ReadFile(path,256*1024*1024)) {}
        public DialogTable(string path,DialogTable original) : this(path) {fallback=original;}
        public DialogTable(byte[] bytes)
        {
            data = bytes;
            if (data.Length < 18 || Encoding.ASCII.GetString(data, 0, 8) != "TLK V1  ")
                throw new InvalidDataException("不支援的 dialog.tlk 格式。");
            stringCount = BitConverter.ToUInt32(data, 10);
            stringTable = BitConverter.ToUInt32(data, 14);
            if (18 + stringCount * (long)EntrySize > stringTable || stringTable > data.Length)
                throw new InvalidDataException("dialog.tlk 的文字索引超出檔案範圍。");
        }

        public string GetText(int strRef)
        {
            string text;
            return TryGetText(strRef, out text) ? text : fallback==null ? "" : fallback.GetText(strRef);
        }

        internal int Count { get { return (int)stringCount; } }
        internal bool ContainsReference(int strRef) { return strRef >= 0 && strRef < stringCount; }

        internal bool TryGetText(int strRef, out string text)
        {
            text = "";
            if (!ContainsReference(strRef))
                return false;
            int entry = 18 + strRef * EntrySize;
            if ((BitConverter.ToUInt16(data, entry) & 1) == 0)
                return false;
            long start = stringTable + (long)BitConverter.ToUInt32(data, entry + 18);
            uint count = BitConverter.ToUInt32(data, entry + 22);
            if (start + count > data.Length)
                return false;
            text = TextEncoding.GetString(data, (int)start, (int)count).TrimEnd('\0');
            return true;
        }
    }

    internal struct SpellEffectInfo
    {
        internal readonly ushort Opcode;
        internal readonly byte Target, Timing;
        internal readonly uint Amount, Mode, Duration;

        internal SpellEffectInfo(byte[] data, int offset)
        {
            Opcode = BitConverter.ToUInt16(data, offset);
            Target = data[offset + 2];
            Timing = data[offset + 0x0c];
            Amount = BitConverter.ToUInt32(data, offset + 4);
            Mode = BitConverter.ToUInt32(data, offset + 8);
            Duration = BitConverter.ToUInt32(data, offset + 0x0e);
        }
    }

    public sealed class SpellInfo
    {
        public readonly string Code, Name, Description, Icon;
        public readonly bool HasDisplayName, HasAbilities;
        public readonly byte Target;
        public readonly int Level, Range;
        internal readonly SpellEffectInfo[] Effects;
        public override string ToString() { return Name+"  ["+Code+"]"; }

        internal SpellInfo(string code, byte[] data, DialogTable dialog)
        {
            if (data.Length<114 || Encoding.ASCII.GetString(data,0,8)!="SPL V1  ") throw new InvalidDataException("不支援的法術格式。");
            Code=code;
            Name=dialog.GetText(BitConverter.ToInt32(data,8)).Trim();
            HasDisplayName=Name.Length!=0;
            if(!HasDisplayName) Name=code;
            Description=dialog.GetText(BitConverter.ToInt32(data,0x50));
            Level=BitConverter.ToInt32(data,0x34);
            int count=BitConverter.ToUInt16(data,0x68);
            HasAbilities=count>0; Icon="";
            long start=BitConverter.ToUInt32(data,0x64);
            if(count>0 && (start<114 || start+count*40L>data.Length)) throw new InvalidDataException("法術能力表超出檔案範圍。");
            var ranges = new List<KeyValuePair<int, int>>();
            int globalCount = BitConverter.ToUInt16(data, 0x70);
            if (globalCount != 0)
                ranges.Add(new KeyValuePair<int, int>(BitConverter.ToUInt16(data, 0x6e), globalCount));
            for(int i=0;i<count;i++)
            {
                int a=(int)start+i*40, features=BitConverter.ToUInt16(data,a+0x1e);
                if(i==0)
                {
                    Target=data[a+0x0c];
                    Range=BitConverter.ToUInt16(data,a+0x0e);
                    Icon=Encoding.ASCII.GetString(data,a+4,8).Split('\0')[0].Trim();
                }
                else if(data[a+0xc]!=Target) Target=Byte.MaxValue;
                if (features != 0)
                    ranges.Add(new KeyValuePair<int, int>(BitConverter.ToUInt16(data, a + 0x20), features));
            }
            long effects = BitConverter.ToUInt32(data, 0x6a);
            int end = ranges.Count == 0 ? 0 : ranges.Max(range => range.Key + range.Value);
            if (end > 0 && (effects < 114 || effects + end * 48L > data.Length))
                throw new InvalidDataException("法術效果表超出檔案範圍。");
            Effects = ranges.SelectMany(range => Enumerable.Range(range.Key, range.Value)).Distinct()
                .Select(index => new SpellEffectInfo(data, (int)(effects + index * 48L))).ToArray();
        }
    }
    public sealed class ItemInfo
    {
        private static readonly string[] Categories =
        {
            "雜物與任務道具", "護符與項鍊", "護甲", "腰帶", "靴子", "箭矢", "護腕與臂甲", "頭部裝備",
            "鑰匙", "藥水", "戒指", "卷軸", "盾牌", "食物", "投石彈", "弓",
            "匕首", "釘頭錘", "投石索", "短劍", "長劍", "戰錘", "晨星", "連枷",
            "飛鏢", "斧頭", "長杖", "弩", "徒手武器", "長矛", "長戟", "弩矢",
            "披風與長袍", "金幣", "寶石", "魔杖", "容器", "書籍", "魔寵", "類別 39",
            "類別 40", "小圓盾", "蠟燭", "類別 43", "棍棒", "特殊容器", "鑰匙", "大型盾牌",
            "類別 48", "中型盾牌", "紙條", "權杖", "類別 52", "小型盾牌", "類別 54", "望遠鏡",
            "瓶子", "巨劍", "袋子", "毛皮", "皮甲", "鑲釘皮甲", "鎖子甲", "條甲",
            "板甲", "全身板甲", "獸皮甲", "長袍", "鱗甲", "混種劍", "圍巾", "口糧",
            "帽子", "手套", "損壞的裝備"
        };
        private readonly byte[] data;

        public string Code { get; private set; }
        public string Name { get; private set; }
        public string Description { get; private set; }
        public string Category { get; private set; }
        public ushort ItemType { get; private set; }
        public int StackLimit { get; private set; }
        public uint Price { get; private set; }
        public uint Weight { get; private set; }
        public uint Flags { get; private set; }
        public uint Enchantment { get; private set; }
        public bool IsLoose { get; private set; }
        public bool HasDisplayName { get; private set; }
        public string Path { get; private set; }
        public int[] Charges { get { return new int[] {Charges1, Charges2, Charges3}; } }
        public override string ToString() { return Name + "  [" + Code + "]"; }
        public ushort Charges1 { get { return Abilities.Count > 0 ? Abilities[0].Charges : (ushort)0; } }
        public ushort Charges2 { get { return Abilities.Count > 1 ? Abilities[1].Charges : (ushort)0; } }
        public ushort Charges3 { get { return Abilities.Count > 2 ? Abilities[2].Charges : (ushort)0; } }
        public ReadOnlyCollection<ItemAbility> Abilities { get; private set; }

        internal static bool IsAmmunitionType(int itemType)
        {
            return itemType==5 || itemType==14 || itemType==31;
        }

        internal bool IsDesignWeapon
        {
            get { return !IsAmmunitionType(ItemType) && Abilities.Any(a=>a.UseLocation==1 &&
                (a.AttackType==1 || a.AttackType==2 || a.AttackType==4)); }
        }

        internal ItemInfo(string resRef, byte[] bytes, string path, bool isLoose, DialogTable dialog, string nameOverride = null)
        {
            const int headerSize = 114;
            if (bytes.Length < headerSize)
                throw new InvalidDataException("物品檔的標頭不完整。");
            string signature = Encoding.ASCII.GetString(bytes, 0, 8);
            if (signature != "ITM V1  ")
                throw new InvalidDataException("加強版物品檔需要 ITM V1 格式。");
            data = bytes;

            Code = resRef;
            Path = path;
            IsLoose = isLoose;
            Name = (nameOverride ?? GetItemText(dialog, 0x0c, 0x08)).Trim();
            HasDisplayName = Name.Length != 0;
            if (!HasDisplayName)
                Name = resRef;
            Description = GetItemText(dialog, 0x54, 0x50);
            Flags = BitConverter.ToUInt32(data, 0x18);
            ItemType = BitConverter.ToUInt16(data, 0x1c);
            Category = ItemTypeName(ItemType);
            Price = BitConverter.ToUInt32(data, 0x34);
            StackLimit = BitConverter.ToUInt16(data, 0x38);
            Weight = BitConverter.ToUInt32(data, 0x4c);
            Enchantment = BitConverter.ToUInt32(data, 0x60);

            uint abilityOffset = BitConverter.ToUInt32(data, 0x64);
            ushort abilityCount = BitConverter.ToUInt16(data, 0x68);
            uint effectsOffset = BitConverter.ToUInt32(data, 0x6a);
            if (abilityCount > 0 && (abilityOffset < headerSize || abilityOffset + abilityCount * 56L > data.Length))
                throw new InvalidDataException("物品的能力表超出檔案範圍。");
            int minEffectsOffset = abilityCount == 0 ? headerSize : (int)abilityOffset + abilityCount * 56;
            ReadEffects(effectsOffset, BitConverter.ToUInt16(data, 0x6e),
                BitConverter.ToUInt16(data, 0x70), minEffectsOffset);
            var abilities = new List<ItemAbility>(abilityCount);
            for (int i = 0; i < abilityCount; i++)
            {
                int offset = (int)abilityOffset + i * 56;
                ReadEffects(effectsOffset, BitConverter.ToUInt16(data, offset + 32),
                    BitConverter.ToUInt16(data, offset + 30), minEffectsOffset);
                abilities.Add(new ItemAbility(data, offset));
            }
            Abilities = abilities.AsReadOnly();
        }

        internal static string ItemTypeName(uint value)
        {
            return value < Categories.Length ? Categories[value] : "類別 " + value.ToString(CultureInfo.InvariantCulture);
        }

        public byte[] CopyData()
        {
            return (byte[])data.Clone();
        }

        private string GetItemText(DialogTable dialog, int identified, int unidentified)
        {
            if (dialog == null) return "";
            string text = dialog.GetText(BitConverter.ToInt32(data, identified));
            return !String.IsNullOrWhiteSpace(text) ? text : dialog.GetText(BitConverter.ToInt32(data, unidentified));
        }

        private void ReadEffects(uint baseOffset, ushort first, ushort count, int minimumOffset)
        {
            if (count > 0 && (baseOffset < minimumOffset || baseOffset + (first + count) * 48L > data.Length))
                throw new InvalidDataException("物品的效果表超出檔案範圍。");
        }
    }

    public sealed class ItemAbility
    {
        public int Offset { get; private set; }
        public byte AttackType { get; private set; }
        public byte UseLocation { get; private set; }
        public byte RequiredLauncher { get; private set; }
        public ushort Range { get; private set; }
        public sbyte Speed { get; private set; }
        public short ToHitBonus { get; private set; }
        public byte DiceSize { get; private set; }
        public byte DiceCount { get; private set; }
        public short DamageBonus { get; private set; }
        public ushort DamageType { get; private set; }
        public ushort Charges { get; private set; }
        public ushort EffectCount { get; private set; }

        internal ItemAbility(byte[] item, int offset)
        {
            Offset = offset;
            AttackType = item[offset];
            UseLocation = item[offset + 2];
            RequiredLauncher = item[offset + 0x10];
            Range = BitConverter.ToUInt16(item, offset + 14);
            Speed = unchecked((sbyte)item[offset + 18]);
            ToHitBonus = BitConverter.ToInt16(item, offset + 20);
            DiceSize = item[offset + 22];
            DiceCount = item[offset + 24];
            DamageBonus = BitConverter.ToInt16(item, offset + 26);
            DamageType = BitConverter.ToUInt16(item, offset + 28);
            EffectCount = BitConverter.ToUInt16(item, offset + 30);
            Charges = BitConverter.ToUInt16(item, offset + 34);
        }
    }
}
