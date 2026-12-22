class Watcher : IDisposable
{
    readonly Vault vault;
    readonly AutoResetEvent signal = new(false);
    readonly Thread thread;
    readonly FileSystemWatcher events;
    volatile bool done;
    int force = 1;
    public readonly object Gate = new();
    public Action<HashSet<string>, string>? Updated;
    readonly Dictionary<string, (string stamp, string id)> cache = new();
    public Watcher(Vault v)
    {
        vault = v; events = new(v.Root) { IncludeSubdirectories = true, InternalBufferSize = 65536, NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size };
        events.Changed += Wake; events.Created += Wake; events.Renamed += Wake; events.Deleted += Wake;
        events.Error += (_, _) => Refresh();
        thread = new Thread(Loop) { IsBackground = true };
    }
    void Wake(object? sender, FileSystemEventArgs e)
    {
        if (e.FullPath.Contains("SARC", StringComparison.OrdinalIgnoreCase) || e.Name?.StartsWith("saves") == true) signal.Set();
    }
    public void Start() { events.EnableRaisingEvents = true; thread.Start(); }
    public void Refresh() { Interlocked.Exchange(ref force, 1); signal.Set(); }
    void Loop()
    {
        int ticks = 0; string previous = "";
        while (!done)
        {
            var full = Interlocked.Exchange(ref force, 0) == 1 || ++ticks % 60 == 0;
            string warning = ""; var current = new HashSet<string>();
            try
            {
                lock (Gate)
                {
                    if (done) break;
                    if (full) cache.Clear();
                    var seen = new HashSet<string>();
                    void Scan(string dir, bool live)
                    {
                        Vault.Plain(dir);
                        foreach (var slot in Directory.GetDirectories(dir, "SARC*"))
                        {
                            Vault.Plain(slot);
                            foreach (var ver in Directory.GetDirectories(slot, "v*"))
                            {
                                try
                                {
                                    Vault.Plain(ver);
                                    var stamp = string.Join(";", Vault.Names.Select(n => { var f = new FileInfo(Path.Combine(ver, n)); return $"{f.LastWriteTimeUtc.Ticks}-{f.Length}"; }));
                                    seen.Add(ver);
                                    if (!cache.TryGetValue(ver, out var state) || state.stamp != stamp || !Directory.Exists(Path.Combine(vault.Library, state.id)))
                                    {
                                        var first = Vault.ReadVersion(ver, live ? "自动备份" : "历史备份");
                                        if (live)
                                        {
                                            Thread.Sleep(65);
                                            if (first.Info.Id != Vault.ReadVersion(ver, "").Info.Id) throw new IOException(T("写入中"));
                                        }
                                        var fresh = live && !Directory.Exists(vault.Folder(first.Info)); var keep = vault.Keep(first); if (fresh) Picture.Capture(vault, keep);
                                        cache[ver] = (stamp, keep.Id);
                                    }
                                    if (live) current.Add(cache[ver].id);
                                }
                                catch (Exception ex) { warning = T("将自动重试 · ") + ex.Message; }
                            }
                        }
                    }
                    vault.GuardLive(); Scan(vault.Live, true);
                    foreach (var path in Directory.GetDirectories(vault.Root, "saves-backup-*"))
                    {
                        Vault.Plain(path);
                        var dir = Path.Combine(path, "saves", vault.Profile);
                        if (Directory.Exists(dir)) Scan(dir, false);
                    }
                    foreach (var path in cache.Keys.Except(seen).ToArray()) cache.Remove(path);
                    if (current.Count == 0 && warning == "") warning = T("未发现完整剧情槽位，请检查存档目录");
                }
            }
            catch (Exception ex) { warning = T("备份未完成 · ") + ex.Message; }
            var key = string.Join(",", current.Order()) + warning + cache.Count;
            if (!done && (full || key != previous)) { previous = key; Updated?.Invoke(current, warning); }
            signal.WaitOne(1000);
        }
    }
    public void Dispose() { done = true; events.Dispose(); signal.Set(); if (thread.IsAlive) thread.Join(2000); }
}
