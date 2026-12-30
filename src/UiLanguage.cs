using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace ThreeRealms
{
    // One per editor. Game resource languages and raw script identifiers never go through this table.
    internal sealed partial class UiLanguage
    {
        static readonly Dictionary<string,string> captions=new Dictionary<string,string>(StringComparer.Ordinal)
        {
            {"柏德之門與冰風之谷：加強版　存檔與物品編輯器","Baldur's Gate and Icewind Dale EE – Save and Item Editor"},
            {"加強版 · 存檔與物品編輯器","Enhanced Edition · Save and Item Editor"},
            {"切換遊戲","Game"},
            {"介面語言","Interface"},
            {"圖鑑語言","Game data language"},
            {"遊戲資料夾","Game folder"},
            {"存檔資料夾","Save folder"},
            {"選擇遊戲…","Browse…"},
            {"載入圖鑑","Load data"},
            {"自動尋找","Find saves"},
            {"選擇資料夾…","Browse…"},
            {"開啟 GAM…","Open GAM…"},
            {"存檔槽","Save slot"},
            {"儲存存檔","Save"},
            {"另存本機新槽…","Save copy…"},
            {"開啟備份","Open backups"},
            {"重新載入","Reload"},
            {"操作狀態","Status"},
            {"編輯器分頁","Editor tabs"},
            {"角色與隊伍","Party"},
            {"角色背包","Inventory"},
            {"物品圖鑑","Items"},
            {"物品設計","Item design"},
            {"屬性加成","Bonuses"},
            {"世界狀態與遊戲變數","World & variables"},
            {"遊戲攻略","Game guide"},
            {"變數與事件","Variables"},
            {"跨代繼承","Import"},
            {"劇情與人物","Story & NPCs"},
            {"NPC 死亡紀錄","NPC deaths"},
            {"隊伍成員","Member"},
            {"基本數值","Stats"},
            {"身分與職業","Identity & class"},
            {"武器專擅","Proficiencies"},
            {"職業技能","Skills"},
            {"基本屬性","Abilities"},
            {"生命、經驗與隊伍","Health, experience and party"},
            {"力量","Strength"},
            {"超凡力量","Exceptional STR"},
            {"敏捷","Dexterity"},
            {"體質","Constitution"},
            {"智力","Intelligence"},
            {"智慧","Wisdom"},
            {"魅力","Charisma"},
            {"目前生命值","Current HP"},
            {"最大生命值","Maximum HP"},
            {"角色經驗","Experience"},
            {"存檔職業等級","Class levels"},
            {"隊伍金幣","Party gold"},
            {"名譽（隊伍）","Reputation"},
            {"角色身分","Identity"},
            {"職業資料","Class details"},
            {"外部存檔已更新","Save changed"},
            {"尚未儲存","Unsaved"},
            {"無待儲存修改","No changes"},
            {"自動追蹤中","Monitoring"},
            {"正在尋找這款遊戲的存檔…","Looking for saved games…"},
            {"已更新變數草稿。按上方「儲存存檔」後，回遊戲重新讀取。","Draft updated. Save here, then reload the slot in the game."},
            {"變數已回復原值。","Variables restored."},
            {"變數已回復原值。其他分頁仍有修改。","Variables restored. Other tabs still have edits."},
            {"此槽已被外部更新，已保留畫面上的修改。重新載入後才能儲存。","The slot changed on disk. Your edits are still here. Reload before saving."},
            {"持續追蹤本機存檔。也可以按「選擇資料夾…」指定其他位置。","Watching local saves. Use Browse to choose a different folder."},
            {"第一次儲存修改時會在修改器旁建立備份。","The first save creates a backup next to this editor."},
            {"數值與原檔相同，沒有需要寫入的變更。","No changes to save."},
            {"目前的存檔有尚未儲存的修改。要放棄這些修改嗎？","Discard unsaved edits to this slot?"},
            {"無法儲存路徑設定","Could not save preferences"},
            {"儲存時遇到問題","Could not save"},
            {"直接開啟存檔槽的 BALDUR.GAM 或本機 Steam 雲端副本。","Open BALDUR.GAM or a local Steam Cloud copy."},
            {"搜尋","Search"},
            {"名稱或代碼","Name or ID"},
            {"新增變數…","Add…"},
            {"比較存檔…","Compare…"},
            {"結束比較","End compare"},
            {"載入腳本索引","Index scripts"},
            {"重掃腳本索引","Reindex"},
            {"查詢中…","Scanning…"},
            {"修改數值…","Edit value…"},
            {"指定數值…","Set value…"},
            {"復原","Undo"},
            {"刪除","Delete"},
            {"收藏","Favorite"},
            {"取消收藏","Unfavorite"},
            {"查看引用","Sources"},
            {"看選項","Options"},
            {"發掘線索…","Discover…"},
            {"檢查進度…","Progress…"},
            {"帶入差異…","Import…"},
            {"復原帶入","Undo import"},
            {"復原調整","Undo edits"},
            {"名稱","Name"},
            {"變數代碼","Variable"},
            {"原值","Original"},
            {"草稿","Draft"},
            {"對照","Compare"},
            {"已存","Saved"},
            {"取消","Cancel"},
            {"關閉","Close"},
            {"劇情條件","Story flags"},
            {"人物死亡紀錄","NPC deaths"},
            {"搜尋人物名稱或腳本代號","Search by name or script ID"},
            {"搜尋劇情、人物、代碼或來源","Search by story, NPC, key or source"},
            {"人物或生物","Character"},
            {"腳本代號","Script ID"},
            {"計數","Count"},
            {"目前條件","Current state"},
            {"值","Value"},
            {"所有分類","All categories"},
            {"全部紀錄","All records"},
            {"已記錄","Recorded"},
            {"未記錄","Absent"},
            {"已修改","Modified"},
            {"待刪除","Pending deletion"},
            {"未選對照","None selected"},
            {"無法判讀","Unreadable"},
            {"未對照","Unknown"},
            {"計數大於零","Count above 0"},
            {"存檔差異","Differences"},
            {"世界與章節","World & chapters"},
            {"NPC 與生死","NPC deaths"},
            {"任務進度","Quests"},
            {"同伴與關係","Companions"},
            {"戀愛與感情","Romance"},
            {"地區與事件","Areas & events"},
            {"勢力與陣營","Factions"},
            {"跨代相關","Import flags"},
            {"其他","Other"},
            {"所有變數","All variables"},
            {"我的收藏","Favorites"},
            {"修改紀錄","Changes"},
            {"套用草稿","Apply to draft"},
            {"原始變數","Variable"},
            {"相關紀錄…","Related…"},
            {"搜尋對話…","Dialogue…"},
            {"個人履歷…","Profile…"},
            {"任務流程…","Quest map…"},
            {"選擇要設定的死亡計數","Choose a death count"},
            {"選擇要設定的劇情條件","Choose a story state"},
            {"攻略只供查閱","Read only"},
            {"攻略只供查閱。可從「任務流程」查看條件與對話原文。","Read only. Open the quest map to check conditions and dialogue."},
            {"請先選擇存檔。","Select a save first."},
            {"沒有符合的紀錄","No matching records"},
            {"請試試其他關鍵字或紀錄狀態。","Try another search or record filter."},
            {"只更新草稿，儲存後請重新讀檔。","Draft only. Reload in game after saving."},
            {"只調整此欄位","Only this field changes"},
            {"與目前相同","Unchanged"},
            {"從任務流程開啟「下一步攻略」。","Open the guide from the quest map."},
            {"任務流程","Quest map"},
            {"流程範圍","Quest filter"},
            {"遊戲篇章","Campaign"},
            {"搜尋任務、來源或 @人物代號","Quest, source or @ID"},
            {"全部篇章","All campaigns"},
            {"一代本篇","Baldur's Gate"},
            {"二代本篇","Shadows of Amn"},
            {"龍矛圍城","Siege of Dragonspear"},
            {"巴爾王座","Throne of Bhaal"},
            {"全部流程","All quests"},
            {"有紀錄","Recorded"},
            {"有草稿變更","Modified"},
            {"數值相符","Matching value"},
            {"與對照有差異","Differences"},
            {"回原分支","Return"},
            {"攻略查詢…","Quest lookup…"},
            {"跨篇查看","Switch campaign"},
            {"上一筆","Previous"},
            {"下一筆","Next"},
            {"任務清單","Quest list"},
            {"存檔核對","Save values"},
            {"節點說明與出處","Details and sources"},
            {"下一步攻略…","Guide…"},
            {"前往紀錄","Open record"},
            {"卡關分析…","Conditions…"},
            {"分支預覽…","Preview…"},
            {"查看引用…","Sources…"},
            {"回上游","Parent"},
            {"下一個同值分支","Next with same value"},
            {"讀取條件中…","Loading…"},
            {"分析中…","Checking…"},
            {"沒有符合的人物，請清除搜尋或切換篩選範圍。","No matches. Clear the search or change the filter."},
            {"NPC 個人履歷","NPC profile"},
            {"搜尋人物、代號或事件","Name, ID or event"},
            {"人物事件","Event"},
            {"此人任務…","All quests…"},
            {"關係圖…","Relations…"},
            {"全部人物","All NPCs"},
            {"人物專題","Profiles"},
            {"劇情頁相關紀錄","Related story record"},
            {"角色對話","Character dialogue"},
            {"、",", "},
            {"有相關劇情","Story links"},
            {"目前有紀錄","Recorded"},
            {"有任務流程","With a quest map"},
            {"此節點相關人物","Linked to this step"},
            {"專題","Profile"},
            {"劇情","Story"},
            {"死亡計數","Death count"},
            {"起點","Start"},
            {"進展","Step"},
            {"另查","Check"},
            {"分支","Branch"},
            {"結果","Result"},
            {"會面","Meet"},
            {"營地","Camp"},
            {"開場","Start"},
            {"談話","Talk"},
            {"未記錄無法判定生死。共用代號的生物會共用計數。","Missing records do not prove survival. Shared IDs use one count."},
            {"下一步攻略　·　依目前進度查閱","Quest guide · Current progress"},
            {"本任務全部節點","All quest steps"},
            {"草稿值相符","Draft matches"},
            {"與參照不同","Different value"},
            {"仍待核對","Unconfirmed"},
            {"草稿有變更","Draft changed"},
            {"篩選任務節點","Filter quest steps"},
            {"本機判斷位置","Source location"},
            {"選取節點或依草稿值查來源","Step or sources for the draft value"},
            {"攻略節點","Quest steps"},
            {"下一步與其他可能來源","Next steps and possible sources"},
            {"條件及後續動作","Conditions and actions"},
            {"定位到任務圖","Show on map"},
            {"只供查閱。相符值不證明事件已發生，也不保證可觸發。","Read only. A match does not prove an event happened or can be triggered."},
            {"目前線索","Status"},
            {"節點","Step"},
            {"變數","Variable"},
            {"參照","Target"},
            {"來源","Source"},
            {"待核對","Unknown"},
            {"值不同","Differs"},
            {"相符 · 多支","Multiple matches"},
            {"值相符","Match"},
            {"符合","Met"},
            {"死亡計數為零","Death count is zero"},
            {"記錄一次死亡","One death recorded"},
            {"查閱位置","Source location"},
            {"引用種類","Reference type"},
            {"條件結果","Condition result"},
            {"查詢來源或指令","Find a source or instruction"},
            {"同檔變數名稱或代碼","Variables in this file"},
            {"引用明細","Reference details"},
            {"行為","Action"},
            {"腳本條件或動作","Script condition or action"},
            {"參數","Argument"},
            {"同檔變數","Variables in this file"},
            {"前往選定紀錄","Open record"},
            {"所有行為","All actions"},
            {"寫入","Write"},
            {"增減","Change"},
            {"計時","Timer"},
            {"全部結果","All results"},
            {"草稿改變判斷","Result changed"},
            {"草稿符合","Draft matches"},
            {"草稿不符合","Draft differs"},
            {"草稿缺值或無法判讀","Missing or unreadable"},
            {"與對照判斷不同","Differs from comparison"},
            {"雙變數判斷","Two variables"},
            {"條件有腳本動作","Check with actions"},
            {"動作可反查條件","Action with conditions"},
            {"可查對話分支","Dialogue branches"},
            {"來源或指令","Source or code"},
            {"雙變數","Pair"},
            {"目前槽","Current slot"},
            {"依目前草稿篩選","Filter by draft"},
            {"前置條件","Prerequisites"},
            {"全部條件","All conditions"},
            {"無法判定","Unknown"},
            {"草稿判斷改變","Changed in draft"},
            {"同代對照","Comparison"},
            {"變數與項目","Variable and event"},
            {"本段條件","Condition here"},
            {"返回","Back"},
            {"無可判讀的變數前置，整段無法判定","No readable prerequisites. Outcome unknown."},
            {"由同一回應的前值與增量推算","Estimated from the previous value and increment in this reply."},
            {"參照值未命中，僅列同變數候選","Target not found. Other references to this variable only."},
            {"尚有未滿足條件","Some conditions are unmet."},
            {"資料不足","Insufficient evidence."},
            {"此段整數判斷皆符合","All integer checks in this section match."},
            {"唯讀　逐段核對。符合列出的條件仍需在遊戲內觸發，不能證明事件已發生。","Read only. Check each location separately. Matching conditions do not prove the event occurred."},
            {"不符合","Not met"},
            {"沒有符合篩選的節點。請改選「本任務全部節點」。","No steps match this filter. Select All quest steps."},
            {"選取節點　·　下一步攻略","Selected step · Next steps"},
            {"未定位到相符位置。仍須核對未解析的條件、計數與安裝版本。","No matching location found. Check unparsed conditions, counters and game version."},
            {"本機未定位到判斷。請核對安裝版本與模組，不能推定已完成。","No local check found. Verify the installed version and mods. Completion is unknown."},
            {"候選位置，不能反推進度","Possible location only. Progress is unknown."},
            {"未解析到變數前置，仍須核對遊戲內條件","No variable conditions found. Check in-game requirements."},
            {"只核對單項，整段仍待確認","Individual checks only. The full set of conditions is unconfirmed."},
            {"逐項核對此段前置","Check each prerequisite below."},
            {"角色台詞","Character"},
            {"玩家答覆","Player reply"},
            {"寫入前的條件可能已改變。現在不符合，仍不能排除這條路徑。","The conditions may have changed since the write. A mismatch now cannot rule out this route."},
            {"只有讀取目前值的單項符合，請再核對其他條件。","One read matches the current value. Check the other conditions too."},
            {"後續動作（不當作前置）","Subsequent actions (not prerequisites)"},
            {"未解析到變數動作","No variable actions found"},
            {"回應","Reply"},
            {"狀態","State"},
            {"判斷","Check"},
            {"未解析到變數前置","No variable conditions found"},
            {"未解析出變數前置","No variable conditions found"},
            {"可再查上一段（僅列直接接入的對話）","Previous dialogue (direct links only)"},
            {"請找管家核對要塞後續。KPDOMO01.DLG 會查 16，仍要確認當前場景及談話是否可用。","Check with the majordomo at the keep. KPDOMO01.DLG checks for 16. Verify the area and dialogue are available."},
            {"未找到可直接對照目前值的讀取條件。先查此節點的對話、場景與其他紀錄。","No direct read matches this value. Check this step's dialogue, location and other records."},
            {"未定位到直接寫入此值的位置，仍可能來自計數變化或未解析的動作。","No direct write found. A counter change or an unparsed action may also produce this value."},
            {"缺少當時的選項與場景紀錄，無法判定實際經過。","The original choices and scene are unknown. The route cannot be inferred."},
            {"同一來源檔的多個節點，不代表不同經過","Several steps in one file may describe the same route."},
            {"不同來源檔　·　單憑此值無法判定經過","Multiple source files. The value alone cannot identify the route."},
            {"相符線索","Matching clue"},
            {"可再查的分支（圖上連線不代表已解鎖）","Follow-up branches (map links do not guarantee availability)"},
            {"選取節點","Selected step"},
            {"兩方的效力標記都會是 1","Both allegiances would be set to 1"},
            {"受封與落選標記都會是 1","Both knighthood outcomes would be set to 1"},
            {"瑪茲與戈爾夫都標記為決鬥勝方","Mazzy and Gorf would both win the duel"},
            {"守住與投降標記都會是 1","Both defense and surrender flags would be set to 1"},
            {"答對及錯答或拒答的標記都會是 1","Both riddle outcomes would be set to 1"},
            {"主角和同伴的靈魂都標記為賭注","Both the protagonist's and a companion's souls would be at stake"},
            {"有多段確認關係的標記","Multiple committed romances"},
            {"有多段繼續關係的標記","Multiple romances set to continue"},
            {"存檔有同名變數，無法辨認要修改的紀錄。","Duplicate variable names. The intended record is ambiguous."},
            // Save operations and comparisons
            {"確認存檔來源","Confirm save source"},
            {"選擇含 chitin.key 的遊戲安裝資料夾","Select the game folder containing chitin.key"},
            {"選擇這款遊戲的存檔資料夾、單一槽位或 Steam remote","Select a save folder, an individual slot or the Steam remote folder for this game"},
            {"這個資料夾與選定的遊戲版本不符，請核對遊戲及路徑。","This folder does not match the selected game. Check the game and folder."},
            {"這個路徑屬於其他遊戲，請先切換上方的遊戲。","This folder belongs to a different game. Switch games first."},
            {"另存本機新槽","Save a new local copy"},
            {"開啟存檔","Open save"},
            {"請先切換至這個存檔所屬的遊戲。","Switch to the game that owns this save first."},
            {"無法辨識這個檔案中的加強版存檔。","This file does not contain a recognized Enhanced Edition save."},
            {"等待遊戲建立第一個存檔","Waiting for the first save"},
            {"遊戲安裝位置已變更。已保留物品草稿，儲存設計後可選擇新的遊戲資料夾。","The game folder changed. Your item draft is intact. Save the design before choosing a new folder."},
            {"尚未找到遊戲安裝。已找到的存檔仍可編輯角色數值。","Game installation not found. You can still edit character stats in available saves."},
            {"比較存檔","Compare saves"},
            {"無法比較存檔","Cannot compare saves"},
            {"請選擇另一份進度。","Select a different save."},
            {"請選擇同一款遊戲的存檔。一代轉二代請用「跨代繼承」。","Choose a save from the same game. Use Import to bring BGEE progress into BG2EE."},
            {"目前槽或對照槽已切換，請重新比較。","One of the saves changed. Compare again."},
            {"來源存檔","Source save"},
            {"正在尋找本機及 Steam 雲端副本…","Looking for local saves and Steam Cloud copies…"},
            {"來源路徑","Source path"},
            {"選用這個存檔","Use this save"},
            {"另選 BALDUR.GAM 或 .cloud…","Browse for BALDUR.GAM or .cloud…"},
            {"確認對照來源","Confirm source"},
            {"選擇一代來源（唯讀）","Select a BGEE save (read only)"},
            {"差異類別","Difference filter"},
            {"搜尋名稱或代碼","Search by name or ID"},
            {"兩槽差異","Save differences"},
            {"項目","Entry"},
            {"目前草稿","Draft"},
            {"對照值","Source"},
            {"動作","Action"},
            {"勾選此筆","Select"},
            {"取消勾選","Deselect"},
            {"預覽已選","Preview selection"},
            {"返回選取","Back"},
            {"套用至草稿","Apply to draft"},
            {"帶入同款遊戲的存檔差異","Import save differences"},
            {"全部差異","All differences"},
            {"其他變數","Other variables"},
            {"已勾選","Selected"},
            {"僅供查閱","Read only"},
            {"逐筆核對下列變更。只更新目前槽的全域變數草稿，不會移轉角色、日誌或物品。","Review the draft changes to global variables. Characters, journals and items stay in their original saves."},
            {"選取","Pick"},
            {"預計值","Proposed"},
            {"兩份進度沒有全域變數差異。","The global variables in these saves are identical."},
            {"沒有符合的紀錄。請更換分類或搜尋條件。","No records match. Change the filter or search."},
            {"取代草稿","Replace draft"},
            {"更新","Update"},
            {"新增","Add"},
            {"儲存前可復原最近一批。","Undo the last batch before saving."},
            {"切換篩選會保留勾選。","Changing filters keeps your selection."},
            {"新增全域變數","Add global variable"},
            {"調整全域變數","Edit global variable"},
            {"新值","New value"},
            {"更新草稿","Update draft"},
            {"刪除變數","Delete variable"},
            {"目前存檔已切換，請取消後重新選擇。","The current save changed. Cancel and select again."},
            {"已有同名變數，請從清單修改或復原。","The variable already exists. Edit or restore it from the list."},
            {"變數說明","Variable details"},
            {"這個分類沒有符合的紀錄。請更換分類或搜尋條件。","No records match. Change the category or search."},
            {"變數分類","Variable category"},
            {"全域變數","Global variables"},
            {"用途與限制","Use and restrictions"},
            {"請選擇已對照且可編輯的條件。","Choose an editable mapped state."},
            {"對照檔無法判讀，已停用新增。","The comparison record is unreadable. Adding is disabled."},
            {"對照沒有紀錄，保留目前值","No source record. Keep the current value."},
            {"對照無數值，保留目前值","No source value. Keep the current value."},
            {"請先選擇目前槽與對照槽。","Choose a current save and a source."},
            {"請先選擇目前槽。","Choose a current save."},
            {"目前槽或對照槽已切換，請關閉視窗並重新比較。","A save changed. Close this window and compare again."},
            {"請先選擇要調整的紀錄。","Select at least one record."},
            {"對照槽已變更或被占用。請關閉視窗重新比較，草稿已保留。","The source changed or is in use. Close and compare again. Your draft is intact."},
            {"目前槽已變更或被占用。請重新核對進度，草稿已保留。","The current save changed or is in use. Review it again. Your draft is intact."},
            {"遊戲或其他程式已變更這個存檔。請重新載入，再套用修改。","The save changed on disk. Reload it before applying your changes again."},
            {"另一個修改器正在儲存同一個槽位。","Another editor is saving this slot."},
            {"其他修改器正在建立槽位，請稍後再試。","Another editor is creating a local save slot. Wait a moment and try again."},
            {"沒有可用的本機存檔槽位編號。","No local save slot numbers are available. Check the highest slot number in the save folder."},
            {"備份位置不能在目前的存檔槽裡。","Choose a backup location outside the current slot."},
            {"備份驗證失敗，請檢查可用空間。","Backup verification failed. Check available disk space."},
            {"暫存檔驗證失敗。","Temporary file verification failed."},
            {"存檔標頭不完整。","Incomplete save header."},
            {"這個檔案不是支援的 GAME V2.0／V2.1 存檔。","Expected a GAME V2.0 or V2.1 save."},
            {"此存檔屬於《異域鎮魂曲》，請改用對應修改器。","This is a Planescape: Torment save. Use an editor for that game."},
            {"存檔的隊伍人數應介於 1 至 6 人。","A party must have 1 to 6 members."},
            {"存檔中有重複的隊伍位置。","Duplicate party position."},
            {"存檔的資料區段互相重疊。","Save sections overlap."},
            {"存檔的數量或位置超出支援範圍。","The save count or offset exceeds the supported range."},
            {"存檔含有超出檔案範圍的資料區段。","A save section is outside the file."},
            {"隊伍角色的 CRE V1.0 資料不完整或格式不同。","Missing or incompatible CRE V1.0 party data."},
            {"存檔的隊伍位置超過六個角色欄。","Invalid party position. Only six slots are available."},
            {"存檔的區段指標落在其他資料內，無法安全調整資料大小。","Cannot resize safely. A section points inside other data."},
            {"找不到要刪除的全域變數。","Variable to delete not found."},
            {"找不到要復原的全域變數。","Variable to restore not found."},
            {"存檔壓縮包缺少有效且唯一的 BALDUR.GAM。","Expected exactly one valid BALDUR.GAM in the archive."},
            {"BALDUR.GAM 的大小超出可讀範圍。","BALDUR.GAM size is outside the supported range."},
            {"存檔讀取不完整。","Incomplete save read."},
            {"不支援這個 GAM 格式。","Unsupported GAM format."},
            {"雲端存檔或 GAM 格式無效。","Invalid cloud save or GAM format."},
            {"這份雲端存檔缺少 BALDUR.SAV，無法還原完整槽位。","BALDUR.SAV is missing. A complete slot cannot be restored."},
            {"雲端存檔的 BALDUR.SAV 重複或檔頭無效，無法另存本機新槽。","The cloud archive has a duplicate or invalid BALDUR.SAV header. No local slot was created."},
            {"存檔壓縮包具有無法還原的名稱或大小。","The archive contains an unsupported file name or size."},
            {"壓縮包資料不完整。","Incomplete archive."},
            {"解壓縮長度與存檔記錄不符。","Extracted size differs from the recorded length."},
            {"請輸入 1 至 32 個可列印的 ASCII 字元。新名稱轉為大寫，數值須為整數。","Use 1–32 printable ASCII characters. New names are uppercased. Enter an integer value."},
            {"請輸入 −2147483648 至 2147483647 之間的整數。","Enter an integer from −2147483648 to 2147483647."},
            {"名稱只接受可列印的 ASCII 字元。","Use only printable ASCII characters in the name."},
        };

        static UiLanguage()
        {
            AddCharacterText();
            AddToolText();
            AddItemText();
            AddItemDialogText();
            AddEffectText();
            AddStoryProfiles();
            AddBgeeBios();
            AddBg2Bios();
            AddQuestPaths();
            AddQuestRules();
            AddEquipmentText();
            AddEffectHints();
            AddAdvancedText();
            AddEffectOptions();
            AddCreatureOptions();
            AddEffectGuide000To089();
            AddEffectGuide090To179();
            AddEffectGuide180To269();
            AddEffectGuide270To367();
            foreach(var pair in IwdStory.English)
                if(!story.ContainsKey(pair.Key)) story.Add(pair.Key,pair.Value);
            AddStoryRules();
            AddCoastQuests();
            AddAmnQuests();
        }

        internal bool English {get;private set;}
        internal string Code {get {return English ? "en" : "zh-Hant";}}
        event Action Changed;
        internal UiLanguage(string code=null) { English=code=="en"; }

        internal string Text(string original)
        {
            string localized;
            return English && original!=null && (captions.TryGetValue(original,out localized) ||
                story.TryGetValue(original,out localized)) ? localized : original;
        }

        // Translate known editor diagnostics at the presentation boundary. Path and ID suffixes are literal.
        internal string Message(string message)
        {
            return English ? EnglishMessage(message) : message;
        }
        internal static string EnglishMessage(string message)
        {
            if(String.IsNullOrEmpty(message)) return message;
            const string mergeFailure="\r\n整合未通過核對，已停止套用。請保留現況與完整備份：\r\n";
            if(message.Contains(mergeFailure))
                message=message.Replace(mergeFailure,"\r\nMerge verification failed. Installation stopped. Keep the current files and the complete backup:\r\n");
            const string prefix="變數型別 ",suffix=" 無法確認為整數，僅供查閱。";
            if(message.StartsWith(prefix,StringComparison.Ordinal) && message.EndsWith(suffix,StringComparison.Ordinal))
                return "Unrecognized variable type "+message.Substring(prefix.Length,message.Length-prefix.Length-suffix.Length)+". Read only.";
            // BackupGame puts the literal staging path on its own line before the cause.
            if(message.StartsWith(partialBackup,StringComparison.Ordinal))
            {
                int cause=message.IndexOf("\r\n",partialBackup.Length,StringComparison.Ordinal);
                if(cause>=0) return diagnosticPrefixes[partialBackup]+
                    message.Substring(partialBackup.Length,cause+2-partialBackup.Length)+EnglishMessage(message.Substring(cause+2));
            }
            foreach(var pair in diagnosticPrefixes)
                if(message.StartsWith(pair.Key,StringComparison.Ordinal)) return pair.Value+message.Substring(pair.Key.Length);
            string english;
            if(captions.TryGetValue(message,out english)) return english;
            int line=message.IndexOf("\r\n",StringComparison.Ordinal);
            if(line>0) return EnglishMessage(message.Substring(0,line))+message.Substring(line);
            foreach(var template in diagnosticTemplates)
                if(message.StartsWith(template[0],StringComparison.Ordinal) && message.EndsWith(template[1],StringComparison.Ordinal)
                    && message.Length>=template[0].Length+template[1].Length)
                    return template[2]+message.Substring(template[0].Length,message.Length-template[0].Length-template[1].Length)+template[3];
            const string minimum="最低",limit="超出可儲存的範圍。";
            if(message.StartsWith(minimum,StringComparison.Ordinal) && message.EndsWith(limit,StringComparison.Ordinal) &&
                message.Length>minimum.Length+limit.Length &&
                captions.TryGetValue(message.Substring(minimum.Length,message.Length-minimum.Length-limit.Length),out english))
                return "Minimum "+english+" is outside the supported range.";
            int range=message.IndexOf("須介於 ",StringComparison.Ordinal);
            if(range>0 && message.EndsWith("。",StringComparison.Ordinal) && captions.TryGetValue(message.Substring(0,range),out english))
                return english+" must be between "+message.Substring(range+4).TrimEnd('。').Replace(" 到 "," and ")+".";
            return message;
        }
        // Prefix, suffix, English prefix, English suffix. The middle is a literal ID, filename or value.
        static readonly string[][] diagnosticTemplates={
            new[]{"WeiDU 語系是 ","。請在圖鑑切換至相同語系再套用。","WeiDU uses ",". Load the same game data language before applying."},
            new[]{"無法寫入遊戲文字表 ","。請確認檔案可寫入後再試，或勾選「沿用遊戲名稱與說明」套用物品數值。","Cannot write game text table ",". Make the file writable and retry, or choose Keep game name and description to apply stats only."},
            new[]{"上次套用使用 "," 語系，請先切回該語系完成套用。","The last installation used ",". Switch back to that language to finish."},
            new[]{"找到既有的 ","。請核對之前的安裝與備份，已停止自動整合。","Found an existing ",". Automatic merge stopped. Check previous installations and backups."},
            new[]{"備份與整合需要約 "," GB 可用空間。請先釋出空間。","Backup and merge require about "," GB free. Make space first."},
            new[]{"缺少 tools 中的 ","。請重新完整解壓修改器。","Missing from tools: ",". Extract the entire editor again."},
            new[]{"《龍矛圍城》缺少索引或 "," 文字表。請核對已安裝的 DLC 與語系。","Siege of Dragonspear lacks an index or the "," text table. Check installed DLC and languages."},
            new[]{"不支援的遊戲檔案格式，需要 ","。","Unsupported game file format. Expected ","."},
            new[]{"整合後無法核對物品 ","。","Could not verify this item after merging: ","."},
            new[]{"玩家資料夾的 "," 文字表優先於遊戲。請先核對玩家文字表，修改器會保留該檔。若只需修改數值，可勾選「沿用遊戲名稱與說明」。",
                "The user folder's "," text table takes priority. Check this file first. It will be preserved. To apply stats only, keep the game name and description."},
        };
        internal string ResourceWarning(string value)
        {
            if(!English) return value;
            int split=value.IndexOf('：');
            if(split>=0) return value.Substring(0,split)+": "+EnglishMessage(value.Substring(split+1));
            return EnglishMessage(value).Replace(" 的 BIF 編號超出 chitin.key 範圍。"," has a BIF number outside chitin.key.");
        }
        const string partialBackup="備份未完成，尚未整合遊戲。請勿使用這份暫存備份還原：\r\n";
        static readonly Dictionary<string,string> diagnosticPrefixes=new Dictionary<string,string> {
            {"WeiDU 尚未完成上次套用。請檢視 ","WeiDU did not finish the previous installation. Check "},
            {"DLC 中缺少 ","Missing from DLC: "},
            {"DLC 資源過大：","DLC resource too large: "},
            {"DLC 封存找不到 ","Missing from DLC archive: "},
            {"找到其他覆寫資源，為避免覆蓋已停止整合。請先核對模組與備份。\r\n","Other overrides found. Merge stopped to avoid overwriting them. Check mods and backups.\r\n"},
            {"遊戲內含連結資料夾，無法確保備份完整：","Linked folder found. Cannot guarantee a complete backup: "},
            {"遊戲內含連結檔案，無法確保備份完整：","Linked file found. Cannot guarantee a complete backup: "},
            {"DLC Merger 未完成整合。請檢視 ","DLC Merger did not finish. Check "},
            {"WeiDU 未完成套用。請檢視 ","WeiDU installation did not finish. Check "},
            {"WeiDU 未完成復原。請檢視 ","WeiDU recovery did not finish. Check "},
            {"上次整合《龍矛圍城》尚未完成核對。請先保留現況，依使用說明檢查備份，勿重複安裝。\r\n","The last Siege of Dragonspear merge was not verified. Keep the current files and check the backup. Do not reinstall.\r\n"},
            {partialBackup,"Backup incomplete. The game was not merged. Do not restore from this partial backup:\r\n"},
            {"這份雲端草稿已另存，請先核對本機槽：","This cloud draft was already saved. Check the local slot first: "},
            {"遊戲或其他程式已變更這個存檔。請重新載入，再套用修改。 同時寫入的版本保存在 ","Save changed. Reload before editing. Concurrent version preserved at "},
            {"寫入後槽位再次變更，原始備份位於 ","Save changed again after writing. Original backup: "},
            {"存檔含有連至其他位置的檔案或資料夾，無法建立完整備份：","Cannot back up a link to an external location: "},
            {"這筆資料與預覽不符，整批未套用。請重新核對 ","Preview changed. Nothing was applied. Review "},
        };

        internal void Observe(Control owner,Action render)
        {
            Changed+=render;
            owner.Disposed+=delegate {Changed-=render;};
            render();
        }

        internal ComboBox Picker()
        {
            var picker=BagLayout.Choices("介面語言");
            picker.Name="UiLanguage";
            picker.Items.AddRange(new[]{"繁體中文","English"});
            Observe(picker,delegate {
                picker.AccessibleName=Text("介面語言");
                picker.SelectedIndex=English ? 1 : 0;
            });
            picker.SelectedIndexChanged+=delegate {
                if(picker.SelectedIndex<0 || English==(picker.SelectedIndex==1)) return;
                English=picker.SelectedIndex==1;
                if(Changed!=null) Changed();
            };
            return picker;
        }

        // Capture only static captions during layout, before binding a slot or reading the game.
        // Never traverse text box contents, grid rows or list items.
        internal void BindCaptions(Control root)
        {
            var labels=new List<Action>();
            Capture(root,labels);
            Observe(root,delegate {
                root.SuspendLayout();
                try { foreach(var render in labels) render(); }
                finally {root.ResumeLayout(true);}
            });
        }

        void Capture(Control c,List<Action> labels)
        {
            string help=c.AccessibleDescription;
            if(help!=null && captions.ContainsKey(help) && !(c is NumericUpDown))
                labels.Add(()=>c.AccessibleDescription=Text(help));
            string name=c.AccessibleName;
            if(name!=null && captions.ContainsKey(name)) labels.Add(()=>c.AccessibleName=Text(name));
            if(c is Label || c is ButtonBase || c is TabPage || c is Form || c is GroupBox)
            {
                string caption=c.Text;
                if(captions.ContainsKey(caption)) labels.Add(()=>c.Text=Text(caption));
            }
            var grid=c as DataGridView;
            if(grid!=null)
            {
                foreach(DataGridViewColumn column in grid.Columns)
                {
                    var col=column;
                    string heading=col.HeaderText;
                    if(captions.ContainsKey(heading)) labels.Add(()=>col.HeaderText=Text(heading));
                }
                return;
            }
            foreach(Control child in c.Controls)
                if(!(child is UserControl)) Capture(child,labels);
        }

        // Refresh rendered strings without replacing the underlying option objects.
        internal static void RefreshLabels(ComboBox list)
        {
            if(!list.FormattingEnabled || list.Items.Count==0) return;
            list.BeginUpdate();
            try {list.FormattingEnabled=false; list.FormattingEnabled=true;}
            finally {list.EndUpdate();}
        }

        internal void Format(ComboBox field)
        {
            field.FormattingEnabled=true;
            field.Format+=delegate(object sender,ListControlConvertEventArgs e) {
                var choice=e.ListItem as StoryChoice;
                var identity=e.ListItem as CharacterIdentityChoice;
                if(choice!=null && English) e.Value=choice.Value+"  ·  "+Text(choice.Label);
                else if(identity!=null && English)
                    e.Value=identity.Label.StartsWith("原始代碼 0x",StringComparison.Ordinal) ?
                        "Raw ID 0x"+identity.Value.ToString("X") : Text(identity.Label);
                else if(e.ListItem is string) e.Value=Text((string)e.ListItem);
            };
        }

        internal Control Header(Label heading)
        {
            var bar=ReferenceUi.Table(2);
            bar.BackColor=ReferenceUi.Plum;
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,125));
            bar.Controls.Add(heading,0,0);
            bar.Controls.Add(Picker(),1,0);
            return bar;
        }

        internal static string SlotLabel(Slot slot,bool english)
        {
            return english && slot.IsCloud ?
                System.IO.Path.GetFileNameWithoutExtension(slot.GamPath)+" [Steam Cloud copy]" : slot.Label;
        }

        internal string Game(GameProfile game)
        {
            if(!English) return game.Title.Split('：')[0];
            return game.Id=="BGEE" ? "Baldur's Gate" : game.Id=="BG2EE" ? "Baldur's Gate II" : "Icewind Dale";
        }
    }
}
