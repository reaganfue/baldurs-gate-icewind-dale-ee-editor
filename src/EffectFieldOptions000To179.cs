using System;
using System.Collections.Generic;
using System.Linq;

namespace ThreeRealms
{
    internal static partial class EffectFieldOptions
    {
        private static readonly EffectParameterInfo FirstHalfUnused = new EffectParameterInfo("未使用",
            "此效果不讀取這個欄位。既有資料會保留。", isUnused: true);

        private static readonly IReadOnlyDictionary<ushort, string> FirstHalfStats = new Dictionary<ushort, string>
        {
            { 90, "開鎖" }, { 91, "尋找陷阱" }, { 92, "扒竊" }, { 93, "疲勞" }, { 94, "醉酒" },
            { 95, "追蹤" }, { 96, "第一職業等級" }, { 97, "卓越力量" }, { 104, "經驗值" },
            { 105, "金幣" }, { 106, "士氣崩潰門檻" }, { 167, "遠程命中" }
        };

        private static readonly EffectValueChoice[] FirstHalfColorLocations = FirstHalfBuildColorLocations();
        private static readonly EffectValueChoice[] FirstHalfHpModes = FirstHalfBuildHpModes();
        private static readonly EffectValueChoice[] FirstHalfDispelModes = FirstHalfBuildDispelModes();
        private static readonly EffectValueChoice[] FirstHalfLightEffects = FirstHalfBuildLightEffects();
        private static readonly EffectValueChoice[] FirstHalfSummonTables = FirstHalfBuildSummonTables();
        private static readonly EffectValueChoice[] FirstHalfSlots = FirstHalfBuildInventorySlots();

        internal static EffectParameterInfo Find000To179(string gameId, ushort opcode, int parameter, uint mode)
        {
            if (parameter == 3) return FirstHalfSpecial(gameId, opcode);
            if (parameter < 1 || parameter > 2) return null;
            string stat;
            if (FirstHalfStats.TryGetValue(opcode, out stat))
            {
                string help = opcode == 105 && mode == 0 ? "用於隊伍成員時，以此數值扣除隊伍的金幣。" :
                    mode == 2 ? "填原值的百分比，100% 代表維持原值。" :
                    "依所選方式填入加減值或指定值。";
                return parameter == 1 ? FirstHalfNumber(stat + (mode == 2 ? "比例（%）" : "數值"), help) :
                    FirstHalfOptions("調整方式", "選擇加減原值、設定為指定值，或按原值的百分比計算。", EffectSemantics.StatModes);
            }

            switch (opcode)
            {
                case 2: case 4: case 11: case 14: case 26: case 38: case 40: case 43: case 45: case 46:
                case 47: case 48: case 56: case 63: case 64: case 65: case 69: case 70: case 75: case 76:
                case 77: case 79: case 80: case 81: case 110: case 113: case 116: case 117: case 118:
                case 119: case 121: case 125: case 128: case 134: case 150: case 152: case 160:
                case 161: case 162: case 163: case 165: case 168:
                    return FirstHalfUnused;
                case 3:
                    return parameter == 1 ? FirstHalfUnused : FirstHalfModes("狂暴時機", "選擇只在戰鬥中狂暴，或持續狂暴。",
                        "只在戰鬥中", "持續狂暴");
                case 6: case 10: case 15: case 19: case 44: case 49:
                    if (parameter == 2) return null;
                    if (mode == 3 && (opcode == 15 || opcode == 44)) return FirstHalfUnused;
                    return FirstHalfNumber(EffectSemantics.ParameterLabel(opcode, 1) + (mode == 2 ? "（%）" : ""),
                        "依調整方式填入點數或百分比。");
                case 7: case 8: case 51: case 52:
                    if (parameter == 2)
                        return FirstHalfOptions("調色部位", "僅選目標動畫支援的調色區。", FirstHalfColorLocations);
                    return opcode == 7 ? FirstHalfNumber("色盤漸層", "填遊戲色盤的漸層編號。", unsigned: true) :
                        FirstHalfRgb();
                case 9: case 50: case 61:
                    return parameter == 1 ? FirstHalfRgb() : FirstHalfNumber(
                        opcode == 61 ? "褪色速度編碼" : "光效部位與速度",
                        opcode == 61 ? "填速度 × 65,536。速度 0 不脈動，1 最快，255 最慢。" :
                        "填部位代碼加上速度 × 65,536。速度 0 不脈動，1 最快，255 最慢。", unsigned: true);
                case 12:
                    if (parameter == 2) return null;
                    switch (mode & 0xffff)
                    {
                        case 1: return FirstHalfNumber("設定生命值", "將目前生命值設為輸入值。");
                        case 2: return FirstHalfNumber("生命值百分比", "按指定百分比設定生命值。");
                        case 3: return FirstHalfNumber("扣除生命值（%）", "按指定百分比扣除生命值。");
                        default: return FirstHalfNumber("固定傷害", "傷害可加上進階欄位的傷害骰。");
                    }
                case 13:
                    return parameter == 1 ? FirstHalfModes("死亡訊息", "選擇是否顯示死亡訊息。", "顯示", "隱藏") :
                        FirstHalfOptions("死亡方式", "部分死亡方式會讓隊員離隊或掉落裝備。", new[]
                        {
                            FirstHalfChoice(0, "酸蝕"), FirstHalfChoice(1, "燃燒"), FirstHalfChoice(2, "壓碎"), FirstHalfChoice(4, "一般死亡"),
                            FirstHalfChoice(8, "碎裂"), FirstHalfChoice(16, "石化"), FirstHalfChoice(32, "凍結"), FirstHalfChoice(64, "石化碎裂／能量吸取"),
                            FirstHalfChoice(128, "凍結碎裂"), FirstHalfChoice(256, "電擊"), FirstHalfChoice(512, "解離")
                        });
                case 16:
                    return parameter == 1 ? FirstHalfUnused : null;
                case 17:
                    return parameter == 2 ? FirstHalfOptions("生命值調整方式", "可指定是否復活和清除限時效果。", FirstHalfHpModes) :
                        FirstHalfNumber((mode & 0xffff) == 2 ? "生命值比例（%）" : "目前生命值",
                            "依調整方式填入加減值、設定值或百分比。");
                case 18:
                    return parameter == 2 ? null : FirstHalfNumber(mode == 2 || mode == 5 ?
                        "生命值上限比例（%）" : "生命值上限數值", "依調整方式填入加減值、設定值或百分比。");
                case 20:
                    return parameter == 1 ? FirstHalfUnused : FirstHalfOptions("隱形類型", "選擇出手後仍保留哪些防護。", new[]
                    {
                        FirstHalfChoice(0, "普通隱形", "攻擊等敵對行動會使角色現形。"),
                        FirstHalfChoice(1, "強化隱形", "敵對行動會使角色現形，但仍保留部分防護。"),
                        FirstHalfChoice(2, "弱效隱形", "直接套用強化隱形現形後的防護。")
                    });
                case 23:
                    return parameter == 1 ? FirstHalfNumber(mode == 2 ? "士氣比例（%）" : "士氣數值",
                        "要自訂士氣數值，需選擇進階的「依設定調整士氣」。") :
                        FirstHalfOptions("士氣調整方式", "僅在進階欄位選擇依設定調整時使用。", EffectSemantics.StatModes);
                case 24:
                    return parameter == 1 ? FirstHalfUnused : FirstHalfModes("恐懼免疫判定",
                        "原有效果的非零值均代表略過效果免疫。", "遵守效果免疫", "略過效果免疫");
                case 32:
                    return parameter == 1 ? FirstHalfUnused : FirstHalfModes("復活時的外觀",
                        "重建原有外觀時會讀取角色的種族、職業與性別。", "保留目前外觀", "重建基本外觀");
                case 39:
                    return parameter == 1 ? FirstHalfUnused : FirstHalfModes("受傷後的狀態",
                        "選擇傷害是否會喚醒角色。", "受傷會醒來", "受傷仍維持昏迷");
                case 41:
                    return parameter == 1 ? FirstHalfOptions("粒子顏色", "僅選擇已確認的顏色。", FirstHalfSequence(1,
                        "黑色", "藍色", "多色", "金色", "綠色", "紫色", "紅色", "白色", "冰色", "石色", "桃紅色", "橙色")) :
                        FirstHalfOptions("粒子樣式", "依所選樣式立即爆開或按時效顯示。", new[]
                        { FirstHalfChoice(1, "立即爆開"), FirstHalfChoice(3, "持續粒子雨") });
                case 42: case 62:
                    if (parameter == 2) return FirstHalfSpellSlots(opcode == 42 ? 9 : 7, mode);
                    return FirstHalfNumber(mode == 0 || mode == 512 ? "加倍的法術環級" : "法術欄位增減數",
                        "加倍模式填環級。其餘模式填要增減的欄位數。");
                case 53:
                    return parameter == 1 ? (mode == 1 ? FirstHalfUnused : FirstHalfNumber("角色動畫",
                        "指定要套用的 ANIMATE.IDS 動畫編號。", unsigned: true)) :
                        FirstHalfModes("動畫套用方式", "高優先順序會覆蓋低優先順序的動畫改變。",
                            "套用指定動畫", "使用來源的基本動畫", "優先套用指定動畫");
                case 57:
                    return parameter == 1 ? FirstHalfUnused : FirstHalfOptions("新陣營", "選擇要設定的陣營。", new[]
                    {
                        FirstHalfChoice(0, "無陣營"), FirstHalfChoice(17, "守序善良"), FirstHalfChoice(18, "守序中立"), FirstHalfChoice(19, "守序邪惡"),
                        FirstHalfChoice(33, "中立善良"), FirstHalfChoice(34, "絕對中立"), FirstHalfChoice(35, "中立邪惡"), FirstHalfChoice(49, "混亂善良"),
                        FirstHalfChoice(50, "混亂中立"), FirstHalfChoice(51, "混亂邪惡")
                    });
                case 58:
                    return parameter == 2 ? FirstHalfOptions("驅散方式", "同時指定一般效果與魔法武器的處理方式。", FirstHalfDispelModes) :
                        (mode & 0xffff) == 2 ? FirstHalfNumber("驅散判定等級", "使用此等級計算驅散機率。", unsigned: true) :
                        FirstHalfUnused;
                case 60:
                    return parameter == 1 ? FirstHalfNumber("施法失敗機率（%）", "按百分點增加失敗機率。引擎上限為 100%。") :
                        FirstHalfModes("受影響的法術", "死魔法模式另外設定死魔法狀態及提示。", "法師法術", "牧師法術",
                            "天賦能力", "法師法術（死魔法）", "牧師法術（死魔法）", "天賦能力（死魔法）");
                case 67:
                    return parameter == 1 ? FirstHalfUnused : FirstHalfModes("召喚位置與陣營", "指定召喚位置以及是否沿用目標陣營。",
                        "效果位置，跟隨目標陣營", "效果位置，跟隨目標陣營（替代值）", "效果位置，沿用生物陣營",
                        "目標位置，跟隨目標陣營", "目標位置，沿用生物陣營", "效果位置，與目標陣營相反");
                case 68:
                    return parameter == 2 ? FirstHalfUnused : FirstHalfModes("離開提示", "選擇是否顯示召喚生物離開的訊息。", "隱藏", "顯示");
                case 71:
                    if (parameter == 2)
                        return FirstHalfModes("性別變更方式", "選擇反轉或指定性別。", "反轉性別", "設定指定性別");
                    return mode == 0 ? FirstHalfUnused : FirstHalfNumber("新性別", "選擇 GENDER.IDS 的性別或特殊身分。", unsigned: true);
                case 74:
                    return parameter == 2 ? FirstHalfModes("失明持續方式", "原有效果的非零值均代表用骰值決定時間。",
                        "依時效欄位決定", "依骰值決定") :
                        mode == 0 ? FirstHalfUnused : FirstHalfNumber("失明時效骰值",
                            "填骰數加上骰面 × 65,536。例如 2D6 填 393218。", unsigned: true);
                case 82:
                    return parameter == 1 ? FirstHalfUnused : FirstHalfOptions("角色腳本位置", "選擇要替換的角色腳本槽。", new[]
                    {
                        FirstHalfChoice(0, "覆寫"), FirstHalfChoice(1, "區域"), FirstHalfChoice(2, "個別"), FirstHalfChoice(4, "職業"), FirstHalfChoice(5, "種族"),
                        FirstHalfChoice(6, "一般"), FirstHalfChoice(7, "預設")
                    });
                case 83:
                    return parameter == 1 ? FirstHalfUnused : FirstHalfNumber("免疫的投射物",
                        "填 PROJECTL.IDS 的投射物代碼。範圍效果應選實際傳遞效果的投射物。", unsigned: true);
                case 98:
                    if (parameter == 2) return FirstHalfModes("生命回復方式", "物品內嵌效果使用下列 0 至 3 種模式。",
                        "每秒回復 1 點", "依剩餘生命值門檻每秒回復 1 點", "每秒回復指定點數", "每隔指定秒數回復 1 點");
                    return FirstHalfNumber(mode == 3 ? "回復間隔（秒）" : mode == 2 ? "每次回復點數" : "回復強度",
                        "模式 0 填非零值，模式 1 建議填 1 至 101。");
                case 99:
                    return parameter == 1 ? FirstHalfNumber("持續時間比例（%）", "100% 為原時長，200% 為兩倍。") :
                        FirstHalfModes("受影響的法術", "選擇要改變持續時間的類別。", "法師法術", "牧師法術", "吟遊詩人之歌");
                case 102:
                    return parameter == 2 ? FirstHalfUnused : FirstHalfOptions("免疫的威力等級",
                        "只擋下效果威力與此值相同的效果。", Enumerable.Range(0, 10).Select(value => FirstHalfChoice(value, "威力 " + value)).ToArray());
                case 103:
                    return parameter == 2 ? FirstHalfUnused : new EffectParameterInfo("角色的新名稱",
                        "從目前遊戲的文字表選擇新名稱。", minimum: 0, displayUnsigned: true, isStringReference: true);
                case 107:
                    return parameter == 1 ? FirstHalfUnused : FirstHalfModes("替換的肖像",
                        "選擇要替換小肖像還是大肖像。", "小肖像", "大肖像");
                case 108:
                    return parameter == 1 ? FirstHalfNumber(mode == 2 || mode == 5 ? "聲望比例（%）" : "聲望數值",
                        mode == 4 ? "填畫面聲望的十倍。例如聲望 12 填 120。" :
                        "依模式填加減值、指定值或百分比。") :
                        FirstHalfModes("聲望調整方式", "選擇調整角色本人或隊伍的聲望。",
                            "加減個人聲望", "設定個人聲望", "按比例調整個人聲望",
                            "加減隊伍聲望", "設定隊伍聲望", "按比例調整隊伍聲望");
                case 115:
                    return parameter == 1 ? FirstHalfUnused : FirstHalfModes("偵測的陣營",
                        "相符的生物會發出對應顏色的光。", "邪惡（紅光）", "中立（藍光）", "善良（綠光）");
                case 120:
                    return parameter == 2 ? FirstHalfModes("防護的武器種類", "可按附魔等級、武器材質或特性提供防護。",
                        "依附魔等級", "魔法武器", "非魔法武器", "銀製武器", "非銀製武器", "非銀製且非魔法武器",
                        "雙手武器", "單手武器", "詛咒武器", "未受詛咒武器", "寒鐵武器", "非寒鐵武器") :
                        mode == 0 ? FirstHalfNumber("防護的附魔等級上限", "填要阻擋的武器附魔等級上限。") : FirstHalfUnused;
                case 124:
                    return parameter == 1 ? FirstHalfUnused : FirstHalfModes("傳送方式",
                        "依模式傳送到目標位置或預先儲存的位置。", "預設傳送", "將來源傳到目標位置", "回到預存位置", "交換來源與目標的位置");
                case 126: case 176:
                    return parameter == 2 ? null : FirstHalfNumber(mode == 2 || mode == 5 ? "移速比例（%）" : "移動速度數值",
                        "按所選模式填加減值、設定值或百分比。");
                case 127:
                    return parameter == 1 ? FirstHalfNumber("召喚強度或隻數", "由「召喚數量算法」決定這個數字代表的意思。", unsigned: true) :
                        FirstHalfOptions("召喚對象表", "選擇怪物或動物，以及相對於召喚者的立場。", FirstHalfSummonTables);
                case 129:
                    return parameter == 2 ? FirstHalfUnused : FirstHalfNumber("命中、傷害與豁免",
                        "填同時套用的加值。正值也作為暫時生命值的 D8 骰數。");
                case 131: case 133: case 137:
                    return parameter == 2 ? FirstHalfUnused : FirstHalfNumber(opcode == 137 ? "幸運降低值" : "幸運加值",
                        opcode == 137 ? "填正數會降低幸運，填負數會增加幸運。" : "填要增加的幸運點數。");
                case 132:
                    return parameter == 2 ? FirstHalfUnused : FirstHalfNumber("三項屬性各增加",
                        "此數值同時套用於力量、體質與敏捷。填負數會將三項設為 25。");
                case 135:
                    return parameter == 1 ? FirstHalfUnused : FirstHalfOptions("變形方式", "完整變形會限制施法。要解除所有變形，引用資源必須留空。", new[]
                    { FirstHalfChoice(0, "換成指定形體的屬性與抗性"), FirstHalfChoice(1, "只改外觀"), FirstHalfChoice(-1, "清除所有變形") });
                case 136:
                    return FirstHalfNumber("顯形保留欄位", "一般填 0。保留舊效果中的原有資料。", unsigned: true);
                case 138:
                    return parameter == 1 ? FirstHalfUnused : FirstHalfModes("動作序列", "選擇角色接下來播放的動作。",
                        "攻擊", "甦醒", "施法", "法術引導", "受擊", "死亡", "轉頭", "準備", "射擊", "抽動",
                        "行走", "揮砍", "反手揮砍", "刺擊", "出現", "躲藏", "睡眠");
                case 140:
                    return parameter == 2 ? FirstHalfOptions("施法光效", "選擇學派光效，或由投射物欄位指定。", new[]
                    {
                        FirstHalfChoice(0, "使用指定投射物"), FirstHalfChoice(9, "死靈"), FirstHalfChoice(10, "變化"), FirstHalfChoice(11, "惑控"),
                        FirstHalfChoice(12, "防護"), FirstHalfChoice(13, "幻術"), FirstHalfChoice(14, "咒法"), FirstHalfChoice(15, "塑能"), FirstHalfChoice(16, "預言")
                    }) : mode == 0 ? FirstHalfNumber("光效投射物", "填 PROJECTL.IDS 的投射物代碼加 1。", unsigned: true) :
                        FirstHalfUnused;
                case 141:
                    return parameter == 1 ? FirstHalfModes("光效位置", "原有效果的非零值均代表在目標位置播放。",
                        "目前位置", "目標位置") : FirstHalfOptions("光效樣式", "僅播放所選光效。", FirstHalfLightEffects);
                case 143:
                    return parameter == 2 ? FirstHalfUnused : FirstHalfOptions("物品放置欄位",
                        "選擇要直接建立物品的裝備欄、武器欄或背包格。", FirstHalfSlots);
                case 151:
                    return parameter == 1 ? FirstHalfUnused : FirstHalfModes("原生物的處理方式",
                        "新生物會出現在原生物的位置。", "移除原生物", "原生物碎裂死亡", "原生物一般死亡", "保留原生物");
                case 153: case 154: case 155: case 156: case 157: case 158:
                    return parameter == 1 ? FirstHalfUnused : FirstHalfModes("效果外觀",
                        "一般選預設動畫，指定 VVC 或 BAM 資源時可用自訂動畫。", "使用預設動畫", "使用自訂動畫");
                case 159:
                    return parameter == 2 ? FirstHalfUnused : FirstHalfNumber("鏡影數量", "每張被命中的鏡影可代替角色承受一次攻擊。", unsigned: true);
                case 170:
                    return parameter == 1 ? FirstHalfUnused : FirstHalfModes("受擊動畫", "只播放動畫。實際傷害由傷害效果提供。",
                        "無動畫", "小型血花", "中型血花", "大型血花", "火焰一", "火焰二", "火焰三", "電擊一", "電擊二", "電擊三");
                default:
                    return null;
            }
        }

        private static EffectParameterInfo FirstHalfSpecial(string gameId, ushort opcode)
        {
            switch (opcode)
            {
                case 18:
                    return FirstHalfModes("目前生命值更新", "一般使用預設值。引擎可在效果已處理時使用另一選項。",
                        "依生命值模式處理", "略過目前生命值更新");
                case 23:
                    return FirstHalfModes("士氣處理方式", "原版加強版模式會將未狂暴目標的士氣設為 10。",
                        "原版加強版規則", "依設定調整士氣");
                case 39: case 98:
                    return FirstHalfOptions("自訂肖像圖示", "使用預設的肖像圖示，或選擇目前遊戲中的圖示。",
                        new[] { FirstHalfChoice(0, "使用效果預設") }.Concat(
                            EffectOpcodeCatalog.PortraitIcons(gameId).Where(choice => choice.Value != 0)).ToArray());
                case 127:
                    return FirstHalfModes("召喚數量算法", "選擇按生物強度、隻數或施法者等級決定召喚量。",
                        "按指定總強度", "召喚指定隻數", "按施法者等級");
                default:
                    return null;
            }
        }

        private static EffectParameterInfo FirstHalfNumber(string label, string help, bool unsigned = false)
        {
            return new EffectParameterInfo(label, help, minimum: unsigned ? 0 : Int32.MinValue, displayUnsigned: unsigned);
        }

        private static EffectParameterInfo FirstHalfRgb()
        {
            return FirstHalfNumber("RGB 色彩編碼", "填紅 × 256 ＋ 綠 × 65,536 ＋ 藍 × 16,777,216。各色可填 0 至 255。", unsigned: true);
        }

        private static EffectParameterInfo FirstHalfModes(string label, string help, params string[] names)
        {
            return FirstHalfOptions(label, help, FirstHalfSequence(0, names));
        }

        private static EffectParameterInfo FirstHalfOptions(string label, string help, EffectValueChoice[] options)
        {
            return new EffectParameterInfo(label, help, options, suggestedValue: options.Length == 0 ? (long?)null : options[0].Value);
        }

        private static EffectValueChoice FirstHalfChoice(long value, string label, string help = null)
        {
            return new EffectValueChoice(value, label, help, showValue: true);
        }

        private static EffectValueChoice[] FirstHalfSequence(int first, params string[] names)
        {
            return names.Select((name, index) => FirstHalfChoice(first + index, name)).ToArray();
        }

        private static EffectValueChoice[] FirstHalfBuildColorLocations()
        {
            string[] parts = { "身體／護甲", "武器", "盾牌", "頭盔" };
            string[] slots = { "灰色區", "青色區", "桃紅色區", "黃色區", "紅色區", "藍色區", "綠色區" };
            return parts.SelectMany((part, group) => slots.Select((slot, index) => FirstHalfChoice(group * 16 + index, part + "／" + slot)))
                .Concat(new[] { FirstHalfChoice(255, "全身") }).ToArray();
        }

        private static EffectValueChoice[] FirstHalfBuildHpModes()
        {
            string[] methods = { "加減生命值", "設定生命值", "按百分比設定生命值" };
            string[] modifiers = { "", "並復活", "並清除限時效果", "並復活及清除限時效果" };
            return modifiers.SelectMany((suffix, bits) => methods.Select((method, mode) => FirstHalfChoice((bits << 16) | mode, method + suffix))).ToArray();
        }

        private static EffectValueChoice[] FirstHalfBuildDispelModes()
        {
            string[] methods = { "必定驅散可驅散效果", "依施法者等級", "依指定等級" };
            string[] weapons = { "驅散魔法武器", "保留魔法武器", "依施法者等級驅散魔法武器" };
            return weapons.SelectMany((weapon, group) => methods.Select((method, mode) =>
                FirstHalfChoice((group << 16) | mode, method + "／" + weapon))).ToArray();
        }

        private static EffectParameterInfo FirstHalfSpellSlots(int levels, uint mode)
        {
            var options = new List<EffectValueChoice> { FirstHalfChoice(0, "指定環級及以下欄位加倍") };
            for (int level = 1; level <= levels; level++)
                options.Add(FirstHalfChoice(1 << (level - 1), "第 " + level + " 環"));
            options.Add(FirstHalfChoice(512, "只將指定環級欄位加倍"));
            uint mask = (1u << levels) - 1;
            if ((mode & ~mask) == 0 && (mode & (mode - 1)) != 0)
            {
                var selected = options.Where(choice => choice.Value != 0 && ((uint)choice.Value & mode) != 0);
                options.Add(FirstHalfChoice(mode, string.Join("、", selected.Select(choice => choice.Label))));
            }
            return FirstHalfOptions("調整的法術環級", "可選單一環級。熟悉位元的使用者也可輸入合併代碼。", options.ToArray());
        }

        private static EffectValueChoice[] FirstHalfBuildSummonTables()
        {
            string[] tables = { "怪物表一", "怪物表二", "怪物表三", "動物表一", "動物表二" };
            return tables.Select((table, index) => FirstHalfChoice(index, "友軍／" + table)).Concat(
                tables.Select((table, index) => FirstHalfChoice(5 + index, "敵軍／" + table))).ToArray();
        }

        private static EffectValueChoice[] FirstHalfBuildLightEffects()
        {
            string[] colors = { "冰色", "藍色", "金色", "綠色", "桃紅色", "紫色", "紅色", "石色" };
            string[] forms = { "氣", "土", "水" };
            return colors.SelectMany((color, group) => forms.Select((form, index) =>
                FirstHalfChoice(group * 4 + index, color + "／" + form))).Concat(FirstHalfSequence(32,
                "金色爆發", "深灰爆發", "亮綠爆發", "火焰打擊", "神力", "白光", "任意門", "死亡一指")).ToArray();
        }

        private static EffectValueChoice[] FirstHalfBuildInventorySlots()
        {
            return FirstHalfSequence(0, "護符", "護甲", "腰帶", "靴子", "披風", "手套", "頭盔", "左戒指", "右戒指", "盾牌", "徒手")
                .Concat(Enumerable.Range(1, 4).Select(number => FirstHalfChoice(number + 10, "彈藥欄 " + number)))
                .Concat(Enumerable.Range(1, 19).Select(number => FirstHalfChoice(number + 14, "背包格 " + number)))
                .Concat(new[] { FirstHalfChoice(34, "魔法武器欄") })
                .Concat(Enumerable.Range(1, 4).Select(number => FirstHalfChoice(number + 34, "武器欄 " + number))).ToArray();
        }
    }
}
