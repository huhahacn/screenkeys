import io, re

BS = chr(92)
CAMERA = BS + 'uE722'
VIDEO = BS + 'uE714'
UP = chr(0x25B2)

P = 'MainWindow.xaml.cs'
XP = 'MainWindow.xaml'


def cut_method(text, signature):
    """删掉一个方法：从签名行到下一个同级成员之前。"""
    start = text.index(signature)
    end = text.index('\n    private ', start + len(signature))
    return text[:start] + text[end + 1:]


# ---------- XAML ----------
x = io.open(XP, encoding='utf-8-sig').read()
start = x.index('        <Border x:Name="MediaPanel"')
end = x.index('        <Border x:Name="RecordingControlPanel"')
x = x[:start] + x[end:]
for a, b in (('PasteBubbleHost', 'ActionBubbleHost'),
             ('PasteBubbleTransform', 'ActionBubbleTransform'),
             ('x:Name="PasteBubble"', 'x:Name="ActionBubble"')):
    x = x.replace(a, b)
io.open(XP, 'w', encoding='utf-8-sig', newline='\n').write(x)

# ---------- CS: 记号改名 ----------
s = io.open(P, encoding='utf-8-sig').read()
for a, b in (('_copyPasteBubbleDelayTimer', '_copyBubbleDelayTimer'),
             ('PasteBubbleHost', 'ActionBubbleHost'),
             ('PasteBubbleTransform', 'ActionBubbleTransform'),
             ('PositionPasteBubbleAnchor', 'PositionActionBubbleAnchor'),
             ('HidePasteBubble', 'HideActionBubble'),
             ('ShowPasteBubble', 'ShowActionBubble'),
             ('_pasteBubbleAutoHideTimer', '_actionBubbleAutoHideTimer'),
             ('_pasteBubbleVisible', '_actionBubbleVisible'),
             ('PasteBubbleAutoHideMs', 'ActionBubbleAutoHideMs'),
             ('CopyPasteHoldThresholdMs', 'HoldThresholdMs'),
             ('CopyPasteBubbleDelayMs', 'BubbleDelayMs'),
             ('IsMediaPanelBinding', 'IsMediaBinding'),
             ('PasteBubble', 'ActionBubble')):
    s = s.replace(a, b)

# 注释同步
s = s.replace('/// <summary>复制/粘贴混合按钮的长按阈值：按住不足该毫秒数松手算复制。</summary>',
              '/// <summary>混合按钮长按阈值：按住不足该毫秒数松手算短按（复制 / 截图）。</summary>')
s = s.replace('/// <summary>长按达标后到浮起「粘贴」按钮的延迟：阈值 1 秒，浮起发生在 1.1 秒。</summary>',
              '/// <summary>长按达标后到浮起动作按钮的延迟：阈值 1 秒，浮起发生在 1.1 秒。</summary>')
s = s.replace('/// <summary>粘贴气泡无人操作时自动收起的时长。</summary>',
              '/// <summary>动作气泡无人操作时自动收起的时长。</summary>')

# ---------- 字段 ----------
s = s.replace('''    private Button? _pasteBubbleButton;
    private bool _actionBubbleVisible;''', '''    private Button? _actionBubbleOwner;
    private Action<bool>? _actionBubbleFace;
    private bool _actionBubbleVisible;
    private readonly HoldGestureDetector _mediaHold;
    private readonly DispatcherTimer _mediaBubbleDelayTimer;
    private Button? _mediaButton;
    private TextBlock? _mediaTriangle;
    private TextBlock? _mediaIcon;
    private HotkeyBinding? _screenshotBinding;
    private HotkeyBinding? _recordBinding;''')

for dead in ('    private Button? _mediaToggleButton;\n',
             '    private bool _mediaPanelExpanded;\n',
             '    private readonly List<Button> _recordRegionButtons = new();\n'):
    s = s.replace(dead, '')

# ---------- 构造函数：加媒体手势 ----------
anchor = '        _recordingTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };'
assert anchor in s
s = s.replace(anchor, '''        _mediaHold = new HoldGestureDetector(HoldThresholdMs, OnMediaLongPress);
        _mediaBubbleDelayTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(BubbleDelayMs) };
        _mediaBubbleDelayTimer.Tick += (_, _) =>
        {
            _mediaBubbleDelayTimer.Stop();
            ShowRecordBubble();
        };
''' + anchor)

s = s.replace('''            StopBackspaceRepeat();
            CancelCopyPasteHold();''', '''            StopBackspaceRepeat();
            CancelCopyPasteHold();
            CancelMediaHold();''')

# ---------- RebuildButtons ----------
for dead in ('        MediaPanelButtonsHost.Children.Clear();\n',
             '        _mediaToggleButton = null;\n',
             '        _pasteBubbleButton = null;\n',
             '        _recordRegionButtons.Clear();\n'):
    s = s.replace(dead, '')

s = s.replace('''        HideActionBubble(immediate: true);
        ActionBubbleHost.Children.Clear();''', '''        CancelMediaHold();
        HideActionBubble(immediate: true);
        ActionBubbleHost.Children.Clear();''')

s = s.replace('''        _pasteBinding = null;''', '''        _pasteBinding = null;
        _mediaButton = null;
        _mediaTriangle = null;
        _mediaIcon = null;
        _screenshotBinding = null;
        _recordBinding = null;''')

# 粘贴气泡改为按需创建
s = s.replace('''        if (_copyBinding is not null)
        {
            _pasteBubbleButton = CreatePasteBubbleButton(_pasteBinding);
            SizePanelButton(_pasteBubbleButton);
            ActionBubbleHost.Children.Add(_pasteBubbleButton);
        }

''', '')

# 媒体面板填充循环 → 合成一颗混合按钮
start = s.index('        foreach (var b in mediaBindings)')
end = s.index('        Button? keyboardToggle = CreateKeyboardToggleButton();')
s = s[:start] + '''        // 截图(Ctrl+Alt+A)与录屏(RecordRegion)合成一颗混合按钮：短按截图，长按浮起录屏
        _screenshotBinding = mediaBindings.FirstOrDefault(b =>
                b.Combo.Equals("Ctrl+Alt+A", StringComparison.OrdinalIgnoreCase))
            ?? mediaBindings.FirstOrDefault(b => !IsRecordBinding(b));
        _recordBinding = mediaBindings.FirstOrDefault(IsRecordBinding);

''' + s[end:]

s = s.replace('''        Button? mediaToggle = mediaBindings.Count > 0 ? CreateMediaToggleButton() : null;''',
              '''        Button? mediaButton = _screenshotBinding is not null
            ? CreateMediaButton(_screenshotBinding, _recordBinding)
            : null;''')
s = s.replace('''        if (mediaToggle is not null) extras.Add(mediaToggle);''',
              '''        if (mediaButton is not null) extras.Add(mediaButton);''')

# ---------- 删掉媒体面板展开/定位/切换那套 ----------
s = cut_method(s, '    private Button CreateMediaToggleButton()')
s = cut_method(s, '    private void SetMediaPanelExpanded(bool expanded)')
s = cut_method(s, '    private void PositionMediaPanelAnchor()')
s = s.replace('        PositionMediaPanelAnchor();\n', '')

s = s.replace('''        if (_mediaPanelExpanded)
            SetMediaPanelExpanded(false);
''', '')

# ---------- 判定与面板归属 ----------
s = s.replace('''    private static bool IsRecordRegionBinding(HotkeyBinding binding) =>
        binding.Combo.Equals("RecordRegion", StringComparison.OrdinalIgnoreCase);''',
'''    private static bool IsRecordRegionBinding(HotkeyBinding binding) =>
        binding.Combo.Equals("RecordRegion", StringComparison.OrdinalIgnoreCase);

    /// <summary>媒体分组里除截图之外的那条都当录屏用（RecordRegion 或旧版 Alt+Shift+R）。</summary>
    private static bool IsRecordBinding(HotkeyBinding binding) =>
        !binding.Combo.Equals("Ctrl+Alt+A", StringComparison.OrdinalIgnoreCase);''')

s = s.replace('''        (ReferenceEquals(panel, PanelButtonsHost) ||
         ReferenceEquals(panel, MediaPanelButtonsHost) ||
         ReferenceEquals(panel, ActionBubbleHost));''',
'''        (ReferenceEquals(panel, PanelButtonsHost) ||
         ReferenceEquals(panel, ActionBubbleHost));''')

s = s.replace('''        if (IsRecordRegionBinding(binding))
            _recordRegionButtons.Add(btn);
''', '')

start = s.index('            if (IsRecordRegionBinding(binding))\n            {\n                if (RecorderService.IsRecording)')
end = s.index('            if (!IsInsidePanel(btn))', start)
s = s[:start] + s[end:]

# ---------- 语音锁定 / 录制期间禁用 ----------
s = s.replace('''        foreach (Button b in ButtonsHost.Children)
            b.IsEnabled = !voiceLocked || ReferenceEquals(b, _controlWinButton);''',
'''        foreach (Button b in ButtonsHost.Children)
            b.IsEnabled = (!voiceLocked || ReferenceEquals(b, _controlWinButton))
                && !(recording && ReferenceEquals(b, _mediaButton));''')
s = s.replace('''        foreach (Button b in MediaPanelButtonsHost.Children)
            b.IsEnabled = !voiceLocked && !(recording && _recordRegionButtons.Contains(b));

''', '')

io.open(P, 'w', encoding='utf-8-sig', newline='\n').write(s)
print('phase A ok')
