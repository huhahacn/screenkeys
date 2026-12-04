import io

BS = chr(92)
CAMERA = BS + 'uE722'
VIDEO = BS + 'uE714'
PASTE = BS + 'uE77F'
UP = chr(0x25B2)
DOWN = chr(0x25BC)

P = 'MainWindow.xaml.cs'
s = io.open(P, encoding='utf-8-sig').read()


def cut_block(text, start_anchor, end_anchor):
    a = text.index(start_anchor)
    b = text.index(end_anchor, a + len(start_anchor))
    return text[:a] + text[b:]


# 1) 粘贴气泡不再预创建
s = cut_block(s,
              '        if (_copyBinding is not null)\n        {\n            _pasteBubbleButton = CreateActionBubbleButton(_pasteBinding);',
              '        // 截图(Ctrl+Alt+A)与录屏(RecordRegion)合成一颗混合按钮')

# 2) SetKeyboardPanelExpanded 里残留的媒体分支
s = s.replace('''    private void SetKeyboardPanelExpanded(bool expanded)
    {
        if (expanded)
        {
            if (_mediaPanelExpanded)
                SetMediaPanelExpanded(false);
        }

''', '''    private void SetKeyboardPanelExpanded(bool expanded)
    {
''')

# 3) 定位改为跟随当前宿主
s = s.replace('''    private void PositionActionBubbleAnchor()
    {
        if (!_actionBubbleVisible || _copyPasteButton is null)
            return;

        PositionPanelAnchor(ActionBubble, _copyPasteButton);
    }''', '''    private void PositionActionBubbleAnchor()
    {
        if (!_actionBubbleVisible || _actionBubbleOwner is null)
            return;

        PositionPanelAnchor(ActionBubble, _actionBubbleOwner);
    }''')

# 4) 粘贴专用的浮起方法 + 通用浮起/收起
old_show = '''    /// <summary>浮起气泡里的粘贴按钮：第三个按钮同时切到 ▼ 粘贴态。</summary>
    private void ShowActionBubble()
    {

        SetCopyPasteFace(pasteMode: true);
        _actionBubbleAutoHideTimer.Stop();
        _actionBubbleAutoHideTimer.Start();

        if (_actionBubbleVisible)
            return;

        _actionBubbleVisible = true;
        ActionBubble.Visibility = Visibility.Visible;
        PositionActionBubbleAnchor();
        ActionBubble.Opacity = 0;
        ActionBubbleTransform.Y = -6;
        var duration = TimeSpan.FromMilliseconds(150);
        ActionBubble.BeginAnimation(UIElement.OpacityProperty,
            new DoubleAnimation(0, 1, duration) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } });
        ActionBubbleTransform.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(-6, 0, duration) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } });
    }'''
new_show = '''    /// <summary>浮起气泡里的粘贴按钮：第三个按钮同时切到 ▼ 粘贴态。</summary>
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
    }'''.replace('@@UP@@', UP)
assert old_show in s, 'show bubble'
s = s.replace(old_show, new_show)

s = s.replace('''    /// <summary>收起粘贴气泡，第三个按钮回到 ▲ 复制态。</summary>
    private void HideActionBubble(bool immediate = false)
    {
        _actionBubbleAutoHideTimer.Stop();
        SetCopyPasteFace(pasteMode: false);''', '''    /// <summary>收起气泡，宿主按钮回到默认外观（▲ 复制 / ▲ 截图）。</summary>
    private void HideActionBubble(bool immediate = false)
    {
        _actionBubbleAutoHideTimer.Stop();
        _actionBubbleFace?.Invoke(false);
        _actionBubbleFace = null;
        _actionBubbleOwner = null;''')

# 5) 粘贴按钮改名回语义清晰的名字
s = s.replace('    private Button CreateActionBubbleButton(HotkeyBinding? pasteBinding)',
              '    private Button CreatePasteBubbleButton(HotkeyBinding? pasteBinding)')

# 6) 媒体混合按钮与录屏逻辑，插在键盘面板展开方法之前
anchor = '    private void SetKeyboardPanelExpanded(bool expanded)'
media_code = '''    /// <summary>截图/录屏混合按钮：短按截图，按住满 1 秒后 1.1 秒浮起「录屏」。</summary>
    private Button CreateMediaButton(HotkeyBinding screenshotBinding, HotkeyBinding? recordBinding)
    {
        var stack = new StackPanel { Orientation = Orientation.Vertical };
        var triangle = new TextBlock
        {
            Text = "@@UP@@",
            FontSize = 7,
            Foreground = new SolidColorBrush(Color.FromArgb(0x99, 0xFF, 0xFF, 0xFF)),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 1),
        };
        var icon = new TextBlock
        {
            Text = "@@CAMERA@@",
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

        var menu = MakeContextMenu(screenshotBinding, btn);
        if (recordBinding is not null)
        {
            var editRecord = new MenuItem { Header = "编辑录屏快捷键…" };
            editRecord.Click += (_, _) => EditBinding(_recordBinding);
            menu.Items.Insert(1, editRecord);
        }
        btn.ContextMenu = menu;

        _mediaButton = btn;
        _mediaTriangle = triangle;
        _mediaIcon = icon;
        return btn;
    }

    /// <summary>切换媒体按钮外观：录屏态显示 ▼ + 摄像机图标 + 高亮底色。</summary>
    private void SetMediaFace(bool recordMode)
    {
        if (_mediaTriangle is not null)
            _mediaTriangle.Text = recordMode ? "@@DOWN@@" : "@@UP@@";
        if (_mediaIcon is not null)
            _mediaIcon.Text = recordMode ? "@@VIDEO@@" : "@@CAMERA@@";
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
            Text = "@@VIDEO@@",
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

'''.replace('@@UP@@', UP).replace('@@DOWN@@', DOWN).replace('@@CAMERA@@', CAMERA) \
   .replace('@@VIDEO@@', VIDEO).replace('@@PASTE@@', PASTE)
assert anchor in s, 'keyboard anchor'
s = s.replace(anchor, media_code + anchor, 1)

io.open(P, 'w', encoding='utf-8-sig', newline='\n').write(s)
print('phase B ok')
