<p align="center"><img src="docs/images/savearc.png" width="80" height="80" alt="SaveArc"></p>
<h1 align="center">SaveArc</h1>
<p align="center">依任務和時間找回遊戲進度，為重要選擇保留一份備份。</p>

[简体中文](README.md)　·　**繁體中文**　·　[English](README.en.md)　·　[Русский](README.ru.md)

## [⬇ 下載 Windows x64 免安裝版 · v1.0.0](https://github.com/amazing1102/SaveArc/releases/download/v1.0.0/SaveArc-v1.0.0-win-x64.zip)

**49.25 MiB**　·　[版本說明](https://github.com/amazing1102/SaveArc/releases/tag/v1.0.0)　·　[SHA-256 校驗檔](https://github.com/amazing1102/SaveArc/releases/download/v1.0.0/SHA256SUMS.txt)　·　[MIT](LICENSE)

## 24 秒認識 SaveArc · 自動備份與存檔還原

https://github.com/user-attachments/assets/57d0f878-a5eb-4cc1-be30-f69fc1a2f789

![存檔時間軸，按任務展開不同時間的備份](docs/images/timeline-zh-TW.png)

_本頁截圖均使用模擬存檔。_

## 第一次使用

1. **確認相容性。** 先在遊戲內存檔一次。SaveArc 支援 Windows x64 上由相容啟動器管理的 GTA VI 劇情存檔，需要一個相符的玩家設定檔。格式詳見下方相容性說明。
2. **解壓縮並執行。** 下載上方 ZIP，完整解壓縮到可寫入的資料夾，按兩下 `SaveArc.exe`。免安裝版內含 .NET 10 桌面執行階段。升級前先結束舊版，將新版程式放在原有的 `备份库` 資料夾旁。
3. **確認備份生效。** 從右上角切換語言。確認下方顯示「正在監控」，並在下次存檔後檢查時間軸是否出現新紀錄。關閉視窗後程式仍會在系統匣執行；電腦重新開機後需再次開啟。

> [!TIP]
> 想保留做出選擇前的進度？先在遊戲中存檔，等新紀錄出現後再按 **收藏** 或 **鎖定**。SaveArc 只能備份遊戲已寫入的存檔，無法強制存檔或還原從未備份的檢查點。短時間內連續覆寫可能漏掉部分紀錄。

## 功能一覽

| 想做什麼 | 操作方式 |
| --- | --- |
| 尋找同一任務的特定存檔 | 點選任務名稱展開，或搜尋 `摩西 17:17`。可組合任務、時間、版本與備註。 |
| 跨語言搜尋 | 輸入 `Moses` 也能找到「摩西」。內建 109 筆四語任務資料，將滑鼠移到名稱上可查看原名。星號代表依任務名稱推定章節，可用 **校正章節** 調整。進度百分比僅供參考。 |
| 標記重要進度 | 加上備註、收藏或鎖定。若要編輯或還原已鎖定的備份，請先解鎖。 |
| 確認遊戲畫面 | 新存檔產生時，程式會嘗試擷取前景遊戲視窗。也可用 **添加螢幕截圖** 選擇 PNG 或 JPEG。 |
| 移轉備份 | 用 **匯出所選** 建立 ZIP。**匯入備份** 只會加入備份庫。請只匯入可信任的檔案。 |

## 還原與復原

1. 完全關閉遊戲與啟動器。第一次操作前，建議另存一份完整的存檔資料夾。
2. 選取目標紀錄，按 **還原到所選存檔**，核對任務名稱、時間與版本。
3. SaveArc 會驗證備份並保留當前進度，再替換同一劇情欄位。玩家資料與設定維持原狀。看到完成提示後再啟動遊戲。
4. 若選錯紀錄，關閉遊戲與啟動器後按 **撤銷上次還原**。若還原中斷，請先別啟動遊戲，保留資料目錄中的 `TimelineRecovery-*` 資料夾。

## 管理備份空間

開啟 **空間統計與清理預覽**，依任務查看占用空間和保留原因。預設每 10 分鐘保留一份，可改成 5 分鐘。每段任務的首尾、最近一小時、目前存檔、復原點、收藏、鎖定與手動標註的紀錄都會保留。

![空間統計與清理預覽，列出各任務的備份數及大小](docs/images/storage-zh-TW.png)

「模擬移出」包含舊檔，「實際移出」只針對符合條件的新增自動備份。**暫存區仍占用磁碟空間**。選取**暫存區 → 取回選中項**可將備份放回時間軸並持續保護。

## 相容性、隱私與疑難排解

`Windows x64` · `7952987A` · `ASAV v2` · `SARC`

`%APPDATA%\app.skuza.vodka\launcher-config.json` → `paths.dataDir` → `7952987A\saves`

找不到存檔時，請檢查啟動器設定中的 `paths.dataDir` 與玩家資料夾，再按**重新掃描**。多個玩家設定檔、重新導向的目錄或不相容的格式可能使讀取或還原失敗。備份儲存在本機，匯出的 ZIP 可能包含遊戲資料、截圖與備註，請勿公開個人備份。

免安裝版尚未數位簽署。下載後可用 PowerShell 計算 SHA-256，並與上方校驗檔比對。

```powershell
Get-FileHash .\SaveArc-v1.0.0-win-x64.zip -Algorithm SHA256
```

<details>
<summary>從原始碼建置與測試</summary>

開發者可在 Windows 安裝 .NET 10 SDK，從專案根目錄執行下列命令。免安裝版使用者可略過。

```powershell
dotnet build src -c Release
dotnet publish src -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o artifacts/release
```

[開發與任務名稱來源](docs/DEVELOPMENT.md) · [任務名稱](src/missions.tsv)

</details>
