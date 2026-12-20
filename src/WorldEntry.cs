using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ThreeRealms
{
    // The installation's AR0602 and BDSODIMP scripts check items separately from VARIMPRT.2DA.
    internal sealed class ImportItem
    {
        internal readonly string Name, Code, Variable, Followup;
        ImportItem(string code, string name, string variable, string followup = null)
        {
            Code = code;
            Name = name;
            Variable = variable;
            Followup = followup;
        }

        internal string Route
        {
            get
            {
                return "BDSODIMP 開場檢查 BD_HAVE_SOD = 1、個別標記為 0 且隊伍持有這件物品，符合時將標記設為 1。" +
                    Followup + " 在前置及標記皆為 1 等條件符合時，將標記設為 2。" +
                    (Followup=="EDWIN.BCS" ? "艾德溫另有換袍條件。" : "") + "不代表已領取物品。";
            }
        }
        internal static bool Processed(string name,int? value)
        {
            return value==2 && Rules.Any(i=>i.Followup!=null &&
                String.Equals(i.Variable,name,StringComparison.OrdinalIgnoreCase));
        }
        internal static readonly ImportItem[] Rules = {
            new ImportItem("CHAN06","秘銀鎖子甲 +4","BG1DRIZZTITEM"),
            new ImportItem("SW1H15","冰亡 +3","BG1DRIZZTITEM"),
            new ImportItem("SW1H16","閃光 +3","BG1DRIZZTITEM"),
            new ImportItem("MISC47","黃金泡褲","BG1PANTALOONS"),
            new ImportItem("BDSW1H06","虛空之劍 +3","BD_SOD_IMPORT_01","AR0808.BCS"),
            new ImportItem("BDHAMM02","虛空之錘 +3","BD_SOD_IMPORT_02","AR0808.BCS"),
            new ImportItem("BDROBE05","烈焰紅袍","BD_SOD_IMPORT_03","EDWIN.BCS"),
            new ImportItem("BDBELT02","靈巧之刃腰帶","BD_SOD_IMPORT_04","AR2200.BCS"),
            new ImportItem("BDAMUL02","射手之眼","BD_SOD_IMPORT_05","AR2402.BCS"),
            new ImportItem("BDHELM09","杜馬松之盔","BD_SOD_IMPORT_06","AR0701.BCS"),
            new ImportItem("BDHELM11","詩人之帽","BD_SOD_IMPORT_07","AR0516.BCS"),
            new ImportItem("BDDART01","嚙咬者 +2","BD_SOD_IMPORT_08","AR0700.BCS"),
            new ImportItem("BDBRD03","糾結的琴弦","BD_SOD_IMPORT_09","AR0500.BCS"),
            new ImportItem("BDSHLD01","焰拳盾牌 +2","BD_SOD_IMPORT_10","AR0400.BCS"),
            new ImportItem("BDSW2H01","龍刃 +3","BD_SOD_IMPORT_11","AR1202.BCS")
        };
    }

    // One row can be present in either save, or known only from the game resources.
    internal sealed class WorldEntry
    {
        internal const string All = "所有變數", Starred = "我的收藏", Pending = "修改紀錄", Differences = "存檔差異";
        const string World = "世界與章節", People = "NPC 與生死", Tasks = "任務進度", Allies = "同伴與關係",
            Romance = "戀愛與感情", Places = "地區與事件", Factions = "勢力與陣營", Legacy = "跨代相關", Other = "其他";
        internal static readonly string[] Categories = { All, Starred, Pending, Differences, World, People, Tasks, Allies, Romance, Places, Factions, Legacy, Other };
        const string Death = "SPRITE_IS_DEAD";
        internal static readonly string[] LegacyNames = { "NEERA_ROMANCE", "DORN_ROMANCE_2", "RASAAD_ROMANCE", "BD_HAVE_SOD" };
        internal readonly string Name;
        internal readonly GlobalVariable Local, Compared;
        // A live guide can show a newer saved revision alongside the editor's original draft.
        readonly GlobalVariable saved;
        internal string Caption, Detail, Category;
        internal bool CrossGame;
        internal bool Changed { get { return Local != null && Local.Changed; } }
        internal int? Value { get { return Local == null ? null : Local.Value; } }
        internal int? Original { get { return saved==null || (saved!=Local && saved.ReadOnlyReason!=null) ? null : saved.Original; } }
        internal int? OtherValue { get { return Compared == null ? null : Compared.Value; } }
        internal bool Comparable { get { return CanCompare(Local,Compared); } }
        internal static bool CanCompare(GlobalVariable left,GlobalVariable right)
        {
            return (left == null || left.ReadOnlyReason == null) && (right == null || right.ReadOnlyReason == null);
        }
        // Always surface ambiguous rows in the comparison instead of asserting equality.
        internal bool Differs { get { return Different(Local,Compared); } }
        internal static bool Different(GlobalVariable left,GlobalVariable right)
        {
            return !CanCompare(left,right) || (left == null ? null : left.Value) != (right == null ? null : right.Value);
        }
        internal string OriginalText { get { return saved != null && saved.ReadOnlyReason != null ? "無法判讀" : Format(Original); } }
        internal string ValueText { get { return Local != null && Local.ReadOnlyReason != null ? "無法判讀" :
            Changed && !Value.HasValue ? "待刪除" : Format(Value); } }
        internal string ComparisonText { get { return Compared != null && Compared.ReadOnlyReason != null ? "無法判讀" : Format(OtherValue); } }
        internal static string Format(int? value)
        {
            return value.HasValue ? value.Value.ToString(CultureInfo.InvariantCulture) : "未記錄";
        }
        internal bool Matches(string query,string captionQuery = null)
        {
            return Name.IndexOf(query,StringComparison.OrdinalIgnoreCase) >= 0 ||
                Caption.IndexOf(captionQuery ?? StoryCatalog.Query(query),StringComparison.OrdinalIgnoreCase) >= 0;
        }

        internal WorldEntry(string name, GlobalVariable local, GlobalVariable compared, bool baldursGate, ResourceCatalog catalog)
            : this(name,local,compared,baldursGate,catalog,null) {}

        internal WorldEntry(string name, GlobalVariable local, GlobalVariable compared, bool baldursGate, ResourceCatalog catalog,
            GlobalVariables latest)
        {
            Name = name;
            Local = local;
            saved = latest==null ? local : latest.Find(name);
            Compared = compared;
            string key = name.ToUpperInvariant();
            if (key.StartsWith(Death,StringComparison.Ordinal) && key.Length > Death.Length)
            {
                string script = key.Substring(Death.Length);
                string[] names = catalog == null ? new string[0] : catalog.CreatureNames(script);
                string who = names.Length == 0 ? (baldursGate && script == "DRIZZT" ? "崔斯特" : script) : StoryCatalog.Traditional(String.Join("／",names));
                Category = People;
                Caption = who + "・死亡計數";
                Detail = "腳本代號 " + script + "。" + (names.Length > 1 ? "多個名稱共用代號。" : "") +
                    "計數無法判定擊殺者或現在是否存活，調成 0 也不會復活角色。" +
                    (baldursGate && script == "DRIZZT" ? "二代重逢請看「跨代繼承」。" : "");
                return;
            }
            if (key == "CHAPTER") { Describe(World,"目前章節","只調整章節值。任務、日誌、場景和前置事件不會一併完成。"); return; }
            if (key == "DREAM") { Describe(World,"夢境紀錄","可能包含負數。夢境的實際觸發還要配合遊戲腳本。"); return; }
            if (key == "GAMEDIFFICULTY") { Describe(World,"難度紀錄","此處是存檔中的腳本變數，遊戲設定與腳本可能重設它。"); return; }
            if (baldursGate)
            {
                if (key.StartsWith("BD_SOD_IMPORT_",StringComparison.Ordinal))
                {
                    var item = ImportItem.Rules.FirstOrDefault(r => r.Variable == key);
                    if (item != null)
                    {
                        Describe(Legacy,item.Name + "・" + item.Code,
                            "二代 BDSODIMP 檢查 BD_HAVE_SOD、這個標記與物品 " + item.Code + "。標記無法證明已領取物品。");
                        return;
                    }
                }
                int index = Array.IndexOf(LegacyNames,key);
                if (index >= 0)
                {
                    CrossGame = true;
                    Describe(index == 3 ? Legacy : Romance, new[] { "涅拉・戀愛紀錄", "多恩・戀愛紀錄", "拉薩德・戀愛紀錄", "龍矛圍城紀錄" }[index],
                        "列於原版二代 VARIMPRT.2DA。可在二代「跨代繼承」選擇帶入。單一數值不足以判定完整劇情。");
                    return;
                }
                switch (key)
                {
                    case "BG1DRIZZTITEM": Describe(Legacy,"崔斯特・重逢條件","二代重逢對話會檢查 0 或 1。開場腳本可能依裝備改為 1。與死亡計數分開。"); return;
                    case "BG1PANTALOONS": Describe(Legacy,"黃金泡褲・開場標記","二代開場另檢查 MISC47。修改標記無法保證重新發放物品。"); return;
                    case "HELPDRIZZT": Describe(People,"崔斯特・協助紀錄","一代遭遇相關值，須與其他事件條件合併判斷。"); return;
                    case "DRIZZTFIGHT": Describe(People,"崔斯特・戰鬥紀錄","一代戰鬥相關值。無法單憑此值推斷死亡或擊殺者。"); return;
                    case "DRIZZTGNOLLS": Describe(People,"崔斯特・豺狼人遭遇","一代遭遇相關的計數，請對照事件前後的存檔。"); return;
                    case "BD_CHAPTER_SAVE": Describe(World,"章節存檔紀錄","與 CHAPTER 分開。數值可能在遊戲存檔時變動。"); return;
                    case "BD_STORY_MODE": Describe(World,"故事模式紀錄","腳本使用的模式紀錄，遊戲設定可能覆寫。"); return;
                    case "BD_NIGHTMARE_MODE": Describe(World,"夢魘模式紀錄","腳本使用的模式紀錄，遊戲設定可能覆寫。"); return;
                }
            }
            string category = Other;
            if (key.Contains("ROMANCE") || key.Contains("LOVETALK") || key.EndsWith("MATCH",StringComparison.Ordinal)) category = Romance;
            else if (key.Contains("JOINED") || key.Contains("PARTY") || key.Contains("KICKED")) category = Allies;
            else if (key.Contains("FACTION") || key.Contains("GUILD") || key.Contains("IRONTHRONE")) category = Factions;
            else if (key.Contains("VISITED") || key.Contains("DOOR") || key.Contains("AREA")) category = Places;
            else if (key.Contains("QUEST") || key.StartsWith("HELP",StringComparison.Ordinal)) category = Tasks;
            else if (key.Contains("DEAD") || key.Contains("HOSTILE") || key.StartsWith("SPOKE",StringComparison.Ordinal) ||
                     key.StartsWith("MET",StringComparison.Ordinal) || key.StartsWith("KILL",StringComparison.Ordinal)) category = People;
            Describe(category, category == Other ? "未分類" : category + "（推測）",
                (category == Other ? "目前沒有中文對照。" : "依變數名稱初步分類。") +
                "請對照存檔或查看引用。數字可能代表階段、次數或時間，不能一律視為開關。");
        }
        // These counters are compared to one another. Their script increments are not fixed stages.
        internal void DescribeSecondGameCounter()
        {
            string key=Name.ToUpperInvariant();
            if (key=="MINDTESTGOOD" || key=="MINDTESTBAD")
                Describe(Tasks,"法術要塞・心智試煉"+(key=="MINDTESTGOOD" ? "正面" : "負面")+"評價次數",
                    "ELEARB11.DLG 比較正負評價。正面次數較多時直接放行，同分或負面較多時另有奪心魔戰鬥。改值不會重播對話。");
            else if (key=="OHB_HERO" || key=="OHB_VILLAIN")
                Describe(Factions,"黑坑競技場・"+(key=="OHB_HERO" ? "英雄" : "反派")+"聲望",
                    "《黑坑 2》OHBVIC01.BCS 比較反派與英雄聲望，取較高分調整勝利獎品的機率門檻。改值不會直接取得物品。");
        }

        void Describe(string category, string caption, string detail)
        {
            Category = category;
            Caption = caption;
            Detail = detail;
        }
    }
}
