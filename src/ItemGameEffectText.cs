using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ThreeRealms
{
    // Wording for an in-game item description. EffectSemantics also serves the editor.
    internal static class ItemGameEffectText
    {
        private static readonly Dictionary<int, string> Afflictions = new Dictionary<int, string>
        {
            { 3, "狂暴" }, { 5, "魅惑" }, { 13, "即死" }, { 20, "隱形" }, { 24, "恐懼" },
            { 25, "中毒" }, { 38, "沉默" }, { 39, "睡眠" }, { 40, "緩慢" }, { 45, "暈眩" },
            { 55, "即死" }, { 69, "防止偵測" }, { 74, "失明" }, { 76, "心智衰弱" }, { 78, "疾病" },
            { 80, "耳聾" }, { 109, "麻痺" }, { 128, "混亂" }, { 134, "石化" },
            { 157, "蛛網束縛" }, { 175, "束縛" }, { 185, "束縛" }, { 210, "暈眩" },
            { 211, "禁錮" }, { 213, "迷宮術" }, { 216, "等級吸取" }, { 217, "昏迷" },
            { 238, "解離" }, { 241, "支配" }, { 247, "狂暴" }, { 248, "近戰打擊附效" },
            { 249, "遠程打擊附效" }, { 272, "週期性傷害" }
        };

        private static readonly string[] WeaponTypes =
        {
            null, "魔法武器", "非魔法武器", "銀製武器", "非銀製武器", "非銀製的普通武器",
            "雙手武器", "單手武器", "詛咒武器", "未受詛咒的武器", "寒鐵武器", "非寒鐵武器"
        };

        private static readonly string[] Schools =
        {
            "無學派", "防護系", "咒法系", "預言系", "附魔系", "幻術系", "塑能系", "死靈系", "變化系",
            "通才", "狂野魔法"
        };

        private static readonly string[] DiseaseStats = { "力量", "敏捷", "體質", "智力", "智慧", "魅力" };

        internal static bool IsVisible(byte[] effect)
        {
            switch (ItemBytes.U16(effect, 0))
            {
                // Cosmetic, sound, and message records do not describe the item's mechanical effect.
                case 7: case 8: case 9: case 41: case 50: case 51: case 52: case 61: case 66:
                case 138: case 139: case 140: case 141: case 142: case 154: case 155: case 156: case 158:
                case 169: case 170: case 174: case 215: case 240: case 267: case 287: case 291: case 296:
                    return false;
                case 309:
                    return !String.Equals(EffectSemantics.Resource(effect), "BDBOOT05", StringComparison.OrdinalIgnoreCase);
                default: return true;
            }
        }

        internal static string Describe(byte[] effect, ResourceCatalog catalog, string gameId)
        {
            ushort opcode = (ushort)ItemBytes.U16(effect, 0);
            int amount = BitConverter.ToInt32(effect, 4);
            uint mode = ItemBytes.U32(effect, 8);
            uint special = ItemBytes.U32(effect, 0x2c);
            string resource = EffectSemantics.Resource(effect);

            switch (opcode)
            {
                case 12: return DescribeDamage(effect, amount, mode) ?? "造成特殊傷害";
                case 14: return "解凍並復活";
                case 17: return DescribeHealth(effect, amount, mode);
                case 18:
                    uint adjustment = mode == 6 ? 0 : mode % 3;
                    if (mode > 6) return "調整最大生命值";
                    string healthStat = mode <= 2 && (special & 1) == 0 ? "生命值上限與目前值" : "最大生命值";
                    return ModifiedStat(healthStat, amount, adjustment) + (mode == 6 ? "（不疊加）" : "");
                case 20:
                    if (mode == 1) return "強化隱形";
                    return mode == 2 ? "弱效隱形" : "隱形";
                case 21: return ModifiedStat("學識", amount, mode);
                case 22: return ModifiedStat("幸運", amount, mode);
                case 133: return "幸運：" + Signed(amount) + "（不疊加）";
                case 23: return ModifiedStat("士氣", amount, mode);
                case 25: return DescribePoison(amount, mode);
                case 39: return mode == 1 ? "使目標昏迷" : "使目標入睡";
                case 54: return ModifiedStat("零級命中值", amount, mode);
                case 58: return "驅散魔法";
                case 65: return "使身形模糊";
                case 69: return "防止遭法術偵測";
                case 73: return ModifiedStat("傷害", amount, mode);
                case 78: return DescribeDisease(amount, mode);
                case 83: case 197:
                    if (opcode == 197 && mode == 0) return "反射沒有投射物的效果（包括近戰）";
                    string projectile = ChoiceTitle(gameId, catalog, opcode, 2, mode, special, mode);
                    return (opcode == 83 ? "免疫" : "反射") + (projectile == null ? "指定投射物" :
                        projectile.EndsWith("投射物", StringComparison.Ordinal) ? projectile : projectile + "投射物");
                case 98: return DescribeRegeneration(amount, mode);
                case 101: case 198:
                    return (opcode == 101 ? "免疫" : "反射") + ProtectedEffect(gameId, mode);
                case 102: case 199:
                    string action = opcode == 102 ? "免疫" : "反射";
                    return amount >= 1 && amount <= 9 ? action + amount + " 級法術的效果" : action + "特定威力的效果";
                case 111: case 122: case 143: case 255:
                    return NamedAction("創造", Reference(gameId, catalog, "ITM", resource),
                        opcode == 111 ? "一把魔法武器" : "物品");
                case 112: case 123:
                    return NamedAction("移除", Reference(gameId, catalog, "ITM", resource), "指定物品");
                case 120:
                    if (mode == 0 && amount > 0) return "免疫附魔 " + Signed(amount) + " 以下的武器";
                    return mode < WeaponTypes.Length && WeaponTypes[mode] != null
                        ? "免疫" + WeaponTypes[mode] : "免疫指定類別武器";
                case 126: case 176:
                    if (mode == 2 || mode == 5)
                        return "移動速度：原速的 " + Number(amount) + "%（" + (mode == 2 ? "不疊加" : "可疊加") + "）";
                    break;
                case 144: case 145: case 279: return ActionRestriction(gameId, opcode, mode);
                case 146: case 148:
                    return NamedAction("施放", SpellTitle(catalog, resource), "特定法術");
                case 147:
                    return NamedAction("嘗試學會", SpellTitle(catalog, resource), "指定法術");
                case 171:
                    return NamedAction("獲得", SpellTitle(catalog, resource), "指定能力");
                case 172: return NamedAction("失去", SpellTitle(catalog, resource), "指定法術");
                case 153: return "庇護";
                case 175: case 185:
                    return "束縛" + EffectCreaturePresentation.WeaponTarget(catalog, effect);
                case 177: case 283:
                    return "對" + EffectCreaturePresentation.WeaponTarget(catalog, effect) + "附帶特殊效果" +
                        (opcode == 283 ? "（詛咒）" : "");
                case 178: case 179: case 344:
                    string stat = opcode == 178 ? "命中" : opcode == 179 ? "傷害" : "附魔";
                    return "對" + EffectCreaturePresentation.WeaponTarget(catalog, effect) + stat + " " +
                        Signed(unchecked((int)special));
                case 180: return NamedAction("無法使用", Reference(gameId, catalog, "ITM", resource), "指定物品");
                case 181:
                    string category = ChoiceTitle(gameId, catalog, opcode, 1, mode, special, unchecked((uint)amount));
                    return (mode == 0 ? "無法裝備" : "無法使用") + (category ?? "指定類別的物品");
                case 189:
                    if (mode == 1) return "施法時間設為 " + Number(amount);
                    return mode == 2 ? "施法時間不超過 " + Number(amount) : "施法速度：" + Signed(amount);
                case 190: return "武器出手速度：" + Signed(amount);
                case 193: return mode == 0 ? "失去識破隱形的能力" : "識破隱形";
                case 202: case 204:
                    string school = ChoiceTitle(gameId, catalog, opcode, 2, mode, special, mode);
                    school = String.IsNullOrEmpty(school) || school == "無" ?
                        (mode < Schools.Length ? Schools[mode] : "指定學派") :
                        (school.EndsWith("系", StringComparison.Ordinal) ? school : school + "系");
                    return (opcode == 202 ? "反射" : "免疫") + school + "法術";
                case 203: case 205:
                    string spellType = ChoiceTitle(gameId, catalog, opcode, 2, mode, special, mode);
                    return (opcode == 203 ? "反射" : "免疫") +
                        (spellType == null ? "指定類型的法術效果" : "「" + spellType + "」類型的法術效果");
                case 207:
                    return NamedAction("反射", SpellTitle(catalog, resource), "特定法術");
                case 208: return amount > 0 ? "生命值至少維持 " + Number(amount) + " 點" : "解除最低生命值限制";
                case 209: return "使生命值不足 60 的目標立即死亡";
                case 210: return "使生命值不足 90 的目標暈眩";
                case 218: return mode == 0 && amount > 0 ? "石膚防護：" + Number(amount) + " 層" : "石膚防護";
                case 232: return NamedAction("符合條件時施放", SpellTitle(catalog, resource), "特殊法術");
                case 233:
                    uint proficiency = mode & 0xffff;
                    uint calculation = mode >> 16;
                    string weapon = ChoiceTitle(gameId, catalog, opcode, 2, mode, special, proficiency);
                    if (weapon == null || calculation > 1) return "調整武器專擅";
                    if (calculation == 0) return weapon + "專擅設為 " + Number(amount) + " 點";
                    if (proficiency == 90 && special != 0)
                        return weapon + "專擅調整（基準 " + Number(amount) + " 點）";
                    return weapon + "專擅：" + Signed(amount);
                case 284: return ModifiedStat("近戰命中", amount, mode);
                case 285: return ModifiedStat("近戰傷害", amount, mode);
                case 286: return ModifiedStat("遠程傷害", amount, mode);
                case 292: return mode == 0 ? "解除背刺防護" : "免疫背刺";
                case 297: return mode == 0 ? "解除驅散不死生物防護" : "免疫驅散不死生物";
                case 318: case 324: case 326: return ConditionalEffect(effect, catalog, gameId, opcode, mode, resource);
                case 309: return "附帶特殊效果";
                case 319: return Usability(effect, catalog, mode, resource);
                case 321:
                    return NamedAction("解除", Reference(gameId, catalog, "SOURCE", resource), "指定來源") + "的效果";
                case 325: return ModifiedStat("所有豁免", amount, mode == 3 ? 0u : mode);
                case 328: return "賦予特殊狀態";
                case 327: return "產生法術特效";
                case 331: return "召喚怪物";
                case 335:
                    string ability = SpellTitle(catalog, resource);
                    return ability == null ? "獲得一層七眼防護" : "獲得七眼防護與「" + ability + "」";
                case 340: return NamedAction("背刺時施放", SpellTitle(catalog, resource), "特殊法術");
                case 341: return NamedAction("重擊時施放", SpellTitle(catalog, resource), "特殊法術");
                case 361: return NamedAction("受攻擊時若對方嚴重失手，施放", SpellTitle(catalog, resource), "特殊法術");
                case 366: return NamedAction("移動時施放", SpellTitle(catalog, resource), "特殊法術");
            }

            string fallback = EffectSemantics.Describe(gameId, effect, includeRaw: false, resources: catalog);
            if (fallback.StartsWith("每回合攻擊次數：編碼縮放", StringComparison.Ordinal))
                return "調整每回合攻擊次數";
            return fallback;
        }

        private static string DescribeDamage(byte[] effect, int amount, uint mode)
        {
            uint operation = mode & 0xffffu;
            if (operation == 1) return "目前生命值設為 " + Number(amount) + " 點";
            if (operation == 2) return "按 " + Number(amount) + "% 調整目前生命值";
            if (operation == 3) return "扣除 " + Number(amount) + "% 生命值";
            if (operation != 0) return null;

            var choice = EffectSemantics.ParameterChoices(null, 12, 2).FirstOrDefault(entry => entry.Value == mode);
            if (choice == null) return null;
            string name = choice.Label.Split('／')[0];
            uint dice = ItemBytes.U32(effect, 0x1c), sides = ItemBytes.U32(effect, 0x20);
            string value = dice == 0 || sides == 0 ? Number(amount) :
                Number(dice) + "D" + Number(sides) + (amount == 0 ? "" : Signed(amount));
            return name + "傷害：" + value;
        }

        private static string DescribeHealth(byte[] effect, int amount, uint mode)
        {
            uint operation = mode & 0xffffu;
            var details = new List<string>();
            if ((mode & 0x10000u) != 0) details.Add("復活");
            if ((mode & 0x20000u) != 0) details.Add("清除多數限時效果及暫時建立的魔法武器");
            switch (operation)
            {
                case 0:
                    uint dice = ItemBytes.U32(effect, 0x1c), sides = ItemBytes.U32(effect, 0x20);
                    if (dice != 0 && sides != 0)
                        details.Add((amount < 0 ? "調整生命值：" : "恢復 ") + Number(dice) + "D" +
                            Number(sides) + (amount == 0 ? "" : Signed(amount)) + " 點");
                    else if (amount > 0)
                        details.Add("恢復 " + Number(amount) + " 點生命值");
                    else if (amount < 0)
                        details.Add("失去 " + Number(-(long)amount) + " 點生命值");
                    break;
                case 1: details.Add("目前生命值設為 " + Number(amount) + " 點"); break;
                case 2: details.Add(ModifiedStat("目前生命值", amount, operation)); break;
            }
            return details.Count == 0 ? "調整目前生命值" : String.Join("，", details);
        }

        private static string DescribePoison(int amount, uint mode)
        {
            if ((mode == 0 || mode == 1) && amount > 0) return "中毒（每秒 1 點傷害）";
            if (mode == 2 && amount > 0) return "中毒（每秒 " + Number(amount) + " 點傷害）";
            if (mode == 3 && amount > 0) return "中毒（每 " + Number(amount) + " 秒 1 點傷害）";
            return "中毒";
        }

        private static string DescribeDisease(int amount, uint mode)
        {
            if (mode >= 4 && mode <= 9 && amount > 0)
                return "疾病（" + DiseaseStats[mode - 4] + " -" + Number(amount) + "）";
            return "疾病";
        }

        private static string DescribeRegeneration(int amount, uint mode)
        {
            if ((mode == 0 || mode == 1) && amount > 0) return "每秒恢復 1 點生命值";
            if (mode == 2 && amount > 0) return "每秒恢復 " + Number(amount) + " 點生命值";
            if (mode == 3 && amount > 0) return "每 " + Number(amount) + " 秒恢復 1 點生命值";
            return "生命再生";
        }

        private static string ProtectedEffect(string gameId, uint opcode)
        {
            string name;
            if (opcode <= Int32.MaxValue && Afflictions.TryGetValue((int)opcode, out name)) return name;
            var entry = opcode <= UInt16.MaxValue ? EffectOpcodeCatalog.Find(gameId, (int)opcode) : null;
            return entry != null && entry.IsSelectable ? entry.Name : "特定效果";
        }

        private static string ActionRestriction(string gameId, ushort opcode, uint mode)
        {
            var options = EffectParameterCatalog.Find(gameId, opcode, 2, mode);
            var choice = options == null ? null : options.Choices.FirstOrDefault(entry => entry.Value == mode);
            if (choice == null) return opcode == 279 ? "恢復特定行動" : "限制特定行動";
            if (opcode == 144) return "無法使用「" + choice.Label + "」指令";
            if (opcode == 279) return "恢復「" + choice.Label + "」指令";
            return (mode == 2 ? "無法使用" : "無法施放") + choice.Label;
        }

        private static string ChoiceTitle(string gameId, ResourceCatalog catalog, ushort opcode, int parameter,
            uint mode, uint special, uint value)
        {
            var field = EffectEditorFields.Find(gameId, catalog, opcode, parameter, mode, special);
            var choice = field == null ? null : field.Choices.FirstOrDefault(entry => unchecked((uint)entry.Value) == value);
            return choice != null && choice.Label.Any(ch => ch >= '\u3400' && ch <= '\u9fff') ? choice.Label : null;
        }

        private static string ConditionalEffect(byte[] effect, ResourceCatalog catalog, string gameId, ushort opcode, uint mode, string resource)
        {
            string condition = EffectCreatureConditions.DescribeForGame(catalog, opcode, ItemBytes.U32(effect, 4), mode);
            string prefix = condition == null ? "符合特定條件時" : condition.Length == 0 ? "" : condition + "時";
            if (opcode == 326)
                return prefix + NamedAction("施放", SpellTitle(catalog, resource), "特殊法術");
            return prefix + NamedAction("免疫", Reference(gameId, catalog, "SOURCE", resource), "指定來源的效果");
        }

        private static string Usability(byte[] effect, ResourceCatalog catalog, uint mode, string resource)
        {
            string target;
            if (mode == 10)
            {
                uint value = ItemBytes.U32(effect, 4);
                target = value == UInt32.MaxValue ? "玩家自創角色" :
                    catalog != null && value <= Int32.MaxValue ? catalog.GetSearchableText((int)value) : null;
            }
            else if (mode == 11)
                target = resource.Length == 0 ? "玩家自創角色" : null;
            else
                target = EffectCreaturePresentation.WeaponTarget(catalog, effect);

            if (!SpellPicker.HasText(target) || target == "指定生物") target = "指定角色";
            if (effect[3] == 1) return "限" + target + "使用";
            return effect[3] == 0 ? target + "無法使用" : "僅限符合條件的角色使用";
        }

        internal static string SpellTitle(ResourceCatalog catalog, string resource)
        {
            var spell = catalog == null ? null : catalog.FindSpell(resource);
            return SpellPicker.HasTitle(spell) ? SingleLine(spell.Name) : null;
        }

        private static string Reference(string gameId, ResourceCatalog catalog, string kind, string resource)
        {
            if (kind == "SOURCE")
            {
                string spell = SpellTitle(catalog, resource);
                if (spell != null) return spell;
                return Reference(gameId, catalog, "ITM", resource);
            }
            string title = EffectEditorReferences.ResolvedTitle(gameId, catalog, kind, resource);
            return SpellPicker.HasText(title) && !title.StartsWith("未命名", StringComparison.Ordinal) ? title : null;
        }

        private static string NamedAction(string action, string name, string fallback)
        {
            return name == null ? action + fallback : action + "「" + name + "」";
        }

        private static string ModifiedStat(string name, int amount, uint mode)
        {
            switch (mode)
            {
                case 0: return name + "：" + Signed(amount);
                case 1: return name + "設為 " + Number(amount);
                case 2: return name + "：原值的 " + Number(amount) + "%";
                default: return "調整" + name;
            }
        }

        private static string SingleLine(string value)
        {
            return String.Join(" ", value.Split(new[] { '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries)).Trim();
        }

        private static string Signed(int value) { return value.ToString("+0;-0;0", CultureInfo.InvariantCulture); }
        private static string Number(long value) { return value.ToString(CultureInfo.InvariantCulture); }
    }
}
