using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Threading;
using SmartTeachPen.Sdk;

namespace SmartTeachTool;

/// <summary>
/// SmartTeachTool（STT）：STP 原生扩展市场。<c>不是独立 exe</c>，
/// 随普通插件装/停/卸，主栏点「市场」圆牌就开。
/// </summary>
public sealed class SttPlugin : IStpPlugin, IStpSettingsPlugin, IStpCapsulePlugin
{
    private IStpHost? _host;
    private MarketWindow? _win;

    public void OnLoad(IStpHost host)
    {
        _host = host;
        Catalog.Load(host);

    }

    public void OnUnload()
    {
        Dispatcher.UIThread.Post(() =>
        {
            _win?.Close();
            _win = null;
        });
    }

    public IEnumerable<StpCapsuleItem> GetCapsuleItems()
    {
        yield return new StpCapsuleItem("stt.market", "\uE719", "扩展市场", Open);
    }

    public IEnumerable<StpSettingsPage> GetSettingsPages()
    {
        yield return new StpSettingsPage("stt.market", "扩展市场", "\uE719", BuildPage);
    }

    private void Note(string text)
    {
        try
        {
            Directory.CreateDirectory(_host!.DataDirectory);
            File.AppendAllText(Path.Combine(_host.DataDirectory, "stt.log"), $"{DateTime.Now:HH:mm:ss} {text}\n");
        }
        catch { }
    }

    private Control BuildPage()
    {
        var panel = new StackPanel { Spacing = 8 };
        panel.Children.Add(new TextBlock { Text = "扩展市场", FontSize = 18, FontWeight = Avalonia.Media.FontWeight.SemiBold });
        panel.Children.Add(new TextBlock
        {
            Text = $"已装 {Catalog.Installed.Count} 个插件 · 可装 {Catalog.Items.Count(i => !i.Installed)} 个",
            FontSize = 12,
            Foreground = Avalonia.Media.Brushes.Gray
        });
        var open = new Button { Content = "打开扩展市场", Padding = new Avalonia.Thickness(14, 6), FontSize = 12 };
        open.Click += (_, _) => Open();
        panel.Children.Add(open);
        return new Border { Padding = new Avalonia.Thickness(4), Child = new ScrollViewer { Content = panel } };
    }

    private void Open()
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (_win is { IsVisible: true })
            {
                _win.Activate();
                return;
            }
            try
            {
                _win = new MarketWindow(_host!);
                _win.Closed += (_, _) => _win = null;
                _win.Show();
                _win.Activate();
            }
            catch (Exception ex)
            {
                Note("打开市场失败：" + ex);
                _host!.Toast("扩展市场打开失败：" + ex.Message);
            }
        });
    }
}

/// <summary>市场条目。装没装、从哪下，一处算清。</summary>
public sealed class MarketItem
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Glyph { get; set; } = "\uE8B7";
    public string Summary { get; set; } = "";
    public string Category { get; set; } = "插件";
    public string Version { get; set; } = "1.0.0";
    public string Url { get; set; } = "";
    /// <summary>STI 这类装机即嵌入主程序的，标一下，界面上要说明。</summary>
    public string Note { get; set; } = "";
    public bool Installed { get; set; }
    public string InstalledVersion { get; set; } = "";
    /// <summary>插件目录里自带的 icon.png，卡片上直接用真图标，不拿字体图标凑。</summary>
    public string IconPath { get; set; } = "";
}

public static class Catalog
{
    public static List<MarketItem> Items { get; } = new();
    public static List<string> Installed { get; } = new();
    public static List<string> CiPackages { get; } = new();

    private static readonly MarketItem[] Builtin =
    {
        new()
        {
            Id = "ink.kina.stp.island", Name = "SmartTeachIsland", Glyph = "\uE823", Category = "插件",
            Summary = "顶栏课表看板：时钟、天气、当前/下一节课与档案换课",
            Url = "https://github.com/HelloBang-Dev/SmartTeachIsland",
            Note = "下载后自动嵌入 STP"
        },
        new()
        {
            Id = "ink.kina.stp.stw", Name = "SmartTeachWork", Glyph = "\uE7F4", Category = "插件",
            Summary = "作业黑板贴：日期、周次、当前课与倒计时，随手写作业",
            Url = "https://github.com/HelloBang-Dev/SmartTeachWork"
        },
        new()
        {
            Id = "ink.kina.stp.stia", Name = "SmartTeachInterceptorAssistant", Glyph = "\uE7BA", Category = "插件",
            Summary = "弹窗拦截：课上把 Win、Alt+Tab 这类乱按的键真拦下来",
            Url = "https://github.com/HelloBang-Dev/SmartTeachInterceptorAssistant"
        },
        new()
        {
            Id = "ink.kina.stp.citong", Name = "CI通", Glyph = "\uE7C4", Category = "插件",
            Summary = "在 STP 里原生运行 ClassIsland 插件（.cipx），不用另装 ClassIsland",
            Url = "https://github.com/HelloBang-Dev/CItong"
        },
        new()
        {
            Id = "ink.kina.stp.stl", Name = "SmartTeachListen", Glyph = "\uE8D9", Category = "插件",
            Summary = "听写：词库播放、间隔与批改一屏搞定",
            Url = "https://github.com/HelloBang-Dev/SmartTeachListen"
        },
        new()
        {
            Id = "ink.kina.stp.ppt", Name = "PPT 放映助手", Glyph = "\uE7F9", Category = "插件",
            Summary = "放映时底栏控制：上下页、笔、定格、放映进度",
            Url = "https://github.com/HelloBang-Dev/SmartTeachPPT"
        }
    };

    public static void Load(IStpHost host)
    {
        Items.Clear();
        Installed.Clear();
        CiPackages.Clear();

        var local = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var icons = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var dir = Path.Combine(host.StpDataDirectory, "plugins");
            if (Directory.Exists(dir))
                foreach (var pd in Directory.GetDirectories(dir))
                {
                    var mf = Path.Combine(pd, "manifest.json");
                    if (!File.Exists(mf)) continue;
                    try
                    {
                        using var doc = JsonDocument.Parse(File.ReadAllText(mf));
                        var r = doc.RootElement;
                        var id = Str(r, "id");
                        var ver = Str(r, "version");
                        if (id.Length == 0) id = Path.GetFileName(pd);
                        local[id] = ver;
                        var icon = Path.Combine(pd, "icon.png");
                        if (File.Exists(icon)) icons[id] = icon;
                    }
                    catch { }
                }
        }
        catch { }

        try
        {
            var ci = Path.Combine(host.StpDataDirectory, "ciplugins");
            if (Directory.Exists(ci))
                CiPackages.AddRange(Directory.GetFiles(ci, "*.cipx").Select(Path.GetFileName).OfType<string>());
        }
        catch { }

        Installed.AddRange(local.Keys);

        foreach (var b in Builtin)
        {
            Items.Add(new MarketItem
            {
                Id = b.Id,
                Name = b.Name,
                Glyph = b.Glyph,
                Summary = b.Summary,
                Category = b.Category,
                Url = b.Url,
                Note = b.Note,
                Installed = local.ContainsKey(b.Id),
                InstalledVersion = local.TryGetValue(b.Id, out var v) ? v : "",
                IconPath = icons.TryGetValue(b.Id, out var ip) ? ip : ""
            });
        }

        // 本机装了、但不在推荐清单里的插件也列出来，别藏
        foreach (var kv in local)
        {
            if (Items.Any(i => i.Id.Equals(kv.Key, StringComparison.OrdinalIgnoreCase))) continue;
            Items.Add(new MarketItem
            {
                Id = kv.Key,
                Name = kv.Key,
                Glyph = "\uE8B7",
                Summary = "本机已安装的插件",
                Category = "插件",
                Installed = true,
                InstalledVersion = kv.Value,
                IconPath = icons.TryGetValue(kv.Key, out var ip2) ? ip2 : ""
            });
        }
    }

    private static string Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
}





