# 柏德之門與冰風之谷修改器

**[下載 v1.1.0 正式版 ZIP](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/releases/download/v1.1.0/ThreeRealms-v1.1.0.zip)** · [發行說明與 SHA-256](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/releases/tag/v1.1.0) · [v1.0.0 三作實機驗收](DevelopmentPlan.md#第六十六輪實機補驗)

Windows 使用者請完整解壓 `ThreeRealms-v1.1.0.zip` 到全新資料夾，雙擊 **`啟動修改器.cmd`**。首次啟動會在本機建置程式。更新時請保留舊資料夾的設定、備份和物品設計，避免舊版 EXE 優先啟動。

**編輯隊伍、設計裝備，也能從存檔查出任務走到了哪一步。** 這套 Windows 桌面工具支援《柏德之門》一、二代與《冰風之谷》的加強版。右上角可[切換繁中與英文](#切換繁中與英文)。英文介面已涵蓋存檔、角色和物品的主要操作，也能查《柏德之門》的主線與同伴任務。《冰風之谷》本篇與兩部資料片可查 [53 張雙語任務圖、84 筆人物履歷與 41 段人物關係](#冰風之谷三篇攻略)。

玩《柏德之門》時，如果只記得一句台詞、想找某位隊友的下一段劇情，或想知道一代的選擇怎麼影響二代，可以從中文名稱或對話開始查。修改器會把存檔裡的數值、任務分支和本機遊戲的腳本放在一起，讓你先看依據，再決定要不要改。

**[原始碼（main）](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/archive/refs/heads/main.zip)** · [English quick start](#english-quick-start) · [第一次使用](#下載與開啟) · [近期更新](#近期更新) · [查任務與人物](#查任務與人物) · [崔斯特與跨代繼承](#崔斯特與跨代繼承) · [自製物品](#自製物品) · [備份與還原](#備份與還原)

> **v1.1.0** 啟動後直接進入「[遊戲攻略](#查任務與人物)」。選擇任務及節點，按「任務流程圖…」即可查看 RPG 任務樹、已存進度與下一步。任務圖和人物履歷可能包含劇透，查閱時無須寫回存檔。

> **445 條任務都能查看整體進度**。選好存檔並載入圖鑑，在「任務流程圖…」把「判斷層級」從「節點」切到「任務」。若多條路線留下相同紀錄，請查看待核對項目。[用布寧的委託試一次](#依已存進度查攻略)。

## English quick start

**All 445 quest maps now include a quest summary.** Select your save, click **Load data**, open **Quest map…** and switch from **Step** to **Quest**. A single step may be complete while the quest is still in progress. Shared outcomes can leave the exact conversation unconfirmed.

Version 1.1.0 opens on **Game guide**. Search for a quest or variable on the left and choose a step for **Quest map…** or **Next steps…**. On the right, look up a character by name or script ID and open **NPC profile…** or **NPC relationships…**. Summaries are available without a save. Select a save for details and load game data for next steps.

In the quest tree, a green check marks completion, a blue hourglass marks progress, a gray lock means the step has not triggered, and a red slash marks an excluded route. A question mark means the save is inconclusive. Select **Saved** to locate the recorded step or **Next** to inspect a suggested step. The tree follows the same save slot while open.

**[Download v1.1.0 for Windows](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/releases/download/v1.1.0/ThreeRealms-v1.1.0.zip)** · [Release notes and SHA-256](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/releases/tag/v1.1.0) · [v1.0.0 in-game checks](DevelopmentPlan.md#第六十六輪實機補驗)

The release ZIP contains the source and launcher. The first launch builds the editor locally. Keep your previous editor folder, backups, designs and settings separate. The v1.1.0 checks used isolated save copies. If saving is interrupted, check the original slot, its backup and any new local slot before retrying. The v1.0.0 in-game checks covered loading, equipping a custom weapon, saving, reloading and restoring one isolated sample per game on Steam version 2.7.3.0.

1. Verify `ThreeRealms-v1.1.0.zip` against the SHA-256 in the release notes. Extract it into a new writable folder reserved for this editor. Keep `src` and `tools` together. Double-click `啟動修改器.cmd`. Before building or starting the editor, the launcher removes Windows download marks from files in that folder and its subfolders. If Windows blocks the launcher itself, right-click the trusted ZIP, select **Properties → Unblock → Apply** if available, then extract it again into a new folder. The first launch uses the .NET Framework 4.x C# compiler to build the editor. An existing EXE in the folder takes priority.
2. In the upper right, choose **English** under **介面語言**. Select your **Game** and **Save slot**. Check **Game folder**, choose an installed text language, then click **Load data** to read dialogue in that language.
3. To edit a test slot, select a member under **Party**. Use **Inventory** to add an item or **Items → Use template** to start a custom design. Check the selected slot and member before saving. **Save** writes a local slot after backup. **Save copy…** creates a new local slot for a complete Steam cloud copy.
4. In Baldur’s Gate EE, open **World & variables → Story & NPCs → Quest map…**. Search for `@DORN` to follow Dorn across campaigns. In Siege of Dragonspear, search for `All the Way to the Bank` and open **Guide…** to compare the possible sources of Teera’s quest progress. You can also choose **Main quests**, **Side quests**, **People**, **Companion quests** or **Variables**. From **World & variables → Variables**, select a code and click **Quest lookup…** to open the same map. Filter by trigger, outcome and next-step conditions. The map follows the selected save while open. Use **Refresh now** to recheck it. Unknown means that the available evidence cannot establish what happened. In BG2EE, **Cross-game imports** lists 13 import conditions. Look for **Excluded**, **Blocked** or **Check next**. A completed conversation can be one step in a longer quest. If the save becomes unreadable, the last snapshot is marked **Stale** and recommendations stop.

5. For **Watcher’s Keep**, search for `ZGARODR1JOB` in either BG2EE campaign and choose **Quest**. Death, sealing and the farewell are separate records. Search for `BD_SDD223` in Siege of Dragonspear to check Khalid’s necklace. The in-party timer does not apply to the other conversation. For Mironda, a party already carrying `OHNCASK` can check delivery before buying ale. The guide shows the saved quest separately from draft values.
6. In **Story & NPCs**, try `Rescuing Dynaheir` in BGEE or `Joining the fight against Bodhi` in BG2EE. **Apply to draft** stages an editable value. Reload the slot in the game after saving to check the result.

7. For a complete route example, search **Quest map…** for `The Rise of Sarevok` in BGEE or `Finding Irenicus in Hell` in BG2EE. In **Story & NPCs**, search `Jaheira · Romance eligibility` to distinguish eligibility from the current relationship.
8. Under **Item design → Edit effects…**, open **Edit effect…** or **New effect…**. Search for `Armor Class modifier` or `#206`. **Advanced fields** shows the stored codes alongside the English preview. Spell names and descriptions follow the selected game data language.
9. In **Icewind Dale EE**, select a save and click **Load data**. Open **World & variables → Story & NPCs → Quest map…**. Select **Icewind Dale**, **Heart of Winter** or **Trials of the Luremaster**. Search for `BEORN_QUEST`, `HJOLLDER_QUEST` or `AR9717_visited`. Use **Conditions…** to check prerequisites and **Guide…** for possible next steps.
10. Open **NPC deaths → Profile…**, search for `Hobart Stubbletoes` and choose **Relations…**. Select the Luremaster, a related record and a source node. You can switch focus, view the other profile or open that exact quest step. All 143 IWDEE story records and 84 profiles are read only.
11. At the barbarian camp, search for `HJOLLDER_QUEST` and inspect stage 10. Angaar checks the Seer flag and either mirror. At the next prompt, a passed test and surrendering the insignia are separate ways to request an audience. At `AR9717_visited`, check for both `SKULL1` and `SKULL2`. A visit alone never proves a hand-in. The saved area flag can show that the mouth script has already run.
12. Search for `Llew_Shield` to compare quotes for each speaker and check the time left. For `Nym_Shield`, a dagger can arrive with payment. Check the collection stage separately. Paths such as `BAGH01 > BAG04` point to an inner bag. Take the item out in game before offering it.
13. For `Drunk_Quest`, look for one speaker with both Intelligence 16 and Charisma 15 or higher. Compare the saved journal with stage 3 to distinguish delivery from advice. For `HAILEE_JOKE`, check who starts the conversation or ask either parent.
14. Try `CDPelts` for Orrick’s cloak and armor, `Know_Edion` for the first conversation with Skaldar, and `AR9701_visited` for the southwest tower riddle. Open **Conditions…** on the selected step to check local evidence.

To switch back, select **繁體中文** under **Interface**. The editor remembers the choice when you close it normally. This source build includes English for 546 curated profiles and 445 quest maps across the three games, including dialogue and script tools, NPC relationships and the import planner. Search by English or Chinese title or by script ID. Game dialogue and original item names follow the game data language. Switching the interface leaves your drafts and custom text intact. Tests used installed IWDEE resources, 12 isolated cloud save copies and controlled changes in memory. In-game outcomes remain unverified.

**Recovery.** After an interruption or a failed reload, check the saved path and existing local copies before trying again. Reopening the cloud source starts a new session and can create a second slot. In **Open backups**, match the game, time and slot. Skip any path containing a folder ending in `.partial`. Close the game and editor, preserve the current slot elsewhere and copy the entire backed-up slot back under its original save root. Restore just the GAM only if you originally opened a standalone GAM without a companion SAV. Reopen and check the party and values.

**Shared files.** Applying a custom item can affect every save that uses its code. Back up the entire installation before applying it, including the text tables. To undo installation changes, keep the current installation separately and restore a verified complete copy to its original location. For a Dragonspear merge, use the verified pre-merge backup beside the installation. Keep matching saves and item definitions together.

## 支援哪些遊戲

| Windows 加強版 | 隊伍、背包、圖鑑與物品設計 | 全域變數與同代比較 | 任務攻略與 NPC 履歷 | 跨代繼承 |
| --- | --- | --- | --- | --- |
| 《柏德之門 1》BGEE，含《龍矛圍城》 | 支援 | 支援 | 支援 | 可作為一代來源 |
| 《柏德之門 2》BG2EE，含《巴爾王座》 | 支援 | 支援 | 支援 | 可預覽與帶入二代 |
| 《冰風之谷》IWDEE | 支援 | 支援 | [三篇雙語攻略，唯讀](#冰風之谷三篇攻略) | 不適用 |

《冰風之谷》也能在「變數與事件」搜尋、收藏、比較和修改全域整數，載入圖鑑後可查腳本引用。各款遊戲的存檔位置、圖鑑語系和物品設計分開管理。

## 下載與開啟

1. 從[正式版頁面](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/releases/tag/v1.1.0)下載 `ThreeRealms-v1.1.0.zip`，核對頁面列出的 SHA-256。完整解壓到僅供修改器使用、可寫入的新資料夾，保留 `src` 和 `tools`。GitHub 的 **Code → Download ZIP** 會隨分支更新。
2. 雙擊 **`啟動修改器.cmd`**。啟動器會先用 Windows PowerShell 解除同資料夾和子資料夾內一般檔案的下載標記，跳過連結與 `.git`。首次啟動會使用 Windows 的 .NET Framework 4.x C# 編譯器，在同一資料夾建立並開啟 `柏德之門與冰風之谷修改器.exe`。
3. 用右上方「切換遊戲」選作品，從「存檔槽」核對隊伍人數與儲存時間。找不到進度時，按「自動尋找」、「選擇資料夾…」或「開啟 GAM…」。手動開啟 `BALDUR.GAM` 或 `.cloud` 時，先核對這份進度屬於哪款遊戲。
4. 要查物品、職業專精或劇情來源，請核對「遊戲資料夾」與語系，再按「載入圖鑑」。若路徑不對，按「選擇遊戲…」指定含 `chitin.key` 的遊戲安裝資料夾。

**若 Windows 在啟動器執行前就攔截**，請先核對下載來源。對可信的原始 ZIP 按右鍵，選「內容 → 一般」，若有「解除封鎖」請勾選並按「套用」，再完整解壓到另一個新資料夾。這一步必須在啟動器外完成。若系統仍阻擋，請核對警告內容與裝置政策。

**更新舊版時**，啟動器會優先開啟同目錄已有的 EXE。請解壓到新資料夾，或關閉修改器後[手動重新建置](#手動建置)。保留舊資料夾的「備份」、「物品設計」及 `使用設定.xml`，以便取回原有資料。

## 切換繁中與英文

- **改修改器介面**　在右上角「介面語言」選 **English**，要切回時在 **Interface** 選「繁體中文」。三款遊戲共用這項設定，正常關閉後會記住。舊設定沒有這項選擇時，預設使用繁中。
- **改遊戲文字**　在「載入圖鑑」旁選擇已安裝的遊戲語系。這項設定按遊戲分開保存。要用英文介面查簡中台詞，只需切換介面，保留原本的簡中圖鑑。
- **查到一半換語**　在個人履歷、任務流程、下一步攻略的標題列就能切換，保留選取的紀錄、搜尋及未儲存草稿。例子可用一代的多恩，在履歷搜尋 `Dorn – after captivity`，切回繁中仍會停在 `BD_DORN_JOIN`。切換本身不寫入存檔。

- **編輯時換語**　英文版的 **Party、Inventory、Items、Item design、Bonuses** 對應角色與隊伍、角色背包、物品圖鑑、物品設計和屬性加成。物品類別會換語，原名和台詞跟隨圖鑑。自訂名稱、故事與要寫進遊戲的自動說明會保留原文。
- **用英文找人或事件**　一代個人履歷搜尋 `Armored Figure` 可找到沙洛佛克。二代搜尋 `Drizzt (return journey)` 可和墓園的崔斯特分開看。劇情搜尋 `Joining the fight against Bodhi` 會定位到 `DRIZZTFIGHTBODHI`，代表協助承諾，實際到場還要看其他條件。

兩代 **462 筆 NPC 履歷的標題及簡介**均有英文。目前原始碼版已補齊一代 213 張、二代 179 張流程的英文標題、摘要、步驟、說明與關聯條件。NPC 關係圖、對話分支、腳本條件、進度檢查及跨代繼承也會跟隨介面語言。二代可用 `Watcher's Keep` 查這張圖。一代任務圖可查 `The Rise of Sarevok`，二代可查 `Finding Irenicus in Hell` 或 `Romance Eligibility and Harper Events`。戀愛資格、交談進度和確認關係分開記錄。

在 **Item design → Edit effects… → Edit effect…** 勾選 **Advanced fields**，可查參數、選值、引用資源和預覽。例子可用 `#206` 查法術免疫，或用 `#344` 查對指定生物的武器附魔。建議先看預覽的限制與警告，未知數值可保留。遊戲及模組文字、作業系統傳回的錯誤、路徑和自訂內容會保留原文。[查看雙語檢查方式](DevelopmentPlan.md#雙語介面檢查)

## 第一次編輯

建議先在遊戲內另存一個測試槽。以調整金幣為例，選好該槽，開啟「角色與隊伍 → 基本數值」，修改「隊伍金幣」。這個數字由全隊共用。核對槽名後，依來源選擇儲存方式。

| 目前開啟的進度 | 按哪個按鈕 | 回到遊戲後 |
| --- | --- | --- |
| 本機完整存檔槽 | 「儲存存檔」（Save）或 `Ctrl+S`，先備份再寫回 | 重新讀取原槽，確認金幣和隊伍 |
| Steam 已下載的 `.cloud` 副本 | 「另存本機新槽…」（Save copy…），保留原雲端副本 | 選有「編輯副本」字樣的本機槽 |

若 Steam 副本缺少 `BALDUR.SAV`，就無法另存完整槽位，請改選完整的副本或本機槽。

回到遊戲後，請先讀取修改過的槽位，再繼續遊玩。若直接從先前的遊戲畫面存檔，可能會用舊進度覆蓋修改。

<a id="六個主分頁"></a>

### 七個主分頁

| 我想做什麼 | 從哪裡開始 | 可以做的事 |
| --- | --- | --- |
| 查攻略、任務分支或人物關係 | 遊戲攻略（開啟時先顯示） | 搜尋任務、節點、變數、人名或腳本代號，開啟流程圖、下一步攻略、人物履歷及關係圖。 |
| 調整隊員與隊伍 | 角色與隊伍 | 六項屬性、生命、經驗、金幣、名譽、身分、職業專精、武器專擅與職業技能。升級由遊戲處理，兼職或已轉職角色的職業與專精供查閱。 |
| 整理裝備和物資 | 角色背包 | 選隊員，搜尋、加入或刪除物品。可堆疊物品會先補入相容堆疊。刪除任務物品、鑰匙或容器前請核對用途。 |
| 查武器、護甲或彈藥 | 物品圖鑑 | 按類別、名稱、代碼找物品，查看原文、攻擊方式與彈藥需求，也能直接選作範本。 |
| 製作一件新裝備 | 物品設計 | 設定名稱、故事、附魔、使用限制、命中與傷害，編輯配戴、命中及使用效果，或匯出 WeiDU 模組。 |
| 另加角色能力 | 屬性加成 | 增加六項屬性、幸運或固定武器傷害。填 0 可移除本工具加入的對應加成。 |
| 比較進度、查任務或改變數 | 世界狀態與遊戲變數 | 搜尋全域變數、比較兩份進度、核對草稿。三作均可查任務和人物，《柏德之門》兩代另有跨代繼承工具。 |

## 查任務與人物

打開「遊戲攻略」即可瀏覽所選作品的摘要。選好存檔後可直接開啟下列查詢。

- **左側查任務**　在《冰風之谷》輸入 `DAMIEN_QUEST`，選任務，再用下拉選單選節點。按「任務流程圖…」看分支，或在圖鑑載入後按「下一步攻略…」核對條件。
- **右側查人物**　在《柏德之門》一代輸入「明斯克」或 `MINSC`，按「人物履歷…」或「NPC 關係圖…」。勾選「只看有關係紀錄的人物」可縮小名單。沒有收錄關係的角色仍可查履歷。

關閉查詢會回到原本的選擇。按「前往紀錄」才切回對應紀錄。「世界狀態與遊戲變數」原有入口仍可使用。要對照本機的腳本或對話，先載入圖鑑。首次查詢時可按「載入腳本索引」，部分入口也會自動掃描。

### 依已存進度查攻略

**操作範例**　在一代選好存檔，按「載入圖鑑」，從「遊戲攻略」搜尋 `HELPBJORNIN`，選布寧的清剿委託，按「任務流程圖…」。把左上方的判斷層級從「節點」切到「任務」。

| 在存檔中看到的紀錄 | 任務圖會告訴你什麼 |
| --- | --- |
| 布寧的委託為 2 | 已接案。清剿半食人魔後回去找布寧。按「下一步」可以查看回報節點。 |
| 布寧的委託為 1 | 已回報結案。即使數字比接案時小，任務圖仍會顯示綠色勾號。 |
| 胡瑞可的 `XVARTSDEAD` 為 8 | 法特怪的計數已達門檻，仍需確認乳牛存活，才能向胡瑞可回報。 |

切換節點可以預覽其他路線。「已存進度」依據同一槽的存檔顯示，只有能定位到單一節點時，新增的任務判讀才會在圖上標出該節點。看到「任務 · 節點摘要」時，請逐個節點核對。

**其他查詢方式**

1. 選好存檔，在「劇情與人物 → 任務流程…」選篇章，再選「主線」「支線」「人物」「夥伴任務」或「變數」。知道代碼時，也能在「變數與事件」選一筆，按「攻略查詢…」直接帶入。沒有對應任務的代碼仍可看已存值。 二代另有「跨代繼承」，可查黃金泡褲、龍矛匯入前置及 11 件裝備的條件。
2. 點左欄任務，再用分支和節點下拉選單或直接點圖。可分別篩選「已觸發／未觸發／無法判定」、進展和下一步條件。想看完整路線時按「清除篩選」。按「回到目前進度」可定位有依據的節點，有多個選項時自行挑選。
3. 例如在《冰風之谷》搜尋 `DAMIEN_QUEST`，選「任務」及「進行中」。歸還漁獲並存回同槽後，若階段為 2、具備完成日誌 #34119 且沒有衝突，圖會標示已完成，提示去找加斯帕。即使這條任務已離開篩選清單，仍可看原節點及新結果。
4. 查詢窗開著時會定期檢查**原先選定的槽**，也可按「立即更新」。讀回較早進度時圖會跟著回退。改存另一槽請回主窗選取。尚未存檔的遊戲事件、編輯草稿及對照槽不會推進已存進度。

**讀懂 RPG 任務樹**　從「遊戲攻略 → 任務流程圖…」進入。寬度足夠時分支左右並排，縮小視窗後沿側線向下閱讀。箭頭表示上下游關係。點節點或用 Tab、Enter 查右欄的已存證據與條件，滑鼠停在節點上可看完整名稱、代碼及草稿值。

| 畫面標記 | 如何判讀 |
| --- | --- |
| 綠色勾號、藍色沙漏 | 分別表示已完成、進行中。在「任務」層級，能唯一定位的已存節點也會顯示整段任務的狀態。 |
| 灰色鎖頭、紅色斜線 | 未觸發、互斥路線。紅色虛線標出互斥分支。 |
| 紫色問號、驚嘆號 | 問號表示證據不足。驚嘆號旁會說明卡關、失敗、錯過或證據衝突。 |
| 金色雙框、金色「下一步」 | 雙框是目前點選處。「下一步」是建議核對的目標，仍要回遊戲完成條件。 |

**看圖決定下一步**　先載入本機圖鑑。樹頂的「已存進度」可定位有證據的節點。「下一步」會跳到建議查看的節點，有多條可能路線時可自行選擇。例如二代已付費加入影賊時，可查看艾朗的碼頭差事及另一方的互斥路線。按「下一步攻略…」查看來源。資料過期或證據衝突時，建議會暫停，請先核對同槽日誌、對話或重新讀取。

- 二代搜尋 `ZGARODR1JOB`，在本篇或《巴爾王座》都能查觀察者堡壘。切到「任務」可分清委託、開門、轉輪、交易、警告與封印。死亡紀錄無法證明領過酬勞。若已告別結算，「回到目前進度」會帶到結算節點。
- 查 `ROMANCEVAMPIRE` 時，共同紀錄只表示有人被擄。另查艾黎、阿諾門、賈希拉或維康妮亞的個別紀錄，祭壇淨化後還有重逢對話。多人紀錄衝突時會停下推薦。
- 《龍矛圍城》查 `BD_SDD223`。項鏈的第二次請託有據點及隊內兩個入口。交寶石前先取出 `MISC33`。隊內贈禮要等計時超過期限，離隊入口沒有這個計時條件，能否交談仍須現場確認。
- 二代查 `OHN_MIRONDA_PLOT`。若已帶著 `OHNCASK`，在階段 1 或 2 都可先回避難所核對交酒。未帶酒時再查旅店的 50 金幣門檻。物品欄讀不完整時，先確認是否持有。

- 一代搜尋 `DORNPLOT`。已存階段 4 時，若能核對相應對話，圖會建議找多恩談復仇結局。只有已存階段 5 才能確認談過。
- 二代搜尋 `SHADOWWORK`。已接艾朗的差事時，芭荻線標為互斥。雙方都有委託紀錄時，圖會提示衝突並暫停推薦。
- 《龍矛圍城》搜尋 `BD_NEERA_PLOT`。階段 13 表示藥水調製完成。材料少於 5 份時核對異狀，至少 5 份時核對恢復安靜。缺少材料紀錄時先查 `BD_NEERA_ITEMS`。

若顯示「資料已過期」，先等遊戲存完再重試。前一份圖只供對照，首次讀取失敗時僅查靜態攻略。若顯示「編輯基準已變更」，請保留並核對原草稿，再回主窗重讀。同步不寫入存檔，也不會選擇劇情分支。

### 冰風之谷三篇攻略

選擇《冰風之谷：加強版》及一份存檔，按「載入圖鑑」。在「劇情與人物 → 任務流程…」切換篇章，搜尋下列代碼。第一次查看「卡關分析…」或「下一步攻略…」時，請等本機索引讀取完成。

| 篇章 | 可試的查詢 | 如何判讀 |
| --- | --- | --- |
| 冰風之谷本篇 | `Caravan_Quest` | 階段 2 可回報或先查獸人洞穴。初談和重談的門檻不同。階段 2、3 都可能走到 4，再看已存日誌。例如 #349 對應重談時回報補給。 |
| 冰風之谷本篇 | `BEORN_QUEST` | 草稿為 4 時，查看守村節點的 `AR8004.BCS`。還要核對 `8004_HULKS_DEAD` 是否為 15。缺值會顯示無法判定。 |
| 寒冬之心 | `HJOLLDER_QUEST` | 選階段 10。營門先查 `FOUND_SEER > 0` 和兩種冰鏡中的任一種。再看能否以通過考驗或交出勳章求見，後者會收走勳章。照鏡、對質、追擊及出航分開判讀。 |
| 誘惑大師的試煉 | `AR9717_visited` | 地牢第二層要同時帶著 `SKULL1`、`SKULL2` 與魔嘴交談。兩顆同樣的頭骨不夠，也可查地區旗標 `MAGICMOUTH_DONE`。單有造訪紀錄不能證明交付。 |
| 冰風之谷本篇 | `Llew_Shield`、`Nym_Shield` | 未委託時，在上方說明往下捲動，查各隊員報價和差額。已付款就看剩餘刻度。剛好到期可稍候再談，超過期限也要另查是否領取。 |
| 寒冬之心 | `HAILEE_JOKE` | 首談時檢查實際開口者的陣營。也可向父親或母親求證，再回井邊。單看結果 4 無法知道誰揭穿了海莉。 |
| 誘惑大師的試煉 | `SPAWN_GEDDIAN` | 將 `TALE1` 放進蓋迪恩的石棺，僅帶在身上不會觸發。騎士道別另查。 |
| 冰風之谷本篇 | `CDPelts` | 若帶著家族遺物直接歸還，可能跳過米雷克的引薦。已獲引薦可分選冬狼皮披風或雪猿皮甲，對照各自的報價及回應。 |
| 寒冬之心 | `Know_Edion`、`Know_Emmerich` | 先認識伊迪恩，初見斯卡達時才可問起他。另可從迪格比查埃瑪奇反對狩獵的原因。 |
| 誘惑大師的試煉 | `AR9701_visited`、`AR9711_visited` | 西南塔解謎後另查蓋爾爵士的事蹟。王座廳中分別確認艾德蘭與剎海的幽靈是否出現。 |

「卡關分析…」和「下一步攻略…」會列出支援的對話條件。`S31/R59` 指對話狀態 31、回應 59。「查看引用」也能開啟卡關分析。已存日誌、隊員位置和遊戲時鐘取自存檔。委託階段與期限若有草稿變更，會並列已存值和預覽值。缺值或本機來源不符時，依提示回遊戲核對。

**製盾和附魔要分開查。** 下流盧向男性開價 10,000。女性魅力低於 16 要 9,000，達 16 要 5,000。尼姆收原盾時，可選 30,000、加送匕首的 33,000，或繼續議價到 28,000。匕首會先到手，附魔盾要再等三天。若有死亡計數，先確認還能否與本人交談。

**找不到任務物品時**，先看隊員裝備和隨身欄，再看同槽的袋內線索。例如 `BAGH01 > BAG04` 表示打開前一個袋子後，還要再開裡面的 `BAG04`。身上和袋內各有一件時會分列。重複的袋號或循環可能讓位置無法確認。請在遊戲中取出物品後再交談。

從「NPC 死亡紀錄 → 個人履歷…」搜尋 `Hobart Stubbletoes` 或 `霍巴·斷趾`。按「關係圖…」，選誘惑大師及 `Know_Luremaster`，再從相關任務節點指定 `DHOBART.DLG`。關係出處另列，任務節點可能包含同事件的其他分支。可切換中心、看對方履歷，或按「開啟任務節點」回查霍巴的答覆。關係圖收錄 50 位人物的 41 段關係。也可從達米恩切到加斯帕，追查漁獲交還後的反應。沒有連線、同名或共用代號都不能證明生死或實際經過。

查 `DAMIEN_QUEST` 時，可用完成日誌 #34119 核對是否已還魚。查 `Drunk_Quest` 時，初談勸說老傑德需要同一位隊員智力至少 16、魅力至少 15。已存階段 3 配合完成日誌 #34194 可辨認交酒，資訊日誌 #34189 則對應勸說。屬性按基礎值判讀，請在遊戲核對裝備與法術加成。

其他支線可查 `THURLOW_MURDER`，追蹤瑟羅家樓上的對質與樓下的伏擊。查 `AR9700_HANGING_MAN` 可區分城堡庭院的造訪與吊屍過場。

三篇的劇情和人物只供查閱，無法套用分支、帶入差異或觸發事件。「變數與事件」仍有原本的手動編輯功能。一般「檢查進度」、深入「同段條件」與「對話分支」等視窗仍有繁中介面，遊戲台詞沿用圖鑑語系。

### 依線索選擇入口

下表的分支預覽、戀愛與同伴衝突範例、發掘線索及下方的跨篇捷徑適用於《柏德之門》兩代。

| 手邊的線索 | 操作 | 可以看見什麼 |
| --- | --- | --- |
| 想從變數找攻略 | 「變數與事件」選一筆，按「攻略查詢…」 | 查關聯節點及來源。用「前往紀錄」返回原列。 |
| 知道任務名稱，想找下一步 | 「劇情與人物 → 任務流程…」選節點，按「下一步攻略…」 | 看已存值、草稿與可能的後續。右側選對話位置可查角色原文及玩家答覆。 |
| 好幾個分支都符合現在的進度 | 在「下一步攻略…」左下切換「可能寫入」與「符合的讀取條件」 | [分辨同值來源](#如何解讀攻略)，查哪一段對話可能留下這個值，以及誰會再檢查它。 |
| 任務卡住了 | 選節點後按「卡關分析…」 | 切換腳本段落或對話回應，分開看前置判斷與後續動作。物品與擇一條件須回遊戲核對。 |
| 想知道改一條分支會牽動什麼 | 「任務流程… → 分支預覽…」 | 已整理目標的相關條件、原值和所需值。確認後才會套用至草稿。 |
| 只記得一句台詞 | 「劇情與人物 → 搜尋對話…」 | 用文字或編號查原文，追查回應、來源與後續。可在一代中文圖鑑試搜「保持和平」或 `#2459`。 |
| 想查隊友的戀愛、同行與衝突 | 「NPC 死亡紀錄 → 個人履歷… → 關係圖…」 | [從兩份履歷查同一事件](#從兩份履歷查同一事件)，切換中心人物後仍保留選定的紀錄與來源。 |
| 找不到想查的人物或事件 | 「變數與事件 → 發掘線索…」 | 選「有對話引用」「有腳本引用」或「目前僅見生物檔」，可再按名稱、代號、來源或進度篩選。清單只供查閱。 |

### 跟著同一位隊友跨篇查任務

在一代的「NPC 死亡紀錄 → 個人履歷…」選多恩，按「此人任務…」。也可以直接在任務圖輸入 `@DORN`。選本篇的伏擊分支，再按右上方「看龍矛圍城」查招募，按「回原分支」就能回到原本的節點與篩選。

想先看人物履歷，可以在龍矛的招募節點按「相關人物」，留在多恩的同一筆事件，再按「此人任務…」或「任務流程…」。「回原分支」仍會帶你回本篇的伏擊節點。若改選其他人物或事件，舊返回位置就會清除。

二代可試 `@VICONIA`，從本篇查到《巴爾王座》。另一篇也有符合篩選的專屬任務時才會顯示捷徑。改搜尋、手動選篇或從另一人的履歷開啟共用事件，會清除先前的返回位置。

### 從兩份履歷查同一事件

以一代多恩和莎兒－蒂爾的決鬥為例，兩人的回話都可能把進度記成 5。要分辨這兩條路線，可以從任一方的履歷查起。

1. 在「NPC 死亡紀錄 → 個人履歷…」搜尋多恩，選 `DORN_SHARTEEL_FIGHT`，按「關係圖…」。
2. 在「來源節點」選 `DORNJ.DLG` 的「多恩不服」，按「以對方為中心」。中心會換成莎兒－蒂爾，右側仍保留剛才選的回話。
3. 按「開啟任務節點」跳到這條分支。要讀原文，再按「下一步攻略…」，選擇對應的對話位置。要查另一種結果，在關係圖改選 `SHARTJ.DLG` 的「莎兒－蒂爾認輸」。

關係圖只供查閱。兩代共收錄 **35 段關係、69 筆關係紀錄與 188 個來源節點**。一代也可以查莎兒－蒂爾與亞多士、多恩與克瑞爾、拉薩德與加麥茲。二代可從明斯克或艾德溫的履歷查看彼此的衝突。

### 如何解讀攻略

二代德阿尼斯要塞的 `KEEPPLOT = 16`，可能來自當面拒絕交城，也可能來自使者傳話。先在任務圖選「城內領務」的節點，開「下一步攻略…」。

1. 左下選 **「可能寫入」**，右側切換 `KPROEN01.DLG` 和 `KPROEN02.DLG`。對照台詞與寫入前的條件。當面拒城還能查到玩家答覆，使者傳話這段沒有玩家答覆。現在的值已經改變，先前的條件可能不再符合。
2. 改選 **「符合的讀取條件」**，找管家 `KPDOMO01.DLG` 的狀態 77、回應 133。這段先查 16，後續動作才會寫 5。還要回遊戲確認場景和能否交談。
3. 要回任務圖，切回 **「選取節點」** 再按「定位到任務圖」。查來源只供閱讀，不會改進度。

**數值相符無法證明你走過哪條分支或領過獎勵。** 清單列出可定位的直接寫入和單項符合的讀取。計數增減及未解析的條件仍要另查。草稿缺值、待刪除或無法判讀時，只顯示選取節點的線索。

一代搜尋「阿肯恩」，選交付節點，開「下一步攻略…」切換狀態 3 和 4。兩段都記 1，原文卻分別提到 250 和 400 金幣。二代搜尋「傑米恩」，可對照交出擬形怪之血、繼續尋找和放棄的答覆。這兩份攻略只供查閱。

### 預覽分支會改哪些紀錄

以《龍矛圍城》蒂拉的押金為例，在「劇情與人物」搜尋 `BD_TO_THE_BANK`，開啟「任務流程… → 分支預覽…」，選「回報帳目已更新」。本機對話符合條件時，預覽只列「已接委託」與「已收款」兩項。它會保留失竊紀錄，回報、金幣與獎勵仍由遊戲處理。

按「取消」保留原草稿。確認後按「套用至草稿」才會變更有差異的欄位，儲存前可用「復原調整」撤銷最近一批。兩條失竊回應、已回報的進度與無法核對的來源只供查閱。

### 目前收錄範圍

| 第 64 輪原始碼 | 劇情條件 | 可設定選項 | 任務流程 | 流程節點 | NPC 履歷 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 一代與《龍矛圍城》 | 546 | 1,625 | 213 | 1,165 | 228 |
| 二代與《巴爾王座》 | 457 | 1,449 | 179 | 1,056 | 234 |
| 冰風之谷本篇 | 70 | 0 | 27 | 127 | 42 |
| 寒冬之心 | 39 | 0 | 15 | 81 | 28 |
| 誘惑大師的試煉 | 34 | 0 | 11 | 49 | 14 |
| **合計** | **1,146** | **3,074** | **445** | **2,478** | **546** |

劇情條件含《柏德之門》6 項和《冰風之谷》143 項唯讀攻略。表中只計已整理的內容，遊戲和模組仍有未收錄的支線與人物。上述功能隨原始碼提供。已有舊版 EXE 的玩家請依[下載與開啟](#下載與開啟)重新建置，舊程式不會自動更新。

第 53～55 輪使用《冰風之谷》2.7.3.0 安裝資源及 12 份 Steam 雲端進度副本。部分進度曾經編輯。兩份有製盾等待紀錄，四份有歸還漁獲的完成日誌。附魔、老傑德結局、巢狀容器及不同開口者另用隔離變體測試。遊戲內實際觸發、領取和另存重讀仍待驗證。

v1.1.0 的 **445 條攻略都提供整體任務判讀**，一代含龍矛 213 條、二代含王座 179 條、冰風之谷 53 條。進入「遊戲攻略」開啟任務流程，把判斷層級切到「任務」，即可查看已存進度。切換到其他節點或修改草稿，不會改變已存判讀。

例如明斯克的 `HELPMINSC=2` 可能來自救援對話或逾時，請再查戴娜黑的去向。冰風之谷的 `LLEW_SHIELD=1` 表示已委託製盾，還要核對遊戲時間才能判斷何時取件。若存檔或本機遊戲資料不足，畫面會保留待核對狀態。

詳見 [Q01～Q06 的 77 條判讀](DevelopmentPlan.md#任務攻略-q01-q06) 和 [Q07～Q40 的 316 條判讀與驗收範圍](DevelopmentPlan.md#任務攻略-q07-q40)。舊版 v1.0.1 的 52 條與逐節點模擬結果另見[當時的統計及驗證限制](DevelopmentPlan.md#第六十二至六十四輪隔離驗收)。

第 43 輪在一代 2.7.3.0 的簡中（`zh_CN`）與英文（`en_US`）遊戲資源下，用同一存檔的隔離副本核對介面切換、台詞、草稿與整槽備份還原。其他版本、實際第三方模組與遊戲內事件尚待驗證。

發掘清單另計。同一筆線索可以同時有對話和腳本引用。只見生物檔表示本次掃描僅找到該類來源。清單可能包含一般旗標、怪物或多人共用代號。安裝版本、模組、獨立 DLC 封包、使用者目錄、動態名稱及尚未辨識的語法都會影響結果。

## 崔斯特與跨代繼承

**一代殺過崔斯特，二代重逢會怎樣？** 可以把一代的遭遇、死亡計數、隊伍裝備和二代的重逢條件放在一起查。

1. 在主視窗選《柏德之門 2》的**目標槽**，進入「世界狀態與遊戲變數 → 跨代繼承」，按「選擇一代來源…」。這份來源只供讀取。
2. 開啟「繼承總覽…」或「查看崔斯特紀錄…」，核對兩代的死亡計數、冰亡、閃光、秘銀鎖子甲與二代裝備標記 `BG1DRIZZTITEM`。三件裝備共用這個標記。
3. 要帶入支援的欄位，先勾選並核對二代的預計值，再按「帶入勾選項目」。要單獨調整二代的崔斯特紀錄，從明細選「調整二代紀錄…」，預覽後套用至草稿。

四個跨代欄位為 `NEERA_ROMANCE`、`DORN_ROMANCE_2`、`RASAAD_ROMANCE`、`BD_HAVE_SOD`。另可查 15 件物品的條件，檢查範圍限隊伍直接持有的物品，不含容器內容。調整標記不會搬移或發放物品。

切換一代來源時，如果修改器無法從路徑辨識遊戲，請先確認來源。查閱時若發現來源已變更，請重新選擇。若二代目標已變更，明細會標示載入時的紀錄與草稿，請重載後再調整。

一代的死亡計數不會直接複製到二代。二代的 `DRIZZT` 與墓園的 `C6DRIZZ2` 分開記錄。計數不能證明擊殺者，改成 0 也不會復活人物。已結束的對話未必能重播。

**同名也可能引發另一段對話。** 二代原版另有一段開場，會檢查主角是否名叫 Drizzt 或 Drizzt Do'Urden、是否為精靈，以及聲望是否低於 12。這段對話不查裝備旗標或死亡計數。只憑這些紀錄，無法判定復仇已觸發或哪段開場會先出現。

跨代帶入已用存檔副本驗證。遊戲自然匯入後的重逢、物品發放與事件觸發仍待實機驗證，詳見[遊戲內待驗項目](DevelopmentPlan.md#遊戲內待驗項目)。

## 比較進度與修改變數

- **比較同款遊戲的兩份進度**　先開要改的槽，再按「比較存檔…」選唯讀對照槽。要帶入部分差異，按「帶入差異…」勾選，經「預覽已選」核對後再「套用至草稿」。
- **直接改一筆**　在「變數與事件」搜尋中文名稱或代碼。可新增、修改或刪除全域整數。**沒有紀錄、明確的 0、待刪除是三種不同狀態。**
- **儲存前複查**　在「修改紀錄」核對草稿，按「檢查進度…」查重疊的分支和受影響的判斷。可逐筆復原，批次操作則共用最近一批的復原紀錄。最後再按主視窗的儲存按鈕。

## 自製物品

從「物品圖鑑」找一件攻擊方式接近的裝備，按「以此物品為範本」。在「物品設計」調整數值，用「檢視與編輯效果…」查看參數與效果預覽。編輯器提供 368 個效果代碼的繁中與英文參數說明，包含未開放新增的保留代碼。舉例來說，搜尋「指定生物傷害」並選擇 `#179`，參數一選對象，參數二填傷害加值。

要讓隊員拿到這件裝備，依序完成四步。

| 操作 | 改動位置與影響 |
| --- | --- |
| ① 儲存物品 | 保留設計稿，存放在修改器旁的「物品設計」資料夾。 |
| ② 套用到遊戲 | 將物品定義安裝到指定遊戲。沿用同一代碼更新時，其他持有這件裝備的存檔也會讀到新定義。 |
| ③ 加入存檔 | 把已套用的物品放進目前隊員的背包草稿。 |
| ④ 儲存存檔 | 寫入本機槽。Steam 雲端副本請改用「另存本機新槽…」。 |

要移到另一台電腦，可在已儲存的設計上按右鍵，選「匯出 WeiDU 模組…」。請在目標遊戲安裝對應物品資源，再讀取持有該物品的存檔。

### 一代的龍矛圍城與自訂文字

只需要改數值時，可勾選「沿用遊戲名稱與說明」。首次會使用範本文字，自訂名稱和故事仍留在設計稿。

若安裝中有單一未合併的 `sod-dlc.zip`，又需要新增文字，請先關閉遊戲、等平台更新完成、核對圖鑑語系，取消上述勾選，再按「套用到遊戲 → 整合並套用」。修改器已隨附所需工具，會先備份整份安裝，再整合及套用物品。

> **整合會改動遊戲共用資源與文字表，重啟後影響所有存檔。** 若有其他模組、文字表衝突或整合中斷，請先查看[使用說明第四節](使用說明.txt)的空間需求、適用條件與完整還原方式。只查任務或編輯存檔無須為此整合 DLC。

## 備份與還原

- **剛刪錯物品**　在這位隊員的背包再次變更或儲存前，按「復原刪除」取回最近一次刪除的物品。
- **存檔被遊戲或其他程式更新**　先記下草稿，按「重新載入」或 `F5`，對照新進度再輸入。不要直接覆蓋另一份新進度。
- **已經寫回本機槽**　按「開啟備份」，核對遊戲、時間及槽名。關閉遊戲和修改器，先將現有進度移到別處保留。還原後重新載入，核對隊員與數值。
  - **完整槽**　若本機 GAM 所在資料夾有 `.sav`，即使直接開啟 GAM，也會備份整槽。把完整的備份槽資料夾放回該遊戲的存檔根目錄，避免混用新舊檔案。
  - **單一檔案**　只有原先開啟的 GAM 沒有同目錄的 SAV 時，才單獨將備份 GAM 放回原位置。備份路徑中任何一層資料夾以 `.partial` 結尾，都代表這份備份尚未確認完整，請勿用來還原。
- **儲存中斷或無法重讀**　先保留現況，核對主窗的存檔路徑、原槽和備份。若是雲端另存，也要查看本機有沒有新槽。已寫入就重開該槽核對，結果不明時請勿重送。重新開啟雲端來源後再另存，可能建立第二個槽。
- **還原自製物品或 DLC 整合**　套用同代碼物品會影響所有引用它的存檔。套用前請另備份整份遊戲安裝，含文字表。還原時關閉遊戲和修改器，將現有安裝移到別處保留，再把完整備份複製回原路徑。龍矛整合使用安裝目錄旁已核對完成的整合前備份。存檔與物品定義需配對還原。

## 近期更新

**[v1.1.0 整體任務判讀](DevelopmentPlan.md#v110-功能凍結與正式版驗收)**　相較於 v1.0.1 新增一代 193 條、二代 151 條及冰風之谷 49 條。可查多項收集進度、同值分支及互相矛盾的結局。涵蓋條數只計有判讀規則的攻略，實際結果取決於存檔和本機遊戲資料。

英文介面會分別提示其他修改器正在建立本機槽，或本機槽號已用盡。更新時請使用新資料夾，避免沿用之前的執行檔。

**[v1.0.1 遊戲攻略與任務樹](DevelopmentPlan.md#v101-遊戲攻略與任務樹)**　從首頁查任務或 NPC，點選任務樹節點查看條件及分支。樹頂可直接跳到已存進度或下一步。遊戲存回目前槽位時自動更新，另存新槽後請在主窗重新選槽。

| 功能 | 開發紀錄 |
| --- | --- |
| 從目前存檔查看可能的下一步，分辨同值分支 | [第 23 輪 · 動態攻略](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/pull/35) |
| 掃描尚未收錄的劇情和 NPC，追查實際來源 | [第 24 輪 · 發掘線索](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/pull/36) |
| 從人物履歷跨篇，回到原先選取的分支 | [第 25 輪 · 跨篇返回](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/pull/37) |
| 依對話、腳本和生物檔篩選候選，查物品及擇一條件，對照阿肯恩與傑米恩的原文 | [第 26～28 輪 · 線索與攻略](DevelopmentPlan.md#第二十六至二十八輪開發規格) · [PR #39](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/pull/39) |
| 從雙方履歷追查五組衝突，預覽蒂拉的回報前置，分辨崔斯特跨代紀錄及同名遭遇 | [第 29～31 輪 · 人物與分支](DevelopmentPlan.md#第二十九至三十一輪開發規格) · [PR #39](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/pull/39) |
| 分開查同值的寫入與讀取，從履歷回到跨篇前的節點，核對兩種語系的備份還原 | [第 32～34 輪 · 進度診斷與相容性](DevelopmentPlan.md#第三十二至三十四輪開發規格) · [PR #40](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/pull/40) |
| 切換繁中與英文，保留草稿、人物、任務節點和攻略來源 | [第 35～37 輪 · 雙語介面](DevelopmentPlan.md#第三十五至三十七輪開發規格) · [PR #41](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/pull/41) |
| 英文存檔對照、角色及物品編輯、NPC 標題與英文搜尋、漏譯檢查 | [第 38～40 輪 · 編輯與英文資料](DevelopmentPlan.md#第三十八至四十輪開發規格) · [PR #42](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/pull/42) |
| 兩代人物簡介、46 張流程、進階效果指南及動態提示 | [第 41～43 輪 · 英文劇情與效果](DevelopmentPlan.md#第四十一至四十三輪開發規格) · [PR #43](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/pull/43) |
| 查《冰風之谷》三篇任務、人物、前置及下一步 | [第 44～46 輪 · 冰風之谷雙語攻略](DevelopmentPlan.md#第四十四至四十六輪開發規格) · [PR #44](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/pull/44) |
| 查營門替代回應、魔嘴、支線與人物關係 | [第 47～49 輪 · 冰風之谷進度與關係圖](DevelopmentPlan.md#第四十七至四十九輪開發規格) · [PR #45](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/pull/45) |
| 查回報結果、袋內線索、製盾時間與三篇支線 | [第 50～52 輪 · 冰風之谷完成判讀與雙語攻略](DevelopmentPlan.md#第五十至五十二輪開發規格) · [PR #46](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/pull/46) |
| 查製盾報價、附魔、結算、袋中袋及同一位隊員的對話資格 | [第 53～55 輪 · 冰風之谷委託、對話與三篇支線](DevelopmentPlan.md#第五十三至五十五輪開發規格) · [PR #48](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/pull/48) |
| 依人物、夥伴、任務或變數找分支，按已存進度篩選並自動更新圖 | [第 56～58 輪 · 攻略與變數查詢](DevelopmentPlan.md#攻略與變數查詢及進度同步規格) · [PR #49](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/pull/49) |
| 依已存進度分辨互斥、卡關和下一步，查二代跨代繼承條件 | [第 59～61 輪 · 劇情判讀與路線引導](DevelopmentPlan.md#第五十九至六十一輪隔離驗收) · [PR #50](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/pull/50) |
| 查堡壘結算、跨篇交接、夥伴與戀愛、錯過事件和多入口下一步 | [第 62～64 輪 · 跨篇任務及複合條件](DevelopmentPlan.md#第六十二至六十四輪隔離驗收) · [PR #51](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/pull/51) |

[逐步操作與還原](使用說明.txt) · [完整功能與限制](功能說明.md) · [開發計畫與驗收紀錄](DevelopmentPlan.md) · [歷次更新詳情](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/blob/d9bc50fb1bb1bbf162ec1e6c1fc514249a8817aa/README.md#近期更新)

v1.0.0 修正了不完整備份的辨識、雲端另存重試、空背包與效果表還原、首次套用自製物品中斷後的復原。三作各一組 Steam 2.7.3.0 隔離樣本通過遊戲內讀槽、換裝、另存再讀和還原。繁中及英文介面合計六組通過選檔、另存和開啟備份。詳見[封版規格](ReleaseSpecV1.md)與[驗收紀錄](DevelopmentPlan.md#第六十五至六十六輪封版驗收)。

## 手動建置

關閉修改器，在專案根目錄開啟 PowerShell，執行下列命令。建置完成後雙擊啟動器即可開啟。

```powershell
.\啟動修改器.cmd --build-only
```

也可以執行 `.\build.ps1`。若提示找不到編譯器，請檢查 Windows 的 .NET Framework 4.x 是否含 `csc.exe`。若提示找不到原始碼，請確認解壓後的資料夾內有 `src\Program.cs`。

### 隨附工具與授權

- **WeiDU 251.00**（Windows 64 位元）用於套用自製物品。[授權](tools/WeiDU/COPYING) · [來源與雜湊](tools/WeiDU/來源.txt) · [對應原始碼](tools/WeiDU/Source-v251.00.zip)
- **Argent77 的 [DLC Merger v2.1](https://github.com/Argent77/A7-DlcMerger/releases/tag/v2.1)** 用於整合《龍矛圍城》。隨附未修改的 `DlcMerger-v2.1.iemod`，依 [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) 授權。套件內含作者說明和解壓工具授權。SHA-256 為 `ea7584fd7285330cfaa52cfc217677ef4f8cf8151fdec666ea8af199e479db0e`。
