namespace ThreeRealms
{
    // Edges are curated by exact script IDs. Shared quest keys alone do not establish a relationship.
    internal sealed class NpcRelation
    {
        internal const string Player="@PLAYER", Romance="戀愛", Conflict="衝突", Bond="同行";
        internal readonly string Left,Right,Kind,Note,EnglishNote;
        internal readonly string[] Keys;
        internal readonly string Evidence;

        internal NpcRelation(string a,string b,string kind,string keys,string note,string englishNote=null,string evidence=null)
        {
            Left=a;
            Right=b;
            Kind=kind;
            Keys=keys.Split(' ');
            Note=note;
            EnglishNote=englishNote;
            Evidence=evidence;
        }
        internal string Other(string id) { return Left==id ? Right : Right==id ? Left : null; }
        static NpcRelation Love(string id,string keys,string note)
        {
            return new NpcRelation(Player,id,Romance,keys,note);
        }
        static NpcRelation Siege(string id,bool check,string earlier="")
        {
            string key="BD_"+id+"_ROMANCE";
            return Love(id,key+"ACTIVE"+(check ? " "+key+"CHECK" : "")+earlier,
                "龍矛的戀愛話題與一代本篇分開記錄。資格判斷與玩家回應需分開核對，不能據此保證結局。");
        }
        static NpcRelation Amn(string id,string keys)
        {
            return Love(id,id+"ROMANCEACTIVE "+keys,
                "以二代戀愛狀態為主。資格、重逢與話題各有用途，對話進度不能代替關係狀態。");
        }
        static NpcRelation Clash(string a,string b,string keys,string note)
        {
            return new NpcRelation(a,b,Conflict,keys,note);
        }
        static NpcRelation Keldorn(string rival)
        {
            return Clash("KELDORN",rival,rival+"KELDORNFIGHT",
                "1 是交戰分支，2 是衝突結算。雙方腳本都能寫 2，死亡或無法偵測對方都可能符合條件。單憑 2 無法判定誰死亡或誰勝出。");
        }
        static readonly NpcRelation[] Coast={
            Siege("CORWIN",false), Siege("DORN",false), Siege("GLINT",true), Siege("NEERA",true," NEERA_ROMANCE"),
            Siege("RASAAD",true," RASAAD_ROMANCE"), Siege("SAFANA",true), Siege("VICONIA",false), Siege("VOGHILN",true),
            Clash("KIVAN","VICONIA","KIVANFIGHT","齊馮威脅維康妮亞後，腳本另查是否相見。0 也可能是衝突已清除。"),
            Clash("TIAX","QUAYLE","TIAXFIGHT","提亞斯威脅奎里後另查隊伍及攻擊條件。0 無法分辨未發生或已清除。"),
            Clash("KAGAIN","YESLICK","YESLICKFIGHT","凱根與亞斯力克翻臉後仍要查同場和隊伍條件。0 也可能是衝突已清除。"),
            Clash("YESLICK","DORN","YESLIKENOTDORN","亞斯力克反對多恩同行。2 表示選擇留下多恩，不代表交戰結算。"),
            Clash("SHARTEEL","ELDOTH","ELDOTHFIGHT","莎兒－蒂爾威脅亞多士。雙方都能清除標記，0 無法分辨未交戰或已清除。"),
            Clash("DORN","SHARTEEL","DORN_SHARTEEL_FIGHT","兩人的決鬥與初遇單挑分開。5 有兩個來源，請對照各自的回話。"),
            Clash("DORN","KRYLL","KRYLL_CONV KRYLLDEAD","多恩的談話與克瑞爾戰後旗標各自記錄。另查克瑞爾的死亡計數。"),
            Clash("RASAAD","RSGAMAZ","GAMAZ_DEFEATED","1 只表示加麥茲倒地。拉薩德的對話及地區腳本都可寫 2，死亡需另查。"),
            Clash("DYNAHEIR","EDWIN","EDWINFIGHT EDWINFIGHT2 BEENINPARTYTOGETHER HANDLE_IT_YOURSELVES EDWINABANDONED",
                "同隊、威脅、交由兩人處理和交戰階段各自記錄。明斯克也可能介入。"),
            new NpcRelation("MINSC","DYNAHEIR",Bond,"MINSC_WITH_DYNAHEIR","救援後可有同行連動。離隊或敵對分支也能記 1，實際去留還要核對隊伍與場景。")
        };
        static readonly NpcRelation[] AmnAndThrone={
            Amn("AERIE","AERIEMATCH AERIEVAMPIRE"), Amn("JAHEIRA","JAHEIRAMATCH JAHEIRAVAMPIRE"),
            Amn("VICONIA","VICONIAMATCH VICONIAVAMPIRE"), Amn("ANOMEN","ANOMENMATCH ANOMENVAMPIRE"),
            Amn("DORN","DORNLOVETALKS DORN_ROMANCE_2"),
            Amn("NEERA","NEERALOVETALKS OHN_BGEEROMANCE NEERA_ROMANCE"),
            Amn("RASAAD","RASAADLOVETALKS OHR_BGEEROMANCE RASAAD_ROMANCE"),
            Amn("HEXXAT","HEXXATLOVETALKS HEXXATTOBLOVETALKS"),
            new NpcRelation("AERIE","HAERDALIS",Romance,"HAERDALISROMANCEACTIVE",
                "這是海爾達利與艾黎的感情線。主角與艾黎的關係另有紀錄，不能代替這條線。"),
            Keldorn("VICONIA"), Keldorn("EDWIN"), Keldorn("ANOMEN"),
            Clash("MINSC","EDWIN","EDWINMINSCFIGHT","雙方都可結算衝突。死亡或無法偵測對方都可能符合，不能據此判定勝負。"),
            Clash("ANOMEN","COR","ANOMENCOR","查阿諾門落選後尋找寇爾的分支。受封後尋找塞爾克另有紀錄。"),
            Clash("ANOMEN","SAERK","ANOMENSAERK","受封後追尋塞爾克。與落選後尋找寇爾的分支分開判讀。"),
            Clash("MAZZY","GORF","GORFMAZZYTALK1 GORFPLOTON GORFDRUGGED MAZZYWONFIGHT GORFWONFIGHT",
                "競技場決鬥分別記錄談話、下藥和雙方勝出，不能從單方未勝推斷另一方勝出。"),
            new NpcRelation("MINSC","AERIE",Bond,"MINSCWITCH","明斯克與艾黎的守護約定，與戀愛狀態分開。")
        };
        internal static NpcRelation[] For(string game)
        {
            return game=="BGEE" ? Coast : game=="BG2EE" ? AmnAndThrone : game=="IWDEE" ? IwdRelations.All : new NpcRelation[0];
        }
    }
}
