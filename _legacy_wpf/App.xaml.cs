using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SmartTeachTool;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Directory.CreateDirectory(Services.MarketService.DataDir);
        Services.EmbeddedPackages.Ensure();

        var shot = ArgValue(e.Args, "--shot");
        var install = ArgValue(e.Args, "--install");
        if (install is not null)
        {
            try { Services.MarketService.InstallAsync(install).GetAwaiter().GetResult(); }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "安装失败", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            Shutdown();
            return;
        }

        if (shot is not null)
        {
            // 出图模式：离屏渲染，不进启动页逻辑
            if (e.Args.Contains("--splash"))
            {
                var sp = new SplashWindow(animate: false) { Left = -4000, Top = -4000, ShowInTaskbar = false };
                sp.Show();
                sp.UpdateLayout();
                SaveShot(sp, shot);
                sp.Close();
            }
            else
            {
                var page = ArgValue(e.Args, "--page") ?? "home";
                var win = new MainWindow(page) { Left = -4000, Top = -4000, ShowInTaskbar = false };
                win.Show();
                // 等异步软件源加载完再截
                var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1200) };
                timer.Tick += (_, _) =>
                {
                    timer.Stop();
                    win.UpdateLayout();
                    SaveShot(win, shot);
                    Shutdown();
                };
                timer.Start();
                return;
            }
            Shutdown();
            return;
        }

        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        var splash = new SplashWindow();
        splash.Show();
        splash.WhenReady(() =>
        {
            var main = new MainWindow();
            MainWindow = main;
            main.Show();
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            splash.Close();
        }, 1600);
    }

    private static string? ArgValue(string[] args, string name)
    {
        var i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    private static void SaveShot(Window win, string path)
    {
        var content = (FrameworkElement)win.Content;
        var w = (int)Math.Ceiling(content.ActualWidth);
        var h = (int)Math.Ceiling(content.ActualHeight);
        if (w <= 0 || h <= 0) return;
        var bmp = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(content);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bmp));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var fs = File.Create(path);
        encoder.Save(fs);
    }
}
