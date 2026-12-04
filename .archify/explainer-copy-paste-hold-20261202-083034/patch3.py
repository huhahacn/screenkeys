import io

BS = chr(92)
CAMERA = BS + 'uE722'
VIDEO = BS + 'uE714'
UP = chr(0x25B2)

P = 'MainWindow.xaml.cs'
XP = 'MainWindow.xaml'

# ---------- 0. 精确改名（长子串先改，避免误伤 _copyPasteBubbleDelayTimer）----------
renames = [
    ('_copyPasteBubbleDelayTimer', '_copyBubbleDelayTimer'),
    ('PasteBubbleHost', 'ActionBubbleHost'),
    ('PasteBubbleTransform', 'ActionBubbleTransform'),
    ('PositionPasteBubbleAnchor', 'PositionActionBubbleAnchor'),
    ('HidePasteBubble', 'HideActionBubble'),
    ('_pasteBubbleAutoHideTimer', '_actionBubbleAutoHideTimer'),
    ('_pasteBubbleVisible', '_actionBubbleVisible'),
    ('PasteBubbleAutoHideMs', 'ActionBubbleAutoHideMs'),
    ('ShowPasteBubble', 'ShowActionBubble'),
    ('PasteBubble', 'ActionBubble'),
]
for path in (XP, P):
    t = io.open(path, encoding='utf-8-sig').read()
    for a, b in renames:
        t = t.replace(a, b)
    io.open(path, 'w', encoding='utf-8-sig', newline='\n').write(t)

# ---------- 1. XAML：删掉已无内容的媒体面板 ----------
x = io.open(XP, encoding='utf-8-sig').read()
start = x.index('        <Border x:Name="MediaPanel"')
end = x.index('        <Border x:Name="RecordingControlPanel"')
x = x[:start] + x[end:]
io.open(XP, 'w', encoding='utf-8-sig', newline='\n').write(x)

s = io.open(P, encoding='utf-8-sig').read()

# ---------- 2. 字段 ----------
old = '''    private readonly HoldGestureDetector _copyPasteHold;
    private readonly DispatcherTimer _copyBubbleDelayTimer;
    private readonly DispatcherTimer _actionBubbleAutoHideTimer;
    private Button? _pasteBubbleButton;
    private bool _actionBubbleVisible;'''
new = '''    private readonly HoldGestureDetector _copyPasteHold;
    private readonly DispatcherTimer _copyBubbleDelayTimer;
    private readonly HoldGestureDetector _mediaHold;
    private readonly DispatcherTimer _mediaBubbleDelayTimer;
    private readonly DispatcherTimer _actionBubbleAutoHideTimer;
    private Button? _actionBubbleOwner;
    private Action<bool>? _actionBubbleFace;
    private bool _actionBubbleVisible;
    private Button? _mediaButton;
    private TextBlock? _mediaTriangle;
    private TextBlock? _mediaIcon;
    private HotkeyBinding? _screenshotBinding;
    private HotkeyBinding? _recordBinding;'''
assert old in s, 'fields'
s = s.replace(old, new)

for dead in ('    private Button? _mediaToggleButton;\n',
             '    private bool _mediaPanelExpanded;\n',
             '    private readonly List<Button> _recordRegionButtons = new();\n'):
    assert dead in s, 'dead field ' + dead
    s = s.replace(dead, '')

# ---------- 3. 常量 ----------
s = s.replace('private const int CopyPasteHoldThresholdMs = 1000;', 'private const int HoldThresholdMs = 1000;')
s = s.replace('private const int CopyPasteBubbleDelayMs = 100;', 'private const int BubbleDelayMs = 100;')
assert 'HoldThresholdMs = 1000' in s, 'const'
assert 'BubbleDelayMs = 100' in s, 'const2' 
s = s.replace(old, new)
s = s.replace('CopyPasteHoldThresholdMs', 'HoldThresholdMs')
s = s.replace('CopyPasteBubbleDelayMs', 'BubbleDelayMs')

# ---------- 4. 构造函数 ----------
old = '''        _copyPasteHold = new HoldGestureDetector(HoldThresholdMs, OnCopyPasteLongPress);
        _copyBubbleDelayTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(BubbleDelayMs) };
        _copyBubbleDelayTimer.Tick += (_, _) =>
        {
            _copyBubbleDelayTimer.Stop();
            ShowActionBubble();
        };'''
new = '''        _copyPasteHold = new HoldGestureDetector(HoldThresholdMs, OnCopyPasteLongPress);
        _copyBubbleDelayTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(BubbleDelayMs) };
        _copyBubbleDelayTimer.Tick += (_, _) =>
        {
            _copyBubbleDelayTimer.Stop();
            ShowPasteBubble();
        };
        _mediaHold = new HoldGestureDetector(HoldThresholdMs, OnMediaLongPress);
        _mediaBubbleDelayTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(BubbleDelayMs) };
        _mediaBubbleDelayTimer.Tick += (_, _) =>
        {
            _mediaBubbleDelayTimer.Stop();
            ShowRecordBubble();
        };'''
assert old in s, 'ctor'
s = s.replace(old, new)

old = '''            StopBackspaceRepeat();
            CancelCopyPasteHold();
        };
        Deactivated += (_, _) =>
        {
            StopBackspaceRepeat();
            CancelCopyPasteHold();
        };'''
new = '''            StopBackspaceRepeat();
            CancelCopyPasteHold();
            CancelMediaHold();
        };
        Deactivated += (_, _) =>
        {
            StopBackspaceRepeat();
            CancelCopyPasteHold();
            CancelMediaHold();
        };'''
assert old in s, 'lostcapture'
s = s.replace(old, new)

# ---------- 5. RebuildButtons ----------
old = '''        ButtonsHost.Children.Clear();
        PanelButtonsHost.Children.Clear();
        MediaPanelButtonsHost.Children.Clear();
        _keyboardToggleButton = null;
        _mediaToggleButton = null;
        CancelCopyPasteHold();
        HideActionBubble(immediate: true);
        ActionBubbleHost.Children.Clear();
        _pasteBubbleButton = null;
        _copyPasteButton = null;'''
new = '''        ButtonsHost.Children.Clear();
        PanelButtonsHost.Children.Clear();
        _keyboardToggleButton = null;
        CancelCopyPasteHold();
        CancelMediaHold();
        HideActionBubble(immediate: true);
        ActionBubbleHost.Children.Clear();
        _copyPasteButton = null;'''
assert old in s, 'rebuild head'
s = s.replace(old, new)

s = s.replace('''        _pasteBinding = null;
        _recordRegionButtons.Clear();''','''        _pasteBinding = null;
        _mediaButton = null;
        _mediaTriangle = null;
        _mediaIcon = null;
        _screenshotBinding = null;
        _recordBinding = null;''')

s = s.replace('''            else if (IsMediaPanelBinding(b))''','''            else if (IsMediaBinding(b))''')

old = '''        if (_copyBinding is not null)
        {
            _pasteBubbleButton = CreatePasteBubbleButton(_pasteBinding);
            SizePanelButton(_pasteBubbleButton);
            ActionBubbleHost.Children.Add(_pasteBubbleButton);
        }

        foreach (var b in mediaBindings)
        {
            var mediaBtn = MakeBindingButton(b);
            SizePanelButton(mediaBtn);
            MediaPanelButtonsHost.Children.Add(mediaBtn);
        }

        Button? keyboardToggle = CreateKeyboardToggleButton();
        Button? copyPasteButton = _copyBinding is not null
            ? CreateCopyPasteButton(_copyBinding, _pasteBinding)
            : null;
        Button? mediaToggle = mediaBindings.Count > 0 ? CreateMediaToggleButton() : null;'''
new = '''        // 截图(Ctrl+Alt+A)与录屏(RecordRegion)合成一颗混合按钮：短按截图、长按浮起录屏
        _screenshotBinding = mediaBindings.FirstOrDefault(b =>
                b.Combo.Equals("Ctrl+Alt+A", StringComparison.OrdinalIgnoreCase))
            ?? mediaBindings.FirstOrDefault(b => !IsRecordBinding(b));
        _recordBinding = mediaBindings.FirstOrDefault(IsRecordBinding);

        Button? keyboardToggle = CreateKeyboardToggleButton();
        Button? copyPasteButton = _copyBinding is not null
            ? CreateCopyPasteButton(_copyBinding, _pasteBinding)
            : null;
        Button? mediaButton = _screenshotBinding is not null
            ? CreateMediaButton(_screenshotBinding, _recordBinding)
            : null;'''
assert old in s, 'rebuild media'
s = s.replace(old, new)

s = s.replace('''        if (mediaToggle is not null) extras.Add(mediaToggle);''','''        if (mediaButton is not null) extras.Add(mediaButton);''')

# ---------- 6. 删媒体面板展开逻辑 ----------
old = '''    private Button CreateMediaToggleButton()
    {
        var btn = new Button
        {
            MinWidth = 58,
            Content = CreateToggleContent("@VIDEO@"),
        };
        btn.Click += (_, _) => SetMediaPanelExpanded(!_mediaPanelExpanded);
        _mediaToggleButton = btn;
        return btn;
    }

'''.replace('@VIDEO@', VIDEO)
assert old in s, 'media toggle'
s = s.replace(old, '')

old = '''    private void SetKeyboardPanelExpanded(bool expanded)
    {
        if (expanded)
        {
            if (_mediaPanelExpanded)
                SetMediaPanelExpanded(false);
        }
'''
new = '''    private void SetKeyboardPanelExpanded(bool expanded)
    {
'''
assert old in s, 'kb expanded'
s = s.replace(old, new)

start = s.index('    private void SetMediaPanelExpanded(bool expanded)')
end = s.index('    private static HotkeyBinding CreateFixedKeyBinding(string name, string combo) =>')
s = s[:start] + s[end:]

old = '''    private void PositionMediaPanelAnchor()
    {
        if (!_mediaPanelExpanded || _mediaToggleButton is null)
            return;

        PositionPanelAnchor(MediaPanel, _mediaToggleButton);
    }
'''
assert old in s, 'position media'
s = s.replace(old, '')
s = s.replace('''        PositionKeyboardPanelAnchor();
        PositionMediaPanelAnchor();
        PositionActionBubbleAnchor();''','''        PositionKeyboardPanelAnchor();
        PositionActionBubbleAnchor();''')

s = s.replace('''    private void CollapseAllPanels()
    {
        if (_keyboardPanelExpanded)
            SetKeyboardPanelExpanded(false);
        if (_mediaPanelExpanded)
            SetMediaPanelExpanded(false);
        HideActionBubble();
    }''','''    private void CollapseAllPanels()
    {
        if (_keyboardPanelExpanded)
            SetKeyboardPanelExpanded(false);
        HideActionBubble();
    }''')

# ---------- 7. 判定函数 ----------
s = s.replace('''    private static bool IsMediaPanelBinding(HotkeyBinding binding) =>''','''    private static bool IsMediaBinding(HotkeyBinding binding) =>''')
s = s.replace('''    private static bool IsRecordRegionBinding(HotkeyBinding binding) =>
        binding.Combo.Equals("RecordRegion", StringComparison.OrdinalIgnoreCase);''','''    private static bool IsRecordRegionBinding(HotkeyBinding binding) =>
        binding.Combo.Equals("RecordRegion", StringComparison.OrdinalIgnoreCase);

    /// <summary>媒体分组里除截图之外的那条都当录屏用（RecordRegion 或旧版 Alt+Shift+R）。</summary>
    private static bool IsRecordBinding(HotkeyBinding binding) =>
        !binding.Combo.Equals("Ctrl+Alt+A", StringComparison.OrdinalIgnoreCase);''')

s = s.replace('''        (ReferenceEquals(panel, PanelButtonsHost) ||
         ReferenceEquals(panel, MediaPanelButtonsHost) ||
         ReferenceEquals(panel, ActionBubbleHost));''','''        (ReferenceEquals(panel, PanelButtonsHost) ||
         ReferenceEquals(panel, ActionBubbleHost));''')

s = s.replace('''        if (IsRecordRegionBinding(binding))
            _recordRegionButtons.Add(btn);
''', '')

old_click = '''            if (IsRecordRegionBinding(binding))
            {
                if (RecorderService.IsRecording)
                    return;
                try
                {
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

                return;
            }

'''
assert old_click in s, 'record click'
s = s.replace(old_click, '')

# ---------- 8. 语音锁定 / 录制中禁用 ----------
old = '''        foreach (Button b in ButtonsHost.Children)
            b.IsEnabled = !voiceLocked || ReferenceEquals(b, _controlWinButton);

        foreach (Button b in PanelButtonsHost.Children)
            b.IsEnabled = !voiceLocked;

        foreach (Button b in MediaPanelButtonsHost.Children)
            b.IsEnabled = !voiceLocked && !(recording && _recordRegionButtons.Contains(b));

        foreach (Button b in ActionBubbleHost.Children)
            b.IsEnabled = !voiceLocked;'''
new = '''        foreach (Button b in ButtonsHost.Children)
            b.IsEnabled = (!voiceLocked || ReferenceEquals(b, _controlWinButton))
                && !(recording && ReferenceEquals(b, _mediaButton));

        foreach (Button b in PanelButtonsHost.Children)
            b.IsEnabled = !voiceLocked;

        foreach (Button b in ActionBubbleHost.Children)
            b.IsEnabled = !voiceLocked;'''
assert old in s, 'interlock'
s = s.replace(old, new)

io.open(P, 'w', encoding='utf-8-sig', newline='\n').write(s)
print('phase1 ok')
