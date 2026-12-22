using System.Drawing.Drawing2D;

partial class MainWindow
{
    sealed class Horizon : Panel
    {
        public Horizon() { DoubleBuffered = true; ResizeRedraw = true; }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (Width < 2 || Height < 2) return;
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            using var sky = new LinearGradientBrush(ClientRectangle, C("17234A"), C("444695"), 5f);
            g.FillRectangle(sky, ClientRectangle);
            var state = g.Save(); g.ScaleTransform(Width / 1380f, Height / 94f);
            using var sun = new SolidBrush(C("FFB383"));
            g.FillEllipse(sun, 587, 17, 52, 52);
            void Ridge(string color, params Point[] points) { using var b = new SolidBrush(C(color)); g.FillPolygon(b, points); }
            Ridge("6666BA", new(195, 94), new(368, 65), new(408, 69), new(492, 40), new(539, 62), new(584, 43), new(624, 60), new(702, 22), new(772, 54), new(940, 94));
            Ridge("42468D", new(245, 94), new(367, 81), new(482, 57), new(532, 77), new(603, 55), new(661, 69), new(731, 49), new(879, 94));
            Ridge("242F66", new(189, 94), new(300, 78), new(352, 86), new(461, 69), new(534, 84), new(654, 64), new(692, 79), new(749, 69), new(872, 94));
            using var line = new Pen(C("98F0E0"), 1.6f);
            Point[] route = [new(360, 80), new(458, 58), new(530, 67), new(611, 44), new(689, 55), new(751, 28)];
            g.DrawLines(line, route);
            foreach (var pt in route) { g.FillEllipse(Brushes.White, pt.X - 3, pt.Y - 3, 6, 6); }
            g.DrawEllipse(line, 744, 21, 14, 14);
            g.Restore(state);
        }
    }
    Control Banner()
    {
        var header = new Horizon { Dock = DockStyle.Fill, Margin = new(0), Padding = new(21, 0, 14, 0) };
        var title = new Label { Text = "SaveArc", Font = new("Segoe UI", 20, FontStyle.Bold), AutoSize = true, BackColor = Color.Transparent, ForeColor = Color.White };
        var sub = new Label { Text = T("存档时间轴"), Font = F(10, true), AutoSize = true, BackColor = Color.Transparent, ForeColor = C("A8F2E3") };
        var lang = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = F(10), Width = 132, FlatStyle = FlatStyle.Flat };
        lang.Items.AddRange(Labels); lang.SelectedIndex = Locale;
        lang.SelectionChangeCommitted += (_, _) => Try(() =>
        {
            int n = lang.SelectedIndex; lang.SelectedIndex = Locale;
            if (n == Locale) return;
            if (dirty && note.Text.Length != 0) { MessageBox.Show(this, T("有未保存的备注，请先保存或清空。")); return; }
            Choose(n); ExitNow();
        });
        var folder = B(T("打开备份库"), () => Open(vault.Library));
        var hide = B(T("最小化到托盘"), Hide);
        header.Controls.AddRange([title, sub, folder, hide, lang]);
        foreach (var b in new[] { folder, hide })
        {
            b.Dock = DockStyle.None; b.BackColor = C("353B81"); b.FlatAppearance.BorderColor = C("747DBE"); b.ForeColor = Color.White; b.FlatAppearance.MouseOverBackColor = C("484F9C");
            b.MinimumSize = new Size(0, 36);
        }
        header.Layout += (_, _) =>
        {
            int px = header.Padding.Left;
            title.Location = new(px, header.Height / 2 - title.Height + 6);
            sub.Location = new(px + 3, title.Bottom - 1);
            int right = header.Width - header.Padding.Right;
            foreach (Control c in new Control[] { lang, hide, folder }) { c.Location = new Point(right - c.Width, (header.Height - c.Height) / 2); right = c.Left - 9; }
        };
        return header;
    }
}
