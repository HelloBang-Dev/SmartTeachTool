using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Win32;

namespace SmartTeachTool.Services;

/// <summary>市场的后端逻辑：找 STP、读软件源、装插件 / 装主题。全部走本地文件，能离线用。</summary>
public static class MarketService
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    public static string BaseDir => AppContext.BaseDirectory;

    public static string DataDir => Path.Combine(BaseDir, "data");

    private static string ConfigPath => Path.Combine(DataDir, "stt.json");

    /// <summary>软件源地址：为空时用随程序附带的 packages\feed.json。</summary>
    public static string FeedUrl
    {
        get => ReadConfig().GetValueOrDefault("feedUrl", "");
        set => WriteConfig("feedUrl", value);
    }

    /// <summary>本地软件源目录（用于把相对路径变成绝对路径）。</summary>
    public static string LocalFeedDir { get; private set; } = Path.Combine(BaseDir, "packages");

    // ================= STP 位置 =================

    private static string? _root;

    /// <summary>SmartTeachPen 安装目录（含 SmartTeachPen.exe 的那一层）。</summary>
    public static string? StpRoot
    {
        get
        {
            if (_root is not null) return _root;
            var saved = ReadConfig().GetValueOrDefault("stpRoot", "");
            if (IsStpRoot(saved)) return _root = saved;

            // 1) 靠已经注册过的 .stp.plugins 关联反查主程序路径
            var fromShell = RootFromShellAssoc();
            if (IsStpRoot(fromShell)) return _root = fromShell;

            // 2) 自己就在 STP 目录里 / 旁边
            if (IsStpRoot(BaseDir)) return _root = BaseDir;
            var parent = Directory.GetParent(BaseDir.TrimEnd('\\'))?.FullName;
            if (IsStpRoot(parent)) return _root = parent;

            // 3) 桌面上的发行目录
            var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if (Directory.Exists(desktop))
            {
                foreach (var exe in Directory.EnumerateFiles(desktop, "SmartTeachPen.exe", SearchOption.AllDirectories))
                {
                    var dir = Path.GetDirectoryName(exe);
                    if (IsStpRoot(dir)) return _root = dir;
                }
            }
            return null;
        }
    }

    public static void SetStpRoot(string folder) => WriteConfig("stpRoot", folder);

    public static void ForgetStpRoot()
    {
        _root = null;
        WriteConfig("stpRoot", "");
    }

    private static bool IsStpRoot(string? folder) =>
        !string.IsNullOrWhiteSpace(folder) &&
        File.Exists(Path.Combine(folder, "SmartTeachPen.exe"));

    private static string? RootFromShellAssoc()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Classes\.stp.plugins\shell\open\command");
            if (key?.GetValue("") is not string cmd) return null;
            var start = cmd.IndexOf('"');
            if (start < 0) return null;
            var end = cmd.IndexOf('"', start + 1);
            if (end < 0) return null;
            var exe = cmd[(start + 1)..end];
            return Path.GetDirectoryName(exe);
        }
        catch { return null; }
    }

    public static string StpDataDir =>
        StpRoot is { } root ? Path.Combine(root, "data") : Path.Combine(BaseDir, "data", "stp-not-found");

    // ================= 软件源 =================

    public static async Task<MarketFeed> LoadFeedAsync()
    {
        var url = FeedUrl;
        if (!string.IsNullOrWhiteSpace(url) && url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            var json = await Http.GetStringAsync(url);
            LocalFeedDir = Path.GetDirectoryName(url) ?? BaseDir;
            var feed = JsonSerializer.Deserialize<MarketFeed>(json) ?? new MarketFeed();
            Normalize(feed, LocalFeedDir);
            return feed;
        }

        foreach (var candidate in new[]
                 {
                     Path.Combine(DataDir, "packages", "feed.json"),
                     Path.Combine(DataDir, "feed.json"),
                     Path.Combine(BaseDir, "packages", "feed.json")
                 })
        {
            if (!File.Exists(candidate)) continue;
            var json = await File.ReadAllTextAsync(candidate);
            LocalFeedDir = Path.GetDirectoryName(candidate)!;
            var feed = JsonSerializer.Deserialize<MarketFeed>(json) ?? new MarketFeed();
            Normalize(feed, LocalFeedDir);
            return feed;
        }

        return new MarketFeed { Title = "SmartTeachTool 扩展市场", Updated = "未找到软件源" };
    }

    private static void Normalize(MarketFeed feed, string baseDir)
    {
        foreach (var item in feed.Items)
        {
            item.Icon = Abs(item.Icon, baseDir);
            item.Preview = Abs(item.Preview, baseDir);
            item.File = Abs(item.File, baseDir);
        }
    }

    private static string? Abs(string? path, string baseDir)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        if (path.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return path;
        return Path.IsPathRooted(path) ? path : Path.GetFullPath(Path.Combine(baseDir, path));
    }

    // ================= 安装状态 =================

    public static bool IsInstalled(MarketItem item) => item.IsTheme
        ? Directory.Exists(Path.Combine(StpDataDir, "themes", SafeName(item.Id)))
        : Directory.Exists(Path.Combine(StpDataDir, "plugins", SafeName(item.Id)));

    private static string SafeName(string name)
    {
        foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
        return string.IsNullOrWhiteSpace(name) ? "未命名" : name.Trim();
    }

    // ================= 安装 =================

    /// <summary>按扩展名分发：.stp.plugins 装插件，.stptm/.zip 装主题。</summary>
    public static async Task<string> InstallAsync(string packagePath)
    {
        if (!File.Exists(packagePath)) throw new FileNotFoundException("找不到安装包", packagePath);
        var ext = Path.GetExtension(packagePath).ToLowerInvariant();
        if (ext is ".stp.plugins" or ".plugins") return await Task.Run(() => InstallPlugin(packagePath));
        if (ext is ".stptm" or ".zip") return await Task.Run(() => InstallTheme(packagePath));
        throw new InvalidDataException("只支持 .stp.plugins 扩展包与 .stptm 主题包");
    }

    private static void RequireStp()
    {
        if (StpRoot is null) throw new InvalidOperationException("没有找到 SmartTeachPen，请先在右下角「STP」里指定它的安装目录。");
    }

    public static string InstallPlugin(string packagePath)
    {
        RequireStp();
        using var zip = ZipFile.OpenRead(packagePath);
        var manifestEntry = zip.GetEntry("manifest.json")
                            ?? zip.Entries.FirstOrDefault(e => e.FullName.EndsWith("/manifest.json", StringComparison.OrdinalIgnoreCase))
                            ?? throw new InvalidDataException("安装包里没有 manifest.json，不是有效的 STP 扩展包");

        using var reader = new StreamReader(manifestEntry.Open());
        var manifest = JsonNode.Parse(reader.ReadToEnd()) ?? throw new InvalidDataException("manifest.json 内容为空");
        var id = manifest["id"]?.GetValue<string>() ?? throw new InvalidDataException("manifest.json 缺少 id");
        var name = manifest["name"]?.GetValue<string>() ?? id;
        var entry = manifest["entry"]?.GetValue<string>() ?? "";
        if (string.IsNullOrWhiteSpace(entry))
            throw new InvalidDataException("manifest.json 缺少 entry（插件主程序集）");

        var target = Path.Combine(StpDataDir, "plugins", SafeName(id));
        if (Directory.Exists(target)) Directory.Delete(target, true);
        Directory.CreateDirectory(target);
        foreach (var e in zip.Entries)
        {
            if (string.IsNullOrEmpty(e.Name)) continue;             // 目录项
            var rel = e.FullName.Replace('\\', '/');
            if (rel.StartsWith("__MACOSX/", StringComparison.OrdinalIgnoreCase)) continue;
            var dest = Path.Combine(target, rel.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            e.ExtractToFile(dest, true);
        }

        MarkPluginEnabled(id);
        return name;
    }

    private static void MarkPluginEnabled(string id)
    {
        var path = Path.Combine(StpDataDir, "plugins", "plugins.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        JsonObject map;
        if (File.Exists(path))
        {
            try { map = JsonNode.Parse(File.ReadAllText(path)) as JsonObject ?? new JsonObject(); }
            catch { map = new JsonObject(); }
        }
        else map = new JsonObject();

        map[id] = true;
        File.WriteAllText(path, map.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    }

    public static string InstallTheme(string packagePath)
    {
        RequireStp();
        var temp = Path.Combine(Path.GetTempPath(), "stt_theme_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try
        {
            ZipFile.ExtractToDirectory(packagePath, temp, true);
            var themeJson = Directory.EnumerateFiles(temp, "theme.json", SearchOption.AllDirectories).FirstOrDefault()
                            ?? throw new InvalidDataException("主题包里没有 theme.json，不是有效的 STP 主题");

            var root = Path.GetDirectoryName(themeJson)!;
            var node = JsonNode.Parse(File.ReadAllText(themeJson));
            var name = node?["name"]?.GetValue<string>();
            if (string.IsNullOrWhiteSpace(name)) name = new DirectoryInfo(root).Name;

            var target = Path.Combine(StpDataDir, "themes", SafeName(name));
            if (Directory.Exists(target)) Directory.Delete(target, true);
            CopyDir(root, target);
            return name;
        }
        finally
        {
            try { Directory.Delete(temp, true); } catch { }
        }
    }

    private static void CopyDir(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var dir in Directory.EnumerateDirectories(from, "*", SearchOption.AllDirectories))
            Directory.CreateDirectory(Path.Combine(to, Path.GetRelativePath(from, dir)));
        foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
            File.Copy(file, Path.Combine(to, Path.GetRelativePath(from, file)), true);
    }

    // ================= 配置 =================

    private static Dictionary<string, string> ReadConfig()
    {
        try
        {
            if (!File.Exists(ConfigPath)) return new Dictionary<string, string>();
            var map = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(ConfigPath));
            return map ?? new Dictionary<string, string>();
        }
        catch { return new Dictionary<string, string>(); }
    }

    private static void WriteConfig(string key, string value)
    {
        Directory.CreateDirectory(DataDir);
        var map = ReadConfig();
        map[key] = value;
        File.WriteAllText(ConfigPath, JsonSerializer.Serialize(map, new JsonSerializerOptions { WriteIndented = true }));
    }
}
