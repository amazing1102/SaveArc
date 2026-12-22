partial class MainWindow
{
    readonly Dictionary<string, Mark> marks = new();
    readonly Dictionary<string, string> progress = new();
    readonly Dictionary<string, int> chapters = new();
    readonly CheckBox favorites = new() { Text = T("只看收藏"), AutoSize = true, Dock = DockStyle.Fill, Margin = new(10, 0, 4, 0) };
    readonly PictureBox picture = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Navy, Cursor = Cursors.Hand, Margin = Padding.Empty };
    readonly Label empty = L(T("暂无截图\n可从本机添加"), 10, Color.White);
    readonly Label info = L("", 10, Muted);
    readonly System.Windows.Forms.Timer checkShot = new() { Interval = 1200 };
    Button fav = null!, pin = null!, chapter = null!, attach = null!;
    string displayed = "";
    void Learn()
    {
        chapters.Clear();
        foreach (var e in entries.Where(x => marks[x.Id].Chapter > 0))
        {
            int c = marks[e.Id].Chapter;
            chapters[e.Title] = chapters.TryGetValue(e.Title, out var other) && other != c ? 0 : c;
        }
    }
    string Ch(Entry e) => T(Vault.Chapter(e, marks[e.Id], chapters));
    Control Inspector()
    {
        var box = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.White, Margin = new(4, 8, 4, 1), Padding = new(8) };
        box.ColumnStyles.Add(new(SizeType.Absolute, 202)); box.ColumnStyles.Add(new(SizeType.Percent, 100));
        empty.TextAlign = ContentAlignment.MiddleCenter; empty.BackColor = Navy; picture.Controls.Add(empty);
        picture.Click += (_, _) => Zoom(); empty.Click += (_, _) => Attach();
        box.Controls.Add(picture, 0, 0);
        var side = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new(8, 0, 0, 0), Margin = Padding.Empty };
        side.ColumnStyles.Add(new(SizeType.Percent, 100));
        side.RowStyles.Add(new(SizeType.Percent, 50)); side.RowStyles.Add(new(SizeType.Percent, 50)); side.RowStyles.Add(new(SizeType.Absolute, 46));
        side.Controls.Add(details, 0, 0); side.Controls.Add(info, 0, 1);
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty, AutoScroll = true };
        fav = B(T("收藏"), () => Change(false)); pin = B(T("锁定"), () => Change(true)); chapter = B(T("校正章节"), EditChapter); attach = B(T("添加截图"), Attach);
        foreach (var button in new[] { fav, pin, chapter, attach, B(T("放大预览"), Zoom) }) { button.Dock = DockStyle.None; button.MinimumSize = new(0, 34); flow.Controls.Add(button); }
        side.Controls.Add(flow, 0, 2); box.Controls.Add(side, 1, 0);
        favorites.CheckedChanged += (_, _) => Render();
        checkShot.Tick += (_, _) => { if (Selected is Entry e && picture.Image == null && File.Exists(vault.Shot(e))) UpdatePicture(e); };
        checkShot.Start(); FormClosed += (_, _) => { checkShot.Dispose(); picture.Image?.Dispose(); };
        return box;
    }
    void UpdatePicture(Entry? e)
    {
        if (displayed == e?.Id && picture.Image != null) return;
        displayed = e?.Id ?? ""; picture.Image?.Dispose(); picture.Image = null;
        empty.Visible = true; empty.Text = T("暂无截图\n可从本机添加");
        if (e == null || !File.Exists(vault.Shot(e))) return;
        try { picture.Image = vault.Preview(e); empty.Visible = false; attach.Text = T("更换截图"); }
        catch { empty.Text = T("截图无法读取"); }
    }
    void Extras(Entry? e)
    {
        var m = e == null ? new Mark() : marks[e.Id];
        fav.Enabled = chapter.Enabled = attach.Enabled = note.Enabled = saveNote.Enabled = e != null && !m.Locked;
        pin.Enabled = e != null; fav.Text = m.Favorite ? T("取消收藏") : T("☆ 收藏"); pin.Text = m.Locked ? T("解锁") : T("锁定");
        attach.Text = e != null && File.Exists(vault.Shot(e)) ? T("更换截图") : T("添加截图");
        if (m.Locked) restore.Enabled = false;
        if (last != null && marks.GetValueOrDefault(last.Id)?.Locked == true) undo.Enabled = false;
        info.Text = e == null ? "" : $"{Ch(e)}    ·    {T("剧情进度（估算）")} {progress[e.Id]}    ·    {e.Number}    ·    " + (m.Locked ? T("已锁定，解锁后可编辑或回退") : T("* 按任务名称匹配章节"));
        details.Text = e == null ? T("请选择存档") : $"{(m.Favorite ? "★  " : "")}{Missions.Display(e.Title)}     {e.Time}     {e.Version}";
        UpdatePicture(e);
    }
    void Change(bool toggleLock) => Try(() =>
    {
        if (Selected is not Entry e) return;
        var m = marks[e.Id];
        if (toggleLock && m.Locked && !Ask(this, T("解锁备份"), T("解锁后可修改备注、章节、截图和收藏，也可将此备份作为回退目标。确认解锁？"))) return;
        var next = toggleLock ? m with { Locked = !m.Locked } : m with { Favorite = !m.Favorite };
        lock (vault) vault.SetFlags(e, next);
        marks[e.Id] = next; Render();
    });
    void EditChapter() => Try(() =>
    {
        if (Selected is not Entry e || marks[e.Id].Locked) return;
        using var dlg = new Form { Text = T("校正章节") + " · " + Missions.Display(e.Title), StartPosition = FormStartPosition.CenterParent, ClientSize = new(570, 230), Font = F(10), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false };
        var input = new NumericUpDown { Left = 22, Top = 112, Width = 130, Maximum = 99, Value = marks[e.Id].Chapter };
        var tip = new Label { Left = 20, Top = 13, Width = 530, Height = 98, Text = T("输入章节编号，0 表示自动识别。\n以后遇到同名任务会自动匹配，有冲突时保留待确认。") };
        var apply = new Button { Text = T("保存"), Left = 354, Top = 172, Width = 112, Height = 38, DialogResult = DialogResult.OK };
        dlg.Controls.AddRange([tip, input, apply]); dlg.AcceptButton = apply;
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        var next = marks[e.Id] with { Chapter = (int)input.Value };
        vault.SetFlags(e, next); marks[e.Id] = next; Learn(); Render();
    });
    void Attach() => Try(() =>
    {
        if (Selected is not Entry e || marks[e.Id].Locked) return;
        using var dlg = new OpenFileDialog { Title = T("选择游戏截图") + " · " + Missions.Display(e.Title), Filter = T("截图") + "|*.png;*.jpg;*.jpeg" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        using var f = File.OpenRead(dlg.FileName); lock (vault) vault.Attach(e, f); displayed = ""; UpdatePicture(Selected);
    });
    void Zoom() => Try(() =>
    {
        if (Selected is not Entry e) return;
        if (picture.Image == null) { MessageBox.Show(this, T("此节点没有截图。可点击“添加截图”选择 PNG 或 JPEG。")); return; }
        using var img = vault.Preview(e);
        using var win = new Form { Text = Missions.Display(e.Title) + "  ·  " + e.Time, StartPosition = FormStartPosition.CenterParent, Size = new(960, 600), KeyPreview = true, BackColor = Navy };
        win.Controls.Add(new PictureBox { Dock = DockStyle.Fill, Image = img, SizeMode = PictureBoxSizeMode.Zoom });
        win.KeyDown += (_, k) => { if (k.KeyCode == Keys.Escape) win.Close(); }; win.ShowDialog(this);
    });
}
