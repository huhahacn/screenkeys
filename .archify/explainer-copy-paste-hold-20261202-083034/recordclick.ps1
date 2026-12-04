Add-Type -Namespace M -Name I -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
[DllImport("user32.dll")] public static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extra);
[DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
'@
[void][M.I]::SetProcessDPIAware()

function Click($x, $y, $holdMs) {
    [void][M.I]::SetCursorPos($x, $y)
    Start-Sleep -Milliseconds 60
    [M.I]::mouse_event(0x0002, 0, 0, 0, [UIntPtr]::Zero)
    if ($holdMs -gt 0) { Start-Sleep -Milliseconds $holdMs }
    [M.I]::mouse_event(0x0004, 0, 0, 0, [UIntPtr]::Zero)
}

Click 1454 1466 1300
Start-Sleep -Milliseconds 400
Click 1454 1370 70
"clicked record bubble"
