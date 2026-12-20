namespace ThreeRealms
{
    internal sealed partial class UiLanguage
    {
        static void AddEffectGuide180To269()
        {
            captions.Add("目標嘗試使用指定物品時會被阻止，並顯示設定的提示文字。","Blocks the target from using the specified item and displays the configured message when they try.");
            captions.Add("填嘗試使用物品時應顯示的遊戲文字編號（dialog.tlk）。","Enter the game string reference from dialog.tlk to display when the target tries to use the item.");
            captions.Add("在「引用資源」填要禁用的 ITM 代碼。","In Resource, enter the ITM code for the item to disable.");

            captions.Add("按物品類別封鎖目標的裝備或使用操作，讓同類物品均受這項限制。","Blocks the target from equipping or using every item in the specified category.");
            captions.Add("填 ITEMCAT.IDS／ITEMTYPE.2DA 的物品類別編號，例如 15 為弓。","Enter an item category number from ITEMCAT.IDS or ITEMTYPE.2DA. For example, 15 means bows.");
            captions.Add("0 禁止裝備，1 禁止使用。","0 blocks equipping, 1 blocks use.");
            captions.Add("需要顯示提示時，在進階的「特殊欄位」填描述文字編號。","To display a message, enter its string reference in the advanced Special field.");

            captions.Add("設計用於穿戴指定物品時才套用外部效果，但裝備槽判斷有已知錯誤，可能在未穿戴時仍套用效果。","Intended to apply an external effect only while the specified item is equipped. A known equipment-slot bug can apply the effect even when the item is unequipped.");
            captions.Add("須使用外部 EFF V2：第一資源指定 ITM，第二資源指定 EFF。引擎的裝備槽判斷有已知錯誤，不宜當作可靠的穿戴條件。","Requires an external EFF V2. The first resource specifies an ITM and the second specifies an EFF. The engine's equipment-slot check has a known bug, which makes it unreliable as an equipment condition.");

            captions.Add("目標裝備所指定類別的物品時，套用引用的外部效果。","Applies the referenced external effect when the target equips an item in the specified category.");
            captions.Add("填要偵測的裝備類別編號（ITEMCAT.IDS／ITEMTYPE.2DA）。","Enter the equipment category to detect from ITEMCAT.IDS or ITEMTYPE.2DA.");
            captions.Add("在「引用資源」填 EFF 代碼。遊戲會把彈藥槽中未選用的彈藥也算作已裝備。","In Resource, enter the EFF code. The game also treats unused ammunition in ammunition slots as equipped.");

            captions.Add("決定生物處於不可站立地形時，是否會被引擎移到可站立位置。","Determines whether the engine moves the creature to a valid position when it occupies impassable terrain.");
            captions.Add("0 從不可站立的位置移開，1 以上允許停留在該處。","0 moves the creature off impassable terrain. A value of 1 or more allows it to remain there.");

            captions.Add("符合指定分類的生物被束縛、無法移動，且 AI 腳本停止運作。","Holds matching creatures in place and stops their AI scripts.");
            captions.Add("填參數二所選 IDS 表的生物分類值。例如表 8 配值 3，表示邪惡陣營。","Enter a creature classification value from the IDS table selected in Parameter 2. For example, table 8 with value 3 means evil alignment.");
            captions.Add("2 敵我（EA）、3 大類（GENERAL）、4 種族（RACE）、5 職業（CLASS）、6 特定身分（SPECIFIC）、7 性別（GENDER）、8 陣營（ALIGN）、9 職業專精（KIT）。","2 allegiance (EA), 3 general category (GENERAL), 4 race (RACE), 5 class (CLASS), 6 specific identity (SPECIFIC), 7 gender (GENDER), 8 alignment (ALIGN), 9 kit (KIT).");
            captions.Add("符合分類才會被束縛。","Only creatures matching the classification are held.");

            captions.Add("把生物送往引用的區域，依條件延後顯示並設定抵達時的朝向。","Moves the creature to the referenced area, can delay its appearance and sets its orientation on arrival.");
            captions.Add("填生物抵達後的等待量，每 30 單位為 1 秒。0 立即進入。","Enter the wait after arrival. 30 units equal one second. 0 enters immediately.");
            captions.Add("填遊戲的朝向編號（DIR.IDS，0 南、4 西、8 北、12 東）。","Enter a direction from DIR.IDS. 0 south, 4 west, 8 north, 12 east.");
            captions.Add("引用資源填目的地 ARE 代碼。全域生物或已在同區的目標會略過等待；等待期間存檔可能造成異常。","In Resource, enter the destination ARE code. Global creatures and targets already in the destination area skip the wait. Saving during the wait may cause unexpected behavior.");

            captions.Add("把一筆生物局部變數保存為 CRE 或外部效果記錄，載入時把數值寫回變數。","Stores a creature's local variable in a CRE or external effect record and writes the value back to the variable on load.");
            captions.Add("填要存入生物區域變數的整數。","Enter the integer to store in the creature's local variable.");
            captions.Add("這是 CRE／外部 EFF 的變數保存格式。物品內嵌效果可使用 #309 設定區域變數。","This is the format for storing variables in CRE files and external EFF effects. Embedded item effects can use #309 to set local variables.");

            captions.Add("啟用後，目標可以在同一回合再次開始施法，略過前次施法造成的等待。","When enabled, the target can start casting another spell in the same round without waiting after the previous spell.");
            captions.Add("0 停用，通常填 1 啟用，取消施法後等待一回合才能再次施法的限制。","0 disables the effect. Normally, use 1 to remove the one-round wait before recasting.");
            captions.Add("此效果調整法術施放間隔，物品使用間隔另行計算。","This effect changes the interval between spells. The interval between item uses is tracked separately.");

            captions.Add("縮短或延長施法動作，亦可把所有法術或太慢的法術調整到指定的施法時間。","Shortens or lengthens casting time. It can also set all spells, or only slower spells, to the specified casting time.");
            captions.Add("填施法時間的調整量或設定值。每 1 點為十分之一回合。模式 0 時正數加快，負數減慢。","Enter a casting time adjustment or fixed value. Each point is one tenth of a round. In mode 0, positive values speed up casting and negative values slow it down.");
            captions.Add("0 加減施法時間，1 設為固定施法時間，2 只將較久的施法時間壓到參數一。","0 adjusts casting time, 1 sets a fixed casting time, 2 caps longer casting times at Parameter 1.");

            captions.Add("調整武器攻擊在當回合內的出手時間，速度係數越低，出手越早。","Changes when a weapon attack occurs during the round. A lower speed factor means the attack happens sooner.");
            captions.Add("填武器速度加值。正數讓武器較快，速度係數最低 0、最高 10。","Enter the weapon speed bonus. Positive values make the weapon faster. Speed factor ranges from 0 to 10.");
            captions.Add("多個同類效果不累加，後套用的數值會覆蓋先前數值。","Multiple effects of this type do not stack. The last effect applied replaces the earlier value.");

            captions.Add("以調整後的施法者等級計算指定類別法術的效果，會影響使用等級成長的傷害或時效。","Calculates spells of the specified category using the adjusted caster level, affecting damage or duration that scales with level.");
            captions.Add("填施法者等級加值，可用負數降低。","Enter a caster level bonus. Use a negative value to lower the level.");
            captions.Add("0 法師類法術，1 牧師類法術。","0 arcane spells, 1 priest spells.");

            captions.Add("按照陣營召喚魔寵並建立與召喚者的生命值連結。","Summons a familiar based on alignment and links its HP to the summoner.");
            captions.Add("魔寵種類由主角陣營及 FAMILIAR.2DA 決定。","The protagonist's alignment and FAMILIAR.2DA determine the familiar.");

            captions.Add("讓目標的腳本可以攻擊隱形生物，也讓其法術可以直接指定強化隱形的生物。","Lets the target's scripts attack invisible creatures and lets its spells directly target creatures with Improved Invisibility.");
            captions.Add("0 關閉，通常填 1 啟用。啟用後腳本可選取隱形對象，法術也可直接指向強化隱形者。","0 disables the effect. Normally, use 1 to let scripts select invisible creatures and spells directly target creatures with Improved Invisibility.");

            captions.Add("對話造成遊戲暫停時，帶有此效果的生物仍可行動。","Creatures with this effect can still act while dialogue pauses the game.");
            captions.Add("0 關閉，通常填 1 啟用，讓生物在對話暫停時仍能繼續行動。","0 disables the effect. Normally, use 1 to let creatures continue acting while dialogue pauses the game.");

            captions.Add("魔寵死亡時對主人觸發生命值損失及體質降低。","When the familiar dies, its master loses HP and Constitution.");
            captions.Add("填魔寵死亡後給主人的最大生命值修正，通常是魔寵最大生命值的一半取負數。","Enter the adjustment to the master's maximum HP when the familiar dies. This is usually half the familiar's maximum HP as a negative value.");
            captions.Add("通常由 #192 建立並指定主人。須選「立即永久（死亡後保留）」才可在死亡時觸發。","Normally created by #192, which assigns the master. Select Permanent after death for the effect to trigger on death.");

            captions.Add("魔寵的記錄存在時，引擎封鎖再召喚魔寵的動作。","While the familiar record exists, the engine blocks summoning another familiar.");
            captions.Add("原版由召喚魔寵流程加上。需用「立即永久（死亡後保留）」，存在時會封鎖再召喚一隻魔寵。","Added by the original game's familiar summoning process. Use Permanent after death. While present, it blocks summoning another familiar.");

            captions.Add("由指定投射物命中的效果會反彈回施放者，範圍效果要比對爆發或子投射物。","Reflects effects from the specified projectile back to the caster. For area effects, match the explosion or secondary projectile.");
            captions.Add("填 PROJECTL.IDS 投射物編號。範圍法術要比對實際命中的爆發或子投射物。","Enter a projectile number from PROJECTL.IDS. For area spells, match the explosion or secondary projectile that actually hits.");

            captions.Add("把符合指定效果代碼的來襲效果反彈回來源。","Reflects incoming effects of the specified opcode back to their source.");
            captions.Add("填要反射的效果代碼，例如填 12 代表傷害效果。","Enter the opcode to reflect. For example, 12 means damage.");
            captions.Add("同一效果在兩個生物間互相反射可能造成遊戲崩潰。","An effect bouncing back and forth between two creatures can crash the game.");

            captions.Add("來襲效果的威力與指定級別相同時，該效果會被反彈回施放者。","Reflects an incoming effect to the caster when its power matches the specified level.");
            captions.Add("填要比對的效力級別 0 至 9，比對來襲效果的威力欄位。","Enter a power level from 0 to 9 to match against the incoming effect's Power field.");

            captions.Add("反射符合指定效力級別的來襲效果，並消耗防護剩餘的效力點數。","Reflects incoming effects of the specified power and uses some of the protection's remaining power points.");
            captions.Add("填可抵擋的總效力點數。效果生效時按命中法術的效力級別扣點。","Enter the total power points to block. When the protection triggers, the incoming spell's power is subtracted from the pool.");
            captions.Add("可選填效果耗盡時施放的 SPL 代碼。","Optionally enter the SPL code to cast when the protection is depleted.");

            captions.Add("吸收符合指定效力級別的來襲效果，並消耗防護剩餘的效力點數。","Absorbs incoming effects of the specified power and uses some of the protection's remaining power points.");

            captions.Add("依來襲法術的學派判斷是否將效果反彈回施放者。","Uses the incoming spell's school to determine whether to reflect its effects to the caster.");
            captions.Add("填 MSCHOOL.2DA 學派編號。0 無、1 防護、2 咒法、3 預言、4 附魔、5 幻術、6 塑能、7 死靈、8 變化、9 通才、10 狂野魔法。","Enter a school number from MSCHOOL.2DA. 0 none, 1 abjuration, 2 conjuration, 3 divination, 4 enchantment, 5 illusion, 6 invocation, 7 necromancy, 8 alteration, 9 generalist, 10 wild magic.");

            captions.Add("依來襲效果的次要類型判斷是否反彈回施放者，類型 4 的魔法攻擊有例外。","Uses the incoming effect's secondary type to determine whether to reflect it to the caster. Type 4 magic attacks are an exception.");
            captions.Add("填 MSECTYPE.2DA 次要類型。0 無、1 法術防護、2 特定防護、3 幻術防護、4 魔法攻擊、5 預言攻擊、6 咒法、7 戰鬥防護、8 意外術、9 戰場、10 傷害、11 妨礙、12 組合、13 非戰鬥。","Enter a secondary type from MSECTYPE.2DA. 0 none, 1 spell protections, 2 specific protections, 3 illusionary protections, 4 magic attack, 5 divination attack, 6 conjuration, 7 combat protections, 8 contingency, 9 battlefield, 10 damage, 11 disabling, 12 combination, 13 noncombat.");
            captions.Add("類型 4 的魔法攻擊可穿過此反射。","Type 4 magic attacks can bypass this reflection.");

            captions.Add("依來襲法術的學派阻擋效果，符合條件的效果不會作用在目標身上。","Blocks effects according to the incoming spell's school. Matching effects do not apply to the target.");

            captions.Add("依來襲效果的次要類型阻擋效果，類型 4 的魔法攻擊有例外。","Blocks effects according to their secondary type. Type 4 magic attacks are an exception.");
            captions.Add("類型 4 的魔法攻擊可穿過此防護。","Type 4 magic attacks can bypass this protection.");

            captions.Add("阻擋指定法術作用於目標，免疫時可選擇顯示對應的提示。","Blocks the specified spell and can show a message when immunity triggers.");
            captions.Add("選免疫提示。加強版 2.6 起，0xF00074（15728756）顯示避開，0xF00080（15728768）顯示免疫，−1 不顯示。","Choose the immunity message. In Enhanced Edition 2.6 or later, 0xF00074 (15728756) displays the avoidance message, 0xF00080 (15728768) displays the immunity message and −1 displays no message.");
            captions.Add("用「免疫法術」旁的「選擇…」依名稱搜尋，也可填原有 SPL 代碼。參數一只決定成功抵擋時的提示。","Use Choose… beside Spell immunity to search by name, or enter the existing SPL code. Parameter 1 controls only the message shown when the spell is successfully blocked.");

            captions.Add("指定法術命中時，符合條件的效果會反射回施放者。","When the specified spell hits, matching effects are reflected to the caster.");
            captions.Add("「引用資源」填要反射的 SPL 代碼。","In Resource, enter the SPL code to reflect.");

            captions.Add("設定生命值地板，通常傷害扣到門檻時就會停住。部分間接致死效果仍能殺死目標。","Sets a minimum HP floor. Damage usually stops reducing HP at the threshold. Some indirect death effects can still kill the target.");
            captions.Add("填生命值下限。例如填 1，通常可在剩下 1 點生命值時停止扣血。","Enter the minimum HP. For example, 1 usually prevents damage from reducing HP below 1.");
            captions.Add("較大的特殊編碼會鎖定生命值或造成異常。一般下限請使用 0 至 32767。","Larger special codes may lock HP or cause unexpected behavior. Use 0 to 32767 for ordinary HP floors.");

            captions.Add("目標目前生命值少於 60 時會立即死亡。","The target dies immediately if its current HP is below 60.");
            captions.Add("目前生命低於 60 時生效。門檻固定。","Triggers below 60 current HP. The threshold is fixed.");

            captions.Add("目標目前生命值少於 90 時會暈眩，剩餘生命越少，可能暈眩越久。","Stuns a target with less than 90 current HP. Lower remaining HP can cause a longer stun.");
            captions.Add("目前生命低於 90 時生效，暈眩回合數取決於剩餘生命值。","Triggers below 90 current HP. The number of rounds the target is stunned depends on remaining HP.");

            captions.Add("目標被移出目前場景，其原有效果多數暫停，直到有人解除禁錮。","Removes the target from the current scene and suspends most of its existing effects until it is freed from Imprisonment.");
            captions.Add("禁錮會把生物移出場景，通常由 #212 解除。","Imprisonment removes the creature from the scene. It is usually reversed by #212.");

            captions.Add("讓被禁錮或困在迷宮中的目標回到場景。","Returns a target affected by Imprisonment or Maze to the scene.");
            captions.Add("解除禁錮與迷宮術。","Ends Imprisonment and Maze.");

            captions.Add("暫時把目標移出場景，期滿後由遊戲施加自由效果讓目標返回。","Temporarily removes the target from the scene. When the duration ends, the game applies Freedom to return it.");
            captions.Add("0 依智力及 INTMOD.2DA 計時，1 使用「持續／延遲時間」。","0 times the effect using Intelligence and INTMOD.2DA. 1 uses Duration / delay.");
            captions.Add("迷宮術用延遲的 #212 解除，把 #212 免疫與迷宮術搭配會妨礙返回。","Maze ends with a delayed #212. Combining Maze with immunity to #212 can prevent the target from returning.");

            captions.Add("開啟法術選單供玩家選擇，要顯示的法術取決於指定清單或角色已知的法術。","Opens a spell selection menu. Available spells come from the specified list or the character's known spells.");
            captions.Add("0 使用引用的 2DA 法術表，1 顯示已知法師法術（排除鑑定術與奈哈莽撞咒語），2 另排除略過狂野湧動的法術。","0 uses the referenced 2DA spell table. 1 shows known wizard spells, excluding Identify and Nahal's Reckless Dweomer. 2 also excludes spells that bypass Wild Surges.");
            captions.Add("觸發及選擇時要由目標單獨被選取。使用自訂 2DA 時，避免表中的施法方式 2，部分法術可能造成崩潰。","The target must be selected alone when triggering the menu and choosing a spell. In a custom 2DA, avoid cast mode 2 because some spells may crash the game.");

            captions.Add("在指定生物或位置播放動畫，可設定是否貼在目標身上並跟著移動。","Plays an animation on a specified creature or at a location. The animation can be attached to the target and move with it.");
            captions.Add("0 在目標位置播放，1 附著在目標身上播放，2 在指定位置播放。","0 plays at the target's location, 1 attaches the animation to the target, 2 plays at the specified location.");
            captions.Add("「引用資源」填經驗證的 BAM／VVC 代碼，部分資源（如 EXPLODE、FIRE）會造成遊戲崩潰。","In Resource, use a verified BAM or VVC code. Some resources, such as EXPLODE and FIRE, crash the game.");

            captions.Add("吸取目標等級，使命中、豁免、生命值、法術欄位或職業技能按受影響的等級重新計算。","Drains levels from the target and recalculates attack rolls, saving throws, HP, spell slots or class skills using the affected levels.");
            captions.Add("填吸取的等級數，例如 2 代表降低 2 級。引擎也接受負值。","Enter the number of levels to drain. For example, 2 lowers the target by two levels. The engine also accepts negative values.");

            captions.Add("目前生命值低於 20 的目標會倒下五回合，可設定受到傷害時是否醒來。","A target with less than 20 current HP falls unconscious for five rounds. You can choose whether damage wakes it.");
            captions.Add("低於 20 點生命值才昏迷。0 受傷會醒來，1 受傷仍昏迷。","Unconsciousness requires less than 20 HP. 0 lets damage wake the target, 1 keeps the target unconscious when damaged.");
            captions.Add("效果固定持續五回合。特殊欄位可指定 STATDESC.2DA 的肖像圖示。","The effect always lasts five rounds. The Special field can specify a portrait icon from STATDESC.2DA.");

            captions.Add("為目標建立多層石膚，符合條件的一次實體命中會消耗一層。","Grants layers of Stoneskin. Each qualifying physical hit consumes one layer.");
            captions.Add("填可抵擋實體攻擊的固定層數，例如 5。","Enter a fixed number of layers of protection from physical attacks, such as 5.");
            captions.Add("0 使用固定層數，1 在固定層數上加骰值。","0 uses a fixed layer count, 1 adds a dice roll to the fixed count.");
            captions.Add("模式 1 同時使用進階欄位中的骰數、骰面，固定層數須為非零。","Mode 1 also uses the dice count and die size in the advanced fields. The fixed layer count must be nonzero.");

            captions.Add("受到符合指定分類的敵人攻擊時，目標獲得防禦等級與豁免各 2 點加值。","Grants a bonus of 2 to Armor Class and saving throws against attacks from enemies of the specified classification.");
            captions.Add("符合分類時提供防禦等級與豁免各 2 點加值。部分加強版的 KIT 比對有已知異常。","Grants a bonus of 2 to Armor Class and saving throws against the matching classification. Some Enhanced Editions have known issues with KIT matching.");

            captions.Add("按學派與效力上限找出相符的已生效法術，再移除同一來源中符合上限的效果。","Finds matching active spells by school and maximum power, then removes effects from the same source that fall within that limit.");
            captions.Add("填可移除效果的最高效力級別。例如填 4 會掃描四級以下的效果。","Enter the maximum power level to remove. For example, 4 searches for effects of level 4 or lower.");

            captions.Add("按次要類型與效力上限找出相符的已生效法術，再移除同一來源中符合上限的效果。","Finds matching active spells by secondary type and maximum power, then removes effects from the same source that fall within that limit.");

            captions.Add("將目標朝隨機方向傳送，移動距離受設定的上限限制。","Teleports the target in a random direction, up to the specified maximum distance.");
            captions.Add("填隨機傳送的最遠距離，以 16 單位為 1 英尺。例如 160 代表最多 10 英尺。","Enter the maximum random teleport distance. 16 units equal one foot. For example, 160 allows up to 10 feet.");

            captions.Add("吸收指定學派的來襲效果，抵擋時會扣除效力點數。","Absorbs incoming effects from the specified school and deducts power points when it blocks them.");

            captions.Add("移除等級吸取帶來的狀態和相關能力減損。","Removes the level drain state and its associated penalties.");
            captions.Add("解除 #216 的等級吸取。","Removes level drain from #216.");

            captions.Add("如果目標身上有可驅散的魔法效果，會用紅光標記目標。","Marks the target with a red glow if it has dispellable magical effects.");
            captions.Add("偵測可被驅散的魔法時會標示目標。","Marks the target when dispellable magic is detected.");

            captions.Add("吸收指定次要類型的來襲效果，抵擋時會扣除效力點數。","Absorbs incoming effects of the specified secondary type and deducts power points when it blocks them.");

            captions.Add("將指定學派的來襲效果反射回施放者，反射時會扣除效力點數。","Reflects incoming effects of the specified school back to the caster and deducts power points on reflection.");

            captions.Add("將指定次要類型的來襲效果反射回施放者，反射時會扣除效力點數。","Reflects incoming effects of the specified secondary type back to the caster and deducts power points on reflection.");

            captions.Add("依學派與效力上限篩選，從最先符合的穿戴來源和非穿戴來源移除相符效果。","Filters by school and maximum power, then removes matching effects from the first eligible equipped source and the first eligible non-equipped source.");
            captions.Add("引擎會找符合條件的效果來源。觸發比對時跳過效力為 0 的項目。","The engine looks for qualifying effect sources. Effects with power 0 are skipped when checking for a match.");

            captions.Add("依次要類型與效力上限篩選，從最先符合的穿戴來源和非穿戴來源移除相符效果。","Filters by secondary type and maximum power, then removes matching effects from the first eligible equipped source and the first eligible non-equipped source.");

            captions.Add("在指定時間內凍結其他未免疫生物的行動、空中的投射物及部分週期效果。","Stops other creatures without immunity from acting and freezes projectiles in flight and some periodic effects for the specified time.");
            captions.Add("實際停止時間為「持續／延遲時間」設定值的一半。","Time actually stops for half the value in Duration / delay.");

            captions.Add("當選定條件成立時，對指定對象自動施放引用的法術。","Automatically casts the referenced spell at the selected target when the chosen condition is met.");
            captions.Add("指定觸發後的施法對象。0 自身、1 最後的命中者、2 最近敵人、3 以上最近生物。","Choose the spell target after triggering. 0 self, 1 last creature to hit the target, 2 nearest enemy, 3 or higher nearest creature.");
            captions.Add("填觸發條件。0 被命中、1 看見敵人、2／3／4 自身生命低於 50%／25%／10%、5 無助、6 中毒、7 遭攻擊、8／9 生物接近 4／10 英尺、10 延遲、11 受傷、12 殺死生物、13 時段、14 指定距離、15 附近生物狀態、16 自身死亡、17 有生物死亡、18 遭驅散不死生物能力作用、19 生命點數低於門檻、20 生命百分比低於門檻、21 自身法術狀態。","Enter the trigger. 0 hit, 1 sees an enemy, 2/3/4 own HP below 50%/25%/10%, 5 helpless, 6 poisoned, 7 attacked, 8/9 creature within 4/10 feet, 10 delay, 11 damaged, 12 kills a creature, 13 time of day, 14 specified distance, 15 nearby creature state, 16 own death, 17 creature dies, 18 affected by Turn Undead, 19 HP below the threshold, 20 HP percentage below the threshold, 21 own spell state.");
            captions.Add("「引用資源」填觸發時施放的 SPL。條件 10、13 至 15、19 至 21 需搭配特殊欄位，該欄也兼具觸發旗標用途。13 的施法對象須填 0。","In Resource, enter the SPL to cast when triggered. Conditions 10, 13–15 and 19–21 use the Special field, which also stores trigger flags. Condition 13 requires spell target 0.");

            captions.Add("為目標指定或加減某一武器類別或戰鬥風格的專擅點數。","Sets or adjusts the target's proficiency points for a weapon category or fighting style.");
            captions.Add("填武器專擅點數，或加減點數的量，由參數二的模式決定。","Enter the proficiency points or the amount to add or subtract, as determined by Parameter 2.");
            captions.Add("填 STATS.IDS 的專擅編號，例如 90 長劍、104 長弓、105 短弓。加強版可在該編號上加 65536 切換為加減模式。","Enter a proficiency number from STATS.IDS. Examples include 90 longsword, 104 longbow and 105 shortbow. In the Enhanced Editions, add 65536 to switch to adjustment mode.");
            captions.Add("避免對戟（99）使用加減模式，部分加強版會崩潰。部分專擅編號因遊戲版本而異。","Avoid adjustment mode for halberds (99) because it crashes some Enhanced Editions. Some proficiency numbers vary by game version.");

            captions.Add("讓玩家預存法術。意外術在選定條件成立時自動觸發，序列模式則由玩家啟動。","Lets the player store spells. Contingency triggers automatically on the selected condition. The player activates a sequencer manually.");
            captions.Add("填可選法術的最高等級。","Enter the highest spell level that can be selected.");
            captions.Add("填法術數量 1 至 3，再加上類型乘以 65536。類型 0 高等意外術、1 意外術、2 法術序列。","Enter 1 to 3 for the number of spells, then add the type multiplied by 65536. Type 0 is Chain Contingency, 1 is Contingency and 2 is Spell Sequencer.");
            captions.Add("僅供檢視。缺少相符的遊戲介面資源時，啟用可能造成崩潰。","View only. Activating it without the matching game interface resources can crash the game.");

            captions.Add("把目標向指定方向推開或拉近，移動速度由設定值控制。","Pushes or pulls the target in the selected direction at the configured speed.");
            captions.Add("填推移速度 0 至 255。","Enter the displacement speed from 0 to 255.");
            captions.Add("0／1 遠離指定位置、2 遠離來源、3 朝指定位置、4 朝來源。","0/1 away from the specified point, 2 away from the source, 3 toward the specified point, 4 toward the source.");
            captions.Add("指定位置可在外部 EFF 設定。部分大型生物的動畫有固定免疫。","An external EFF can specify the point. Some large creature animations are always immune.");

            captions.Add("從角色建立分身，各模式決定分身的能力及對本體的影響，例如讓本體隱形或無法行動。","Creates a copy of the character. The mode determines the copy's abilities and what happens to the original, such as becoming invisible or unable to act.");
            captions.Add("0 複製體、1 誤導、2 投影分身、3 擬像，4 以上按 0 處理。","0 clone, 1 Mislead, 2 Project Image, 3 Simulacrum. Values of 4 and higher are treated as 0.");
            captions.Add("由非隊員生成分身可能暫時阻止存檔，模式也會影響分身能用的指令及法術。","Copies created from non-party members may temporarily prevent saving. The mode also determines which commands and spells the copy can use.");

            captions.Add("在分身身上記錄主人與分身種類，用來維持誤導的隱形或投影分身時本體的無助狀態。","Records the original character and type on the copy. This maintains invisibility from Mislead or keeps the original helpless during Project Image.");
            captions.Add("填分身主人的隊伍欄位。0 至 5 對應第一至第六位隊員；−1 代表非隊員。","Enter the original character's party slot. 0 to 5 represent the first through sixth members. −1 means the character is outside the party.");
            captions.Add("0 複製體、1 誤導、2 投影分身、3 擬像。","0 clone, 1 Mislead, 2 Project Image, 3 Simulacrum.");
            captions.Add("通常由 #236 自動建立。填 −1 時此效果會阻止存檔。","Normally created automatically by #236. A value of −1 prevents saving.");

            captions.Add("符合生物分類與生命骰門檻時，直接讓目標解離死亡。","Immediately disintegrates the target if it matches the creature classification and Hit Dice limit.");
            captions.Add("符合分類及生命骰條件的生物會被解離。生命骰限制使用進階欄位。","Disintegrates creatures matching the classification and Hit Dice conditions. The Hit Dice limit uses advanced fields.");

            captions.Add("讓目標遠程查看同區域內的一部分地形，是否包含未探索地帶取決於模式。","Lets the target view part of the current area remotely. The mode determines whether unexplored terrain can be viewed.");
            captions.Add("0 查看已探索區域，1 也能查看未探索區域。","0 shows explored areas, 1 also shows unexplored areas.");
            captions.Add("此效果須以生物為目標。在《龍矛圍城》2.5 有失效紀錄。","This effect must target a creature. It has been reported to fail in Siege of Dragonspear 2.5.");

            captions.Add("從角色肖像上移除符合代碼的狀態圖示，狀態本身仍按原有效果處理。","Removes the matching status icon from the character's portrait. The original effect still controls the status itself.");
            captions.Add("只移除以相同圖示代碼套用的顯示效果。","Removes only display effects applied with the same icon code.");

            captions.Add("讓符合生物分類的對象被魅惑或受支配，會依模式調整控制權、敵我關係及畫面提示。","Charms or dominates creatures of the specified classification. The mode determines control, allegiance and on-screen feedback.");
            captions.Add("填 GENERAL.IDS 的生物大類編號。","Enter a creature category number from GENERAL.IDS.");
            captions.Add("0 中立魅惑、1 敵對魅惑、2 中立強力魅惑、3 敵對強力魅惑、4 牧師控制、5 奴役魅惑。","0 neutral charm, 1 hostile charm, 2 neutral dire charm, 3 hostile dire charm, 4 cleric control, 5 thrall charm.");
            captions.Add("加 1000 可採用沒有戰鬥文字提示的對應版本（1002、1003 使用支配圖示）。","Add 1000 to use the corresponding mode without combat text. Modes 1002 and 1003 show the Domination icon.");

            captions.Add("解除目標的混亂，使其恢復原本的行動判定。","Clears confusion from the target and restores its normal behavior.");
            captions.Add("解除 #128 的混亂狀態。","Removes the confusion state from #128.");

            captions.Add("消耗背包中適用物品的魔法使用次數。次數用完後，依物品原有的耗盡規則處理。","Consumes magical charges from eligible inventory items. At zero charges, each item uses its own depletion behavior.");
            captions.Add("填要扣除的魔法物品充能次數。","Enter the number of magical item charges to remove.");
            captions.Add("「引用資源」可限制要扣充能的 ITM。堆疊物品、不可摧毀物品及非魔法能力不受影響。","The Resource field can restrict charge loss to the specified ITM. Stackable or indestructible items and nonmagical abilities are unaffected.");

            captions.Add("從目標記憶的法師法術中扣除使用次數，由目前可用的最高法術等級開始。","Consumes uses of the target's memorized wizard spells, starting with the highest spell level currently available.");
            captions.Add("填要從法師記憶中消耗的法術數量。從最高環級開始扣除。","Enter the number of memorized wizard spells to consume. The effect starts with the highest spell level.");

            captions.Add("讓目標每次攻擊時有 1% 機率失控進入狂暴。","Gives the target a 1% chance to go berserk on each attack.");
            captions.Add("啟用攻擊時每次有 1% 機率狂暴的原版判定。","Enables the original game's 1% chance to go berserk on each attack.");

            captions.Add("啟動原版狂暴的後續階段，並附加迫使生物攻擊最近目標的效果。","Starts the next stage of the original game's berserk behavior and applies an effect that forces the creature to attack the nearest target.");
            captions.Add("為狂暴流程的內部效果，會接續套用 #247。","Internal berserk effect. It follows up by applying #247.");

            captions.Add("迫使目標攻擊最近的生物，並在此狂暴狀態下獲得命中及傷害各 2 點加值。","Forces the target to attack the nearest creature and grants a +2 bonus to hit and damage while berserk.");
            captions.Add("填非零常數，例如 1，啟用失控攻擊最近生物的狂暴狀態。","Enter a nonzero constant, such as 1, to go berserk and attack the nearest creature uncontrollably.");

            captions.Add("成功近戰命中後，在基本傷害與武器本身的命中特效之間插入引用的外部效果。","On a successful melee hit, applies the referenced external effect after base damage and before the weapon's own on-hit effects.");
            captions.Add("0 所有近戰武器（含徒手），4 只在徒手命中時觸發。","0 triggers for all melee weapons, including unarmed attacks. 4 triggers only on unarmed hits.");
            captions.Add("「引用資源」填每次命中時要套用的 EFF。主手與副手都適用。","In Resource, enter the EFF to apply on each hit. This applies to attacks with either hand.");

            captions.Add("成功遠程命中後，在基本傷害及武器本身的特效之後套用引用的外部效果。","On a successful ranged hit, applies the referenced external effect after base damage and the weapon's own effects.");
            captions.Add("「引用資源」填遠程攻擊命中後要套用的 EFF。","In Resource, enter the EFF to apply after a successful ranged attack.");

            captions.Add("只調整基礎武器傷害骰，正值可減少擲出低傷害的情況。","Changes only the base weapon damage dice. Positive values make low damage rolls less likely.");
            captions.Add("填基礎武器傷害的骰值修正，可用正數或負數。正值可提高較低的傷害骰結果。","Enter a positive or negative adjustment to base weapon damage rolls. Positive values can raise the lower dice results.");

            captions.Add("替換目標的吟遊詩人歌曲，啟用歌唱時改成施放引用的法術。","Replaces the target's bard song with the referenced spell, which is cast when the song is activated.");
            captions.Add("「引用資源」填替代的吟遊詩人歌曲 SPL，例如原版 BARDSONG。","In Resource, enter the SPL for the replacement bard song, such as the original BARDSONG.");

            captions.Add("嘗試在地圖上布置引用的陷阱法術，是否成功取決於技能檢定及現場條件。","Attempts to place the referenced trap spell on the map. Success depends on the skill check and local conditions.");
            captions.Add("「引用資源」填代表陷阱的 SPL，仍受設陷阱技能檢定、視野中的敵人和當區陷阱上限影響。","In Resource, enter the SPL for the trap. The Set Traps skill check, visible enemies and the area's trap limit still apply.");

            captions.Add("在地圖當前位置建立彩色註記，點選標記時顯示指定的文字。","Creates a colored map note at the current position. Selecting the marker displays the specified text.");
            captions.Add("填地圖註記的遊戲文字編號（dialog.tlk）。","Enter the game string reference for the map note from dialog.tlk.");
            captions.Add("加強版的顏色為 0 黑、1 灰、2 紅、3 綠、4 黃、5 藍、6 紫、7 橙、8 青。","Enhanced Edition colors are 0 black, 1 gray, 2 red, 3 green, 4 yellow, 5 blue, 6 purple, 7 orange, 8 cyan.");
            captions.Add("效果目標使用「自身」。","Use Self as the effect target.");

            captions.Add("從指定的地點移除與文字編號相符的地圖註記。","Removes the map note with the matching string reference from the specified position.");
            captions.Add("填與新增註記時 #253 相同的文字編號。","Enter the same string reference used with #253 to create the note.");
            captions.Add("須在原註記的相同座標執行。","The effect must run at the original note's coordinates.");

            captions.Add("把指定物品放進目標的背包，並可透過外部效果設定物品多久後消失。","Places the specified item in the target's inventory. An external effect can specify when the item disappears.");
            captions.Add("填要建立的物品數量／首個能力的充能。","Enter the number of items to create or the charges for the first ability.");
            captions.Add("「引用資源」填 ITM 代碼。外部 EFF 可另設第二、第三充能及以日計的期限。","In Resource, enter the ITM code. An external EFF can also set charges for the second and third abilities and the duration in days.");

            captions.Add("記錄一組已儲存的法術，供日後用匹配的啟動法術一次釋放。","Stores a set of spells so a matching activation spell can later release them together.");
            captions.Add("僅供檢視。多個法術需使用外部 EFF 的額外資源欄，啟動鍵另需匹配 #258／#260。","View only. Multiple spells require extra resource fields in an external EFF. The activation key must match #258 or #260.");

            captions.Add("讓玩家把數道已知法術存入序列，完成後取得對應的啟動能力。","Lets the player store several known spells in a sequencer and then grants the matching activation ability.");
            captions.Add("填法術序列可收錄的最高法術等級。","Enter the highest spell level the sequencer can store.");
            captions.Add("填序列可儲存的法術數量。","Enter the number of spells the sequencer can store.");
            captions.Add("僅供檢視。依賴遊戲介面的法術序列條目及啟動子法術，缺少必要條目可能崩潰。","View only. This relies on the game's sequencer interface entries and activation subspell. Missing entries may crash the game.");

            captions.Add("釋放已儲存的法術序列到同一個生物對象，每道法術仍檢查自己的射程。","Releases the stored sequencer on one creature. Each spell still checks its own range.");
            captions.Add("「引用資源」填與序列來源相同的啟動鍵，用於單一目標的啟動法術。","In Resource, enter the activation key matching the sequencer source for a spell targeting one creature.");

            captions.Add("吸收符合指定效力級別的來襲效果、扣除防護點數，並回復已使用的法師法術。","Absorbs incoming effects of the specified power, deducts protection points and restores expended wizard spells.");
            captions.Add("攔截時可回復對應效力的法師法術記憶。可選填效果耗盡時施放的 SPL 代碼。","Absorbing an effect can restore a memorized wizard spell at the corresponding power. Optionally enter the SPL code to cast when the protection is depleted.");

            captions.Add("把已儲存的法術序列釋放到選定地點，每道法術仍檢查自己的射程。","Releases the stored sequencer at the selected location. Each spell still checks its own range.");
            captions.Add("「引用資源」填與序列來源相同的啟動鍵，用於地點目標的啟動法術。","In Resource, enter the activation key matching the sequencer source for a spell targeting a location.");

            captions.Add("回復目標一個已消耗的法術記憶，優先選取指定法術等級，再向下尋找。","Restores one expended memorized spell, checking the specified spell level first and then working downward.");
            captions.Add("填要回復的法術等級。該級沒有可回復的空位時會往較低級尋找。","Enter the spell level to restore. If there is no expended spell to restore at that level, the effect searches lower levels.");
            captions.Add("0 法師、吟遊詩人、術士類，1 牧師、德魯伊、薩滿類。","0 wizard, bard and sorcerer spells. 1 cleric, druid and shaman spells.");

            captions.Add("調整目標附近的即時可見範圍，角色移動時會揭開較遠或較近的戰爭迷霧。","Changes the target's visible range and thus how far it reveals the fog of war while moving.");
            captions.Add("填視野增量或指定值。例如參數二為 0、此欄填 9，基礎視野 14 的角色可達揭霧上限 23。","Enter a visual range adjustment or fixed value. For example, with Parameter 2 set to 0, a value of 9 lets a character with base vision 14 reach the fog reveal limit of 23.");
            captions.Add("0 加到原有視野，1 將視野設定成參數一。","0 adds to the original visual range. 1 sets visual range to Parameter 1.");
            captions.Add("擴大以角色為中心的視野。揭開整張區域地圖可使用 #117。","Extends vision around the character. Use #117 to reveal the entire area map.");

            captions.Add("改變成功背刺時的傷害倍率，由設定決定加減倍率、指定倍率或依比例換算。","Changes the damage multiplier on a successful backstab. The mode determines whether to adjust, set or scale the multiplier.");
            captions.Add("填背刺倍率的加減量、指定值，或原倍率的百分比（100 為原值）。","Enter an adjustment to the backstab multiplier, a fixed multiplier or a percentage of the original multiplier. 100 keeps the original value.");
            captions.Add("0 加減、1 指定倍率、2 按百分比調整。","0 adjusts, 1 sets a fixed multiplier, 2 scales by a percentage.");

            captions.Add("讓目標丟下符合模式的物品，例如快捷武器欄的武器。","Makes the target drop an item that matches the mode, such as a weapon from a quick weapon slot.");
            captions.Add("0 掉落欄位順序中第一件符合條件的物品，1 從快捷武器槽掉落武器。","0 drops the first eligible item in slot order. 1 drops a weapon from a quick weapon slot.");

            captions.Add("直接改動遊戲全域變數，可能影響使用該變數判斷的事件和對話。","Directly edits a game global variable, which can affect events and dialogue that check it.");
            captions.Add("填全域變數要寫入的整數，或要累加的整數。","Enter the integer to assign to or add to the global variable.");
            captions.Add("0 設定為參數一，1 加上參數一。","0 sets the variable to Parameter 1. 1 adds Parameter 1.");
            captions.Add("「引用資源」填全域變數名（物品內嵌欄最多八碼）。請指定目標如自身，未指定目標可能使遊戲凍結。","In Resource, enter the global variable name. Embedded items allow up to eight characters. Specify a target such as Self. Leaving it unspecified may freeze the game.");

            captions.Add("移除目標身上針對指定法術的 #206 防護，讓同一法術之後可再作用。","Removes the target's #206 protection against the specified spell, allowing the spell to affect the target again.");
            captions.Add("「引用資源」填與要移除的 #206 防護相同的資源代碼。","In Resource, enter the same resource code used by the #206 protection to remove.");

            captions.Add("攔下目標由 #139 顯示的指定文字，例如有同一文字編號的訊息。","Suppresses the specified message displayed on the target by #139, such as a message with the same string reference.");
            captions.Add("填要封鎖的遊戲文字編號，或從文字選擇器挑選。","Enter the game string reference to suppress or select it in the text picker.");
            captions.Add("只封鎖同一文字編號的 #139 訊息。","Suppresses only #139 messages with the same string reference.");

            captions.Add("讓巫師之眼等生物像隊員一樣，邊移動邊揭露自己附近的地圖。","Lets creatures such as a Wizard Eye reveal the nearby map as they move, like party members.");
            captions.Add("賦予目標像隊員一樣探索周圍的能力，供巫師之眼等偵察生物使用。揭開整張區域地圖可使用 #117。","Grants the target the same ability as party members to explore the surrounding area, for use by scouts such as a Wizard Eye. Use #117 to reveal the entire area map.");

            captions.Add("讓遊戲畫面震動，強度由設定值控制。","Shakes the game view at the configured intensity.");
            captions.Add("填畫面震動的強度值。","Enter the screen shake intensity.");
        }
    }
}
