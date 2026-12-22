using System.Text.Json;
using System.Text.RegularExpressions;

record Rules(DateTime Started, HashSet<string> Preserved, int Minutes = 10, bool Auto = true);
record PlanRow(Entry Item, long Bytes, long ImageBytes, string Reason, bool Legacy)
{
    public bool Candidate => Reason == "间隔内";
    public bool Move => Candidate && !Legacy;
}
partial class Vault
{
    public static string MatchChapter(string title) => Missions.Chapter(title);
    string RulesPath => Path.Combine(Library, "保留策略.json");
    public string Bin => Path.Combine(Library, "暂存区");
    public Rules Policy()
    {
        if (!File.Exists(RulesPath))
        {
            var initial = new Rules(DateTime.UtcNow, Archives().Select(p => Path.GetFileName(p)).ToHashSet());
            WritePolicy(initial); return initial;
        }
        Plain(RulesPath);
        var r = JsonSerializer.Deserialize<Rules>(File.ReadAllBytes(RulesPath))!;
        Check(r.Started != default && r.Preserved != null && r.Minutes is 5 or 10, T("保留配置异常，已暂停整理"));
        return r;
    }
    public void WritePolicy(Rules r) => Atomic(RulesPath, JsonSerializer.SerializeToUtf8Bytes(r));
    public static string Volume(long bytes) => bytes >= 1073741824 ? $"{bytes / 1073741824d:F2} GiB" : $"{bytes / 1048576d:F2} MiB";
    public static Dictionary<string, string> Sample(IEnumerable<Entry> entries, int minutes)
    {
        Dictionary<string, string> reasons = new();
        foreach (var slot in entries.GroupBy(e => e.Slot))
        {
            Entry? prev = null; DateTime anchor = default;
            foreach (var e in slot.OrderBy(e => e.Saved).ThenBy(e => e.Created))
            {
                if (prev == null || prev.Title != e.Title)
                {
                    if (prev != null) reasons[prev.Id] = "任务末份";
                    anchor = e.Saved; reasons[e.Id] = "任务首份";
                }
                else if ((e.Saved - anchor).TotalMinutes >= minutes)
                {
                    anchor = e.Saved; reasons[e.Id] = $"每 {minutes} 分钟";
                }
                else reasons[e.Id] = "间隔内";
                prev = e;
            }
            if (prev != null) reasons[prev.Id] = "任务末份";
        }
        return reasons;
    }
    public List<PlanRow> Plan(Rules rules, HashSet<string> live, string? draft = null)
    {
        var all = Archives().Select(Metadata).OrderByDescending(e => e.Saved).ToList();
        var reasons = Sample(all, rules.Minutes);
        var undo = Path.Combine(Library, "上次回退.json");
        var last = File.Exists(undo) ? File.ReadAllText(undo) : null;
        var cutoff = DateTime.UtcNow.AddHours(-1);
        List<PlanRow> rows = [];
        foreach (var e in all)
        {
            var m = Flags(e); var path = Folder(e);
            var files = new DirectoryInfo(path).GetFiles();
            var extra = files.Any(f => !Names.Contains(f.Name) && f.Name is not ("preview.jpg" or "info.json" or "marks.json" or "note.txt")) || Directory.EnumerateDirectories(path).Any();
            var legacy = rules.Preserved.Contains(e.Id) || e.Created <= rules.Started;
            var why = live.Contains(e.Id) ? "当前存档" : e.Id == last ? "撤销节点" : m.Locked ? "已锁定" : m.Favorite ? "已收藏" :
                m.Chapter != 0 || e.Id == draft || !string.IsNullOrEmpty(Note(e)) ? "手动标注" : e.Source != "自动备份" ? "非自动备份" :
                extra ? "含其他文件" : e.Saved >= cutoff || (!legacy && e.Created >= cutoff) ? "最近 1 小时" : reasons[e.Id];
            rows.Add(new(e, files.Sum(f => f.Length), files.Where(f => f.Name == "preview.jpg").Sum(f => f.Length), why, legacy));
        }
        return rows;
    }
    public int Collect(HashSet<string> allowed, string? draft = null)
    {
        if (allowed.Count == 0) return 0;
        var policy = Policy(); GuardLive();
        var keep = new HashSet<string>();
        foreach (var dir in Directory.GetDirectories(Live, "SARC*"))
        {
            var now = Current(Path.GetFileName(dir)); Load(Metadata(Folder(now.Info))); keep.Add(now.Info.Id);
        }
        Check(keep.Count > 0, T("无法核对当前存档，已跳过整理"));
        var move = Plan(policy, keep, draft).Where(p => p.Move && allowed.Contains(p.Item.Id)).ToArray();
        if (move.Length == 0) return 0;
        Directory.CreateDirectory(Bin); Plain(Bin);
        foreach (var r in move)
        {
            var e = r.Item; Load(e); Editable(e);
            Check(!policy.Preserved.Contains(e.Id) && e.Created > policy.Started && !Flags(e).Favorite);
            var target = Path.Combine(Bin, e.Id);
            if (!Directory.Exists(target)) Directory.Move(Folder(e), target);
        }
        return move.Length;
    }
    public List<Entry> Staged()
    {
        var result = new List<Entry>(); if (!Directory.Exists(Bin)) return result; Plain(Bin);
        foreach (var d in Directory.EnumerateDirectories(Bin))
        {
            Plain(d); var p = Path.Combine(d, "info.json"); Plain(p);
            var e = JsonSerializer.Deserialize<Entry>(File.ReadAllBytes(p))!;
            Check(Path.GetFileName(Folder(e)) == Path.GetFileName(d)); result.Add(e);
        }
        return result.OrderByDescending(x => x.Saved).ToList();
    }
    public void ReturnToLibrary(Entry e)
    {
        Plain(Bin); var to = Folder(e); var dir = Path.Combine(Bin, e.Id); Plain(dir);
        Check(!Directory.Exists(to), T("时间轴已有相同记录"));
        Check(Decode(e.Slot, e.Version, e.Saved, Parts(dir), e.Source).Info.Id == e.Id);
        var r = Policy(); r.Preserved.Add(e.Id); WritePolicy(r);
        Directory.Move(dir, to);
    }
}
