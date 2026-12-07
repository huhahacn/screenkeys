using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ScreenKeys.Services;
using ScreenKeys.Views;

namespace ScreenKeys;

public partial class MainWindow
{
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

    /// <summary>斜杠宏：先输入空格，再输入斜杠，间隔 50ms 便于目标窗口按顺序处理。</summary>
    private static void SendSlashMacroSequence()
    {
        KeyboardSender.SendPress(Key.Space);
        Thread.Sleep(50);
        KeyboardSender.SendCharDirect('/');
    }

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
        if (!AnyPanelVisible)
            SetExpansionDirection(
                ShouldExpandDownward(MeasureExpandHeight(RecordingControlPanel, RecordingControlHost)));
        _recordingVisible = true;
        PreserveBarPosition(() => RecordingControlPanel.Visibility = Visibility.Visible);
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
        _recordingVisible = false;
        PreserveBarPosition(() => RecordingControlPanel.Visibility = Visibility.Collapsed);
        ResetExpansionDirectionIfIdle();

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
}
