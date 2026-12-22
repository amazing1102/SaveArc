partial class MainWindow
{
    readonly HashSet<string> expanded = new();
    Button fold = null!;
    List<PlanRow> report = [];
    DateTime nextReview = DateTime.MinValue;
    bool viewing;
    readonly System.Windows.Forms.Timer scheduler = new() { Interval = 60000 };
    Control ToolsRow()
    {
        fold = B(T("全部展开"), () =>
        {
            if (entries.All(e => expanded.Contains(e.Title))) expanded.Clear();
            else foreach (var e in entries) expanded.Add(e.Title);
            Render();
        });
        grid.CellClick += (_, cell) =>
        {
            if (cell.ColumnIndex != 1 || cell.RowIndex < 0 || grid.Rows[cell.RowIndex].Tag is not Entry e) return;
            if (!expanded.Add(e.Title)) expanded.Remove(e.Title); Render();
        };
        scheduler.Tick += (_, _) => { if (!viewing) watcher.Refresh(); };
        scheduler.Start(); FormClosed += (_, _) => scheduler.Dispose();
        return Row(summary, fold, B(T("空间统计与清理预览"), () => Try(Space), true));
    }
    void Review()
    {
        if (viewing) return;
        var rules = vault.Policy();
        string? draft = dirty ? Selected?.Id : null;
        report = vault.Plan(rules, active, draft);
        if (warning != "" || !rules.Auto || active.Count == 0 || DateTime.UtcNow < nextReview) return;
        nextReview = DateTime.UtcNow.AddMinutes(1);
        var ids = report.Where(p => p.Move).Select(p => p.Item.Id).ToHashSet();
        if (ids.Count == 0) return;
        lock (watcher.Gate)
        {
            lock (vault) vault.Collect(ids, draft);
        }
        report = vault.Plan(rules, active, draft);
    }
    void Space()
    {
        using var dlg = new Form { Text = T("备份空间与智能保留"), StartPosition = FormStartPosition.CenterParent, ClientSize = new(1110, 682), MinimumSize = new(960, 610), BackColor = Paper, Font = F(10), ForeColor = Ink };
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 7, ColumnCount = 1, Padding = new(16) };
        panel.ColumnStyles.Add(new(SizeType.Percent, 100)); dlg.Controls.Add(panel);
        foreach (int h in new[] { 56, 49, 76, 0, 49, 46, 50 }) panel.RowStyles.Add(h == 0 ? new(SizeType.Percent, 100) : new(SizeType.Absolute, h));
        var heading = L("", 12, Color.White, true); heading.BackColor = Navy; heading.Padding = new(12, 0, 0, 0); panel.Controls.Add(heading, 0, 0);
        var rules = vault.Policy(); var auto = new CheckBox { Text = T("自动整理新增备份"), Checked = rules.Auto, Dock = DockStyle.Fill, AutoSize = true };
        var freq = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 204, Margin = new(6, 10, 6, 0) };
        freq.Items.AddRange([T("每 5 分钟留一份"), T("每 10 分钟留一份")]); freq.SelectedIndex = rules.Minutes == 5 ? 0 : 1;
        var policyText = L(T("任务首尾、最近 1 小时、收藏和锁定始终保留"), 10, Ink, true);
        panel.Controls.Add(Row(policyText, auto, freq), 0, 1);
        var notice = L("", 10, Teal, true); panel.Controls.Add(notice, 0, 2);
        var tabs = new TabControl { Dock = DockStyle.Fill };
        DataGridView Table(string title, params string[] fields)
        {
            var page = new TabPage(title); tabs.TabPages.Add(page);
            var g = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, MultiSelect = false, RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, ColumnHeadersHeight = 42 };
            g.RowTemplate.Height = 35; g.DefaultCellStyle.SelectionBackColor = C("C6F0E7"); g.DefaultCellStyle.SelectionForeColor = Ink;
            g.AlternatingRowsDefaultCellStyle.BackColor = C("F4F8FA");
            foreach (var s in fields) { var col = g.Columns[g.Columns.Add(s, s)]; col.SortMode = DataGridViewColumnSortMode.NotSortable; col.FillWeight = s == T("保存时间") ? 175 : s == T("任务") ? 155 : s == T("份数") || s == T("版本") ? 64 : 100; }
            page.Controls.Add(g); return g;
        }
        var overview = Table(T("按任务统计"), T("任务"), T("份数"), T("总大小"), T("截图"), T("模拟移出"), T("实际移出"), T("移出大小"));
        var preview = Table(T("逐份预览"), T("任务"), T("保存时间"), T("版本"), T("大小"), T("保留规则"), T("本次处理"));
        var bin = Table(T("暂存区"), T("任务"), T("保存时间"), T("版本"), T("大小"));
        panel.Controls.Add(tabs, 0, 3);
        var hint = L(T("模拟移出包含升级前备份，仅供估算。实际移出仅针对新增自动备份。暂存仍占磁盘空间。"), 10, Muted);
        panel.Controls.Add(hint, 0, 4);
        var filter = new CheckBox { Text = T("仅查看模拟移出项"), Dock = DockStyle.Fill, AutoSize = true };
        var impact = L("", 10, Ink, true); panel.Controls.Add(Row(impact, filter), 0, 5);
        Button apply = null!, back = null!;
        List<PlanRow> rows = [];
        string Size(long n) => Vault.Volume(n);
        Rules Choice() => vault.Policy() with { Minutes = freq.SelectedIndex == 0 ? 5 : 10, Auto = auto.Checked };
        void Fill()
        {
            rows = vault.Plan(Choice(), active, dirty ? Selected?.Id : null);
            var staged = vault.Staged(); long used = 0;
            overview.Rows.Clear(); preview.Rows.Clear(); bin.Rows.Clear();
            foreach (var e in staged)
            {
                long bytes = new DirectoryInfo(Path.Combine(vault.Bin, e.Id)).GetFiles().Sum(f => f.Length); used += bytes;
                bin.Rows[bin.Rows.Add(Missions.Display(e.Title), e.Time, e.Version, Size(bytes))].Tag = e;
            }
            foreach (var group in rows.GroupBy(p => p.Item.Title).OrderByDescending(g => g.Sum(p => p.Bytes)))
            {
                overview.Rows.Add(Missions.Display(group.Key), group.Count(), Size(group.Sum(p => p.Bytes)), Size(group.Sum(p => p.ImageBytes)), group.Count(p => p.Candidate), group.Count(p => p.Move), Size(group.Where(p => p.Move).Sum(p => p.Bytes)));
            }
            foreach (var p in rows.Where(p => !filter.Checked || p.Candidate))
            {
                var e = p.Item;
                int n = preview.Rows.Add(Missions.Display(e.Title), e.Time, e.Version, Size(p.Bytes), T(p.Reason), p.Legacy ? T("保护保留") : p.Move ? T("移入暂存区") : T("保留"));
                if (p.Move) preview.Rows[n].DefaultCellStyle.ForeColor = C("AF4B12");
            }
            var total = rows.Sum(x => x.Bytes); var shots = rows.Sum(x => x.ImageBytes);
            heading.Text = $"{T("时间轴")}  {Size(total)}    /    {T("存档及信息")}  {Size(total - shots)}    /    {T("截图")}  {Size(shots)}    /    {T("暂存")}  {Size(used)}";
            notice.Text = T("受保护的旧档与取回记录共 {0} 份。模拟可移出 {1} 份，合计 {2}。\n当前档、撤销节点、手动标注和导入记录也会保留。", rows.Count(r => r.Legacy), rows.Count(r => r.Candidate), Size(rows.Where(r => r.Candidate).Sum(r => r.Bytes)));
            impact.Text = T("实际移入暂存区  {0} 份  /  {1}       整理后时间轴  {2}", rows.Count(r => r.Move), Size(rows.Where(r => r.Move).Sum(r => r.Bytes)), Size(rows.Where(r => !r.Move).Sum(r => r.Bytes)));
            apply.Enabled = rows.Any(r => r.Move) && warning == "" && active.Count > 0;
            back.Enabled = staged.Count > 0;
        }
        back = B(T("取回选中项"), () => Try(() =>
        {
            if (tabs.SelectedIndex != 2) { tabs.SelectedIndex = 2; return; }
            if (bin.CurrentRow?.Tag is not Entry e) return;
            lock (watcher.Gate) vault.ReturnToLibrary(e);
            Fill(); watcher.Refresh();
        }));
        apply = B(T("整理新增备份"), () => Try(() =>
        {
            var ids = rows.Where(x => x.Move).Select(x => x.Item.Id).ToHashSet();
            if (!Ask(dlg, T("确认整理"), T("将预览中的 {0} 份新增备份移入暂存区？可从暂存区取回，保留旧档。", ids.Count))) return;
            lock (watcher.Gate) { vault.WritePolicy(Choice()); lock (vault) vault.Collect(ids, dirty ? Selected?.Id : null); }
            Fill(); watcher.Refresh();
        }));
        var save = B(T("保存策略"), () => Try(() => { vault.WritePolicy(Choice()); nextReview = DateTime.MinValue; dlg.Close(); }), true);
        panel.Controls.Add(Row(L(T("暂存区可取回，取回后持续保护"), 9, Muted), back, apply, save, B(T("关闭"), dlg.Close)), 0, 6);
        freq.SelectedIndexChanged += (_, _) => Try(Fill); filter.CheckedChanged += (_, _) => { tabs.SelectedIndex = 1; Try(Fill); };
        viewing = true;
        try { Fill(); dlg.ShowDialog(this); } finally { viewing = false; watcher.Refresh(); }
    }
}
