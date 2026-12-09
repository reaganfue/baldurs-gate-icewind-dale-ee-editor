using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace ThreeRealms
{
    // Parameter encodings verified against the BG(2)EE / IWDEE effect format (IESDP).
    internal static class EffectSemantics
    {
        private static readonly EffectValueChoice[] Empty=new EffectValueChoice[0];
        internal static readonly EffectValueChoice[] StatModes={
            new EffectValueChoice(0,"加減原值"),new EffectValueChoice(1,"設定為指定值"),
            new EffectValueChoice(2,"設為原值百分比")};
        private static readonly EffectValueChoice[] MovementModes={
            StatModes[0], StatModes[1], new EffectValueChoice(2,"百分比（不疊加）"),
            new EffectValueChoice(5,"百分比（相乘疊加）")};
        private static readonly EffectValueChoice[] VariableModes={
            new EffectValueChoice(0,"設定變數"),new EffectValueChoice(1,"加減變數")};
        private static readonly EffectValueChoice[] HasteModes={
            new EffectValueChoice(0,"普通加速","移動加倍，每回合攻擊次數增加。"),
            new EffectValueChoice(1,"強化加速","移動與每回合攻擊次數加倍。"),
            new EffectValueChoice(2,"弱效加速","移動加倍，沒有額外攻擊加值。")};
        private static readonly EffectValueChoice[] ConditionToggle={
            new EffectValueChoice(0,"關閉"), new EffectValueChoice(1,"啟用")};
        private static readonly EffectValueChoice[] ArmorClassModes={
            new EffectValueChoice(0,"一般防禦加值"),new EffectValueChoice(1,"只對鈍擊"),
            new EffectValueChoice(2,"只對投射"),new EffectValueChoice(4,"只對穿刺"),
            new EffectValueChoice(8,"只對揮砍"),new EffectValueChoice(16,"提高基礎防禦至指定水準","原本防禦等級更低時沿用原值。")};
        private static readonly EffectValueChoice[] AttackModes={
            StatModes[0],StatModes[1],new EffectValueChoice(2,"按百分比縮放次數編碼"),new EffectValueChoice(3,"設定最終攻擊次數")};
        private static readonly EffectValueChoice[] MaxHpModes={
            new EffectValueChoice(0,"加減目前與最大生命值"),new EffectValueChoice(1,"設定目前與最大生命值"),
            new EffectValueChoice(2,"按百分比設定目前與最大生命值"),new EffectValueChoice(3,"只加減最大生命值"),
            new EffectValueChoice(4,"只設定最大生命值"),new EffectValueChoice(5,"只按百分比設定最大生命值"),
            new EffectValueChoice(6,"加減目前與最大生命值（不疊加）")};
        private static readonly Dictionary<ushort,string> BasicStats=new Dictionary<ushort,string>
        {
            {6,"魅力"},{10,"體質"},{15,"敏捷"},{19,"智力"},{44,"力量"},{49,"智慧"}
        };
        private static readonly string[] DamageTypes={"鈍擊","酸蝕","冰冷","電擊","火焰","穿刺","毒素",
            "魔法","投射","揮砍","魔法火焰","魔法冰冷","非致命"};
        private static readonly string[] DamageModes={"一般傷害","設定生命值","設定生命值百分比","按百分比扣除生命值"};
        private static readonly EffectValueChoice[] DamageChoices=DamageTypes.SelectMany((type,index)=>
            DamageModes.Select((mode,n)=>new EffectValueChoice((index==0 ? 0L : 1L<<(index+15))+n,type+"／"+mode))).ToArray();

        internal static string ParameterLabel(ushort opcode,int parameter)
        {
            if(opcode==126 || opcode==176)return parameter==1 ? "移動速度數值" : "移速調整模式";
            if(opcode==142 || opcode==169 || opcode==240)return parameter==1 ? "保留欄位" : "肖像狀態圖示";
            if(opcode==309)return parameter==1 ? "局部變數數值" : "局部變數操作";
            if(opcode==101)return parameter==1 ? "保留欄位" : "要免疫的效果";
            if(opcode==12)return parameter==1 ? "傷害數值" : "傷害類型與模式";
            if(opcode==16)return parameter==1 ? "保留欄位" : "加速類型";
            if(opcode==206)return parameter==1 ? "提示文字索引" : "保留欄位";
            if(opcode==0)return parameter==1 ? "防禦等級數值" : "防禦等級模式";
            if(opcode==1)return parameter==1 ? "攻擊次數編碼" : "攻擊次數模式";
            if(opcode==18)return parameter==1 ? "生命值數值" : "生命值模式";
            if(opcode==310)return parameter==1 ? "保留欄位" : "時間停止免疫";
            if(BasicStats.ContainsKey(opcode))return parameter==1 ? BasicStats[opcode]+"數值" : "屬性調整模式";
            return parameter==1 ? "參數一" : "參數二";
        }

        internal static string ParameterHelp(ushort opcode,int parameter)
        {
            if(opcode==126 || opcode==176)
                return parameter==1 ? "依模式輸入加減值、直接設定值或百分比。" :
                    "選擇移速算法。0 加減，1 直接設定，2 百分比不疊加，5 百分比相乘。";
            if(opcode==142 || opcode==169 || opcode==240)
                return parameter==1 ? "這個欄位保留原值。" : "圖示只影響肖像上的標記。圖示編號依所選遊戲解讀。";
            if(opcode==309)return parameter==1 ? "對引用資源欄中填寫的角色局部變數設定數值或加減。" :
                "0 將局部變數設為參數一。1 將參數一加到變數。引用資源填變數名稱。";
            if(opcode==101)return parameter==1 ? "這個欄位保留原值。" : "從清單選擇要免疫的效果代碼。";
            if(opcode==12)return parameter==1 ? "輸入固定值或百分比。一般傷害也可另外使用傷害骰。" :
                "選擇傷害類型與處理模式，軟體會寫入合併後的編碼。";
            if(opcode==206)return parameter==1 ? "免疫時的文字索引。引用資源欄填法術代碼。" : "這個欄位保留原值。";
            if(opcode==1 && parameter==1)return "編碼 0 到 5 是整數，6 到 10 對應 0.5 到 4.5 次。百分比模式直接輸入百分比。";
            if(BasicStats.ContainsKey(opcode))return parameter==1 ? "數值依右側模式解讀。":
                "選擇加減、直接設定或百分比。保留選單之外的原始編碼也可。";
            return "可在「效果預覽」查看這個效果的參數填法。";
        }

        internal static EffectValueChoice[] ParameterChoices(string gameId,ushort opcode,int parameter)
        {
            if(parameter!=2)return Empty;
            switch(opcode)
            {
                case 0:return ArmorClassModes;
                case 1:return AttackModes;
                case 12:return DamageChoices;
                case 16:return HasteModes;
                case 18:return MaxHpModes;
                case 101:return EffectOpcodeCatalog.Choices(gameId)
                    .Select(item=>new EffectValueChoice(item.Code,item.Name)).ToArray();
                case 126:case 176:return MovementModes;
                case 142:case 169:case 240:return EffectOpcodeCatalog.PortraitIcons(gameId);
                case 309:return VariableModes;
                case 310:return ConditionToggle;
                case 44:return StatModes.Concat(new[]{new EffectValueChoice(3,"蠻力術")}).ToArray();
                case 15:return StatModes.Concat(new[]{new EffectValueChoice(3,"貓之優雅")}).ToArray();
                default:return BasicStats.ContainsKey(opcode) ? StatModes : Empty;
            }
        }

        private static string Number(long value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Signed(int value) { return value.ToString("+0;-0;0",CultureInfo.InvariantCulture); }

        internal static string Resource(byte[] effect)
        {
            return Encoding.ASCII.GetString(effect,0x14,8).Split('\0')[0].Trim();
        }

        internal static string Describe(string gameId,byte[] effect,bool includeRaw=true)
        {
            if(effect==null || effect.Length!=EquipmentEffects.RecordSize)return "無法讀取的效果";
            ushort opcode=(ushort)ItemBytes.U16(effect,0);
            int amount=BitConverter.ToInt32(effect,4);
            uint mode=ItemBytes.U32(effect,8);
            string resource=Resource(effect);
            var info=EffectOpcodeCatalog.Find(gameId,opcode);
            string name=info==null ? (includeRaw ? "未辨識效果 #"+opcode : "未辨識的特殊效果") : info.Name;
            switch(opcode)
            {
                case 126:case 176:
                    if(mode==0)return "移動速度："+Signed(amount);
                    if(mode==1)return "移動速度：設定為 "+Number(amount);
                    if(mode==2 || mode==5)return "移動速度：原速的 "+Number(amount)+"%（"+(mode==2?"不疊加":"相乘疊加")+"）";
                    break;
                case 142:case 169:case 240:
                    var icon=EffectOpcodeCatalog.PortraitIcons(gameId).FirstOrDefault(choice=>choice.Value==mode);
                    string action=opcode==142 ? "顯示" : opcode==169 ? "隱藏" : "移除";
                    return icon==null && !includeRaw ? action+"肖像圖示"
                        : action+"肖像圖示："+(icon==null ? "編號 "+Number(mode) : icon.Label);
                case 309:
                    string variable=resource.Length==0 ? "未指定名稱" : resource;
                    if(mode==0)return "角色局部變數 "+variable+"：設定為 "+Number(amount);
                    if(mode==1)return "角色局部變數 "+variable+"："+Signed(amount);
                    break;
                case 101:
                    var blocked=mode<=UInt16.MaxValue ? EffectOpcodeCatalog.Find(gameId,(int)mode) : null;
                    if(blocked==null)return includeRaw ? "免疫效果：#"+Number(mode) : "免疫特殊效果";
                    return "免疫效果："+blocked.Name+(includeRaw ? " #"+Number(mode) : "");
                case 139:case 267:
                    return includeRaw ? name+"（遊戲文字 #"+Number(unchecked((uint)amount))+"）" : name;
                case 144:case 145:case 279:
                    var choices=EffectParameterCatalog.Find(gameId,opcode,2,mode).Choices;
                    var option=choices.FirstOrDefault(choice=>choice.Value==mode);
                    if(option==null)return includeRaw ? name+"（類型 "+Number(mode)+"）" : name;
                    return (opcode==279 ? "恢復" : "停用")+option.Label+(opcode==145 ? "" : "按鈕");
                case 173:
                    return "毒素抗性："+Signed(amount)+"%";
                case 130:
                    int bless = amount & 0xff;
                    if (bless == 0) return "祝福：士氣 +5";
                    if (bless <= SByte.MaxValue)
                        return "祝福：命中 " + Signed(bless) + "、武器傷害 " + Signed(bless) + "、士氣 +5";
                    break;
                case 206:
                    return includeRaw && resource.Length!=0 && !resource.Any(Char.IsControl)
                        ? "免疫法術："+resource : "免疫指定法術";
                case 100:case 219:
                    string creature=EffectParameterCatalog.CreatureLabel(opcode,mode,unchecked((uint)amount));
                    if(creature==null && includeRaw)
                    {
                        string table=EffectParameterCatalog.CreatureIdsFile(opcode,mode) ?? "分類 "+Number(mode);
                        creature=table+" #"+Number(unchecked((uint)amount));
                    }
                    if(creature==null)return opcode==100 ? "防止特定生物鎖定" : "對特定生物的防禦等級及豁免 +2";
                    return opcode==100 ? creature+"無法以受術者為目標" : "對抗"+creature+"時，防禦等級及豁免 +2";
                case 16:
                    var haste=HasteModes.FirstOrDefault(choice=>choice.Value==mode);
                    if(haste!=null)return haste.Label;
                    break;
                case 1:
                    if(mode==2)return "每回合攻擊次數：編碼縮放為原值的 "+Number(amount)+"%";
                    if(amount>=-10 && amount<=10 && mode<=3)
                    {
                        decimal attacks=EffectParameterCatalog.Attacks(amount);
                        if(mode==0)return "每回合攻擊次數："+attacks.ToString("+0.##;-0.##;0",CultureInfo.InvariantCulture);
                        return "每回合攻擊次數："+(mode==3?"最終值 ":"設定為 ")+attacks.ToString(CultureInfo.InvariantCulture);
                    }
                    break;
                case 310:
                    return mode==0 ? "關閉時間停止免疫" : "免疫時間停止";
            }

            var preset=EquipmentEffectOptions.Read(effect);
            if(preset!=null)return preset.Label+"："+preset.FormatAmount(preset.ReadAmount(effect));
            string statDescription=EffectParameterCatalog.DescribeStat(opcode,amount,mode);
            if(statDescription!=null)return statDescription;
            if(opcode==0)
            {
                switch(mode)
                {
                    case 0:return "防禦等級加值："+Signed(amount);
                    case 1:return "對鈍擊的防禦加值："+Signed(amount);
                    case 2:return "對投射的防禦加值："+Signed(amount);
                    case 4:return "對穿刺的防禦加值："+Signed(amount);
                    case 8:return "對揮砍的防禦加值："+Signed(amount);
                    case 16:return "基礎防禦等級："+Number(amount);
                }
            }
            if(opcode==12)
            {
                var damage=DamageChoices.FirstOrDefault(choice=>choice.Value==mode);
                if(damage!=null)
                {
                    uint dice=ItemBytes.U32(effect,0x1c), sides=ItemBytes.U32(effect,0x20);
                    uint operation=mode&0xffffu;
                    string value=operation==0 && dice>0 && sides>0 ? Number(dice)+"d"+Number(sides)+(amount==0?"":Signed(amount))
                        : Number(amount)+(operation>=2?"%":"");
                    return damage.Label+"："+value;
                }
            }
            string stat;
            if(BasicStats.TryGetValue(opcode,out stat))
            {
                if(mode==0)return stat+"："+Signed(amount);
                if(mode==1)return stat+"：設定為 "+Number(amount);
                if(mode==2)return stat+"：原值的 "+Number(amount)+"%";
                if(mode==3 && opcode==44)return "蠻力術（力量）";
                if(mode==3 && opcode==15)return "貓之優雅（敏捷）";
            }
            if(!includeRaw)return name;
            string[] fields={
                amount==0 ? null : "參數一 "+Number(amount),
                mode==0 ? null : "參數二 "+Number(mode),
                resource.Length==0 || resource.Any(Char.IsControl) ? null : "資源 "+resource};
            string detail=String.Join("，",fields.Where(field=>field!=null));
            return detail.Length==0 ? name : name+"（"+detail+"）";
        }
    }
}
