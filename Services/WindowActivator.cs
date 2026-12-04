using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ScreenKeys.Services;

/// <summary>将指定进程的主窗口恢复到前台。</summary>
public static class WindowActivator
{
    private const int GwlExStyle = -20;
    private const uint WsExToolWindow = 0x00000080;
    private const int SwRestore = 9;
    private const byte VkMenu = 0x12;
    private const uint KeyeventfKeyup = 0x0002;

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

    /// <summary>把指定进程的可见主窗口恢复并拉到前台；成功返回 true。</summary>
    public static bool ActivateProcess(string processName)
    {
        if (string.IsNullOrWhiteSpace(processName))
            return false;

        Process[] processes;
        try
        {
            processes = Process.GetProcessesByName(processName);
        }
        catch
        {
            return false;
        }

        if (processes.Length == 0)
            return false;

        IntPtr hwnd = IntPtr.Zero;
        try
        {
            foreach (var process in processes)
            {
                using (process)
                {
                    hwnd = TryGetMainHwnd(process);
                    if (hwnd != IntPtr.Zero)
                        break;
                }
            }
        }
        catch
        {
            return false;
        }

        if (hwnd == IntPtr.Zero)
            return false;

        return ActivateWindow(hwnd);
    }

    private static IntPtr TryGetMainHwnd(Process process)
    {
        var main = process.MainWindowHandle;
        if (main != IntPtr.Zero && IsCandidateWindow(main))
            return main;

        return FindVisibleMainWindow(process.Id);
    }

    private static IntPtr FindVisibleMainWindow(int processId)
    {
        IntPtr found = IntPtr.Zero;
        EnumWindows((hwnd, _) =>
        {
            GetWindowThreadProcessId(hwnd, out var pid);
            if ((int)pid != processId)
                return true;

            if (!IsCandidateWindow(hwnd))
                return true;

            found = hwnd;
            return false;
        }, IntPtr.Zero);
        return found;
    }

    private static bool IsCandidateWindow(IntPtr hwnd)
    {
        if (!IsWindowVisible(hwnd))
            return false;

        if (GetWindowTextLength(hwnd) <= 0)
            return false;

        var exStyle = (uint)GetWindowLong(hwnd, GwlExStyle);
        if ((exStyle & WsExToolWindow) != 0)
            return false;

        return true;
    }

    private static bool ActivateWindow(IntPtr hwnd)
    {
        if (IsIconic(hwnd))
            ShowWindow(hwnd, SwRestore);

        TrySetForegroundViaAttach(hwnd);

        if (GetForegroundWindow() == hwnd)
            return true;

        keybd_event(VkMenu, 0, 0, UIntPtr.Zero);
        keybd_event(VkMenu, 0, KeyeventfKeyup, UIntPtr.Zero);
        SetForegroundWindow(hwnd);

        return GetForegroundWindow() == hwnd;
    }

    private static void TrySetForegroundViaAttach(IntPtr hwnd)
    {
        var currentThread = GetCurrentThreadId();
        var targetThread = GetWindowThreadProcessId(hwnd, out _);

        var attached = false;
        try
        {
            if (targetThread != 0 && targetThread != currentThread)
                attached = AttachThreadInput(currentThread, targetThread, true);

            SetForegroundWindow(hwnd);
        }
        finally
        {
            if (attached)
                AttachThreadInput(currentThread, targetThread, false);
        }
    }
}