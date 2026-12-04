Add-Type -AssemblyName System.Drawing
Add-Type -Namespace M -Name I -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
[DllImport("user32.dll")] public static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extra);
[DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
'@

[void][M.I]::SetProcessDPIAware()

$x = [int]$args[0]
$y = [int]$args[1]
$captureAtMs = [int]$args[2]
$totalHoldMs = [int]$args[3]
$outPath = $args[4]

[void][M.I]::SetCursorPos($x, $y)
Start-Sleep -Milliseconds 60
[M.I]::mouse_event(0x0002, 0, 0, 0, [UIntPtr]::Zero)
Start-Sleep -Milliseconds $captureAtMs

$bmp = New-Object System.Drawing.Bitmap(860, 200)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.CopyFromScreen(860, 1350, 0, 0, (New-Object System.Drawing.Size(860, 200)))
$bmp.Save($outPath, [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose()
$bmp.Dispose()

Start-Sleep -Milliseconds ([Math]::Max(0, $totalHoldMs - $captureAtMs))
[M.I]::mouse_event(0x0004, 0, 0, 0, [UIntPtr]::Zero)
"captured at ${captureAtMs}ms, released at ${totalHoldMs}ms"
