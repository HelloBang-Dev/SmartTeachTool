using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace SmartTeachTool;

/// <summary>启动页：Logo 缩放淡入 + 标题上浮 + 加载条来回跑，跑完通知主窗口。</summary>
public partial class SplashWindow : Window
{
    private bool _done;

    public SplashWindow(bool animate = true)
    {
        InitializeComponent();
        if (animate) Play();
        else
        {
            LogoScale.ScaleX = LogoScale.ScaleY = 1;
            Logo.Opacity = 1;
            AppTitle.Opacity = Subtitle.Opacity = Tip.Opacity = 1;
            Canvas.SetLeft(Runner, 90);
        }
    }

    private void Play()
    {
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

        Logo.Opacity = 0;
        var logoIn = new Storyboard();
        logoIn.Children.Add(Fade(Logo, 0, 1, 520));
        var scale = new DoubleAnimation(0.82, 1, TimeSpan.FromMilliseconds(620)) { EasingFunction = ease };
        Storyboard.SetTarget(scale, LogoScale);
        Storyboard.SetTargetProperty(scale, new PropertyPath(ScaleTransform.ScaleXProperty));
        logoIn.Children.Add(scale);
        var scaleY = scale.Clone();
        Storyboard.SetTarget(scaleY, LogoScale);
        Storyboard.SetTargetProperty(scaleY, new PropertyPath(ScaleTransform.ScaleYProperty));
        logoIn.Children.Add(scaleY);
        logoIn.Begin();

        AppTitle.Opacity = Subtitle.Opacity = Tip.Opacity = 0;
        Animate(AppTitle, 180, 0, 1, 16);
        Animate(Subtitle, 280, 0, 1, 12);
        Animate(Tip, 420, 0, 1, 10);

        Track.Opacity = 0;
        Animate(Track, 300, 0, 1, 0);

        // 加载条来回滑动（300 宽轨道，90 宽滑块）
        var run = new DoubleAnimation(-90, 300, TimeSpan.FromMilliseconds(900))
        {
            RepeatBehavior = RepeatBehavior.Forever,
            AutoReverse = true,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        Storyboard.SetTarget(run, Runner);
        Storyboard.SetTargetProperty(run, new PropertyPath("(Canvas.Left)"));
        var sb = new Storyboard();
        sb.Children.Add(run);
        sb.Begin();
    }

    private static DoubleAnimation Fade(UIElement target, double from, double to, int ms)
    {
        var a = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(ms))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        Storyboard.SetTarget(a, target);
        Storyboard.SetTargetProperty(a, new PropertyPath(OpacityProperty));
        return a;
    }

    private static void Animate(UIElement target, int delayMs, double from, double to, double riseY)
    {
        var sb = new Storyboard { BeginTime = TimeSpan.FromMilliseconds(delayMs) };
        var fade = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(420))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        Storyboard.SetTarget(fade, target);
        Storyboard.SetTargetProperty(fade, new PropertyPath(OpacityProperty));
        sb.Children.Add(fade);

        if (riseY > 0)
        {
            var tt = new TranslateTransform(0, riseY);
            target.RenderTransform = tt;
            var rise = new DoubleAnimation(riseY, 0, TimeSpan.FromMilliseconds(480))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            Storyboard.SetTarget(rise, tt);
            Storyboard.SetTargetProperty(rise, new PropertyPath(TranslateTransform.YProperty));
            sb.Children.Add(rise);
        }
        sb.Begin();
    }

    /// <summary>启动页停留结束后回调（主窗口接管）。</summary>
    public void WhenReady(Action action, int delayMs = 1500)
    {
        var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(delayMs) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            if (_done) return;
            _done = true;
            action();
        };
        timer.Start();
    }
}
