# 柏德之門與冰風之谷修改器

這是 Windows 上的存檔與物品編輯器，支援《柏德之門 1：加強版》、《柏德之門 2：加強版》和《冰風之谷：加強版》。

## 近期更新

### 2026-12-09

- **效果預覽、參數說明與祝福修正**。368 個已辨識效果都有實際作用與兩個參數的填法。切換效果時會同步更新欄位提示，祝福（`#130`）也會依目前數值顯示命中、武器傷害與士氣加成。 [PR #9](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/pull/9)
- **裝備範本與射擊資訊**。圖鑑能讀取的物品都可以作為範本，包括護甲、飾品、彈藥和測試武器。物品設計可查看彈藥需求、投射物和發射動畫，並可沿用 `GODBOW` 範本的免裝彈藥攻擊方式。 [PR #8](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/pull/8)
- **物品說明與效果編輯**。自製物品會合併相同數值的防禦加成，並以易讀的繁中描述免疫、觸發效果和使用限制。可依名稱或代碼搜尋效果，再直接選擇對象、模式、引用的遊戲資源及數值。 [PR #6](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/pull/6)
- **沿用遊戲文字與彈藥設定**。遊戲文字表被占用時，可勾選「沿用遊戲名稱與說明」來套用物品數值。自訂名稱和故事會保留在設計中。箭矢、弩矢及投石彈可從「彈藥使用設定…」調整使用上限和耗盡模式。 [PR #5](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/pull/5)
- **套用失敗後的復原**。文字表被占用時，會在寫入前提示。套用中斷且符合復原條件時，修改器會撤回未完成的變更，讓同一物品代碼可再次套用。 [PR #4](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/pull/4)

已套用的物品若要換成新版說明，請在「物品設計」開啟該物品，取消勾選「沿用遊戲名稱與說明」，再按「套用到遊戲」。

## 下載與開啟

1. 在 GitHub 頁面點 **Code → Download ZIP**，或直接[下載最新版 ZIP](https://github.com/reaganfue/baldurs-gate-icewind-dale-ee-editor/archive/refs/heads/main.zip)。
2. 將 ZIP **全部解壓縮**到電腦上的資料夾。
3. 雙擊 **「啟動修改器.cmd」**。第一次啟動會使用 Windows 的 .NET Framework 4.x C# 編譯器，在同一資料夾建置並開啟「柏德之門與冰風之谷修改器.exe」。之後可繼續雙擊啟動器。
4. 請將 `src` 和 `tools` 留在修改器資料夾內。套用自製物品時會使用 `tools` 中的 WeiDU。

## 第一次編輯

1. 用右上角「切換遊戲」選擇作品，再從上方「存檔槽」挑選要編輯的進度。選單會顯示隊伍人數和儲存時間。
2. 從「角色與隊伍」改角色資料，或到「角色背包」加入、刪除物品。自製物品請從「物品設計」處理。
3. 改完按「儲存存檔」。程式會備份原有本機存檔，再寫入修改。如果選的是 Steam 雲端副本，按「另存本機新槽…」，之後在遊戲內讀取有「編輯副本」字樣的槽位。

詳細步驟請見[使用說明](使用說明.txt)。各分頁能修改的欄位和適用範圍請見[功能說明](功能說明.md)。

## 手動建置

如需重新編譯，請先關閉修改器，再於專案根目錄執行 `.\啟動修改器.cmd --build-only`，或在 PowerShell 執行 `.\build.ps1`。兩者都會在同一資料夾輸出執行檔。

套用自製物品使用 WeiDU 251.00。其[授權](tools/WeiDU/COPYING)、[來源與雜湊](tools/WeiDU/來源.txt)和對應原始碼存於 `tools/WeiDU`。
