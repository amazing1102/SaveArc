<p align="center"><img src="docs/images/savearc.png" width="80" height="80" alt="SaveArc"></p>
<h1 align="center">SaveArc</h1>
<p align="center">Find a save by mission and time, then return to the moment before a choice.</p>

[简体中文](README.md)　·　[繁體中文](README.zh-TW.md)　·　**English**　·　[Русский](README.ru.md)

## [⬇ Download for Windows x64 · v1.0.0](https://github.com/amazing1102/SaveArc/releases/download/v1.0.0/SaveArc-v1.0.0-win-x64.zip)

**49.25 MiB**　·　[Release notes](https://github.com/amazing1102/SaveArc/releases/tag/v1.0.0)　·　[SHA-256 Checksums](https://github.com/amazing1102/SaveArc/releases/download/v1.0.0/SHA256SUMS.txt)　·　[MIT](LICENSE)

## SaveArc in 24 seconds · Backup and restore

https://github.com/user-attachments/assets/57d0f878-a5eb-4cc1-be30-f69fc1a2f789

![Save timeline with snapshots grouped by mission](docs/images/timeline-en.png)

_All screenshots use simulated saves._

## Quick start

1. **Check compatibility.** Save once in the game. SaveArc supports GTA VI story saves managed by a compatible Windows x64 launcher with one matching player profile. See the format requirements below.
2. **Extract and run.** Download the ZIP above, extract all files to a writable folder and run `SaveArc.exe`. The portable build includes the .NET 10 desktop runtime. To upgrade, exit the old app and put the new executable beside the existing `备份库` folder.
3. **Check your first backup.** Pick a language in the upper right. Look for **Monitoring** at the bottom. After the next in-game save, check for a new row on the timeline. Closing the window leaves SaveArc in the tray. Open it again after restarting Windows.

> [!TIP]
> Before a decision, save in the game and wait for a new row. Mark it as a **Favorite** or **Lock** it. SaveArc captures completed writes. It cannot force the game to save or recreate missing checkpoints. Rapid overwrites can be missed.

## Features

| Goal | How to do it |
| --- | --- |
| Find an earlier save | Click a mission to expand it, or search for `Moses 17:17`. Combine names, times, versions and notes. |
| Search across languages | Search for `摩西` to find *Moses*. The offline index covers 109 missions in four languages. Hover to see the original name. An asterisk marks a chapter inferred from a title. Use **Set chapter** to correct it. Progress is an estimate. |
| Mark a milestone | Add a note, star a save or lock it. Unlock a backup before editing or restoring it. |
| Check the scene | SaveArc tries to capture the foreground game window when it detects a new save. Use **Add image** to attach a PNG or JPEG manually. |
| Transfer a backup | **Export** creates a ZIP. **Import** adds it to the library without replacing the live save. Only import trusted files. |

## Restore a save or undo a restore

1. Exit the game and launcher completely. Before your first restore, make a separate copy of the entire save folder.
2. Select a row, choose **Restore selected** and verify the mission, time and version.
3. SaveArc checks the backup, preserves current progress and replaces only the matching story slot. Player data and settings stay intact. Wait for confirmation before starting the game.
4. To go back, close the game and launcher and choose **Undo restore**. If a restore is interrupted, keep the game closed and retain the `TimelineRecovery-*` folder in the game data directory.

## Manage storage

Open **Storage & cleanup** to see space by mission and the reason each save is kept. The default interval is 10 minutes, adjustable to 5. SaveArc protects the first and last save of each mission run, the last hour, current and undo points, favorites, locked saves and annotated entries.

![Storage preview showing backup counts and disk usage by mission](docs/images/storage-en.png)

The estimate includes old backups. Only eligible new automatic backups move to staging. **Staged files still use disk space.** Choose **Staging → Retrieve** to return a save to the timeline and protect it from future staging.

## Compatibility, privacy and troubleshooting

`Windows x64` · `7952987A` · `ASAV v2` · `SARC`

`%APPDATA%\app.skuza.vodka\launcher-config.json` → `paths.dataDir` → `7952987A\saves`

If saves are missing, verify the launcher's `paths.dataDir` and the player folder, then choose **Rescan**. Multiple profiles, redirected folders and incompatible formats can block capture or restore. Backups stay local. Exported ZIPs may include game data, screenshots and notes. Keep personal archives private.

The portable build is unsigned. To verify the download, run this in PowerShell and compare the SHA-256 value with the checksums above.

```powershell
Get-FileHash .\SaveArc-v1.0.0-win-x64.zip -Algorithm SHA256
```

<details>
<summary>Build and test from source</summary>

Developers can use the .NET 10 SDK on Windows to build from the repository root. Skip this step if you downloaded the portable build.

```powershell
dotnet build src -c Release
dotnet publish src -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o artifacts/release
```

[Development and mission references](docs/DEVELOPMENT.md) · [Mission names](src/missions.tsv)

</details>
