Add-Type -AssemblyName System.Drawing
Add-Type -Namespace M -Name I -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
[DllImport("user32.dll")] public static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extra);
[DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
'@

[void][M.I]::SetProcessDPIAware()

$x = [int]$args[0]
$y = [int]$args[1]
$holdMs = [int]$args[2]
$outPath = $args[3]
$waitAfter = [int]$args[4]

[void][M.I]::SetCursorPos($x, $y)
Start-Sleep -Milliseconds 60
[M.I]::mouse_event(0x0002, 0, 0, 0, [UIntPtr]::Zero)
if ($holdMs -gt 0) { Start-Sleep -Milliseconds $holdMs }
[M.I]::mouse_event(0x0004, 0, 0, 0, [UIntPtr]::Zero)
Start-Sleep -Milliseconds $waitAfter

$left = 860
$top = 1350
$w = 860
$h = 200
$bmp = New-Object System.Drawing.Bitmap($w, $h)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.CopyFromScreen($left, $top, 0, 0, (New-Object System.Drawing.Size($w, $h)))
$bmp.Save($outPath, [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose()
$bmp.Dispose()
"captured $outPath"
