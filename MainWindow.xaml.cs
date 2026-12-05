using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ScreenKeys.Models;
using ScreenKeys.Services;
using ScreenKeys.Views;

namespace ScreenKeys;

public partial class MainWindow : Window
{
    private readonly ConfigStore _config = new();
    private readonly List<HotkeyBinding> _bindings = new();
    private ConfigWindow? _configWindow;
    private readonly ShortcutKeyState _shortcutState = new();
    private readonly BackspaceRepeatState _backspaceState = new();
    private readonly DispatcherTimer _backspaceRepeatTimer;
    private bool _suppressBackspaceClick;
    private bool _suppressEnterClick;
    private DateTime _backspacePressStartUtc;
    private DateTime? _newlinePressStart;
    private bool _newlineAutoFired;
    private Button? _controlWinButton;
    private Button? _keyboardToggleButton;
    private Button? _copyPasteButton;
    private TextBlock? _copyPasteTriangle;
    private TextBlock? _copyPasteIcon;
    private HotkeyBinding? _copyBinding;
    private HotkeyBinding? _pasteBinding;
    private readonly HoldGestureDetector _copyPasteHold;
    private readonly HoldGestureDetector _keyboardHold;
    private readonly HoldGestureDetector _enterHold;
    private Button? _enterButton;
    private MiniKeyboardWindow? _fullKeyboard;
    private readonly DispatcherTimer _copyBubbleDelayTimer;
    private readonly DispatcherTimer _newlineAutoFireTimer;
    private readonly DispatcherTimer _enterBubbleDelayTimer;
    private readonly DispatcherTimer _actionBubbleAutoHideTimer;
    private Button? _actionBubbleOwner;
    private Action<bool>? _actionBubbleFace;
    private bool _actionBubbleVisible;
    private readonly HoldGestureDetector _mediaHold;
    private readonly DispatcherTimer _mediaBubbleDelayTimer;
    private Button? _mediaButton;
    private TextBlock? _mediaTriangle;
    private TextBlock? _mediaIcon;
    private HotkeyBinding? _screenshotBinding;
    private HotkeyBinding? _recordBinding;
    private bool _keyboardPanelExpanded;
    private double _bottomEdge;
    private bool _adjustingPosition;
    private readonly DispatcherTimer _recordingTimer;
    private DateTime _recordingUiStartUtc;
    private bool _settingTopmost;
    private readonly DispatcherTimer _topmostTimer;
    private bool _topmostTimerFirstTick = true;

    public MainWindow()
    {
        InitializeComponent();
        _backspaceRepeatTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(65) };
        _backspaceRepeatTimer.Tick += (_, _) =>
        {
            // 按下瞬间已立即删一次；按住未超过初始延迟就松开（短按）不再连发，
            // 否则 65ms 的首个 Tick 会落在普通点击的按住时长内，点一下删两个字。
            if ((DateTime.UtcNow - _backspacePressStartUtc).TotalMilliseconds < BackspaceInitialRepeatDelayMs)
                return;
            SendBackspacePress();
        };
        _copyPasteHold = new HoldGestureDetector(HoldThresholdMs, OnCopyPasteLongPress);
        _keyboardHold = new HoldGestureDetector(HoldThresholdMs, OnKeyboardLongPress);
        _enterHold = new HoldGestureDetector(HoldThresholdMs, OnEnterLongPress);
        _copyBubbleDelayTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(BubbleDelayMs) };
        _copyBubbleDelayTimer.Tick += (_, _) =>
        {
            _copyBubbleDelayTimer.Stop();
            ShowPasteBubble();
        };
        _newlineAutoFireTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1000) };
        _newlineAutoFireTimer.Tick += (_, _) =>
        {
            _newlineAutoFireTimer.Stop();
            if (_newlinePressStart is null || _newlineAutoFired)
                return;
            _newlineAutoFired = true;
            KeyboardSender.SendCombo("Enter");
        };
        _enterBubbleDelayTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(BubbleDelayMs) };
        _enterBubbleDelayTimer.Tick += (_, _) =>
        {
            _enterBubbleDelayTimer.Stop();
            ShowGoBubble();
        };
        _actionBubbleAutoHideTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ActionBubbleAutoHideMs) };
        _actionBubbleAutoHideTimer.Tick += (_, _) =>
        {
            _actionBubbleAutoHideTimer.Stop();
            HideActionBubble();
        };
        _mediaHold = new HoldGestureDetector(HoldThresholdMs, OnMediaLongPress);
        _mediaBubbleDelayTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(BubbleDelayMs) };
        _mediaBubbleDelayTimer.Tick += (_, _) =>
        {
            _mediaBubbleDelayTimer.Stop();
            ShowRecordBubble();
        };
        _recordingTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _recordingTimer.Tick += (_, _) => UpdateRecordingElapsedText();
        _topmostTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _topmostTimer.Tick += TopmostTimer_Tick;
        LostMouseCapture += (_, _) =>
        {
            StopBackspaceRepeat();
            CancelCopyPasteHold();
            CancelMediaHold();
        };
        Deactivated += (_, _) =>
        {
            StopBackspaceRepeat();
            CancelCopyPasteHold();
            CancelMediaHold();
        };
        SourceInitialized += (_, _) =>
        {
            if (PresentationSource.FromVisual(this) is HwndSource source) source.AddHook(WndProc);
        };
        SystemParameters.StaticPropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SystemParameters.WorkArea))
                Dispatcher.BeginInvoke(DispatcherPriority.Background, PositionNearBottom);
        };
        LocationChanged += (_, _) =>
        {
            if (_adjustingPosition || ActualHeight <= 0) return;
            _bottomEdge = Top + ActualHeight;
        };
        SizeChanged += (_, _) =>
        {
            Dispatcher.BeginInvoke(DispatcherPriority.DataBind, ReassertBottomAndAnchor);
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, ReassertBottomAndAnchor);
        };
        Loaded += (_, _) =>
        {
            _bindings.AddRange(_config.Load());
            PositionNearBottom();
            RebuildButtons();
            WindowStyles.MakeNonActivatable(this);
            Dispatcher.BeginInvoke(DispatcherPriority.Background, () => WindowStyles.ForceTopmost(this));
            _topmostTimerFirstTick = true;
            _topmostTimer.Interval = TimeSpan.FromSeconds(1);
            _topmostTimer.Start();
            Dispatcher.BeginInvoke(DispatcherPriority.Background, PositionNearBottom);
        };
    }

    private void TopmostTimer_Tick(object? sender, EventArgs e)
    {
        AppendRecordRegionLog("topmost-tick");
        WindowStyles.ForceTopmost(this);
        var hwnd = new WindowInteropHelper(this).EnsureHandle();
        var broken = WindowStyles.HasVisibleNonTopmostAbove(hwnd);
        AppendRecordRegionLog($"z-check broken={broken.ToString().ToLowerInvariant()}");
        if (!_topmostTimerFirstTick)
            return;

        _topmostTimerFirstTick = false;
        _topmostTimer.Interval = TimeSpan.FromSeconds(5);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        // 分辨率或 DPI 变化后重新贴到任务栏上方
        if (msg is 0x007E or 0x02E0) // WM_DISPLAYCHANGE / WM_DPICHANGED
            Dispatcher.BeginInvoke(DispatcherPriority.Background, PositionNearBottom);

        if (!_settingTopmost && msg is 0x0047 or 0x0006) // WM_WINDOWPOSCHANGED / WM_ACTIVATE
        {
            if (!WindowStyles.HasTopmostExStyle(hwnd))
            {
                _settingTopmost = true;
                try
                {
                    WindowStyles.ForceTopmost(this);
                    AppendRecordRegionLog("wndproc-topmost-recovered");
                }
                finally { _settingTopmost = false; }
            }
        }

        return IntPtr.Zero;
    }

    private void PositionNearBottom()
    {
        var wa = SystemParameters.WorkArea;
        var width = ActualWidth > 0 ? ActualWidth : 540;
        var height = ActualHeight > 0 ? ActualHeight : 51;
        Left = wa.Left + (wa.Width - width) / 2;
        Top = wa.Bottom - height - 16;
        AppendRecordRegionLog($"reposition: Left={Left:F3} Top={Top:F3}");
    }

    private void ReassertBottomAndAnchor()
    {
        if (_bottomEdge > 0 && ActualHeight > 0)
        {
            var target = _bottomEdge - ActualHeight;
            if (Math.Abs(target - Top) > 0.01)
            {
                _adjustingPosition = true;
                try { Top = target; }
                finally { _adjustingPosition = false; }
            }
        }

        PositionKeyboardPanelAnchor();
        PositionActionBubbleAnchor();
        AppendRecordRegionLog($"reassert h={ActualHeight:F3} top={Top:F3}");
    }

    private void PositionPanelAnchor(Border panel, Button toggleButton)
    {
        if (RootLayout is not FrameworkElement anchor)
            return;

        anchor.UpdateLayout();
        panel.UpdateLayout();
        toggleButton.UpdateLayout();

        var buttonCenterX = toggleButton.TransformToAncestor(anchor).Transform(
            new Point(toggleButton.ActualWidth / 2, 0)).X;

        var panelWidth = panel.ActualWidth;
        if (panelWidth <= 0)
            panelWidth = panel.DesiredSize.Width;

        var left = buttonCenterX - panelWidth / 2;
        var anchorWidth = anchor.ActualWidth;
        if (anchorWidth <= 0)
            anchorWidth = anchor.RenderSize.Width;

        var maxLeft = Math.Max(0, anchorWidth - panelWidth);
        left = Math.Clamp(left, 0, maxLeft);

        panel.Margin = new Thickness(left, 0, 0, 8);

        if (panel.Visibility == Visibility.Visible)
        {
            AppendRecordRegionLog(
                $"panel-anchor buttonCenterX={buttonCenterX:F3} panelWidth={panelWidth:F3} " +
                $"anchorWidth={anchorWidth:F3} left={left:F3} Margin.Left={panel.Margin.Left:F3}");
        }
    }

    private void PositionKeyboardPanelAnchor()
    {
        if (!_keyboardPanelExpanded || _keyboardToggleButton is null)
            return;

        PositionPanelAnchor(KeyboardPanel, _keyboardToggleButton);
    }

    private void PositionActionBubbleAnchor()
    {
        if (!_actionBubbleVisible || _actionBubbleOwner is null)
            return;

        PositionPanelAnchor(ActionBubble, _actionBubbleOwner);
    }

    private static bool IsMouseEventFromButton(object? source)
    {
        DependencyObject? cur = source as DependencyObject;
        if (cur is null)
            return false;

        while (cur is not null)
        {
            if (cur is Button)
                return true;
            cur = cur switch
            {
                Visual v => VisualTreeHelper.GetParent(v),
                FrameworkContentElement fce => fce.Parent,
                _ => null
            };
        }

        return false;
    }

    private void DragHandle_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (IsMouseEventFromButton(e.OriginalSource))
            return;

        if (e.ButtonState == MouseButtonState.Pressed)
            DragMove();
    }

    private void Toolbar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (IsMouseEventFromButton(e.OriginalSource)) return;
        if (e.ButtonState == MouseButtonState.Pressed)
            DragMove();
    }

    private void CollapseAllPanels()
    {
        if (_keyboardPanelExpanded)
            SetKeyboardPanelExpanded(false);
        HideActionBubble();
    }

    /// <summary>斜杠按钮的组合标识：点击时依次输入 空格 → 斜杠。</summary>
    private const string SlashMacroCombo = "空格+斜杠";

    /// <summary>换行键长按阈值：松开时按住 ≥ 该毫秒数则视为普通回车。</summary>
    private const int NewlineHoldThresholdMs = 500;

    /// <summary>退格连发初始延迟：按住超过该毫秒数才开始连发，短点一下只删一个字。</summary>
    private const int BackspaceInitialRepeatDelayMs = 400;

    /// <summary>混合按钮长按阈值：按住不足该毫秒数松手算短按（复制 / 截图）。</summary>
    private const int HoldThresholdMs = 1000;

    /// <summary>长按达标后到浮起动作按钮的延迟：阈值 1 秒，浮起发生在 1.1 秒。</summary>
    private const int BubbleDelayMs = 100;

    /// <summary>动作气泡无人操作时自动收起的时长。</summary>
    private const int ActionBubbleAutoHideMs = 4000;

    private void SetKeyboardPanelExpanded(bool expanded)
    {
        if (!expanded && _keyboardPanelExpanded)
            StopBackspaceRepeat();

        _keyboardPanelExpanded = expanded;

        if (!expanded)
        {
            KeyboardPanel.BeginAnimation(UIElement.OpacityProperty, null);
            KeyboardPanelTransform.BeginAnimation(TranslateTransform.YProperty, null);
            KeyboardPanel.Opacity = 0;
            KeyboardPanelTransform.Y = -6;
            KeyboardPanel.Visibility = Visibility.Collapsed;
        }
        else
        {
            KeyboardPanel.Visibility = Visibility.Visible;
            KeyboardPanel.Opacity = 0;
            KeyboardPanelTransform.Y = -6;
            var duration = TimeSpan.FromMilliseconds(150);
            KeyboardPanel.BeginAnimation(UIElement.OpacityProperty,
                new DoubleAnimation(0, 1, duration) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } });
            KeyboardPanelTransform.BeginAnimation(TranslateTransform.YProperty,
                new DoubleAnimation(-6, 0, duration) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } });
        }

        if (_keyboardToggleButton is not null)
        {
            _keyboardToggleButton.Background = expanded
                ? new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x5E))
                : Brushes.Transparent;
            UpdateToggleIndicator(_keyboardToggleButton, expanded);
        }
    }

    private void EditBinding(HotkeyBinding? binding)
    {
        if (binding is null)
            return;
        Edit(binding);
    }

    internal void Edit(HotkeyBinding binding)
    {
        var editor = new HotkeyEditorWindow(binding) { Owner = this };
        if (editor.ShowDialog() == true)
        {
            SaveBindings();
            RebuildButtons();
        }
    }

    internal void Rename(HotkeyBinding binding)
    {
        var dialog = new HotkeyEditorWindow(binding, editCombo: false) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            SaveBindings();
            RebuildButtons();
        }
    }

    internal void Delete(HotkeyBinding binding)
    {
        if (MessageBox.Show($"删除按钮「{binding.Name}」？", "ScreenKeys", MessageBoxButton.OKCancel, MessageBoxImage.Question) == MessageBoxResult.OK)
        {
            _bindings.Remove(binding);
            SaveBindings();
            RebuildButtons();
        }
    }

    internal void AddButton_Click(object sender, RoutedEventArgs e)
    {
        var binding = new HotkeyBinding { Name = $"按钮 {_bindings.Count + 1}", Combo = "Escape" };
        var editor = new HotkeyEditorWindow(binding) { Owner = this };
        if (editor.ShowDialog() == true)
        {
            _bindings.Add(binding);
            SaveBindings();
            RebuildButtons();
        }
    }

    private static void SendBackspacePress() => KeyboardSender.SendPress(Key.Back);

    /// <summary>独立终端进程（前台匹配用，小写）。</summary>
    private static readonly string[] TerminalProcessNames =
    {
        "windowsterminal", "conhost", "cmd", "powershell", "pwsh",
        "mintty", "putty", "alacritty", "wezterm-gui", "wezterm",
        "hyper", "tabby", "fluentterminal", "conemu", "conemu64",
        "cmder", "wsl", "bash", "zsh", "kitty", "teraterm", "ttermpro",
    };

    private void SaveBindings()
    {
        try
        {
            _config.Save(_bindings);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"保存快捷键失败：{ex.Message}", "ScreenKeys", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        StopBackspaceRepeat();
        _recordingTimer.Stop();
        _topmostTimer.Stop();
        HideActionBubble(immediate: true);
        ToastWindow.CloseCurrent();
        if (RecorderService.IsRecording)
            RecorderService.Stop();
        try
        {
            KeyboardSender.Apply(_shortcutState.ReleaseAll());
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to release held shortcut keys: {ex.Message}");
        }
        base.OnClosed(e);
    }

    private void ConfigButton_Click(object sender, RoutedEventArgs e)
    {
        if (_configWindow is null || !_configWindow.IsVisible)
        {
            _configWindow = new ConfigWindow(this, _bindings) { Owner = this };
            _configWindow.Closed += (_, _) => _configWindow = null;
            _configWindow.Show();
        }
        else
        {
            _configWindow.Activate();
        }
    }

    private const long RecordLogMaxBytes = 1_048_576;
}
