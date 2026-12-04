import io

BS = chr(92)
PASTE = BS + 'uE77F'
COPY = BS + 'uE8C8'
UP = chr(0x25B2)
DOWN = chr(0x25BC)

# ---------------- XAML: 浮起的粘贴按钮 ----------------
XP = 'MainWindow.xaml'
x = io.open(XP, encoding='utf-8-sig').read()
anchor = '        <Border Background="#CC1B1B1F"\n                CornerRadius="16"'
bubble = '''        <Border x:Name="PasteBubble"
                HorizontalAlignment="Left"
                Background="#CC1B1B1F"
                CornerRadius="16"
                BorderBrush="#44FFFFFF"
                BorderThickness="1"
                Padding="10,0"
                Margin="0,0,0,8"
                Visibility="Collapsed"
                Opacity="0"
                RenderTransformOrigin="0.5,1">
            <Border.RenderTransform>
                <TranslateTransform x:Name="PasteBubbleTransform" Y="-6" />
            </Border.RenderTransform>
            <StackPanel x:Name="PasteBubbleHost"
                        Orientation="Vertical"
                        VerticalAlignment="Center"
                        MouseLeftButtonDown="Toolbar_MouseLeftButtonDown" />
        </Border>

'''
assert anchor in x, 'xaml anchor missing'
assert 'PasteBubble' not in x
x = x.replace(anchor, bubble + anchor, 1)
io.open(XP, 'w', encoding='utf-8-sig', newline='\n').write(x)

# ---------------- 代码 ----------------
P = 'MainWindow.xaml.cs'
s = io.open(P, encoding='utf-8-sig').read()

# 1) 字段：去掉复位计时器，加浮起/自动收起计时器与按钮引用
old_fields = '''    private readonly HoldGestureDetector _copyPasteHold;
    private readonly DispatcherTimer _copyPasteResetTimer;'''
new_fields = '''    private readonly HoldGestureDetector _copyPasteHold;
    private readonly DispatcherTimer _copyPasteBubbleDelayTimer;
    private readonly DispatcherTimer _pasteBubbleAutoHideTimer;
    private Button? _pasteBubbleButton;
    private bool _pasteBubbleVisible;'''
assert old_fields in s
s = s.replace(old_fields, new_fields)

# 2) 构造函数里的计时器初始化
old_timer = '''        _copyPasteHold = new HoldGestureDetector(CopyPasteHoldThresholdMs, OnCopyPasteLongPress);
        _copyPasteResetTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(CopyPasteResetDelayMs) };
        _copyPasteResetTimer.Tick += (_, _) =>
        {
            _copyPasteResetTimer.Stop();
            SetCopyPasteFace(pasteMode: false);
        };'''
new_timer = '''        _copyPasteHold = new HoldGestureDetector(CopyPasteHoldThresholdMs, OnCopyPasteLongPress);
        _copyPasteBubbleDelayTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(CopyPasteBubbleDelayMs) };
        _copyPasteBubbleDelayTimer.Tick += (_, _) =>
        {
            _copyPasteBubbleDelayTimer.Stop();
            ShowPasteBubble();
        };
        _pasteBubbleAutoHideTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(PasteBubbleAutoHideMs) };
        _pasteBubbleAutoHideTimer.Tick += (_, _) =>
        {
            _pasteBubbleAutoHideTimer.Stop();
            HidePasteBubble();
        };'''
assert old_timer in s
s = s.replace(old_timer, new_timer)

# 3) 常量：1 秒触发长按，再过 100ms 浮起粘贴按钮
old_const = '''    /// <summary>复制/粘贴混合按钮的长按阈值：按住达到该毫秒数执行粘贴，否则松手时执行复制。</summary>
    private const int CopyPasteHoldThresholdMs = 1000;

    /// <summary>粘贴图标停留时长：粘贴发出后自动切回复制图标。</summary>
    private const int CopyPasteResetDelayMs = 700;'''
new_const = '''    /// <summary>复制/粘贴混合按钮的长按阈值：按住不足该毫秒数松手算复制。</summary>
    private const int CopyPasteHoldThresholdMs = 1000;

    /// <summary>长按达标后到浮起「粘贴」按钮的延迟：阈值 1 秒，浮起发生在 1.1 秒。</summary>
    private const int CopyPasteBubbleDelayMs = 100;

    /// <summary>粘贴气泡无人操作时自动收起的时长。</summary>
    private const int PasteBubbleAutoHideMs = 4000;'''
assert old_const in s
s = s.replace(old_const, new_const)

# 4) RebuildButtons：重建气泡里的粘贴按钮
old_reset = '''        CancelCopyPasteHold();
        _copyPasteButton = null;'''
new_reset = '''        CancelCopyPasteHold();
        HidePasteBubble(immediate: true);
        PasteBubbleHost.Children.Clear();
        _pasteBubbleButton = null;
        _copyPasteButton = null;'''
assert old_reset in s
s = s.replace(old_reset, new_reset)

old_binding = '''        _pasteBinding = clipboardBindings.FirstOrDefault(b =>
            b.Combo.Equals("Ctrl+V", StringComparison.OrdinalIgnoreCase));'''
new_binding = '''        _pasteBinding = clipboardBindings.FirstOrDefault(b =>
            b.Combo.Equals("Ctrl+V", StringComparison.OrdinalIgnoreCase));

        if (_copyBinding is not null)
        {
            _pasteBubbleButton = CreatePasteBubbleButton(_pasteBinding);
            SizePanelButton(_pasteBubbleButton);
            PasteBubbleHost.Children.Add(_pasteBubbleButton);
        }'''
assert old_binding in s
s = s.replace(old_binding, new_binding)

# 5) 手势：松手逻辑改为「短按复制，气泡已浮起则不复制」
old_up = '''        btn.PreviewMouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            var wasShortPress = _copyPasteHold.End();
            _copyPasteResetTimer.Stop();
            SetCopyPasteFace(pasteMode: false);
            if (wasShortPress)
                RunCopy();
        };'''
new_up = '''        btn.PreviewMouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            var wasShortPress = _copyPasteHold.End();
            _copyPasteBubbleDelayTimer.Stop();
            if (wasShortPress)
                RunCopy();
        };'''
assert old_up in s
s = s.replace(old_up, new_up)

# 6) 长按 / 取消 / 粘贴气泡的显示与收起
old_long = '''    /// <summary>长按满阈值：立刻粘贴，图标切到粘贴态，稍后自动复位。</summary>
    private void OnCopyPasteLongPress()
    {
        SetCopyPasteFace(pasteMode: true);
        RunPaste();
        _copyPasteResetTimer.Stop();
        _copyPasteResetTimer.Start();
    }

    private void CancelCopyPasteHold()
    {
        if (!_copyPasteHold.IsArmed)
            return;
        _copyPasteHold.Cancel();
        _copyPasteResetTimer.Stop();
        SetCopyPasteFace(pasteMode: false);
    }'''
new_long = '''    /// <summary>按住满 1 秒：不粘贴，等 1.1 秒浮起「粘贴」按钮（用户自己点才算数）。</summary>
    private void OnCopyPasteLongPress()
    {
        _copyPasteBubbleDelayTimer.Stop();
        _copyPasteBubbleDelayTimer.Start();
    }

    private void CancelCopyPasteHold()
    {
        _copyPasteBubbleDelayTimer.Stop();
        if (!_copyPasteHold.IsArmed)
            return;
        _copyPasteHold.Cancel();
    }

    /// <summary>浮起气泡里的粘贴按钮：第三个按钮同时切到 ▼ 粘贴态。</summary>
    private void ShowPasteBubble()
    {
        if (_pasteBubbleButton is null)
            return;

        SetCopyPasteFace(pasteMode: true);
        _pasteBubbleAutoHideTimer.Stop();
        _pasteBubbleAutoHideTimer.Start();

        if (_pasteBubbleVisible)
            return;

        _pasteBubbleVisible = true;
        PasteBubble.Visibility = Visibility.Visible;
        PositionPasteBubbleAnchor();
        PasteBubble.Opacity = 0;
        PasteBubbleTransform.Y = -6;
        var duration = TimeSpan.FromMilliseconds(150);
        PasteBubble.BeginAnimation(UIElement.OpacityProperty,
            new DoubleAnimation(0, 1, duration) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } });
        PasteBubbleTransform.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(-6, 0, duration) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } });
    }

    /// <summary>收起粘贴气泡，第三个按钮回到 ▲ 复制态。</summary>
    private void HidePasteBubble(bool immediate = false)
    {
        _pasteBubbleAutoHideTimer.Stop();
        SetCopyPasteFace(pasteMode: false);

        if (!_pasteBubbleVisible)
            return;

        _pasteBubbleVisible = false;
        PasteBubble.BeginAnimation(UIElement.OpacityProperty, null);
        PasteBubbleTransform.BeginAnimation(TranslateTransform.YProperty, null);

        if (immediate)
        {
            PasteBubble.Opacity = 0;
            PasteBubbleTransform.Y = -6;
            PasteBubble.Visibility = Visibility.Collapsed;
            return;
        }

        var duration = TimeSpan.FromMilliseconds(120);
        var fade = new DoubleAnimation(1, 0, duration) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
        fade.Completed += (_, _) =>
        {
            if (!_pasteBubbleVisible)
                PasteBubble.Visibility = Visibility.Collapsed;
        };
        PasteBubble.BeginAnimation(UIElement.OpacityProperty, fade);
        PasteBubbleTransform.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(0, -6, duration) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } });
    }

    /// <summary>气泡里那颗「粘贴」按钮。</summary>
    private Button CreatePasteBubbleButton(HotkeyBinding? pasteBinding)
    {
        var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
        stack.Children.Add(new TextBlock
        {
            Text = "@PASTE@",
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
            HidePasteBubble();
            RunPaste();
        };
        return btn;
    }'''.replace('@PASTE@', PASTE)
assert old_long in s
s = s.replace(old_long, new_long)

# 7) 收起所有面板时一并收气泡
old_collapse = '''    private void CollapseAllPanels()
    {
        if (_keyboardPanelExpanded)
            SetKeyboardPanelExpanded(false);
        if (_mediaPanelExpanded)
            SetMediaPanelExpanded(false);
    }'''
new_collapse = '''    private void CollapseAllPanels()
    {
        if (_keyboardPanelExpanded)
            SetKeyboardPanelExpanded(false);
        if (_mediaPanelExpanded)
            SetMediaPanelExpanded(false);
        HidePasteBubble();
    }'''
assert old_collapse in s
s = s.replace(old_collapse, new_collapse)

# 8) 底边重算时给气泡定位
old_reassert = '''        PositionKeyboardPanelAnchor();
        PositionMediaPanelAnchor();'''
new_reassert = '''        PositionKeyboardPanelAnchor();
        PositionMediaPanelAnchor();
        PositionPasteBubbleAnchor();'''
assert old_reassert in s
s = s.replace(old_reassert, new_reassert)

old_pos_media = '''    private void PositionMediaPanelAnchor()
    {
        if (!_mediaPanelExpanded || _mediaToggleButton is null)
            return;

        PositionPanelAnchor(MediaPanel, _mediaToggleButton);
    }'''
new_pos_media = old_pos_media + '''

    private void PositionPasteBubbleAnchor()
    {
        if (!_pasteBubbleVisible || _copyPasteButton is null)
            return;

        PositionPanelAnchor(PasteBubble, _copyPasteButton);
    }'''
assert old_pos_media in s
s = s.replace(old_pos_media, new_pos_media)

# 9) 面板内点击不收气泡
s = s.replace('''        (ReferenceEquals(panel, PanelButtonsHost) ||
         ReferenceEquals(panel, MediaPanelButtonsHost));''',
'''        (ReferenceEquals(panel, PanelButtonsHost) ||
         ReferenceEquals(panel, MediaPanelButtonsHost) ||
         ReferenceEquals(panel, PasteBubbleHost));''')

# 10) 语音锁定时一并锁气泡按钮
s = s.replace('''        foreach (Button b in MediaPanelButtonsHost.Children)
            b.IsEnabled = !voiceLocked && !(recording && _recordRegionButtons.Contains(b));''',
'''        foreach (Button b in MediaPanelButtonsHost.Children)
            b.IsEnabled = !voiceLocked && !(recording && _recordRegionButtons.Contains(b));

        foreach (Button b in PasteBubbleHost.Children)
            b.IsEnabled = !voiceLocked;''')

# 11) 关窗时收气泡
s = s.replace('''        ToastWindow.CloseCurrent();''','''        HidePasteBubble(immediate: true);
        ToastWindow.CloseCurrent();''')

io.open(P, 'w', encoding='utf-8-sig', newline='\n').write(s)
print('patched')
