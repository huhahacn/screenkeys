using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace ScreenKeys.Services;

/// <summary>窗口样式相关的 Win32 封装。</summary>
public static class WindowStyles
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_NOACTIVATE = 0x08000000;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int WS_EX_TOPMOST = 0x00000008;

    private static readonly IntPtr HWND_TOPMOST = new(-1);
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOACTIVATE = 0x0010;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "GetWindowLong", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtr32(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLong", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr32(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    private const uint GW_HWNDNEXT = 2;

    [DllImport("user32.dll")]
    private static extern IntPtr GetTopWindow(IntPtr hWnd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(
        IntPtr hWnd,
        IntPtr hWndInsertAfter,
        int x,
        int y,
        int cx,
        int cy,
        uint uFlags);

    private static IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex) =>
        IntPtr.Size == 8 ? GetWindowLongPtr64(hWnd, nIndex) : GetWindowLongPtr32(hWnd, nIndex);

    private static IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong) =>
        IntPtr.Size == 8 ? SetWindowLongPtr64(hWnd, nIndex, dwNewLong) : SetWindowLongPtr32(hWnd, nIndex, dwNewLong);

    /// <summary>
    /// 让窗口被点击时不夺取前台焦点。
    /// 悬浮条靠 SendInput 把按键送给“当前前台窗口”，一旦自己被激活，按键就会打进悬浮条。
    /// </summary>
    public static void MakeNonActivatable(Window window)
    {
        var helper = new WindowInteropHelper(window);
        var hwnd = helper.EnsureHandle();
        var ex = GetWindowLong(hwnd, GWL_EXSTYLE);
        ex |= WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW;
        SetWindowLong(hwnd, GWL_EXSTYLE, ex);
    }

    /// <summary>
    /// 通过 Win32 Z 序将窗口钉在 HWND_TOPMOST，不依赖 WPF 的 Topmost 属性刷新。
    /// 使用 SWP_NOACTIVATE，不夺取前台焦点。
    /// </summary>
    public static void ForceTopmost(Window window)
    {
        var hwnd = new WindowInteropHelper(window).EnsureHandle();
        SetWindowPos(
            hwnd,
            HWND_TOPMOST,
            0,
            0,
            0,
            0,
            SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
    }

    /// <summary>扩展样式是否含 WS_EX_TOPMOST（与 SetWindowPos HWND_TOPMOST 对应）。</summary>
    public static bool HasTopmostExStyle(IntPtr hwnd) =>
        (GetWindowLong(hwnd, GWL_EXSTYLE) & WS_EX_TOPMOST) != 0;

    /// <summary>
    /// 自 Z 序顶端向下遍历，直至 <paramref name="hwnd"/>；若其间存在可见且非 WS_EX_TOPMOST 的窗口则返回 true。
    /// </summary>
    public static bool HasVisibleNonTopmostAbove(IntPtr hwnd)
    {
        for (var cur = GetTopWindow(IntPtr.Zero);
             cur != IntPtr.Zero;
             cur = GetWindow(cur, GW_HWNDNEXT))
        {
            if (cur == hwnd)
                return false;

            if (IsWindowVisible(cur) && !HasTopmostExStyle(cur))
                return true;
        }

        return false;
    }

    /// <summary>清除 <see cref="WS_EX_NOACTIVATE"/>，使窗口可获得前台焦点（例如全屏选区覆盖层）。</summary>
    public static void MakeActivatable(Window window)
    {
        var helper = new WindowInteropHelper(window);
        var hwnd = helper.EnsureHandle();
        var ex = GetWindowLongPtr(hwnd, GWL_EXSTYLE);
        var cleared = new IntPtr(ex.ToInt64() & ~WS_EX_NOACTIVATE);
        SetWindowLongPtr(hwnd, GWL_EXSTYLE, cleared);
    }
}
