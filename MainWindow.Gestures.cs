using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using ScreenKeys.Models;
using ScreenKeys.Services;
using ScreenKeys.Views;

namespace ScreenKeys;

public partial class MainWindow
{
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
            // 仅当此刻没有其他面板时才能重新挑展开方向
            if (!AnyPanelVisible)
                SetExpansionDirection(
                    ShouldExpandDownward(MeasureExpandHeight(ActionBubble, ActionBubbleHost)));

            _actionBubbleVisible = true;
            PreserveBarPosition(() => ActionBubble.Visibility = Visibility.Visible);
        }

        PositionActionBubbleAnchor();
        ActionBubble.Opacity = 0;
        ActionBubbleTransform.Y = _panelHiddenOffset;
        var duration = TimeSpan.FromMilliseconds(150);
        ActionBubble.BeginAnimation(UIElement.OpacityProperty,
            new DoubleAnimation(0, 1, duration) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } });
        ActionBubbleTransform.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(_panelHiddenOffset, 0, duration) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } });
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
            PreserveBarPosition(() =>
            {
                ActionBubble.Opacity = 0;
                ActionBubbleTransform.Y = _panelHiddenOffset;
                ActionBubble.Visibility = Visibility.Collapsed;
            });
            ResetExpansionDirectionIfIdle();
            return;
        }

        var duration = TimeSpan.FromMilliseconds(120);
        var fade = new DoubleAnimation(1, 0, duration) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
        fade.Completed += (_, _) =>
        {
            if (_actionBubbleVisible)
                return;
            PreserveBarPosition(() => ActionBubble.Visibility = Visibility.Collapsed);
            ResetExpansionDirectionIfIdle();
        };
        ActionBubble.BeginAnimation(UIElement.OpacityProperty, fade);
        ActionBubbleTransform.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(0, _panelHiddenOffset, duration) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } });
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
}
