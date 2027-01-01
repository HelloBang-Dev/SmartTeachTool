using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Transformation;
using Avalonia.Threading;
using SmartTeachPen.Sdk;

namespace SmartTeachTool;

/// <summary>
/// 扩展市场窗口：华为应用市场那套版式 —— 左侧竖导航、右侧内容卡片，
/// 首页 / 插件 / 主题 / 关于四块，打开时品牌圆牌先动一下再落位。
/// </summary>
public sealed class MarketWindow : Window
{
    private readonly IStpHost _host;
    private readonly bool _dark;
    private readonly SolidColorBrush _fg;
    private readonly SolidColorBrush _sub;
    private readonly SolidColorBrush _card;
    private readonly SolidColorBrush _bg;
    private readonly SolidColorBrush _accent;
    private readonly Border _logo;
    private readonly ContentControl _body = new();
    private readonly (string Glyph, string Title, Func<Control> Build)[] _pages;
    private int _page;

    private static readonly FontFamily Icon = new("Segoe Fluent Icons, Segoe MDL2 Assets");

    public MarketWindow(IStpHost host)
    {
        _host = host;
        _dark = host.IsDark;
        _fg = new SolidColorBrush(Color.Parse(_dark ? "#F2F2F7" : "#1B1B1F"));
        _sub = new SolidColorBrush(Color.Parse(_dark ? "#9A9AA2" : "#6B6B73"));
        _card = new SolidColorBrush(Color.Parse(_dark ? "#22FFFFFF" : "#FFFFFFFF"));
        _bg = new SolidColorBrush(Color.Parse(_dark ? "#17171B" : "#F4F4F6"));
        _accent = new SolidColorBrush(Color.Parse(string.IsNullOrWhiteSpace(host.Accent) ? "#4C8DFF" : host.Accent));

        Title = "SmartTeachTool 扩展市场";
        Width = 1000;
        Height = 640;
        MinWidth = 820;
        MinHeight = 540;
        SystemDecorations = SystemDecorations.None;
        ShowInTaskbar = false;
        Background = _bg;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        CanResize = false;
        TransparencyLevelHint = new[] { WindowTransparencyLevel.Mica, WindowTransparencyLevel.None };

        var root = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*"),
            Margin = new Thickness(1)
        };

        // ---- 标题栏（自绘，能拖能关）----
        var header = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"),
            Height = 56
        };
        _logo = new Border
        {
            Width = 30,
            Height = 30,
            CornerRadius = new CornerRadius(9),
            Background = _accent,
            Margin = new Thickness(18, 0, 10, 0),
            VerticalAlignment = VerticalAlignment.Center,
            RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
            Child = new TextBlock
            {
                Text = "\uE719",
                FontFamily = Icon,
                FontSize = 15,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        header.Children.Add(_logo);

        var titleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 1 };
        titleStack.Children.Add(new TextBlock { Text = "SmartTeachTool 扩展市场", FontSize = 14, FontWeight = FontWeight.SemiBold, Foreground = _fg });
        titleStack.Children.Add(new TextBlock { Text = $"插件、主题一处装齐 · 随 STP 一起起停 · v1.0.0", FontSize = 11, Foreground = _sub });
        Grid.SetColumn(titleStack, 1);
        header.Children.Add(titleStack);

        var close = new Button
        {
            Content = "\uE711",
            FontFamily = Icon,
            FontSize = 13,
            Width = 34,
            Height = 30,
            Background = Brushes.Transparent,
            Foreground = _sub,
            Margin = new Thickness(0, 0, 14, 0),
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalContentAlignment = HorizontalAlignment.Center
        };
        close.Click += (_, _) => Close();
        Grid.SetColumn(close, 2);
        header.Children.Add(close);

        header.PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginMoveDrag(e);
        };
        root.Children.Add(header);

        // ---- 主体：左导航 + 右内容 ----
        var split = new Grid { ColumnDefinitions = new ColumnDefinitions("196,*") };
        var nav = new StackPanel { Spacing = 4, Margin = new Thickness(14, 6, 8, 14) };
        _pages = new (string Glyph, string Title, Func<Control> Build)[]
        {
            ("\uE80F", "首页", BuildHome),
            ("\uE7B8", "插件", () => BuildList("插件")),
            ("\uE790", "主题", BuildThemes),
            ("\uE946", "关于", BuildAbout)
        };
        var pages = _pages;

        var buttons = new List<Button>();
        for (var i = 0; i < pages.Length; i++)
        {
            var idx = i;
            var b = new Button
            {
                Height = 42,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Background = Brushes.Transparent,
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(12, 0),
                Content = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 10,
                    Children =
                    {
                        new TextBlock { Text = pages[i].Glyph, FontFamily = Icon, FontSize = 15, Foreground = _fg, VerticalAlignment = VerticalAlignment.Center },
                        new TextBlock { Text = pages[i].Title, FontSize = 13, Foreground = _fg, VerticalAlignment = VerticalAlignment.Center }
                    }
                }
            };
            b.Click += (_, _) =>
            {
                for (var k = 0; k < buttons.Count; k++)
                    buttons[k].Background = k == idx ? new SolidColorBrush(Color.Parse(_dark ? "#2EFFFFFF" : "#14000000")) : Brushes.Transparent;
                _page = idx;
                _body.Content = pages[idx].Build();
            };
            buttons.Add(b);
            nav.Children.Add(b);
        }
        buttons[0].Background = new SolidColorBrush(Color.Parse(_dark ? "#2EFFFFFF" : "#14000000"));

        var navHost = new Border
        {
            Background = new SolidColorBrush(Color.Parse(_dark ? "#10FFFFFF" : "#0A000000")),
            CornerRadius = new CornerRadius(14),
            Margin = new Thickness(14, 6, 8, 14),
            Child = nav
        };
        split.Children.Add(navHost);

        var bodyHost = new Border
        {
            Margin = new Thickness(6, 6, 14, 14),
            Child = _body
        };
        Grid.SetColumn(bodyHost, 1);
        split.Children.Add(bodyHost);

        root.Children.Add(split);
        Grid.SetRow(split, 1);
        Content = root;

        _body.Content = BuildHome();

        // 开场：品牌圆牌从小放大一下
        _logo.RenderTransform = TransformOperations.Parse("scale(0.8)");

        Opened += (_, _) => PlayIntro();
    }

    private void PlayIntro()
    {
        var sw = Stopwatch.StartNew();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        timer.Tick += (_, _) =>
        {
            var p = Math.Clamp(sw.ElapsedMilliseconds / 260.0, 0, 1);
            var eased = 1 - Math.Pow(1 - p, 3);
            var s = 0.8 + 0.2 * eased;
            _logo.RenderTransform = TransformOperations.Parse($"scale({s:0.###})");
            if (p >= 1)
            {
                timer.Stop();
                _logo.RenderTransform = TransformOperations.Parse("scale(1)");
            }
        };
        timer.Start();
    }

    // ---------------- 各页 ----------------

    private Control BuildHome()
    {
        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(Head("首页", "插件和主题都在这里，装完即生效，不用重启主程序。"));

        // 头部大卡
        var hero = new Border
        {
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.Parse("#FF2EC4A6"), 0),
                    new GradientStop(Color.Parse("#FF4C8DFF"), 1)
                }
            },
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(20, 18),
            Child = new StackPanel
            {
                Spacing = 6,
                Children =
                {
                    new TextBlock { Text = "SmartTeachPen 的插件都在这儿", FontSize = 19, FontWeight = FontWeight.SemiBold, Foreground = Brushes.White },
                    new TextBlock
                    {
                        Text = $"已装 {Catalog.Installed.Count} 个 · 市场收录 {Catalog.Items.Count} 个 · CI 插件包 {Catalog.CiPackages.Count} 个",
                        FontSize = 12,
                        Foreground = new SolidColorBrush(Color.Parse("#E6FFFFFF"))
                    }
                }
            }
        };
        panel.Children.Add(hero);

        // 导入：手上有 .stpspi 直接装，不用等上架
        panel.Children.Add(Section("导入", "手上已经有插件包就直接装，装完立刻加载，不用重启主程序。"));
        panel.Children.Add(ImportRow());

        // 推荐横排
        panel.Children.Add(Section("推荐", "装机必备的几个，点开就是下载页。"));
        var row = new WrapPanel { Orientation = Orientation.Horizontal, ItemWidth = 236, ItemHeight = 128 };
        foreach (var item in Catalog.Items.Take(6)) row.Children.Add(Card(item, compact: true));
        panel.Children.Add(row);

        return Scroll(panel);
    }

    private Control BuildList(string category)
    {
        var panel = new StackPanel { Spacing = 10 };
        panel.Children.Add(Head(category, "点卡片右下角的按钮去对应仓库的 Releases 下载 .stpspi，装完回到设置里启用。"));
        panel.Children.Add(ImportRow());

        var list = new StackPanel { Spacing = 8 };
        foreach (var item in Catalog.Items.Where(i => i.Category == category)) list.Children.Add(Card(item));
        panel.Children.Add(list);

        if (Catalog.CiPackages.Count > 0)
        {
            panel.Children.Add(Section("CI 插件包", "已放进 data\\ciplugins 的 ClassIsland 插件，由 CI通 载入。"));
            var ci = new StackPanel { Spacing = 4 };
            foreach (var p in Catalog.CiPackages)
                ci.Children.Add(new TextBlock { Text = "· " + p, FontSize = 12, Foreground = _sub });
            panel.Children.Add(ci);
        }

        return Scroll(panel);
    }

    private Control BuildThemes()
    {
        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(Head("主题", "主题色与明暗在外观页切，这里看效果、装主题包。"));

        var row = new WrapPanel { Orientation = Orientation.Horizontal, ItemWidth = 224, ItemHeight = 108 };
        var themes = new[]
        {
            ("#FF2EC4A6", "青屿", "STP 默认强调色"),
            ("#FF4C8DFF", "晴蓝", "课堂投影更稳"),
            ("#FFFF7A45", "暖橙", "低照度教室"),
            ("#FFBF5AF2", "紫墨", "深色下最耐看")
        };
        foreach (var (hex, name, desc) in themes)
        {
            var swatch = new Border
            {
                Background = new SolidColorBrush(Color.Parse(hex)),
                CornerRadius = new CornerRadius(10),
                Height = 46,
                Child = new TextBlock
                {
                    Text = name,
                    FontSize = 13,
                    FontWeight = FontWeight.SemiBold,
                    Foreground = Brushes.White,
                    Margin = new Thickness(10, 0),
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            row.Children.Add(new Border
            {
                Background = _card,
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(10),
                Margin = new Thickness(0, 0, 10, 10),
                Child = new StackPanel
                {
                    Spacing = 8,
                    Children = { swatch, new TextBlock { Text = desc, FontSize = 11, Foreground = _sub } }
                }
            });
        }
        panel.Children.Add(row);
        return Scroll(panel);
    }

    private Control BuildAbout()
    {
        var panel = new StackPanel { Spacing = 10 };
        panel.Children.Add(Head("关于", "SmartTeachTool 是 SmartTeachPen 的原生插件，不是单独一个 exe。"));

        var card = new Border { Background = _card, CornerRadius = new CornerRadius(12), Padding = new Thickness(16) };
        var info = new StackPanel { Spacing = 6 };
        info.Children.Add(new TextBlock { Text = "SmartTeachTool 1.0.0", FontSize = 15, FontWeight = FontWeight.SemiBold, Foreground = _fg });
        info.Children.Add(new TextBlock { Text = $"运行在 SmartTeachPen {_host.AppVersion} 内 · 插件接口 2.0", FontSize = 12, Foreground = _sub });
        info.Children.Add(new TextBlock { Text = "作者 HelloBang-Dev · GPL-3.0", FontSize = 12, Foreground = _sub });
        card.Child = info;
        panel.Children.Add(card);

        panel.Children.Add(Section("链接", ""));
        var links = new WrapPanel { Orientation = Orientation.Horizontal };
        links.Children.Add(Link("项目仓库", "https://github.com/HelloBang-Dev/SmartTeachTool"));
        links.Children.Add(Link("问题反馈", "https://github.com/HelloBang-Dev/SmartTeachTool/issues"));
        links.Children.Add(Link("贡献插件", "mailto:hellobang.dev@qq.com?subject=SmartTeachTool%20%E6%8F%90%E4%BA%A4%E6%8F%92%E4%BB%B6"));
        links.Children.Add(Link("ClassIsland", "https://classisland.tech/"));
        panel.Children.Add(links);

        return Scroll(panel);
    }

    // ---------------- 导入 ----------------

    /// <summary>「导入插件包」那一排按钮。</summary>
    private Control ImportRow()
    {
        var row = new WrapPanel { Orientation = Orientation.Horizontal };

        var stp = new Button
        {
            Content = "导入插件包（.stpspi）",
            FontSize = 12,
            Padding = new Thickness(14, 6),
            Margin = new Thickness(0, 0, 8, 8),
            Background = _accent,
            Foreground = Brushes.White
        };
        stp.Click += (_, _) => ImportStp();
        row.Children.Add(stp);

        var ci = new Button
        {
            Content = "导入 CI 插件包（.cipx）",
            FontSize = 12,
            Padding = new Thickness(14, 6),
            Margin = new Thickness(0, 0, 8, 8),
            Background = new SolidColorBrush(Color.Parse(_dark ? "#2AFFFFFF" : "#0F000000")),
            Foreground = _fg
        };
        ci.Click += (_, _) => ImportCi();
        row.Children.Add(ci);

        return row;
    }

    private void ImportStp()
    {
        _host.PickFile("stpspi", "选择 STP 插件包（.stpspi）", path =>
        {
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                var id = _host.InstallPluginPackage(path);
                _host.Toast("已导入并启用插件：" + id);
            }
            catch (Exception ex)
            {
                _host.Toast("导入失败：" + ex.Message);
            }
            Refresh();
        });
    }

    private void ImportCi()
    {
        _host.PickFile("cipx", "选择 ClassIsland 插件包（.cipx）", path =>
        {
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                var to = _host.InstallCiPackage(path);
                _host.Toast("已放进 CI 插件包目录，到「CI 插件」页点重新载入即可生效：" + Path.GetFileName(to));
            }
            catch (Exception ex)
            {
                _host.Toast("导入失败：" + ex.Message);
            }
            Refresh();
        });
    }

    /// <summary>装完重新扫一遍，当前页原地刷新。</summary>
    private void Refresh()
    {
        try { Catalog.Load(_host); } catch { }
        if (_pages is null || _page < 0 || _page >= _pages.Length) return;
        _body.Content = _pages[_page].Build();
    }

    // ---------------- 组件 ----------------

    /// <summary>插件自己带图标的就用真图标，没带的才退回字体图标。</summary>
    private Control IconOf(MarketItem item, bool compact)
    {
        if (item.IconPath.Length > 0 && File.Exists(item.IconPath))
        {
            try
            {
                var bmp = new Avalonia.Media.Imaging.Bitmap(item.IconPath);
                return new Border
                {
                    CornerRadius = new CornerRadius(8),
                    ClipToBounds = true,
                    Child = new Image
                    {
                        Source = bmp,
                        Stretch = Stretch.UniformToFill,
                        Width = compact ? 32 : 36,
                        Height = compact ? 32 : 36
                    }
                };
            }
            catch { }
        }
        return new TextBlock
        {
            Text = item.Glyph,
            FontFamily = Icon,
            FontSize = compact ? 15 : 17,
            Foreground = _fg,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    private Control Card(MarketItem item, bool compact = false)
    {
        var badge = new Border
        {
            Background = item.Installed ? new SolidColorBrush(Color.Parse("#332EC4A6")) : new SolidColorBrush(Color.Parse("#224C8DFF")),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(7, 2),
            Child = new TextBlock
            {
                Text = item.Installed ? (item.InstalledVersion.Length > 0 ? $"已装 {item.InstalledVersion}" : "已装") : "未安装",
                FontSize = 10,
                Foreground = item.Installed ? new SolidColorBrush(Color.Parse("#FF2EC4A6")) : _accent
            }
        };

        var top = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        var badgeHost = new Border
        {
            Width = compact ? 32 : 36,
            Height = compact ? 32 : 36,
            CornerRadius = new CornerRadius(10),
            Background = new SolidColorBrush(Color.Parse(_dark ? "#2EFFFFFF" : "#11000000")),
            Child = IconOf(item, compact)
        };
        top.Children.Add(badgeHost);

        var mid = new StackPanel { Spacing = 1, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
        mid.Children.Add(new TextBlock { Text = item.Name, FontSize = compact ? 12.5 : 13.5, FontWeight = FontWeight.SemiBold, Foreground = _fg, TextTrimming = TextTrimming.CharacterEllipsis });
        mid.Children.Add(new TextBlock { Text = item.Category, FontSize = 10.5, Foreground = _sub });
        Grid.SetColumn(mid, 1);
        top.Children.Add(mid);
        Grid.SetColumn(badge, 2);
        top.Children.Add(badge);

        var stack = new StackPanel { Spacing = compact ? 6 : 8 };
        stack.Children.Add(top);
        stack.Children.Add(new TextBlock
        {
            Text = item.Summary,
            FontSize = 11.5,
            Foreground = _sub,
            TextWrapping = TextWrapping.Wrap,
            MaxHeight = compact ? 34 : 40,
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        if (item.Note.Length > 0)
            stack.Children.Add(new TextBlock { Text = item.Note, FontSize = 10.5, Foreground = new SolidColorBrush(Color.Parse("#FF2EC4A6")) });

        var btn = new Button
        {
            Content = item.Installed ? "打开仓库" : "去下载",
            FontSize = 11.5,
            Padding = new Thickness(12, 4),
            HorizontalAlignment = HorizontalAlignment.Left,
            Background = new SolidColorBrush(Color.Parse(_dark ? "#2AFFFFFF" : "#0F000000"))
        };
        btn.Click += (_, _) => OpenUrl(item.Url);
        stack.Children.Add(btn);

        return new Border
        {
            Background = _card,
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12),
            Margin = compact ? new Thickness(0, 0, 10, 10) : new Thickness(0),
            Child = stack
        };
    }

    private Button Link(string text, string url)
    {
        var b = new Button
        {
            Content = text,
            FontSize = 12,
            Padding = new Thickness(12, 5),
            Margin = new Thickness(0, 0, 8, 8),
            Background = new SolidColorBrush(Color.Parse(_dark ? "#2AFFFFFF" : "#0F000000")),
            Foreground = _fg
        };
        b.Click += (_, _) => OpenUrl(url);
        return b;
    }

    private Control Head(string title, string sub)
    {
        var s = new StackPanel { Spacing = 2, Margin = new Thickness(0, 0, 0, 4) };
        s.Children.Add(new TextBlock { Text = title, FontSize = 22, FontWeight = FontWeight.SemiBold, Foreground = _fg });
        if (sub.Length > 0) s.Children.Add(new TextBlock { Text = sub, FontSize = 11.5, Foreground = _sub });
        return s;
    }

    private Control Section(string title, string sub)
    {
        var s = new StackPanel { Spacing = 1, Margin = new Thickness(0, 6, 0, 0) };
        s.Children.Add(new TextBlock { Text = title, FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = _fg });
        if (sub.Length > 0) s.Children.Add(new TextBlock { Text = sub, FontSize = 11, Foreground = _sub });
        return s;
    }

    private static Control Scroll(Control content) =>
        new ScrollViewer { Content = content, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };

    private static void OpenUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return;
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
    }
}



