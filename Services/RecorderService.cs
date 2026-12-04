using System.Diagnostics;
using System.IO;

namespace ScreenKeys.Services;

public static class RecorderService
{
    private const int StopWaitMs = 15_000;
    private const int MinValidFileBytes = 1000;

    private static Process? _process;
    private static DateTime _startTime;
    private static string? _outputPath;

    public static bool IsRecording => _process is not null && !_process.HasExited;

    public static string? FindFfmpeg()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var wingetLink = Path.Combine(localAppData, "Microsoft", "WinGet", "Links", "ffmpeg.exe");
        if (File.Exists(wingetLink))
            return wingetLink;

        try
        {
            using var where = Process.Start(new ProcessStartInfo
            {
                FileName = "where.exe",
                Arguments = "ffmpeg",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            });
            if (where is null)
                return null;

            var output = where.StandardOutput.ReadToEnd();
            where.WaitForExit(3000);
            if (where.ExitCode != 0)
                return null;

            var firstLine = output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            if (firstLine is not null && File.Exists(firstLine.Trim()))
                return firstLine.Trim();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"FindFfmpeg: {ex.Message}");
        }

        return null;
    }

    public static string BuildDefaultOutputPath()
    {
        var dir = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
        Directory.CreateDirectory(dir);
        var name = $"ScreenKeys_录屏_{DateTime.Now:yyyyMMdd_HHmmss}.mp4";
        return Path.Combine(dir, name);
    }

    public static void Start(int x, int y, int width, int height, string outputPath, int fps = 30)
    {
        if (IsRecording)
            throw new InvalidOperationException("已在录制中。");

        var ffmpeg = FindFfmpeg() ?? throw new FileNotFoundException("未找到 ffmpeg，请先安装。");

        if (width < 2 || height < 2)
            throw new ArgumentException("录制区域过小。");

        var originalWidth = width;
        var originalHeight = height;
        if ((width & 1) != 0)
            width -= 1;
        if ((height & 1) != 0)
            height -= 1;

        if (width < 2 || height < 2)
            throw new ArgumentException("录制区域过小。");

        if (originalWidth != width || originalHeight != height)
            AppendRecordLog($"Start: video_size adjusted {originalWidth}x{originalHeight} -> {width}x{height}");
        else
            AppendRecordLog($"Start: video_size {width}x{height}");

        var args =
            $"-hide_banner -loglevel error -f gdigrab -framerate {fps} " +
            $"-offset_x {x} -offset_y {y} -video_size {width}x{height} -i desktop " +
            $"-c:v libx264 -preset medium -crf 18 -pix_fmt yuv420p -y \"{outputPath}\"";

        var stderrLines = new List<string>();
        var process = Process.Start(new ProcessStartInfo
        {
            FileName = ffmpeg,
            Arguments = args,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        }) ?? throw new InvalidOperationException("无法启动 ffmpeg。");

        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is not null)
                lock (stderrLines)
                    stderrLines.Add(e.Data);
        };
        process.BeginErrorReadLine();

        Thread.Sleep(300);

        if (process.HasExited)
        {
            Thread.Sleep(100);
            try
            {
                process.CancelErrorRead();
            }
            catch
            {
                /* ignore */
            }

            string summary;
            lock (stderrLines)
                summary = SummarizeFfmpegStderr(stderrLines);

            AppendRecordLog(
                $"Start: ffmpeg exited early ExitCode={process.ExitCode} stderr={summary}");

            try
            {
                process.Dispose();
            }
            catch
            {
                /* ignore */
            }

            throw new InvalidOperationException($"区域录屏失败: ffmpeg 错误: {summary}");
        }

        _process = process;
        _startTime = DateTime.UtcNow;
        _outputPath = outputPath;
    }

    private static string SummarizeFfmpegStderr(List<string> lines)
    {
        if (lines.Count == 0)
            return "未知错误（无 stderr 输出）";

        var take = Math.Min(lines.Count, 10);
        return string.Join(" | ", lines.GetRange(lines.Count - take, take));
    }

    public static (string? Path, TimeSpan Duration) Stop()
    {
        if (_process is null)
            return (null, TimeSpan.Zero);

        var duration = DateTime.UtcNow - _startTime;
        var path = _outputPath;
        var process = _process;
        var waitStart = DateTime.UtcNow;
        var killed = false;
        int? exitCode = null;

        AppendRecordLog("Stop: sent q, waiting…");

        try
        {
            if (!process.HasExited)
            {
                try
                {
                    var stdin = process.StandardInput;
                    if (stdin is not null && stdin.BaseStream.CanWrite)
                    {
                        stdin.Write("q");
                        stdin.Flush();
                        stdin.Close();
                    }
                }
                catch (Exception ex)
                {
                    AppendRecordLog($"Stop: stdin error: {ex.Message}");
                }
            }

            if (!process.HasExited && !process.WaitForExit(StopWaitMs))
            {
                killed = true;
                AppendRecordLog("Stop: timeout, killing process tree…");
                process.Kill(entireProcessTree: true);
                process.WaitForExit(5000);
            }

            if (process.HasExited)
                exitCode = process.ExitCode;
        }
        catch (Exception ex)
        {
            AppendRecordLog($"Stop: exception: {ex.Message}");
            try
            {
                if (!process.HasExited)
                {
                    killed = true;
                    process.Kill(entireProcessTree: true);
                    process.WaitForExit(5000);
                    exitCode = process.ExitCode;
                }
            }
            catch
            {
                /* ignore */
            }
        }
        finally
        {
            _process.Dispose();
            _process = null;
            _outputPath = null;
        }

        var elapsed = (DateTime.UtcNow - waitStart).TotalSeconds;
        string? resultPath = null;

        if (killed)
        {
            if (path is not null && File.Exists(path))
            {
                var repaired = TryRepairMp4(path, out var repairResult);
                AppendRecordLog($"Stop: timeout killed, repair result={repairResult}");
                if (repaired is not null && IsValidRecordingFile(repaired))
                {
                    TryDeleteFile(path);
                    resultPath = repaired;
                }
                else
                {
                    TryDeleteFile(repaired);
                    TryDeleteFile(path);
                }
            }
            else
            {
                AppendRecordLog("Stop: timeout killed, repair result=no partial file");
            }
        }
        else if (path is not null && File.Exists(path))
        {
            var fileBytes = new FileInfo(path).Length;
            AppendRecordLog($"Stop: exited normally ExitCode={exitCode} elapsed={elapsed:F1}s fileBytes={fileBytes}");
            if (IsValidRecordingFile(path))
                resultPath = path;
            else
                TryDeleteFile(path);
        }
        else
        {
            AppendRecordLog($"Stop: exited normally ExitCode={exitCode} elapsed={elapsed:F1}s fileBytes=0 (missing)");
        }

        return (resultPath, duration);
    }

    private static bool IsValidRecordingFile(string? filePath) =>
        filePath is not null && File.Exists(filePath) && new FileInfo(filePath).Length > MinValidFileBytes;

    private static string? TryRepairMp4(string partialPath, out string resultMessage)
    {
        resultMessage = "skipped";
        var partialBytes = File.Exists(partialPath) ? new FileInfo(partialPath).Length : 0L;
        if (partialBytes == 0)
        {
            resultMessage = "no partial data";
            return null;
        }

        var ffmpeg = FindFfmpeg();
        if (ffmpeg is null)
        {
            resultMessage = "ffmpeg not found";
            return null;
        }

        var dir = Path.GetDirectoryName(partialPath)!;
        var fixedPath = Path.Combine(dir, Path.GetFileNameWithoutExtension(partialPath) + "_fixed.mp4");

        try
        {
            using var repair = Process.Start(new ProcessStartInfo
            {
                FileName = ffmpeg,
                Arguments = $"-hide_banner -loglevel error -y -i \"{partialPath}\" -c copy \"{fixedPath}\"",
                UseShellExecute = false,
                RedirectStandardError = true,
                CreateNoWindow = true,
            });
            if (repair is null)
            {
                resultMessage = "failed to start repair process";
                return null;
            }

            if (!repair.WaitForExit(30_000))
            {
                repair.Kill(entireProcessTree: true);
                resultMessage = "repair timed out";
                TryDeleteFile(fixedPath);
                return null;
            }

            if (repair.ExitCode != 0)
            {
                resultMessage = $"repair exit code {repair.ExitCode}";
                TryDeleteFile(fixedPath);
                return null;
            }

            if (!File.Exists(fixedPath))
            {
                resultMessage = "repair produced no file";
                return null;
            }

            var fixedBytes = new FileInfo(fixedPath).Length;
            if (fixedBytes > 0)
            {
                resultMessage = $"success, {fixedBytes} bytes";
                return fixedPath;
            }

            resultMessage = "repaired file empty";
            TryDeleteFile(fixedPath);
            return null;
        }
        catch (Exception ex)
        {
            resultMessage = ex.Message;
            TryDeleteFile(fixedPath);
            return null;
        }
    }

    private static void TryDeleteFile(string? filePath)
    {
        if (string.IsNullOrEmpty(filePath))
            return;
        try
        {
            if (File.Exists(filePath))
                File.Delete(filePath);
        }
        catch
        {
            /* ignore */
        }
    }

    private static void AppendRecordLog(string message)
    {
        try
        {
            var logPath = Path.Combine(Path.GetTempPath(), "screenkeys_record.log");
            File.AppendAllText(logPath, $"{DateTime.Now:O} {message}{Environment.NewLine}");
        }
        catch
        {
            /* 诊断日志失败不影响录屏流程 */
        }
    }
}