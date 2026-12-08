# 柏德之門與冰風之谷修改器

這是 Windows 上的存檔與物品編輯器，支援《柏德之門 1：加強版》、《柏德之門 2：加強版》和《冰風之谷：加強版》。可切換遊戲、自動追蹤本機存檔、編輯隊伍與背包，以及設計和套用自製物品。

## 建置與使用

在 Windows 的 PowerShell，於倉庫根目錄執行：

```powershell
.\build.ps1
```

腳本使用 Windows 的 .NET Framework 4.x C# 編譯器，會在根目錄產生「柏德之門與冰風之谷修改器.exe」。開啟執行檔時，請將 `tools` 保留在同一層。

參閱[使用說明](使用說明.txt)，了解存檔追蹤、備份、自製物品及遊戲套用方式。套用功能使用 WeiDU 251.00，其[授權](tools/WeiDU/COPYING)、[來源與雜湊](tools/WeiDU/來源.txt)和對應原始碼存於 `tools/WeiDU`。
