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

    private void RebuildButtons()
    {
        CollapseAllPanels();

        ButtonsHost.Children.Clear();
        PanelButtonsHost.Children.Clear();
        _keyboardToggleButton = null;
        CancelCopyPasteHold();
        CancelMediaHold();
        HideActionBubble(immediate: true);
        ActionBubbleHost.Children.Clear();
        _copyPasteButton = null;
        _copyPasteTriangle = null;
        _copyPasteIcon = null;
        _enterButton = null;
        _copyBinding = null;
        _pasteBinding = null;
        _mediaButton = null;
        _mediaTriangle = null;
        _mediaIcon = null;
        _screenshotBinding = null;
        _recordBinding = null;

        var panelBindings = new List<HotkeyBinding>();
        var clipboardBindings = new List<HotkeyBinding>();
        var mediaBindings = new List<HotkeyBinding>();
        var mainBindings = new List<HotkeyBinding>();
        foreach (var b in _bindings)
        {
            if (IsKeyboardPanelBinding(b))
                panelBindings.Add(b);
            else if (IsCopyPasteBinding(b))
                clipboardBindings.Add(b);
            else if (IsMediaBinding(b))
                mediaBindings.Add(b);
            else
                mainBindings.Add(b);
        }

        var backspace = panelBindings.FirstOrDefault(IsBackspaceBinding)
            ?? CreateFixedKeyBinding("退格", "Backspace");
        var esc = panelBindings.FirstOrDefault(b =>
                b.Combo.Equals("Escape", StringComparison.OrdinalIgnoreCase))
            ?? CreateFixedKeyBinding("ESC", "Escape");
        var space = panelBindings.FirstOrDefault(b =>
                b.Combo.Equals("Space", StringComparison.OrdinalIgnoreCase) ||
                b.Name.Equals("空格", StringComparison.Ordinal))
            ?? CreateFixedKeyBinding("空格", "Space");

        AddButtonToPanel(MakeBindingButton(CreateFixedKeyBinding("斜杠", SlashMacroCombo)), 0, 0);
        AddButtonToPanel(MakeBindingButton(space), 0, 1);
        AddButtonToPanel(MakeBindingButton(backspace), 0, 2);
        AddButtonToPanel(MakeBindingButton(esc), 1, 0);
        AddButtonToPanel(MakeBindingButton(CreateFixedKeyBinding("↑", "Up")), 1, 1);
        AddButtonToPanel(MakeBindingButton(CreateFixedKeyBinding("换行", "Shift+Enter")), 1, 2);
        AddButtonToPanel(MakeBindingButton(CreateFixedKeyBinding("←", "Left")), 2, 0);
        AddButtonToPanel(MakeBindingButton(CreateFixedKeyBinding("↓", "Down")), 2, 1);
        AddButtonToPanel(MakeBindingButton(CreateFixedKeyBinding("→", "Right")), 2, 2);

        // 复制(Ctrl+C)与粘贴(Ctrl+V)合成一颗混合按钮：短按复制、长按粘贴
        _copyBinding = clipboardBindings.FirstOrDefault(b =>
                b.Combo.Equals("Ctrl+C", StringComparison.OrdinalIgnoreCase))
            ?? clipboardBindings.FirstOrDefault();
        _pasteBinding = clipboardBindings.FirstOrDefault(b =>
            b.Combo.Equals("Ctrl+V", StringComparison.OrdinalIgnoreCase));

        // 截图(Ctrl+Alt+A)与录屏(RecordRegion)合成一颗混合按钮：短按截图，长按浮起录屏
        _screenshotBinding = mediaBindings.FirstOrDefault(b =>
                b.Combo.Equals("Ctrl+Alt+A", StringComparison.OrdinalIgnoreCase))
            ?? mediaBindings.FirstOrDefault(b => !IsRecordBinding(b));
        _recordBinding = mediaBindings.FirstOrDefault(IsRecordBinding);

        // 只配了录屏、没配截图时，短按仍然要有个可发的截图热键
        if (mediaBindings.Count > 0 && _screenshotBinding is null)
            _screenshotBinding = CreateFixedKeyBinding("截图", "Ctrl+Alt+A");

        Button? keyboardToggle = CreateKeyboardToggleButton();
        Button? copyPasteButton = _copyBinding is not null
            ? CreateCopyPasteButton(_copyBinding, _pasteBinding)
            : null;
        Button? mediaButton = _screenshotBinding is not null
            ? CreateMediaButton(_screenshotBinding, _recordBinding)
            : null;

        var insertIndex = -1;
        for (var i = 0; i < mainBindings.Count; i++)
        {
            if (mainBindings[i].Combo.Equals("Enter", StringComparison.OrdinalIgnoreCase))
            {
                insertIndex = i + 1;
                break;
            }
        }

        var extras = new List<Button>();
        if (copyPasteButton is not null) extras.Add(copyPasteButton);
        if (keyboardToggle is not null) extras.Add(keyboardToggle);
        if (mediaButton is not null) extras.Add(mediaButton);

        var togglesPlaced = false;
        for (var i = 0; i < mainBindings.Count; i++)
        {
            ButtonsHost.Children.Add(MakeBindingButton(mainBindings[i]));
            if (insertIndex >= 0 && i + 1 == insertIndex)
            {
                foreach (var extra in extras)
                    ButtonsHost.Children.Add(extra);
                if (extras.Count > 0)
                    togglesPlaced = true;
            }
        }

        if (!togglesPlaced && extras.Count > 0)
        {
            if (insertIndex < 0)
            {
                var insertAt = Math.Max(0, ButtonsHost.Children.Count - 1);
                foreach (var extra in extras)
                    ButtonsHost.Children.Insert(insertAt++, extra);
            }
            else
            {
                foreach (var extra in extras)
                    ButtonsHost.Children.Add(extra);
            }
        }

        UpdateRecordButtonState();
    }

    /// <summary>切换按钮内容：小三角在上，图标在下。</summary>
    private static StackPanel CreateToggleContent(string iconGlyph)
    {
        var stack = new StackPanel { Orientation = Orientation.Vertical };
        stack.Children.Add(new TextBlock
        {
            Text = "▲",
            FontSize = 7,
            Foreground = new SolidColorBrush(Color.FromArgb(0x99, 0xFF, 0xFF, 0xFF)),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 1),
        });
        stack.Children.Add(new TextBlock
        {
            Text = iconGlyph,
            FontFamily = new FontFamily("Segoe MDL2 Assets"),
            FontSize = 16,
            HorizontalAlignment = HorizontalAlignment.Center,
        });
        return stack;
    }

    /// <summary>展开指示三角：展开为 ▼，收起为 ▲。</summary>
    private static void UpdateToggleIndicator(Button? toggle, bool expanded)
    {
        if (toggle?.Content is StackPanel stack
            && stack.Children.Count >= 1
            && stack.Children[0] is TextBlock triangle)
        {
            triangle.Text = expanded ? "▼" : "▲";
        }
    }

    private Button CreateKeyboardToggleButton()
    {
        var btn = new Button
        {
            MinWidth = 58,
            Content = CreateToggleContent("\uE765"),
        };
        btn.PreviewMouseLeftButtonDown += (_, e) =>
        {
            e.Handled = true;
            _keyboardHold.Begin();
        };
        btn.PreviewMouseRightButtonDown += (_, e) =>
        {
            e.Handled = true;
            OnKeyboardLongPress();
        };
        btn.PreviewMouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            if (_keyboardHold.End())
                SetKeyboardPanelExpanded(!_keyboardPanelExpanded);
        };
        _keyboardToggleButton = btn;
        return btn;
    }

    private void OnKeyboardLongPress()
    {
        if (_fullKeyboard is not null)
            return;

        if (_keyboardPanelExpanded)
            SetKeyboardPanelExpanded(false);

        var kb = new MiniKeyboardWindow
        {
            Owner = this,
            WindowStartupLocation = WindowStartupLocation.Manual,
        };
        kb.Closed += (_, _) => _fullKeyboard = null;
        kb.Loaded += (_, _) =>
        {
            var saved = ConfigStore.LoadKbdPosition();
            if (saved is { } position)
            {
                var vsLeft = SystemParameters.VirtualScreenLeft;
                var vsTop = SystemParameters.VirtualScreenTop;
                var vsWidth = SystemParameters.VirtualScreenWidth;
                var vsHeight = SystemParameters.VirtualScreenHeight;
                kb.Left = kb.ActualWidth <= 0
                    ? position.Left
                    : Math.Clamp(position.Left, vsLeft, vsLeft + vsWidth - kb.ActualWidth);
                kb.Top = kb.ActualHeight <= 0
                    ? position.Top
                    : Math.Clamp(position.Top, vsTop, vsTop + vsHeight - kb.ActualHeight);
                return;
            }

            var work = SystemParameters.WorkArea;
            var left = Left + (ActualWidth - kb.ActualWidth) / 2;
            var top = Top + ActualHeight + 8;
            if (top + kb.ActualHeight > work.Bottom)
                top = Top - kb.ActualHeight - 8;
            kb.Left = Math.Max(work.Left, Math.Min(left, work.Right - kb.ActualWidth));
            kb.Top = Math.Max(work.Top, top);
        };
        _fullKeyboard = kb;
        kb.Show();
    }

    /// <summary>
    /// 复制/粘贴混合按钮：短按（阈值内松手）复制，按住满阈值粘贴。
    /// 小三角保留：▲ 为复制态，▼ 为粘贴态；粘贴发出后自动切回复制态。
    /// </summary>
    private Button CreateCopyPasteButton(HotkeyBinding copyBinding, HotkeyBinding? pasteBinding)
    {
        var stack = new StackPanel { Orientation = Orientation.Vertical };
        var triangle = new TextBlock
        {
            Text = "▲",
            FontSize = 7,
            Foreground = new SolidColorBrush(Color.FromArgb(0x99, 0xFF, 0xFF, 0xFF)),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 1),
        };
        var icon = new TextBlock
        {
            Text = "\uE8C8",
            FontFamily = new FontFamily("Segoe MDL2 Assets"),
            FontSize = 16,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        stack.Children.Add(triangle);
        stack.Children.Add(icon);

        var pasteCombo = pasteBinding?.Combo ?? "Ctrl+V";
        var btn = new Button
        {
            MinWidth = 58,
            Content = stack,
            ToolTip = $"短按复制（{copyBinding.Combo}），按住粘贴（{pasteCombo}）",
        };

        btn.PreviewMouseLeftButtonDown += (_, e) =>
        {
            e.Handled = true;
            _copyPasteHold.Begin();
        };
        btn.PreviewMouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            var wasShortPress = _copyPasteHold.End();
            _copyBubbleDelayTimer.Stop();
            if (wasShortPress)
                RunCopy();
        };
        btn.PreviewMouseRightButtonDown += (_, e) =>
        {
            e.Handled = true;
            _copyBubbleDelayTimer.Stop();
            ShowPasteBubble();
        };

        _copyPasteButton = btn;
        _copyPasteTriangle = triangle;
        _copyPasteIcon = icon;
        return btn;
    }

    /// <summary>切换复合按钮外观：粘贴态显示 ▼ + 粘贴图标 + 高亮底色。</summary>
    private void SetCopyPasteFace(bool pasteMode)
    {
        if (_copyPasteTriangle is not null)
            _copyPasteTriangle.Text = pasteMode ? "▼" : "▲";
        if (_copyPasteIcon is not null)
            _copyPasteIcon.Text = pasteMode ? "\uE77F" : "\uE8C8";
        if (_copyPasteButton is not null)
            _copyPasteButton.Background = pasteMode
                ? new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x5E))
                : Brushes.Transparent;
    }

    /// <summary>按住满 1 秒：不粘贴，等 1.1 秒浮起「粘贴」按钮（用户自己点才算数）。</summary>
    private void OnCopyPasteLongPress()
    {
        _copyBubbleDelayTimer.Stop();
        _copyBubbleDelayTimer.Start();
    }

    private void CancelCopyPasteHold()
    {
        _keyboardHold.Cancel();
        _enterHold.Cancel();
        _copyBubbleDelayTimer.Stop();
        _newlineAutoFireTimer.Stop();
        _enterBubbleDelayTimer.Stop();
        if (!_copyPasteHold.IsArmed)
            return;
        _copyPasteHold.Cancel();
    }

    private void OnEnterLongPress()
    {
        _suppressEnterClick = true;
        _enterBubbleDelayTimer.Stop();
        _enterBubbleDelayTimer.Start();
    }

    private void ShowGoBubble()
    {
        if (_enterButton is null)
            return;

        ShowActionBubble(_enterButton, static _ => { }, CreateGoBubbleButton());
    }

    private Button CreateGoBubbleButton()
    {
        var btn = new Button
        {
            Content = new TextBlock
            {
                Text = "go",
                FontSize = 11,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
            },
            ToolTip = "输入 go 并回车",
        };
        btn.Click += (_, _) =>
        {
            KeyboardSender.SendCharDirect('g');
            KeyboardSender.SendCharDirect('o');
            KeyboardSender.SendCombo("Enter");
            HideActionBubble();
        };
        return btn;
    }

    /// <summary>浮起气泡里的粘贴按钮：第三个按钮同时切到 ▼ 粘贴态。</summary>
    private void ShowPasteBubble()
    {
        if (_copyPasteButton is null)
            return;

        ShowActionBubble(_copyPasteButton, SetCopyPasteFace, CreatePasteBubbleButton(_pasteBinding));
    }

    /// <summary>录音按钮同理：在媒体按钮上方浮起「录屏」。</summary>
    private void ShowRecordBubble()
    {
        if (_mediaButton is null)
            return;

        ShowActionBubble(_mediaButton, SetMediaFace, CreateRecordBubbleButton());
    }

    /// <summary>在宿主按钮上方浮起一颗动作按钮，并把宿主切到「已展开」外观。</summary>
    private void ShowActionBubble(Button owner, Action<bool> setOwnerFace, Button content)
    {
        _actionBubbleAutoHideTimer.Stop();
        _actionBubbleAutoHideTimer.Start();

        setOwnerFace(true);
        _actionBubbleOwner = owner;
        _actionBubbleFace = setOwnerFace;

        ActionBubbleHost.Children.Clear();
        SizePanelButton(content);
        ActionBubbleHost.Children.Add(content);

        if (!_actionBubbleVisible)
        {
            _actionBubbleVisible = true;
            ActionBubble.Visibility = Visibility.Visible;
        }

        PositionActionBubbleAnchor();
        ActionBubble.Opacity = 0;
        ActionBubbleTransform.Y = -6;
        var duration = TimeSpan.FromMilliseconds(150);
        ActionBubble.BeginAnimation(UIElement.OpacityProperty,
            new DoubleAnimation(0, 1, duration) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } });
        ActionBubbleTransform.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(-6, 0, duration) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } });
    }

    /// <summary>收起气泡，宿主按钮回到默认外观（▲ 复制 / ▲ 截图）。</summary>
    private void HideActionBubble(bool immediate = false)
    {
        _actionBubbleAutoHideTimer.Stop();
        _actionBubbleFace?.Invoke(false);
        _actionBubbleFace = null;
        _actionBubbleOwner = null;

        if (!_actionBubbleVisible)
            return;

        _actionBubbleVisible = false;
        ActionBubble.BeginAnimation(UIElement.OpacityProperty, null);
        ActionBubbleTransform.BeginAnimation(TranslateTransform.YProperty, null);

        if (immediate)
        {
            ActionBubble.Opacity = 0;
            ActionBubbleTransform.Y = -6;
            ActionBubble.Visibility = Visibility.Collapsed;
            return;
        }

        var duration = TimeSpan.FromMilliseconds(120);
        var fade = new DoubleAnimation(1, 0, duration) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
        fade.Completed += (_, _) =>
        {
            if (!_actionBubbleVisible)
                ActionBubble.Visibility = Visibility.Collapsed;
        };
        ActionBubble.BeginAnimation(UIElement.OpacityProperty, fade);
        ActionBubbleTransform.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(0, -6, duration) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } });
    }

    /// <summary>气泡里那颗「粘贴」按钮。</summary>
    private Button CreatePasteBubbleButton(HotkeyBinding? pasteBinding)
    {
        var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
        stack.Children.Add(new TextBlock
        {
            Text = "\uE77F",
            FontFamily = new FontFamily("Segoe MDL2 Assets"),
            FontSize = 16,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
        });
        stack.Children.Add(new TextBlock
        {
            Text = "粘贴",
            FontSize = 9,
            Foreground = new SolidColorBrush(Color.FromRgb(0xB0, 0xB0, 0xB8)),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 1, 0, 0),
        });

        var btn = new Button
        {
            Content = stack,
            ToolTip = $"粘贴（{pasteBinding?.Combo ?? "Ctrl+V"}）",
        };
        btn.Click += (_, _) =>
        {
            HideActionBubble();
            RunPaste();
        };
        return btn;
    }

    private void RunCopy()
    {
        var combo = _copyBinding?.Combo ?? "Ctrl+C";
        try
        {
            KeyboardSender.SendCombo(combo);
            ToastWindow.ShowToast(this, "✅ 已复制", _copyPasteButton);
        }
        catch (FormatException ex)
        {
            MessageBox.Show(ex.Message, "ScreenKeys", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void RunPaste()
    {
        var combo = _pasteBinding?.Combo ?? "Ctrl+V";
        try
        {
            if (combo.Equals("Ctrl+V", StringComparison.OrdinalIgnoreCase) && SmartPasteToTerminal())
                return;
            KeyboardSender.SendCombo(combo);
        }
        catch (FormatException ex)
        {
            MessageBox.Show(ex.Message, "ScreenKeys", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    /// <summary>截图/录屏混合按钮：短按截图，按住满 1 秒后 1.1 秒浮起「录屏」。</summary>
    private Button CreateMediaButton(HotkeyBinding screenshotBinding, HotkeyBinding? recordBinding)
    {
        var stack = new StackPanel { Orientation = Orientation.Vertical };
        var triangle = new TextBlock
        {
            Text = "▲",
            FontSize = 7,
            Foreground = new SolidColorBrush(Color.FromArgb(0x99, 0xFF, 0xFF, 0xFF)),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 1),
        };
        var icon = new TextBlock
        {
            Text = "\uE722",
            FontFamily = new FontFamily("Segoe MDL2 Assets"),
            FontSize = 16,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        stack.Children.Add(triangle);
        stack.Children.Add(icon);

        var btn = new Button
        {
            MinWidth = 58,
            Content = stack,
            ToolTip = $"短按截图（{screenshotBinding.Combo}），按住浮起录屏",
        };

        btn.PreviewMouseLeftButtonDown += (_, e) =>
        {
            e.Handled = true;
            _mediaHold.Begin();
        };
        btn.PreviewMouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            var wasShortPress = _mediaHold.End();
            _mediaBubbleDelayTimer.Stop();
            if (wasShortPress)
                RunScreenshot();
        };
        btn.PreviewMouseRightButtonDown += (_, e) =>
        {
            e.Handled = true;
            ShowRecordBubble();
        };

        _mediaButton = btn;
        _mediaTriangle = triangle;
        _mediaIcon = icon;
        return btn;
    }

    /// <summary>切换媒体按钮外观：录屏态显示 ▼ + 摄像机图标 + 高亮底色。</summary>
    private void SetMediaFace(bool recordMode)
    {
        if (_mediaTriangle is not null)
            _mediaTriangle.Text = recordMode ? "▼" : "▲";
        if (_mediaIcon is not null)
            _mediaIcon.Text = recordMode ? "\uE714" : "\uE722";
        if (_mediaButton is not null)
            _mediaButton.Background = recordMode
                ? new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x5E))
                : Brushes.Transparent;
    }

    /// <summary>按住满 1 秒：不录屏，等 1.1 秒浮起「录屏」按钮。</summary>
    private void OnMediaLongPress()
    {
        _mediaBubbleDelayTimer.Stop();
        _mediaBubbleDelayTimer.Start();
    }

    private void CancelMediaHold()
    {
        _mediaBubbleDelayTimer.Stop();
        if (!_mediaHold.IsArmed)
            return;
        _mediaHold.Cancel();
    }

    /// <summary>气泡里那颗「录屏」按钮。</summary>
    private Button CreateRecordBubbleButton()
    {
        var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
        stack.Children.Add(new TextBlock
        {
            Text = "\uE714",
            FontFamily = new FontFamily("Segoe MDL2 Assets"),
            FontSize = 16,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
        });
        stack.Children.Add(new TextBlock
        {
            Text = "录屏",
            FontSize = 9,
            Foreground = new SolidColorBrush(Color.FromRgb(0xB0, 0xB0, 0xB8)),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 1, 0, 0),
        });

        var btn = new Button
        {
            Content = stack,
            ToolTip = "区域录屏",
        };
        btn.Click += (_, _) =>
        {
            HideActionBubble();
            StartRecording();
        };
        return btn;
    }

    private void RunScreenshot()
    {
        var combo = _screenshotBinding?.Combo ?? "Ctrl+Alt+A";
        try
        {
            KeyboardSender.SendCombo(combo);
        }
        catch (FormatException ex)
        {
            MessageBox.Show(ex.Message, "ScreenKeys", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void StartRecording()
    {
        if (RecorderService.IsRecording)
            return;

        try
        {
            // 旧版配置里的 Alt+Shift+R 走普通热键；RecordRegion 走内置选区和 ffmpeg
            if (_recordBinding is not null && !IsRecordRegionBinding(_recordBinding))
            {
                KeyboardSender.SendCombo(_recordBinding.Combo);
                return;
            }

            BeginRecordRegionFlow();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"区域录屏失败：{ex.Message}",
                "ScreenKeys",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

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

    private static HotkeyBinding CreateFixedKeyBinding(string name, string combo) =>
        new() { Name = name, Combo = combo };

    /// <summary>面板按钮统一尺寸（与键盘面板一致）。</summary>
    private static void SizePanelButton(Button btn)
    {
        btn.MinWidth = 58;
        btn.MinHeight = 48;
        btn.Margin = new Thickness(2);
        btn.Padding = new Thickness(4, 2, 4, 2);
    }

    private void AddButtonToPanel(Button btn, int row, int col)
    {
        SizePanelButton(btn);
        Grid.SetRow(btn, row);
        Grid.SetColumn(btn, col);
        PanelButtonsHost.Children.Add(btn);
    }

    private static bool IsKeyboardPanelBinding(HotkeyBinding binding) =>
        IsBackspaceBinding(binding) ||
        binding.Combo.Equals("Escape", StringComparison.OrdinalIgnoreCase) ||
        binding.Combo.Equals("Space", StringComparison.OrdinalIgnoreCase) ||
        binding.Name.Equals("空格", StringComparison.Ordinal);

    private static bool IsCopyPasteBinding(HotkeyBinding binding) =>
        binding.Combo.Equals("Ctrl+C", StringComparison.OrdinalIgnoreCase) ||
        binding.Combo.Equals("Ctrl+V", StringComparison.OrdinalIgnoreCase);

    private static bool IsMediaBinding(HotkeyBinding binding) =>
        binding.Combo.Equals("RecordRegion", StringComparison.OrdinalIgnoreCase) ||
        binding.Combo.Equals("Alt+Shift+R", StringComparison.OrdinalIgnoreCase) ||
        binding.Combo.Equals("Ctrl+Alt+A", StringComparison.OrdinalIgnoreCase);

    private static bool IsRecordRegionBinding(HotkeyBinding binding) =>
        binding.Combo.Equals("RecordRegion", StringComparison.OrdinalIgnoreCase);

    /// <summary>媒体分组里除截图之外的那条都当录屏用（RecordRegion 或旧版 Alt+Shift+R）。</summary>
    private static bool IsRecordBinding(HotkeyBinding binding) =>
        !binding.Combo.Equals("Ctrl+Alt+A", StringComparison.OrdinalIgnoreCase);

    private bool IsInsidePanel(Button btn) =>
        btn.Parent is Panel panel &&
        (ReferenceEquals(panel, PanelButtonsHost) ||
         ReferenceEquals(panel, ActionBubbleHost));

    /// <summary>图标化按钮的显示面：主符号（+可选下行），普通文本按钮返回 null。</summary>
    private static (string Top, string? Bottom)? IconFaceOf(HotkeyBinding binding)
    {
        if (binding.Combo.Equals(SlashMacroCombo, StringComparison.Ordinal))
            return ("/", null);
        return binding.Combo.ToLowerInvariant() switch
        {
            "escape" => ("ESC", null),
            "space" => ("space", null),
            "backspace" or "back" => ("←", "back"),
            "up" => ("↑", null),
            "down" => ("↓", null),
            "left" => ("←", null),
            "right" => ("→", null),
            "enter" => ("↵", null),
            "shift+enter" => ("↵", "换行"),
            "ctrl+win" => ("\uE720", null),
            "ctrl+c" => ("\uE8C8", null),
            "ctrl+v" => ("\uE77F", null),
            "recordregion" => ("\uE714", null),
            "alt+shift+r" => ("\uE714", null),
            "ctrl+alt+a" => ("\uE722", null),
            _ => null,
        };
    }

    private Button MakeBindingButton(HotkeyBinding binding)
    {
        var panel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
        var face = IconFaceOf(binding);
        if (face is not null)
        {
            // 图标化按钮：主符号单行显示，退格额外带一行小字
            var top = new TextBlock
            {
                Text = face.Value.Top,
                FontSize = 16,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            // 私有区符号（复制/粘贴）用 Segoe MDL2 图标字体渲染
            if (face.Value.Top.Length == 1 && face.Value.Top[0] >= '\uE000')
                top.FontFamily = new FontFamily("Segoe MDL2 Assets");
            panel.Children.Add(top);
            if (face.Value.Bottom is not null)
            {
                panel.Children.Add(new TextBlock
                {
                    Text = face.Value.Bottom,
                    FontSize = 9,
                    Foreground = new SolidColorBrush(Color.FromRgb(0xB0, 0xB0, 0xB8)),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 1, 0, 0),
                });
            }
        }
        else
        {
            panel.Children.Add(new TextBlock
            {
                Text = binding.Name,
                FontSize = 11,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
            });
            panel.Children.Add(new TextBlock
            {
                Text = binding.Combo,
                FontSize = 9,
                Foreground = new SolidColorBrush(Color.FromRgb(0xB0, 0xB0, 0xB8)),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 1, 0, 0),
            });
        }

        var btn = new Button
        {
            Content = panel,
            Tag = binding,
            MinWidth = 58,
        };
        if (binding.Combo.Equals("Enter", StringComparison.OrdinalIgnoreCase))
        {
            _enterButton = btn;
            btn.PreviewMouseLeftButtonDown += (_, e) =>
            {
                _suppressEnterClick = false;
                _enterHold.Begin();
            };
            btn.PreviewMouseLeftButtonUp += (_, e) =>
            {
                _enterBubbleDelayTimer.Stop();
                if (!_enterHold.End())
                    _suppressEnterClick = true;
            };
            btn.PreviewMouseRightButtonDown += (_, e) =>
            {
                e.Handled = true;
                _enterBubbleDelayTimer.Stop();
                ShowGoBubble();
            };
        }
        if (IsControlWinBinding(binding))
        {
            _controlWinButton = btn;
            UpdateControlWinButton();
        }
        btn.PreviewMouseLeftButtonDown += (_, e) =>
        {
            if (!IsBackspaceBinding(binding)) return;
            e.Handled = true;
            _suppressBackspaceClick = true;
            StartBackspaceRepeat();
        };
        btn.PreviewMouseLeftButtonUp += (_, e) =>
        {
            if (!IsBackspaceBinding(binding)) return;
            e.Handled = true;
            StopBackspaceRepeat();
        };
        if (binding.Combo.Equals("Shift+Enter", StringComparison.OrdinalIgnoreCase))
        {
            btn.PreviewMouseLeftButtonDown += (_, _) =>
            {
                _newlinePressStart = DateTime.UtcNow;
                _newlineAutoFired = false;
                _newlineAutoFireTimer.Stop();
                _newlineAutoFireTimer.Start();
            };
            btn.PreviewMouseLeftButtonUp += (_, _) => _newlineAutoFireTimer.Stop();
            btn.PreviewMouseRightButtonDown += (_, e) =>
            {
                e.Handled = true;
                KeyboardSender.SendCombo("Enter");
            };
        }
        btn.Click += (_, _) =>
        {
            if (binding.Combo.Equals("Enter", StringComparison.OrdinalIgnoreCase)
                && _suppressEnterClick)
            {
                _suppressEnterClick = false;
                return;
            }

            if (_suppressBackspaceClick)
            {
                _suppressBackspaceClick = false;
                return;
            }

            if (!IsInsidePanel(btn))
                CollapseAllPanels();

            try
            {
                if (IsControlWinBinding(binding))
                {
                    var transition = _shortcutState.ToggleControlWin();
                    KeyboardSender.Apply(transition);
                    UpdateControlWinButton();
                    return;
                }

                if (IsBackspaceBinding(binding))
                {
                    SendBackspacePress();
                    return;
                }

                if (binding.Combo.Equals(SlashMacroCombo, StringComparison.Ordinal))
                {
                    SendSlashMacroSequence();
                    return;
                }

                if (binding.Combo.Equals("Oem2", StringComparison.OrdinalIgnoreCase))
                {
                    KeyboardSender.SendCharDirect('/');
                    return;
                }

                if (binding.Combo.Equals("Oem5", StringComparison.OrdinalIgnoreCase))
                {
                    KeyboardSender.SendCharDirect('\\');
                    return;
                }

                if (binding.Combo.Equals("Shift+Enter", StringComparison.OrdinalIgnoreCase))
                {
                    if (_newlineAutoFired)
                    {
                        _newlineAutoFired = false;
                        _newlinePressStart = null;
                        return;
                    }

                    // 松开时按住时长判定：<0.5s 换行（Shift+Enter），≥0.5s 普通回车（Enter）
                    var duration = _newlinePressStart is { } start
                        ? (DateTime.UtcNow - start).TotalMilliseconds
                        : 0;
                    _newlinePressStart = null;
                    KeyboardSender.SendCombo(duration >= NewlineHoldThresholdMs ? "Enter" : "Shift+Enter");
                    return;
                }

                if (binding.Combo.Equals("Ctrl+V", StringComparison.OrdinalIgnoreCase)
                    && SmartPasteToTerminal())
                {
                    return;
                }

                KeyboardSender.SendCombo(binding.Combo);
            }
            catch (FormatException ex)
            {
                MessageBox.Show(ex.Message, "ScreenKeys", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        };
        return btn;
    }

    private ContextMenu MakeContextMenu(HotkeyBinding binding, Button owner)
    {
        var menu = new ContextMenu();

        var edit = new MenuItem { Header = "编辑快捷键…" };
        edit.Click += (_, _) => Edit(binding);
        menu.Items.Add(edit);

        var rename = new MenuItem { Header = "重命名…" };
        rename.Click += (_, _) => Rename(binding);
        menu.Items.Add(rename);

        menu.Items.Add(new Separator());

        var del = new MenuItem { Header = "删除按钮" };
        del.Click += (_, _) => Delete(binding);
        menu.Items.Add(del);

        menu.Opened += (_, _) => owner.Background = new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x5E));
        menu.Closed += (_, _) => owner.Background = Brushes.Transparent;
        return menu;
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

    private static bool IsControlWinBinding(HotkeyBinding binding) =>
        binding.Combo.Equals("Ctrl+Win", StringComparison.OrdinalIgnoreCase);

    private static bool IsBackspaceBinding(HotkeyBinding binding) =>
        binding.Combo.Equals("Backspace", StringComparison.OrdinalIgnoreCase) ||
        binding.Combo.Equals("Back", StringComparison.OrdinalIgnoreCase);

    private void StartBackspaceRepeat()
    {
        if (!_backspaceState.Start()) return;
        _backspacePressStartUtc = DateTime.UtcNow;
        SendBackspacePress();
        _backspaceRepeatTimer.Start();
    }

    private void StopBackspaceRepeat()
    {
        _backspaceRepeatTimer.Stop();
        _backspaceState.Stop();
    }

    private static void SendBackspacePress() => KeyboardSender.SendPress(Key.Back);

    /// <summary>斜杠宏：先输入空格，再输入斜杠，间隔 50ms 便于目标窗口按顺序处理。</summary>
    private static void SendSlashMacroSequence()
    {
        KeyboardSender.SendPress(Key.Space);
        Thread.Sleep(50);
        KeyboardSender.SendCharDirect('/');
    }

    /// <summary>独立终端进程（前台匹配用，小写）。</summary>
    private static readonly string[] TerminalProcessNames =
    {
        "windowsterminal", "conhost", "cmd", "powershell", "pwsh",
        "mintty", "putty", "alacritty", "wezterm-gui", "wezterm",
        "hyper", "tabby", "fluentterminal", "conemu", "conemu64",
        "cmder", "wsl", "bash", "zsh", "kitty", "teraterm", "ttermpro",
    };

    /// <summary>智能粘贴：前台是独立终端且剪贴板是文件/图像时改为输入地址；否则 false 走普通 Ctrl+V。</summary>
    private static bool SmartPasteToTerminal()
    {
        try
        {
            if (!IsForegroundTerminal())
                return false;

            // 文件（资源管理器复制的图片/视频）→ 输入完整路径
            if (Clipboard.ContainsFileDropList())
            {
                var files = Clipboard.GetFileDropList();
                if (files.Count > 0 && !string.IsNullOrWhiteSpace(files[0]))
                {
                    TypeText(files[0]);
                    return true;
                }
            }

            // 有纯文本：URL 则输入地址；普通文本终端本来就能粘，交给 Ctrl+V
            if (Clipboard.ContainsText())
            {
                var text = Clipboard.GetText().Trim();
                if (text.Length > 0)
                {
                    if (text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                        text.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                    {
                        TypeText(text);
                        return true;
                    }
                    return false;
                }
            }

            // 无纯文本：从 HTML 里提取图片/资源地址
            if (Clipboard.ContainsText(TextDataFormat.Html))
            {
                var url = ExtractUrlFromHtml(Clipboard.GetText(TextDataFormat.Html));
                if (url is not null)
                {
                    TypeText(url);
                    return true;
                }
            }

            // 只有位图（截图）：存成临时 PNG，输入本地路径
            if (Clipboard.ContainsImage())
            {
                var path = SaveClipboardImageTemp();
                if (path is not null)
                {
                    TypeText(path);
                    return true;
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"SmartPaste failed: {ex.Message}");
        }
        return false;
    }

    private static bool IsForegroundTerminal()
    {
        var name = KeyboardSender.GetForegroundProcessName();
        foreach (var t in TerminalProcessNames)
        {
            if (name.Equals(t, StringComparison.Ordinal))
                return true;
        }
        return false;
    }

    private static string? ExtractUrlFromHtml(string html)
    {
        var m = Regex.Match(html, @"src\s*=\s*[""'](?<url>https?://[^""'\s>]+)[""']", RegexOptions.IgnoreCase);
        if (!m.Success)
            m = Regex.Match(html, @"href\s*=\s*[""'](?<url>https?://[^""'\s>]+)[""']", RegexOptions.IgnoreCase);
        return m.Success ? m.Groups["url"].Value : null;
    }

    private static string? SaveClipboardImageTemp()
    {
        var image = Clipboard.GetImage();
        if (image is null) return null;
        var dir = Path.Combine(Path.GetTempPath(), "ScreenKeys");
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, $"paste_{DateTime.Now:yyyyMMdd_HHmmss_fff}.png");
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var stream = File.Create(path);
        encoder.Save(stream);
        return path;
    }

    private static void TypeText(string text)
    {
        foreach (var ch in text)
            KeyboardSender.SendCharDirect(ch);
    }

    /// <summary>按钮可用性：语音输入（Ctrl+Win）按下时锁定其他按钮，录制中禁用录屏按钮。</summary>
    private void ApplyButtonsInterlock()
    {
        var voiceLocked = _shortcutState.IsControlWinHeld;
        var recording = RecorderService.IsRecording;

        foreach (Button b in ButtonsHost.Children)
            b.IsEnabled = (!voiceLocked || ReferenceEquals(b, _controlWinButton))
                && !(recording && ReferenceEquals(b, _mediaButton));

        foreach (Button b in PanelButtonsHost.Children)
            b.IsEnabled = !voiceLocked;

        foreach (Button b in ActionBubbleHost.Children)
            b.IsEnabled = !voiceLocked;
    }

    private void UpdateControlWinButton()
    {
        if (_controlWinButton is null) return;
        _controlWinButton.Background = _shortcutState.IsControlWinHeld
            ? new SolidColorBrush(Color.FromRgb(0x3B, 0x82, 0xF6))
            : Brushes.Transparent;
        if (_shortcutState.IsControlWinHeld)
            CollapseAllPanels();
        ApplyButtonsInterlock();
    }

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

    private void BeginRecordRegionFlow()
    {
        AppendRecordRegionLog("enter BeginRecordRegionFlow");
        CollapseAllPanels();

        if (RecorderService.FindFfmpeg() is null)
        {
            AppendRecordRegionLog("abort: ffmpeg not found");
            MessageBox.Show(
                "未找到 ffmpeg。请安装后重试（例如 winget install ffmpeg）。",
                "ScreenKeys",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        var overlay = new SelectionOverlayWindow();
        var overlayVisibleBeforeDialog = overlay.IsVisible;
        AppendRecordRegionLog($"overlay created IsVisible={overlayVisibleBeforeDialog}");

        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            overlay.Activate();
            overlay.Focus();
            var hwnd = new WindowInteropHelper(overlay).Handle;
            AppendRecordRegionLog(
                $"overlay Loaded hwnd=0x{hwnd.ToInt64():X} IsVisible={overlay.IsVisible}");
        });

        var ok = overlay.ShowDialog();
        AppendRecordRegionLog(
            $"ShowDialog returned={ok} WasCancelled={overlay.WasCancelled} SelectedRect={overlay.SelectedRect}");

        if (overlay.WasCancelled || overlay.SelectedRect.Width < 8 || overlay.SelectedRect.Height < 8)
        {
            AppendRecordRegionLog("abort: cancelled or selection too small");
            return;
        }

        var (x, y, w, h) = overlay.ToPhysicalPixels();
        var outputPath = RecorderService.BuildDefaultOutputPath();
        AppendRecordRegionLog(
            $"ffmpeg gdigrab offset_x={x} offset_y={y} video_size={w}x{h} output=\"{outputPath}\"");

        try
        {
            RecorderService.Start(x, y, w, h, outputPath);
        }
        catch (Exception ex)
        {
            AppendRecordRegionLog($"abort: RecorderService.Start failed: {ex.Message}");
            MessageBox.Show(
                $"无法启动 ffmpeg 录制：{ex.Message}",
                "ScreenKeys",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }

        AppendRecordRegionLog("RecorderService.Start succeeded");
        _recordingUiStartUtc = DateTime.UtcNow;
        ShowRecordingControl();
    }

    private const long RecordLogMaxBytes = 1_048_576;

    private static void AppendRecordRegionLog(string message)
    {
        try
        {
            var path = Path.Combine(Path.GetTempPath(), "screenkeys_record.log");
            if (File.Exists(path))
            {
                var length = new FileInfo(path).Length;
                if (length > RecordLogMaxBytes)
                    File.WriteAllText(path, string.Empty);
            }

            File.AppendAllText(path, $"{DateTime.Now:O} {message}{Environment.NewLine}");
        }
        catch
        {
            /* 诊断日志失败不影响录屏流程 */
        }
    }

    private void ShowRecordingControl()
    {
        UpdateRecordButtonState();
        RecordingElapsedText.Text = "00:00";
        RecordingControlPanel.Visibility = Visibility.Visible;
        UpdateLayout();
        PositionRecordingControlPanel();
        _recordingTimer.Start();
    }

    private void PositionRecordingControlPanel()
    {
        RecordingControlPanel.UpdateLayout();
    }

    private void UpdateRecordingElapsedText()
    {
        var elapsed = DateTime.UtcNow - _recordingUiStartUtc;
        if (elapsed < TimeSpan.Zero)
            elapsed = TimeSpan.Zero;
        RecordingElapsedText.Text = elapsed.TotalHours >= 1
            ? $"{(int)elapsed.TotalHours}:{elapsed.Minutes:D2}:{elapsed.Seconds:D2}"
            : $"{elapsed.Minutes:D2}:{elapsed.Seconds:D2}";
    }

    private void RecordingStopButton_Click(object sender, RoutedEventArgs e) => StopRecordingAndSave();

    private void StopRecordingAndSave()
    {
        _recordingTimer.Stop();
        RecordingControlPanel.Visibility = Visibility.Collapsed;

        var (path, duration) = RecorderService.Stop();
        UpdateRecordButtonState();

        if (path is null)
        {
            MessageBox.Show(
                duration.TotalSeconds < 0.3 ? "录制时间过短，未保存文件。" : "录制未能保存文件。",
                "ScreenKeys",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        try
        {
            var explorerArg = $"/select,\"{path}\"";
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = explorerArg,
                UseShellExecute = true,
            });
        }
        catch
        {
            MessageBox.Show($"已保存：{path}", "ScreenKeys", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void UpdateRecordButtonState()
    {
        ApplyButtonsInterlock();
    }
}
