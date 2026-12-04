using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using ScreenKeys.Services;

namespace ScreenKeys.Views;

public partial class SelectionOverlayWindow : Window
{
    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);

    private double _dpiScale = 1.0;
    private Point _start;
    private bool _dragging;
    private bool _completed;

    /// <summary>选区（窗口客户区 DIP 坐标）。</summary>
    public Rect SelectedRect { get; private set; }

    public bool WasCancelled { get; private set; }

    public SelectionOverlayWindow()
    {
        InitializeComponent();
        Left = SystemParameters.VirtualScreenLeft;
        Top = SystemParameters.VirtualScreenTop;
        Width = SystemParameters.VirtualScreenWidth;
        Height = SystemParameters.VirtualScreenHeight;
        SourceInitialized += OnSourceInitialized;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        WindowStyles.MakeActivatable(this);
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero)
                _dpiScale = GetDpiForWindow(hwnd) / 96.0;
        }
        catch
        {
            _dpiScale = 1.0;
        }
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _start = e.GetPosition(RootCanvas);
        _dragging = true;
        try
        {
            CaptureMouse();
        }
        catch
        {
            /* 透明顶层窗可能无法捕获鼠标，仍用 MouseMove/Up 更新选区 */
        }

        UpdateSelection(_start, _start);
    }

    private void Window_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_dragging)
            return;

        UpdateSelection(_start, e.GetPosition(RootCanvas));
    }

    private void Window_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_dragging)
            return;

        _dragging = false;
        try
        {
            ReleaseMouseCapture();
        }
        catch
        {
            /* ignore */
        }

        var end = e.GetPosition(RootCanvas);
        var rect = NormalizeRect(_start, end);
        if (rect.Width < 8 || rect.Height < 8)
        {
            SelectionRect.Visibility = Visibility.Collapsed;
            SizeBadge.Visibility = Visibility.Collapsed;
            return;
        }

        SelectedRect = rect;
        _completed = true;
        Close();
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape)
            return;

        WasCancelled = true;
        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        if (!_completed && !WasCancelled && _dragging)
        {
            try
            {
                ReleaseMouseCapture();
            }
            catch
            {
                /* ignore */
            }

            WasCancelled = true;
        }

        base.OnClosed(e);
    }

    private void UpdateSelection(Point a, Point b)
    {
        var rect = NormalizeRect(a, b);
        SelectedRect = rect;

        Canvas.SetLeft(SelectionRect, rect.X);
        Canvas.SetTop(SelectionRect, rect.Y);
        SelectionRect.Width = rect.Width;
        SelectionRect.Height = rect.Height;
        SelectionRect.Visibility = Visibility.Visible;

        var pw = (int)Math.Round(rect.Width * _dpiScale);
        var ph = (int)Math.Round(rect.Height * _dpiScale);
        SizeText.Text = $"{pw} × {ph}";
        SizeBadge.Visibility = Visibility.Visible;

        var badgeLeft = rect.Right + 8;
        var badgeTop = rect.Top;
        if (badgeLeft + 120 > ActualWidth)
            badgeLeft = Math.Max(0, rect.Left - 120);
        Canvas.SetLeft(SizeBadge, badgeLeft);
        Canvas.SetTop(SizeBadge, badgeTop);
    }

    private static Rect NormalizeRect(Point a, Point b)
    {
        var x = Math.Min(a.X, b.X);
        var y = Math.Min(a.Y, b.Y);
        var w = Math.Abs(a.X - b.X);
        var h = Math.Abs(a.Y - b.Y);
        return new Rect(x, y, w, h);
    }

    /// <summary>将客户区 DIP 选区转换为 gdigrab 物理像素（相对虚拟屏幕）。</summary>
    public (int X, int Y, int Width, int Height) ToPhysicalPixels()
    {
        var x = (int)Math.Round((Left + SelectedRect.Left) * _dpiScale);
        var y = (int)Math.Round((Top + SelectedRect.Top) * _dpiScale);
        var w = (int)Math.Round(SelectedRect.Width * _dpiScale);
        var h = (int)Math.Round(SelectedRect.Height * _dpiScale);
        return (x, y, w, h);
    }
}