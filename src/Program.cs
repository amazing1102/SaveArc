using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Text.Json;
class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
#if SMOKE
        try{Smoke.Run();}catch(Exception e){File.WriteAllText("result.txt",e.ToString());}
        return;
#else
        using var mutex = new Mutex(true, @"Local\VodkaTimeline7952987A", out var first);
        if (!first) { MessageBox.Show(T("管理器已在运行，请双击任务栏通知区的绿色图标。"), "SaveArc"); return; }
        try
        {
            var v = new Vault(Vault.Locate(), Path.Combine(AppContext.BaseDirectory, "备份库"));
            do { Restart = false; using var window = new MainWindow(v); Application.Run(window); } while (Restart);
        }
        catch (Exception e) { MessageBox.Show(e.Message, "SaveArc", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
#endif
    }
}
partial class MainWindow : Form
{
    static Color C(string s) => ColorTranslator.FromHtml("#" + s);
    static readonly Color Navy = C("19264B"), Teal = C("4656C1"), Ink = C("192945"), Muted = C("535F7C"), Paper = C("EEF1FA");
    static Font F(float size, bool bold = false) => new(Typeface, size * 0.87f, bold ? FontStyle.Bold : FontStyle.Regular);
    readonly Vault vault; readonly Watcher watcher;
    readonly NotifyIcon tray = new();
    readonly DataGridView grid = new();
    readonly TextBox search = new(), note = new();
    readonly Label status = L(T("正在核对本机存档…"), 10, Color.White), summary = L("", 10, Muted), details = L("", 10, Ink);
    readonly Dictionary<string, string> notes = new();
    List<Entry> entries = [];
    HashSet<string> active = [];
    Entry? Selected => grid.CurrentRow?.Tag as Entry;
    Button restore = null!, saveNote = null!, export = null!, undo = null!;
    Entry? last;
    bool quitting, dirty;
    string warning = "";
    string UndoFile => Path.Combine(vault.Library, "上次回退.json");
    static Label L(string t, float size, Color color, bool bold = false) => new() { Text = t, Font = F(size, bold), ForeColor = color, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Margin = new(5, 0, 5, 0) };
    static Button B(string t, Action action, bool main = false)
    {
        var b = new Button { Text = t, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Fill, Font = F(10, true), Cursor = Cursors.Hand, Padding = new(8, 0, 8, 0), Margin = new(4, 4, 4, 4), FlatStyle = FlatStyle.Flat, BackColor = main ? Teal : Color.White, ForeColor = main ? Color.White : Ink };
        b.FlatAppearance.MouseOverBackColor = main ? C("3343AB") : C("DFE7FF"); b.FlatAppearance.BorderSize = main ? 0 : 1; b.FlatAppearance.BorderColor = C("D7DDF0"); b.Click += (_, _) => action(); return b;
    }
    static TableLayoutPanel Row(params Control[] controls)
    {
        var t = new TableLayoutPanel { RowCount = 1, ColumnCount = controls.Length, Dock = DockStyle.Fill, Margin = Padding.Empty };
        t.RowStyles.Add(new(SizeType.Percent, 100));
        for (var i = 0; i < controls.Length; i++) { t.ColumnStyles.Add(i == 0 ? new(SizeType.Percent, 100) : new(SizeType.AutoSize)); t.Controls.Add(controls[i], i, 0); }
        return t;
    }
    static Control Field(string title, TextBox box)
    {
        var p = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, ColumnCount = 2, RowCount = 1 };
        p.ColumnStyles.Add(new(SizeType.Absolute, Locale == 3 ? 110 : 75)); p.ColumnStyles.Add(new(SizeType.Percent, 100));
        p.Controls.Add(L(title, 10, Muted, true), 0, 0); p.Controls.Add(box, 1, 0); return p;
    }
    public MainWindow(Vault v)
    {
        vault = v; watcher = new(v);
        Text = "SaveArc"; Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); Font = F(10); ForeColor = Ink; BackColor = Paper;
        AutoScaleMode = AutoScaleMode.Dpi; AutoScaleDimensions = new SizeF(96, 96);
        StartPosition = FormStartPosition.CenterScreen; ClientSize = new(1170, 750); MinimumSize = new(980, 650);
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7, Padding = new(18, 14, 18, 12) };
        panel.ColumnStyles.Add(new(SizeType.Percent, 100));
        foreach (var h in new[] { 94, 58, 46, 0, 148, 50, 46 }) panel.RowStyles.Add(h == 0 ? new(SizeType.Percent, 100) : new(SizeType.Absolute, h));
        Controls.Add(panel);
        panel.Controls.Add(Banner(), 0, 0);
        search.PlaceholderText = T("搜索任务名、时间、版本号或备注，例如  姐妹出游 17:23"); search.Dock = DockStyle.Fill; search.Margin = new(5, 13, 9, 6); search.Font = F(11);
        search.TextChanged += (_, _) => Render();
        panel.Controls.Add(Row(Field(T("搜索"), search), favorites, B(T("清空"), search.Clear), B(T("重新扫描"), watcher.Refresh), B(T("导入备份"), Import), export = B(T("导出所选"), Export)), 0, 1);
        panel.Controls.Add(ToolsRow(), 0, 2);
        grid.Dock = DockStyle.Fill; grid.Margin = new(4, 0, 4, 0); grid.AllowUserToAddRows = false; grid.AllowUserToDeleteRows = false;
        grid.ReadOnly = true; grid.RowHeadersVisible = false; grid.MultiSelect = false; grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.BackgroundColor = Color.White; grid.BorderStyle = BorderStyle.None; grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = C("E2E7F6"); grid.EnableHeadersVisualStyles = false; grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.ColumnHeadersDefaultCellStyle = new() { BackColor = C("E3E8F8"), ForeColor = Ink, Font = F(10, true), Padding = new(8, 0, 0, 0), SelectionBackColor = C("E3E8F8") };
        grid.DefaultCellStyle = new() { BackColor = Color.White, ForeColor = Ink, SelectionBackColor = C("D9E4FF"), SelectionForeColor = C("192F82"), Font = F(10), Padding = new(8, 0, 0, 0) };
        grid.AlternatingRowsDefaultCellStyle.BackColor = C("F8F9FE"); grid.ColumnHeadersHeight = 40; grid.RowTemplate.Height = 48; grid.Columns.Clear(); grid.AllowUserToResizeRows = false;
        foreach (var (title, width) in new[] { (T("状态"), 100), (T("任务名称  ▾"), 194), (T("章节"), 98), (T("进度估算"), 125), (T("保存时间 ↓"), 232), (T("版本"), 94), (T("标记"), 103), (T("备注"), 138) })
        {
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = title, AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, FillWeight = width, SortMode = DataGridViewColumnSortMode.NotSortable });
        }
        grid.Columns[1].DefaultCellStyle.Font = F(10, true);
        grid.Columns[4].DefaultCellStyle.Font = new Font("Consolas", 8.5f);
        grid.Columns[5].DefaultCellStyle.Font = new Font("Consolas", 8.5f);
        grid.Columns[3].DefaultCellStyle.ForeColor = Teal;
        grid.CellPainting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex != 3 || e.FormattedValue is not string val || !float.TryParse(val.TrimEnd('%'), out var pct)) return;
            e.Paint(e.ClipBounds, DataGridViewPaintParts.All);
            var r = e.CellBounds; var w = Math.Max(0, r.Width - 24);
            using var muted = new SolidBrush(C("CED6ED")); using var ink = new SolidBrush(Teal);
            e.Graphics!.FillRectangle(muted, r.X + 10, r.Bottom - 9, w, 3); e.Graphics.FillRectangle(ink, r.X + 10, r.Bottom - 9, w * pct / 100f, 3); e.Handled = true;
        };
        grid.SelectionChanged += (_, _) => ShowSelection(); panel.Controls.Add(grid, 0, 3);
        panel.Controls.Add(Inspector(), 0, 4);
        note.Dock = DockStyle.Fill; note.PlaceholderText = T("给这个节点添加备注，例如「分支选择前」"); note.Margin = new(5, 11, 6, 3); note.MaxLength = 120;
        note.TextChanged += (_, _) => dirty = true;
        panel.Controls.Add(Row(Field(T("备注"), note), saveNote = B(T("保存备注"), SaveNote), undo = B(T("撤销上次回退"), () => Confirm(last)), restore = B(T("回退到所选存档"), () => Confirm(Selected), true)), 0, 5);
        var footer = Row(status, B(T("打开存档目录"), () => Open(vault.Live)), B(T("退出管理器"), ExitNow)); footer.BackColor = Navy; footer.Padding = new(9, 0, 4, 0);
        panel.Controls.Add(footer, 0, 6);
        tray.Icon = Icon; tray.Text = "SaveArc"; tray.DoubleClick += (_, _) => BringBack();
        var menu = new ContextMenuStrip(); menu.Items.Add(T("打开存档时间轴"), null, (_, _) => BringBack()); menu.Items.Add(T("打开备份库"), null, (_, _) => Open(vault.Library)); menu.Items.Add(T("停止监控并退出"), null, (_, _) => ExitNow()); tray.ContextMenuStrip = menu;
        Shown += (_, _) => { tray.Visible = true; watcher.Start(); };
        watcher.Updated = (ids, msg) => { if (!IsDisposed && IsHandleCreated) try { BeginInvoke(() => Reload(ids, msg)); } catch (InvalidOperationException) { } };
        FormClosing += (_, e) => { if (!quitting && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); tray.ShowBalloonTip(2500, T("仍在自动备份"), T("双击托盘图标打开，右键可退出。"), ToolTipIcon.Info); } };
        FormClosed += (_, _) => { tray.Visible = false; tray.Dispose(); watcher.Dispose(); };
        ShowSelection();
    }
    void BringBack() { Show(); WindowState = FormWindowState.Normal; Activate(); }
    internal void ExitNow() { quitting = true; Close(); }
    void Open(string path) => Try(() => Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }));
    void Try(Action task) { try { task(); } catch (Exception ex) { MessageBox.Show(this, ex.Message, T("操作未完成"), MessageBoxButtons.OK, MessageBoxIcon.Warning); } }
    void Reload(HashSet<string> ids, string msg)
    {
        active = ids; warning = msg;
        try
        {
            Review();
            entries.Clear(); notes.Clear(); marks.Clear(); progress.Clear(); last = null;
            foreach (var dir in vault.Archives())
            {
                try { var e = vault.Metadata(dir); marks[e.Id] = vault.Flags(e); progress[e.Id] = vault.Percent(e); notes[e.Id] = vault.Note(e); entries.Add(e); }
                catch { warning = T("存在无法读取的备份，已跳过。请检查备份库"); }
            }
            if (File.Exists(UndoFile))
            {
                var id = File.ReadAllText(UndoFile); last = entries.Find(x => x.Id == id);
            }
            Learn(); entries = entries.OrderByDescending(e => e.Saved).ThenByDescending(e => e.Created).ToList();
            Render();
        }
        catch (Exception e) { warning = e.Message; }
        status.Text = warning == "" ? T("●  正在监控   ·   关闭窗口后继续在托盘备份") : "⚠  " + warning;
        status.ForeColor = warning == "" ? C("86E9D4") : C("FFD08A"); tray.Text = warning == "" ? "SaveArc · " + T("正在监控存档") : "SaveArc · " + T("请检查备份状态");
    }
    void Render()
    {
        var id = Selected?.Id; var draft = note.Text; var keepDraft = dirty;
        var terms = search.Text.Replace('’', (char)39).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        grid.Rows.Clear(); int chosen = -1;
        var filtered = entries.Where(e =>
        {
            var m = marks[e.Id]; if (favorites.Checked && !m.Favorite) return false;
            var text = $"{Ch(e)} {progress[e.Id]} {(m.Locked ? T("已锁定") : "")} {(m.Favorite ? T("收藏") : "")} {e.Title} {Missions.Search(e.Title).Replace('’', (char)39)} {e.Time} {e.Version} {e.Number} {notes[e.Id]}";
            return terms.All(t => text.Contains(t, StringComparison.OrdinalIgnoreCase));
        }).ToList();
        foreach (var group in filtered.GroupBy(e => e.Title))
        {
            var open = expanded.Contains(group.Key) || terms.Length > 0 || favorites.Checked;
            var items = group.ToArray();
            var lead = items.FirstOrDefault(e => active.Contains(e.Id)) ?? items[0];
            var visible = open ? items : new[] { lead };
            foreach (var e in visible)
            {
                var m = marks[e.Id];
                var tags = (m.Favorite ? "★ " : "") + (m.Locked ? T("已锁定") : "");
                var title = items.Length == 1 ? Missions.Display(e.Title) : e != visible[0] ? "     " + Missions.Display(e.Title) : (open ? "▼ " : "▶ ") + Missions.Display(e.Title) + "  (" + items.Length + ")";
                int n = grid.Rows.Add(active.Contains(e.Id) ? T("● 当前") : T(e.Source), title, Ch(e), progress[e.Id], e.Time, e.Version, tags, notes[e.Id]);
                grid.Rows[n].Tag = e;
                grid.Rows[n].Cells[1].ToolTipText = Missions.Display(e.Title) + "   /   " + e.Title + Environment.NewLine + (open ? T("点击任务名折叠；搜索时始终展开") : T("点击任务名称展开，当前行仅代表显示时间的节点"));
                if (active.Contains(e.Id)) grid.Rows[n].Cells[0].Style.ForeColor = Teal;
                if (e.Id == id || (chosen < 0 && active.Contains(e.Id))) chosen = n;
            }
        }
        fold.Text = entries.All(e => expanded.Contains(e.Title)) ? T("全部折叠") : T("全部展开");
        fold.Enabled = terms.Length == 0 && !favorites.Checked;
        if (grid.Rows.Count > 0) grid.CurrentCell = grid[0, Math.Max(chosen, 0)];
        ShowSelection();
        if (keepDraft && id != null && Selected?.Id == id) note.Text = draft;
        summary.Text = T("{0} 份备份   ·   {1}   ·   匹配 {2} 份   /   点击任务名展开或折叠", entries.Count, Vault.Volume(report.Sum(p => p.Bytes)), filtered.Count);
    }
    void ShowSelection()
    {
        var e = Selected;
        note.Enabled = saveNote.Enabled = export.Enabled = e != null;
        restore.Enabled = e != null && !active.Contains(e.Id) && entries.Any(x => x.Slot == e.Slot && active.Contains(x.Id));
        Extras(e); restore.BackColor = restore.Enabled ? Teal : C("DCE5EB"); undo.Enabled = last != null && !active.Contains(last.Id);
        note.Text = e == null ? "" : notes.GetValueOrDefault(e.Id, ""); dirty = false;

    }
    void SaveNote() => Try(() => { if (Selected is not Entry e) return; vault.Note(e, note.Text.Trim()); notes[e.Id] = note.Text.Trim(); dirty = false; Render(); });
    void Export() => Try(() =>
    {
        if (Selected is not Entry e) return;
        var dir = Path.Combine(vault.Library, "导出"); Directory.CreateDirectory(dir); Vault.Plain(dir);
        var path = Path.Combine(dir, $"{e.Number}-{e.Version}-{DateTime.Now:yyyyMMdd-HHmmssfff}.zip");
        vault.Export(e, path); Open(dir);
    });
    void Import() => Try(() =>
    {
        using var picker = new OpenFileDialog { Title = T("选择本管理器导出的 ZIP 备份"), Filter = T("存档备份") + "|*.zip" };
        if (picker.ShowDialog(this) == DialogResult.OK)
        {
            lock (watcher.Gate) vault.Import(picker.FileName);
            watcher.Refresh(); MessageBox.Show(this, T("已导入备份库，重复项自动合并。当前游戏存档未改变。"));
        }
    });
    void Confirm(Entry? e) => Try(() =>
    {
        if (e == null) return;
        Vault.GameClosed();
        Vault.Check(Vault.Locate() == vault.Root, T("路径已变化，请重新启动管理器"));
        var before = vault.Current(e.Slot).Info; vault.Load(e);
        Vault.Check(active.Contains(before.Id) && before.Id != e.Id, T("存档已变化或与目标相同，请重新扫描"));
        var msg = T("当前") + $"   {Missions.Display(before.Title)}   {before.Time}   {before.Version}\n" + T("目标") + $"   {Missions.Display(e.Title)}   {e.Time}   {e.Version}\n\n" + T("仅替换 {0} 剧情槽位。回退前会保留当前进度，玩家资料和设置不变。\n请保持游戏和启动器关闭，直到操作完成。\n\n确认回退吗？", e.Number);
        if (!Ask(this, T("确认回退"), msg)) return;
        lock (watcher.Gate)
        {
            var safety = vault.Restore(e, before.Id);
            try { var tmp = UndoFile + "." + Guid.NewGuid().ToString("N"); File.WriteAllText(tmp, safety.Id); File.Move(tmp, UndoFile, true); }
            catch { watcher.Refresh(); MessageBox.Show(this, T("已回退。无法记录撤销按钮，请从时间轴选择 ") + safety.Time + T(" 恢复。")); return; }
        }
        watcher.Refresh(); MessageBox.Show(this, T("已回退至 ") + Missions.Display(e.Title) + "  " + e.Time + T("。现在可以打开游戏。"), T("回退完成"));
    });
}
