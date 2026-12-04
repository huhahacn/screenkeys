Add-Type -Namespace W -Name U -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr p);
[DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
[DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
[DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
public delegate bool EnumProc(IntPtr h, IntPtr p);
public struct RECT { public int L, T, R, B; }
'@

$target = [uint32]$args[0]
$out = @()
$cb = [W.U+EnumProc]{
    param($h, $p)
    $procId = 0
    [void][W.U]::GetWindowThreadProcessId($h, [ref]$procId)
    if ($procId -eq $target -and [W.U]::IsWindowVisible($h)) {
        $r = New-Object W.U+RECT
        [void][W.U]::GetWindowRect($h, [ref]$r)
        $script:out += "hwnd=$h rect=$($r.L),$($r.T),$($r.R),$($r.B)"
    }
    return $true
}
[void][W.U]::EnumWindows($cb, [IntPtr]::Zero)
$out -join "`n"
