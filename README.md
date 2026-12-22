<p align="center"><img src="docs/images/savearc.png" width="80" height="80" alt="SaveArc"></p>
<h1 align="center">SaveArc</h1>
<p align="center">按任务和时间找回游戏进度，给重要选择留一份备份。</p>

**简体中文**　·　[繁體中文](README.zh-TW.md)　·　[English](README.en.md)　·　[Русский](README.ru.md)

## [⬇ 下载 Windows x64 便携版 · v1.0.0](https://github.com/amazing1102/SaveArc/releases/download/v1.0.0/SaveArc-v1.0.0-win-x64.zip)

**49.25 MiB**　·　[版本说明](https://github.com/amazing1102/SaveArc/releases/tag/v1.0.0)　·　[SHA-256 校验文件](https://github.com/amazing1102/SaveArc/releases/download/v1.0.0/SHA256SUMS.txt)　·　[MIT](LICENSE)

## 24 秒看懂 SaveArc · 自动备份与存档回退

https://github.com/user-attachments/assets/57d0f878-a5eb-4cc1-be30-f69fc1a2f789

![存档时间轴，按任务展开不同时间的备份](docs/images/timeline-zh-CN.png)

_以下截图均使用模拟存档。_

## 第一次使用

1. **确认兼容性。** 先在游戏内保存一次。SaveArc 支持 Windows x64 上通过兼容启动器管理的 GTA VI 剧情存档，需要一个匹配的玩家档案。具体格式见下方兼容说明。
2. **解压运行。** 下载上方 ZIP，完整解压到可写目录，双击 `SaveArc.exe`。便携版已包含 .NET 10 桌面运行时。升级时先退出旧版，把新版程序放在原有的 `备份库` 文件夹旁。
3. **确认备份生效。** 右上角可切换语言。检查底部显示“正在监控”，并在下一次游戏保存后确认时间轴出现新记录。关闭窗口后仍在系统托盘运行；重启电脑后需重新打开。

> [!TIP]
> 想保留某次剧情选择前的进度？先在游戏内保存，确认新记录出现，再点 **收藏** 或 **锁定**。SaveArc 只能备份游戏已写入的存档，无法强制保存，也无法恢复从未备份的检查点。极短时间内连续覆盖可能漏捕。

## 功能速览

| 想做什么 | 操作 |
| --- | --- |
| 找到同一任务的某次保存 | 点击任务名展开，或搜索 `摩西 17:17`。可组合任务、时间、版本和备注。 |
| 跨语言查找 | 输入 `Moses` 也能找到“摩西”。内置 109 条四语任务记录，悬停可查看原名。星号表示章节由任务名匹配，可用 **校正章节** 调整。进度百分比仅为估算。 |
| 标记关键节点 | 添加备注、收藏或锁定。锁定后需先解锁才能编辑或将其作为回退目标。 |
| 核对游戏画面 | 新存档产生时会尝试截取前台游戏窗口。若未成功，可用 **添加截图** 选择 PNG 或 JPEG。 |
| 转移备份 | **导出所选** 生成 ZIP，**导入备份** 仅添加到备份库。只导入可信文件。 |

## 回退和撤销

1. 完全退出游戏和启动器。首次操作前，建议另存一份完整的存档目录。
2. 选择目标记录，点击 **回退到所选存档**，核对任务名、时间和版本。
3. SaveArc 会校验备份并保留当前进度，再替换同一剧情槽位。玩家资料和设置保持不变。看到完成提示后再启动游戏。
4. 如选错记录，退出游戏及启动器，点击 **撤销上次回退**。若回退中断，先不要启动游戏，保留数据目录下的 `TimelineRecovery-*` 文件夹。

## 管理备份空间

打开 **空间统计与清理预览**，按任务查看占用和每份记录的保留原因。默认每 10 分钟留一份，可改为 5 分钟。每段任务的首尾、最近一小时、当前档、撤销节点、收藏、锁定和手动标注的记录均受保护。

![空间统计与清理预览，展示每个任务的备份数和占用](docs/images/storage-zh-CN.png)

“模拟移出”包含旧档，“实际移出”仅针对符合条件的新增自动备份。**暂存区仍占用磁盘空间**。选择**暂存区 → 取回选中项**即可放回时间轴并持续保护。

## 兼容性、隐私与故障排查

`Windows x64` · `7952987A` · `ASAV v2` · `SARC`

`%APPDATA%\app.skuza.vodka\launcher-config.json` → `paths.dataDir` → `7952987A\saves`

若看不到存档，检查启动器配置中的 `paths.dataDir` 和玩家目录，再点**重新扫描**。多个玩家档案、重定向目录或不兼容的格式可能阻止读取或回退。备份保存在本地，导出的 ZIP 可能包含游戏数据、截图和备注，请勿公开个人备份。

便携版没有数字签名。下载后可用 PowerShell 核对 SHA-256，与上方校验文件比较。

```powershell
Get-FileHash .\SaveArc-v1.0.0-win-x64.zip -Algorithm SHA256
```

<details>
<summary>从源码构建与测试</summary>

开发者使用 Windows 和 .NET 10 SDK，在仓库根目录运行以下命令。下载便携版的用户可跳过此步骤。

```powershell
dotnet build src -c Release
dotnet publish src -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o artifacts/release
```

[开发与任务名来源](docs/DEVELOPMENT.md) · [任务名称](src/missions.tsv)

</details>
