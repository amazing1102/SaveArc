using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

// Columns: chapter, zh-Hans, zh-Hant, en, ru, additional aliases separated by '|'.
static class Missions
{
    sealed record Mission(int Chapter, string[] Names, string Search);
    static readonly Dictionary<string, Mission> Index = Build();

    static string Key(string s) => Regex.Replace(s.Normalize(NormalizationForm.FormKC), @"[\s\p{P}]+", "").ToLowerInvariant();

    static Dictionary<string, Mission> Build()
    {
        using var input = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("SaveArc.missions.tsv")!);
        var result = new Dictionary<string, Mission>();
        while (input.ReadLine() is string line)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var fields = line.Split('\t');
            if (fields.Length != 6 || fields.Any(string.IsNullOrWhiteSpace)) throw new InvalidDataException(line);
            var names = fields[1..5];
            var aliases = names.Concat(fields[5].Split('|').Where(s => s != "-")).ToArray();
            var m = new Mission(int.Parse(fields[0]), names, string.Join(" ", aliases));
            foreach (var name in aliases)
            {
                var key = Key(name);
                if (!result.TryAdd(key, m) && result[key] != m) throw new InvalidDataException(name);
            }
        }
        return result;
    }

    static Mission? Find(string raw)
    {
        var title = Regex.Replace(raw, @"^\s*[\(（\[]\s*(?:自动保存|自動保存|自動儲存|auto[- ]?save|автосохранение)\s*[\)）\]]\s*", "", RegexOptions.IgnoreCase);
        return Index.GetValueOrDefault(Key(title));
    }
    public static string Display(string raw) => Find(raw)?.Names[Locale] ?? raw;
    public static string Search(string raw) => Find(raw)?.Search ?? raw;
    public static string Chapter(string raw) => Find(raw) switch
    {
        null => "待确认",
        { Chapter: 0 } => "序幕",
        var m => $"第{m.Chapter}章*"
    };

#if SMOKE
    public static void Verify()
    {
        var all = Index.Values.Distinct().ToArray();
        if (all.Length != 109) throw new Exception("Mission count");
        foreach (var m in all)
            foreach (var title in m.Names)
                if (Display(title) != m.Names[Locale]) throw new Exception(title);
        if (Display("(Autosave) Girls’ Trip") != Display("姐妹出游") || Display("Unlisted") != "Unlisted")
            throw new Exception("Alias or fallback");
    }
#endif
}
