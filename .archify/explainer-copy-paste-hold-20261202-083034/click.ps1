Add-Type -Namespace M -Name I -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
[DllImport("user32.dll")] public static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extra);
'@

$x = [int]$args[0]
$y = [int]$args[1]
$holdMs = [int]$args[2]

[void][M.I]::SetCursorPos($x, $y)
Start-Sleep -Milliseconds 60
[M.I]::mouse_event(0x0002, 0, 0, 0, [UIntPtr]::Zero)   # left down
if ($holdMs -gt 0) { Start-Sleep -Milliseconds $holdMs }
[M.I]::mouse_event(0x0004, 0, 0, 0, [UIntPtr]::Zero)   # left up
