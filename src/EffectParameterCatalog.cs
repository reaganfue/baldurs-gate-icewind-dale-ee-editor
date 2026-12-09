using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ThreeRealms
{
    internal sealed class EffectParameterInfo
    {
        internal readonly string Label, Help;
        internal readonly EffectValueChoice[] Choices;
        internal readonly long Minimum, Maximum;
        internal readonly long? SuggestedValue;
        internal readonly bool IsUnused, DisplayUnsigned, IsStringReference;

        internal EffectParameterInfo(string label, string help, EffectValueChoice[] choices = null,
            long minimum = Int32.MinValue, long maximum = UInt32.MaxValue, long? suggestedValue = null,
            bool isUnused = false, bool displayUnsigned = false, bool isStringReference = false)
        {
            Label = label;
            Help = help;
            Choices = choices ?? new EffectValueChoice[0];
            Minimum = minimum;
            Maximum = maximum;
            SuggestedValue = suggestedValue;
            IsUnused = isUnused;
            DisplayUnsigned = displayUnsigned;
            IsStringReference = isStringReference;
        }
    }

    // BG(2)EE opcode and IDS definitions: https://gibberlings3.github.io/iesdp/opcodes/bgee.htm
    internal static class EffectParameterCatalog
    {
        private static readonly EffectParameterInfo Unused = new EffectParameterInfo("未使用",
            "此效果不讀取這個欄位。既有資料會保留。", isUnused: true);
        private static readonly EffectValueChoice[] Buttons = Names("潛行", "盜賊技能", "法術選擇",
            "快速法術一", "快速法術二", "快速法術三", "驅散不死生物", "交談", "使用物品", "快速物品一",
            "吟遊詩人之歌", "快速物品二", "快速物品三", "天賦能力", "偵測陷阱", "物品欄");
        private static readonly EffectValueChoice[] SpellTypes = Names("法師法術", "牧師法術", "天賦能力", "受死魔法限制的法術");
        private static readonly EffectValueChoice[] SpellMessages = Names("顯示提示", "隱藏提示");
        private static readonly EffectValueChoice[] PoisonModes =
        {
            new EffectValueChoice(0, "每秒 1 點傷害", "強度需要大於 0。"),
            new EffectValueChoice(1, "每秒 1 點傷害（受剩餘生命值限制）", "強度通常使用 1 至 101。"),
            new EffectValueChoice(2, "每秒造成指定傷害"),
            new EffectValueChoice(3, "每隔指定秒數造成 1 點傷害")
        };
        private static readonly EffectValueChoice[] DiseaseModes = PoisonModes.Concat(Names("降低力量", "降低敏捷",
            "降低體質", "降低智力", "降低智慧", "降低魅力", "緩慢", "霉菌之觸（單一）",
            "霉菌之觸（遞減）", "傳染病").Select(choice => new EffectValueChoice(choice.Value + 4, choice.Label))).ToArray();
        private static readonly string[] CreatureTables = { "EA", "GENERAL", "RACE", "CLASS", "SPECIFIC", "GENDER", "ALIGN", "KIT" };
        private static readonly EffectValueChoice[] CreatureSelectors =
        {
            new EffectValueChoice(2, "敵我關係"), new EffectValueChoice(3, "生物分類"),
            new EffectValueChoice(4, "種族"), new EffectValueChoice(5, "職業"),
            new EffectValueChoice(6, "特定分類"), new EffectValueChoice(7, "性別與特殊身分"),
            new EffectValueChoice(8, "善惡與秩序陣營"),
            new EffectValueChoice(9, "職業專精", "部分 EE 版本的專精比對有已知問題。")
        };
        private static readonly EffectValueChoice[] Genders =
        {
            new EffectValueChoice(1, "男性"), new EffectValueChoice(2, "女性"),
            new EffectValueChoice(3, "其他性別"), new EffectValueChoice(4, "無性別"),
            new EffectValueChoice(5, "兼具兩性"), new EffectValueChoice(6, "召喚生物"),
            new EffectValueChoice(7, "幻象"), new EffectValueChoice(9, "召喚惡魔")
        };
        private static readonly EffectValueChoice[] Alignments =
        {
            new EffectValueChoice(0x01, "善良陣營生物"), new EffectValueChoice(0x02, "善惡中立陣營生物"),
            new EffectValueChoice(0x03, "邪惡陣營生物"), new EffectValueChoice(0x10, "守序陣營生物"),
            new EffectValueChoice(0x20, "秩序中立陣營生物"), new EffectValueChoice(0x30, "混亂陣營生物"),
            new EffectValueChoice(0x11, "守序善良生物"), new EffectValueChoice(0x12, "守序中立生物"),
            new EffectValueChoice(0x13, "守序邪惡生物"), new EffectValueChoice(0x21, "中立善良生物"),
            new EffectValueChoice(0x22, "絕對中立生物"), new EffectValueChoice(0x23, "中立邪惡生物"),
            new EffectValueChoice(0x31, "混亂善良生物"), new EffectValueChoice(0x32, "混亂中立生物"),
            new EffectValueChoice(0x33, "混亂邪惡生物")
        };
        private static readonly EffectValueChoice[] AnyCreature = { new EffectValueChoice(0, "所有生物") };
        private static readonly EffectValueChoice[] SpellProtectionMessages =
        {
            new EffectValueChoice(UInt32.MaxValue, "不顯示訊息"),
            new EffectValueChoice(0xF00074, "顯示避開效果"),
            new EffectValueChoice(0xF00080, "顯示免疫效果")
        };
        private static readonly EffectValueChoice[] ResistanceModes = Names("加減原抗性", "設定為指定抗性");
        private static readonly EffectValueChoice[] SavingModes = EffectSemantics.StatModes.Concat(new[]
        {
            new EffectValueChoice(3, "在同批效果擲豁免前加減"),
        }).ToArray();
        private static readonly EffectValueChoice[] TransparencyModes = Names("立即設定透明度", "逐漸顯現", "逐漸淡出");
        private static readonly Dictionary<ushort, string> StatNames = new Dictionary<ushort, string>
        {
            { 21, "知識" }, { 22, "幸運" }, { 33, "死亡豁免" }, { 34, "魔杖豁免" },
            { 35, "石化／變形豁免" }, { 36, "吐息豁免" }, { 37, "法術豁免" },
            { 54, "基礎命中（THAC0）" }, { 59, "無聲移動" }, { 73, "額外傷害" }
        };
        private static readonly Dictionary<ushort, string> ResistanceNames = new Dictionary<ushort, string>
        {
            { 27, "酸蝕抗性" }, { 28, "冰冷抗性" }, { 29, "電擊抗性" }, { 30, "火焰抗性" },
            { 31, "魔法傷害抗性" }, { 84, "魔法火焰抗性" }, { 85, "魔法冰冷抗性" },
            { 86, "揮砍抗性" }, { 87, "鈍擊抗性" }, { 88, "穿刺抗性" }, { 89, "投射抗性" },
            { 166, "法術抗力" }
        };
        private static readonly EffectValueChoice[] CastingModes = Names("一般施法（用指定等級）", "立即施法（用施法者等級）",
            "立即施法（用指定等級）");
        private static readonly EffectValueChoice[] PointCastingModes = CastingModes.Take(2).ToArray();
        private static readonly EffectValueChoice[] MainAndFist =
        {
            new EffectValueChoice(0, "所有近戰攻擊"), new EffectValueChoice(4, "僅徒手攻擊")
        };
        private static readonly EffectValueChoice[] StoneskinDice = Names("固定層數", "固定層數加上骰值");
        private static readonly EffectValueChoice[] AttackAmounts = Enumerable.Range(-10, 21)
            .Select(key => new EffectValueChoice(key, FormatAttacks(key))).OrderBy(choice => Attacks((int)choice.Value)).ToArray();

        private static EffectValueChoice[] Names(params string[] names)
        {
            return names.Select((name, index) => new EffectValueChoice(index, name)).ToArray();
        }

        internal static decimal Attacks(int key)
        {
            int magnitude = Math.Abs(key);
            return (magnitude <= 5 ? magnitude : magnitude - 5.5m) * Math.Sign(key);
        }

        private static string FormatAttacks(int key)
        {
            return Attacks(key).ToString("0.##", CultureInfo.InvariantCulture) + " 次";
        }

        private static bool UsesCreatureTable(ushort opcode)
        {
            return opcode == 100 || opcode == 177 || opcode == 219;
        }

        internal static string CreatureIdsFile(ushort opcode, uint selector)
        {
            return UsesCreatureTable(opcode) && selector >= 2 && selector <= 9 ? CreatureTables[selector - 2] + ".IDS" : null;
        }

        private static EffectValueChoice[] DefaultCreatureValues(uint selector)
        {
            switch (selector)
            {
                case 7: return Genders;
                case 8: return Alignments;
                default: return new EffectValueChoice[0];
            }
        }

        internal static string CreatureLabel(uint selector, uint value)
        {
            var choice = DefaultCreatureValues(selector).FirstOrDefault(item => item.Value == value);
            return choice == null ? null : choice.Label;
        }

        internal static string CreatureLabel(ushort opcode, uint selector, uint value)
        {
            return AllowsAnyCreature(opcode, selector) && value == 0 ? AnyCreature[0].Label : CreatureLabel(selector, value);
        }

        private static bool AllowsAnyCreature(ushort opcode, uint selector)
        {
            return (opcode == 100 || opcode == 177) && selector == 2;
        }

        internal static string ResourceKind(ushort opcode)
        {
            switch (opcode)
            {
                case 111: case 112: case 122: case 123: return "ITM";
                case 146: case 147: case 148: case 171: case 172: case 206: case 207: case 266: return "SPL";
                case 177: case 248: case 249: case 272: case 283: return "EFF";
                case 174: return "WAV";
                default: return null;
            }
        }

        internal static string DescribeStat(ushort opcode, int amount, uint mode)
        {
            string name;
            bool resistance = ResistanceNames.TryGetValue(opcode, out name);
            if (!resistance && !StatNames.TryGetValue(opcode, out name)) return null;
            string value = amount.ToString(CultureInfo.InvariantCulture) + (resistance ? "%" : "");
            if (mode == 0) return name + "：" + (amount > 0 ? "+" : "") + value;
            if (mode == 1) return name + "：設定為 " + value;
            if (mode == 2 && opcode != 166) return name + "：原值的 " + amount.ToString(CultureInfo.InvariantCulture) + "%";
            if (mode == 3 && opcode >= 33 && opcode <= 37)
                return name + "：" + (amount > 0 ? "+" : "") + value + "（擲豁免前）";
            return null;
        }

        internal static EffectParameterInfo Find(string gameId, ushort opcode, int parameter, uint parameter2,
            IEnumerable<EffectValueChoice> creatureValues = null)
        {
            if (parameter == 3)
            {
                if (opcode == 145)
                    return new EffectParameterInfo("施法限制提示", "施法受限時是否顯示訊息。", SpellMessages);
                if (opcode == 25 || opcode == 78 || opcode == 218)
                    return new EffectParameterInfo("自訂肖像圖示", "可選擇自訂圖示。0 使用此效果預設的圖示行為。",
                        new[] { new EffectValueChoice(0, "使用效果預設") }.Concat(
                            EffectOpcodeCatalog.PortraitIcons(gameId).Where(icon => icon.Value != 0)).ToArray());
                return null;
            }

            if (parameter != 1 && parameter != 2) return null;

            if (UsesCreatureTable(opcode))
            {
                if (parameter == 2)
                    return new EffectParameterInfo("生物比對方式", opcode == 219
                        ? "對符合條件的生物，防禦等級與豁免各獲得固定 2 點加值。" : "先選比對方式，再選擇對應的對象。",
                        CreatureSelectors, suggestedValue: opcode == 219 ? 8 : opcode == 100 ? 7 : 2);
                var choices = (creatureValues ?? Enumerable.Empty<EffectValueChoice>()).ToArray();
                if (choices.Length == 0) choices = DefaultCreatureValues(parameter2);
                if (AllowsAnyCreature(opcode, parameter2))
                    choices = AnyCreature.Concat(choices.Where(choice => choice.Value != 0)).ToArray();
                var suggested = choices.FirstOrDefault(choice => (opcode == 219 && parameter2 == 8 && choice.Value == 3) ||
                    (opcode == 100 && parameter2 == 7 && choice.Value == 9))
                    ?? choices.FirstOrDefault();
                return new EffectParameterInfo("對象", "選擇指定分類中的對象。可輸入遊戲模組使用的原始分類代碼。",
                    choices, minimum: 0, displayUnsigned: true, suggestedValue: suggested == null ? (long?)null : suggested.Value);
            }

            string stat;
            bool resistance = ResistanceNames.TryGetValue(opcode, out stat);
            if (resistance || StatNames.TryGetValue(opcode, out stat))
            {
                if (parameter == 1)
                {
                    string unit = resistance || parameter2 == 2 ? "（%）" : "";
                    string help = parameter2 == 2 ? "輸入相對原值的比例。100% 代表維持原值。"
                        : resistance ? "加減模式使用百分點，設定模式使用指定百分比。"
                        : "依所選方式填入調整點數或指定的屬性值。";
                    return new EffectParameterInfo(stat + unit, help,
                        suggestedValue: parameter2 == 2 ? 100 : resistance ? 10 : 1);
                }
                if (opcode >= 33 && opcode <= 37)
                    return new EffectParameterInfo("豁免調整方式", opcode == 33
                        ? "使用擲豁免前的模式時，部分 EE 版本會暫時套用成魔杖豁免。"
                        : "可選在同批效果擲豁免之前套用加減值。", SavingModes);
                return new EffectParameterInfo("調整方式", "選擇加減原值、直接設定，或以原值的比例計算。",
                    opcode == 166 ? ResistanceModes : EffectSemantics.StatModes);
            }

            switch (opcode)
            {
                case 0:
                    if (parameter != 1 || (parameter2 != 0 && parameter2 != 1 && parameter2 != 2 &&
                        parameter2 != 4 && parameter2 != 8 && parameter2 != 16)) return null;
                    return parameter2 == 16
                        ? new EffectParameterInfo("基礎防禦等級", "防禦等級越低越好。原本的防禦等級已達此水準時，維持原值。",
                            minimum: -20, maximum: 20, suggestedValue: 8)
                        : new EffectParameterInfo("防禦加值", "正值提高防禦，負值降低防禦。", minimum: -20, maximum: 20, suggestedValue: 1);
                case 1:
                    if (parameter != 1) return null;
                    return parameter2 == 2
                        ? new EffectParameterInfo("攻擊次數比例（%）", "依目前次數的內部編碼計算百分比。", suggestedValue: 100)
                        : new EffectParameterInfo("每回合攻擊次數", "選擇實際次數，可用半次為單位。", AttackAmounts,
                            minimum: -10, maximum: 10, suggestedValue: 1);
                case 25: case 78:
                    if (parameter == 2)
                        return new EffectParameterInfo(opcode == 25 ? "毒素作用方式" : "疾病類型", opcode == 25
                            ? "選擇物品支援的毒傷算法。需要額外欄位的毒素模式應使用外部效果檔。"
                            : "選擇疾病的傷害、屬性減益或其他症狀。", opcode == 25 ? PoisonModes : DiseaseModes);
                    if (parameter2 == 3)
                        return new EffectParameterInfo("傷害間隔（秒）", "每隔指定秒數造成 1 點傷害。", minimum: 1, suggestedValue: 1);
                    if (parameter2 == 2)
                        return new EffectParameterInfo("每秒毒傷", "指定每秒扣除的生命值。", minimum: 1, suggestedValue: 1);
                    if (opcode == 78 && parameter2 >= 4 && parameter2 <= 9)
                        return new EffectParameterInfo("屬性降低值", "填正數降低屬性，填負數提高屬性。", suggestedValue: 1);
                    return new EffectParameterInfo("作用強度", "此數值依所選作用方式解讀。每秒 1 點的模式需要大於 0。",
                        minimum: parameter2 <= 1 ? 1 : Int32.MinValue, suggestedValue: 1);
                case 66:
                    if (parameter == 2)
                        return new EffectParameterInfo("外觀變化", "設定固定透明度，或逐漸顯現／淡出。", TransparencyModes);
                    return new EffectParameterInfo(parameter2 == 0 ? "外觀透明度" : "每刻度變化量",
                        "透明度從 0（完全可見）到 255（完全透明）。", minimum: 0, maximum: 255,
                        suggestedValue: parameter2 == 0 ? 75 : 1);
                case 101:
                case 142: case 169: case 240:
                    return parameter == 1 ? Unused : null;
                case 130:
                    return parameter == 1
                        ? new EffectParameterInfo("命中與傷害加值", "填 1 代表命中與武器傷害各 +1。士氣固定 +5。",
                            suggestedValue: 1)
                        : Unused;
                case 139: case 267:
                    return parameter == 2 ? Unused : new EffectParameterInfo("遊戲文字", opcode == 267
                        ? "阻止顯示同一則遊戲文字。適用於效果觸發的提示訊息。" : "從遊戲文字表選擇要顯示的訊息。",
                        minimum: 0, displayUnsigned: true, isStringReference: true);
                case 144: case 279:
                    return parameter == 1 ? Unused : new EffectParameterInfo("功能按鈕",
                        "指定要停用或恢復的功能按鈕。可用同一配對代碼啟用指定的停用效果。", Buttons);
                case 145:
                    return parameter == 1 ? Unused : new EffectParameterInfo("停用的法術類別",
                        "選擇要限制的法術或天賦類別。", SpellTypes);
                case 146: case 148:
                    if (parameter == 2)
                        return new EffectParameterInfo("施法方式", "選擇施法時機與使用的施法等級。",
                            opcode == 146 ? CastingModes : PointCastingModes);
                    if (parameter2 == 1) return Unused;
                    return new EffectParameterInfo("施法等級", "0 代表使用施法者本身的等級。", minimum: 0);
                case 112: case 123: case 147: case 171: case 172: case 174: case 207: case 249: case 266:
                    if (opcode == 112 && parameter == 1)
                        return new EffectParameterInfo("移除物品音效", "選擇移除物品後播放的音效。", new[]
                        {
                            new EffectValueChoice(0, "預設驅散音效"), new EffectValueChoice(1, "開門音效"),
                            new EffectValueChoice(3, "靜音")
                        });
                    return Unused;
                case 111: case 122:
                    return parameter == 2 ? Unused : new EffectParameterInfo("建立數量／使用次數",
                        "依引用的物品類型，指定堆疊數量或主要使用次數。", minimum: 0, suggestedValue: 1);
                case 173:
                    return parameter == 2 ? Unused : new EffectParameterInfo("毒素抗性（%）",
                        "EE 2.5 起，此值加到原抗性。EE 2.3 及更早版本會直接設定抗性。", suggestedValue: 10);
                case 206:
                    return parameter == 2 ? Unused : new EffectParameterInfo("免疫提示", "選擇攔截法術時顯示的引擎提示。",
                        SpellProtectionMessages, suggestedValue: UInt32.MaxValue, displayUnsigned: true);
                case 218:
                    return parameter == 1 ? new EffectParameterInfo("石膚層數", "每層可抵擋一次實體攻擊。", minimum: 0, suggestedValue: 1)
                        : new EffectParameterInfo("層數算法", "可使用固定層數，或再擲骰增加層數。", StoneskinDice);
                case 248:
                    return parameter == 1 ? Unused : new EffectParameterInfo("觸發的近戰攻擊", "選擇所有近戰攻擊或僅限徒手。", MainAndFist);
                default:
                    return null;
            }
        }
    }
}
