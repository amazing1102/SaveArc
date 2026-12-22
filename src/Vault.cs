using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

record Entry(string Slot, string Version, DateTime Saved, string Title, string Id, string Source, DateTime Created)
{
    public string Number => Slot[..8];
    public string Time => Saved.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
}
record ImageSet(Entry Info, byte[][] Parts);
partial class Vault
{
    public readonly string Profile;
    public static readonly string[] Names = ["0", "1", "blobs", "manifest"];
    public readonly string Root, Library;
    public string Live => Path.Combine(Root, "saves", Profile);
    public static string Locate()
    {
        var config = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "app.skuza.vodka", "launcher-config.json");
        Check(File.Exists(config), T("请先通过启动器创建一个存档"));
        using var doc = JsonDocument.Parse(File.ReadAllText(config));
        var path = doc.RootElement.GetProperty("paths").GetProperty("dataDir").GetString();
        if (!Path.IsPathFullyQualified(path!)) throw new IOException(T("数据路径无效"));
        return Path.GetFullPath(Path.Combine(path!, "7952987A"));
    }
    public Vault(string root, string lib)
    {
        Root = Path.GetFullPath(root); Library = Path.GetFullPath(lib);
        if (Library.StartsWith(Root, StringComparison.OrdinalIgnoreCase) || Root.StartsWith(Library, StringComparison.OrdinalIgnoreCase)) throw new IOException(T("备份库必须独立于游戏目录"));
        var saves = Path.Combine(Root, "saves");
        Check(Directory.Exists(saves), T("请先通过启动器创建一个存档"));
        Plain(saves);
        var accounts = Directory.GetDirectories(saves).Where(d => Regex.IsMatch(Path.GetFileName(d), "^[0-9a-fA-F]{16}$")).ToArray();
        foreach (var account in accounts) Plain(account);
        var profiles = accounts.SelectMany(d => Directory.GetDirectories(d, "*-00007952987a")).ToArray();
        Check(profiles.Length == 1, T("未找到唯一玩家目录，请检查存档路径"));
        Profile = Path.GetRelativePath(saves, profiles[0]);
        Directory.CreateDirectory(Library);
        Plain(Library);
    }
    public static void Check(bool ok, string msg = "存档不完整或格式不匹配") { if (!ok) throw new InvalidDataException(T(msg)); }
    public static void Plain(string path)
    {
        Check((File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0, T("拒绝操作链接或重定向目录 ") + path);
    }
    static void SlotOK(string slot) => Check(Regex.IsMatch(slot, @"\ASARC00(?:0[0-9]|1[0-5])~[0-9a-fA-F]{16}\z"));
    static void VerOK(string version) => Check(Regex.IsMatch(version, @"\Av[0-9]{1,18}\z"));
    public static ImageSet Decode(string slot, string version, DateTime time, byte[][] parts, string source)
    {
        SlotOK(slot); VerOK(version);
        var b = parts[0]; var h = parts[1];
        Check(b.Length > 368 && h.Length == 296 && parts[2].AsSpan().SequenceEqual(new byte[] { 2, 0, 0, 0 }));
        int D(int off) => BitConverter.ToInt32(b, off);
        Check(b.AsSpan(0, 4).SequenceEqual("ASAV"u8) && D(4) == 2 && D(8) == 1 && D(12) == 3 && D(20) == 368 && D(360) == b.Length);
        Check(BitConverter.ToInt32(h) == 6 && BitConverter.ToInt32(h, 4) == b.Length && h.AsSpan(16, 8).SequenceEqual(b.AsSpan(32, 8))
             && h.AsSpan(28, 8).SequenceEqual(b.AsSpan(24, 8)) && h.AsSpan(36, 256).SequenceEqual(b.AsSpan(40, 256)), T("主体和描述文件不一致，等待写入完成"));
        var name = slot[..8]; Check(Encoding.ASCII.GetString(b, 296, 8) == name);
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms, Encoding.UTF8, true);
        foreach (var s in new[] { name, name, "Save Game Data", "Save Game Header" }) { w.Write(s.Length); w.Write(Encoding.ASCII.GetBytes(s)); }
        Check(parts[3].AsSpan().SequenceEqual(ms.ToArray()));
        var title = Encoding.Unicode.GetString(b, 40, 256).Split('\0')[0].Replace("(自动保存)", "").Trim();
        if (title.Length == 0) title = "未命名任务";
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        digest.AppendData(Encoding.UTF8.GetBytes(slot + "/" + version + "/" + time.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        foreach (var p in parts) digest.AppendData(p);
        var id = Convert.ToHexString(digest.GetHashAndReset());
        return new(new(slot, version, time, title, id, source, DateTime.UtcNow), parts);
    }
    static byte[] ReadPart(string path, int i)
    {
        Plain(path); using var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        Check(f.Length > 0 && f.Length <= (i == 0 ? 33554432 : 4096));
        byte[] bytes = new byte[(int)f.Length]; f.ReadExactly(bytes); return bytes;
    }
    static byte[][] Parts(string dir) => Names.Select((n, i) => ReadPart(Path.Combine(dir, n), i)).ToArray();
    public static ImageSet ReadVersion(string dir, string source)
    {
        var slot = Directory.GetParent(dir)!.Name;
        Plain(dir); Plain(Path.GetDirectoryName(dir)!);
        var file = Path.Combine(dir, "0"); var t = File.GetLastWriteTimeUtc(file);
        var parts = Parts(dir);
        Check(t == File.GetLastWriteTimeUtc(file));
        return Decode(slot, Path.GetFileName(dir), t, parts, source);
    }
    public string Folder(Entry e)
    {
        Check(Regex.IsMatch(e.Id, @"\A[A-F0-9]{64}\z")); return Path.Combine(Library, e.Id);
    }
    public IEnumerable<string> Archives() => Directory.EnumerateDirectories(Library).Where(x => Regex.IsMatch(Path.GetFileName(x), @"\A[A-F0-9]{64}\z"));
    public Entry Metadata(string dir)
    {
        Plain(dir); var info = Path.Combine(dir, "info.json"); Plain(info);
        Check(new FileInfo(info).Length < 8192);
        var e = JsonSerializer.Deserialize<Entry>(File.ReadAllText(info))!;
        Check(e != null && Folder(e) == dir); SlotOK(e!.Slot); VerOK(e.Version); return e;
    }
    public ImageSet Load(Entry e)
    {
        var dir = Folder(e); var m = Metadata(dir); Check(e == m, T("备份信息已变化，请刷新"));
        var copy = Decode(e.Slot, e.Version, e.Saved, Parts(dir), e.Source);
        Check(copy.Info.Id == e.Id && copy.Info.Title == e.Title, T("备份完整性校验失败")); return new(e, copy.Parts);
    }
    public Entry Keep(ImageSet set)
    {
        var e = set.Info; var dest = Folder(e);
        if (Directory.Exists(dest)) return Load(Metadata(dest)).Info;
        var tmp = Path.Combine(Library, ".new-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);
        for (int i = 0; i < Names.Length; i++) File.WriteAllBytes(Path.Combine(tmp, Names[i]), set.Parts[i]);
        File.WriteAllText(Path.Combine(tmp, "info.json"), JsonSerializer.Serialize(e));
        Check(Decode(e.Slot, e.Version, e.Saved, Parts(tmp), e.Source).Info.Id == e.Id);
        Directory.Move(tmp, dest); return e;
    }
    public string Note(Entry e) => File.Exists(Path.Combine(Folder(e), "note.txt")) ? File.ReadAllText(Path.Combine(Folder(e), "note.txt")) : "";
    public void Note(Entry e, string text)
    {
        Editable(e); var path = Path.Combine(Folder(e), "note.txt");
        var tmp = path + "." + Guid.NewGuid().ToString("N");
        File.WriteAllText(tmp, text); File.Move(tmp, path, true);
    }
    public void Export(Entry e, string dest)
    {
        Load(e); using var f = new FileStream(dest, FileMode.CreateNew); using var z = new ZipArchive(f, ZipArchiveMode.Create);
        foreach (var name in Names.Append("info.json").Append("note.txt").Append("marks.json").Append("preview.jpg"))
        {
            var p = Path.Combine(Folder(e), name);
            if (File.Exists(p)) { Plain(p); z.CreateEntryFromFile(p, name, CompressionLevel.NoCompression); }
        }
    }
    public Entry Import(string path)
    {
        using var z = ZipFile.OpenRead(path);
        byte[] Read(string name)
        {
            var item = z.Entries.Single(x => x.FullName == name);
            Check(item.Length > 0 && item.Length <= (name == "0" ? 33554432 : name == "preview.jpg" ? 4194304 : 8192));
            using var f = item.Open(); var data = new byte[(int)item.Length]; f.ReadExactly(data); Check(f.ReadByte() == -1); return data;
        }
        var e = JsonSerializer.Deserialize<Entry>(Read("info.json"))!;
        var set = Decode(e.Slot, e.Version, e.Saved, Names.Select(Read).ToArray(), "导入");
        Check(e.Id == set.Info.Id); var exists = Directory.Exists(Folder(set.Info)); var kept = Keep(set); if (exists) return kept;
        if (z.GetEntry("note.txt")?.Length > 0 && Note(kept) == "") Note(kept, Encoding.UTF8.GetString(Read("note.txt")));
        if (z.GetEntry("preview.jpg") != null) { using var img = new MemoryStream(Read("preview.jpg")); Attach(kept, img); }
        if (z.GetEntry("marks.json") != null) SetFlags(kept, JsonSerializer.Deserialize<Mark>(Read("marks.json"))!);
        return kept;
    }
    public static void GameClosed()
    {
        foreach (var p in Process.GetProcesses())
        {
            using (p)
            {
                if (Regex.IsMatch(p.ProcessName, @"^(vodka(?:-launcher)?|game_scarlett_master|victory(?:-.*)?)$", RegexOptions.IgnoreCase))
                    throw new IOException(T("请先完全退出游戏和启动器，再进行回退。检测到") + " " + (p.ProcessName.Contains("launcher") ? "Launcher" : "Game"));
            }
        }
    }
    public void GuardLive()
    {
        for (var dir = new DirectoryInfo(Live); dir != null; dir = dir.Parent) Plain(dir.FullName);
        Plain(Library);
    }
    public ImageSet Current(string slot)
    {
        SlotOK(slot); GuardLive();
        var folder = Path.Combine(Live, slot); Plain(folder);
        var files = Directory.GetFileSystemEntries(folder);
        Check(files.Length == 1 && Directory.Exists(files[0]), T("目标槽位有多个版本或未知文件，已停止回退"));
        Check(Directory.GetFileSystemEntries(files[0]).Length == 4, T("槽位文件数量异常，已停止回退"));
        return ReadVersion(files[0], "回退前");
    }
    public Entry Restore(Entry target, string expected)
    {
        Editable(target); GameClosed(); var chosen = Load(target); var old = Current(target.Slot);
        Check(old.Info.Id == expected && expected != target.Id, T("当前存档已变化或与目标相同，请刷新"));
        var safety = Keep(old); Load(safety);
        var job = Path.Combine(Root, "TimelineRecovery-" + Guid.NewGuid().ToString("N"));
        var stage = Path.Combine(job, "new", target.Slot); var version = Path.Combine(stage, target.Version);
        var hold = Path.Combine(job, "original", target.Slot); var live = Path.Combine(Live, target.Slot);
        Directory.CreateDirectory(version); Directory.CreateDirectory(Path.GetDirectoryName(hold)!);
        for (int i = 0; i < Names.Length; i++)
        {
            var file = Path.Combine(version, Names[i]);
            using (var f = new FileStream(file, FileMode.CreateNew)) { f.Write(chosen.Parts[i]); f.Flush(true); }
            File.SetLastWriteTimeUtc(file, target.Saved);
        }
        Check(ReadVersion(version, "").Info.Id == target.Id);
        File.WriteAllText(Path.Combine(job, "restore.json"), JsonSerializer.Serialize(new { before = safety, after = target }));
        GameClosed(); Check(Current(target.Slot).Info.Id == expected, T("当前存档已变化，回退取消"));
        Directory.Move(live, hold);
        try
        {
            Check(ReadVersion(Path.Combine(hold, safety.Version), "").Info.Id == expected);
            Directory.Move(stage, live);
            Check(Current(target.Slot).Info.Id == target.Id);
        }
        catch (Exception error)
        {
            try
            {
                if (!Directory.Exists(stage) && Directory.Exists(live)) Directory.Move(live, stage);
                Directory.Move(hold, live);
            }
            catch { throw new IOException(T("回退中断，请勿启动游戏。原档保留在 ") + hold); }
            throw new IOException(T("回退未完成，已放回原档。") + error.Message);
        }
        return safety;
    }
}
