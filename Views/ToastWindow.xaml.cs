using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using ScreenKeys.Services;

namespace ScreenKeys.Views;

/// <summary>主条上方的小提示（例如「✅ 已复制」）。不抢焦点、不占布局、自动淡出。</summary>
public partial class ToastWindow : Window
{
    private static ToastWindow? _current;

    private readonly DispatcherTimer _hideTimer;
    private Window? _anchor;
    private FrameworkElement? _target;
    private bool _closing;

    private ToastWindow()
    {
        InitializeComponent();
        Opacity = 0;
        _hideTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1100) };
        _hideTimer.Tick += (_, _) =>
        {
            _hideTimer.Stop();
            FadeOut();
        };
        Loaded += (_, _) =>
        {
            WindowStyles.MakeNonActivatable(this);
            WindowStyles.ForceTopmost(this);
            Position();
            FadeIn();
            _hideTimer.Start();
        };
    }

    /// <summary>弹出提示，水平居中对齐 <paramref name="target"/>（为空时居中对齐整个主条）。</summary>
    public static void ShowToast(Window anchor, string text, FrameworkElement? target = null)
    {
        CloseCurrent();

        var toast = new ToastWindow { _anchor = anchor, _target = target };
        toast.ToastText.Text = text;
        _current = toast;
        toast.Show();
    }

    /// <summary>主窗口关闭时一并收掉。</summary>
    public static void CloseCurrent() => _current?.CloseToast();

    private void Position()
    {
        if (_anchor is null) return;

        UpdateLayout();
        var width = ActualWidth > 0 ? ActualWidth : DesiredSize.Width;
        var height = ActualHeight > 0 ? ActualHeight : DesiredSize.Height;

        double centerX;
        double top;
        if (_target is not null && _target.IsDescendantOf(_anchor))
        {
            var p = _target.TransformToAncestor(_anchor).Transform(new Point(_target.ActualWidth / 2, 0));
            centerX = _anchor.Left + p.X;
            top = _anchor.Top + p.Y;
        }
        else
        {
            centerX = _anchor.Left + _anchor.ActualWidth / 2;
            top = _anchor.Top;
        }

        Left = centerX - width / 2;
        Top = top - height - 10;
    }

    private void FadeIn()
    {
        BeginAnimation(OpacityProperty,
            new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(120)));
    }

    private void FadeOut()
    {
        if (_closing) return;
        var anim = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(180));
        anim.Completed += (_, _) => CloseToast();
        BeginAnimation(OpacityProperty, anim);
    }

    private void CloseToast()
    {
        if (_closing) return;
        _closing = true;
        _hideTimer.Stop();
        if (ReferenceEquals(_current, this))
            _current = null;
        Close();
    }
}
