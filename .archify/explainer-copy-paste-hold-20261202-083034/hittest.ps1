Add-Type -Namespace M -Name W -MemberDefinition @'
[DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(POINT p);
[DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h, uint flags);
[DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
[DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
[DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
[DllImport("user32.dll")] public static extern int GetSystemMetrics(int i);
public struct POINT { public int X, Y; }
public struct RECT { public int L, T, R, B; }
'@

[void][M.W]::SetProcessDPIAware()
$sx = [M.W]::GetSystemMetrics(0)
$sy = [M.W]::GetSystemMetrics(1)
"screen=$sx x $sy"
foreach ($pair in @(@(1288,1466), @(1126,1466), @(1288,1450))) {
    $p = New-Object M.W+POINT
    $p.X = $pair[0]
    $p.Y = $pair[1]
    $h = [M.W]::WindowFromPoint($p)
    $root = [M.W]::GetAncestor($h, 2)
    $procId = 0
    [void][M.W]::GetWindowThreadProcessId($h, [ref]$procId)
    $r = New-Object M.W+RECT
    [void][M.W]::GetWindowRect($h, [ref]$r)
    $n = (Get-Process -Id $procId -ErrorAction SilentlyContinue).ProcessName
    "$($pair[0]),$($pair[1]) -> hwnd=$h root=$root pid=$procId name=$n rect=$($r.L),$($r.T),$($r.R),$($r.B)"
}
