using System;
using System.Linq;

namespace ThreeRealms
{
    // Enhanced Edition spell effects. https://gibberlings3.github.io/iesdp/opcodes/bgee.htm
    internal static partial class EffectFieldOptions
    {
        private static readonly EffectParameterInfo UnusedHigh = new EffectParameterInfo(
            "未使用", "此效果不讀取這一欄。既有數值會保留。", isUnused: true);
        private static readonly string[] SpellSchoolsHigh =
        {
            "無", "防護", "咒法", "預言", "附魔", "幻術", "塑能", "死靈", "變化", "通才", "狂野魔法"
        };
        private static readonly string[] SecondarySpellTypesHigh =
        {
            "無", "法術防護", "特定防護", "幻術防護", "魔法攻擊", "預言攻擊", "咒法",
            "戰鬥防護", "意外術", "戰場", "傷害", "妨礙", "組合", "非戰鬥"
        };
        private static readonly string[] ImageTypesHigh = { "複製體", "誤導", "投影分身", "擬像" };
        private static readonly string[] StatModesHigh = { "加減原值", "設定為指定值", "按原值百分比調整" };
        private static readonly string[] ConditionalCastingHigh =
        {
            "被命中", "看見敵人", "自身生命低於 50%", "自身生命低於 25%", "自身生命低於 10%", "自身無助",
            "自身中毒", "遭攻擊", "生物接近 4 英尺", "生物接近 10 英尺", "延遲後", "受到傷害",
            "殺死生物", "抵達指定時段", "生物進入指定距離", "附近生物出現指定狀態", "自身死亡", "有生物死亡",
            "遭驅散不死生物能力作用", "生命值低於指定點數", "生命值低於指定百分比", "自身出現指定法術狀態"
        };

        internal static EffectParameterInfo Find180To367(string gameId, ushort opcode, int parameter, uint mode)
        {
            if (parameter == 3) return SpecialHigh(gameId, opcode, mode);
            if (parameter != 1 && parameter != 2) return null;
            bool first = parameter == 1;
            switch (opcode)
            {
                case 180:
                    return first ? TextHigh("無法使用時的訊息") : null;
                case 181:
                    return first ? NumberHigh("受限制的物品類別", "輸入 ITEMCAT.IDS 中的物品類別，例如 15 為弓。") :
                        EnumHigh("限制方式", "選擇限制該類物品的裝備或使用操作。", 0, "禁止裝備", "禁止使用");
                case 182:
                    return UnusedHigh;
                case 183:
                    return first ? null : NumberHigh("觸發效果的裝備類別", "輸入 ITEMCAT.IDS 中要比對的裝備類別。");
                case 184:
                    return first ? null : ToggleHigh("可停留於不可站立地形", "移往可站立位置", "留在原地", mode);
                case 186:
                    return first ? NumberHigh("抵達延遲（每秒 30 單位）", "0 立即抵達。30 單位為 1 秒。") :
                        EnumHigh("抵達朝向", "從 16 個方向選擇抵達後的朝向。", 0, "南", "南南西", "西南", "西西南",
                            "西", "西西北", "西北", "北北西", "北", "北北東", "東北", "東東北", "東", "東東南", "東南", "南南東");
                case 187:
                    return first ? NumberHigh("要保存的變數值", "輸入載入角色時要寫回局部變數的整數。") : UnusedHigh;
                case 188:
                    return first ? UnusedHigh : ToggleHigh("同一回合連續施法", "按正常等待時間施法", "允許連續施法", mode);
                case 189:
                    return first ? NumberHigh("施法時間（十分之一回合）", "加減模式下，正值加快施法，負值使施法變慢。") :
                        EnumHigh("施法時間調整方式", "選擇調整施法時間的方法。", 0,
                            "加減施法時間", "設為固定時間", "將較慢的法術加快至指定時間");
                case 190:
                    return first ? NumberHigh("武器速度加值", "正數使武器較快，出手速度係數最低為 0。") : UnusedHigh;
                case 191:
                    return first ? NumberHigh("施法者等級加值", "正數提高法術的有效施法等級，負數降低。") :
                        EnumHigh("法術類別", "選擇要調整施法等級的法術類別。", 0, "法師類法術", "牧師類法術");
                case 192:
                    return first ? UnusedHigh : null;
                case 193:
                    return first ? UnusedHigh : ToggleHigh("偵測隱形生物", "使用正常隱形判定", "可指定隱形生物", mode);
                case 194:
                    return first ? UnusedHigh : ToggleHigh("對話中行動", "對話時暫停行動", "對話暫停時仍可行動", mode);
                case 195:
                    return first ? NumberHigh("主人最大生命值修正", "原版通常填魔寵最大生命值的一半取負值。") : UnusedHigh;
                case 196: case 207: case 209: case 210: case 211: case 212: case 224: case 231: case 242:
                case 249: case 251: case 252: case 256: case 258: case 260: case 266: case 268: case 270: case 287:
                case 296: case 298: case 304: case 311: case 316: case 322: case 334: case 340: case 360: case 363:
                case 366:
                    return UnusedHigh;
                case 197:
                    return first ? UnusedHigh : NumberHigh("反射的命中投射物", "使用 PROJECTL.IDS 編號。範圍法術比對實際命中的爆發或子投射物。");
                case 198:
                    return first ? UnusedHigh : OpcodeHigh(gameId, "要反射的效果",
                        "選擇來襲效果的種類，或輸入外部模組的原始效果代碼。");
                case 199:
                    return first ? PowerHigh("反射的效力級別") : UnusedHigh;
                case 200: case 201: case 259:
                    return first ? PoolHigh() : PowerHigh("比對的效力級別");
                case 202: case 204: case 220: case 223: case 227: case 229:
                    if (!first) return EnumHigh("法術學派", "依 MSCHOOL.2DA 比對來襲或已生效的法術。", 0, SpellSchoolsHigh);
                    return opcode == 220 || opcode == 229 ? PowerHigh("可移除的最高效力") :
                        opcode == 223 || opcode == 227 ? PoolHigh() : UnusedHigh;
                case 203: case 205: case 221: case 226: case 228: case 230:
                    if (!first) return EnumHigh("法術次要類型", "依 MSECTYPE.2DA 比對來襲或已生效的法術。", 0, SecondarySpellTypesHigh);
                    return opcode == 221 || opcode == 230 ? PowerHigh("可移除的最高效力") :
                        opcode == 226 || opcode == 228 ? PoolHigh() : UnusedHigh;
                case 208:
                    return first ? NumberHigh("生命值下限", "一般值為 0 至 32767。部分較大編碼可能將生命值鎖在指定點數。") : UnusedHigh;
                case 213:
                    return first ? UnusedHigh : EnumHigh("迷宮術時效", "選擇依智慧調整時效，或使用時效欄位指定秒數。", 0,
                        "依目標智慧決定", "使用持續時間欄位");
                case 214:
                    return first ? UnusedHigh : EnumHigh("開啟的法術清單", "選擇清單來源。指定表格時，在引用資源填 2DA 代碼。", 0,
                        "引用的法術表", "已知法師法術（排除鑑定術和奈哈莽撞咒語）", "已知法師法術（再排除免狂湧法術）");
                case 215:
                    return first ? null : EnumHigh("特效播放位置", "選擇播放在角色身上、隨角色移動或播放在選定位置。", 0,
                        "播放於目標位置", "附著並跟隨目標", "播放於指定地點");
                case 216:
                    return first ? NumberHigh("吸取等級數", "輸入要從目標身上吸取的等級。") : UnusedHigh;
                case 217:
                    return first ? UnusedHigh : EnumHigh("受傷時是否醒來", "生命低於 20 的目標會陷入昏迷。", 0, "受傷時醒來", "受傷時不醒來");
                case 222:
                    return first ? NumberHigh("最大傳送距離（每英尺 16 單位）", "160 代表最多 10 英尺。") : UnusedHigh;
                case 232:
                    return first ? EnumHigh("施法對象", "大於 3 的既有數值同樣指向最近的生物。", 0,
                        "自身", "最後命中者", "最近敵人", "最近的生物") :
                        EnumHigh("觸發條件", "部分條件會讀取進階欄位中的觸發門檻。", 0, ConditionalCastingHigh);
                case 233:
                    return first ? NumberHigh("武器專擅點數", "指定點數，或依專擅欄位中的模式加減點數。") :
                        WeaponProficiencyHigh();
                case 234:
                    if (first) return NumberHigh("可選法術的最高等級", "意外術依賴遊戲介面和啟動能力，修改時可參考原版範本。");
                    var contingencies = new[] { "高等意外術", "意外術", "法術序列" };
                    return new EffectParameterInfo("意外術類型與法術數量", "選擇儲存的法術類型和數量。",
                        contingencies.SelectMany((title, index) => Enumerable.Range(1, 3).Select(count =>
                            new EffectValueChoice((index << 16) | count, title + "（" + count + " 道法術）", showValue: true))).ToArray());
                case 235:
                    return first ? NumberHigh("推移速度", "有效範圍 0 至 255。") :
                        EnumHigh("推移方向", "指定地點可由外部效果定義。", 0,
                            "遠離指定地點", "遠離指定地點", "遠離來源", "朝向指定地點", "朝向來源");
                case 236: case 237:
                    if (!first) return EnumHigh("分身類型", "各種分身的能力和對本體的影響不同。", 0, ImageTypesHigh);
                    return opcode == 236 ? null : PartyMemberHigh("分身主人");
                case 239:
                    return first ? UnusedHigh : EnumHigh("遠視範圍", "選擇是否能遠程查看未探索的地帶。", 0, "只查看已探索地帶", "包含未探索地帶");
                case 243:
                    return first ? NumberHigh("扣除的物品充能次數", "輸入要扣除的魔法物品充能量。") : UnusedHigh;
                case 244:
                    return first ? NumberHigh("扣除的法術記憶數", "由目前可用的最高法術等級開始扣除。") : UnusedHigh;
                case 247:
                    return first ? UnusedHigh : NumberHigh("狂暴狀態值", "使用非零值啟用，例如 1。目標會攻擊最近的生物。", suggestion: 1);
                case 250:
                    return first ? NumberHigh("基礎武器傷害骰修正", "正數提高較低的傷害骰結果，負數降低。") : UnusedHigh;
                case 253:
                    return first ? TextHigh("地圖註記文字") : EnumHigh("地圖註記顏色", "選擇加強版的地圖標記顏色。", 0,
                        "黑", "灰", "紅", "綠", "黃", "藍", "紫", "橙", "青");
                case 254:
                    return first ? TextHigh("要移除的地圖註記文字") : UnusedHigh;
                case 255:
                    return first ? NumberHigh("物品數量／首項能力的充能", "填建立數量。具有充能的物品可用這個值指定首項能力的充能。") : UnusedHigh;
                case 257:
                    return first ? NumberHigh("可儲存的最高法術等級", "輸入法術序列可接受的最高法術等級。") :
                        NumberHigh("可儲存的法術數量", "輸入可存入法術序列的數量。");
                case 261:
                    return first ? NumberHigh("優先回復的法術等級", "找不到該等級的已消耗法術時，會往較低等級找。") :
                        EnumHigh("要回復的法術類別", "選擇回復哪種類別的法術記憶。", 0, "法師、吟遊詩人、術士類", "牧師、德魯伊、薩滿類");
                case 262:
                    return first ? NumberHigh(mode == 1 ? "可見範圍" : "可見範圍增減值", "原版的揭霧上限為 23。") :
                        EnumHigh("視野調整方式", "選擇增減原有的視野，或直接設定範圍。", 0, "加減原有視野", "設定為指定範圍");
                case 263:
                    return StatHigh(first, mode, "背刺倍率");
                case 264:
                    return first ? UnusedHigh : EnumHigh("要丟下的物品", "依遊戲可丟棄的物品規則判定。", 0,
                        "背包順序中的第一件適用物品", "快捷武器欄的武器");
                case 265: case 309:
                    return first ? NumberHigh("變數值", "輸入要設定或加到變數的整數。") :
                        EnumHigh("變數調整方式", "設定變數，或加減先前的值。", 0, "設定為指定值", "加減原值");
                case 269:
                    return first ? NumberHigh("畫面震動強度", "數值控制畫面震動強度。") : null;
                case 271:
                    return first ? UnusedHigh : EnumHigh("角色隱藏方式", "兩者都隱藏角色及選取圓圈，並限制動作。", 0,
                        "隱藏並限制動作", "同時停用角色 AI");
                case 272:
                    if (!first) return EnumHigh("內嵌效果的重複方式", "只列可用於物品內嵌效果的模式。值 4 須使用外部 EFF。", 0,
                        "每秒套用一次", "不重複套用", "每秒套用指定次數", "每隔指定秒數套用一次");
                    return mode == 0 ? NumberHigh("啟用值", "填非零值來每秒套用一次，例如 1。", suggestion: 1) :
                        mode == 2 ? NumberHigh("每秒套用次數", "輸入每秒重複套用的次數。") :
                        mode == 3 || mode == 4 ? NumberHigh("套用間隔（秒）", "輸入兩次套用的間隔秒數。") : null;
                case 275: return StatHigh(first, mode, "躲藏");
                case 276: return StatHigh(first, mode, "偵測幻術");
                case 277: return StatHigh(first, mode, "設陷阱");
                case 278: return StatHigh(first, mode, "有效 THAC0");
                case 280:
                    return first ? UnusedHigh : EnumHigh("狂湧的作用時間", "僅會讓原本可能發生狂湧的法術觸發判定。", 1,
                        "下一道符合條件的法術", "時效內每道符合條件的法術");
                case 281: return StatHigh(first, mode, "狂湧擲值");
                case 282:
                    return first ? NumberHigh("寫入的腳本狀態值", "輸入腳本讀取的任意整數值。") :
                        NumberHigh("腳本狀態編號", "一般使用狀態 0 至 9，對應 STATS.IDS 的 156 至 165。");
                case 284: return StatHigh(first, mode, "近戰命中修正");
                case 285: return StatHigh(first, mode, "近戰傷害修正");
                case 286: return StatHigh(first, mode, "投射傷害修正");
                case 288: return StatHigh(first, mode, "徒手命中修正");
                case 289: return StatHigh(first, mode, "徒手傷害修正");
                case 290:
                    return first ? TextHigh("新頭銜的文字") :
                        EnumHigh("頭銜顯示位置", "選擇要替換頭銜的角色畫面。", 0, "角色紀錄資料區", "背包與角色紀錄等畫面");
                case 291:
                    return first ? UnusedHigh : ToggleHigh("法術防護動畫", "維持原本顯示", "隱藏法術防護動畫", mode);
                case 292:
                    return first ? UnusedHigh : ToggleHigh("背刺防護", "無背刺防護", "免疫背刺加成", mode);
                case 293:
                    return first ? UnusedHigh : ToggleHigh("畫面外角色行動", "使用原有行動頻率", "與畫面內同樣頻繁", mode);
                case 294:
                    return first ? null : NumberHigh("閒置語音頻率", "−1 靜音，0 原始頻率，1 保留現況。大於 1 時數值越大，播放越少。");
                case 295:
                    return first ? null : ToggleHigh("永久死亡防護", "按原有死亡規則處理", "減少永久死亡", mode);
                case 297:
                    return first ? null : ToggleHigh("驅散不死生物防護", "按原有規則判定", "免受驅散不死生物影響", mode);
                case 299:
                    return first ? NumberHigh("狂湧擲值加成", "原版混沌護盾提高 15，強化混沌護盾提高 25。") :
                        EnumHigh("混沌護盾圖示", "只決定顯示的護盾類別。", 0, "混沌護盾", "強化混沌護盾");
                case 300:
                    return first ? null : ToggleHigh("移動時推開角色", "使用原有碰撞判定", "推開擋路的生物", mode);
                case 301: case 341: case 361: case 362:
                    if (!first)
                        return EnumHigh("符合條件的武器", "決定對所有武器生效，或只對附有此效果的武器生效。", 0,
                            "手持的武器", "只限這件武器");
                    return opcode == 301 ? NumberHigh("重擊範圍加值", "1 代表自然擲骰 19 或 20 都會觸發重擊。") :
                        opcode == 362 ? NumberHigh("大失誤範圍加值", "1 代表自然擲骰 1 或 2 都會觸發大失誤。") : UnusedHigh;
                case 302:
                    return first ? UnusedHigh : ToggleHigh("物品使用限制", "維持原有使用限制", "略過部分種族與職業限制", mode);
                case 303:
                    return first ? UnusedHigh : new EffectParameterInfo("略過的背刺要求",
                        "武器本身仍須能用來背刺。允許輸入自訂的原始旗標。",
                        new[] { HighChoice(0, "按一般背刺規則"), HighChoice(1, "不限隱形與站位"),
                            HighChoice(2, "不限隱形"), HighChoice(4, "不限站位") });
                case 305: return StatHigh(first, mode, "副手命中修正");
                case 306: return StatHigh(first, mode, "主手命中修正");
                case 307:
                    return first ? NumberHigh("追蹤範圍", "此欄使用遊戲原始距離數值。") : UnusedHigh;
                case 308:
                    return first ? NumberHigh("追蹤防護半徑（每英尺 16 單位）", "此效果不可用於穿戴期間。") :
                        ToggleHigh("追蹤箭頭防護", "顯示追蹤箭頭", "抑制追蹤箭頭", mode);
                case 310:
                    return first ? UnusedHigh : ToggleHigh("時間停止免疫", "受時間停止影響", "免受時間停止影響", mode);
                case 314:
                    return first ? NumberHigh("魔像石膚層數", "每層可擋住一次實體命中。") : UnusedHigh;
                case 315:
                    return first ? UnusedHigh : ToggleHigh("角色動畫", "正常顯示", "隱藏角色動畫", mode);
                case 317:
                    return first ? UnusedHigh : EnumHigh("加速類型", "不同種類會影響移動速度及攻擊次數。", 0, "一般加速", "強化加速", "弱效加速");
                case 320:
                    return first ? EnumHigh("區域天氣", "須在遊戲設定中啟用相應的天氣效果。", 0, "正常天氣", "下雨", "下雪", "起霧") : UnusedHigh;
                case 321:
                    return first ? UnusedHigh : EnumHigh("要移除的時效類型", "按原本效果的時效限制移除範圍。", 0,
                        "指定來源的全部效果", "只移除穿戴效果", "只移除限時或一般效果");
                case 323: return StatHigh(first, mode, "驅散不死生物等級", 2);
                case 325:
                    return first ? NumberHigh(mode == 2 ? "所有豁免比例（%）" : "所有豁免修正", "100% 等於原本的豁免數值。") :
                        EnumHigh("豁免調整方式", "選擇一般加減、指定、百分比或立即加減。", 0,
                            "加減原值", "設定為指定值", "按原值百分比調整", "在同批效果的豁免前加減");
                case 327:
                    return first ? EnumHigh("命中特效的播放目標", "此效果只播放外觀與音效。", 0, "朝效果目標播放", "朝能力選定的目標或地點播放") :
                        NumberHigh("命中特效投射物編號減 4096", "使用 PROJECTL.IDS 中 4096 以上的投射物。");
                case 328:
                    return first ? UnusedHigh : NumberHigh("法術或延伸狀態編號", "一般模式填 0 至 7。特殊欄位為 1 時使用 SPLSTATE.IDS。");
                case 329:
                    return first ? NumberHigh("毒素發作間隔倍率", "倍率越大，同一種毒傷發作的間隔越長。") : UnusedHigh;
                case 330:
                    if (!first) return EnumHigh("浮動文字模式", "選擇顯示一段文字或定時隨機台詞。", 0,
                        "顯示指定文字", "顯示隨機台詞");
                    return mode == 1 ? UnusedHigh : TextHigh("角色上方顯示的文字");
                case 331:
                    return first ? NumberHigh("基礎召喚數量", "固定數量模式會再加上擲骰結果。") :
                        NumberHigh("召喚表列號", "輸入 SMTABLES.2DA 的列號。填了引用資源時優先使用引用的召喚表。");
                case 332:
                    return first ? NumberHigh("傷害增幅（%）", "20 代表對應的傷害提高 20%。") : EnumHigh(
                        "加成的傷害類型", "只提高選定種類的傷害。", 0,
                        "所有傷害", "火焰", "冰冷", "電擊", "酸蝕", "魔法", "毒素", "揮砍", "穿刺", "鈍擊", "投射");
                case 333:
                    return first ? NumberHigh("重複施法次數", "輸入子法術每次效果要施放的次數。") :
                        NumberHigh("子法術等級", "0 以第 1 級施放，並沿用本效果的傷害骰。");
                case 335:
                    return first ? NumberHigh("對應的法術狀態", "輸入 SPLSTATE.IDS 中的狀態編號。") :
                        NumberHigh("七眼防護列號", "輸入 7EYES.2DA 的列號。−1 代表持續依指定狀態阻擋。");
                case 336:
                    return first ? new EffectParameterInfo("七眼動畫序列", "選擇共用檔名前綴後方的序列字母，或結束顯示。",
                        new[] { HighChoice(0, "結束顯示") }.Concat(Enumerable.Range(1, 26).Select(
                            index => HighChoice(index, "序列 " + (char)('A' + index - 1)))).ToArray()) :
                        NumberHigh("七眼群組", "填入與賦予七眼防護相同的群組。");
                case 337:
                    return first ? NumberHigh("比對的參數二", "填 −1 可移除所有參數二數值皆不同但同類型的效果。") :
                        OpcodeHigh(gameId, "要移除的效果", "選擇要解除的效果種類。");
                case 338:
                    return first ? TextHigh("操作受阻時的訊息") : EnumHigh("要禁止的操作", "只限制玩家手動操作。", 0,
                        "禁止休息", "禁止存檔", "禁止休息及存檔");
                case 339:
                    return first ? NumberHigh("動畫循環值與運算代碼", "高 16 位填循環值，低 16 位填運算代碼。") :
                        NumberHigh("動畫命中特效投射物編號", "此投射物只用於場景動畫外觀。");
                case 342:
                    return first ? NumberHigh(mode == 1 ? "體熱旗標" : mode == 2 ? "血液色彩" : "動畫資料新值",
                        "改動個人空間時請填非零值。") : new EffectParameterInfo("要覆寫的動畫欄位", "選擇要改變哪一項動畫資料。",
                        new[] { HighChoice(1, "體熱"), HighChoice(2, "血液色彩"), HighChoice(4, "個人空間") });
                case 343:
                    return first ? UnusedHigh : EnumHigh("交換生命值條件", "交換施法者與目標的目前生命值。", 0,
                        "施法者生命值較高才交換", "一律交換");
                case 345:
                    if (first) return mode == 0 ? NumberHigh("武器附魔等級", "填要賦予武器的附魔等級。") : mode <= 11 ? UnusedHigh : null;
                    return EnumHigh("武器附魔與特性", "此效果能賦予特性。標為無作用的舊值可保留既有記錄。", 0,
                        "設定附魔等級", "魔法武器", "非魔法武器（無作用）", "銀製武器", "非銀製武器（無作用）",
                        "非銀製或非魔法武器（無作用）", "雙手武器", "單手武器（無作用）", "受詛咒", "解除詛咒（無作用）", "寒鐵武器", "非寒鐵武器（無作用）");
                case 346: return StatHigh(first, mode, "指定學派豁免", 2);
                case 365:
                    if (!first)
                        return gameId == "BGEE" ? NumberHigh("角色 AI 旗標", "柏德一代加強版會維持角色 AI。") :
                            EnumHigh("角色 AI", "是否允許目標繼續執行 AI。", 0, "停用 AI", "執行 AI");
                    if (gameId == "BGEE") return EnumHigh("是否能與目標對話", "柏德一代加強版的對話旗標。", 0, "可對話", "禁止對話");
                    if (gameId == "BG2EE") return EnumHigh("是否能與目標對話", "柏德二代加強版的對話旗標。", 0, "禁止對話", "可對話");
                    return NumberHigh("是否能與目標對話", "此旗標在冰風之谷的實際行為尚未確認。");
                case 367:
                    return first ? UnusedHigh : ToggleHigh("防止基礎屬性歸零", "使用原有屬性下限", "防止屬性歸零", mode);
                default:
                    return null;
            }
        }

        internal static EffectParameterInfo ExtendedStatesHigh()
        {
            return EnumHigh("延伸狀態", "從冰風之谷的延伸狀態選擇。法術狀態模式使用另一組編號。", 0,
                "混沌指令", "施法失常", "痛苦", "高等降咒", "血怒", "貓之優雅", "霉菌之觸", "火焰裹身");
        }

        private static EffectParameterInfo SpecialHigh(string gameId, ushort opcode, uint mode)
        {
            switch (opcode)
            {
                case 181: return TextHigh("裝備或使用受阻時的訊息");
                case 195: return PartyMemberHigh("魔寵主人");
                case 213: return IconHigh(gameId, "使用迷宮術圖示");
                case 217: return IconHigh(gameId, "使用昏迷圖示");
                case 272: return IconHigh(gameId, "不顯示圖示");
                case 232:
                    switch (mode)
                    {
                        case 13: return NumberHigh("觸發時段代碼／旗標", "使用 TIMEODAY.IDS。原始值的低位同時作為觸發旗標。");
                        case 14: return NumberHigh("觸發距離（英尺）／旗標", "低位同時有觸發旗標的用途。");
                        case 15: return NumberHigh("附近生物的狀態／旗標", "使用 STATE.IDS。原始值的低位同時作為觸發旗標。");
                        case 19: return NumberHigh("生命值門檻／旗標", "低位同時有觸發旗標的用途。");
                        case 20: return NumberHigh("生命百分比門檻／旗標", "低位同時有觸發旗標的用途。");
                        case 21: return NumberHigh("法術狀態門檻／旗標", "使用 SPLSTATE.IDS。原始值的低位同時作為觸發旗標。");
                        default: return NumberHigh("觸發旗標", "選擇條件後，可在效果預覽查觸發旗標及適用限制。", unsigned: true);
                    }
                case 290: return NumberHigh("可套用的職業", "使用 CLASS.IDS 中的職業編號。");
                case 301: case 341: case 361: case 362:
                    return EnumHigh("適用的攻擊類別", "物品內嵌效果支援不限、近戰和遠程。魔法類別須使用外部效果。", 0,
                        "不限攻擊類別", "只算近戰攻擊", "只算遠程攻擊", "只算魔法攻擊（外部 EFF）");
                case 323:
                    return EnumHigh("等級來源", "選擇是否同時讀取進階欄位的最高等級。", 0, "只使用修正欄位", "另加上最高等級欄位");
                case 328:
                    return EnumHigh("狀態命名表", "更換模式後須使用該表的相符編號。相同狀態在兩表中的編號可能不同。", 0,
                        "冰風之谷延伸狀態", "SPLSTATE.IDS 法術狀態");
                case 331:
                    return EnumHigh("召喚數量判定", "這裡說明物品內嵌效果的計算方式。", 0,
                        "基礎數量加上骰值", "基礎數量加上骰值", "累加生物強度直到達到施法者等級");
                case 333:
                    return NumberHigh("兩次施放間隔（秒）", "一般間隔為 6 秒。", suggestion: 6);
                case 335:
                    return NumberHigh("七眼群組", "須與七眼動畫組的群組一致。");
                case 339:
                    return NumberHigh("搜尋動畫半徑（每英尺 16 單位）", "16 代表 1 英尺，限制指定位置附近會被修改的場景動畫。");
                case 345:
                    return EnumHigh("受影響的武器槽", "選擇加強版武器特性作用的欄位。", 0, "目前的武器", "主手（含彈藥或徒手）", "副手", "兩手");
                case 346:
                    return NumberHigh("豁免對抗的學派", "使用 MSCHOOL.2DA 的學派列號，採用 0 至 11。");
                case 363:
                    return NumberHigh("移動前的持續行動", "使用 MODAL.IDS。0 表示任何已啟動的持續行動。");
                case 365:
                    return NumberHigh("選取圓圈顏色", "0 使用紫色選取圓圈，其他數值使用平常的顏色。");
                default:
                    return null;
            }
        }

        private static EffectParameterInfo NumberHigh(string label, string help, long? suggestion = null, bool unsigned = false)
        {
            return new EffectParameterInfo(label, help, suggestedValue: suggestion, displayUnsigned: unsigned);
        }

        private static EffectParameterInfo TextHigh(string label)
        {
            return new EffectParameterInfo(label, "可按「選擇…」搜尋實際遊戲文字，也可輸入原有文字編號。", isStringReference: true);
        }

        private static EffectParameterInfo EnumHigh(string label, string help, int start, params string[] names)
        {
            return new EffectParameterInfo(label, help, names.Select((name, index) => HighChoice(start + index, name)).ToArray());
        }

        private static EffectValueChoice HighChoice(long value, string label)
        {
            return new EffectValueChoice(value, label, showValue: true);
        }

        private static EffectParameterInfo ToggleHigh(string label, string off, string on, uint mode)
        {
            var choices = new[] { HighChoice(0, off), HighChoice(1, on) };
            if (mode > 1) choices = choices.Concat(new[] { HighChoice(mode, on + "（原有數值）") }).ToArray();
            return new EffectParameterInfo(label, "0 關閉，其他數值開啟。原本使用的非零值可沿用。", choices);
        }

        private static EffectParameterInfo StatHigh(bool first, uint mode, string label, int modes = 3)
        {
            return first ? NumberHigh(label + (mode == 2 && modes == 3 ? "（%）" : ""),
                "加減或設定模式填點數，百分比模式填 100 代表維持原值。") :
                EnumHigh("調整方式", "選擇要加減、直接設定，或依此效果支援的方式調整數值。", 0, StatModesHigh.Take(modes).ToArray());
        }

        private static EffectParameterInfo OpcodeHigh(string gameId, string label, string help)
        {
            return new EffectParameterInfo(label, help, EffectOpcodeCatalog.Choices(gameId).Where(info => info.IsSelectable)
                .Select(info => HighChoice(info.Code, info.Name)).ToArray());
        }

        private static EffectParameterInfo IconHigh(string gameId, string defaultIcon)
        {
            return new EffectParameterInfo("自訂肖像圖示", "選擇狀態圖示，或保留遊戲預設。",
                new[] { HighChoice(0, defaultIcon) }.Concat(EffectOpcodeCatalog.PortraitIcons(gameId)
                    .Where(choice => choice.Value != 0)).ToArray());
        }

        private static EffectParameterInfo WeaponProficiencyHigh()
        {
            var skills = CharacterSkills.WeaponProficiencies;
            return new EffectParameterInfo("武器專擅與調整方式", "可選遊戲常用的武器專擅與戰鬥風格。其他 STATS.IDS 編號可直接輸入。",
                skills.Select(skill => HighChoice(skill.Code, "設定" + skill.Label))
                    .Concat(skills.Where(skill => skill.Code != 99)
                        .Select(skill => HighChoice(skill.Code | 65536, "加減" + skill.Label))).ToArray());
        }

        private static EffectParameterInfo PartyMemberHigh(string label)
        {
            return EnumHigh(label, "目標的隊伍位置，−1 表示非隊員。", -1,
                "非隊員", "第一位隊員", "第二位隊員", "第三位隊員", "第四位隊員", "第五位隊員", "第六位隊員");
        }

        private static EffectParameterInfo PowerHigh(string label)
        {
            return NumberHigh(label, "比對效果的威力級別，通常填 0 至 9。");
        }

        private static EffectParameterInfo PoolHigh()
        {
            return NumberHigh("可抵擋的總效力點數", "抵擋來襲效果時，按效果的威力級別扣除點數。");
        }
    }
}
