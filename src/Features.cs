using System.Diagnostics;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.RegularExpressions;

record Mark(bool Favorite = false, bool Locked = false, int Chapter = 0);
partial class Vault
{
    public Mark Flags(Entry e)
    {
        var path = Path.Combine(Folder(e), "marks.json");
        if (!File.Exists(path)) return new();
        Plain(path); Check(new FileInfo(path).Length <= 1024);
        return JsonSerializer.Deserialize<Mark>(File.ReadAllBytes(path)) ?? throw new InvalidDataException(T("标记不可读"));
    }
    public void Editable(Entry e) => Check(!Flags(e).Locked, T("该备份已锁定，请先解锁。"));
    static void Atomic(string path, byte[] bytes)
    {
        var tmp = path + "." + Guid.NewGuid().ToString("N");
        File.WriteAllBytes(tmp, bytes); File.Move(tmp, path, true);
    }
    public void SetFlags(Entry e, Mark m)
    {
        var old = Flags(e);
        Check(!old.Locked || m == (old with { Locked = false }), T("请先解锁"));
        Check(m.Chapter is >= 0 and <= 99);
        Atomic(Path.Combine(Folder(e), "marks.json"), JsonSerializer.SerializeToUtf8Bytes(m));
    }
    public string Percent(Entry e)
    {
        using var f = File.OpenRead(Path.Combine(Folder(e), "0")); f.Position = 0x158;
        Span<byte> field = stackalloc byte[4]; f.ReadExactly(field);
        float p = BitConverter.ToSingle(field);
        return p is >= 0 and <= 100 ? $"{p:0.00}%" : T("未知");
    }
    public static string Chapter(Entry e, Mark mark, Dictionary<string, int> known)
    {
        if (mark.Chapter > 0) return $"第{mark.Chapter}章";
        var match = Regex.Match(e.Title, @"第\s*([一二三四五六七八九十百零〇两\d]{1,4})\s*章|(?:chapter|ch\.)\s*(\d{1,2})\b", RegexOptions.IgnoreCase);
        if (match.Success) return $"第{match.Groups[1].Value}{match.Groups[2].Value}章";
        if (known.TryGetValue(e.Title, out int c)) return c > 0 ? $"第{c}章*" : "待确认";
        return MatchChapter(e.Title);
    }
    public string Shot(Entry e) => Path.Combine(Folder(e), "preview.jpg");
    public Bitmap Preview(Entry e)
    {
        Plain(Shot(e)); using var file = File.OpenRead(Shot(e)); return Picture.Scale(file);
    }
    public void Attach(Entry e, Stream file)
    {
        Editable(e); using var bmp = Picture.Scale(file);
        SavePicture(e, bmp);
    }
    public void SavePicture(Entry e, Bitmap bmp)
    {
        Editable(e); using var ms = new MemoryStream(); bmp.Save(ms, ImageFormat.Jpeg); Atomic(Shot(e), ms.ToArray());
    }
}
static class Picture
{
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr w, out uint pid);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr w, out Rectangle rect);
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr w, IntPtr dc, uint flags);
    public static Bitmap Scale(Stream stream)
    {
        Vault.Check(stream.Length <= 24 * 1024 * 1024, T("图片请控制在 24 MB 以内"));
        using var image = Image.FromStream(stream, false, true);
        Vault.Check((image.RawFormat.Guid == ImageFormat.Png.Guid || image.RawFormat.Guid == ImageFormat.Jpeg.Guid) && (long)image.Width * image.Height <= 48000000, T("请选择 PNG 或 JPEG 图片"));
        return Resize(image);
    }
    static Bitmap Resize(Image image)
    {
        var scale = Math.Min(1d, Math.Min(1280d / image.Width, 900d / image.Height));
        return new Bitmap(image, Math.Max(1, (int)(image.Width * scale)), Math.Max(1, (int)(image.Height * scale)));
    }
    static int busy;
    public static void Capture(Vault v, Entry e)
    {
        if (File.Exists(v.Shot(e)) || Math.Abs((DateTime.UtcNow - e.Saved).TotalSeconds) > 6 || Interlocked.Exchange(ref busy, 1) != 0) return;
        _ = Task.Run(() =>
        {
            try
            {
                var w = GetForegroundWindow(); if (w == 0) return;
                GetWindowThreadProcessId(w, out var pid);
                using var p = Process.GetProcessById((int)pid);
                if (!p.ProcessName.Equals("vodka", StringComparison.OrdinalIgnoreCase) && !p.ProcessName.Equals("game_scarlett_master", StringComparison.OrdinalIgnoreCase)) return;
                if (!GetClientRect(w, out var size) || size.Width < 320 || size.Height < 180 || (long)size.Width * size.Height > 36000000) return;
                using var frame = new Bitmap(size.Width, size.Height, PixelFormat.Format24bppRgb);
                using (var g = Graphics.FromImage(frame))
                {
                    var dc = g.GetHdc();
                    try { if (w != GetForegroundWindow() || !PrintWindow(w, dc, 3)) return; }
                    finally { g.ReleaseHdc(dc); }
                }
                using var small = Resize(frame);
                using var thumb = new Bitmap(small, 32, 18);
                if (Enumerable.Range(0, 576).Select(i => thumb.GetPixel(i % 32, i / 32).ToArgb()).Distinct().Count() < 12) return;
                lock (v) { if (!File.Exists(v.Shot(e)) && !v.Flags(e).Locked) v.SavePicture(e, small); }
            }
            catch (Exception ex) { Debug.WriteLine(ex.Message); }
            finally { Interlocked.Exchange(ref busy, 0); }
        });
    }
}
