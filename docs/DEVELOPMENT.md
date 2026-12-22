# SaveArc development

## Build on Windows

Use the .NET 10 SDK from the repository root.

```powershell
dotnet build src -c Release
dotnet publish src -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o artifacts/release
```

For a UI smoke test, build using `dotnet build src -c Release -p:DefineConstants=SMOKE` and run the resulting executable from a disposable directory. It creates synthetic slots under the system temporary directory and writes four sets of preview images and a result file to the working directory. Rebuild without that flag for normal use.

## License

MIT. See [LICENSE](../LICENSE).


## Mission names

The offline table in `src/missions.tsv` contains chapter, Simplified Chinese, Traditional Chinese, English, Russian and optional search aliases. Names are matched independently of menu language. The original save and its metadata retain the exact stored title. Translations follow community guides and may differ from in-game strings.

References include [Antwen](https://www.antwen.cn/zh-TW/gta6/missions), [Paamu](https://paamu.com/zh-hant/games/grand-theft-auto-vi/guides/story-missions/), [GamesRadar](https://www.gamesradar.com/games/grand-theft-auto/gta-6-mission-list/), [Cybersport](https://www.cybersport.ru/tags/games/skolko-glav-i-missii-v-gta-vi) and [Wasted](https://wasted.guide/ru/missions/got-pills/).
