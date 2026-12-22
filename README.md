# SaveArc

A Windows desktop save manager for compatible ASAV v2 story slots. SaveArc keeps local snapshots, groups them by mission, and restores a selected slot after verifying it and backing up the current state.

**简体中文 · 繁體中文 · English · Русский**

## 使用

1. 在 Windows x64 上安装 .NET 10 桌面运行时。将 SaveArc.exe 放在可写目录。升级时将它放在原来的 `备份库` 文件夹旁边。
2. 先通过兼容的启动器建立游戏存档。打开 SaveArc，在右上角切换语言。关闭窗口后仍在系统托盘监控，重启电脑后需要重新打开。
3. 点击任务名称展开同名记录。可按任务、时间、版本和备注搜索，收藏、锁定或校正章节。百分比为估算，章节星号表示任务名匹配。任务名称按界面语言显示，支持跨语言搜索。悬停可核对存档原名，未匹配的名称和个人备注保持原文。
4. 完全退出游戏及启动器，再选择记录并确认还原。仅替换所选剧情槽位，保留玩家资料和设置。首次使用前建议另存完整存档目录。中断后请检查游戏数据下的 `TimelineRecovery-*` 文件夹。

## Compatibility and limitations

- Requires the existing Windows launcher configuration with a valid `paths.dataDir`, title `7952987A` and one matching player profile. The app reads four-part SARC saves. Incompatible formats, multiple profiles and redirected paths can prevent monitoring or restore.
- Only completed writes can be captured. Very rapid overwrites can be missed. No forced game saves or reconstruction of missing checkpoints.
- The storage preview keeps protected snapshots, mission boundaries, the last hour and 5- or 10-minute samples. Staged files still take disk space. Retrieve them from the staging tab.
- The chapter table matches localized titles with manual overrides. Reference: [GamerSky mission index](https://www.gamersky.com/handbook/202611/2252542.shtml). Progress is an unconfirmed header estimate.
- Automatic screenshots attempt to capture the foreground game window when a new save arrives. Capture can fail. Exports may contain screenshots, notes, and game data. Keep the library and exported files private. Only import trusted archives.
- No game files are distributed. The app works locally and does not upload backups.

## Build on Windows

Use the .NET 10 SDK from the repository root.

```powershell
dotnet build src -c Release
dotnet publish src -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o artifacts/release
```

For a UI smoke test, build using `dotnet build src -c Release -p:DefineConstants=SMOKE` and run the resulting executable from a disposable directory. It creates synthetic slots under the system temporary directory and writes four sets of preview images and a result file to the working directory. Rebuild without that flag for normal use.

## License

MIT. See [LICENSE](LICENSE).


## Mission names

The offline table in `src/missions.tsv` contains chapter, Simplified Chinese, Traditional Chinese, English, Russian and optional search aliases. Names are matched independently of menu language. The original save and its metadata retain the exact stored title. Translations follow community guides and may differ from in-game strings.

References include [Antwen](https://www.antwen.cn/zh-TW/gta6/missions), [Paamu](https://paamu.com/zh-hant/games/grand-theft-auto-vi/guides/story-missions/), [GamesRadar](https://www.gamesradar.com/games/grand-theft-auto/gta-6-mission-list/), [Cybersport](https://www.cybersport.ru/tags/games/skolko-glav-i-missii-v-gta-vi) and [Wasted](https://wasted.guide/ru/missions/got-pills/).
