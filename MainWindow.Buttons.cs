using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ScreenKeys.Models;
using ScreenKeys.Services;

namespace ScreenKeys;

public partial class MainWindow
{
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

    private static bool IsControlWinBinding(HotkeyBinding binding) =>
        binding.Combo.Equals("Ctrl+Win", StringComparison.OrdinalIgnoreCase);

    private static bool IsBackspaceBinding(HotkeyBinding binding) =>
        binding.Combo.Equals("Backspace", StringComparison.OrdinalIgnoreCase) ||
        binding.Combo.Equals("Back", StringComparison.OrdinalIgnoreCase);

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

    private void UpdateRecordButtonState()
    {
        ApplyButtonsInterlock();
    }
}
