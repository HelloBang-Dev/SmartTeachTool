using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using SmartTeachTool.Services;

namespace SmartTeachTool;

public partial class MainWindow : Window
{
    private MarketFeed _feed = new();
    private string _page = "home";
    private bool _ready;

    public MainWindow(string startPage = "home")
    {
        InitializeComponent();
        _page = startPage;
        BuildBanners();
        Loaded += async (_, _) =>
        {
            UpdateStpChip();
            await ReloadFeedAsync();
            ShowPage(_page);
        };
    }

    // ================= 数据 =================

    private async Task ReloadFeedAsync()
    {
        _feed = await MarketService.LoadFeedAsync();
        BuildHome();
        BuildPluginPage();
        BuildThemePage();
        UpdateStpChip();
        UpdateAbout();
        _ready = true;
    }

    private void UpdateStpChip()
    {
        var root = MarketService.StpRoot;
        StpChip.Content = root is null ? "STP 未连接" : "STP 已连接";
        StpChip.ToolTip = root is null
            ? "没找到 SmartTeachPen，点我指定它的安装目录"
            : "SmartTeachPen：" + root + "\n点击可重新指定";
    }

    private void UpdateAbout()
    {
        var root = MarketService.StpRoot;
        if (root is null)
        {
            AboutStp.Text = "当前没有找到 SmartTeachPen。把它和本程序放在同一个文件夹，或者点顶栏「STP 未连接」指定安装目录，之后就能一键安装扩展。";
            return;
        }
        var plugins = Directory.Exists(Path.Combine(MarketService.StpDataDir, "plugins"))
            ? Directory.GetDirectories(Path.Combine(MarketService.StpDataDir, "plugins")).Length
            : 0;
        var themes = Directory.Exists(Path.Combine(MarketService.StpDataDir, "themes"))
            ? Directory.GetDirectories(Path.Combine(MarketService.StpDataDir, "themes")).Length
            : 0;
        AboutStp.Text = $"安装目录：{root}\n数据目录：{MarketService.StpDataDir}\n已装插件 {plugins} 个 · 已装主题 {themes} 套";
    }

    // ================= 顶栏 =================

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        if (sender is RadioButton rb && rb.Tag is string tag) ShowPage(tag);
    }

    private void ShowPage(string tag)
    {
        _page = tag;
        PageHome.Visibility = tag == "home" ? Visibility.Visible : Visibility.Collapsed;
        PagePlugins.Visibility = tag == "plugin" ? Visibility.Visible : Visibility.Collapsed;
        PageThemes.Visibility = tag == "theme" ? Visibility.Visible : Visibility.Collapsed;
        PageAbout.Visibility = tag == "about" ? Visibility.Visible : Visibility.Collapsed;

        NavHome.IsChecked = tag == "home";
        NavPlugin.IsChecked = tag == "plugin";
        NavTheme.IsChecked = tag == "theme";
        NavAbout.IsChecked = tag == "about";

        Scroller.ScrollToTop();
        if (tag is "plugin" or "theme") ApplySearch();
    }

    private void GoPlugin_Click(object sender, RoutedEventArgs e) => ShowPage("plugin");

    private void GoTheme_Click(object sender, RoutedEventArgs e) => ShowPage("theme");

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        SearchHint.Visibility = string.IsNullOrEmpty(SearchBox.Text) ? Visibility.Visible : Visibility.Collapsed;
        if (!_ready) return;
        ApplySearch();
    }

    private void ApplySearch()
    {
        var q = SearchBox.Text.Trim();
        if (q.Length > 0 && _page == "home") ShowPage("plugin");
        if (_page is "plugin" or "theme") ShowPageLists(q);
    }

    // ================= 首页 =================

    private void BuildBanners()
    {
        BannerRow.Children.Clear();
        BannerRow.Children.Add(MakeBanner("把扩展装进你的课堂",
            "插件 · 主题 · 尺规，一处配齐\n装完直接在主栏里用，不用重启",
            Color.FromRgb(0x23, 0xA2, 0xF5), Color.FromRgb(0x0A, 0x59, 0xF7)));
        BannerRow.Children.Add(MakeBanner("一套主题，全班同款",
            "写一个 theme.json，导出 .stptm\n学生机双击就换，颜色一次到位",
            Color.FromRgb(0xFF, 0xC7, 0x3C), Color.FromRgb(0xFF, 0x7A, 0x45)));
    }

    private Border MakeBanner(string title, string sub, Color from, Color to)
    {
        var brush = new LinearGradientBrush(from, to, new Point(0, 0), new Point(1, 1));
        var card = new Border
        {
            Width = 552, Height = 218, CornerRadius = new CornerRadius(12), Margin = new Thickness(0, 0, 12, 0),
            Background = brush, ClipToBounds = true, Cursor = Cursors.Hand
        };
        var grid = new Grid();
        // 装饰：右侧半透明的品牌斜片
        var deco = new System.Windows.Shapes.Polygon
        {
            Points = new PointCollection { new(300, 40), new(520, 0), new(520, 218), new(300, 178) },
            Fill = new SolidColorBrush(Color.FromArgb(38, 255, 255, 255))
        };
        grid.Children.Add(deco);
        var deco2 = new System.Windows.Shapes.Ellipse
        {
            Width = 220, Height = 220, Fill = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255)),
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, -70, -80)
        };
        grid.Children.Add(deco2);

        var text = new StackPanel { Margin = new Thickness(34, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        text.Children.Add(new TextBlock
        {
            Text = title, FontSize = 27, FontWeight = FontWeights.Bold, Foreground = Brushes.White
        });
        text.Children.Add(new TextBlock
        {
            Text = sub, FontSize = 14, Foreground = new SolidColorBrush(Color.FromArgb(230, 255, 255, 255)),
            Margin = new Thickness(0, 12, 0, 0), LineHeight = 22
        });
        var go = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(46, 255, 255, 255)), CornerRadius = new CornerRadius(15),
            Padding = new Thickness(16, 7, 16, 7), HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 20, 0, 0)
        };
        go.Child = new TextBlock { Text = "去看看  ›", FontSize = 13, Foreground = Brushes.White };
        text.Children.Add(go);
        grid.Children.Add(text);

        card.Child = grid;
        card.MouseLeftButtonUp += (_, _) => ShowPage(title.Contains("主题") ? "theme" : "plugin");
        return card;
    }

    private void BuildHome()
    {
        var plugins = _feed.Items.Where(i => !i.IsTheme).OrderByDescending(i => i.Featured).ThenByDescending(i => i.Downloads).ToList();
        var themes = _feed.Items.Where(i => i.IsTheme).OrderByDescending(i => i.Featured).ThenByDescending(i => i.Downloads).ToList();

        FeaturedPlugins.Children.Clear();
        foreach (var item in plugins.Take(8)) FeaturedPlugins.Children.Add(MakeFeatureTile(item));

        FeaturedThemes.Children.Clear();
        foreach (var item in themes.Take(8)) FeaturedThemes.Children.Add(MakeFeatureTile(item));

        PopularGrid.Children.Clear();
        foreach (var item in _feed.Items.OrderByDescending(i => i.Downloads).Take(6))
            PopularGrid.Children.Add(MakePopularRow(item));
    }

    /// <summary>首页图标格：插件用 64×64 方图，主题用 104×64 预览条，和华为「精品应用」一行一个。</summary>
    private FrameworkElement MakeFeatureTile(MarketItem item)
    {
        var themeStyle = item.IsTheme;
        var box = new StackPanel
        {
            Width = themeStyle ? 116 : 104, Margin = new Thickness(0, 0, 6, 14), Cursor = Cursors.Hand
        };
        var icon = new Border
        {
            Width = themeStyle ? 104 : 64, Height = 64, CornerRadius = new CornerRadius(themeStyle ? 10 : 15),
            ClipToBounds = true,
            HorizontalAlignment = HorizontalAlignment.Center,
            Background = themeStyle ? ThemeGradient(item) : new SolidColorBrush(Color.FromRgb(0xF2, 0xF4, 0xF8))
        };
        var img = LoadImage(themeStyle ? item.Preview : item.Icon);
        if (img is not null) icon.Child = new Image { Source = img, Stretch = Stretch.UniformToFill };
        else if (!themeStyle) icon.Child = LetterTile(item.Name);

        box.Children.Add(icon);
        box.Children.Add(new TextBlock
        {
            Text = item.Name, FontSize = 12.5, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 9, 0, 0),
            TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = themeStyle ? 112 : 100
        });
        box.MouseLeftButtonUp += (_, _) => ShowPage(item.IsTheme ? "theme" : "plugin");
        return box;
    }

    private FrameworkElement MakePopularRow(MarketItem item)
    {
        var card = new Border
        {
            Margin = new Thickness(0, 0, 0, 4), Padding = new Thickness(4, 10, 4, 10),
            Background = Brushes.Transparent, CornerRadius = new CornerRadius(10)
        };
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var icon = new Border
        {
            Width = 58, Height = 58, CornerRadius = new CornerRadius(14), ClipToBounds = true,
            Background = item.IsTheme ? ThemeGradient(item) : new SolidColorBrush(Color.FromRgb(0xF2, 0xF4, 0xF8)),
            Margin = new Thickness(0, 0, 14, 0)
        };
        var img = LoadImage(item.IsTheme ? item.Preview : item.Icon);
        if (img is not null) icon.Child = new Image { Source = img, Stretch = Stretch.UniformToFill };
        else if (!item.IsTheme) icon.Child = LetterTile(item.Name);
        grid.Children.Add(icon);

        var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        info.Children.Add(new TextBlock { Text = item.Name, Style = (Style)FindResource("RowName") });
        var meta = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
        meta.Children.Add(new TextBlock
        {
            Text = item.StarsText, FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xA8, 0x1E)),
            Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center
        });
        meta.Children.Add(new TextBlock
        {
            Text = string.IsNullOrWhiteSpace(item.Category) ? item.KindName : item.Category,
            FontSize = 12, Foreground = (Brush)FindResource("TextSub")
        });
        info.Children.Add(meta);
        info.Children.Add(new TextBlock
        {
            Text = item.Description, Style = (Style)FindResource("RowDesc"), Margin = new Thickness(0, 5, 0, 0), MaxWidth = 400
        });
        Grid.SetColumn(info, 1);
        grid.Children.Add(info);

        var action = MakeInstallButton(item);
        action.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(action, 2);
        grid.Children.Add(action);

        card.Child = grid;
        return card;
    }

    // ================= 插件页 / 主题页 =================

    private void BuildPluginPage() => ShowPageLists(SearchBox.Text.Trim());

    private void BuildThemePage() => ShowPageLists(SearchBox.Text.Trim());

    private void ShowPageLists(string query)
    {
        var items = _feed.Items.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(query))
        {
            var q = query.Trim();
            items = items.Where(i =>
                i.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                i.Description.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                i.Author.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                i.Category.Contains(q, StringComparison.OrdinalIgnoreCase));
        }
        var list = items.ToList();

        var plugins = list.Where(i => !i.IsTheme).OrderByDescending(i => i.Featured).ThenByDescending(i => i.Downloads).ToList();
        var themes = list.Where(i => i.IsTheme).OrderByDescending(i => i.Featured).ThenByDescending(i => i.Downloads).ToList();

        PluginGrid.Children.Clear();
        foreach (var item in plugins) PluginGrid.Children.Add(MakeListCard(item));
        PluginEmpty.Visibility = plugins.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        PluginSubtitle.Text = $"{plugins.Count} 个插件 · 装好即在 SmartTeachPen 里生效" +
                              (MarketService.StpRoot is null ? " · 还没连上 STP" : "");

        ThemeGrid.Children.Clear();
        foreach (var item in themes) ThemeGrid.Children.Add(MakeThemeCard(item));
        ThemeEmpty.Visibility = themes.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        ThemeSubtitle.Text = $"{themes.Count} 套主题 · 安装后到 STP 设置 → 主题里点开开关";
    }

    /// <summary>插件/主题列表卡：248 宽，图标 + 名称 + 版本作者 + 描述 + 安装。</summary>
    private Border MakeListCard(MarketItem item)
    {
        var card = new Border
        {
            Width = 268, Margin = new Thickness(0, 0, 14, 14), Padding = new Thickness(16, 14, 16, 14),
            Style = (Style)FindResource("Card")
        };
        var stack = new StackPanel();
        var head = new Grid();
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var icon = new Border
        {
            Width = 46, Height = 46, CornerRadius = new CornerRadius(12), ClipToBounds = true,
            Background = new SolidColorBrush(Color.FromRgb(0xF2, 0xF4, 0xF8)), Margin = new Thickness(0, 0, 12, 0)
        };
        var img = LoadImage(item.Icon);
        icon.Child = img is not null ? new Image { Source = img, Stretch = Stretch.UniformToFill } : LetterTile(item.Name);
        head.Children.Add(icon);

        var title = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        title.Children.Add(new TextBlock { Text = item.Name, FontSize = 14.5, FontWeight = FontWeights.SemiBold });
        title.Children.Add(new TextBlock
        {
            Text = $"v{item.Version} · {(string.IsNullOrWhiteSpace(item.Author) ? "未知作者" : item.Author)}",
            FontSize = 11.5, Foreground = (Brush)FindResource("TextSub"), Margin = new Thickness(0, 3, 0, 0)
        });
        Grid.SetColumn(title, 1);
        head.Children.Add(title);
        stack.Children.Add(head);

        stack.Children.Add(new TextBlock
        {
            Text = item.Description, Style = (Style)FindResource("RowDesc"), TextWrapping = TextWrapping.Wrap,
            Height = 38, Margin = new Thickness(0, 12, 0, 0)
        });

        var footer = new Grid { Margin = new Thickness(0, 12, 0, 0) };
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        footer.Children.Add(new TextBlock
        {
            Text = $"{item.StarsText}   {item.DownloadsText}", FontSize = 11,
            Foreground = (Brush)FindResource("TextFaint"), VerticalAlignment = VerticalAlignment.Center
        });
        var action = MakeInstallButton(item);
        Grid.SetColumn(action, 1);
        footer.Children.Add(action);
        stack.Children.Add(footer);

        card.Child = stack;
        return card;
    }

    /// <summary>主题卡：上面 216×112 预览，下面名字作者 + 安装。</summary>
    private Border MakeThemeCard(MarketItem item)
    {
        var card = new Border
        {
            Width = 268, Margin = new Thickness(0, 0, 14, 14), ClipToBounds = true,
            Style = (Style)FindResource("Card")
        };
        var stack = new StackPanel();

        var preview = new Grid { Height = 122, ClipToBounds = true };
        preview.SizeChanged += (_, _) =>
            preview.Clip = new RectangleGeometry(new Rect(0, 0, preview.ActualWidth, preview.ActualHeight), 13, 13);
        preview.Children.Add(new Border { Background = ThemeGradient(item) });
        var img = LoadImage(item.Preview);
        if (img is not null) preview.Children.Add(new Image { Source = img, Stretch = Stretch.UniformToFill });
        else preview.Children.Add(new TextBlock
        {
            Text = item.Name, FontSize = 17, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
        });
        stack.Children.Add(preview);

        var body = new StackPanel { Margin = new Thickness(16, 12, 16, 14) };
        body.Children.Add(new TextBlock { Text = item.Name, FontSize = 14.5, FontWeight = FontWeights.SemiBold });
        body.Children.Add(new TextBlock
        {
            Text = $"v{item.Version} · {(string.IsNullOrWhiteSpace(item.Author) ? "未知作者" : item.Author)} · {item.DownloadsText}",
            FontSize = 11.5, Foreground = (Brush)FindResource("TextSub"), Margin = new Thickness(0, 3, 0, 0)
        });
        body.Children.Add(new TextBlock
        {
            Text = item.Description, Style = (Style)FindResource("RowDesc"), TextWrapping = TextWrapping.Wrap,
            Height = 34, Margin = new Thickness(0, 9, 0, 0)
        });
        var action = MakeInstallButton(item);
        action.HorizontalAlignment = HorizontalAlignment.Left;
        action.Margin = new Thickness(0, 10, 0, 0);
        body.Children.Add(action);
        stack.Children.Add(body);

        card.Child = stack;
        return card;
    }

    // ================= 安装按钮 =================

    private Button MakeInstallButton(MarketItem item)
    {
        var installed = MarketService.IsInstalled(item);
        var btn = new Button
        {
            Style = (Style)FindResource("Pill"),
            Content = installed ? "已安装" : "安装",
            Tag = item,
            MinWidth = 68
        };
        if (installed) btn.Foreground = (Brush)FindResource("TextFaint");
        btn.Click += async (_, _) => await InstallItemAsync(item, btn);
        return btn;
    }

    private async Task InstallItemAsync(MarketItem item, Button btn)
    {
        if (MarketService.IsInstalled(item))
        {
            RevealInExplorer(Path.Combine(MarketService.StpDataDir, item.IsTheme ? "themes" : "plugins"));
            return;
        }

        btn.IsEnabled = false;
        btn.Content = "安装中…";
        try
        {
            var path = await ResolvePackageAsync(item);
            var name = await MarketService.InstallAsync(path);
            btn.Content = "已安装";
            btn.Foreground = (Brush)FindResource("TextFaint");
            Toast($"已安装：{name}" + (item.IsTheme ? "，去 STP 设置 → 主题里打开开关" : "，已在 STP 里启用"));
            UpdateAbout();
        }
        catch (Exception ex)
        {
            btn.Content = "安装";
            btn.IsEnabled = true;
            MessageBox.Show(this, ex.Message, "安装失败", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async Task<string> ResolvePackageAsync(MarketItem item)
    {
        if (string.IsNullOrWhiteSpace(item.File)) throw new InvalidOperationException("这一项没有提供安装包地址");
        if (File.Exists(item.File)) return item.File;

        if (item.File.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            Directory.CreateDirectory(Path.Combine(MarketService.DataDir, "cache"));
            var dest = Path.Combine(MarketService.DataDir, "cache", Path.GetFileName(new Uri(item.File).LocalPath));
            using var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(60) };
            var bytes = await http.GetByteArrayAsync(item.File);
            await File.WriteAllBytesAsync(dest, bytes);
            return dest;
        }
        throw new FileNotFoundException("找不到安装包：" + item.File);
    }

    // ================= 顶栏动作 =================

    private void StpChip_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title = "选择 SmartTeachPen.exe（或它所在的目录里任意文件）",
            Filter = "SmartTeachPen|SmartTeachPen.exe|所有文件|*.*",
            CheckFileExists = true
        };
        if (dlg.ShowDialog(this) != true) return;
        var dir = Path.GetDirectoryName(dlg.FileName)!;
        if (!File.Exists(Path.Combine(dir, "SmartTeachPen.exe")))
        {
            MessageBox.Show(this, "这个目录里没有 SmartTeachPen.exe，请选 STP 的安装目录。", "没找到 STP",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        MarketService.SetStpRoot(dir);
        UpdateStpChip();
        UpdateAbout();
        BuildPluginPage();
        BuildThemePage();
        Toast("已连接 SmartTeachPen：" + dir);
    }

    private async void LocalInstall_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title = "选择 STP 扩展包或主题包",
            Filter = "STP 扩展 (*.stp.plugins)|*.stp.plugins|STP 主题 (*.stptm)|*.stptm|所有支持的包|*.stp.plugins;*.stptm",
            CheckFileExists = true
        };
        if (dlg.ShowDialog(this) != true) return;
        try
        {
            var name = await MarketService.InstallAsync(dlg.FileName);
            Toast("已安装：" + name);
            BuildPluginPage();
            BuildThemePage();
            UpdateAbout();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "安装失败", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OpenStpData_Click(object sender, RoutedEventArgs e) => RevealInExplorer(MarketService.StpDataDir);

    private void OpenLink_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string url })
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
    }

    private void OpenDoc_Click(object sender, RoutedEventArgs e)
    {
        var name = (sender as Button)?.Tag as string == "docs" ? "插件开发指南.md" : "主题包制作.md";
        foreach (var dir in new[] { MarketService.BaseDir, MarketService.StpRoot ?? "" })
        {
            var path = Path.Combine(dir, "docs", name);
            if (File.Exists(path)) { RevealInExplorer(path); return; }
        }
        MessageBox.Show(this, "文档没有随程序一起发布，可以在仓库 docs 目录里找到：" + name, "打开文档",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }

    // ================= 小工具 =================

    private void Toast(string message)
    {
        var tip = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(235, 32, 33, 38)), CornerRadius = new CornerRadius(10),
            Padding = new Thickness(18, 10, 18, 10), HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 34), Opacity = 0
        };
        tip.Child = new TextBlock { Text = message, Foreground = Brushes.White, FontSize = 13 };
        if (Content is Grid root)
        {
            root.Children.Add(tip);
            tip.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)));
            var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2600) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                tip.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(260)));
                var clean = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
                clean.Tick += (_, _) => { clean.Stop(); root.Children.Remove(tip); };
                clean.Start();
            };
            timer.Start();
        }
    }

    private static void RevealInExplorer(string path)
    {
        try
        {
            if (Directory.Exists(path)) Process.Start("explorer.exe", $"\"{path}\"");
            else if (File.Exists(path)) Process.Start("explorer.exe", $"/select,\"{path}\"");
        }
        catch { }
    }

    private FrameworkElement LetterTile(string name)
    {
        return new TextBlock
        {
            Text = name.Length > 0 ? name[..1] : "S", FontSize = 20, FontWeight = FontWeights.Bold,
            Foreground = (Brush)FindResource("Accent"), HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    private static BitmapImage? LoadImage(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;
        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.UriSource = new Uri(path);
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch { return null; }
    }

    /// <summary>没预览图时的主题底色：按名字散列取一对同色系。</summary>
    private static Brush ThemeGradient(MarketItem item)
    {
        var palettes = new[]
        {
            (Color.FromRgb(0x1E, 0x6F, 0x9E), Color.FromRgb(0x6F, 0xC7, 0xE8)),
            (Color.FromRgb(0x5B, 0x3D, 0x8E), Color.FromRgb(0xA9, 0x8B, 0xE0)),
            (Color.FromRgb(0x1F, 0x6F, 0x54), Color.FromRgb(0x6F, 0xC7, 0xA0)),
            (Color.FromRgb(0x8A, 0x4B, 0x1E), Color.FromRgb(0xE0, 0xA9, 0x6F)),
            (Color.FromRgb(0x2B, 0x39, 0x5E), Color.FromRgb(0x6E, 0x8B, 0xD0))
        };
        var hash = 0;
        foreach (var c in item.Name) hash = (hash * 31 + c) & 0x7fffffff;
        var (a, b) = palettes[hash % palettes.Length];
        return new LinearGradientBrush(a, b, new Point(0, 0), new Point(1, 1));
    }
}
