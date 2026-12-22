global using static Language;
using System.Globalization;
using System.Reflection;
static class Language
{
    public static readonly string[] Labels = ["简体中文", "繁體中文", "English", "Русский"];
    static readonly string Settings = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SaveArc", "language.txt");
    static readonly Dictionary<string, string[]> Strings = Read();
    static Dictionary<string, string[]> Read()
    {
        using var reader = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("SaveArc.strings.tsv")!);
        return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.Replace("\\n", "\n").TrimEnd('\r').Split('\t')).ToDictionary(a => a[0]);
    }
    public static int Locale = Get();
    public static bool Restart;
    static int Get()
    {
        if (File.Exists(Settings) && int.TryParse(File.ReadAllText(Settings), out int l) && l is >= 0 and <= 3) return l;
        var lang = CultureInfo.CurrentUICulture.Name;
        return lang switch { "zh-TW" or "zh-HK" or "zh-Hant" => 1, _ when lang.StartsWith("zh") => 0, _ when lang.StartsWith("ru") => 3, _ => 2 };
    }
    public static void Choose(int n)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Settings)!);
        File.WriteAllText(Settings, n.ToString()); Locale = n; Restart = true;
    }
    public static string T(string text, params object[] values)
    {
        var value = Strings.TryGetValue(text.Trim(), out var row) ? text.Replace(text.Trim(), row[Locale]) : text;
        if (text.StartsWith("第") && text.Contains('章') && text[1] != '{') return T("第{0}章", text[1..text.IndexOf('章')]) + (text.EndsWith('*') ? "*" : "");
        if (text.StartsWith("每 ") && text.EndsWith(" 分钟") && !text.Contains('{')) return T("每 {0} 分钟", text.Split(' ')[1]);
        return values.Length == 0 ? value : string.Format(value, values);
    }
    public static string Typeface => Locale switch { 0 => "Microsoft YaHei UI", 1 => "Microsoft JhengHei UI", _ => "Segoe UI" };
    public static bool Ask(Form owner, string title, string body)
    {
        using var dlg = new Form { Text = title, Font = owner.Font, BackColor = Color.White, ClientSize = new Size(560, 278), StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, FormBorderStyle = FormBorderStyle.FixedDialog };
        var label = new Label { Text = body, Dock = DockStyle.Fill, Padding = new Padding(20), AutoEllipsis = true };
        var yes = new Button { Text = T("确定"), DialogResult = DialogResult.OK, Size = new Size(110, 36) };
        var no = new Button { Text = T("取消"), DialogResult = DialogResult.Cancel, Size = new Size(110, 36) };
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 58, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(8) };
        buttons.Controls.AddRange([no, yes]); dlg.Controls.Add(label); dlg.Controls.Add(buttons); dlg.CancelButton = no; dlg.AcceptButton = no;
        dlg.Shown += (_, _) => no.Focus(); return dlg.ShowDialog(owner) == DialogResult.OK;
    }
}
