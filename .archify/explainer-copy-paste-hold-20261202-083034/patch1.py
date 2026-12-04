import io

P = 'MainWindow.xaml.cs'
BS = chr(92)
COPY = BS + 'uE8C8'
PASTE = BS + 'uE77F'
UP = chr(0x25B2)
DOWN = chr(0x25BC)

s = io.open(P, encoding='utf-8-sig').read()

old_create = '''    private Button CreateClipboardToggleButton()
    {
        var btn = new Button
        {
            MinWidth = 58,
            Content = CreateToggleContent("@COPY@"),
        };
        btn.Click += (_, _) => SetClipboardPanelExpanded(!_clipboardPanelExpanded);
        _clipboardToggleButton = btn;
        return btn;
    }
'''.replace('@COPY@', COPY)

new_create = '''    /// <summary>
    /// 复制/粘贴混合按钮：短按（阈值内松手）复制，按住满阈值粘贴。
    /// 小三角保留：@UP@ 为复制态，@DOWN@ 为粘贴态；粘贴发出后自动切回复制态。
    /// </summary>
    private Button CreateCopyPasteButton(HotkeyBinding copyBinding, HotkeyBinding? pasteBinding)
    {
        var stack = new StackPanel { Orientation = Orientation.Vertical };
        var triangle = new TextBlock
        {
            Text = "@UP@",
            FontSize = 7,
            Foreground = new SolidColorBrush(Color.FromArgb(0x99, 0xFF, 0xFF, 0xFF)),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 1),
        };
        var icon = new TextBlock
        {
            Text = "@COPY@",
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
            _copyPasteResetTimer.Stop();
            SetCopyPasteFace(pasteMode: false);
            if (wasShortPress)
                RunCopy();
        };

        var menu = MakeContextMenu(copyBinding, btn);
        if (pasteBinding is not null)
        {
            var editPaste = new MenuItem { Header = "编辑粘贴快捷键…" };
            editPaste.Click += (_, _) => EditBinding(_pasteBinding);
            menu.Items.Insert(1, editPaste);
        }
        btn.ContextMenu = menu;

        _copyPasteButton = btn;
        _copyPasteTriangle = triangle;
        _copyPasteIcon = icon;
        return btn;
    }

    /// <summary>切换复合按钮外观：粘贴态显示 ▼ + 粘贴图标 + 高亮底色。</summary>
    private void SetCopyPasteFace(bool pasteMode)
    {
        if (_copyPasteTriangle is not null)
            _copyPasteTriangle.Text = pasteMode ? "@DOWN@" : "@UP@";
        if (_copyPasteIcon is not null)
            _copyPasteIcon.Text = pasteMode ? "@PASTE@" : "@COPY@";
        if (_copyPasteButton is not null)
            _copyPasteButton.Background = pasteMode
                ? new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x5E))
                : Brushes.Transparent;
    }

    /// <summary>长按满阈值：立刻粘贴，图标切到粘贴态，稍后自动复位。</summary>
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
    }

    private void RunCopy()
    {
        var combo = _copyBinding?.Combo ?? "Ctrl+C";
        try
        {
            KeyboardSender.SendCombo(combo);
            ToastWindow.ShowToast(this, "@CHECKED@ 已复制", _copyPasteButton);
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
'''.replace('@UP@', UP).replace('@DOWN@', DOWN).replace('@COPY@', COPY).replace('@PASTE@', PASTE).replace('@CHECKED@', chr(0x2705))

assert old_create in s, 'old_create missing'
s = s.replace(old_create, new_create)

kb_old = '''            if (_mediaPanelExpanded)
                SetMediaPanelExpanded(false);
            if (_clipboardPanelExpanded)
                SetClipboardPanelExpanded(false);
        }

        if (!expanded && _keyboardPanelExpanded)'''
kb_new = '''            if (_mediaPanelExpanded)
                SetMediaPanelExpanded(false);
        }

        if (!expanded && _keyboardPanelExpanded)'''
assert kb_old in s, 'keyboard branch missing'
s = s.replace(kb_old, kb_new)

md_old = '''            if (_keyboardPanelExpanded)
                SetKeyboardPanelExpanded(false);
            if (_clipboardPanelExpanded)
                SetClipboardPanelExpanded(false);
        }

        _mediaPanelExpanded = expanded;'''
md_new = '''            if (_keyboardPanelExpanded)
                SetKeyboardPanelExpanded(false);
        }

        _mediaPanelExpanded = expanded;'''
assert md_old in s, 'media branch missing'
s = s.replace(md_old, md_new)

start = s.index('    private void SetClipboardPanelExpanded(bool expanded)')
end = s.index('    private static HotkeyBinding CreateFixedKeyBinding(string name, string combo) =>')
s = s[:start] + s[end:]

io.open(P, 'w', encoding='utf-8-sig', newline='\n').write(s)
print('patched')
